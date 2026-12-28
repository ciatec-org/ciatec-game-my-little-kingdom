using System;
using System.Collections.Generic;
using MeuPequenoReino.Core;
using MeuPequenoReino.StimulusBank;
using UnityEngine;

namespace MeuPequenoReino
{
    [CreateAssetMenu(menuName = "Meu Pequeno Reino/Reino")]
    public sealed class KingdomDefinition : ScriptableObject
    {
        public BuildingDefinition[] buildings;
        public BuildingDefinition firstBuilding;
        public string villageScene = "Village";

        [Header("Banco de Estímulos E4/E5 e Política Determinística")]
        public ShepardMetzlerStimulusBank stimulusBank;
        public int stimulusSelectionSeed = DeterministicStimulusSelector.DefaultSessionSeed;

        public bool UsesStimulusBank =>
            stimulusBank != null &&
            stimulusBank.identities != null &&
            stimulusBank.identities.Length > 0 &&
            stimulusBank.usableConfigurations != null &&
            stimulusBank.usableConfigurations.Length > 0;

        public int IndexOf(BuildingDefinition building) => Array.IndexOf(buildings, building);

        public GameSession CreateSession(ScoringRules scoring = null) => CreateSession(scoring, resolvedTrials: null);

        public GameSession CreateSession(ScoringRules scoring, ResolvedTrialSpec[][] resolvedTrials)
        {
            var rules = new BuildingRules[buildings?.Length ?? 0];
            for (int i = 0; i < rules.Length; i++)
            {
                var building = buildings[i];
                int? prerequisite = building.prerequisite == null ? (int?)null : IndexOf(building.prerequisite);
                bool[] matches;
                if (resolvedTrials != null && i < resolvedTrials.Length && resolvedTrials[i] != null && resolvedTrials[i].Length > 0)
                    matches = Array.ConvertAll(resolvedTrials[i], spec => spec.StructuralMatch);
                else
                    matches = Array.ConvertAll(building.trials, trial => trial.structuralMatch);
                rules[i] = new BuildingRules(building.requiredPieces, prerequisite, matches);
            }
            return new GameSession(rules, scoring);
        }

        /// <summary>
        /// Deterministically resolves production trials across all buildings from the approved E4 stimulus bank
        /// via the pluggable selection provider, keeping geometric identities decoupled from individual buildings.
        /// </summary>
        public ResolvedTrialSpec[][] ResolveSessionTrials(
            out ResolvedTrialSpec[] tutorialCases,
            int? seedOverride = null,
            IStimulusSelectionProvider provider = null)
        {
            if (!UsesStimulusBank)
            {
                tutorialCases = Array.Empty<ResolvedTrialSpec>();
                return null;
            }

            var selector = provider ?? new DeterministicStimulusSelector();
            int seed = seedOverride ?? stimulusSelectionSeed;
            var usedStimulusIds = new HashSet<string>(StringComparer.Ordinal);
            var resolved = selector.ResolveKingdomTrials(this, stimulusBank, seed, usedStimulusIds);
            tutorialCases = selector.SelectTutorialCases(stimulusBank, seed, usedStimulusIds);
            return resolved;
        }

        public TrialDefinition GetTrial(GameSession session) => buildings[session.CurrentBuilding].trials[session.CandidateIndex];
    }
}
