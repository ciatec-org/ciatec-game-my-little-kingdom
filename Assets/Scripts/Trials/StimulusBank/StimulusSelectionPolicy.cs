using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MeuPequenoReino.StimulusBank
{
    /// <summary>
    /// Declarative building-level stimulus request profile.
    /// Completely decouples narrative building progression from specific geometric identities:
    /// any current or future building declares its requested provisional complexity band and
    /// trial target without manually authoring a geometric catalog.
    /// </summary>
    [Serializable]
    public struct BuildingStimulusProfile
    {
        [Range(1, 5)] public int minComplexityLevel;
        [Range(1, 5)] public int maxComplexityLevel;
        [Min(1)] public int targetTrialCount;
        [Min(1)] public int requiredMatchingPieces;

        public bool IsValid =>
            minComplexityLevel >= 1 &&
            maxComplexityLevel >= minComplexityLevel &&
            maxComplexityLevel <= 5 &&
            targetTrialCount > 0 &&
            requiredMatchingPieces > 0 &&
            requiredMatchingPieces <= targetTrialCount;

        public static BuildingStimulusProfile Create(int minLevel, int maxLevel, int trials = 10, int requiredMatches = 5) =>
            new BuildingStimulusProfile
            {
                minComplexityLevel = Mathf.Clamp(minLevel, 1, 5),
                maxComplexityLevel = Mathf.Clamp(maxLevel, Mathf.Clamp(minLevel, 1, 5), 5),
                targetTrialCount = Mathf.Max(1, trials),
                requiredMatchingPieces = Mathf.Clamp(requiredMatches, 1, Mathf.Max(1, trials))
            };
    }

    /// <summary>
    /// Immutable resolved trial occurrence separating:
    /// - Geometric identity (stimulusId, mirrorPairId, cubeCount, provisionalComplexityLevel)
    /// - Presentation configuration (configId, referencePresetIndex, referenceInitialEuler, axis, nominal/geodesic/effective angles)
    /// - Runtime rendering references (pre-loaded persistent referenceMesh, mirroredMesh, framingRadius — zero runtime loading)
    /// </summary>
    public readonly struct ResolvedTrialSpec
    {
        public readonly string StimulusId;
        public readonly string PresentationConfigId;
        public readonly string CatalogVersion;
        public readonly string MirrorPairId;
        public readonly int ProvisionalComplexityLevel;
        public readonly int CubeCount;
        public readonly int LegacyModelIndex;
        public readonly Mesh ReferenceMesh;
        public readonly Mesh MirroredMesh;
        public readonly float FramingRadius;
        public readonly int ReferencePresetIndex;
        public readonly Vector3 ReferenceInitialEuler;
        public readonly string RotationAxisLabel;
        public readonly Vector3 RotationAxis;
        public readonly float NominalAngleDeg;
        public readonly float GeodesicAngleDeg;
        public readonly float EffectiveDisparityDeg;
        public readonly bool StructuralMatch;

        public Quaternion ReferenceInitialRotation => Quaternion.Euler(ReferenceInitialEuler);
        public Quaternion CandidateRotation => Quaternion.AngleAxis(NominalAngleDeg, RotationAxis) * ReferenceInitialRotation;
        public Mesh CandidateMesh => StructuralMatch ? ReferenceMesh : MirroredMesh;
        public bool IsValid => ReferenceMesh != null && MirroredMesh != null && !string.IsNullOrEmpty(StimulusId) && !string.IsNullOrEmpty(PresentationConfigId);

        public ResolvedTrialSpec(
            GeometricIdentityRecord identity,
            int bankIdentityIndex,
            TrialPresentationConfig config)
        {
            StimulusId = identity.stimulusId;
            PresentationConfigId = config.configId;
            CatalogVersion = identity.catalogVersion;
            MirrorPairId = identity.mirrorPairId;
            ProvisionalComplexityLevel = identity.provisionalComplexityLevel;
            CubeCount = identity.cubeCount;
            LegacyModelIndex = bankIdentityIndex;
            ReferenceMesh = identity.referenceMesh;
            MirroredMesh = identity.mirroredMesh;
            FramingRadius = identity.framingRadius;
            ReferencePresetIndex = config.refPresetIndex;
            ReferenceInitialEuler = config.referenceInitialEuler;
            RotationAxisLabel = config.rotationAxisLabel;
            RotationAxis = config.rotationAxis;
            NominalAngleDeg = config.nominalAngleDeg;
            GeodesicAngleDeg = config.geodesicAngleDeg;
            EffectiveDisparityDeg = config.effectiveDisparityDeg;
            StructuralMatch = !config.isMirrored;
        }
    }

    /// <summary>
    /// Pluggable stimulus selection provider interface enabling future adaptive difficulty
    /// algorithms without altering GameApplication, TrialController, TutorialController or BuildingDefinition.
    /// </summary>
    public interface IStimulusSelectionProvider
    {
        ResolvedTrialSpec[] SelectTutorialCases(
            ShepardMetzlerStimulusBank bank,
            int seed,
            HashSet<string> sessionUsedStimulusIds);

        ResolvedTrialSpec[][] ResolveKingdomTrials(
            KingdomDefinition kingdom,
            ShepardMetzlerStimulusBank bank,
            int sessionSeed,
            HashSet<string> sessionUsedStimulusIds);
    }

    /// <summary>
    /// Temporary deterministic, exposure-aware production selector for E5.
    ///
    /// Hard scientific & integrity invariants enforced unconditionally:
    /// 1. Only TRAIN partition identities are ever eligible (HELDOUT_ASSESSMENT is strictly inaccessible).
    /// 2. Only accepted matched-pair configurations (accepted && matchedPairAccepted) are eligible.
    /// 3. Only exact-chiral, sym==1, mesh-verified identities are eligible.
    /// 4. Deterministic seeded selection via System.Random (reproducible across runs; never touches UnityEngine.Random).
    /// 5. Preserves approved trial counts, MATCH/NON_MATCH balance, and approved axes/nominal angles per building.
    /// 6. Exposure-aware non-repetition across tutorial + all buildings within a session.
    /// </summary>
    public sealed class DeterministicStimulusSelector : IStimulusSelectionProvider
    {
        public const string TrainingPartition = "TRAIN";
        public const string HeldoutPartition = "HELDOUT_ASSESSMENT";
        public const int DefaultSessionSeed = 20260501;

        // Curated ultra-open, non-branched linear TRAIN configurations (rotation <= 90 deg, 0 overlap)
        // for tutorial passive demonstrations 5 (MATCH) and 6 (NON_MATCH), verified disjoint from the 50 gameplay trials.
        public const string TutorialDemo5PreferredConfigId = "SM_C06_A3F0F3_MATCH_Y_090_R0";
        public const string TutorialDemo6PreferredConfigId = "SM_C08_99EE0C_NON_MATCH_X_090_R1";

        private static readonly string[] ApprovedAxes = { "X", "Y", "Z" };
        private static readonly float[] ApprovedAngles = { 45f, 90f, 135f, 180f, 225f };

        private struct SlotRequirement
        {
            public bool StructuralMatch;
            public string AxisLabel;
            public float NominalAngleDeg;
        }

        public ResolvedTrialSpec[] SelectTutorialCases(
            ShepardMetzlerStimulusBank bank,
            int seed,
            HashSet<string> sessionUsedStimulusIds)
        {
            ValidateBankOrThrow(bank);
            sessionUsedStimulusIds ??= new HashSet<string>(StringComparer.Ordinal);
            var rng = new System.Random(seed ^ 0x5A17C3);

            // 9 distinct low-complexity (N1, fallback N2) readable configurations from TRAIN only:
            // [0..5]: 6 alternating passive demonstrations (MATCH / NON_MATCH x3)
            // [6]: Guided compatible (MATCH)
            // [7]: Guided incompatible (NON_MATCH)
            // [8]: Independent practice (MATCH)
            var tutorialSlots = new[]
            {
                new SlotRequirement { StructuralMatch = true,  AxisLabel = "Y", NominalAngleDeg = 90f  },
                new SlotRequirement { StructuralMatch = false, AxisLabel = "Y", NominalAngleDeg = 90f  },
                new SlotRequirement { StructuralMatch = true,  AxisLabel = "Z", NominalAngleDeg = 135f },
                new SlotRequirement { StructuralMatch = false, AxisLabel = "X", NominalAngleDeg = 90f  },
                new SlotRequirement { StructuralMatch = true,  AxisLabel = "Y", NominalAngleDeg = 90f  },
                new SlotRequirement { StructuralMatch = false, AxisLabel = "X", NominalAngleDeg = 90f  },
                new SlotRequirement { StructuralMatch = true,  AxisLabel = "Y", NominalAngleDeg = 90f  },
                new SlotRequirement { StructuralMatch = false, AxisLabel = "Y", NominalAngleDeg = 90f  },
                new SlotRequirement { StructuralMatch = true,  AxisLabel = "X", NominalAngleDeg = 90f  }
            };

            var results = new ResolvedTrialSpec[tutorialSlots.Length];
            for (int i = 0; i < tutorialSlots.Length; i++)
            {
                if (i == 4 || i == 5)
                {
                    // Advance rng identically for downstream slot stability, then select open linear <=90 deg TRAIN stimulus.
                    rng.Next();
                    string preferredConfigId = i == 4 ? TutorialDemo5PreferredConfigId : TutorialDemo6PreferredConfigId;
                    results[i] = PickOpenLinearTutorialConfiguration(
                        bank,
                        tutorialSlots[i],
                        preferredConfigId,
                        sessionUsedStimulusIds,
                        rng);
                    continue;
                }

                results[i] = PickSingleConfiguration(
                    bank,
                    minComplexity: 1,
                    maxComplexity: 1,
                    slot: tutorialSlots[i],
                    preferRefPresetZero: true,
                    usedStimulusIds: sessionUsedStimulusIds,
                    rng: rng);
            }
            return results;
        }

        private static ResolvedTrialSpec PickOpenLinearTutorialConfiguration(
            ShepardMetzlerStimulusBank bank,
            SlotRequirement slot,
            string preferredConfigId,
            HashSet<string> usedStimulusIds,
            System.Random rng)
        {
            if (!string.IsNullOrEmpty(preferredConfigId) && bank.usableConfigurations != null)
            {
                for (int i = 0; i < bank.usableConfigurations.Length; i++)
                {
                    var cfg = bank.usableConfigurations[i];
                    if (string.Equals(cfg.configId, preferredConfigId, StringComparison.Ordinal) &&
                        cfg.accepted && cfg.matchedPairAccepted &&
                        string.Equals(cfg.datasetPartition, TrainingPartition, StringComparison.Ordinal) &&
                        cfg.isMirrored == !slot.StructuralMatch &&
                        cfg.nominalAngleDeg <= 90.5f &&
                        !usedStimulusIds.Contains(cfg.stimulusId))
                    {
                        return BuildValidatedSpecAndMarkUsed(bank, cfg, usedStimulusIds);
                    }
                }
            }

            // Deterministic fallback: most open non-branched linear L1/L2 TRAIN configuration with rotation <= 90 deg
            var openPool = bank.usableConfigurations
                .Where(c => c.accepted && c.matchedPairAccepted &&
                            string.Equals(c.datasetPartition, TrainingPartition, StringComparison.Ordinal) &&
                            c.provisionalComplexityLevel <= 2 &&
                            c.isMirrored == !slot.StructuralMatch &&
                            c.nominalAngleDeg <= 90.5f &&
                            !usedStimulusIds.Contains(c.stimulusId))
                .Select(c => new { Config = c, IdIdx = bank.IndexOfIdentity(c.stimulusId) })
                .Where(x => x.IdIdx >= 0 &&
                            bank.identities[x.IdIdx].isLinearChain &&
                            bank.identities[x.IdIdx].branchCount == 0)
                .OrderBy(x => bank.identities[x.IdIdx].compactness.bboxFillRatio)
                .ThenByDescending(x => x.Config.refMinCubeVisibleRatio + x.Config.candMinCubeVisibleRatio)
                .ThenBy(x => x.Config.candOverlapRatio)
                .ThenBy(x => x.Config.configId, StringComparer.Ordinal)
                .ToList();

            if (openPool.Count > 0)
                return BuildValidatedSpecAndMarkUsed(bank, openPool[0].Config, usedStimulusIds);

            return PickSingleConfiguration(
                bank,
                minComplexity: 1,
                maxComplexity: 2,
                slot: slot,
                preferRefPresetZero: true,
                usedStimulusIds: usedStimulusIds,
                rng: rng);
        }

        public ResolvedTrialSpec[][] ResolveKingdomTrials(
            KingdomDefinition kingdom,
            ShepardMetzlerStimulusBank bank,
            int sessionSeed,
            HashSet<string> sessionUsedStimulusIds)
        {
            ValidateBankOrThrow(bank);
            if (kingdom == null || kingdom.buildings == null || kingdom.buildings.Length == 0)
                throw new InvalidOperationException("KingdomDefinition sem construções para seleção de estímulos.");

            sessionUsedStimulusIds ??= new HashSet<string>(StringComparer.Ordinal);
            var rng = new System.Random(sessionSeed);
            var resolvedByBuilding = new ResolvedTrialSpec[kingdom.buildings.Length][];

            for (int b = 0; b < kingdom.buildings.Length; b++)
            {
                var building = kingdom.buildings[b];
                if (building == null)
                    throw new InvalidOperationException($"BuildingDefinition nulo no índice {b}.");

                var profile = ResolveEffectiveProfile(building, b, kingdom.buildings.Length);
                if (sessionSeed == DefaultSessionSeed &&
                    TryResolveFixedProductionBuilding(bank, building, profile, sessionUsedStimulusIds, out var fixedSpecs))
                {
                    resolvedByBuilding[b] = fixedSpecs;
                    continue;
                }

                var slots = BuildSlotSchedule(building, profile);
                var buildingSpecs = new ResolvedTrialSpec[slots.Length];

                for (int s = 0; s < slots.Length; s++)
                {
                    buildingSpecs[s] = PickSingleConfiguration(
                        bank,
                        minComplexity: profile.minComplexityLevel,
                        maxComplexity: profile.maxComplexityLevel,
                        slot: slots[s],
                        preferRefPresetZero: false,
                        usedStimulusIds: sessionUsedStimulusIds,
                        rng: rng);
                }

                resolvedByBuilding[b] = buildingSpecs;
            }

            return resolvedByBuilding;
        }

        private static BuildingStimulusProfile ResolveEffectiveProfile(BuildingDefinition building, int index, int totalBuildings)
        {
            if (building.stimulusProfile.IsValid)
                return building.stimulusProfile;

            // Default progressive structural complexity bands when a building has no explicit profile yet
            int trials = building.trials != null && building.trials.Length > 0 ? building.trials.Length : 10;
            int required = Mathf.Clamp(building.requiredPieces > 0 ? building.requiredPieces : 5, 1, trials);
            float t = totalBuildings <= 1 ? 0f : index / (float)(totalBuildings - 1);
            int minL = Mathf.Clamp(1 + Mathf.FloorToInt(t * 3f), 1, 4);
            int maxL = Mathf.Clamp(minL + 1, 1, 5);
            return BuildingStimulusProfile.Create(minL, maxL, trials, required);
        }

        private static SlotRequirement[] BuildSlotSchedule(BuildingDefinition building, BuildingStimulusProfile profile)
        {
            // Preserve the approved per-building MATCH/NON_MATCH sequence, axes and nominal angles when present!
            if (building.trials != null && building.trials.Length == profile.targetTrialCount)
            {
                var preserved = new SlotRequirement[building.trials.Length];
                for (int i = 0; i < building.trials.Length; i++)
                {
                    var t = building.trials[i];
                    preserved[i] = new SlotRequirement
                    {
                        StructuralMatch = t.structuralMatch,
                        AxisLabel = ResolveAxisLabel(t.rotationAxis, i),
                        NominalAngleDeg = NormalizeApprovedAngle(t.rotation, i)
                    };
                }
                return preserved;
            }

            // Support future buildings cleanly with zero manually authored trial arrays:
            // balanced MATCH/NON_MATCH alternating sequence with final MATCH completing requiredPieces!
            int count = profile.targetTrialCount;
            int matchesNeeded = profile.requiredMatchingPieces;
            int nonMatchesNeeded = Mathf.Max(0, count - matchesNeeded);
            var generated = new SlotRequirement[count];
            int mPlaced = 0, nmPlaced = 0;

            for (int i = 0; i < count; i++)
            {
                bool isLast = i == count - 1;
                bool match;
                if (isLast && mPlaced < matchesNeeded) match = true;
                else if (mPlaced >= matchesNeeded) match = false;
                else if (nmPlaced >= nonMatchesNeeded) match = true;
                else match = (i % 2 == 1);

                if (match) mPlaced++; else nmPlaced++;
                generated[i] = new SlotRequirement
                {
                    StructuralMatch = match,
                    AxisLabel = ApprovedAxes[i % ApprovedAxes.Length],
                    NominalAngleDeg = ApprovedAngles[(i / 2) % ApprovedAngles.Length]
                };
            }
            return generated;
        }

        private static ResolvedTrialSpec PickSingleConfiguration(
            ShepardMetzlerStimulusBank bank,
            int minComplexity,
            int maxComplexity,
            SlotRequirement slot,
            bool preferRefPresetZero,
            HashSet<string> usedStimulusIds,
            System.Random rng)
        {
            int condFilter = slot.StructuralMatch ? 1 : 2;

            // Search hierarchy strictly inside TRAIN + accepted + matchedPairAccepted:
            // 1. Exact complexity band + exact axis + exact angle + unseen identity
            // 2. Exact complexity band + any axis + exact angle + unseen identity (only if exact axis pool exhausted)
            // 3. Widened complexity band (+/-1) + exact axis + exact angle + unseen identity
            // 4. Full TRAIN bank (1..5) + exact angle + unseen identity
            // NEVER falls back to rejected configs or HELDOUT_ASSESSMENT!
            var candidates = QueryTrainPool(bank, minComplexity, maxComplexity, slot.AxisLabel, slot.NominalAngleDeg, condFilter, usedStimulusIds);
            if (candidates.Count == 0)
                candidates = QueryTrainPool(bank, minComplexity, maxComplexity, null, slot.NominalAngleDeg, condFilter, usedStimulusIds);
            if (candidates.Count == 0)
                candidates = QueryTrainPool(bank, Mathf.Max(1, minComplexity - 1), Mathf.Min(5, maxComplexity + 1), slot.AxisLabel, slot.NominalAngleDeg, condFilter, usedStimulusIds);
            if (candidates.Count == 0)
                candidates = QueryTrainPool(bank, 1, 5, null, slot.NominalAngleDeg, condFilter, usedStimulusIds);
            if (candidates.Count == 0)
                throw new InvalidOperationException($"Banco E4 sem configuração TRAIN aprovada disponível (L{minComplexity}–L{maxComplexity}, match={slot.StructuralMatch}, axis={slot.AxisLabel}, angle={slot.NominalAngleDeg}).");

            // Deterministic quality-aware ranking:
            // For tutorials, strongly prefer refPresetIndex == 0 and highest minCubeVisibleRatio for crystal clarity;
            // For gameplay trials, filter to top readability half and pick deterministically with rng for broad diversity.
            List<TrialPresentationConfig> pool = candidates;
            if (preferRefPresetZero)
            {
                var r0 = candidates.Where(c => c.refPresetIndex == 0).ToList();
                if (r0.Count > 0) pool = r0;
                pool = pool.OrderByDescending(c => c.candMinCubeVisibleRatio + c.refMinCubeVisibleRatio)
                           .ThenBy(c => c.configId, StringComparer.Ordinal)
                           .Take(Mathf.Min(4, pool.Count))
                           .ToList();
            }
            else
            {
                pool = pool.OrderByDescending(c => c.candMinCubeVisibleRatio)
                           .ThenBy(c => c.configId, StringComparer.Ordinal)
                           .Take(Mathf.Max(6, pool.Count / 2))
                           .ToList();
            }

            var chosen = pool[rng.Next(pool.Count)];
            return BuildValidatedSpecAndMarkUsed(bank, chosen, usedStimulusIds);
        }

        private static bool TryResolveFixedProductionBuilding(
            ShepardMetzlerStimulusBank bank,
            BuildingDefinition building,
            BuildingStimulusProfile profile,
            HashSet<string> usedStimulusIds,
            out ResolvedTrialSpec[] resolved)
        {
            resolved = null;
            if (building.trials == null || building.trials.Length != profile.targetTrialCount)
                return false;

            var configMap = new Dictionary<string, TrialPresentationConfig>(bank.usableConfigurations.Length, StringComparer.Ordinal);
            for (int i = 0; i < bank.usableConfigurations.Length; i++)
            {
                var c = bank.usableConfigurations[i];
                if (!string.IsNullOrEmpty(c.configId) && !configMap.ContainsKey(c.configId))
                    configMap.Add(c.configId, c);
            }

            var stagedConfigs = new TrialPresentationConfig[building.trials.Length];
            var localSeen = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < building.trials.Length; i++)
            {
                var t = building.trials[i];
                if (t == null || string.IsNullOrEmpty(t.stimulusId) || string.IsNullOrEmpty(t.presentationConfigId))
                    return false;
                if (!configMap.TryGetValue(t.presentationConfigId, out var cfg))
                    return false;
                if (!string.Equals(cfg.stimulusId, t.stimulusId, StringComparison.Ordinal))
                    return false;
                if (!cfg.accepted || !cfg.matchedPairAccepted ||
                    !string.Equals(cfg.datasetPartition, TrainingPartition, StringComparison.Ordinal))
                    return false;
                if (usedStimulusIds.Contains(cfg.stimulusId) || !localSeen.Add(cfg.stimulusId))
                    return false;
                stagedConfigs[i] = cfg;
            }

            resolved = new ResolvedTrialSpec[stagedConfigs.Length];
            for (int i = 0; i < stagedConfigs.Length; i++)
                resolved[i] = BuildValidatedSpecAndMarkUsed(bank, stagedConfigs[i], usedStimulusIds);
            return true;
        }

        private static ResolvedTrialSpec BuildValidatedSpecAndMarkUsed(
            ShepardMetzlerStimulusBank bank,
            TrialPresentationConfig chosen,
            HashSet<string> usedStimulusIds)
        {
            // Double-check every hard invariant before returning!
            if (!chosen.accepted || !chosen.matchedPairAccepted)
                throw new InvalidOperationException($"Configuração rejeitada bloqueada na seleção: {chosen.configId}");
            if (!string.Equals(chosen.datasetPartition, TrainingPartition, StringComparison.Ordinal))
                throw new InvalidOperationException($"Partição {chosen.datasetPartition} bloqueada na seleção de treino: {chosen.configId}");

            int idIndex = bank.IndexOfIdentity(chosen.stimulusId);
            if (idIndex < 0)
                throw new InvalidOperationException($"Identidade {chosen.stimulusId} não encontrada no banco.");
            var identity = bank.identities[idIndex];
            if (!string.Equals(identity.datasetPartition, TrainingPartition, StringComparison.Ordinal))
                throw new InvalidOperationException($"Identidade {identity.stimulusId} pertence à partição reservada {identity.datasetPartition}.");
            if (identity.properSymmetryOrder != 1 || identity.referenceMesh == null || identity.mirroredMesh == null || !identity.meshCorrespondencePassed)
                throw new InvalidOperationException($"Identidade inválida no banco: {identity.stimulusId}");

            usedStimulusIds.Add(identity.stimulusId);
            return new ResolvedTrialSpec(identity, idIndex, chosen);
        }

        private static List<TrialPresentationConfig> QueryTrainPool(
            ShepardMetzlerStimulusBank bank,
            int minLevel,
            int maxLevel,
            string axisLabel,
            float nominalAngleDeg,
            int conditionFilter,
            HashSet<string> excludeIds)
        {
            var result = new List<TrialPresentationConfig>();
            for (int lv = minLevel; lv <= maxLevel; lv++)
            {
                var part = bank.QueryUsableConfigurations(
                    complexityLevel: lv,
                    cubeCount: 0,
                    rotationAxisLabel: axisLabel,
                    nominalAngleDeg: nominalAngleDeg,
                    conditionFilter: conditionFilter,
                    requiredPartition: TrainingPartition,
                    excludeStimulusIds: excludeIds,
                    requireMatchedPair: true);
                result.AddRange(part);
            }
            return result;
        }

        private static void ValidateBankOrThrow(ShepardMetzlerStimulusBank bank)
        {
            if (bank == null || bank.identities == null || bank.identities.Length == 0 ||
                bank.usableConfigurations == null || bank.usableConfigurations.Length == 0)
            {
                throw new InvalidOperationException("ShepardMetzlerStimulusBank ausente ou vazio.");
            }
        }

        private static string ResolveAxisLabel(TrialAxis axis, int fallbackIndex)
        {
            if (Mathf.Abs(axis.x) > 0.5f) return "X";
            if (Mathf.Abs(axis.y) > 0.5f) return "Y";
            if (Mathf.Abs(axis.z) > 0.5f) return "Z";
            return ApprovedAxes[fallbackIndex % ApprovedAxes.Length];
        }

        private static float NormalizeApprovedAngle(float angleDeg, int fallbackIndex)
        {
            for (int i = 0; i < ApprovedAngles.Length; i++)
                if (Mathf.Abs(ApprovedAngles[i] - angleDeg) < 1f)
                    return ApprovedAngles[i];
            return ApprovedAngles[fallbackIndex % ApprovedAngles.Length];
        }
    }
}
