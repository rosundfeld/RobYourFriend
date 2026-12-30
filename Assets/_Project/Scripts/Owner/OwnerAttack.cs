using System;
using Unity.Netcode;
using UnityEngine;

namespace RobYourFriend
{
    /// <summary>
    /// Ataques do dono: arremessar o chinelo (botão esquerdo) e vassourada (botão direito).
    /// Fica no mesmo prefab de todos, mas só age para quem tem o papel de Dono.
    /// </summary>
    public class OwnerAttack : NetworkBehaviour
    {
        public event Action OnBroomSwing;

        [Header("Configuração")]
        [SerializeField] private CombatSettingsSO settings;
        [SerializeField] private Slipper slipperPrefab;

        [Header("Referências")]
        [SerializeField] private Player player;
        [SerializeField] private Transform viewPoint;

        private Slipper slipper; // Servidor.
        private float nextBroomTime;

        public override void OnNetworkSpawn()
        {
            player.OnRoleChanged += Player_OnRoleChanged;
            Player_OnRoleChanged();

            if (!IsOwner || GameInput.Instance == null) return;
            GameInput.Instance.OnAttackAction += GameInput_OnAttackAction;
            GameInput.Instance.OnSecondaryAction += GameInput_OnSecondaryAction;
        }

        public override void OnNetworkDespawn()
        {
            player.OnRoleChanged -= Player_OnRoleChanged;
            if (IsServer && slipper != null && slipper.IsSpawned) slipper.NetworkObject.Despawn();

            if (!IsOwner || GameInput.Instance == null) return;
            GameInput.Instance.OnAttackAction -= GameInput_OnAttackAction;
            GameInput.Instance.OnSecondaryAction -= GameInput_OnSecondaryAction;
        }

        public void RequestThrow() => ThrowRpc(viewPoint.forward);
        public void RequestBroom() => BroomRpc(viewPoint.forward);

        private bool CanAct => player.Role == PlayerRole.Owner && player.Stun.IsNormal && !player.Carry.IsCarrying;

        private void Player_OnRoleChanged()
        {
            if (!IsServer || player.Role != PlayerRole.Owner || slipper != null) return;

            slipper = Instantiate(slipperPrefab, transform.position + Vector3.up, Quaternion.identity);
            slipper.NetworkObject.Spawn(true);
            slipper.ServerSetOwner(player.Interaction);
            slipper.GetComponent<GrabbableObject>().ServerGive(player.Interaction);
        }

        private void GameInput_OnAttackAction()
        {
            if (CanAct && player.Interaction.HeldObject != null) RequestThrow();
        }

        private void GameInput_OnSecondaryAction()
        {
            if (CanAct) RequestBroom();
        }

        [Rpc(SendTo.Server)]
        private void ThrowRpc(Vector3 direction, RpcParams rpcParams = default)
        {
            if (rpcParams.Receive.SenderClientId != OwnerClientId || !CanAct) return;

            GrabbableObject held = player.Interaction.HeldObject;
            if (held == null || !held.TryGetComponent(out Slipper heldSlipper)) return;

            heldSlipper.ServerThrow(held.transform.position, direction.normalized);
        }

        [Rpc(SendTo.Server)]
        private void BroomRpc(Vector3 direction, RpcParams rpcParams = default)
        {
            if (rpcParams.Receive.SenderClientId != OwnerClientId || !CanAct || Time.time < nextBroomTime) return;

            nextBroomTime = Time.time + settings.broomCooldown;
            SwingRpc();

            Vector3 forward = Vector3.ProjectOnPlane(direction, Vector3.up).normalized;
            foreach (NetworkClient client in NetworkManager.ConnectedClientsList)
            {
                if (client.PlayerObject == null || !client.PlayerObject.TryGetComponent(out Player target)) continue;
                if (target == player || target.Role != PlayerRole.Thief || !target.Stun.IsNormal || target.Stun.IsImprisoned) continue;

                Vector3 toTarget = Vector3.ProjectOnPlane(target.transform.position - transform.position, Vector3.up);
                if (toTarget.magnitude > settings.broomRange || Vector3.Angle(forward, toTarget) > settings.broomHalfAngle) continue;
                if (Physics.Linecast(viewPoint.position, target.transform.position + Vector3.up, out RaycastHit hit,
                        Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                    && IsWall(hit)) continue;

                Vector3 push = toTarget.normalized * settings.broomPushSpeed + Vector3.up * 2f;
                target.PushRpc(push);
                target.Stun.ServerAddDizziness(settings.broomDizziness, push);
            }
        }

        // Objetos soltos e outros jogadores não seguram a vassourada; só o cenário parado.
        private static bool IsWall(RaycastHit hit) =>
            hit.rigidbody == null && hit.collider.GetComponentInParent<Player>() == null;

        [Rpc(SendTo.Everyone)]
        private void SwingRpc() => OnBroomSwing?.Invoke();
    }
}
