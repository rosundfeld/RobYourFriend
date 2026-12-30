#if UNITY_EDITOR
using System;
using System.Collections;
using NUnit.Framework;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace RobYourFriend.Tests
{
    /// <summary>Um host e um cliente no mesmo processo.</summary>
    public abstract class NetworkTestBase
    {
        private const ushort TestPort = 7799;

        protected NetworkManager host;
        protected NetworkManager client;

        protected IEnumerator Connect()
        {
            host = CreateNetworkManager("Host");
            client = CreateNetworkManager("Client");
            Assert.IsTrue(host.StartHost());
            Assert.IsTrue(client.StartClient());
            yield return WaitFor(() => client.IsConnectedClient && host.ConnectedClientsIds.Count == 2);
        }

        // Shutdown só termina no quadro seguinte: destruir antes gera exceção no transporte.
        [UnityTearDown]
        public IEnumerator ShutdownNetwork()
        {
            foreach (NetworkManager manager in new[] { client, host })
            {
                if (manager == null) continue;
                manager.Shutdown();
                yield return WaitFor(() => !manager.ShutdownInProgress && !manager.IsListening, "desligar");
                UnityEngine.Object.Destroy(manager.gameObject);
            }
            yield return null;
        }

        protected static GameObject LoadPrefab(string path) =>
            AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Prefabs/{path}.prefab");

        protected static IEnumerator WaitFor(Func<bool> condition, string what = "estado de rede")
        {
            float deadline = Time.realtimeSinceStartup + 10f;
            while (!condition())
            {
                Assert.Less(Time.realtimeSinceStartup, deadline, "Tempo esgotado esperando: " + what);
                yield return null;
            }
        }

        private static NetworkManager CreateNetworkManager(string name)
        {
            var gameObject = new GameObject(name);
            var transport = gameObject.AddComponent<UnityTransport>();
            transport.SetConnectionData("127.0.0.1", TestPort);

            var manager = gameObject.AddComponent<NetworkManager>();
            manager.NetworkConfig = new NetworkConfig
            {
                NetworkTransport = transport,
                PlayerPrefab = LoadPrefab("Player/Player"),
                EnableSceneManagement = false,
            };
            manager.NetworkConfig.Prefabs.Add(new NetworkPrefab { Prefab = LoadPrefab("Loot/LootBox") });
            manager.NetworkConfig.Prefabs.Add(new NetworkPrefab { Prefab = LoadPrefab("Loot/LootBarrel") });
            manager.NetworkConfig.Prefabs.Add(new NetworkPrefab { Prefab = LoadPrefab("Prison/Cell") });
            manager.NetworkConfig.Prefabs.Add(new NetworkPrefab { Prefab = LoadPrefab("Loot/Kombi") });
            manager.NetworkConfig.Prefabs.Add(new NetworkPrefab { Prefab = LoadPrefab("Match/MatchManager") });
            return manager;
        }
    }
}
#endif
