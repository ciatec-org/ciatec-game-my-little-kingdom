using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MeuPequenoReino.StimulusBank;
using UnityEditor;
using UnityEngine;

namespace MeuPequenoReino.Editor
{
    /// <summary>
    /// Reproducible E5 production integration builder:
    /// 1. Promotes approved E3 material/shader and E4 stimulus bank to production directories
    ///    via AssetDatabase.MoveAsset (preserving 100% of .meta GUIDs).
    /// 2. Updates all production ModelPresentation UI prefabs to Mat_E3_SlateBlueRefined.mat.
    /// 3. Re-bakes NarrativeIntroModel_L4 mesh with strict outward CW winding for Cull Back compatibility.
    /// 4. Wires Kingdom.asset and all 5 BuildingDefinition assets to ShepardMetzlerStimulusBank
    ///    with configurable BuildingStimulusProfiles and deterministic default resolved trials.
    /// 5. Verifies zero remaining references to obsolete Assets/Data/Models/ and removes it cleanly
    ///    (preserving full history in Git).
    /// 6. Rebuilds ExperimentalStimulusGallery.unity against the promoted bank path.
    /// </summary>
    public static class E5ProductionIntegrationBuilder
    {
        private const string ProdMaterialsDir = "Assets/Materials/Stimuli";
        private const string OldShaderPath = "Assets/Experimental/StimulusRedesign/E3/Materials/ShepardMetzlerRefined.shader";
        private const string NewShaderPath = ProdMaterialsDir + "/ShepardMetzlerRefined.shader";
        private const string OldMatPath = "Assets/Experimental/StimulusRedesign/E3/Materials/Mat_E3_SlateBlueRefined.mat";
        private const string NewMatPath = ProdMaterialsDir + "/Mat_E3_SlateBlueRefined.mat";

        private const string OldBankFolder = "Assets/Experimental/StimulusRedesign/E4";
        private const string NewBankFolder = "Assets/Data/StimulusBank";
        private const string BankAssetPath = NewBankFolder + "/Data/ShepardMetzlerStimulusBank.asset";
        private const string KingdomAssetPath = "Assets/Data/Kingdom.asset";
        private const string NarrativeL4Path = "Assets/Data/Tutorial/NarrativeIntroModel_L4.asset";
        private const string LegacyModelsFolder = "Assets/Data/Models";

        private static readonly string[] ProductionUiPrefabs =
        {
            "Assets/Prefabs/UI/ModelPresentation.prefab",
            "Assets/Prefabs/UI/Panel.prefab",
            "Assets/Prefabs/UI/Trial.prefab",
            "Assets/Prefabs/UI/TutorialRotation.prefab",
            "Assets/Prefabs/UI/TutorialReflection.prefab"
        };

        [MenuItem("Meu Pequeno Reino/E5 — Integrar Banco de Estímulos E4 na Produção")]
        public static void Run()
        {
            try
            {
                // 1. Promote approved E3 shader/material & E4 bank preserving all .meta GUIDs
                EnsureFolder("Assets/Materials", "Stimuli");
                MoveAssetIfNeeded(OldShaderPath, NewShaderPath);
                MoveAssetIfNeeded(OldMatPath, NewMatPath);
                MoveAssetIfNeeded(OldBankFolder, NewBankFolder);
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

                var approvedMat = AssetDatabase.LoadAssetAtPath<Material>(NewMatPath);
                if (approvedMat == null)
                    throw new InvalidOperationException("Approved slate-blue material missing at " + NewMatPath);

                var bank = AssetDatabase.LoadAssetAtPath<ShepardMetzlerStimulusBank>(BankAssetPath);
                if (bank == null)
                    throw new InvalidOperationException("Promoted StimulusBank missing at " + BankAssetPath);

                bank.approvedSlateBlueMaterial = approvedMat;
                EditorUtility.SetDirty(bank);

                // 2. Update all production UI prefabs to approved slate-blue material & E4 preview mesh (clears legacy Model_00 ref!)
                Mesh defaultPreviewMesh = bank.identities[0].referenceMesh;
                int updatedRenderers = 0;
                foreach (string prefabPath in ProductionUiPrefabs)
                {
                    var root = PrefabUtility.LoadPrefabContents(prefabPath);
                    try
                    {
                        bool changed = false;
                        foreach (var pres in root.GetComponentsInChildren<ModelPresentation>(true))
                        {
                            if (pres.meshRenderer != null && pres.meshRenderer.sharedMaterial != approvedMat)
                            {
                                pres.meshRenderer.sharedMaterial = approvedMat;
                                changed = true;
                                updatedRenderers++;
                            }
                            if (pres.meshFilter != null && pres.meshFilter.sharedMesh != defaultPreviewMesh)
                            {
                                pres.meshFilter.sharedMesh = defaultPreviewMesh;
                                changed = true;
                            }
                        }
                        if (changed)
                            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                    }
                    finally
                    {
                        PrefabUtility.UnloadPrefabContents(root);
                    }
                }
                Debug.Log($"[E5Integration] Updated {updatedRenderers} ModelPresentation MeshRenderers across {ProductionUiPrefabs.Length} production UI prefabs to {NewMatPath}.");

                // 3. Re-bake NarrativeIntroModel_L4 mesh with strict outward CW winding for Cull Back compatibility
                RebakeNarrativeL4OutwardWinding();

                // 4. Wire Kingdom.asset & 5 BuildingDefinitions to E4 Stimulus Bank
                var kingdom = AssetDatabase.LoadAssetAtPath<KingdomDefinition>(KingdomAssetPath);
                if (kingdom == null)
                    throw new InvalidOperationException("Kingdom.asset missing at " + KingdomAssetPath);

                kingdom.stimulusBank = bank;
                kingdom.stimulusSelectionSeed = DeterministicStimulusSelector.DefaultSessionSeed;

                // Configure progressive decoupled BuildingStimulusProfile per building (ZERO geometries hard-bound!)
                var profileByBuildingId = new Dictionary<string, BuildingStimulusProfile>(StringComparer.OrdinalIgnoreCase)
                {
                    ["Observatorio"] = BuildingStimulusProfile.Create(1, 2, 10, 5),
                    ["Museu"]        = BuildingStimulusProfile.Create(2, 3, 10, 5),
                    ["Ferraria"]     = BuildingStimulusProfile.Create(3, 3, 10, 5),
                    ["Ponte"]        = BuildingStimulusProfile.Create(3, 4, 10, 5),
                    ["Moinho"]       = BuildingStimulusProfile.Create(4, 5, 10, 5)
                };

                for (int b = 0; b < kingdom.buildings.Length; b++)
                {
                    var bDef = kingdom.buildings[b];
                    if (profileByBuildingId.TryGetValue(bDef.id, out var prof))
                        bDef.stimulusProfile = prof;
                    else
                        bDef.stimulusProfile = BuildingStimulusProfile.Create(1, 5, bDef.trials != null ? bDef.trials.Length : 10, bDef.requiredPieces);
                    EditorUtility.SetDirty(bDef);
                }

                // Deterministically resolve the default 50 production trials + 9 tutorial cases (59 distinct TRAIN IDs!)
                var resolved = kingdom.ResolveSessionTrials(out var tutorialCases);
                if (resolved == null || resolved.Length != kingdom.buildings.Length)
                    throw new InvalidOperationException("ResolveSessionTrials returned invalid array.");

                var allUsedIds = new HashSet<string>(StringComparer.Ordinal);
                foreach (var tc in tutorialCases)
                {
                    if (!allUsedIds.Add(tc.StimulusId))
                        throw new InvalidOperationException("Duplicate stimulus_id in tutorial: " + tc.StimulusId);
                }

                int totalTrials = 0, matchCount = 0, nonMatchCount = 0;
                for (int b = 0; b < kingdom.buildings.Length; b++)
                {
                    var bDef = kingdom.buildings[b];
                    var specs = resolved[b];
                    if (bDef.trials == null || bDef.trials.Length != specs.Length)
                        bDef.trials = new TrialDefinition[specs.Length];

                    for (int t = 0; t < specs.Length; t++)
                    {
                        if (bDef.trials[t] == null) bDef.trials[t] = new TrialDefinition();
                        bDef.trials[t].ApplyResolvedSpec(specs[t]);
                        if (!allUsedIds.Add(specs[t].StimulusId))
                            throw new InvalidOperationException("Duplicate stimulus_id across session: " + specs[t].StimulusId);
                        totalTrials++;
                        if (specs[t].StructuralMatch) matchCount++; else nonMatchCount++;
                    }
                    EditorUtility.SetDirty(bDef);
                    Debug.Log($"[E5Integration] Building {bDef.id} (L{bDef.stimulusProfile.minComplexityLevel}-L{bDef.stimulusProfile.maxComplexityLevel}): {specs.Length} trials ({specs.Count(s => s.StructuralMatch)} MATCH, {specs.Count(s => !s.StructuralMatch)} NON_MATCH).");
                }

                EditorUtility.SetDirty(kingdom);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

                // 5. Audit references to obsolete Assets/Data/Models and delete it cleanly (preserved in Git history!)
                if (AssetDatabase.IsValidFolder(LegacyModelsFolder))
                {
                    var legacyPaths = AssetDatabase.FindAssets("", new[] { LegacyModelsFolder })
                        .Select(AssetDatabase.GUIDToAssetPath)
                        .Where(p => !AssetDatabase.IsValidFolder(p))
                        .ToHashSet(StringComparer.OrdinalIgnoreCase);

                    var prodAssets = AssetDatabase.FindAssets("", new[] { "Assets/Data", "Assets/Prefabs", "Assets/Scenes" })
                        .Select(AssetDatabase.GUIDToAssetPath)
                        .Where(p => !p.StartsWith(LegacyModelsFolder, StringComparison.OrdinalIgnoreCase) && !AssetDatabase.IsValidFolder(p))
                        .Distinct()
                        .ToArray();

                    var danglingDeps = new List<string>();
                    foreach (var p in prodAssets)
                    {
                        foreach (var dep in AssetDatabase.GetDependencies(p, false))
                        {
                            if (legacyPaths.Contains(dep))
                                danglingDeps.Add($"{p} -> {dep}");
                        }
                    }

                    if (danglingDeps.Count > 0)
                        throw new InvalidOperationException("Obsolete Assets/Data/Models still referenced by production assets:\n" + string.Join("\n", danglingDeps));

                    bool deleted = AssetDatabase.DeleteAsset(LegacyModelsFolder);
                    Debug.Log($"[E5Integration] Verified 0 remaining references to {LegacyModelsFolder}; deleted obsolete folder={deleted} (preserved in Git history).");
                }

                // 6. Rebuild isolated E4 gallery scene so it stays wired to the promoted bank path
                ExperimentalStimulusGalleryBuilder.Run();

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                Debug.Log($"[E5Integration] SUCCESS! Integrated E4 bank ({bank.identities.Length} IDs: {bank.coverageSummary.trainIdentities} TRAIN, {bank.coverageSummary.heldoutIdentities} HELDOUT) into production: {tutorialCases.Length} tutorial cases + {totalTrials} gameplay trials ({matchCount} MATCH, {nonMatchCount} NON_MATCH), {allUsedIds.Count} unique TRAIN identities used.");
            }
            catch (Exception ex)
            {
                Debug.LogError("[E5Integration] FAILED: " + ex);
                if (Application.isBatchMode) EditorApplication.Exit(1);
            }
        }

        [MenuItem("Meu Pequeno Reino/E5 — Build Windows x64 do Jogo Completo")]
        public static void BuildWindows64Game()
        {
            const string outputExe = @"D:\MPR-E5-GameBuild\MeuPequenoReino.exe";
            Directory.CreateDirectory(Path.GetDirectoryName(outputExe));

            var enabledScenes = EditorBuildSettings.scenes
                .Where(s => s.enabled && !string.IsNullOrEmpty(s.path))
                .Select(s => s.path)
                .ToArray();

            var options = new BuildPlayerOptions
            {
                scenes = enabledScenes,
                locationPathName = outputExe,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            var report = BuildPipeline.BuildPlayer(options);
            Debug.Log($"[E5Build] Windows64 Game Build result={report.summary.result}, errors={report.summary.totalErrors}, totalSizeMB={report.summary.totalSize / (1024f * 1024f):F2}, scenes={string.Join(",", enabledScenes)}, path={outputExe}");
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
                EditorApplication.Exit(1);
        }

        private static void MoveAssetIfNeeded(string oldPath, string newPath)
        {
            bool oldExists = AssetDatabase.IsValidFolder(oldPath) || AssetDatabase.LoadMainAssetAtPath(oldPath) != null;
            bool newExists = AssetDatabase.IsValidFolder(newPath) || AssetDatabase.LoadMainAssetAtPath(newPath) != null;
            if (!oldExists && newExists)
                return; // Already promoted!
            if (!oldExists)
                throw new InvalidOperationException($"Source asset/folder missing for promotion: {oldPath}");
            string err = AssetDatabase.MoveAsset(oldPath, newPath);
            if (!string.IsNullOrEmpty(err))
                throw new InvalidOperationException($"AssetDatabase.MoveAsset failed ({oldPath} -> {newPath}): {err}");
            Debug.Log($"[E5Integration] Promoted {oldPath} -> {newPath} (GUID preserved)");
        }

        private static void EnsureFolder(string parent, string child)
        {
            string full = parent + "/" + child;
            if (!AssetDatabase.IsValidFolder(full))
                AssetDatabase.CreateFolder(parent, child);
        }

        private static void RebakeNarrativeL4OutwardWinding()
        {
            var l4 = AssetDatabase.LoadAssetAtPath<TrialModel>(NarrativeL4Path);
            if (l4 == null || l4.cells == null || l4.cells.Length == 0)
                return;

            var refMesh = BakeOutwardPolycube(l4.cells, "NarrativeL4_Ref", out float radius);
            var mirMesh = BakeOutwardPolycube(ShepardMetzlerPerceptualAuditor.MirrorGridX(l4.cells), "NarrativeL4_Mir", out _);
            l4.framingRadius = radius;

            if (l4.referenceMesh != null)
            {
                EditorUtility.CopySerialized(refMesh, l4.referenceMesh);
                UnityEngine.Object.DestroyImmediate(refMesh);
                EditorUtility.SetDirty(l4.referenceMesh);
            }
            if (l4.mirroredMesh != null)
            {
                EditorUtility.CopySerialized(mirMesh, l4.mirroredMesh);
                UnityEngine.Object.DestroyImmediate(mirMesh);
                EditorUtility.SetDirty(l4.mirroredMesh);
            }
            EditorUtility.SetDirty(l4);
            Debug.Log("[E5Integration] Re-baked NarrativeIntroModel_L4 with strict outward CW winding for Cull Back + clear cube boundaries.");
        }

        private static Mesh BakeOutwardPolycube(Vector3Int[] cells, string name, out float radius)
        {
            Vector3 center = ShepardMetzlerPerceptualAuditor.ComputeCenter(cells);
            radius = ShepardMetzlerPerceptualAuditor.ComputeFramingRadius(cells);
            var occupied = new HashSet<Vector3Int>(cells);
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            Vector3Int[] dirs = { Vector3Int.right, Vector3Int.left, Vector3Int.up, Vector3Int.down, new Vector3Int(0, 0, 1), new Vector3Int(0, 0, -1) };

            foreach (var cell in cells)
            {
                foreach (var d in dirs)
                {
                    if (occupied.Contains(cell + d)) continue;
                    Vector3 n = d;
                    Vector3 u = Mathf.Abs(n.y) > 0.5f ? Vector3.right : Vector3.up;
                    Vector3 v = Vector3.Cross(n, u);
                    Vector3 mid = (Vector3)cell - center + n * 0.5f;
                    Vector3 a = mid - u * 0.5f - v * 0.5f;
                    Vector3 b = mid + u * 0.5f - v * 0.5f;
                    Vector3 c = mid + u * 0.5f + v * 0.5f;
                    Vector3 e = mid - u * 0.5f + v * 0.5f;
                    if (Vector3.Dot(Vector3.Cross(b - a, c - a), n) < 0f)
                    {
                        var tmp = b; b = e; e = tmp;
                    }
                    int s = verts.Count;
                    verts.Add(a); verts.Add(b); verts.Add(c); verts.Add(e);
                    norms.Add(n); norms.Add(n); norms.Add(n); norms.Add(n);
                    uvs.Add(Vector2.zero); uvs.Add(Vector2.right); uvs.Add(Vector2.one); uvs.Add(Vector2.up);
                    tris.Add(s); tris.Add(s + 1); tris.Add(s + 2);
                    tris.Add(s); tris.Add(s + 2); tris.Add(s + 3);
                }
            }

            var mesh = new Mesh { name = name };
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
