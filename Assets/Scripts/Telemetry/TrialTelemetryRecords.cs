using System;
using System.Collections.Generic;

namespace MeuPequenoReino.Telemetry
{
    [Serializable]
    public sealed class TelemetrySessionRecord
    {
        public const string CurrentSchemaVersion = "2.0";

        public string schema_version = CurrentSchemaVersion;
        public string session_id;
        public string game_version;
        public string started_at_utc;
        public List<TelemetryTrialRecord> trials = new List<TelemetryTrialRecord>();
    }

    [Serializable]
    public sealed class TelemetryTrialRecord
    {
        public string trial_id;
        public int trial_index;
        public string building_id;
        public int candidate_index;
        public string started_at_utc;
        public string ended_at_utc = string.Empty;
        public int model_id;
        public string condition;
        public float rotation_angle_degrees;
        public string rotation_axis;
        public string expected_answer;
        // Provisionally preserved additive E5 stimulus-bank provenance fields (pending supervisor clarification; no new fields added).
        // schema_version was incremented to "2.0" because model_id now indexes e4-bank-1.0.0 instead of legacy 0..49 TrialModel IDs.
        public string stimulus_catalog_version = string.Empty;
        public string stimulus_id = string.Empty;
        public string presentation_config_id = string.Empty;
        public int reference_orientation_preset;
        public float effective_disparity_degrees;
        public int provisional_complexity_level;
        public List<TelemetryAttemptRecord> attempts = new List<TelemetryAttemptRecord>();
        public long paused_duration_ms;
        public string status;
    }

    [Serializable]
    public sealed class TelemetryAttemptRecord
    {
        public int attempt_index;
        public string player_answer;
        public bool is_correct;
        public long response_time_ms;
        public int streak_before;
        public int streak_after;
        public int base_points;
        public float streak_multiplier;
        public double points_earned;
    }
}
