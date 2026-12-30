using Unity.Netcode;
using UnityEngine;

namespace RobYourFriend
{
    /// <summary>
    /// Mira e tecla de interagir. Não sabe o que é um saque: só conversa com IInteractable.
    /// </summary>
    public class PlayerInteraction : NetworkBehaviour
    {
        [Header("Configuração")]
        [SerializeField] private PlayerSettingsSO settings;
        [SerializeField] private LayerMask interactableLayers = ~0;

        [Header("Referências")]
        [Tooltip("Origem do raio de mira (a câmera).")]
        [SerializeField] private Transform viewPoint;
        [Tooltip("Onde o objeto segurado fica. Filho do Player, para ser igual em todas as telas.")]
        [SerializeField] private Transform holdPoint;

        public Transform HoldPoint => holdPoint;

        /// <summary>Preenchido pelo próprio objeto, a partir do estado replicado.</summary>
        public GrabbableObject HeldObject { get; private set; }

        private Player player;

        private void Awake() => player = GetComponent<Player>();

        public override void OnNetworkSpawn()
        {
            if (IsOwner && GameInput.Instance != null) GameInput.Instance.OnInteractAction += GameInput_OnInteractAction;
        }

        public override void OnNetworkDespawn()
        {
            if (IsOwner && GameInput.Instance != null) GameInput.Instance.OnInteractAction -= GameInput_OnInteractAction;
        }

        public void SetHeldObject(GrabbableObject grabbable) => HeldObject = grabbable;

        public void ClearHeldObject(GrabbableObject grabbable)
        {
            if (HeldObject == grabbable) HeldObject = null;
        }

        /// <summary>Checagem de alcance usada pelo servidor para não confiar no cliente.</summary>
        public bool IsWithinReach(Vector3 point)
        {
            float maxDistance = settings.interactDistance + settings.serverReachTolerance;
            return Vector3.Distance(viewPoint.position, point) <= maxDistance;
        }

        private void GameInput_OnInteractAction()
        {
            if (!player.Stun.IsNormal) return;

            if (player.Carry.IsCarrying)
            {
                player.Carry.RequestRelease();
                return;
            }

            if (HeldObject != null)
            {
                HeldObject.RequestDrop();
                return;
            }

            if (Physics.Raycast(viewPoint.position, viewPoint.forward, out RaycastHit hit,
                    settings.interactDistance, interactableLayers, QueryTriggerInteraction.Ignore))
            {
                hit.collider.GetComponentInParent<IInteractable>()?.Interact(this);
            }
        }
    }
}
