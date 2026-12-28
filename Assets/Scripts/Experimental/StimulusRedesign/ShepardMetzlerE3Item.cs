using System;
using MeuPequenoReino.StimulusBank;
using UnityEngine;

namespace MeuPequenoReino.Experimental.StimulusRedesign
{
    [Serializable]
    public struct FlaggedPoseRecord
    {
        public string label;
        public bool isMirrored;
        public Vector3 axis;
        public float angleDeg;
        public Vector3 initialEuler;
        public int hiddenCubes;
        public float minCubeVisibleRatio;
        public int visibleFaceAxisCount;
        public float mirrorSilhouetteIoU;
        public float effectiveDisparityDeg;
        public PerceptualAuditFlags flags;
        public string summary;
    }

    /// <summary>
    /// Persistent E3 refined Shepard-Metzler prototype item (experimental, unvalidated, not integrated into gameplay).
    /// </summary>
    [CreateAssetMenu(fileName = "ShepardMetzlerE3Item", menuName = "Meu Pequeno Reino/Experimental/E3 Shepard-Metzler Item")]
    public sealed class ShepardMetzlerE3Item : ScriptableObject
    {
        [Header("Identidade Estrutural (E3 — Experimental)")]
        public string shapeId;
        public string displayName;
        public string structuralCategory; // e.g., "Cadeia 5 cubos", "Ramificado 6 cubos"
        [TextArea(2, 4)]
        public string geometryDescription;

        [Header("Geometria Discreta Exata")]
        public Vector3Int[] cells = Array.Empty<Vector3Int>();
        public int cubeCount;
        public int directionChanges;
        public int maxBranchDegree;
        public int maxSegmentLength;
        public Vector3Int boundingBoxSize;
        public bool isExactChiral;
        public int properSymmetryOrder = 1;
        public string canonicalSignature;
        public string mirrorCanonicalSignature;

        [Header("Ativos 3D Persistentes")]
        public Mesh referenceMesh;
        public Mesh mirroredMesh;
        public GameObject prefab;
        public float framingRadius = 1f;
        public bool meshCorrespondencePassed;
        public float maxMeshVertexDeviation;

        [Header("Resumo de Auditoria Perceptual (Provisório)")]
        public int acceptablePosesBaseline;
        public int acceptablePosesRecommended;
        public int totalEvaluatedPoses;
        public float meanMinCubeVisibilityRecommended;
        public FlaggedPoseRecord[] highlightedPoses = Array.Empty<FlaggedPoseRecord>();
    }
}
