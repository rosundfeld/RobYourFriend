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
