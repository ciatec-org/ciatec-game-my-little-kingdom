using System;
using System.Collections.Generic;
using UnityEngine;

namespace MeuPequenoReino.Gallery
{
    /// <summary>
    /// Authoritative spatial constraint and lightweight bounded-BFS navigation grid derived directly
    /// from VillageAuthoringLayout (zero hardcoded screen coordinates).
    /// Enforces perimeter rules (only Chicken and Bird inside Town), terrain types, building footprints,
    /// reserved construction lots, fences/walls, bridges, roads, and water boundaries.
    /// </summary>
    public sealed class VillageAnimalHabitatGrid
    {
        private static readonly Vector2Int[] CardinalSteps = VillageAuthoringLayout.Steps;

        private readonly VillageAuthoringLayout layout;
        private readonly bool completeStage;
        private readonly RectInt townRect;
        private readonly HashSet<Vector2Int> solidObstacles = new();
        private readonly HashSet<Vector2Int> entranceCells = new();
        private readonly HashSet<Vector2Int> roadCells = new();
        private readonly HashSet<Vector2Int> woodlandCells = new();
        private readonly HashSet<Vector2Int> allDryLand = new();
        private readonly HashSet<Vector2Int> allWater = new();
        private readonly BoundsInt terrainBounds;

        public RectInt TownRect => townRect;
        public bool IsCompleteStage => completeStage;
        public int DryLandCount => allDryLand.Count;
        public int WaterCellCount => allWater.Count;
        public int ObstacleCount => solidObstacles.Count;

        public VillageAnimalHabitatGrid(VillageAuthoringLayout layout, bool completeStage, bool bridgeOpen = true)
        {
            this.layout = layout ?? throw new ArgumentNullException(nameof(layout));
            this.completeStage = completeStage;
            townRect = layout.Town;

            // 1. Authoritative roads & bridges
            var nav = layout.Navigation(completeStage, bridgeOpen);
            foreach (var cell in nav.Keys)
                roadCells.Add(cell);

            // 2. Authoritative solid buildings, reserved mandatory lots, bridge decks, fences/walls, and solid decor
            foreach (var cell in layout.Occupied(completeStage))
                solidObstacles.Add(cell);

            foreach (var placement in layout.Placements())
            {
                if (placement == null || !placement.InStage(completeStage))
                    continue;

                if (placement.Kind == VillagePlacement.Category.Bridge)
                {
                    foreach (var deckCell in placement.Deck(layout))
                        solidObstacles.Add(deckCell);
                }
                else if (placement.Kind == VillagePlacement.Category.Infrastructure)
                {
                    foreach (var cell in placement.Footprint(layout, completeStage).allPositionsWithin)
                        solidObstacles.Add(cell);
                }
                else if (placement.Kind == VillagePlacement.Category.Decor)
                {
                    var fp = placement.Footprint(layout, completeStage);
                    string n = placement.name;
                    bool isWalkableFlower = n.IndexOf("Camomila", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                            n.IndexOf("Flor", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                            n.IndexOf("Grama", StringComparison.OrdinalIgnoreCase) >= 0;
                    if (!isWalkableFlower)
                    {
                        foreach (var cell in fp.allPositionsWithin)
                            solidObstacles.Add(cell);
                    }

                    bool isTree = n.IndexOf("Arvore", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                  n.IndexOf("Árvore", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                  n.IndexOf("Pinheiro", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                  n.IndexOf("Carvalho", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                  n.IndexOf("Bétula", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                  n.IndexOf("Betula", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                  n.IndexOf("Tree", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                  n.IndexOf("Cipreste", StringComparison.OrdinalIgnoreCase) >= 0;
                    if (isTree)
                    {
                        var origin = fp.position;
                        for (int dx = -2; dx <= 2; dx++)
                        for (int dy = -2; dy <= 2; dy++)
                            woodlandCells.Add(new Vector2Int(origin.x + dx, origin.y + dy));
                    }
                }

                if (placement.Solid && placement.HasEntrance)
                    entranceCells.Add(placement.Entrance(layout, completeStage));
            }

            // 3. Index playable terrain & water tiles directly from authored Tilemaps
            terrainBounds = layout.Terrain != null ? layout.Terrain.cellBounds : new BoundsInt(-40, -40, 0, 80, 80, 1);
            foreach (var tilePos in terrainBounds.allPositionsWithin)
            {
                var cell = VillageAuthoringLayout.LogicalCell(tilePos);
                if (layout.IsWater(cell))
                    allWater.Add(cell);
                else if (layout.IsGround(cell))
                    allDryLand.Add(cell);
            }
        }

        public Vector3 CellToWorld(Vector2Int cell) => layout.Point(cell);
        public Vector2Int WorldToCell(Vector3 worldPos) => layout.CellAt(worldPos);

        public bool IsInsideVillagePerimeter(Vector2Int cell) => townRect.Contains(cell);

        public bool IsOnPerimeterWallRing(Vector2Int cell) =>
            townRect.Contains(cell) &&
            (cell.x == townRect.xMin || cell.x == townRect.xMax - 1 ||
             cell.y == townRect.yMin || cell.y == townRect.yMax - 1);

        public bool IsWithinExteriorBuffer(Vector2Int cell, int buffer)
        {
            if (buffer <= 0)
                return townRect.Contains(cell);
            return cell.x >= townRect.xMin - buffer && cell.x < townRect.xMax + buffer &&
                   cell.y >= townRect.yMin - buffer && cell.y < townRect.yMax + buffer;
        }

        public bool IsWaterCell(Vector2Int cell) => allWater.Contains(cell) || layout.IsWater(cell);
        public bool IsDryGroundCell(Vector2Int cell) => allDryLand.Contains(cell) && !IsWaterCell(cell);
        public bool IsObstacleCell(Vector2Int cell) => solidObstacles.Contains(cell);
        public bool IsRoadCell(Vector2Int cell) => roadCells.Contains(cell);
        public bool IsWoodlandCell(Vector2Int cell) => woodlandCells.Contains(cell);

        /// <summary>
        /// Authoritative cell validity check for both spawning and subsequent movement.
        /// Enforces Section 15.2 perimeter restrictions regardless of gates or bridges.
        /// </summary>
        public bool IsValidHabitatCell(VillageAnimalSpeciesProfile profile, Vector2Int cell, bool strictPreferred = false)
        {
            if (profile == null)
                return false;

            bool inside = IsInsideVillagePerimeter(cell);
            if (inside && !profile.CanInhabitVillageInterior)
                return false;
            if (!inside && !profile.allowOutsideVillagePerimeter)
                return false;

            // External-only species stay strictly outside the perimeter wall + buffer so they never clip walls or enter gates.
            if (!profile.CanInhabitVillageInterior && IsWithinExteriorBuffer(cell, profile.exteriorPerimeterBuffer))
                return false;

            // Inside village, keep ground animals off the perimeter fence/wall ring itself.
            if (inside && IsOnPerimeterWallRing(cell))
                return false;

            if (solidObstacles.Contains(cell))
                return false;

            // Never linger on building entrances (prevents obstructing doors/interactions).
            if (entranceCells.Contains(cell))
                return false;

            bool water = IsWaterCell(cell);
            if (water)
            {
                if (!profile.allowWater)
                    return false;
                // Keep ducks away from bridge deck cells (already in solidObstacles) and inside valid water tiles.
                return true;
            }

            if (!IsDryGroundCell(cell))
                return false;

            if (!profile.allowDryLand)
                return false;

            if (profile.preferWater && strictPreferred)
                return false;

            if (profile.avoidRoads && (roadCells.Contains(cell) || layout.IsPlaza(cell)))
                return false;

            // If aquatic species steps onto land, only allow immediate external shoreline adjacent to water.
            if (profile.allowWater && profile.preferWater)
            {
                if (!IsAdjacentToWater(cell))
                    return false;
            }

            // Large ground animals avoid standing immediately in water shoreline diagonal clipping.
            if (!profile.allowWater && !profile.canFly && profile.exteriorPerimeterBuffer >= 1 && IsWaterNeighborBlocked(cell))
                return false;

            if (strictPreferred && profile.preferWoodland && !woodlandCells.Contains(cell))
                return false;

            return true;
        }

        private bool IsAdjacentToWater(Vector2Int cell)
        {
            for (int i = 0; i < CardinalSteps.Length; i++)
                if (IsWaterCell(cell + CardinalSteps[i]))
                    return true;
            return false;
        }

        private bool IsWaterNeighborBlocked(Vector2Int cell)
        {
            // Keep large livestock at least 1 cardinal cell from open water so sprites never visually overlap riverbanks.
            for (int i = 0; i < CardinalSteps.Length; i++)
                if (IsWaterCell(cell + CardinalSteps[i]))
                    return true;
            return false;
        }

        public List<Vector2Int> CollectValidCells(
            VillageAnimalSpeciesProfile profile,
            Vector2Int anchorCell,
            int radiusCells,
            bool requireInsideVillage = false,
            bool requireOutsideVillage = false)
        {
            var results = new List<Vector2Int>();
            var fallback = new List<Vector2Int>();
            int r2 = radiusCells * radiusCells;

            for (int dx = -radiusCells; dx <= radiusCells; dx++)
            {
                for (int dy = -radiusCells; dy <= radiusCells; dy++)
                {
                    if (dx * dx + dy * dy > r2)
                        continue;
                    var cell = new Vector2Int(anchorCell.x + dx, anchorCell.y + dy);
                    bool inside = IsInsideVillagePerimeter(cell);
                    if (requireInsideVillage && !inside)
                        continue;
                    if (requireOutsideVillage && inside)
                        continue;

                    if (IsValidHabitatCell(profile, cell, strictPreferred: true))
                        results.Add(cell);
                    else if (IsValidHabitatCell(profile, cell, strictPreferred: false))
                        fallback.Add(cell);
                }
            }

            return results.Count > 0 ? results : fallback;
        }

        /// <summary>
        /// Lightweight bounded BFS pathfinder (capped node expansion) for short organic walks/swims.
        /// Guarantees every intermediate cell obeys species habitat & perimeter constraints.
        /// </summary>
        public bool TryFindShortPath(
            VillageAnimalSpeciesProfile profile,
            Vector2Int from,
            Vector2Int to,
            List<Vector2Int> outPath,
            int maxExpandedNodes = 64)
        {
            outPath.Clear();
            if (from == to)
            {
                if (IsValidHabitatCell(profile, from))
                    outPath.Add(from);
                return outPath.Count > 0;
            }
            if (!IsValidHabitatCell(profile, to))
                return false;

            var cameFrom = new Dictionary<Vector2Int, Vector2Int>(maxExpandedNodes + 4) { [from] = from };
            var queue = new Queue<Vector2Int>(maxExpandedNodes + 4);
            queue.Enqueue(from);

            int expanded = 0;
            bool found = false;
            while (queue.Count > 0 && expanded < maxExpandedNodes)
            {
                var current = queue.Dequeue();
                expanded++;

                if (current == to)
                {
                    found = true;
                    break;
                }

                // Order neighbors toward target for faster convergence inside the small node budget
                int bestStart = ((current.x * 73856093) ^ (current.y * 19349663)) & 3;
                for (int i = 0; i < 4; i++)
                {
                    var next = current + CardinalSteps[(bestStart + i) & 3];
                    if (cameFrom.ContainsKey(next))
                        continue;
                    if (!IsValidHabitatCell(profile, next))
                        continue;
                    cameFrom[next] = current;
                    queue.Enqueue(next);
                }
            }

            if (!found)
                return false;

            var cursor = to;
            while (cursor != from)
            {
                outPath.Add(cursor);
                cursor = cameFrom[cursor];
            }
            outPath.Add(from);
            outPath.Reverse();
            return outPath.Count >= 2;
        }
    }
}
