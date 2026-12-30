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
        public static event Action<Player> OnLocalPlayerSpawned;
        public static event Action OnLocalPlayerDespawned;

        [Header("Componentes")]
        [SerializeField] private PlayerMovement playerMovement;
        [SerializeField] private PlayerCamera playerCamera;
        [SerializeField] private PlayerVisual playerVisual;

        public override void OnNetworkSpawn()
        {
            playerVisual.SetColor(OwnerClientId);
            if (!IsOwner) return;

            // Movimento e câmera vêm desligados no prefab: só o dono os liga.
            playerMovement.enabled = true;
            playerCamera.Activate();
            playerVisual.HideForOwner();
            OnLocalPlayerSpawned?.Invoke(this);
        }

        public override void OnNetworkDespawn()
        {
            if (!IsOwner) return;

            playerCamera.Deactivate();
            OnLocalPlayerDespawned?.Invoke();
        }
    }
}
