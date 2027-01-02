#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using System.Text;
using NUnit.Framework;
using Unity.Netcode;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace RobYourFriend.Tests
{
    public class MapTests
    {
        private static readonly LootSize[] Sizes =
        {
            LootSize.Large, LootSize.Small, LootSize.Medium, LootSize.Small, LootSize.Large,
            LootSize.Medium, LootSize.Small, LootSize.Medium, LootSize.Small, LootSize.Small,
        };

        [Test]
        public void SameSeedSameMapAndEverySeedIsPlayable()
        {
            var settings = AssetDatabase.LoadAssetAtPath<MapSettingsSO>("Assets/_Project/ScriptableObjects/MapSettings.asset");
            Assert.AreEqual(Describe(7, settings), Describe(7, settings), "mesma seed, mapas diferentes");
            Assert.AreNotEqual(Describe(7, settings), Describe(8, settings), "seed não muda o mapa");

            for (int seed = 1; seed <= 300; seed++)
            {
                MapLayout layout = MapLayout.Generate(seed, settings);
                Assert.IsTrue(layout.IsValid(), $"seed {seed} sem rota");
                Assert.GreaterOrEqual(layout.Crates.Count, settings.crateCount / 2, $"seed {seed} sem cobertura");
                Assert.GreaterOrEqual(layout.Trees.Count, settings.treeCount / 2, $"seed {seed} sem árvores");
                Assert.GreaterOrEqual(layout.Yard.width, 20f, $"seed {seed} sem pátio");
                foreach (Vector3 solid in layout.Crates.Concat(layout.Trees))
                    Assert.IsFalse(layout.Yard.Contains(new Vector2(solid.x, solid.z)), $"seed {seed}: obstáculo no pátio");
                for (int i = 0; i < layout.Buildings.Count; i++)
                {
                    Assert.IsFalse(layout.Buildings[i].Footprint.Overlaps(layout.Yard), $"seed {seed}: prédio no pátio");
                    for (int j = 0; j < i; j++)
                        Assert.GreaterOrEqual(Gap(layout.Buildings[i].Footprint, layout.Buildings[j].Footprint),
                            settings.buildingGap - 0.01f, $"seed {seed}: construções coladas");
                }
                Assert.GreaterOrEqual(layout.Structures.Count, 16, $"seed {seed}: mapa vazio");
                var all = layout.Buildings.Concat(layout.Structures).ToList();
                for (int i = layout.Buildings.Count; i < all.Count; i++)
                {
                    Assert.IsFalse(all[i].Footprint.Overlaps(layout.Yard), $"seed {seed}: estrutura no pátio");
                    for (int j = 0; j < i; j++)
                        Assert.GreaterOrEqual(Gap(all[i].Footprint, all[j].Footprint), settings.structureGap - 0.01f,
                            $"seed {seed}: estrutura sobreposta");
                }
                Assert.AreEqual(-3f, layout.CellPosition.y, 0.01f, $"seed {seed}: cela fora do porão");
                Assert.IsTrue(layout.House.Footprint.Contains(new Vector2(layout.CellPosition.x, layout.CellPosition.z)),
                    $"seed {seed}: cela fora da casa");
                float ground = 0f;
                foreach (Rect piece in MapLayout.Carve(new Rect(-50f, -50f, 100f, 100f), layout.GroundHoles()))
                    ground += piece.width * piece.height;
                Assert.AreEqual(100f * 100f - 12f * 10f - 4.5f * 1.9f, ground, 0.5f, $"seed {seed}: recorte do chão");
                Vector3[] loot = layout.LootPositions(Sizes);
                for (int i = 0; i < loot.Length; i++)
                {
                    Assert.Less(Vector3.Distance(loot[i], layout.CellPosition), 47f, $"seed {seed}: saque longe da cela");
                    Assert.Greater(Vector3.Distance(loot[i], settings.dropZone), 25f, $"seed {seed}: saque perto da Kombi");
                    for (int j = 0; j < i; j++)
                        Assert.Greater(Vector3.Distance(loot[i], loot[j]), 0.9f, $"seed {seed}: saques empilhados");
                }
            }
        }

        [Test]
        public void CornIsPassableAndBendsUnderTheVan()
        {
            var settings = AssetDatabase.LoadAssetAtPath<MapSettingsSO>("Assets/_Project/ScriptableObjects/MapSettings.asset");
            GameObject patch = Object.Instantiate(settings.cornPatch);
            Assert.IsEmpty(patch.GetComponentsInChildren<Collider>(), "milho com colisor");

            var van = new GameObject("Van").transform;
            CornPatch corn = patch.GetComponent<CornPatch>();
            Transform stalk = corn.Stalks[0];
            van.position = stalk.position;

            corn.Tick(van, 0f, 0.1f);
            Assert.Less(Quaternion.Angle(stalk.rotation, Quaternion.identity), 1f, "parada não amassa");
            corn.Tick(van, 5f, 0.1f);
            Assert.Greater(Vector3.Dot(stalk.up, van.forward), 0.7f, "devia deitar para a frente");
            corn.Tick(null, 0f, 10f);
            Assert.Less(Quaternion.Angle(stalk.rotation, Quaternion.identity), 1f, "devia levantar");

            Object.DestroyImmediate(van.gameObject);
            Object.DestroyImmediate(patch);
        }

        [UnityTest]
        public IEnumerator HostBuildsTheMapInTheGameScene()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/_Project/Scenes/Game.unity",
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;

            NetworkManager network = NetworkManager.Singleton;
            Assert.IsTrue(network.StartHost());
            yield return new WaitForSeconds(2f); // Tempo de o saque assentar.

            MapGenerator map = Object.FindAnyObjectByType<MapGenerator>();
            Assert.NotNull(map.Layout, "mapa não montado");
            Assert.AreEqual(MatchManager.Instance.MapSeed, map.Layout.Seed);

            int loot = 0;
            foreach (GrabbableObject item in Object.FindObjectsByType<GrabbableObject>(FindObjectsSortMode.None))
            {
                Vector3 at = item.transform.position;
                Assert.Greater(at.y, -0.5f, $"{item.name} atravessou o chão");
                Assert.Less(Mathf.Max(Mathf.Abs(at.x), Mathf.Abs(at.z)), map.Settings.size * 0.5f, $"{item.name} fora do muro");
                loot++;
            }
            Assert.GreaterOrEqual(loot, 13);
            VanCargo cargo = Object.FindAnyObjectByType<VanCargo>();
            Assert.NotNull(cargo, "Kombi sem carga visível");
            cargo.Add(150);
            cargo.Add(600);
            Assert.AreEqual(2, cargo.Count);
            Assert.IsNotEmpty(cargo.GetComponentsInChildren<MeshRenderer>(), "miniatura sem malha");
            Assert.IsEmpty(cargo.GetComponentsInChildren<Collider>(), "miniatura com colisor");
            Assert.NotNull(new SerializedObject(Object.FindAnyObjectByType<Kombi>()).FindProperty("cargo").objectReferenceValue,
                "área de entrega sem a carga");
            Assert.AreEqual(map.Settings.size, GameObject.Find("Floor").transform.localScale.x, "cena fora do tamanho");
        }

        // Mesmo com o teste falhando, a cena do jogo não pode sobrar para os outros testes.
        [UnityTearDown]
        public IEnumerator UnloadGameScene()
        {
            NetworkManager network = NetworkManager.Singleton;
            if (!SceneManager.GetSceneByName("Game").isLoaded) yield break;
            if (network != null) network.Shutdown();
            if (network != null) yield return new WaitUntil(() => !network.ShutdownInProgress && !network.IsListening);
            SceneManager.CreateScene("Vazia");
            yield return SceneManager.UnloadSceneAsync("Game");
            if (network != null) Object.Destroy(network.gameObject);
        }

        // Um personagem com o mesmo corpo do jogador desce e sobe pelas duas entradas, nas quatro rotações.
        [UnityTest]
        public IEnumerator BothBasementEntrancesWork()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/_Project/Scenes/Game.unity",
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            MapGenerator map = Object.FindAnyObjectByType<MapGenerator>();
            Cell cell = Object.FindAnyObjectByType<Cell>();

            var turns = new System.Collections.Generic.HashSet<int>();
            for (int seed = 1; turns.Count < 4 && seed < 60; seed++)
            {
                if (!turns.Add(Mathf.RoundToInt(MapLayout.Generate(seed, map.Settings).House.Rotation.eulerAngles.y))) continue;
                map.Build(seed);
                yield return null;
                MapLayout.Placement house = map.Layout.House;
                Assert.AreEqual(map.Layout.CellPosition, cell.transform.position);
                Assert.IsTrue(cell.Contains(cell.transform.position + Vector3.up * 0.9f));
                Assert.IsFalse(cell.Contains(cell.transform.position + Vector3.up * 3.9f), "térreo conta como cela");

                var walker = new GameObject("Walker").AddComponent<CharacterController>();
                walker.height = 1.8f;
                walker.radius = 0.35f;
                walker.center = new Vector3(0f, 0.9f, 0f);
                Vector3 At(float x, float y, float z) => house.Position + house.Rotation * new Vector3(x, y, z);

                // Alçapão da sala até a frente da cela, e saída pela escada de fora.
                yield return Walk(walker, At(-5f, 0.1f, -3.6f), 0f,
                    At(-5f, -3f, 2.8f), At(-2.5f, -3f, 3.5f), At(-2.5f, -3f, -3.8f), At(0.5f, -3f, -3.8f),
                    At(4.8f, -3f, -3.8f), At(4.8f, -3f, 0f), At(11.8f, 0f, 0f));
                // E o caminho contrário.
                yield return Walk(walker, At(11.8f, 0.1f, 0f), 0f,
                    At(4.8f, -3f, 0f), At(4.8f, -3f, -3.8f), At(-2.5f, -3f, -3.8f), At(-2.5f, -3f, 3.5f),
                    At(-5f, -3f, 2.8f), At(-5f, 0f, -3.6f));
                Object.Destroy(walker.gameObject);
            }
            Assert.AreEqual(4, turns.Count, "não cobriu as quatro rotações");
        }

        private static IEnumerator Walk(CharacterController walker, Vector3 start, float fall, params Vector3[] way)
        {
            walker.enabled = false;
            walker.transform.position = start;
            walker.enabled = true;
            foreach (Vector3 point in way)
            {
                float left = 12f;
                while (Vector3.ProjectOnPlane(point - walker.transform.position, Vector3.up).magnitude > 0.2f)
                {
                    Vector3 flat = Vector3.ProjectOnPlane(point - walker.transform.position, Vector3.up).normalized * 4f;
                    fall = walker.isGrounded ? -2f : fall - 20f * 0.02f;
                    walker.Move((flat + Vector3.up * fall) * 0.02f);
                    left -= 0.02f;
                    Assert.Greater(left, 0f, $"preso em {walker.transform.position} indo para {point}");
                }
                for (int i = 0; i < 20; i++) walker.Move(Vector3.down * 0.05f);
                Assert.AreEqual(point.y, walker.transform.position.y, 0.35f, $"altura errada em {point}");
                yield return null;
            }
        }

        private static float Gap(Rect a, Rect b) => Mathf.Max(
            Mathf.Max(a.xMin - b.xMax, b.xMin - a.xMax), Mathf.Max(a.yMin - b.yMax, b.yMin - a.yMax));

        private static string Describe(int seed, MapSettingsSO settings)
        {
            MapLayout layout = MapLayout.Generate(seed, settings);
            var text = new StringBuilder();
            foreach (MapLayout.Placement building in layout.Buildings.Concat(layout.Structures))
                text.Append(building.Prefab.name).Append(building.Position).Append(building.Rotation);
            text.Append(layout.CoopPosition);
            foreach (Vector3 point in layout.Crates) text.Append(point);
            foreach (Vector3 point in layout.Corn.Concat(layout.Trees)) text.Append(point);
            text.Append(layout.Yard);
            foreach (Vector3 point in layout.LootPositions(Sizes)) text.Append(point);
            return text.ToString();
        }
    }
}
#endif
