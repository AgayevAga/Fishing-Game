using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace LanternCove.EditorTools
{
    /// Procedural mesh generators for the soft, chunky cozy look. Meshes are saved under Assets/LanternCove/Meshes.
    public static class CozyMeshes
    {
        public const string Dir = "Assets/LanternCove/Meshes";

        // ------------------------------------------------------------------ saving

        public static Mesh Save(Mesh m, string name)
        {
            if (!AssetDatabase.IsValidFolder(Dir)) AssetDatabase.CreateFolder("Assets/LanternCove", "Meshes");
            string path = $"{Dir}/{name}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            m.name = name;
            if (existing != null)
            {
                // Rewrite through the Mesh API. CopySerialized leaves the GPU buffers stale when the
                // vertex count changes, which draws old triangles over new vertices (long spikes).
                existing.Clear();
                existing.indexFormat = m.indexFormat;
                existing.SetVertices(m.vertices);
                if (m.normals.Length == m.vertexCount) existing.SetNormals(m.normals);
                if (m.colors.Length == m.vertexCount) existing.SetColors(m.colors);
                if (m.uv.Length == m.vertexCount) existing.SetUVs(0, m.uv);
                if (m.tangents.Length == m.vertexCount) existing.SetTangents(m.tangents);
                existing.subMeshCount = m.subMeshCount;
                for (int i = 0; i < m.subMeshCount; i++) existing.SetTriangles(m.GetTriangles(i), i);
                existing.RecalculateBounds();
                existing.name = name;
                EditorUtility.SetDirty(existing);
                return existing;
            }
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        // ------------------------------------------------------------------ rounded box

        /// A box with rounded edges and corners, smooth normals. Centered on the origin.
        /// Global detail level. Everything the builder makes goes through here, so one number trades
        /// the old low-poly look for rounder, denser shapes: blobs get one more subdivision, lathes and
        /// tori get more sides, rounded boxes get more corner rings.
        public const float Detail = 1.75f;
        static int More(int n) => Mathf.Max(n, Mathf.RoundToInt(n * Detail));

        public static Mesh RoundedBox(Vector3 size, float radius, int k = 3)
        {
            k += 2;
            Vector3 h = size * 0.5f;
            radius = Mathf.Min(radius, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * 0.999f);
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var tris = new List<int>();

            float[] Coords(float half)
            {
                var c = new List<float>();
                for (int i = 0; i <= k; i++) c.Add(-half + radius * i / k);
                if (half - radius > -half + radius + 1e-4f) c.Add(half - radius);
                for (int i = 1; i <= k; i++) c.Add(half - radius + radius * i / k);
                return c.ToArray();
            }

            void Face(Vector3 n, Vector3 u, Vector3 v)
            {
                float hn = Vector3.Scale(h, Abs(n)).magnitude;
                float[] cu = Coords(Vector3.Scale(h, Abs(u)).magnitude);
                float[] cv = Coords(Vector3.Scale(h, Abs(v)).magnitude);
                int start = verts.Count;
                for (int j = 0; j < cv.Length; j++)
                for (int i = 0; i < cu.Length; i++)
                {
                    Vector3 p = n * hn + u * cu[i] + v * cv[j];
                    Vector3 inner = new Vector3(
                        Mathf.Clamp(p.x, -h.x + radius, h.x - radius),
                        Mathf.Clamp(p.y, -h.y + radius, h.y - radius),
                        Mathf.Clamp(p.z, -h.z + radius, h.z - radius));
                    Vector3 d = p - inner;
                    Vector3 nn = d.sqrMagnitude > 1e-8f ? d.normalized : n;
                    verts.Add(inner + nn * radius);
                    norms.Add(nn);
                }
                int w = cu.Length;
                for (int j = 0; j < cv.Length - 1; j++)
                for (int i = 0; i < w - 1; i++)
                {
                    int a = start + j * w + i, b = a + 1, c = a + w, d2 = c + 1;
                    tris.Add(a); tris.Add(d2); tris.Add(b);
                    tris.Add(a); tris.Add(c); tris.Add(d2);
                }
            }

            Face(Vector3.right, Vector3.up, Vector3.forward);
            Face(Vector3.left, Vector3.forward, Vector3.up);
            Face(Vector3.up, Vector3.forward, Vector3.right);
            Face(Vector3.down, Vector3.right, Vector3.forward);
            Face(Vector3.forward, Vector3.right, Vector3.up);
            Face(Vector3.back, Vector3.up, Vector3.right);

            var m = new Mesh();
            m.SetVertices(verts);
            m.SetNormals(norms);
            m.SetTriangles(tris, 0);
            FixWindingFromCenter(m, Vector3.zero);
            m.RecalculateBounds();
            return m;
        }

        static Vector3 Abs(Vector3 v) => new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));

        // ------------------------------------------------------------------ icosphere blob

        /// Radius-0.5 icosphere; noise > 0 gives a lumpy, organic blob.
        public static Mesh Blob(int subdiv, float noise = 0f, int seed = 0, float flattenBottom = 0f)
        {
            subdiv = Mathf.Min(4, subdiv + 1);
            float t = (1f + Mathf.Sqrt(5f)) / 2f;
            var v = new List<Vector3>
            {
                new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
                new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
                new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1),
            };
            for (int i = 0; i < v.Count; i++) v[i] = v[i].normalized;
            var f = new List<int>
            {
                0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
                3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1,
            };
            for (int s = 0; s < subdiv; s++)
            {
                var cache = new Dictionary<long, int>();
                int Mid(int a, int b)
                {
                    long key = a < b ? ((long)a << 32) + b : ((long)b << 32) + a;
                    if (cache.TryGetValue(key, out int idx)) return idx;
                    v.Add(((v[a] + v[b]) * 0.5f).normalized);
                    cache[key] = v.Count - 1;
                    return v.Count - 1;
                }
                var nf = new List<int>();
                for (int i = 0; i < f.Count; i += 3)
                {
                    int a = f[i], b = f[i + 1], c = f[i + 2];
                    int ab = Mid(a, b), bc = Mid(b, c), ca = Mid(c, a);
                    nf.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
                }
                f = nf;
            }
            var rnd = new System.Random(seed);
            float ox = (float)rnd.NextDouble() * 100f, oy = (float)rnd.NextDouble() * 100f;
            for (int i = 0; i < v.Count; i++)
            {
                Vector3 p = v[i] * 0.5f;
                if (noise > 0f)
                {
                    // Broad lumps plus a finer octave of knobbly detail, sampled on three planes so
                    // the bumps wrap the whole shape instead of streaking along one axis.
                    float broad = Noise3(p * 2.3f, ox, oy) - 0.5f;
                    float fine = Noise3(p * 6.5f, oy + 31f, ox + 17f) - 0.5f;
                    p *= 1f + broad * noise + fine * noise * 0.32f;
                }
                if (flattenBottom > 0f && p.y < 0f) p.y *= 1f - flattenBottom;
                v[i] = p;
            }
            var m = new Mesh();
            m.SetVertices(v);
            m.SetTriangles(f, 0);
            FixWindingFromCenter(m, Vector3.zero);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        static float Noise3(Vector3 p, float ox, float oy)
        {
            float a = Mathf.PerlinNoise(p.x + ox, p.y + oy);
            float b = Mathf.PerlinNoise(p.y + oy * 0.7f, p.z + ox * 1.3f);
            float c = Mathf.PerlinNoise(p.z + ox * 0.4f, p.x + oy * 1.9f);
            return (a + b + c) / 3f * 1.35f - 0.175f;   // re-stretch: the average of three is flatter
        }

        // ------------------------------------------------------------------ lathe

        /// Revolves a profile of (radius, y) points around the Y axis. Caps close zero-radius ends naturally.
        public static Mesh Lathe(Vector2[] profile, int sides, bool capBottom = true, bool capTop = true)
        {
            sides = More(sides);
            var v = new List<Vector3>();
            var tris = new List<int>();
            for (int r = 0; r < profile.Length; r++)
                for (int s = 0; s < sides; s++)
                {
                    float a = s * Mathf.PI * 2f / sides;
                    v.Add(new Vector3(Mathf.Cos(a) * profile[r].x, profile[r].y, Mathf.Sin(a) * profile[r].x));
                }
            float midY = 0f;
            foreach (var pt in profile) midY += pt.y;
            midY /= profile.Length;
            System.Func<Vector3, Vector3> outward = cen => cen - new Vector3(0f, midY, 0f);
            for (int r = 0; r < profile.Length - 1; r++)
                for (int s = 0; s < sides; s++)
                {
                    int a = r * sides + s, b = r * sides + (s + 1) % sides;
                    int c = (r + 1) * sides + s, d = (r + 1) * sides + (s + 1) % sides;
                    AddOutward(v, tris, a, b, d, outward);
                    AddOutward(v, tris, a, d, c, outward);
                }
            if (capBottom && profile[0].x > 1e-4f)
            {
                int center = v.Count;
                v.Add(new Vector3(0, profile[0].y, 0));
                for (int s = 0; s < sides; s++)
                    AddOutward(v, tris, center, s, (s + 1) % sides, _ => Vector3.down);
            }
            int last = profile.Length - 1;
            if (capTop && profile[last].x > 1e-4f)
            {
                int center = v.Count;
                v.Add(new Vector3(0, profile[last].y, 0));
                int baseIdx = last * sides;
                for (int s = 0; s < sides; s++)
                    AddOutward(v, tris, center, baseIdx + s, baseIdx + (s + 1) % sides, _ => Vector3.up);
            }
            var m = new Mesh();
            m.SetVertices(v);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        static void AddOutward(List<Vector3> v, List<int> tris, int a, int b, int c, System.Func<Vector3, Vector3> outward)
        {
            Vector3 n = Vector3.Cross(v[b] - v[a], v[c] - v[a]);
            Vector3 centroid = (v[a] + v[b] + v[c]) / 3f;
            if (Vector3.Dot(n, outward(centroid)) >= 0f) { tris.Add(a); tris.Add(b); tris.Add(c); }
            else { tris.Add(a); tris.Add(c); tris.Add(b); }
        }

        /// Smooth rounded cylinder (post, bucket, barrel): radius, height, edge rounding.
        public static Mesh RoundedCylinder(float radius, float height, float round, int sides = 20, float bulge = 0f)
        {
            var p = new List<Vector2>();
            int k = 4;
            float hy = height * 0.5f;
            p.Add(new Vector2(0.0001f, -hy));
            for (int i = 0; i <= k; i++)
            {
                float a = -Mathf.PI / 2f + (Mathf.PI / 2f) * i / k;
                p.Add(new Vector2(radius - round + Mathf.Cos(a) * round, -hy + round + Mathf.Sin(a) * round));
            }
            for (int i = 1; i < 4; i++)
            {
                float y = Mathf.Lerp(-hy + round, hy - round, i / 4f);
                float b = Mathf.Sin(i / 4f * Mathf.PI) * bulge;
                p.Add(new Vector2(radius + b, y));
            }
            for (int i = 0; i <= k; i++)
            {
                float a = (Mathf.PI / 2f) * i / k;
                p.Add(new Vector2(radius - round + Mathf.Cos(a) * round, hy - round + Mathf.Sin(a) * round));
            }
            p.Add(new Vector2(0.0001f, hy));
            return Lathe(p.ToArray(), sides, false, false);
        }

        /// Ring torus around the Y axis.
        public static Mesh Torus(float major, float minor, int seg = 32, int sides = 10)
        {
            seg = More(seg); sides = More(sides);
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var tris = new List<int>();
            for (int i = 0; i < seg; i++)
            {
                float a = i * Mathf.PI * 2f / seg;
                Vector3 c = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                for (int j = 0; j < sides; j++)
                {
                    float b = j * Mathf.PI * 2f / sides;
                    Vector3 dir = c * Mathf.Cos(b) + Vector3.up * Mathf.Sin(b);
                    v.Add(c * major + dir * minor);
                    n.Add(dir);
                }
            }
            for (int i = 0; i < seg; i++)
                for (int j = 0; j < sides; j++)
                {
                    int a = i * sides + j, b = ((i + 1) % seg) * sides + j;
                    int c = i * sides + (j + 1) % sides, d = ((i + 1) % seg) * sides + (j + 1) % sides;
                    AddByNormal(v, n, tris, a, b, d);
                    AddByNormal(v, n, tris, a, d, c);
                }
            var m = new Mesh();
            m.SetVertices(v);
            m.SetNormals(n);
            m.SetTriangles(tris, 0);
            m.RecalculateBounds();
            return m;
        }

        static void AddByNormal(List<Vector3> v, List<Vector3> n, List<int> tris, int a, int b, int c)
        {
            Vector3 fn = Vector3.Cross(v[b] - v[a], v[c] - v[a]);
            if (Vector3.Dot(fn, n[a] + n[b] + n[c]) >= 0f) { tris.Add(a); tris.Add(b); tris.Add(c); }
            else { tris.Add(a); tris.Add(c); tris.Add(b); }
        }

        // ------------------------------------------------------------------ flat grid (water)

        public static Mesh Grid(float sizeX, float sizeZ, int resX, int resZ)
        {
            var v = new Vector3[(resX + 1) * (resZ + 1)];
            for (int z = 0; z <= resZ; z++)
                for (int x = 0; x <= resX; x++)
                    v[z * (resX + 1) + x] = new Vector3((x / (float)resX - 0.5f) * sizeX, 0, (z / (float)resZ - 0.5f) * sizeZ);
            var t = new List<int>();
            for (int z = 0; z < resZ; z++)
                for (int x = 0; x < resX; x++)
                {
                    int a = z * (resX + 1) + x, b = a + 1, c = a + resX + 1, d = c + 1;
                    t.Add(a); t.Add(c); t.Add(d);
                    t.Add(a); t.Add(d); t.Add(b);
                }
            var m = new Mesh { indexFormat = IndexFormat.UInt32 };
            m.vertices = v;
            m.SetTriangles(t, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        // ------------------------------------------------------------------ combine (vertex-colored)

        public struct Part
        {
            public Mesh mesh;
            public Matrix4x4 matrix;
            public Color color;
            public float windWeight;      // <0: use normalized source height as the weight
            public bool upNormals;        // grass trick: light like the ground it grows from
        }

        /// Bakes parts into one vertex-colored mesh. Vertex alpha carries the wind weight for CozyToon.
        public static Mesh Combine(List<Part> parts)
        {
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var c = new List<Color>();
            var t = new List<int>();
            foreach (var p in parts)
            {
                var sv = p.mesh.vertices;
                var sn = p.mesh.normals;
                var st = p.mesh.triangles;
                var b = p.mesh.bounds;
                int start = v.Count;
                Matrix4x4 nm = p.matrix.inverse.transpose;
                bool flip = p.matrix.determinant < 0f;
                for (int i = 0; i < sv.Length; i++)
                {
                    v.Add(p.matrix.MultiplyPoint3x4(sv[i]));
                    n.Add(p.upNormals ? Vector3.up : nm.MultiplyVector(sn[i]).normalized);
                    float w = p.windWeight >= 0f ? p.windWeight : Mathf.InverseLerp(b.min.y, b.max.y, sv[i].y);
                    var col = p.color;
                    col.a = w;
                    c.Add(col);
                }
                for (int i = 0; i < st.Length; i += 3)
                {
                    if (flip) { t.Add(start + st[i]); t.Add(start + st[i + 2]); t.Add(start + st[i + 1]); }
                    else { t.Add(start + st[i]); t.Add(start + st[i + 1]); t.Add(start + st[i + 2]); }
                }
            }
            BakeOcclusion(v, n, c);
            var m = new Mesh { indexFormat = v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            m.SetVertices(v);
            m.SetNormals(n);
            m.SetColors(c);
            m.SetTriangles(t, 0);
            m.RecalculateBounds();
            return m;
        }

        /// Cheap baked shading for combined props (trees, bushes, flowers): darker where it meets the
        /// ground and on faces turned into the clump. Gives volume without real-time AO. Alpha (wind)
        /// is left alone.
        static void BakeOcclusion(List<Vector3> v, List<Vector3> n, List<Color> c)
        {
            if (v.Count == 0) return;
            Vector3 min = v[0], max = v[0], centroid = Vector3.zero;
            foreach (var p in v) { min = Vector3.Min(min, p); max = Vector3.Max(max, p); centroid += p; }
            centroid /= v.Count;
            float h = Mathf.Max(0.01f, max.y - min.y);
            float reach = Mathf.Max(0.01f, (max - min).magnitude * 0.5f);
            for (int i = 0; i < v.Count; i++)
            {
                float ground = Mathf.SmoothStep(0.62f, 1f, Mathf.Clamp01((v[i].y - min.y) / Mathf.Min(h, 0.9f)));
                Vector3 outward = v[i] - centroid;
                float facing = outward.sqrMagnitude > 1e-6f ? Vector3.Dot(n[i], outward.normalized) : 1f;
                float depth = Mathf.Clamp01(outward.magnitude / reach);
                float inner = Mathf.Lerp(0.74f, 1f, Mathf.Clamp01(facing * 0.6f + 0.4f + depth * 0.35f));
                float k = ground * inner;
                var col = c[i];
                c[i] = new Color(col.r * k, col.g * k, col.b * k, col.a);
            }
        }

        /// A tuft of chunky grass blades, base at y=0, about 0.35 tall.
        public static Mesh GrassTuft(int blades, int seed)
        {
            var rnd = new System.Random(seed);
            float R() => (float)rnd.NextDouble();
            var v = new List<Vector3>();
            var t = new List<int>();
            for (int i = 0; i < blades; i++)
            {
                float ang = R() * Mathf.PI * 2f;
                float r = R() * 0.08f;
                Vector3 basePos = new Vector3(Mathf.Cos(ang) * r, 0f, Mathf.Sin(ang) * r);
                float face = R() * Mathf.PI * 2f;
                Vector3 side = new Vector3(Mathf.Cos(face), 0, Mathf.Sin(face)) * (0.045f + R() * 0.025f);
                float hgt = 0.22f + R() * 0.2f;
                Vector3 lean = new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang)) * (0.06f + R() * 0.08f);
                int s = v.Count;
                v.Add(basePos - side);
                v.Add(basePos + side);
                v.Add(basePos + side * 0.55f + Vector3.up * hgt * 0.55f + lean * 0.4f);
                v.Add(basePos - side * 0.55f + Vector3.up * hgt * 0.55f + lean * 0.4f);
                v.Add(basePos + Vector3.up * hgt + lean);
                t.AddRange(new[] { s, s + 3, s + 2, s, s + 2, s + 1, s + 3, s + 4, s + 2 });
            }
            var m = new Mesh();
            m.SetVertices(v);
            m.SetTriangles(t, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        // ------------------------------------------------------------------ helpers

        public static void FixWindingFromCenter(Mesh m, Vector3 center)
        {
            var v = m.vertices;
            var t = m.triangles;
            for (int i = 0; i < t.Length; i += 3)
            {
                Vector3 a = v[t[i]], b = v[t[i + 1]], c = v[t[i + 2]];
                Vector3 n = Vector3.Cross(b - a, c - a);
                if (Vector3.Dot(n, (a + b + c) / 3f - center) < 0f)
                {
                    int tmp = t[i + 1];
                    t[i + 1] = t[i + 2];
                    t[i + 2] = tmp;
                }
            }
            m.triangles = t;
        }
    }
}
