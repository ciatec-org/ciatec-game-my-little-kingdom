using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MeuPequenoReino;
using MeuPequenoReino.Core;
using MeuPequenoReino.Gallery;
using MeuPequenoReino.StimulusBank;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

public static class KingdomValidation
{
    static readonly List<string> checks = new List<string>();
    static int verifiedReferences;
    const string AuthoredScene = "Assets/Scenes/VillageAuthoring.unity";
    static void Reference(bool condition, string description)
    {
        if (!condition)
            throw new InvalidOperationException(description);
        verifiedReferences++;
    }

    static void Require(bool condition, string description)
    {
        if (!condition)
            throw new InvalidOperationException(description);
        checks.Add(description);
    }

    [MenuItem("Meu Pequeno Reino/Validar estrutura migrada")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Execute a validação estrutural fora do Play Mode.");
        Directory.CreateDirectory("Migration");
        checks.Clear();
        verifiedReferences = 0;
        var definition = AssetDatabase.LoadAssetAtPath<KingdomDefinition>("Assets/Data/Kingdom.asset");
        var original = JsonUtility.FromJson<OriginalKingdomContract>(File.ReadAllText("Documentation/OriginalTrialContract.json")).buildings;
        Require(definition != null && definition.buildings.Length == original.Length, "Five building definitions exist");
        Require(definition.UsesStimulusBank, "KingdomDefinition references the promoted E4/E5 ShepardMetzlerStimulusBank");
        var bank = definition.stimulusBank;
        var seenProdStimulusIds = new HashSet<string>(StringComparer.Ordinal);
        var usableConfigMap = bank.usableConfigurations.ToDictionary(c => c.configId, StringComparer.Ordinal);
        var approvedMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Stimuli/Mat_E3_SlateBlueRefined.mat");
        Require(approvedMat != null, "Approved E3/E4 slate-blue material exists at Assets/Materials/Stimuli/Mat_E3_SlateBlueRefined.mat");
        Require(!AssetDatabase.IsValidFolder("Assets/Data/Models"), "Obsolete legacy Assets/Data/Models folder removed from production");

        for (int b = 0; b < original.Length; b++)
        {
            var building = definition.buildings[b];
            Require(building.id == original[b].id && building.requiredPieces == original[b].requiredPieces, "Building identity and target preserved: " + building.id);
            Require(building.stimulusProfile.IsValid, "Building has valid decoupled BuildingStimulusProfile: " + building.id);
            Require(building.trials.Length == 10, "Ten trials: " + building.id);
            int matchCount = 0;
            for (int i = 0; i < 10; i++)
            {
                var before = original[b].trials[i];
                var after = building.trials[i];
                Require(after.structuralMatch == before.structuralMatch, "Approved MATCH/NON_MATCH sequence preserved: " + building.id + "/" + i);
                if (after.structuralMatch) matchCount++;
                Require(after.model == null && after.HasBankPresentation, "Trial uses bank-backed presentation (no legacy TrialModel): " + building.id + "/" + i);
                Require(seenProdStimulusIds.Add(after.stimulusId), "No repeated geometric identity across production buildings: " + after.stimulusId);
                Require(bank.TryFindIdentity(after.stimulusId, out var identity), "Stimulus exists in approved bank: " + after.stimulusId);
                Require(identity.datasetPartition == DeterministicStimulusSelector.TrainingPartition, "No HELDOUT_ASSESSMENT identity in production training: " + after.stimulusId);
                Require(identity.properSymmetryOrder == 1 && identity.geometryValidationStatus == "EXACT_CHIRAL_VERIFIED", "Exact chiral sym==1 identity: " + after.stimulusId);
                Require(usableConfigMap.TryGetValue(after.presentationConfigId, out var cfg) && cfg.accepted && cfg.matchedPairAccepted, "Trial uses strictly accepted matched-pair config: " + after.presentationConfigId);
                Require(after.referenceMesh == identity.referenceMesh && after.mirroredMesh == identity.mirroredMesh && EditorUtility.IsPersistent(after.referenceMesh) && EditorUtility.IsPersistent(after.mirroredMesh), "Persistent bank meshes bound: " + after.stimulusId);
                var meshCorr = ShepardMetzlerPerceptualAuditor.VerifyMeshMatchesDiscreteCells(identity.canonicalGeometry, after.referenceMesh, after.mirroredMesh);
                Require(meshCorr.passed && meshCorr.allNormalsOutward, "Mesh-to-lattice exact correspondence verified: " + after.stimulusId);
            }
            Require(matchCount == building.requiredPieces, "Exact MATCH balance preserved: " + building.id);
        }

        Require(definition.buildings[4].prerequisite == definition.buildings[3], "Bridge prerequisite preserved");
        var session = definition.CreateSession();
        Require(!session.IsUnlocked(4), "Mill locked initially");
        for (int b = 0; b < 5; b++)
        {
            Require(session.StartBuilding(b), "Building starts: " + b);
            int accepted = 0;
            for (int i = 0; i < 10; i++)
            {
                Require(session.CandidateIndex == i, "Trial order preserved: " + b + "/" + i);
                bool expected = definition.buildings[b].trials[i].structuralMatch;
                Require(session.IsCorrect(expected) && !session.IsCorrect(!expected), "Answer evaluation preserved: " + b + "/" + i);
                int pieces = session.Pieces(b);
                Require(session.Pause() && !session.StartBuilding((b + 1) % 5) && session.Resume() && session.CandidateIndex == i && session.Pieces(b) == pieces, "Pause/resume preserves progress: " + b + "/" + i);
                if (expected)
                    accepted++;
                var result = session.ApplyCorrectAnswer();
                Require(session.Pieces(b) == accepted, "Pieces preserved: " + b + "/" + i);
                Require((result == AnswerResult.BuildingCompleted) == (i == 9), "Completion at final stimulus: " + b + "/" + i);
            }
        }

        Require(session.Complete && session.CompletedBuildings == 5, "Kingdom completion preserved");
        var fresh = definition.CreateSession();
        Require(fresh.CompletedBuildings == 0 && fresh.CurrentBuilding == -1 && !fresh.Paused, "Fresh session has no stale progress");
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs" }))
        {
            string file = AssetDatabase.GUIDToAssetPath(guid);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(file);
            ValidateObjects(prefab, file);
        }

        var previous = SceneManager.GetActiveScene();
        var boundLots = new Dictionary<string, bool>();
        foreach (string file in new[]
        {
            "Assets/Scenes/Kingdom.unity",
            "Assets/Scenes/Village.unity",
            AuthoredScene
        }

        )
        {
            var scene = EditorSceneManager.OpenPreviewScene(file);
            try
            {
                foreach (var root in scene.GetRootGameObjects())
                    ValidateObjects(root, file);
                if (file.EndsWith("Village.unity"))
                {
                    var world = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<VillageWorld>(true)).Single();
                    Require(world.buildings.Length == definition.buildings.Length &&
                        world.buildings.All(b => PrefabUtility.IsPartOfPrefabInstance(b)), "Five existing construction sign instances");
                    Require(world.buildings.Select(b => b.definition).ToHashSet().SetEquals(definition.buildings),
                        "Village signs match the approved building definitions");
                    foreach (var building in world.buildings)
                    {
                        Require(!string.IsNullOrEmpty(building.LotId) && boundLots.TryAdd(building.LotId, building.isBridge),
                            "Unique authored lot binding: " + building.definition.id);
                        Require(building.button != null && building.label != null, "Existing construction sign controls");
                    }
                }
                else if (file == AuthoredScene)
                {
                    var layout = scene.GetRootGameObjects().Single().GetComponent<VillageAuthoringLayout>();
                    Require(layout != null && layout.Grid.cellLayout == GridLayout.CellLayout.Isometric,
                        "Authored village has an isometric Grid");
                    Require(layout.Roads.Count == 6 && layout.Terrain.GetUsedTilesCount() > 0,
                        "Authored road layers and terrain are serialized");
                    var placements = layout.Placements().ToDictionary(p => p.StableId);
                    var open = layout.Navigation(false);
                    var closed = layout.Navigation(false, false);
                    foreach (var binding in boundLots)
                    {
                        Require(placements.TryGetValue(binding.Key, out var placement), "Authored placement: " + binding.Key);
                        if (binding.Value)
                        {
                            var deck = placement.Deck(layout).ToArray();
                            Require(placement.Kind == VillagePlacement.Category.Bridge && deck.Length > 0 &&
                                deck.All(cell => open.ContainsKey(cell) && !closed.ContainsKey(cell)),
                                "Bridge deck is present only in the open traversal graph");
                            bool HasDryApproach(Vector2Int end) =>
                                Enumerable.Range(0, VillageAuthoringLayout.Steps.Length).Any(direction =>
                                {
                                    var cell = end + VillageAuthoringLayout.Steps[direction];
                                    return !deck.Contains(cell) && layout.IsGround(cell) &&
                                        open.TryGetValue(cell, out int exits) && (exits & (1 << ((direction + 2) % 4))) != 0;
                                });
                            Require(HasDryApproach(deck[0]) && HasDryApproach(deck[^1]),
                                "Open bridge has a reciprocal walking connection at each dry bank");
                        }
                        else
                            Require(placement.Kind == VillagePlacement.Category.MandatoryLot &&
                                placement.InitialArt != null && placement.CompletedArt != null &&
                                placement.Scope == VillageEditScope.Shared, "Reserved and unlocked art on one anchor: " + binding.Key);
                    }
                    Require(EditorBuildSettings.scenes.Any(s => s.enabled && s.path == AuthoredScene),
                        "Authoritative scene is included in the Windows build");
                }
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        if (previous.IsValid())
            SceneManager.SetActiveScene(previous);
        File.WriteAllLines("Migration/static-validation.txt", checks.Prepend("PASS — " + checks.Count + " semantic checks; " + verifiedReferences + " serialized reference/script assertions"));
        Debug.Log("[Validation] PASS " + checks.Count + " checks");
    }

    static void VerifyMesh(Mesh mesh, Vector3Int[] cells)
    {
        var occupied = new HashSet<Vector3Int>(cells);
        var directions = new[]
        {
            Vector3Int.right,
            Vector3Int.left,
            Vector3Int.up,
            Vector3Int.down,
            new Vector3Int(0, 0, 1),
            new Vector3Int(0, 0, -1)
        };
        int faces = cells.Sum(c => directions.Count(d => !occupied.Contains(c + d)));
        Require(mesh.vertexCount == faces * 4 && mesh.triangles.Length == faces * 6, "Mesh external face count: " + mesh.name);
        var expected = TrialMeshBaker.BakeMesh(cells, out _);
        try
        {
            Require(mesh.vertices.SequenceEqual(expected.vertices) && mesh.normals.SequenceEqual(expected.normals) && mesh.triangles.SequenceEqual(expected.triangles), "Mesh geometry matches coordinates: " + mesh.name);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(expected);
        }
    }

    static void ValidateObjects(GameObject root, string path)
    {
        foreach (var transform in root.GetComponentsInChildren<Transform>(true))
        {
            Reference(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(transform.gameObject) == 0, "No missing script: " + path + "/" + transform.name);
            foreach (var component in transform.GetComponents<Component>())
            {
                if (component == null)
                    continue;
                var serialized = new SerializedObject(component);
                var property = serialized.GetIterator();
                while (property.Next(true))
                    if (property.propertyType == SerializedPropertyType.ObjectReference)
                        Reference(property.objectReferenceValue != null || property.objectReferenceInstanceIDValue == 0, "No dangling reference: " + path + "/" + transform.name + "." + property.propertyPath);
            }
        }

        checks.Add("Valid serialized hierarchy: " + path + "/" + root.name);
    }
}

[Serializable]
public sealed class OriginalKingdomContract
{
    public OriginalBuildingContract[] buildings;
}

[Serializable]
public sealed class OriginalBuildingContract
{
    public string id;
    public string displayName;
    public int requiredPieces;
    public OriginalTrialContract[] trials;
}

[Serializable]
public sealed class OriginalTrialContract
{
    public int modelId;
    public Vector3Int[] cells;
    public bool structuralMatch;
    public float rotation;
    public Vector3 rotationAxis;
}
