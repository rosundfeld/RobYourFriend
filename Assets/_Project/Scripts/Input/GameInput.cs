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
        public event Action OnAttackAction;

        [Header("Input")]
        [Tooltip("Asset com o action map \"Player\" (Move, Look, Sprint, Jump, Interact).")]
        [SerializeField] private InputActionAsset inputActions;

        private InputActionMap playerMap;
        private InputAction moveAction;
        private InputAction lookAction;
        private InputAction sprintAction;
        private InputAction jumpAction;
        private InputAction interactAction;
        private InputAction attackAction;

        private void Awake()
        {
            Instance = this;

            playerMap = inputActions.FindActionMap("Player", true);
            moveAction = playerMap.FindAction("Move", true);
            lookAction = playerMap.FindAction("Look", true);
            sprintAction = playerMap.FindAction("Sprint", true);
            jumpAction = playerMap.FindAction("Jump", true);
            interactAction = playerMap.FindAction("Interact", true);
            attackAction = playerMap.FindAction("Attack", true);

            // "started" dispara no toque; a ação Interact do template usa Hold em "performed".
            jumpAction.started += JumpAction_Started;
            interactAction.started += InteractAction_Started;

            attackAction.started += AttackAction_Started;

            playerMap.Enable();
        }

        private void OnDestroy()
        {
            jumpAction.started -= JumpAction_Started;
            interactAction.started -= InteractAction_Started;
            attackAction.started -= AttackAction_Started;
            playerMap.Disable();

            if (Instance == this) Instance = null;
        }

        public Vector2 GetMovementVector() => moveAction.ReadValue<Vector2>();
        public Vector2 GetLookDelta() => lookAction.ReadValue<Vector2>();
        public bool IsSprinting() => sprintAction.IsPressed();
        public bool WasStartPressed() => Keyboard.current != null && Keyboard.current.enterKey.wasPressedThisFrame;
        public bool IsInteractHeld() => interactAction.IsPressed();
        public bool IsAttackHeld() => attackAction.IsPressed();
        public bool WasReloadPressed() => Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame;
        /// <summary>Tecla 1 ou 2 apertada neste quadro; 0 se nenhuma.</summary>
        public int GetPressedSlot() => Keyboard.current == null ? 0
            : Keyboard.current.digit1Key.wasPressedThisFrame ? 1 : Keyboard.current.digit2Key.wasPressedThisFrame ? 2
            : Keyboard.current.digit3Key.wasPressedThisFrame ? 3 : Keyboard.current.digit4Key.wasPressedThisFrame ? 4 : 0;
        public bool WasPlacePressed() => Keyboard.current != null && Keyboard.current.digit3Key.wasPressedThisFrame;
        public bool WasPlaceSoapPressed() => Keyboard.current != null && Keyboard.current.digit4Key.wasPressedThisFrame;
        public bool WasPlaceDogPressed() => Keyboard.current != null && Keyboard.current.digit5Key.wasPressedThisFrame;
        public bool IsCrouchHeld() => Keyboard.current != null
            && (Keyboard.current.leftCtrlKey.isPressed || Keyboard.current.cKey.isPressed);
        public bool IsRadioHeld() => Keyboard.current != null && Keyboard.current.vKey.isPressed;
        public bool IsKeyTurnHeld() => Keyboard.current != null && Keyboard.current.fKey.isPressed;
        public bool WasKeyTurnPressed() => Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame;
        /// <summary>Marcha da Kombi apertada neste quadro: 1, N ou R.</summary>
        public VanGear? GetPressedGear() => Keyboard.current == null ? null
            : Keyboard.current.digit1Key.wasPressedThisFrame ? VanGear.First
            : Keyboard.current.nKey.wasPressedThisFrame ? VanGear.Neutral
            : Keyboard.current.rKey.wasPressedThisFrame ? VanGear.Reverse : null;
        public bool IsRotateHeld() => Keyboard.current != null && Keyboard.current.rKey.isPressed;
        /// <summary>Um passo por clique da roda: -1, 0 ou 1.</summary>
        public float GetScroll() => Mouse.current == null || Cursor.lockState != CursorLockMode.Locked
            ? 0f : System.Math.Sign(Mouse.current.scroll.ReadValue().y);

        public bool WasReleaseCursorPressed() => Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
        public bool WasCaptureCursorPressed() => Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;

        // Com o cursor solto o jogador está no menu: nada age. O clique que o captura não vira ataque.
        private static bool InGame => Cursor.lockState == CursorLockMode.Locked;

        private void AttackAction_Started(InputAction.CallbackContext _)
        {
            if (InGame) OnAttackAction?.Invoke();
        }

        private void JumpAction_Started(InputAction.CallbackContext _)
        {
            if (InGame) OnJumpAction?.Invoke();
        }

        private void InteractAction_Started(InputAction.CallbackContext _)
        {
            if (InGame) OnInteractAction?.Invoke();
        }
    }
}
