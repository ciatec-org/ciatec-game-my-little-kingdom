using MeuPequenoReino.Core;
using NUnit.Framework;

namespace MeuPequenoReino.Tests
{
    public sealed class ScoringTests
    {
        [TestCase(1, 1f, 100)]
        [TestCase(2, 1f, 100)]
        [TestCase(3, 1.25f, 125)]
        [TestCase(4, 1.25f, 125)]
        [TestCase(5, 1.5f, 150)]
        [TestCase(7, 1.5f, 150)]
        [TestCase(8, 2f, 200)]
        [TestCase(9, 2f, 200)]
        public void CorrectAnswerUsesTheNewStreak(int after, float multiplier, int points)
        {
            var score = ScoringRules.Default.Evaluate(after - 1, true);
            Assert.That(score.StreakBefore, Is.EqualTo(after - 1));
            Assert.That(score.StreakAfter, Is.EqualTo(after));
            Assert.That(score.Multiplier, Is.EqualTo(multiplier));
            Assert.That(score.PointsEarned, Is.EqualTo(points));
        }

        [Test]
        public void ErrorResetsStreakAndKeepsAccumulatedPoints()
        {
            var session = CreateSession();
            session.ScoreAcceptedAnswer(true);
            session.ScoreAcceptedAnswer(true);

            var error = session.ScoreAcceptedAnswer(false);
            Assert.That(error.StreakBefore, Is.EqualTo(2));
            Assert.That(error.StreakAfter, Is.Zero);
            Assert.That(error.BasePoints, Is.EqualTo(100));
            Assert.That(error.Multiplier, Is.Zero);
            Assert.That(error.PointsEarned, Is.Zero);
            Assert.That(session.TotalPoints, Is.EqualTo(200));
            Assert.That(session.ScoreAcceptedAnswer(true).PointsEarned, Is.EqualTo(100));
        }

        [TestCase(true, 3, 325)]
        [TestCase(false, 0, 200)]
        public void AnswerAfterVoluntaryPauseCountsNormally(bool correct, int streak, int total)
        {
            var session = CreateSession();
            session.ScoreAcceptedAnswer(true);
            session.ScoreAcceptedAnswer(true);
            Assert.That(session.StartBuilding(0), Is.True);
            Assert.That(session.Pause(), Is.True);
            Assert.That(session.Streak, Is.EqualTo(2));
            Assert.That(session.Resume(), Is.True);
            session.ScoreAcceptedAnswer(correct);
            Assert.That(session.Streak, Is.EqualTo(streak));
            Assert.That(session.TotalPoints, Is.EqualTo(total));
        }

        [Test]
        public void InterruptionKeepsPreviousScoreAndReplayAcceptsOneResponse()
        {
            var session = CreateSession();
            session.ScoreAcceptedAnswer(true);
            session.ScoreAcceptedAnswer(true);
            var interrupted = new TrialStateMachine(TrialType.VALID);
            Assert.That(interrupted.TryActivate(), Is.True);
            Assert.That(interrupted.TryInterrupt(), Is.True);
            Assert.That(interrupted.TryReceiveResponse(), Is.False);
            Assert.That(session.Streak, Is.EqualTo(2));
            Assert.That(session.TotalPoints, Is.EqualTo(200));

            var replay = new TrialStateMachine(TrialType.VALID);
            Assert.That(replay.TryActivate(), Is.True);
            Assert.That(replay.TryReceiveResponse(), Is.True);
            session.ScoreAcceptedAnswer(true);
            Assert.That(replay.TryReceiveResponse(), Is.False);
            Assert.That(session.Streak, Is.EqualTo(3));
            Assert.That(session.TotalPoints, Is.EqualTo(325));
        }

        [TestCase(81, 101.25)]
        [TestCase(240, 300)]
        public void AlternativeBaseAppliesWithoutRounding(int basePoints, double points)
        {
            var rules = new ScoringRules(basePoints, 1f, 1.25f, 1.5f, 2f);
            Assert.That(rules.Evaluate(2, true).PointsEarned, Is.EqualTo(points));
        }

        [Test]
        public void AlternativeMultiplierAppliesWithinItsBand()
        {
            var rules = new ScoringRules(200, 1f, 1.75f, 1.5f, 2f);
            Assert.That(rules.Evaluate(2, true).PointsEarned, Is.EqualTo(350));
        }

        static GameSession CreateSession() =>
            new GameSession(new[] { new BuildingRules(1, null, new[] { true }) });
    }
}
