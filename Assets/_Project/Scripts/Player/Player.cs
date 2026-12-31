using System;
using Unity.Netcode;
using UnityEngine;

namespace RobYourFriend
{
    /// <summary>
    /// Raiz do prefab Player: decide o que liga para o dono do personagem e o que os outros veem.
    /// Movimento, câmera, interação e visual ficam cada um no seu script.
    /// </summary>
    public class Player : NetworkBehaviour
    {
        public event Action OnRoleChanged;
        public static event Action<Player> OnLocalPlayerSpawned;
        public static event Action OnLocalPlayerDespawned;

        [Header("Componentes")]
        [SerializeField] private PlayerMovement playerMovement;
        [SerializeField] private PlayerCamera playerCamera;
        [SerializeField] private PlayerVisual playerVisual;
        [SerializeField] private PlayerInteraction playerInteraction;
        [SerializeField] private PlayerStun playerStun;
        [SerializeField] private PlayerCarry playerCarry;
        [SerializeField] private CharacterController characterController;

        private readonly NetworkVariable<PlayerRole> role = new();
        private Vector3? pendingTeleport;
        /// <summary>Altura do corpo agachado.</summary>
        public const float CrouchHeight = 1.15f;
        private const float StandHeight = 1.8f;
        private readonly NetworkVariable<bool> crouching = new(writePerm: NetworkVariableWritePermission.Owner);

        /// <summary>Agachado passa por cima do sino sem tocar, e a cabeça fica mais baixa.</summary>
        public bool IsCrouching => crouching.Value && playerStun.IsNormal;

        /// <summary>Só o dono do personagem. Só levanta se houver espaço.</summary>
        public void SetCrouching(bool down)
        {
            if (!IsOwner || crouching.Value == down) return;
            if (!down && Physics.CheckCapsule(transform.position + Vector3.up * CrouchHeight,
                    transform.position + Vector3.up * (StandHeight - characterController.radius),
                    characterController.radius * 0.9f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                && IsUnderCeiling()) return;
            crouching.Value = down;
        }

        private bool IsUnderCeiling()
        {
            foreach (RaycastHit hit in Physics.SphereCastAll(transform.position + Vector3.up * 0.6f,
                         characterController.radius * 0.9f, Vector3.up, StandHeight - 0.6f - characterController.radius,
                         Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                if (hit.collider.GetComponentInParent<Player>() != this) return true;
            return false;
        }

        private void ApplyStance()
        {
            float height = IsCrouching ? CrouchHeight : StandHeight;
            if (Mathf.Approximately(characterController.height, height)) return;

            characterController.height = height;
            characterController.center = Vector3.up * (height / 2f);
            playerVisual.transform.localScale = new Vector3(1f, height / StandHeight, 1f);
        }

        public PlayerRole Role => role.Value;
        public PlayerCamera Camera => playerCamera;
        public PlayerInteraction Interaction => playerInteraction;
        public PlayerStun Stun => playerStun;
        public PlayerCarry Carry => playerCarry;
        public CharacterController Controller => characterController;

        public override void OnNetworkSpawn()
        {
            role.OnValueChanged += Role_OnValueChanged;
            ApplyRole();
            if (!IsOwner) return;

            // Movimento e câmera vêm desligados no prefab: só o dono os liga.
            playerMovement.enabled = true;
            playerCamera.Activate();
            playerVisual.HideForOwner();
            OnLocalPlayerSpawned?.Invoke(this);
        }

        public override void OnNetworkDespawn()
        {
            role.OnValueChanged -= Role_OnValueChanged;
            if (!IsOwner) return;

            playerCamera.Deactivate();
            OnLocalPlayerDespawned?.Invoke();
        }

        public void ServerSetRole(PlayerRole newRole)
        {
            if (IsServer) role.Value = newRole;
        }

        /// <summary>Em pé ou mole: liga e desliga o controlador e o movimento.</summary>
        public void SetStanding(bool standing)
        {
            characterController.enabled = standing;
            if (IsOwner) playerMovement.enabled = standing;
        }

        /// <summary>Empurrão: quem move o personagem é o dono dele.</summary>
        [Rpc(SendTo.Owner)]
        public void PushRpc(Vector3 velocity) => playerMovement.AddPush(velocity);

        /// <summary>Como no empurrão: só o dono do personagem pode movê-lo.</summary>
        [Rpc(SendTo.Owner)]
        public void TeleportRpc(Vector3 position) => pendingTeleport = position;

        // Se o corpo ainda está mole quando o pedido chega, espera levantar.
        private void LateUpdate()
        {
            if (IsSpawned) ApplyStance();
            if (pendingTeleport is not { } position || !characterController.enabled || Van.IsSeated(this)) return;

            pendingTeleport = null;
            characterController.enabled = false;
            transform.position = position;
            characterController.enabled = true;
        }

        private void Role_OnValueChanged(PlayerRole _, PlayerRole __) => ApplyRole();

        private void ApplyRole()
        {
            if (Role == PlayerRole.Owner) playerVisual.SetOwnerColor();
            else playerVisual.SetColor(OwnerClientId);
            OnRoleChanged?.Invoke();
        }
    }
}
