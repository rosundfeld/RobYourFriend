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
    /// <summary>Quem sai do jogo preso volta preso.</summary>
    public class RejoinTests : NetworkTestBase
    {
        private GameObject floor;
        private Cell cell;
        private MatchSettingsSO settings;
        private string originalSettings;

        [UnityTest]
        public IEnumerator LeavingDoesNotOpenTheCell()
        {
            settings = AssetDatabase.LoadAssetAtPath<MatchSettingsSO>("Assets/_Project/ScriptableObjects/MatchSettings.asset");
            originalSettings = EditorJsonUtility.ToJson(settings);
            settings.preparationSeconds = 0.2f;
            settings.nightSeconds = 60f;
            floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.position = new Vector3(0f, -0.5f, 0f);
            floor.transform.localScale = new Vector3(40f, 1f, 40f);

            yield return Connect();
            yield return ConnectExtra(); // Segundo ladrão: a partida continua quando o primeiro sai.
            host.LocalClient.PlayerObject.GetComponent<Player>().ServerSetRole(PlayerRole.Owner);
            Player thief = host.ConnectedClients[client.LocalClientId].PlayerObject.GetComponent<Player>();
            thief.PersistentKey = "fulano";

            GameObject kombi = Object.Instantiate(LoadPrefab("Loot/Kombi"), new Vector3(15f, 0f, 15f), Quaternion.identity);
            kombi.GetComponent<NetworkObject>().Spawn(true);
            GameObject jail = Object.Instantiate(LoadPrefab("Prison/Cell"), new Vector3(8f, 0f, 8f), Quaternion.identity);
            jail.GetComponent<NetworkObject>().Spawn(true);
            cell = jail.GetComponent<Cell>();
            GameObject instance = Object.Instantiate(LoadPrefab("Match/MatchManager"));
            MatchManager match = instance.GetComponent<MatchManager>();
            Set(match, "kombi", kombi.GetComponent<Kombi>());
            Set(match, "cell", cell);
            instance.GetComponent<NetworkObject>().Spawn(true);
            match.ServerStartMatch();
            yield return WaitFor(() => match.Phase == MatchPhase.Night, "noite");

            cell.ServerRejail(thief);
            yield return new WaitForSeconds(0.3f);

            ulong id = client.LocalClientId;
            client.Shutdown();
            yield return WaitFor(() => !client.IsListening && !client.ShutdownInProgress
                                       && !host.ConnectedClients.ContainsKey(id), "queda");
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(MatchPhase.Night, match.Phase);
            Assert.IsTrue(client.StartClient());
            yield return WaitFor(() => client.IsConnectedClient && host.ConnectedClientsIds.Count == 3, "volta");

            Player back = host.ConnectedClients[client.LocalClientId].PlayerObject.GetComponent<Player>();
            Assert.IsFalse(back.Stun.IsImprisoned);
            back.PersistentKey = "fulano";
            match.ServerRejoin(back);
            Assert.IsTrue(back.Stun.IsImprisoned, "saiu preso e voltou solto");
            Assert.IsTrue(cell.IsLocked);
        }

        [TearDown]
        public void Restore()
        {
            if (settings != null) EditorJsonUtility.FromJsonOverwrite(originalSettings, settings);
            if (cell != null) Object.DestroyImmediate(cell.gameObject);
            Object.DestroyImmediate(floor);
        }

        private static void Set(MatchManager match, string field, object value) =>
            typeof(MatchManager).GetField(field, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(match, value);
    }
}
#endif
