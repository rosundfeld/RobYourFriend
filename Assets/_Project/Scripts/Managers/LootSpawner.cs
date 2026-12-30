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

        private void Start() => NetworkManager.Singleton.OnServerStarted += SpawnLoot;

        private void OnDestroy()
        {
            if (NetworkManager.Singleton != null) NetworkManager.Singleton.OnServerStarted -= SpawnLoot;
        }

        private void SpawnLoot()
        {
            if (lootPrefabs.Length == 0) return;

            for (int i = 0; i < spawnPoints.Length; i++)
            {
                GrabbableObject loot = Instantiate(lootPrefabs[i % lootPrefabs.Length],
                    spawnPoints[i].position, spawnPoints[i].rotation);
                loot.NetworkObject.Spawn(true);
            }
        }
    }
}
