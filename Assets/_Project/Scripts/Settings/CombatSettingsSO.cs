using UnityEngine;

namespace RobYourFriend
{
    /// <summary>Números de Zonzeira, ataques do dono e carregar. Ajustáveis no Inspector.</summary>
    [CreateAssetMenu(fileName = "CombatSettings", menuName = "Rob your Friend/Combat Settings")]
    public class CombatSettingsSO : ScriptableObject
    {
        [Header("Zonzeira")]
        [Min(1f)] public float maxDizziness = 100f;
        [Tooltip("Segundos sem levar golpe até a Zonzeira começar a baixar.")]
        [Min(0f)] public float decayDelay = 3f;
        [Min(0f)] public float decayPerSecond = 15f;

        [Header("Nocaute")]
        [Min(1f)] public float knockOutDuration = 8f;
        [Min(0f)] public float gettingUpDuration = 0.8f;
        [Tooltip("Tempo sem acumular Zonzeira depois de levantar.")]
        [Min(0f)] public float immunityDuration = 6f;
        [Tooltip("Nocaute que ainda resta, no mínimo, ao ser largado.")]
        [Min(0f)] public float minimumAfterDropped = 3f;

        [Header("Chinelo")]
        [Min(0f)] public float slipperDizziness = 60f;
        [Min(1f)] public float slipperThrowSpeed = 16f;
        [Tooltip("Componente para cima do arremesso, para fazer o arco.")]
        [Range(0f, 0.5f)] public float slipperThrowArc = 0.08f;
        [Tooltip("Abaixo desta velocidade o chinelo não machuca mais.")]
        [Min(0f)] public float slipperMinHitSpeed = 5f;

        [Tooltip("Segundos na zona da Kombi ou na cela trancada até o chinelo voltar para o dono.")]
        [Min(1f)] public float slipperReturnSeconds = 10f;

        [Header("Vassoura")]
        [Min(0f)] public float broomDizziness = 40f;
        [Min(0.5f)] public float broomRange = 2f;
        [Tooltip("Abertura do golpe, em graus, para cada lado.")]
        [Range(10f, 90f)] public float broomHalfAngle = 45f;
        [Min(0.1f)] public float broomCooldown = 1.2f;
        [Min(0f)] public float broomPushSpeed = 6f;

        [Header("Carregar")]
        [Range(0.1f, 1f)] public float ownerCarrySpeed = 0.75f;
        [Range(0.1f, 1f)] public float thiefCarrySpeed = 0.6f;

        [Header("Cela")]
        [Tooltip("Segundos segurando E para o dono trancar.")]
        [Min(0.1f)] public float lockDuration = 1.5f;
        [Tooltip("Segundos segurando E para um ladrão resgatar.")]
        [Min(0.1f)] public float rescueDuration = 4f;
        [Tooltip("Tempo sem acumular Zonzeira depois de sair da cela.")]
        [Min(0f)] public float releaseImmunity = 10f;

        [Header("Fuga solo: colher")]
        [Tooltip("Segundos de trabalho no ritmo para abrir o buraco.")]
        [Min(1f)] public float digSeconds = 60f;
        [Tooltip("Intervalo certo entre um clique e outro.")]
        [Min(0.2f)] public float digBeat = 0.8f;
        [Min(0.05f)] public float digBeatTolerance = 0.2f;
        [Tooltip("Segundos segurando E para o dono desfazer metade do buraco.")]
        [Min(0.1f)] public float fillSeconds = 4f;

        [Header("Fuga solo: chave")]
        [Tooltip("Quanto o gancho anda por pixel do mouse.")]
        [Min(0.0001f)] public float fishAimSensitivity = 0.004f;
        [Tooltip("Distância (0 a 1) em que o gancho pega a argola.")]
        [Range(0.05f, 0.5f)] public float fishHookRadius = 0.15f;
        [Tooltip("Pixels de mouse puxando para baixo até a chave chegar.")]
        [Min(1f)] public float fishPullPixels = 5000f;
        [Tooltip("Pixels em 50 ms acima dos quais é puxão brusco.")]
        [Min(1f)] public float fishJerkPixels = 60f;
        [Min(0f)] public float keyReturnSeconds = 5f;

        [Header("Debater-se")]
        [Tooltip("Segundos alternando A e D no ritmo máximo para escapar.")]
        [Min(1f)] public float struggleSeconds = 15f;
        [Tooltip("Alternâncias por segundo que contam. Apertar mais rápido não acelera.")]
        [Min(1f)] public float strugglesPerSecond = 3f;
    }
}
