using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using MeuPequenoReino.Gallery;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

internal static class VillageAuthoringChecks
{
    private const string PlayActive = "VillageAuthoring.Checks.Play";
    private const string PlayHash = "VillageAuthoring.Checks.Hash";
    private const string PlayResult = "VillageAuthoring.Checks.Result";
    private static Keyboard keyboard;
    private static int step;
    private static double deadline;
    private static Vector3 startPoint;
    private static float startSize;
    private static InputSettings.UpdateMode previousUpdate;
    private static InputSettings.BackgroundBehavior previousBackground;
    private static InputSettings.EditorInputBehaviorInPlayMode previousEditorInput;
    private static bool previousRunInBackground;
    private static double presentationStarted;

    [MenuItem("Meu Pequeno Reino/Editor da Vila/Executar verificações de autoria")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Saia do Play Mode.");
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        string legacyPath = VillagePrototypeBuilder.ScenePath;
        string scenePath = VillageAuthoringMigration.ScenePath;
        string legacyHash = Hash(legacyPath);
        string authoringHash = Hash(scenePath);
        Require(legacyPath != scenePath, "A saída do gerador G4 deve ser exclusiva da cena legada.");

        var legacy = EditorSceneManager.OpenScene(legacyPath);
        var before = legacy.GetRootGameObjects().Single(go => go.GetComponent<VillagePrototype>() != null);
        var first = before.transform.Find("Terreno e cenário compartilhado/Vila inicial");
        var last = before.transform.Find("Terreno e cenário compartilhado/Vila concluída");
        var originalInitial = ReadLegacy(first);
        var originalComplete = ReadLegacy(last);
        var originalPatrolCount = before.GetComponent<VillagePrototype>().Patrols.Count;

        var temporary = $"Assets/__VillageAuthoringCheck_{Guid.NewGuid():N}.unity";
        try
        {
            Require(AssetDatabase.CopyAsset(scenePath, temporary), "Não foi possível abrir a cópia de teste.");
            var scene = EditorSceneManager.OpenScene(temporary);
            var layout = Object.FindFirstObjectByType<VillageAuthoringLayout>();
            Require(layout != null && layout.Town.size == new Vector2Int(28, 28), "Grade 28 × 28.");
            Require(layout.GetComponent<VillagePrototype>().Patrols.Count == originalPatrolCount, "A população do G4 foi transportada.");
            CompareRoads(layout, originalInitial, false);
            CompareRoads(layout, originalComplete, true);
            layout.ShowStage(false);
            Require(VillageAuthoringValidation.Validate(layout, true) == 0, "O ponto de partida tem erro espacial.");
            VerifyReferences(layout);
            VerifyMovement(layout);

            var shared = layout.FindLayer(VillageEditScope.Shared, false);
            var ending = layout.FindLayer(VillageEditScope.Completed, false);
            var palette = layout.RoadPalette;
            var stone = palette.Automatic(false);
            var dirt = palette.Automatic(true);
            var target = OpenPatch(layout);
            var e = Vector2Int.right;
            var n = Vector2Int.up;
            VillageRoadStroke.Apply(shared, VillageRoadStroke.Line(target - e, target + e), stone);
            Face(shared, target, 5);
            Face(shared, target - e, 1);
            VillageRoadStroke.Apply(shared, new[] { target + e + n }, stone);
            Face(shared, target + e, 6);
            VillageRoadStroke.Apply(shared, new[] { target + n }, stone);
            Face(shared, target, 7);
            VillageRoadStroke.Apply(shared, new[] { target - n }, stone);
            Face(shared, target, 15);
            int erasedGroup = Undo.GetCurrentGroup();
            Undo.RegisterCompleteObjectUndo(shared.Map, "Teste de apagar via");
            VillageRoadStroke.Apply(shared, new[] { target - n }, null);
            Face(shared, target, 7);
            Undo.CollapseUndoOperations(erasedGroup);
            Undo.PerformUndo();
            layout.RefreshRoads();
            Face(shared, target, 15);
            Undo.PerformRedo();
            layout.RefreshRoads();
            Face(shared, target, 7);

            var wide = target + new Vector2Int(2, 2);
            VillageRoadStroke.Apply(shared, VillageRoadStroke.Box(wide, wide + new Vector2Int(2, 1)), dirt);
            for (int i = 0; i < 2; i++)
                Require(shared.Map.GetSprite(VillageAuthoringLayout.TileCell(wide + e * i))?.name.StartsWith("Terra ·") == true,
                    "O retângulo deve preencher o interior da via larga.");
            if (EvidenceFolder() != null)
            {
                var scenery = layout.Scenery.GetComponentsInChildren<SpriteRenderer>()
                    .Where(sprite => !sprite.forceRenderingOff).ToArray();
                try
                {
                    foreach (var sprite in scenery) sprite.forceRenderingOff = true;
                    VillageRoadStroke.Apply(shared, new[] { target - n }, stone);
                    Capture(layout.GetComponent<VillagePrototype>().ViewCamera, "pintura-vias.png",
                        shared.Point(target + new Vector2Int(2, 1)), 1.5f);
                    VillageRoadStroke.Apply(shared, new[] { target - n }, null);
                }
                finally
                {
                    foreach (var sprite in scenery) sprite.forceRenderingOff = false;
                }
            }
            VillageRoadStroke.Apply(shared, new[] { wide + n + e }, null);
            Require(shared.Map.GetSprite(VillageAuthoringLayout.TileCell(wide)) == palette.Variants(true)[3].sprite,
                "Apagar a diagonal remove a junção larga imediatamente.");

            var branchPoint = target - n;
            layout.ShowStage(true);
            VillageRoadStroke.Apply(ending, new[] { branchPoint }, dirt);
            Face(shared, target, 15);
            layout.ShowStage(false);
            Face(shared, target, 7);
            Require(!layout.Navigation(false).ContainsKey(branchPoint) && layout.Navigation(true).ContainsKey(branchPoint),
                "Isolamento da navegação por fase.");
            VillageRoadStroke.Apply(ending, new[] { branchPoint - n }, dirt);
            Require(!ending.Map.HasTile(VillageAuthoringLayout.TileCell(branchPoint - n)), "Edição de Tilemap fora da fase foi bloqueada.");

            var lot = layout.Placements().First(item => item.Kind == VillagePlacement.Category.MandatoryLot);
            Vector3 start = lot.transform.position;
            var offset = layout.Point(e) - layout.Point(Vector2Int.zero);
            var construction = lot.CompletedArt.transform.GetChild(0);
            Vector3 oldBuilding = construction.position;
            lot.transform.position += offset;
            Require((construction.position - oldBuilding - offset).sqrMagnitude < .000001f,
                "O mesmo ponto de ancoragem movimenta a construção.");
            lot.transform.position = start;

            var assetCatalog = AssetDatabase.LoadAssetAtPath<VillageAssetCatalog>(
                VillageAuthoringMigration.AssetFolder + "/Catalogo.asset");
            Require(assetCatalog != null, "Catálogo ausente.");
            var house = assetCatalog.Entries.First(item => item.prefab.name == "House");
            var fountain = assetCatalog.Entries.First(item => item.prefab.name == "FonteOctogonal");
            var tree = assetCatalog.Entries.First(item => item.prefab.name == "Betula");
            layout.ShowStage(true);
            var added = VillageAuthoringObjects.Place(layout, VillageEditScope.Completed, target, house, false, "");
            VillageAuthoringObjects.Place(layout, VillageEditScope.Completed, target + n, fountain, false, "");
            VillageAuthoringObjects.Place(layout, VillageEditScope.Completed, target + e, tree, false, "");
            Require(added.gameObject.activeInHierarchy && added.HasEntrance &&
                !layout.Occupied(false).Contains(target) && layout.Occupied(true).Contains(target),
                "Casa concluída isolada com ocupação e entrada.");
            VillageAuthoringObjects.Place(layout, VillageEditScope.Completed, target, house, false, "");
            Require(VillageAuthoringValidation.Validate(layout, false) > 0, "A sobreposição deve ser detectada.");
            VillageStructureMovement.Apply(layout, new[] { added.transform }, e);
            Require(added.Footprint(layout).position == target + e, "Mover preserva o encaixe da ocupação.");

            var terrainCell = VillageAuthoringLayout.TileCell(target - e - n);
            var grass = VillageAuthoringMigration.Ground("GramaTrevo");
            layout.Terrain.SetTile(terrainCell, grass);
            layout.ShowStage(false);
            Require(layout.Terrain.GetTile(terrainCell) == grass && !added.gameObject.activeInHierarchy,
                "O terreno compartilhado permanece na outra fase.");
            EditorSceneManager.MarkSceneDirty(scene);
            Require(EditorSceneManager.SaveScene(scene), "Falha ao salvar o ensaio de persistência.");
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            EditorSceneManager.OpenScene(temporary);
            layout = Object.FindFirstObjectByType<VillageAuthoringLayout>();
            Require(layout != null && layout.Terrain.GetTile(terrainCell) == grass &&
                layout.RoadOwner(target, false) != null && layout.RoadOwner(branchPoint, true)?.Scope == VillageEditScope.Completed,
                "A pintura e as extensões de fase persistem ao reabrir.");
            Require(layout.Placements().Any(item => item.Scope == VillageEditScope.Completed &&
                item.Footprint(layout).position == target + e), "A casa movida deve persistir.");
        }
        finally
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            if (File.Exists(temporary)) AssetDatabase.DeleteAsset(temporary);
            EditorSceneManager.OpenScene(scenePath);
        }
        Require(Hash(scenePath) == authoringHash && Hash(legacyPath) == legacyHash, "O teste não pode alterar cenas de origem.");
        Debug.Log("Village Editor: verificações de autoria aprovadas (migração, máscaras, largura, Undo/Redo, lotes, fases, persistência).");
    }

    [MenuItem("Meu Pequeno Reino/Editor da Vila/Testar edição por fase")]
    public static void RunEditingRegression()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var source = VillageAuthoringMigration.ScenePath;
        var before = Hash(source);
        var temporary = $"Assets/__VillageEditingCheck_{Guid.NewGuid():N}.unity";
        try
        {
            Require(AssetDatabase.CopyAsset(source, temporary), "Não foi possível copiar a cena autoral.");
            var scene = EditorSceneManager.OpenScene(temporary);
            var layout = Object.FindFirstObjectByType<VillageAuthoringLayout>();
            layout.ShowStage(false);
            var house = layout.Placements().Single(item => item.StableId == "g4-House");
            house.SeparatePositions();
            var origin = house.PositionInStage(false);
            var delta = Vector2Int.right;
            var worldDelta = VillageStructureMovement.Offset(layout, delta);

            for (int i = 0; i < 20; i++)
            {
                VillageStructureMovement.Apply(layout, new[] { house.transform }, delta);
                Require(house.PositionInStage(false) == origin + worldDelta && house.PositionInStage(true) == origin,
                    $"A posição da casa na outra fase mudou na operação {i + 1}.");
                Undo.PerformUndo();
                Require(house.PositionInStage(false) == origin, "Undo deve restaurar posição por fase.");
            }
            Undo.PerformRedo();
            Require(house.PositionInStage(false) == origin + worldDelta, "Redo deve restaurar posição por fase.");
            layout.ShowStage(true);
            VillageStructureMovement.Apply(layout, new[] { house.transform }, Vector2Int.up);
            var finished = house.transform.position;

            var shared = layout.FindLayer(VillageEditScope.Shared, false);
            var initial = layout.FindLayer(VillageEditScope.Initial, false);
            var ending = layout.FindLayer(VillageEditScope.Completed, false);
            var inherited = OpenPatch(layout);
            VillageRoadStroke.Apply(shared, new[] { inherited }, layout.RoadPalette.Automatic(false));
            Require(layout.RoadOwner(inherited, false) == shared && layout.RoadOwner(inherited, true) == shared,
                "A via de teste deve ser compartilhada pelas duas fases.");
            var restored = OpenPatch(layout);
            Undo.IncrementCurrentGroup();
            Undo.RegisterCompleteObjectUndo(layout, "Teste de remoção herdada");
            VillageRoadStroke.Apply(ending, new[] { inherited }, null);
            Require(layout.RoadOwner(inherited, true) == null && layout.RoadOwner(inherited, false) == shared,
                "A borracha de fase deve esconder a via compartilhada apenas na fase escolhida.");
            Undo.PerformUndo();
            Require(layout.RoadOwner(inherited, true) == shared, "Undo da supressão de via.");
            Undo.PerformRedo();
            Require(layout.RoadOwner(inherited, true) == null, "Redo da supressão de via.");

            var automatic = layout.RoadPalette.Automatic(false);
            VillageRoadStroke.Apply(shared, new[] { restored }, automatic);
            VillageRoadStroke.Apply(ending, new[] { restored }, layout.RoadPalette.Automatic(true));
            Require(layout.RoadOwner(restored, true) == ending, "Via de fase deve substituir a compartilhada.");
            VillageRoadStroke.Apply(ending, new[] { restored }, null, revealShared: true);
            Require(layout.RoadOwner(restored, true) == shared, "A ferramenta deve revelar a via compartilhada.");
            VillageRoadStroke.Apply(shared, new[] { restored }, null);
            Require(layout.RoadOwner(restored, false) == null && layout.RoadOwner(restored, true) == null,
                "A borracha compartilhada deve remover a via comum.");
            layout.ShowStage(false);
            VillageRoadStroke.Apply(initial, new[] { restored }, automatic);
            Require(layout.RoadOwner(restored, false) == initial, "Faltou a via temporária da fase inicial.");
            VillageRoadStroke.Apply(initial, new[] { restored }, null);
            Require(layout.RoadOwner(restored, false) == null, "A borracha deve remover uma via exclusiva.");
            VillageRoadStroke.Apply(shared, new[] { restored }, automatic);
            VillageRoadStroke.Apply(initial, new[] { restored }, layout.RoadPalette.Automatic(true));
            VillageRoadStroke.Apply(initial, new[] { restored }, null);
            Require(layout.RoadOwner(restored, false) == null && layout.RoadOwner(restored, true) == shared,
                "Apagar a sobreposição também deve esconder a via compartilhada naquela fase.");

            EditorSceneManager.MarkSceneDirty(scene);
            Require(EditorSceneManager.SaveScene(scene), "A cópia de teste precisa ser salva.");
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            EditorSceneManager.OpenScene(temporary);
            layout = Object.FindFirstObjectByType<VillageAuthoringLayout>();
            house = layout.Placements().Single(item => item.StableId == "g4-House");
            Require(house.IndependentPositions && house.PositionInStage(true) == finished &&
                house.PositionInStage(false) == origin + worldDelta, "Posições independentes persistem ao reabrir.");
            Require(layout.RoadOwner(inherited, true) == null && layout.RoadOwner(restored, false) == null,
                "As supressões persistem ao reabrir.");
        }
        finally
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            if (File.Exists(temporary)) AssetDatabase.DeleteAsset(temporary);
            EditorSceneManager.OpenScene(source);
        }
        Require(Hash(source) == before, "O teste alterou a cena autoral.");
        Debug.Log("Editor da Vila: 20 translações com Undo, posições por fase, vias herdadas e exclusivas, Redo e reabertura aprovados.");
    }

    private static void VerifyMovement(VillageAuthoringLayout layout)
    {
        var castle = layout.Placements().Single(item => item.StableId == "g4-CastleLandmark");
        var castleRoot = castle.transform;
        var sprite = castle.GetComponentInChildren<SpriteRenderer>();
        var group = castle.GetComponentInChildren<UnityEngine.Rendering.SortingGroup>();
        Require(VillageStructureMovement.Root(layout, sprite.transform) == castleRoot, "A seleção visual deve resolver a raiz do castelo.");
        var start = castleRoot.position;
        var startOrder = group.sortingOrder;
        var step = new Vector2Int(3, -2);
        var offset = VillageStructureMovement.Offset(layout, step);
        VillageStructureMovement.Apply(layout, new[] { castleRoot }, step);
        Require(castleRoot.position == start + offset &&
            group.sortingOrder == startOrder + VillagePrototype.GroundOrder(start.y + offset.y) -
                VillagePrototype.GroundOrder(start.y), "Mover o castelo atualiza a posição e a ordenação.");
        Undo.PerformUndo();
        Require(castleRoot.position == start && group.sortingOrder == startOrder, "Undo individual.");
        Undo.PerformRedo();
        Require(castleRoot.position == start + offset, "Redo individual.");
        Undo.PerformUndo();

        var lot = layout.Placements().First(item => item.Kind == VillagePlacement.Category.MandatoryLot);
        var a = lot.InitialArt.transform.position;
        var b = lot.CompletedArt.transform.position;
        VillageStructureMovement.Apply(layout, new[] { lot.transform }, step);
        Require(lot.InitialArt.transform.position == a + offset && lot.CompletedArt.transform.position == b + offset,
            "Mover o lote deve levar a reserva e a construção.");
        Undo.PerformUndo();

        var fences = layout.Initial.GetComponentsInChildren<UnityEngine.Rendering.SortingGroup>()
            .Where(item => item.name.StartsWith("Módulo", StringComparison.Ordinal)).Take(2)
            .Select(item => item.transform).ToArray();
        Require(fences.Length == 2 && fences.All(item => VillageStructureMovement.Root(layout,
            item.GetComponentInChildren<SpriteRenderer>().transform) == item), "Raízes dos módulos legados de cerca.");
        var original = fences.Select(item => item.position).ToArray();
        VillageStructureMovement.Apply(layout, fences, step);
        Require(fences.Select(item => item.position).SequenceEqual(original.Select(point => point + offset)),
            "O grupo usa a mesma translação para todos os pivôs.");
        Undo.PerformUndo();
        Require(fences.Select(item => item.position).SequenceEqual(original), "Undo do grupo em um passo.");
        Undo.PerformRedo();
        Require(fences.Select(item => item.position).SequenceEqual(original.Select(point => point + offset)), "Redo do grupo.");
        Undo.PerformUndo();

        var decor = layout.Scenery.GetComponentsInChildren<UnityEngine.Rendering.SortingGroup>()
            .First(item => item.name == "Fonte da praça do Castelo").transform;
        Require(VillageStructureMovement.Root(layout, decor.GetComponentInChildren<SpriteRenderer>().transform) == decor,
            "A fonte deve resolver para a raiz do prefab.");
        foreach (var direction in VillageAuthoringLayout.Steps)
        {
            var position = decor.position;
            VillageStructureMovement.Apply(layout, new[] { decor }, direction);
            Require(decor.position == position + VillageStructureMovement.Offset(layout, direction), "Botão de uma célula.");
            Undo.PerformUndo();
        }
        var intoCastle = castle.Footprint(layout).position - layout.CellAt(decor.position);
        Require(VillageStructureMovement.Warning(layout, new[] { decor }, intoCastle) != null,
            "A prévia deve avisar sobre ocupação.");
        Require(castleRoot.position == start, "Consultar um destino não altera o layout.");
        Debug.Log("Village Editor: movimento do castelo, lote, cerca, decoração, quatro direções, avisos e Undo/Redo aprovados.");
    }

    private static Dictionary<(bool rural, Vector3Int cell), Sprite> ReadLegacy(Transform stage)
    {
        var tiles = new Dictionary<(bool, Vector3Int), Sprite>();
        foreach (var map in stage.GetComponentsInChildren<Tilemap>(true))
            if (map.name.StartsWith("Calçamento", StringComparison.Ordinal))
                foreach (var cell in map.cellBounds.allPositionsWithin)
                    if (map.GetTile(cell) is Tile original)
                        tiles.Add((map.name.EndsWith("rural", StringComparison.Ordinal), cell), original.sprite);
        return tiles;
    }

    private static void CompareRoads(VillageAuthoringLayout layout,
        Dictionary<(bool rural, Vector3Int cell), Sprite> original, bool complete)
    {
        layout.ShowStage(complete);
        int count = 0;
        foreach (var layer in layout.Roads.Where(layer => VillageAuthoringLayout.InStage(layer.Scope, complete)))
            foreach (var cell in layer.Map.cellBounds.allPositionsWithin)
            {
                if (!layer.Map.HasTile(cell)) continue;
                var sprite = layer.Map.GetSprite(cell);
                Require(original.TryGetValue((layer.Rural, cell), out var before) && sprite == before,
                    $"O piso G4 mudou em {cell}, fase concluída={complete}: {before?.name} → {sprite?.name}.");
                count++;
            }
        Require(count == original.Count, "A migração deve manter a contagem de células visíveis.");
        Debug.Log($"Village Editor: {count} faces G4 preservadas, concluída={complete}.");
    }

    private static void Face(VillageRoadLayer layer, Vector2Int cell, int mask)
    {
        var position = VillageAuthoringLayout.TileCell(cell);
        var tile = layer.Map.GetTile<VillageRoadTile>(position);
        Require(tile != null && layer.Layout.TryGetRoadFace(layer, position, tile, out int got) && got == mask,
            $"Máscara esperada em {cell}: {mask}.");
    }

    private static Vector2Int OpenPatch(VillageAuthoringLayout layout)
    {
        foreach (var start in layout.Town.allPositionsWithin)
        {
            var region = VillageRoadStroke.Box(start - new Vector2Int(2, 2), start + new Vector2Int(5, 4));
            if (region.All(cell => layout.IsGround(cell) && layout.RoadOwner(cell, true) == null) &&
                !layout.Occupied(true).Contains(start))
                return start;
        }
        foreach (var start in new RectInt(-55, -45, 80, 85).allPositionsWithin)
        {
            var region = VillageRoadStroke.Box(start - new Vector2Int(2, 2), start + new Vector2Int(5, 4));
            if (region.All(cell => layout.IsGround(cell) && layout.RoadOwner(cell, true) == null) &&
                !layout.Occupied(true).Contains(start))
                return start;
        }
        throw new InvalidOperationException("Nenhuma área temporária adequada.");
    }

    private static void VerifyReferences(VillageAuthoringLayout layout)
    {
        int components = 0;
        foreach (var item in layout.GetComponentsInChildren<Transform>(true))
        {
            Require(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(item.gameObject) == 0,
                "Componente sem script: " + item.name);
            foreach (var behavior in item.GetComponents<MonoBehaviour>())
            {
                components++;
                var fields = new SerializedObject(behavior).GetIterator();
                while (fields.Next(true))
                    if (fields.propertyType == SerializedPropertyType.ObjectReference)
                        Require(fields.objectReferenceValue != null || fields.objectReferenceInstanceIDValue == 0,
                            $"Referência quebrada: {item.name}.{fields.propertyPath}.");
            }
        }
        Debug.Log($"Village Editor: integridade serializada conferida em {components} componentes.");
    }

    public static void RunWithPalettes()
    {
        VillageAuthoringObjects.EnsureAssets();
        Run();
    }

    public static void RunPlay()
    {
        EditorSceneManager.OpenScene(VillageAuthoringMigration.ScenePath);
        SessionState.SetBool(PlayActive, true);
        SessionState.SetString(PlayHash, Hash(VillageAuthoringMigration.ScenePath));
        SessionState.SetInt(PlayResult, 1);
        EditorApplication.EnterPlaymode();
    }

    [InitializeOnLoadMethod]
    private static void InstallPlayCheck()
    {
        EditorApplication.playModeStateChanged += change =>
        {
            if (!SessionState.GetBool(PlayActive, false)) return;
            if (change == PlayModeStateChange.EnteredPlayMode)
            {
                step = 0;
                deadline = EditorApplication.timeSinceStartup + 45;
                previousUpdate = InputSystem.settings.updateMode;
                previousBackground = InputSystem.settings.backgroundBehavior;
                previousEditorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
                previousRunInBackground = Application.runInBackground;
                Application.runInBackground = true;
                InputSystem.settings.updateMode = InputSettings.UpdateMode.ProcessEventsManually;
                InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                InputSystem.settings.editorInputBehaviorInPlayMode =
                    InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                EditorApplication.update += CheckPlay;
            }
            if (change == PlayModeStateChange.EnteredEditMode)
            {
                SessionState.EraseBool(PlayActive);
                bool same = SessionState.GetString(PlayHash, "") == Hash(VillageAuthoringMigration.ScenePath);
                if (same) Debug.Log("Village Editor: hash da cena preservado após entrar e sair do Play Mode.");
                else Debug.LogError("A cena autoral mudou durante o Play Mode.");
                EditorApplication.Exit(same ? SessionState.GetInt(PlayResult, 1) : 1);
            }
        };
    }

    private static void CheckPlay()
    {
        try
        {
            if (EditorApplication.timeSinceStartup > deadline)
                throw new TimeoutException($"O comando de câmera não avançou na etapa {step}, frame {Time.frameCount}.");
            var layout = Object.FindFirstObjectByType<VillageAuthoringLayout>();
            var controls = layout != null ? layout.GetComponent<VillagePrototype>() : null;
            if (controls == null) return;
            var view = controls.ViewCamera;
            switch (step)
            {
                case 0:
                    Require(layout.Scenery.GetComponentInChildren<GalleryMotion>(true) != null &&
                        layout.GetComponent<GalleryLightingCycle>().isActiveAndEnabled,
                        "Prévia com os mecanismos e a iluminação G4.");
                    Require(controls.Patrols.Count(p => p.actor != null && p.actor.gameObject.activeInHierarchy) >= 8,
                        "Patrulhas em funcionamento no Play Mode.");
                    controls.ShowCompleted(false);
                    Require(layout.Initial.activeSelf && !layout.Completed.activeSelf, "Prévia inicial.");
                    keyboard = InputSystem.AddDevice<Keyboard>();
                    keyboard.MakeCurrent();
                    if (EvidenceFolder() != null) Capture(view, "vila-inicial.png");
                    SendKeys(Key.F2);
                    step++;
                    break;
                case 1:
                    if (!controls.Completed) return;
                    if (EvidenceFolder() != null) Capture(view, "vila-concluida.png");
                    SendKeys(Key.F3);
                    presentationStarted = EditorApplication.timeSinceStartup;
                    step++;
                    break;
                case 2:
                    if (controls.Overlay.enabled) return;
                    Require((Vector2)view.transform.position == layout.PresentationCenter &&
                        view.orthographicSize == layout.PresentationSize, "Enquadramento fixo de apresentação.");
                    if (EditorApplication.timeSinceStartup - presentationStarted < 1.1) return;
                    if (EvidenceFolder() != null) Capture(view, "apresentacao-fixa.png");
                    SendKeys(Key.F1);
                    step++;
                    break;
                case 3:
                    if (controls.Completed) return;
                    startPoint = view.transform.position;
                    startSize = view.orthographicSize;
                    SendKeys(Key.D, Key.Equals);
                    step++;
                    break;
                case 4:
                    if (view.transform.position == startPoint || Mathf.Abs(view.orthographicSize - startSize) < .001f) return;
                    Debug.Log("Village Editor: fases, apresentação, patrulhas, deslocamento e zoom em Play Mode aprovados.");
                    FinishPlay(0);
                    break;
            }
        }
        catch (Exception error)
        {
            Debug.LogException(error);
            FinishPlay(1);
        }
    }

    private static void FinishPlay(int result)
    {
        EditorApplication.update -= CheckPlay;
        if (keyboard != null) InputSystem.RemoveDevice(keyboard);
        InputSystem.settings.updateMode = previousUpdate;
        InputSystem.settings.backgroundBehavior = previousBackground;
        InputSystem.settings.editorInputBehaviorInPlayMode = previousEditorInput;
        Application.runInBackground = previousRunInBackground;
        SessionState.SetInt(PlayResult, result);
        EditorApplication.ExitPlaymode();
    }

    private static void SendKeys(params Key[] keys)
    {
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
        InputSystem.Update();
    }

    private static string EvidenceFolder()
    {
        var args = Environment.GetCommandLineArgs();
        int index = Array.IndexOf(args, "-villageEvidence");
        return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
    }

    private static void Capture(Camera camera, string filename, Vector3? center = null, float size = 0)
    {
        const int width = 1200, height = 800;
        var rendered = RenderTexture.GetTemporary(width, height, 24);
        var texture = new Texture2D(width, height, TextureFormat.RGB24, false);
        var previousTarget = camera.targetTexture;
        var previousTexture = RenderTexture.active;
        var previousPoint = camera.transform.position;
        float previousSize = camera.orthographicSize;
        try
        {
            if (center is { } point)
                camera.transform.position = new Vector3(point.x, point.y, previousPoint.z);
            if (size > 0) camera.orthographicSize = size;
            camera.targetTexture = rendered;
            camera.Render();
            RenderTexture.active = rendered;
            texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            texture.Apply();
            string output = EvidenceFolder();
            Directory.CreateDirectory(output);
            File.WriteAllBytes(Path.Combine(output, filename), texture.EncodeToPNG());
        }
        finally
        {
            camera.transform.position = previousPoint;
            camera.orthographicSize = previousSize;
            camera.targetTexture = previousTarget;
            RenderTexture.active = previousTexture;
            RenderTexture.ReleaseTemporary(rendered);
            Object.DestroyImmediate(texture);
        }
    }

    private static string Hash(string path)
    {
        using var hash = SHA256.Create();
        using var input = File.OpenRead(path);
        return Convert.ToBase64String(hash.ComputeHash(input));
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
