using UnityEngine;

namespace RobYourFriend
{
    /// <summary>
    /// Movimento do dono. A posição é replicada pelo OwnerNetworkTransform,
    /// então a resposta ao input é imediata mesmo com ping alto.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerMovement : MonoBehaviour
    {
        // Mantém o CharacterController encostado no chão, para isGrounded não piscar.
        private const float GroundedVerticalVelocity = -2f;
        private const float PushDamping = 20f;

        [Header("Configuração")]
        [SerializeField] private PlayerSettingsSO settings;

        private CharacterController characterController;
        private float verticalVelocity;
        private Vector3 pushVelocity;
        private Player player;
        private bool exhausted;

        /// <summary>Fôlego de 0 a 1, só na tela do próprio jogador.</summary>
        public float Stamina { get; private set; } = 1f;
        public bool IsExhausted => exhausted;

        private void Awake()
        {
            characterController = GetComponent<CharacterController>();
            player = GetComponent<Player>();
        }

        // Na preparação os ladrões esperam a porteira; cavando ou pescando, ficam no lugar.
        private bool IsFrozen => player.Stun.IsInPoliceCustody || CellEscape.IsBusy(player) || (player.Role == PlayerRole.Thief
                                 && MatchManager.Instance != null && MatchManager.Instance.Phase == MatchPhase.Preparation);

        public void AddPush(Vector3 velocity)
        {
            pushVelocity = Vector3.ProjectOnPlane(velocity, Vector3.up);
            verticalVelocity = velocity.y;
        }

        private void OnEnable()
        {
            if (GameInput.Instance != null) GameInput.Instance.OnJumpAction += GameInput_OnJumpAction;
        }

        private void OnDisable()
        {
            if (GameInput.Instance != null) GameInput.Instance.OnJumpAction -= GameInput_OnJumpAction;
        }

        private void Update()
        {
            if (GameInput.Instance == null || !characterController.enabled || !player.Stun.IsNormal) return;
            if (Van.IsSeated(player))
            {
                player.SetCrouching(false);
                pushVelocity = Vector3.zero;
                verticalVelocity = 0f;
                return;
            }

            Vector3 angles = transform.eulerAngles;
            if (angles.x != 0f || angles.z != 0f) transform.rotation = Quaternion.Euler(0f, angles.y, 0f);

            Vector2 input = IsFrozen ? Vector2.zero : GameInput.Instance.GetMovementVector();
            Vector3 direction = Vector3.ClampMagnitude(transform.right * input.x + transform.forward * input.y, 1f);
            bool isOwner = player.Role == PlayerRole.Owner;
            player.SetCrouching(GameInput.Instance.IsCrouchHeld());
            bool sprinting = !player.IsCrouching && GameInput.Instance.IsSprinting() && input != Vector2.zero
                             && (isOwner || !exhausted);
            float speed = sprinting ? (isOwner ? settings.ownerSprintSpeed : settings.sprintSpeed)
                : isOwner ? settings.ownerWalkSpeed : settings.walkSpeed;
            UpdateStamina(sprinting && !isOwner);
            if (player.IsCrouching) speed *= settings.crouchSpeed;
            speed *= player.Carry.SpeedMultiplier;
            GrabbableObject held = player.Interaction.HeldObject;
            if (held != null) speed *= held.SpeedMultiplier(settings);
            pushVelocity = Vector3.MoveTowards(pushVelocity, Vector3.zero, PushDamping * Time.deltaTime);

            if (characterController.isGrounded && verticalVelocity < 0f) verticalVelocity = GroundedVerticalVelocity;
            verticalVelocity += settings.gravity * Time.deltaTime;

            // Só andando: parado, a galinha esperneia mas não arrasta ninguém.
            Vector3 drift = held != null && input != Vector2.zero ? held.Drift(player, settings.walkSpeed) : Vector3.zero;
            characterController.Move((direction * speed + drift + pushVelocity + Vector3.up * verticalVelocity) * Time.deltaTime);
        }

        private void UpdateStamina(bool spending)
        {
            float rate = spending ? -1f / settings.staminaSeconds : 1f / settings.staminaRecoverSeconds;
            Stamina = Mathf.Clamp01(Stamina + rate * Time.deltaTime);
            if (Stamina <= 0f) exhausted = true;
            else if (Stamina >= settings.staminaResume) exhausted = false;
        }

        private void GameInput_OnJumpAction()
        {
            if (characterController.enabled && characterController.isGrounded && player.Stun.IsNormal && !player.IsCrouching && !IsFrozen && !Van.IsSeated(player))
                verticalVelocity = Mathf.Sqrt(-2f * settings.gravity * settings.jumpHeight);
        }
    }
}
