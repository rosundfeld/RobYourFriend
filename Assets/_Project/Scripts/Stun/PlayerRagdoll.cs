using UnityEngine;

namespace RobYourFriend
{
    /// <summary>
    /// Corpo mole. Cada tela simula os membros sozinha; só a posição do quadril é a mesma para todos:
    /// no dono, o Player segue o quadril; nos outros, o quadril segue o Player replicado;
    /// carregado, o quadril de todos gruda no ombro de quem carrega.
    /// </summary>
    public class PlayerRagdoll : MonoBehaviour, IInteractable
    {
        [Header("Referências")]
        [SerializeField] private Player player;
        [Tooltip("Liga e desliga o corpo mole inteiro.")]
        [SerializeField] private GameObject parts;
        [SerializeField] private Rigidbody pelvis;
        [SerializeField] private Transform head;
        [SerializeField] private Renderer[] standingRenderers;

        [Header("Ajuste")]
        [Tooltip("Altura do quadril em relação ao pé, em pé.")]
        [SerializeField] private float pelvisHeight = 0.9f;
        [Tooltip("Velocidade máxima de qualquer parte, contra abusos de física.")]
        [SerializeField] private float maxPartSpeed = 10f;

        private Transform originalParent;
        private Rigidbody[] bodies;
        private Collider[] partColliders;
        private Vector3[] restPositions;
        private Quaternion[] restRotations;
        private CharacterController ignoredCarrier;
        private Vector3 lastStandingPosition;

        public Player Player => player;
        public Transform Pelvis => pelvis.transform;
        public bool IsActive => parts.activeSelf;

        private void Awake()
        {
            originalParent = transform.parent;
            bodies = parts.GetComponentsInChildren<Rigidbody>(true);
            partColliders = parts.GetComponentsInChildren<Collider>(true);
            restPositions = new Vector3[bodies.Length];
            restRotations = new Quaternion[bodies.Length];
            for (int i = 0; i < bodies.Length; i++)
            {
                restPositions[i] = transform.InverseTransformPoint(bodies[i].transform.position);
                restRotations[i] = Quaternion.Inverse(transform.rotation) * bodies[i].transform.rotation;
                bodies[i].maxLinearVelocity = maxPartSpeed;
            }
            parts.SetActive(false);
            player.Stun.OnConditionChanged += Stun_OnConditionChanged;
        }

        private void OnDestroy()
        {
            if (player != null) player.Stun.OnConditionChanged -= Stun_OnConditionChanged;
        }

        /// <summary>Alguém apertou E no corpo caído.</summary>
        public void Interact(PlayerInteraction interactor) => interactor.GetComponent<PlayerCarry>().RequestPickUp(player);

        private void LateUpdate()
        {
            // Tirado do banco: o aviso do assento pode chegar depois do da condição.
            if (!IsActive && player != null && player.IsSpawned && IsLimp(player.Stun.Condition) && !Van.IsSeated(player))
                Activate();
            if (!IsActive) return;

            // Solto do Player, o corpo não é destruído junto quando alguém sai da partida.
            if (player == null)
            {
                Destroy(gameObject);
                return;
            }

            Transform carryPoint = player.Carry.CarrierPoint;
            IgnoreCarrier(player.Carry.CarrierController);

            bool follows = carryPoint != null || !player.IsOwner;
            pelvis.isKinematic = follows;

            if (carryPoint != null)
                pelvis.transform.SetPositionAndRotation(carryPoint.position, carryPoint.rotation);
            else if (!player.IsOwner)
                pelvis.transform.position = player.transform.position + Vector3.up * pelvisHeight;

            if (player.IsOwner) player.transform.position = pelvis.transform.position - Vector3.up * pelvisHeight;
        }

        private void Stun_OnConditionChanged(PlayerCondition condition)
        {
            bool limp = IsLimp(condition);
            if (limp && !IsActive && !Van.IsSeated(player)) Activate(); // No banco da Kombi desmaia sentado.
            else if (!limp && IsActive) Deactivate();
        }

        private static bool IsLimp(PlayerCondition condition) =>
            condition is PlayerCondition.KnockedOut or PlayerCondition.Carried;

        private void Activate()
        {
            lastStandingPosition = player.transform.position;
            player.SetStanding(false);
            foreach (Renderer part in standingRenderers) part.enabled = false;

            // Sai de dentro do Player para que mover o Player não arraste a física.
            transform.SetParent(null, true);
            transform.SetPositionAndRotation(player.transform.position, player.transform.rotation);
            for (int i = 0; i < bodies.Length; i++)
                bodies[i].transform.SetPositionAndRotation(
                    transform.TransformPoint(restPositions[i]), transform.rotation * restRotations[i]);

            parts.SetActive(true);
            pelvis.isKinematic = !player.IsOwner;
            foreach (Rigidbody body in bodies)
                if (!body.isKinematic) body.linearVelocity = player.Stun.Impact;
            // Na cabeça: ela sai na frente e o corpo vai atrás, rodando.
            if (player.Stun.HeadHit && head.TryGetComponent(out Rigidbody skull) && !skull.isKinematic)
                skull.linearVelocity = player.Stun.Impact * 2f;

            if (player.IsOwner) player.Camera.Follow(head);
        }

        private void Deactivate()
        {
            Vector3 pelvisPosition = pelvis.transform.position;
            IgnoreCarrier(null);
            parts.SetActive(false);

            transform.SetParent(originalParent, false);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
            foreach (Renderer part in standingRenderers) part.enabled = true;

            if (player.IsOwner)
            {
                player.transform.position = FindStandPosition(pelvisPosition);
                player.Camera.StopFollowing();
            }
            player.SetStanding(true);
        }

        /// <summary>Chão sob o quadril; se não couber em pé ali, volta ao último ponto válido.</summary>
        private Vector3 FindStandPosition(Vector3 pelvisPosition)
        {
            CharacterController controller = player.Controller;
            float radius = controller.radius;

            if (!Physics.Raycast(pelvisPosition + Vector3.up * 0.5f, Vector3.down, out RaycastHit hit, 30f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                return lastStandingPosition;

            Vector3 feet = hit.point + Vector3.up * 0.05f;
            Vector3 bottom = feet + Vector3.up * (radius + 0.05f);
            Vector3 top = feet + Vector3.up * (controller.height - radius);
            foreach (Collider other in Physics.OverlapCapsule(bottom, top, radius * 0.9f,
                         Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                if (other.attachedRigidbody == null && other != controller) return lastStandingPosition;
            }
            return feet;
        }

        // Quem carrega não pode ser empurrado pelo corpo que está no próprio ombro.
        private void IgnoreCarrier(CharacterController carrier)
        {
            if (carrier == ignoredCarrier && carrier != null) return;

            SetIgnored(ignoredCarrier, false);
            SetIgnored(carrier, true);
            ignoredCarrier = carrier;
        }

        private void SetIgnored(CharacterController carrier, bool ignored)
        {
            if (carrier == null || !parts.activeSelf) return;

            foreach (Collider part in partColliders) Physics.IgnoreCollision(part, carrier, ignored);
        }
    }
}
