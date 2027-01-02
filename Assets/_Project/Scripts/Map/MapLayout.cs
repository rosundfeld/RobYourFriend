using System.Collections.Generic;
using UnityEngine;
using Random = System.Random;

namespace RobYourFriend
{
    /// <summary>
    /// Planta do mapa a partir de uma seed. Sem objetos de cena: a mesma seed dá a mesma planta
    /// em todas as máquinas. Muro, portão, Kombi e nascimento dos ladrões são fixos; o resto é sorteado, e a cela vai no porão da casa.
    /// </summary>
    public class MapLayout
    {
        private const float EdgeMargin = 4f;
        private const float CoverClearance = 2f;
        private const float CornSpacing = 4.5f;
        private const float VanClearance = 1.5f; // Meia largura da Kombi com folga.
        private const float MaxLootFromCell = 42f; // GDD 14: saque perto da cela.
        private static readonly Vector2 CoopSize = new(5f, 5f);
        private static readonly Vector2 SpawnSize = new(8f, 8f);

        public readonly struct Placement
        {
            public readonly MapBuilding Prefab;
            public readonly Vector3 Position;
            public readonly Quaternion Rotation;

            public Placement(MapBuilding prefab, Vector3 position, Quaternion rotation)
            {
                Prefab = prefab;
                Position = position;
                Rotation = rotation;
            }

            public Vector3 World(Transform child) =>
                Position + Rotation * Prefab.transform.InverseTransformPoint(child.position);

            /// <summary>Ponto do lado de fora de um vão.</summary>
            public Vector3 Outside(Transform door)
            {
                Vector3 position = World(door);
                Vector3 away = position - Position;
                // Perpendicular à parede do vão, não na direção do centro.
                Vector3 local = Quaternion.Inverse(Rotation) * away;
                Vector3 normal = Mathf.Abs(local.x) / Prefab.Size.x > Mathf.Abs(local.z) / Prefab.Size.y
                    ? new Vector3(Mathf.Sign(local.x), 0f, 0f)
                    : new Vector3(0f, 0f, Mathf.Sign(local.z));
                return position + Rotation * normal * 1.5f;
            }

            public Rect Footprint => FootprintOf(Position, Prefab.LocalFootprint, Rotation);
        }

        /// <summary>A casa é sempre a primeira construção.</summary>
        public Placement House => Buildings[0];
        public Vector3 CellPosition => House.World(House.Prefab.CellAnchor);
        public Vector3 OwnerStart => House.Outside(House.Prefab.Doors[0]);

        /// <summary>Recortes do terreno, já no mundo.</summary>
        public IEnumerable<Rect> GroundHoles()
        {
            foreach (Placement building in Buildings)
                foreach (Rect hole in building.Prefab.GroundHoles)
                    yield return FootprintOf(building.Position, hole, building.Rotation);
        }

        /// <summary>O retângulo menos os recortes, em pedaços que não se sobrepõem.</summary>
        public static List<Rect> Carve(Rect area, IEnumerable<Rect> holes)
        {
            var pieces = new List<Rect> { area };
            foreach (Rect hole in holes)
            {
                var next = new List<Rect>();
                foreach (Rect piece in pieces)
                {
                    if (!piece.Overlaps(hole))
                    {
                        next.Add(piece);
                        continue;
                    }
                    float left = Mathf.Max(piece.xMin, hole.xMin), right = Mathf.Min(piece.xMax, hole.xMax);
                    void Keep(float xMin, float yMin, float xMax, float yMax)
                    {
                        if (xMax - xMin > 0.01f && yMax - yMin > 0.01f) next.Add(Rect.MinMaxRect(xMin, yMin, xMax, yMax));
                    }
                    Keep(piece.xMin, piece.yMin, left, piece.yMax);
                    Keep(right, piece.yMin, piece.xMax, piece.yMax);
                    Keep(left, piece.yMin, right, hole.yMin);
                    Keep(left, hole.yMax, right, piece.yMax);
                }
                pieces = next;
            }
            return pieces;
        }

        public int Seed { get; private set; }
        public readonly List<Placement> Buildings = new();
        /// <summary>Estruturas extras: enchem o mapa; não entram nas regras da casa nem do porão.</summary>
        public readonly List<Placement> Structures = new();
        public Vector3 CoopPosition { get; private set; }
        /// <summary>Pátio livre para manobrar.</summary>
        public Rect Yard { get; private set; }
        public readonly List<Vector3> Crates = new();
        public readonly List<Vector3> Trees = new();
        public readonly List<Vector3> Corn = new();

        private MapSettingsSO settings;
        private float Half => settings.size * 0.5f;
        private Rect Road => new(settings.gateX - settings.roadWidth * 0.5f, -Half, settings.roadWidth, settings.size);

        public static MapLayout Generate(int seed, MapSettingsSO settings)
        {
            var layout = new MapLayout { Seed = seed, settings = settings };
            var random = new Random(seed);
            for (int attempt = 0; attempt < 200; attempt++)
            {
                if (!layout.PlaceLandmarks(random)) continue;
                layout.PlaceStructures(random);
                layout.PlaceCover(random);
                if (layout.IsValid()) return layout;
            }
            Debug.LogError($"Seed {seed}: não coube um mapa válido. Reveja o MapSettings.");
            return layout;
        }

        private bool PlaceLandmarks(Random random)
        {
            Buildings.Clear();
            var taken = new List<Rect>
            {
                FootprintOf(settings.thiefStart, SpawnSize, Quaternion.identity),
            };

            MapBuilding[] prefabs = { settings.house, settings.garage, settings.barn };
            for (int i = 0; i < prefabs.Length; i++)
            {
                bool isHouse = i == 0;
                Vector2 ring = isHouse ? new Vector2(0f, settings.houseRing) : settings.ringFromCenter;
                float distance = prefabs[i] == settings.barn ? settings.minLootDistance : settings.minValuableDistance;
                Quaternion rotation = Quaternion.Euler(0f, 90f * random.Next(4), 0f);
                if (!TryPlace(random, prefabs[i].LocalFootprint, rotation, ring, distance, taken, out Vector3 position))
                    return false;
                Buildings.Add(new Placement(prefabs[i], position, rotation));
            }
            if (!TryPlace(random, Centered(CoopSize), Quaternion.identity, settings.ringFromCenter,
                    settings.minLootDistance, taken, out Vector3 coop))
                return false;
            CoopPosition = coop;

            // O pátio pode ficar em qualquer lugar livre, inclusive perto da Kombi.
            Vector2 size = Vector2.one * settings.yardSize;
            float reach = Half - settings.yardSize * 0.5f - 2f;
            for (int tries = 0; tries < 300; tries++)
            {
                var center = new Vector3(Between(random, -reach, reach), 0f, Between(random, -reach, reach));
                Rect yard = FootprintOf(center, size, Quaternion.identity);
                if (taken.Exists(other => other.Overlaps(yard))) continue;
                Yard = yard;
                return true;
            }
            return false;
        }

        // Uma por quadrado da grade, em ordem sorteada; o que não couber num vai para o seguinte.
        private void PlaceStructures(Random random)
        {
            Structures.Clear();
            var wanted = new List<MapBuilding>();
            foreach (StructureEntry entry in settings.structures ?? System.Array.Empty<StructureEntry>())
                for (int i = 0; i < Mathf.RoundToInt(entry.count * settings.density); i++)
                    if (entry.prefab != null) wanted.Add(entry.prefab);
            Shuffle(random, wanted);

            var squares = new List<Vector2Int>();
            for (int x = 0; x < settings.structureGrid; x++)
                for (int z = 0; z < settings.structureGrid; z++) squares.Add(new Vector2Int(x, z));
            Shuffle(random, squares);

            float side = (float)settings.size / settings.structureGrid;
            int next = 0;
            foreach (MapBuilding prefab in wanted)
                for (int tried = 0; tried < squares.Count; tried++)
                {
                    Vector2Int square = squares[next++ % squares.Count];
                    if (TryPlaceStructure(random, prefab, new Vector2(square.x * side - Half, square.y * side - Half), side))
                        break;
                }
        }

        private bool TryPlaceStructure(Random random, MapBuilding prefab, Vector2 corner, float side)
        {
            for (int tries = 0; tries < 20; tries++)
            {
                Quaternion rotation = Quaternion.Euler(0f, 90f * random.Next(4), 0f);
                var position = new Vector3(Between(random, corner.x, corner.x + side), 0f,
                    Between(random, corner.y, corner.y + side));
                Rect footprint = FootprintOf(position, prefab.LocalFootprint, rotation);
                if (Mathf.Max(Mathf.Abs(footprint.xMin), Mathf.Abs(footprint.xMax),
                        Mathf.Abs(footprint.yMin), Mathf.Abs(footprint.yMax)) > Half - 3f) continue;
                // A entrega e o nascimento ficam abertos: o dono precisa enxergar, a Kombi manobrar.
                if (Flat(position - settings.dropZone) < 16f || Flat(position - settings.thiefStart) < 12f) continue;

                Rect spaced = Grow(footprint, settings.structureGap);
                if (spaced.Overlaps(Road) || spaced.Overlaps(Yard)) continue;
                if (spaced.Overlaps(FootprintOf(CoopPosition, CoopSize, Quaternion.identity))) continue;
                if (Buildings.Exists(other => other.Footprint.Overlaps(spaced))) continue;
                if (Structures.Exists(other => other.Footprint.Overlaps(spaced))) continue;
                Structures.Add(new Placement(prefab, position, rotation));
                return true;
            }
            return false;
        }

        private static void Shuffle<T>(Random random, List<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }

        private static Rect Centered(Vector2 size) => new(-size.x * 0.5f, -size.y * 0.5f, size.x, size.y);

        private bool TryPlace(Random random, Rect local, Quaternion rotation, Vector2 ring, float minFromDrop,
            List<Rect> taken, out Vector3 position)
        {
            for (int tries = 0; tries < 200; tries++)
            {
                double angle = random.NextDouble() * System.Math.PI * 2d;
                float radius = Between(random, ring.x, ring.y);
                position = settings.center + new Vector3(Mathf.Round((float)System.Math.Cos(angle) * radius), 0f,
                    Mathf.Round((float)System.Math.Sin(angle) * radius));

                Rect footprint = FootprintOf(position, local, rotation);
                if (Flat(position - settings.dropZone) < minFromDrop) continue;
                if (Buildings.Count > 0 && Flat(position - House.Position) > settings.maxFromHouse) continue;
                if (footprint.Overlaps(Road)) continue;
                if (Mathf.Max(Mathf.Abs(footprint.xMin), Mathf.Abs(footprint.xMax),
                        Mathf.Abs(footprint.yMin), Mathf.Abs(footprint.yMax)) > Half - EdgeMargin) continue;
                Rect spaced = Grow(footprint, settings.buildingGap);
                if (taken.Exists(other => other.Overlaps(spaced))) continue;
                taken.Add(footprint);
                return true;
            }
            position = default;
            return false;
        }

        private void PlaceCover(Random random)
        {
            Crates.Clear();
            Trees.Clear();
            Corn.Clear();
            Fill(random, Crates, Mathf.RoundToInt(settings.crateCount * settings.density));
            Fill(random, Trees, Mathf.RoundToInt(settings.treeCount * settings.density));
            Fill(random, Corn, Mathf.RoundToInt(settings.cornCount * settings.density));
        }

        private void Fill(Random random, List<Vector3> into, int count)
        {
            float reach = Half - EdgeMargin;
            for (int tries = 0; tries < count * 20 && into.Count < count; tries++)
            {
                var point = new Vector3(Between(random, -reach, reach), 0f, Between(random, -reach, reach));
                if (IsOpen(point, CoverClearance)) into.Add(point);
            }
        }

        private static float Between(Random random, float min, float max) =>
            random.Next(Mathf.RoundToInt(min), Mathf.RoundToInt(max) + 1);

        private static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;

        /// <summary>Longe de construções, do pátio, da pista, dos pontos fixos e de outra cobertura.</summary>
        private bool IsOpen(Vector3 point, float clearance)
        {
            var at = new Vector2(point.x, point.z);
            foreach (Placement building in Buildings)
                if (Grow(building.Footprint, clearance).Contains(at)) return false;
            foreach (Placement structure in Structures)
                if (Grow(structure.Footprint, clearance).Contains(at)) return false;
            if (Grow(FootprintOf(CoopPosition, CoopSize, Quaternion.identity), clearance).Contains(at)) return false;
            if (Grow(Yard, clearance).Contains(at) || Grow(Road, clearance).Contains(at)) return false;
            if (Flat(point - settings.thiefStart) < 6f || Flat(point - settings.dropZone) < 8f) return false;
            foreach (Vector3 other in Crates)
                if (Flat(other - point) < clearance) return false;
            foreach (Vector3 other in Trees)
                if (Flat(other - point) < clearance * 2f) return false;
            foreach (Vector3 other in Corn)
                if (Flat(other - point) < CornSpacing) return false;
            return true;
        }

        /// <summary>A pé se chega a todas as portas; de Kombi, ao pátio e ao portão.</summary>
        public bool IsValid()
        {
            if (Buildings.Count < 3) return false;

            bool[,] walk = Flood(settings.thiefStart, 0f);
            foreach (Placement building in Buildings)
                foreach (Transform door in building.Prefab.Doors)
                    if (!Reached(walk, building.Outside(door))) return false;
            foreach (Placement structure in Structures)
                foreach (Transform door in structure.Prefab.Doors)
                    if (!Reached(walk, structure.Outside(door))) return false;
            if (!Reached(walk, CoopPosition)) return false;

            bool[,] drive = Flood(settings.vanStart, VanClearance);
            return Reached(drive, new Vector3(Yard.center.x, 0f, Yard.center.y))
                   && Reached(drive, new Vector3(settings.gateX, 0f, Half - 2f));
        }

        /// <summary>Um lugar para cada saque, sorteado pela região conforme o tamanho.</summary>
        public Vector3[] LootPositions(IReadOnlyList<LootSize> sizes)
        {
            var random = new Random(unchecked(Seed * 31 + 7));
            var free = new Dictionary<MapRegion, List<Vector3>>();
            foreach (Placement building in Buildings)
            {
                var spots = new List<Vector3>();
                foreach (Transform spot in building.Prefab.LootSpots) spots.Add(building.World(spot));
                free[building.Prefab.Region] = spots;
            }
            // Galpões extras também guardam saque, se não ficarem longe demais da cela nem perto da Kombi.
            foreach (Placement structure in Structures)
                foreach (Transform spot in structure.Prefab.LootSpots)
                {
                    Vector3 at = structure.World(spot);
                    if (Flat(at - CellPosition) > MaxLootFromCell
                        || Flat(at - settings.dropZone) < settings.minLootDistance) continue;
                    if (!free.TryGetValue(structure.Prefab.Region, out List<Vector3> spots))
                        free[structure.Prefab.Region] = spots = new List<Vector3>();
                    spots.Add(at);
                }

            var positions = new Vector3[sizes.Count];
            for (int i = 0; i < sizes.Count; i++)
            {
                RegionWeights weights = settings.Weights(sizes[i]);
                float total = 0f;
                foreach (var pair in free) if (pair.Value.Count > 0) total += weights[pair.Key];
                float roll = (float)random.NextDouble() * (total + weights.yard);

                positions[i] = OutdoorSpot(random, positions, i);
                foreach (var pair in free)
                {
                    if (pair.Value.Count == 0 || weights[pair.Key] <= 0f) continue;
                    roll -= weights[pair.Key];
                    if (roll > 0f) continue;
                    int pick = random.Next(pair.Value.Count);
                    positions[i] = pair.Value[pick];
                    pair.Value.RemoveAt(pick);
                    break;
                }
            }
            return positions;
        }

        private Vector3 OutdoorSpot(Random random, Vector3[] taken, int count)
        {
            Vector3 point = House.Position + new Vector3(0f, 0.5f, 9f);
            for (int tries = 0; tries < 200; tries++)
            {
                Vector3 candidate = House.Position + new Vector3(
                    Between(random, -MaxLootFromCell, MaxLootFromCell), 0.5f,
                    Between(random, -MaxLootFromCell, MaxLootFromCell));
                if (Flat(candidate - House.Position) > MaxLootFromCell) continue;
                if (Flat(candidate - settings.dropZone) < settings.minLootDistance || !IsOpen(candidate, 1.5f)) continue;
                bool apart = true;
                for (int i = 0; i < count; i++) apart &= (taken[i] - candidate).sqrMagnitude > 9f;
                if (apart) return candidate;
            }
            return point;
        }

        private static Rect FootprintOf(Vector3 center, Vector2 size, Quaternion rotation)
        {
            Vector3 turned = rotation * new Vector3(size.x, 0f, size.y);
            float x = Mathf.Abs(turned.x), z = Mathf.Abs(turned.z);
            return new Rect(center.x - x * 0.5f, center.z - z * 0.5f, x, z);
        }

        // Retângulo local (X, Z) girado em múltiplos de 90° e levado para o mundo.
        private static Rect FootprintOf(Vector3 origin, Rect local, Quaternion rotation)
        {
            Vector3 a = origin + rotation * new Vector3(local.xMin, 0f, local.yMin);
            Vector3 b = origin + rotation * new Vector3(local.xMax, 0f, local.yMax);
            return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.z, b.z), Mathf.Max(a.x, b.x), Mathf.Max(a.z, b.z));
        }

        private static Rect Grow(Rect rect, float by) =>
            new(rect.x - by, rect.y - by, rect.width + by * 2f, rect.height + by * 2f);

        private Vector2Int ToCell(Vector3 point) => new(
            Mathf.Clamp(Mathf.FloorToInt(point.x + Half), 0, settings.size - 1),
            Mathf.Clamp(Mathf.FloorToInt(point.z + Half), 0, settings.size - 1));

        private bool Reached(bool[,] reached, Vector3 point)
        {
            Vector2Int cell = ToCell(point);
            return reached[cell.x, cell.y];
        }

        // Grade de 1 m: onde se chega saindo de 'from', com os obstáculos engordados em 'clearance'.
        private bool[,] Flood(Vector3 from, float clearance)
        {
            var blocked = new bool[settings.size, settings.size];
            void Block(Rect rect)
            {
                rect = Grow(rect, clearance);
                Vector2Int min = ToCell(new Vector3(rect.xMin, 0f, rect.yMin));
                Vector2Int max = ToCell(new Vector3(rect.xMax, 0f, rect.yMax));
                for (int x = min.x; x <= max.x; x++)
                    for (int z = min.y; z <= max.y; z++)
                        if (rect.Contains(new Vector2(x - Half + 0.5f, z - Half + 0.5f))) blocked[x, z] = true;
            }

            foreach (Placement building in Buildings) Block(building.Footprint);
            foreach (Placement structure in Structures) Block(structure.Footprint);
            if (clearance > 0f) Block(FootprintOf(CoopPosition, CoopSize, Quaternion.identity));
            foreach (Vector3 crate in Crates) Block(FootprintOf(crate, new Vector2(1.5f, 1.5f), Quaternion.identity));
            foreach (Vector3 tree in Trees) Block(FootprintOf(tree, new Vector2(1f, 1f), Quaternion.identity));

            var reached = new bool[settings.size, settings.size];
            var queue = new Queue<Vector2Int>();
            Vector2Int start = ToCell(from);
            reached[start.x, start.y] = true;
            queue.Enqueue(start);
            Vector2Int[] steps = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
            while (queue.Count > 0)
            {
                Vector2Int cell = queue.Dequeue();
                foreach (Vector2Int step in steps)
                {
                    Vector2Int next = cell + step;
                    if (next.x < 0 || next.y < 0 || next.x >= settings.size || next.y >= settings.size) continue;
                    if (reached[next.x, next.y] || blocked[next.x, next.y]) continue;
                    reached[next.x, next.y] = true;
                    queue.Enqueue(next);
                }
            }
            return reached;
        }
    }
}
