#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.TestTools;

namespace RobYourFriend.Tests
{
    /// <summary>Segurar por força (peso, parede, escapar), arremessar, atingir e acertar a cesta.</summary>
    public class PhysicsHandlingTests : NetworkTestBase
    {
        private const int HostLayer = 30;
        private const int ClientLayer = 31;
        private static readonly Vector3 KombiPosition = new(-8f, 0f, -8f);

        private GameObject floor;
        private GameObject wall;

        [UnityTest]
        public IEnumerator WeightWallAndLostGrip()
        {
            yield return Setup();
            Player thief = ClientThiefOnServer();

            GrabbableObject light = Spawn("Loot/LootBox", new Vector3(0f, 1f, 1.6f));
            yield return Separate(light);
            light.ServerGive(thief.Interaction);
            yield return new WaitForSeconds(1.5f);
            Assert.IsTrue(light.IsHeld);
            Assert.Greater(light.transform.position.y, 0.6f, "leve não sustentado");
            Assert.IsFalse(light.GetComponent<Rigidbody>().isKinematic);
            Assert.IsTrue(light.GetComponentInChildren<Collider>().enabled, "colisor desligado");

            // Parede entre o objeto e o jogador que recua: o objeto não atravessa, e escapa.
            wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.transform.position = new Vector3(0f, 2f, 0.8f);
            wall.transform.localScale = new Vector3(8f, 4f, 0.2f);
            Teleport(ClientThiefView(), new Vector3(0f, 0f, -2f));
            float closest = float.MaxValue;
            float deadline = Time.time + 4f;
            while (light.IsHeld && Time.time < deadline)
            {
                closest = Mathf.Min(closest, light.transform.position.z);
                yield return null;
            }
            Assert.Greater(closest, 0.8f, "atravessou a parede");
            Assert.IsFalse(light.IsHeld, "não escapou");
            Object.DestroyImmediate(wall);

            // Mesma força, mais massa: o jogador dá um passo de lado e o pesado demora mais a seguir.
            Teleport(ClientThiefView(), Vector3.zero);
            yield return new WaitForSeconds(0.5f);
            GrabbableObject heavy = Spawn("Loot/LootBarrel", new Vector3(0f, 1f, 1.6f));
            yield return Separate(heavy);
            float lightStep = 0f, heavyStep = 0f;
            yield return Follow(heavy, thief, value => heavyStep = value);
            light.ServerRelease(new Vector3(0f, 1f, 1.6f), Vector3.zero);
            yield return Follow(light, thief, value => lightStep = value);
            Debug.Log($"Passo de lado, 0,3 s depois: leve {lightStep:F2} m, pesado {heavyStep:F2} m");
            Assert.Greater(heavyStep, 0.05f, "pesado não seguiu");
            Assert.Greater(lightStep, heavyStep * 1.3f);
        }

        [UnityTest]
        public IEnumerator ThrowHitsThiefAndScoresBasket()
        {
            yield return Setup();
            Player thrower = ClientThiefOnServer();
            Player target = host.LocalClient.PlayerObject.GetComponent<Player>();
            var kombi = Spawn<Kombi>("Loot/Kombi", KombiPosition);

            // Caixa leve na altura da cabeça do outro ladrão: derruba.
            Teleport(target, new Vector3(0f, 0f, 4f));
            GrabbableObject thrown = Spawn("Loot/LootBox", new Vector3(0f, 1.8f, 1.2f));
            yield return Separate(thrown);
            thrown.ServerGive(thrower.Interaction);
            yield return new WaitForSeconds(1f);
            thrown.ServerThrow(thrower, Vector3.forward, 1f);
            Assert.IsFalse(thrown.IsHeld);
            yield return WaitFor(() => target.Stun.Condition == PlayerCondition.KnockedOut, "cabeçada");
            Assert.IsTrue(target.Stun.HeadHit);

            // No corpo: a leve não derruba, a pesada derruba.
            foreach (string prefab in new[] { "Loot/LootBox", "Loot/LootBarrel" })
            {
                target.Stun.ServerReset();
                Teleport(target, new Vector3(0f, 0f, 4f));
                GrabbableObject hit = Spawn(prefab, new Vector3(0f, 0.9f, 2f));
                yield return Separate(hit);
                hit.ServerGive(thrower.Interaction);
                yield return new WaitForSeconds(1f);
                hit.ServerThrow(thrower, Vector3.forward, 1f);
                hit.GetComponent<Rigidbody>().linearVelocity = Vector3.forward * 8f + Vector3.up;
                yield return new WaitForSeconds(0.5f);
                Assert.AreEqual(prefab == "Loot/LootBox", target.Stun.IsNormal, prefab);
                hit.NetworkObject.Despawn();
            }
            target.Stun.ServerReset();

            // Cesta de ~10 m: a mira é calculada para o teste.
            Teleport(ClientThiefView(), KombiPosition + Vector3.forward * 10f);
            yield return new WaitForSeconds(0.5f);
            GrabbableObject basket = Spawn("Loot/LootBox", KombiPosition + new Vector3(0f, 1.3f, 8.5f));
            yield return Separate(basket);
            basket.ServerGive(thrower.Interaction);
            yield return new WaitForSeconds(0.5f);
            int value = basket.Value;
            basket.ServerThrow(thrower, Vector3.back, 1f);
            Rigidbody body = basket.GetComponent<Rigidbody>();
            const float flight = 1f;
            Vector3 to = KombiPosition + Vector3.up * 0.25f - body.position;
            body.linearVelocity = (to - Physics.gravity * (flight * flight * 0.5f)) / flight;
            yield return WaitFor(() => !basket, "depósito");
            Assert.AreEqual(value + Mathf.RoundToInt(value * 0.10f), kombi.Total);
        }

        // Caixa de lado na cabeça, objeto rápido, pesado e devagar; parado encostado não vale.
        [UnityTest]
        public IEnumerator HeadshotsAreConsistent()
        {
            yield return Setup();
            Player thrower = ClientThiefOnServer();
            Player target = host.LocalClient.PlayerObject.GetComponent<Player>();

            (string prefab, Vector3 from, Vector3 velocity)[] shots =
            {
                ("Loot/LootBox", new Vector3(0f, 1.45f, 1.5f), new Vector3(0f, 1.2f, 8f)),
                ("Loot/LootBox", new Vector3(0.2f, 1.45f, 1.5f), new Vector3(0f, 1.2f, 8f)),
                ("Loot/LootBox", new Vector3(0f, 1.6f, 1.5f), new Vector3(0f, 1.2f, 8f)),
                ("Loot/LootBox", new Vector3(0f, 1.5f, 1f), new Vector3(0f, 0.5f, 20f)),
                ("Loot/LootBarrel", new Vector3(0f, 1.7f, 3f), new Vector3(0f, 1f, 2.5f)),
            };
            foreach ((string prefab, Vector3 from, Vector3 velocity) in shots)
            {
                target.Stun.ServerReset();
                Teleport(target, new Vector3(0f, 0f, 4f));
                GrabbableObject thrown = Spawn(prefab, from);
                yield return Separate(thrown);
                thrown.ServerGive(thrower.Interaction);
                yield return new WaitForSeconds(0.3f);
                thrown.ServerThrow(thrower, Vector3.forward, 1f);
                Rigidbody body = thrown.GetComponent<Rigidbody>();
                body.position = thrown.transform.position = from;
                body.rotation = thrown.transform.rotation = Quaternion.identity;
                body.linearVelocity = velocity;
                body.angularVelocity = Vector3.zero;
                yield return new WaitForSeconds(0.6f);
                Assert.IsFalse(target.Stun.IsNormal, $"{prefab} de {from} a {velocity}");
                Assert.IsTrue(target.Stun.HeadHit);
                thrown.NetworkObject.Despawn();
            }

            // Imune por ter saído da cela, e depois preso: a cabeçada vale do mesmo jeito.
            foreach (bool imprisoned in new[] { false, true })
            {
                target.Stun.ServerReset();
                Teleport(target, new Vector3(0f, 0f, 4f));
                target.Stun.ServerImprison();
                if (!imprisoned) target.Stun.ServerFree();
                Assert.IsFalse(target.Stun.ServerKnockOut(Vector3.zero), "golpe comum passou");
                yield return ThrowAt(thrower, new Vector3(0f, 1.45f, 1.5f), new Vector3(0f, 1.2f, 8f));
                Assert.IsFalse(target.Stun.IsNormal, imprisoned ? "preso" : "imune");
            }

            // Para cima: cai na cabeça de quem jogou.
            target.Stun.ServerReset();
            Teleport(target, new Vector3(10f, 0f, -10f));
            Vector3 above = thrower.transform.position + Vector3.up * 2.2f;
            yield return ThrowAt(thrower, above, Vector3.up * 5f, 2f);
            Assert.IsFalse(thrower.Stun.IsNormal, "a própria cabeça");
            Assert.IsTrue(thrower.Stun.HeadHit);
            thrower.Stun.ServerReset();

            target.Stun.ServerReset();
            Teleport(target, new Vector3(0f, 0f, 4f));
            GrabbableObject resting = Spawn("Loot/LootBox", new Vector3(0f, 2.05f, 4f));
            yield return new WaitForSeconds(1f);
            Assert.IsTrue(target.Stun.IsNormal, "objeto não arremessado nocauteou");
            resting.NetworkObject.Despawn();
        }

        private IEnumerator ThrowAt(Player thrower, Vector3 from, Vector3 velocity, float wait = 0.6f)
        {
            GrabbableObject thrown = Spawn("Loot/LootBox", from);
            yield return Separate(thrown);
            thrown.ServerGive(thrower.Interaction);
            yield return new WaitForSeconds(0.3f);
            thrown.ServerThrow(thrower, Vector3.forward, 1f);
            Rigidbody body = thrown.GetComponent<Rigidbody>();
            body.position = thrown.transform.position = from;
            body.rotation = thrown.transform.rotation = Quaternion.identity;
            body.linearVelocity = velocity;
            body.angularVelocity = Vector3.zero;
            yield return new WaitForSeconds(wait);
            thrown.NetworkObject.Despawn();
        }

        [TearDown]
        public void Restore()
        {
            if (wall != null) Object.DestroyImmediate(wall);
            Object.DestroyImmediate(floor);
            Physics.IgnoreLayerCollision(HostLayer, ClientLayer, false);
        }

        // As duas "telas" dividem o mesmo mundo físico: sem camadas, as cópias se empurram.
        private IEnumerator Setup()
        {
            Physics.IgnoreLayerCollision(HostLayer, ClientLayer, true);
            floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.position = new Vector3(0f, -0.5f, 0f);
            floor.transform.localScale = new Vector3(40f, 1f, 40f);

            yield return Connect();
            Player hostPlayer = host.LocalClient.PlayerObject.GetComponent<Player>();
            SetLayer(hostPlayer, HostLayer);
            SetLayer(ClientThiefOnServer(), HostLayer);
            SetLayer(ClientThiefView(), ClientLayer);
            yield return WaitFor(() => client.SpawnManager.SpawnedObjects.ContainsKey(hostPlayer.NetworkObjectId));
            SetLayer(client.SpawnManager.SpawnedObjects[hostPlayer.NetworkObjectId], ClientLayer);
            Teleport(hostPlayer, new Vector3(10f, 0f, 10f));
        }

        private Player ClientThiefOnServer() => host.ConnectedClients[client.LocalClientId].PlayerObject.GetComponent<Player>();
        private Player ClientThiefView() => client.LocalClient.PlayerObject.GetComponent<Player>();

        private IEnumerator Follow(GrabbableObject grabbable, Player thief, System.Action<float> result)
        {
            grabbable.ServerGive(thief.Interaction);
            yield return new WaitForSeconds(0.3f);
            float start = grabbable.transform.position.x;
            Teleport(ClientThiefView(), Vector3.right);
            yield return WaitFor(() => thief.transform.position.x > 0.9f, "passo de lado");
            yield return new WaitForSeconds(0.3f);
            result(grabbable.transform.position.x - start);
            grabbable.ServerRelease(new Vector3(5f, 1f, 5f + grabbable.Mass), Vector3.zero);
            Teleport(ClientThiefView(), Vector3.zero);
            yield return WaitFor(() => thief.transform.position.x < 0.1f, "volta");
            yield return new WaitForSeconds(0.6f);
        }

        private IEnumerator Separate(GrabbableObject server)
        {
            SetLayer(server, HostLayer);
            NetworkObject copy = null;
            yield return WaitFor(() => client.SpawnManager.SpawnedObjects.TryGetValue(server.NetworkObjectId, out copy));
            SetLayer(copy, ClientLayer);
        }

        private GrabbableObject Spawn(string prefab, Vector3 position) => Spawn<GrabbableObject>(prefab, position);

        private static T Spawn<T>(string prefab, Vector3 position) where T : Component
        {
            GameObject instance = Object.Instantiate(LoadPrefab(prefab), position, Quaternion.identity);
            instance.GetComponent<NetworkObject>().Spawn(true);
            return instance.GetComponent<T>();
        }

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
