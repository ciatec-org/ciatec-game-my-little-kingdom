using System;
using MeuPequenoReino.StimulusBank;
using UnityEngine;

namespace MeuPequenoReino
{
    [Serializable]
    public struct TrialAxis
    {
        public float x, y, z;

        public TrialAxis(float x, float y, float z)
        {
            this.x = x;
            this.y = y;
            this.z = z;
        }
    }

    [Serializable]
    public sealed class TrialDefinition
    {
        // Legacy fallback model reference (retained for isolated unit/smoke tests; null in E5 bank-backed production trials)
        public TrialModel model;
        public float rotation;
        public TrialAxis rotationAxis = new TrialAxis(0f, 1f, 0f);
        public bool structuralMatch;

        // E5 Bank-backed presentation metadata & persistent mesh references (zero runtime loading)
        public string stimulusId;
        public string presentationConfigId;
        public string catalogVersion;
        public int legacyModelIndex;
        public int referencePresetIndex;
        public Vector3 referenceInitialEuler;
        public float geodesicAngleDeg;
        public float effectiveDisparityDeg;
        public int provisionalComplexityLevel;
        public Mesh referenceMesh;
        public Mesh mirroredMesh;
        public float framingRadius;

        public bool HasBankPresentation => referenceMesh != null && mirroredMesh != null && !string.IsNullOrEmpty(stimulusId);
        public Mesh EffectiveReferenceMesh => referenceMesh != null ? referenceMesh : (model != null ? model.referenceMesh : null);
        public Mesh EffectiveMirroredMesh => mirroredMesh != null ? mirroredMesh : (model != null ? model.mirroredMesh : null);
        public float EffectiveFramingRadius => framingRadius > 0.1f ? framingRadius : (model != null ? model.framingRadius : 1f);
        public int EffectiveModelId => !string.IsNullOrEmpty(stimulusId) ? legacyModelIndex : (model != null ? model.modelId : 0);
        public Quaternion EffectiveReferenceRotation => Quaternion.Euler(referenceInitialEuler);
        public Quaternion EffectiveCandidateRotation =>
            Quaternion.AngleAxis(rotation, new Vector3(rotationAxis.x, rotationAxis.y, rotationAxis.z)) * EffectiveReferenceRotation;

        public void ApplyResolvedSpec(ResolvedTrialSpec spec)
        {
            model = null;
            stimulusId = spec.StimulusId;
            presentationConfigId = spec.PresentationConfigId;
            catalogVersion = spec.CatalogVersion;
            legacyModelIndex = spec.LegacyModelIndex;
            referencePresetIndex = spec.ReferencePresetIndex;
            referenceInitialEuler = spec.ReferenceInitialEuler;
            rotation = spec.NominalAngleDeg;
            rotationAxis = new TrialAxis(spec.RotationAxis.x, spec.RotationAxis.y, spec.RotationAxis.z);
            geodesicAngleDeg = spec.GeodesicAngleDeg;
            effectiveDisparityDeg = spec.EffectiveDisparityDeg;
            provisionalComplexityLevel = spec.ProvisionalComplexityLevel;
            structuralMatch = spec.StructuralMatch;
            referenceMesh = spec.ReferenceMesh;
            mirroredMesh = spec.MirroredMesh;
            framingRadius = spec.FramingRadius;
        }
    }

    [CreateAssetMenu(menuName = "Meu Pequeno Reino/Construção")]
    public sealed class BuildingDefinition : ScriptableObject
    {
        public string id;
        public string displayName;
        public int requiredPieces = 5;
        public BuildingDefinition prerequisite;
        public bool opensObservatory;
        public BuildingStimulusProfile stimulusProfile;
        public TrialDefinition[] trials;
    }
}
