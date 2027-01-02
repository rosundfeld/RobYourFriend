using UnityEngine;
using UnityEngine.UI;

namespace RobYourFriend
{
    /// <summary>O que está acontecendo com o jogador: nocaute, carregado, preso, polícia e preparação.</summary>
    public class AlertWidget : HudWidget
    {
        [Header("Elementos")]
        [SerializeField] private Image background;
        [SerializeField] private Text titleText;
        [SerializeField] private Text timerText;
        [SerializeField] private Text hintText;
        [SerializeField] private HudBar bar;

        [Header("Ajuste")]
        [SerializeField] private Color normalColor = new(0.02f, 0.02f, 0.03f, 0.94f);
        [SerializeField] private Color dangerColor = new(0.45f, 0.02f, 0.02f, 0.96f);

        private int lastBeep;

        public override void Refresh(Player player)
        {
            PlayerStun stun = player.Stun;
            MatchManager match = Match;
            float struggle = player.Carry.StruggleNormalized > 0f ? player.Carry.StruggleNormalized : -1f;

            if (BetweenNights) Hide();
            else if (stun.IsInPoliceCustody) Present("A POLÍCIA TE LEVOU", "Você volta na próxima noite", danger: true);
            else if (stun.Condition == PlayerCondition.Carried)
                Present("ESTÃO TE CARREGANDO!", "Alterne A e D para escapar", progress: Mathf.Max(0f, struggle), danger: true);
            else if (stun.Condition == PlayerCondition.KnockedOut) Present("NOCAUTEADO", "Aguente firme", progress: struggle);
            else if (stun.Condition == PlayerCondition.GettingUp) Present("LEVANTANDO...", string.Empty);
            else if (stun.IsImprisoned) Prison(player);
            // Controles, nunca soluções (GDD).
            else if (match != null && match.Phase == MatchPhase.Preparation && player.Role == PlayerRole.Thief)
                Present("A PORTEIRA JÁ VAI ABRIR", "Shift corre · Ctrl agacha · F empurra · segure V para o rádio");
            else if (match != null && match.Phase == MatchPhase.Preparation)
                Present("PREPARE-SE", "Shift corre · Ctrl agacha · F empurra · 1 pá · 2 espingarda");
            else Hide();
        }

        private void Prison(Player player)
        {
            float left = player.Stun.PoliceSecondsLeft;
            if (left < 0f)
            {
                Present("PRESO", string.Empty);
                return;
            }

            CombatSettingsSO combat = player.Stun.Settings;
            int seconds = Mathf.CeilToInt(left);
            bool warning = left <= combat.policeWarningSeconds;
            Present(warning ? "! A POLÍCIA ESTÁ CHEGANDO !" : "PRESO · POLÍCIA A CAMINHO", string.Empty, Clock(seconds), danger: warning);
            if (!warning || seconds == lastBeep) return;

            lastBeep = seconds;
            Sfx.Play(SfxKind.Ready, player.Interaction.ViewPoint.position, 1f);
        }

        private void Present(string title, string hint, string timer = null, float progress = -1f, bool danger = false)
        {
            Show(true);
            background.color = danger ? dangerColor : normalColor;
            titleText.text = title;
            hintText.text = hint;
            hintText.gameObject.SetActive(hint.Length > 0);
            timerText.gameObject.SetActive(timer != null);
            if (timer != null) timerText.text = timer;
            bar.SetOrHide(progress);
        }
    }
}
