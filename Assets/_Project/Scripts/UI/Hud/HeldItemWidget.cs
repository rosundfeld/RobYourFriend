using UnityEngine;
using UnityEngine.UI;

namespace RobYourFriend
{
    /// <summary>Embaixo: o objeto nas mãos, quanto vale e os comandos que servem para ele.</summary>
    public class HeldItemWidget : HudWidget
    {
        [Header("Elementos")]
        [SerializeField] private Text titleText;
        [SerializeField] private Text controlsText;

        public override void Refresh(Player player)
        {
            GrabbableObject held = player.Interaction.HeldObject;
            bool visible = held != null && !BetweenNights;
            Show(visible);
            if (!visible) return;

            bool large = held.Size == LootSize.Large;
            bool heavy = large || held.Mass >= player.Interaction.Settings.heavyMass;
            string value = held.Value > 0 ? $"R$ {held.Value}" : "OBJETO";
            titleText.text = heavy ? $"{value}  ·  PESADO" : value;
            controlsText.text = !large ? "[Segure clique] arremessar   [R] girar   [Roda] distância   [E] soltar"
                : held.IsHelped ? "Em dupla! Andem juntos   [E] soltar"
                : "Arrastando: chame outro ladrão   [E] soltar";
        }
    }
}
