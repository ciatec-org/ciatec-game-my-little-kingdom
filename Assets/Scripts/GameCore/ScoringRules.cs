using System;

namespace MeuPequenoReino.Core
{
    public readonly struct AnswerScore
    {
        public readonly int StreakBefore, StreakAfter, BasePoints;
        public readonly float Multiplier;
        public readonly double PointsEarned;

        internal AnswerScore(int before, int after, int basePoints, float multiplier)
        {
            StreakBefore = before;
            StreakAfter = after;
            BasePoints = basePoints;
            Multiplier = multiplier;
            PointsEarned = (double)basePoints * multiplier;
        }
    }

    public sealed class ScoringRules
    {
        public static readonly ScoringRules Default = new ScoringRules(100, 1f, 1.25f, 1.5f, 2f);

        readonly int basePoints;
        readonly float firstBand, secondBand, thirdBand, fourthBand;

        public ScoringRules(int basePoints, float firstBand, float secondBand, float thirdBand, float fourthBand)
        {
            this.basePoints = Math.Max(0, basePoints);
            this.firstBand = ValidMultiplier(firstBand);
            this.secondBand = ValidMultiplier(secondBand);
            this.thirdBand = ValidMultiplier(thirdBand);
            this.fourthBand = ValidMultiplier(fourthBand);
        }

        public AnswerScore Evaluate(int streakBefore, bool correct)
        {
            if (!correct)
                return new AnswerScore(streakBefore, 0, basePoints, 0f);

            int after = streakBefore + 1;
            return new AnswerScore(streakBefore, after, basePoints, MultiplierFor(after));
        }

        float MultiplierFor(int streak)
        {
            if (streak < 3)
                return firstBand;
            if (streak < 5)
                return secondBand;
            if (streak < 8)
                return thirdBand;
            return fourthBand;
        }

        static float ValidMultiplier(float value) =>
            float.IsNaN(value) || float.IsInfinity(value) ? 0f : Math.Max(0f, value);
    }
}
