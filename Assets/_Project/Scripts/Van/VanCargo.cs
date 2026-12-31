using System.Collections.Generic;
using UnityEngine;

namespace RobYourFriend
{
    /// <summary>
    /// Saque já entregue, empilhado em miniatura na traseira da Kombi. Só visual: sem colisor nem rede.
    /// Cada miniatura copia as malhas do prefab de saque que tem o mesmo valor.
    /// </summary>
    public class VanCargo : MonoBehaviour
    {
        [Tooltip("Prefabs de saque que podem aparecer na carga.")]
        [SerializeField] private GrabbableObject[] sources;

        [Header("Arrumação")]
        [Tooltip("Canto da primeira miniatura, em relação a este objeto.")]
        [SerializeField] private Vector3 origin = new(-0.63f, 1.06f, -1.5f);
        [SerializeField] private Vector3 spacing = new(0.42f, 0.32f, 0.35f);
        [Tooltip("Miniaturas na largura e no comprimento; depois sobe uma camada.")]
        [SerializeField] private Vector2Int grid = new(4, 2);
        // shortcut: o que passar de 5 camadas não aparece; a meta é batida bem antes.
        [SerializeField, Min(1)] private int layers = 5;
        [Tooltip("Maior lado de cada miniatura, em metros.")]
        [SerializeField] private float itemSize = 0.32f;

        private readonly List<GameObject> shown = new();

        public int Count => shown.Count;

        public void Clear()
        {
            foreach (GameObject item in shown)
                if (Application.isPlaying) Destroy(item);
                else DestroyImmediate(item);
            shown.Clear();
        }

        public void Add(int value)
        {
            int index = shown.Count;
            var item = new GameObject("Carga " + value);
            item.transform.SetParent(transform, false);
            shown.Add(item); // Conta mesmo sem lugar ou sem modelo, para acompanhar a lista da rede.

            int perLayer = grid.x * grid.y;
            if (index >= perLayer * layers) return;
            item.transform.localPosition = origin + Vector3.Scale(spacing,
                new Vector3(index % grid.x, index / perLayer, index % perLayer / grid.x));

            foreach (GrabbableObject source in sources)
            {
                if (source.Value != value) continue;
                Copy(source.transform, item.transform);
                return;
            }
        }

        private static Vector3 Abs(Vector3 v) => new(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));

        private void Copy(Transform source, Transform item)
        {
            var model = new GameObject("Modelo").transform;
            model.SetParent(item, false);
            Bounds bounds = default;
            bool first = true;
            foreach (MeshFilter filter in source.GetComponentsInChildren<MeshFilter>())
            {
                if (!filter.TryGetComponent(out MeshRenderer renderer) || !renderer.enabled) continue;
                Matrix4x4 local = source.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                var part = new GameObject(filter.name, typeof(MeshFilter), typeof(MeshRenderer)).transform;
                part.SetParent(model, false);
                part.localPosition = local.GetPosition();
                part.localRotation = local.rotation;
                part.localScale = local.lossyScale;
                part.GetComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
                part.GetComponent<MeshRenderer>().sharedMaterials = renderer.sharedMaterials;

                Vector3 size = filter.sharedMesh.bounds.size;
                var box = new Bounds(part.localPosition,
                    Abs(part.localRotation * Vector3.Scale(size, part.localScale)));
                if (first) bounds = box;
                else bounds.Encapsulate(box);
                first = false;
            }
            if (first) return;

            float scale = itemSize / Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z, 0.01f);
            model.localScale = Vector3.one * scale;
            model.localPosition = -bounds.center * scale;
        }
    }
}
