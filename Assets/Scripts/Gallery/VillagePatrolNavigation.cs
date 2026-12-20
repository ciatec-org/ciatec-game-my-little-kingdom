using System.Collections.Generic;
using UnityEngine;

namespace MeuPequenoReino.Gallery
{
    public sealed class VillagePatrolNavigation
    {
        private readonly VillageAuthoringLayout layout;
        private readonly bool complete;
        private readonly Dictionary<Vector2Int, int> roads;
        private readonly HashSet<Vector2Int> occupied;
        private readonly HashSet<Vector2Int> plazaObstacles = new();

        public VillagePatrolNavigation(VillageAuthoringLayout layout, bool complete, bool bridgeOpen = true)
        {
            this.layout = layout;
            this.complete = complete;
            roads = layout.Navigation(complete, bridgeOpen);
            occupied = layout.Occupied(complete);
            foreach (var placement in layout.Placements())
            {
                if (!placement.InStage(complete)) continue;
                if (placement.Kind == VillagePlacement.Category.Bridge)
                    occupied.UnionWith(placement.Deck(layout));
                else if (placement.Kind is VillagePlacement.Category.Infrastructure or VillagePlacement.Category.Decor)
                    foreach (var cell in placement.Footprint(layout, complete).allPositionsWithin)
                        plazaObstacles.Add(cell);
            }
        }

        private bool AnimalCell(Vector2Int cell) =>
            !layout.Town.Contains(cell) && layout.IsGround(cell) && !roads.ContainsKey(cell) &&
            !occupied.Contains(cell) && !layout.IsPlaza(cell);

        private bool Neighbor(Vector2Int from, Vector2Int to, bool animal)
        {
            if (animal)
                return (from - to).sqrMagnitude == 1 && AnimalCell(from) && AnimalCell(to);
            if (!roads.TryGetValue(from, out int exits) || !roads.TryGetValue(to, out int entries))
                return false;
            for (int i = 0; i < VillageAuthoringLayout.Steps.Length; i++)
                if (from + VillageAuthoringLayout.Steps[i] == to)
                    return (exits & (1 << i)) != 0 && (entries & (1 << ((i + 2) % 4))) != 0;
            return false;
        }

        private Vector2Int PatrolCell(Vector3 point, bool animal)
        {
            if (animal) return layout.CellAt(point);
            var urban = layout.RoadCellAt(point, false);
            var rural = layout.RoadCellAt(point, true);
            return (layout.RoadPoint(urban, complete) - point).sqrMagnitude <=
                (layout.RoadPoint(rural, complete, true) - point).sqrMagnitude ? urban : rural;
        }

        // Use the same bidirectional road graph as daytime wandering. A building's
        // authored door and approach are the only off-road cells an entering resident uses.
        public Vector3[] FindShelter(Vector3 origin, IReadOnlyList<VillagePlacement> placements,
            out VillagePlacement shelter)
        {
            var route = FindShelter(origin, placements, false, out shelter);
            return route ?? FindShelter(origin, placements, true, out shelter);
        }

        private Vector3[] FindShelter(Vector3 origin, IReadOnlyList<VillagePlacement> placements,
            bool allowOpenTownGround, out VillagePlacement shelter)
        {
            shelter = null;
            var start = PatrolCell(origin, false);
            if (!roads.ContainsKey(start)) return null;

            var previous = new Dictionary<Vector2Int, Vector2Int> { [start] = start };
            var distances = new Dictionary<Vector2Int, int> { [start] = 0 };
            var queue = new Queue<Vector2Int>();
            queue.Enqueue(start);
            while (queue.Count > 0)
            {
                var current = queue.Dequeue();
                foreach (var step in VillageAuthoringLayout.Steps)
                {
                    var next = current + step;
                    if (!ShelterNeighbor(current, next, allowOpenTownGround) || !previous.TryAdd(next, current))
                        continue;
                    distances[next] = distances[current] + 1;
                    queue.Enqueue(next);
                }
            }

            Vector2Int bestApproach = default, bestDoor = default;
            int bestDistance = int.MaxValue;
            foreach (var placement in placements)
            {
                if (!IsAvailableShelter(placement)) continue;
                var door = placement.Entrance(layout, complete);
                var footprint = placement.Footprint(layout, complete);
                if (!VillagePlacementRules.Entrance(footprint, door, out var approach) ||
                    occupied.Contains(door) || occupied.Contains(approach) ||
                    !layout.IsGround(door) || !layout.IsGround(approach))
                    continue;

                // Prefer the outside approach, so actors don't enter through a facade or stair.
                if (!distances.TryGetValue(approach, out int distance))
                {
                    if (!distances.TryGetValue(door, out distance)) continue;
                    approach = door;
                }
                if (distance >= bestDistance) continue;
                bestDistance = distance;
                bestApproach = approach;
                bestDoor = door;
                shelter = placement;
            }

            if (shelter == null) return null;
            var reversed = new List<Vector3>();
            var cell = bestApproach;
            while (cell != start)
            {
                reversed.Add(ShelterPoint(cell));
                cell = previous[cell];
            }
            reversed.Add(ShelterPoint(start));
            reversed.Reverse();
            if (shelter.ElevatedEntrancePointCount > 0)
            {
                // The artwork supplies the actual tread contacts and sill instead of extending
                // a flat navigation cell behind a staircase.
                for (int index = 0; index < shelter.ElevatedEntrancePointCount; index++)
                    reversed.Add(shelter.ElevatedEntrancePoint(index));
                return reversed.ToArray();
            }
            if (bestDoor != bestApproach)
                reversed.Add(ShelterPoint(bestDoor));

            // The entrance cell is outside the lot. Move only to its inner edge, and
            // let the renderer retire there rather than traversing the building interior.
            var area = shelter.Footprint(layout, complete);
            var inside = new Vector2Int(Mathf.Clamp(bestDoor.x, area.xMin, area.xMax - 1),
                Mathf.Clamp(bestDoor.y, area.yMin, area.yMax - 1));
            var doorPoint = reversed[^1];
            reversed.Add(doorPoint + (layout.Point(inside) - layout.Point(bestDoor)) * 0.45f);
            return reversed.ToArray();
        }

        private bool WalkablePlaza(Vector2Int cell) =>
            layout.IsPlaza(cell) && layout.IsGround(cell) && !occupied.Contains(cell) && !plazaObstacles.Contains(cell);

        private bool ShelterNeighbor(Vector2Int from, Vector2Int to, bool allowOpenTownGround)
        {
            // A pedestrian can step off a paved road into the adjacent open square.
            // Keep existing road masks authoritative when both sides are roads.
            bool fromRoad = roads.ContainsKey(from);
            bool toRoad = roads.ContainsKey(to);
            if (fromRoad && toRoad) return Neighbor(from, to, false);
            bool Walkable(Vector2Int cell) => WalkablePlaza(cell) ||
                (allowOpenTownGround && layout.Town.Contains(cell) && layout.IsGround(cell) &&
                    !occupied.Contains(cell) && !plazaObstacles.Contains(cell));
            return (fromRoad || Walkable(from)) && (toRoad || Walkable(to));
        }

        private Vector3 ShelterPoint(Vector2Int cell) =>
            roads.ContainsKey(cell) ? At(cell, false) : layout.Point(cell);

        public bool IsAvailableShelter(VillagePlacement placement)
        {
            if (placement == null || !placement.HasEntrance || !placement.InStage(complete) ||
                !placement.gameObject.activeInHierarchy || !placement.Solid)
                return false;
            return placement.Kind != VillagePlacement.Category.MandatoryLot ||
                (placement.CompletedArt != null && placement.CompletedArt.activeInHierarchy);
        }

        public bool IsValid(Vector3[] route, bool animal)
        {
            if (route == null || route.Length < 3 || route[0] != route[^1]) return false;
            var from = PatrolCell(route[0], animal);
            for (int i = 1; i < route.Length; i++)
            {
                var to = PatrolCell(route[i], animal);
                if (!Neighbor(from, to, animal)) return false;
                from = to;
            }
            return true;
        }

        public Vector3[] Rebuild(Vector3 origin, bool animal)
        {
            var start = PatrolCell(origin, animal);
            if (animal && !AnimalCell(start)) return null;
            if (!animal)
            {
                int best = int.MaxValue;
                foreach (var cell in roads.Keys)
                {
                    int distance = (cell - start).sqrMagnitude;
                    if (distance >= best) continue;
                    if (!System.Array.Exists(VillageAuthoringLayout.Steps, step => Neighbor(cell, cell + step, false)))
                        continue;
                    best = distance;
                }

                if (best == int.MaxValue) return null;
                var requested = start;
                foreach (var cell in roads.Keys)
                    if ((cell - requested).sqrMagnitude == best &&
                        System.Array.Exists(VillageAuthoringLayout.Steps, step => Neighbor(cell, cell + step, false)))
                    {
                        start = cell;
                        break;
                    }
            }

            var previous = new Dictionary<Vector2Int, Vector2Int> { [start] = start };
            var queue = new Queue<Vector2Int>();
            queue.Enqueue(start);
            Vector2Int finish = start;
            while (queue.Count > 0 && previous.Count < 30)
            {
                finish = queue.Dequeue();
                foreach (var step in VillageAuthoringLayout.Steps)
                {
                    var next = finish + step;
                    if (Neighbor(finish, next, animal) && previous.TryAdd(next, finish))
                        queue.Enqueue(next);
                }
            }

            if (finish == start) return null;
            var points = new List<Vector3>();
            while (finish != start)
            {
                points.Add(At(finish, animal));
                finish = previous[finish];
            }
            points.Add(At(start, animal));
            for (int i = points.Count - 2; i >= 0; i--)
                points.Add(points[i]);
            return points.ToArray();
        }

        private Vector3 At(Vector2Int cell, bool animal) =>
            animal ? layout.Point(cell) : layout.RoadPoint(cell, complete);
    }
}
