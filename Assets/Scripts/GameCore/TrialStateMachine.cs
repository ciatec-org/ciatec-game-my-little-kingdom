using System;

namespace MeuPequenoReino.Core
{
    public enum TrialState
    {
        TRIAL_SETUP,
        TRIAL_ACTIVE,
        RESPONSE_RECEIVED,
        FEEDBACK,
        TRIAL_END
    }

    public enum TrialType
    {
        TRAINING,
        VALID
    }

    /// <summary>Controls the phases of one trial, including any retries.</summary>
    public sealed class TrialStateMachine
    {
        bool responseWasCorrect;

        public TrialType Type { get; }
        public TrialState State { get; private set; } = TrialState.TRIAL_SETUP;

        public TrialStateMachine(TrialType type)
        {
            if (type != TrialType.TRAINING && type != TrialType.VALID)
                throw new ArgumentOutOfRangeException(nameof(type), type, "Tipo de ensaio inválido.");

            Type = type;
        }

        public bool TryActivate() => TryTransition(TrialState.TRIAL_SETUP, TrialState.TRIAL_ACTIVE);

        public bool TryInterrupt() => TryTransition(TrialState.TRIAL_ACTIVE, TrialState.TRIAL_END);

        /// <summary>Accepts one response per active phase. The caller owns the response record and timing.</summary>
        public bool TryReceiveResponse() => TryTransition(TrialState.TRIAL_ACTIVE, TrialState.RESPONSE_RECEIVED);

        public bool TryBeginFeedback(bool isCorrect)
        {
            if (!TryTransition(TrialState.RESPONSE_RECEIVED, TrialState.FEEDBACK))
                return false;

            responseWasCorrect = isCorrect;
            return true;
        }

        /// <summary>An incorrect response reopens the same trial after feedback.</summary>
        public bool TryFinishFeedback() => TryTransition(TrialState.FEEDBACK,
            responseWasCorrect ? TrialState.TRIAL_END : TrialState.TRIAL_ACTIVE);

        bool TryTransition(TrialState from, TrialState to)
        {
            if (State != from)
                return false;

            State = to;
            return true;
        }
    }
}
