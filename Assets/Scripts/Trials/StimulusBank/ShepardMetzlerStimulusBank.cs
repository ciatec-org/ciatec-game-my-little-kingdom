using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace MeuPequenoReino.StimulusBank
{
    /// <summary>
    /// Master E4 Scalable Shepard-Metzler Stimulus Bank ScriptableObject.
    /// Separates Geometric Identities, Validated Trial Presentation Configurations,
    /// and Uncalibrated Future Empirical Estimates with deterministic retrieval and filtering.
    ///
    /// Experimental — not integrated into playable Kingdom.asset or production telemetry v1.0.
    /// </summary>
    [MovedFrom(true, "MeuPequenoReino.Experimental.StimulusRedesign")]
    [CreateAssetMenu(fileName = "ShepardMetzlerStimulusBank", menuName = "Meu Pequeno Reino/Banco de Estímulos/Shepard-Metzler Stimulus Bank")]
    public sealed class ShepardMetzlerStimulusBank : ScriptableObject
    {
        public const string CurrentCatalogVersion = "e4-bank-1.0.0";

        [Header("Versão e Reprodutibilidade")]
        public string catalogVersion = CurrentCatalogVersion;
        public int generationSeed = 20260401;
        public string stimulusFamily = "simplified_shepard_metzler";

        [Header("Padrão Visual Aprovado (E3)")]
        public Material approvedSlateBlueMaterial;
        public StimulusCameraConfig standardizedCamera;

        [Header("Conceito A — Identidades Geométricas Únicas")]
        public GeometricIdentityRecord[] identities = Array.Empty<GeometricIdentityRecord>();

        [Header("Conceito B — Configurações de Apresentação Validadas (Pares Casados)")]
        public TrialPresentationConfig[] usableConfigurations = Array.Empty<TrialPresentationConfig>();

        [Header("Amostra de Configurações Rejeitadas (Para Inspeção na Galeria)")]
        public TrialPresentationConfig[] rejectedSampleConfigurations = Array.Empty<TrialPresentationConfig>();

        [Header("Conceito C — Estimativas Empíricas Futuras (Não Calibradas em E4)")]
        public EmpiricalItemEstimate[] empiricalEstimates = Array.Empty<EmpiricalItemEstimate>();

        [Header("Resumo de Cobertura e Auditoria")]
        public BankCoverageSummary coverageSummary;

        private Dictionary<string, int> idLookup;

        private void EnsureLookup()
        {
            if (idLookup != null && idLookup.Count == identities.Length)
                return;
            idLookup = new Dictionary<string, int>(identities.Length, StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < identities.Length; i++)
            {
                if (!string.IsNullOrEmpty(identities[i].stimulusId))
                    idLookup[identities[i].stimulusId] = i;
            }
        }

        public bool TryFindIdentity(string stimulusId, out GeometricIdentityRecord record)
        {
            EnsureLookup();
            if (!string.IsNullOrEmpty(stimulusId) && idLookup.TryGetValue(stimulusId, out int idx))
            {
                record = identities[idx];
                return true;
            }
            record = default;
            return false;
        }

        public int IndexOfIdentity(string stimulusId)
        {
            EnsureLookup();
            return !string.IsNullOrEmpty(stimulusId) && idLookup.TryGetValue(stimulusId, out int idx) ? idx : -1;
        }

        /// <summary>
        /// Deterministic identity filter supporting complexity level, cube count, dataset partition
        /// (preventing held-out leakage into training), search substring, and exposure exclusion.
        /// </summary>
        public List<GeometricIdentityRecord> QueryIdentities(
            int complexityLevel = 0,
            int cubeCount = 0,
            string requiredPartition = null,
            string idSubstring = null,
            HashSet<string> excludeStimulusIds = null)
        {
            var result = new List<GeometricIdentityRecord>();
            if (identities == null) return result;

            for (int i = 0; i < identities.Length; i++)
            {
                var id = identities[i];
                if (complexityLevel > 0 && id.provisionalComplexityLevel != complexityLevel) continue;
                if (cubeCount > 0 && id.cubeCount != cubeCount) continue;
                if (!string.IsNullOrEmpty(requiredPartition) && !string.Equals(id.datasetPartition, requiredPartition, StringComparison.OrdinalIgnoreCase)) continue;
                if (!string.IsNullOrEmpty(idSubstring) && id.stimulusId.IndexOf(idSubstring, StringComparison.OrdinalIgnoreCase) < 0) continue;
                if (excludeStimulusIds != null && excludeStimulusIds.Contains(id.stimulusId)) continue;
                result.Add(id);
            }
            return result;
        }

        /// <summary>
        /// Deterministic presentation configuration filter for future adaptive selection
        /// across structural complexity, angular disparity, rotation axis, condition,
        /// dataset partition, and previous exposure.
        /// </summary>
        public List<TrialPresentationConfig> QueryUsableConfigurations(
            int complexityLevel = 0,
            int cubeCount = 0,
            string rotationAxisLabel = null,
            float nominalAngleDeg = -1f,
            int conditionFilter = 0, // 0=Any, 1=MATCH only, 2=NON_MATCH only
            string requiredPartition = null,
            HashSet<string> excludeStimulusIds = null,
            bool requireMatchedPair = true)
        {
            var result = new List<TrialPresentationConfig>();
            if (usableConfigurations == null) return result;

            for (int i = 0; i < usableConfigurations.Length; i++)
            {
                var cfg = usableConfigurations[i];
                if (!cfg.accepted) continue;
                if (requireMatchedPair && !cfg.matchedPairAccepted) continue;
                if (complexityLevel > 0 && cfg.provisionalComplexityLevel != complexityLevel) continue;
                if (cubeCount > 0 && cfg.cubeCount != cubeCount) continue;
                if (!string.IsNullOrEmpty(rotationAxisLabel) && !string.Equals(cfg.rotationAxisLabel, rotationAxisLabel, StringComparison.OrdinalIgnoreCase)) continue;
                if (nominalAngleDeg >= 0f && Mathf.Abs(cfg.nominalAngleDeg - nominalAngleDeg) > 0.5f) continue;
                if (conditionFilter == 1 && cfg.isMirrored) continue;
                if (conditionFilter == 2 && !cfg.isMirrored) continue;
                if (!string.IsNullOrEmpty(requiredPartition) && !string.Equals(cfg.datasetPartition, requiredPartition, StringComparison.OrdinalIgnoreCase)) continue;
                if (excludeStimulusIds != null && excludeStimulusIds.Contains(cfg.stimulusId)) continue;
                result.Add(cfg);
            }
            return result;
        }

        public List<TrialPresentationConfig> GetConfigurationsForStimulus(string stimulusId, bool includeRejectedSamples = false)
        {
            var list = new List<TrialPresentationConfig>();
            if (usableConfigurations != null)
            {
                for (int i = 0; i < usableConfigurations.Length; i++)
                    if (string.Equals(usableConfigurations[i].stimulusId, stimulusId, StringComparison.Ordinal))
                        list.Add(usableConfigurations[i]);
            }
            if (includeRejectedSamples && rejectedSampleConfigurations != null)
            {
                for (int i = 0; i < rejectedSampleConfigurations.Length; i++)
                    if (string.Equals(rejectedSampleConfigurations[i].stimulusId, stimulusId, StringComparison.Ordinal))
                        list.Add(rejectedSampleConfigurations[i]);
            }
            return list;
        }

        /// <summary>
        /// Deterministically samples a validated configuration using an explicit seed without touching UnityEngine.Random.
        /// </summary>
        public bool TrySampleDeterministicConfiguration(
            int seed,
            out TrialPresentationConfig sampled,
            int complexityLevel = 0,
            int cubeCount = 0,
            string rotationAxisLabel = null,
            float nominalAngleDeg = -1f,
            int conditionFilter = 0,
            string requiredPartition = "TRAIN",
            HashSet<string> excludeStimulusIds = null)
        {
            var pool = QueryUsableConfigurations(
                complexityLevel, cubeCount, rotationAxisLabel, nominalAngleDeg, conditionFilter, requiredPartition, excludeStimulusIds);
            if (pool.Count == 0)
            {
                sampled = default;
                return false;
            }
            var rng = new System.Random(seed);
            sampled = pool[rng.Next(pool.Count)];
            return true;
        }
    }
}
