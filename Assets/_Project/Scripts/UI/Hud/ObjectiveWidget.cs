using UnityEngine;
using UnityEngine.UI;

namespace RobYourFriend
{
    /// <summary>Alto da tela: noite, relógio, o que fazer agora e o progresso do saque.</summary>
    public class ObjectiveWidget : HudWidget
    {
        [Header("Elementos")]
        [SerializeField] private Text phaseText;
        [SerializeField] private Text clockText;
        [SerializeField] private Text objectiveText;
        [Tooltip("Só ladrões: quantos colegas estão livres ou presos.")]
        [SerializeField] private Text teamText;
        [SerializeField] private Text lootText;
        [SerializeField] private HudBar lootBar;

        [Header("Ajuste")]
        [SerializeField] private Color clockColor = Color.white;
        [SerializeField] private Color clockUrgentColor = new(1f, 0.35f, 0.3f);
        [SerializeField, Min(0)] private int urgentSeconds = 30;

        public override void Refresh(Player player)
        {
            Show(!BetweenNights);
            if (BetweenNights) return;

            MatchManager match = Match;
            bool owner = player.Role == PlayerRole.Owner;
            bool waiting = match == null || match.Phase == MatchPhase.Waiting;
            string role = owner ? "DONO" : "LADRÃO";

            phaseText.text = waiting ? $"{role} · JOGO LIVRE"
                : match.Phase == MatchPhase.Preparation ? $"{role} · NOITE {match.Night}/{match.Nights} · PREPARAÇÃO"
                : $"{role} · NOITE {match.Night}/{match.Nights}";

            // Com a polícia a caminho vale só o relógio dela.
            bool timed = !waiting && player.Stun.PoliceSecondsLeft < 0f;
            clockText.gameObject.SetActive(timed);
            if (timed)
            {
                bool urgent = match.Phase == MatchPhase.Night && match.SecondsLeft <= urgentSeconds;
                clockText.text = Clock(match.SecondsLeft);
                clockText.color = urgent ? clockUrgentColor : clockColor;
                if (urgent) phaseText.text += "  ·  ÚLTIMOS SEGUNDOS";
            }
            objectiveText.text = Objective(player, match, owner, waiting, Hud.Kombi);

            // O dono só vê o total no fim da noite (GDD M8).
            Kombi kombi = Hud.Kombi;
            string team = owner || waiting ? null : Team();
            teamText.gameObject.SetActive(team != null);
            if (team != null) teamText.text = team;
            bool loot = !owner && !waiting && kombi != null && kombi.IsSpawned;
            lootText.gameObject.SetActive(loot);
            lootBar.gameObject.SetActive(loot);
            if (!loot) return;

            lootText.text = $"SAQUE  R$ {kombi.Total} / {kombi.Goal}";
            lootBar.Set((float)kombi.Total / kombi.Goal);
        }

        private static string Team()
        {
            int free = 0, held = 0;
            foreach (Player other in FindObjectsByType<Player>(FindObjectsSortMode.None))
            {
                if (other.Role != PlayerRole.Thief) continue;
                if (other.Stun.IsImprisoned) held++;
                else free++;
            }
            return held == 0 ? null : $"Livres: {free}  ·  Presos: {held}";
        }

        // Todos presos: o dono também vê a contagem.
        private static string PoliceCountdown()
        {
            foreach (Player other in FindObjectsByType<Player>(FindObjectsSortMode.None))
                if (other.Role == PlayerRole.Thief && other.Stun.PoliceSecondsLeft >= 0f)
                    return $"Polícia em {Clock(Mathf.CeilToInt(other.Stun.PoliceSecondsLeft))}";
            return null;
        }

        private static string Objective(Player player, MatchManager match, bool owner, bool waiting, Kombi kombi)
        {
            if (waiting) return "Explore o sítio enquanto a partida não começa";
            if (match.Phase == MatchPhase.Preparation)
                return owner ? "Prepare a vigia" : "Planejem a invasão";
            if (owner) return PoliceCountdown() ?? "Proteja o sítio e prenda os ladrões";
            if (player.Stun.IsImprisoned) return "Você está preso";
            if (match.EscapeOpen) return "FUGA LIBERADA! Fujam na Kombi ou continuem saqueando";
            return kombi != null && kombi.IsSpawned
                ? $"Fuga bloqueada: entreguem R$ {kombi.StolenTonight} / {match.EscapeUnlockLoot} nesta noite"
                : "Encham a Kombi";
        }
    }
}
