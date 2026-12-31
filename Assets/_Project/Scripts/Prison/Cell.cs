using Unity.Netcode;
using UnityEngine;

namespace RobYourFriend
{
    /// <summary>
    /// Cela: o dono tranca quem está dentro, um ladrão livre resgata. Os dois segurando E na porta.
    /// Só o servidor decide; "trancada" significa que há alguém preso.
    /// </summary>
    public class Cell : NetworkBehaviour
    {
        private const ulong Nobody = ulong.MaxValue;
        private const float ReturnInterval = 0.5f;

        [Header("Configuração")]
        [SerializeField] private CombatSettingsSO settings;

        [Header("Referências")]
        [SerializeField] private BoxCollider door;
        [SerializeField] private Transform doorPivot;

        [Header("Ajuste")]
        [Tooltip("Graus que a porta gira para fora quando aberta.")]
        [SerializeField] private float openAngle = 100f;
        [Tooltip("Volume interno, centrado na cela, com o piso na altura dela.")]
        [SerializeField] private Vector3 interiorSize = new(2.8f, 2.4f, 2.8f);

        private readonly NetworkVariable<bool> locked = new();
        private readonly NetworkVariable<ulong> userId = new(Nobody);
        private readonly NetworkVariable<float> progress = new();

        private Player user; // Servidor.
        private float startTime;
        private float nextReturnTime;
        private bool localHolding;

        public bool IsLocked => locked.Value;
        public Collider Door => door;
        public float Progress => progress.Value;
        public bool IsUsedBy(Player player) => userId.Value == player.NetworkObjectId;

        /// <summary>Vale para o cliente (dica na tela) e para o servidor (validação).</summary>
        public bool CanUse(Player player)
        {
            if (!player.Stun.IsNormal || player.Stun.IsImprisoned || player.Carry.IsCarrying || Contains(player)) return false;
            if (player.Role == PlayerRole.Thief) return IsLocked && player.Interaction.HeldObject == null;
            return !IsLocked && HasThiefInside();
        }

        /// <summary>Quem apertou E olhando para a porta.</summary>
        public void Interact(PlayerInteraction interactor)
        {
            localHolding = true;
            UseRpc(interactor.NetworkObjectId);
        }

        private void Update()
        {
            if (!IsSpawned) return;

            doorPivot.localRotation = Quaternion.Euler(0f, IsLocked ? 0f : openAngle, 0f);

            if (localHolding && GameInput.Instance != null && !GameInput.Instance.IsInteractHeld())
            {
                localHolding = false;
                CancelRpc();
            }

            if (!IsServer) return;
            ServerProgress();
            if (IsLocked) ServerKeepPrisoners();
        }

        /// <summary>Servidor: amanhecer. Abre a porta e solta todos.</summary>
        public void ServerReset()
        {
            if (!IsServer) return;

            ServerStop();
            ServerOpen();
            if (TryGetComponent(out CellEscape escape)) escape.ServerReset();
        }

        private void ServerProgress()
        {
            if (userId.Value == Nobody) return;

            // Soltou, afastou-se, levou golpe ou saiu da partida: volta a zero.
            if (user == null || !CanUse(user) || !IsAtDoor(user) || user.Stun.LastHitTime > startTime)
            {
                ServerStop();
                return;
            }

            bool locking = user.Role == PlayerRole.Owner;
            float rescue = MatchManager.Instance != null ? MatchManager.Instance.RescueSeconds(settings.rescueDuration) : settings.rescueDuration;
            progress.Value += Time.deltaTime / (locking ? settings.lockDuration : rescue);
            if (progress.Value < 1f) return;

            ServerStop();
            if (locking) ServerLock();
            else ServerOpen();
        }

        private void ServerStop()
        {
            user = null;
            userId.Value = Nobody;
            progress.Value = 0f;
        }

        private void ServerLock()
        {
            foreach (NetworkObject playerObject in NetworkManager.SpawnManager.PlayerObjects)
            {
                if (!playerObject.TryGetComponent(out Player player)) continue;
                if (player.Role != PlayerRole.Thief || !Contains(player)) continue;

                player.Carry.ServerDropAll();
                player.Stun.ServerImprison();
                locked.Value = true;
            }
        }

        /// <summary>Servidor: solta todos (resgate, chave ou amanhecer).</summary>
        public void ServerOpen()
        {
            if (!IsServer) return;

            foreach (NetworkObject playerObject in NetworkManager.SpawnManager.PlayerObjects)
                if (playerObject.TryGetComponent(out Player player) && player.Stun.IsImprisoned) player.Stun.ServerFree();
            locked.Value = false;
            if (MatchManager.Instance != null) MatchManager.Instance.ServerForgetJailed();
        }

        /// <summary>Servidor: põe de volta quem saiu do jogo preso.</summary>
        public void ServerRejail(Player player)
        {
            if (!IsServer) return;

            player.TeleportRpc(transform.position + Vector3.up * 0.05f);
            player.Stun.ServerImprison();
            locked.Value = true;
        }

        // Preso que foi parar fora (levantou contra a grade) volta; sem presos, a porta abre.
        private void ServerKeepPrisoners()
        {
            bool anyPrisoner = false;
            bool canReturn = Time.time >= nextReturnTime;
            foreach (NetworkObject playerObject in NetworkManager.SpawnManager.PlayerObjects)
            {
                if (!playerObject.TryGetComponent(out Player player) || !player.Stun.IsImprisoned) continue;

                anyPrisoner = true;
                if (!canReturn || !player.Stun.IsNormal || Contains(player)) continue;

                nextReturnTime = Time.time + ReturnInterval;
                player.TeleportRpc(transform.position + Vector3.up * 0.05f);
            }
            if (!anyPrisoner) locked.Value = false;
        }

        private bool HasThiefInside()
        {
            foreach (NetworkObject playerObject in NetworkManager.SpawnManager.PlayerObjects)
                if (playerObject.TryGetComponent(out Player player) && player.Role == PlayerRole.Thief && Contains(player))
                    return true;
            return false;
        }

        // Altura do quadril, que vale em pé ou caído.
        private bool Contains(Player player) => Contains(player.transform.position + Vector3.up * 0.9f);

        public bool Contains(Vector3 point)
        {
            Vector3 local = transform.InverseTransformPoint(point);
            return Mathf.Abs(local.x) < interiorSize.x / 2f && Mathf.Abs(local.z) < interiorSize.z / 2f
                && local.y > 0f && local.y < interiorSize.y;
        }

        private bool IsAtDoor(Player player) => player.Interaction.IsWithinReach(door.transform.TransformPoint(door.center));

        [Rpc(SendTo.Server)]
        private void UseRpc(ulong playerId, RpcParams rpcParams = default)
        {
            if (userId.Value != Nobody) return;
            if (!NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(playerId, out NetworkObject found)) return;
            if (found.OwnerClientId != rpcParams.Receive.SenderClientId || !found.TryGetComponent(out Player player)) return;
            if (!CanUse(player) || !IsAtDoor(player)) return;

            user = player;
            userId.Value = playerId;
            startTime = Time.time;
        }

        [Rpc(SendTo.Server)]
        private void CancelRpc(RpcParams rpcParams = default)
        {
            if (user != null && user.OwnerClientId == rpcParams.Receive.SenderClientId) ServerStop();
        }
    }
}
