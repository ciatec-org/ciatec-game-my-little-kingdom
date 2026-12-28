using System;
using System.Collections.Generic;
using System.Linq;
using MeuPequenoReino.Gallery;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Tilemaps;
using UnityEngine;
using UnityEngine.Tilemaps;

internal sealed partial class VillageAuthoringWindow : EditorWindow
{
    private enum RoadShape { Pincel, Linha, Retângulo }
    private enum Mode { Seleção, Mover, Posicionar, Pintar, Apagar, Unity }
    private static readonly string[] ScopeNames = { "Compartilhado", "Só inicial", "Só concluída" };

    private const int SceneControlHint = 0x56494C41;
    private static readonly string[] ToolNames = { "Selecionar", "Mover", "Colocar", "Pintar via", "Apagar via", "Nativo" };
    private VillageEditScope scope;
    private bool nativeToolsCaptured;
    private Tool previousTool;
    private bool previousToolsHidden;
    private bool revealShared;
    private SceneView strokeView;
    private Mode mode;
    private RoadShape shape;
    private bool rural;
    private bool dirt;
    private int face = -1;
    private bool gridGuide = true;
    private Vector2 scroll;
    private Vector2Int first, last;
    private int activeControl;
    private int undoGroup;
    private bool showObjects;
    private bool showFauna;
    private bool spawnAnimal;
    private int catalogIndex;
    private bool mandatory;
    private string lotName = "";
    private VillagePlacement.Category objectCategory = VillagePlacement.Category.Building;
    private VillageAssetCatalog catalog;
    private VillageAssetCatalog.Entry selectedAsset;
    private SpriteRenderer[] placementSprites;

    [MenuItem("Meu Pequeno Reino/Editor da Vila/Abrir cena e ferramentas")]
    public static void Open()
    {
        if (FindFirstObjectByType<VillageAuthoringLayout>() == null &&
            !EditorApplication.isPlaying &&
            EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            EditorSceneManager.OpenScene(VillageAuthoringMigration.ScenePath);
        GetWindow<VillageAuthoringWindow>("Editor da Vila");
    }

    private void OnEnable()
    {
        SceneView.duringSceneGui += OnSceneGUI;
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
        Undo.undoRedoPerformed += OnUndoRedo;
    }

    private void OnDisable()
    {
        SceneView.duringSceneGui -= OnSceneGUI;
        EditorApplication.playModeStateChanged -= OnPlayModeChanged;
        Undo.undoRedoPerformed -= OnUndoRedo;
        EndStroke();
        CancelMove();
        DestroyGhostResources();
        RestoreNativeTools();
    }

    private void OnSelectionChange() => Refresh();

    private void OnUndoRedo()
    {
        EndStroke();
        CancelMove();
        Refresh();
    }

    private void OnPlayModeChanged(PlayModeStateChange change)
    {
        SetMode(Mode.Unity);
        Repaint();
    }

    private void OnGUI()
    {
        var layout = FindFirstObjectByType<VillageAuthoringLayout>();
        if (layout == null)
        {
            EditorGUILayout.HelpBox("Abra Assets/Scenes/VillageAuthoring.unity.", MessageType.Info);
            if (GUILayout.Button("Abrir cena editável")) Open();
            return;
        }

        using var scrollView = new EditorGUILayout.ScrollViewScope(scroll);
        scroll = scrollView.scrollPosition;
        using var editMode = new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode || strokeView != null);

        bool complete = GUILayout.Toolbar(layout.PreviewCompleted ? 1 : 0, new[] { "Inicial", "Concluída" }) == 1;
        if (complete != layout.PreviewCompleted)
        {
            EndStroke();
            CancelMove();
            var phaseObjects = layout.Placements().SelectMany(item => new UnityEngine.Object[]
                { item.InitialArt, item.CompletedArt, item.IndependentPositions ? item.transform : null })
                .Append(layout.Initial).Append(layout.Completed).Where(item => item != null).ToArray();
            Undo.RecordObjects(phaseObjects, "Trocar fase da vila");
            layout.ShowStage(complete);
            if (scope != VillageEditScope.Shared)
                scope = complete ? VillageEditScope.Completed : VillageEditScope.Initial;
            Refresh();
        }

        var available = new[] { VillageEditScope.Shared, complete ? VillageEditScope.Completed : VillageEditScope.Initial };
        var current = Array.IndexOf(available, scope);
        var nextScope = available[EditorGUILayout.Popup("Escopo da edição", Mathf.Max(0, current),
            available.Select(value => ScopeNames[(int)value]).ToArray())];
        if (scope != nextScope)
        {
            EndStroke();
            CancelMove();
            scope = nextScope;
            Refresh();
        }

        int tool = GUILayout.Toolbar((int)mode, ToolNames);
        if (tool >= 0) SetMode((Mode)tool);
        if (mode == Mode.Unity)
            EditorGUILayout.LabelField("Ferramentas e seleção nativas", EditorStyles.miniLabel);
        if (mode is Mode.Seleção or Mode.Mover) DrawMovement(layout);
        gridGuide = EditorGUILayout.Toggle("Grade e ocupação", gridGuide);

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Vias", EditorStyles.boldLabel);
        rural = EditorGUILayout.Popup("Tilemap da via", rural ? 1 : 0, new[] { "Urbano", "Rural · encaixe G4" }) == 1;
        shape = (RoadShape)EditorGUILayout.EnumPopup("Traço", shape);
        dirt = EditorGUILayout.Popup("Material", dirt ? 1 : 0, new[] { "Pedra", "Terra" }) == 1;
        face = EditorGUILayout.Popup("Conexão", face + 1,
            new[] { "Automática" }.Concat(Enumerable.Range(0, 20).Select(VillageAuthoringMigration.FaceName)).ToArray()) - 1;
        if (mode == Mode.Apagar && scope != VillageEditScope.Shared)
            revealShared = EditorGUILayout.Toggle("Revelar via compartilhada", revealShared);
        if (mode is Mode.Pintar or Mode.Apagar)
        {
            EditorGUILayout.HelpBox("Arraste na Scene View com o botão esquerdo. Esc libera as ferramentas nativas.",
                MessageType.None);
            var target = layout.FindLayer(scope, rural);
            EditorGUILayout.ObjectField("Alvo ativo", target.Map, typeof(Tilemap), true);
        }

        var ground = layout.Scenery.GetComponentsInChildren<Tilemap>()
            .Where(map => !map.GetComponent<VillageRoadLayer>() &&
                (scope == VillageEditScope.Shared ? !map.transform.IsChildOf(layout.Initial.transform) &&
                    !map.transform.IsChildOf(layout.Completed.transform) && !map.GetComponentInParent<VillagePlacement>() :
                    map.transform.IsChildOf(scope == VillageEditScope.Initial ? layout.Initial.transform : layout.Completed.transform) ||
                    scope == VillageEditScope.Initial && map.GetComponentInParent<VillagePlacement>() != null)).ToArray();
        int selected = EditorGUILayout.Popup("Tile Palette", 0,
            new[] { "Selecionar Tilemap de terreno…" }.Concat(ground.Select(map => map.transform.parent.parent.name + " / " + map.name)).ToArray());
        if (selected > 0)
        {
            SetMode(Mode.Unity);
            var target = ground[selected - 1];
            Selection.activeGameObject = target.gameObject;
            GridPaintingState.scenePaintTarget = target.gameObject;
            EditorApplication.ExecuteMenuItem("Window/2D/Tile Palette");
        }

        showObjects = EditorGUILayout.Foldout(showObjects || mode == Mode.Posicionar, "Objetos e lotes", true);
        if (showObjects) DrawObjects(layout);

        showFauna = EditorGUILayout.Foldout(showFauna, "Fauna orgânica e moradores", true);
        if (showFauna) DrawFaunaControls(layout);

        EditorGUILayout.Space();
        if (GUILayout.Button("Validar layout e patrulhas")) VillageAuthoringValidation.Validate(layout, true);
        if (GUILayout.Button("Inspecionar oclusão da fase")) VillageAuthoringValidation.CheckOcclusion(layout);
        if (GUILayout.Button("Salvar cena")) EditorSceneManager.SaveScene(layout.gameObject.scene);
        if (GUILayout.Button("Ajustes de apresentação no Inspector")) Selection.activeGameObject = layout.gameObject;
        if (GUI.changed) SceneView.RepaintAll();
    }

    private void DrawObjects(VillageAuthoringLayout layout)
    {
        if (mode == Mode.Posicionar && moveWarning != null)
            EditorGUILayout.HelpBox(moveWarning, MessageType.Warning);
        if (catalog == null)
            catalog = AssetDatabase.LoadAssetAtPath<VillageAssetCatalog>(VillageAuthoringMigration.AssetFolder + "/Catalogo.asset");
        if (catalog != null)
        {
            objectCategory = (VillagePlacement.Category)EditorGUILayout.EnumPopup("Categoria", objectCategory);
            var entries = catalog.Entries.Where(item => item.category == objectCategory && item.prefab != null).ToArray();
            if (entries.Length > 0)
            {
                catalogIndex = EditorGUILayout.Popup("Prefab", Mathf.Clamp(catalogIndex, 0, entries.Length - 1),
                    entries.Select(item => item.prefab.name).ToArray());
                if (selectedAsset != entries[catalogIndex])
                {
                    selectedAsset = entries[catalogIndex];
                    placementSprites = PreviewSprites(selectedAsset.prefab.transform);
                }
                var preview = AssetPreview.GetAssetPreview(selectedAsset.prefab) ??
                    AssetPreview.GetMiniThumbnail(selectedAsset.prefab);
                GUILayout.Label(preview, GUILayout.Width(95), GUILayout.Height(70));
                if (selectedAsset.supportsLot && scope == VillageEditScope.Shared)
                {
                    mandatory = EditorGUILayout.Toggle("Criar lote obrigatório", mandatory);
                    if (mandatory)
                        lotName = EditorGUILayout.TextField("Nome do lote", lotName);
                }
                if (GUILayout.Button("Posicionar na Scene View")) SetMode(Mode.Posicionar);
            }
            else
            {
                selectedAsset = null;
                placementSprites = null;
                if (objectCategory == VillagePlacement.Category.Spawn)
                {
                    if (GUILayout.Button("Posicionar morador")) { spawnAnimal = false; SetMode(Mode.Posicionar); }
                    if (GUILayout.Button("Posicionar animal")) { spawnAnimal = true; SetMode(Mode.Posicionar); }
                }
            }
        }

        var selected = Selection.activeGameObject != null ?
            Selection.activeGameObject.GetComponentInParent<VillagePlacement>() : null;
        using (new EditorGUI.DisabledScope(selected == null || !selected.InStage(layout.PreviewCompleted) ||
            VillageStructureMovement.ScopeOf(layout, selected.transform) != scope))
        {
            if (GUILayout.Button("Encaixar seleção e atualizar ordenação"))
                VillageAuthoringObjects.Snap(layout, selected);
            if (GUILayout.Button("Espelhar decoração selecionada") &&
                selected.Kind is VillagePlacement.Category.Decor or VillagePlacement.Category.Infrastructure)
                VillageAuthoringObjects.Mirror(layout, selected);
        }
    }

    private void DrawFaunaControls(VillageAuthoringLayout layout)
    {
        var proto = layout.GetComponent<VillagePrototype>();
        if (proto != null)
        {
            EditorGUI.BeginChangeCheck();
            float mult = EditorGUILayout.Slider("Escala dos moradores", proto.VillagerScaleMultiplier, 0.8f, 2.0f);
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(proto, "Ajustar escala dos moradores");
                proto.SetVillagerScaleMultiplier(mult);
                EditorUtility.SetDirty(proto);
                EditorSceneManager.MarkSceneDirty(layout.gameObject.scene);
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                foreach (float preset in new[] { 1.0f, 1.25f, 1.5f, 1.75f })
                {
                    if (GUILayout.Button($"{preset:0.##}x"))
                    {
                        Undo.RecordObject(proto, "Predefinição escala dos moradores");
                        proto.SetVillagerScaleMultiplier(preset);
                        EditorUtility.SetDirty(proto);
                        EditorSceneManager.MarkSceneDirty(layout.gameObject.scene);
                    }
                }
            }
        }

        var eco = layout.GetComponent<VillageAnimalEcosystem>();
        if (eco == null)
        {
            EditorGUILayout.HelpBox("Nenhum VillageAnimalEcosystem anexado à raiz da vila.", MessageType.Info);
            return;
        }

        EditorGUI.BeginChangeCheck();
        int cap = EditorGUILayout.IntSlider("Limite total de animais", eco.MaxTotalAnimals, 0, 48);
        if (EditorGUI.EndChangeCheck())
        {
            Undo.RecordObject(eco, "Ajustar limite populacional de animais");
            eco.MaxTotalAnimals = cap;
            EditorUtility.SetDirty(eco);
            EditorSceneManager.MarkSceneDirty(layout.gameObject.scene);
        }

        if (eco.HabitatZones != null)
        {
            EditorGUILayout.LabelField($"Zonas configuradas: {eco.HabitatZones.Length}", EditorStyles.miniBoldLabel);
            foreach (var z in eco.HabitatZones)
            {
                if (z == null) continue;
                string sp = z.species != null ? z.species.displayName : "Sem espécie";
                string perm = z.species != null && z.species.CanInhabitVillageInterior ? "Interno/Externo" : "Somente exterior";
                EditorGUILayout.LabelField($"• {z.zoneName} ({sp}) — [{z.anchorCell.x},{z.anchorCell.y}] r={z.radiusCells} ({z.initialCount}/{z.completedCount}) · {perm}", EditorStyles.miniLabel);
            }
        }

        if (GUILayout.Button("Editar zonas e perfis no Inspector"))
            Selection.activeGameObject = eco.gameObject;
    }

    private void SetMode(Mode next)
    {
        if (next == mode) return;
        EndStroke();
        CancelMove();
        mode = next;
        if (mode == Mode.Unity) RestoreNativeTools();
        Refresh();
    }

    private void CaptureNativeTools()
    {
        if (!nativeToolsCaptured)
        {
            previousTool = Tools.current;
            previousToolsHidden = Tools.hidden;
            nativeToolsCaptured = true;
        }
        Tools.hidden = true;
        if (Tools.current != Tool.None) Tools.current = Tool.None;
    }

    private void RestoreNativeTools()
    {
        if (!nativeToolsCaptured) return;
        nativeToolsCaptured = false;
        Tools.hidden = previousToolsHidden;
        Tools.current = previousTool;
    }

    private void OnSceneGUI(SceneView view)
    {
        var layout = FindFirstObjectByType<VillageAuthoringLayout>();
        if (EditorApplication.isPlayingOrWillChangePlaymode || layout == null || mode == Mode.Unity)
        {
            RestoreNativeTools();
            return;
        }

        CaptureNativeTools();
        var input = Event.current;
        int id = GUIUtility.GetControlID(SceneControlHint, FocusType.Passive);
        if (input.type == EventType.KeyDown && input.keyCode == KeyCode.Escape)
        {
            if (moving != null) CancelMove();
            else SetMode(Mode.Unity);
            input.Use();
            Refresh();
            return;
        }

        if (gridGuide && input.type == EventType.Repaint)
            using (new Handles.DrawingScope(Color.white)) DrawGuide(layout);

        if (input.type == EventType.Ignore)
        {
            if (moveView == view) CancelMove();
            if (strokeView == view) EndStroke();
            return;
        }

        if (!VillageAuthoringLayout.InStage(scope, layout.PreviewCompleted)) return;
        bool captured = moveView == view || strokeView == view;
        if (!captured && (input.alt || input.button > 0 || Tools.viewToolActive)) return;
        if (input.type == EventType.Layout) HandleUtility.AddDefaultControl(id);
        if (captured && input.type == EventType.MouseUp && input.button != 0) return;

        var ray = HandleUtility.GUIPointToWorldRay(input.mousePosition);
        var plane = new Plane(layout.Grid.transform.forward, layout.Grid.transform.position);
        if (!plane.Raycast(ray, out float distance))
        {
            if (captured && input.type == EventType.MouseUp)
            {
                CancelMove();
                EndStroke();
                input.Use();
            }
            return;
        }

        var point = ray.GetPoint(distance);
        if (mode is Mode.Seleção or Mode.Mover)
            MovementSceneGUI(view, layout, id, point);
        else if (mode == Mode.Posicionar)
            PlacementSceneGUI(layout, layout.CellAt(point));
        else
            RoadSceneGUI(view, layout, id, point);

        if (input.type is EventType.MouseMove or EventType.Used) view.Repaint();
    }

    private void PlacementSceneGUI(VillageAuthoringLayout layout, Vector2Int cell)
    {
        var input = Event.current;
        bool spawn = objectCategory == VillagePlacement.Category.Spawn;
        var entry = spawn ? null : selectedAsset;
        if (!spawn && entry == null)
        {
            if (input.type == EventType.MouseDown) input.Use();
            return;
        }

        if (input.type is not (EventType.Repaint or EventType.MouseDown)) return;
        bool lot = scope == VillageEditScope.Shared && entry != null && entry.supportsLot && mandatory;
        var area = new RectInt(cell, entry?.footprint ?? Vector2Int.one);
        var door = entry != null && entry.hasEntrance ? (Vector2Int?)(cell + entry.entrance) : null;
        var result = VillageAuthoringObjects.CheckPlacement(layout, scope, area, door, entry?.category);
        if (input.type == EventType.Repaint)
        {
            if (entry != null && placementSprites != null)
                DrawSprites(placementSprites, VillageAuthoringObjects.ModelPoint(layout, cell, entry) -
                    entry.prefab.transform.position);
            using var drawing = new Handles.DrawingScope(PreviewColor(result.blocked, result.message));
            DrawFootprint(layout, area, door);
            Handles.Label(layout.Point(cell) + Vector3.up * .35f,
                result.message ?? (spawn ? "Patrulha" : entry.prefab.name));
        }
        else
        {
            input.Use();
            moveWarning = result.message;
            if (!result.blocked)
            {
                if (spawn) VillageAuthoringObjects.Spawn(layout, scope, cell, spawnAnimal);
                else VillageAuthoringObjects.Place(layout, scope, cell, entry, lot, lotName);
            }
            Refresh();
        }
    }

    private void RoadSceneGUI(SceneView view, VillageAuthoringLayout layout, int id, Vector3 point)
    {
        var input = Event.current;
        var target = layout.FindLayer(scope, rural);
        var current = layout.RoadCellAt(point, rural);
        if (input.type == EventType.Repaint)
        {
            using var drawing = new Handles.DrawingScope(mode == Mode.Apagar ?
                new Color(1f, .4f, .27f) : new Color(.43f, 1f, .8f));
            if (strokeView == view && shape != RoadShape.Pincel)
                foreach (var cell in StrokeCells(current).Take(4096)) Outline(target.Point(cell), 1, 1);
            else
                Outline(target.Point(current), 1, 1);
        }

        if (input.type == EventType.MouseDown && activeControl == 0)
        {
            first = last = current;
            strokeView = view;
            activeControl = GUIUtility.hotControl = id;
            Undo.IncrementCurrentGroup();
            undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName(mode == Mode.Pintar ? "Pintar vias da vila" : "Apagar vias da vila");
            Undo.RegisterCompleteObjectUndo(target.Map, Undo.GetCurrentGroupName());
            if (mode == Mode.Apagar && scope != VillageEditScope.Shared)
                Undo.RegisterCompleteObjectUndo(layout, Undo.GetCurrentGroupName());
            if (shape == RoadShape.Pincel) Paint(target, new[] { current });
            input.Use();
        }
        else if (strokeView == view && input.type is EventType.MouseDrag or EventType.MouseUp)
        {
            if (shape == RoadShape.Pincel)
                Paint(target, VillageRoadStroke.Line(last, current).Take(4096));
            else if (input.type == EventType.MouseUp)
                Paint(target, StrokeCells(current).Take(4096));
            last = current;
            if (input.type == EventType.MouseUp) EndStroke();
            input.Use();
        }
    }

    private IEnumerable<Vector2Int> StrokeCells(Vector2Int current) =>
        shape == RoadShape.Linha ? VillageRoadStroke.Line(first, VillageRoadStroke.Aligned(first, current)) :
            VillageRoadStroke.Box(first, current);

    private void Paint(VillageRoadLayer target, IEnumerable<Vector2Int> cells)
    {
        var palette = target.Layout.RoadPalette;
        VillageRoadTile tile = null;
        if (mode == Mode.Pintar)
            tile = face < 0 ? palette.Automatic(dirt) : VillageAuthoringObjects.Manual(palette, dirt, face);
        VillageRoadStroke.Apply(target, cells, tile, scope != VillageEditScope.Shared && revealShared);
        EditorSceneManager.MarkSceneDirty(target.gameObject.scene);
    }

    private void EndStroke()
    {
        if (activeControl == 0) return;
        if (GUIUtility.hotControl == activeControl) GUIUtility.hotControl = 0;
        Undo.CollapseUndoOperations(undoGroup);
        activeControl = 0;
        strokeView = null;
    }

    private void Refresh()
    {
        Repaint();
        SceneView.RepaintAll();
    }

    private static void DrawGuide(VillageAuthoringLayout layout)
    {
        var bounds = layout.Town;
        Handles.color = new Color(.7f, .85f, .8f, .45f);
        Outline(layout.Point(bounds.position), bounds.width, bounds.height);
        Handles.color = new Color(.72f, .88f, .82f, .24f);
        var u = layout.Point(Vector2Int.right) - layout.Point(Vector2Int.zero);
        var v = layout.Point(Vector2Int.up) - layout.Point(Vector2Int.zero);
        var corner = layout.Point(bounds.position) - (u + v) * .5f;
        for (int x = 1; x < bounds.width; x++)
            Handles.DrawLine(corner + u * x, corner + u * x + v * bounds.height);
        for (int y = 1; y < bounds.height; y++)
            Handles.DrawLine(corner + v * y, corner + v * y + u * bounds.width);
        foreach (var item in layout.Placements())
        {
            if (!item.InStage(layout.PreviewCompleted)) continue;
            if (item.Solid)
            {
                var footprint = item.Footprint(layout);
                Handles.color = item.Kind == VillagePlacement.Category.MandatoryLot && !layout.PreviewCompleted ?
                    new Color(1f, .7f, .3f) : new Color(.95f, .84f, .4f);
                Outline(layout.Point(footprint.position), footprint.width, footprint.height);
            }
            if (item.HasEntrance && VillagePlacementRules.Entrance(item.Footprint(layout), item.Entrance(layout), out var approach))
            {
                Handles.color = Color.cyan;
                var from = layout.Point(item.Entrance(layout));
                var to = layout.Point(approach);
                Outline(from, 1, 1);
                Handles.DrawLine(from, to, 2);
            }
            var selected = Selection.activeTransform;
            if (selected != null && (selected == item.transform || selected.IsChildOf(item.transform)))
            {
                var visuals = item.GetComponentsInChildren<SpriteRenderer>();
                if (visuals.Length == 0) continue;
                var visual = visuals[0].bounds;
                foreach (var sprite in visuals) visual.Encapsulate(sprite.bounds);
                Handles.color = new Color(.96f, .45f, .82f);
                Handles.DrawWireCube(visual.center, visual.size);
                var motion = layout.Scenery.GetComponentInChildren<GalleryMotion>(true);
                if (motion != null && motion.TryGetWheelBounds(item.transform, out var swept))
                {
                    Handles.color = new Color(1f, .6f, .25f);
                    Handles.DrawWireDisc(swept.center, Vector3.forward, swept.extents.x);
                }
            }
        }
        var eco = layout.GetComponent<VillageAnimalEcosystem>();
        if (eco != null && eco.HabitatZones != null)
        {
            foreach (var zone in eco.HabitatZones)
            {
                if (zone == null || !zone.enabled || zone.species == null) continue;
                Handles.color = zone.species.preferWater
                    ? new Color(0.32f, 0.78f, 1f, 0.55f)
                    : (zone.species.CanInhabitVillageInterior ? new Color(1f, 0.88f, 0.35f, 0.55f) : new Color(0.52f, 0.94f, 0.56f, 0.50f));
                Vector3 center = layout.Point(zone.anchorCell);
                Handles.DrawWireDisc(center, Vector3.forward, zone.radiusCells * 0.45f);
                Handles.Label(center + Vector3.up * 0.25f, $"{zone.zoneName} ({zone.species.displayName})");
            }
        }
    }

    private static void Outline(Vector3 center, int width, int height)
    {
        var u = new Vector3(.5f, -.25f, 0);
        var v = new Vector3(.5f, .25f, 0);
        var corner = center - (u + v) * .5f;
        Handles.DrawPolyLine(corner, corner + u * width, corner + u * width + v * height,
            corner + v * height, corner);
    }
}
