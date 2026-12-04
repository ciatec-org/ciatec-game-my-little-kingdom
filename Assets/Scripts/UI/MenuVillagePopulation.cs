using System.Collections.Generic;
using UnityEngine;

namespace MeuPequenoReino
{
    static class MenuVillagePopulation
    {
        const int ExtraWalkers = 9;
        const int AnimalCount = 30;
        // Keep the animals and the smoothed corners of their routes clear of the fence.
        const float FenceBuffer = .85f;

        public static void AddWalkers(VillageWorld village, Vector2 center, float halfHeight)
        {
            var navigation = village.navigation;
            var walkway = new Rect(center.x - halfHeight * .54f, center.y - halfHeight * .55f,
                                   halfHeight * 1.76f, halfHeight * 1.28f);
            var candidates = new List<Vector3Int>();
            foreach (var cell in Cells(navigation, walkway))
                if (walkway.Contains(navigation.Point(cell)) && navigation.Walkable(cell) && !navigation.water.HasTile(cell))
                    candidates.Add(cell);

            var originals = village.villagers;
            var walkers = new List<VillageWalker>(originals);
            if (originals.Length == 0)
                return;

            var occupied = new List<Vector2>();
            foreach (var walker in originals)
                occupied.Add(walker.startPosition);

            var random = new System.Random(1943);
            Shuffle(candidates, random);
            for (int i = 0; i < ExtraWalkers && candidates.Count > 0; i++)
            {
                var cell = TakeSpacedCell(navigation, candidates, occupied);
                var template = originals[i * originals.Length / ExtraWalkers];
                var walker = Object.Instantiate(template, template.transform.parent);
                walker.name = $"Menu Walker {i + 1}";
                walker.startPosition = navigation.Point(cell);
                walker.seed = 2719 + 97 * i;
                walker.speed *= Mathf.Lerp(.90f, 1.18f, (float)random.NextDouble());
                walker.Initialize(navigation, village.buildings);
                walker.gameObject.SetActive(true);
                walkers.Add(walker);
            }
            village.villagers = walkers.ToArray();
        }

        public static void PlaceAnimals(VillageWorld village, Vector2 center, float halfHeight)
        {
            var navigation = village.navigation;
            var perimeter = village.transform.Find("Circular Fence");
            if (perimeter == null || perimeter.childCount < 3)
            {
                foreach (var animal in village.animals)
                    animal.gameObject.SetActive(false);
                Debug.LogWarning("Perímetro da Vila indisponível para posicionar os animais do menu.");
                return;
            }

            var polygon = new Vector2[perimeter.childCount];
            for (int i = 0; i < polygon.Length; i++)
                polygon[i] = perimeter.GetChild(i).position;

            var excluded = new HashSet<Vector3Int>();
            var candidates = new List<Vector3Int>();
            var pasture = new Rect(center.x - halfHeight * 1.18f, center.y - halfHeight * .88f,
                                  halfHeight * 2.36f, halfHeight * 1.76f);
            foreach (var cell in Cells(navigation, navigation.worldBounds))
            {
                Vector2 point = navigation.Point(cell);
                if (InsideFence(point, polygon, FenceBuffer))
                    excluded.Add(cell);
                else if (pasture.Contains(point) && navigation.AnimalCell(cell, cell))
                    candidates.Add(cell);
            }

            var random = new System.Random(7231);
            Shuffle(candidates, random);
            var occupied = new List<Vector2>();
            var homes = new List<Vector3Int>();
            int target = Mathf.Min(AnimalCount, village.animals.Length);
            while (homes.Count < target && candidates.Count > 0)
            {
                var cell = TakeSpacedCell(navigation, candidates, occupied);
                if (navigation.AnimalRoute(cell, cell, random, out _, excluded) != null)
                    homes.Add(cell);
                else
                    occupied.RemoveAt(occupied.Count - 1);
            }

            int count = homes.Count;
            int selected = 0;
            for (int i = 0; i < village.animals.Length; i++)
            {
                var animal = village.animals[i];
                if (selected >= count || i != selected * village.animals.Length / count)
                {
                    animal.gameObject.SetActive(false);
                    continue;
                }

                animal.home = animal.startPosition = navigation.Point(homes[selected]);
                animal.Initialize(navigation, excluded);
                animal.gameObject.SetActive(true);
                selected++;
            }
        }

        internal static bool InsideFence(Vector2 point, IReadOnlyList<Vector2> perimeter, float buffer)
        {
            bool inside = false;
            for (int i = 0, previous = perimeter.Count - 1; i < perimeter.Count; previous = i++)
            {
                Vector2 a = perimeter[previous], b = perimeter[i];
                Vector2 edge = b - a;
                float t = edge.sqrMagnitude > 0 ? Mathf.Clamp01(Vector2.Dot(point - a, edge) / edge.sqrMagnitude) : 0;
                if ((point - (a + edge * t)).sqrMagnitude <= buffer * buffer)
                    return true;

                if ((a.y > point.y) != (b.y > point.y) &&
                    point.x < a.x + (b.x - a.x) * (point.y - a.y) / (b.y - a.y))
                    inside = !inside;
            }
            return inside;
        }

        static IEnumerable<Vector3Int> Cells(VillageNavigation navigation, Rect bounds)
        {
            var bottomLeft = navigation.Cell(bounds.min);
            var bottomRight = navigation.Cell(new Vector2(bounds.xMax, bounds.yMin));
            var topLeft = navigation.Cell(new Vector2(bounds.xMin, bounds.yMax));
            var topRight = navigation.Cell(bounds.max);
            var min = Vector3Int.Min(Vector3Int.Min(bottomLeft, bottomRight), Vector3Int.Min(topLeft, topRight));
            var max = Vector3Int.Max(Vector3Int.Max(bottomLeft, bottomRight), Vector3Int.Max(topLeft, topRight));
            for (int x = min.x; x <= max.x; x++)
                for (int y = min.y; y <= max.y; y++)
                    yield return new Vector3Int(x, y, min.z);
        }

        static Vector3Int TakeSpacedCell(VillageNavigation navigation, List<Vector3Int> candidates, List<Vector2> occupied)
        {
            int best = 0;
            float bestClearance = -1;
            for (int i = 0; i < candidates.Count; i++)
            {
                Vector2 point = navigation.Point(candidates[i]);
                float clearance = 9;
                foreach (var other in occupied)
                    clearance = Mathf.Min(clearance, (point - other).sqrMagnitude);
                if (clearance > bestClearance)
                {
                    best = i;
                    bestClearance = clearance;
                }
            }

            var cell = candidates[best];
            candidates.RemoveAt(best);
            occupied.Add(navigation.Point(cell));
            return cell;
        }

        static void Shuffle(List<Vector3Int> cells, System.Random random)
        {
            for (int i = cells.Count - 1; i > 0; i--)
            {
                int other = random.Next(i + 1);
                (cells[i], cells[other]) = (cells[other], cells[i]);
            }
        }
    }
}
