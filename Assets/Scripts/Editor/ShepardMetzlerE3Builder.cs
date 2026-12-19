using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using MeuPequenoReino.Experimental.StimulusRedesign;
using MeuPequenoReino.StimulusBank;
using UnityEditor;
using UnityEngine;

namespace MeuPequenoReino.Editor
{
    /// <summary>
    /// Reproducible offline Editor builder and quantitative perceptual auditor for E3 Shepard-Metzler prototypes.
    /// Preserves all E1-E2 prototypes untouched for historical reference and does not modify the playable catalog.
    /// </summary>
    public static class ShepardMetzlerE3Builder
    {
        public const string E3Root = "Assets/Experimental/StimulusRedesign/E3";
        private const string MatDir = E3Root + "/Materials";
        private const string MeshDir = E3Root + "/Meshes";
        private const string PrefabDir = E3Root + "/Prefabs";
        private const string DataDir = E3Root + "/Data";
        public const string CatalogPath = DataDir + "/ShepardMetzlerE3Catalog.asset";
        private const string AuditJsonPath = "Documentation/E3-PerceptualAudit.json";

        private sealed class PrototypeSpec
        {
            public string id;
            public string displayName;
            public string category;
            public string description;
            public Vector3Int[] cells;
        }

        [MenuItem("Meu Pequeno Reino/Experimental/E3 — Gerar Protótipos Shepard-Metzler e Auditoria")]
        public static void Run()
        {
            try
            {
                EnsureFolder(E3Root);
                EnsureFolder(MatDir);
                EnsureFolder(MeshDir);
                EnsureFolder(PrefabDir);
                EnsureFolder(DataDir);
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

                var shader = AssetDatabase.LoadAssetAtPath<Shader>(MatDir + "/ShepardMetzlerRefined.shader")
                    ?? Shader.Find("Meu Pequeno Reino/E3 Shepard-Metzler Refined");
                if (shader == null)
                    throw new InvalidOperationException("ShepardMetzlerRefined.shader not found.");

                Material refinedMat = CreateSlateMat(shader, MatDir + "/Mat_E3_SlateBlueRefined.mat",
                    baseCol: new Color(0.28f, 0.42f, 0.55f, 1f),
                    topTint: new Color(0.46f, 0.61f, 0.74f, 1f),
                    shadowTint: new Color(0.13f, 0.21f, 0.31f, 1f),
                    boundCol: new Color(0.06f, 0.11f, 0.18f, 1f),
                    boundStr: 0.88f, boundWidth: 2.15f, inset: 0.065f, insetShade: 0.14f);

                Material deepMat = CreateSlateMat(shader, MatDir + "/Mat_E3_SlateBlueDeep.mat",
                    baseCol: new Color(0.25f, 0.38f, 0.50f, 1f),
                    topTint: new Color(0.41f, 0.56f, 0.69f, 1f),
                    shadowTint: new Color(0.12f, 0.19f, 0.28f, 1f),
                    boundCol: new Color(0.05f, 0.09f, 0.15f, 1f),
                    boundStr: 0.90f, boundWidth: 2.15f, inset: 0.065f, insetShade: 0.15f);

                Material softMat = CreateSlateMat(shader, MatDir + "/Mat_E3_SlateBlueSoft.mat",
                    baseCol: new Color(0.39f, 0.52f, 0.63f, 1f),
                    topTint: new Color(0.57f, 0.70f, 0.81f, 1f),
                    shadowTint: new Color(0.21f, 0.31f, 0.41f, 1f),
                    boundCol: new Color(0.09f, 0.15f, 0.22f, 1f),
                    boundStr: 0.84f, boundWidth: 2.10f, inset: 0.065f, insetShade: 0.13f);

                Material legacyE1Slate = AssetDatabase.LoadAssetAtPath<Material>(
                    "Assets/Experimental/StimulusRedesign/Materials/Mat_MatteSlateClay.mat");

                var specs = Define12RefinedPrototypes();

                // 1. Exact discrete validation: chirality, 6-connectivity, 3D span, zero rotation duplicates, zero mirror-pair duplicates!
                var discreteReports = new Dictionary<string, ShepardMetzlerPerceptualAuditor.DiscreteGeometryReport>();
                for (int i = 0; i < specs.Count; i++)
                {
                    var dRep = ShepardMetzlerPerceptualAuditor.AuditDiscreteGeometry(specs[i].cells);
                    if (!dRep.isSixConnected || !dRep.spansAllThreeAxes || !dRep.isExactChiral ||
                        !dRep.isExactMatchRotationallyEquivalent || !dRep.isExactNonMatchRotationallyNonEquivalent)
                    {
                        throw new InvalidOperationException($"E3 discrete check FAILED for {specs[i].id}!");
                    }
                    discreteReports[specs[i].id] = dRep;

                    for (int j = 0; j < i; j++)
                    {
                        if (StimulusChiralityValidator.AreGridsRotationallyEquivalent(specs[i].cells, specs[j].cells))
                            throw new InvalidOperationException($"Rotational duplicate: {specs[i].id} vs {specs[j].id}");
                        if (ShepardMetzlerPerceptualAuditor.BelongToSameMirrorPair(specs[i].cells, specs[j].cells))
                            throw new InvalidOperationException($"Mirror-pair duplicate: {specs[i].id} vs {specs[j].id}");
                    }
                }

                // 2. Quantitative benchmark of 5 candidate camera configurations across ALL 12 shapes x 3 axes x 5 approved angles x MATCH/NON_MATCH (360 poses/camera = 1,800 total!)
                StimulusCameraConfig[] cameras =
                {
                    StimulusCameraConfig.BaselineOrtho,
                    StimulusCameraConfig.ElevatedOrtho,
                    StimulusCameraConfig.TrimetricOrtho,
                    StimulusCameraConfig.GentlePerspMatched,
                    StimulusCameraConfig.ModeratePerspElevated
                };

                Vector3[] approvedAxes = { Vector3.right, Vector3.up, Vector3.forward };
                float[] approvedAngles = { 45f, 90f, 135f, 180f, 225f };

                var benchmarks = new CameraBenchmarkSummary[cameras.Length];
                for (int ci = 0; ci < cameras.Length; ci++)
                {
                    var sum = new CameraBenchmarkSummary { config = cameras[ci] };
                    float accumMinVis = 0f;

                    foreach (var sp in specs)
                    {
                        float r = ShepardMetzlerPerceptualAuditor.ComputeFramingRadius(sp.cells);
                        foreach (var ax in approvedAxes)
                        foreach (float ang in approvedAngles)
                        foreach (bool mir in new[] { false, true })
                        {
                            var ar = ShepardMetzlerPerceptualAuditor.AuditOrientation(
                                sp.cells, mir, cameras[ci], Quaternion.identity, ax, ang, r);
                            sum.totalPosesEvaluated++;
                            accumMinVis += ar.minCubeVisibleRatio;
                            if (ar.IsAcceptableProvisional) sum.acceptablePoses++;
                            if ((ar.flags & PerceptualAuditFlags.FullyHiddenCube) != 0) sum.posesWithHiddenCube++;
                            if ((ar.flags & PerceptualAuditFlags.SevereOcclusion) != 0) sum.posesWithSevereOcclusion++;
                            if ((ar.flags & PerceptualAuditFlags.EdgeOnOrMissingFaceAxis) != 0) sum.posesWithEdgeOnDegeneracy++;
                            if ((ar.flags & PerceptualAuditFlags.NearCollinearBasis) != 0) sum.posesWithNearCollinearBasis++;
                            if ((ar.flags & PerceptualAuditFlags.HighMirrorSilhouetteSimilarity) != 0) sum.posesWithHighMirrorIoU++;
                        }
                    }

                    sum.meanMinCubeVisibility = accumMinVis / Mathf.Max(1, sum.totalPosesEvaluated);
                    sum.acceptableRate = sum.acceptablePoses / (float)Mathf.Max(1, sum.totalPosesEvaluated);
                    benchmarks[ci] = sum;

                    Debug.Log($"[E3CameraBenchmark] {sum.config.id} :: acceptable={sum.acceptablePoses}/{sum.totalPosesEvaluated} ({sum.acceptableRate:P1}), hidden={sum.posesWithHiddenCube}, severeOcc={sum.posesWithSevereOcclusion}, edgeOn={sum.posesWithEdgeOnDegeneracy}, nearCollinear={sum.posesWithNearCollinearBasis}, highMirIoU={sum.posesWithHighMirrorIoU}, meanMinVis={sum.meanMinCubeVisibility:F3}");
                }

                // Select best camera systematically (highest acceptable rate, tie-break by fewest hidden cubes & highest meanMinCubeVisibility)
                var bestBench = benchmarks
                    .OrderByDescending(b => b.acceptableRate)
                    .ThenBy(b => b.posesWithHiddenCube)
                    .ThenByDescending(b => b.meanMinCubeVisibility)
                    .First();
                StimulusCameraConfig recommendedCam = bestBench.config;
                Debug.Log($"[E3CameraBenchmark] RECOMMENDED STANDARDIZED CAMERA: {recommendedCam.id} (acceptable={bestBench.acceptableRate:P1}, hidden={bestBench.posesWithHiddenCube}, meanMinVis={bestBench.meanMinCubeVisibility:F3})");

                // 3. Bake persistent meshes, verify exact mesh-to-lattice correspondence, and populate E3 items + flagged pose highlights!
                var items = new List<ShepardMetzlerE3Item>(specs.Count);
                foreach (var sp in specs)
                {
                    var dRep = discreteReports[sp.id];
                    Mesh refMesh = BakeCleanPolycubeMesh(sp.cells, sp.id + "_Ref", out float radius);
                    Mesh mirMesh = BakeCleanPolycubeMesh(StimulusChiralityValidator.MirrorGridX(sp.cells), sp.id + "_Mir", out _);

                    Mesh savedRef = SaveOrReplaceMesh(refMesh, $"{MeshDir}/{sp.id}_Ref.asset");
                    Mesh savedMir = SaveOrReplaceMesh(mirMesh, $"{MeshDir}/{sp.id}_Mir.asset");
                    GameObject savedPrefab = SaveOrReplacePrefab(sp.id, savedRef, refinedMat, $"{PrefabDir}/{sp.id}.prefab");

                    var meshCorr = ShepardMetzlerPerceptualAuditor.VerifyMeshMatchesDiscreteCells(sp.cells, savedRef, savedMir);
                    if (!meshCorr.passed)
                        throw new InvalidOperationException($"Mesh correspondence check FAILED for {sp.id} (dev={meshCorr.maxVertexDeviationFromLattice:F5}, outward={meshCorr.allNormalsOutward})!");

                    // Per-item baseline vs recommended audit + gather best acceptable & worst flagged poses for E3 Gallery quick-inspection
                    int accBase = 0, accRec = 0, totalPoses = 0;
                    float sumMinVisRec = 0f;
                    var flaggedList = new List<FlaggedPoseRecord>();
                    FlaggedPoseRecord bestAcceptable = default;
                    float bestAcceptScore = -1f;
                    FlaggedPoseRecord worstAmbiguous = default;
                    float worstScore = float.MaxValue;

                    foreach (var ax in approvedAxes)
                    foreach (float ang in approvedAngles)
                    foreach (bool mir in new[] { false, true })
                    {
                        var rBase = ShepardMetzlerPerceptualAuditor.AuditOrientation(
                            sp.cells, mir, StimulusCameraConfig.BaselineOrtho, Quaternion.identity, ax, ang, radius);
                        var rRec = ShepardMetzlerPerceptualAuditor.AuditOrientation(
                            sp.cells, mir, recommendedCam, Quaternion.identity, ax, ang, radius);

                        totalPoses++;
                        if (rBase.IsAcceptableProvisional) accBase++;
                        if (rRec.IsAcceptableProvisional) accRec++;
                        sumMinVisRec += rRec.minCubeVisibleRatio;

                        string axName = ax.x > 0.5f ? "X" : (ax.y > 0.5f ? "Y" : "Z");
                        string condName = mir ? "NON_MATCH" : "MATCH";

                        if (rRec.IsAcceptableProvisional && rRec.minCubeVisibleRatio > bestAcceptScore)
                        {
                            bestAcceptScore = rRec.minCubeVisibleRatio;
                            bestAcceptable = MakePoseRecord($"Aceitavel ({condName} {axName} {ang:0}°)", mir, ax, ang, rRec);
                        }

                        if (!rRec.IsAcceptableProvisional)
                        {
                            float severity = rRec.minCubeVisibleRatio - rRec.fullyHiddenCubes * 0.5f - (rRec.visibleFaceAxisCount < 3 ? 0.25f : 0f);
                            if (severity < worstScore)
                            {
                                worstScore = severity;
                                worstAmbiguous = MakePoseRecord($"Ambigua/Oclusa ({condName} {axName} {ang:0}°)", mir, ax, ang, rRec);
                            }
                        }
                    }

                    if (!string.IsNullOrEmpty(bestAcceptable.label)) flaggedList.Add(bestAcceptable);
                    if (!string.IsNullOrEmpty(worstAmbiguous.label)) flaggedList.Add(worstAmbiguous);

                    // Also record a pose that fails under BaselineOrtho but becomes acceptable under RecommendedCamera (great visual proof!)
                    foreach (var ax in approvedAxes)
                    foreach (float ang in approvedAngles)
                    {
                        var rBase = ShepardMetzlerPerceptualAuditor.AuditOrientation(
                            sp.cells, false, StimulusCameraConfig.BaselineOrtho, Quaternion.identity, ax, ang, radius);
                        var rRec = ShepardMetzlerPerceptualAuditor.AuditOrientation(
                            sp.cells, false, recommendedCam, Quaternion.identity, ax, ang, radius);
                        if (!rBase.IsAcceptableProvisional && rRec.IsAcceptableProvisional)
                        {
                            string axName = ax.x > 0.5f ? "X" : (ax.y > 0.5f ? "Y" : "Z");
                            flaggedList.Add(MakePoseRecord($"Corrigida pela Camera E3 (MATCH {axName} {ang:0}°)", false, ax, ang, rRec));
                            break;
                        }
                    }

                    var item = SaveOrUpdateItem(sp, dRep, meshCorr, savedRef, savedMir, savedPrefab, radius,
                        accBase, accRec, totalPoses, sumMinVisRec / Mathf.Max(1, totalPoses), flaggedList.ToArray());
                    items.Add(item);

                    Debug.Log($"[E3Item] {item.shapeId} ({item.cubeCount}c, sym={item.properSymmetryOrder}, turns={item.directionChanges}, maxDeg={item.maxBranchDegree}) :: baseAcc={accBase}/{totalPoses}, recAcc={accRec}/{totalPoses}, meanMinVis={item.meanMinCubeVisibilityRecommended:F3}, meshCorr={meshCorr.passed}");
                }

                // 4. Save master E3 catalog
                var catalog = AssetDatabase.LoadAssetAtPath<ShepardMetzlerE3Catalog>(CatalogPath);
                if (catalog == null)
                {
                    catalog = ScriptableObject.CreateInstance<ShepardMetzlerE3Catalog>();
                    AssetDatabase.CreateAsset(catalog, CatalogPath);
                }
                catalog.items = items.ToArray();
                catalog.legacyE1SlateMaterial = legacyE1Slate;
                catalog.refinedSlateBlueMaterial = refinedMat;
                catalog.deepSlateBlueMaterial = deepMat;
                catalog.softSlateBlueMaterial = softMat;
                catalog.baselineCamera = StimulusCameraConfig.BaselineOrtho;
                catalog.recommendedCamera = recommendedCam;
                catalog.cameraBenchmarks = benchmarks;
                EditorUtility.SetDirty(catalog);

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

                WriteAuditJson(catalog);
                Debug.Log($"[ShepardMetzlerE3Builder] SUCCESS! Prototypes={items.Count}, RecommendedCam={recommendedCam.id}");
            }
            catch (Exception ex)
            {
                Debug.LogError("[ShepardMetzlerE3Builder] FAILED: " + ex);
                if (Application.isBatchMode) EditorApplication.Exit(1);
            }
        }

        private static List<PrototypeSpec> Define12RefinedPrototypes()
        {
            Vector3Int V(int x, int y, int z) => new Vector3Int(x, y, z);
            return new List<PrototypeSpec>
            {
                // 4–5 cubes: minimal chiral chains & subtle branching
                new PrototypeSpec {
                    id = "SM01_QuadTwist4", displayName = "SM01 — Elo Quiral (4 cubos, C2)",
                    category = "Cadeia 4 cubos (sym=2)",
                    description = "Cadeia ortogonal minima de 4 cubos; retida explicitamente para demonstrar impacto de simetria propria C2 na disparidade efetiva.",
                    cells = new[] { V(0,0,0), V(1,0,0), V(1,1,0), V(1,1,1) }
                },
                new PrototypeSpec {
                    id = "SM02_Hook5", displayName = "SM02 — Gancho 3-1-1 (5 cubos)",
                    category = "Cadeia 5 cubos",
                    description = "Cadeia assimetrica de 5 cubos com segmento base de 3 cubos e dobra ortogonal em Y e Z (sym=1).",
                    cells = new[] { V(0,0,0), V(1,0,0), V(2,0,0), V(2,1,0), V(2,1,1) }
                },
                new PrototypeSpec {
                    id = "SM03_StepS5", displayName = "SM03 — Degrau S Espacial (5 cubos)",
                    category = "Cadeia 5 cubos",
                    description = "Cadeia ortogonal em S tridimensional com tres mudancas de direcao e boa abertura espacial.",
                    cells = new[] { V(0,0,0), V(0,1,0), V(1,1,0), V(1,1,1), V(2,1,1) }
                },
                new PrototypeSpec {
                    id = "SM04_BranchT5", displayName = "SM04 — Ramo T Assimétrico (5 cubos)",
                    category = "Ramificado 5 cubos",
                    description = "Estrutura ramificada (grau 3) de 5 cubos em barra de 3 + haste Y central + pino Z lateral.",
                    cells = new[] { V(0,0,0), V(1,0,0), V(2,0,0), V(1,1,0), V(0,0,1) }
                },
                // 6 cubes: medium diversity (chains + branches + varied segment lengths)
                new PrototypeSpec {
                    id = "SM05_Crane6", displayName = "SM05 — Guindaste Ortogonal (6 cubos)",
                    category = "Cadeia 6 cubos",
                    description = "Cadeia de 6 cubos com dois segmentos de 3 cubos e extremidade dobrada no eixo Z.",
                    cells = new[] { V(0,0,0), V(1,0,0), V(2,0,0), V(2,1,0), V(2,2,0), V(2,2,1) }
                },
                new PrototypeSpec {
                    id = "SM06_DoubleTurn6", displayName = "SM06 — Dupla Curva (6 cubos)",
                    category = "Cadeia 6 cubos",
                    description = "Cadeia de 6 cubos com tres cotovelos em planos distintos e baixa sobreposicao frontal.",
                    cells = new[] { V(0,0,0), V(0,1,0), V(1,1,0), V(2,1,0), V(2,1,1), V(2,2,1) }
                },
                new PrototypeSpec {
                    id = "SM07_ZigArch6", displayName = "SM07 — Arco Escalonado (6 cubos)",
                    category = "Cadeia 6 cubos",
                    description = "Cadeia espacial aberta de 6 cubos (2-3-2-1) em degrau S dobrado em Z sem simetria espelhada.",
                    cells = new[] { V(0,0,0), V(1,0,0), V(1,1,0), V(1,2,0), V(2,2,0), V(2,2,1) }
                },
                new PrototypeSpec {
                    id = "SM08_ForkStep6", displayName = "SM08 — Forquilha Espacial (6 cubos)",
                    category = "Ramificado 6 cubos",
                    description = "Policubo ramificado de 6 cubos com tronco de 3, braco Y em dobra Z e projeção assimétrica na base.",
                    cells = new[] { V(0,0,0), V(1,0,0), V(2,0,0), V(1,1,0), V(1,1,1), V(0,0,1) }
                },
                // 7–8 cubes: richer spatial distribution without deep hidden cores
                new PrototypeSpec {
                    id = "SM09_OpenSpiral7", displayName = "SM09 — Espiral Aberta (7 cubos)",
                    category = "Cadeia 7 cubos",
                    description = "Cadeia aberta de 7 cubos em gancho tridimensional que mantem bracos afastados entre si.",
                    cells = new[] { V(0,0,0), V(1,0,0), V(2,0,0), V(2,1,0), V(2,2,0), V(2,2,1), V(1,2,1) }
                },
                new PrototypeSpec {
                    id = "SM10_WideStep7", displayName = "SM10 — Escada Espacial (7 cubos)",
                    category = "Cadeia 7 cubos",
                    description = "Cadeia aberta de 7 cubos com 4 mudancas de direcao e bracos desiguais para clara leitura de profundidade.",
                    cells = new[] { V(0,0,0), V(1,0,0), V(1,1,0), V(1,2,0), V(2,2,0), V(2,2,1), V(2,2,2) }
                },
                new PrototypeSpec {
                    id = "SM11_AsymCross7", displayName = "SM11 — Cruz Assimétrica 3D (7 cubos)",
                    category = "Ramificado 7 cubos",
                    description = "Estrutura ramificada aberta de 7 cubos com tres bracos de comprimentos distintos em X, Y e Z.",
                    cells = new[] { V(0,0,0), V(1,0,0), V(2,0,0), V(1,1,0), V(1,2,0), V(1,0,1), V(2,0,1) }
                },
                new PrototypeSpec {
                    id = "SM12_ClassicOpen8", displayName = "SM12 — Clássico Aberto (8 cubos)",
                    category = "Cadeia 8 cubos",
                    description = "Cadeia Shepard-Metzler classica simplificada de 8 cubos com segmentos 3-2-2-2 bem separados no espaco.",
                    cells = new[] { V(0,0,0), V(1,0,0), V(2,0,0), V(2,1,0), V(2,2,0), V(2,2,1), V(2,2,2), V(1,2,2) }
                }
            };
        }

        private static Mesh BakeCleanPolycubeMesh(Vector3Int[] cells, string meshName, out float radius)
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

                    // Strictly enforce Unity left-handed outward CW winding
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

            var mesh = new Mesh { name = meshName };
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Material CreateSlateMat(
            Shader shader, string path,
            Color baseCol, Color topTint, Color shadowTint, Color boundCol,
            float boundStr, float boundWidth, float inset, float insetShade)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else mat.shader = shader;

            mat.SetColor("_BaseColor", baseCol);
            mat.SetColor("_TopTint", topTint);
            mat.SetColor("_ShadowTint", shadowTint);
            mat.SetColor("_BoundaryColor", boundCol);
            mat.SetFloat("_BoundaryStrength", boundStr);
            mat.SetFloat("_BoundaryWidthPx", boundWidth);
            mat.SetFloat("_PerimeterInset", inset);
            mat.SetFloat("_PerimeterShade", insetShade);
            mat.SetFloat("_SilhouetteRim", 0.08f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static FlaggedPoseRecord MakePoseRecord(string label, bool mir, Vector3 ax, float ang, ShepardMetzlerPerceptualAuditor.OrientationAuditReport r) =>
            new FlaggedPoseRecord
            {
                label = label,
                isMirrored = mir,
                axis = ax,
                angleDeg = ang,
                initialEuler = Vector3.zero,
                hiddenCubes = r.fullyHiddenCubes,
                minCubeVisibleRatio = r.minCubeVisibleRatio,
                visibleFaceAxisCount = r.visibleFaceAxisCount,
                mirrorSilhouetteIoU = r.mirrorSilhouetteIoU,
                effectiveDisparityDeg = r.effectiveDisparityDeg,
                flags = r.flags,
                summary = r.BuildWarningSummary()
            };

        private static Mesh SaveOrReplaceMesh(Mesh fresh, string assetPath)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            if (existing != null)
            {
                EditorUtility.CopySerialized(fresh, existing);
                UnityEngine.Object.DestroyImmediate(fresh);
                EditorUtility.SetDirty(existing);
                return existing;
            }
            AssetDatabase.CreateAsset(fresh, assetPath);
            return fresh;
        }

        private static GameObject SaveOrReplacePrefab(string id, Mesh refMesh, Material mat, string prefabPath)
        {
            var go = new GameObject(id, typeof(MeshFilter), typeof(MeshRenderer));
            go.GetComponent<MeshFilter>().sharedMesh = refMesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            var saved = PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
            UnityEngine.Object.DestroyImmediate(go);
            return saved;
        }

        private static ShepardMetzlerE3Item SaveOrUpdateItem(
            PrototypeSpec sp,
            ShepardMetzlerPerceptualAuditor.DiscreteGeometryReport dRep,
            ShepardMetzlerPerceptualAuditor.MeshCorrespondenceReport mCorr,
            Mesh refMesh, Mesh mirMesh, GameObject prefab, float radius,
            int accBase, int accRec, int totalPoses, float meanMinVis,
            FlaggedPoseRecord[] highlights)
        {
            string path = $"{DataDir}/{sp.id}.asset";
            var item = AssetDatabase.LoadAssetAtPath<ShepardMetzlerE3Item>(path);
            if (item == null)
            {
                item = ScriptableObject.CreateInstance<ShepardMetzlerE3Item>();
                AssetDatabase.CreateAsset(item, path);
            }

            item.shapeId = sp.id;
            item.displayName = sp.displayName;
            item.structuralCategory = sp.category;
            item.geometryDescription = sp.description;
            item.cells = sp.cells;
            item.cubeCount = dRep.cubeCount;
            item.directionChanges = dRep.directionChanges;
            item.maxBranchDegree = dRep.maxBranchDegree;
            item.maxSegmentLength = dRep.maxSegmentLength;
            item.boundingBoxSize = dRep.boundingBoxSize;
            item.isExactChiral = dRep.isExactChiral;
            item.properSymmetryOrder = dRep.properSymmetryOrder;
            item.canonicalSignature = dRep.canonicalSignature;
            item.mirrorCanonicalSignature = dRep.mirrorCanonicalSignature;
            item.referenceMesh = refMesh;
            item.mirroredMesh = mirMesh;
            item.prefab = prefab;
            item.framingRadius = radius;
            item.meshCorrespondencePassed = mCorr.passed;
            item.maxMeshVertexDeviation = mCorr.maxVertexDeviationFromLattice;
            item.acceptablePosesBaseline = accBase;
            item.acceptablePosesRecommended = accRec;
            item.totalEvaluatedPoses = totalPoses;
            item.meanMinCubeVisibilityRecommended = meanMinVis;
            item.highlightedPoses = highlights;

            EditorUtility.SetDirty(item);
            return item;
        }

        private static void WriteAuditJson(ShepardMetzlerE3Catalog cat)
        {
            var inv = CultureInfo.InvariantCulture;
            var sb = new StringBuilder();
            sb.AppendLine("{");
            sb.AppendLine("  \"schema\": \"mpr-e3-shepard-metzler-audit/v1\",");
            sb.AppendLine("  \"status\": \"experimental_provisional_engineering_screening\",");
            sb.AppendLine($"  \"recommendedCameraId\": \"{cat.recommendedCamera.id}\",");
            sb.AppendLine($"  \"recommendedViewEuler\": [{cat.recommendedCamera.viewEuler.x.ToString("F1", inv)}, {cat.recommendedCamera.viewEuler.y.ToString("F1", inv)}, {cat.recommendedCamera.viewEuler.z.ToString("F1", inv)}],");
            sb.AppendLine($"  \"recommendedUsePerspective\": {(cat.recommendedCamera.usePerspective ? "true" : "false")},");
            sb.AppendLine("  \"provisionalCriteria\": {");
            sb.AppendLine($"    \"severeOcclusionMinCubeRatio\": {ShepardMetzlerPerceptualAuditor.ProvisionalSevereOcclusionMinCubeRatio.ToString("F2", inv)},");
            sb.AppendLine($"    \"minVisibleFaceAxisFraction\": {ShepardMetzlerPerceptualAuditor.ProvisionalMinVisibleFaceAxisFraction.ToString("F2", inv)},");
            sb.AppendLine($"    \"minProjectedAxisLength\": {ShepardMetzlerPerceptualAuditor.ProvisionalMinAxisForeshorten.ToString("F2", inv)},");
            sb.AppendLine($"    \"minProjectedAxisAngleDeg\": {ShepardMetzlerPerceptualAuditor.ProvisionalMinProjectedAxisAngleDeg.ToString("F1", inv)},");
            sb.AppendLine($"    \"highMirrorSilhouetteIoU\": {ShepardMetzlerPerceptualAuditor.ProvisionalHighMirrorSilhouetteIoU.ToString("F2", inv)}");
            sb.AppendLine("  },");
            sb.AppendLine("  \"cameraBenchmarks\": [");
            for (int i = 0; i < cat.cameraBenchmarks.Length; i++)
            {
                var b = cat.cameraBenchmarks[i];
                string comma = i + 1 < cat.cameraBenchmarks.Length ? "," : "";
                sb.AppendLine($"    {{ \"id\": \"{b.config.id}\", \"displayName\": \"{b.config.displayName}\", \"totalPoses\": {b.totalPosesEvaluated}, \"acceptable\": {b.acceptablePoses}, \"acceptableRate\": {b.acceptableRate.ToString("F4", inv)}, \"hiddenCubePoses\": {b.posesWithHiddenCube}, \"severeOcclusionPoses\": {b.posesWithSevereOcclusion}, \"edgeOnPoses\": {b.posesWithEdgeOnDegeneracy}, \"nearCollinearPoses\": {b.posesWithNearCollinearBasis}, \"highMirrorIoUPoses\": {b.posesWithHighMirrorIoU}, \"meanMinCubeVis\": {b.meanMinCubeVisibility.ToString("F4", inv)} }}{comma}");
            }
            sb.AppendLine("  ],");
            sb.AppendLine("  \"prototypes\": [");
            for (int i = 0; i < cat.items.Length; i++)
            {
                var it = cat.items[i];
                string comma = i + 1 < cat.items.Length ? "," : "";
                sb.AppendLine($"    {{ \"shapeId\": \"{it.shapeId}\", \"cubes\": {it.cubeCount}, \"category\": \"{it.structuralCategory}\", \"exactChiral\": {(it.isExactChiral ? "true" : "false")}, \"symOrder\": {it.properSymmetryOrder}, \"turns\": {it.directionChanges}, \"maxBranchDegree\": {it.maxBranchDegree}, \"maxSegmentLen\": {it.maxSegmentLength}, \"meshCorrespondence\": {(it.meshCorrespondencePassed ? "true" : "false")}, \"acceptableBaseline\": {it.acceptablePosesBaseline}, \"acceptableRecommended\": {it.acceptablePosesRecommended}, \"totalPoses\": {it.totalEvaluatedPoses}, \"meanMinVisRecommended\": {it.meanMinCubeVisibilityRecommended.ToString("F4", inv)} }}{comma}");
            }
            sb.AppendLine("  ]");
            sb.AppendLine("}");
            File.WriteAllText(AuditJsonPath, sb.ToString(), Encoding.UTF8);
        }

        private static void EnsureFolder(string assetPath)
        {
            if (AssetDatabase.IsValidFolder(assetPath)) return;
            string parent = Path.GetDirectoryName(assetPath).Replace("\\", "/");
            string name = Path.GetFileName(assetPath);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
                EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, name);
        }
    }
}
