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
        [Tooltip("Galo de Ouro: nasce só na última noite.")]
        [SerializeField] private GrabbableObject finalNightPrefab;
        [SerializeField] private Transform finalNightPoint;

        [Header("Galinheiro")]
        [Tooltip("Galinhas: saque extra, não contam para liberar a fuga.")]
        [SerializeField] private GrabbableObject chickenPrefab;
        [SerializeField] private Transform[] chickenPoints;

        private readonly List<GrabbableObject> spawned = new();
        private readonly List<GrabbableObject> chickens = new();

        /// <summary>Servidor: quanto o saque desta noite vale ao todo.</summary>
        public int SpawnedValue { get; private set; }

        private void Start() => NetworkManager.Singleton.OnServerStarted += SpawnLoot;

        private void OnDestroy()
        {
            if (NetworkManager.Singleton != null) NetworkManager.Singleton.OnServerStarted -= SpawnLoot;
        }

        /// <summary>Servidor: repõe o saque no começo da noite.</summary>
        public void ServerRespawn(bool finalNight = false, bool newMatch = false)
        {
            if (!NetworkManager.Singleton.IsServer) return;

            foreach (GrabbableObject loot in spawned)
                if (loot != null && loot.IsSpawned) loot.NetworkObject.Despawn();
            spawned.Clear();
            SpawnedValue = 0;
            // Galinha desmaiada continua onde está até a partida acabar; as outras voltam ao galinheiro.
            for (int i = chickens.Count - 1; i >= 0; i--)
            {
                GrabbableObject chicken = chickens[i];
                bool gone = chicken == null || !chicken.IsSpawned;
                if (!gone && !newMatch && chicken.GetComponent<Chicken>().IsKnockedOut)
                {
                    SpawnedValue += chicken.Value;
                    continue;
                }
                if (!gone) chicken.NetworkObject.Despawn();
                chickens.RemoveAt(i);
            }
            SpawnLoot();
            if (finalNight && finalNightPrefab != null) Spawn(finalNightPrefab, finalNightPoint);
        }

        /// <summary>Servidor: tudo o que nasceu nesta noite já sumiu na Kombi.</summary>
        public bool AllDelivered
        {
            get
            {
                foreach (GrabbableObject loot in spawned)
                    if (loot != null && loot.IsSpawned) return false;
                return spawned.Count > 0;
            }
        }

        private void SpawnLoot()
        {
            if (chickenPrefab != null)
                for (int i = chickens.Count; i < chickenPoints.Length; i++)
                    chickens.Add(Create(chickenPrefab, chickenPoints[i]));
            if (lootPrefabs.Length == 0) return;

            for (int i = 0; i < spawnPoints.Length; i++) Spawn(lootPrefabs[i % lootPrefabs.Length], spawnPoints[i]);
        }

        private void Spawn(GrabbableObject prefab, Transform point) => spawned.Add(Create(prefab, point));

        private GrabbableObject Create(GrabbableObject prefab, Transform point)
        {
            GrabbableObject loot = Instantiate(prefab, point.position, point.rotation);
            loot.NetworkObject.Spawn(true);
            SpawnedValue += loot.Value;
            return loot;
        }
    }
}
