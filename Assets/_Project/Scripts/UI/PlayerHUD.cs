using UnityEngine;
using UnityEngine.UI;

namespace RobYourFriend
{
    /// <summary>Texto com papel, Zonzeira e debate do jogador local.</summary>
    public class PlayerHUD : MonoBehaviour
    {
        [Header("Referências")]
        [SerializeField] private Text statusText;
        [SerializeField] private Cell cell;
        [SerializeField] private Kombi kombi;

        private Player localPlayer;

        private void Awake()
        {
            Player.OnLocalPlayerSpawned += Player_OnLocalPlayerSpawned;
            Player.OnLocalPlayerDespawned += Player_OnLocalPlayerDespawned;
            statusText.text = string.Empty;
            // Com o corte padrão, a dica da cela empurrava a linha do vencedor para fora.
            statusText.verticalOverflow = VerticalWrapMode.Overflow;
            statusText.alignment = TextAnchor.LowerCenter;
        }

        private void OnDestroy()
        {
            Player.OnLocalPlayerSpawned -= Player_OnLocalPlayerSpawned;
            Player.OnLocalPlayerDespawned -= Player_OnLocalPlayerDespawned;
        }

        private void Update()
        {
            if (localPlayer == null) return;

            statusText.text = localPlayer.Role == PlayerRole.Owner ? OwnerStatus() : ThiefStatus();
            if (cell != null && cell.IsSpawned) statusText.text += CellText();
            if (kombi != null && kombi.IsSpawned) statusText.text += LootText();
            if (MatchManager.Instance != null) statusText.text += MatchText(MatchManager.Instance);
        }

        private string OwnerStatus() => localPlayer.Carry.IsCarrying
            ? "DONO: E larga o ladrão" : "DONO: esquerdo joga o chinelo, direito vassourada";

        // O dono só vê o total no fim da noite (GDD M8).
        private string LootText()
        {
            bool hidden = localPlayer.Role == PlayerRole.Owner && MatchManager.Instance != null
                          && MatchManager.Instance.Phase is not (MatchPhase.Results or MatchPhase.Finished);
            return hidden ? string.Empty : $"\nSaque R$ {kombi.Total} / {kombi.Goal}";
        }

        private string MatchText(MatchManager match)
        {
            string clock = $"{match.SecondsLeft / 60}:{match.SecondsLeft % 60:00}";
            string round = $"Noite {match.Night}/{match.Nights}";
            return match.Phase switch
            {
                MatchPhase.Preparation => $"\n{round}: preparação {clock}",
                MatchPhase.Night => $"\n{round}: {clock} até amanhecer",
                MatchPhase.Results => $"\nAmanheceu! Próxima noite em {clock}",
                MatchPhase.Finished => "\n" + (match.ThievesWon
                    ? "OS LADRÕES VENCERAM! Meta de saque batida"
                    : $"O DONO VENCEU! As {match.Nights} noites acabaram antes da meta") + StartHint(match),
                _ => StartHint(match),
            };
        }

        private static string StartHint(MatchManager match) =>
            match.IsServer ? "\nEnter começa a partida (precisa de dono e ladrão)" : string.Empty;

        private string CellText()
        {
            if (cell.TryGetComponent(out CellEscape escape))
            {
                string escaping = EscapeText(escape);
                if (escaping != null) return escaping;
            }
            if (cell.IsUsedBy(localPlayer))
                return $"\n{(localPlayer.Role == PlayerRole.Owner ? "Trancando" : "Resgatando")} {cell.Progress:P0}";
            if (cell.CanUse(localPlayer))
                return localPlayer.Role == PlayerRole.Owner ? "\nSegure E na porta para trancar" : "\nSegure E na porta da cela para resgatar";
            return string.Empty;
        }

        private string EscapeText(CellEscape escape)
        {
            switch (escape.ActivityOf(localPlayer))
            {
                case EscapeActivity.Digging:
                    return $"\nCavando {escape.Dig:P0}: clique no ritmo {(escape.IsBeatNow ? "● AGORA" : "○")}  (E para parar)";
                case EscapeActivity.Fishing:
                    return escape.IsHooked
                        ? $"\nPuxe devagar para baixo: {escape.Pull:P0}  (E para parar)"
                        : "\nEncaixe o gancho na argola, em cima da chave  (E para parar)";
                case EscapeActivity.Filling:
                    return $"\nTapando o buraco {escape.Fill:P0}";
            }

            if (localPlayer.Stun.IsImprisoned)
                return escape.Dig >= 1f ? "\nBuraco aberto: E nele para sair" : $"\nE no buraco cava ({escape.Dig:P0}), E no cabo pesca a chave";
            return escape.CanFill(localPlayer) ? "\nSegure E no monte de terra para tapar o buraco" : null;
        }

        private string ThiefStatus() => localPlayer.Stun.Condition switch
        {
            PlayerCondition.Normal when localPlayer.Stun.IsImprisoned => "PRESO! Espere um resgate ou fuja",
            PlayerCondition.KnockedOut => "NOCAUTEADO" + StruggleText(),
            PlayerCondition.Carried => "CARREGADO! Alterne A e D para escapar" + StruggleText(),
            PlayerCondition.GettingUp => "Levantando...",
            _ => $"LADRÃO  |  Zonzeira {localPlayer.Stun.DizzinessNormalized:P0}",
        };

        private string StruggleText() => localPlayer.Carry.StruggleNormalized > 0f
            ? $"\nFuga {localPlayer.Carry.StruggleNormalized:P0}" : string.Empty;

        private void Player_OnLocalPlayerSpawned(Player player) => localPlayer = player;

        private void Player_OnLocalPlayerDespawned()
        {
            localPlayer = null;
            if (statusText != null) statusText.text = string.Empty;
        }
    }
}
