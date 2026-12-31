using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace RobYourFriend
{
    /// <summary>
    /// Canto inferior: para o dono, pá, Shotgun, armadilhas e recarga;
    /// para o ladrão, fôlego, walkie-talkie e o que a equipe comprou.
    /// </summary>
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
        private PlayerMovement movement;

        public override void Bind(Player player)
        {
            inventory = player.GetComponent<OwnerInventory>();
            shotgun = player.GetComponent<Shotgun>();
            movement = player.GetComponent<PlayerMovement>();
        }

        public override void Refresh(Player player)
        {
            // Na Kombi o painel do veículo ocupa o mesmo canto.
            bool visible = inventory != null && !BetweenNights && !Van.IsSeated(player);
            Show(visible);
            if (!visible) return;
            if (player.Role == PlayerRole.Thief)
            {
                Thief();
                return;
            }

            bool isShotgun = inventory.Slot == OwnerTool.Shotgun;
            Slot(shovelSlot, shovelText, !isShotgun, "1  PÁ");
            Slot(shotgunSlot, shotgunText, isShotgun, shotgun.IsLoaded ? "2  SHOTGUN ●" : "2  SHOTGUN ○");

            int bells = Match != null ? Match.BellStock : 0;
            int soaps = Match != null ? Match.SoapStock : 0;
            bool dog = Match != null && Match.HasDogToPost;
            bellSlot.gameObject.SetActive(bells + soaps > 0 || dog);
            var traps = new List<string>(3);
            if (bells > 0) traps.Add($"3 SINO ×{bells}");
            if (soaps > 0) traps.Add($"4 BALDE ×{soaps}");
            if (dog) traps.Add("5 CACHORRO");
            bellText.text = string.Join("\n", traps);

            reloadBar.SetOrHide(inventory.IsReady && isShotgun && shotgun.IsReloading ? shotgun.ReloadProgress : -1f);
            stateText.text = !inventory.IsReady ? "Mãos ocupadas"
                : !isShotgun ? "[Segure clique] golpe"
                : shotgun.IsReloading ? "RECARREGANDO..."
                : shotgun.IsLoaded ? "[Clique] atira" : "SEM BALA: [R] recarrega";
        }

        private void Thief()
        {
            string radio = Hud.Connection != null ? Hud.Connection.RadioState : string.Empty;
            bool onAir = Hud.Connection != null && Hud.Connection.IsRadioOnAir;
            shovelSlot.color = idleColor;
            shovelText.text = movement.IsExhausted ? "SEM FÔLEGO" : $"FÔLEGO {Mathf.RoundToInt(movement.Stamina * 100f)}%";
            shotgunSlot.color = onAir ? selectedColor : idleColor;
            shotgunText.text = radio.Length > 0 ? $"RÁDIO: {radio}" : "RÁDIO: só em sala online";

            bool cart = Match != null && Match.HasCart, spoon = Match != null && Match.HasSpoon;
            bellSlot.gameObject.SetActive(cart || spoon);
            bellText.text = cart && spoon ? "CARRINHO\nCOLHER" : cart ? "CARRINHO" : "COLHER";
            reloadBar.SetOrHide(-1f);
            stateText.text = "[Shift] corre  [Ctrl] agacha  [F] empurra";
        }

        private void Slot(Image slot, Text text, bool selected, string label)
        {
            slot.color = selected ? selectedColor : idleColor;
            // Marca também no texto: a seleção não pode depender só da cor.
            text.text = selected ? $"▶ {label}" : label;
        }
    }
}
