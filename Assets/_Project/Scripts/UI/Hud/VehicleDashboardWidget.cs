using UnityEngine;
using UnityEngine.UI;

namespace RobYourFriend
{
    /// <summary>Painel da Kombi: motor, marcha, velocidade, comandos e rumo do portão.</summary>
    public class VehicleDashboardWidget : HudWidget
    {
        [Header("Elementos")]
        [SerializeField] private Text engineText;
        [SerializeField] private HudBar ignitionBar;
        [SerializeField] private Text gearText;
        [SerializeField] private Text speedText;
        [SerializeField] private Text controlsText;
        [SerializeField] private Text routeText;

        public override void Refresh(Player player)
        {
            Van van = Van.Instance;
            int seat = van != null && van.IsSpawned ? van.SeatOf(player) : -1;
            Show(seat >= 0 && !BetweenNights);
            if (seat < 0 || BetweenNights) return;

            bool driver = seat == Van.DriverSeat;
            engineText.text = van.EngineOn ? "MOTOR LIGADO" : van.Ignition > 0f ? "VIRANDO A CHAVE..." : "MOTOR DESLIGADO";
            ignitionBar.SetOrHide(!van.EngineOn && van.Ignition > 0f ? van.Ignition : -1f);
            gearText.text = van.Gear switch
            {
                VanGear.First => "R    N   [1]",
                VanGear.Reverse => "[R]   N    1",
                _ => "R   [N]   1",
            };
            speedText.text = $"{Mathf.RoundToInt(Mathf.Abs(van.Speed) * 3.6f)} km/h";
            controlsText.text = !driver ? van.IsWheelFree ? "[F] assumir o volante   [E] descer" : "Passageiro   [E] descer"
                : !van.EngineOn ? "[Segure F] virar a chave   [E] descer"
                : van.Gear == VanGear.Neutral ? "[1] primeira   [R] ré   [E] descer"
                : "[W] acelera   [S] freia   [A/D] vira   [N] ponto morto";
            routeText.text = Route(player);
        }

        private static string Route(Player player)
        {
            if (EscapeExit.Instance == null) return string.Empty;

            Vector3 to = EscapeExit.Instance.transform.position - player.transform.position;
            float angle = Vector3.SignedAngle(Vector3.ProjectOnPlane(player.Interaction.ViewPoint.forward, Vector3.up),
                Vector3.ProjectOnPlane(to, Vector3.up), Vector3.up);
            string arrow = Mathf.Abs(angle) < 30f ? "▲ em frente" : Mathf.Abs(angle) > 150f ? "▼ atrás"
                : angle > 0f ? "► à direita" : "◄ à esquerda";
            return $"PORTÃO {arrow}  ·  {Mathf.RoundToInt(new Vector2(to.x, to.z).magnitude)} m";
        }
    }
}
