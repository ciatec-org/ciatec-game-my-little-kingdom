using System;
using System.Collections.Generic;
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
    /// Reproducible offline pipeline for E4 — Scalable Shepard-Metzler Stimulus Bank.
    ///
    /// Guarantees:
    /// - Deterministic generation from fixed seed (20260401) and exact 24-rotation cubic canonicalization.
    /// - Exact discrete verification: 6-connected acyclic tree polycubes (maxBranchDegree <= 3),
    ///   3D span, exact chirality, properSymmetryOrder == 1, zero rotational/translated/mirror-pair duplicates.
    /// - Exact numerical mesh-to-lattice verification (dev <= 0.002, strictly outward CW normals).
    /// - Transparent multi-feature provisional complexity classification (5 levels, preserving raw descriptors).
    /// - Independent angular dimension preserving approved protocol (X/Y/Z x 45, 90, 135, 180, 225 deg)
    ///   with explicit SO(3) geodesic & effective disparity tracking.
    /// - Symmetric matched-pair perceptual screening under approved E3 camera (elevated_ortho_26_-34_0).
    /// - Stratified 80/20 TRAIN vs HELDOUT_ASSESSMENT partition.
    /// - Persists actual Unity meshes, prefabs, ScriptableObject bank, and machine-readable JSON reports.
    /// </summary>
    public static class ShepardMetzlerBankBuilder
    {
        public const int DefaultGenerationSeed = 20260401;
        public const int TargetIdentityCount = 260;

        private const string E4Root = "Assets/Data/StimulusBank";
        private const string MeshDir = E4Root + "/Meshes";
        private const string PrefabDir = E4Root + "/Prefabs";
        private const string DataDir = E4Root + "/Data";
        private const string BankAssetPath = DataDir + "/ShepardMetzlerStimulusBank.asset";
        private const string BankJsonPath = DataDir + "/stimulus-bank-v1.json";
        private const string AuditJsonPath = "Documentation/E4-StimulusBank-Audit.json";
        private const string E3RefinedMatPath = "Assets/Materials/Stimuli/Mat_E3_SlateBlueRefined.mat";

        private static readonly Vector3Int[] Dirs6 =
        {
            Vector3Int.right, Vector3Int.left,
            Vector3Int.up, Vector3Int.down,
            new Vector3Int(0, 0, 1), new Vector3Int(0, 0, -1)
        };

        private static readonly Vector3[] ApprovedAxes = { Vector3.right, Vector3.up, Vector3.forward };
        private static readonly string[] ApprovedAxisLabels = { "X", "Y", "Z" };
        private static readonly float[] ApprovedNominalAngles = { 45f, 90f, 135f, 180f, 225f };
        private static readonly Vector3[] RefPresets =
        {
            Vector3.zero,
            new Vector3(0f, 90f, 0f),
            new Vector3(90f, 0f, 0f),
            new Vector3(0f, 0f, 90f)
        };

        private static readonly int[][,] ProperRotations24 = Build24ProperRotations();

        private sealed class CandidateShape
        {
            public Vector3Int[] canonicalCells;
            public string canonicalSig;
            public string mirrorCanonicalSig;
            public string mirrorPairKey;
            public string stimulusId;
            public string mirrorPairId;
            public int cubeCount;
            public int properSymmetryOrder;
            public Vector2Int[] adjacencyEdges;
            public int[] degreeSequence;
            public int branchCount;
            public int maxBranchDegree;
            public bool isLinearChain;
            public bool directionChangeCountDefined;
            public int directionChangeCount;
            public int elbowAndJunctionCount;
            public int[] segmentLengths;
            public int ex, ey, ez;
            public int exposedFaceCount;
            public CompactnessMetrics compactness;
            public float provisionalScore;
            public int provisionalLevel;
            public string provisionalTag;
            public float framingRadius;
            public float r0MinVis;
            public string partition;
        }

        [MenuItem("Meu Pequeno Reino/Experimental/Gerar Banco de Estímulos E4 (~260 Identidades)")]
        public static void Run()
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            try
            {
                EnsureFolder("Assets/Experimental/StimulusRedesign", "E4");
                EnsureFolder(E4Root, "Meshes");
                EnsureFolder(E4Root, "Prefabs");
                EnsureFolder(E4Root, "Data");

                var approvedMat = AssetDatabase.LoadAssetAtPath<Material>(E3RefinedMatPath);
                if (approvedMat == null)
                    throw new InvalidOperationException("Approved E3 material missing at " + E3RefinedMatPath);

                var camCfg = StimulusCameraConfig.ElevatedOrtho;

                // -----------------------------------------------------------------
                // 1. EXACT COMBINATORIAL CENSUS (N=4..6) + DETERMINISTIC EXPANSION (N=7..8)
                // -----------------------------------------------------------------
                var rng = new System.Random(DefaultGenerationSeed);

                var trees4 = EnumerateAllAcyclicTreesUpTo(4, maxBranchDegree: 3);
                var chiral4 = FilterChiralMirrorPairs(trees4, allowSymmetric: true);
                int chiral4Sym1 = chiral4.Count(c => c.properSymmetryOrder == 1);
                Debug.Log($"[E4Census] N=4 acyclic chiral mirror-pairs={chiral4.Count} (sym==1: {chiral4Sym1}, sym>1: {chiral4.Count - chiral4Sym1}) -> excluded to keep sym==1 bank pure.");

                var trees5 = ExpandOneStepExact(trees4, maxBranchDegree: 3);
                var chiral5 = FilterChiralMirrorPairs(trees5, allowSymmetric: false);
                Debug.Log($"[E4Census] N=5 exact acyclic chiral sym==1 mirror-pairs={chiral5.Count}");

                var trees6 = ExpandOneStepExact(trees5, maxBranchDegree: 3);
                var chiral6 = FilterChiralMirrorPairs(trees6, allowSymmetric: false);
                Debug.Log($"[E4Census] N=6 exact acyclic chiral sym==1 mirror-pairs={chiral6.Count}");

                // Deterministically expand N=6 -> N=7 and N=7 -> N=8 with broad structural diversity
                var pool7 = ExpandSampledUniqueMirrorPairs(trees6, maxBranchDegree: 3, targetPool: 420, rng);
                Debug.Log($"[E4Census] N=7 sampled unique chiral sym==1 mirror-pairs={pool7.Count}");

                var pool8 = ExpandSampledUniqueMirrorPairs(pool7.Select(p => p.canonicalCells).ToList(), maxBranchDegree: 3, targetPool: 520, rng);
                Debug.Log($"[E4Census] N=8 sampled unique chiral sym==1 mirror-pairs={pool8.Count}");

                // Combine full candidate pool and compute raw descriptors + multi-feature provisional complexity
                var allCandidates = new List<CandidateShape>();
                allCandidates.AddRange(chiral5);
                allCandidates.AddRange(chiral6);
                allCandidates.AddRange(pool7);
                allCandidates.AddRange(pool8);

                // Deduplicate globally across all sizes just as an extra safety invariant
                var seenMirrorKeys = new HashSet<string>(StringComparer.Ordinal);
                var uniquePool = new List<CandidateShape>(allCandidates.Count);
                foreach (var c in allCandidates)
                {
                    if (seenMirrorKeys.Add(c.mirrorPairKey))
                    {
                        ComputeDescriptorsAndComplexity(c);
                        c.framingRadius = ShepardMetzlerPerceptualAuditor.ComputeFramingRadius(c.canonicalCells);
                        // Fast R0 reference readability pre-score to avoid naturally self-occluding tangled shapes
                        var r0 = ShepardMetzlerPerceptualAuditor.AuditOrientation(c.canonicalCells, false, camCfg, Quaternion.identity, Vector3.up, 0f, c.framingRadius);
                        c.r0MinVis = r0.fullyHiddenCubes == 0 ? r0.minCubeVisibleRatio : -1f;
                        uniquePool.Add(c);
                    }
                }

                // -----------------------------------------------------------------
                // 2. STRATIFIED SELECTION OF DIVERSE, READABLE GEOMETRIC IDENTITIES
                //    (Oversample slightly so pruning any 0-usable-pair shapes leaves ~260 100%-usable IDs)
                // -----------------------------------------------------------------
                var selected = SelectStratifiedDiverseBank(uniquePool, TargetIdentityCount + 12, rng);

                // Sort deterministically by (complexityLevel, cubeCount, stimulusId)
                selected = selected
                    .OrderBy(c => c.provisionalLevel)
                    .ThenBy(c => c.cubeCount)
                    .ThenBy(c => c.stimulusId, StringComparer.Ordinal)
                    .ToList();

                Debug.Log($"[E4Selection] Selected {selected.Count} unique geometric identities across 5 complexity levels ({sw.Elapsed.TotalSeconds:F1}s).");

                // -----------------------------------------------------------------
                // 3. EXACT DISCRETE AUDIT + SYMMETRIC MATCHED-PAIR PERCEPTUAL SCREENING
                // -----------------------------------------------------------------
                var usableConfigs = new List<TrialPresentationConfig>(selected.Count * 28);
                var rejectedSamples = new List<TrialPresentationConfig>(selected.Count * 2);
                var rejectionTallies = new Dictionary<string, (int total, int match, int nonMatch)>(StringComparer.Ordinal);

                int totalEvalSingle = 0;
                int totalAccSingle = 0;
                int totalRejSingle = 0;
                int usableMatchedPairs = 0;

                float sumMatchMinVis = 0f, sumNonMatchMinVis = 0f;
                float sumMatchOverlap = 0f, sumNonMatchOverlap = 0f;
                float sumMatchIoU = 0f, sumNonMatchIoU = 0f;

                var identityMatchedPairCounts = new int[selected.Count];

                for (int idx = 0; idx < selected.Count; idx++)
                {
                    var shape = selected[idx];

                    // Re-verify exact discrete contract via ShepardMetzlerPerceptualAuditor
                    var dRep = ShepardMetzlerPerceptualAuditor.AuditDiscreteGeometry(shape.canonicalCells);
                    if (!dRep.isSixConnected || !dRep.spansAllThreeAxes || !dRep.isExactChiral ||
                        !dRep.isExactMatchRotationallyEquivalent || !dRep.isExactNonMatchRotationallyNonEquivalent ||
                        dRep.properSymmetryOrder != 1)
                    {
                        throw new InvalidOperationException($"Exact discrete verification failed for {shape.stimulusId}");
                    }

                    // Cache reference audits for all 4 neutral cubic-grid presets
                    var refAudits = new ShepardMetzlerPerceptualAuditor.OrientationAuditReport[RefPresets.Length];
                    for (int rp = 0; rp < RefPresets.Length; rp++)
                    {
                        refAudits[rp] = ShepardMetzlerPerceptualAuditor.AuditOrientation(
                            shape.canonicalCells, false, camCfg, Quaternion.Euler(RefPresets[rp]),
                            Vector3.up, 0f, shape.framingRadius);
                    }

                    int rejectedSamplesForThisItem = 0;

                    for (int ai = 0; ai < ApprovedAxes.Length; ai++)
                    {
                        Vector3 axis = ApprovedAxes[ai];
                        string axisLabel = ApprovedAxisLabels[ai];

                        for (int gi = 0; gi < ApprovedNominalAngles.Length; gi++)
                        {
                            float nomAngle = ApprovedNominalAngles[gi];
                            Quaternion relRot = Quaternion.AngleAxis(nomAngle, axis);
                            float geoAngle = Quaternion.Angle(Quaternion.identity, relRot);
                            float effAngle = ShepardMetzlerPerceptualAuditor.ComputeEffectiveDisparityDeg(shape.canonicalCells, axis, nomAngle);

                            bool foundMatchedPair = false;

                            for (int rp = 0; rp < RefPresets.Length; rp++)
                            {
                                Quaternion initQ = Quaternion.Euler(RefPresets[rp]);
                                var refA = refAudits[rp];
                                var matchA = ShepardMetzlerPerceptualAuditor.AuditOrientation(
                                    shape.canonicalCells, false, camCfg, initQ, axis, nomAngle, shape.framingRadius);
                                var nonMatchA = ShepardMetzlerPerceptualAuditor.AuditOrientation(
                                    shape.canonicalCells, true, camCfg, initQ, axis, nomAngle, shape.framingRadius);

                                bool refOk = refA.IsAcceptableProvisional;
                                bool matchOk = refOk && matchA.IsAcceptableProvisional;
                                bool nonMatchOk = refOk && nonMatchA.IsAcceptableProvisional;
                                bool pairOk = matchOk && nonMatchOk;

                                totalEvalSingle += 2;
                                if (matchOk) totalAccSingle++; else { totalRejSingle++; TallyRejection(rejectionTallies, BuildRejectionCode(refA, matchA), isMirrored: false); }
                                if (nonMatchOk) totalAccSingle++; else { totalRejSingle++; TallyRejection(rejectionTallies, BuildRejectionCode(refA, nonMatchA), isMirrored: true); }

                                var matchCfg = BuildPresentationConfig(shape, false, rp, axisLabel, axis, nomAngle, geoAngle, effAngle, relRot, camCfg.id, matchOk, pairOk, refA, matchA);
                                var nonMatchCfg = BuildPresentationConfig(shape, true, rp, axisLabel, axis, nomAngle, geoAngle, effAngle, relRot, camCfg.id, nonMatchOk, pairOk, refA, nonMatchA);

                                if (pairOk)
                                {
                                    usableConfigs.Add(matchCfg);
                                    usableConfigs.Add(nonMatchCfg);
                                    usableMatchedPairs++;
                                    identityMatchedPairCounts[idx]++;

                                    sumMatchMinVis += matchA.minCubeVisibleRatio;
                                    sumNonMatchMinVis += nonMatchA.minCubeVisibleRatio;
                                    sumMatchOverlap += matchA.projectedOverlapRatio;
                                    sumNonMatchOverlap += nonMatchA.projectedOverlapRatio;
                                    sumMatchIoU += matchA.mirrorSilhouetteIoU;
                                    sumNonMatchIoU += nonMatchA.mirrorSilhouetteIoU;

                                    foundMatchedPair = true;
                                    break;
                                }
                                else if (rejectedSamplesForThisItem < 2 && rp == 0)
                                {
                                    if (!matchOk && rejectedSamplesForThisItem < 2)
                                    {
                                        rejectedSamples.Add(matchCfg);
                                        rejectedSamplesForThisItem++;
                                    }
                                    if (!nonMatchOk && rejectedSamplesForThisItem < 2)
                                    {
                                        rejectedSamples.Add(nonMatchCfg);
                                        rejectedSamplesForThisItem++;
                                    }
                                }
                            }

                            if (!foundMatchedPair && rejectedSamplesForThisItem < 2)
                            {
                                // Ensure at least one rejected sample recorded if R0 somehow differed
                                var refA0 = refAudits[0];
                                var mA0 = ShepardMetzlerPerceptualAuditor.AuditOrientation(shape.canonicalCells, false, camCfg, Quaternion.identity, axis, nomAngle, shape.framingRadius);
                                rejectedSamples.Add(BuildPresentationConfig(shape, false, 0, axisLabel, axis, nomAngle, geoAngle, effAngle, relRot, camCfg.id, false, false, refA0, mA0));
                                rejectedSamplesForThisItem++;
                            }
                        }
                    }
                }

                // Prune any identity that yielded 0 usable matched pairs under strict screening,
                // guaranteeing every retained identity in the bank contributes >= 1 usable matched pair.
                var retainedIndices = new List<int>(selected.Count);
                int prunedZeroUsable = 0;
                for (int i = 0; i < selected.Count; i++)
                {
                    if (identityMatchedPairCounts[i] > 0) retainedIndices.Add(i);
                    else prunedZeroUsable++;
                }
                if (prunedZeroUsable > 0)
                {
                    var retainedIds = new HashSet<string>(retainedIndices.Select(i => selected[i].stimulusId), StringComparer.Ordinal);
                    selected = retainedIndices.Select(i => selected[i]).ToList();
                    identityMatchedPairCounts = retainedIndices.Select(i => identityMatchedPairCounts[i]).ToArray();
                    usableConfigs = usableConfigs.Where(c => retainedIds.Contains(c.stimulusId)).ToList();
                    rejectedSamples = rejectedSamples.Where(c => retainedIds.Contains(c.stimulusId)).ToList();
                    Debug.Log($"[E4Screening] Pruned {prunedZeroUsable} zero-usable-pair geometries -> retained {selected.Count} 100%-usable geometric identities.");
                }

                // Assign deterministic 80/20 TRAIN vs HELDOUT_ASSESSMENT stratified by complexity level on final retained set
                AssignStratifiedPartitions(selected, rng);
                var partitionLookup = selected.ToDictionary(s => s.stimulusId, s => s.partition, StringComparer.Ordinal);
                for (int i = 0; i < usableConfigs.Count; i++)
                {
                    var cfg = usableConfigs[i];
                    cfg.datasetPartition = partitionLookup[cfg.stimulusId];
                    usableConfigs[i] = cfg;
                }
                for (int i = 0; i < rejectedSamples.Count; i++)
                {
                    var cfg = rejectedSamples[i];
                    if (partitionLookup.TryGetValue(cfg.stimulusId, out string part))
                    {
                        cfg.datasetPartition = part;
                        rejectedSamples[i] = cfg;
                    }
                }

                Debug.Log($"[E4Screening] Evaluated={totalEvalSingle}, SingleAccepted={totalAccSingle}, SingleRejected={totalRejSingle}, UsableMatchedPairs={usableMatchedPairs} (MATCH={usableMatchedPairs}, NON_MATCH={usableMatchedPairs}) ({sw.Elapsed.TotalSeconds:F1}s).");

                // -----------------------------------------------------------------
                // 4. PERSIST ACTUAL UNITY MESHES, PREFABS, BANK ASSET & METADATA
                // -----------------------------------------------------------------
                CleanStaleAssetsInFolder(MeshDir, selected.SelectMany(s => new[] { s.stimulusId + "_Ref.asset", s.stimulusId + "_Mir.asset" }));
                CleanStaleAssetsInFolder(PrefabDir, selected.Select(s => s.stimulusId + ".prefab"));

                var identityRecords = new GeometricIdentityRecord[selected.Count];
                var empiricalSlots = new EmpiricalItemEstimate[selected.Count];

                AssetDatabase.StartAssetEditing();
                try
                {
                    for (int i = 0; i < selected.Count; i++)
                    {
                        var s = selected[i];
                        Mesh refMesh = BakePolycubeMesh(s.canonicalCells, s.stimulusId + "_Ref");
                        Mesh mirMesh = BakePolycubeMesh(MirrorGridX(s.canonicalCells), s.stimulusId + "_Mir");

                        string refPath = $"{MeshDir}/{s.stimulusId}_Ref.asset";
                        string mirPath = $"{MeshDir}/{s.stimulusId}_Mir.asset";
                        Mesh savedRef = SaveOrReplaceMesh(refMesh, refPath);
                        Mesh savedMir = SaveOrReplaceMesh(mirMesh, mirPath);

                        var meshCorr = ShepardMetzlerPerceptualAuditor.VerifyMeshMatchesDiscreteCells(s.canonicalCells, savedRef, savedMir);
                        if (!meshCorr.passed)
                            throw new InvalidOperationException($"Mesh-to-lattice check failed for {s.stimulusId} (dev={meshCorr.maxVertexDeviationFromLattice:F5}, outward={meshCorr.allNormalsOutward})");

                        GameObject savedPrefab = SaveOrReplacePrefab(s.stimulusId, savedRef, approvedMat, $"{PrefabDir}/{s.stimulusId}.prefab");

                        identityRecords[i] = new GeometricIdentityRecord
                        {
                            stimulusId = s.stimulusId,
                            stimulusFamily = "simplified_shepard_metzler",
                            catalogVersion = ShepardMetzlerStimulusBank.CurrentCatalogVersion,
                            generationSeed = DefaultGenerationSeed,
                            datasetPartition = s.partition,
                            canonicalGeometry = s.canonicalCells,
                            canonicalSignature = s.canonicalSig,
                            mirrorCanonicalSignature = s.mirrorCanonicalSig,
                            mirrorPairId = s.mirrorPairId,
                            cubeCount = s.cubeCount,
                            adjacencyEdges = s.adjacencyEdges,
                            degreeSequence = s.degreeSequence,
                            branchCount = s.branchCount,
                            maxBranchDegree = s.maxBranchDegree,
                            isLinearChain = s.isLinearChain,
                            directionChangeCountDefined = s.directionChangeCountDefined,
                            directionChangeCount = s.directionChangeCount,
                            elbowAndJunctionCount = s.elbowAndJunctionCount,
                            segmentLengthDistribution = s.segmentLengths,
                            spatialExtentX = s.ex,
                            spatialExtentY = s.ey,
                            spatialExtentZ = s.ez,
                            exposedFaceCount = s.exposedFaceCount,
                            compactness = s.compactness,
                            properSymmetryOrder = s.properSymmetryOrder,
                            symmetryGroupLabel = s.properSymmetryOrder == 1 ? "C1" : $"Order{s.properSymmetryOrder}",
                            geometryValidationStatus = "EXACT_CHIRAL_VERIFIED",
                            provisionalComplexityLevel = s.provisionalLevel,
                            provisionalComplexityScore = s.provisionalScore,
                            provisionalComplexityTag = s.provisionalTag,
                            referenceMesh = savedRef,
                            mirroredMesh = savedMir,
                            prefab = savedPrefab,
                            framingRadius = s.framingRadius,
                            meshCorrespondencePassed = meshCorr.passed,
                            maxMeshVertexDeviation = meshCorr.maxVertexDeviationFromLattice,
                            usableMatchedPairCount = identityMatchedPairCounts[i],
                            usableTotalConfigCount = identityMatchedPairCounts[i] * 2
                        };

                        empiricalSlots[i] = new EmpiricalItemEstimate
                        {
                            stimulusId = s.stimulusId,
                            calibrationStatus = "UNCALIBRATED_AWAITING_EMPIRICAL_DATA",
                            sampleSizeN = 0,
                            empiricalAccuracyRate = -1f,
                            empiricalMedianRtMs = -1f,
                            irtDifficultyB = 0f,
                            irtDiscriminationA = 1f,
                            calibrationVersion = ""
                        };
                    }
                }
                finally
                {
                    AssetDatabase.StopAssetEditing();
                }

                // Force synchronous import so all newly created meshes & prefabs resolve persistent GUIDs before wiring into the bank
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                for (int i = 0; i < identityRecords.Length; i++)
                {
                    string sid = identityRecords[i].stimulusId;
                    identityRecords[i].referenceMesh = AssetDatabase.LoadAssetAtPath<Mesh>($"{MeshDir}/{sid}_Ref.asset");
                    identityRecords[i].mirroredMesh = AssetDatabase.LoadAssetAtPath<Mesh>($"{MeshDir}/{sid}_Mir.asset");
                    identityRecords[i].prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabDir}/{sid}.prefab");
                    if (identityRecords[i].referenceMesh == null || identityRecords[i].mirroredMesh == null || identityRecords[i].prefab == null)
                        throw new InvalidOperationException($"Persistent asset link failed to resolve after import for {sid}!");
                }

                // Compute coverage summary
                var complexitySummaries = BuildComplexitySummaries(identityRecords, usableConfigs);
                var rejBreakdown = rejectionTallies
                    .OrderByDescending(kv => kv.Value.total)
                    .Select(kv => new RejectionReasonCount
                    {
                        reason = kv.Key,
                        totalCount = kv.Value.total,
                        matchCount = kv.Value.match,
                        nonMatchCount = kv.Value.nonMatch
                    })
                    .ToArray();

                float pairDenom = Mathf.Max(1, usableMatchedPairs);
                var coverage = new BankCoverageSummary
                {
                    uniqueGeometricIdentities = identityRecords.Length,
                    mirroredCounterparts = identityRecords.Length,
                    trainIdentities = identityRecords.Count(r => r.datasetPartition == "TRAIN"),
                    heldoutIdentities = identityRecords.Count(r => r.datasetPartition == "HELDOUT_ASSESSMENT"),
                    totalEvaluatedConfigurations = totalEvalSingle,
                    totalAcceptedSingleConfigurations = totalAccSingle,
                    totalRejectedSingleConfigurations = totalRejSingle,
                    usableMatchedPairCount = usableMatchedPairs,
                    usableMatchTrials = usableMatchedPairs,
                    usableNonMatchTrials = usableMatchedPairs,
                    matchMeanMinCubeVis = sumMatchMinVis / pairDenom,
                    nonMatchMeanMinCubeVis = sumNonMatchMinVis / pairDenom,
                    matchMeanOverlap = sumMatchOverlap / pairDenom,
                    nonMatchMeanOverlap = sumNonMatchOverlap / pairDenom,
                    matchMeanMirrorIoU = sumMatchIoU / pairDenom,
                    nonMatchMeanMirrorIoU = sumNonMatchIoU / pairDenom,
                    complexitySummaries = complexitySummaries,
                    rejectionBreakdown = rejBreakdown
                };

                // Save master ScriptableObject bank
                var bank = AssetDatabase.LoadAssetAtPath<ShepardMetzlerStimulusBank>(BankAssetPath);
                if (bank == null)
                {
                    bank = ScriptableObject.CreateInstance<ShepardMetzlerStimulusBank>();
                    AssetDatabase.CreateAsset(bank, BankAssetPath);
                }
                bank.catalogVersion = ShepardMetzlerStimulusBank.CurrentCatalogVersion;
                bank.generationSeed = DefaultGenerationSeed;
                bank.stimulusFamily = "simplified_shepard_metzler";
                bank.approvedSlateBlueMaterial = approvedMat;
                bank.standardizedCamera = camCfg;
                bank.identities = identityRecords;
                bank.usableConfigurations = usableConfigs.ToArray();
                bank.rejectedSampleConfigurations = rejectedSamples.ToArray();
                bank.empiricalEstimates = empiricalSlots;
                bank.coverageSummary = coverage;
                EditorUtility.SetDirty(bank);

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

                // -----------------------------------------------------------------
                // 5. EXPORT MACHINE-READABLE JSON BANK & COVERAGE/AUDIT MATRICES
                // -----------------------------------------------------------------
                ExportBankJson(bank, BankJsonPath);
                ExportAuditAndCoverageJson(bank, chiral4.Count, chiral5.Count, chiral6.Count, pool7.Count, pool8.Count, AuditJsonPath);

                // Summary logs
                Debug.Log($"[E4Summary] SUCCESS in {sw.Elapsed.TotalSeconds:F1}s! Identities={coverage.uniqueGeometricIdentities} (TRAIN={coverage.trainIdentities}, HELDOUT={coverage.heldoutIdentities}), Mirrored={coverage.mirroredCounterparts}, EvalConfigs={coverage.totalEvaluatedConfigurations}, SingleAcc={coverage.totalAcceptedSingleConfigurations}, SingleRej={coverage.totalRejectedSingleConfigurations}, UsableMatchedPairs={coverage.usableMatchedPairCount} (MATCH={coverage.usableMatchTrials}, NON_MATCH={coverage.usableNonMatchTrials})");
                foreach (var cs in coverage.complexitySummaries)
                    Debug.Log($"[E4Level] L{cs.level} ({cs.tag}) :: ids={cs.identityCount} (train={cs.trainIdentityCount}, heldout={cs.heldoutIdentityCount}), meanCubes={cs.meanCubeCount:F2}, meanBranches={cs.meanBranchCount:F2}, usableMATCH={cs.usableMatchConfigs}, usableNON_MATCH={cs.usableNonMatchConfigs}");
                Debug.Log($"[E4Parity] MinVis(M={coverage.matchMeanMinCubeVis:F4}, NM={coverage.nonMatchMeanMinCubeVis:F4}) | Overlap(M={coverage.matchMeanOverlap:F4}, NM={coverage.nonMatchMeanOverlap:F4}) | MirIoU(M={coverage.matchMeanMirrorIoU:F4}, NM={coverage.nonMatchMeanMirrorIoU:F4})");
                foreach (var rr in coverage.rejectionBreakdown.Take(8))
                    Debug.Log($"[E4Rejection] {rr.reason} :: total={rr.totalCount} (MATCH={rr.matchCount}, NON_MATCH={rr.nonMatchCount})");
            }
            catch (Exception ex)
            {
                Debug.LogError("[ShepardMetzlerBankBuilder] FAILED: " + ex);
                if (Application.isBatchMode) EditorApplication.Exit(1);
            }
        }

        // =========================================================================
        // EXACT TREE ENUMERATION & DETERMINISTIC EXPANSION
        // =========================================================================

        private static List<Vector3Int[]> EnumerateAllAcyclicTreesUpTo(int targetSize, int maxBranchDegree)
        {
            var current = new List<Vector3Int[]> { new[] { Vector3Int.zero } };
            for (int size = 2; size <= targetSize; size++)
                current = ExpandOneStepExact(current, maxBranchDegree);
            return current;
        }

        private static List<Vector3Int[]> ExpandOneStepExact(List<Vector3Int[]> prev, int maxBranchDegree)
        {
            var seenCanon = new HashSet<string>(StringComparer.Ordinal);
            var next = new List<Vector3Int[]>();

            foreach (var cells in prev)
            {
                var occ = new HashSet<Vector3Int>(cells);
                var deg = new int[cells.Length];
                for (int i = 0; i < cells.Length; i++)
                {
                    int d = 0;
                    for (int k = 0; k < 6; k++)
                        if (occ.Contains(cells[i] + Dirs6[k])) d++;
                    deg[i] = d;
                }

                for (int i = 0; i < cells.Length; i++)
                {
                    if (deg[i] >= maxBranchDegree) continue;
                    for (int k = 0; k < 6; k++)
                    {
                        Vector3Int cand = cells[i] + Dirs6[k];
                        if (occ.Contains(cand)) continue;
                        // Acyclic tree constraint: cand must touch ONLY cells[i] (exactly 1 occupied neighbor!)
                        int touches = 0;
                        for (int m = 0; m < 6; m++)
                            if (occ.Contains(cand + Dirs6[m])) touches++;
                        if (touches != 1) continue;

                        var extended = new Vector3Int[cells.Length + 1];
                        Array.Copy(cells, extended, cells.Length);
                        extended[cells.Length] = cand;

                        var canon = Canonicalize24(extended, out string sig);
                        if (seenCanon.Add(sig))
                            next.Add(canon);
                    }
                }
            }
            return next;
        }

        private static List<CandidateShape> FilterChiralMirrorPairs(List<Vector3Int[]> shapes, bool allowSymmetric)
        {
            var seenPairs = new HashSet<string>(StringComparer.Ordinal);
            var list = new List<CandidateShape>();

            foreach (var raw in shapes)
            {
                if (!SpansAllThreeAxes(raw)) continue;
                var canon = Canonicalize24(raw, out string sig);
                var mirCanon = Canonicalize24(MirrorGridX(canon), out string mirSig);
                if (sig == mirSig) continue; // Achiral!

                string pairKey = string.CompareOrdinal(sig, mirSig) <= 0 ? (sig + "|" + mirSig) : (mirSig + "|" + sig);
                if (!seenPairs.Add(pairKey)) continue; // Duplicate mirror-pair!

                int sym = CountProperSymmetries24(canon);
                if (!allowSymmetric && sym != 1) continue;

                // Always keep the lexicographically smaller member of the mirror pair as canonical identity
                Vector3Int[] chosen = string.CompareOrdinal(sig, mirSig) <= 0 ? canon : mirCanon;
                string chosenSig = string.CompareOrdinal(sig, mirSig) <= 0 ? sig : mirSig;
                string otherSig = string.CompareOrdinal(sig, mirSig) <= 0 ? mirSig : sig;

                list.Add(new CandidateShape
                {
                    canonicalCells = chosen,
                    canonicalSig = chosenSig,
                    mirrorCanonicalSig = otherSig,
                    mirrorPairKey = pairKey,
                    cubeCount = chosen.Length,
                    properSymmetryOrder = sym,
                    stimulusId = $"SM_C{chosen.Length:00}_{Fnv1aHex6(chosenSig)}",
                    mirrorPairId = $"MP_C{chosen.Length:00}_{Fnv1aHex6(pairKey)}"
                });
            }
            return list;
        }

        private static List<CandidateShape> ExpandSampledUniqueMirrorPairs(List<Vector3Int[]> parents, int maxBranchDegree, int targetPool, System.Random rng)
        {
            // Deterministically shuffle parents and expand without duplicate mirror pairs
            var shuffled = parents.ToList();
            for (int i = shuffled.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                var tmp = shuffled[i]; shuffled[i] = shuffled[j]; shuffled[j] = tmp;
            }

            var seenPairs = new HashSet<string>(StringComparer.Ordinal);
            var result = new List<CandidateShape>(targetPool);

            foreach (var cells in shuffled)
            {
                var occ = new HashSet<Vector3Int>(cells);
                var attachments = new List<Vector3Int>();

                for (int i = 0; i < cells.Length; i++)
                {
                    int d = 0;
                    for (int k = 0; k < 6; k++)
                        if (occ.Contains(cells[i] + Dirs6[k])) d++;
                    if (d >= maxBranchDegree) continue;

                    for (int k = 0; k < 6; k++)
                    {
                        Vector3Int cand = cells[i] + Dirs6[k];
                        if (occ.Contains(cand)) continue;
                        int touches = 0;
                        for (int m = 0; m < 6; m++)
                            if (occ.Contains(cand + Dirs6[m])) touches++;
                        if (touches == 1) attachments.Add(cand);
                    }
                }

                // Shuffle candidate attachments per parent so both chains & branched geometries are well explored
                for (int i = attachments.Count - 1; i > 0; i--)
                {
                    int j = rng.Next(i + 1);
                    var tmp = attachments[i]; attachments[i] = attachments[j]; attachments[j] = tmp;
                }

                int takenFromParent = 0;
                foreach (var att in attachments)
                {
                    var ext = new Vector3Int[cells.Length + 1];
                    Array.Copy(cells, ext, cells.Length);
                    ext[cells.Length] = att;

                    if (!SpansAllThreeAxes(ext)) continue;
                    var canon = Canonicalize24(ext, out string sig);
                    var mirCanon = Canonicalize24(MirrorGridX(canon), out string mirSig);
                    if (sig == mirSig) continue;

                    string pairKey = string.CompareOrdinal(sig, mirSig) <= 0 ? (sig + "|" + mirSig) : (mirSig + "|" + sig);
                    if (!seenPairs.Add(pairKey)) continue;

                    if (CountProperSymmetries24(canon) != 1) continue;

                    Vector3Int[] chosen = string.CompareOrdinal(sig, mirSig) <= 0 ? canon : mirCanon;
                    string chosenSig = string.CompareOrdinal(sig, mirSig) <= 0 ? sig : mirSig;
                    string otherSig = string.CompareOrdinal(sig, mirSig) <= 0 ? mirSig : sig;

                    result.Add(new CandidateShape
                    {
                        canonicalCells = chosen,
                        canonicalSig = chosenSig,
                        mirrorCanonicalSig = otherSig,
                        mirrorPairKey = pairKey,
                        cubeCount = chosen.Length,
                        properSymmetryOrder = 1,
                        stimulusId = $"SM_C{chosen.Length:00}_{Fnv1aHex6(chosenSig)}",
                        mirrorPairId = $"MP_C{chosen.Length:00}_{Fnv1aHex6(pairKey)}"
                    });

                    takenFromParent++;
                    if (result.Count >= targetPool)
                        return result;
                    if (takenFromParent >= 4)
                        break;
                }
            }
            return result;
        }

        // =========================================================================
        // STRUCTURAL DESCRIPTORS & MULTI-FEATURE PROVISIONAL COMPLEXITY (SECTION 5 & 6)
        // =========================================================================

        private static void ComputeDescriptorsAndComplexity(CandidateShape s)
        {
            var cells = s.canonicalCells;
            int n = cells.Length;
            var indexMap = new Dictionary<Vector3Int, int>(n);
            for (int i = 0; i < n; i++) indexMap[cells[i]] = i;

            // Adjacency graph (exact undirected edges over canonical indices)
            var edges = new List<Vector2Int>();
            var degrees = new int[n];
            for (int i = 0; i < n; i++)
            {
                for (int k = 0; k < 6; k++)
                {
                    if (indexMap.TryGetValue(cells[i] + Dirs6[k], out int j))
                    {
                        degrees[i]++;
                        if (i < j) edges.Add(new Vector2Int(i, j));
                    }
                }
            }

            s.adjacencyEdges = edges.ToArray();
            s.degreeSequence = degrees.OrderByDescending(d => d).ToArray();
            s.branchCount = degrees.Count(d => d >= 3);
            s.maxBranchDegree = degrees.Max();
            s.isLinearChain = s.branchCount == 0 && edges.Count == n - 1;
            s.exposedFaceCount = 6 * n - 2 * edges.Count;

            // Elbows & junctions (well-defined for all trees) + exact directionChangeCount ONLY for linear chains
            int elbowsOrJunctions = 0;
            for (int i = 0; i < n; i++)
            {
                var nbrs = new List<Vector3Int>();
                for (int k = 0; k < 6; k++)
                    if (indexMap.ContainsKey(cells[i] + Dirs6[k])) nbrs.Add(Dirs6[k]);
                if (nbrs.Count == 2 && nbrs[0] + nbrs[1] != Vector3Int.zero)
                    elbowsOrJunctions++;
                else if (nbrs.Count >= 3)
                    elbowsOrJunctions++;
            }
            s.elbowAndJunctionCount = elbowsOrJunctions;
            s.directionChangeCountDefined = s.isLinearChain;
            s.directionChangeCount = s.isLinearChain ? elbowsOrJunctions : -1;

            // Maximal axial segment length distribution along X, Y, Z (length >= 2 runs)
            var segs = new List<int>();
            Vector3Int[] posAxes = { Vector3Int.right, Vector3Int.up, new Vector3Int(0, 0, 1) };
            foreach (var c in cells)
            {
                foreach (var ax in posAxes)
                {
                    if (indexMap.ContainsKey(c - ax)) continue;
                    int len = 1;
                    var cur = c + ax;
                    while (indexMap.ContainsKey(cur)) { len++; cur += ax; }
                    if (len >= 2) segs.Add(len);
                }
            }
            if (segs.Count == 0) segs.Add(1);
            s.segmentLengths = segs.OrderByDescending(l => l).ToArray();

            // Spatial extent & compactness metrics
            Vector3Int min = cells[0], max = cells[0];
            Vector3 centroid = Vector3.zero;
            for (int i = 0; i < n; i++)
            {
                min = Vector3Int.Min(min, cells[i]);
                max = Vector3Int.Max(max, cells[i]);
                centroid += (Vector3)cells[i];
            }
            centroid /= n;
            s.ex = max.x - min.x + 1;
            s.ey = max.y - min.y + 1;
            s.ez = max.z - min.z + 1;

            float rgSq = 0f;
            for (int i = 0; i < n; i++)
                rgSq += ((Vector3)cells[i] - centroid).sqrMagnitude;

            float l1Sum = 0f;
            int pairCnt = 0;
            for (int i = 0; i < n; i++)
            for (int j = i + 1; j < n; j++)
            {
                l1Sum += Mathf.Abs(cells[i].x - cells[j].x) + Mathf.Abs(cells[i].y - cells[j].y) + Mathf.Abs(cells[i].z - cells[j].z);
                pairCnt++;
            }

            s.compactness = new CompactnessMetrics
            {
                bboxFillRatio = n / (float)Mathf.Max(1, s.ex * s.ey * s.ez),
                surfaceToVolumeRatio = s.exposedFaceCount / (float)n,
                radiusOfGyration = Mathf.Sqrt(rgSq / n),
                meanPairwiseManhattanDist = pairCnt > 0 ? l1Sum / pairCnt : 0f
            };

            // -----------------------------------------------------------------
            // Transparent 6-feature provisional structural complexity index in [0, 1]
            // (Engineering hypothesis only — NOT empirically calibrated cognitive difficulty!)
            // -----------------------------------------------------------------
            float fCubeCount = Mathf.Clamp01((n - 5f) / 3f);                                         // w = 0.26
            float fTurns = Mathf.Clamp01((s.elbowAndJunctionCount - 2f) / 4f);                       // w = 0.24
            float fBranch = s.branchCount == 0 ? 0f : (s.branchCount == 1 ? 0.60f : 1.00f);          // w = 0.18
            float fSegFrag = Mathf.Clamp01(1f - (s.segmentLengths[0] - 1f) / Mathf.Max(1f, n - 1f)); // w = 0.14
            int minExt = Mathf.Min(s.ex, Mathf.Min(s.ey, s.ez));
            int maxExt = Mathf.Max(s.ex, Mathf.Max(s.ey, s.ez));
            float fSpread3D = Mathf.Clamp01(((minExt / (float)Mathf.Max(1, maxExt)) - 0.35f) / 0.65f); // w = 0.10
            int distinctSegLens = s.segmentLengths.Distinct().Count();
            float fSelfSim = s.segmentLengths.Length > 1
                ? Mathf.Clamp01(1f - (distinctSegLens - 1f) / (float)s.segmentLengths.Length)
                : 0f;                                                                                // w = 0.08

            float score = Mathf.Clamp01(
                0.26f * fCubeCount +
                0.24f * fTurns +
                0.18f * fBranch +
                0.14f * fSegFrag +
                0.10f * fSpread3D +
                0.08f * fSelfSim);

            s.provisionalScore = score;
            // Transparent uniform structural thresholds calibrated to observed [0.17, 0.82] domain
            if (score < 0.37f) { s.provisionalLevel = 1; s.provisionalTag = "N1_CadeiaCurtaAberta"; }
            else if (score < 0.48f) { s.provisionalLevel = 2; s.provisionalTag = "N2_CadeiaMedia"; }
            else if (score < 0.58f) { s.provisionalLevel = 3; s.provisionalTag = "N3_MultiDobraOuRamoSimples"; }
            else if (score < 0.68f) { s.provisionalLevel = 4; s.provisionalTag = "N4_RamificadaOuArticulada3D"; }
            else { s.provisionalLevel = 5; s.provisionalTag = "N5_AltaArticulacao3D"; }
        }

        private static List<CandidateShape> SelectStratifiedDiverseBank(List<CandidateShape> pool, int targetCount, System.Random rng)
        {
            // Always retain ALL exact N=5 (very scarce!) and ALL high-readability N=6 up to ~55,
            // then balance N=7 and N=8 across complexity levels 1..5 preferring clean R0 readability!
            var selected = new List<CandidateShape>(targetCount);
            var usedIds = new HashSet<string>(StringComparer.Ordinal);

            // 1. Keep all valid N=5 chiral sym==1 shapes
            foreach (var s in pool.Where(p => p.cubeCount == 5).OrderByDescending(p => p.r0MinVis).ThenBy(p => p.stimulusId, StringComparer.Ordinal))
                if (usedIds.Add(s.stimulusId)) selected.Add(s);

            // 2. Keep all valid N=6 shapes with non-hidden R0 (up to 55)
            foreach (var s in pool.Where(p => p.cubeCount == 6).OrderByDescending(p => p.r0MinVis).ThenBy(p => p.stimulusId, StringComparer.Ordinal).Take(55))
                if (usedIds.Add(s.stimulusId)) selected.Add(s);

            // 3. Fill remaining slots across complexity levels 1..5 using N=7 and N=8,
            //    giving natural structural coverage without forcing artificial equal sizes where geometry is scarce.
            int remaining = Mathf.Max(0, targetCount - selected.Count);
            var remPool = pool.Where(p => !usedIds.Contains(p.stimulusId) && p.r0MinVis >= 0f).ToList();

            // Target natural level quotas reflecting combinatorics while avoiding sparse L1
            int[] levelTargets = { 0, 34, 54, 64, 58, 50 }; // Index 1..5
            for (int lv = 1; lv <= 5 && selected.Count < targetCount; lv++)
            {
                int currentInLv = selected.Count(s => s.provisionalLevel == lv);
                int need = Mathf.Max(0, levelTargets[lv] - currentInLv);
                var candsInLv = remPool
                    .Where(p => p.provisionalLevel == lv && !usedIds.Contains(p.stimulusId))
                    .OrderByDescending(p => p.r0MinVis)
                    .ThenBy(p => p.cubeCount) // Mix 7 and 8 naturally
                    .ThenBy(p => p.stimulusId, StringComparer.Ordinal)
                    .ToList();

                // Interleave 7-cube and 8-cube candidates inside each level so cube count is not confounded with level
                var c7 = candsInLv.Where(p => p.cubeCount == 7).ToList();
                var c8 = candsInLv.Where(p => p.cubeCount == 8).ToList();
                int i7 = 0, i8 = 0, added = 0;
                while (added < need && selected.Count < targetCount && (i7 < c7.Count || i8 < c8.Count))
                {
                    if (i7 < c7.Count && added < need && selected.Count < targetCount)
                    {
                        if (usedIds.Add(c7[i7].stimulusId)) { selected.Add(c7[i7]); added++; }
                        i7++;
                    }
                    if (i8 < c8.Count && added < need && selected.Count < targetCount)
                    {
                        if (usedIds.Add(c8[i8].stimulusId)) { selected.Add(c8[i8]); added++; }
                        i8++;
                    }
                }
            }

            // Fill any remaining slots up to targetCount from highest-readability unused shapes
            if (selected.Count < targetCount)
            {
                foreach (var s in remPool.Where(p => !usedIds.Contains(p.stimulusId))
                    .OrderByDescending(p => p.r0MinVis)
                    .ThenBy(p => p.stimulusId, StringComparer.Ordinal))
                {
                    if (usedIds.Add(s.stimulusId)) selected.Add(s);
                    if (selected.Count >= targetCount) break;
                }
            }
            return selected;
        }

        private static void AssignStratifiedPartitions(List<CandidateShape> selected, System.Random rng)
        {
            for (int lv = 1; lv <= 5; lv++)
            {
                var group = selected.Where(s => s.provisionalLevel == lv).OrderBy(s => s.stimulusId, StringComparer.Ordinal).ToList();
                // Deterministic shuffle per level then reserve exact 20% for HELDOUT_ASSESSMENT (min 2 if group >= 6)
                for (int i = group.Count - 1; i > 0; i--)
                {
                    int j = rng.Next(i + 1);
                    var tmp = group[i]; group[i] = group[j]; group[j] = tmp;
                }
                int heldoutCount = group.Count >= 5 ? Mathf.Max(1, Mathf.RoundToInt(group.Count * 0.20f)) : 0;
                for (int i = 0; i < group.Count; i++)
                    group[i].partition = i < heldoutCount ? "HELDOUT_ASSESSMENT" : "TRAIN";
            }
        }

        // =========================================================================
        // PRESENTATION CONFIG, REJECTION ACCOUNTING & COVERAGE HELPERS
        // =========================================================================

        private static TrialPresentationConfig BuildPresentationConfig(
            CandidateShape shape, bool isMirrored, int refPresetIdx,
            string axisLabel, Vector3 axis, float nomAngle, float geoAngle, float effAngle,
            Quaternion relRot, string camId, bool accepted, bool matchedPairAccepted,
            ShepardMetzlerPerceptualAuditor.OrientationAuditReport refA,
            ShepardMetzlerPerceptualAuditor.OrientationAuditReport candA)
        {
            string cond = isMirrored ? "NON_MATCH" : "MATCH";
            return new TrialPresentationConfig
            {
                configId = $"{shape.stimulusId}_{cond}_{axisLabel}_{(int)nomAngle:000}_R{refPresetIdx}",
                stimulusId = shape.stimulusId,
                provisionalComplexityLevel = shape.provisionalLevel,
                cubeCount = shape.cubeCount,
                datasetPartition = shape.partition,
                condition = cond,
                isMirrored = isMirrored,
                refPresetIndex = refPresetIdx,
                referenceInitialEuler = RefPresets[refPresetIdx],
                rotationAxisLabel = axisLabel,
                rotationAxis = axis,
                nominalAngleDeg = nomAngle,
                geodesicAngleDeg = geoAngle,
                effectiveDisparityDeg = effAngle,
                candidateRelativeRotation = relRot,
                cameraId = camId,
                accepted = accepted,
                matchedPairAccepted = matchedPairAccepted,
                referenceFlags = refA.flags,
                candidateFlags = candA.flags,
                rejectionReason = accepted ? "" : BuildRejectionCode(refA, candA),
                refMinCubeVisibleRatio = refA.minCubeVisibleRatio,
                candMinCubeVisibleRatio = candA.minCubeVisibleRatio,
                candMeanCubeVisibleRatio = candA.meanCubeVisibleRatio,
                candHiddenCubes = candA.fullyHiddenCubes,
                candVisibleFaceAxes = candA.visibleFaceAxisCount,
                candOverlapRatio = candA.projectedOverlapRatio,
                candMirrorSilhouetteIoU = candA.mirrorSilhouetteIoU
            };
        }

        private static string BuildRejectionCode(
            ShepardMetzlerPerceptualAuditor.OrientationAuditReport refA,
            ShepardMetzlerPerceptualAuditor.OrientationAuditReport candA)
        {
            var parts = new List<string>();
            if (!refA.IsAcceptableProvisional) parts.Add("Ref:" + refA.flags);
            if (!candA.IsAcceptableProvisional) parts.Add("Cand:" + candA.flags);
            return parts.Count > 0 ? string.Join(" + ", parts) : "MatchedPairCounterpartRejected";
        }

        private static void TallyRejection(Dictionary<string, (int total, int match, int nonMatch)> dict, string reason, bool isMirrored)
        {
            dict.TryGetValue(reason, out var cur);
            cur.total++;
            if (isMirrored) cur.nonMatch++; else cur.match++;
            dict[reason] = cur;
        }

        private static ComplexityLevelSummary[] BuildComplexitySummaries(GeometricIdentityRecord[] ids, List<TrialPresentationConfig> usable)
        {
            string[] tags = { "", "N1_CadeiaCurtaAberta", "N2_CadeiaMedia", "N3_MultiDobraOuRamoSimples", "N4_RamificadaOuArticulada3D", "N5_AltaArticulacao3D" };
            var res = new ComplexityLevelSummary[5];
            for (int lv = 1; lv <= 5; lv++)
            {
                var g = ids.Where(x => x.provisionalComplexityLevel == lv).ToList();
                var u = usable.Where(c => c.provisionalComplexityLevel == lv).ToList();
                res[lv - 1] = new ComplexityLevelSummary
                {
                    level = lv,
                    tag = tags[lv],
                    minScore = g.Count > 0 ? g.Min(x => x.provisionalComplexityScore) : 0f,
                    maxScore = g.Count > 0 ? g.Max(x => x.provisionalComplexityScore) : 0f,
                    identityCount = g.Count,
                    trainIdentityCount = g.Count(x => x.datasetPartition == "TRAIN"),
                    heldoutIdentityCount = g.Count(x => x.datasetPartition == "HELDOUT_ASSESSMENT"),
                    usableMatchConfigs = u.Count(c => !c.isMirrored),
                    usableNonMatchConfigs = u.Count(c => c.isMirrored),
                    meanCubeCount = g.Count > 0 ? (float)g.Average(x => x.cubeCount) : 0f,
                    meanBranchCount = g.Count > 0 ? (float)g.Average(x => x.branchCount) : 0f
                };
            }
            return res;
        }

        // =========================================================================
        // 24-ROTATION CANONICALIZATION & SYMMETRY MATH (EXACT INTEGER ARITHMETIC)
        // =========================================================================

        private static int[][,] Build24ProperRotations()
        {
            var list = new List<int[,]>(24);
            int[][] perms = { new[]{0,1,2}, new[]{0,2,1}, new[]{1,0,2}, new[]{1,2,0}, new[]{2,0,1}, new[]{2,1,0} };
            int[] signs = { -1, 1 };
            foreach (var p in perms)
            foreach (int sx in signs)
            foreach (int sy in signs)
            foreach (int sz in signs)
            {
                int[,] m = new int[3, 3];
                m[0, p[0]] = sx; m[1, p[1]] = sy; m[2, p[2]] = sz;
                int det =
                    m[0, 0] * (m[1, 1] * m[2, 2] - m[1, 2] * m[2, 1]) -
                    m[0, 1] * (m[1, 0] * m[2, 2] - m[1, 2] * m[2, 0]) +
                    m[0, 2] * (m[1, 0] * m[2, 1] - m[1, 1] * m[2, 0]);
                if (det == 1) list.Add(m);
            }
            return list.ToArray();
        }

        private static Vector3Int[] Canonicalize24(Vector3Int[] cells, out string bestSig)
        {
            int n = cells.Length;
            Vector3Int[] best = null;
            bestSig = null;
            var tmp = new Vector3Int[n];

            for (int r = 0; r < ProperRotations24.Length; r++)
            {
                var m = ProperRotations24[r];
                int minX = int.MaxValue, minY = int.MaxValue, minZ = int.MaxValue;
                for (int i = 0; i < n; i++)
                {
                    var v = cells[i];
                    int rx = m[0, 0] * v.x + m[0, 1] * v.y + m[0, 2] * v.z;
                    int ry = m[1, 0] * v.x + m[1, 1] * v.y + m[1, 2] * v.z;
                    int rz = m[2, 0] * v.x + m[2, 1] * v.y + m[2, 2] * v.z;
                    tmp[i] = new Vector3Int(rx, ry, rz);
                    if (rx < minX) minX = rx;
                    if (ry < minY) minY = ry;
                    if (rz < minZ) minZ = rz;
                }
                for (int i = 0; i < n; i++)
                    tmp[i] = new Vector3Int(tmp[i].x - minX, tmp[i].y - minY, tmp[i].z - minZ);
                Array.Sort(tmp, CompareV3I);

                string sig = BuildSignature(tmp);
                if (bestSig == null || string.CompareOrdinal(sig, bestSig) < 0)
                {
                    bestSig = sig;
                    best = (Vector3Int[])tmp.Clone();
                }
            }
            return best;
        }

        private static int CountProperSymmetries24(Vector3Int[] canon)
        {
            string target = BuildSignature(canon);
            int n = canon.Length;
            var tmp = new Vector3Int[n];
            int count = 0;

            for (int r = 0; r < ProperRotations24.Length; r++)
            {
                var m = ProperRotations24[r];
                int minX = int.MaxValue, minY = int.MaxValue, minZ = int.MaxValue;
                for (int i = 0; i < n; i++)
                {
                    var v = canon[i];
                    int rx = m[0, 0] * v.x + m[0, 1] * v.y + m[0, 2] * v.z;
                    int ry = m[1, 0] * v.x + m[1, 1] * v.y + m[1, 2] * v.z;
                    int rz = m[2, 0] * v.x + m[2, 1] * v.y + m[2, 2] * v.z;
                    tmp[i] = new Vector3Int(rx, ry, rz);
                    if (rx < minX) minX = rx;
                    if (ry < minY) minY = ry;
                    if (rz < minZ) minZ = rz;
                }
                for (int i = 0; i < n; i++)
                    tmp[i] = new Vector3Int(tmp[i].x - minX, tmp[i].y - minY, tmp[i].z - minZ);
                Array.Sort(tmp, CompareV3I);
                if (BuildSignature(tmp) == target) count++;
            }
            return count;
        }

        private static Vector3Int[] MirrorGridX(Vector3Int[] cells)
        {
            var res = new Vector3Int[cells.Length];
            for (int i = 0; i < cells.Length; i++)
                res[i] = new Vector3Int(-cells[i].x, cells[i].y, cells[i].z);
            return res;
        }

        private static bool SpansAllThreeAxes(Vector3Int[] cells)
        {
            Vector3Int min = cells[0], max = cells[0];
            for (int i = 1; i < cells.Length; i++)
            {
                min = Vector3Int.Min(min, cells[i]);
                max = Vector3Int.Max(max, cells[i]);
            }
            return (max.x > min.x) && (max.y > min.y) && (max.z > min.z);
        }

        private static int CompareV3I(Vector3Int a, Vector3Int b)
        {
            if (a.x != b.x) return a.x.CompareTo(b.x);
            if (a.y != b.y) return a.y.CompareTo(b.y);
            return a.z.CompareTo(b.z);
        }

        private static string BuildSignature(Vector3Int[] sorted)
        {
            var sb = new StringBuilder(sorted.Length * 7);
            for (int i = 0; i < sorted.Length; i++)
            {
                if (i > 0) sb.Append(';');
                sb.Append(sorted[i].x).Append(',').Append(sorted[i].y).Append(',').Append(sorted[i].z);
            }
            return sb.ToString();
        }

        private static string Fnv1aHex6(string text)
        {
            unchecked
            {
                uint hash = 2166136261u;
                for (int i = 0; i < text.Length; i++)
                {
                    hash ^= text[i];
                    hash *= 16777619u;
                }
                return (hash & 0xFFFFFFu).ToString("X6");
            }
        }

        // =========================================================================
        // MESH & PREFAB PERSISTENCE (STRICT OUTWARD CW WINDING)
        // =========================================================================

        private static Mesh BakePolycubeMesh(Vector3Int[] cells, string meshName)
        {
            Vector3 center = ShepardMetzlerPerceptualAuditor.ComputeCenter(cells);
            var occupied = new HashSet<Vector3Int>(cells);
            var verts = new List<Vector3>(cells.Length * 16);
            var norms = new List<Vector3>(cells.Length * 16);
            var uvs = new List<Vector2>(cells.Length * 16);
            var tris = new List<int>(cells.Length * 24);

            foreach (var cell in cells)
            {
                foreach (var d in Dirs6)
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

            var mesh = new Mesh { name = meshName };
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh SaveOrReplaceMesh(Mesh mesh, string assetPath)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            if (existing != null)
            {
                existing.Clear();
                existing.SetVertices(mesh.vertices);
                existing.SetNormals(mesh.normals);
                existing.SetUVs(0, mesh.uv);
                existing.SetTriangles(mesh.triangles, 0);
                existing.RecalculateBounds();
                EditorUtility.SetDirty(existing);
                UnityEngine.Object.DestroyImmediate(mesh);
                return existing;
            }
            AssetDatabase.CreateAsset(mesh, assetPath);
            return mesh;
        }

        private static GameObject SaveOrReplacePrefab(string id, Mesh refMesh, Material mat, string prefabPath)
        {
            var temp = new GameObject(id, typeof(MeshFilter), typeof(MeshRenderer));
            temp.GetComponent<MeshFilter>().sharedMesh = refMesh;
            temp.GetComponent<MeshRenderer>().sharedMaterial = mat;
            var saved = PrefabUtility.SaveAsPrefabAsset(temp, prefabPath);
            UnityEngine.Object.DestroyImmediate(temp);
            return saved;
        }

        private static void CleanStaleAssetsInFolder(string folderPath, IEnumerable<string> keepFileNames)
        {
            if (!Directory.Exists(folderPath)) return;
            var keep = new HashSet<string>(keepFileNames, StringComparer.OrdinalIgnoreCase);
            foreach (var file in Directory.GetFiles(folderPath))
            {
                if (file.EndsWith(".meta", StringComparison.OrdinalIgnoreCase)) continue;
                string name = Path.GetFileName(file);
                if (!keep.Contains(name))
                    AssetDatabase.DeleteAsset(folderPath + "/" + name);
            }
        }

        private static void EnsureFolder(string parent, string child)
        {
            string full = parent + "/" + child;
            if (!AssetDatabase.IsValidFolder(full))
                AssetDatabase.CreateFolder(parent, child);
        }

        // =========================================================================
        // MACHINE-READABLE JSON BANK & AUDIT / COVERAGE MATRIX EXPORTS
        // =========================================================================

        private static void ExportBankJson(ShepardMetzlerStimulusBank bank, string path)
        {
            var sb = new StringBuilder(512 * 1024);
            var ic = System.Globalization.CultureInfo.InvariantCulture;
            sb.AppendLine("{");
            sb.AppendLine($"  \"catalog_version\": \"{bank.catalogVersion}\",");
            sb.AppendLine($"  \"stimulus_family\": \"{bank.stimulusFamily}\",");
            sb.AppendLine($"  \"generation_seed\": {bank.generationSeed},");
            sb.AppendLine($"  \"standardized_camera_id\": \"{bank.standardizedCamera.id}\",");
            sb.AppendLine($"  \"unique_geometric_identities\": {bank.identities.Length},");
            sb.AppendLine($"  \"usable_presentation_configurations\": {bank.usableConfigurations.Length},");
            sb.AppendLine("  \"geometric_identities\": [");

            for (int i = 0; i < bank.identities.Length; i++)
            {
                var id = bank.identities[i];
                sb.AppendLine("    {");
                sb.AppendLine($"      \"stimulus_id\": \"{id.stimulusId}\",");
                sb.AppendLine($"      \"stimulus_family\": \"{id.stimulusFamily}\",");
                sb.AppendLine($"      \"catalog_version\": \"{id.catalogVersion}\",");
                sb.AppendLine($"      \"generation_seed\": {id.generationSeed},");
                sb.AppendLine($"      \"dataset_partition\": \"{id.datasetPartition}\",");
                sb.AppendLine($"      \"canonical_geometry\": [{string.Join(", ", id.canonicalGeometry.Select(v => $"[{v.x},{v.y},{v.z}]"))}],");
                sb.AppendLine($"      \"cube_count\": {id.cubeCount},");
                sb.AppendLine($"      \"adjacency_graph\": [{string.Join(", ", id.adjacencyEdges.Select(e => $"[{e.x},{e.y}]"))}],");
                sb.AppendLine($"      \"degree_sequence\": [{string.Join(", ", id.degreeSequence)}],");
                sb.AppendLine($"      \"branch_count\": {id.branchCount},");
                sb.AppendLine($"      \"max_branch_degree\": {id.maxBranchDegree},");
                sb.AppendLine($"      \"is_linear_chain\": {(id.isLinearChain ? "true" : "false")},");
                sb.AppendLine($"      \"direction_change_count\": {(id.directionChangeCountDefined ? id.directionChangeCount.ToString(ic) : "null")},");
                sb.AppendLine($"      \"elbow_and_junction_count\": {id.elbowAndJunctionCount},");
                sb.AppendLine($"      \"segment_length_distribution\": [{string.Join(", ", id.segmentLengthDistribution)}],");
                sb.AppendLine($"      \"spatial_extent_x\": {id.spatialExtentX},");
                sb.AppendLine($"      \"spatial_extent_y\": {id.spatialExtentY},");
                sb.AppendLine($"      \"spatial_extent_z\": {id.spatialExtentZ},");
                sb.AppendLine($"      \"exposed_face_count\": {id.exposedFaceCount},");
                sb.AppendLine($"      \"compactness_metrics\": {{ \"bbox_fill_ratio\": {id.compactness.bboxFillRatio.ToString("F4", ic)}, \"surface_to_volume_ratio\": {id.compactness.surfaceToVolumeRatio.ToString("F4", ic)}, \"radius_of_gyration\": {id.compactness.radiusOfGyration.ToString("F4", ic)}, \"mean_pairwise_manhattan_dist\": {id.compactness.meanPairwiseManhattanDist.ToString("F4", ic)} }},");
                sb.AppendLine($"      \"proper_symmetry_order\": {id.properSymmetryOrder},");
                sb.AppendLine($"      \"symmetry_group\": \"{id.symmetryGroupLabel}\",");
                sb.AppendLine($"      \"mirror_pair_id\": \"{id.mirrorPairId}\",");
                sb.AppendLine($"      \"geometry_validation_status\": \"{id.geometryValidationStatus}\",");
                sb.AppendLine($"      \"mesh_correspondence_passed\": {(id.meshCorrespondencePassed ? "true" : "false")},");
                sb.AppendLine($"      \"provisional_complexity_level\": {id.provisionalComplexityLevel},");
                sb.AppendLine($"      \"provisional_complexity_score\": {id.provisionalComplexityScore.ToString("F4", ic)},");
                sb.AppendLine($"      \"provisional_complexity_tag\": \"{id.provisionalComplexityTag}\",");
                sb.AppendLine($"      \"usable_matched_pairs\": {id.usableMatchedPairCount}");
                sb.AppendLine(i + 1 < bank.identities.Length ? "    }," : "    }");
            }

            sb.AppendLine("  ],");
            sb.AppendLine("  \"empirical_estimates_status\": \"UNCALIBRATED_PLACEHOLDER_ONLY\"");
            sb.AppendLine("}");
            File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
        }

        private static void ExportAuditAndCoverageJson(
            ShepardMetzlerStimulusBank bank,
            int census4, int census5, int census6, int pool7, int pool8,
            string path)
        {
            var cov = bank.coverageSummary;
            var usable = bank.usableConfigurations;
            var ic = System.Globalization.CultureInfo.InvariantCulture;
            var sb = new StringBuilder(64 * 1024);

            sb.AppendLine("{");
            sb.AppendLine($"  \"catalog_version\": \"{bank.catalogVersion}\",");
            sb.AppendLine($"  \"generation_seed\": {bank.generationSeed},");
            sb.AppendLine($"  \"standardized_camera\": \"{bank.standardizedCamera.id}\",");
            sb.AppendLine("  \"combinatorial_census_acyclic_chiral_trees\": {");
            sb.AppendLine($"    \"n4_chiral_mirror_pairs_all_sym2_excluded\": {census4},");
            sb.AppendLine($"    \"n5_exact_sym1_mirror_pairs\": {census5},");
            sb.AppendLine($"    \"n6_exact_sym1_mirror_pairs\": {census6},");
            sb.AppendLine($"    \"n7_sampled_sym1_pool\": {pool7},");
            sb.AppendLine($"    \"n8_sampled_sym1_pool\": {pool8}");
            sb.AppendLine("  },");
            sb.AppendLine("  \"totals\": {");
            sb.AppendLine($"    \"unique_geometric_identities\": {cov.uniqueGeometricIdentities},");
            sb.AppendLine($"    \"mirrored_counterparts\": {cov.mirroredCounterparts},");
            sb.AppendLine($"    \"train_identities\": {cov.trainIdentities},");
            sb.AppendLine($"    \"heldout_assessment_identities\": {cov.heldoutIdentities},");
            sb.AppendLine($"    \"total_evaluated_configurations\": {cov.totalEvaluatedConfigurations},");
            sb.AppendLine($"    \"total_accepted_single_configurations\": {cov.totalAcceptedSingleConfigurations},");
            sb.AppendLine($"    \"total_rejected_single_configurations\": {cov.totalRejectedSingleConfigurations},");
            sb.AppendLine($"    \"usable_matched_pairs\": {cov.usableMatchedPairCount},");
            sb.AppendLine($"    \"usable_match_trials\": {cov.usableMatchTrials},");
            sb.AppendLine($"    \"usable_non_match_trials\": {cov.usableNonMatchTrials}");
            sb.AppendLine("  },");
            sb.AppendLine("  \"condition_parity_audit\": {");
            sb.AppendLine($"    \"match_mean_min_cube_vis\": {cov.matchMeanMinCubeVis.ToString("F4", ic)},");
            sb.AppendLine($"    \"non_match_mean_min_cube_vis\": {cov.nonMatchMeanMinCubeVis.ToString("F4", ic)},");
            sb.AppendLine($"    \"match_mean_overlap\": {cov.matchMeanOverlap.ToString("F4", ic)},");
            sb.AppendLine($"    \"non_match_mean_overlap\": {cov.nonMatchMeanOverlap.ToString("F4", ic)},");
            sb.AppendLine($"    \"match_mean_mirror_iou\": {cov.matchMeanMirrorIoU.ToString("F4", ic)},");
            sb.AppendLine($"    \"non_match_mean_mirror_iou\": {cov.nonMatchMeanMirrorIoU.ToString("F4", ic)},");
            sb.AppendLine("    \"descriptor_leakage_due_to_matched_pair_retention\": \"0.0000 (exact 50/50 parity by construction)\"");
            sb.AppendLine("  },");

            // Coverage by complexity level
            sb.AppendLine("  \"coverage_by_complexity\": [");
            for (int i = 0; i < cov.complexitySummaries.Length; i++)
            {
                var cs = cov.complexitySummaries[i];
                sb.AppendLine($"    {{ \"level\": {cs.level}, \"tag\": \"{cs.tag}\", \"identities\": {cs.identityCount}, \"train\": {cs.trainIdentityCount}, \"heldout\": {cs.heldoutIdentityCount}, \"score_range\": [{cs.minScore.ToString("F3", ic)}, {cs.maxScore.ToString("F3", ic)}], \"mean_cubes\": {cs.meanCubeCount.ToString("F2", ic)}, \"mean_branches\": {cs.meanBranchCount.ToString("F2", ic)}, \"usable_match\": {cs.usableMatchConfigs}, \"usable_non_match\": {cs.usableNonMatchConfigs} }}{(i + 1 < cov.complexitySummaries.Length ? "," : "")}");
            }
            sb.AppendLine("  ],");

            // Coverage by cube count
            sb.AppendLine("  \"coverage_by_cube_count\": [");
            int[] cubeCounts = { 5, 6, 7, 8 };
            for (int i = 0; i < cubeCounts.Length; i++)
            {
                int cc = cubeCounts[i];
                int idCnt = bank.identities.Count(x => x.cubeCount == cc);
                int mCnt = usable.Count(c => c.cubeCount == cc && !c.isMirrored);
                int nmCnt = usable.Count(c => c.cubeCount == cc && c.isMirrored);
                sb.AppendLine($"    {{ \"cube_count\": {cc}, \"identities\": {idCnt}, \"usable_match\": {mCnt}, \"usable_non_match\": {nmCnt} }}{(i + 1 < cubeCounts.Length ? "," : "")}");
            }
            sb.AppendLine("  ],");

            // Coverage by rotation axis
            sb.AppendLine("  \"coverage_by_axis\": [");
            for (int i = 0; i < ApprovedAxisLabels.Length; i++)
            {
                string ax = ApprovedAxisLabels[i];
                int mCnt = usable.Count(c => c.rotationAxisLabel == ax && !c.isMirrored);
                int nmCnt = usable.Count(c => c.rotationAxisLabel == ax && c.isMirrored);
                sb.AppendLine($"    {{ \"axis\": \"{ax}\", \"usable_match\": {mCnt}, \"usable_non_match\": {nmCnt} }}{(i + 1 < ApprovedAxisLabels.Length ? "," : "")}");
            }
            sb.AppendLine("  ],");

            // Coverage by nominal angle & geodesic disparity
            sb.AppendLine("  \"coverage_by_nominal_angle\": [");
            for (int i = 0; i < ApprovedNominalAngles.Length; i++)
            {
                float ang = ApprovedNominalAngles[i];
                float geo = Quaternion.Angle(Quaternion.identity, Quaternion.AngleAxis(ang, Vector3.up));
                int mCnt = usable.Count(c => Mathf.Abs(c.nominalAngleDeg - ang) < 0.5f && !c.isMirrored);
                int nmCnt = usable.Count(c => Mathf.Abs(c.nominalAngleDeg - ang) < 0.5f && c.isMirrored);
                sb.AppendLine($"    {{ \"nominal_angle_deg\": {ang:0}, \"effective_geodesic_deg\": {geo:0}, \"usable_match\": {mCnt}, \"usable_non_match\": {nmCnt} }}{(i + 1 < ApprovedNominalAngles.Length ? "," : "")}");
            }
            sb.AppendLine("  ],");

            // Joint Complexity (1..5) x Nominal Angle (45..225) x Condition
            sb.AppendLine("  \"joint_matrix_complexity_x_angle_x_condition\": [");
            var jointRows = new List<string>();
            for (int lv = 1; lv <= 5; lv++)
            foreach (float ang in ApprovedNominalAngles)
            {
                int mCnt = usable.Count(c => c.provisionalComplexityLevel == lv && Mathf.Abs(c.nominalAngleDeg - ang) < 0.5f && !c.isMirrored);
                int nmCnt = usable.Count(c => c.provisionalComplexityLevel == lv && Mathf.Abs(c.nominalAngleDeg - ang) < 0.5f && c.isMirrored);
                jointRows.Add($"    {{ \"complexity_level\": {lv}, \"nominal_angle_deg\": {ang:0}, \"usable_match\": {mCnt}, \"usable_non_match\": {nmCnt} }}");
            }
            sb.AppendLine(string.Join(",\n", jointRows));
            sb.AppendLine("  ],");

            // Rejection breakdown
            sb.AppendLine("  \"rejection_breakdown\": [");
            for (int i = 0; i < cov.rejectionBreakdown.Length; i++)
            {
                var r = cov.rejectionBreakdown[i];
                sb.AppendLine($"    {{ \"reason\": \"{r.reason}\", \"total\": {r.totalCount}, \"match\": {r.matchCount}, \"non_match\": {r.nonMatchCount} }}{(i + 1 < cov.rejectionBreakdown.Length ? "," : "")}");
            }
            sb.AppendLine("  ]");
            sb.AppendLine("}");

            File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
        }
    }
}
