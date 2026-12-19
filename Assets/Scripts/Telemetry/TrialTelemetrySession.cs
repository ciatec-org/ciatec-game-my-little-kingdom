using System;
using System.Globalization;
using MeuPequenoReino.Core;

namespace MeuPequenoReino.Telemetry
{
    /// <summary>Records observations from one game session on the game thread.</summary>
    public sealed class TrialTelemetrySession
    {
        readonly TelemetrySessionRecord record;
        readonly TrialTelemetryJsonStore store;
        TelemetryTrialRecord activeTrial;
        double? pauseStarted;
        double pausedSeconds;
        bool ended, endSaved;

        public TrialTelemetrySession(string gameVersion, string persistentDataPath)
        {
            record = new TelemetrySessionRecord
            {
                session_id = Guid.NewGuid().ToString("N"),
                game_version = gameVersion,
                started_at_utc = UtcTimestamp()
            };
            store = new TrialTelemetryJsonStore(persistentDataPath, record.session_id);
            store.Save(record);
        }

        public void BeginTrial(string buildingId, int candidateIndex, int modelId, bool structuralMatch, float rotation,
            string rotationAxis, double now) =>
            BeginTrial(buildingId, candidateIndex, modelId, structuralMatch, rotation, rotationAxis, now,
                string.Empty, string.Empty, string.Empty, 0, rotation, 0);

        public void BeginTrial(string buildingId, int candidateIndex, int modelId, bool structuralMatch, float rotation,
            string rotationAxis, double now,
            string catalogVersion, string stimulusId, string presentationConfigId,
            int referenceOrientationPreset, float effectiveDisparityDegrees, int provisionalComplexityLevel)
        {
            if (ended)
                return;
            InterruptActiveTrial(now);
            pausedSeconds = 0;
            activeTrial = new TelemetryTrialRecord
            {
                trial_id = Guid.NewGuid().ToString("N"),
                trial_index = record.trials.Count + 1,
                building_id = buildingId,
                candidate_index = candidateIndex,
                started_at_utc = UtcTimestamp(),
                model_id = modelId,
                condition = structuralMatch ? "rotated" : "mirrored_rotated",
                rotation_angle_degrees = rotation,
                rotation_axis = rotationAxis,
                expected_answer = Answer(structuralMatch),
                stimulus_catalog_version = catalogVersion ?? string.Empty,
                stimulus_id = stimulusId ?? string.Empty,
                presentation_config_id = presentationConfigId ?? string.Empty,
                reference_orientation_preset = referenceOrientationPreset,
                effective_disparity_degrees = effectiveDisparityDegrees,
                provisional_complexity_level = provisionalComplexityLevel,
                status = "in_progress"
            };
            record.trials.Add(activeTrial);
            store.Save(record);
        }

        public void RecordAttempt(bool serves, bool correct, double elapsedSeconds, AnswerScore score)
        {
            if (activeTrial == null || pauseStarted.HasValue)
                return;
            activeTrial.attempts.Add(new TelemetryAttemptRecord
            {
                attempt_index = activeTrial.attempts.Count + 1,
                player_answer = Answer(serves),
                is_correct = correct,
                response_time_ms = Milliseconds(elapsedSeconds),
                streak_before = score.StreakBefore,
                streak_after = score.StreakAfter,
                base_points = score.BasePoints,
                streak_multiplier = score.Multiplier,
                points_earned = score.PointsEarned
            });
            if (correct)
                CloseActiveTrial("completed");
            store.Save(record);
        }

        public void PauseTrial(double now)
        {
            if (activeTrial != null && !pauseStarted.HasValue)
                pauseStarted = now;
        }

        public void ResumeTrial(double now)
        {
            if (!pauseStarted.HasValue)
                return;
            AccumulatePause(now);
            store.Save(record);
        }

        public void InterruptTrial(double now)
        {
            if (InterruptActiveTrial(now))
                store.Save(record);
        }

        public void End(double now)
        {
            if (!ended)
            {
                InterruptActiveTrial(now);
                ended = true;
            }
            if (!endSaved)
                endSaved = store.Save(record);
        }

        bool InterruptActiveTrial(double now)
        {
            if (activeTrial == null)
                return false;
            AccumulatePause(now);
            CloseActiveTrial("interrupted");
            return true;
        }

        void CloseActiveTrial(string status)
        {
            activeTrial.ended_at_utc = UtcTimestamp();
            activeTrial.status = status;
            activeTrial = null;
        }

        void AccumulatePause(double now)
        {
            if (!pauseStarted.HasValue)
                return;
            pausedSeconds += now - pauseStarted.Value;
            activeTrial.paused_duration_ms = Milliseconds(pausedSeconds);
            pauseStarted = null;
        }

        static string UtcTimestamp() => DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture);

        static string Answer(bool serves) => serves ? "SERVE" : "NAO_SERVE";

        static long Milliseconds(double seconds) => (long)Math.Round(seconds * 1000, MidpointRounding.AwayFromZero);
    }
}
