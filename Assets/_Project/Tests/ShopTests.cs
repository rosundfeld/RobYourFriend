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
            view.Buy(2); // Para o ladrão, 2 é a galinha de borracha, nunca o sino.
            yield return WaitFor(() => view.HasSpoon && view.HasPadlock && view.BellStock == 1, "compras");
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(0, view.CashFor(PlayerRole.Thief), "colher 250 + galinha de borracha 100");
            Assert.AreEqual(1, view.RubberChickensOrdered);
            Assert.AreEqual(1, view.BellStock);
            Assert.AreEqual(0, view.CashFor(PlayerRole.Owner));
            Assert.AreEqual(settings.padlockRescueSeconds, match.RescueSeconds(4f));

            Assert.AreEqual(settings.spoonDigMultiplier, match.ServerDigSpeed(thief));
            Assert.AreEqual(1f, match.ServerDigSpeed(owner), "uma colher só");
            Assert.AreEqual(settings.spoonDigMultiplier, match.ServerDigSpeed(thief));
            Assert.IsFalse(match.HasSpoon);

            yield return WaitFor(() => match.Night == 2 && match.Phase == MatchPhase.Night, "segunda noite");
            Assert.IsTrue(match.HasPadlock, "o cadeado vale a partida");
            Assert.IsNotNull(GameObject.Find("RubberChicken(Clone)"), "a encomenda não chegou");
            Assert.AreEqual(0, match.RubberChickensOrdered);

            // Atalho de teste do host, e a galinha pode ser pega e arremessada.
            match.DebugRubberChicken();
            yield return null;
            GrabbableObject[] rubbers = System.Array.FindAll(Object.FindObjectsByType<GrabbableObject>(FindObjectsSortMode.None),
                item => item.name == "RubberChicken(Clone)" && item.IsServer);
            Assert.AreEqual(2, rubbers.Length, "atalho não criou a galinha");
            rubbers[1].ServerGive(thief.Interaction);
            yield return null;
            Assert.IsTrue(rubbers[1].IsHeld);
            rubbers[1].ServerThrow(thief, Vector3.up, 1f);
            Assert.IsFalse(rubbers[1].IsHeld);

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

            // Balde: sai da loja para a mão, arremessado vira poça, e entrar nela escorrega.
            typeof(MatchManager).GetMethod("ServerPayNight", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(match, null);
            Cash(match, "ownerCash", 1000);
            Invoke(match, "ServerBuySoap", owner);
            Assert.AreEqual(1, match.SoapStock);
            Vector3 aside = line + Vector3.forward * 5f;
            Teleport(walker, aside);
            yield return new WaitForSeconds(1f);
            match.PlaceSoap(); // Vai para a mão do dono.
            yield return WaitFor(() => owner.Interaction.HeldObject != null, "balde na mão");
            Assert.AreEqual(0, match.SoapStock);
            Assert.AreEqual(1, match.SoapsOwned);

            // Arremessado no chão, vira poça.
            // A cópia do cliente divide o mundo físico: sem isto, o balde bate nela na mão.
            GrabbableObject bucket = owner.Interaction.HeldObject;
            yield return WaitFor(() => client.SpawnManager.SpawnedObjects.ContainsKey(bucket.NetworkObjectId), "cópia do balde");
            Physics.IgnoreCollision(bucket.GetComponent<Collider>(),
                client.SpawnManager.SpawnedObjects[bucket.NetworkObjectId].GetComponent<Collider>());
            yield return new WaitForSeconds(0.3f);
            bucket.ServerThrow(owner, owner.transform.forward + Vector3.down * 0.6f, 0.2f);
            yield return WaitFor(() => view.SoapsPlaced == 1, "derramar");
            Assert.AreEqual(1, match.SoapsOwned);
            GameObject puddle = GameObject.Find("SoapPuddle(Clone)");
            Assert.Less(Mathf.Abs(puddle.transform.position.y), 0.05f, "fora do chão");
            Assert.AreEqual(settings.soapRadius, puddle.transform.localScale.x, 0.01f);

            // Cachorro: um por partida, só do dono, solto uma vez.
            thief.Stun.ServerReset();
            Cash(match, "ownerCash", 1000);
            Invoke(match, "ServerBuyDog", thief);
            Assert.IsFalse(match.HasDog, "ladrão comprou");
            Invoke(match, "ServerBuyDog", owner);
            Invoke(match, "ServerBuyDog", owner);
            Assert.AreEqual(1000 - settings.dogCost, match.CashFor(PlayerRole.Owner), "cobrou duas vezes");
            match.PlaceDog();
            match.PlaceDog();
            yield return WaitFor(() => Object.FindObjectsByType<GuardDog>(FindObjectsSortMode.None).Length == 2, "cachorro nas duas telas");
            Assert.IsFalse(match.HasDogToPost);
            Invoke(match, "ServerResetDog");
            yield return WaitFor(() => Object.FindObjectsByType<GuardDog>(FindObjectsSortMode.None).Length == 0, "sumir");

            // Entrando pela borda, andando devagar, escorrega.
            thief.Stun.ServerReset();
            Vector3 center = puddle.transform.position;
            Vector3 outside = center + Vector3.right * (settings.soapRadius + 2f);
            Teleport(walker, outside);
            yield return new WaitForSeconds(1f);
            Assert.IsTrue(thief.Stun.IsNormal, "caiu fora da poça");
            Teleport(walker, center + Vector3.right * (settings.soapRadius - 0.3f));
            yield return WaitFor(() => !thief.Stun.IsNormal, "escorregar");

            // Sala nova: nada da partida anterior sobra.
            Invoke(match, "ServerResetSession");
            Assert.AreEqual(MatchPhase.Waiting, match.Phase);
            Assert.AreEqual(0, match.CashFor(PlayerRole.Thief) + match.CashFor(PlayerRole.Owner), "caixa");
            Assert.AreEqual(0, match.BellsOwned + match.SoapsOwned + match.RubberChickensOrdered, "armadilhas");
            Assert.IsFalse(match.HasPadlock || match.HasSpoon || match.HasCart || match.HasDog, "compras");
        }

        private static void Cash(MatchManager match, string field, int value) =>
            ((NetworkVariable<int>)typeof(MatchManager).GetField(field, BindingFlags.NonPublic | BindingFlags.Instance)
                .GetValue(match)).Value = value;

        private static void Invoke(MatchManager match, string method, params object[] args) =>
            typeof(MatchManager).GetMethod(method, BindingFlags.NonPublic | BindingFlags.Instance).Invoke(match, args);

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
