using UnityEngine;
using UnityEngine.UI;

namespace RobYourFriend
{
    /// <summary>Logo abaixo da mira: a ação disponível agora, uma de cada vez, e o progresso dela.</summary>
    public class InteractionPromptWidget : HudWidget
    {
        [Header("Elementos")]
        [SerializeField] private Text promptText;
        [SerializeField] private HudBar bar;

        private PlayerGrabber grabber;

        public override void Bind(Player player) => grabber = player.GetComponent<PlayerGrabber>();

        public override void Refresh(Player player)
        {
            float progress = -1f;
            string prompt = BetweenNights ? null : Escape(player, out progress) ?? CellPrompt(player, out progress) ?? World(player);

            Show(prompt != null);
            if (prompt == null) return;

            promptText.text = prompt;
            bar.SetOrHide(progress);
        }

        private string Escape(Player player, out float progress)
        {
            progress = -1f;
            Cell cell = Hud.Cell;
            if (cell == null || !cell.IsSpawned || !cell.TryGetComponent(out CellEscape escape)) return null;

            switch (escape.ActivityOf(player))
            {
                case EscapeActivity.Digging:
                    return "[E] parar";
                case EscapeActivity.Fishing:
                    if (escape.IsHooked) progress = escape.Pull;
                    return "[E] parar";
                case EscapeActivity.Filling:
                    progress = escape.Fill;
                    return string.Empty;
            }

            if (player.Interaction.TryAim(out RaycastHit hit) && escape.CanTouch(player, hit.collider)) return "[E]";
            return escape.CanFill(player) ? "[Segure E]" : null;
        }

        private string CellPrompt(Player player, out float progress)
        {
            progress = -1f;
            Cell cell = Hud.Cell;
            if (cell == null || !cell.IsSpawned) return null;

            bool owner = player.Role == PlayerRole.Owner;
            if (cell.IsUsedBy(player))
            {
                progress = cell.Progress;
                return owner ? "Trancando..." : "Resgatando...";
            }
            if (!cell.CanUse(player)) return null;
            return "[Segure E]";
        }

        private string World(Player player)
        {
            if (!player.Stun.IsNormal) return null;
            if (player.Carry.IsCarrying) return "[E] Largar o ladrão";

            Van van = Van.Instance;
            if (van != null && van.IsSpawned && !Van.IsSeated(player))
            {
                bool aimed = player.Interaction.TryAim(out RaycastHit hit);
                if (aimed && van.KnockedTarget(player, hit.collider) != null) return "[E] Tirar o ladrão da Kombi";
                if (aimed && van.CanEnter(player) && hit.collider.GetComponentInParent<Van>() != null)
                    return "[E] Entrar na Kombi";
                if (aimed && player.Role == PlayerRole.Thief && !van.IsOpen && Match != null
                    && Match.Phase == MatchPhase.Night && hit.collider.GetComponentInParent<Van>() != null)
                    return $"Fuga bloqueada: falta entregar R$ {Match.EscapeUnlockLoot - Hud.Kombi.StolenTonight}";
            }

            GrabbableObject found = grabber != null && player.Interaction.HeldObject == null ? grabber.Aimed : null;
            if (found == null) return null;
            if (found.Value <= 0) return "[E] Pegar";
            return $"[E] Pegar  ·  R$ {found.Value}";
        }
    }
}
