using System;
using UnityEngine;

namespace MeuPequenoReino.Experimental.StimulusRedesign
{
    public enum ExperimentalStimulusFamily
    {
        SimplifiedShepardMetzler = 0,
        CompactPolycubes = 1,
        SolidSculpturalVolumes = 2,
        ModularPrisms = 3,
        ConnectedGeometricVolumes = 4
    }

    public enum ChiralityValidationStatus
    {
        Unvalidated = 0,
        ProvenGrid24AndMeshInertia = 1,
        ProvenMeshInertiaExact = 2,
        NeedsManualReviewDegenerateInertia = 3,
        FailedAchiral = 4
    }

    [Serializable]
    public struct ExperimentalMaterialFinish
    {
        public string finishId;
        public string displayName;
        [TextArea(1, 3)]
        public string description;
        public Material material;
    }
}
