using System.Collections.Generic;
using UnityEngine;

namespace RobYourFriend
{
    /// <summary>
    /// Monta na cena a planta sorteada. Cada máquina monta a sua a partir da mesma seed:
    /// construções e cobertura não são objetos de rede.
    /// </summary>
    public class MapGenerator : MonoBehaviour
    {
        [SerializeField] private MapSettingsSO settings;
        [Tooltip("Galinheiro da cena: muda de lugar junto com o mapa.")]
        [SerializeField] private Transform coop;

        [Header("Peças da cena (chão e cela mudam com o mapa; as outras só em \"Ajustar cena ao tamanho\")")]
        [SerializeField] private Transform floor;
        [SerializeField] private Transform wallSouth;
        [SerializeField] private Transform wallWest;
        [SerializeField] private Transform wallEast;
        [SerializeField] private Transform wallNorthWestOfGate;
        [SerializeField] private Transform wallNorthEastOfGate;
        [SerializeField] private Transform escapeExit;
        [SerializeField] private Transform van;
        [SerializeField] private Transform dropZone;
        [SerializeField] private Transform cell;
        [SerializeField] private Transform[] spawnPoints;
        [Tooltip("Marcas de pneu, em pares, da entrega até o portão.")]
        [SerializeField] private Transform tireTracks;

        private readonly List<GameObject> built = new();

        public MapSettingsSO Settings => settings;
        public MapLayout Layout { get; private set; }

        private void OnValidate()
        {
            if (gameObject.scene.IsValid()) InspectorCheck.Warn(this); // No prefab solto as peças são da cena.
        }

        public void Build(int seed)
        {
            if (Layout != null && Layout.Seed == seed) return;
            foreach (GameObject old in built)
            {
                old.SetActive(false); // Destroy só vale no fim do quadro.
                Destroy(old);
            }
            built.Clear();

            Layout = MapLayout.Generate(seed, settings);
            CarveFloor();
            // A cela da cena vai para o porão da casa; as regras dela são todas relativas a ela.
            cell.SetPositionAndRotation(Layout.CellPosition, Layout.House.Rotation);
            foreach (MapLayout.Placement building in Layout.Buildings)
                built.Add(Instantiate(building.Prefab.gameObject, building.Position, building.Rotation, transform));
            foreach (MapLayout.Placement structure in Layout.Structures)
                built.Add(Instantiate(structure.Prefab.gameObject, structure.Position, structure.Rotation, transform));
            foreach (Vector3 position in Layout.Crates)
                built.Add(Instantiate(settings.crates, position, Quaternion.identity, transform));
            foreach (Vector3 position in Layout.Trees)
                built.Add(Instantiate(settings.tree, position, Quaternion.identity, transform));
            foreach (Vector3 position in Layout.Corn)
                built.Add(Instantiate(settings.cornPatch, position, Quaternion.identity, transform));
            for (int i = 1; i < Layout.Buildings.Count; i++)
                Lay(Layout.Buildings[i].Outside(Layout.Buildings[i].Prefab.Doors[0]), Layout.OwnerStart);
            Lay(Layout.CoopPosition, Layout.OwnerStart);
            if (coop != null) coop.position = Layout.CoopPosition;
            Physics.SyncTransforms();
            Debug.Log($"Mapa montado com a seed {seed}.");
        }

        // O chão da cena vira um molde: no lugar entram pedaços que contornam o porão.
        private void CarveFloor()
        {
            var renderer = floor.GetComponent<Renderer>();
            var collider = floor.GetComponent<Collider>();
            renderer.enabled = true;
            collider.enabled = true;
            float half = settings.size * 0.5f;
            foreach (Rect piece in MapLayout.Carve(new Rect(-half, -half, settings.size, settings.size), Layout.GroundHoles()))
            {
                GameObject slab = Instantiate(floor.gameObject, transform);
                slab.transform.position = new Vector3(piece.center.x, floor.position.y, piece.center.y);
                slab.transform.localScale = new Vector3(piece.width, floor.localScale.y, piece.height);
                built.Add(slab);
            }
            renderer.enabled = false;
            collider.enabled = false;
        }

        private void Lay(Vector3 from, Vector3 to)
        {
            Vector3 way = to - from;
            way.y = 0f;
            GameObject strip = Instantiate(settings.path, from + way * 0.5f, Quaternion.LookRotation(way), transform);
            strip.transform.localScale = new Vector3(1f, 1f, way.magnitude);
            built.Add(strip);
        }

        /// <summary>Editor: reposiciona muro, portão, Kombi, cela e nascimentos conforme o MapSettings.</summary>
        [ContextMenu("Ajustar cena ao tamanho")]
        public void FitScene()
        {
            float size = settings.size, half = size * 0.5f;
            float gateLeft = settings.gateX - 2f, gateRight = settings.gateX + 2f;
            Fit(floor, new Vector3(0f, -0.5f, 0f), new Vector3(size, 1f, size));
            Fit(wallSouth, new Vector3(0f, 1f, -half), new Vector3(size, 2f, 0.5f));
            Fit(wallWest, new Vector3(-half, 1f, 0f), new Vector3(0.5f, 2f, size));
            Fit(wallEast, new Vector3(half, 1f, 0f), new Vector3(0.5f, 2f, size));
            Fit(wallNorthWestOfGate, new Vector3((-half + gateLeft) * 0.5f, 1f, half), new Vector3(gateLeft + half, 2f, 0.5f));
            Fit(wallNorthEastOfGate, new Vector3((half + gateRight) * 0.5f, 1f, half), new Vector3(half - gateRight, 2f, 0.5f));
            escapeExit.position = new Vector3(settings.gateX, 0f, half + 2f);
            van.position = settings.vanStart;
            dropZone.position = new Vector3(settings.dropZone.x, dropZone.position.y, settings.dropZone.z);
            cell.position = settings.center; // Em jogo vai para o porão.
            for (int i = 0; i < spawnPoints.Length; i++)
                spawnPoints[i].position = settings.thiefStart + new Vector3((i - 2) * 1.5f, 0.1f, 0f);

            int pairs = tireTracks.childCount / 2;
            for (int i = 0; i < pairs * 2; i++)
            {
                Transform tread = tireTracks.GetChild(i);
                float z = Mathf.Lerp(settings.dropZone.z, half - 1f, i / 2 / (pairs - 1f));
                tread.SetPositionAndRotation(
                    new Vector3(settings.gateX + (i % 2 == 0 ? -0.8f : 0.8f), tread.position.y, z), Quaternion.identity);
            }
        }

        private static void Fit(Transform piece, Vector3 position, Vector3 scale)
        {
            piece.position = position;
            piece.localScale = scale;
        }
    }
}
