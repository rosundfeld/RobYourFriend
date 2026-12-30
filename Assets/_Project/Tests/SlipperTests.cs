#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using Unity.Netcode;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace RobYourFriend.Tests
{
    /// <summary>O arremesso não tromba no dono; chinelo preso na zona da Kombi volta.</summary>
    public class SlipperTests : NetworkTestBase
    {
        private static readonly Vector3 KombiPosition = new(-8f, 0f, -8f);

        private GameObject floor;
        private GameObject kombi;
        private CombatSettingsSO settings;
        private string originalSettings;

        [UnityTest]
        public IEnumerator ThrowIgnoresThrowerAndReturnsFromKombi()
        {
            settings = AssetDatabase.LoadAssetAtPath<CombatSettingsSO>("Assets/_Project/ScriptableObjects/CombatSettings.asset");
            originalSettings = EditorJsonUtility.ToJson(settings);
            settings.slipperReturnSeconds = 1f;
            floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.position = new Vector3(0f, -0.5f, 0f);
            floor.transform.localScale = new Vector3(40f, 1f, 40f);

            yield return Connect();
            Player owner = host.LocalClient.PlayerObject.GetComponent<Player>();
            Player thief = host.ConnectedClients[client.LocalClientId].PlayerObject.GetComponent<Player>();
            kombi = Object.Instantiate(LoadPrefab("Loot/Kombi"), KombiPosition, Quaternion.identity);
            kombi.GetComponent<NetworkObject>().Spawn(true);

            owner.ServerSetRole(PlayerRole.Owner);
            yield return WaitFor(() => owner.Interaction.HeldObject != null, "chinelo na mão");
            GrabbableObject slipper = owner.Interaction.HeldObject;
            Collider shoe = slipper.GetComponentInChildren<Collider>();

            owner.GetComponent<OwnerAttack>().RequestThrow();
            yield return WaitFor(() => !slipper.IsHeld, "arremesso");
            Assert.IsTrue(Physics.GetIgnoreCollision(shoe, owner.Controller), "dono tromba no chinelo");
            Assert.IsFalse(Physics.GetIgnoreCollision(shoe, thief.Controller), "chinelo não acertaria o ladrão");
            yield return new WaitForSeconds(0.7f);
            Assert.IsFalse(Physics.GetIgnoreCollision(shoe, owner.Controller), "colisão não voltou");

            // No chão, dentro da zona.
            slipper.ServerRelease(KombiPosition + Vector3.up, Vector3.zero);
            yield return new WaitForSeconds(0.5f);
            Assert.IsFalse(slipper.IsHeld, "voltou cedo demais");
            yield return WaitFor(() => owner.Interaction.HeldObject == slipper, "volta do chão");

            // Na mão de um ladrão parado na zona.
            Player thiefView = client.LocalClient.PlayerObject.GetComponent<Player>();
            thiefView.Controller.enabled = false;
            thiefView.transform.position = KombiPosition;
            thiefView.Controller.enabled = true;
            yield return WaitFor(() => Vector3.Distance(thief.transform.position, KombiPosition) < 0.5f, "ladrão na zona");
            slipper.ServerRelease(KombiPosition + Vector3.up, Vector3.zero);
            slipper.ServerGive(thief.Interaction);
            Assert.AreSame(slipper, thief.Interaction.HeldObject);
            yield return WaitFor(() => owner.Interaction.HeldObject == slipper, "volta da mão do ladrão");
        }

        [TearDown]
        public void Restore()
        {
            if (settings != null) EditorJsonUtility.FromJsonOverwrite(originalSettings, settings);
            if (kombi != null) Object.DestroyImmediate(kombi);
            Object.DestroyImmediate(floor);
        }
    }
}
#endif
