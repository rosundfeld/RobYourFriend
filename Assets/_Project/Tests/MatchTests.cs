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
    /// <summary>3 noites sem estado residual, vitória do dono, vitória dos ladrões e partida anulada.</summary>
    public class MatchTests : NetworkTestBase
    {
        private static readonly Vector3 KombiPosition = new(-8f, 0f, -8f);

        private GameObject floor;
        private Kombi kombi;
        private MatchManager match;
        private MatchSettingsSO settings;
        private string originalSettings;

        [UnityTest]
        public IEnumerator ThreeNightsAndWinners()
        {
            settings = AssetDatabase.LoadAssetAtPath<MatchSettingsSO>("Assets/_Project/ScriptableObjects/MatchSettings.asset");
            originalSettings = EditorJsonUtility.ToJson(settings);
            settings.preparationSeconds = 1.5f;
            settings.nightSeconds = 3f;
            settings.resultsSeconds = 1f;
            settings.shopSeconds = 0.5f;
            floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.position = new Vector3(0f, -0.5f, 0f);
            floor.transform.localScale = new Vector3(40f, 1f, 40f);

            yield return Connect();
            Player owner = host.LocalClient.PlayerObject.GetComponent<Player>();
            Player thief = host.ConnectedClients[client.LocalClientId].PlayerObject.GetComponent<Player>();
            Player thiefView = client.LocalClient.PlayerObject.GetComponent<Player>();

            kombi = Spawn("Loot/Kombi", KombiPosition).GetComponent<Kombi>();
            GameObject instance = Object.Instantiate(LoadPrefab("Match/MatchManager"));
            match = instance.GetComponent<MatchManager>();
            // A cena liga a Kombi pelo Inspector; no teste, por reflexão.
            typeof(MatchManager).GetField("kombi", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(match, kombi);
            instance.GetComponent<NetworkObject>().Spawn(true);

            match.ServerStartMatch();
            Assert.AreEqual(MatchPhase.Waiting, match.Phase, "começou sem dono");
            owner.ServerSetRole(PlayerRole.Owner);

            // Começa com o ladrão nocauteado: recomeço limpo, inclusive o teleporte pendente.
            thief.Stun.ServerKnockOut(Vector3.zero);
            yield return WaitFor(() => thiefView.Stun.Condition == PlayerCondition.KnockedOut, "nocaute");
            thief.TeleportRpc(new Vector3(5f, 0.1f, 5f));
            match.ServerStartMatch();
            yield return WaitFor(() => thiefView.Stun.IsNormal, "levantou");
            yield return WaitFor(() => Vector3.Distance(thiefView.transform.position, new Vector3(5f, 0f, 5f)) < 0.5f, "teleporte");
            Assert.AreEqual(1, match.Night);
            Assert.AreEqual(settings.lootGoal * 2 / 5, kombi.Goal, "meta com um ladrão só");

            thief.Stun.ServerKnockOut(Vector3.zero);
            Assert.IsTrue(thief.Stun.IsNormal, "golpe na preparação");
            SpawnLoot();
            yield return new WaitForSeconds(1.2f);
            Assert.AreEqual(0, kombi.Total, "depositou na preparação");
            yield return WaitFor(() => kombi.Total > 0, "depósito à noite");
            int firstNight = kombi.Total;

            thief.Stun.ServerImprison();
            yield return WaitFor(() => match.Phase == MatchPhase.Results, "amanhecer");
            Assert.IsFalse(thief.Stun.IsImprisoned, "preso depois do amanhecer");
            yield return WaitFor(() => match.Night == 3 && match.Phase == MatchPhase.Night, "terceira noite");
            yield return WaitFor(() => match.Phase == MatchPhase.Finished, "fim");
            Assert.IsFalse(match.ThievesWon);
            Assert.AreEqual(firstNight, kombi.Total, "o saque acumula entre noites");

            // Revanche: zera e os ladrões batem a meta.
            settings.lootGoal = 1;
            settings.nightSeconds = 30f;
            match.ServerStartMatch();
            Assert.AreEqual(0, kombi.Total);
            SpawnLoot();
            settings.escapeUnlockLoot = 100000;
            yield return WaitFor(() => match.Phase == MatchPhase.Night && kombi.Total > 0, "depósito");
            yield return null;
            Assert.IsFalse(match.EscapeOpen, "fuga aberta abaixo do mínimo");
            settings.escapeUnlockLoot = kombi.StolenTonight; // Exatamente no mínimo já vale.
            yield return WaitFor(() => match.EscapeOpen, "fuga liberada no mínimo");
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(MatchPhase.Night, match.Phase, "a meta encerrou antes do fim da noite");
            int loot = kombi.Total;
            match.ServerEscape(3);
            match.ServerEscape(3);
            Assert.AreEqual(loot + 3 * settings.escapeBonus, kombi.Total, "bônus errado ou duplicado");
            Assert.AreEqual(MatchPhase.Finished, match.Phase);
            Assert.IsTrue(match.ThievesWon);
            MatchManager view = null;
            yield return WaitFor(() => client.SpawnManager.SpawnedObjects.TryGetValue(match.NetworkObjectId, out NetworkObject copy)
                                       && (view = copy.GetComponent<MatchManager>()).Phase == MatchPhase.Finished, "cliente");
            Assert.IsTrue(view.ThievesWon);

            settings.lootGoal = 100000;
            // Todos os ladrões presos: a noite só acaba quando o prazo da polícia vence.
            CombatSettingsSO combat = thief.Stun.Settings;
            string originalCombat = EditorJsonUtility.ToJson(combat);
            combat.policeSeconds = 1.5f;
            combat.soloPoliceSeconds = 1.5f;
            match.ServerStartMatch();
            yield return WaitFor(() => match.Phase == MatchPhase.Night, "noite");
            // Com outro ladrão solto não há contagem; ela começa com o último preso.
            yield return ConnectExtra();
            Player other = ExtraOnServer();
            thief.Stun.ServerImprison();
            yield return new WaitForSeconds(2f);
            Assert.Less(thief.Stun.PoliceSecondsLeft, 0f, "contou com ladrão solto");
            Assert.IsFalse(thief.Stun.IsInPoliceCustody);
            other.Stun.ServerImprison();
            yield return new WaitForSeconds(0.5f);
            Assert.GreaterOrEqual(thief.Stun.PoliceSecondsLeft, 0f, "sem contagem com todos presos");
            other.Stun.ServerFree();
            yield return new WaitForSeconds(1.5f);
            Assert.IsFalse(thief.Stun.IsInPoliceCustody, "outro escapou e a contagem continuou");
            Assert.Less(thief.Stun.PoliceSecondsLeft, 0f);
            thief.Stun.ServerFree();
            yield return DisconnectExtra();

            thief.Stun.ServerImprison();
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(MatchPhase.Night, match.Phase, "preso há pouco já encerrou");
            thief.Stun.ServerFree();
            yield return new WaitForSeconds(1.5f);
            Assert.IsFalse(thief.Stun.IsInPoliceCustody, "fugiu e a contagem continuou");
            Assert.AreEqual(MatchPhase.Night, match.Phase);
            thief.Stun.ServerImprison();
            yield return new WaitForSeconds(1f);
            thief.Stun.ServerImprison(); // Repetido: não reinicia o prazo.
            yield return new WaitForSeconds(0.8f);
            EditorJsonUtility.FromJsonOverwrite(originalCombat, combat);
            Assert.AreEqual(MatchPhase.Results, match.Phase, "todos sob custódia");
            Assert.IsTrue(match.AllArrested);
            Assert.IsFalse(thief.Stun.IsImprisoned, "preso depois do fim da noite");

            match.ServerStartMatch(); // Sem efeito no placar.
            owner.ServerSetRole(PlayerRole.Thief);
            yield return WaitFor(() => match.Phase == MatchPhase.Waiting, "sem dono, anula");
        }

        [TearDown]
        public void Restore()
        {
            if (settings != null) EditorJsonUtility.FromJsonOverwrite(originalSettings, settings);
            Object.DestroyImmediate(floor);
        }

        private static GameObject Spawn(string prefab, Vector3 position)
        {
            GameObject instance = Object.Instantiate(LoadPrefab(prefab), position, Quaternion.identity);
            instance.GetComponent<NetworkObject>().Spawn(true);
            return instance;
        }

        // Cinemático: a cópia do cliente divide o mesmo mundo físico e não pode empurrar o saque.
        private static void SpawnLoot() =>
            Spawn("Loot/LootBox", KombiPosition + Vector3.up * 0.5f).GetComponent<Rigidbody>().isKinematic = true;
    }
}
#endif
