using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MeuPequenoReino.Gallery;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

internal static class VillageAuthoringMigration
{
    public const string ScenePath = "Assets/Scenes/VillageAuthoring.unity";
    public const string AssetFolder = "Assets/VillageAuthoring";
    public const string Art = "Assets/Art/Converted/ExperimentalVillage/";

    [MenuItem("Meu Pequeno Reino/Editor da Vila/Migrar G4 para nova cena")]
    public static void Create()
    {
        if (File.Exists(ScenePath) || File.Exists(AssetFolder + "/Caminhos.asset"))
            throw new InvalidOperationException("Já existe uma migração. Abra VillageAuthoring.unity para editar a vila.");
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        // SaveScene with saveAsCopy here would leave objects bound to the legacy scene.
        // A new asset opened for migration gives all following operations their own scene.
        if (!AssetDatabase.CopyAsset(VillagePrototypeBuilder.ScenePath, ScenePath))
            throw new InvalidOperationException("Falha ao copiar a cena G4.");
        var scene = EditorSceneManager.OpenScene(ScenePath);
        var root = scene.GetRootGameObjects().Single(go => go.TryGetComponent<VillagePrototype>(out _)).transform;
        root.name = "Editor da Vila";
        var scenery = Child(root, "Terreno e cenário compartilhado");
        var initial = Child(scenery, "Vila inicial");
        var complete = Child(scenery, "Vila concluída");
        var grid = Child(scenery, "Grade isométrica compartilhada").GetComponent<Grid>();
        var terrain = Child(grid.transform, "Campo · grama e água").GetComponent<Tilemap>();
        var soil = Child(Child(initial, "Reservas de construção"), "Solo dos lotes vazios").GetComponent<Tilemap>();

        var water = CopyLayer(grid.transform, terrain, "Água", terrain.transform.localPosition);
        var waterTiles = new[] { Ground("AguaBase"), Ground("AguaCorrente"), Ground("AguaOndulacao") };
        foreach (var position in terrain.cellBounds.allPositionsWithin)
        {
            var tile = terrain.GetTile(position);
            if (!waterTiles.Contains(tile)) continue;
            water.SetTile(position, tile);
            terrain.SetTile(position, null);
        }
        terrain.name = "Grama e campo";
        var plaza = CopyLayer(grid.transform, terrain, "Praças", Vector3.zero, -3110);
        CopyLayer(grid.transform, terrain, "Decoração de chão", Vector3.zero, -3100);

        var layout = root.gameObject.AddComponent<VillageAuthoringLayout>();
        var palette = CreateRoadPalette();
        var data = new SerializedObject(layout);
        Ref(data, "grid", grid);
        Ref(data, "scenery", scenery);
        Ref(data, "initial", initial.gameObject);
        Ref(data, "completed", complete.gameObject);
        Ref(data, "terrain", terrain);
        Ref(data, "water", water);
        Ref(data, "plaza", plaza);
        Ref(data, "roadPalette", palette);
        data.ApplyModifiedPropertiesWithoutUndo();

        var bridge = Child(scenery, "Ponte");
        var bridgePlacement = ConfigurePlacement(bridge, layout, VillagePlacement.Category.Bridge,
            VillageEditScope.Shared, default, null, "ponte");
        var bridgeData = new SerializedObject(bridgePlacement);
        var deck = VillagePrototypeBuilder.AuthoringBridgeDeck();
        var deckField = bridgeData.FindProperty("deck");
        deckField.arraySize = deck.Length;
        var bridgeCell = layout.CellAt(bridge.position);
        for (int i = 0; i < deck.Length; i++)
            deckField.GetArrayElementAtIndex(i).vector2IntValue = deck[i] - bridgeCell;
        bridgeData.ApplyModifiedPropertiesWithoutUndo();
        data.Update();
        Ref(data, "bridge", bridgePlacement);
        data.ApplyModifiedPropertiesWithoutUndo();

        var firstRoad = Child(initial, "Vias e praças da vila inicial");
        var lastRoad = Child(complete, "Vias e praças da vila concluída");
        var layers = new List<VillageRoadLayer>();
        foreach (var parent in new[] { (VillageEditScope.Shared, grid.transform),
            (VillageEditScope.Initial, firstRoad), (VillageEditScope.Completed, lastRoad) })
            foreach (bool rural in new[] { false, true })
            {
                string label = rural ? "Calçamento rural" : "Calçamento da vila";
                var source = Child(firstRoad, label).GetComponent<Tilemap>();
                var layer = CopyLayer(parent.Item2, source, label + " · editável", source.transform.localPosition);
                var marker = layer.gameObject.AddComponent<VillageRoadLayer>();
                var info = new SerializedObject(marker);
                Ref(info, "layout", layout);
                Ref(info, "tilemap", layer);
                info.FindProperty("scope").enumValueIndex = (int)parent.Item1;
                info.FindProperty("rural").boolValue = rural;
                info.ApplyModifiedPropertiesWithoutUndo();
                layers.Add(marker);
            }
        data.Update();
        Refs(data, "roads", layers);
        data.ApplyModifiedPropertiesWithoutUndo();

        var tokens = new Dictionary<(int, int), VillageRoadTile>();
        var variants = palette.Variants(false);
        foreach (bool rural in new[] { false, true })
        {
            string label = rural ? "Calçamento rural" : "Calçamento da vila";
            var first = Child(firstRoad, label).GetComponent<Tilemap>();
            var last = Child(lastRoad, label).GetComponent<Tilemap>();
            var positions = new HashSet<Vector3Int>();
            foreach (var position in first.cellBounds.allPositionsWithin) positions.Add(position);
            foreach (var position in last.cellBounds.allPositionsWithin) positions.Add(position);
            foreach (var position in positions.OrderBy(p => p.x).ThenBy(p => p.y))
            {
                var a = first.GetTile(position);
                var b = last.GetTile(position);
                if (a == null && b == null) continue;
                int firstFace = a != null ? Array.IndexOf(variants, a) : -1;
                int lastFace = b != null ? Array.IndexOf(variants, b) : -1;
                if (a != null && firstFace < 0 || b != null && lastFace < 0)
                    throw new InvalidOperationException($"Variante G4 sem definição em {position}.");
                var pair = (firstFace < 0 ? lastFace : firstFace, lastFace < 0 ? firstFace : lastFace);
                if (!tokens.TryGetValue(pair, out var token))
                    tokens.Add(pair, token = MakeRoad(palette, false, pair.Item1, pair.Item2, false,
                        $"G4 · {pair.Item1:00}/{pair.Item2:00}"));
                var scope = a == null ? VillageEditScope.Completed :
                    b == null ? VillageEditScope.Initial : VillageEditScope.Shared;
                layout.FindLayer(scope, rural).Map.SetTile(position, token);
            }
            Object.DestroyImmediate(first.gameObject);
            Object.DestroyImmediate(last.gameObject);
        }

        foreach (var lot in VillagePrototypeBuilder.AuthoringLots())
        {
            var model = scenery.GetComponentsInChildren<Transform>(true).Single(t => t.name == lot.Name);
            if (lot.Mandatory)
            {
                var anchor = Node(scenery, "Lote · " + lot.Name, layout.Point(lot.Cells.position));
                var reserve = Node(anchor, "Inicial · reserva", anchor.position);
                var building = Node(anchor, "Concluída · construção", anchor.position);
                Child(initial, "Reserva | " + lot.Name).SetParent(reserve, true);
                model.SetParent(building, true);
                if (lot.Prefab == "Forge")
                    complete.Find("Clarão da fornalha no piso")?.SetParent(building, true);

                var localGrid = Node(reserve, "Grade do solo", anchor.position).gameObject.AddComponent<Grid>();
                localGrid.cellLayout = grid.cellLayout;
                localGrid.cellSize = grid.cellSize;
                var lotSoil = CopyLayer(localGrid.transform, soil, "Solo reservado", Vector3.zero);
                foreach (var cell in lot.Cells.allPositionsWithin)
                    lotSoil.SetTile(VillageAuthoringLayout.TileCell(cell - lot.Cells.position),
                        soil.GetTile(VillageAuthoringLayout.TileCell(cell)));
                var placement = ConfigurePlacement(anchor, layout, VillagePlacement.Category.MandatoryLot,
                    VillageEditScope.Shared, lot.Cells, lot.Door, "g4-" + lot.Prefab, reserve.gameObject, building.gameObject);
                placement.ShowStage(false);
            }
            else
                ConfigurePlacement(model, layout, VillagePlacement.Category.Building,
                    model.IsChildOf(complete) ? VillageEditScope.Completed : VillageEditScope.Shared,
                    lot.Cells, lot.Door, "g4-" + lot.Prefab);
        }

        Object.DestroyImmediate(soil.transform.parent.gameObject);
        var control = new SerializedObject(root.GetComponent<VillagePrototype>());
        var overlay = control.FindProperty("gridOverlay");
        if (overlay.objectReferenceValue is GameObject oldGuide)
        {
            overlay.objectReferenceValue = null;
            control.ApplyModifiedPropertiesWithoutUndo();
            Object.DestroyImmediate(oldGuide);
        }

        layout.ShowStage(false);
        VillageAuthoringObjects.EnsureAssets();
        AssetDatabase.SaveAssets();
        if (!EditorSceneManager.SaveScene(scene))
            throw new InvalidOperationException("Falha ao gravar a cena editável.");
        Selection.activeGameObject = root.gameObject;
        Debug.Log($"Village Editor: migração salva em {ScenePath}; {tokens.Count} combinações G4.");
    }

    internal static VillagePlacement ConfigurePlacement(Transform anchor, VillageAuthoringLayout layout,
        VillagePlacement.Category kind, VillageEditScope scope, RectInt cells, Vector2Int? entrance, string id,
        GameObject initial = null, GameObject complete = null)
    {
        var placement = anchor.gameObject.AddComponent<VillagePlacement>();
        var info = new SerializedObject(placement);
        var origin = layout.CellAt(anchor.position);
        info.FindProperty("stableId").stringValue = id;
        info.FindProperty("category").enumValueIndex = (int)kind;
        info.FindProperty("scope").enumValueIndex = (int)scope;
        info.FindProperty("footprint").rectIntValue = new RectInt(cells.position - origin, cells.size);
        info.FindProperty("snapOffset").vector3Value = anchor.position - layout.Point(origin);
        info.FindProperty("hasEntrance").boolValue = entrance.HasValue;
        info.FindProperty("entrance").vector2IntValue = entrance.GetValueOrDefault() - origin;
        Ref(info, "initial", initial);
        Ref(info, "completed", complete);
        var groups = anchor.GetComponentsInChildren<SortingGroup>(true)
            .Where(group => group.transform.parent == null ||
                group.transform.parent.GetComponentInParent<SortingGroup>(true) == null).ToArray();
        var depth = info.FindProperty("depth");
        depth.arraySize = groups.Length;
        for (int i = 0; i < groups.Length; i++)
        {
            var entry = depth.GetArrayElementAtIndex(i);
            entry.FindPropertyRelative("group").objectReferenceValue = groups[i];
            entry.FindPropertyRelative("relativeOrder").intValue =
                groups[i].sortingOrder - VillagePrototype.GroundOrder(anchor.position.y);
        }
        info.ApplyModifiedPropertiesWithoutUndo();
        return placement;
    }

    private static VillageRoadPalette CreateRoadPalette()
    {
        if (!AssetDatabase.IsValidFolder(AssetFolder))
            AssetDatabase.CreateFolder("Assets", "VillageAuthoring");

        var palette = ScriptableObject.CreateInstance<VillageRoadPalette>();
        AssetDatabase.CreateAsset(palette, AssetFolder + "/Caminhos.asset");
        var data = new SerializedObject(palette);
        Refs(data, "stone", Faces("CaminhoPedra"));
        Refs(data, "dirt", Faces("CaminhoTerra"));
        Ref(data, "automaticStone", MakeRoad(palette, false, -1, -1, false, "Pedra automática"));
        Ref(data, "automaticDirt", MakeRoad(palette, true, -1, -1, false, "Terra automática"));
        data.ApplyModifiedPropertiesWithoutUndo();

        foreach (bool dirt in new[] { false, true })
            for (int i = 0; i < 20; i++)
                MakeRoad(palette, dirt, i, i, true, $"{(dirt ? "Terra" : "Pedra")} · {FaceName(i)}");
        return palette;
    }

    internal static string FaceName(int index) => index < 16 ? $"{index:00}" : $"Wide_{index - 16}";
    private static Tile[] Faces(string folder) => Enumerable.Range(0, 20)
        .Select(i => Load<Tile>($"Infrastructure/Tiles/{folder}/{FaceName(i)}.asset")).ToArray();

    private static VillageRoadTile MakeRoad(VillageRoadPalette palette, bool dirt, int first, int last, bool manual, string name)
    {
        var token = ScriptableObject.CreateInstance<VillageRoadTile>();
        token.name = name;
        var data = new SerializedObject(token);
        Ref(data, "palette", palette);
        data.FindProperty("dirt").boolValue = dirt;
        data.FindProperty("initialFace").intValue = first;
        data.FindProperty("completedFace").intValue = last;
        data.FindProperty("manual").boolValue = manual;
        data.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.AddObjectToAsset(token, palette);
        return token;
    }

    internal static T Load<T>(string relative) where T : Object =>
        AssetDatabase.LoadAssetAtPath<T>(Art + relative) ??
        throw new InvalidOperationException("Asset ausente: " + relative);

    internal static Tile Ground(string name) => Load<Tile>("Landscape/TerrenoCoerente/Tiles/" + name + ".asset");

    private static Transform Child(Transform parent, string name) =>
        parent.Find(name) ?? throw new InvalidOperationException($"Falta {name} em {parent.name}.");

    internal static Transform Node(Transform parent, string name, Vector3 world)
    {
        var child = new GameObject(name).transform;
        child.SetParent(parent, false);
        child.position = world;
        return child;
    }

    internal static Tilemap CopyLayer(Transform parent, Tilemap source, string name, Vector3 offset, int? order = null)
    {
        var node = Node(parent, name, parent.position);
        node.localPosition = offset;
        var map = node.gameObject.AddComponent<Tilemap>();
        map.tileAnchor = source.tileAnchor;
        map.orientation = source.orientation;
        map.orientationMatrix = source.orientationMatrix;
        map.color = source.color;
        var renderer = node.gameObject.AddComponent<TilemapRenderer>();
        EditorUtility.CopySerialized(source.GetComponent<TilemapRenderer>(), renderer);
        if (order.HasValue) renderer.sortingOrder = order.Value;
        return map;
    }

    internal static void Ref(SerializedObject target, string key, Object value) =>
        target.FindProperty(key).objectReferenceValue = value;

    private static void Refs<T>(SerializedObject target, string key, IReadOnlyList<T> refs) where T : Object
    {
        var list = target.FindProperty(key);
        list.arraySize = refs.Count;
        for (int i = 0; i < refs.Count; i++)
            list.GetArrayElementAtIndex(i).objectReferenceValue = refs[i];
    }
}
