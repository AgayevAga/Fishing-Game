using System.Collections.Generic;
using UnityEngine;

namespace LanternCove
{
    /// Fish on the other side of the glass that mind what happens inside: they come to look, hang there all facing one
    /// way, turn round together, and leave together. Sprats at the feast, little dogfish (small sharks) round the humming lamp.
    public class Shoal : MonoBehaviour
    {
        class One { public Transform t; public Vector3 off, v; public float seed, late; }
        readonly List<One> fish = new List<One>();
        /// Where they gather, what they look at, and how wide they hang.
        public Vector3 centre, gaze; public float wide = 2.4f, size = 1f;
        Vector3 away; float awayT = -1f, turnT = -1f; Vector3 turnTo; bool dog;

        public static Shoal Make(bool dogfish, int n, Vector3 from, Vector3 centre, Vector3 gaze, float wide, float size)
        {
            var s = new GameObject(dogfish ? "Dogfish" : "Sprats").AddComponent<Shoal>(); s.dog = dogfish; s.centre = centre; s.gaze = gaze; s.wide = wide; s.size = size; s.More(n, from); return s;
        }
        public int Count => fish.Count;
        /// n more of them come from here.
        public void More(int n, Vector3 from)
        {
            for (int i = 0; i < n; i++)
            {
                var g = new GameObject("Fish"); g.transform.SetParent(transform, false); g.AddComponent<MeshFilter>().sharedMesh = Body(dog); var r = g.AddComponent<MeshRenderer>(); var m = FishModels.I;
                if (m != null) r.sharedMaterials = dog && m.outline != null ? new[] { m.skin, m.outline } : new[] { m.skin };
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                int k = fish.Count; float a = k * 2.4f, d = Mathf.Sqrt(k + 0.4f) * 0.62f;       // a sunflower: nobody in front of anybody
                var o = new One { t = g.transform, off = new Vector3(Mathf.Cos(a) * d * 1.35f, Mathf.Sin(a) * d * 0.8f, Hash(k * 3) * 0.9f), seed = Hash(k) * 9f, late = i * 0.22f + Hash(k + 7) * 0.3f }; g.transform.position = from + Random.insideUnitSphere * 2f; g.transform.localScale = Vector3.one * (size * (0.85f + 0.35f * Hash(k * 5))); fish.Add(o);
            }
        }
        /// All of them turn this way, at once.
        public void Turn(Vector3 to) { turnTo = to; turnT = 0f; }
        /// And they go, as if somebody had called them.
        public void Leave(Vector3 dir) { away = dir.normalized; awayT = 0f; }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f), t = Time.time; if (dt <= 0f) return; if (turnT >= 0f) turnT += dt; if (awayT >= 0f && (awayT += dt) > 7f) { Destroy(gameObject); return; }
            var look = gaze - centre; if (look.sqrMagnitude < 0.01f) look = Vector3.forward; var face = Quaternion.LookRotation(new Vector3(look.x, 0f, look.z)); float room = wide / Mathf.Max(1f, Mathf.Sqrt(fish.Count) * 0.62f);
            foreach (var o in fish)
            {
                if ((o.late -= dt) > 0f) continue;
                var p = o.t.position; Vector3 to = centre + face * (o.off * room) + new Vector3(Mathf.Sin(t * 0.7f + o.seed), Mathf.Sin(t * 0.9f + o.seed * 2f) * 0.7f, Mathf.Cos(t * 0.6f + o.seed)) * (0.12f * size); if (awayT >= 0f) to = p + away * 14f + new Vector3(0f, Mathf.Sin(o.seed) * 1.5f, 0f);
                var want = Vector3.ClampMagnitude((to - p) * 1.6f, awayT >= 0f ? 5f + awayT * 5f : 5.5f); o.v = Vector3.Lerp(o.v, want, 1f - Mathf.Exp(-3f * dt)); p += o.v * dt; p.y = Mathf.Max(p.y, Island.Height(p.x, p.z) + 0.5f * size); o.t.position = p;
                // on the way they look where they go; once there, all at the same thing
                float go = Mathf.Clamp01(o.v.magnitude * 0.6f - 0.35f); var still = (turnT >= 0f ? turnTo : gaze) - p; var d = Vector3.Slerp(still.normalized, o.v.sqrMagnitude > 0.01f ? o.v.normalized : still.normalized, turnT >= 0f && awayT < 0f ? 0f : go); if (d.sqrMagnitude < 0.01f) continue;
                float beat = Mathf.Lerp(3.2f, 11f, go); var q = Quaternion.LookRotation(d) * Quaternion.Euler(0f, Mathf.Sin(t * beat + o.seed * 7f) * Mathf.Lerp(4f, 11f, go), 0f);
                o.t.rotation = Quaternion.Slerp(o.t.rotation, q, 1f - Mathf.Exp(-(turnT >= 0f ? 9f : 5f) * dt));
            }
        }

        static float Hash(int i) => Mathf.Repeat(Mathf.Sin(i * 127.1f + 3.7f) * 43758.5453f, 1f);
        static Mesh sprat, dogMesh;
        static Mesh Body(bool dog)
        {
            if (dog ? dogMesh != null : sprat != null) return dog ? dogMesh : sprat;
            var v = new List<Vector3>(); var c = new List<Color>(); var q = new List<int>(); const int N = 12;
            Color back = dog ? new Color(0.47f, 0.53f, 0.62f) : new Color(0.42f, 0.66f, 0.82f), belly = dog ? new Color(0.95f, 0.93f, 0.88f) : new Color(0.93f, 0.97f, 1f), fin = Color.Lerp(back, Color.black, 0.18f);
            float[] z = dog ? new[] { -0.52f, -0.42f, -0.26f, -0.08f, 0.1f, 0.26f, 0.4f, 0.5f, 0.55f } : new[] { -0.4f, -0.3f, -0.12f, 0.06f, 0.22f, 0.34f, 0.4f };
            float[] w = dog ? new[] { 0.02f, 0.045f, 0.08f, 0.115f, 0.135f, 0.14f, 0.125f, 0.08f, 0.01f } : new[] { 0.01f, 0.05f, 0.11f, 0.13f, 0.12f, 0.07f, 0.01f };
            for (int i = 0; i < z.Length; i++) for (int k = 0; k < N; k++)
            {
                float a = k * Mathf.PI * 2f / N, y = Mathf.Sin(a); v.Add(new Vector3(Mathf.Cos(a) * w[i] * (dog ? 1.05f : 0.6f), y * w[i] * (dog ? y < 0f ? 0.72f : 0.95f : 1.2f), z[i]));
                var o = Color.Lerp(back, belly, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.12f, -0.3f, y))); if (dog && y > 0.35f && (i * 5 + k * 3) % 7 == 0) o = Color.Lerp(o, belly, 0.45f); o.a = 0f; c.Add(o);      // a few freckles
            }
            for (int i = 0; i + 1 < z.Length; i++) for (int k = 0; k < N; k++) { int a = i * N + k, b = i * N + (k + 1) % N; q.AddRange(new[] { a, b, a + N, b, b + N, a + N }); }
            // a fin with some flesh on it, so the outline goes all the way round
            void Fin(Vector3 a, Vector3 b, Vector3 tip, Vector3 thick)
            {
                int n = v.Count; var m = (a + b) * 0.5f; v.Add(a); v.Add(b); v.Add(tip); v.Add(m + thick); v.Add(m - thick); var f = fin; f.a = 0f; for (int k = 0; k < 5; k++) c.Add(f);
                foreach (var (i, j, l) in new[] { (0, 2, 3), (2, 1, 3), (2, 0, 4), (1, 2, 4), (0, 3, 4), (3, 1, 4) })
                {
                    Vector3 mid = (a + b + tip) / 3f, nn = Vector3.Cross(v[n + j] - v[n + i], v[n + l] - v[n + i]); bool good = Vector3.Dot(nn, (v[n + i] + v[n + j] + v[n + l]) / 3f - mid) >= 0f; q.AddRange(good ? new[] { n + i, n + j, n + l } : new[] { n + i, n + l, n + j });
                }
            }
            void Eye(Vector3 e, float r, Color col) { int n = v.Count; for (int i = 0; i <= 4; i++) for (int k = 0; k < 8; k++) { float a = k * Mathf.PI / 4f, b = Mathf.PI * i / 4f; v.Add(e + new Vector3(Mathf.Cos(b), Mathf.Sin(b) * Mathf.Sin(a), Mathf.Sin(b) * Mathf.Cos(a)) * r); var o = col; o.a = 1f; c.Add(o); } for (int i = 0; i < 4; i++) for (int k = 0; k < 8; k++) { int a = n + i * 8 + k, b = n + i * 8 + (k + 1) % 8; q.AddRange(new[] { a, b, a + 8, b, b + 8, a + 8 }); } }
            if (dog)
            {
                Fin(new Vector3(0f, 0.1f, 0.14f), new Vector3(0f, 0.09f, -0.06f), new Vector3(0f, 0.29f, -0.07f), new Vector3(0.018f, 0f, 0f)); Fin(new Vector3(0f, 0.05f, -0.3f), new Vector3(0f, 0.04f, -0.4f), new Vector3(0f, 0.14f, -0.42f), new Vector3(0.012f, 0f, 0f));
                Fin(new Vector3(0f, 0.02f, -0.45f), new Vector3(0f, -0.02f, -0.54f), new Vector3(0f, 0.26f, -0.76f), new Vector3(0.014f, 0f, 0f)); Fin(new Vector3(0f, 0.01f, -0.47f), new Vector3(0f, -0.02f, -0.54f), new Vector3(0f, -0.13f, -0.63f), new Vector3(0.012f, 0f, 0f));
                for (int s = -1; s <= 1; s += 2) { Fin(new Vector3(0.1f * s, -0.05f, 0.24f), new Vector3(0.1f * s, -0.05f, 0.1f), new Vector3(0.33f * s, -0.11f, 0.02f), new Vector3(0f, 0.014f, 0f)); Eye(new Vector3(0.1f * s, 0.035f, 0.4f), 0.043f, Color.white); Eye(new Vector3(0.122f * s, 0.037f, 0.42f), 0.028f, new Color(0.06f, 0.05f, 0.09f)); }
            }
            else
            {
                Fin(new Vector3(0f, 0.02f, -0.34f), new Vector3(0f, -0.02f, -0.4f), new Vector3(0f, 0.17f, -0.58f), new Vector3(0.012f, 0f, 0f)); Fin(new Vector3(0f, 0.02f, -0.36f), new Vector3(0f, -0.02f, -0.4f), new Vector3(0f, -0.17f, -0.58f), new Vector3(0.012f, 0f, 0f));
                for (int s = -1; s <= 1; s += 2) { Eye(new Vector3(0.055f * s, 0.035f, 0.26f), 0.036f, Color.white); Eye(new Vector3(0.072f * s, 0.035f, 0.268f), 0.023f, new Color(0.06f, 0.05f, 0.09f)); }
            }
            var m = new Mesh { name = dog ? "Dogfish" : "Sprat" }; m.SetVertices(v); m.SetColors(c); m.SetTriangles(q, 0); m.RecalculateNormals(); m.RecalculateBounds(); if (dog) dogMesh = m; else sprat = m; return m;
        }
    }
}
