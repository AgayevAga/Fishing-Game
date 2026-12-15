using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace LanternCove.EditorTools
{
    /// The cove's shape: a bay opening toward +Z between two grassy arms, land behind the dock,
    /// a lighthouse islet and a rocky islet. Water level is y = 0.
    public static class CoveTerrain
    {
        public const float MinX = -110f, MaxX = 110f, MinZ = -60f, MaxZ = 170f;
        public static readonly Vector2 LighthouseIsle = new Vector2(-12f, 74f);
        public static readonly Vector2 RockIsle = new Vector2(21f, 54f);

        static float N(float x, float z) => Mathf.PerlinNoise(x + 37.13f, z + 91.71f);

        static float Fbm(float x, float z)
        {
            float s = 0f, a = 0.5f, f = 1f;
            for (int i = 0; i < 4; i++) { s += a * N(x * f, z * f); a *= 0.5f; f *= 2.03f; }
            return s / 0.9375f;
        }

        /// Signed "how far inland" value: negative in the water, positive on land.
        public static float Land(float x, float z)
        {
            float halfWidth = 10.5f + 0.42f * Mathf.Max(0f, z + 4f) + (N(0.5f, z * 0.06f) - 0.5f) * 6f;
            float bay = Mathf.Abs(x) - halfWidth;
            float back = -(z + 8.5f) + (N(x * 0.08f, 3.3f) - 0.5f) * 4f;
            float l = Mathf.Max(bay, back);
            float isle = 9.5f - Vector2.Distance(new Vector2(x, z), LighthouseIsle) + (N(x * 0.2f, z * 0.2f) - 0.5f) * 3f;
            float rock = 4.5f - Vector2.Distance(new Vector2(x, z), RockIsle) + (N(x * 0.3f + 5f, z * 0.3f) - 0.5f) * 2f;
            l = Mathf.Max(l, Mathf.Max(isle, rock));
            l -= Mathf.Max(0f, z - 135f) * 0.6f;
            return l;
        }

        public static float Height(float x, float z)
        {
            float l = Land(x, z);
            if (l < 0f) return -0.35f - Mathf.Min(3.2f, -l * 0.14f) + (N(x * 0.3f, z * 0.3f) - 0.5f) * 0.25f;
            float beach = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(l / 3.5f)) * 0.75f;
            float hills = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(3.5f, 24f, l)) * (2f + Fbm(x * 0.025f, z * 0.025f) * 10f);
            float bumps = (Fbm(x * 0.12f, z * 0.12f) - 0.5f) * 0.6f * Mathf.Clamp01(l / 5f);
            return -0.3f + beach + hills + bumps;
        }

        public static float SlopeNormalY(float x, float z)
        {
            const float e = 0.5f;
            float dx = (Height(x + e, z) - Height(x - e, z)) / (2f * e);
            float dz = (Height(x, z + e) - Height(x, z - e)) / (2f * e);
            return 1f / Mathf.Sqrt(1f + dx * dx + dz * dz);
        }

        public static Color ColorAt(float x, float z, float h, float ny)
        {
            Color c;
            if (h < -0.05f) c = Color.Lerp(Palette.Seabed, Palette.WaterShallow, Mathf.Clamp01(-h * 0.25f));
            else if (h < 0.45f) c = Palette.Sand;
            else
            {
                float n = Fbm(x * 0.07f + 11f, z * 0.07f);
                Color g = Color.Lerp(Palette.GrassDark, Palette.Grass, Mathf.SmoothStep(0.3f, 0.55f, n));
                g = Color.Lerp(g, Palette.GrassLight, Mathf.SmoothStep(0.6f, 0.8f, n));
                c = Color.Lerp(Palette.Sand, g, Mathf.SmoothStep(0.45f, 0.8f, h));
            }
            float rock = Mathf.InverseLerp(0.82f, 0.62f, ny);
            if (h > 0.3f) c = Color.Lerp(c, Color.Lerp(Palette.Rock, Palette.RockDark, 0.3f), rock);
            return c;
        }

        public static Mesh BuildMesh(float step)
        {
            int nx = Mathf.CeilToInt((MaxX - MinX) / step) + 1;
            int nz = Mathf.CeilToInt((MaxZ - MinZ) / step) + 1;
            var v = new Vector3[nx * nz];
            for (int j = 0; j < nz; j++)
                for (int i = 0; i < nx; i++)
                {
                    float x = MinX + i * step, z = MinZ + j * step;
                    v[j * nx + i] = new Vector3(x, Height(x, z), z);
                }
            var t = new List<int>((nx - 1) * (nz - 1) * 6);
            for (int j = 0; j < nz - 1; j++)
                for (int i = 0; i < nx - 1; i++)
                {
                    int a = j * nx + i, b = a + 1, c = a + nx, d = c + 1;
                    t.Add(a); t.Add(c); t.Add(d);
                    t.Add(a); t.Add(d); t.Add(b);
                }
            var m = new Mesh { indexFormat = IndexFormat.UInt32 };
            m.vertices = v;
            m.SetTriangles(t, 0);
            m.RecalculateNormals();
            var n = m.normals;
            var col = new Color[v.Length];
            for (int k = 0; k < v.Length; k++)
            {
                col[k] = ColorAt(v[k].x, v[k].z, v[k].y, n[k].y);
                col[k].a = 0f;
            }
            m.colors = col;
            m.RecalculateBounds();
            return m;
        }
    }
}
