using UnityEngine;

namespace RobYourFriend
{
    /// <summary>Números da partida: meta e depósito do saque.</summary>
    [CreateAssetMenu(fileName = "MatchSettings", menuName = "Rob your Friend/Match Settings")]
    public class MatchSettingsSO : ScriptableObject
    {
        [Header("Saque")]
        [Tooltip("Total depositado na Kombi, em reais, para os ladrões vencerem.")]
        [Min(1)] public int lootGoal = 5000;
        [Tooltip("Segundos solto dentro da zona até contar.")]
        [Min(0f)] public float depositSeconds = 1f;
    }
}
