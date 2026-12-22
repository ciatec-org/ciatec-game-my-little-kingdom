using System;
using MeuPequenoReino.Core;
using NUnit.Framework;

namespace MeuPequenoReino.Tests
{
    public sealed class GameSessionTests
    {
        [Test]
        public void DependentBuildingUnlocksAfterPrerequisiteIsCompleted()
        {
            var session = new GameSession(new[]
            {
                new BuildingRules(1, null, new[] { true }),
                new BuildingRules(1, 0, new[] { true })
            });

            Assert.That(session.IsUnlocked(0), Is.True);
            Assert.That(session.IsUnlocked(1), Is.False);
            Assert.That(session.StartBuilding(1), Is.False);

            Assert.That(session.StartBuilding(0), Is.True);
            Assert.That(session.ApplyCorrectAnswer(), Is.EqualTo(AnswerResult.BuildingCompleted));

            Assert.That(session.IsUnlocked(1), Is.True);
            Assert.That(session.StartBuilding(1), Is.True);
            Assert.That(session.CurrentBuilding, Is.EqualTo(1));
        }

        [Test]
        public void PauseAndResumePreserveBuildingTrialAndPieces()
        {
            var session = new GameSession(new[]
            {
                new BuildingRules(2, null, new[] { true, false, true }),
                new BuildingRules(1, null, new[] { true })
            });

            Assert.That(session.StartBuilding(0), Is.True);
            Assert.That(session.ApplyCorrectAnswer(), Is.EqualTo(AnswerResult.NextTrial));
            Assert.That(session.Pause(), Is.True);
            Assert.That(session.Paused, Is.True);
            Assert.That(session.Screen, Is.EqualTo(GameScreen.Village));
            Assert.That(session.StartBuilding(1), Is.False);
            Assert.Throws<InvalidOperationException>(() => session.ApplyCorrectAnswer());

            Assert.That(session.Resume(), Is.True);
            Assert.That(session.Paused, Is.False);
            Assert.That(session.Screen, Is.EqualTo(GameScreen.Trial));
            Assert.That(session.CurrentBuilding, Is.Zero);
            Assert.That(session.CandidateIndex, Is.EqualTo(1));
            Assert.That(session.Pieces(0), Is.EqualTo(1));
            Assert.That(session.IsCorrect(false), Is.True);
        }

        [Test]
        public void BuildingCompletesOnlyAfterRequiredMatchingPieces()
        {
            var session = new GameSession(new[]
            {
                new BuildingRules(2, null, new[] { true, false, true })
            });

            Assert.That(session.StartBuilding(0), Is.True);
            Assert.That(session.IsCorrect(true), Is.True);
            Assert.That(session.ApplyCorrectAnswer(), Is.EqualTo(AnswerResult.NextTrial));
            Assert.That(session.IsCorrect(true), Is.False);
            Assert.That(session.IsCorrect(false), Is.True);
            Assert.That(session.ApplyCorrectAnswer(), Is.EqualTo(AnswerResult.NextTrial));
            Assert.That(session.CandidateIndex, Is.EqualTo(2));
            Assert.That(session.Pieces(0), Is.EqualTo(1));
            Assert.That(session.IsBuilt(0), Is.False);

            Assert.That(session.IsCorrect(true), Is.True);
            Assert.That(session.ApplyCorrectAnswer(), Is.EqualTo(AnswerResult.BuildingCompleted));
            Assert.That(session.IsBuilt(0), Is.True);
            Assert.That(session.Pieces(0), Is.EqualTo(2));
            Assert.That(session.CompletedBuildings, Is.EqualTo(1));
            Assert.That(session.CurrentBuilding, Is.EqualTo(-1));
            Assert.That(session.CandidateIndex, Is.Zero);
            Assert.That(session.Screen, Is.EqualTo(GameScreen.BuildingComplete));
            Assert.That(session.StartBuilding(0), Is.False);
        }

        [Test]
        public void SessionCompletesOnlyAfterAllBuildingsAreCompleted()
        {
            var session = new GameSession(new[]
            {
                new BuildingRules(1, null, new[] { true }),
                new BuildingRules(1, null, new[] { true })
            });

            Assert.That(session.Complete, Is.False);
            Assert.That(session.StartBuilding(0), Is.True);
            Assert.That(session.ApplyCorrectAnswer(), Is.EqualTo(AnswerResult.BuildingCompleted));
            Assert.That(session.CompletedBuildings, Is.EqualTo(1));
            Assert.That(session.Complete, Is.False);

            Assert.That(session.StartBuilding(1), Is.True);
            Assert.That(session.ApplyCorrectAnswer(), Is.EqualTo(AnswerResult.BuildingCompleted));
            Assert.That(session.CompletedBuildings, Is.EqualTo(2));
            Assert.That(session.Complete, Is.True);
        }

        [Test]
        public void InitialTutorialHouseCompletesIdempotentlyWithoutAffectingMeasuredProgress()
        {
            var session = new GameSession(new[]
            {
                new BuildingRules(1, null, new[] { true }),
                new BuildingRules(1, null, new[] { true }),
                new BuildingRules(1, 1, new[] { true })
            });

            Assert.That(session.InitialTutorialHouseBuilt, Is.False);
            Assert.That(session.VillageUnlocked, Is.False);
            Assert.That(session.CompletedBuildings, Is.Zero);
            Assert.That(session.TotalPoints, Is.Zero);
            Assert.That(session.Streak, Is.Zero);

            Assert.That(session.TryCompleteInitialTutorialHouse(), Is.True);
            Assert.That(session.InitialTutorialHouseBuilt, Is.True);
            Assert.That(session.VillageUnlocked, Is.True);
            Assert.That(session.CompletedBuildings, Is.Zero);
            Assert.That(session.TotalPoints, Is.Zero);
            Assert.That(session.Streak, Is.Zero);
            Assert.That(session.Complete, Is.False);

            // Idempotent repeat must never duplicate state, points, or building counts.
            Assert.That(session.TryCompleteInitialTutorialHouse(), Is.False);
            Assert.That(session.InitialTutorialHouseBuilt, Is.True);
            Assert.That(session.CompletedBuildings, Is.Zero);
            Assert.That(session.TotalPoints, Is.Zero);
            Assert.That(session.Streak, Is.Zero);

            // Prerequisite-free buildings remain available; dependent building stays locked until prerequisite is built.
            Assert.That(session.IsUnlocked(0), Is.True);
            Assert.That(session.IsUnlocked(1), Is.True);
            Assert.That(session.IsUnlocked(2), Is.False);
            Assert.That(session.StartBuilding(1), Is.True);
            Assert.That(session.CurrentBuilding, Is.EqualTo(1));
        }

        [Test]
        public void PopulationGrowsStrictlyPerCompletedConstructionRegardlessOfScoreOrAccuracy()
        {
            BuildingRules[] MakeRules() => new[]
            {
                new BuildingRules(2, null, new[] { true, false, true }),
                new BuildingRules(2, null, new[] { false, true, true }),
                new BuildingRules(1, 0, new[] { true })
            };

            var highAccuracy = new GameSession(MakeRules(), ScoringRules.Default);
            var manyErrors = new GameSession(MakeRules(), ScoringRules.Default);

            // Initial state: 0 population (pre-existing scenery does not count).
            Assert.That(highAccuracy.Population, Is.Zero);
            Assert.That(manyErrors.Population, Is.Zero);

            // Introductory First House grants +1 inhabitant once (idempotent).
            Assert.That(highAccuracy.TryCompleteInitialTutorialHouse(), Is.True);
            Assert.That(highAccuracy.TryCompleteInitialTutorialHouse(), Is.False);
            Assert.That(manyErrors.TryCompleteInitialTutorialHouse(), Is.True);
            Assert.That(highAccuracy.Population, Is.EqualTo(1));
            Assert.That(manyErrors.Population, Is.EqualTo(1));

            // Player A completes building 0 with zero mistakes (high streak & high score).
            Assert.That(highAccuracy.StartBuilding(0), Is.True);
            highAccuracy.ScoreAcceptedAnswer(true);
            highAccuracy.ApplyCorrectAnswer();
            highAccuracy.ScoreAcceptedAnswer(true);
            highAccuracy.ApplyCorrectAnswer();
            highAccuracy.ScoreAcceptedAnswer(true);
            Assert.That(highAccuracy.ApplyCorrectAnswer(), Is.EqualTo(AnswerResult.BuildingCompleted));

            // Player B completes building 0 after many errors (lower streak & different score).
            Assert.That(manyErrors.StartBuilding(0), Is.True);
            for (int e = 0; e < 4; e++) manyErrors.ScoreAcceptedAnswer(false);
            manyErrors.ScoreAcceptedAnswer(true);
            manyErrors.ApplyCorrectAnswer();
            for (int e = 0; e < 3; e++) manyErrors.ScoreAcceptedAnswer(false);
            manyErrors.ScoreAcceptedAnswer(true);
            manyErrors.ApplyCorrectAnswer();
            manyErrors.ScoreAcceptedAnswer(false);
            manyErrors.ScoreAcceptedAnswer(true);
            Assert.That(manyErrors.ApplyCorrectAnswer(), Is.EqualTo(AnswerResult.BuildingCompleted));

            // Different scores/streaks, identical completed constructions -> identical population!
            Assert.That(highAccuracy.TotalPoints, Is.GreaterThan(manyErrors.TotalPoints));
            Assert.That(highAccuracy.Streak, Is.GreaterThan(manyErrors.Streak));
            Assert.That(highAccuracy.Population, Is.EqualTo(2));
            Assert.That(manyErrors.Population, Is.EqualTo(2));

            // Completing building 2 increments population by +1 again.
            Assert.That(highAccuracy.StartBuilding(2), Is.True);
            highAccuracy.ScoreAcceptedAnswer(true);
            Assert.That(highAccuracy.ApplyCorrectAnswer(), Is.EqualTo(AnswerResult.BuildingCompleted));
            Assert.That(highAccuracy.Population, Is.EqualTo(3));

            // Cannot replay an already completed building to duplicate population.
            Assert.That(highAccuracy.StartBuilding(2), Is.False);
            Assert.That(highAccuracy.Population, Is.EqualTo(3));
        }
    }
}
