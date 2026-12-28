using System;
using System.Collections.Generic;
using UnityEngine;

namespace MeuPequenoReino.Experimental.StimulusRedesign
{
    /// <summary>
    /// Isolated experimental catalog for E1-E2 stimulus visual redesign prototypes across all five families.
    /// Does not replace Assets/Data/Kingdom.asset or Assets/Data/Models/*.
    /// </summary>
    [CreateAssetMenu(fileName = "ExperimentalStimulusCatalog", menuName = "Meu Pequeno Reino/Experimental/Stimulus Catalog")]
    public sealed class ExperimentalStimulusCatalog : ScriptableObject
    {
        public ExperimentalStimulusItem[] items = Array.Empty<ExperimentalStimulusItem>();
        public ExperimentalMaterialFinish[] materialFinishes = Array.Empty<ExperimentalMaterialFinish>();

        public List<ExperimentalStimulusItem> GetByFamily(ExperimentalStimulusFamily family)
        {
            var result = new List<ExperimentalStimulusItem>();
            if (items == null) return result;
            for (int i = 0; i < items.Length; i++)
            {
                if (items[i] != null && items[i].family == family)
                    result.Add(items[i]);
            }
            return result;
        }

        public ExperimentalStimulusItem FindById(string shapeId)
        {
            if (items == null || string.IsNullOrEmpty(shapeId))
                return null;
            for (int i = 0; i < items.Length; i++)
            {
                if (items[i] != null && string.Equals(items[i].shapeId, shapeId, StringComparison.Ordinal))
                    return items[i];
            }
            return null;
        }

        public static string GetFamilyDisplayName(ExperimentalStimulusFamily family)
        {
            switch (family)
            {
                case ExperimentalStimulusFamily.SimplifiedShepardMetzler: return "A. Shepard-Metzler Simplificado";
                case ExperimentalStimulusFamily.CompactPolycubes:         return "B. Policubos Compactos";
                case ExperimentalStimulusFamily.SolidSculpturalVolumes:   return "C. Volumes Esculturais Sólidos";
                case ExperimentalStimulusFamily.ModularPrisms:            return "D. Prismas Modulares";
                case ExperimentalStimulusFamily.ConnectedGeometricVolumes:return "E. Volumes Geométricos Conectados";
                default: return family.ToString();
            }
        }
    }
}
