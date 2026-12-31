using Unity.Netcode;
using UnityEngine;

namespace RobYourFriend
{
    /// <summary>
    /// Quem carrega quem, e o debater-se. O estado fica no carregado: carrierId.
    /// </summary>
    public class PlayerCarry : NetworkBehaviour
    {
        private const ulong Nobody = ulong.MaxValue;
        // Folga para pacotes que chegam juntos não serem descartados.
        private const float RateTolerance = 0.8f;

        [Header("Configuração")]
        [SerializeField] private CombatSettingsSO settings;

        [Header("Referências")]
        [SerializeField] private Player player;
        [Tooltip("Ombro onde o corpo carregado fica.")]
        [SerializeField] private Transform carryPoint;

        private readonly NetworkVariable<ulong> carrierId = new(Nobody);
        private readonly NetworkVariable<float> struggle = new();

        private PlayerCarry carrier;
        private PlayerCarry carried;
        private float lastStruggleTime;
        private float lastSide;

        public bool IsCarrying => carried != null;
        public bool IsBeingCarried => carrierId.Value != Nobody;
        public float StruggleNormalized => struggle.Value;
        public Transform CarrierPoint => carrier != null ? carrier.carryPoint : null;
        public CharacterController CarrierController => carrier != null ? carrier.player.Controller : null;

        public float SpeedMultiplier => !IsCarrying ? 1f
            : player.Role == PlayerRole.Owner ? settings.ownerCarrySpeed : settings.thiefCarrySpeed;

        public override void OnNetworkDespawn()
        {
            if (IsServer && carried != null) carried.ServerRelease();
            SetCarrier(null);
        }

        public void RequestPickUp(Player target) => PickUpRpc(target.NetworkObjectId);
        public void RequestRelease() => ReleaseRpc();

        private void Update()
        {
            if (!IsSpawned) return;

            SetCarrier(FindCarry(carrierId.Value));

            if (IsServer) ServerValidate();
            if (IsOwner && IsBeingCarried) ReadStruggle();
        }

        private void SetCarrier(PlayerCarry next)
        {
            if (next == carrier) return;

            if (carrier != null && carrier.carried == this) carrier.carried = null;
            carrier = next;
            if (carrier != null) carrier.carried = this;
        }

        private PlayerCarry FindCarry(ulong id) =>
            id != Nobody && NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(id, out NetworkObject found)
                ? found.GetComponent<PlayerCarry>()
                : null;

        private void ServerValidate()
        {
            // Carregador saiu ou foi nocauteado: o corpo volta ao chão.
            if (IsBeingCarried && (carrier == null || !carrier.player.Stun.IsNormal)) ServerRelease();
            // Levantou por qualquer motivo: o progresso do debate zera.
            if (player.Stun.IsNormal && struggle.Value > 0f) struggle.Value = 0f;
        }

        private void ServerRelease()
        {
            carrierId.Value = Nobody;
            SetCarrier(null);
            player.Stun.ServerSetDropped();
        }

        /// <summary>Servidor: larga quem carrega e sai do ombro de quem o carrega.</summary>
        public void ServerDropAll()
        {
            if (!IsServer) return;

            if (carried != null) carried.ServerRelease();
            if (IsBeingCarried) ServerRelease();
        }

        private void ReadStruggle()
        {
            float side = GameInput.Instance == null ? 0f : GameInput.Instance.GetMovementVector().x;
            if (Mathf.Abs(side) < 0.5f || Mathf.Sign(side) == lastSide) return;

            lastSide = Mathf.Sign(side);
            StruggleRpc();
        }

        [Rpc(SendTo.Server)]
        private void PickUpRpc(ulong targetId, RpcParams rpcParams = default)
        {
            if (rpcParams.Receive.SenderClientId != OwnerClientId) return;
            if (!player.Stun.IsNormal || IsCarrying || IsBeingCarried || player.Interaction.HeldObject != null) return;
            if (Van.IsSeated(player)) return;

            PlayerCarry target = FindCarry(targetId);
            if (target == null || target == this || target.IsBeingCarried) return;
            // O dono cai, mas não é carregado: os ladrões não o sequestram.
            if (target.player.Role != PlayerRole.Thief || target.player.Stun.Condition != PlayerCondition.KnockedOut) return;
            if (target.player.Stun.IsImprisoned) return;
            if (!player.Interaction.IsWithinReach(target.player.transform.position + Vector3.up * 0.9f)) return;

            if (Van.IsSeated(target.player)) Van.Instance.ServerUnseat(target.player);
            target.carrierId.Value = NetworkObjectId;
            target.SetCarrier(this);
            target.player.Stun.ServerSetCarried();
        }

        [Rpc(SendTo.Server)]
        private void ReleaseRpc(RpcParams rpcParams = default)
        {
            if (rpcParams.Receive.SenderClientId != OwnerClientId || carried == null) return;

            carried.ServerRelease();
        }

        [Rpc(SendTo.Server)]
        private void StruggleRpc(RpcParams rpcParams = default)
        {
            if (rpcParams.Receive.SenderClientId != OwnerClientId || !IsBeingCarried) return;
            if (Time.time - lastStruggleTime < RateTolerance / settings.strugglesPerSecond) return;

            lastStruggleTime = Time.time;
            struggle.Value = Mathf.Min(1f, struggle.Value + 1f / (settings.struggleSeconds * settings.strugglesPerSecond));
            if (struggle.Value < 1f) return;

            ServerRelease();
            player.Stun.ServerGetUp();
        }
    }
}
