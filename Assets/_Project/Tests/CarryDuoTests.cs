#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.TestTools;

namespace RobYourFriend.Tests
{
    /// <summary>Objeto grande: sozinho arrasta, em dupla levanta; quem fica assume; o dono não ajuda.</summary>
    public class CarryDuoTests : NetworkTestBase
    {
        // As duas "telas" dividem o mesmo mundo físico: sem camadas, as cópias se empurram.
        private const int HostLayer = 30;
        private const int ClientLayer = 31;

        private GameObject floor;

        [UnityTest]
        public IEnumerator DragsAloneLiftsInPairs()
        {
            Physics.IgnoreLayerCollision(HostLayer, ClientLayer, true);
            floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.position = new Vector3(0f, -0.5f, 0f);
            floor.transform.localScale = new Vector3(40f, 1f, 40f);

            yield return Connect();
            Player first = host.LocalClient.PlayerObject.GetComponent<Player>();
            Player second = host.ConnectedClients[client.LocalClientId].PlayerObject.GetComponent<Player>();
            first.ServerSetRole(PlayerRole.Thief);
            second.ServerSetRole(PlayerRole.Thief);
            Place(first, new Vector3(0f, 0f, -1.6f), 0f);
            Place(client.LocalClient.PlayerObject.GetComponent<Player>(), new Vector3(0f, 0f, 1.6f), 180f);
            yield return WaitFor(() => second.transform.position.z > 1.5f, "ladrão no lugar");

            GameObject instance = Object.Instantiate(LoadPrefab("Loot/LootSafe"), new Vector3(0f, 0.5f, 0f), Quaternion.identity);
            instance.GetComponent<NetworkObject>().Spawn(true);
            var safe = instance.GetComponent<GrabbableObject>();
            SetLayer(safe, HostLayer);
            NetworkObject copy = null;
            yield return WaitFor(() => client.SpawnManager.SpawnedObjects.TryGetValue(safe.NetworkObjectId, out copy));
            SetLayer(copy, ClientLayer);
            foreach (NetworkObject body in client.SpawnManager.SpawnedObjects.Values)
                if (body.TryGetComponent(out Player _)) SetLayer(body, ClientLayer);
            SetLayer(first, HostLayer);
            SetLayer(second, HostLayer);
            yield return new WaitForSeconds(0.5f);
            float rest = safe.transform.position.y;

            safe.ServerGive(first.Interaction);
            yield return new WaitForSeconds(1.5f);
            Assert.IsTrue(safe.IsHeld, "escapou arrastando");
            Assert.Less(safe.transform.position.y, rest + 0.1f, "sozinho não levanta");

            second.ServerSetRole(PlayerRole.Owner);
            Assert.IsFalse(safe.CanBeGrabbedBy(second), "dono não ajuda");
            second.ServerSetRole(PlayerRole.Thief);
            safe.ServerGive(second.Interaction);
            Assert.AreSame(second.Interaction, safe.Helper);
            // Sem teclado ninguém olha para cima: subir os dois sobe o ponto que eles puxam.
            Place(first, new Vector3(0f, 0.6f, -1.6f), 0f);
            Place(client.LocalClient.PlayerObject.GetComponent<Player>(), new Vector3(0f, 0.6f, 1.6f), 180f);
            yield return new WaitForSeconds(2f);
            Assert.IsTrue(safe.IsHelped, "ajudante perdeu a pegada");
            Assert.Greater(safe.transform.position.y, rest + 0.2f, "dupla não levantou");

            safe.ServerLetGo(first.Interaction);
            Assert.AreSame(second.Interaction, safe.Holder, "ajudante não assumiu");
            Assert.IsNull(safe.Helper);
            Assert.IsNull(first.Interaction.HeldObject);
            Assert.AreSame(safe, second.Interaction.HeldObject);
        }

        [TearDown]
        public void Restore()
        {
            Object.DestroyImmediate(floor);
            Physics.IgnoreLayerCollision(HostLayer, ClientLayer, false);
        }

        private static void SetLayer(Component root, int layer)
        {
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = layer;
        }

        private static void Place(Player player, Vector3 position, float yaw)
        {
            player.Controller.enabled = false;
            player.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            player.Controller.enabled = true;
        }
    }
}
#endif
