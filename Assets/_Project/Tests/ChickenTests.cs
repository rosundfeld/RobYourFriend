#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.TestTools;

namespace RobYourFriend.Tests
{
    /// <summary>Foge, se debate, voa pouco, bica quem arremessa e desmaia de vez.</summary>
    public class ChickenTests : NetworkTestBase
    {
        private GameObject floor;
        private GameObject spawnerObject;
        private Player player;

        [UnityTest]
        public IEnumerator FleesStrugglesPecksAndStaysDown()
        {
            floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.position = new Vector3(0f, -0.5f, 0f);
            floor.transform.localScale = new Vector3(60f, 1f, 60f);
            yield return Connect();
            player = host.LocalClient.PlayerObject.GetComponent<Player>();
            // O outro jogador sai de perto para não assustar a galinha.
            Player other = client.LocalClient.PlayerObject.GetComponent<Player>();
            Teleport(other, new Vector3(20f, 0f, 20f));

            Vector3 home = new Vector3(0f, 0.3f, 10f);
            GrabbableObject chicken = null;
            yield return Spawn(home, spawned => chicken = spawned);
            var brain = chicken.GetComponent<Chicken>();
            Vector3 near = chicken.transform.position;
            Teleport(player, new Vector3(near.x, 0f, near.z - 1.5f));
            yield return WaitFor(() => chicken.transform.position.z > near.z + 1f, "fugir");

            // No colo do ladrão: debate-se e atrasa.
            Teleport(player, new Vector3(chicken.transform.position.x, 0f, chicken.transform.position.z - 0.8f));
            chicken.ServerGive(player.Interaction);
            yield return WaitFor(() => brain.State == ChickenState.Struggling, "debater");
            Assert.Less(chicken.SpeedMultiplier(player.Interaction.Settings), 0.8f);
            yield return new WaitForSeconds(0.5f);

            // Arremesso com força máxima: voa pouco, volta e bica.
            Vector3 from = chicken.transform.position;
            chicken.ServerThrow(player, new Vector3(0f, 0.6f, 1f), 1f);
            yield return WaitFor(() => chicken.LandingPoint != null, "pousar");
            Assert.Less(Vector3.ProjectOnPlane(chicken.LandingPoint.Value - from, Vector3.up).magnitude, 4.5f, "foi longe");
            yield return WaitFor(() => !player.Stun.IsNormal, "bicada");

            // Nocauteada: sem resistência, sem bicada e sem limite de arremesso.
            player.Stun.ServerReset();
            brain.ServerKnockOut(Vector3.zero);
            yield return new WaitForSeconds(0.5f);
            chicken.ServerGive(player.Interaction);
            yield return new WaitForSeconds(0.5f);
            Assert.IsTrue(chicken.IsHeld);
            Assert.AreEqual(ChickenState.KnockedOut, brain.State);
            Assert.AreEqual(1f, chicken.SpeedMultiplier(player.Interaction.Settings));
            chicken.ServerThrow(player, Vector3.forward, 0.3f);
            yield return new WaitForSeconds(1.5f);
            Assert.IsTrue(player.Stun.IsNormal, "desmaiada bicou");
            Assert.AreEqual(ChickenState.KnockedOut, brain.State);

            // Outra noite: a desmaiada fica; partida nova: volta acordada.
            spawnerObject = new GameObject("Spawner");
            spawnerObject.SetActive(false);
            var spawner = spawnerObject.AddComponent<LootSpawner>();
            Set(spawner, "lootPrefabs", new GrabbableObject[0]);
            Set(spawner, "spawnPoints", new Transform[0]);
            ((List<GrabbableObject>)Field(spawner, "chickens")).Add(chicken);
            spawner.ServerRespawn();
            Assert.IsTrue(chicken.IsSpawned && brain.IsKnockedOut, "sumiu na virada da noite");
            spawner.ServerRespawn(newMatch: true);
            Assert.IsFalse(chicken != null && chicken.IsSpawned, "partida nova manteve a desmaiada");
        }

        private IEnumerator Spawn(Vector3 position, System.Action<GrabbableObject> done)
        {
            GameObject instance = Object.Instantiate(LoadPrefab("Loot/Chicken"), position, Quaternion.identity);
            instance.GetComponent<NetworkObject>().Spawn(true);
            ulong id = instance.GetComponent<NetworkObject>().NetworkObjectId;
            // A cópia do cliente divide o mundo físico: sem isto, empurra a do servidor.
            yield return WaitFor(() => client.SpawnManager.SpawnedObjects.ContainsKey(id), "cópia");
            Physics.IgnoreCollision(instance.GetComponent<Collider>(), client.SpawnManager.SpawnedObjects[id].GetComponent<Collider>());
            instance.GetComponent<Rigidbody>().linearVelocity = Vector3.zero;
            yield return new WaitForSeconds(0.5f);
            done(instance.GetComponent<GrabbableObject>());
        }

        [TearDown]
        public void Restore()
        {
            if (spawnerObject != null) Object.DestroyImmediate(spawnerObject);
            Object.DestroyImmediate(floor);
        }

        private static FieldInfo Info(string name) =>
            typeof(LootSpawner).GetField(name, BindingFlags.NonPublic | BindingFlags.Instance);
        private static object Field(LootSpawner spawner, string name) => Info(name).GetValue(spawner);
        private static void Set(LootSpawner spawner, string name, object value) => Info(name).SetValue(spawner, value);

        private static void Teleport(Player target, Vector3 position)
        {
            target.Controller.enabled = false;
            target.transform.position = position;
            target.Controller.enabled = true;
        }
    }
}
#endif
