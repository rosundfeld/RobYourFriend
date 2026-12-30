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
            yield return WaitFor(() => owner.Interaction.HeldObject != null, "chinelo na mão");

            // Começa com o ladrão nocauteado: recomeço limpo, inclusive o teleporte pendente.
            thief.Stun.ServerAddDizziness(1000f, Vector3.zero);
            yield return WaitFor(() => thiefView.Stun.Condition == PlayerCondition.KnockedOut, "nocaute");
            thief.TeleportRpc(new Vector3(5f, 0.1f, 5f));
            match.ServerStartMatch();
            yield return WaitFor(() => thiefView.Stun.IsNormal, "levantou");
            yield return WaitFor(() => Vector3.Distance(thiefView.transform.position, new Vector3(5f, 0f, 5f)) < 0.5f, "teleporte");
            Assert.AreEqual(1, match.Night);

            thief.Stun.ServerAddDizziness(1000f, Vector3.zero);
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
            yield return WaitFor(() => match.Phase == MatchPhase.Finished, "meta");
            Assert.IsTrue(match.ThievesWon);
            MatchManager view = null;
            yield return WaitFor(() => client.SpawnManager.SpawnedObjects.TryGetValue(match.NetworkObjectId, out NetworkObject copy)
                                       && (view = copy.GetComponent<MatchManager>()).Phase == MatchPhase.Finished, "cliente");
            Assert.IsTrue(view.ThievesWon);

            settings.lootGoal = 100000;
            match.ServerStartMatch();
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
