#if UNITY_EDITOR
using System;
using System.Collections;
using NUnit.Framework;
using Unity.Netcode;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace RobYourFriend.Tests
{
    /// <summary>
    /// Regra central do M0: um host e um cliente, na mesma máquina, disputando o mesmo objeto.
    /// Rodar em Window > General > Test Runner > PlayMode.
    /// </summary>
    public class GrabbableObjectTests : NetworkTestBase
    {
        [UnityTest]
        public IEnumerator OnlyOneHolderAndEveryoneAgrees()
        {
            // Host e cliente dividem o mundo físico: a cópia cinemática empurraria o objeto.
            Physics.IgnoreLayerCollision(30, 31, true);
            yield return Connect();

            GrabbableObject near = Spawn(new Vector3(0f, 1.2f, 1f));
            GrabbableObject far = Spawn(new Vector3(0f, 1.2f, 20f));
            yield return WaitFor(() => OnClient(near) != null && OnClient(far) != null);

            SetLayer(near, 30);
            SetLayer(OnClient(near), 31);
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
        public void Restore() => Physics.IgnoreLayerCollision(30, 31, false);

        private static void SetLayer(Component root, int layer)
        {
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = layer;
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

    }
}
#endif
