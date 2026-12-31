using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace RobYourFriend
{
    /// <summary>
    /// Loja entre as noites (GDD 11 e 12). Caixas separadas do saque, um item por lado.
    /// Só o servidor paga e vende.
    /// </summary>
    public partial class MatchManager
    {
        private const ulong NoPlayer = ulong.MaxValue;

        private readonly NetworkVariable<int> thiefCash = new();
        private readonly NetworkVariable<int> ownerCash = new();
        private readonly NetworkVariable<bool> spoon = new();
        private readonly NetworkVariable<bool> padlock = new();

        private readonly HashSet<ulong> captured = new(); // Servidor: presos nesta noite, sem repetir.
        private ulong spoonUser = NoPlayer; // Servidor.

        public bool HasSpoon => spoon.Value;
        public bool HasPadlock => padlock.Value;
        public int CashFor(PlayerRole role) => role == PlayerRole.Owner ? ownerCash.Value : thiefCash.Value;
        public int PriceFor(PlayerRole role) => role == PlayerRole.Owner ? settings.padlockCost : settings.spoonCost;
        public float RescueSeconds(float normal) => padlock.Value ? settings.padlockRescueSeconds : normal;

        /// <summary>Servidor: a colher é gasta por quem cavar primeiro e vale para essa pessoa até o fim da noite.</summary>
        public float ServerDigSpeed(Player digger)
        {
            if (spoon.Value)
            {
                spoon.Value = false;
                spoonUser = digger.NetworkObjectId;
            }
            return spoonUser == digger.NetworkObjectId ? settings.spoonDigMultiplier : 1f;
        }

        /// <summary>Compra o item do próprio lado.</summary>
        public void Buy() => BuyRpc();

        private void UpdateShopInput()
        {
            if (Phase == MatchPhase.Shop && GameInput.Instance != null && GameInput.Instance.GetPressedSlot() == 1) Buy();
        }

        [Rpc(SendTo.Server)]
        private void BuyRpc(RpcParams rpcParams = default)
        {
            if (Phase != MatchPhase.Shop) return;
            if (!NetworkManager.ConnectedClients.TryGetValue(rpcParams.Receive.SenderClientId, out NetworkClient buyer)) return;
            if (buyer.PlayerObject == null || !buyer.PlayerObject.TryGetComponent(out Player player)) return;

            bool isOwner = player.Role == PlayerRole.Owner;
            NetworkVariable<int> cash = isOwner ? ownerCash : thiefCash;
            NetworkVariable<bool> item = isOwner ? padlock : spoon;
            int price = PriceFor(player.Role);
            if (item.Value || cash.Value < price) return;

            cash.Value -= price;
            item.Value = true;
        }

        private void ServerResetShop()
        {
            thiefCash.Value = ownerCash.Value = 0;
            spoon.Value = padlock.Value = false;
            spoonUser = NoPlayer;
        }

        private void ServerTrackCaptures()
        {
            foreach (NetworkObject playerObject in NetworkManager.SpawnManager.PlayerObjects)
                if (playerObject.TryGetComponent(out Player player) && player.Role == PlayerRole.Thief && player.Stun.IsImprisoned)
                    captured.Add(player.NetworkObjectId);
        }

        // Fim de uma noite que não encerrou a partida.
        private void ServerPayNight()
        {
            // Consumível dura uma noite.
            spoon.Value = false;
            spoonUser = NoPlayer;

            int stolen = kombi.StolenTonight;
            int saved = Mathf.Max(0, (lootSpawner != null ? lootSpawner.SpawnedValue : 0) - stolen);
            thiefCash.Value += settings.thiefBaseIncome + Mathf.RoundToInt(settings.thiefStolenShare * stolen);
            ownerCash.Value += settings.ownerBaseIncome + settings.captureReward * captured.Count
                + Mathf.RoundToInt(settings.ownerSavedShare * saved + settings.ownerInsuranceShare * stolen);

            // Ritmo da meta: 1/3 depois da noite 1, 2/3 depois da 2. O lado atrás ganha o reforço.
            bool thievesBehind = kombi.Total * settings.nights < settings.lootGoal * night.Value;
            (thievesBehind ? thiefCash : ownerCash).Value += settings.catchUpBonus;
        }
    }
}
