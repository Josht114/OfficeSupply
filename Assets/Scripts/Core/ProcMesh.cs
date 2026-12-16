using System;
using System.Collections.Generic;
using UnityEngine;

namespace OfficeSupply
{
    /// <summary>An elliptical cross-section used to loft smooth body parts.</summary>
    public struct Ring
    {
        /// <summary>Position along the loft axis.</summary>
        public float t;
        /// <summary>Radius along X.</summary>
        public float a;
        /// <summary>Radius along the second axis (Z for Y-lofts, Y for Z-lofts).</summary>
        public float b;
        /// <summary>Centre offset (X, and Z for Y-lofts / Y for Z-lofts).</summary>
        public float cx, cy;

        public Ring(float t, float a, float b, float cx = 0f, float cy = 0f)
        {
            this.t = t; this.a = a; this.b = b; this.cx = cx; this.cy = cy;
        }

        public static Ring Lerp(Ring p, Ring q, float u) => new Ring(
            Mathf.Lerp(p.t, q.t, u), Mathf.Lerp(p.a, q.a, u), Mathf.Lerp(p.b, q.b, u),
            Mathf.Lerp(p.cx, q.cx, u), Mathf.Lerp(p.cy, q.cy, u));
    }

    /// <summary>Generates smooth organic meshes (lofted tubes, sculpted ellipsoids, surface-hugging strips).</summary>
    public static class ProcMesh
    {
        // ------------------------------------------------------------ rings
        public static List<Ring> Smooth(IList<Ring> r, int sub)
        {
            var o = new List<Ring>();
            if (sub <= 1 || r.Count < 3) { o.AddRange(r); return o; }
            for (int i = 0; i < r.Count - 1; i++)
            {
                Ring p0 = r[Mathf.Max(i - 1, 0)], p1 = r[i], p2 = r[i + 1], p3 = r[Mathf.Min(i + 2, r.Count - 1)];
                for (int s = 0; s < sub; s++)
                {
                    float u = s / (float)sub;
                    o.Add(new Ring(
                        CR(p0.t, p1.t, p2.t, p3.t, u),
                        Mathf.Max(0.001f, CR(p0.a, p1.a, p2.a, p3.a, u)),
                        Mathf.Max(0.001f, CR(p0.b, p1.b, p2.b, p3.b, u)),
                        CR(p0.cx, p1.cx, p2.cx, p3.cx, u),
                        CR(p0.cy, p1.cy, p2.cy, p3.cy, u)));
                }
            }
            o.Add(r[r.Count - 1]);
            return o;
        }

        static float CR(float a, float b, float c, float d, float u) =>
            0.5f * (2f * b + (-a + c) * u + (2f * a - 5f * b + 4f * c - d) * u * u + (-a + 3f * b - 3f * c + d) * u * u * u);

        static Vector3 Center(Ring r, bool alongZ) => alongZ ? new Vector3(r.cx, r.cy, r.t) : new Vector3(r.cx, r.t, r.cy);

        static Vector3 Point(Ring r, float ang, bool alongZ)
        {
            float c = Mathf.Cos(ang), s = Mathf.Sin(ang);
            return alongZ
                ? new Vector3(r.cx + r.a * c, r.cy + r.b * s, r.t)
                : new Vector3(r.cx + r.a * c, r.t, r.cy + r.b * s);
        }

        static void Tri(List<int> tris, List<Vector3> v, int i0, int i1, int i2, Vector3 outward)
        {
            Vector3 n = Vector3.Cross(v[i1] - v[i0], v[i2] - v[i0]);
            if (Vector3.Dot(n, outward) < 0f) { tris.Add(i0); tris.Add(i2); tris.Add(i1); }
            else { tris.Add(i0); tris.Add(i1); tris.Add(i2); }
        }

        static Mesh Finish(string name, List<Vector3> v, List<int> t)
        {
            var m = new Mesh { name = name };
            if (v.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(v);
            m.SetTriangles(t, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        // ------------------------------------------------------------ loft
        /// <summary>Smooth tube through a series of elliptical rings along local Y (or Z).</summary>
        public static Mesh Loft(string name, IList<Ring> rings, int segments = 20, int smooth = 4,
            bool alongZ = false, bool capStart = true, bool capEnd = true)
        {
            var R = Smooth(rings, smooth);
            var v = new List<Vector3>();
            var t = new List<int>();
            int n = segments;

            foreach (var r in R)
                for (int j = 0; j < n; j++)
                    v.Add(Point(r, j * Mathf.PI * 2f / n, alongZ));

            Vector3 axis = alongZ ? Vector3.forward : Vector3.up;
            for (int i = 0; i < R.Count - 1; i++)
            {
                Vector3 mid = (Center(R[i], alongZ) + Center(R[i + 1], alongZ)) * 0.5f;
                for (int j = 0; j < n; j++)
                {
                    int a = i * n + j, b = i * n + (j + 1) % n, c = (i + 1) * n + j, d = (i + 1) * n + (j + 1) % n;
                    Vector3 centroid = (v[a] + v[b] + v[c] + v[d]) * 0.25f;
                    Vector3 o = Vector3.ProjectOnPlane(centroid - mid, axis);
                    Tri(t, v, a, c, b, o);
                    Tri(t, v, b, c, d, o);
                }
            }

            if (capStart) Cap(v, t, R, 0, n, alongZ, axis * Mathf.Sign(R[0].t - R[1].t));
            if (capEnd) Cap(v, t, R, R.Count - 1, n, alongZ, axis * Mathf.Sign(R[R.Count - 1].t - R[R.Count - 2].t));
            return Finish(name, v, t);
        }

        static void Cap(List<Vector3> v, List<int> t, List<Ring> R, int ri, int n, bool alongZ, Vector3 dir)
        {
            int start = v.Count;
            v.Add(Center(R[ri], alongZ));
            for (int j = 0; j < n; j++) v.Add(Point(R[ri], j * Mathf.PI * 2f / n, alongZ));
            for (int j = 0; j < n; j++)
                Tri(t, v, start, start + 1 + j, start + 1 + (j + 1) % n, dir);
        }

        // ------------------------------------------------------------ sculpted ellipsoid
        /// <summary>
        /// UV-sphere scaled to <paramref name="radii"/>, optionally reshaped per vertex and trimmed.
        /// The shape callback receives the unit direction and the ellipsoid point and returns the new point.
        /// </summary>
        public static Mesh Ellipsoid(string name, Vector3 center, Vector3 radii, int lat = 20, int lon = 28,
            Func<Vector3, Vector3, Vector3> shape = null, Func<Vector3, bool> keep = null)
        {
            var v = new List<Vector3>();
            var dirs = new List<Vector3>();
            var t = new List<int>();
            for (int i = 0; i <= lat; i++)
            {
                float th = -Mathf.PI / 2f + Mathf.PI * i / lat;
                for (int j = 0; j < lon; j++)
                {
                    float ph = Mathf.PI * 2f * j / lon;
                    var d = new Vector3(Mathf.Cos(th) * Mathf.Sin(ph), Mathf.Sin(th), Mathf.Cos(th) * Mathf.Cos(ph));
                    var p = Vector3.Scale(d, radii);
                    if (shape != null) p = shape(d, p);
                    v.Add(p + center);
                    dirs.Add(d);
                }
            }
            for (int i = 0; i < lat; i++)
                for (int j = 0; j < lon; j++)
                {
                    int a = i * lon + j, b = i * lon + (j + 1) % lon, c = (i + 1) * lon + j, d = (i + 1) * lon + (j + 1) % lon;
                    if (keep != null && !(keep(dirs[a]) && keep(dirs[b]) && keep(dirs[c]) && keep(dirs[d]))) continue;
                    Vector3 o = (v[a] + v[b] + v[c] + v[d]) * 0.25f - center;
                    if (i > 0) Tri(t, v, a, c, b, o);
                    if (i < lat - 1) Tri(t, v, b, c, d, o);
                }
            return Finish(name, v, t);
        }

        // ------------------------------------------------------------ surface strips
        /// <summary>Interpolated ring of a Y-loft (rings sorted by ascending t) at height y.</summary>
        public static Ring Sample(IList<Ring> body, float y)
        {
            if (y <= body[0].t) return body[0];
            for (int i = 0; i < body.Count - 1; i++)
                if (y <= body[i + 1].t)
                    return Ring.Lerp(body[i], body[i + 1], Mathf.InverseLerp(body[i].t, body[i + 1].t, y));
            return body[body.Count - 1];
        }

        /// <summary>Point on the front (+Z) surface of a Y-loft, pushed out along the normal.</summary>
        public static Vector3 SurfacePoint(IList<Ring> body, float y, float x, float offset, out Vector3 normal)
        {
            var r = Sample(body, y);
            float nx = Mathf.Clamp((x - r.cx) / r.a, -0.999f, 0.999f);
            float nz = Mathf.Sqrt(1f - nx * nx);
            var p = new Vector3(x, y, r.cy + r.b * nz);
            normal = new Vector3(nx / r.a, 0f, nz / r.b).normalized;
            return p + normal * offset;
        }

        public static Vector3 SurfacePoint(IList<Ring> body, float y, float x, float offset)
            => SurfacePoint(body, y, x, offset, out _);

        /// <summary>
        /// A thin panel that hugs the front of a Y-loft (shirt, tie, lapels, pockets).
        /// Each row is (y, xLeft, xRight).
        /// </summary>
        public static Mesh SurfaceStrip(string name, IList<Ring> body, IList<Vector3> rows, int cols, float offset)
        {
            var v = new List<Vector3>();
            var nrm = new List<Vector3>();
            var t = new List<int>();
            foreach (var row in rows)
                for (int c = 0; c <= cols; c++)
                {
                    float x = Mathf.Lerp(row.y, row.z, c / (float)cols);
                    v.Add(SurfacePoint(body, row.x, x, offset, out var n));
                    nrm.Add(n);
                }
            int w = cols + 1;
            for (int i = 0; i < rows.Count - 1; i++)
                for (int c = 0; c < cols; c++)
                {
                    int a = i * w + c, b = a + 1, cc = a + w, d = cc + 1;
                    Vector3 o = nrm[a] + nrm[d];
                    Tri(t, v, a, cc, b, o);
                    Tri(t, v, b, cc, d, o);
                }
            return Finish(name, v, t);
        }
    }
}
