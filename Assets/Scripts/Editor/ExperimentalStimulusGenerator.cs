using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using MeuPequenoReino.Experimental.StimulusRedesign;
using UnityEditor;
using UnityEngine;

namespace MeuPequenoReino.Editor
{
    /// <summary>
    /// Reproducible offline Editor generator for E1-E2 experimental 3D mental rotation stimuli.
    /// Produces persistent Mesh assets (Reference + geometrically reflected Mirrored), Materials,
    /// Prefabs, ScriptableObject items, ExperimentalStimulusCatalog.asset, and JSON manifest.
    /// Does NOT touch the playable catalog (Assets/Data/Kingdom.asset or Assets/Data/Models/*).
    /// </summary>
    public static class ExperimentalStimulusGenerator
    {
        private const string RootDir = "Assets/Experimental/StimulusRedesign";
        private const string MatDir = RootDir + "/Materials";
        private const string MeshDir = RootDir + "/Meshes";
        private const string PrefabDir = RootDir + "/Prefabs";
        private const string DataDir = RootDir + "/Data";
        private const string CatalogPath = DataDir + "/ExperimentalStimulusCatalog.asset";
        private const string ManifestPath = "Documentation/ExperimentalStimulusManifest.json";

        private sealed class MeshBuilder
        {
            private readonly List<Vector3> verts = new();
            private readonly List<Vector3> norms = new();
            private readonly List<Vector2> uvs = new();
            private readonly List<int> tris = new();

            public void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal, bool gridUv = false)
            {
                // Enforce Unity left-handed CW front-facing winding matching outward normal!
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), normal) < 0f)
                {
                    var tmp = b; b = d; d = tmp;
                }
                int s = verts.Count;
                verts.Add(a); verts.Add(b); verts.Add(c); verts.Add(d);
                norms.Add(normal); norms.Add(normal); norms.Add(normal); norms.Add(normal);
                if (gridUv)
                {
                    uvs.Add(Vector2.zero); uvs.Add(Vector2.right); uvs.Add(Vector2.one); uvs.Add(Vector2.up);
                }
                else
                {
                    var mid = new Vector2(0.5f, 0.5f);
                    uvs.Add(mid); uvs.Add(mid); uvs.Add(mid); uvs.Add(mid);
                }
                tris.Add(s); tris.Add(s + 1); tris.Add(s + 2);
                tris.Add(s); tris.Add(s + 2); tris.Add(s + 3);
            }

            public void AddTriangle(Vector3 a, Vector3 b, Vector3 c, Vector3 normal)
            {
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), normal) < 0f)
                {
                    var tmp = b; b = c; c = tmp;
                }
                int s = verts.Count;
                verts.Add(a); verts.Add(b); verts.Add(c);
                norms.Add(normal); norms.Add(normal); norms.Add(normal);
                var mid = new Vector2(0.5f, 0.5f);
                uvs.Add(mid); uvs.Add(mid); uvs.Add(mid);
                tris.Add(s); tris.Add(s + 1); tris.Add(s + 2);
            }

            /// <summary>Adds a beveled axis-aligned or rotated box centered at `center` with dimensions `size`.</summary>
            public void AddBeveledBox(Vector3 center, Vector3 size, Quaternion rotation, float bevel, bool faceCreaseUv = false)
            {
                Vector3 h = size * 0.5f;
                float b = Mathf.Clamp(bevel, 0f, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * 0.42f);

                if (b <= 0.001f)
                {
                    AddSharpBox(center, h, rotation, faceCreaseUv);
                    return;
                }

                // Build a clean 3-level chamfered box (6 inner flat faces + 12 edge bevel quads + 8 corner triangles)
                float ix = h.x - b, iy = h.y - b, iz = h.z - b;
                Vector3 T(float x, float y, float z) => center + rotation * new Vector3(x, y, z);
                Vector3 N(Vector3 n) => (rotation * n).normalized;

                // 6 flat faces
                // +X
                AddQuad(T(h.x, -iy, -iz), T(h.x, iy, -iz), T(h.x, iy, iz), T(h.x, -iy, iz), N(Vector3.right), faceCreaseUv);
                // -X
                AddQuad(T(-h.x, -iy, iz), T(-h.x, iy, iz), T(-h.x, iy, -iz), T(-h.x, -iy, -iz), N(Vector3.left), faceCreaseUv);
                // +Y
                AddQuad(T(-ix, h.y, iz), T(ix, h.y, iz), T(ix, h.y, -iz), T(-ix, h.y, -iz), N(Vector3.up), faceCreaseUv);
                // -Y
                AddQuad(T(-ix, -h.y, -iz), T(ix, -h.y, -iz), T(ix, -h.y, iz), T(-ix, -h.y, iz), N(Vector3.down), faceCreaseUv);
                // +Z
                AddQuad(T(-ix, -iy, h.z), T(-ix, iy, h.z), T(ix, iy, h.z), T(ix, -iy, h.z), N(Vector3.forward), faceCreaseUv);
                // -Z
                AddQuad(T(ix, -iy, -h.z), T(ix, iy, -h.z), T(-ix, iy, -h.z), T(-ix, -iy, -h.z), N(Vector3.back), faceCreaseUv);

                // 12 bevel edge strips (4 along X, 4 along Y, 4 along Z)
                void EdgeQuad(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3)
                {
                    Vector3 n = Vector3.Cross(p1 - p0, p2 - p0).normalized;
                    if (Vector3.Dot(n, (p0 + p1 + p2 + p3) * 0.25f - center) < 0f)
                    {
                        var tmp = p1; p1 = p3; p3 = tmp;
                        n = -n;
                    }
                    AddQuad(p0, p1, p2, p3, n, false);
                }

                // Along X (+Y/+Z, +Y/-Z, -Y/+Z, -Y/-Z)
                EdgeQuad(T(-ix, h.y, iz), T(ix, h.y, iz), T(ix, iy, h.z), T(-ix, iy, h.z));
                EdgeQuad(T(-ix, h.y, -iz), T(ix, h.y, -iz), T(ix, iy, -h.z), T(-ix, iy, -h.z));
                EdgeQuad(T(-ix, -h.y, iz), T(ix, -h.y, iz), T(ix, -iy, h.z), T(-ix, -iy, h.z));
                EdgeQuad(T(-ix, -h.y, -iz), T(ix, -h.y, -iz), T(ix, -iy, -h.z), T(-ix, -iy, -h.z));

                // Along Y (+X/+Z, +X/-Z, -X/+Z, -X/-Z)
                EdgeQuad(T(h.x, -iy, iz), T(h.x, iy, iz), T(ix, iy, h.z), T(ix, -iy, h.z));
                EdgeQuad(T(h.x, -iy, -iz), T(h.x, iy, -iz), T(ix, iy, -h.z), T(ix, -iy, -h.z));
                EdgeQuad(T(-h.x, -iy, iz), T(-h.x, iy, iz), T(-ix, iy, h.z), T(-ix, -iy, h.z));
                EdgeQuad(T(-h.x, -iy, -iz), T(-h.x, iy, -iz), T(-ix, iy, -h.z), T(-ix, -iy, -h.z));

                // Along Z (+X/+Y, +X/-Y, -X/+Y, -X/-Y)
                EdgeQuad(T(h.x, iy, -iz), T(h.x, iy, iz), T(ix, h.y, iz), T(ix, h.y, -iz));
                EdgeQuad(T(h.x, -iy, -iz), T(h.x, -iy, iz), T(ix, -h.y, iz), T(ix, -h.y, -iz));
                EdgeQuad(T(-h.x, iy, -iz), T(-h.x, iy, iz), T(-ix, h.y, iz), T(-ix, h.y, -iz));
                EdgeQuad(T(-h.x, -iy, -iz), T(-h.x, -iy, iz), T(-ix, -h.y, iz), T(-ix, -h.y, -iz));

                // 8 corner bevel triangles
                int[] sgn = { -1, 1 };
                foreach (int sx in sgn)
                foreach (int sy in sgn)
                foreach (int sz in sgn)
                {
                    Vector3 px = T(sx * h.x, sy * iy, sz * iz);
                    Vector3 py = T(sx * ix, sy * h.y, sz * iz);
                    Vector3 pz = T(sx * ix, sy * iy, sz * h.z);
                    Vector3 n = Vector3.Cross(py - px, pz - px).normalized;
                    if (Vector3.Dot(n, (px + py + pz) / 3f - center) < 0f)
                        AddTriangle(px, pz, py, -n);
                    else
                        AddTriangle(px, py, pz, n);
                }
            }

            private void AddSharpBox(Vector3 center, Vector3 h, Quaternion rotation, bool faceCreaseUv)
            {
                Vector3 T(float x, float y, float z) => center + rotation * new Vector3(x, y, z);
                Vector3 N(Vector3 n) => (rotation * n).normalized;
                AddQuad(T(h.x, -h.y, -h.z), T(h.x, h.y, -h.z), T(h.x, h.y, h.z), T(h.x, -h.y, h.z), N(Vector3.right), faceCreaseUv);
                AddQuad(T(-h.x, -h.y, h.z), T(-h.x, h.y, h.z), T(-h.x, h.y, -h.z), T(-h.x, -h.y, -h.z), N(Vector3.left), faceCreaseUv);
                AddQuad(T(-h.x, h.y, h.z), T(h.x, h.y, h.z), T(h.x, h.y, -h.z), T(-h.x, h.y, -h.z), N(Vector3.up), faceCreaseUv);
                AddQuad(T(-h.x, -h.y, -h.z), T(h.x, -h.y, -h.z), T(h.x, -h.y, h.z), T(-h.x, -h.y, h.z), N(Vector3.down), faceCreaseUv);
                AddQuad(T(-h.x, -h.y, h.z), T(-h.x, h.y, h.z), T(h.x, h.y, h.z), T(h.x, -h.y, h.z), N(Vector3.forward), faceCreaseUv);
                AddQuad(T(h.x, -h.y, -h.z), T(h.x, h.y, -h.z), T(-h.x, h.y, -h.z), T(-h.x, -h.y, -h.z), N(Vector3.back), faceCreaseUv);
            }

            /// <summary>Adds an extruded 2D convex polygon prism along local Z with gentle end chamfers.</summary>
            public void AddExtrudedPolygon(Vector2[] polygonCCW, float length, Vector3 center, Quaternion rotation, float endBevel = 0.05f)
            {
                int n = polygonCCW.Length;
                float halfL = length * 0.5f;
                float eb = Mathf.Clamp(endBevel, 0f, halfL * 0.25f);
                float innerL = halfL - eb;
                float capScale = eb > 0.001f ? 0.90f : 1f;

                Vector3 T(Vector2 p, float z) => center + rotation * new Vector3(p.x, p.y, z);
                Vector3 capCenterFront = center + rotation * new Vector3(0, 0, halfL);
                Vector3 capCenterBack = center + rotation * new Vector3(0, 0, -halfL);
                Vector3 nFront = rotation * Vector3.forward;
                Vector3 nBack = rotation * Vector3.back;

                for (int i = 0; i < n; i++)
                {
                    Vector2 p0 = polygonCCW[i];
                    Vector2 p1 = polygonCCW[(i + 1) % n];
                    Vector2 q0 = p0 * capScale;
                    Vector2 q1 = p1 * capScale;

                    // Side wall
                    Vector3 a = T(p0, -innerL), b = T(p1, -innerL), c = T(p1, innerL), d = T(p0, innerL);
                    Vector3 sn = Vector3.Cross(b - a, c - a).normalized;
                    if (Vector3.Dot(sn, (a + b + c + d) * 0.25f - center) < 0f)
                        AddQuad(a, d, c, b, -sn, false);
                    else
                        AddQuad(a, b, c, d, sn, false);

                    if (eb > 0.001f)
                    {
                        // Front bevel ring
                        Vector3 f0 = T(p0, innerL), f1 = T(p1, innerL), f2 = T(q1, halfL), f3 = T(q0, halfL);
                        Vector3 fn = Vector3.Cross(f1 - f0, f2 - f0).normalized;
                        if (Vector3.Dot(fn, (f0 + f1 + f2 + f3) * 0.25f - center) < 0f)
                            AddQuad(f0, f3, f2, f1, -fn, false);
                        else
                            AddQuad(f0, f1, f2, f3, fn, false);

                        // Back bevel ring
                        Vector3 k0 = T(q0, -halfL), k1 = T(q1, -halfL), k2 = T(p1, -innerL), k3 = T(p0, -innerL);
                        Vector3 kn = Vector3.Cross(k1 - k0, k2 - k0).normalized;
                        if (Vector3.Dot(kn, (k0 + k1 + k2 + k3) * 0.25f - center) < 0f)
                            AddQuad(k0, k3, k2, k1, -kn, false);
                        else
                            AddQuad(k0, k1, k2, k3, kn, false);
                    }

                    // Front & back cap triangles (outward winding)
                    Vector3 cf0 = T(q0, halfL), cf1 = T(q1, halfL);
                    if (Vector3.Dot(Vector3.Cross(cf0 - capCenterFront, cf1 - capCenterFront), nFront) < 0f)
                        AddTriangle(capCenterFront, cf1, cf0, nFront);
                    else
                        AddTriangle(capCenterFront, cf0, cf1, nFront);

                    Vector3 cb0 = T(q0, -halfL), cb1 = T(q1, -halfL);
                    if (Vector3.Dot(Vector3.Cross(cb0 - capCenterBack, cb1 - capCenterBack), nBack) < 0f)
                        AddTriangle(capCenterBack, cb1, cb0, nBack);
                    else
                        AddTriangle(capCenterBack, cb0, cb1, nBack);
                }
            }

            /// <summary>Adds a smooth cylinder connecting point `start` to `end` with radius `radius`.</summary>
            public void AddCylinderBetween(Vector3 start, Vector3 end, float radius, int sides = 18)
            {
                Vector3 dir = end - start;
                float len = dir.magnitude;
                if (len < 1e-4f) return;
                Quaternion rot = Quaternion.LookRotation(dir.normalized, Mathf.Abs(dir.normalized.y) > 0.9f ? Vector3.right : Vector3.up);
                Vector3 mid = (start + end) * 0.5f;
                float halfL = len * 0.5f;
                var midUv = new Vector2(0.5f, 0.5f);

                for (int i = 0; i < sides; i++)
                {
                    float a0 = (i / (float)sides) * Mathf.PI * 2f;
                    float a1 = ((i + 1) / (float)sides) * Mathf.PI * 2f;
                    Vector3 d0 = new Vector3(Mathf.Cos(a0), Mathf.Sin(a0), 0f);
                    Vector3 d1 = new Vector3(Mathf.Cos(a1), Mathf.Sin(a1), 0f);

                    Vector3 n0 = (rot * d0).normalized;
                    Vector3 n1 = (rot * d1).normalized;

                    Vector3 p00 = mid + rot * (d0 * radius + new Vector3(0, 0, -halfL));
                    Vector3 p10 = mid + rot * (d1 * radius + new Vector3(0, 0, -halfL));
                    Vector3 p11 = mid + rot * (d1 * radius + new Vector3(0, 0, halfL));
                    Vector3 p01 = mid + rot * (d0 * radius + new Vector3(0, 0, halfL));

                    // Smooth radial normals on cylinder side
                    int s = verts.Count;
                    verts.Add(p00); verts.Add(p10); verts.Add(p11); verts.Add(p01);
                    norms.Add(n0); norms.Add(n1); norms.Add(n1); norms.Add(n0);
                    uvs.Add(midUv); uvs.Add(midUv); uvs.Add(midUv); uvs.Add(midUv);
                    Vector3 faceN = Vector3.Cross(p10 - p00, p11 - p00);
                    if (Vector3.Dot(faceN, n0 + n1) >= 0f)
                    {
                        tris.Add(s); tris.Add(s + 1); tris.Add(s + 2);
                        tris.Add(s); tris.Add(s + 2); tris.Add(s + 3);
                    }
                    else
                    {
                        tris.Add(s); tris.Add(s + 2); tris.Add(s + 1);
                        tris.Add(s); tris.Add(s + 3); tris.Add(s + 2);
                    }

                    // Caps
                    Vector3 capF = end;
                    Vector3 nf = dir.normalized;
                    if (Vector3.Dot(Vector3.Cross(p01 - capF, p11 - capF), nf) >= 0f)
                        AddTriangle(capF, p01, p11, nf);
                    else
                        AddTriangle(capF, p11, p01, nf);

                    Vector3 capB = start;
                    Vector3 nb = -nf;
                    if (Vector3.Dot(Vector3.Cross(p00 - capB, p10 - capB), nb) >= 0f)
                        AddTriangle(capB, p00, p10, nb);
                    else
                        AddTriangle(capB, p10, p00, nb);
                }
            }

            /// <summary>Adds a smooth UV sphere centered at `center`.</summary>
            public void AddSphere(Vector3 center, float radius, int rings = 10, int sectors = 16)
            {
                var midUv = new Vector2(0.5f, 0.5f);
                for (int r = 0; r < rings; r++)
                {
                    float phi0 = Mathf.PI * (r / (float)rings);
                    float phi1 = Mathf.PI * ((r + 1) / (float)rings);
                    for (int s = 0; s < sectors; s++)
                    {
                        float th0 = 2f * Mathf.PI * (s / (float)sectors);
                        float th1 = 2f * Mathf.PI * ((s + 1) / (float)sectors);

                        Vector3 n00 = Spherical(phi0, th0);
                        Vector3 n10 = Spherical(phi1, th0);
                        Vector3 n11 = Spherical(phi1, th1);
                        Vector3 n01 = Spherical(phi0, th1);

                        Vector3 p00 = center + n00 * radius;
                        Vector3 p10 = center + n10 * radius;
                        Vector3 p11 = center + n11 * radius;
                        Vector3 p01 = center + n01 * radius;

                        if (r > 0)
                            AddSmoothTri(p00, p10, p01, n00, n10, n01, midUv);
                        if (r < rings - 1)
                            AddSmoothTri(p10, p11, p01, n10, n11, n01, midUv);
                    }
                }
            }

            private void AddSmoothTri(Vector3 a, Vector3 b, Vector3 c, Vector3 na, Vector3 nb, Vector3 nc, Vector2 uv)
            {
                int s = verts.Count;
                Vector3 avgN = na + nb + nc;
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), avgN) >= 0f)
                {
                    verts.Add(a); verts.Add(b); verts.Add(c);
                    norms.Add(na); norms.Add(nb); norms.Add(nc);
                }
                else
                {
                    verts.Add(a); verts.Add(c); verts.Add(b);
                    norms.Add(na); norms.Add(nc); norms.Add(nb);
                }
                uvs.Add(uv); uvs.Add(uv); uvs.Add(uv);
                tris.Add(s); tris.Add(s + 1); tris.Add(s + 2);
            }

            private static Vector3 Spherical(float phi, float theta) =>
                new Vector3(Mathf.Sin(phi) * Mathf.Cos(theta), Mathf.Cos(phi), Mathf.Sin(phi) * Mathf.Sin(theta));

            /// <summary>Adds a smooth rounded sculpted block (superellipsoid-like 3-ring rounded corners) for Family C.</summary>
            public void AddSculptedBlock(Vector3 center, Vector3 size, Quaternion rotation, float cornerRadius = 0.20f)
            {
                // Multi-ring smooth beveled solid: generate vertices on a 6x6x6 rounded-box grid projected onto a smooth rounded box!
                Vector3 h = size * 0.5f;
                float r = Mathf.Clamp(cornerRadius, 0.04f, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * 0.45f);
                Vector3 inner = new Vector3(Mathf.Max(0.01f, h.x - r), Mathf.Max(0.01f, h.y - r), Mathf.Max(0.01f, h.z - r));

                const int segs = 6;
                var midUv = new Vector2(0.5f, 0.5f);

                // Project each of the 6 cube faces onto the exact Minkowski-sum rounded box (Box(inner) + Sphere(r))!
                Vector3[] faceNormals = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
                Vector3[] faceTangents = { Vector3.forward, Vector3.back, Vector3.right, Vector3.right, Vector3.left, Vector3.right };

                for (int f = 0; f < 6; f++)
                {
                    Vector3 fn = faceNormals[f];
                    Vector3 fu = faceTangents[f];
                    Vector3 fv = Vector3.Cross(fn, fu);

                    var gridP = new Vector3[segs + 1, segs + 1];
                    var gridN = new Vector3[segs + 1, segs + 1];

                    for (int iu = 0; iu <= segs; iu++)
                    {
                        float u = (iu / (float)segs) * 2f - 1f;
                        for (int iv = 0; iv <= segs; iv++)
                        {
                            float v = (iv / (float)segs) * 2f - 1f;
                            Vector3 cubePt = fn + fu * u + fv * v;
                            Vector3 scaled = new Vector3(cubePt.x * h.x, cubePt.y * h.y, cubePt.z * h.z);
                            Vector3 clamped = new Vector3(
                                Mathf.Clamp(scaled.x, -inner.x, inner.x),
                                Mathf.Clamp(scaled.y, -inner.y, inner.y),
                                Mathf.Clamp(scaled.z, -inner.z, inner.z));
                            Vector3 delta = scaled - clamped;
                            Vector3 localN = delta.sqrMagnitude > 1e-8f ? delta.normalized : fn;
                            Vector3 localP = clamped + localN * r;
                            gridP[iu, iv] = center + rotation * localP;
                            gridN[iu, iv] = (rotation * localN).normalized;
                        }
                    }

                    for (int iu = 0; iu < segs; iu++)
                    {
                        for (int iv = 0; iv < segs; iv++)
                        {
                            AddSmoothTri(gridP[iu, iv], gridP[iu + 1, iv], gridP[iu + 1, iv + 1],
                                gridN[iu, iv], gridN[iu + 1, iv], gridN[iu + 1, iv + 1], midUv);
                            AddSmoothTri(gridP[iu, iv], gridP[iu + 1, iv + 1], gridP[iu, iv + 1],
                                gridN[iu, iv], gridN[iu + 1, iv + 1], gridN[iu, iv + 1], midUv);
                        }
                    }
                }
            }

            public void BuildCenteredPair(string baseName, out Mesh refMesh, out Mesh mirMesh, out float framingRadius)
            {
                Vector3 min = verts[0], max = verts[0];
                for (int i = 1; i < verts.Count; i++)
                {
                    min = Vector3.Min(min, verts[i]);
                    max = Vector3.Max(max, verts[i]);
                }
                Vector3 center = (min + max) * 0.5f;

                var refVerts = new Vector3[verts.Count];
                var mirVerts = new Vector3[verts.Count];
                var mirNorms = new Vector3[norms.Count];
                float maxR = 0.01f;

                for (int i = 0; i < verts.Count; i++)
                {
                    Vector3 p = verts[i] - center;
                    refVerts[i] = p;
                    mirVerts[i] = new Vector3(-p.x, p.y, p.z);
                    mirNorms[i] = new Vector3(-norms[i].x, norms[i].y, norms[i].z).normalized;
                    float r = p.magnitude;
                    if (r > maxR) maxR = r;
                }

                // Exact geometric reflection flips triangle winding so outward normals stay strictly outward!
                var mirTris = new int[tris.Count];
                for (int i = 0; i < tris.Count; i += 3)
                {
                    mirTris[i] = tris[i];
                    mirTris[i + 1] = tris[i + 2];
                    mirTris[i + 2] = tris[i + 1];
                }

                framingRadius = maxR;

                refMesh = new Mesh { name = baseName + "_Ref" };
                refMesh.SetVertices(refVerts);
                refMesh.SetNormals(norms);
                refMesh.SetUVs(0, uvs);
                refMesh.SetTriangles(tris, 0);
                refMesh.RecalculateBounds();

                mirMesh = new Mesh { name = baseName + "_Mir" };
                mirMesh.SetVertices(mirVerts);
                mirMesh.SetNormals(mirNorms);
                mirMesh.SetUVs(0, uvs);
                mirMesh.SetTriangles(mirTris, 0);
                mirMesh.RecalculateBounds();
            }
        }

        private sealed class ShapeSpec
        {
            public string id;
            public string displayName;
            public ExperimentalStimulusFamily family;
            public string description;
            public int componentCount;
            public Vector3Int[] gridCells;
            public Action<MeshBuilder> build;
        }

        [MenuItem("Meu Pequeno Reino/Experimental/Gerar Ativos 3D E1-E2 (5 Famílias)")]
        public static void Run()
        {
            try
            {
                EnsureFolder(RootDir);
                EnsureFolder(MatDir);
                EnsureFolder(MeshDir);
                EnsureFolder(PrefabDir);
                EnsureFolder(DataDir);

                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

                var finishes = CreateMaterialFinishes();
                var specs = DefineAll30Shapes();

                // Verify grid-based families A & B for exact 24-rotation chirality and zero cross-family duplicates
                var gridSpecs = specs.Where(s => s.gridCells != null && s.gridCells.Length > 0).ToList();
                var gridResults = new Dictionary<string, StimulusChiralityValidator.GridValidationResult>();
                for (int i = 0; i < gridSpecs.Count; i++)
                {
                    var gRes = StimulusChiralityValidator.ValidateGridPolycube(gridSpecs[i].gridCells);
                    if (!gRes.isConnected3D || !gRes.spansAllThreeAxes || !gRes.isChiral)
                        throw new InvalidOperationException($"Grid shape {gridSpecs[i].id} FAILED grid check! conn={gRes.isConnected3D}, 3D={gRes.spansAllThreeAxes}, chiral={gRes.isChiral}");
                    gridResults[gridSpecs[i].id] = gRes;

                    for (int j = 0; j < i; j++)
                    {
                        if (StimulusChiralityValidator.AreGridsRotationallyEquivalent(gridSpecs[i].gridCells, gridSpecs[j].gridCells))
                            throw new InvalidOperationException($"Rotational duplicate detected between {gridSpecs[i].id} and {gridSpecs[j].id}!");
                    }
                }

                var items = new List<ExperimentalStimulusItem>();
                foreach (var spec in specs)
                {
                    var mb = new MeshBuilder();
                    spec.build(mb);
                    mb.BuildCenteredPair(spec.id, out Mesh refMesh, out Mesh mirMesh, out float radius);

                    Mesh savedRef = SaveOrReplaceMesh(refMesh, $"{MeshDir}/{spec.id}_Ref.asset");
                    Mesh savedMir = SaveOrReplaceMesh(mirMesh, $"{MeshDir}/{spec.id}_Mir.asset");
                    GameObject savedPrefab = SaveOrReplacePrefab(spec.id, savedRef, finishes[0].material, $"{PrefabDir}/{spec.id}.prefab");

                    bool hasGrid = gridResults.TryGetValue(spec.id, out var gRes);
                    var mRes = StimulusChiralityValidator.ValidateFinalMeshPair(savedRef, savedMir, radius, hasProvenGrid24: hasGrid);

                    if (mRes.status == ChiralityValidationStatus.FailedAchiral)
                        throw new InvalidOperationException($"Baked mesh {spec.id} FAILED chirality check (minMirrorHausdorff={mRes.minMirrorHausdorffNormalized:F4})!");

                    var item = SaveOrUpdateItem(spec, savedRef, savedMir, savedPrefab, radius, hasGrid ? gRes.properSymmetryCount : 1, mRes);
                    items.Add(item);
                    Debug.Log($"[E1Generator] {item.shapeId} ({item.family}) :: status={item.validationStatus}, sym={item.properSymmetryCount}, inertiaGap={item.minInertiaGapRatio:F3}, mirrorHD={item.minMirrorHausdorffNormalized:F3}, verts={savedRef.vertexCount}, tris={savedRef.triangles.Length / 3}");
                }

                // Pairwise cross-shape rotational distinctness audit across ALL 30 baked final meshes
                for (int i = 0; i < items.Count; i++)
                {
                    float bestDist = float.MaxValue;
                    string nearest = "";
                    for (int j = 0; j < items.Count; j++)
                    {
                        if (i == j) continue;
                        float d = StimulusChiralityValidator.ComputeMinProperAlignmentDistance(
                            items[i].referenceMesh, items[i].framingRadius,
                            items[j].referenceMesh, items[j].framingRadius);
                        if (d < bestDist)
                        {
                            bestDist = d;
                            nearest = items[j].shapeId;
                        }
                    }
                    items[i].minCrossShapeHausdorffNormalized = bestDist;
                    items[i].nearestShapeId = nearest;
                    EditorUtility.SetDirty(items[i]);

                    if (bestDist <= StimulusChiralityValidator.CongruenceToleranceNormalized)
                        throw new InvalidOperationException($"Cross-shape rotational duplicate: {items[i].shapeId} vs {nearest} (d={bestDist:F4})!");
                }

                // Save master catalog
                var catalog = AssetDatabase.LoadAssetAtPath<ExperimentalStimulusCatalog>(CatalogPath);
                if (catalog == null)
                {
                    catalog = ScriptableObject.CreateInstance<ExperimentalStimulusCatalog>();
                    AssetDatabase.CreateAsset(catalog, CatalogPath);
                }
                catalog.items = items.ToArray();
                catalog.materialFinishes = finishes;
                EditorUtility.SetDirty(catalog);

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

                WriteManifestJson(catalog);

                int provenCount = items.Count(it => it.IsProvenChiral);
                int reviewCount = items.Count(it => it.validationStatus == ChiralityValidationStatus.NeedsManualReviewDegenerateInertia);
                Debug.Log($"[ExperimentalStimulusGenerator] COMPLETE! Total={items.Count}, ProvenChiral={provenCount}, NeedsManualReview={reviewCount}, Finishes={finishes.Length}");
            }
            catch (Exception ex)
            {
                Debug.LogError("[ExperimentalStimulusGenerator] FAILED: " + ex);
                if (Application.isBatchMode) EditorApplication.Exit(1);
            }
        }

        private static ExperimentalMaterialFinish[] CreateMaterialFinishes()
        {
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(MatDir + "/ExperimentalStimulus.shader")
                ?? Shader.Find("Meu Pequeno Reino/Experimental Stimulus");
            if (shader == null)
                throw new InvalidOperationException("ExperimentalStimulus.shader not found.");

            Material MakeMat(string fileName, Color baseCol, Color shadowTint, Color hiTint, Color edgeCol, float edgeStr, float warmth, float rim)
            {
                string path = $"{MatDir}/{fileName}.mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null)
                {
                    mat = new Material(shader);
                    AssetDatabase.CreateAsset(mat, path);
                }
                else
                {
                    mat.shader = shader;
                }
                mat.SetColor("_BaseColor", baseCol);
                mat.SetColor("_ShadowTint", shadowTint);
                mat.SetColor("_HighlightTint", hiTint);
                mat.SetColor("_EdgeColor", edgeCol);
                mat.SetFloat("_EdgeStrength", edgeStr);
                mat.SetFloat("_EdgeWidth", 0.72f);
                mat.SetFloat("_Warmth", warmth);
                mat.SetFloat("_RimStrength", rim);
                EditorUtility.SetDirty(mat);
                return mat;
            }

            return new[]
            {
                new ExperimentalMaterialFinish
                {
                    finishId = "matte_slate_clay",
                    displayName = "Argila Ardósia Fosca",
                    description = "Acabamento fosco neutro frio (evolução direta de alta legibilidade sobre pergaminho claro, sem veios ou marcas).",
                    material = MakeMat("Mat_MatteSlateClay",
                        new Color(0.45f, 0.55f, 0.62f, 1f),
                        new Color(0.28f, 0.35f, 0.42f, 1f),
                        new Color(0.92f, 0.96f, 0.99f, 1f),
                        new Color(0.15f, 0.21f, 0.26f, 1f),
                        0.32f, 0.04f, 0.14f)
                },
                new ExperimentalMaterialFinish
                {
                    finishId = "matte_warm_sandstone",
                    displayName = "Pedra Calcária Fosca",
                    description = "Acabamento fosco neutro quente em tom de pedra lavrada medieval, coerente com a oficina do castelo.",
                    material = MakeMat("Mat_MatteWarmSandstone",
                        new Color(0.66f, 0.59f, 0.49f, 1f),
                        new Color(0.39f, 0.33f, 0.26f, 1f),
                        new Color(0.98f, 0.95f, 0.88f, 1f),
                        new Color(0.24f, 0.19f, 0.15f, 1f),
                        0.30f, 0.04f, 0.13f)
                },
                new ExperimentalMaterialFinish
                {
                    finishId = "smooth_maple_toy",
                    displayName = "Madeira Clara (Brinquedo)",
                    description = "Aparência sutil de bloco de madeira lixada clara (acetinado isotrópico, estritamente sem veios direcionais).",
                    material = MakeMat("Mat_SmoothMapleToy",
                        new Color(0.76f, 0.61f, 0.42f, 1f),
                        new Color(0.47f, 0.34f, 0.22f, 1f),
                        new Color(1.00f, 0.94f, 0.82f, 1f),
                        new Color(0.29f, 0.19f, 0.12f, 1f),
                        0.26f, 0.11f, 0.16f)
                },
                new ExperimentalMaterialFinish
                {
                    finishId = "warm_walnut_toy",
                    displayName = "Madeira Nogueira Fosca",
                    description = "Aparência sutil de madeira escura polida com maior contraste sobre o pergaminho, sem veios direcionais ou marcações.",
                    material = MakeMat("Mat_WarmWalnutToy",
                        new Color(0.55f, 0.39f, 0.28f, 1f),
                        new Color(0.30f, 0.20f, 0.14f, 1f),
                        new Color(0.96f, 0.87f, 0.76f, 1f),
                        new Color(0.18f, 0.11f, 0.08f, 1f),
                        0.28f, 0.10f, 0.18f)
                }
            };
        }

        private static List<ShapeSpec> DefineAll30Shapes()
        {
            var list = new List<ShapeSpec>(30);

            // =====================================================================
            // FAMILY A — SIMPLIFIED SHEPARD-METZLER (6 original orthogonal chains, 4–7 cubes)
            // =====================================================================
            void AddGridA(string id, string name, string desc, Vector3Int[] cells)
            {
                list.Add(new ShapeSpec
                {
                    id = id, displayName = name, family = ExperimentalStimulusFamily.SimplifiedShepardMetzler,
                    description = desc, componentCount = cells.Length, gridCells = cells,
                    build = mb => BuildPolycube(mb, cells, bevel: 0.03f, creaseUv: true)
                });
            }

            AddGridA("A01_ChiralQuad4", "A01 — Elo Quiral (4 cubos)",
                "Cadeia ortogonal mínima de 4 cubos com dobra 3D quiral (simetria própria C2).",
                new[] { V(0,0,0), V(1,0,0), V(1,1,0), V(1,1,1) });

            AddGridA("A02_ShortHook5", "A02 — Gancho Curto (5 cubos)",
                "Cadeia ortogonal assimétrica de 5 cubos (3-1-1) em três planos perpendiculares.",
                new[] { V(0,0,0), V(1,0,0), V(2,0,0), V(2,1,0), V(2,1,1) });

            AddGridA("A03_TwistStep5", "A03 — Degrau Torcido (5 cubos)",
                "Cadeia ortogonal em S espacial de 5 cubos sem simetria rotacional própria.",
                new[] { V(0,0,0), V(0,1,0), V(1,1,0), V(1,1,1), V(2,1,1) });

            AddGridA("A04_CraneArm6", "A04 — Braço Angular (6 cubos)",
                "Cadeia ortogonal de 6 cubos com dois braços longos assimétricos e dobra em Z.",
                new[] { V(0,0,0), V(1,0,0), V(2,0,0), V(2,1,0), V(2,2,0), V(2,2,1) });

            AddGridA("A05_DoubleTurn6", "A05 — Dupla Curva (6 cubos)",
                "Cadeia ortogonal de 6 cubos com três mudanças de direção não coplanares.",
                new[] { V(0,0,0), V(0,1,0), V(1,1,0), V(2,1,0), V(2,1,1), V(2,2,1) });

            AddGridA("A06_SpatialHook7", "A06 — Espiral Aberta (7 cubos)",
                "Cadeia ortogonal de 7 cubos em gancho tridimensional aberto com braços desiguais.",
                new[] { V(0,0,0), V(1,0,0), V(2,0,0), V(2,1,0), V(2,2,0), V(2,2,1), V(1,2,1) });

            // =====================================================================
            // FAMILY B — COMPACT POLYCUBES (6 compact clustered toy blocks, 5–7 cubes, beveled)
            // =====================================================================
            void AddGridB(string id, string name, string desc, Vector3Int[] cells)
            {
                list.Add(new ShapeSpec
                {
                    id = id, displayName = name, family = ExperimentalStimulusFamily.CompactPolycubes,
                    description = desc, componentCount = cells.Length, gridCells = cells,
                    build = mb => BuildPolycube(mb, cells, bevel: 0.085f, creaseUv: true)
                });
            }

            AddGridB("B01_BranchPeg5", "B01 — Bloco Ramificado (5 cubos)",
                "Arranjo compacto em T com pino lateral em Z (caixa 3×2×2), arestas chanfradas de bloco.",
                new[] { V(0,0,0), V(1,0,0), V(2,0,0), V(1,1,0), V(0,0,1) });

            AddGridB("B02_TerraceBlock6", "B02 — Terraço Compacto (6 cubos)",
                "Bloco escalonado de 6 cubos em dois níveis assimétricos sobre base compacta (3×2×2).",
                new[] { V(0,0,0), V(1,0,0), V(2,0,0), V(0,0,1), V(1,0,1), V(0,1,1) });

            AddGridB("B03_NestedPodium6", "B03 — Pódio Central (6 cubos)",
                "Arranjo compacto de 6 cubos com ponte central elevada e contrapeso frontal assimétrico.",
                new[] { V(0,0,0), V(1,0,0), V(2,0,0), V(1,1,0), V(1,1,1), V(0,0,1) });

            AddGridB("B04_CradleBlock6", "B04 — Berço Assimétrico (6 cubos)",
                "Bloco em C compacto de 6 cubos com apoio projetado no eixo Z para quebra de simetria.",
                new[] { V(0,0,0), V(1,0,0), V(0,1,0), V(0,2,0), V(1,2,0), V(0,0,1) });

            AddGridB("B05_TwinTowers7", "B05 — Torres Desiguais (7 cubos)",
                "Base quadrada 2×2 com duas torres adjacentes de alturas distintas (3 e 2) em bloco 2×3×2.",
                new[] { V(0,0,0), V(1,0,0), V(0,0,1), V(1,0,1), V(0,1,0), V(0,2,0), V(1,1,0) });

            AddGridB("B06_CitadelStep7", "B06 — Cidadela Compacta (7 cubos)",
                "Agrupamento denso de 7 cubos em degraus cruzados dentro de envelope compacto 3×2×2.",
                new[] { V(0,0,0), V(1,0,0), V(2,0,0), V(0,0,1), V(1,0,1), V(1,1,0), V(1,1,1) });

            // =====================================================================
            // FAMILY C — SOLID SCULPTURAL VOLUMES (6 structurally independent carved solids)
            // =====================================================================
            list.Add(new ShapeSpec
            {
                id = "C01_CarvedRampCorner", displayName = "C01 — Canto Esculpido",
                family = ExperimentalStimulusFamily.SolidSculpturalVolumes, componentCount = 3,
                description = "Sólido esculpido com plinto arredondado, ala inclinada em rampa e torre deslocada (geometria independente).",
                build = mb =>
                {
                    mb.AddSculptedBlock(new Vector3(0f, 0f, 0f), new Vector3(2.4f, 0.72f, 1.05f), Quaternion.identity, 0.20f);
                    mb.AddSculptedBlock(new Vector3(0.75f, 0.78f, 0.08f), new Vector3(0.88f, 1.45f, 0.92f), Quaternion.identity, 0.22f);
                    mb.AddSculptedBlock(new Vector3(-0.68f, 0.18f, 0.78f), new Vector3(1.02f, 0.86f, 1.12f), Quaternion.Euler(0, 0, -18f), 0.20f);
                }
            });

            list.Add(new ShapeSpec
            {
                id = "C02_SculptedKeystone", displayName = "C02 — Chave Escultural",
                family = ExperimentalStimulusFamily.SolidSculpturalVolumes, componentCount = 3,
                description = "Espinha vertical arredondada com braço superior em balanço alongado e contraforte frontal baixo.",
                build = mb =>
                {
                    mb.AddSculptedBlock(new Vector3(0f, 0.45f, 0f), new Vector3(0.92f, 2.45f, 0.92f), Quaternion.identity, 0.22f);
                    mb.AddSculptedBlock(new Vector3(0.96f, 1.12f, 0f), new Vector3(1.68f, 0.78f, 0.84f), Quaternion.Euler(0, 0, -10f), 0.20f);
                    mb.AddSculptedBlock(new Vector3(-0.18f, -0.35f, 0.78f), new Vector3(0.84f, 0.82f, 1.18f), Quaternion.identity, 0.20f);
                }
            });

            list.Add(new ShapeSpec
            {
                id = "C03_SteppedBastion", displayName = "C03 — Bastião Suave",
                family = ExperimentalStimulusFamily.SolidSculpturalVolumes, componentCount = 4,
                description = "Volume arquitetônico chanfrado em L com crista elevada deslocada e contraforte lateral.",
                build = mb =>
                {
                    mb.AddSculptedBlock(new Vector3(0f, 0f, 0f), new Vector3(2.35f, 0.68f, 0.95f), Quaternion.identity, 0.18f);
                    mb.AddSculptedBlock(new Vector3(-0.78f, 0f, 0.78f), new Vector3(0.88f, 0.68f, 1.48f), Quaternion.identity, 0.18f);
                    mb.AddSculptedBlock(new Vector3(0.68f, 0.72f, 0f), new Vector3(0.95f, 1.25f, 0.88f), Quaternion.identity, 0.21f);
                    mb.AddSculptedBlock(new Vector3(0.68f, 1.18f, -0.58f), new Vector3(0.76f, 0.64f, 0.96f), Quaternion.identity, 0.18f);
                }
            });

            list.Add(new ShapeSpec
            {
                id = "C04_TwistedCorbel", displayName = "C04 — Consola Torcida",
                family = ExperimentalStimulusFamily.SolidSculpturalVolumes, componentCount = 3,
                description = "Três lobos esculturais arredondados de comprimentos distintos em transição espacial em Z.",
                build = mb =>
                {
                    mb.AddSculptedBlock(new Vector3(-0.65f, -0.58f, 0f), new Vector3(1.65f, 0.76f, 0.86f), Quaternion.identity, 0.21f);
                    mb.AddSculptedBlock(new Vector3(0.05f, 0.22f, 0f), new Vector3(0.86f, 1.68f, 0.86f), Quaternion.Euler(0, 0, -14f), 0.21f);
                    mb.AddSculptedBlock(new Vector3(0.55f, 0.85f, 0.74f), new Vector3(1.12f, 0.74f, 1.32f), Quaternion.identity, 0.20f);
                }
            });

            list.Add(new ShapeSpec
            {
                id = "C05_ArchedPlinth", displayName = "C05 — Pórtico Assimétrico",
                family = ExperimentalStimulusFamily.SolidSculpturalVolumes, componentCount = 4,
                description = "Pórtico maciço esculpido com pilares desiguais, verga superior chanfrada e degrau lateral projetado.",
                build = mb =>
                {
                    mb.AddSculptedBlock(new Vector3(-0.78f, 0.35f, 0f), new Vector3(0.74f, 1.85f, 0.88f), Quaternion.identity, 0.19f);
                    mb.AddSculptedBlock(new Vector3(0.78f, 0.10f, 0f), new Vector3(0.82f, 1.35f, 0.88f), Quaternion.identity, 0.19f);
                    mb.AddSculptedBlock(new Vector3(0.02f, 0.98f, 0f), new Vector3(2.28f, 0.68f, 0.86f), Quaternion.Euler(0, 0, -10f), 0.19f);
                    mb.AddSculptedBlock(new Vector3(-0.78f, -0.35f, 0.84f), new Vector3(0.78f, 0.68f, 1.24f), Quaternion.identity, 0.18f);
                }
            });

            list.Add(new ShapeSpec
            {
                id = "C06_CarvedSaddle", displayName = "C06 — Sela Chanfrada",
                family = ExperimentalStimulusFamily.SolidSculpturalVolumes, componentCount = 3,
                description = "Pedestal maciço com corpo inclinado e projeção ortogonal traseira arredondada.",
                build = mb =>
                {
                    mb.AddSculptedBlock(new Vector3(0f, -0.45f, 0f), new Vector3(2.25f, 0.72f, 1.02f), Quaternion.identity, 0.20f);
                    mb.AddSculptedBlock(new Vector3(-0.55f, 0.42f, 0.15f), new Vector3(0.92f, 1.56f, 0.88f), Quaternion.Euler(14f, 0, 0), 0.21f);
                    mb.AddSculptedBlock(new Vector3(0.76f, 0.15f, -0.68f), new Vector3(0.86f, 1.05f, 1.35f), Quaternion.identity, 0.20f);
                }
            });

            // =====================================================================
            // FAMILY D — MODULAR PRISMS (6 abstract arrangements of rectangular, triangular, trapezoidal & hexagonal prisms)
            // =====================================================================
            Vector2[] TriPoly(float w, float h) => new[] { new Vector2(-w * 0.5f, -h * 0.4f), new Vector2(w * 0.5f, -h * 0.4f), new Vector2(0f, h * 0.6f) };
            Vector2[] TrapPoly(float wb, float wt, float h) => new[] { new Vector2(-wb * 0.5f, -h * 0.5f), new Vector2(wb * 0.5f, -h * 0.5f), new Vector2(wt * 0.5f, h * 0.5f), new Vector2(-wt * 0.5f, h * 0.5f) };
            Vector2[] RegPoly(int sides, float r)
            {
                var pts = new Vector2[sides];
                for (int i = 0; i < sides; i++)
                {
                    float a = (i / (float)sides) * Mathf.PI * 2f + Mathf.PI / sides;
                    pts[i] = new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r);
                }
                return pts;
            }

            list.Add(new ShapeSpec
            {
                id = "D01_TriBeamJunction", displayName = "D01 — Junção Prismática",
                family = ExperimentalStimulusFamily.ModularPrisms, componentCount = 3,
                description = "Viga retangular, prisma triangular transversal e coluna hexagonal deslocada em três eixos.",
                build = mb =>
                {
                    mb.AddBeveledBox(new Vector3(0f, 0f, 0f), new Vector3(2.55f, 0.66f, 0.72f), Quaternion.identity, 0.05f);
                    mb.AddExtrudedPolygon(TriPoly(0.95f, 0.88f), 1.48f, new Vector3(-0.72f, 0.48f, 0.42f), Quaternion.identity, 0.05f);
                    mb.AddExtrudedPolygon(RegPoly(6, 0.42f), 1.55f, new Vector3(0.88f, 0.78f, -0.05f), Quaternion.Euler(90f, 0f, 0f), 0.05f);
                }
            });

            list.Add(new ShapeSpec
            {
                id = "D02_HexaCantilever", displayName = "D02 — Barra Hexagonal",
                family = ExperimentalStimulusFamily.ModularPrisms, componentCount = 3,
                description = "Prisma hexagonal horizontal com apoio retangular deslocado e ala trapezoidal ortogonal.",
                build = mb =>
                {
                    mb.AddExtrudedPolygon(RegPoly(6, 0.44f), 2.50f, new Vector3(0f, 0.2f, 0f), Quaternion.Euler(0f, 90f, 0f), 0.05f);
                    mb.AddBeveledBox(new Vector3(-0.85f, -0.45f, 0f), new Vector3(0.74f, 1.25f, 0.86f), Quaternion.identity, 0.05f);
                    mb.AddExtrudedPolygon(TrapPoly(0.92f, 0.50f, 0.72f), 1.42f, new Vector3(0.82f, 0.42f, 0.68f), Quaternion.identity, 0.05f);
                }
            });

            list.Add(new ShapeSpec
            {
                id = "D03_WedgeFrame", displayName = "D03 — Quadro em Cunha",
                family = ExperimentalStimulusFamily.ModularPrisms, componentCount = 4,
                description = "Duas barras retangulares perpendiculares, cunha triangular inclinada e contraforte lateral curto.",
                build = mb =>
                {
                    mb.AddBeveledBox(new Vector3(0f, -0.3f, 0f), new Vector3(2.35f, 0.62f, 0.68f), Quaternion.identity, 0.05f);
                    mb.AddBeveledBox(new Vector3(0.85f, 0.55f, 0f), new Vector3(0.66f, 1.75f, 0.68f), Quaternion.identity, 0.05f);
                    mb.AddExtrudedPolygon(TriPoly(0.88f, 0.82f), 1.36f, new Vector3(0.85f, 1.05f, 0.62f), Quaternion.identity, 0.05f);
                    mb.AddBeveledBox(new Vector3(-0.78f, -0.3f, -0.64f), new Vector3(0.72f, 0.62f, 1.05f), Quaternion.identity, 0.05f);
                }
            });

            list.Add(new ShapeSpec
            {
                id = "D04_OctaPillarElbow", displayName = "D04 — Pilar Octogonal",
                family = ExperimentalStimulusFamily.ModularPrisms, componentCount = 4,
                description = "Pilar octogonal vertical com dois braços prismáticos desiguais em alturas distintas e topo triangular.",
                build = mb =>
                {
                    mb.AddExtrudedPolygon(RegPoly(8, 0.46f), 2.35f, new Vector3(0f, 0.25f, 0f), Quaternion.Euler(90f, 0f, 0f), 0.05f);
                    mb.AddBeveledBox(new Vector3(0.86f, -0.42f, 0f), new Vector3(1.42f, 0.62f, 0.68f), Quaternion.identity, 0.05f);
                    mb.AddBeveledBox(new Vector3(0f, 0.78f, 0.78f), new Vector3(0.66f, 0.62f, 1.38f), Quaternion.identity, 0.05f);
                    mb.AddExtrudedPolygon(TriPoly(0.84f, 0.72f), 0.92f, new Vector3(1.12f, 0.14f, 0f), Quaternion.Euler(0f, 90f, 0f), 0.05f);
                }
            });

            list.Add(new ShapeSpec
            {
                id = "D05_TrapezoidStep", displayName = "D05 — Degrau Trapezoidal",
                family = ExperimentalStimulusFamily.ModularPrisms, componentCount = 3,
                description = "Base trapezoidal robusta, coluna retangular vertical e barra hexagonal transversal em balanço.",
                build = mb =>
                {
                    mb.AddExtrudedPolygon(TrapPoly(1.15f, 0.68f, 0.76f), 2.45f, new Vector3(0f, -0.45f, 0f), Quaternion.Euler(0f, 90f, 0f), 0.05f);
                    mb.AddBeveledBox(new Vector3(-0.72f, 0.45f, 0f), new Vector3(0.76f, 1.65f, 0.74f), Quaternion.identity, 0.05f);
                    mb.AddExtrudedPolygon(RegPoly(6, 0.38f), 1.55f, new Vector3(-0.72f, 0.92f, 0.72f), Quaternion.identity, 0.05f);
                }
            });

            list.Add(new ShapeSpec
            {
                id = "D06_TriColumnCluster", displayName = "D06 — Conjunto Triangular",
                family = ExperimentalStimulusFamily.ModularPrisms, componentCount = 4,
                description = "Prisma triangular vertical unido a plinto retangular assimétrico, viga ortogonal e contraforte trapezoidal.",
                build = mb =>
                {
                    mb.AddExtrudedPolygon(TriPoly(1.08f, 0.96f), 2.15f, new Vector3(-0.62f, 0.35f, 0f), Quaternion.Euler(90f, 0f, 0f), 0.05f);
                    mb.AddBeveledBox(new Vector3(0.35f, -0.42f, 0f), new Vector3(1.88f, 0.64f, 0.84f), Quaternion.identity, 0.05f);
                    mb.AddBeveledBox(new Vector3(0.92f, -0.42f, 0.78f), new Vector3(0.68f, 0.64f, 1.25f), Quaternion.identity, 0.05f);
                    mb.AddExtrudedPolygon(TrapPoly(0.82f, 0.48f, 0.85f), 0.74f, new Vector3(0.92f, 0.25f, 0.95f), Quaternion.identity, 0.05f);
                }
            });

            // =====================================================================
            // FAMILY E — CONNECTED GEOMETRIC VOLUMES (6 abstract cylinders, spheres & connector hubs)
            // Uniform sphere radii & rod thickness (zero color/size marker shortcuts); pure 3D chiral geometry!
            // =====================================================================
            const float NodeR = 0.40f;
            const float RodR = 0.21f;

            void AddNodeLink(MeshBuilder mb, Vector3[] nodes, (int a, int b)[] edges)
            {
                for (int i = 0; i < nodes.Length; i++)
                    mb.AddSphere(nodes[i], NodeR, 10, 16);
                for (int i = 0; i < edges.Length; i++)
                    mb.AddCylinderBetween(nodes[edges[i].a], nodes[edges[i].b], RodR, 16);
            }

            list.Add(new ShapeSpec
            {
                id = "E01_TriArmHub", displayName = "E01 — Núcleo de Três Braços",
                family = ExperimentalStimulusFamily.ConnectedGeometricVolumes, componentCount = 9,
                description = "Esferas uniformes conectadas por cilindros ortogonais de comprimentos distintos e ramo lateral perpendicular.",
                build = mb =>
                {
                    var n = new[]
                    {
                        new Vector3(0f, 0f, 0f),
                        new Vector3(1.45f, 0f, 0f),
                        new Vector3(0f, 1.15f, 0f),
                        new Vector3(0f, 0f, 1.85f),
                        new Vector3(1.45f, 1.05f, 0f)
                    };
                    AddNodeLink(mb, n, new[] { (0,1), (0,2), (0,3), (1,4) });
                }
            });

            list.Add(new ShapeSpec
            {
                id = "E02_ChiralZigzag", displayName = "E02 — Zigue-Zague Espacial",
                family = ExperimentalStimulusFamily.ConnectedGeometricVolumes, componentCount = 7,
                description = "Quatro esferas iguais ligadas por três hastes cilíndricas não coplanares de comprimentos assimétricos.",
                build = mb =>
                {
                    var n = new[]
                    {
                        new Vector3(-1.35f, -0.55f, 0f),
                        new Vector3(0.25f, -0.55f, 0f),
                        new Vector3(0.25f, 0.95f, 0f),
                        new Vector3(0.75f, 0.95f, 1.55f)
                    };
                    AddNodeLink(mb, n, new[] { (0,1), (1,2), (2,3) });
                }
            });

            list.Add(new ShapeSpec
            {
                id = "E03_BranchTrunk", displayName = "E03 — Tronco Ramificado",
                family = ExperimentalStimulusFamily.ConnectedGeometricVolumes, componentCount = 8,
                description = "Cilindro central com dois braços perpendiculares em alturas distintas e extensão oblíqua.",
                build = mb =>
                {
                    var n = new[]
                    {
                        new Vector3(0f, -1.05f, 0f),
                        new Vector3(0f, 0.05f, 0f),
                        new Vector3(0f, 1.15f, 0f),
                        new Vector3(1.48f, 0.05f, 0f),
                        new Vector3(0f, 1.15f, 1.25f)
                    };
                    mb.AddCylinderBetween(n[0], n[2], 0.28f, 18);
                    mb.AddSphere(n[0], NodeR);
                    mb.AddSphere(n[2], NodeR);
                    mb.AddSphere(n[3], NodeR);
                    mb.AddSphere(n[4], NodeR);
                    mb.AddCylinderBetween(n[1], n[3], RodR, 16);
                    mb.AddCylinderBetween(n[2], n[4], RodR, 16);
                    // Secondary perpendicular spur on lower arm
                    var tip = new Vector3(1.48f, -0.82f, -0.55f);
                    mb.AddSphere(tip, NodeR);
                    mb.AddCylinderBetween(n[3], tip, RodR, 16);
                }
            });

            list.Add(new ShapeSpec
            {
                id = "E04_HelixNodes", displayName = "E04 — Hélice de Nós",
                family = ExperimentalStimulusFamily.ConnectedGeometricVolumes, componentCount = 9,
                description = "Cadeia helicoidal 3D de cinco esferas uniformes e quatro conectores cilíndricos inclinados.",
                build = mb =>
                {
                    var n = new[]
                    {
                        new Vector3(-1.20f, -0.95f, -0.45f),
                        new Vector3(0.15f, -0.55f, -0.85f),
                        new Vector3(0.95f, 0.20f, 0.15f),
                        new Vector3(0.05f, 0.95f, 0.95f),
                        new Vector3(-0.95f, 1.25f, 0.20f)
                    };
                    AddNodeLink(mb, n, new[] { (0,1), (1,2), (2,3), (3,4) });
                }
            });

            list.Add(new ShapeSpec
            {
                id = "E05_OffsetTripod", displayName = "E05 — Tripé Assimétrico",
                family = ExperimentalStimulusFamily.ConnectedGeometricVolumes, componentCount = 9,
                description = "Núcleo cilíndrico central com três hastes em elevações e comprimentos distintos e ramo terminal.",
                build = mb =>
                {
                    var hub = new Vector3(0f, 0f, 0f);
                    var a = new Vector3(1.55f, -0.35f, 0f);
                    var b = new Vector3(-0.65f, 1.15f, 0.85f);
                    var c = new Vector3(-0.85f, -0.55f, -1.10f);
                    var d = new Vector3(1.55f, 0.72f, 0.55f);
                    mb.AddCylinderBetween(new Vector3(0, -0.45f, 0), new Vector3(0, 0.45f, 0), 0.36f, 18);
                    mb.AddSphere(a, NodeR); mb.AddSphere(b, NodeR); mb.AddSphere(c, NodeR); mb.AddSphere(d, NodeR);
                    mb.AddCylinderBetween(hub, a, RodR, 16);
                    mb.AddCylinderBetween(hub, b, RodR, 16);
                    mb.AddCylinderBetween(hub, c, RodR, 16);
                    mb.AddCylinderBetween(a, d, RodR, 16);
                }
            });

            list.Add(new ShapeSpec
            {
                id = "E06_DoubleHubLink", displayName = "E06 — Eixo Duplo Quiral",
                family = ExperimentalStimulusFamily.ConnectedGeometricVolumes, componentCount = 9,
                description = "Dois núcleos esféricos ligados por eixo central com braços perpendiculares desiguais em planos ortogonais.",
                build = mb =>
                {
                    var n = new[]
                    {
                        new Vector3(-0.95f, 0f, 0f),
                        new Vector3(0.95f, 0f, 0f),
                        new Vector3(-0.95f, 1.38f, 0f),
                        new Vector3(0.95f, 0f, 1.25f),
                        new Vector3(0.95f, -0.92f, 1.25f)
                    };
                    AddNodeLink(mb, n, new[] { (0,1), (0,2), (1,3), (3,4) });
                }
            });

            return list;
        }

        private static void BuildPolycube(MeshBuilder mb, Vector3Int[] cells, float bevel, bool creaseUv)
        {
            if (bevel <= 0.04f)
            {
                // Clean outer-face polycube with slight inward micro-chamfer look via crisp face UVs
                var occupied = new HashSet<Vector3Int>(cells);
                Vector3Int[] dirs = { Vector3Int.right, Vector3Int.left, Vector3Int.up, Vector3Int.down, new Vector3Int(0,0,1), new Vector3Int(0,0,-1) };
                foreach (var cell in cells)
                {
                    foreach (var d in dirs)
                    {
                        if (occupied.Contains(cell + d)) continue;
                        Vector3 n = d;
                        Vector3 u = Mathf.Abs(n.y) > 0.5f ? Vector3.right : Vector3.up;
                        Vector3 v = Vector3.Cross(n, u);
                        Vector3 mid = (Vector3)cell + n * 0.5f;
                        // Ensure outward CCW winding matching normal n
                        Vector3 a = mid - u * 0.5f - v * 0.5f;
                        Vector3 b = mid + u * 0.5f - v * 0.5f;
                        Vector3 c = mid + u * 0.5f + v * 0.5f;
                        Vector3 e = mid - u * 0.5f + v * 0.5f;
                        if (Vector3.Dot(Vector3.Cross(b - a, c - a), n) < 0f)
                            mb.AddQuad(a, e, c, b, n, creaseUv);
                        else
                            mb.AddQuad(a, b, c, e, n, creaseUv);
                    }
                }
            }
            else
            {
                // Individual gently beveled toy cubes for Family B (tactile wooden construction block look!)
                foreach (var cell in cells)
                    mb.AddBeveledBox((Vector3)cell, Vector3.one * 0.995f, Quaternion.identity, bevel, faceCreaseUv: creaseUv);
            }
        }

        private static Vector3Int V(int x, int y, int z) => new Vector3Int(x, y, z);

        private static Mesh SaveOrReplaceMesh(Mesh fresh, string assetPath)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            if (existing != null)
            {
                EditorUtility.CopySerialized(fresh, existing);
                UnityEngine.Object.DestroyImmediate(fresh);
                EditorUtility.SetDirty(existing);
                return existing;
            }
            AssetDatabase.CreateAsset(fresh, assetPath);
            return fresh;
        }

        private static GameObject SaveOrReplacePrefab(string id, Mesh refMesh, Material defaultMat, string prefabPath)
        {
            var go = new GameObject(id, typeof(MeshFilter), typeof(MeshRenderer));
            go.GetComponent<MeshFilter>().sharedMesh = refMesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = defaultMat;
            var saved = PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
            UnityEngine.Object.DestroyImmediate(go);
            return saved;
        }

        private static ExperimentalStimulusItem SaveOrUpdateItem(
            ShapeSpec spec,
            Mesh refMesh,
            Mesh mirMesh,
            GameObject prefab,
            float radius,
            int symCount,
            StimulusChiralityValidator.MeshValidationResult mRes)
        {
            string path = $"{DataDir}/{spec.id}.asset";
            var item = AssetDatabase.LoadAssetAtPath<ExperimentalStimulusItem>(path);
            if (item == null)
            {
                item = ScriptableObject.CreateInstance<ExperimentalStimulusItem>();
                AssetDatabase.CreateAsset(item, path);
            }

            item.shapeId = spec.id;
            item.displayName = spec.displayName;
            item.family = spec.family;
            item.isAppearanceVariantOnly = false;
            item.variantSourceId = "";
            item.geometryDescription = spec.description;
            item.componentCount = spec.componentCount;
            item.gridCells = spec.gridCells ?? Array.Empty<Vector3Int>();
            item.referenceMesh = refMesh;
            item.mirroredMesh = mirMesh;
            item.prefab = prefab;
            item.framingRadius = radius;
            item.validationStatus = mRes.status;
            item.properSymmetryCount = symCount;
            item.minInertiaGapRatio = mRes.minInertiaGapRatio;
            item.minMirrorHausdorffNormalized = mRes.minMirrorHausdorffNormalized;
            item.minSilhouetteFillRatio = mRes.minSilhouetteFill;
            item.maxSilhouetteFillRatio = mRes.maxSilhouetteFill;
            item.occlusionRiskNote = mRes.occlusionNote;
            item.silhouetteAmbiguityNote = mRes.ambiguityNote;
            item.experimentalCaveat = "Protótipo experimental E1-E2; não validado psicometricamente nem integrado ao catálogo jogável.";

            EditorUtility.SetDirty(item);
            return item;
        }

        private static void WriteManifestJson(ExperimentalStimulusCatalog catalog)
        {
            var sb = new StringBuilder();
            sb.AppendLine("{");
            sb.AppendLine("  \"schema\": \"mpr-experimental-stimulus-manifest/v1\",");
            sb.AppendLine("  \"status\": \"experimental_unvalidated\",");
            sb.AppendLine("  \"playableCatalogModified\": false,");
            sb.AppendLine($"  \"totalIdentities\": {catalog.items.Length},");
            sb.AppendLine("  \"materialFinishes\": [");
            for (int i = 0; i < catalog.materialFinishes.Length; i++)
            {
                var f = catalog.materialFinishes[i];
                string comma = i + 1 < catalog.materialFinishes.Length ? "," : "";
                sb.AppendLine($"    {{ \"id\": \"{Esc(f.finishId)}\", \"displayName\": \"{Esc(f.displayName)}\", \"description\": \"{Esc(f.description)}\" }}{comma}");
            }
            sb.AppendLine("  ],");
            sb.AppendLine("  \"items\": [");
            for (int i = 0; i < catalog.items.Length; i++)
            {
                var it = catalog.items[i];
                string comma = i + 1 < catalog.items.Length ? "," : "";
                sb.AppendLine("    {");
                sb.AppendLine($"      \"shapeId\": \"{Esc(it.shapeId)}\",");
                sb.AppendLine($"      \"displayName\": \"{Esc(it.displayName)}\",");
                sb.AppendLine($"      \"family\": \"{it.family}\",");
                sb.AppendLine($"      \"isAppearanceVariantOnly\": {(it.isAppearanceVariantOnly ? "true" : "false")},");
                sb.AppendLine($"      \"componentCount\": {it.componentCount},");
                sb.AppendLine($"      \"geometryDescription\": \"{Esc(it.geometryDescription)}\",");
                sb.AppendLine($"      \"framingRadius\": {it.framingRadius.ToString("F4", System.Globalization.CultureInfo.InvariantCulture)},");
                sb.AppendLine($"      \"vertices\": {(it.referenceMesh != null ? it.referenceMesh.vertexCount : 0)},");
                sb.AppendLine($"      \"triangles\": {(it.referenceMesh != null ? it.referenceMesh.triangles.Length / 3 : 0)},");
                sb.AppendLine($"      \"validationStatus\": \"{it.validationStatus}\",");
                sb.AppendLine($"      \"properSymmetryCount\": {it.properSymmetryCount},");
                sb.AppendLine($"      \"minInertiaGapRatio\": {it.minInertiaGapRatio.ToString("F4", System.Globalization.CultureInfo.InvariantCulture)},");
                sb.AppendLine($"      \"minMirrorHausdorffNormalized\": {it.minMirrorHausdorffNormalized.ToString("F4", System.Globalization.CultureInfo.InvariantCulture)},");
                sb.AppendLine($"      \"minCrossShapeHausdorffNormalized\": {it.minCrossShapeHausdorffNormalized.ToString("F4", System.Globalization.CultureInfo.InvariantCulture)},");
                sb.AppendLine($"      \"nearestShapeId\": \"{Esc(it.nearestShapeId)}\",");
                sb.AppendLine($"      \"silhouetteFillRange\": [{it.minSilhouetteFillRatio.ToString("F3", System.Globalization.CultureInfo.InvariantCulture)}, {it.maxSilhouetteFillRatio.ToString("F3", System.Globalization.CultureInfo.InvariantCulture)}],");
                sb.AppendLine($"      \"occlusionRiskNote\": \"{Esc(it.occlusionRiskNote)}\",");
                sb.AppendLine($"      \"silhouetteAmbiguityNote\": \"{Esc(it.silhouetteAmbiguityNote)}\"");
                sb.AppendLine($"    }}{comma}");
            }
            sb.AppendLine("  ]");
            sb.AppendLine("}");
            File.WriteAllText(ManifestPath, sb.ToString(), Encoding.UTF8);
        }

        private static string Esc(string s) => string.IsNullOrEmpty(s) ? "" : s.Replace("\\", "\\\\").Replace("\"", "\\\"");

        private static void EnsureFolder(string assetPath)
        {
            if (AssetDatabase.IsValidFolder(assetPath)) return;
            string parent = Path.GetDirectoryName(assetPath).Replace("\\", "/");
            string name = Path.GetFileName(assetPath);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
                EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, name);
        }
    }
}
