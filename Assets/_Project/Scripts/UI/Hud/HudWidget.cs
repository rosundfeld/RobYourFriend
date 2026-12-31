using UnityEngine;

namespace RobYourFriend
{
    /// <summary>
    /// Um pedaço da HUD. O script fica num objeto sempre ativo; o que aparece e some é o painel filho,
    /// cujo desenho e posição se ajustam no prefab.
    /// </summary>
    public abstract class HudWidget : MonoBehaviour
    {
        [Header("Painel")]
        [SerializeField] private GameObject panel;

        protected HudRoot Hud { get; private set; }
        protected static MatchManager Match => MatchManager.Instance != null && MatchManager.Instance.IsSpawned
            ? MatchManager.Instance : null;
        /// <summary>Placar, loja ou fim: a HUD de jogo sai da frente.</summary>
        protected static bool BetweenNights => Match != null
            && Match.Phase is MatchPhase.Results or MatchPhase.Shop or MatchPhase.Finished;

        public virtual void Initialize(HudRoot hud) => Hud = hud;
        public virtual void Bind(Player player) { }
        public virtual void Unbind() { }
        public abstract void Refresh(Player player);

        public void Hide() => Show(false);

        protected void Show(bool visible)
        {
            if (panel != null && panel.activeSelf != visible) panel.SetActive(visible);
        }

        protected static void CountRoles(out int owners, out int thieves)
        {
            owners = thieves = 0;
            foreach (Player other in FindObjectsByType<Player>(FindObjectsSortMode.None))
                if (other.Role == PlayerRole.Owner) owners++;
                else thieves++;
        }

        protected static string Clock(int seconds) => $"{seconds / 60}:{seconds % 60:00}";
    }
}
