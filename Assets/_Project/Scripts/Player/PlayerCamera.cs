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

        private float pitch;

        public void Activate() => SetActive(true);
        public void Deactivate() => SetActive(false);

        private void Update()
        {
            if (GameInput.Instance == null) return;

            if (GameInput.Instance.WasReleaseCursorPressed()) SetCursorLocked(false);
            else if (GameInput.Instance.WasCaptureCursorPressed()) SetCursorLocked(true);

            if (Cursor.lockState != CursorLockMode.Locked) return;

            // Delta de mouse já é por quadro: não multiplicar por deltaTime.
            Vector2 look = GameInput.Instance.GetLookDelta() * settings.lookSensitivity;
            body.Rotate(Vector3.up, look.x);
            pitch = Mathf.Clamp(pitch - look.y, -settings.maxPitch, settings.maxPitch);
            transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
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
