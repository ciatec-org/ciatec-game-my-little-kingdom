using System.Collections.Generic;
using UnityEngine;

namespace MeuPequenoReino.Gallery
{
    public static class VillagePlacementRules
    {
        public static Vector2Int CellAt(Vector2 ground) =>
            new(Mathf.RoundToInt(ground.x - 2 * ground.y), Mathf.RoundToInt(ground.x + 2 * ground.y));

        public enum Problem { None, Occupied, NoGround, Road, BlockedEntrance, DisconnectedEntrance }

        public static Problem CheckGround(VillageAuthoringLayout layout, bool complete, RectInt area, bool solid,
            ISet<Vector2Int> occupied, ISet<Vector2Int> reservedAccess, out Vector2Int conflict)
        {
            foreach (var cell in area.allPositionsWithin)
            {
                conflict = cell;
                if (occupied.Contains(cell) || reservedAccess.Contains(cell)) return Problem.Occupied;
                if (solid && !layout.IsGround(cell)) return Problem.NoGround;
                if (solid && layout.RoadOwner(cell, complete) != null) return Problem.Road;
            }
            conflict = default;
            return Problem.None;
        }

        public static Problem CheckEntrance(VillageAuthoringLayout layout, bool complete, RectInt area,
            Vector2Int door, ISet<Vector2Int> occupied)
        {
            if (!Entrance(area, door, out var approach) || occupied.Contains(door) || occupied.Contains(approach) ||
                !layout.IsGround(door) || !layout.IsGround(approach))
                return Problem.BlockedEntrance;
            if (layout.RoadOwner(door, complete) == null && layout.RoadOwner(approach, complete) == null &&
                !layout.IsPlaza(door))
                return Problem.DisconnectedEntrance;
            return Problem.None;
        }

        public static void CollectGround(VillageAuthoringLayout layout, IEnumerable<VillagePlacement> items,
            bool complete, ISet<Vector2Int> occupied, ISet<Vector2Int> access)
        {
            foreach (var item in items)
            {
                if (!item.InStage(complete) || !item.Solid) continue;
                var area = item.Footprint(layout, complete);
                foreach (var cell in area.allPositionsWithin) occupied.Add(cell);
                if (!item.HasEntrance) continue;
                var door = item.Entrance(layout, complete);
                access.Add(door);
                if (Entrance(area, door, out var approach)) access.Add(approach);
            }
        }

        public static string Describe(Problem problem, Vector2Int cell) => problem switch
        {
            Problem.Occupied => $"Ocupação ou acesso em {cell}.",
            Problem.NoGround => $"Sem terra seca em {cell}.",
            Problem.Road => $"Via existente em {cell}.",
            Problem.BlockedEntrance => "Entrada ou acesso obstruído.",
            Problem.DisconnectedEntrance => "Ligue a entrada a uma via ou praça.",
            _ => null
        };

        // A doorway occupies the first cell outside the parcel. Keep the next cell clear as well.
        public static bool Entrance(RectInt footprint, Vector2Int door, out Vector2Int approach)
        {
            var edge = new Vector2Int(Mathf.Clamp(door.x, footprint.xMin, footprint.xMax - 1),
                Mathf.Clamp(door.y, footprint.yMin, footprint.yMax - 1));
            var outward = door - edge;
            approach = door + outward;
            return Mathf.Abs(outward.x) + Mathf.Abs(outward.y) == 1;
        }
    }
}
