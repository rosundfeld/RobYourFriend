using UnityEngine;

namespace RobYourFriend
{
    /// <summary>Só aparência: mostra a vassoura no dono e faz o golpe.</summary>
    public class BroomVisual : MonoBehaviour
    {
        [Header("Referências")]
        [SerializeField] private Player player;
        [SerializeField] private OwnerAttack ownerAttack;
        [SerializeField] private GameObject model;

        [Header("Animação")]
        [SerializeField] private float swingDuration = 0.25f;
        [SerializeField] private float swingAngle = 90f;

        private float swingStart = float.NegativeInfinity;

        private void Awake()
        {
            ownerAttack.OnBroomSwing += OwnerAttack_OnBroomSwing;
            player.OnRoleChanged += Player_OnRoleChanged;
            model.SetActive(false);
        }

        private void OnDestroy()
        {
            ownerAttack.OnBroomSwing -= OwnerAttack_OnBroomSwing;
            player.OnRoleChanged -= Player_OnRoleChanged;
        }

        private void Update()
        {
            float progress = (Time.time - swingStart) / swingDuration;
            float angle = progress is >= 0f and <= 1f ? Mathf.Sin(progress * Mathf.PI) * swingAngle : 0f;
            transform.localRotation = Quaternion.Euler(0f, -angle, 0f);
        }

        private void OwnerAttack_OnBroomSwing() => swingStart = Time.time;
        private void Player_OnRoleChanged() => model.SetActive(player.Role == PlayerRole.Owner);
    }
}
