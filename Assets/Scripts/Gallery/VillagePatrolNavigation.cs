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

        public VillagePatrolNavigation(VillageAuthoringLayout layout, bool complete, bool bridgeOpen = true)
        {
            this.layout = layout;
            this.complete = complete;
            roads = layout.Navigation(complete, bridgeOpen);
            occupied = layout.Occupied(complete);
            foreach (var placement in layout.Placements())
                if (placement.Kind == VillagePlacement.Category.Bridge && placement.InStage(complete))
                    occupied.UnionWith(placement.Deck(layout));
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
