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
                    progress = escape.Dig;
                    return $"CAVANDO: clique no ritmo  {(escape.IsBeatNow ? "● AGORA" : "○ espere")}\n[E] parar";
                case EscapeActivity.Fishing:
                    if (!escape.IsHooked) return "Leve o gancho até a argola da chave\n[E] parar";
                    progress = escape.Pull;
                    return "Puxe devagar para baixo\n[E] parar";
                case EscapeActivity.Filling:
                    progress = escape.Fill;
                    return "Tapando o buraco";
            }

            if (player.Stun.IsImprisoned && escape.Dig >= 1f) return "Buraco aberto!\n[E] no buraco para sair";
            return escape.CanFill(player) ? "[Segure E] no monte de terra: tapar o buraco" : null;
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
            return owner ? "[Segure E] na porta: trancar" : "[Segure E] na porta: resgatar";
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
                if (player.Role == PlayerRole.Thief && EscapeExit.Instance != null
                    && EscapeExit.Instance.IsAtBarrier(player.transform.position))
                    return "A pé ninguém passa: fujam de Kombi";
            }

            GrabbableObject found = grabber != null && player.Interaction.HeldObject == null ? grabber.Aimed : null;
            if (found == null) return null;
            if (found.Value <= 0) return "[E] Pegar";

            string weight = found.Size == LootSize.Large ? " · GRANDE (melhor em dupla)" : string.Empty;
            return $"[E] Pegar  ·  R$ {found.Value}{weight}";
        }
    }
}
