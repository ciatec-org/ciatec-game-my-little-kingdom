using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace MeuPequenoReino.Gallery
{
    public enum VillageEditScope { Shared, Initial, Completed }

    [DisallowMultipleComponent]
    public sealed class VillageAuthoringLayout : MonoBehaviour
    {
        // G4 asset names use decimal masks ordered +U, +V, -U, -V.
        public static readonly Vector2Int[] Steps =
            { Vector2Int.right, Vector2Int.up, Vector2Int.left, Vector2Int.down };

        [SerializeField] private Grid grid;
        [SerializeField] private Transform scenery;
        [SerializeField] private GameObject initial;
        [SerializeField] private GameObject completed;
        [SerializeField] private Tilemap terrain;
        [SerializeField] private Tilemap water;
        [SerializeField] private VillagePlacement bridge;
        [SerializeField] private Tilemap plaza;
        [SerializeField] private RectInt town = new(-14, -12, 28, 28);
        [SerializeField] private VillageRoadPalette roadPalette;
        [SerializeField] private VillageRoadLayer[] roads;
        [SerializeField, HideInInspector] private List<Vector2Int> hiddenInitialRoads = new();
        [SerializeField, HideInInspector] private List<Vector2Int> hiddenCompletedRoads = new();
        [SerializeField] private Vector2 presentationCenter = new(0f, -.6f);
        [SerializeField, Min(.1f)] private float presentationSize = 10.5f;
        [SerializeField] private GalleryLightingCycle.Period presentationLight = GalleryLightingCycle.Period.Sunset;
        [SerializeField] private bool presentationResidents = true;
        [SerializeField] private bool presentationAnimals = true;

        public Grid Grid => grid;
        public Transform Scenery => scenery;
        public GameObject Initial => initial;
        public GameObject Completed => completed;
        public Tilemap Terrain => terrain;
        public RectInt Town => town;
        public bool PreviewCompleted => completed.activeSelf;
        public IReadOnlyList<VillageRoadLayer> Roads => roads;
        public VillageRoadPalette RoadPalette => roadPalette;
        public Vector2 PresentationCenter => presentationCenter;
        public float PresentationSize => presentationSize;
        public GalleryLightingCycle.Period PresentationLight => presentationLight;
        public bool PresentationResidents => presentationResidents;
        public bool PresentationAnimals => presentationAnimals;

        public static Vector3Int TileCell(Vector2Int cell) => new(cell.y, -cell.x, 0);
        public static Vector2Int LogicalCell(Vector3Int cell) => new(-cell.y, cell.x);
        public static bool InStage(VillageEditScope scope, bool complete) =>
            scope == VillageEditScope.Shared || scope == (complete ? VillageEditScope.Completed : VillageEditScope.Initial);

        public Vector3 Point(Vector2Int cell) => grid.CellToWorld(TileCell(cell));
        public Vector2Int CellAt(Vector3 point) => VillagePlacementRules.CellAt(grid.transform.InverseTransformPoint(point));
        public Vector3 Snap(Vector3 point, Vector3 offset) => Point(CellAt(point - offset)) + offset;
        public Vector2Int RoadCellAt(Vector3 point, bool rural)
        {
            var layer = FindLayer(VillageEditScope.Shared, rural);
            return VillagePlacementRules.CellAt(layer.Map.transform.InverseTransformPoint(point));
        }

        public VillagePlacement[] Placements() => scenery.GetComponentsInChildren<VillagePlacement>(true);
        public bool IsWater(Vector2Int cell) => water.HasTile(TileCell(cell));
        public bool IsGround(Vector2Int cell) => terrain.HasTile(TileCell(cell)) && !IsWater(cell);
        public bool IsPlaza(Vector2Int cell) => plaza != null && plaza.HasTile(TileCell(cell));

        public VillageRoadLayer FindLayer(VillageEditScope scope, bool rural)
        {
            foreach (var layer in roads)
                if (layer.Scope == scope && layer.Rural == rural)
                    return layer;
            return null;
        }

        public void ShowStage(bool complete)
        {
            initial.SetActive(!complete);
            completed.SetActive(complete);
            foreach (var placement in Placements())
            {
                placement.ShowStage(complete);
                placement.RefreshSorting();
            }
            RefreshRoads();
        }

        public void RefreshRoads()
        {
            foreach (var layer in roads)
                layer.Map.RefreshAllTiles();
        }

        public VillageRoadLayer RoadOwner(Vector2Int cell, bool complete)
        {
            var position = TileCell(cell);
            var scope = complete ? VillageEditScope.Completed : VillageEditScope.Initial;
            return WithTile(scope, position) ??
                (HiddenRoads(complete).Contains(cell) ? null : WithTile(VillageEditScope.Shared, position));
        }

        private List<Vector2Int> HiddenRoads(bool complete) => complete ? hiddenCompletedRoads : hiddenInitialRoads;

        public bool SetSharedRoadHidden(Vector2Int cell, bool complete, bool hidden)
        {
            var cells = HiddenRoads(complete);
            if (!hidden) return cells.Remove(cell);
            if (WithTile(VillageEditScope.Shared, TileCell(cell)) == null || cells.Contains(cell)) return false;
            cells.Add(cell);
            return true;
        }

        private VillageRoadLayer WithTile(VillageEditScope scope, Vector3Int cell)
        {
            foreach (var layer in roads)
                if (layer.Scope == scope && layer.Map.HasTile(cell))
                    return layer;
            return null;
        }


        public bool TryGetRoadFace(VillageRoadLayer layer, Vector3Int position, VillageRoadTile tile, out int face)
        {
            return TryGetRoadFace(layer, position, tile, PreviewCompleted, out face);
        }

        private bool TryGetRoadFace(VillageRoadLayer layer, Vector3Int position, VillageRoadTile tile, bool complete, out int face)
        {
            var cell = LogicalCell(position);
            face = tile.Face(complete);
            if (RoadOwner(cell, complete) != layer)
                return false;
            if (tile.Manual || face >= 16)
                return true;

            int original = face;
            face = 0;
            for (int i = 0; i < Steps.Length; i++)
            {
                int bit = 1 << i;
                var next = cell + Steps[i];
                var adjacent = RoadOwner(next, complete);
                if (adjacent == null)
                {
                    // Hidden road under the G4 bridge, including the staggered ramp.
                    if (original >= 0 && (original & bit) != 0 && IsBridgeCell(next))
                        face |= bit;
                    continue;
                }

                int opposite = 1 << ((i + 2) % Steps.Length);
                var other = adjacent.Map.GetTile(TileCell(next)) as VillageRoadTile;
                if (other != null && other.Manual && (other.AllowedExits(complete) & opposite) == 0)
                    continue;
                if (original < 0 || (original & bit) != 0 || other != null && other.Face(complete) < 0)
                    face |= bit;
            }

            // An isolated 2x1 widening uses the approved matched pair of Wide faces.
            if (original < 0 && (face == 5 || face == 10))
                for (int i = 0; i < Steps.Length; i++)
                {
                    if ((face & 1 << i) == 0) continue;
                    var next = cell + Steps[i];
                    var owner = RoadOwner(next, complete);
                    if (owner == null || owner.Rural != layer.Rural ||
                        owner.Map.GetTile(TileCell(next)) is not VillageRoadTile neighbor ||
                        !neighbor.Manual || neighbor.Dirt != tile.Dirt)
                        continue;
                    if (neighbor.Face(complete) == 16 + (i + 2) % Steps.Length)
                    {
                        face = 16 + i;
                        break;
                    }
                }
            return true;
        }

        public int WideCorners(VillageRoadLayer layer, Vector3Int position, VillageRoadTile tile, int face)
        {
            if (face < 3) return 0;
            var cell = LogicalCell(position);
            bool complete = PreviewCompleted;
            int corners = 0;
            for (int i = 0; i < Steps.Length; i++)
            {
                int next = (i + 1) % Steps.Length;
                int pair = (1 << i) | (1 << next);
                if ((face & pair) != pair) continue;
                if (Matching(cell + Steps[i]) is { } a && Matching(cell + Steps[next]) is { } b &&
                    Matching(cell + Steps[i] + Steps[next]) is { } diagonal &&
                    (tile.Face(complete) < 0 || a.Face(complete) < 0 || b.Face(complete) < 0 || diagonal.Face(complete) < 0))
                    corners |= 1 << i;
            }
            return corners;

            VillageRoadTile Matching(Vector2Int neighbor)
            {
                var owner = RoadOwner(neighbor, complete);
                return owner != null && owner.Rural == layer.Rural &&
                    owner.Map.GetTile(TileCell(neighbor)) is VillageRoadTile road && !road.Manual ?
                    road : null;
            }
        }

        public bool IsBridgeCell(Vector2Int cell)
        {
            if (bridge != null)
                foreach (var deckCell in bridge.Deck(this))
                    if (deckCell == cell) return true;
            return false;
        }

        public Vector3 RoadPoint(Vector2Int cell, bool complete, bool ruralFallback = false) =>
            (RoadOwner(cell, complete) ?? FindLayer(VillageEditScope.Shared, ruralFallback)).Point(cell);

        public HashSet<Vector2Int> Occupied(bool complete)
        {
            var cells = new HashSet<Vector2Int>();
            foreach (var placement in Placements())
                if (placement.Solid && placement.InStage(complete))
                    foreach (var cell in placement.Footprint(this, complete).allPositionsWithin)
                        cells.Add(cell);
            return cells;
        }

        public Dictionary<Vector2Int, int> Navigation(bool complete, bool bridgeOpen = true)
        {
            var road = new Dictionary<Vector2Int, int>();
            var occupied = Occupied(complete);
            foreach (var placement in Placements())
                if (placement.Kind == VillagePlacement.Category.Bridge && placement.InStage(complete))
                    foreach (var cell in placement.Deck(this))
                    {
                        if (bridgeOpen)
                            road[cell] = 15;
                        else
                            occupied.Add(cell);
                    }

            foreach (var layer in roads)
            {
                if (!InStage(layer.Scope, complete)) continue;
                foreach (var position in layer.Map.cellBounds.allPositionsWithin)
                {
                    var cell = LogicalCell(position);
                    var tile = layer.Map.GetTile(position);
                    if (tile == null || occupied.Contains(cell) || !IsGround(cell) ||
                        RoadOwner(cell, complete) != layer)
                        continue;
                    road[cell] = tile is VillageRoadTile face && TryGetRoadFace(layer, position, face, complete, out int mask) ?
                        VillageRoadTile.Exits(mask) : 15;
                }
            }
            if (bridgeOpen && bridge != null && bridge.InStage(complete))
                ConnectBridgeBanks(road, occupied);
            return road;
        }

        private void ConnectBridgeBanks(Dictionary<Vector2Int, int> roads, HashSet<Vector2Int> occupied)
        {
            var deck = bridge.Deck(this).ToArray();
            if (deck.Length < 2)
                return;
            ConnectBank(deck[0], deck[0] - deck[1]);
            ConnectBank(deck[^1], deck[^1] - deck[^2]);

            void ConnectBank(Vector2Int end, Vector2Int outward)
            {
                for (int i = 0; i < Steps.Length; i++)
                {
                    var neighbor = end + Steps[i];
                    int towardDeck = 1 << ((i + 2) % Steps.Length);
                    if (!deck.Contains(neighbor) && IsGround(neighbor) &&
                        roads.TryGetValue(neighbor, out int exits) && (exits & towardDeck) != 0)
                        return;
                }

                int direction = Array.IndexOf(Steps, outward);
                if (direction < 0)
                    return;

                // A dry ramp may span one unpaved cell before the painted road.
                var bank = end + outward;
                if (!IsGround(bank) || occupied.Contains(bank))
                    return;
                int entry = 1 << ((direction + 2) % Steps.Length);
                if (roads.TryGetValue(bank, out int bankExits))
                {
                    roads[bank] = bankExits | entry;
                    return;
                }

                var road = bank + outward;
                if (!IsGround(road) || occupied.Contains(road) || !roads.TryGetValue(road, out int roadExits))
                    return;
                roads[bank] = entry | (1 << direction);
                roads[road] = roadExits | entry;
            }
        }
    }
}
