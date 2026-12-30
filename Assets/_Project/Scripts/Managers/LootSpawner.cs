using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace RobYourFriend
{
    /// <summary>
    /// O servidor cria o saque quando a partida começa. Base para o sorteio de itens do GDD.
    /// </summary>
    public class LootSpawner : MonoBehaviour
    {
        [Header("Saque")]
        [Tooltip("Prefabs usados em rodízio. Todos precisam estar na lista de Network Prefabs.")]
        [SerializeField] private GrabbableObject[] lootPrefabs;
        [SerializeField] private Transform[] spawnPoints;

        private readonly List<GrabbableObject> spawned = new();

        private void Start() => NetworkManager.Singleton.OnServerStarted += SpawnLoot;

        private void OnDestroy()
        {
            if (NetworkManager.Singleton != null) NetworkManager.Singleton.OnServerStarted -= SpawnLoot;
        }

        /// <summary>Servidor: repõe o saque no começo da noite.</summary>
        public void ServerRespawn()
        {
            if (!NetworkManager.Singleton.IsServer) return;

            foreach (GrabbableObject loot in spawned)
                if (loot != null && loot.IsSpawned) loot.NetworkObject.Despawn();
            spawned.Clear();
            SpawnLoot();
        }

        private void SpawnLoot()
        {
            if (lootPrefabs.Length == 0) return;

            for (int i = 0; i < spawnPoints.Length; i++)
            {
                GrabbableObject loot = Instantiate(lootPrefabs[i % lootPrefabs.Length],
                    spawnPoints[i].position, spawnPoints[i].rotation);
                loot.NetworkObject.Spawn(true);
                spawned.Add(loot);
            }
        }
    }
}
