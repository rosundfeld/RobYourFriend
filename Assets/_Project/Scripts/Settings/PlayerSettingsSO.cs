using UnityEngine;

namespace RobYourFriend
{
    /// <summary>
    /// Números de balanceamento do jogador. O Game Designer ajusta o asset no Inspector,
    /// inclusive com o jogo rodando, sem abrir código nem prefab.
    /// </summary>
    [CreateAssetMenu(fileName = "PlayerSettings", menuName = "Rob your Friend/Player Settings")]
    public class PlayerSettingsSO : ScriptableObject
    {
        [Header("Movimento")]
        [Tooltip("Metros por segundo andando.")]
        [Min(0f)] public float walkSpeed = 4f;
        [Tooltip("Metros por segundo correndo.")]
        [Min(0f)] public float sprintSpeed = 6f;
        [Tooltip("Altura do pulo em metros.")]
        [Min(0f)] public float jumpHeight = 1f;
        [Tooltip("Aceleração vertical (negativa). Mais negativa = queda mais seca.")]
        [Range(-50f, -5f)] public float gravity = -20f;

        [Header("Câmera")]
        [Range(0.01f, 1f)] public float lookSensitivity = 0.1f;
        [Tooltip("Limite, em graus, para olhar para cima e para baixo.")]
        [Range(30f, 89f)] public float maxPitch = 85f;

        [Header("Interação")]
        [Tooltip("Alcance para pegar objetos, em metros.")]
        [Min(0.5f)] public float interactDistance = 2f;
        [Tooltip("Folga que o servidor aceita no alcance, para compensar o ping.")]
        [Min(0f)] public float serverReachTolerance = 1f;
    }
}
