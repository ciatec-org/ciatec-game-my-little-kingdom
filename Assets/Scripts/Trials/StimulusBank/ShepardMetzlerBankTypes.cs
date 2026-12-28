using System;
using UnityEngine;

namespace MeuPequenoReino.StimulusBank
{
    /// <summary>
    /// E4 Adaptive Stimulus Bank data contracts strictly separating:
    /// A. Geometric Identity (canonical discrete shape + raw structural descriptors + provisional complexity)
    /// B. Trial Presentation Configuration (independent angular & orientation parameters + perceptual screening)
    /// C. Future Empirical Item Estimates (uncalibrated placeholders awaiting real participant data)
    ///
    /// Experimental — not integrated into playable Kingdom.asset or production telemetry v1.0.
    /// </summary>
    [Serializable]
    public struct CompactnessMetrics
    {
        public float bboxFillRatio;              // N / (ex * ey * ez)
        public float surfaceToVolumeRatio;       // exposed_face_count / N
        public float radiusOfGyration;           // sqrt(mean(||c_i - centroid||^2))
        public float meanPairwiseManhattanDist;  // mean L1 distance across all cube pairs
    }

    [Serializable]
    public struct GeometricIdentityRecord
    {
        // Stable identity & provenance
        public string stimulusId;                // Deterministic content-hash ID, e.g. SM_C06_3A9F1C
        public string stimulusFamily;            // "simplified_shepard_metzler"
        public string catalogVersion;            // "e4-bank-1.0.0"
        public int generationSeed;
        public string datasetPartition;          // "TRAIN" or "HELDOUT_ASSESSMENT"

        // Exact discrete geometry
        public Vector3Int[] canonicalGeometry;   // Lexicographically minimal 24-rotation integer coordinates
        public string canonicalSignature;
        public string mirrorCanonicalSignature;
        public string mirrorPairId;              // Deterministic hash of min(canon, mirrorCanon)

        // Raw structural descriptors (preserved independently of composite complexity score)
        public int cubeCount;
        public Vector2Int[] adjacencyEdges;      // Undirected edges (u, v) over canonicalGeometry indices
        public int[] degreeSequence;             // Per-cube degree sorted descending
        public int branchCount;                  // Number of vertices with degree >= 3
        public int maxBranchDegree;              // Maximum vertex degree (capped <= 3 per E3)
        public bool isLinearChain;               // branchCount == 0 (tree with 2 leaves)
        public bool directionChangeCountDefined; // True ONLY for linear chains; false for branched trees
        public int directionChangeCount;         // Exact 90-deg turns if defined, else -1
        public int elbowAndJunctionCount;        // Well-defined for all trees: degree-2 elbows + degree>=3 junctions
        public int[] segmentLengthDistribution;  // Maximal axial runs along X/Y/Z sorted descending
        public int spatialExtentX;
        public int spatialExtentY;
        public int spatialExtentZ;
        public int exposedFaceCount;             // 6*N - 2*|E|
        public CompactnessMetrics compactness;
        public int properSymmetryOrder;          // |Stab_O(S)| (1 for all asymmetric main-bank items)
        public string symmetryGroupLabel;        // "C1", "C2", etc.
        public string geometryValidationStatus;  // "EXACT_CHIRAL_VERIFIED"

        // Provisional engineering structural complexity classification (NOT empirically calibrated difficulty)
        public int provisionalComplexityLevel;   // 1..5
        public float provisionalComplexityScore; // Normalized multi-feature composite in [0, 1]
        public string provisionalComplexityTag;

        // Persistent Unity 3D mesh assets & mesh-to-lattice verification
        public Mesh referenceMesh;
        public Mesh mirroredMesh;
        public GameObject prefab;
        public float framingRadius;
        public bool meshCorrespondencePassed;
        public float maxMeshVertexDeviation;

        // Per-identity screening summary
        public int usableMatchedPairCount;       // Count of (axis, angle) pairs passing BOTH MATCH & NON_MATCH
        public int usableTotalConfigCount;       // 2 * usableMatchedPairCount
    }

    [Serializable]
    public struct TrialPresentationConfig
    {
        public string configId;
        public string stimulusId;
        public int provisionalComplexityLevel;
        public int cubeCount;
        public string datasetPartition;

        // Condition & independent angular parameters
        public string condition;                 // "MATCH" or "NON_MATCH"
        public bool isMirrored;                  // True => candidate uses canonical mirrored counterpart (NOT a proper rotation!)
        public int refPresetIndex;               // 0..3 standardized cubic reference orientation preset
        public Vector3 referenceInitialEuler;
        public string rotationAxisLabel;         // "X", "Y", "Z"
        public Vector3 rotationAxis;
        public float nominalAngleDeg;            // Approved protocol: 45, 90, 135, 180, 225
        public float geodesicAngleDeg;           // Principal SO(3) angle in [0, 180] (e.g. 225 -> 135)
        public float effectiveDisparityDeg;      // Accounting for SO(3) geodesic + proper symmetry group
        public Quaternion candidateRelativeRotation; // Applied to canonical reference (MATCH) or canonical mirrored mesh (NON_MATCH)
        public string cameraId;

        // Perceptual screening outcome (provisional engineering criteria applied symmetrically)
        public bool accepted;
        public bool matchedPairAccepted;         // True when BOTH MATCH and NON_MATCH pass identically at same (stimulus, refPreset, axis, angle)
        public PerceptualAuditFlags referenceFlags;
        public PerceptualAuditFlags candidateFlags;
        public string rejectionReason;

        // Perceptual metrics recorded transparently for auditing condition parity
        public float refMinCubeVisibleRatio;
        public float candMinCubeVisibleRatio;
        public float candMeanCubeVisibleRatio;
        public int candHiddenCubes;
        public int candVisibleFaceAxes;
        public float candOverlapRatio;
        public float candMirrorSilhouetteIoU;
    }

    /// <summary>
    /// Concept C: Future empirical item difficulty estimation slot.
    /// Intentionally uncalibrated during E4; preserves stable stimulusId mapping for future pilot/IRT studies.
    /// </summary>
    [Serializable]
    public struct EmpiricalItemEstimate
    {
        public string stimulusId;
        public string calibrationStatus;         // "UNCALIBRATED_AWAITING_EMPIRICAL_DATA"
        public int sampleSizeN;
        public float empiricalAccuracyRate;      // -1 until calibrated
        public float empiricalMedianRtMs;        // -1 until calibrated
        public float irtDifficultyB;
        public float irtDiscriminationA;
        public string calibrationVersion;
    }

    [Serializable]
    public struct RejectionReasonCount
    {
        public string reason;
        public int totalCount;
        public int matchCount;
        public int nonMatchCount;
    }

    [Serializable]
    public struct ComplexityLevelSummary
    {
        public int level;
        public string tag;
        public float minScore;
        public float maxScore;
        public int identityCount;
        public int trainIdentityCount;
        public int heldoutIdentityCount;
        public int usableMatchConfigs;
        public int usableNonMatchConfigs;
        public float meanCubeCount;
        public float meanBranchCount;
    }

    [Serializable]
    public struct BankCoverageSummary
    {
        public int uniqueGeometricIdentities;
        public int mirroredCounterparts;
        public int trainIdentities;
        public int heldoutIdentities;
        public int totalEvaluatedConfigurations;
        public int totalAcceptedSingleConfigurations;
        public int totalRejectedSingleConfigurations;
        public int usableMatchedPairCount;
        public int usableMatchTrials;
        public int usableNonMatchTrials;
        public float matchMeanMinCubeVis;
        public float nonMatchMeanMinCubeVis;
        public float matchMeanOverlap;
        public float nonMatchMeanOverlap;
        public float matchMeanMirrorIoU;
        public float nonMatchMeanMirrorIoU;
        public ComplexityLevelSummary[] complexitySummaries;
        public RejectionReasonCount[] rejectionBreakdown;
    }
}
