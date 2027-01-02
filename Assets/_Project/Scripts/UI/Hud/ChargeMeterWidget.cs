using UnityEngine;
using UnityEngine.UI;

namespace RobYourFriend
{
    /// <summary>Força do arremesso ou da pá. Só aparece enquanto o botão está carregando.</summary>
    public class ChargeMeterWidget : HudWidget
    {
        [Header("Elementos")]
        [SerializeField] private Text label;
        [SerializeField] private HudBar bar;
        [SerializeField] private Image fill;

        [Header("Ajuste")]
        [SerializeField] private Color chargingColor = Color.white;
        [SerializeField] private Color readyColor = new(0.35f, 0.9f, 0.4f);

        private PlayerGrabber grabber;
        private Shovel shovel;
        private PlayerMovement movement;

        public override void Bind(Player player)
        {
            grabber = player.GetComponent<PlayerGrabber>();
            shovel = player.GetComponent<Shovel>();
            movement = player.GetComponent<PlayerMovement>();
        }

        public override void Refresh(Player player)
        {
            bool swinging = shovel != null && shovel.IsCharging;
            bool throwing = grabber != null && grabber.IsCharging;
            // Sem nada carregando, a mesma barra mostra o fôlego do ladrão.
            bool tired = !swinging && !throwing && player.Role == PlayerRole.Thief
                && movement != null && movement.Stamina < 0.99f;
            Show(swinging || throwing || tired);
            if (tired)
            {
                label.text = movement.IsExhausted ? "SEM FÔLEGO" : "FÔLEGO";
                label.color = chargingColor;
                fill.color = chargingColor;
                bar.Set(movement.Stamina);
                return;
            }
            if (!swinging && !throwing) return;

            float charge = swinging ? shovel.Charge : grabber.Charge;
            bool ready = charge >= 1f;
            // Arredonda para baixo: 100% só com a carga mesmo completa.
            int percent = Mathf.FloorToInt(charge * 100f);
            label.text = swinging
                ? ready ? "PRONTO! SOLTE PARA NOCAUTEAR" : $"PÁ {percent}%  ·  incompleta só empurra"
                : ready ? "FORÇA MÁXIMA! SOLTE" : $"FORÇA {percent}%";
            label.color = ready ? readyColor : chargingColor;
            fill.color = label.color;
            bar.Set(charge);
        }
    }
}
