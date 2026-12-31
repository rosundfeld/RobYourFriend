#if UNITY_EDITOR
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using Unity.Netcode;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace RobYourFriend.Tests
{
    /// <summary>Caixas no fim da noite, compra validada pelo servidor e efeito dos dois itens.</summary>
    public class ShopTests : NetworkTestBase
    {
        private MatchSettingsSO settings;
        private string originalSettings;
        private GameObject floor;

        [UnityTest]
        public IEnumerator PaysAndSells()
        {
            settings = AssetDatabase.LoadAssetAtPath<MatchSettingsSO>("Assets/_Project/ScriptableObjects/MatchSettings.asset");
            originalSettings = EditorJsonUtility.ToJson(settings);
            settings.preparationSeconds = 0.2f;
            settings.nightSeconds = 30f;
            settings.resultsSeconds = 0.3f;
            settings.shopSeconds = 3f;
            floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.position = new Vector3(0f, -0.5f, 0f);
            floor.transform.localScale = new Vector3(40f, 1f, 40f);

            yield return Connect();
            Player owner = host.LocalClient.PlayerObject.GetComponent<Player>();
            Player thief = host.ConnectedClients[client.LocalClientId].PlayerObject.GetComponent<Player>();
            owner.ServerSetRole(PlayerRole.Owner);

            GameObject kombi = Object.Instantiate(LoadPrefab("Loot/Kombi"));
            kombi.GetComponent<NetworkObject>().Spawn(true);
            GameObject instance = Object.Instantiate(LoadPrefab("Match/MatchManager"));
            MatchManager match = instance.GetComponent<MatchManager>();
            typeof(MatchManager).GetField("kombi", BindingFlags.NonPublic | BindingFlags.Instance)
                .SetValue(match, kombi.GetComponent<Kombi>());
            instance.GetComponent<NetworkObject>().Spawn(true);
            MatchManager view = null;
            yield return WaitFor(() => client.SpawnManager.SpawnedObjects.TryGetValue(match.NetworkObjectId, out NetworkObject copy)
                                       && (view = copy.GetComponent<MatchManager>()) != null, "cliente");

            match.ServerStartMatch();
            yield return WaitFor(() => match.Phase == MatchPhase.Night, "noite");
            view.Buy();
            thief.Stun.ServerImprison();
            yield return new WaitForSeconds(0.2f);
            thief.Stun.ServerFree();
            match.ServerEscape(1);

            // Nada roubado: ladrões 200 + 150 de reforço; dono 300 + 50 pela captura.
            Assert.AreEqual(350, match.CashFor(PlayerRole.Thief));
            Assert.AreEqual(350, match.CashFor(PlayerRole.Owner));
            Assert.IsFalse(match.HasSpoon, "vendeu fora da loja");

            yield return WaitFor(() => view.Phase == MatchPhase.Shop, "loja");
            view.Buy();
            view.Buy();
            match.Buy();
            match.Buy(2);
            view.Buy(2); // Ladrão não compra sino.
            yield return WaitFor(() => view.HasSpoon && view.HasPadlock && view.BellStock == 1, "compras");
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(100, view.CashFor(PlayerRole.Thief), "cobrou duas vezes");
            Assert.AreEqual(0, view.CashFor(PlayerRole.Owner));
            Assert.AreEqual(settings.padlockRescueSeconds, match.RescueSeconds(4f));

            Assert.AreEqual(settings.spoonDigMultiplier, match.ServerDigSpeed(thief));
            Assert.AreEqual(1f, match.ServerDigSpeed(owner), "uma colher só");
            Assert.AreEqual(settings.spoonDigMultiplier, match.ServerDigSpeed(thief));
            Assert.IsFalse(match.HasSpoon);

            yield return WaitFor(() => match.Night == 2 && match.Phase == MatchPhase.Night, "segunda noite");
            Assert.IsTrue(match.HasPadlock, "o cadeado vale a partida");

            // Sino: armado pelo dono, toca uma vez a cada passagem do ladrão, nas duas telas.
            view.PlaceBell(); // Ladrão não arma.
            match.PlaceBell();
            match.PlaceBell(); // Sem estoque.
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(1, view.BellsPlaced);
            Assert.AreEqual(0, view.BellStock);
            Assert.AreEqual(0, view.Rings, "tocou sozinho");

            Player walker = client.LocalClient.PlayerObject.GetComponent<Player>();
            Vector3 line = owner.transform.position + owner.transform.forward * settings.bellPlaceDistance;
            Teleport(walker, line);
            yield return WaitFor(() => view.Rings == 1, "tocar");
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(1, view.Rings, "parado em cima não repete");
            Teleport(walker, line + Vector3.right * 5f);
            yield return new WaitForSeconds(0.3f);
            Teleport(walker, line);
            yield return WaitFor(() => view.Rings == 2, "tocar de novo");
        }

        [TearDown]
        public void Restore()
        {
            if (settings != null) EditorJsonUtility.FromJsonOverwrite(originalSettings, settings);
            Object.DestroyImmediate(floor);
        }

        private static void Teleport(Player player, Vector3 position)
        {
            player.Controller.enabled = false;
            player.transform.position = position;
            player.Controller.enabled = true;
        }
    }
}
#endif
