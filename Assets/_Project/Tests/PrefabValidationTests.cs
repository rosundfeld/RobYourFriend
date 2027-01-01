#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Unity.Netcode;
using UnityEditor;
using UnityEngine;

namespace RobYourFriend.Tests
{
    public class PrefabValidationTests
    {
        private const string ListPath = "Assets/_Project/ScriptableObjects/NetworkPrefabs.asset";

        // Lê o arquivo: em memória o Editor recalcula o hash e esconde o valor repetido que iria para o build.
        [Test]
        public void NetworkPrefabsHaveUniqueSavedHashes()
        {
            var owners = new Dictionary<string, string>();
            foreach (NetworkPrefab entry in AssetDatabase.LoadAssetAtPath<NetworkPrefabsList>(ListPath).PrefabList)
            {
                Assert.IsNotNull(entry.Prefab, $"Entrada vazia em {ListPath}");
                string path = AssetDatabase.GetAssetPath(entry.Prefab);
                string hash = Regex.Match(File.ReadAllText(path), @"GlobalObjectIdHash: (\d+)").Groups[1].Value;
                Assert.IsTrue(hash.Length > 0 && hash != "0", $"{path} sem hash: reserialize o prefab no Editor");
                Assert.IsFalse(owners.TryGetValue(hash, out string other), $"Hash {hash} repetido em {other} e {path}");
                owners.Add(hash, path);
            }
        }

        [Test]
        public void ProjectPrefabsHaveNoMissingScripts()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Project/Prefabs" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                foreach (Transform child in AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponentsInChildren<Transform>(true))
                    Assert.AreEqual(0, GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(child.gameObject),
                        $"Script ausente em {path}/{child.name}");
            }
        }

        // Só os componentes cujas referências ficam dentro do próprio prefab.
        [TestCase("Player/Player", typeof(Player))]
        [TestCase("Prison/Cell", typeof(CellEscape))]
        [TestCase("Van/Van", typeof(Van))]
        public void PrefabReferencesAreFilled(string prefab, System.Type type)
        {
            var component = (MonoBehaviour)AssetDatabase
                .LoadAssetAtPath<GameObject>($"Assets/_Project/Prefabs/{prefab}.prefab").GetComponent(type);
            CollectionAssert.IsEmpty(InspectorCheck.Missing(component));
        }
    }
}
#endif
