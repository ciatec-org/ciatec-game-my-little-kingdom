using System;
using UnityEngine;

namespace MeuPequenoReino.Experimental.StimulusRedesign
{
    /// <summary>
    /// Persistent experimental 3D stimulus prototype asset (E1-E2).
    /// Filename matches ScriptableObject class name strictly for Unity serialization.
    /// Explicitly isolated from the playable TrialModel catalog and marked unvalidated experimentally.
    /// </summary>
    [CreateAssetMenu(fileName = "ExperimentalStimulusItem", menuName = "Meu Pequeno Reino/Experimental/Stimulus Item")]
    public sealed class ExperimentalStimulusItem : ScriptableObject
    {
        [Header("Identidade e Família (Experimental — Não Validado)")]
        public string shapeId;
        public string displayName;
        public ExperimentalStimulusFamily family;
        public bool isAppearanceVariantOnly;
        public string variantSourceId;

        [Header("Descrição Geométrica")]
        [TextArea(2, 4)]
        public string geometryDescription;
        public int componentCount;
        public Vector3Int[] gridCells = Array.Empty<Vector3Int>();

        [Header("Ativos 3D Persistentes")]
        public Mesh referenceMesh;
        public Mesh mirroredMesh;
        public GameObject prefab;
        public float framingRadius = 1f;

        [Header("Validação Matemática e Geométrica")]
        public ChiralityValidationStatus validationStatus = ChiralityValidationStatus.Unvalidated;
        public int properSymmetryCount = 1;
        public float minInertiaGapRatio;
        public float minMirrorHausdorffNormalized;
        public float minCrossShapeHausdorffNormalized;
        public string nearestShapeId;

        [Header("Análise Perceptual (Silhueta, Oclusão e Pistas)")]
        public float minSilhouetteFillRatio;
        public float maxSilhouetteFillRatio;
        [TextArea(1, 3)]
        public string occlusionRiskNote;
        [TextArea(1, 3)]
        public string silhouetteAmbiguityNote;
        [TextArea(1, 3)]
        public string experimentalCaveat = "Protótipo experimental E1-E2; não validado psicometricamente nem integrado ao catálogo jogável.";

        public bool IsProvenChiral =>
            validationStatus == ChiralityValidationStatus.ProvenGrid24AndMeshInertia ||
            validationStatus == ChiralityValidationStatus.ProvenMeshInertiaExact;
    }
}
