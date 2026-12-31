#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using Unity.Netcode;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace RobYourFriend.Tests
{
    /// <summary>
    /// Inventário do dono, munição preservada e pá que só nocauteia com carga completa.
    /// Roda com o dono no host e com o dono no cliente.
    /// </summary>
    public class OwnerToolsTests : NetworkTestBase
    {
        private const int HostLayer = 30;
        private const int CopyLayer = 2; // Ignore Raycast: as cópias do cliente não param o tiro.
        private static readonly Vector3 InFront = new(0f, 0f, 1.5f);

        private GameObject floor;
        private CombatSettingsSO settings;
        private string originalSettings;

        [UnityTest]
        public IEnumerator SlotsAmmoAndChargedShovel([Values(false, true)] bool ownerIsClient)
        {
            Physics.IgnoreLayerCollision(HostLayer, CopyLayer, true);
            settings = AssetDatabase.LoadAssetAtPath<CombatSettingsSO>("Assets/_Project/ScriptableObjects/CombatSettings.asset");
            originalSettings = EditorJsonUtility.ToJson(settings);
            settings.shotgunReloadSeconds = 1f;
            settings.shovelChargeSeconds = 0.6f;
            settings.shovelCooldown = 0.3f;
            settings.knockOutDuration = 1f;
            settings.gettingUpDuration = 0.3f;
            settings.immunityDuration = 0.2f;
            floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.position = new Vector3(0f, -0.5f, 0f);
            floor.transform.localScale = new Vector3(40f, 1f, 40f);

            yield return Connect();
            Player hostServer = host.LocalClient.PlayerObject.GetComponent<Player>();
            Player clientServer = host.ConnectedClients[client.LocalClientId].PlayerObject.GetComponent<Player>();
            yield return WaitFor(() => client.SpawnManager.SpawnedObjects.ContainsKey(hostServer.NetworkObjectId));
            Player hostCopy = client.SpawnManager.SpawnedObjects[hostServer.NetworkObjectId].GetComponent<Player>();
            Player clientOwn = client.LocalClient.PlayerObject.GetComponent<Player>();
            SetLayer(hostServer, HostLayer);
            SetLayer(clientServer, HostLayer);
            SetLayer(hostCopy, CopyLayer);
            SetLayer(clientOwn, CopyLayer);

            // "Server": a verdade; "Own": a tela de quem controla o personagem.
            Player ownerServer = ownerIsClient ? clientServer : hostServer;
            Player ownerOwn = ownerIsClient ? clientOwn : hostServer;
            Player thiefServer = ownerIsClient ? hostServer : clientServer;
            Player thiefOwn = ownerIsClient ? hostServer : clientOwn;
            ownerServer.ServerSetRole(PlayerRole.Owner);
            yield return WaitFor(() => ownerOwn.Role == PlayerRole.Owner, "papel");
            yield return Move(ownerOwn, ownerServer, Vector3.zero);
            yield return Move(thiefOwn, thiefServer, new Vector3(0f, 0f, 4f));

            var inventory = ownerOwn.GetComponent<OwnerInventory>();
            var shovel = ownerOwn.GetComponent<Shovel>();
            var gun = ownerOwn.GetComponent<Shotgun>();
            var serverInventory = ownerServer.GetComponent<OwnerInventory>();
            var serverGun = ownerServer.GetComponent<Shotgun>();

            // Começa na pá: a Shotgun não atira sem estar equipada.
            Assert.AreEqual(OwnerTool.Shovel, serverInventory.Slot);
            Vector3 aim = new Vector3(0f, -0.6f, 4f).normalized;
            gun.RequestFire(aim);
            yield return new WaitForSeconds(0.3f);
            Assert.IsTrue(serverGun.IsLoaded);

            inventory.Equip(OwnerTool.Shotgun);
            yield return WaitFor(() => serverInventory.Slot == OwnerTool.Shotgun && inventory.Slot == OwnerTool.Shotgun, "slot 2");
            gun.RequestFire(aim);
            yield return WaitFor(() => thiefOwn.Stun.Condition == PlayerCondition.KnockedOut, "tiro nocauteia");
            yield return WaitFor(() => !gun.IsLoaded, "gastou a bala");

            // Trocar de ferramenta não recarrega e interrompe a recarga.
            gun.RequestReload();
            yield return WaitFor(() => serverGun.IsReloading, "recarregando");
            inventory.Equip(OwnerTool.Shovel);
            yield return WaitFor(() => !serverGun.IsReloading, "recarga interrompida");
            yield return new WaitForSeconds(1.2f);
            Assert.IsFalse(serverGun.IsLoaded, "trocar de ferramenta deu munição");

            // Ladrão não equipa nada.
            thiefOwn.GetComponent<OwnerInventory>().Equip(OwnerTool.Shotgun);
            yield return new WaitForSeconds(0.2f);
            Assert.IsFalse(thiefServer.GetComponent<OwnerInventory>().IsReady);
            Assert.AreEqual(OwnerTool.Shovel, thiefServer.GetComponent<OwnerInventory>().Slot);

            // Carga incompleta só empurra, mesmo que o cliente diga que completou.
            yield return WaitFor(() => thiefOwn.Stun.IsNormal, "ladrão levantou");
            yield return new WaitForSeconds(0.3f);
            foreach (bool claim in new[] { false, true })
            {
                yield return Move(thiefOwn, thiefServer, InFront);
                yield return Swing(shovel, 0.25f, claim);
                Assert.IsTrue(thiefServer.Stun.IsNormal, "carga parcial nocauteou");
                yield return Move(thiefOwn, thiefServer, InFront);
            }

            // Completa nocauteia; atrás do dono não pega.
            yield return Move(thiefOwn, thiefServer, -InFront);
            yield return Swing(shovel, 0.8f, true);
            Assert.IsTrue(thiefServer.Stun.IsNormal, "acertou nas costas");
            yield return Move(thiefOwn, thiefServer, InFront);
            yield return Swing(shovel, 0.8f, true);
            Assert.AreEqual(PlayerCondition.KnockedOut, thiefServer.Stun.Condition, "pazada carregada");

            // Dono nocauteado: carga cancelada, ferramenta indisponível, e tudo volta depois.
            shovel.RequestCharge();
            yield return new WaitForSeconds(0.1f);
            ownerServer.Stun.ServerKnockOut(Vector3.zero);
            yield return new WaitForSeconds(0.2f);
            Assert.IsFalse(serverInventory.IsReady);
            yield return WaitFor(() => ownerOwn.Stun.IsNormal && inventory.IsReady, "dono levantou");
            inventory.Equip(OwnerTool.Shotgun);
            yield return WaitFor(() => serverInventory.Slot == OwnerTool.Shotgun, "slot 2 depois do nocaute");
            Assert.IsFalse(serverGun.IsLoaded);
            gun.RequestReload();
            yield return WaitFor(() => gun.IsLoaded, "recarga completa");
        }

        [TearDown]
        public void Restore()
        {
            if (settings != null) EditorJsonUtility.FromJsonOverwrite(originalSettings, settings);
            Object.DestroyImmediate(floor);
            Physics.IgnoreLayerCollision(HostLayer, CopyLayer, false);
        }

        private static IEnumerator Swing(Shovel shovel, float holdSeconds, bool fullyCharged)
        {
            shovel.RequestCharge();
            yield return new WaitForSeconds(holdSeconds);
            shovel.RequestRelease(fullyCharged);
            yield return new WaitForSeconds(0.6f);
        }

        private static IEnumerator Move(Player own, Player server, Vector3 position)
        {
            own.Controller.enabled = false;
            own.transform.position = position;
            own.Controller.enabled = true;
            yield return WaitFor(() => Vector3.Distance(server.transform.position, position) < 0.2f, "posição");
        }

        private static void SetLayer(Component root, int layer)
        {
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = layer;
        }
    }
}
#endif
