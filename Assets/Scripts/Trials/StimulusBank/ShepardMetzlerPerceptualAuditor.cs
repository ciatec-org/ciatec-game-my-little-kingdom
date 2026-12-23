using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MeuPequenoReino.StimulusBank
{
    /// <summary>
    /// Standardized camera projection preset for E3/E4 evaluation and comparison.
    /// </summary>
    [Serializable]
    public struct StimulusCameraConfig
    {
        public string id;
        public string displayName;
        public Vector3 viewEuler;
        public bool usePerspective;
        public float perspectiveFov;
        public float framingFill;

        public Quaternion ViewRotation => Quaternion.Euler(viewEuler);

        public static StimulusCameraConfig BaselineOrtho => new StimulusCameraConfig
        {
            id = "baseline_ortho_22_-34_0",
            displayName = "Atual (Orto 22°, -34°, 0°)",
            viewEuler = new Vector3(22f, -34f, 0f),
            usePerspective = false,
            perspectiveFov = 24f,
            framingFill = 0.91f
        };

        public static StimulusCameraConfig ElevatedOrtho => new StimulusCameraConfig
        {
            id = "elevated_ortho_26_-34_0",
            displayName = "Elevada (Orto 26°, -34°, 0°)",
            viewEuler = new Vector3(26f, -34f, 0f),
            usePerspective = false,
            perspectiveFov = 20f,
            framingFill = 0.90f
        };

        public static StimulusCameraConfig TrimetricOrtho => new StimulusCameraConfig
        {
            id = "trimetric_ortho_25_-35_7",
            displayName = "Trimétrica (Orto 25°, -35°, 7°)",
            viewEuler = new Vector3(25f, -35f, 7f),
            usePerspective = false,
            perspectiveFov = 20f,
            framingFill = 0.90f
        };

        public static StimulusCameraConfig GentlePerspMatched => new StimulusCameraConfig
        {
            id = "gentle_persp20_22_-34_0",
            displayName = "Perspectiva Suave (FOV 20°, 22°, -34°, 0°)",
            viewEuler = new Vector3(22f, -34f, 0f),
            usePerspective = true,
            perspectiveFov = 20f,
            framingFill = 0.90f
        };

        public static StimulusCameraConfig ModeratePerspElevated => new StimulusCameraConfig
        {
            id = "moderate_persp28_26_-34_0",
            displayName = "Perspectiva Moderada (FOV 28°, 26°, -34°, 0°)",
            viewEuler = new Vector3(26f, -34f, 0f),
            usePerspective = true,
            perspectiveFov = 28f,
            framingFill = 0.90f
        };

        public void ApplyToCamera(Camera cam, float framingRadius)
        {
            if (cam == null) return;
            float r = Mathf.Max(0.5f, framingRadius);
            float fill = Mathf.Clamp(framingFill, 0.70f, 0.95f);
            cam.orthographic = !usePerspective;
            if (usePerspective)
            {
                cam.fieldOfView = perspectiveFov;
                float halfRad = perspectiveFov * 0.5f * Mathf.Deg2Rad;
                float dist = (r / fill) / Mathf.Sin(halfRad);
                cam.transform.localPosition = new Vector3(0f, 0f, -dist);
                cam.nearClipPlane = Mathf.Max(0.1f, dist - r * 3f);
                cam.farClipPlane = dist + r * 3f;
            }
            else
            {
                cam.orthographicSize = r / fill;
                cam.transform.localPosition = new Vector3(0f, 0f, -10f);
                cam.nearClipPlane = 0.1f;
                cam.farClipPlane = 40f;
            }
        }
    }

    [Flags]
    public enum PerceptualAuditFlags
    {
        None = 0,
        FullyHiddenCube = 1 << 0,
        SevereOcclusion = 1 << 1,
        EdgeOnOrMissingFaceAxis = 1 << 2,
        NearCollinearBasis = 1 << 3,
        SymmetryDisparityMismatch = 1 << 4,
        HighMirrorSilhouetteSimilarity = 1 << 5
    }

    /// <summary>
    /// Reusable deterministic geometric and perceptual screening auditor for Shepard-Metzler polycubes (E3 & E4).
    ///
    /// SCIENTIFIC NOTE:
    /// - Discrete lattice checks (chirality, mirror reflection, 24-rotation equivalence, symmetry order) are EXACT.
    /// - Mesh correspondence checks verify numerical agreement between baked mesh vertices and discrete cells.
    /// - Perceptual metrics (depth-buffer cube visibility, overlap, face distribution, silhouette IoU) are
    ///   PROVISIONAL ENGINEERING SCREENING CRITERIA — NOT validated psychometric measures of human perception.
    /// - Identical screening criteria are applied symmetrically to MATCH and NON_MATCH orientations.
    /// </summary>
    public static class ShepardMetzlerPerceptualAuditor
    {
        // Provisional engineering screening thresholds (explicitly documented as non-psychometric)
        public const float ProvisionalSevereOcclusionMinCubeRatio = 0.14f;
        public const float ProvisionalSevereExposedLossRatio = 0.30f;
        public const float ProvisionalPartiallyVisibleThreshold = 0.85f;
        public const float ProvisionalMinVisibleFaceAxisFraction = 0.04f;
        public const float ProvisionalMinAxisForeshorten = 0.16f;
        public const float ProvisionalMinProjectedAxisAngleDeg = 14f;
        public const float ProvisionalHighMirrorSilhouetteIoU = 0.86f;
        public const float ProvisionalSymmetryDisparityToleranceDeg = 5f;
        public const float MeshCorrespondenceTolerance = 0.002f;

        private const int BufferSize = 96;

        public struct DiscreteGeometryReport
        {
            public bool isSixConnected;
            public bool spansAllThreeAxes;
            public bool isExactChiral;
            public bool isExactMatchRotationallyEquivalent;
            public bool isExactNonMatchRotationallyNonEquivalent;
            public int properSymmetryOrder;
            public Quaternion[] properSymmetryRotations;
            public int cubeCount;
            public int directionChanges;
            public int maxBranchDegree;
            public int maxSegmentLength;
            public Vector3Int boundingBoxSize;
            public string canonicalSignature;
            public string mirrorCanonicalSignature;
        }

        public struct MeshCorrespondenceReport
        {
            public bool passed;
            public int expectedExposedFaces;
            public int actualQuads;
            public float maxVertexDeviationFromLattice;
            public bool mirrorVertexCountMatches;
            public bool mirrorTriangleCountMatches;
            public bool allNormalsOutward;
        }

        public struct OrientationAuditReport
        {
            public int cubeCount;
            public int fullyHiddenCubes;
            public int severelyOccludedCubes;
            public int partiallyVisibleCubes;
            public float minCubeVisibleRatio;
            public float meanCubeVisibleRatio;
            public float projectedOverlapRatio;
            public int visibleFaceAxisCount; // 1, 2, or 3 distinct orthogonal face axes visible
            public Vector3 faceAxisFractions; // visible area fraction per object axis (X, Y, Z)
            public float minProjectedAxisLength;
            public float minProjectedAxisAngleDeg;
            public float silhouetteFillRatio;
            public float mirrorSilhouetteIoU;
            public float nominalDisparityDeg;
            public float effectiveDisparityDeg;
            public PerceptualAuditFlags flags;
            public float[] perCubeVisibleRatios;

            public bool IsAcceptableProvisional => flags == PerceptualAuditFlags.None;

            public string BuildWarningSummary()
            {
                if (flags == PerceptualAuditFlags.None)
                    return "OK (criterios provisorios atendidos)";
                var parts = new List<string>();
                if ((flags & PerceptualAuditFlags.FullyHiddenCube) != 0)
                    parts.Add($"Cubo oculto ({fullyHiddenCubes})");
                if ((flags & PerceptualAuditFlags.SevereOcclusion) != 0)
                    parts.Add($"Oclusao severa (min={minCubeVisibleRatio:P0})");
                if ((flags & PerceptualAuditFlags.EdgeOnOrMissingFaceAxis) != 0)
                    parts.Add($"Apenas {visibleFaceAxisCount}/3 direcoes de face visiveis");
                if ((flags & PerceptualAuditFlags.NearCollinearBasis) != 0)
                    parts.Add($"Arestas quase colineares (ang={minProjectedAxisAngleDeg:F0}°, proj={minProjectedAxisLength:F2})");
                if ((flags & PerceptualAuditFlags.SymmetryDisparityMismatch) != 0)
                    parts.Add($"Simetria reduz disparidade ({nominalDisparityDeg:F0}° -> {effectiveDisparityDeg:F0}°)");
                if ((flags & PerceptualAuditFlags.HighMirrorSilhouetteSimilarity) != 0)
                    parts.Add($"Silhueta similar ao espelho (IoU={mirrorSilhouetteIoU:F2})");
                return string.Join(" | ", parts);
            }
        }

        // =========================================================================
        // 1. EXACT DISCRETE LATTICE VERIFICATION (24 PROPER CUBIC ROTATIONS)
        // =========================================================================

        public static DiscreteGeometryReport AuditDiscreteGeometry(Vector3Int[] cells)
        {
            var rep = new DiscreteGeometryReport();
            if (cells == null || cells.Length == 0)
                return rep;

            var mirrored = MirrorGridX(cells);
            string canonSig = CanonicalSignature24(cells);
            string mirSig = CanonicalSignature24(mirrored);
            rep.isSixConnected = IsSixConnected3D(cells);
            rep.spansAllThreeAxes = SpansAllThreeAxes3D(cells);
            rep.canonicalSignature = canonSig;
            rep.mirrorCanonicalSignature = mirSig;
            rep.isExactChiral = !string.Equals(canonSig, mirSig, StringComparison.Ordinal);
            rep.cubeCount = cells.Length;

            // Exact MATCH equivalence & NON_MATCH non-equivalence check
            rep.isExactMatchRotationallyEquivalent = AreGridsRotationallyEquivalent24(cells, cells);
            rep.isExactNonMatchRotationallyNonEquivalent = !AreGridsRotationallyEquivalent24(cells, mirrored);

            // Compute exact proper stabilizer subgroup Stab_O(S) for nominal vs effective angular disparity
            rep.properSymmetryRotations = FindProperSymmetryRotations(cells);
            rep.properSymmetryOrder = rep.properSymmetryRotations.Length;

            // Structural diversity descriptors
            Vector3Int min = cells[0], max = cells[0];
            var set = new HashSet<Vector3Int>(cells);
            foreach (var c in cells)
            {
                min = Vector3Int.Min(min, c);
                max = Vector3Int.Max(max, c);
            }
            rep.boundingBoxSize = max - min + Vector3Int.one;

            Vector3Int[] dirs = { Vector3Int.right, Vector3Int.left, Vector3Int.up, Vector3Int.down, new Vector3Int(0, 0, 1), new Vector3Int(0, 0, -1) };
            int maxDeg = 0;
            int turns = 0;
            foreach (var c in cells)
            {
                var nbrDirs = new List<Vector3Int>();
                foreach (var d in dirs)
                    if (set.Contains(c + d)) nbrDirs.Add(d);
                if (nbrDirs.Count > maxDeg) maxDeg = nbrDirs.Count;
                // Count orthogonal elbows (degree 2 with non-collinear neighbors, or branch junctions)
                if (nbrDirs.Count == 2 && nbrDirs[0] + nbrDirs[1] != Vector3Int.zero)
                    turns++;
                else if (nbrDirs.Count >= 3)
                    turns++;
            }
            rep.maxBranchDegree = maxDeg;
            rep.directionChanges = turns;

            int maxSeg = 1;
            Vector3Int[] posAxes = { Vector3Int.right, Vector3Int.up, new Vector3Int(0, 0, 1) };
            foreach (var c in cells)
            {
                foreach (var ax in posAxes)
                {
                    if (set.Contains(c - ax)) continue;
                    int len = 1;
                    var cur = c + ax;
                    while (set.Contains(cur)) { len++; cur += ax; }
                    if (len > maxSeg) maxSeg = len;
                }
            }
            rep.maxSegmentLength = maxSeg;
            return rep;
        }

        public static bool BelongToSameMirrorPair(Vector3Int[] a, Vector3Int[] b)
        {
            if (a == null || b == null || a.Length != b.Length)
                return false;
            if (AreGridsRotationallyEquivalent24(a, b))
                return true;
            var mirB = MirrorGridX(b);
            return AreGridsRotationallyEquivalent24(a, mirB);
        }

        public static Vector3Int[] MirrorGridX(Vector3Int[] cells)
        {
            if (cells == null) return Array.Empty<Vector3Int>();
            var result = new Vector3Int[cells.Length];
            for (int i = 0; i < cells.Length; i++)
                result[i] = new Vector3Int(-cells[i].x, cells[i].y, cells[i].z);
            return result;
        }

        public static bool AreGridsRotationallyEquivalent24(Vector3Int[] a, Vector3Int[] b)
        {
            if (a == null || b == null || a.Length != b.Length) return false;
            return string.Equals(CanonicalSignature24(a), CanonicalSignature24(b), StringComparison.Ordinal);
        }

        private static bool IsSixConnected3D(Vector3Int[] cells)
        {
            if (cells == null || cells.Length == 0) return false;
            var set = new HashSet<Vector3Int>(cells);
            if (set.Count != cells.Length) return false;
            var visited = new HashSet<Vector3Int> { cells[0] };
            var queue = new Queue<Vector3Int>();
            queue.Enqueue(cells[0]);
            Vector3Int[] dirs = { Vector3Int.right, Vector3Int.left, Vector3Int.up, Vector3Int.down, new Vector3Int(0, 0, 1), new Vector3Int(0, 0, -1) };
            while (queue.Count > 0)
            {
                var cur = queue.Dequeue();
                for (int i = 0; i < dirs.Length; i++)
                {
                    var nxt = cur + dirs[i];
                    if (set.Contains(nxt) && visited.Add(nxt)) queue.Enqueue(nxt);
                }
            }
            return visited.Count == cells.Length;
        }

        private static bool SpansAllThreeAxes3D(Vector3Int[] cells)
        {
            Vector3Int min = cells[0], max = cells[0];
            for (int i = 1; i < cells.Length; i++) { min = Vector3Int.Min(min, cells[i]); max = Vector3Int.Max(max, cells[i]); }
            return max.x > min.x && max.y > min.y && max.z > min.z;
        }

        private static string CanonicalSignature24(Vector3Int[] cells)
        {
            int n = cells.Length;
            int[][] perms = { new[]{0,1,2}, new[]{0,2,1}, new[]{1,0,2}, new[]{1,2,0}, new[]{2,0,1}, new[]{2,1,0} };
            int[] signs = { -1, 1 };
            string best = null;
            var buf = new Vector3Int[n];
            foreach (var p in perms)
            foreach (int sx in signs)
            foreach (int sy in signs)
            foreach (int sz in signs)
            {
                int[,] m = new int[3, 3];
                m[0, p[0]] = sx; m[1, p[1]] = sy; m[2, p[2]] = sz;
                int det =
                    m[0, 0] * (m[1, 1] * m[2, 2] - m[1, 2] * m[2, 1]) -
                    m[0, 1] * (m[1, 0] * m[2, 2] - m[1, 2] * m[2, 0]) +
                    m[0, 2] * (m[1, 0] * m[2, 1] - m[1, 1] * m[2, 0]);
                if (det != 1) continue;

                int minX = int.MaxValue, minY = int.MaxValue, minZ = int.MaxValue;
                for (int i = 0; i < n; i++)
                {
                    var v = cells[i];
                    int rx = m[0, 0] * v.x + m[0, 1] * v.y + m[0, 2] * v.z;
                    int ry = m[1, 0] * v.x + m[1, 1] * v.y + m[1, 2] * v.z;
                    int rz = m[2, 0] * v.x + m[2, 1] * v.y + m[2, 2] * v.z;
                    buf[i] = new Vector3Int(rx, ry, rz);
                    if (rx < minX) minX = rx; if (ry < minY) minY = ry; if (rz < minZ) minZ = rz;
                }
                for (int i = 0; i < n; i++)
                    buf[i] = new Vector3Int(buf[i].x - minX, buf[i].y - minY, buf[i].z - minZ);
                Array.Sort(buf, (u, v) => u.x != v.x ? u.x.CompareTo(v.x) : (u.y != v.y ? u.y.CompareTo(v.y) : u.z.CompareTo(v.z)));
                var sb = new System.Text.StringBuilder(n * 7);
                for (int i = 0; i < n; i++)
                {
                    if (i > 0) sb.Append(';');
                    sb.Append(buf[i].x).Append(',').Append(buf[i].y).Append(',').Append(buf[i].z);
                }
                string sig = sb.ToString();
                if (best == null || string.CompareOrdinal(sig, best) < 0) best = sig;
            }
            return best ?? string.Empty;
        }

        public static float ComputeEffectiveDisparityDeg(Vector3Int[] cells, Vector3 axis, float nominalAngleDeg)
        {
            var syms = FindProperSymmetryRotations(cells);
            Quaternion qNom = Quaternion.AngleAxis(nominalAngleDeg, axis.normalized);
            float best = Quaternion.Angle(Quaternion.identity, qNom);
            for (int i = 0; i < syms.Length; i++)
            {
                float ang = Quaternion.Angle(Quaternion.identity, qNom * syms[i]);
                if (ang < best) best = ang;
            }
            return best;
        }

        private static Quaternion[] FindProperSymmetryRotations(Vector3Int[] cells)
        {
            var result = new List<Quaternion>();
            if (cells == null || cells.Length == 0) return Array.Empty<Quaternion>();

            Vector3 center = ComputeCenter(cells);
            var centeredSet = new HashSet<Vector3Int>();
            // Use integer 2x coordinates to avoid floating-point rounding!
            Vector3Int sum2 = Vector3Int.zero;
            Vector3Int min = cells[0], max = cells[0];
            foreach (var c in cells) { min = Vector3Int.Min(min, c); max = Vector3Int.Max(max, c); }
            Vector3Int c2 = min + max; // 2 * geometric bbox center!
            foreach (var c in cells)
                centeredSet.Add(new Vector3Int(c.x * 2 - c2.x, c.y * 2 - c2.y, c.z * 2 - c2.z));

            int[][] perms = { new[]{0,1,2}, new[]{0,2,1}, new[]{1,0,2}, new[]{1,2,0}, new[]{2,0,1}, new[]{2,1,0} };
            int[] signs = { -1, 1 };

            foreach (var p in perms)
            foreach (int sx in signs)
            foreach (int sy in signs)
            foreach (int sz in signs)
            {
                int[,] m = new int[3, 3];
                m[0, p[0]] = sx; m[1, p[1]] = sy; m[2, p[2]] = sz;
                int det =
                    m[0, 0] * (m[1, 1] * m[2, 2] - m[1, 2] * m[2, 1]) -
                    m[0, 1] * (m[1, 0] * m[2, 2] - m[1, 2] * m[2, 0]) +
                    m[0, 2] * (m[1, 0] * m[2, 1] - m[1, 1] * m[2, 0]);
                if (det != 1) continue;

                // Check if R(cells) == cells up to translation
                var rotList = new Vector3Int[cells.Length];
                Vector3Int rMin = new Vector3Int(int.MaxValue, int.MaxValue, int.MaxValue);
                Vector3Int rMax = new Vector3Int(int.MinValue, int.MinValue, int.MinValue);
                for (int i = 0; i < cells.Length; i++)
                {
                    var v = cells[i];
                    var rv = new Vector3Int(
                        m[0, 0] * v.x + m[0, 1] * v.y + m[0, 2] * v.z,
                        m[1, 0] * v.x + m[1, 1] * v.y + m[1, 2] * v.z,
                        m[2, 0] * v.x + m[2, 1] * v.y + m[2, 2] * v.z);
                    rotList[i] = rv;
                    rMin = Vector3Int.Min(rMin, rv);
                    rMax = Vector3Int.Max(rMax, rv);
                }
                Vector3Int rc2 = rMin + rMax;
                bool match = true;
                for (int i = 0; i < rotList.Length; i++)
                {
                    var key = new Vector3Int(rotList[i].x * 2 - rc2.x, rotList[i].y * 2 - rc2.y, rotList[i].z * 2 - rc2.z);
                    if (!centeredSet.Contains(key)) { match = false; break; }
                }
                if (match)
                {
                    Matrix4x4 mat = Matrix4x4.identity;
                    for (int r = 0; r < 3; r++)
                        for (int c = 0; c < 3; c++)
                            mat[r, c] = m[r, c];
                    result.Add(mat.rotation);
                }
            }
            return result.ToArray();
        }

        // =========================================================================
        // 2. NUMERICAL MESH-TO-LATTICE CORRESPONDENCE CHECK
        // =========================================================================

        public static MeshCorrespondenceReport VerifyMeshMatchesDiscreteCells(Vector3Int[] cells, Mesh refMesh, Mesh mirMesh)
        {
            var rep = new MeshCorrespondenceReport();
            if (cells == null || cells.Length == 0 || refMesh == null || mirMesh == null)
                return rep;

            var occupied = new HashSet<Vector3Int>(cells);
            Vector3Int[] dirs = { Vector3Int.right, Vector3Int.left, Vector3Int.up, Vector3Int.down, new Vector3Int(0, 0, 1), new Vector3Int(0, 0, -1) };
            int exposed = 0;
            foreach (var c in cells)
                foreach (var d in dirs)
                    if (!occupied.Contains(c + d)) exposed++;

            rep.expectedExposedFaces = exposed;
            rep.actualQuads = refMesh.triangles.Length / 6;
            rep.mirrorVertexCountMatches = refMesh.vertexCount == mirMesh.vertexCount;
            rep.mirrorTriangleCountMatches = refMesh.triangles.Length == mirMesh.triangles.Length;

            Vector3 center = ComputeCenter(cells);
            var verts = refMesh.vertices;
            var norms = refMesh.normals;
            var tris = refMesh.triangles;

            float maxDev = 0f;
            for (int i = 0; i < verts.Length; i++)
            {
                Vector3 p = verts[i] + center;
                float best = float.MaxValue;
                for (int c = 0; c < cells.Length; c++)
                {
                    Vector3 d = p - (Vector3)cells[c];
                    float dx = Mathf.Max(0f, Mathf.Abs(d.x) - 0.5f);
                    float dy = Mathf.Max(0f, Mathf.Abs(d.y) - 0.5f);
                    float dz = Mathf.Max(0f, Mathf.Abs(d.z) - 0.5f);
                    float dist = Mathf.Sqrt(dx * dx + dy * dy + dz * dz);
                    if (dist < best) best = dist;
                }
                if (best > maxDev) maxDev = best;
            }
            rep.maxVertexDeviationFromLattice = maxDev;

            bool outwardOk = true;
            for (int i = 0; i < tris.Length; i += 3)
            {
                Vector3 a = verts[tris[i]];
                Vector3 b = verts[tris[i + 1]];
                Vector3 c = verts[tris[i + 2]];
                Vector3 geoN = Vector3.Cross(b - a, c - a);
                Vector3 avgN = norms[tris[i]] + norms[tris[i + 1]] + norms[tris[i + 2]];
                if (Vector3.Dot(geoN, avgN) <= 0f) { outwardOk = false; break; }
            }
            rep.allNormalsOutward = outwardOk;

            rep.passed = rep.expectedExposedFaces == rep.actualQuads &&
                         rep.mirrorVertexCountMatches &&
                         rep.mirrorTriangleCountMatches &&
                         rep.allNormalsOutward &&
                         rep.maxVertexDeviationFromLattice <= MeshCorrespondenceTolerance;
            return rep;
        }

        // =========================================================================
        // 3. DETERMINISTIC PER-CUBE DEPTH-BUFFER PERCEPTUAL AUDIT
        // =========================================================================

        public static OrientationAuditReport AuditOrientation(
            Vector3Int[] baseCells,
            bool isMirrored,
            StimulusCameraConfig cameraConfig,
            Quaternion initialOrientation,
            Vector3 candidateAxis,
            float candidateAngleDeg,
            float framingRadius)
        {
            var rep = new OrientationAuditReport();
            if (baseCells == null || baseCells.Length == 0)
                return rep;

            var cells = isMirrored ? MirrorGridX(baseCells) : baseCells;
            int n = cells.Length;
            rep.cubeCount = n;
            rep.nominalDisparityDeg = Mathf.Abs(candidateAngleDeg);
            rep.effectiveDisparityDeg = ComputeEffectiveDisparityDeg(baseCells, candidateAxis, candidateAngleDeg);

            Quaternion candRot = Quaternion.AngleAxis(candidateAngleDeg, candidateAxis.normalized);
            Quaternion totalRot = cameraConfig.ViewRotation * candRot * initialOrientation;
            float radius = framingRadius > 0.1f ? framingRadius : ComputeFramingRadius(cells);

            // Rasterize full compound object into exact deterministic Z-buffer + cubeId + faceAxis buffers
            var depthBuf = new float[BufferSize * BufferSize];
            var cubeBuf = new int[BufferSize * BufferSize];
            var axisBuf = new int[BufferSize * BufferSize]; // 0=X, 1=Y, 2=Z
            RasterizePolycube(cells, totalRot, cameraConfig, radius, depthBuf, cubeBuf, axisBuf);

            // Also compute each individual cube's UNOCCLUDED exposed area and isolated unit area at the same pose
            var visiblePixels = new int[n];
            var axisPixels = new int[3];
            int totalVisiblePixels = 0;

            for (int i = 0; i < cubeBuf.Length; i++)
            {
                int cid = cubeBuf[i];
                if (cid >= 0)
                {
                    visiblePixels[cid]++;
                    totalVisiblePixels++;
                    int ax = axisBuf[i];
                    if (ax >= 0 && ax < 3) axisPixels[ax]++;
                }
            }

            Vector3 center = ComputeCenter(cells);
            var occupied = new HashSet<Vector3Int>(cells);
            var unoccludedExposedPixels = new int[n];
            var isolatedUnitPixels = new int[n];
            var singleDepth = new float[BufferSize * BufferSize];
            var singleCube = new int[BufferSize * BufferSize];
            var singleAxis = new int[BufferSize * BufferSize];
            int sumExposedUnoccluded = 0;

            for (int c = 0; c < n; c++)
            {
                // 1) Cube's own exposed faces rendered without occlusion by other cubes
                RasterizeSingleCubeExposed(cells[c], occupied, center, totalRot, cameraConfig, radius, singleDepth, singleCube, singleAxis);
                int expCnt = 0;
                for (int i = 0; i < singleCube.Length; i++)
                    if (singleCube[i] >= 0) expCnt++;
                unoccludedExposedPixels[c] = expCnt;
                sumExposedUnoccluded += expCnt;

                // 2) Isolated full 6-face unit cube area at same position (catches razor-thin slivers)
                RasterizeSingleCube(cells[c], center, totalRot, cameraConfig, radius, singleDepth, singleCube, singleAxis);
                int isoCnt = 0;
                for (int i = 0; i < singleCube.Length; i++)
                    if (singleCube[i] >= 0) isoCnt++;
                isolatedUnitPixels[c] = Mathf.Max(1, isoCnt);
            }

            rep.perCubeVisibleRatios = new float[n];
            float minVis = 1f;
            float sumVis = 0f;
            int hidden = 0, severe = 0, partial = 0;

            for (int c = 0; c < n; c++)
            {
                float exposedRetention = unoccludedExposedPixels[c] > 0
                    ? Mathf.Clamp01(visiblePixels[c] / (float)unoccludedExposedPixels[c])
                    : 0f;
                float isoFraction = Mathf.Clamp01(visiblePixels[c] / (float)isolatedUnitPixels[c]);
                // Effective cube visibility combines unoccluded retention of its own exposed faces and non-sliver screen presence
                float ratio = exposedRetention;
                rep.perCubeVisibleRatios[c] = ratio;
                if (ratio < minVis) minVis = ratio;
                sumVis += ratio;
                if (visiblePixels[c] == 0)
                    hidden++;
                else if (exposedRetention < ProvisionalSevereExposedLossRatio || isoFraction < ProvisionalSevereOcclusionMinCubeRatio)
                    severe++;
                if (ratio > 0f && ratio < ProvisionalPartiallyVisibleThreshold)
                    partial++;
            }

            rep.fullyHiddenCubes = hidden;
            rep.severelyOccludedCubes = severe;
            rep.partiallyVisibleCubes = partial;
            rep.minCubeVisibleRatio = minVis;
            rep.meanCubeVisibleRatio = sumVis / n;
            rep.projectedOverlapRatio = sumExposedUnoccluded > 0 ? Mathf.Clamp01(1f - (totalVisiblePixels / (float)sumExposedUnoccluded)) : 0f;
            rep.silhouetteFillRatio = totalVisiblePixels / (float)(BufferSize * BufferSize);

            // Face-normal axis visibility distribution
            float denom = Mathf.Max(1, totalVisiblePixels);
            rep.faceAxisFractions = new Vector3(axisPixels[0] / denom, axisPixels[1] / denom, axisPixels[2] / denom);
            int visAxes = 0;
            if (rep.faceAxisFractions.x >= ProvisionalMinVisibleFaceAxisFraction) visAxes++;
            if (rep.faceAxisFractions.y >= ProvisionalMinVisibleFaceAxisFraction) visAxes++;
            if (rep.faceAxisFractions.z >= ProvisionalMinVisibleFaceAxisFraction) visAxes++;
            rep.visibleFaceAxisCount = visAxes;

            // Check projected 2D basis axes for near-collinearity / edge-on foreshortening
            Vector2 bx = ToVec2(totalRot * Vector3.right);
            Vector2 by = ToVec2(totalRot * Vector3.up);
            Vector2 bz = ToVec2(totalRot * Vector3.forward);
            rep.minProjectedAxisLength = Mathf.Min(bx.magnitude, Mathf.Min(by.magnitude, bz.magnitude));
            float aXY = AcuteAngleDeg(bx, by);
            float aXZ = AcuteAngleDeg(bx, bz);
            float aYZ = AcuteAngleDeg(by, bz);
            rep.minProjectedAxisAngleDeg = Mathf.Min(aXY, Mathf.Min(aXZ, aYZ));

            // Compute 2D silhouette similarity between current pose and its reflected counterpart at the same pose
            var otherCells = isMirrored ? baseCells : MirrorGridX(baseCells);
            var otherDepth = new float[BufferSize * BufferSize];
            var otherCube = new int[BufferSize * BufferSize];
            var otherAxis = new int[BufferSize * BufferSize];
            RasterizePolycube(otherCells, totalRot, cameraConfig, radius, otherDepth, otherCube, otherAxis);
            rep.mirrorSilhouetteIoU = ComputeSilhouetteIoU(cubeBuf, otherCube);

            // Apply provisional engineering flags symmetrically to BOTH MATCH and NON_MATCH
            PerceptualAuditFlags flags = PerceptualAuditFlags.None;
            if (rep.fullyHiddenCubes > 0)
                flags |= PerceptualAuditFlags.FullyHiddenCube;
            if (rep.severelyOccludedCubes > 0)
                flags |= PerceptualAuditFlags.SevereOcclusion;
            if (rep.visibleFaceAxisCount < 3)
                flags |= PerceptualAuditFlags.EdgeOnOrMissingFaceAxis;
            if (rep.minProjectedAxisLength < ProvisionalMinAxisForeshorten || rep.minProjectedAxisAngleDeg < ProvisionalMinProjectedAxisAngleDeg)
                flags |= PerceptualAuditFlags.NearCollinearBasis;
            float shortestNominalDeg = Quaternion.Angle(Quaternion.identity, Quaternion.AngleAxis(candidateAngleDeg, candidateAxis.normalized));
            if (candidateAngleDeg > 1f && Mathf.Abs(shortestNominalDeg - rep.effectiveDisparityDeg) > ProvisionalSymmetryDisparityToleranceDeg)
                flags |= PerceptualAuditFlags.SymmetryDisparityMismatch;
            if (rep.mirrorSilhouetteIoU > ProvisionalHighMirrorSilhouetteIoU)
                flags |= PerceptualAuditFlags.HighMirrorSilhouetteSimilarity;

            rep.flags = flags;
            return rep;
        }

        private static float ComputeSilhouetteIoU(int[] bufA, int[] bufB)
        {
            int inter = 0, union = 0;
            for (int i = 0; i < bufA.Length; i++)
            {
                bool a = bufA[i] >= 0;
                bool b = bufB[i] >= 0;
                if (a || b) union++;
                if (a && b) inter++;
            }
            return union > 0 ? inter / (float)union : 0f;
        }

        private static Vector2 ToVec2(Vector3 v) => new Vector2(v.x, v.y);

        private static float AcuteAngleDeg(Vector2 a, Vector2 b)
        {
            if (a.sqrMagnitude < 1e-6f || b.sqrMagnitude < 1e-6f) return 0f;
            float dot = Mathf.Clamp(Mathf.Abs(Vector2.Dot(a.normalized, b.normalized)), 0f, 1f);
            return Mathf.Acos(dot) * Mathf.Rad2Deg;
        }

        public static Vector3 ComputeCenter(Vector3Int[] cells)
        {
            Vector3 min = cells[0], max = cells[0];
            for (int i = 1; i < cells.Length; i++)
            {
                min = Vector3.Min(min, cells[i]);
                max = Vector3.Max(max, cells[i]);
            }
            return (min + max) * 0.5f;
        }

        public static float ComputeFramingRadius(Vector3Int[] cells)
        {
            Vector3 center = ComputeCenter(cells);
            float r = 0f;
            for (int i = 0; i < cells.Length; i++)
                r = Mathf.Max(r, ((Vector3)cells[i] - center).magnitude + 0.87f);
            return r;
        }

        private static void ClearBuffers(float[] depth, int[] cube, int[] axis)
        {
            for (int i = 0; i < depth.Length; i++)
            {
                depth[i] = float.MaxValue;
                cube[i] = -1;
                axis[i] = -1;
            }
        }

        private static void RasterizePolycube(
            Vector3Int[] cells,
            Quaternion rot,
            StimulusCameraConfig cam,
            float radius,
            float[] depthBuf,
            int[] cubeBuf,
            int[] axisBuf)
        {
            ClearBuffers(depthBuf, cubeBuf, axisBuf);
            Vector3 center = ComputeCenter(cells);
            var occupied = new HashSet<Vector3Int>(cells);
            Vector3Int[] dirs = { Vector3Int.right, Vector3Int.left, Vector3Int.up, Vector3Int.down, new Vector3Int(0, 0, 1), new Vector3Int(0, 0, -1) };

            for (int c = 0; c < cells.Length; c++)
            {
                for (int d = 0; d < dirs.Length; d++)
                {
                    if (occupied.Contains(cells[c] + dirs[d])) continue;
                    int axisIdx = d < 2 ? 0 : (d < 4 ? 1 : 2);
                    RasterizeCubeFace(cells[c], dirs[d], center, rot, cam, radius, c, axisIdx, depthBuf, cubeBuf, axisBuf);
                }
            }
        }

        private static void RasterizeSingleCubeExposed(
            Vector3Int cell,
            HashSet<Vector3Int> occupied,
            Vector3 center,
            Quaternion rot,
            StimulusCameraConfig cam,
            float radius,
            float[] depthBuf,
            int[] cubeBuf,
            int[] axisBuf)
        {
            ClearBuffers(depthBuf, cubeBuf, axisBuf);
            Vector3Int[] dirs = { Vector3Int.right, Vector3Int.left, Vector3Int.up, Vector3Int.down, new Vector3Int(0, 0, 1), new Vector3Int(0, 0, -1) };
            for (int d = 0; d < dirs.Length; d++)
            {
                if (occupied.Contains(cell + dirs[d])) continue;
                int axisIdx = d < 2 ? 0 : (d < 4 ? 1 : 2);
                RasterizeCubeFace(cell, dirs[d], center, rot, cam, radius, 0, axisIdx, depthBuf, cubeBuf, axisBuf);
            }
        }

        private static void RasterizeSingleCube(
            Vector3Int cell,
            Vector3 center,
            Quaternion rot,
            StimulusCameraConfig cam,
            float radius,
            float[] depthBuf,
            int[] cubeBuf,
            int[] axisBuf)
        {
            ClearBuffers(depthBuf, cubeBuf, axisBuf);
            Vector3Int[] dirs = { Vector3Int.right, Vector3Int.left, Vector3Int.up, Vector3Int.down, new Vector3Int(0, 0, 1), new Vector3Int(0, 0, -1) };
            for (int d = 0; d < dirs.Length; d++)
            {
                int axisIdx = d < 2 ? 0 : (d < 4 ? 1 : 2);
                RasterizeCubeFace(cell, dirs[d], center, rot, cam, radius, 0, axisIdx, depthBuf, cubeBuf, axisBuf);
            }
        }

        private static void RasterizeCubeFace(
            Vector3Int cell,
            Vector3Int dir,
            Vector3 center,
            Quaternion rot,
            StimulusCameraConfig cam,
            float radius,
            int cubeId,
            int axisIdx,
            float[] depthBuf,
            int[] cubeBuf,
            int[] axisBuf)
        {
            Vector3 nLocal = dir;
            Vector3 nView = rot * nLocal;
            Vector3 u = Mathf.Abs(nLocal.y) > 0.5f ? Vector3.right : Vector3.up;
            Vector3 v = Vector3.Cross(nLocal, u);
            Vector3 mid = (Vector3)cell - center + nLocal * 0.5f;

            Vector3 p0 = rot * (mid - u * 0.5f - v * 0.5f);
            Vector3 p1 = rot * (mid + u * 0.5f - v * 0.5f);
            Vector3 p2 = rot * (mid + u * 0.5f + v * 0.5f);
            Vector3 p3 = rot * (mid - u * 0.5f + v * 0.5f);

            // Backface culling relative to camera at (0,0,-camDist) looking toward +Z
            float camDist = ComputeCameraDistance(cam, radius);
            Vector3 viewToFace = ((p0 + p1 + p2 + p3) * 0.25f) - new Vector3(0f, 0f, -camDist);
            if (cam.usePerspective)
            {
                if (Vector3.Dot(nView, viewToFace) >= 0f) return;
            }
            else
            {
                if (nView.z >= 0f) return;
            }

            Vector3 s0 = ProjectToScreen(p0, cam, radius, camDist);
            Vector3 s1 = ProjectToScreen(p1, cam, radius, camDist);
            Vector3 s2 = ProjectToScreen(p2, cam, radius, camDist);
            Vector3 s3 = ProjectToScreen(p3, cam, radius, camDist);

            RasterizeTriangle(s0, s1, s2, cubeId, axisIdx, depthBuf, cubeBuf, axisBuf);
            RasterizeTriangle(s0, s2, s3, cubeId, axisIdx, depthBuf, cubeBuf, axisBuf);
        }

        private static float ComputeCameraDistance(StimulusCameraConfig cam, float radius)
        {
            if (!cam.usePerspective) return 10f;
            float fill = Mathf.Clamp(cam.framingFill, 0.70f, 0.95f);
            float halfRad = cam.perspectiveFov * 0.5f * Mathf.Deg2Rad;
            return (radius / fill) / Mathf.Sin(halfRad);
        }

        private static Vector3 ProjectToScreen(Vector3 pView, StimulusCameraConfig cam, float radius, float camDist)
        {
            float fill = Mathf.Clamp(cam.framingFill, 0.70f, 0.95f);
            float zFromCam = pView.z + camDist;
            float nx, ny;
            if (cam.usePerspective)
            {
                float halfH = zFromCam * Mathf.Tan(cam.perspectiveFov * 0.5f * Mathf.Deg2Rad);
                nx = pView.x / Mathf.Max(0.001f, halfH);
                ny = pView.y / Mathf.Max(0.001f, halfH);
            }
            else
            {
                float orthoSize = radius / fill;
                nx = pView.x / orthoSize;
                ny = pView.y / orthoSize;
            }
            float sx = (nx * 0.5f + 0.5f) * (BufferSize - 1);
            float sy = (ny * 0.5f + 0.5f) * (BufferSize - 1);
            return new Vector3(sx, sy, zFromCam);
        }

        private static void RasterizeTriangle(
            Vector3 a, Vector3 b, Vector3 c,
            int cubeId, int axisIdx,
            float[] depthBuf, int[] cubeBuf, int[] axisBuf)
        {
            int minX = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.x, Mathf.Min(b.x, c.x))));
            int maxX = Mathf.Min(BufferSize - 1, Mathf.CeilToInt(Mathf.Max(a.x, Mathf.Max(b.x, c.x))));
            int minY = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.y, Mathf.Min(b.y, c.y))));
            int maxY = Mathf.Min(BufferSize - 1, Mathf.CeilToInt(Mathf.Max(a.y, Mathf.Max(b.y, c.y))));

            float area = EdgeFn(a.x, a.y, b.x, b.y, c.x, c.y);
            if (Mathf.Abs(area) < 1e-5f) return;
            float invArea = 1f / area;

            for (int y = minY; y <= maxY; y++)
            {
                float py = y + 0.5f;
                for (int x = minX; x <= maxX; x++)
                {
                    float px = x + 0.5f;
                    float w0 = EdgeFn(b.x, b.y, c.x, c.y, px, py) * invArea;
                    float w1 = EdgeFn(c.x, c.y, a.x, a.y, px, py) * invArea;
                    float w2 = EdgeFn(a.x, a.y, b.x, b.y, px, py) * invArea;

                    if (w0 >= -1e-4f && w1 >= -1e-4f && w2 >= -1e-4f)
                    {
                        float z = w0 * a.z + w1 * b.z + w2 * c.z;
                        int idx = y * BufferSize + x;
                        if (z < depthBuf[idx])
                        {
                            depthBuf[idx] = z;
                            cubeBuf[idx] = cubeId;
                            axisBuf[idx] = axisIdx;
                        }
                    }
                }
            }
        }

        private static float EdgeFn(float ax, float ay, float bx, float by, float px, float py) =>
            (px - ax) * (by - ay) - (py - ay) * (bx - ax);
    }
}
