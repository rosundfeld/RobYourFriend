#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.TestTools;

namespace RobYourFriend.Tests
{
    /// <summary>Entrar, ligar, engatar, dirigir; motorista nocauteado, troca de volante; dono não entra.</summary>
    public class VanTests : NetworkTestBase
    {
        // As duas "telas" dividem o mesmo mundo físico: sem camadas, as cópias se empurram.
        private const int HostLayer = 30;
        private const int ClientLayer = 31;

        private GameObject floor;

        [UnityTest]
        public IEnumerator DrivesAndKnockedDriverLosesControl()
        {
            Physics.IgnoreLayerCollision(HostLayer, ClientLayer, true);
            floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.position = new Vector3(0f, -0.5f, 0f);
            floor.transform.localScale = new Vector3(100f, 1f, 100f);

            yield return Connect();
            Player first = host.LocalClient.PlayerObject.GetComponent<Player>();
            Player second = host.ConnectedClients[client.LocalClientId].PlayerObject.GetComponent<Player>();
            first.ServerSetRole(PlayerRole.Thief);
            second.ServerSetRole(PlayerRole.Owner);
            Place(first, new Vector3(-1.8f, 0f, 0f));
            Place(client.LocalClient.PlayerObject.GetComponent<Player>(), new Vector3(1.8f, 0f, 0f));
            yield return WaitFor(() => second.transform.position.x > 1.7f, "segundo no lugar");

            GameObject instance = Object.Instantiate(LoadPrefab("Van/Van"), Vector3.zero, Quaternion.identity);
            instance.GetComponent<NetworkObject>().Spawn(true);
            var van = instance.GetComponent<Van>();
            NetworkObject copy = null;
            yield return WaitFor(() => client.SpawnManager.SpawnedObjects.TryGetValue(van.NetworkObjectId, out copy));
            SetLayer(van, HostLayer);
            SetLayer(first, HostLayer);
            SetLayer(second, HostLayer);
            foreach (NetworkObject spawned in client.SpawnManager.SpawnedObjects.Values) SetLayer(spawned, ClientLayer);

            Assert.IsFalse(van.ServerEnter(second), "dono entrou");
            Assert.IsTrue(van.ServerEnter(first));
            Assert.AreEqual(Van.DriverSeat, van.SeatOf(first));
            second.ServerSetRole(PlayerRole.Thief);
            Assert.IsTrue(van.ServerEnter(second));
            Assert.AreEqual(1, van.SeatOf(second));
            Assert.IsFalse(van.ServerTakeWheel(second), "tomou volante ocupado");

            Assert.IsFalse(van.EngineOn);
            Assert.IsFalse(van.ServerShift(first, VanGear.First), "engatou desligada");
            yield return Hold(van, first, 0f, true, () => van.EngineOn, "motor");
            Assert.IsTrue(van.ServerShift(first, VanGear.First));
            yield return Hold(van, first, 1f, false, () => van.Speed > 3f, "acelerar");
            Assert.Greater(van.transform.position.z, 0.5f, "não andou");
            Assert.IsFalse(van.ServerExit(first), "desceu em movimento");
            Assert.IsFalse(van.ServerShift(first, VanGear.Reverse), "ré em velocidade");

            first.Stun.ServerKnockOut(Vector3.zero);
            float speed = van.Speed;
            van.ServerSetControls(first, 1f, 0f, false, false);
            yield return new WaitForSeconds(0.3f);
            Assert.Less(van.Speed, speed, "desmaiado continuou acelerando");
            Assert.Greater(van.Speed, 0f, "parou de uma vez");
            Assert.AreEqual(Van.DriverSeat, van.SeatOf(first));

            Assert.IsTrue(van.ServerTakeWheel(second));
            Assert.AreEqual(Van.DriverSeat, van.SeatOf(second));
            Assert.AreEqual(1, van.SeatOf(first));
            Assert.IsTrue(van.EngineOn, "motor apagou na troca");
            Assert.AreEqual(VanGear.First, van.Gear);

            // Atravessar a saída: a Kombi volta à vaga vazia e os ocupantes voltam para perto dela.
            var exit = new GameObject("Exit").AddComponent<EscapeExit>();
            exit.transform.position = van.transform.position + Vector3.forward * 3f;
            first.Stun.ServerReset();
            yield return Hold(van, second, 1f, false, () => van.Occupants == 0, "fuga");
            Object.DestroyImmediate(exit.gameObject);
            Assert.IsFalse(van.EngineOn);
            Assert.Less(van.transform.position.magnitude, 0.1f, "não voltou à vaga");
            yield return WaitFor(() => first.transform.position.magnitude < 4f
                                       && second.transform.position.magnitude < 4f, "ocupantes de volta");

            // Descer parado.
            Place(first, new Vector3(-1.8f, 0f, 0f));
            Assert.IsTrue(van.ServerEnter(first));
            yield return null;
            Assert.IsTrue(van.ServerExit(first), "não desceu");
            Assert.AreEqual(0, van.Occupants);

            // O dono arranca o motorista desmaiado do banco e o leva no ombro, mole.
            yield return new WaitForSeconds(0.3f);
            Place(first, new Vector3(-1.8f, 0f, 0f));
            Assert.IsTrue(van.ServerEnter(first));
            second.ServerSetRole(PlayerRole.Owner);
            Player ownerView = client.LocalClient.PlayerObject.GetComponent<Player>();
            Place(ownerView, new Vector3(-1.8f, 0f, 0.9f));
            yield return WaitFor(() => second.transform.position.x < -1.7f, "dono ao lado");
            // Host e cliente no mesmo processo: daqui em diante a Kombi que vale é a do servidor.
            typeof(Van).GetProperty(nameof(Van.Instance)).SetValue(null, van);
            var ragdoll = first.GetComponentInChildren<PlayerRagdoll>(true);
            first.Stun.ServerReset();
            first.Stun.ServerKnockOut(Vector3.zero);
            yield return null;
            Assert.IsFalse(ragdoll.IsActive, "Ragdoll dentro da Kombi");
            ownerView.Carry.RequestPickUp(first);
            yield return WaitFor(() => first.Carry.IsBeingCarried, "dono tirar do banco");
            Assert.Less(van.SeatOf(first), 0);
            yield return null;
            Assert.IsTrue(ragdoll.IsActive, "saiu do banco sem ficar mole");
        }

        [UnityTest]
        public IEnumerator RunsOverOwnerOnlyWhenFast()
        {
            floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.position = new Vector3(0f, -0.5f, 0f);
            floor.transform.localScale = new Vector3(100f, 1f, 100f);

            yield return Connect();
            Player driver = host.LocalClient.PlayerObject.GetComponent<Player>();
            Player owner = host.ConnectedClients[client.LocalClientId].PlayerObject.GetComponent<Player>();
            Player ownerView = client.LocalClient.PlayerObject.GetComponent<Player>();
            driver.ServerSetRole(PlayerRole.Thief);
            owner.ServerSetRole(PlayerRole.Owner);
            Place(driver, new Vector3(-1.8f, 0f, 0f));
            Place(ownerView, new Vector3(0f, 0f, 2.2f)); // Encostado na frente.
            yield return WaitFor(() => owner.transform.position.z > 2.1f, "dono na frente");

            GameObject instance = Object.Instantiate(LoadPrefab("Van/Van"), Vector3.zero, Quaternion.identity);
            instance.GetComponent<NetworkObject>().Spawn(true);
            var van = instance.GetComponent<Van>();
            NetworkObject copy = null;
            yield return WaitFor(() => client.SpawnManager.SpawnedObjects.TryGetValue(van.NetworkObjectId, out copy));
            SetLayers(van, driver, owner);

            Assert.IsTrue(van.ServerEnter(driver));
            yield return Hold(van, driver, 0f, true, () => van.EngineOn, "motor");
            yield return new WaitForSeconds(0.5f);
            Assert.IsTrue(owner.Stun.IsNormal, "parada nocauteou");

            // Com distância para pegar velocidade.
            Place(ownerView, new Vector3(0f, 0f, 12f));
            yield return WaitFor(() => owner.transform.position.z > 11.9f, "dono longe");
            Assert.IsTrue(van.ServerShift(driver, VanGear.First));
            yield return Hold(van, driver, 1f, false, () => !owner.Stun.IsNormal, "atropelar");
            Assert.Greater(owner.Stun.Impact.z, 0f, "impulso ao contrário");
        }

        private void SetLayers(Van van, Player first, Player second)
        {
            SetLayer(van, HostLayer);
            SetLayer(first, HostLayer);
            SetLayer(second, HostLayer);
            foreach (NetworkObject spawned in client.SpawnManager.SpawnedObjects.Values) SetLayer(spawned, ClientLayer);
            Physics.IgnoreLayerCollision(HostLayer, ClientLayer, true);
        }

        [TearDown]
        public void Restore()
        {
            Object.DestroyImmediate(floor);
            Physics.IgnoreLayerCollision(HostLayer, ClientLayer, false);
        }

        private static void SetLayer(Component root, int layer)
        {
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = layer;
        }

        // O motorista manda o comando a cada quadro, como o teclado faria.
        private static IEnumerator Hold(Van van, Player driver, float throttle, bool key, System.Func<bool> until, string what)
        {
            float deadline = Time.time + 8f;
            while (!until())
            {
                Assert.Less(Time.time, deadline, what);
                van.ServerSetControls(driver, throttle, 0f, false, key);
                yield return null;
            }
        }

        private static void Place(Player player, Vector3 position)
        {
            player.Controller.enabled = false;
            player.transform.position = position;
            player.Controller.enabled = true;
        }
    }
}
#endif
