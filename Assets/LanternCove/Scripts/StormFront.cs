using System.Collections.Generic;
using UnityEngine;

namespace LanternCove
{
    /// The Stormy Seas seen from outside: a wall of dark cloud with rain hanging under it and lightning
    /// in it, so you know what is out there long before you reach it. Built at load; ignores the sea haze.
    public class StormFront : MonoBehaviour
    {
        class Puff { public Transform t; public SpriteRenderer r; public Vector3 at; public float seed, alpha; public bool rain; }
        readonly List<Puff> puffs = new List<Puff>();
        LineRenderer bolt; Vector3 boltAt;
        float boltT = 9f, next = 3f, rumble = -1f, far;

        void Start()
        {
            var root = new GameObject("StormFront").transform;
            var rnd = new System.Random(77);
            float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            for (int tries = 0, n = 0; tries < 900 && n < 34; tries++)
            {
                var at = new Vector3(R(520f, 930f), 0f, R(-130f, 330f));
                if (Isles.Storm(at) < 0.35f) continue;
                bool near = false; foreach (var q in puffs) near |= !q.rain && new Vector2(q.at.x - at.x, q.at.z - at.z).magnitude < 34f;
                if (near) continue;
                n++;
                Add(root, CloudSprite(), at + Vector3.up * R(44f, 62f), new Vector2(R(50f, 70f), R(48f, 66f)), 0.96f, false, R(0f, 9f));
                Add(root, RainSprite(), at + Vector3.up * 24f, new Vector2(R(48f, 70f), 56f), 0.5f, true, R(0f, 9f));
            }
            var go = new GameObject("Bolt"); go.transform.SetParent(root, false);
            bolt = go.AddComponent<LineRenderer>();
            bolt.sharedMaterial = puffs.Count > 0 ? puffs[0].r.sharedMaterial : null;
            bolt.positionCount = 9; bolt.startWidth = 1.5f; bolt.endWidth = 0.5f; bolt.numCornerVertices = 1;
            bolt.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; bolt.enabled = false;
        }

        void Add(Transform root, Sprite s, Vector3 at, Vector2 size, float alpha, bool rain, float seed)
        {
            var go = new GameObject(rain ? "Rain" : "Cloud", typeof(SpriteRenderer));
            go.transform.SetParent(root, false); go.transform.position = at;
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            var r = go.GetComponent<SpriteRenderer>(); r.sprite = s; r.sortingOrder = rain ? -2 : -1;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            puffs.Add(new Puff { t = go.transform, r = r, at = at, seed = seed, alpha = alpha, rain = rain });
        }

        void LateUpdate()
        {
            var cam = Camera.main;
            if (cam == null || puffs.Count == 0) return;
            Vector3 c = cam.transform.position; float t = Time.time, dt = Time.deltaTime;
            float night = DayCycle.I != null ? DayCycle.I.NightGlow : 0f;
            boltT += dt; next -= dt;
            float flash = boltT < 0.4f ? Mathf.Abs(Mathf.Sin(boltT * 24f)) * (1f - boltT / 0.4f) : 0f;
            foreach (var p in puffs)
            {
                Vector3 v = p.at - c; v.y = 0f; float d = v.magnitude;
                // whole from the snow island's shore, gone far out west where it would only be a smudge
                float a = p.alpha * Mathf.InverseLerp(560f, 380f, d);
                if (p.rain) a *= Mathf.InverseLerp(35f, 90f, d);
                bool on = a > 0.01f && !DayCycle.Dreaming;
                if (p.r.enabled != on) p.r.enabled = on;
                if (!on) continue;
                p.t.position = p.at + new Vector3(Mathf.Sin(t * 0.06f + p.seed) * 5f, Mathf.Sin(t * 0.21f + p.seed) * 1.6f, 0f);
                if (d > 1f) p.t.rotation = Quaternion.LookRotation(v);
                float hit = flash * Mathf.InverseLerp(130f, 20f, Vector3.Distance(p.at, boltAt));
                Color k = Color.Lerp(new Color(0.42f, 0.44f, 0.55f), new Color(0.16f, 0.17f, 0.28f), night);
                k = Color.Lerp(k, new Color(0.92f, 0.94f, 1f), hit * 0.85f);
                k.a = a; p.r.color = k;
            }
            bolt.enabled = boltT < 0.32f && far < 520f && !DayCycle.Dreaming;
            if (bolt.enabled) { var bc = new Color(1f, 0.97f, 0.8f, flash > 0.25f ? 1f : 0.2f); bolt.startColor = bolt.endColor = bc; }
            if (rumble > 0f) { rumble -= dt; if (rumble <= 0f) AudioHub.Play(AudioHub.Thunder, Mathf.Lerp(0.6f, 0.12f, far / 420f), Random.Range(0.6f, 0.8f)); }
            if (next > 0f) return;
            next = Random.Range(3f, 7.5f);
            var from = puffs[Random.Range(0, puffs.Count / 2) * 2];
            boltAt = from.at; boltT = 0f;
            far = new Vector2(boltAt.x - c.x, boltAt.z - c.z).magnitude;
            Vector3 top = boltAt + Vector3.down * 8f, foot = new Vector3(boltAt.x + Random.Range(-12f, 12f), 0f, boltAt.z + Random.Range(-12f, 12f));
            for (int i = 0; i < 9; i++) { float u = i / 8f; bolt.SetPosition(i, Vector3.Lerp(top, foot, u) + (i % 8 == 0 ? Vector3.zero : new Vector3(Random.Range(-5f, 5f), Random.Range(-1.5f, 1.5f), Random.Range(-5f, 5f)))); }
            if (far < 420f) rumble = 0.3f + far / 160f;
        }

        // ------------------------------------------------------------------ the pictures

        static Sprite cloud, curtain;

        /// A heavy cartoon cloud: round lumps, lighter on top, an ink edge, a flat dark belly.
        static Sprite CloudSprite()
        {
            if (cloud != null) return cloud;
            const int W = 256, H = 128;
            var lumps = new[] { new Vector3(48, 46, 34), new Vector3(86, 66, 42), new Vector3(130, 74, 46), new Vector3(172, 62, 42), new Vector3(210, 46, 34), new Vector3(110, 42, 36), new Vector3(152, 40, 36) };
            var px = new Color[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float best = -99f; Vector3 l = lumps[0];
                    foreach (var q in lumps) { float e = q.z - Vector2.Distance(new Vector2(x, y), new Vector2(q.x, q.y)); if (e > best) { best = e; l = q; } }
                    float belly = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(12f, 30f, y));
                    float light = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.1f, 0.5f, (y - l.y) / l.z + (l.x - x) / l.z * 0.35f));
                    float v = Mathf.Lerp(0.72f, 1f, light) * Mathf.Lerp(0.7f, 1f, belly);
                    if (best < 3.2f) v = Mathf.Lerp(0.3f, v, 1f - belly);
                    px[y * W + x] = new Color(v, v, v, Mathf.Clamp01(best) * belly);
                }
            return cloud = Make(px, W, H);
        }

        static Sprite RainSprite()
        {
            if (curtain != null) return curtain;
            const int W = 128, H = 128;
            var px = new Color[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float s = Mathf.PerlinNoise((x + y * 0.3f) * 0.22f, y * 0.012f + 3f);
                    float edge = Mathf.SmoothStep(0f, 1f, Mathf.Min(x, W - 1 - x) / 34f) * Mathf.SmoothStep(0f, 1f, (H - 1 - y) / 14f) * Mathf.SmoothStep(0f, 1f, y / 20f);
                    px[y * W + x] = new Color(1f, 1f, 1f, edge * Mathf.Lerp(0.35f, 1f, Mathf.InverseLerp(0.3f, 0.7f, s)));
                }
            return curtain = Make(px, W, H);
        }

        /// One unit wide and high: the transform's scale is the size in metres.
        static Sprite Make(Color[] px, int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp };
            tex.SetPixels(px); tex.Apply(true, true);
            var s = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), h);
            return s;
        }
    }
}
