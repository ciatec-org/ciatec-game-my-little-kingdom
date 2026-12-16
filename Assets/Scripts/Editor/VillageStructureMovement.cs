using System.Collections.Generic;
using System.Linq;
using MeuPequenoReino.Gallery;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

internal static class VillageStructureMovement
{
    public static Transform Root(VillageAuthoringLayout layout, Transform picked)
    {
        if (picked == null || picked == layout.Scenery || !picked.gameObject.activeInHierarchy || !picked.IsChildOf(layout.Scenery))
            return null;
        var placement = picked.GetComponentInParent<VillagePlacement>();
        if (placement != null)
            return placement.InStage(layout.PreviewCompleted) ? placement.transform : null;

        // The original G4 scenery and perimeter modules already have a sorting root.
        Transform root = null;
        for (var node = picked; node != layout.Scenery; node = node.parent)
            if (node.TryGetComponent<SortingGroup>(out _) &&
                node.GetComponentInChildren<SpriteRenderer>(true) != null)
                root = node;
        return root;
    }

    public static Transform[] SelectionRoots(VillageAuthoringLayout layout) =>
        Selection.transforms.Select(item => Root(layout, item)).Where(item => item != null).Distinct().ToArray();

    public static Vector3 Offset(VillageAuthoringLayout layout, Vector2Int delta) =>
        layout.Point(delta) - layout.Point(Vector2Int.zero);

    public static RectInt Footprint(VillageAuthoringLayout layout, Transform root, Vector2Int delta)
    {
        var area = root.TryGetComponent<VillagePlacement>(out var item) && item.Kind != VillagePlacement.Category.Spawn &&
            item.Kind != VillagePlacement.Category.Bridge ?
            item.Footprint(layout) : new RectInt(layout.CellAt(root.position), Vector2Int.one);
        return new RectInt(area.position + delta, area.size);
    }

    public static VillageEditScope ScopeOf(VillageAuthoringLayout layout, Transform root)
    {
        var phase = layout.PreviewCompleted ? VillageEditScope.Completed : VillageEditScope.Initial;
        if (root.TryGetComponent<VillagePlacement>(out var item))
            return item.IndependentPositions ? phase : item.Scope;
        return root.IsChildOf(layout.Initial.transform) ? VillageEditScope.Initial :
            root.IsChildOf(layout.Completed.transform) ? VillageEditScope.Completed : VillageEditScope.Shared;
    }

    public static string Warning(VillageAuthoringLayout layout, Transform[] roots, Vector2Int delta) =>
        Check(layout, roots, delta).message;

    public static (string message, bool blocked) Check(VillageAuthoringLayout layout, Transform[] roots, Vector2Int delta)
    {
        if (delta == Vector2Int.zero) return default;
        var moving = new HashSet<Transform>(roots);
        var others = layout.Placements().Where(item => !moving.Contains(item.transform)).ToArray();
        string advisory = null;
        foreach (bool complete in new[] { false, true })
        {
            string stage = complete ? "Concluída" : "Inicial";
            var stagedRoots = roots.Where(root => VillageAuthoringLayout.InStage(ScopeOf(layout, root), complete)).ToArray();
            if (stagedRoots.Length == 0) continue;
            var occupied = new HashSet<Vector2Int>();
            var access = new HashSet<Vector2Int>();
            VillagePlacementRules.CollectGround(layout, others, complete, occupied, access);

            foreach (var root in stagedRoots)
            {
                var item = root.GetComponent<VillagePlacement>();
                if (item != null && item.Kind == VillagePlacement.Category.Bridge)
                {
                    var deck = item.Deck(layout).Select(cell => cell + delta).ToArray();
                    if (deck.Length > 0 && (!deck.Any(layout.IsWater) || deck.Any(occupied.Contains)))
                        return ($"{stage} · {root.name}: confira o tabuleiro e o acesso à travessia.", true);
                    continue;
                }
                var area = Footprint(layout, root, delta);
                bool solid = item != null && item.Solid;
                var issue = VillagePlacementRules.CheckGround(layout, complete, area, solid, occupied, access, out var cell);
                if (issue != VillagePlacementRules.Problem.None)
                    return ($"{stage} · {root.name}: {VillagePlacementRules.Describe(issue, cell)}", true);
                if (solid)
                    foreach (var position in area.allPositionsWithin) occupied.Add(position);
            }

            foreach (var root in stagedRoots)
            {
                if (!root.TryGetComponent<VillagePlacement>(out var item) || !item.HasEntrance) continue;
                var door = item.Entrance(layout, complete) + delta;
                var issue = VillagePlacementRules.CheckEntrance(layout, complete, Footprint(layout, root, delta), door, occupied);
                if (issue == VillagePlacementRules.Problem.BlockedEntrance)
                    return ($"{stage} · {root.name}: {VillagePlacementRules.Describe(issue, door)}", true);
                if (issue == VillagePlacementRules.Problem.DisconnectedEntrance)
                    advisory ??= $"{stage} · {root.name}: {VillagePlacementRules.Describe(issue, door)}";
            }
        }
        return (advisory, false);
    }

    private static IEnumerable<Transform> DetachedLights(VillageAuthoringLayout layout, HashSet<Transform> moving)
    {
        // The G4 builder saved these pools as stage siblings, whereas prefab masks
        // already follow the structure's Transform. Preserve the existing bindings.
        bool IsFixture(Transform item) => item.name is "Portão compartilhado" or "Torre de canto" or "Poste da vila";
        if (!moving.Any(IsFixture)) yield break;
        var lighting = layout.GetComponent<GalleryLightingCycle>();
        if (lighting == null) yield break;
        var pools = new SerializedObject(lighting).FindProperty("groundLights");
        var fixtures = layout.Scenery.GetComponentsInChildren<SortingGroup>().Select(group => group.transform)
            .Where(IsFixture).ToArray();
        for (int i = 0; i < pools.arraySize; i++)
        {
            if (pools.GetArrayElementAtIndex(i).objectReferenceValue is not SpriteRenderer pool ||
                pool == null || pool.name != "Luz de chão" ||
                (pool.transform.parent != layout.Initial.transform && pool.transform.parent != layout.Completed.transform))
                continue;
            var owner = fixtures.Where(fixture => fixture.IsChildOf(pool.transform.parent) &&
                (fixture.position - pool.transform.position).sqrMagnitude < .49f)
                .OrderBy(fixture => (fixture.position - pool.transform.position).sqrMagnitude).FirstOrDefault();
            if (owner != null && moving.Contains(owner)) yield return pool.transform;
        }
    }

    public static void Apply(VillageAuthoringLayout layout, Transform[] roots, Vector2Int delta)
    {
        if (roots.Length == 0 || delta == Vector2Int.zero) return;
        const string operation = "Mover estruturas da vila";
        Undo.IncrementCurrentGroup();
        int undo = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName(operation);
        var offset = Offset(layout, delta);
        var controls = layout.GetComponent<VillagePrototype>();
        var moved = new HashSet<Transform>(roots);
        foreach (var light in DetachedLights(layout, moved).Distinct())
        {
            Undo.RecordObject(light, operation);
            light.position += offset;
        }
        var routes = controls.Patrols.Where(patrol => patrol.actor != null &&
            moved.Contains(patrol.actor) && patrol.route is { Length: > 0 }).ToArray();
        if (routes.Length > 0)
        {
            Undo.RegisterCompleteObjectUndo(controls, operation);
            foreach (var patrol in routes)
                patrol.route = patrol.route.Select(point => point + offset).ToArray();
        }

        foreach (var root in roots)
        {
            var item = root.GetComponent<VillagePlacement>();
            var groups = root.GetComponentsInChildren<SortingGroup>(true);
            Undo.RecordObject(root, operation);
            Undo.RecordObjects(groups, operation);
            int oldDepth = VillagePrototype.GroundOrder(root.position.y);
            root.position += offset;
            if (item != null)
            {
                if (item.IndependentPositions)
                {
                    Undo.RecordObject(item, operation);
                    item.SavePosition(layout.PreviewCompleted);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(item);
                }
                item.RefreshSorting();
            }
            else
                foreach (var group in groups.Where(group => group.transform == root ||
                    group.transform.parent.GetComponentInParent<SortingGroup>(true) == null))
                    group.sortingOrder += VillagePrototype.GroundOrder(root.position.y) - oldDepth;

            PrefabUtility.RecordPrefabInstancePropertyModifications(root);
            foreach (var group in groups) PrefabUtility.RecordPrefabInstancePropertyModifications(group);
        }
        layout.RefreshRoads();
        EditorSceneManager.MarkSceneDirty(layout.gameObject.scene);
        Undo.FlushUndoRecordObjects();
        Undo.CollapseUndoOperations(undo);
    }
}
