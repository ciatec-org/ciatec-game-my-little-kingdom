using System;
using UnityEngine;
using UnityEngine.UI;

namespace MeuPequenoReino
{
    /// <summary>
    /// Presentation-only conversion from accumulated session score to displayed village population.
    /// Provisional rule: 100 score points = 1 inhabitant, rounded down to whole inhabitants.
    /// Does not modify scoring, streaks, telemetry, visible NPC counts, or progression.
    /// </summary>
    public sealed class VillagePopulationPresenter : MonoBehaviour
    {
        public const int DefaultPointsPerInhabitant = 100;

        [Header("Conversão provisória (somente apresentação)")]
        [Min(1)]
        [SerializeField] private int pointsPerInhabitant = DefaultPointsPerInhabitant;
        [SerializeField] private Text valueLabel;

        public int PointsPerInhabitant => Mathf.Max(1, pointsPerInhabitant);
        public int DisplayedPopulation { get; private set; }

        public static int ConvertScoreToPopulation(double accumulatedScore, int pointsPerInhabitant = DefaultPointsPerInhabitant)
        {
            if (accumulatedScore <= 0d)
                return 0;
            int divisor = Math.Max(1, pointsPerInhabitant);
            return (int)Math.Floor(accumulatedScore / divisor);
        }

        public void Refresh(double accumulatedScore)
        {
            DisplayedPopulation = ConvertScoreToPopulation(accumulatedScore, PointsPerInhabitant);
            if (valueLabel != null)
            {
                valueLabel.text = DisplayedPopulation.ToString();
                if (transform is RectTransform rt)
                    LayoutRebuilder.ForceRebuildLayoutImmediate(rt);
            }
        }
    }
}
