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
    }
}
