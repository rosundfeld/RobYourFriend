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
    /// <summary>Regras do M1: chinelo + vassoura nocauteiam, o dono carrega, o ladrão escapa.</summary>
    public class StunAndCarryTests : NetworkTestBase
    {
        // As duas "telas" vivem no mesmo mundo físico: camadas separadas evitam que uma empurre a outra.
        private const int HostLayer = 30;
        private const int ClientLayer = 31;

        private GameObject floor;
        private CombatSettingsSO settings;
        private string originalSettings;

        [UnityTest]
        public IEnumerator KnockOutCarryAndEscape()
        {
            Physics.IgnoreLayerCollision(HostLayer, ClientLayer, true);
            settings = AssetDatabase.LoadAssetAtPath<CombatSettingsSO>("Assets/_Project/ScriptableObjects/CombatSettings.asset");
            originalSettings = EditorJsonUtility.ToJson(settings);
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
            Teleport(owner, new Vector3(0f, 0f, -3f));

            owner.ServerSetRole(PlayerRole.Owner);
            yield return WaitFor(() => owner.Interaction.HeldObject != null, "chinelo na mão");
            GrabbableObject slipper = owner.Interaction.HeldObject;
            SetLayer(slipper, HostLayer);
            SetLayer(client.SpawnManager.SpawnedObjects[slipper.NetworkObjectId], ClientLayer);

            // Um golpe só não nocauteia.
            owner.GetComponent<OwnerAttack>().RequestThrow();
            yield return WaitFor(() => thief.Stun.DizzinessNormalized > 0.5f, "chinelada");
            Assert.IsTrue(thief.Stun.IsNormal);

            Teleport(owner, thief.transform.position + Vector3.back * 1.3f);
            owner.GetComponent<OwnerAttack>().RequestBroom();
            yield return WaitFor(() => thiefView.Stun.Condition == PlayerCondition.KnockedOut, "nocaute");

            yield return new WaitForSeconds(2f);
            float difference = Vector3.Distance(Pelvis(thief), Pelvis(thiefView));
            Debug.Log($"Diferença do quadril entre telas: {difference:F2} m");
            Assert.Less(difference, 0.5f);

            Teleport(owner, Flat(thief.transform.position) + Vector3.back * 1.2f);
            owner.Carry.RequestPickUp(thief);
            yield return WaitFor(() => thiefView.Stun.Condition == PlayerCondition.Carried, "carregado");
            yield return new WaitForSeconds(0.5f);
            Assert.IsTrue(owner.Carry.IsCarrying);
            Assert.Less(Vector3.Distance(Pelvis(thiefView), thiefView.Carry.CarrierPoint.position), 0.5f);

            owner.Carry.RequestRelease();
            yield return WaitFor(() => thiefView.Stun.Condition == PlayerCondition.KnockedOut, "largado");
            Assert.IsFalse(owner.Carry.IsCarrying);

            // Debater-se: encurta o tempo só para o teste.
            settings.struggleSeconds = 1f;
            yield return new WaitForSeconds(1f);
            Teleport(owner, Flat(thief.transform.position) + Vector3.back * 1.2f);
            owner.Carry.RequestPickUp(thief);
            yield return WaitFor(() => thiefView.Stun.Condition == PlayerCondition.Carried, "carregado de novo");
            MethodInfo struggle = typeof(PlayerCarry).GetMethod("StruggleRpc", BindingFlags.NonPublic | BindingFlags.Instance);
            for (int i = 0; i < 3; i++)
            {
                struggle.Invoke(thiefView.Carry, new object[] { default(RpcParams) });
                yield return new WaitForSeconds(0.4f);
            }
            yield return WaitFor(() => thiefView.Stun.IsNormal, "escapou e levantou");
            Assert.IsFalse(owner.Carry.IsCarrying);
            Assert.Less(Mathf.Abs(thiefView.transform.position.y), 0.3f, "levantou fora do chão");

            thief.Stun.ServerAddDizziness(settings.maxDizziness, Vector3.zero);
            Assert.IsTrue(thief.Stun.IsNormal, "imunidade ao levantar");
        }

        [UnityTest]
        public IEnumerator HostDropsWhileKnockedOutAndClientReconnects()
        {
            yield return Connect();
            Player thief = host.ConnectedClients[client.LocalClientId].PlayerObject.GetComponent<Player>();
            Player thiefView = client.LocalClient.PlayerObject.GetComponent<Player>();
            thief.Stun.ServerAddDizziness(1000f, Vector3.zero);
            yield return WaitFor(() => thiefView.Stun.Condition == PlayerCondition.KnockedOut, "nocaute");

            host.Shutdown();
            yield return WaitFor(() => !client.IsListening && !host.ShutdownInProgress, "queda");
            yield return new WaitForSeconds(0.5f);
            Assert.IsEmpty(Object.FindObjectsByType<PlayerRagdoll>(FindObjectsSortMode.None), "sobrou corpo mole");

            Assert.IsTrue(host.StartHost());
            Assert.IsTrue(client.StartClient());
            yield return WaitFor(() => client.IsConnectedClient, "reconexão");
        }

        [TearDown]
        public void Restore()
        {
            if (settings != null) EditorJsonUtility.FromJsonOverwrite(originalSettings, settings);
            Object.DestroyImmediate(floor);
            Physics.IgnoreLayerCollision(HostLayer, ClientLayer, false);
        }

        private static Vector3 Pelvis(Player player)
        {
            foreach (PlayerRagdoll ragdoll in Object.FindObjectsByType<PlayerRagdoll>(FindObjectsSortMode.None))
                if (ragdoll.Player == player) return ragdoll.Pelvis.position;
            return player.transform.position;
        }

        private static Vector3 Flat(Vector3 position) => new(position.x, 0f, position.z);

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
