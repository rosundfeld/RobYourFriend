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
        [Tooltip("O dono anda mais rápido que o ladrão, mas corre menos.")]
        [Min(0f)] public float ownerWalkSpeed = 4.5f;
        [Min(0f)] public float ownerSprintSpeed = 5.5f;

        [Header("Agachar (Ctrl)")]
        [Range(0.1f, 1f)] public float crouchSpeed = 0.5f;

        [Header("Fôlego (só ladrões)")]
        [Min(0.5f)] public float staminaSeconds = 5f;
        [Min(0.5f)] public float staminaRecoverSeconds = 6f;
        [Tooltip("Fração que precisa recuperar para voltar a correr depois de esgotar.")]
        [Range(0f, 1f)] public float staminaResume = 0.3f;

        [Tooltip("Altura do pulo em metros.")]
        [Min(0f)] public float jumpHeight = 1f;
        [Tooltip("Aceleração vertical (negativa). Mais negativa = queda mais seca.")]
        [Range(-50f, -5f)] public float gravity = -20f;

        [Header("Velocidade carregando objeto (fração)")]
        [Range(0.1f, 1f)] public float mediumCarrySpeed = 0.8f;
        [Tooltip("Objeto grande sozinho: só arrasta.")]
        [Range(0.1f, 1f)] public float dragCarrySpeed = 0.3f;
        [Tooltip("Objeto grande em dupla.")]
        [Range(0.1f, 1f)] public float duoCarrySpeed = 0.6f;

        [Header("Câmera")]
        [Range(0.01f, 1f)] public float lookSensitivity = 0.1f;
        [Tooltip("Limite, em graus, para olhar para cima e para baixo.")]
        [Range(30f, 89f)] public float maxPitch = 85f;

        [Header("Interação")]
        [Tooltip("Alcance para pegar objetos, em metros.")]
        [Min(0.5f)] public float interactDistance = 2f;
        [Tooltip("Folga que o servidor aceita no alcance, para compensar o ping.")]
        [Min(0f)] public float serverReachTolerance = 1f;

        [Header("Manipulação: força (o peso vem da massa do objeto)")]
        [Tooltip("Rigidez da mola, em N/m. Maior: acompanha mais justo.")]
        [Min(1f)] public float holdStiffness = 400f;
        [Tooltip("1 não oscila; menor balança mais.")]
        [Range(0.2f, 1.5f)] public float holdDamping = 0.75f;
        [Tooltip("Força máxima, em newtons. Peso acima disso (massa x 9,81) não sai do chão.")]
        [Min(1f)] public float holdMaxForce = 300f;
        [Tooltip("Limite de resposta, para objetos leves não vibrarem.")]
        [Range(5f, 30f)] public float holdMaxFrequency = 22f;
        [Min(1f)] public float holdMaxSpeed = 10f;
        [Min(0.1f)] public float holdAngularStiffness = 8f;
        [Min(0.1f)] public float holdMaxTorque = 30f;
        [Tooltip("Metros de atraso a partir dos quais o objeto pode escapar.")]
        [Min(0.3f)] public float holdBreakDistance = 1.5f;
        [Min(0f)] public float holdBreakSeconds = 0.35f;

        [Header("Manipulação: distância e rotação")]
        [Tooltip("Somado ao raio do objeto.")]
        [Min(0.2f)] public float holdMinDistance = 0.7f;
        [Min(0.5f)] public float holdMaxDistance = 3f;
        [Min(0.05f)] public float holdScrollStep = 0.25f;
        [Tooltip("Graus por pixel do mouse segurando R.")]
        [Min(0.01f)] public float holdRotateSensitivity = 0.3f;

        [Header("Arremesso")]
        [Tooltip("Segundos até a carga máxima.")]
        [Min(0.1f)] public float throwChargeSeconds = 1f;
        public AnimationCurve throwChargeCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
        [Tooltip("Impulso no toque rápido, em N.s. Velocidade = impulso / massa.")]
        [Min(0f)] public float throwMinImpulse = 6f;
        [Min(0f)] public float throwMaxImpulse = 32f;
        [Min(1f)] public float throwMaxSpeed = 16f;
        [Tooltip("Quanto do embalo atual do objeto soma ao arremesso, em m/s.")]
        [Min(0f)] public float throwMaxInheritedSpeed = 4f;
        [Tooltip("Massa a partir da qual a tela avisa que é pesado.")]
        [Min(0f)] public float heavyMass = 10f;
    }
}
