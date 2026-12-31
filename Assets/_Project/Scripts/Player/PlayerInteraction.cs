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

        public Transform ViewPoint => viewPoint;
        public PlayerSettingsSO Settings => settings;
        /// <summary>Último ponto mirado ao apertar E: é por onde o objeto é agarrado.</summary>
        public Vector3 AimPoint { get; private set; }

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

        private void Update()
        {
            if (!IsSpawned || !IsOwner || GameInput.Instance == null || !GameInput.Instance.WasKeyTurnPressed()) return;
            // Sentado, F é a ignição da Kombi.
            if (Van.IsSeated(player) || !TryAim(out RaycastHit hit)) return;

            Player other = PlayerOf(hit.collider);
            if (other != null) player.Stun.RequestShove(other);
        }

        /// <summary>De quem é este colisor: em pé, ou o corpo mole, que se solta do jogador ao cair.</summary>
        public static Player PlayerOf(Collider part)
        {
            Player owner = part.GetComponentInParent<Player>();
            if (owner != null) return owner;
            PlayerRagdoll ragdoll = part.GetComponentInParent<PlayerRagdoll>();
            return ragdoll != null ? ragdoll.Player : null;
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

        public bool TryAim(out RaycastHit hit) => Physics.Raycast(viewPoint.position, viewPoint.forward, out hit,
            settings.interactDistance, interactableLayers, QueryTriggerInteraction.Ignore);

        private void GameInput_OnInteractAction()
        {
            if (!player.Stun.IsNormal || player.Stun.IsInPoliceCustody) return;

            if (Van.IsSeated(player))
            {
                Van.Instance.RequestExit();
                return;
            }

            if (CellEscape.IsBusy(player))
            {
                CellEscape.Instance.Leave();
                return;
            }

            if (player.Carry.IsCarrying)
            {
                player.Carry.RequestRelease();
                return;
            }

            bool aimed = TryAim(out RaycastHit hit);
            if (aimed) AimPoint = hit.point;

            // A porta da cela vem antes de soltar: o dono tranca sem largar o que segura.
            Cell cell = aimed ? hit.collider.GetComponentInParent<Cell>() : null;
            if (cell != null && hit.collider == cell.Door && cell.CanUse(player))
            {
                cell.Interact(this);
                return;
            }

            CellEscape escape = aimed ? hit.collider.GetComponentInParent<CellEscape>() : null;
            if (escape != null && escape.TryInteract(this, hit.collider)) return;

            Player knocked = aimed && Van.Instance != null ? Van.Instance.KnockedTarget(player, hit.collider) : null;
            if (knocked != null)
            {
                player.Carry.RequestPickUp(knocked);
                return;
            }

            if (HeldObject != null) HeldObject.RequestDrop();
            else if (aimed) hit.collider.GetComponentInParent<IInteractable>()?.Interact(this);
        }
    }
}
