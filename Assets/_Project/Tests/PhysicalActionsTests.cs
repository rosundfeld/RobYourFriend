#if UNITY_EDITOR
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.TestTools;

namespace RobYourFriend.Tests
{
    /// <summary>Empurrão, tapa no colega, puxar o pé, agachar e objeto frágil.</summary>
    public class PhysicalActionsTests : NetworkTestBase
    {
        private const int HostLayer = 30;
        private const int ClientLayer = 2; // Ignore Raycast.

        private GameObject floor;

        [UnityTest]
        public IEnumerator ShoveSlapFootAndCrouch()
        {
            Physics.IgnoreLayerCollision(HostLayer, ClientLayer, true);
            floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.position = new Vector3(0f, -0.5f, 0f);
            floor.transform.localScale = new Vector3(40f, 1f, 40f);

            yield return Connect();
            Player owner = host.LocalClient.PlayerObject.GetComponent<Player>();
            Player thief = host.ConnectedClients[client.LocalClientId].PlayerObject.GetComponent<Player>();
            yield return WaitFor(() => client.SpawnManager.SpawnedObjects.ContainsKey(owner.NetworkObjectId));
            Player thiefView = client.LocalClient.PlayerObject.GetComponent<Player>();
            Player ownerView = client.SpawnManager.SpawnedObjects[owner.NetworkObjectId].GetComponent<Player>();
            SetLayer(owner, HostLayer);
            SetLayer(thief, HostLayer);
            SetLayer(thiefView, ClientLayer);
            SetLayer(ownerView, ClientLayer);
            owner.ServerSetRole(PlayerRole.Owner);
            Teleport(owner, new Vector3(0f, 0f, -5f));
            Teleport(thiefView, new Vector3(0f, 0f, -3.8f));
            yield return new WaitForSeconds(0.5f);

            // Empurrão: o cliente pede, quem é empurrado se afasta.
            // Sem teclado no teste o movimento não roda: confere o impulso que chegou ao dono do personagem.
            FieldInfo push = typeof(PlayerMovement).GetField("pushVelocity", BindingFlags.NonPublic | BindingFlags.Instance);
            thiefView.Stun.RequestShove(ownerView);
            yield return WaitFor(() => ((Vector3)push.GetValue(owner.GetComponent<PlayerMovement>())).z < -3f, "empurrão");

            // Preso: F no dono derruba o dono, com recarga.
            yield return new WaitForSeconds(0.5f);
            Teleport(owner, new Vector3(0f, 0f, -5f));
            thief.Stun.ServerImprison();
            yield return new WaitForSeconds(1.5f);
            thiefView.Stun.RequestShove(ownerView);
            yield return WaitFor(() => owner.Stun.Condition == PlayerCondition.KnockedOut, "puxar o pé");
            yield return WaitFor(() => owner.Stun.IsNormal, "dono levantou");
            yield return new WaitForSeconds(1.5f); // Passa a imunidade; a recarga continua.
            thiefView.Stun.RequestShove(ownerView);
            yield return new WaitForSeconds(0.5f);
            Assert.IsTrue(owner.Stun.IsNormal, "puxar o pé sem recarga");
            thief.Stun.ServerFree();

            // Tapa: o dono vira ladrão para dar o tapa num colega caído.
            owner.ServerSetRole(PlayerRole.Thief);
            thief.Stun.ServerReset(); // Sem os 10 s de imunidade de quem saiu da cela.
            Assert.IsTrue(thief.Stun.ServerKnockOut(Vector3.zero, duration: 6f), "colega não caiu");
            yield return new WaitForSeconds(0.3f);
            Teleport(owner, new Vector3(thief.transform.position.x, 0f, thief.transform.position.z - 1.2f));
            int limp = 0; // A mira no corpo mole tem de achar o dono dele.
            foreach (PlayerRagdoll body in Object.FindObjectsByType<PlayerRagdoll>(FindObjectsSortMode.None))
            {
                Collider part = body.GetComponentInChildren<Collider>();
                if (part == null || body.Player == null) continue;
                Assert.AreEqual(body.Player, PlayerInteraction.PlayerOf(part));
                limp++;
            }
            Assert.Greater(limp, 0, "nenhum corpo mole para mirar");
            // Dois tapas espaçados acordam um nocaute de 6 s antes da hora (4,2 s).
            for (int i = 0; i < 2; i++)
            {
                owner.Stun.RequestShove(thief);
                yield return new WaitForSeconds(2.1f);
            }
            Assert.AreNotEqual(PlayerCondition.KnockedOut, thief.Stun.Condition, "tapas não acordaram");

            // Agachado: a cabeça desce junto, também na cópia do servidor.
            yield return WaitFor(() => thief.Stun.IsNormal, "em pé");
            float standingHead = thief.Stun.HeadCenter.y - thief.transform.position.y;
            thiefView.SetCrouching(true);
            yield return WaitFor(() => thief.IsCrouching, "agachado");
            yield return null;
            Assert.Less(thief.Stun.HeadCenter.y - thief.transform.position.y, standingHead - 0.4f);
            Assert.AreEqual(Player.CrouchHeight, thief.Controller.height, 0.01f);
            thiefView.SetCrouching(false);
            yield return WaitFor(() => !thief.IsCrouching, "levantou");
        }

        [UnityTest]
        public IEnumerator FragileLootLosesValueOnHardImpact()
        {
            floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.position = new Vector3(0f, -0.5f, 0f);
            floor.transform.localScale = new Vector3(40f, 1f, 40f);
            // Só o host: a cópia do cliente dividiria o mundo físico e empurraria o barril.
            yield return Connect();
            client.Shutdown();
            yield return WaitFor(() => !client.IsListening && !client.ShutdownInProgress, "cliente sair");

            GameObject instance = Object.Instantiate(LoadPrefab("Loot/LootBarrel"), new Vector3(3f, 6f, 3f), Quaternion.identity);
            instance.GetComponent<NetworkObject>().Spawn(true);
            var barrel = instance.GetComponent<GrabbableObject>();
            int full = barrel.Value;
            yield return WaitFor(() => barrel.Value < full, "queda quebrou");
            Assert.AreEqual(Mathf.RoundToInt(full * 0.75f), barrel.Value);
        }

        [TearDown]
        public void Restore()
        {
            Object.DestroyImmediate(floor);
            Physics.IgnoreLayerCollision(HostLayer, ClientLayer, false);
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
