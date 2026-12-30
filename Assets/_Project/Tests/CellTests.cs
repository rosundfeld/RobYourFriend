#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.TestTools;

namespace RobYourFriend.Tests
{
    /// <summary>Trancar, golpe interrompendo o resgate, resgate e preso desconectando.</summary>
    public class CellTests : NetworkTestBase
    {
        private const int HostLayer = 30;
        private const int ClientLayer = 31;
        private static readonly Vector3 CellPosition = new(8f, 0f, 8f);
        private static readonly Vector3 AtDoor = CellPosition + new Vector3(0f, 0f, -2.2f);

        private GameObject floor;
        private Cell cell;

        [UnityTest]
        public IEnumerator LockRescueAndDisconnect()
        {
            Physics.IgnoreLayerCollision(HostLayer, ClientLayer, true);
            floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.position = new Vector3(0f, -0.5f, 0f);
            floor.transform.localScale = new Vector3(40f, 1f, 40f);

            yield return Connect();
            Player keeper = host.LocalClient.PlayerObject.GetComponent<Player>(); // Dono, depois ladrão.
            Player prisoner = host.ConnectedClients[client.LocalClientId].PlayerObject.GetComponent<Player>();
            Player prisonerView = client.LocalClient.PlayerObject.GetComponent<Player>();
            SetLayer(keeper, HostLayer);
            SetLayer(prisoner, HostLayer);
            SetLayer(prisonerView, ClientLayer);

            GameObject instance = Object.Instantiate(LoadPrefab("Prison/Cell"), CellPosition, Quaternion.identity);
            instance.GetComponent<NetworkObject>().Spawn(true);
            cell = instance.GetComponent<Cell>();
            SetLayer(cell, HostLayer);
            yield return WaitFor(() => client.SpawnManager.SpawnedObjects.ContainsKey(cell.NetworkObjectId));
            SetLayer(client.SpawnManager.SpawnedObjects[cell.NetworkObjectId], ClientLayer);

            keeper.ServerSetRole(PlayerRole.Owner);
            yield return WaitFor(() => keeper.Interaction.HeldObject != null, "chinelo na mão");
            SetLayer(keeper.Interaction.HeldObject, HostLayer);

            Teleport(keeper, AtDoor);
            yield return new WaitForSeconds(0.2f);
            Assert.IsFalse(cell.CanUse(keeper), "trancou cela vazia");

            yield return PutPrisonerInside(prisoner, prisonerView);
            cell.Interact(keeper.Interaction);
            yield return WaitFor(() => cell.IsLocked && prisonerView.Stun.IsImprisoned, "trancado");
            Assert.IsNotNull(keeper.Interaction.HeldObject, "trancar não solta o chinelo");
            prisoner.Stun.ServerAddDizziness(1000f, Vector3.zero);
            Assert.IsTrue(prisoner.Stun.IsNormal, "golpe através da grade");

            Teleport(prisonerView, Vector3.zero);
            yield return WaitFor(() => Vector3.Distance(prisonerView.transform.position, CellPosition) < 0.5f, "preso devolvido");

            // O host vira um ladrão livre, de mãos vazias.
            keeper.Interaction.HeldObject.ServerRelease(new Vector3(-5f, 1f, -5f), Vector3.zero);
            keeper.ServerSetRole(PlayerRole.Thief);
            yield return null;

            cell.Interact(keeper.Interaction);
            yield return new WaitForSeconds(1f);
            Assert.Greater(cell.Progress, 0f);
            keeper.Stun.ServerAddDizziness(10f, Vector3.zero);
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(0f, cell.Progress, "golpe interrompe");
            Assert.IsTrue(cell.IsLocked);

            cell.Interact(keeper.Interaction);
            yield return WaitFor(() => !cell.IsLocked && !prisonerView.Stun.IsImprisoned, "resgate");
            prisoner.Stun.ServerAddDizziness(1000f, Vector3.zero);
            Assert.IsTrue(prisoner.Stun.IsNormal, "imunidade ao sair");

            // Preso desconecta: a porta abre.
            keeper.ServerSetRole(PlayerRole.Owner);
            yield return PutPrisonerInside(prisoner, prisonerView);
            cell.Interact(keeper.Interaction);
            yield return WaitFor(() => cell.IsLocked, "trancado de novo");
            client.Shutdown();
            yield return WaitFor(() => !cell.IsLocked, "porta aberta sem presos");
        }

        [TearDown]
        public void Restore()
        {
            if (cell != null) Object.DestroyImmediate(cell.gameObject);
            Object.DestroyImmediate(floor);
            Physics.IgnoreLayerCollision(HostLayer, ClientLayer, false);
        }

        private IEnumerator PutPrisonerInside(Player server, Player view)
        {
            Teleport(view, CellPosition);
            yield return WaitFor(() => Vector3.Distance(server.transform.position, CellPosition) < 0.5f, "ladrão dentro");
        }

        private static void Teleport(Player player, Vector3 position)
        {
            player.Controller.enabled = false;
            player.transform.position = position;
            player.Controller.enabled = true;
        }

        private static void SetLayer(Component root, int layer)
        {
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = layer;
        }
    }
}
#endif
