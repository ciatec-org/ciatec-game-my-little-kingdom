using System;
using MeuPequenoReino.Core;
using NUnit.Framework;

namespace MeuPequenoReino.Tests
{
    public sealed class TrialStateMachineTests
    {
        [TestCase(TrialType.TRAINING)]
        [TestCase(TrialType.VALID)]
        public void StartsInSetupWithChosenType(TrialType type)
        {
            var trial = new TrialStateMachine(type);

            Assert.That(trial.State, Is.EqualTo(TrialState.TRIAL_SETUP));
            Assert.That(trial.Type, Is.EqualTo(type));
        }

        [TestCase(TrialType.TRAINING)]
        [TestCase(TrialType.VALID)]
        public void CorrectResponseCompletesTrialOnlyAfterFeedback(TrialType type)
        {
            var trial = new TrialStateMachine(type);

            Assert.That(trial.TryActivate(), Is.True);
            Assert.That(trial.State, Is.EqualTo(TrialState.TRIAL_ACTIVE));
            Assert.That(trial.TryReceiveResponse(), Is.True);
            Assert.That(trial.State, Is.EqualTo(TrialState.RESPONSE_RECEIVED));
            Assert.That(trial.TryBeginFeedback(true), Is.True);
            Assert.That(trial.State, Is.EqualTo(TrialState.FEEDBACK));
            Assert.That(trial.TryFinishFeedback(), Is.True);
            Assert.That(trial.State, Is.EqualTo(TrialState.TRIAL_END));
            Assert.That(trial.Type, Is.EqualTo(type));
        }

        [Test]
        public void RejectsResponseDuringSetup()
        {
            var trial = new TrialStateMachine(TrialType.VALID);

            Assert.That(trial.TryReceiveResponse(), Is.False);
            Assert.That(trial.State, Is.EqualTo(TrialState.TRIAL_SETUP));
            Assert.That(trial.TryActivate(), Is.True);
            Assert.That(trial.TryReceiveResponse(), Is.True);
        }

        [Test]
        public void RejectsDuplicateResponseBeforeAndDuringFeedback()
        {
            var trial = new TrialStateMachine(TrialType.VALID);
            Assert.That(trial.TryActivate(), Is.True);
            Assert.That(trial.TryReceiveResponse(), Is.True);

            Assert.That(trial.TryReceiveResponse(), Is.False);
            Assert.That(trial.State, Is.EqualTo(TrialState.RESPONSE_RECEIVED));

            Assert.That(trial.TryBeginFeedback(true), Is.True);
            Assert.That(trial.TryReceiveResponse(), Is.False);
            Assert.That(trial.State, Is.EqualTo(TrialState.FEEDBACK));
            Assert.That(trial.TryFinishFeedback(), Is.True);
            Assert.That(trial.State, Is.EqualTo(TrialState.TRIAL_END));
        }

        [Test]
        public void RejectsOutOfOrderTransitionsWithoutChangingTheOutcome()
        {
            var trial = new TrialStateMachine(TrialType.VALID);

            Assert.That(trial.TryBeginFeedback(true), Is.False);
            Assert.That(trial.TryFinishFeedback(), Is.False);
            Assert.That(trial.State, Is.EqualTo(TrialState.TRIAL_SETUP));

            Assert.That(trial.TryActivate(), Is.True);
            Assert.That(trial.TryActivate(), Is.False);
            Assert.That(trial.TryBeginFeedback(true), Is.False);
            Assert.That(trial.TryFinishFeedback(), Is.False);
            Assert.That(trial.State, Is.EqualTo(TrialState.TRIAL_ACTIVE));

            Assert.That(trial.TryReceiveResponse(), Is.True);
            Assert.That(trial.TryActivate(), Is.False);
            Assert.That(trial.TryFinishFeedback(), Is.False);
            Assert.That(trial.State, Is.EqualTo(TrialState.RESPONSE_RECEIVED));

            Assert.That(trial.TryBeginFeedback(false), Is.True);
            Assert.That(trial.TryActivate(), Is.False);
            Assert.That(trial.TryBeginFeedback(true), Is.False);
            Assert.That(trial.State, Is.EqualTo(TrialState.FEEDBACK));
            Assert.That(trial.TryFinishFeedback(), Is.True);
            Assert.That(trial.State, Is.EqualTo(TrialState.TRIAL_ACTIVE));
        }

        [Test]
        public void AllowsMultipleRetriesWithinTheSameTrialUntilCorrect()
        {
            var trial = new TrialStateMachine(TrialType.VALID);
            Assert.That(trial.TryActivate(), Is.True);

            for (int attempt = 0; attempt < 2; attempt++)
            {
                Assert.That(trial.TryReceiveResponse(), Is.True);
                Assert.That(trial.TryBeginFeedback(false), Is.True);
                Assert.That(trial.TryFinishFeedback(), Is.True);
                Assert.That(trial.State, Is.EqualTo(TrialState.TRIAL_ACTIVE));
                Assert.That(trial.TryActivate(), Is.False);
            }

            Assert.That(trial.TryReceiveResponse(), Is.True);
            Assert.That(trial.TryBeginFeedback(true), Is.True);
            Assert.That(trial.TryFinishFeedback(), Is.True);
            Assert.That(trial.State, Is.EqualTo(TrialState.TRIAL_END));
        }

        [Test]
        public void RejectsResponsesAndTransitionsAfterCompletion()
        {
            var trial = new TrialStateMachine(TrialType.VALID);
            Assert.That(trial.TryActivate(), Is.True);
            Assert.That(trial.TryReceiveResponse(), Is.True);
            Assert.That(trial.TryBeginFeedback(true), Is.True);
            Assert.That(trial.TryFinishFeedback(), Is.True);

            Assert.That(trial.TryReceiveResponse(), Is.False);
            Assert.That(trial.TryActivate(), Is.False);
            Assert.That(trial.TryBeginFeedback(false), Is.False);
            Assert.That(trial.TryFinishFeedback(), Is.False);
            Assert.That(trial.State, Is.EqualTo(TrialState.TRIAL_END));
        }

        [Test]
        public void OnlyActiveTrialCanBeInterrupted()
        {
            var trial = new TrialStateMachine(TrialType.VALID);
            Assert.That(trial.TryInterrupt(), Is.False);
            Assert.That(trial.TryActivate(), Is.True);
            Assert.That(trial.TryInterrupt(), Is.True);
            Assert.That(trial.State, Is.EqualTo(TrialState.TRIAL_END));
            Assert.That(trial.TryInterrupt(), Is.False);
            Assert.That(trial.TryReceiveResponse(), Is.False);

            var responding = new TrialStateMachine(TrialType.VALID);
            responding.TryActivate();
            responding.TryReceiveResponse();
            Assert.That(responding.TryInterrupt(), Is.False);
            responding.TryBeginFeedback(false);
            Assert.That(responding.TryInterrupt(), Is.False);
            Assert.That(responding.TryFinishFeedback(), Is.True);
            Assert.That(responding.TryInterrupt(), Is.True);
        }

        [Test]
        public void RejectsUnknownTrialType()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new TrialStateMachine((TrialType)2));
        }
    }
}
