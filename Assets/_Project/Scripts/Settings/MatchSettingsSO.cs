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
        [Min(0f)] public float preparationSeconds = 30f;
        [Min(1f)] public float nightSeconds = 420f;
        [Tooltip("Placar entre uma noite e outra.")]
        [Min(0f)] public float resultsSeconds = 20f;

        [Header("Saque")]
        [Tooltip("Total depositado na Kombi, em reais, para os ladrões vencerem.")]
        [Min(1)] public int lootGoal = 5000;
        [Tooltip("Segundos solto dentro da zona até contar.")]
        [Min(0f)] public float depositSeconds = 1f;
    }
}
