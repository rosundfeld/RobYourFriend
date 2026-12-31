using UnityEngine;
using UnityEngine.UI;

namespace RobYourFriend
{
    /// <summary>Canto superior: código da sala e voz; antes de começar, quem já está dentro.</summary>
    public class RoomWidget : HudWidget
    {
        [Header("Elementos")]
        [SerializeField] private Text roomText;
        [SerializeField] private Text rosterText;

        [Header("Ajuste")]
        [SerializeField, Min(0.1f)] private float rosterSeconds = 0.5f;

        private float nextRoster;

        public override void Refresh(Player player)
        {
            MatchManager match = Match;
            bool lobby = match == null || match.Phase is MatchPhase.Waiting or MatchPhase.Finished;
            string code = Hud.Connection != null ? Hud.Connection.RoomCode : string.Empty;
            Show(lobby);

            // O código é ditado aos amigos: grande.
            roomText.text = code.Length == 0 ? "Partida local" : $"SALA <size=28><b>{code}</b></size>\n{Hud.Connection.VoiceStatus}";
            if (!lobby) return;
            if (Time.unscaledTime < nextRoster) return;

            nextRoster = Time.unscaledTime + rosterSeconds;
            CountRoles(out int owners, out int thieves);

            string next = owners == 0 ? "Falta um dono" : thieves == 0 ? "Falta um ladrão"
                : match == null ? string.Empty
                : match.IsServer ? "[Enter] começar a partida" : "Esperando o host começar";
            rosterText.text = $"Dono: {owners}   Ladrões: {thieves}\n{next}";
        }
    }
}
