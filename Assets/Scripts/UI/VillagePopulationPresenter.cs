using System;
using MeuPequenoReino.Core;
using UnityEngine;
using UnityEngine.UI;

namespace MeuPequenoReino
{
    /// <summary>
    /// Presentation presenter for village population derived strictly from completed constructions
    /// (1 inhabitant per newly completed building, including the introductory First House).
    /// Completely independent of accuracy, accumulated score, streaks, telemetry, or pre-existing scenery.
    /// </summary>
    public sealed class VillagePopulationPresenter : MonoBehaviour
    {
        public const int DefaultInhabitantsPerBuilding = 1;

        [Header("Crescimento por obra concluída")]
        [Min(1)]
        [SerializeField] private int inhabitantsPerBuilding = DefaultInhabitantsPerBuilding;
        [SerializeField] private Text valueLabel;

        public int InhabitantsPerBuilding => Mathf.Max(1, inhabitantsPerBuilding);
        public int DisplayedPopulation { get; private set; }

        public static int ComputePopulation(GameSession session, int inhabitantsPerBuilding = DefaultInhabitantsPerBuilding)
        {
            if (session == null)
                return 0;
            return ComputePopulation(session.TotalCompletedConstructions, inhabitantsPerBuilding);
        }

        public static int ComputePopulation(int completedConstructions, int inhabitantsPerBuilding = DefaultInhabitantsPerBuilding)
        {
            if (completedConstructions <= 0)
                return 0;
            return completedConstructions * Math.Max(1, inhabitantsPerBuilding);
        }

        public void Refresh(GameSession session) =>
            Refresh(session != null ? session.TotalCompletedConstructions : 0);

        public void Refresh(int completedConstructions)
        {
            DisplayedPopulation = ComputePopulation(completedConstructions, InhabitantsPerBuilding);
            if (valueLabel != null)
            {
                valueLabel.text = DisplayedPopulation.ToString();
                if (transform is RectTransform rt)
                    LayoutRebuilder.ForceRebuildLayoutImmediate(rt);
            }
        }
    }
}
