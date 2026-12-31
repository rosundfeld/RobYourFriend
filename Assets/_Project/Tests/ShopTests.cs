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

        [UnityTest]
        public IEnumerator PaysAndSells()
        {
            settings = AssetDatabase.LoadAssetAtPath<MatchSettingsSO>("Assets/_Project/ScriptableObjects/MatchSettings.asset");
            originalSettings = EditorJsonUtility.ToJson(settings);
            settings.preparationSeconds = 0.2f;
            settings.nightSeconds = 30f;
            settings.resultsSeconds = 0.3f;
            settings.shopSeconds = 3f;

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
            yield return WaitFor(() => view.HasSpoon && view.HasPadlock, "compras");
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(100, view.CashFor(PlayerRole.Thief), "cobrou duas vezes");
            Assert.AreEqual(100, view.CashFor(PlayerRole.Owner));
            Assert.AreEqual(settings.padlockRescueSeconds, match.RescueSeconds(4f));

            Assert.AreEqual(settings.spoonDigMultiplier, match.ServerDigSpeed(thief));
            Assert.AreEqual(1f, match.ServerDigSpeed(owner), "uma colher só");
            Assert.AreEqual(settings.spoonDigMultiplier, match.ServerDigSpeed(thief));
            Assert.IsFalse(match.HasSpoon);

            yield return WaitFor(() => match.Night == 2 && match.Phase == MatchPhase.Night, "segunda noite");
            Assert.IsTrue(match.HasPadlock, "o cadeado vale a partida");
        }

        [TearDown]
        public void Restore()
        {
            if (settings != null) EditorJsonUtility.FromJsonOverwrite(originalSettings, settings);
        }
    }
}
#endif
