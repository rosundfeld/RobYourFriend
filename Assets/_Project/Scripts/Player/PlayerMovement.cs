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

        [Header("Configuração")]
        [SerializeField] private PlayerSettingsSO settings;

        private CharacterController characterController;
        private float verticalVelocity;

        private void Awake() => characterController = GetComponent<CharacterController>();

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
            if (GameInput.Instance == null) return;

            Vector2 input = GameInput.Instance.GetMovementVector();
            Vector3 direction = Vector3.ClampMagnitude(transform.right * input.x + transform.forward * input.y, 1f);
            float speed = GameInput.Instance.IsSprinting() ? settings.sprintSpeed : settings.walkSpeed;

            if (characterController.isGrounded && verticalVelocity < 0f) verticalVelocity = GroundedVerticalVelocity;
            verticalVelocity += settings.gravity * Time.deltaTime;

            characterController.Move((direction * speed + Vector3.up * verticalVelocity) * Time.deltaTime);
        }

        private void GameInput_OnJumpAction()
        {
            if (characterController.isGrounded)
                verticalVelocity = Mathf.Sqrt(-2f * settings.gravity * settings.jumpHeight);
        }
    }
}
