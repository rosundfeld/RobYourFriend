using Unity.Netcode;
using UnityEngine;

namespace RobYourFriend
{
    public enum OwnerTool
    {
        Shovel,
        Shotgun,
    }

    /// <summary>
    /// Os dois equipamentos permanentes do dono (1 pá, 2 Shotgun). Fazem parte do Player: não são objetos
    /// do mundo, então não caem, não são roubados nem depositados. Fica no prefab de todos, só age para o dono.
    /// </summary>
    public class OwnerInventory : NetworkBehaviour
    {
        [Header("Referências")]
        [SerializeField] private Player player;
        [SerializeField] private GameObject shovelView;
        [SerializeField] private GameObject shotgunView;

        private readonly NetworkVariable<OwnerTool> slot = new();

        public OwnerTool Slot => slot.Value;

        /// <summary>Mãos livres e em pé. Nocauteado, carregando ou segurando objeto, a ferramenta some.</summary>
        public bool IsReady => player.Role == PlayerRole.Owner && player.Stun.IsNormal && !player.Carry.IsCarrying
                               && player.Interaction.HeldObject == null && !CellEscape.IsBusy(player);

        public bool IsEquipped(OwnerTool tool) => IsReady && slot.Value == tool;

        public void Equip(OwnerTool tool)
        {
            if (player.Interaction.HeldObject != null) player.Interaction.HeldObject.RequestDrop();
            EquipRpc(tool);
        }

        private void Update()
        {
            if (!IsSpawned) return;

            shovelView.SetActive(IsEquipped(OwnerTool.Shovel));
            shotgunView.SetActive(IsEquipped(OwnerTool.Shotgun));

            if (!IsOwner || player.Role != PlayerRole.Owner || GameInput.Instance == null) return;
            int pressed = GameInput.Instance.GetPressedSlot();
            // Na loja os números só compram: trocar de ferramenta largaria o que está na mão.
            bool shopping = MatchManager.Instance != null && MatchManager.Instance.IsSpawned
                            && MatchManager.Instance.Phase == MatchPhase.Shop;
            if (pressed > 0 && !shopping) Equip((OwnerTool)(pressed - 1));
        }

        [Rpc(SendTo.Server)]
        private void EquipRpc(OwnerTool tool, RpcParams rpcParams = default)
        {
            if (rpcParams.Receive.SenderClientId != OwnerClientId || player.Role != PlayerRole.Owner) return;
            if (tool is OwnerTool.Shovel or OwnerTool.Shotgun) slot.Value = tool;
        }
    }
}
