using System.Collections.Generic;
using MeuPequenoReino.Core;

namespace MeuPequenoReino
{
    public enum GreatBookProjectStatus
    {
        Locked,
        Available,
        InProgress,
        Completed
    }

    /// <summary>
    /// Immutable read-only projection of a construction's live state derived strictly from GameSession
    /// and KingdomDefinition (single source of truth; no parallel construction state machine).
    /// </summary>
    public readonly struct GreatBookProjectEntry
    {
        public readonly bool IsInitialHouse;
        public readonly int BuildingIndex;
        public readonly BuildingDefinition Building;
        public readonly string ProjectId;
        public readonly string DisplayName;
        public readonly GreatBookProjectStatus Status;
        public readonly int CompletedUnits;
        public readonly int RequiredUnits;
        public readonly int PrerequisiteBuildingIndex;
        public readonly BuildingDefinition PrerequisiteBuilding;
        public readonly GreatBookProjectStatus PrerequisiteStatus;
        public readonly bool CanStart;
        public readonly bool CanResume;
        public readonly bool CanOpenObservatory;

        public float ProgressNormalized =>
            Status == GreatBookProjectStatus.Completed
                ? 1f
                : (RequiredUnits > 0 ? (float)CompletedUnits / RequiredUnits : 0f);

        public GreatBookProjectEntry(
            bool isInitialHouse,
            int buildingIndex,
            BuildingDefinition building,
            string projectId,
            string displayName,
            GreatBookProjectStatus status,
            int completedUnits,
            int requiredUnits,
            int prerequisiteBuildingIndex,
            BuildingDefinition prerequisiteBuilding,
            GreatBookProjectStatus prerequisiteStatus,
            bool canStart,
            bool canResume,
            bool canOpenObservatory)
        {
            IsInitialHouse = isInitialHouse;
            BuildingIndex = buildingIndex;
            Building = building;
            ProjectId = projectId;
            DisplayName = displayName;
            Status = status;
            CompletedUnits = completedUnits;
            RequiredUnits = requiredUnits;
            PrerequisiteBuildingIndex = prerequisiteBuildingIndex;
            PrerequisiteBuilding = prerequisiteBuilding;
            PrerequisiteStatus = prerequisiteStatus;
            CanStart = canStart;
            CanResume = canResume;
            CanOpenObservatory = canOpenObservatory;
        }
    }

    public static class GreatBookProjectModel
    {
        public const string InitialHouseProjectId = "CasaInicial";

        public static GreatBookProjectStatus EvaluateBuildingStatus(GameSession session, int buildingIndex)
        {
            if (session == null || buildingIndex < 0)
                return GreatBookProjectStatus.Locked;

            if (session.IsBuilt(buildingIndex))
                return GreatBookProjectStatus.Completed;

            bool activeOrPartiallyBuilt =
                (session.CurrentBuilding == buildingIndex && (session.Paused || session.Pieces(buildingIndex) > 0)) ||
                session.Pieces(buildingIndex) > 0;
            if (activeOrPartiallyBuilt)
                return GreatBookProjectStatus.InProgress;

            return session.IsUnlocked(buildingIndex)
                ? GreatBookProjectStatus.Available
                : GreatBookProjectStatus.Locked;
        }

        public static void BuildCatalog(
            GameSession session,
            KingdomDefinition kingdom,
            List<GreatBookProjectEntry> destination,
            string initialHouseName = "Primeira Casa")
        {
            destination.Clear();
            if (session == null)
                return;

            // Include the initial tutorial house as a completed project once constructed through the tutorial.
            if (session.InitialTutorialHouseBuilt)
            {
                destination.Add(new GreatBookProjectEntry(
                    isInitialHouse: true,
                    buildingIndex: -1,
                    building: null,
                    projectId: InitialHouseProjectId,
                    displayName: string.IsNullOrWhiteSpace(initialHouseName) ? "Primeira Casa" : initialHouseName,
                    status: GreatBookProjectStatus.Completed,
                    completedUnits: 0,
                    requiredUnits: 0,
                    prerequisiteBuildingIndex: -1,
                    prerequisiteBuilding: null,
                    prerequisiteStatus: GreatBookProjectStatus.Completed,
                    canStart: false,
                    canResume: false,
                    canOpenObservatory: false));
            }

            if (kingdom == null || kingdom.buildings == null)
                return;

            bool hasActiveConstruction = session.CurrentBuilding >= 0 || session.Paused;

            for (int i = 0; i < kingdom.buildings.Length; i++)
            {
                var def = kingdom.buildings[i];
                if (def == null)
                    continue;

                var status = EvaluateBuildingStatus(session, i);
                int prereqIdx = def.prerequisite != null ? kingdom.IndexOf(def.prerequisite) : -1;
                var prereqStatus = prereqIdx >= 0
                    ? EvaluateBuildingStatus(session, prereqIdx)
                    : GreatBookProjectStatus.Completed;

                bool canStart = status == GreatBookProjectStatus.Available && !hasActiveConstruction;
                bool canResume = status == GreatBookProjectStatus.InProgress && session.Paused && session.CurrentBuilding == i;
                bool canOpenObservatory = status == GreatBookProjectStatus.Completed && def.opensObservatory;

                destination.Add(new GreatBookProjectEntry(
                    isInitialHouse: false,
                    buildingIndex: i,
                    building: def,
                    projectId: def.id,
                    displayName: string.IsNullOrWhiteSpace(def.displayName) ? def.id : def.displayName,
                    status: status,
                    completedUnits: session.Pieces(i),
                    requiredUnits: def.requiredPieces,
                    prerequisiteBuildingIndex: prereqIdx,
                    prerequisiteBuilding: prereqIdx >= 0 ? kingdom.buildings[prereqIdx] : null,
                    prerequisiteStatus: prereqStatus,
                    canStart: canStart,
                    canResume: canResume,
                    canOpenObservatory: canOpenObservatory));
            }
        }

        public static int ChooseInitialSelectionIndex(IReadOnlyList<GreatBookProjectEntry> entries, GameSession session)
        {
            if (entries == null || entries.Count == 0)
                return -1;

            // 1. Prioritize an active paused construction ready to resume.
            if (session != null && session.CurrentBuilding >= 0)
            {
                for (int i = 0; i < entries.Count; i++)
                    if (!entries[i].IsInitialHouse && entries[i].BuildingIndex == session.CurrentBuilding)
                        return i;
            }

            // 2. Otherwise highlight the first in-progress project if any.
            for (int i = 0; i < entries.Count; i++)
                if (entries[i].Status == GreatBookProjectStatus.InProgress)
                    return i;

            // 3. Otherwise highlight the first available project ready to start.
            for (int i = 0; i < entries.Count; i++)
                if (entries[i].Status == GreatBookProjectStatus.Available)
                    return i;

            return 0;
        }
    }
}
