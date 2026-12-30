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
    /// <summary>
    /// Regra central do M0: um host e um cliente, na mesma máquina, disputando o mesmo objeto.
    /// Rodar em Window > General > Test Runner > PlayMode.
    /// </summary>
    public class GrabbableObjectTests
    {
        private const ushort TestPort = 7799;

        private NetworkManager host;
        private NetworkManager client;

        [UnityTest]
        public IEnumerator OnlyOneHolderAndEveryoneAgrees()
        {
            host = CreateNetworkManager("Host");
            client = CreateNetworkManager("Client");
            Assert.IsTrue(host.StartHost());
            Assert.IsTrue(client.StartClient());
            yield return WaitFor(() => client.IsConnectedClient && host.ConnectedClientsIds.Count == 2);

            GrabbableObject near = Spawn(new Vector3(0f, 1.2f, 1f));
            GrabbableObject far = Spawn(new Vector3(0f, 1.2f, 20f));
            yield return WaitFor(() => OnClient(near) != null && OnClient(far) != null);

            PlayerInteraction clientPlayer = client.LocalClient.PlayerObject.GetComponent<PlayerInteraction>();
            PlayerInteraction hostPlayer = host.LocalClient.PlayerObject.GetComponent<PlayerInteraction>();

            // Fora do alcance: o servidor recusa.
            OnClient(far).Interact(clientPlayer);
            yield return Settle();
            Assert.IsFalse(far.IsHeld);

            OnClient(near).Interact(clientPlayer);
            yield return WaitFor(() => OnClient(near).IsHeld && clientPlayer.HeldObject == OnClient(near));

            // Segundo jogador não rouba da mão do primeiro.
            near.Interact(hostPlayer);
            yield return Settle();
            Assert.IsNull(hostPlayer.HeldObject);
            Assert.IsTrue(near.IsHeld);

            OnClient(near).RequestDrop();
            yield return WaitFor(() => !near.IsHeld && clientPlayer.HeldObject == null);

            // Quem segurava desconectou: o objeto volta a ficar livre.
            OnClient(near).Interact(clientPlayer);
            yield return WaitFor(() => near.IsHeld);
            client.Shutdown();
            yield return WaitFor(() => !near.IsHeld);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (NetworkManager manager in new[] { client, host })
            {
                if (manager == null) continue;
                manager.Shutdown();
                UnityEngine.Object.DestroyImmediate(manager.gameObject);
            }
        }

        private static GameObject LoadPrefab(string path) =>
            AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Prefabs/{path}.prefab");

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
            return manager;
        }

        private GrabbableObject Spawn(Vector3 position)
        {
            GameObject instance = UnityEngine.Object.Instantiate(LoadPrefab("Loot/LootBox"), position, Quaternion.identity);
            instance.GetComponent<Rigidbody>().useGravity = false;
            instance.GetComponent<NetworkObject>().Spawn(true);
            return instance.GetComponent<GrabbableObject>();
        }

        private GrabbableObject OnClient(GrabbableObject serverObject) =>
            client.SpawnManager.SpawnedObjects.TryGetValue(serverObject.NetworkObjectId, out NetworkObject copy)
                ? copy.GetComponent<GrabbableObject>()
                : null;

        private static IEnumerator Settle()
        {
            yield return new WaitForSecondsRealtime(0.5f);
        }

        private static IEnumerator WaitFor(Func<bool> condition)
        {
            float deadline = Time.realtimeSinceStartup + 10f;
            while (!condition())
            {
                Assert.Less(Time.realtimeSinceStartup, deadline, "Tempo esgotado esperando o estado de rede.");
                yield return null;
            }
        }
    }
}
#endif
