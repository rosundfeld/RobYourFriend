using UnityEngine;
using UnityEngine.UI;

namespace RobYourFriend
{
    /// <summary>Canto do dono: pá, Shotgun, sinos, munição e recarga.</summary>
    public class EquipmentWidget : HudWidget
    {
        [Header("Espaços")]
        [SerializeField] private Image shovelSlot;
        [SerializeField] private Text shovelText;
        [SerializeField] private Image shotgunSlot;
        [SerializeField] private Text shotgunText;
        [SerializeField] private Image bellSlot;
        [SerializeField] private Text bellText;

        [Header("Estado")]
        [SerializeField] private Text stateText;
        [SerializeField] private HudBar reloadBar;

        [Header("Ajuste")]
        [SerializeField] private Color idleColor = new(0.02f, 0.02f, 0.03f, 0.9f);
        [SerializeField] private Color selectedColor = new(0.75f, 0.55f, 0.05f, 0.95f);

        private OwnerInventory inventory;
        private Shotgun shotgun;

        public override void Bind(Player player)
        {
            inventory = player.GetComponent<OwnerInventory>();
            shotgun = player.GetComponent<Shotgun>();
        }

        public override void Refresh(Player player)
        {
            bool visible = player.Role == PlayerRole.Owner && inventory != null && !BetweenNights;
            Show(visible);
            if (!visible) return;

            bool isShotgun = inventory.Slot == OwnerTool.Shotgun;
            Slot(shovelSlot, shovelText, !isShotgun, "1  PÁ");
            Slot(shotgunSlot, shotgunText, isShotgun, shotgun.IsLoaded ? "2  SHOTGUN ●" : "2  SHOTGUN ○");

            int bells = Match != null ? Match.BellStock : 0;
            int soaps = Match != null ? Match.SoapStock : 0;
            bellSlot.gameObject.SetActive(bells + soaps > 0);
            bellText.text = bells > 0 && soaps > 0 ? $"3 SINO ×{bells}\n4 BALDE ×{soaps}"
                : bells > 0 ? $"3  SINO ×{bells}" : $"4  BALDE ×{soaps}";

            reloadBar.SetOrHide(inventory.IsReady && isShotgun && shotgun.IsReloading ? shotgun.ReloadProgress : -1f);
            stateText.text = !inventory.IsReady ? "Mãos ocupadas"
                : !isShotgun ? "[Segure clique] golpe"
                : shotgun.IsReloading ? "RECARREGANDO..."
                : shotgun.IsLoaded ? "[Clique] atira" : "SEM BALA: [R] recarrega";
        }

        private void Slot(Image slot, Text text, bool selected, string label)
        {
            slot.color = selected ? selectedColor : idleColor;
            // Marca também no texto: a seleção não pode depender só da cor.
            text.text = selected ? $"▶ {label}" : label;
        }
    }
}
