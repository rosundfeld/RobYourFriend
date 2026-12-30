using UnityEngine;

namespace RobYourFriend
{
    /// <summary>
    /// Câmera em primeira pessoa do dono: o corpo gira no eixo Y, a câmera inclina no eixo X.
    /// </summary>
    public class PlayerCamera : MonoBehaviour
    {
        [Header("Configuração")]
        [SerializeField] private PlayerSettingsSO settings;

        [Header("Referências")]
        [SerializeField] private Transform body;
        [SerializeField] private Camera viewCamera;
        [SerializeField] private AudioListener audioListener;

        private Player player;
        private float pitch;
        private float freeYaw;
        private Transform followTarget;
        private Vector3 standingLocalPosition;

        private void Awake()
        {
            player = body.GetComponent<Player>();
            standingLocalPosition = transform.localPosition;
        }

        /// <summary>Corpo mole: a posição acompanha a cabeça, o olhar continua livre.</summary>
        public void Follow(Transform target) => followTarget = target;

        public void StopFollowing()
        {
            followTarget = null;
            freeYaw = 0f;
            transform.localPosition = standingLocalPosition;
            transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        private void LateUpdate()
        {
            if (followTarget != null) transform.position = followTarget.position + Vector3.up * 0.25f;
        }

        public void Activate() => SetActive(true);
        public void Deactivate() => SetActive(false);

        private void Update()
        {
            if (GameInput.Instance == null) return;

            if (GameInput.Instance.WasReleaseCursorPressed()) SetCursorLocked(false);
            else if (GameInput.Instance.WasCaptureCursorPressed()) SetCursorLocked(true);

            if (Cursor.lockState != CursorLockMode.Locked) return;
            // Pescando, o mouse move o gancho e não a câmera.
            if (CellEscape.Instance != null && CellEscape.Instance.ActivityOf(player) == EscapeActivity.Fishing) return;

            // Delta de mouse já é por quadro: não multiplicar por deltaTime.
            Vector2 look = GameInput.Instance.GetLookDelta() * settings.lookSensitivity;
            if (followTarget == null) body.Rotate(Vector3.up, look.x);
            else freeYaw += look.x;
            pitch = Mathf.Clamp(pitch - look.y, -settings.maxPitch, settings.maxPitch);
            transform.localRotation = Quaternion.Euler(pitch, freeYaw, 0f);
        }

        private void SetActive(bool active)
        {
            enabled = active;
            viewCamera.enabled = active;
            audioListener.enabled = active;
            SetCursorLocked(active);
        }

        private static void SetCursorLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
