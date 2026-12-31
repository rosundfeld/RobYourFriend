#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.TestTools;

namespace RobYourFriend.Tests
{
    /// <summary>Depósito: só solto e dentro da zona, uma vez só, mesmo total nas duas telas; dono fica fora.</summary>
    public class KombiTests : NetworkTestBase
    {
        private static readonly Vector3 KombiPosition = new(-8f, 0f, -8f);

        // As duas "telas" dividem o mesmo mundo físico: sem camadas, as cópias se empurram.
        private const int HostLayer = 30;
        private const int ClientLayer = 31;

        private GameObject floor;

        [UnityTest]
        public IEnumerator DepositsOnceAndKeepsOwnerOut()
        {
            Physics.IgnoreLayerCollision(HostLayer, ClientLayer, true);
            floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.position = new Vector3(0f, -0.5f, 0f);
            floor.transform.localScale = new Vector3(40f, 1f, 40f);

            yield return Connect();
            Player owner = host.LocalClient.PlayerObject.GetComponent<Player>();
            PlayerInteraction thief = host.ConnectedClients[client.LocalClientId].PlayerObject.GetComponent<PlayerInteraction>();

            var kombi = Spawn<Kombi>("Loot/Kombi", KombiPosition);
            GrabbableObject held = Spawn<GrabbableObject>("Loot/LootBox", new Vector3(5f, 1f, 5f));
            held.ServerGive(thief);
            var edge = Spawn<GrabbableObject>("Loot/LootBox", KombiPosition + new Vector3(2.4f, 1f, 0f)); // Metade fora.
            GrabbableObject loot = Spawn<GrabbableObject>("Loot/LootBox", KombiPosition + Vector3.up);
            yield return SeparateWorlds(held, edge, loot);
            int value = loot.Value;
            Assert.Greater(value, 0, "prefab sem valor");

            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(0, kombi.Total, "contou antes da hora");
            yield return WaitFor(() => !loot, "depósito");
            yield return new WaitForSeconds(1.5f);
            Assert.AreEqual(value, kombi.Total);
            Assert.IsTrue(held.IsHeld);
            yield return WaitFor(() => client.SpawnManager.SpawnedObjects.TryGetValue(kombi.NetworkObjectId,
                out NetworkObject copy) && copy.GetComponent<Kombi>().Total == value, "total no cliente");
            yield return WaitFor(() => client.SpawnManager.SpawnedObjects[kombi.NetworkObjectId]
                .GetComponent<Kombi>().Delivered == 1, "carga no cliente");

            owner.ServerSetRole(PlayerRole.Owner);
            owner.Controller.enabled = false;
            owner.transform.position = KombiPosition + Vector3.right;
            owner.Controller.enabled = true;
            yield return WaitFor(() => Vector3.Distance(owner.transform.position, KombiPosition) >= 2.5f, "dono fora");
        }

        [TearDown]
        public void Restore()
        {
            Object.DestroyImmediate(floor);
            Physics.IgnoreLayerCollision(HostLayer, ClientLayer, false);
        }

        private IEnumerator SeparateWorlds(params GrabbableObject[] objects)
        {
            foreach (GrabbableObject server in objects)
            {
                SetLayer(server, HostLayer);
                NetworkObject copy = null;
                yield return WaitFor(() => client.SpawnManager.SpawnedObjects.TryGetValue(server.NetworkObjectId, out copy));
                SetLayer(copy, ClientLayer);
            }
        }

        private static void SetLayer(Component root, int layer)
        {
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = layer;
        }

        private static T Spawn<T>(string prefab, Vector3 position) where T : Component
        {
            GameObject instance = Object.Instantiate(LoadPrefab(prefab), position, Quaternion.identity);
            instance.GetComponent<NetworkObject>().Spawn(true);
            return instance.GetComponent<T>();
        }
    }
}
#endif
