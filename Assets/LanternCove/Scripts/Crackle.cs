using System;
using System.Collections.Generic;
using UnityEngine;

namespace LanternCove
{
    /// Draws all the small lightning by hand: zigzags, balls, rings and glowing discs, asked for anew every frame and put into one mesh.
    /// One in violet, one in lamp amber. The shapes change twenty times a second and look the same in between.
    [DefaultExecutionOrder(600)]
    public class Crackle : MonoBehaviour
    {
        static Crackle violet, amber;
        public static Crackle Violet => violet != null ? violet : violet = Make("Crackle", new Color(0.62f, 0.42f, 1f), new Color(0.5f, 0.34f, 1f), new Color(1f, 0.98f, 1f));
        public static Crackle Amber => amber != null ? amber : amber = Make("CrackleAmber", new Color(1f, 0.66f, 0.2f), new Color(1f, 0.56f, 0.16f), new Color(1f, 0.97f, 0.84f));

        Mesh mesh; Material mat; MeshRenderer r; bool drawn;
        readonly List<Vector3> vs = new List<Vector3>(), ns = new List<Vector3>(); readonly List<Vector2> us = new List<Vector2>(); readonly List<Color> cs = new List<Color>(); readonly List<int> ts = new List<int>();
        readonly Vector3[] line = new Vector3[64];
        class Act_ { public float age, life; public Action<float> draw; }
        readonly List<Act_> acts = new List<Act_>();

        static Crackle Make(string name, Color rim, Color halo, Color core)
        {
            var c = new GameObject(name).AddComponent<Crackle>(); var from = VoltSky.I != null ? VoltSky.I.bolt : null; var sh = Shader.Find("LanternCove/VoltBolt");
            c.mat = from != null ? new Material(from) : new Material(sh); c.mat.SetColor("_RimColor", rim); c.mat.SetColor("_HaloColor", halo); c.mat.SetColor("_CoreColor", core); c.mat.SetFloat("_Core", 1f); c.mat.SetFloat("_Halo", 1f);
            c.mesh = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; c.mesh.MarkDynamic(); c.gameObject.AddComponent<MeshFilter>().sharedMesh = c.mesh;
            c.r = c.gameObject.AddComponent<MeshRenderer>(); c.r.sharedMaterial = c.mat; c.r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; c.r.receiveShadows = false; return c;
        }
        void OnDestroy() { Destroy(mesh); Destroy(mat); if (violet == this) violet = null; if (amber == this) amber = null; }

        /// Draws something for a while: t runs from 0 to 1.
        public void For(float seconds, Action<float> draw) => acts.Add(new Act_ { life = Mathf.Max(0.01f, seconds), draw = draw });

        static uint rng; static float Rnd() { rng ^= rng << 13; rng ^= rng >> 17; rng ^= rng << 5; return (rng & 0xFFFFFF) / 16777216f; }
        static void Seed(int seed, float rate) { rng = (uint)(seed * 7919 + (int)(Time.time * rate) * 104729) | 1u; Rnd(); Rnd(); }

        /// A zigzag from a to b. w: half the width of the white core in metres. wild: how far it strays, as a part of its length.
        public void Arc(Vector3 a, Vector3 b, float w, float wild = 0.13f, float alpha = 1f, int seed = 0, int n = 0, float thin = 1f)
        {
            var d = b - a; float L = d.magnitude; if (L < 0.004f || alpha <= 0.01f) return; if (n <= 0) n = Mathf.Clamp(3 + (int)(L * 0.7f), 4, 16);
            Seed(seed, 20f); d /= L; var eye = Eye; var see = Vector3.Cross(d, (a + b) * 0.5f - eye); var x = see.sqrMagnitude > 1e-5f ? see.normalized : Vector3.Cross(d, Mathf.Abs(d.y) > 0.9f ? Vector3.right : Vector3.up).normalized; var y = Vector3.Cross(d, x) * 0.4f; float turn = Rnd() - 0.5f, side = Rnd() < 0.5f ? 1f : -1f;
            for (int i = 0; i <= n; i++)
            {
                float u = (float)i / n; if (i > 0 && i < n) u += (Rnd() - 0.5f) * 0.4f / n; float off = i == 0 || i == n ? 0f : side * (0.45f + 0.55f * Rnd()) * wild * L * (0.4f + 0.6f * Mathf.Sin(u * 3.14f)); side = -side; turn = Mathf.Clamp(turn + (Rnd() - 0.5f) * 1.4f, -0.9f, 0.9f);
                line[i] = a + d * (L * u) + (x * Mathf.Cos(turn) + y * Mathf.Sin(turn)) * off;
            }
            Ribbon(n, w, w * thin, alpha);
        }

        /// A line through given points (a wire that is alive).
        public void Path(Func<float, Vector3> at, int n, float w, float alpha = 1f, float jitter = 0f, int seed = 0)
        {
            n = Mathf.Min(n, line.Length - 1); Seed(seed, 20f); for (int i = 0; i <= n; i++) line[i] = at((float)i / n) + (jitter > 0f ? new Vector3(Rnd() - 0.5f, Rnd() - 0.5f, Rnd() - 0.5f) * (2f * jitter) : Vector3.zero); Ribbon(n, w, w, alpha);
        }

        public void Ring(Vector3 c, Vector3 axis, float r, float w, float alpha = 1f, float wild = 0f, int seed = 0)
        {
            var x = Vector3.Cross(axis, Mathf.Abs(axis.normalized.y) > 0.9f ? Vector3.right : Vector3.up).normalized; var y = Vector3.Cross(axis, x).normalized; const int n = 60; Seed(seed, 20f);
            for (int i = 0; i <= n; i++) { float a = i * Mathf.PI * 2f / n, k = r * (1f + (i % n == 0 ? 0f : (Rnd() - 0.5f) * wild)); line[i] = c + (x * Mathf.Cos(a) + y * Mathf.Sin(a)) * k; }
            Ribbon(n, w, w, alpha);
        }

        /// A round drop of lightning that faces the lens. w: radius of the white core; the glow reaches nine times as far.
        public void Ball(Vector3 p, float w, float alpha = 1f)
        {
            var f = (p - Eye).normalized; var x = Vector3.Cross(f, Vector3.up); x = x.sqrMagnitude > 1e-4f ? x.normalized : Vector3.right; var y = Vector3.Cross(f, x); int k = vs.Count; const int n = 22; var c = new Color(1f, 1f, 1f, alpha);
            vs.Add(p); ns.Add(x); us.Add(Vector2.zero); cs.Add(c);
            for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2f / n; var o = x * Mathf.Cos(a) + y * Mathf.Sin(a); vs.Add(p); ns.Add(Vector3.Cross(f, o)); us.Add(new Vector2(1f, w)); cs.Add(c); ts.Add(k); ts.Add(k + 1 + i); ts.Add(k + 1 + (i + 1) % n); }
        }

        /// A pool of light lying on something.
        public void Disc(Vector3 p, Vector3 up, float r, float alpha = 1f, float hollow = 0.2f)
        {
            var x = Vector3.Cross(up, Mathf.Abs(up.y) > 0.9f ? Vector3.right : Vector3.up).normalized; var y = Vector3.Cross(up, x); int k = vs.Count; const int n = 30; var c = new Color(1f, 1f, 1f, alpha);
            vs.Add(p); ns.Add(x); us.Add(new Vector2(hollow, 0f)); cs.Add(c);
            for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2f / n; vs.Add(p + (x * Mathf.Cos(a) + y * Mathf.Sin(a)) * r); ns.Add(x); us.Add(new Vector2(1f, 0f)); cs.Add(c); ts.Add(k); ts.Add(k + 1 + i); ts.Add(k + 1 + (i + 1) % n); }
        }

        void Ribbon(int n, float w0, float w1, float alpha)
        {
            int at = vs.Count; var c = new Color(1f, 1f, 1f, alpha);
            for (int i = 0; i <= n; i++)
            {
                var t = ((i < n ? line[i + 1] - line[i] : Vector3.zero).normalized + (i > 0 ? line[i] - line[i - 1] : Vector3.zero).normalized).normalized; float w = Mathf.Lerp(w0, w1, (float)i / n);
                for (int s = -1; s <= 1; s += 2) { vs.Add(line[i]); ns.Add(t); us.Add(new Vector2(s, w)); cs.Add(c); }
                if (i == n) break; int k = at + i * 2; ts.Add(k); ts.Add(k + 2); ts.Add(k + 1); ts.Add(k + 1); ts.Add(k + 2); ts.Add(k + 3);
            }
        }

        static Transform cam; static Vector3 Eye { get { if (cam == null && Camera.main != null) cam = Camera.main.transform; return cam != null ? cam.position : Vector3.zero; } }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            for (int i = acts.Count - 1; i >= 0; i--) { var a = acts[i]; a.age += dt; if (a.age >= a.life) { acts.RemoveAt(i); continue; } a.draw(a.age / a.life); }
            if (vs.Count == 0) { if (drawn) { mesh.Clear(); r.enabled = drawn = false; } return; }
            mesh.Clear(); mesh.SetVertices(vs); mesh.SetNormals(ns); mesh.SetUVs(0, us); mesh.SetColors(cs); mesh.SetTriangles(ts, 0, false); mesh.bounds = new Bounds(Eye, Vector3.one * 900f); r.enabled = drawn = true;
            vs.Clear(); ns.Clear(); us.Clear(); cs.Clear(); ts.Clear();
        }
    }
}
