#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.TestTools;

namespace RobYourFriend.Tests
{
    /// <summary>Persegue e derruba o ladrão, descansa, late no colo e morde o dono se arremessado nele.</summary>
    public class GuardDogTests : NetworkTestBase
    {
        private GameObject floor;

        [UnityTest]
        public IEnumerator GuardsBitesAndTurnsOnOwner()
        {
            floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.position = new Vector3(0f, -0.5f, 0f);
            floor.transform.localScale = new Vector3(80f, 1f, 80f);
            yield return Connect();
            Player owner = host.LocalClient.PlayerObject.GetComponent<Player>();
            Player thief = host.ConnectedClients[client.LocalClientId].PlayerObject.GetComponent<Player>();
            Player walker = client.LocalClient.PlayerObject.GetComponent<Player>();
            owner.ServerSetRole(PlayerRole.Owner);
            Teleport(owner, new Vector3(30f, 0f, 30f));
            Teleport(walker, new Vector3(-30f, 0f, -30f));
            yield return new WaitForSeconds(0.5f);

            GameObject instance = Object.Instantiate(LoadPrefab("Traps/GuardDog"), new Vector3(0f, 0.5f, 0f), Quaternion.identity);
            instance.GetComponent<NetworkObject>().Spawn(true);
            var dog = instance.GetComponent<GuardDog>();
            var grabbable = instance.GetComponent<GrabbableObject>();
            yield return WaitFor(() => client.SpawnManager.SpawnedObjects.ContainsKey(dog.NetworkObjectId), "cópia");
            Physics.IgnoreCollision(instance.GetComponent<Collider>(),
                client.SpawnManager.SpawnedObjects[dog.NetworkObjectId].GetComponent<Collider>());
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(DogState.Guarding, dog.State);

            // Ladrão dentro da área: persegue e derruba.
            Teleport(walker, new Vector3(0f, 0f, 6f));
            yield return WaitFor(() => !thief.Stun.IsNormal, "morder o ladrão");

            // Descansando: não ataca de novo.
            thief.Stun.ServerReset();
            yield return new WaitForSeconds(2.5f);
            Assert.IsTrue(thief.Stun.IsNormal, "mordeu sem descansar");

            // Levado pelo ladrão e arremessado no dono.
            Teleport(walker, new Vector3(dog.transform.position.x, 0f, dog.transform.position.z + 1f));
            yield return new WaitForSeconds(0.3f);
            grabbable.ServerGive(thief.Interaction);
            yield return WaitFor(() => dog.State == DogState.Carried, "no colo");
            yield return new WaitForSeconds(0.5f);
            Teleport(owner, thief.transform.position + Vector3.right * 1.5f);
            grabbable.ServerThrow(thief, new Vector3(1f, 0f, 0f), 0f);
            yield return WaitFor(() => !owner.Stun.IsNormal, "morder o dono");

            // Começo de noite: volta ao posto.
            dog.ServerReturnHome();
            yield return new WaitForSeconds(0.3f);
            Assert.Less(Vector3.ProjectOnPlane(dog.transform.position - dog.Home, Vector3.up).magnitude, 1f);
        }

        [TearDown]
        public void Restore() => Object.DestroyImmediate(floor);

        private static void Teleport(Player target, Vector3 position)
        {
            target.Controller.enabled = false;
            target.transform.position = position;
            target.Controller.enabled = true;
        }
    }
}
#endif
