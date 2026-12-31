using UnityEngine;

namespace RobYourFriend
{
    /// <summary>Números da partida: meta e depósito do saque.</summary>
    [CreateAssetMenu(fileName = "MatchSettings", menuName = "Rob your Friend/Match Settings")]
    public class MatchSettingsSO : ScriptableObject
    {
        [Header("Noites")]
        [Min(1)] public int nights = 3;
        [Tooltip("Antes de cada noite: ladrões parados no ponto de nascimento.")]
        [Min(0f)] public float preparationSeconds = 20f;
        [Min(1f)] public float nightSeconds = 420f;
        [Tooltip("Placar entre uma noite e outra.")]
        [Min(0f)] public float resultsSeconds = 10f;

        [Header("Saque")]
        [Tooltip("Total depositado na Kombi, em reais, para os ladrões vencerem.")]
        [Min(1)] public int lootGoal = 5000;
        [Tooltip("Segundos solto dentro da zona até contar.")]
        [Min(0f)] public float depositSeconds = 1f;

        [Header("Fuga")]
        [Tooltip("Saque entregue na noite, sem bônus, que libera a fuga na Kombi.")]
        [Min(0)] public int escapeUnlockLoot = 1200;
        [Tooltip("Reais somados ao saque por ladrão que escapa dentro da Kombi.")]
        [Min(0)] public int escapeBonus = 200;

        [Header("Loja")]
        [Min(0f)] public float shopSeconds = 35f;
        [Tooltip("Caixa por noite (GDD 11). Ladrões: base + fração do roubado.")]
        [Min(0)] public int thiefBaseIncome = 200;
        [Range(0f, 1f)] public float thiefStolenShare = 0.35f;
        [Tooltip("Dono: base + fração do que sobrou + seguro sobre o roubado + prêmio por ladrão preso.")]
        [Min(0)] public int ownerBaseIncome = 300;
        [Range(0f, 1f)] public float ownerSavedShare = 0.15f;
        [Range(0f, 1f)] public float ownerInsuranceShare = 0.05f;
        [Min(0)] public int captureReward = 50;
        [Tooltip("Para quem está atrás do ritmo da meta.")]
        [Min(0)] public int catchUpBonus = 150;
        [Tooltip("Colher de sopa (ladrões): vale uma noite, para o primeiro preso que cavar.")]
        [Min(0)] public int spoonCost = 250;
        [Min(1f)] public float spoonDigMultiplier = 2f;
        [Tooltip("Cadeado reforçado (dono): vale a partida.")]
        [Min(0)] public int padlockCost = 250;
        [Min(0f)] public float padlockRescueSeconds = 7f;
        [Tooltip("Sino no barbante (dono): fica a partida inteira onde for posto.")]
        public Bell bellPrefab;
        [Tooltip("Balde ensaboado (dono): a poça fica a partida inteira e derruba quem correr.")]
        public Bell soapPrefab;
        [Min(0)] public int soapCost = 150;
        [Min(1)] public int maxSoaps = 2;
        [Tooltip("Balde que o dono pega e arremessa.")]
        public GrabbableObject bucketPrefab;
        [Tooltip("Raio da área ensaboada; o desenho acompanha.")]
        [Min(0.5f)] public float soapRadius = 2.5f;
        [Tooltip("Quanto abaixo do impacto procurar chão.")]
        [Min(0.1f)] public float groundDetectionDistance = 3f;
        [Tooltip("Segundos caído ao escorregar.")]
        [Min(0.1f)] public float slipDuration = 2f;
        public LayerMask groundLayer = ~0;
        [Min(0f)] public float soapSlipImpulse = 4f;
        [Min(0)] public int bellCost = 100;
        [Min(0)] public int maxBells = 4;
        [Tooltip("Metros à frente do dono onde o sino é posto.")]
        [Min(0f)] public float bellPlaceDistance = 1.2f;

        [Tooltip("Cachorro de guarda (dono): um por partida. Comportamento ajustado no prefab.")]
        public GuardDog dogPrefab;
        [Min(0)] public int dogCost = 350;

        [Tooltip("Galinha de borracha (ladrões): grita ao bater; chega junto dos ladrões na noite seguinte.")]
        public GrabbableObject rubberChickenPrefab;
        [Min(0)] public int rubberChickenCost = 100;
        [Min(0)] public int maxRubberChickens = 2;
        [Tooltip("Carrinho de mão (ladrões): leva o objeto grande sozinho, fazendo barulho. Vale a partida.")]
        public int cartCost = 400;
        public GameObject cartPrefab;

        [Header("Cesta na Kombi")]
        [Tooltip("Em ordem crescente de distância. Vale a maior distância ultrapassada.")]
        public BasketTier[] basketTiers =
        {
            new() { name = "Bom arremesso", minDistance = 3f, bonus = 0.05f },
            new() { name = "Grande arremesso", minDistance = 8f, bonus = 0.10f },
            new() { name = "Arremesso lendário", minDistance = 15f, bonus = 0.20f },
        };

        /// <summary>Faixa alcançada pela distância, ou -1.</summary>
        public int TierFor(float distance)
        {
            int tier = -1;
            for (int i = 0; i < basketTiers.Length; i++)
                if (distance > basketTiers[i].minDistance) tier = i;
            return tier;
        }
    }

    [System.Serializable]
    public struct BasketTier
    {
        public string name;
        [Min(0f)] public float minDistance;
        [Tooltip("0,1 = 10% do valor a mais.")]
        [Range(0f, 1f)] public float bonus;
    }
}
