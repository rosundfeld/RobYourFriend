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
        [Tooltip("Com mapa sorteado, os pontos acima só dizem quantos saques nascem.")]
        [SerializeField] private MapGenerator map;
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

        private void Start() => NetworkManager.Singleton.OnServerStarted += SpawnFirstLoot;

        private void OnDestroy()
        {
            if (NetworkManager.Singleton != null) NetworkManager.Singleton.OnServerStarted -= SpawnFirstLoot;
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
            if (finalNight && finalNightPrefab != null) Spawn(finalNightPrefab, RoosterPosition, finalNightPoint.rotation);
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

        // Sala nova no mesmo processo: as referências da anterior já foram destruídas.
        private void SpawnFirstLoot()
        {
            spawned.Clear();
            chickens.Clear();
            SpawnedValue = 0;
            SpawnLoot();
        }

        private void SpawnLoot()
        {
            if (chickenPrefab != null)
                for (int i = chickens.Count; i < chickenPoints.Length; i++)
                    chickens.Add(Create(chickenPrefab, chickenPoints[i].position, chickenPoints[i].rotation));
            if (lootPrefabs.Length == 0) return;

            Vector3[] drawn = null;
            if (map != null && map.Layout != null)
            {
                var sizes = new LootSize[spawnPoints.Length];
                for (int i = 0; i < sizes.Length; i++) sizes[i] = lootPrefabs[i % lootPrefabs.Length].Size;
                drawn = map.Layout.LootPositions(sizes);
            }

            for (int i = 0; i < spawnPoints.Length; i++)
                Spawn(lootPrefabs[i % lootPrefabs.Length], drawn != null ? drawn[i] : spawnPoints[i].position,
                    spawnPoints[i].rotation);
        }

        // Galo de Ouro: em cima do último ponto da casa, quando há mapa sorteado.
        private Vector3 RoosterPosition
        {
            get
            {
                if (map != null && map.Layout != null)
                    foreach (MapLayout.Placement building in map.Layout.Buildings)
                        if (building.Prefab.Region == MapRegion.House)
                            return building.World(building.Prefab.LootSpots[^1]) + Vector3.up;
                return finalNightPoint.position;
            }
        }

        private void Spawn(GrabbableObject prefab, Vector3 position, Quaternion rotation) =>
            spawned.Add(Create(prefab, position, rotation));

        private GrabbableObject Create(GrabbableObject prefab, Vector3 position, Quaternion rotation)
        {
            GrabbableObject loot = Instantiate(prefab, position, rotation);
            loot.NetworkObject.Spawn(true);
            SpawnedValue += loot.Value;
            return loot;
        }
    }
}
