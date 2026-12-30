using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RobYourFriend
{
    /// <summary>
    /// Único ponto do jogo que conhece o Input System.
    /// O gameplay só enxerga eventos e valores, então trocar teclas não mexe em nenhum outro script.
    /// </summary>
    public class GameInput : MonoBehaviour
    {
        public static GameInput Instance { get; private set; }

        public event Action OnInteractAction;
        public event Action OnJumpAction;

        [Header("Input")]
        [Tooltip("Asset com o action map \"Player\" (Move, Look, Sprint, Jump, Interact).")]
        [SerializeField] private InputActionAsset inputActions;

        private InputActionMap playerMap;
        private InputAction moveAction;
        private InputAction lookAction;
        private InputAction sprintAction;
        private InputAction jumpAction;
        private InputAction interactAction;

        private void Awake()
        {
            Instance = this;

            playerMap = inputActions.FindActionMap("Player", true);
            moveAction = playerMap.FindAction("Move", true);
            lookAction = playerMap.FindAction("Look", true);
            sprintAction = playerMap.FindAction("Sprint", true);
            jumpAction = playerMap.FindAction("Jump", true);
            interactAction = playerMap.FindAction("Interact", true);

            // "started" dispara no toque; a ação Interact do template usa Hold em "performed".
            jumpAction.started += JumpAction_Started;
            interactAction.started += InteractAction_Started;

            playerMap.Enable();
        }

        private void OnDestroy()
        {
            jumpAction.started -= JumpAction_Started;
            interactAction.started -= InteractAction_Started;
            playerMap.Disable();

            if (Instance == this) Instance = null;
        }

        public Vector2 GetMovementVector() => moveAction.ReadValue<Vector2>();
        public Vector2 GetLookDelta() => lookAction.ReadValue<Vector2>();
        public bool IsSprinting() => sprintAction.IsPressed();

        public bool WasReleaseCursorPressed() => Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
        public bool WasCaptureCursorPressed() => Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;

        private void JumpAction_Started(InputAction.CallbackContext _) => OnJumpAction?.Invoke();
        private void InteractAction_Started(InputAction.CallbackContext _) => OnInteractAction?.Invoke();
    }
}
