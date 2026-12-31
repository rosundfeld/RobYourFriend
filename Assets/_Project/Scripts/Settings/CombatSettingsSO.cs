using UnityEngine;

namespace RobYourFriend
{
    /// <summary>Números de Zonzeira, ataques do dono e carregar. Ajustáveis no Inspector.</summary>
    [CreateAssetMenu(fileName = "CombatSettings", menuName = "Rob your Friend/Combat Settings")]
    public class CombatSettingsSO : ScriptableObject
    {
        [Header("Nocaute (um golpe)")]
        [Min(0.5f)] public float knockOutDuration = 3f;
        [Min(0f)] public float gettingUpDuration = 1f;
        [Tooltip("Tempo sem poder ser nocauteado depois de levantar.")]
        [Min(0f)] public float immunityDuration = 1f;
        [Tooltip("Nocaute que ainda resta, no mínimo, ao ser largado.")]
        [Min(0f)] public float minimumAfterDropped = 3f;

        [Header("Objetos arremessados")]
        [Tooltip("Altura, a partir do pé, acima da qual é cabeça.")]
        [Min(0f)] public float headHeight = 1.4f;
        [Tooltip("Abaixo desta velocidade o impacto não faz nada.")]
        [Min(0f)] public float impactMinSpeed = 3f;
        [Tooltip("Massa (kg) a partir da qual um acerto no corpo também nocauteia.")]
        [Min(0f)] public float bodyKnockoutMass = 5f;
        [Tooltip("Teto de massa no empurrão.")]
        [Min(0.1f)] public float impactMassCap = 8f;
        [Min(0f)] public float impactPushPerMomentum = 0.2f;
        [Min(0f)] public float impactMaxPush = 6f;

        [Tooltip("Velocidade mínima para o arremesso na cabeça nocautear, com qualquer massa.")]
        [Min(0f)] public float headMinSpeed = 1.5f;

        [Header("Pá")]
        [Tooltip("Segundos segurando o botão até a carga completa, a única que nocauteia.")]
        [Min(0.1f)] public float shovelChargeSeconds = 1.5f;
        [Tooltip("Empurrão do golpe incompleto.")]
        [Min(0f)] public float shovelPartialPush = 3f;
        [Tooltip("Preparo, depois de soltar, antes de o golpe valer.")]
        [Min(0f)] public float shovelWindup = 0.05f;
        [Tooltip("Duração da varrida lateral, a janela que acerta.")]
        [Min(0.05f)] public float shovelActive = 0.2f;
        [Min(0.1f)] public float shovelCooldown = 1.2f;
        [Min(0.5f)] public float shovelRange = 2.2f;
        [Tooltip("Abertura do golpe, em graus, para cada lado.")]
        [Range(10f, 90f)] public float shovelHalfAngle = 50f;
        [Min(0f)] public float shovelImpulse = 6f;

        [Header("Shotgun")]
        [Min(0.1f)] public float shotgunReloadSeconds = 3f;
        [Min(1f)] public float shotgunRange = 15f;
        [Tooltip("Dispersão, em graus, para cada lado.")]
        [Range(0f, 20f)] public float shotgunSpread = 4f;
        [Range(1, 20)] public int shotgunPellets = 8;
        [Tooltip("Velocidade dada ao Ragdoll.")]
        [Min(0f)] public float shotgunImpulse = 8f;
        [Tooltip("Graus que a mira sobe no disparo.")]
        [Range(0f, 30f)] public float shotgunRecoilDegrees = 8f;

        [Header("Carregar")]
        [Range(0.1f, 1f)] public float ownerCarrySpeed = 0.75f;
        [Range(0.1f, 1f)] public float thiefCarrySpeed = 0.6f;

        [Header("Empurrão e tapa (F)")]
        [Min(0f)] public float shoveSpeed = 6f;
        [Min(0.1f)] public float shoveCooldown = 1.5f;
        [Tooltip("Quanto cada tapa tira do nocaute de um colega.")]
        [Min(0f)] public float slapSeconds = 1.5f;
        [Min(0.1f)] public float slapCooldown = 0.6f;

        [Header("Puxar o pé (preso, F no dono pela grade)")]
        [Min(0.1f)] public float pullFootSeconds = 1.5f;
        [Min(0f)] public float pullFootCooldown = 20f;

        [Header("Cela")]
        [Tooltip("Segundos segurando E para o dono trancar.")]
        [Min(0.1f)] public float lockDuration = 1.5f;
        [Tooltip("Segundos segurando E para um ladrão resgatar.")]
        [Min(0.1f)] public float rescueDuration = 4f;
        [Tooltip("Tempo sem acumular Zonzeira depois de sair da cela.")]
        [Min(0f)] public float releaseImmunity = 10f;

        [Header("Polícia")]
        [Tooltip("Segundos que o preso tem para sair da cela antes de a polícia chegar.")]
        [Min(1f)] public float policeSeconds = 30f;
        [Tooltip("Prazo quando há um único ladrão na partida: precisa caber a colher.")]
        [Min(1f)] public float soloPoliceSeconds = 75f;
        [Tooltip("A partir daqui o aviso fica vermelho e apita.")]
        [Min(0f)] public float policeWarningSeconds = 10f;

        [Header("Fuga solo: colher")]
        [Tooltip("Segundos de trabalho no ritmo para abrir o buraco.")]
        [Min(1f)] public float digSeconds = 60f;
        [Tooltip("Intervalo certo entre um clique e outro.")]
        [Min(0.2f)] public float digBeat = 0.8f;
        [Min(0.05f)] public float digBeatTolerance = 0.2f;
        [Tooltip("Segundos segurando E para o dono desfazer metade do buraco.")]
        [Min(0.1f)] public float fillSeconds = 4f;

        [Header("Vigília (dono plantado na cela)")]
        [Tooltip("Dono a esta distância da cela, sem ladrão solto por perto: a colher anda mais rápido.")]
        [Min(0f)] public float guardOwnerRadius = 8f;
        [Min(0f)] public float guardThiefRadius = 15f;
        [Min(1f)] public float guardDigMultiplier = 2f;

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
