using System.Collections.Generic;
using MeuPequenoReino.Gallery;
using UnityEditor;
using UnityEngine;

internal static class VillageRoadStroke
{
    [InitializeOnLoadMethod]
    private static void InstallUndoRefresh()
    {
        Undo.postprocessModifications += modifications =>
        {
            if (!EditorApplication.isPlayingOrWillChangePlaymode)
                foreach (var modification in modifications)
                    if (modification.currentValue.target is Transform moved &&
                        modification.currentValue.propertyPath.StartsWith("m_LocalPosition", System.StringComparison.Ordinal) &&
                        moved.TryGetComponent<VillagePlacement>(out var placement))
                        placement.RefreshSorting();
            return modifications;
        };
        Undo.undoRedoPerformed += () =>
        {
            var layout = Object.FindFirstObjectByType<VillageAuthoringLayout>();
            if (layout != null && !EditorApplication.isPlaying)
            {
                foreach (var placement in layout.Placements()) placement.RefreshSorting();
                layout.RefreshRoads();
                SceneView.RepaintAll();
            }
        };
    }

    public static IEnumerable<Vector2Int> Line(Vector2Int from, Vector2Int to)
    {
        int dx = Mathf.Abs(to.x - from.x);
        int dy = Mathf.Abs(to.y - from.y);
        int sx = to.x >= from.x ? 1 : -1;
        int sy = to.y >= from.y ? 1 : -1;
        int x = 0, y = 0;
        yield return from;
        while (x < dx || y < dy)
        {
            if (x < dx && (y == dy || (2 * x + 1) * dy <= (2 * y + 1) * dx))
            {
                x++;
                from.x += sx;
            }
            else
            {
                y++;
                from.y += sy;
            }
            yield return from;
        }
    }

    public static Vector2Int Aligned(Vector2Int from, Vector2Int to) =>
        Mathf.Abs(to.x - from.x) >= Mathf.Abs(to.y - from.y) ?
            new Vector2Int(to.x, from.y) : new Vector2Int(from.x, to.y);

    public static IEnumerable<Vector2Int> Box(Vector2Int from, Vector2Int to)
    {
        for (int y = Mathf.Min(from.y, to.y); y <= Mathf.Max(from.y, to.y); y++)
            for (int x = Mathf.Min(from.x, to.x); x <= Mathf.Max(from.x, to.x); x++)
                yield return new Vector2Int(x, y);
    }

    public static void Apply(VillageRoadLayer target, IEnumerable<Vector2Int> cells, VillageRoadTile tile,
        bool revealShared = false)
    {
        var layout = target.Layout;
        if (!VillageAuthoringLayout.InStage(target.Scope, layout.PreviewCompleted))
            return;
        var otherLane = layout.FindLayer(target.Scope, !target.Rural);
        var changed = new HashSet<Vector2Int>();
        foreach (var cell in cells)
        {
            var position = VillageAuthoringLayout.TileCell(cell);
            bool edited;
            if (tile != null)
            {
                if (otherLane.Map.HasTile(position) || target.Map.GetTile(position) == tile) continue;
                target.Map.SetTile(position, tile);
                edited = true;
            }
            else if (target.Scope == VillageEditScope.Shared)
            {
                if (!target.Map.HasTile(position)) continue;
                target.Map.SetTile(position, null);
                edited = true;
            }
            else
            {
                bool complete = target.Scope == VillageEditScope.Completed;
                var visible = layout.RoadOwner(cell, complete);
                if (visible != null && visible.Rural != target.Rural) continue;
                if (visible == null && revealShared &&
                    !layout.FindLayer(VillageEditScope.Shared, target.Rural).Map.HasTile(position)) continue;
                edited = target.Map.HasTile(position);
                if (edited) target.Map.SetTile(position, null);
                if (visible != null || revealShared)
                    edited |= layout.SetSharedRoadHidden(cell, complete, !revealShared);
            }
            if (!edited) continue;
            for (int y = -1; y <= 1; y++)
                for (int x = -1; x <= 1; x++)
                    changed.Add(cell + new Vector2Int(x, y));
        }
        foreach (var neighbor in changed)
            foreach (var layer in layout.Roads)
                layer.Map.RefreshTile(VillageAuthoringLayout.TileCell(neighbor));
    }
}
