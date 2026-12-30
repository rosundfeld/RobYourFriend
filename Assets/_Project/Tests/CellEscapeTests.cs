#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using Unity.Netcode;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace RobYourFriend.Tests
{
    /// <summary>Colher no ritmo, dono tapando, saída pelo buraco e chave (puxão brusco e sucesso).</summary>
    public class CellEscapeTests : NetworkTestBase
    {
        private const int HostLayer = 30;
        private const int ClientLayer = 31;
        private static readonly Vector3 CellPosition = new(8f, 0f, 8f);
        private static readonly Vector3 AtDoor = CellPosition + new Vector3(0f, 0f, -2.2f);
        private static readonly Vector3 AtHole = CellPosition + new Vector3(-0.8f, 0.05f, 0.8f);
        private static readonly Vector3 AtPole = CellPosition + new Vector3(0.5f, 0f, 0.3f);
        private static readonly Vector3 AtMound = CellPosition + new Vector3(-0.8f, 0f, 3.2f);

        private GameObject floor;
        private Cell cell;
        private CombatSettingsSO settings;
        private string originalSettings;

        [UnityTest]
        public IEnumerator DigFillExitAndFishKey()
        {
            settings = AssetDatabase.LoadAssetAtPath<CombatSettingsSO>("Assets/_Project/ScriptableObjects/CombatSettings.asset");
            originalSettings = JsonUtility.ToJson(settings);
            settings.digSeconds = 1.6f;
            settings.fillSeconds = 0.5f;
            settings.releaseImmunity = 0f;
            settings.keyReturnSeconds = 0.5f;
            settings.fishPullPixels = 100f;

            Physics.IgnoreLayerCollision(HostLayer, ClientLayer, true);
            floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.position = new Vector3(0f, -0.5f, 0f);
            floor.transform.localScale = new Vector3(40f, 1f, 40f);

            yield return Connect();
            Player keeper = host.LocalClient.PlayerObject.GetComponent<Player>();
            Player prisoner = host.ConnectedClients[client.LocalClientId].PlayerObject.GetComponent<Player>();
            Player view = client.LocalClient.PlayerObject.GetComponent<Player>();
            SetLayer(keeper, HostLayer);
            SetLayer(prisoner, HostLayer);
            SetLayer(view, ClientLayer);

            GameObject instance = Object.Instantiate(LoadPrefab("Prison/Cell"), CellPosition, Quaternion.identity);
            instance.GetComponent<NetworkObject>().Spawn(true);
            cell = instance.GetComponent<Cell>();
            SetLayer(cell, HostLayer);
            yield return WaitFor(() => client.SpawnManager.SpawnedObjects.ContainsKey(cell.NetworkObjectId));
            NetworkObject cellView = client.SpawnManager.SpawnedObjects[cell.NetworkObjectId];
            SetLayer(cellView, ClientLayer);
            CellEscape server = cell.GetComponent<CellEscape>();
            CellEscape remote = cellView.GetComponent<CellEscape>();

            keeper.ServerSetRole(PlayerRole.Owner);
            yield return WaitFor(() => keeper.Interaction.HeldObject != null, "chinelo na mão");
            SetLayer(keeper.Interaction.HeldObject, HostLayer);

            yield return Lock(keeper, prisoner, view);

            // Colher: martelar não cava, no ritmo cava.
            yield return MoveClient(prisoner, view, AtHole);
            Assert.IsTrue(remote.TryInteract(view.Interaction, Spot(cellView, "DigSpot")));
            yield return WaitFor(() => remote.ActivityOf(view) == EscapeActivity.Digging, "com a colher");
            remote.Click();
            remote.Click();
            remote.Click();
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(0f, server.Dig, "martelar não cava");
            yield return new WaitForSeconds(0.5f);
            remote.Click();
            yield return WaitFor(() => remote.Dig > 0f, "um clique no ritmo");
            Assert.AreEqual(0.5f, server.Dig, 0.01f);

            // Dono tapa metade.
            Teleport(keeper, AtMound);
            yield return new WaitForSeconds(0.1f);
            Assert.IsTrue(server.TryInteract(keeper.Interaction, Spot(cell.NetworkObject, "ExitMound")));
            yield return WaitFor(() => server.Dig < 0.4f, "tapado");
            Assert.AreEqual(0.25f, server.Dig, 0.01f);

            // Termina de cavar e sai.
            remote.Click();
            for (int i = 0; i < 2; i++)
            {
                yield return new WaitForSeconds(0.8f);
                remote.Click();
            }
            yield return WaitFor(() => remote.Dig >= 1f && remote.ActivityOf(view) == EscapeActivity.None, "buraco aberto");
            Assert.IsTrue(cell.IsLocked, "o buraco não abre a porta");
            remote.TryInteract(view.Interaction, Spot(cellView, "DigSpot"));
            yield return WaitFor(() => !view.Stun.IsImprisoned && !cell.IsLocked, "saiu pelo buraco");
            yield return WaitFor(() => !cell.Contains(view.transform.position + Vector3.up * 0.9f), "do lado de fora");

            // Chave: puxão brusco derruba, devagar abre.
            yield return Lock(keeper, prisoner, view);
            yield return MoveClient(prisoner, view, AtPole);
            yield return Hook(remote, view, cellView);
            remote.SendFishing(new Vector2(0f, -500f));
            yield return WaitFor(() => remote.ActivityOf(view) == EscapeActivity.None, "chave caiu");
            remote.TryInteract(view.Interaction, Spot(cellView, "PoleSpot"));
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(EscapeActivity.None, remote.ActivityOf(view), "chave ainda no chão");
            yield return new WaitForSeconds(0.6f);

            yield return Hook(remote, view, cellView);
            for (int i = 0; i < 3; i++) remote.SendFishing(new Vector2(0f, -50f));
            yield return WaitFor(() => !cell.IsLocked && !view.Stun.IsImprisoned, "porta aberta pela chave");

            server.ServerReset();
            yield return WaitFor(() => remote.Dig == 0f, "amanhecer tapa o buraco");
        }

        [TearDown]
        public void Restore()
        {
            if (settings != null) JsonUtility.FromJsonOverwrite(originalSettings, settings);
            if (cell != null) Object.DestroyImmediate(cell.gameObject);
            Object.DestroyImmediate(floor);
            Physics.IgnoreLayerCollision(HostLayer, ClientLayer, false);
        }

        private IEnumerator Lock(Player keeper, Player server, Player view)
        {
            Teleport(keeper, AtDoor);
            yield return MoveClient(server, view, CellPosition);
            cell.Interact(keeper.Interaction);
            yield return WaitFor(() => cell.IsLocked && view.Stun.IsImprisoned, "trancado");
        }

        // Leva o gancho do canto sorteado até a argola, em passos sem puxão.
        private static IEnumerator Hook(CellEscape remote, Player view, NetworkObject cellView)
        {
            remote.TryInteract(view.Interaction, Spot(cellView, "PoleSpot"));
            yield return WaitFor(() => remote.ActivityOf(view) == EscapeActivity.Fishing, "com o cabo");
            // Desce até a altura da argola e varre os dois lados: vale para qualquer canto sorteado.
            for (int i = 0; i < 4; i++) remote.SendFishing(new Vector2(0f, -50f));
            for (int i = 0; i < 4; i++) remote.SendFishing(new Vector2(50f, 0f));
            for (int i = 0; i < 5; i++) remote.SendFishing(new Vector2(-50f, 0f));
            yield return WaitFor(() => remote.IsHooked, "enganchou");
        }

        private static Collider Spot(NetworkObject root, string name) => root.transform.Find(name).GetComponent<Collider>();

        private IEnumerator MoveClient(Player server, Player view, Vector3 position)
        {
            Teleport(view, position);
            yield return WaitFor(() => Vector3.Distance(server.transform.position, position) < 0.3f, "ladrão movido");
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
