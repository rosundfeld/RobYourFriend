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
        }

        private string OwnerStatus() => localPlayer.Carry.IsCarrying
            ? "DONO: E larga o ladrão" : "DONO: esquerdo joga o chinelo, direito vassourada";

        // O dono não acompanha o total durante a noite (GDD M8).
        private string LootText()
        {
            if (kombi.IsGoalReached) return "\nMETA ATINGIDA! Os ladrões venceram";
            return localPlayer.Role == PlayerRole.Owner ? string.Empty : $"\nSaque R$ {kombi.Total} / {kombi.Goal}";
        }

        private string CellText()
        {
            if (cell.IsUsedBy(localPlayer))
                return $"\n{(localPlayer.Role == PlayerRole.Owner ? "Trancando" : "Resgatando")} {cell.Progress:P0}";
            if (cell.CanUse(localPlayer))
                return localPlayer.Role == PlayerRole.Owner ? "\nSegure E na porta para trancar" : "\nSegure E na porta da cela para resgatar";
            return string.Empty;
        }

        private string ThiefStatus() => localPlayer.Stun.Condition switch
        {
            PlayerCondition.Normal when localPlayer.Stun.IsImprisoned => "PRESO! Espere um resgate",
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
