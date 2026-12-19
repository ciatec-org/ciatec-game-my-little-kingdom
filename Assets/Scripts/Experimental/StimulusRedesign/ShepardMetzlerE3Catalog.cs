using System;
using MeuPequenoReino.StimulusBank;
using UnityEngine;

namespace MeuPequenoReino.Experimental.StimulusRedesign
{
    [Serializable]
    public struct CameraBenchmarkSummary
    {
        public StimulusCameraConfig config;
        public int totalPosesEvaluated;
        public int acceptablePoses;
        public int posesWithHiddenCube;
        public int posesWithSevereOcclusion;
        public int posesWithEdgeOnDegeneracy;
        public int posesWithNearCollinearBasis;
        public int posesWithHighMirrorIoU;
        public float meanMinCubeVisibility;
        public float acceptableRate;
    }

    /// <summary>
    /// Master E3 experimental Shepard-Metzler catalog holding refined prototypes, approved slate-blue finishes,
    /// standardized camera presets, and quantitative screening benchmarks.
    /// </summary>
    [CreateAssetMenu(fileName = "ShepardMetzlerE3Catalog", menuName = "Meu Pequeno Reino/Experimental/E3 Shepard-Metzler Catalog")]
    public sealed class ShepardMetzlerE3Catalog : ScriptableObject
    {
        public ShepardMetzlerE3Item[] items = Array.Empty<ShepardMetzlerE3Item>();

        [Header("Materiais Azul-Ardósia (Original vs Refinado)")]
        public Material legacyE1SlateMaterial;
        public Material refinedSlateBlueMaterial;
        public Material deepSlateBlueMaterial;
        public Material softSlateBlueMaterial;

        [Header("Configurações de Câmera Avaliadas")]
        public StimulusCameraConfig baselineCamera;
        public StimulusCameraConfig recommendedCamera;
        public CameraBenchmarkSummary[] cameraBenchmarks = Array.Empty<CameraBenchmarkSummary>();

        public ShepardMetzlerE3Item FindById(string id)
        {
            if (items == null || string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < items.Length; i++)
                if (items[i] != null && string.Equals(items[i].shapeId, id, StringComparison.Ordinal))
                    return items[i];
            return null;
        }
    }
}
