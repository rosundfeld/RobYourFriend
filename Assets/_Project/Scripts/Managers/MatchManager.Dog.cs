using Unity.Netcode;
using UnityEngine;

namespace RobYourFriend
{
    /// <summary>Cachorro de guarda do dono: um por partida, comprado na loja e solto onde deve vigiar.</summary>
    public partial class MatchManager
    {
        private readonly NetworkVariable<bool> dogBought = new();
        private readonly NetworkVariable<bool> dogPosted = new();

        private GuardDog dog; // Servidor.

        public bool HasDog => dogBought.Value;
        public bool HasDogToPost => dogBought.Value && !dogPosted.Value;
        public int DogPrice => settings.dogCost;

        /// <summary>Solta o cachorro à frente do dono; ali passa a ser o posto dele.</summary>
        public void PlaceDog()
        {
            if (HasDogToPost) PlaceDogRpc();
        }

        private void ServerBuyDog(Player player)
        {
            if (player.Role != PlayerRole.Owner || dogBought.Value || ownerCash.Value < settings.dogCost) return;

            ownerCash.Value -= settings.dogCost;
            dogBought.Value = true;
        }

        [Rpc(SendTo.Server)]
        private void PlaceDogRpc(RpcParams rpcParams = default)
        {
            if (!HasDogToPost || Phase is not (MatchPhase.Shop or MatchPhase.Preparation or MatchPhase.Night)) return;
            if (!TryGetSender(rpcParams, out Player player) || player.Role != PlayerRole.Owner) return;
            if (!player.Stun.IsNormal || Van.IsSeated(player)) return;

            Transform owner = player.transform;
            Vector3 position = owner.position + owner.forward * settings.bellPlaceDistance + Vector3.up * 0.5f;
            if (IsNearDelivery(position)) return;
            dog = Instantiate(settings.dogPrefab, position, Quaternion.Euler(0f, owner.eulerAngles.y, 0f));
            dog.NetworkObject.Spawn(true);
            dogPosted.Value = true;
        }

        private void ServerDogGoHome()
        {
            if (dog != null && dog.IsSpawned) dog.ServerReturnHome();
        }

        private void ServerResetDog()
        {
            if (dog != null && dog.IsSpawned) dog.NetworkObject.Despawn();
            dog = null;
            dogBought.Value = dogPosted.Value = false;
        }
    }
}
