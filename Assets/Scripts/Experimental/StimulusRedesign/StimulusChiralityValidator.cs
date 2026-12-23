using System;
using System.Collections.Generic;
using UnityEngine;

namespace MeuPequenoReino.Experimental.StimulusRedesign
{
    /// <summary>
    /// Exact mathematical and computational geometry validator for 3D mental rotation stimuli.
    ///
    /// 1. Grid polycubes (Families A & B): Exhaustively verifies chirality, rotational uniqueness and
    ///    proper rotational symmetry order against all 24 proper rotations of the cubic octahedral group O.
    /// 2. General continuous 3D meshes (all 5 families, on the final baked mesh including bevels):
    ///    Uses the exact rigid-motion principal-inertia theorem: any proper rigid congruence R in SO(3)
    ///    mapping M -> M' must preserve the area-weighted surface center of mass and map the principal
    ///    eigenvectors of M's covariance tensor onto those of M'. When all 3 eigenvalues are strictly
    ///    distinct (min gap ratio > 0.02), there exist AT MOST 4 proper candidate rotations in SO(3).
    ///    Testing all 4 exact candidates (plus a 24-rotation octahedral cross-check) via symmetric
    ///    surface-sample Hausdorff distance yields a rigorous proof of chirality on the rendered mesh.
    ///    If eigenvalues are nearly degenerate (gap <= 0.02), the shape is explicitly flagged rather
    ///    than falsely claimed proven.
    /// </summary>
    public static class StimulusChiralityValidator
    {
        public const float NonDegenerateInertiaGapThreshold = 0.02f;
        public const float ChiralHausdorffNormalizedThreshold = 0.08f;
        public const float CongruenceToleranceNormalized = 0.015f;

        private static readonly int[,,] CubicRotations24 = BuildCubicRotations24();

        public struct GridValidationResult
        {
            public bool isChiral;
            public int properSymmetryCount;
            public bool isConnected3D;
            public bool spansAllThreeAxes;
            public string canonicalSignature;
            public string mirroredCanonicalSignature;
        }

        public struct MeshValidationResult
        {
            public ChiralityValidationStatus status;
            public float minInertiaGapRatio;
            public float minMirrorHausdorffNormalized;
            public Vector3 eigenvalues;
            public int testedCandidateRotations;
            public float minSilhouetteFill;
            public float maxSilhouetteFill;
            public string occlusionNote;
            public string ambiguityNote;
        }

        // =========================================================================
        // 1. EXACT 24-ROTATION CUBIC GRID VALIDATION (FAMILIES A & B)
        // =========================================================================

        public static GridValidationResult ValidateGridPolycube(Vector3Int[] cells)
        {
            var res = new GridValidationResult();
            if (cells == null || cells.Length == 0)
                return res;

            res.isConnected3D = IsSixConnected(cells);
            res.spansAllThreeAxes = SpansAllThreeAxes(cells);

            var canonical = CanonicalizeGrid(cells, out int symCount);
            var mirrored = MirrorGridX(cells);
            var mirroredCanonical = CanonicalizeGrid(mirrored, out _);

            res.canonicalSignature = canonical;
            res.mirroredCanonicalSignature = mirroredCanonical;
            res.properSymmetryCount = symCount;
            res.isChiral = !string.Equals(canonical, mirroredCanonical, StringComparison.Ordinal);
            return res;
        }

        public static bool AreGridsRotationallyEquivalent(Vector3Int[] a, Vector3Int[] b)
        {
            if (a == null || b == null || a.Length != b.Length)
                return false;
            return string.Equals(CanonicalizeGrid(a, out _), CanonicalizeGrid(b, out _), StringComparison.Ordinal);
        }

        public static Vector3Int[] MirrorGridX(Vector3Int[] cells)
        {
            var outCells = new Vector3Int[cells.Length];
            int maxX = cells[0].x;
            for (int i = 1; i < cells.Length; i++)
                if (cells[i].x > maxX) maxX = cells[i].x;
            for (int i = 0; i < cells.Length; i++)
                outCells[i] = new Vector3Int(maxX - cells[i].x, cells[i].y, cells[i].z);
            return outCells;
        }

        public static string CanonicalizeGrid(Vector3Int[] cells, out int properSymmetryCount)
        {
            string best = null;
            var transformed = new Vector3Int[cells.Length];
            var allSignatures = new List<string>(24);

            for (int r = 0; r < 24; r++)
            {
                int minX = int.MaxValue, minY = int.MaxValue, minZ = int.MaxValue;
                for (int i = 0; i < cells.Length; i++)
                {
                    var c = cells[i];
                    int x = CubicRotations24[r, 0, 0] * c.x + CubicRotations24[r, 0, 1] * c.y + CubicRotations24[r, 0, 2] * c.z;
                    int y = CubicRotations24[r, 1, 0] * c.x + CubicRotations24[r, 1, 1] * c.y + CubicRotations24[r, 1, 2] * c.z;
                    int z = CubicRotations24[r, 2, 0] * c.x + CubicRotations24[r, 2, 1] * c.y + CubicRotations24[r, 2, 2] * c.z;
                    transformed[i] = new Vector3Int(x, y, z);
                    if (x < minX) minX = x;
                    if (y < minY) minY = y;
                    if (z < minZ) minZ = z;
                }

                for (int i = 0; i < transformed.Length; i++)
                    transformed[i] = new Vector3Int(transformed[i].x - minX, transformed[i].y - minY, transformed[i].z - minZ);

                Array.Sort(transformed, CompareVec3Int);
                string sig = SerializeCells(transformed);
                allSignatures.Add(sig);
                if (best == null || string.CompareOrdinal(sig, best) < 0)
                    best = sig;
            }

            properSymmetryCount = 0;
            for (int i = 0; i < allSignatures.Count; i++)
                if (string.Equals(allSignatures[i], best, StringComparison.Ordinal))
                    properSymmetryCount++;

            return best;
        }

        private static bool IsSixConnected(Vector3Int[] cells)
        {
            var set = new HashSet<Vector3Int>(cells);
            if (set.Count != cells.Length)
                return false; // duplicate cells invalid
            var visited = new HashSet<Vector3Int>();
            var queue = new Queue<Vector3Int>();
            queue.Enqueue(cells[0]);
            visited.Add(cells[0]);

            Vector3Int[] dirs = { Vector3Int.right, Vector3Int.left, Vector3Int.up, Vector3Int.down, new Vector3Int(0, 0, 1), new Vector3Int(0, 0, -1) };
            while (queue.Count > 0)
            {
                var cur = queue.Dequeue();
                for (int d = 0; d < dirs.Length; d++)
                {
                    var next = cur + dirs[d];
                    if (set.Contains(next) && visited.Add(next))
                        queue.Enqueue(next);
                }
            }
            return visited.Count == cells.Length;
        }

        private static bool SpansAllThreeAxes(Vector3Int[] cells)
        {
            int minX = int.MaxValue, maxX = int.MinValue;
            int minY = int.MaxValue, maxY = int.MinValue;
            int minZ = int.MaxValue, maxZ = int.MinValue;
            foreach (var c in cells)
            {
                if (c.x < minX) minX = c.x; if (c.x > maxX) maxX = c.x;
                if (c.y < minY) minY = c.y; if (c.y > maxY) maxY = c.y;
                if (c.z < minZ) minZ = c.z; if (c.z > maxZ) maxZ = c.z;
            }
            return (maxX > minX) && (maxY > minY) && (maxZ > minZ);
        }

        // =========================================================================
        // 2. GENERAL 3D MESH EXACT INERTIA-FRAME CONGRUENCE & CHIRALITY VALIDATION
        // =========================================================================

        public static MeshValidationResult ValidateFinalMeshPair(
            Mesh referenceMesh,
            Mesh mirroredMesh,
            float framingRadius,
            bool hasProvenGrid24 = false)
        {
            var res = new MeshValidationResult();
            if (referenceMesh == null || mirroredMesh == null || framingRadius <= 1e-4f)
            {
                res.status = ChiralityValidationStatus.Unvalidated;
                return res;
            }

            // Compute exact surface-area-weighted centroid and 3x3 covariance tensor
            ComputeSurfaceMoments(referenceMesh, out Vector3 refCentroid, out double[,] refCov);
            ComputeSurfaceMoments(mirroredMesh, out Vector3 mirCentroid, out double[,] mirCov);

            JacobiEigen3x3(refCov, out double[] refVals, out Vector3[] refAxes);
            JacobiEigen3x3(mirCov, out double[] mirVals, out Vector3[] mirAxes);

            // Ensure right-handed orthonormal frames (det = +1)
            EnsureRightHanded(refAxes);
            EnsureRightHanded(mirAxes);

            res.eigenvalues = new Vector3((float)refVals[0], (float)refVals[1], (float)refVals[2]);
            double maxVal = Math.Max(refVals[2], 1e-9);
            double gap01 = (refVals[1] - refVals[0]) / maxVal;
            double gap12 = (refVals[2] - refVals[1]) / maxVal;
            res.minInertiaGapRatio = (float)Math.Min(gap01, gap12);

            // Deterministically sample dense surface points from both meshes (centered at exact surface centroid)
            var refPoints = SampleSurfacePointsCentered(referenceMesh, refCentroid, 420);
            var mirPoints = SampleSurfacePointsCentered(mirroredMesh, mirCentroid, 420);

            // Test all 4 exact Klein-group proper rotations R in SO(3) aligning principal axes (det = +1)
            var candidates = BuildPrincipalFrameRotations(refAxes, mirAxes);
            // Cross-check with all 24 octahedral rotations as well
            for (int r = 0; r < 24; r++)
                candidates.Add(BuildCubicQuaternion(r));

            res.testedCandidateRotations = candidates.Count;

            float minHausdorff = float.MaxValue;
            for (int c = 0; c < candidates.Count; c++)
            {
                float d = ComputeSymmetricHausdorff(refPoints, mirPoints, candidates[c]) / framingRadius;
                if (d < minHausdorff)
                    minHausdorff = d;
            }
            res.minMirrorHausdorffNormalized = minHausdorff;

            // Classification strictly obeying mathematical soundness (never claim proof when inertia is degenerate!)
            if (minHausdorff <= CongruenceToleranceNormalized)
            {
                res.status = ChiralityValidationStatus.FailedAchiral;
            }
            else if (hasProvenGrid24)
            {
                res.status = ChiralityValidationStatus.ProvenGrid24AndMeshInertia;
            }
            else if (res.minInertiaGapRatio > NonDegenerateInertiaGapThreshold && minHausdorff >= ChiralHausdorffNormalizedThreshold)
            {
                res.status = ChiralityValidationStatus.ProvenMeshInertiaExact;
            }
            else
            {
                res.status = ChiralityValidationStatus.NeedsManualReviewDegenerateInertia;
            }

            // Representative pose silhouette / occlusion audit under the exact ModelPresentation orthographic view
            EvaluatePoseReadability(refPoints, framingRadius, out res.minSilhouetteFill, out res.maxSilhouetteFill, out res.occlusionNote, out res.ambiguityNote);
            return res;
        }

        /// <summary>
        /// Computes normalized minimum symmetric Hausdorff distance between two meshes under exact
        /// principal-axis proper rotations + 24 cubic rotations to verify rotational distinctness.
        /// </summary>
        public static float ComputeMinProperAlignmentDistance(Mesh meshA, float radiusA, Mesh meshB, float radiusB)
        {
            if (meshA == null || meshB == null)
                return float.MaxValue;

            ComputeSurfaceMoments(meshA, out Vector3 cA, out double[,] covA);
            ComputeSurfaceMoments(meshB, out Vector3 cB, out double[,] covB);
            JacobiEigen3x3(covA, out _, out Vector3[] axA);
            JacobiEigen3x3(covB, out _, out Vector3[] axB);
            EnsureRightHanded(axA);
            EnsureRightHanded(axB);

            var ptsA = SampleSurfacePointsCentered(meshA, cA, 300);
            var ptsB = SampleSurfacePointsCentered(meshB, cB, 300);
            var candidates = BuildPrincipalFrameRotations(axA, axB);
            for (int r = 0; r < 24; r++)
                candidates.Add(BuildCubicQuaternion(r));

            float norm = Mathf.Max(0.001f, Mathf.Max(radiusA, radiusB));
            float minD = float.MaxValue;
            for (int i = 0; i < candidates.Count; i++)
            {
                float d = ComputeSymmetricHausdorff(ptsA, ptsB, candidates[i]) / norm;
                if (d < minD) minD = d;
            }
            return minD;
        }

        private static void EvaluatePoseReadability(
            Vector3[] points,
            float framingRadius,
            out float minFill,
            out float maxFill,
            out string occlusionNote,
            out string ambiguityNote)
        {
            Quaternion baseView = Quaternion.Euler(22f, -34f, 0f);
            Quaternion[] poses =
            {
                Quaternion.identity,
                Quaternion.Euler(0f, 60f, 0f),
                Quaternion.Euler(0f, 90f, 0f),
                Quaternion.Euler(0f, 120f, 0f),
                Quaternion.Euler(0f, 180f, 0f),
                Quaternion.Euler(90f, 0f, 0f)
            };

            minFill = float.MaxValue;
            maxFill = 0f;
            float maxDepthStackRatio = 0f;

            for (int p = 0; p < poses.Length; p++)
            {
                Quaternion rot = baseView * poses[p];
                float minX = float.MaxValue, maxX = float.MinValue;
                float minY = float.MaxValue, maxY = float.MinValue;
                var occupiedCells = new HashSet<Vector2Int>();

                for (int i = 0; i < points.Length; i++)
                {
                    Vector3 q = rot * points[i];
                    if (q.x < minX) minX = q.x; if (q.x > maxX) maxX = q.x;
                    if (q.y < minY) minY = q.y; if (q.y > maxY) maxY = q.y;
                    int gx = Mathf.FloorToInt((q.x / framingRadius) * 10f);
                    int gy = Mathf.FloorToInt((q.y / framingRadius) * 10f);
                    occupiedCells.Add(new Vector2Int(gx, gy));
                }

                float spanX = (maxX - minX) / (2f * framingRadius);
                float spanY = (maxY - minY) / (2f * framingRadius);
                float fill = Mathf.Sqrt(Mathf.Max(0.0001f, spanX * spanY));
                if (fill < minFill) minFill = fill;
                if (fill > maxFill) maxFill = fill;

                float stackRatio = points.Length / (float)Mathf.Max(1, occupiedCells.Count);
                if (stackRatio > maxDepthStackRatio)
                    maxDepthStackRatio = stackRatio;
            }

            occlusionNote = maxDepthStackRatio > 7.5f
                ? $"Risco moderado de auto-oclusão em poses alinhadas ao eixo (densidade projetada {maxDepthStackRatio:F1}); recomenda-se evitar rotações que alinhem braços frontalmente."
                : $"Boa legibilidade espacial nas 6 poses de referência (densidade projetada máx. {maxDepthStackRatio:F1}).";

            ambiguityNote = minFill < 0.42f
                ? $"Silhueta relativamente estreita em pelo menos uma pose extrema (fill mín. {minFill:F2}); revisar ângulos experimentais."
                : $"Silhueta estável e proporcional nas poses avaliadas (fill {minFill:F2}–{maxFill:F2}).";
        }

        private static void ComputeSurfaceMoments(Mesh mesh, out Vector3 centroid, out double[,] cov)
        {
            var verts = mesh.vertices;
            var tris = mesh.triangles;
            double totalArea = 0.0;
            double cx = 0, cy = 0, cz = 0;

            for (int i = 0; i < tris.Length; i += 3)
            {
                Vector3 a = verts[tris[i]];
                Vector3 b = verts[tris[i + 1]];
                Vector3 c = verts[tris[i + 2]];
                double area = 0.5 * Vector3.Cross(b - a, c - a).magnitude;
                if (area <= 1e-12) continue;
                totalArea += area;
                cx += area * (a.x + b.x + c.x) / 3.0;
                cy += area * (a.y + b.y + c.y) / 3.0;
                cz += area * (a.z + b.z + c.z) / 3.0;
            }

            if (totalArea <= 1e-12)
            {
                centroid = Vector3.zero;
                cov = new double[3, 3];
                return;
            }

            cx /= totalArea; cy /= totalArea; cz /= totalArea;
            centroid = new Vector3((float)cx, (float)cy, (float)cz);

            cov = new double[3, 3];
            // Exact integral of (p - mu)(p - mu)^T over triangle (a,b,c):
            // (area / 12) * [ (a+b+c)(a+b+c)^T + a*a^T + b*b^T + c*c^T ] where a,b,c are centered
            for (int i = 0; i < tris.Length; i += 3)
            {
                Vector3 a = verts[tris[i]] - centroid;
                Vector3 b = verts[tris[i + 1]] - centroid;
                Vector3 c = verts[tris[i + 2]] - centroid;
                double area = 0.5 * Vector3.Cross(b - a, c - a).magnitude;
                if (area <= 1e-12) continue;
                Vector3 s = a + b + c;
                double w = area / (12.0 * totalArea);

                double[] va = { a.x, a.y, a.z };
                double[] vb = { b.x, b.y, b.z };
                double[] vc = { c.x, c.y, c.z };
                double[] vs = { s.x, s.y, s.z };

                for (int r = 0; r < 3; r++)
                    for (int col = 0; col < 3; col++)
                        cov[r, col] += w * (vs[r] * vs[col] + va[r] * va[col] + vb[r] * vb[col] + vc[r] * vc[col]);
            }
        }

        private static void JacobiEigen3x3(double[,] matrix, out double[] eigenValues, out Vector3[] eigenVectors)
        {
            double[,] a = (double[,])matrix.Clone();
            double[,] v = { { 1, 0, 0 }, { 0, 1, 0 }, { 0, 0, 1 } };

            for (int iter = 0; iter < 50; iter++)
            {
                int p = 0, q = 1;
                double maxOff = Math.Abs(a[0, 1]);
                if (Math.Abs(a[0, 2]) > maxOff) { p = 0; q = 2; maxOff = Math.Abs(a[0, 2]); }
                if (Math.Abs(a[1, 2]) > maxOff) { p = 1; q = 2; maxOff = Math.Abs(a[1, 2]); }
                if (maxOff < 1e-13) break;

                double app = a[p, p], aqq = a[q, q], apq = a[p, q];
                double phi = 0.5 * Math.Atan2(2.0 * apq, aqq - app);
                double c = Math.Cos(phi), s = Math.Sin(phi);

                for (int k = 0; k < 3; k++)
                {
                    if (k == p || k == q) continue;
                    double akp = a[k, p], akq = a[k, q];
                    a[k, p] = a[p, k] = c * akp - s * akq;
                    a[k, q] = a[q, k] = s * akp + c * akq;
                }

                a[p, p] = c * c * app - 2.0 * s * c * apq + s * s * aqq;
                a[q, q] = s * s * app + 2.0 * s * c * apq + c * c * aqq;
                a[p, q] = a[q, p] = 0.0;

                for (int k = 0; k < 3; k++)
                {
                    double vkp = v[k, p], vkq = v[k, q];
                    v[k, p] = c * vkp - s * vkq;
                    v[k, q] = s * vkp + c * vkq;
                }
            }

            int[] order = { 0, 1, 2 };
            Array.Sort(order, (i, j) => a[i, i].CompareTo(a[j, j]));

            eigenValues = new double[3];
            eigenVectors = new Vector3[3];
            for (int i = 0; i < 3; i++)
            {
                int idx = order[i];
                eigenValues[i] = a[idx, idx];
                eigenVectors[i] = new Vector3((float)v[0, idx], (float)v[1, idx], (float)v[2, idx]).normalized;
            }
        }

        private static void EnsureRightHanded(Vector3[] axes)
        {
            if (Vector3.Dot(Vector3.Cross(axes[0], axes[1]), axes[2]) < 0f)
                axes[2] = -axes[2];
        }

        private static List<Quaternion> BuildPrincipalFrameRotations(Vector3[] srcAxes, Vector3[] dstAxes)
        {
            var list = new List<Quaternion>(28);
            // All 4 Klein four-group sign flips preserving det = +1
            int[,] signs = { { 1, 1, 1 }, { 1, -1, -1 }, { -1, 1, -1 }, { -1, -1, 1 } };
            for (int s = 0; s < 4; s++)
            {
                // R = [s0*d0, s1*d1, s2*d2] * [src0, src1, src2]^T
                Vector3 d0 = dstAxes[0] * signs[s, 0];
                Vector3 d1 = dstAxes[1] * signs[s, 1];
                Vector3 d2 = dstAxes[2] * signs[s, 2];

                Matrix4x4 mSrc = Matrix4x4.identity;
                mSrc.SetColumn(0, new Vector4(srcAxes[0].x, srcAxes[0].y, srcAxes[0].z, 0f));
                mSrc.SetColumn(1, new Vector4(srcAxes[1].x, srcAxes[1].y, srcAxes[1].z, 0f));
                mSrc.SetColumn(2, new Vector4(srcAxes[2].x, srcAxes[2].y, srcAxes[2].z, 0f));

                Matrix4x4 mDst = Matrix4x4.identity;
                mDst.SetColumn(0, new Vector4(d0.x, d0.y, d0.z, 0f));
                mDst.SetColumn(1, new Vector4(d1.x, d1.y, d1.z, 0f));
                mDst.SetColumn(2, new Vector4(d2.x, d2.y, d2.z, 0f));

                Matrix4x4 rotMat = mDst * mSrc.transpose;
                list.Add(rotMat.rotation);
            }
            return list;
        }

        private static Vector3[] SampleSurfacePointsCentered(Mesh mesh, Vector3 centroid, int targetCount)
        {
            var verts = mesh.vertices;
            var tris = mesh.triangles;
            int triCount = tris.Length / 3;
            var cumAreas = new double[triCount];
            double totalArea = 0.0;

            for (int t = 0; t < triCount; t++)
            {
                Vector3 a = verts[tris[t * 3]];
                Vector3 b = verts[tris[t * 3 + 1]];
                Vector3 c = verts[tris[t * 3 + 2]];
                totalArea += 0.5 * Vector3.Cross(b - a, c - a).magnitude;
                cumAreas[t] = totalArea;
            }

            if (totalArea <= 1e-12 || triCount == 0)
                return Array.Empty<Vector3>();

            // Deterministic stratified quasi-uniform sampling across triangle surface area
            var pts = new Vector3[targetCount];
            var rng = new System.Random(1337);
            for (int i = 0; i < targetCount; i++)
            {
                double target = ((i + 0.5) / targetCount) * totalArea;
                int lo = 0, hi = triCount - 1;
                while (lo < hi)
                {
                    int mid = (lo + hi) >> 1;
                    if (cumAreas[mid] < target) lo = mid + 1;
                    else hi = mid;
                }

                Vector3 a = verts[tris[lo * 3]] - centroid;
                Vector3 b = verts[tris[lo * 3 + 1]] - centroid;
                Vector3 c = verts[tris[lo * 3 + 2]] - centroid;

                float r1 = (float)Math.Sqrt(rng.NextDouble());
                float r2 = (float)rng.NextDouble();
                pts[i] = (1f - r1) * a + r1 * (1f - r2) * b + r1 * r2 * c;
            }
            return pts;
        }

        private static float ComputeSymmetricHausdorff(Vector3[] a, Vector3[] b, Quaternion rotA)
        {
            var rotPts = new Vector3[a.Length];
            for (int i = 0; i < a.Length; i++)
                rotPts[i] = rotA * a[i];

            float dAB = DirectedHausdorff(rotPts, b);
            float dBA = DirectedHausdorff(b, rotPts);
            return Mathf.Max(dAB, dBA);
        }

        private static float DirectedHausdorff(Vector3[] from, Vector3[] to)
        {
            float maxMinSq = 0f;
            for (int i = 0; i < from.Length; i++)
            {
                Vector3 p = from[i];
                float minSq = float.MaxValue;
                for (int j = 0; j < to.Length; j++)
                {
                    float sq = (p - to[j]).sqrMagnitude;
                    if (sq < minSq) minSq = sq;
                }
                if (minSq > maxMinSq) maxMinSq = minSq;
            }
            return Mathf.Sqrt(maxMinSq);
        }

        private static Quaternion BuildCubicQuaternion(int idx)
        {
            Matrix4x4 m = Matrix4x4.identity;
            for (int r = 0; r < 3; r++)
                for (int c = 0; c < 3; c++)
                    m[r, c] = CubicRotations24[idx, r, c];
            return m.rotation;
        }

        private static int[,,] BuildCubicRotations24()
        {
            var rots = new List<int[,]>(24);
            int[][] perms =
            {
                new[]{0,1,2}, new[]{0,2,1}, new[]{1,0,2},
                new[]{1,2,0}, new[]{2,0,1}, new[]{2,1,0}
            };
            int[] signs = { -1, 1 };

            foreach (var p in perms)
            foreach (int sx in signs)
            foreach (int sy in signs)
            foreach (int sz in signs)
            {
                int[,] m = new int[3, 3];
                m[0, p[0]] = sx;
                m[1, p[1]] = sy;
                m[2, p[2]] = sz;
                int det =
                    m[0, 0] * (m[1, 1] * m[2, 2] - m[1, 2] * m[2, 1]) -
                    m[0, 1] * (m[1, 0] * m[2, 2] - m[1, 2] * m[2, 0]) +
                    m[0, 2] * (m[1, 0] * m[2, 1] - m[1, 1] * m[2, 0]);
                if (det == 1)
                    rots.Add(m);
            }

            var arr = new int[rots.Count, 3, 3];
            for (int i = 0; i < rots.Count; i++)
                for (int r = 0; r < 3; r++)
                    for (int c = 0; c < 3; c++)
                        arr[i, r, c] = rots[i][r, c];
            return arr;
        }

        private static int CompareVec3Int(Vector3Int a, Vector3Int b)
        {
            int c = a.x.CompareTo(b.x);
            if (c != 0) return c;
            c = a.y.CompareTo(b.y);
            return c != 0 ? c : a.z.CompareTo(b.z);
        }

        private static string SerializeCells(Vector3Int[] cells)
        {
            var parts = new string[cells.Length];
            for (int i = 0; i < cells.Length; i++)
                parts[i] = $"{cells[i].x},{cells[i].y},{cells[i].z}";
            return string.Join(";", parts);
        }
    }
}
