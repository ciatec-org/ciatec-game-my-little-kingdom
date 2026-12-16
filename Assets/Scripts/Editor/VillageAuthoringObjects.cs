using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MeuPequenoReino.Gallery;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Tilemaps;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Tilemaps;

internal static class VillageAuthoringObjects
{
    [MenuItem("Meu Pequeno Reino/Editor da Vila/Criar catálogo e paletas ausentes")]
    public static void EnsureAssets()
    {
        string folder = VillageAuthoringMigration.AssetFolder;
        if (!AssetDatabase.IsValidFolder(folder))
            AssetDatabase.CreateFolder("Assets", "VillageAuthoring");
        if (!File.Exists(folder + "/Catalogo.asset"))
            CreateCatalog(folder);

        var ground = AssetDatabase.FindAssets("t:Tile",
                new[] { VillageAuthoringMigration.Art + "Landscape/TerrenoCoerente/Tiles" })
            .Select(AssetDatabase.GUIDToAssetPath).OrderBy(path => path, StringComparer.Ordinal)
            .Select(AssetDatabase.LoadAssetAtPath<Tile>).ToArray();
        CreatePalette(folder, "Vila - campo, agua e margens", ground.Where(tile =>
            !tile.name.StartsWith("GramaTerra", StringComparison.Ordinal) && tile.name != "TerraCompactada"));
        CreatePalette(folder, "Vila - solo reservado", ground.Where(tile =>
            tile.name.StartsWith("GramaTerra", StringComparison.Ordinal) || tile.name == "TerraCompactada"));
        var palette = AssetDatabase.LoadAssetAtPath<VillageRoadPalette>(folder + "/Caminhos.asset");
        if (palette != null && !palette.HasWideSprites) VillageWideRoadArt.Create(palette);
        if (palette != null)
            CreatePalette(folder, "Vila - vias manuais", AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(palette))
                .OfType<VillageRoadTile>().Where(tile => tile.Manual).OrderBy(tile => tile.Dirt).ThenBy(tile => tile.Face(false)));
        if (palette != null && palette.HasWideSprites)
            CreatePalette(folder, "Vila - pracas e detalhes", new TileBase[]
            {
                PlazaTile(folder, "Praca de pedra", palette.WideSprite(false, 15, 15)),
                VillageAuthoringMigration.Ground("GramaTrevo"),
                VillageAuthoringMigration.Ground("GramaPalha"),
                VillageAuthoringMigration.Ground("GramaAcostamento")
            });
        AssetDatabase.SaveAssets();
    }

    private static void CreateCatalog(string folder)
    {
        var entries = new List<VillageAssetCatalog.Entry>();
        var sizes = VillagePrototypeBuilder.AuthoringLots().ToDictionary(item => item.Prefab);
        foreach (string path in AssetDatabase.FindAssets("t:Prefab", new[] { VillageAuthoringMigration.Art.TrimEnd('/') })
            .Select(AssetDatabase.GUIDToAssetPath).OrderBy(path => path, StringComparer.Ordinal))
        {
            if (!path.Contains("/Prefabs/") || path.Contains("/Samples/"))
                continue;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null || !prefab.GetComponentInChildren<SpriteRenderer>(true)) continue;
            var entry = new VillageAssetCatalog.Entry { prefab = prefab };
            string name = Path.GetFileNameWithoutExtension(path);
            if (sizes.TryGetValue(name, out var definition))
            {
                entry.category = VillagePlacement.Category.Building;
                entry.footprint = definition.Cells.size;
                entry.hasEntrance = true;
                entry.entrance = definition.Door - definition.Cells.position;
                entry.supportsLot = definition.Mandatory;
            }
            else if (path.Contains("/Residential/"))
            {
                entry.category = VillagePlacement.Category.Building;
                entry.footprint = new Vector2Int(2, 2);
                entry.hasEntrance = true;
                entry.entrance = Vector2Int.down;
            }
            else if (name == "Bridge")
                entry.category = VillagePlacement.Category.Bridge;
            else if (path.Contains("/Infrastructure/"))
                entry.category = VillagePlacement.Category.Infrastructure;
            else if (path.Contains("/Decorations/") || path.Contains("/Landscape/"))
                entry.category = VillagePlacement.Category.Decor;
            else
                continue;
            entries.Add(entry);
        }
        var catalog = ScriptableObject.CreateInstance<VillageAssetCatalog>();
        AssetDatabase.CreateAsset(catalog, folder + "/Catalogo.asset");
        var data = new SerializedObject(catalog);
        var list = data.FindProperty("entries");
        list.arraySize = entries.Count;
        for (int i = 0; i < entries.Count; i++)
        {
            var field = list.GetArrayElementAtIndex(i);
            var entry = entries[i];
            field.FindPropertyRelative("prefab").objectReferenceValue = entry.prefab;
            field.FindPropertyRelative("category").enumValueIndex = (int)entry.category;
            field.FindPropertyRelative("footprint").vector2IntValue = entry.footprint;
            field.FindPropertyRelative("hasEntrance").boolValue = entry.hasEntrance;
            field.FindPropertyRelative("entrance").vector2IntValue = entry.entrance;
            field.FindPropertyRelative("supportsLot").boolValue = entry.supportsLot;
        }
        data.ApplyModifiedPropertiesWithoutUndo();
    }

    private static Tile PlazaTile(string folder, string name, Sprite sprite)
    {
        string path = $"{folder}/{name}.asset";
        var tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
        if (tile != null) return tile;
        tile = ScriptableObject.CreateInstance<Tile>();
        tile.sprite = sprite;
        tile.colliderType = Tile.ColliderType.None;
        AssetDatabase.CreateAsset(tile, path);
        return tile;
    }

    private static void CreatePalette(string folder, string name, IEnumerable<TileBase> tiles)
    {
        string path = $"{folder}/{name}.prefab";
        if (File.Exists(path)) return;
        GridPaletteUtility.CreateNewPalette(folder, name, GridLayout.CellLayout.Isometric,
            GridPalette.CellSizing.Manual, new Vector3(1f, .5f, 1f), GridLayout.CellSwizzle.XYZ);
        var contents = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var map = contents.GetComponentInChildren<Tilemap>();
            map.tileAnchor = Vector3.zero;
            int i = 0;
            foreach (var tile in tiles)
            {
                map.SetTile(new Vector3Int(i % 8, i / 8, 0), tile);
                i++;
            }
            PrefabUtility.SaveAsPrefabAsset(contents, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(contents);
        }
    }

    public static VillageRoadTile Manual(VillageRoadPalette palette, bool dirt, int face) =>
        AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(palette)).OfType<VillageRoadTile>()
            .First(tile => tile.Manual && tile.Dirt == dirt && tile.Face(false) == face);

    public static (string message, bool blocked) CheckPlacement(VillageAuthoringLayout layout, VillageEditScope scope,
        RectInt area, Vector2Int? door, VillagePlacement.Category? category)
    {
        var items = layout.Placements();
        string advisory = null;
        foreach (bool complete in new[] { false, true })
        {
            if (!VillageAuthoringLayout.InStage(scope, complete)) continue;
            var occupied = new HashSet<Vector2Int>();
            var access = new HashSet<Vector2Int>();
            VillagePlacementRules.CollectGround(layout, items, complete, occupied, access);
            var issue = VillagePlacementRules.CheckGround(layout, complete, area,
                category == VillagePlacement.Category.Building, occupied, access, out var conflict);
            string stage = complete ? "Concluída" : "Inicial";
            if (issue != VillagePlacementRules.Problem.None)
                return ($"{stage} · {VillagePlacementRules.Describe(issue, conflict)}", true);
            if (!door.HasValue) continue;
            issue = VillagePlacementRules.CheckEntrance(layout, complete, area, door.Value, occupied);
            if (issue == VillagePlacementRules.Problem.BlockedEntrance)
                return ($"{stage} · {VillagePlacementRules.Describe(issue, door.Value)}", true);
            if (issue == VillagePlacementRules.Problem.DisconnectedEntrance)
                advisory ??= $"{stage} · {VillagePlacementRules.Describe(issue, door.Value)}";
        }
        return (advisory, false);
    }

    public static Vector3 ModelPoint(VillageAuthoringLayout layout, Vector2Int cell, VillageAssetCatalog.Entry entry)
    {
        var point = layout.Point(cell);
        return entry.category == VillagePlacement.Category.Building ?
            (point + layout.Point(cell + entry.footprint - Vector2Int.one)) * .5f : point;
    }

    public static VillagePlacement Place(VillageAuthoringLayout layout, VillageEditScope scope, Vector2Int cell,
        VillageAssetCatalog.Entry entry, bool mandatory, string name)
    {
        if (!VillageAuthoringLayout.InStage(scope, layout.PreviewCompleted)) return null;
        var parent = Parent(layout, mandatory ? VillageEditScope.Shared : scope);
        Vector3 world = layout.Point(cell);
        var root = VillageAuthoringMigration.Node(parent, mandatory ? "Lote · " +
            (string.IsNullOrWhiteSpace(name) ? entry.prefab.name : name.Trim()) : entry.prefab.name, world);
        var model = (GameObject)PrefabUtility.InstantiatePrefab(entry.prefab, root);
        model.transform.position = ModelPoint(layout, cell, entry);
        if (model.GetComponent<SortingGroup>() == null) model.AddComponent<SortingGroup>();
        var group = model.GetComponent<SortingGroup>();
        float depth = entry.category == VillagePlacement.Category.Building ?
            model.transform.position.y - (entry.footprint.x + entry.footprint.y) * .125f + .22f : world.y;
        group.sortingOrder = VillagePrototype.GroundOrder(depth);

        var footprint = new RectInt(cell, entry.footprint);
        GameObject reserve = mandatory ? Reserve(layout, root, footprint) : null;
        var item = VillageAuthoringMigration.ConfigurePlacement(root, layout,
            mandatory ? VillagePlacement.Category.MandatoryLot : entry.category,
            mandatory ? VillageEditScope.Shared : scope, footprint, entry.hasEntrance ? cell + entry.entrance : null,
            Guid.NewGuid().ToString("N"), reserve, mandatory ? model : null);
        item.ShowStage(layout.PreviewCompleted);
        Undo.RegisterCreatedObjectUndo(root.gameObject, "Colocar objeto na vila");
        if (entry.prefab.name is "Mill" or "AmusementPark" or "Forge")
        {
            var original = layout.Placements().FirstOrDefault(other => other.StableId == "g4-" + entry.prefab.name);
            var motion = layout.Scenery.GetComponentInChildren<GalleryMotion>(true);
            if (original != null && original.CompletedArt != null && original.CompletedArt.transform.childCount > 0 && motion != null)
            {
                Undo.RecordObject(motion, "Vincular mecanismos do prefab");
                motion.BindCopy(original.CompletedArt.transform.GetChild(0), model.transform);
                EditorUtility.SetDirty(motion);
            }
        }
        Selection.activeGameObject = root.gameObject;
        EditorSceneManager.MarkSceneDirty(root.gameObject.scene);
        return item;
    }

    private static GameObject Reserve(VillageAuthoringLayout layout, Transform anchor, RectInt footprint)
    {
        var root = VillageAuthoringMigration.Node(anchor, "Inicial · reserva", anchor.position);
        var grid = root.gameObject.AddComponent<Grid>();
        grid.cellLayout = layout.Grid.cellLayout;
        grid.cellSize = layout.Grid.cellSize;
        var soil = VillageAuthoringMigration.CopyLayer(root, layout.Terrain, "Solo reservado", Vector3.zero, -3160);
        foreach (var cell in footprint.allPositionsWithin)
        {
            int edge = 0;
            for (int i = 0; i < VillageAuthoringLayout.Steps.Length; i++)
                if (!footprint.Contains(cell + VillageAuthoringLayout.Steps[i])) edge |= 1 << i;
            soil.SetTile(VillageAuthoringLayout.TileCell(cell - footprint.position),
                VillageAuthoringMigration.Ground(edge == 0 ? "TerraCompactada" : $"GramaTerra_{edge:00}"));
        }
        return root.gameObject;
    }

    public static void Spawn(VillageAuthoringLayout layout, VillageEditScope scope, Vector2Int cell, bool animal)
    {
        var controller = layout.GetComponent<VillagePrototype>();
        var template = controller.Patrols.FirstOrDefault(patrol => patrol.animal == animal &&
            patrol.frames != null && patrol.frames.Length > 0);
        if (template == null || !VillageAuthoringLayout.InStage(scope, layout.PreviewCompleted)) return;
        var anchor = VillageAuthoringMigration.Node(Parent(layout, scope),
            animal ? "Patrulha animal" : "Patrulha morador", layout.Point(cell));
        var sprite = anchor.gameObject.AddComponent<SpriteRenderer>();
        sprite.sprite = template.frames[0];
        sprite.sharedMaterial = template.picture.sharedMaterial;
        var depth = anchor.gameObject.AddComponent<SortingGroup>();
        depth.sortingOrder = VillagePrototype.GroundOrder(anchor.position.y);
        VillageAuthoringMigration.ConfigurePlacement(anchor, layout, VillagePlacement.Category.Spawn, scope, default,
            null, Guid.NewGuid().ToString("N"));
        Undo.RegisterCreatedObjectUndo(anchor.gameObject, "Adicionar patrulha à vila");

        Undo.RecordObject(controller, "Vincular patrulha");
        var data = new SerializedObject(controller);
        var list = data.FindProperty("patrols");
        int i = list.arraySize;
        list.arraySize++;
        var field = list.GetArrayElementAtIndex(i);
        field.FindPropertyRelative("actor").objectReferenceValue = anchor;
        field.FindPropertyRelative("depth").objectReferenceValue = depth;
        field.FindPropertyRelative("picture").objectReferenceValue = sprite;
        field.FindPropertyRelative("animal").boolValue = animal;
        field.FindPropertyRelative("speed").floatValue = template.speed;
        field.FindPropertyRelative("offset").floatValue = 0;
        field.FindPropertyRelative("route").arraySize = 0;
        var frames = field.FindPropertyRelative("frames");
        frames.arraySize = template.frames.Length;
        for (int j = 0; j < template.frames.Length; j++)
            frames.GetArrayElementAtIndex(j).objectReferenceValue = template.frames[j];
        data.ApplyModifiedProperties();
        Selection.activeGameObject = anchor.gameObject;
    }

    private static Transform Parent(VillageAuthoringLayout layout, VillageEditScope scope) =>
        scope switch
        {
            VillageEditScope.Initial => layout.Initial.transform,
            VillageEditScope.Completed => layout.Completed.transform,
            _ => layout.Scenery
        };

    public static void Snap(VillageAuthoringLayout layout, VillagePlacement item)
    {
        Undo.RegisterFullObjectHierarchyUndo(item.gameObject, "Encaixar objeto na grade");
        item.transform.position = layout.Snap(item.transform.position, item.SnapOffset);
        item.SavePosition(layout.PreviewCompleted);
        PrefabUtility.RecordPrefabInstancePropertyModifications(item.transform);
        PrefabUtility.RecordPrefabInstancePropertyModifications(item);
        item.RefreshSorting();
        if (item.Kind == VillagePlacement.Category.Bridge) layout.RefreshRoads();
        EditorSceneManager.MarkSceneDirty(item.gameObject.scene);
    }

    public static void Mirror(VillageAuthoringLayout layout, VillagePlacement item)
    {
        if (item.Solid) return;
        Undo.RecordObject(item.transform, "Espelhar objeto");
        var scale = item.transform.localScale;
        scale.x *= -1;
        item.transform.localScale = scale;
        EditorSceneManager.MarkSceneDirty(layout.gameObject.scene);
    }
}
