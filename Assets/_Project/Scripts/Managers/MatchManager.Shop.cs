using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace RobYourFriend
{
    /// <summary>
    /// Loja entre as noites (GDD 11 e 12). Caixas separadas do saque, um item de ladrão e quatro do dono.
    /// Só o servidor paga e vende.
    /// </summary>
    public partial class MatchManager
    {
        private const ulong NoPlayer = ulong.MaxValue;

        private readonly NetworkVariable<int> thiefCash = new();
        private readonly NetworkVariable<int> ownerCash = new();
        private readonly NetworkVariable<bool> spoon = new();
        private readonly NetworkVariable<bool> padlock = new();

        private readonly NetworkVariable<int> rubberOrdered = new();
        private readonly NetworkVariable<bool> cart = new();
        private readonly List<GrabbableObject> rubbers = new(); // Servidor.

        public int RubberChickensOrdered => rubberOrdered.Value;
        public int RubberChickenPrice => settings.rubberChickenCost;
        public int MaxRubberChickens => settings.maxRubberChickens;
        public bool HasCart => cart.Value;
        public int CartPrice => settings.cartCost;
        public GameObject CartPrefab => settings.cartPrefab;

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

        /// <summary>Compra um item do próprio lado, pela tecla na loja. Ladrão: 1 colher, 2 galinha de borracha, 3 carrinho.
        /// Dono: 1 cadeado, 2 sino, 3 balde, 4 cachorro.</summary>
        public void Buy(int slot = 1) => BuyRpc(slot);

        private void UpdateShopInput()
        {
            if (GameInput.Instance == null) return;
            int slot = Phase == MatchPhase.Shop ? GameInput.Instance.GetPressedSlot() : 0;
            if (slot > 0) Buy(slot);
            if (Phase == MatchPhase.Shop) return; // Na loja o número só compra: não põe nada no chão junto.
            if (GameInput.Instance.WasPlacePressed()) PlaceBell();
            if (GameInput.Instance.WasPlaceSoapPressed()) PlaceSoap();
            if (GameInput.Instance.WasPlaceDogPressed()) PlaceDog();
        }

        [Rpc(SendTo.Server)]
        private void BuyRpc(int slot, RpcParams rpcParams = default)
        {
            if (Phase != MatchPhase.Shop || !TryGetSender(rpcParams, out Player player)) return;
            if (player.Role == PlayerRole.Thief && slot == 2) ServerBuyRubberChicken();
            if (player.Role == PlayerRole.Thief && slot == 3) ServerBuyCart();
            if (slot == 2) ServerBuyBell(player);
            if (slot == 3) ServerBuySoap(player);
            if (slot == 4) ServerBuyDog(player);
            if (slot != 1) return;

            bool isOwner = player.Role == PlayerRole.Owner;
            NetworkVariable<int> cash = isOwner ? ownerCash : thiefCash;
            NetworkVariable<bool> item = isOwner ? padlock : spoon;
            int price = PriceFor(player.Role);
            if (item.Value || cash.Value < price) return;

            cash.Value -= price;
            item.Value = true;
        }

        private bool TryGetSender(RpcParams rpcParams, out Player player)
        {
            player = null;
            return NetworkManager.ConnectedClients.TryGetValue(rpcParams.Receive.SenderClientId, out NetworkClient sender)
                   && sender.PlayerObject != null && sender.PlayerObject.TryGetComponent(out player);
        }

        private void ServerBuyRubberChicken()
        {
            if (rubberOrdered.Value >= settings.maxRubberChickens || thiefCash.Value < settings.rubberChickenCost) return;

            thiefCash.Value -= settings.rubberChickenCost;
            rubberOrdered.Value++;
        }

        private void ServerBuyCart()
        {
            if (cart.Value || thiefCash.Value < settings.cartCost) return;

            thiefCash.Value -= settings.cartCost;
            cart.Value = true;
        }

        // Começo da noite: as encomendas chegam junto dos ladrões; as da noite anterior somem.
        private void ServerDeliverRubberChickens()
        {
            ServerClearRubberChickens();
            for (int i = 0; i < rubberOrdered.Value && settings.rubberChickenPrefab != null; i++)
            {
                Vector3 near = spawnPoints != null && spawnPoints.Length > 0 ? spawnPoints[0].position : Vector3.zero;
                GrabbableObject rubber = Instantiate(settings.rubberChickenPrefab,
                    near + new Vector3(i * 0.7f, 0.5f, 1.5f), Quaternion.identity);
                rubber.NetworkObject.Spawn(true);
                rubbers.Add(rubber);
            }
            rubberOrdered.Value = 0;
        }

        /// <summary>Atalho de teste: menu do componente, em Play, no host. Uma galinha na frente de cada ladrão.</summary>
        [ContextMenu("Testar galinha de borracha (host)")]
        public void DebugRubberChicken()
        {
            if (!IsServer || settings.rubberChickenPrefab == null) return;

            foreach (NetworkObject playerObject in NetworkManager.SpawnManager.PlayerObjects)
            {
                if (!playerObject.TryGetComponent(out Player player) || player.Role != PlayerRole.Thief) continue;

                GrabbableObject rubber = Instantiate(settings.rubberChickenPrefab,
                    player.transform.position + player.transform.forward * 1.5f + Vector3.up, Quaternion.identity);
                rubber.NetworkObject.Spawn(true);
                rubbers.Add(rubber);
            }
        }

        private void ServerClearRubberChickens()
        {
            foreach (GrabbableObject rubber in rubbers)
                if (rubber != null && rubber.IsSpawned) rubber.NetworkObject.Despawn();
            rubbers.Clear();
        }

        private void ServerResetShop()
        {
            ServerClearRubberChickens();
            rubberOrdered.Value = 0;
            cart.Value = false;
            ServerResetBells();
            ServerResetSoaps();
            ServerResetDog();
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
            bool thievesBehind = kombi.Total * settings.nights < kombi.Goal * night.Value;
            (thievesBehind ? thiefCash : ownerCash).Value += settings.catchUpBonus;
        }
    }
}
