using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace RobYourFriend
{
    /// <summary>
    /// Sinos do dono. A rede leva só posição (xyz) e direção (w); cada tela monta o seu prefab.
    /// O servidor confere a passagem dos ladrões.
    /// </summary>
    public partial class MatchManager
    {
        private readonly NetworkVariable<int> bellStock = new();
        private readonly NetworkList<Vector4> bells = new();

        private readonly List<Bell> bellViews = new();
        private readonly HashSet<(int, ulong)> onBell = new(); // Servidor: quem já está em cima, para tocar uma vez.

        public int BellStock => bellStock.Value;
        public int BellsPlaced => bells.Count;
        public int BellsOwned => BellStock + BellsPlaced;
        public int BellPrice => settings.bellCost;
        public int MaxBells => settings.maxBells;
        /// <summary>Quantas vezes algum sino tocou nesta tela.</summary>
        public int Rings { get; private set; }

        /// <summary>Arma um sino do estoque à frente do dono.</summary>
        public void PlaceBell()
        {
            if (BellStock > 0) PlaceBellRpc();
        }

        private void ServerBuyBell(Player player)
        {
            if (player.Role != PlayerRole.Owner || BellsOwned >= settings.maxBells || ownerCash.Value < settings.bellCost) return;

            ownerCash.Value -= settings.bellCost;
            bellStock.Value++;
        }

        [Rpc(SendTo.Server)]
        private void PlaceBellRpc(RpcParams rpcParams = default)
        {
            if (bellStock.Value <= 0 || Phase is not (MatchPhase.Shop or MatchPhase.Preparation or MatchPhase.Night)) return;
            if (!TryGetSender(rpcParams, out Player player) || player.Role != PlayerRole.Owner) return;
            if (!player.Stun.IsNormal || Van.IsSeated(player)) return;

            Transform owner = player.transform; // Mesma pose do balde.
            Vector3 position = owner.position + owner.forward * settings.bellPlaceDistance;
            if (IsNearDelivery(position)) return;
            bellStock.Value--;
            bells.Add(new Vector4(position.x, position.y, position.z, owner.eulerAngles.y));
        }

        private void SyncBells()
        {
            if (bellViews.Count > bells.Count) ClearBells();
            while (bellViews.Count < bells.Count)
            {
                Vector4 pose = bells[bellViews.Count];
                bellViews.Add(Instantiate(settings.bellPrefab, pose, Quaternion.Euler(0f, pose.w, 0f)));
            }
        }

        private void ClearBells()
        {
            foreach (Bell bell in bellViews)
                if (bell != null) Destroy(bell.gameObject);
            bellViews.Clear();
        }

        private void ServerResetBells()
        {
            bellStock.Value = 0;
            bells.Clear();
            onBell.Clear();
        }

        private void ServerCheckBells()
        {
            foreach (NetworkObject playerObject in NetworkManager.SpawnManager.PlayerObjects)
            {
                if (!playerObject.TryGetComponent(out Player player) || player.Role != PlayerRole.Thief) continue;
                // Só quem anda dispara: carregado, caído ou dentro da Kombi não.
                bool walking = player.Stun.IsNormal && !player.IsCrouching && !Van.IsSeated(player);
                Vector3 shin = player.transform.position + Vector3.up * 0.3f;
                for (int i = 0; i < bellViews.Count; i++)
                {
                    var key = (i, player.NetworkObjectId);
                    if (!walking || !bellViews[i].Contains(shin)) onBell.Remove(key);
                    else if (onBell.Add(key)) RingRpc(i);
                }
            }
        }

        [Rpc(SendTo.Everyone)]
        private void RingRpc(int index)
        {
            SyncBells();
            if (index >= bellViews.Count) return;

            Rings++;
            bellViews[index].Ring();
        }
    }
}
