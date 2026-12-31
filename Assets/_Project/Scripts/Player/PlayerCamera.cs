using UnityEngine;

namespace RobYourFriend
{
    /// <summary>
    /// Câmera em primeira pessoa do dono: o corpo gira no eixo Y, a câmera inclina no eixo X.
    /// </summary>
    public class PlayerCamera : MonoBehaviour
    {
        private const float RiseSeconds = 0.4f;

        [Header("Configuração")]
        [SerializeField] private PlayerSettingsSO settings;

        [Header("Referências")]
        [SerializeField] private Transform body;
        [SerializeField] private Camera viewCamera;
        [SerializeField] private AudioListener audioListener;

        private Player player;
        private PlayerGrabber grabber;
        private float pitch;
        private float freeYaw;
        private Transform followTarget;
        private Vector3 standingLocalPosition;
        private Vector3 lastFollowPosition;
        private Vector3 riseFrom;
        private float riseStart = -10f;
        private Vector3 crouchBlend;

        private void Awake()
        {
            player = body.GetComponent<Player>();
            grabber = body.GetComponent<PlayerGrabber>();
            standingLocalPosition = transform.localPosition;
        }

        /// <summary>Corpo mole: a posição acompanha a cabeça, o olhar continua livre.</summary>
        public void Follow(Transform target) => followTarget = target;

        public void StopFollowing()
        {
            followTarget = null;
            freeYaw = 0f;
            // Sobe suave da cabeça caída até a altura dos olhos.
            riseFrom = transform.parent.InverseTransformPoint(lastFollowPosition);
            riseStart = Time.time;
            transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        /// <summary>Coice: a mira sobe e o jogador que corrija.</summary>
        public void Kick(float degrees)
        {
            pitch = Mathf.Clamp(pitch - degrees, -settings.maxPitch, settings.maxPitch);
            transform.localRotation = Quaternion.Euler(pitch, freeYaw, 0f);
        }

        private void LateUpdate()
        {
            if (followTarget != null)
            {
                lastFollowPosition = transform.position = followTarget.position + Vector3.up * 0.25f;
                return;
            }
            Vector3 eyes = standingLocalPosition;
            if (player.IsCrouching) eyes.y -= 0.6f;
            crouchBlend = Vector3.Lerp(crouchBlend == Vector3.zero ? eyes : crouchBlend, eyes, 12f * Time.deltaTime);
            transform.localPosition = Vector3.Lerp(riseFrom, crouchBlend, (Time.time - riseStart) / RiseSeconds);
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

            // Girando o objeto, o mouse não mexe a câmera.
            if (grabber != null && grabber.IsRotating) return;

            // Sentado, o corpo segue a Kombi: o olhar fica só na câmera.
            bool seated = Van.IsSeated(player);
            if (!seated && followTarget == null && freeYaw != 0f)
            {
                body.Rotate(Vector3.up, freeYaw);
                freeYaw = 0f;
            }

            // Delta de mouse já é por quadro: não multiplicar por deltaTime.
            Vector2 look = GameInput.Instance.GetLookDelta() * settings.lookSensitivity;
            if (followTarget == null && !seated) body.Rotate(Vector3.up, look.x);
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
