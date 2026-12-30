using Unity.Netcode;
using UnityEngine;

namespace RobYourFriend
{
    /// <summary>
    /// Objeto que pode ser segurado por um jogador por vez.
    /// O servidor é o único que escreve quem segura; todas as telas derivam o resto desse valor,
    /// o que também cobre quem entra depois.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class GrabbableObject : NetworkBehaviour, IInteractable
    {
        private const ulong NoHolder = ulong.MaxValue;
        // Tempo para sair de perto de quem soltou antes de voltar a colidir com ele.
        private const float ReleaseGraceSeconds = 0.5f;

        [Header("Saque")]
        [Tooltip("Valor em reais ao depositar na Kombi. Zero: não é saque.")]
        [SerializeField, Min(0)] private int value;

        private readonly NetworkVariable<ulong> holderId = new(NoHolder);

        private Rigidbody body;
        private Collider[] colliders;
        private PlayerInteraction holder;
        private bool isHeld;
        private CharacterController releaser;

        public bool IsHeld => holderId.Value != NoHolder;
        public int Value => value;

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            colliders = GetComponentsInChildren<Collider>();
        }

        public override void OnNetworkDespawn()
        {
            if (holder != null) holder.ClearHeldObject(this);
        }

        public void Interact(PlayerInteraction player) => GrabRpc();

        public void RequestDrop() => DropRpc(transform.position);

        /// <summary>Servidor: põe o objeto direto na mão.</summary>
        public void ServerGive(PlayerInteraction player)
        {
            if (!IsServer || IsHeld || player.HeldObject != null) return;

            holderId.Value = player.NetworkObjectId;
            RefreshHolder();
        }

        /// <summary>Servidor: solta (ou arremessa) a partir de um ponto.</summary>
        public void ServerRelease(Vector3 position, Vector3 velocity)
        {
            if (!IsServer) return;

            holderId.Value = NoHolder;
            RefreshHolder();
            transform.position = position;
            body.position = position;
            body.linearVelocity = velocity;
            body.angularVelocity = Vector3.zero;
        }

        // LateUpdate: roda depois do NetworkTransform, então o objeto segurado gruda na mão sem atraso.
        private void LateUpdate()
        {
            if (!IsSpawned) return;

            RefreshHolder();
            // Nocauteado não segura nada.
            if (IsServer && holder != null && !holder.GetComponent<Player>().Stun.IsNormal)
                ServerRelease(transform.position, Vector3.zero);
            if (holder != null)
                transform.SetPositionAndRotation(holder.HoldPoint.position, holder.HoldPoint.rotation);
        }

        private void RefreshHolder()
        {
            PlayerInteraction next = FindHolder();

            // Quem segurava saiu da partida: solta o objeto.
            if (IsServer && next == null && IsHeld) holderId.Value = NoHolder;

            // isHeld cobre o caso do jogador destruído, que o Unity compara como igual a null.
            if (next == holder && isHeld == (next != null)) return;

            PlayerInteraction previous = holder;
            if (holder != null) holder.ClearHeldObject(this);
            holder = next;
            isHeld = next != null;
            if (holder != null) holder.SetHeldObject(this);

            // shortcut: segurado não colide (atravessa parede); trocar por mola física na carga em dupla (M1/M2).
            foreach (Collider part in colliders) part.enabled = !isHeld;
            if (IsServer) body.isKinematic = isHeld;

            // Sem isso, quem solta ou arremessa correndo tromba no objeto e é jogado para a frente.
            if (isHeld || previous == null) return;
            releaser = previous.GetComponent<CharacterController>();
            IgnoreReleaser(true);
            CancelInvoke(nameof(RestoreReleaser));
            Invoke(nameof(RestoreReleaser), ReleaseGraceSeconds);
        }

        private void RestoreReleaser() => IgnoreReleaser(false);

        // Colisor desligado esquece a regra sozinho, e o Unity reclama se tentarmos mexer nele.
        private void IgnoreReleaser(bool ignore)
        {
            if (releaser == null || !releaser.enabled) return;

            foreach (Collider part in colliders)
                if (part.enabled) Physics.IgnoreCollision(part, releaser, ignore);
        }

        private PlayerInteraction FindHolder()
        {
            if (!IsHeld) return null;

            return NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(holderId.Value, out NetworkObject player)
                ? player.GetComponent<PlayerInteraction>()
                : null;
        }

        [Rpc(SendTo.Server)]
        private void GrabRpc(RpcParams rpcParams = default)
        {
            if (IsHeld) return; // Quem chegou primeiro ao servidor leva.

            // O jogador vem do remetente da mensagem, nunca de um parâmetro que o cliente escolhe.
            if (!NetworkManager.ConnectedClients.TryGetValue(rpcParams.Receive.SenderClientId, out NetworkClient client)) return;
            if (client.PlayerObject == null || !client.PlayerObject.TryGetComponent(out PlayerInteraction player)) return;
            if (!player.TryGetComponent(out Player requester) || !requester.Stun.IsNormal || requester.Carry.IsCarrying) return;
            if (!player.IsWithinReach(transform.position)) return;

            ServerGive(player); // Na hora, para um segundo pedido no mesmo quadro já ver a mão ocupada.
        }

        [Rpc(SendTo.Server)]
        private void DropRpc(Vector3 releasePosition, RpcParams rpcParams = default)
        {
            if (holder == null || holder.OwnerClientId != rpcParams.Receive.SenderClientId) return;

            // Solta onde o dono via o objeto, desde que seja perto dele.
            ServerRelease(holder.IsWithinReach(releasePosition) ? releasePosition : transform.position, Vector3.zero);
        }
    }
}
