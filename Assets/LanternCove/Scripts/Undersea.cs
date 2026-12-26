using System.Collections.Generic;
using UnityEngine;

namespace LanternCove
{
    /// Everything that lives round the village on the sea floor: the skin of the air bubble (you can lean on it, not walk
    /// through it), schools of fish that swim past outside, the old whale now and then, and small bubbles going up.
    public class Undersea : MonoBehaviour
    {
        public static Undersea I { get; private set; }
        public Mesh ball; public Material bubble;
        class School { public Transform[] fish; public float r, y, speed, a, wide; public float[] seed; }
        readonly List<School> schools = new List<School>();
        class Bead { public Transform t; public float speed, r, seed; }
        readonly List<Bead> beads = new List<Bead>();
        Whale whale; float whaleIn = 25f, whaleA, tapped;
        /// Which sunken island this is the sea of.
        public string isle = "deep"; Isle Deep => Isles.Named(isle);

        void Awake() { I = this; }
        void OnDestroy() { if (I == this) I = null; }

        static readonly (string fish, int n, float r, float y, float speed, float scale)[] Kinds =
        {
            ("Button Sprat", 22, 84f, 11f, 5.5f, 1.7f), ("Fizz Minnow", 18, 92f, 24f, -4.5f, 1.9f), ("Soap Bream", 7, 80f, 16f, 2.6f, 2.6f),
            ("Ribbon Oarfish", 2, 96f, 32f, 3.2f, 6.5f), ("Rainbow Wrasse", 12, 78f, 7f, -4f, 2f), ("Soda Swordtail", 4, 82f, 21f, 1.4f, 2.8f), ("Anchor Grouper", 2, 79f, 5f, -1.2f, 3.6f),
        };

        void Build()
        {
            var fc = FishingController.I; if (fc == null) return;
            for (int k = 0; k < Kinds.Length; k++)
            {
                var d = Kinds[k]; var f = FishTable.Find(d.fish); if (f == null) continue;
                var s = new School { fish = new Transform[d.n], seed = new float[d.n], r = d.r + Deep.Wider, y = d.y + Deep.Wider * (0.1f + 0.35f * Hash(k * 3)), speed = d.speed, a = k * 1.37f, wide = Mathf.Sqrt(d.n) * 1.5f };
                for (int i = 0; i < d.n; i++)
                {
                    var g = d.n > 2 ? Light(f) : fc.BuildFish(f); g.transform.SetParent(transform, false); g.transform.localScale = Vector3.one * (d.scale * (0.8f + 0.4f * Hash(i * 7 + k)));
                    foreach (var r in g.GetComponentsInChildren<MeshRenderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    s.fish[i] = g.transform; s.seed[i] = Hash(i * 13 + k * 5);
                }
                schools.Add(s);
            }
            for (int i = 0; i < 26; i++)
            {
                var g = new GameObject("Bead"); g.transform.SetParent(transform, false); g.AddComponent<MeshFilter>().sharedMesh = ball; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = bubble; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var b = new Bead { t = g.transform, speed = Random.Range(1.2f, 2.8f), r = Random.Range(0.12f, 0.5f), seed = Random.value * 9f }; beads.Add(b); Place(b); b.t.position += Vector3.up * Random.Range(0f, 40f);
            }
        }
        /// A fish of a hundred triangles: nobody sees more of it out there.
        static GameObject Light(FishSpecies f) { var g = new GameObject(f.name); g.AddComponent<MeshFilter>().sharedMesh = LightMesh(f); g.AddComponent<MeshRenderer>().sharedMaterial = FishModels.I.skin; return g; }
        public static Mesh LightMesh(FishSpecies f)
        {
            if (!plain.TryGetValue(f.name, out var m))
            {
                var v = new List<Vector3>(); var c = new List<Color>(); var q = new List<int>(); const int N = 8;
                float[] z = { -0.5f, -0.36f, -0.1f, 0.18f, 0.42f, 0.56f }, w = { 0.03f, 0.09f, 0.2f, 0.22f, 0.15f, 0.02f };
                for (int i = 0; i < 6; i++) for (int k = 0; k < N; k++) { float a = k * Mathf.PI * 2f / N; v.Add(new Vector3(Mathf.Cos(a) * w[i] * 0.6f, Mathf.Sin(a) * w[i] * 1.25f, z[i])); var o = Color.Lerp(f.color, Color.white, Mathf.Clamp01(-Mathf.Sin(a)) * 0.55f); o.a = 0f; c.Add(o); }
                for (int i = 0; i < 5; i++) for (int k = 0; k < N; k++) { int a = i * N + k, b = i * N + (k + 1) % N; q.AddRange(new[] { a, b, a + N, b, b + N, a + N }); }
                void Fin(Vector3 a, Vector3 b, Vector3 d) { for (int s = 0; s < 2; s++) { int n = v.Count; v.Add(a); v.Add(b); v.Add(d); var o = f.accent; o.a = 0f; for (int k = 0; k < 3; k++) c.Add(o); q.AddRange(s == 0 ? new[] { n, n + 1, n + 2 } : new[] { n, n + 2, n + 1 }); } }
                Fin(new Vector3(0f, 0f, -0.46f), new Vector3(0f, 0.3f, -0.84f), new Vector3(0f, 0.02f, -0.7f)); Fin(new Vector3(0f, 0f, -0.46f), new Vector3(0f, -0.3f, -0.84f), new Vector3(0f, 0.02f, -0.7f));
                Fin(new Vector3(0f, 0.22f, 0.2f), new Vector3(0f, 0.46f, -0.12f), new Vector3(0f, 0.2f, -0.2f));
                for (int s = -1; s <= 1; s += 2) { int n = v.Count; var e = new Vector3(0.105f * s, 0.05f, 0.36f); for (int k = 0; k < 6; k++) { float a = k * Mathf.PI / 3f; v.Add(e + new Vector3(0f, Mathf.Sin(a) * 0.055f, Mathf.Cos(a) * 0.055f)); c.Add(new Color(0.12f, 0.08f, 0.16f, 0f)); } for (int k = 1; k < 5; k++) q.AddRange(s > 0 ? new[] { n, n + k + 1, n + k } : new[] { n, n + k, n + k + 1 }); }
                m = new Mesh { name = "Plain " + f.name }; m.SetVertices(v); m.SetColors(c); m.SetTriangles(q, 0); m.RecalculateNormals(); m.RecalculateBounds(); plain[f.name] = m;
            }
            return m;
        }
        static readonly Dictionary<string, Mesh> plain = new Dictionary<string, Mesh>();
        static float Hash(int i) => Mathf.Repeat(Mathf.Sin(i * 127.1f + 3.7f) * 43758.5453f, 1f);
        void Place(Bead b) { float a = Random.value * Mathf.PI * 2f, r = Random.Range(76f, 98f) + Deep.Wider; var c = Deep.centre; var p = new Vector3(c.x + Mathf.Cos(a) * r, 0f, c.y + Mathf.Sin(a) * r); p.y = Island.Height(p.x, p.z); b.t.position = p; }

        void Update()
        {
            var pc = PlayerController.I; if (pc == null) return;
            var s = Deep; var c = s.Centre3; var cam = Camera.main != null ? Camera.main.transform.position : pc.transform.position;
            if (isle == "city" && OpenSea.I == null && Isles.Away(s, cam.x, cam.z) < 420f) OpenSea.Make(isle, transform, ball, bubble);
            if (Isles.Away(s, cam.x, cam.z) > (isle == "city" ? 420f : 170f + s.Wider)) return;
            if (schools.Count == 0) Build();
            float dt = Mathf.Min(Time.deltaTime, 0.05f), t = Time.time;
            foreach (var k in schools)
            {
                k.a += k.speed * dt / k.r;
                for (int i = 0; i < k.fish.Length; i++)
                {
                    float e = k.seed[i] * 6.28f, back = (i / (float)k.fish.Length) * k.wide * 1.6f + Mathf.Sin(t * 0.6f + e) * 0.7f, a = k.a - Mathf.Sign(k.speed) * back / k.r;
                    float r = k.r + Mathf.Sin(e * 3f + t * 0.35f) * k.wide * 0.45f, y = k.y + Mathf.Cos(e * 5f + t * 0.5f) * k.wide * 0.35f + Mathf.Sin(a * 3f) * 2.5f;
                    var p = c + new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r); p.y = Mathf.Max(p.y, Island.Height(p.x, p.z) + 1.4f);
                    float face = (k.speed > 0f ? -a : -a + Mathf.PI) * Mathf.Rad2Deg;
                    k.fish[i].SetPositionAndRotation(p, Quaternion.Euler(Mathf.Sin(t * 0.8f + e) * 7f, face + Mathf.Sin(t * 7f + e * 9f) * 7f, 0f));
                }
            }
            foreach (var b in beads)
            {
                b.t.position += new Vector3(Mathf.Sin(t * 1.4f + b.seed) * 0.35f, b.speed, Mathf.Cos(t * 1.1f + b.seed) * 0.35f) * dt; b.t.localScale = Vector3.one * (b.r * 2f);
                if (b.t.position.y > 58f) Place(b);
            }
            // she comes by to look in
            if (whale == null)
            {
                if ((whaleIn -= dt) < 0f && !(Cutscene.I != null && Cutscene.I.Blocking)) { whaleA = Mathf.Atan2(pc.transform.position.z - c.z, pc.transform.position.x - c.x) - 1.5f; whale = Whale.Swimmer(c + new Vector3(Mathf.Cos(whaleA), 0.24f, Mathf.Sin(whaleA)) * 100f); }
            }
            else
            {
                whaleA += dt * 0.052f; float r = 88f + s.Wider + 10f * Mathf.Cos(whaleA * 2f); whale.Glide(c + new Vector3(Mathf.Cos(whaleA) * r, 21f + 5f * Mathf.Sin(whaleA * 1.7f), Mathf.Sin(whaleA) * r));
                if (Mathf.Abs(Mathf.DeltaAngle(whaleA * Mathf.Rad2Deg, Mathf.Atan2(cam.z - c.z, cam.x - c.x) * Mathf.Rad2Deg)) > 150f && t > whale.Born + 40f) { Destroy(whale.gameObject); whale = null; whaleIn = Random.Range(60f, 110f); }
            }
        }

        void LateUpdate()
        {
            // the skin of the bubble gives a little, and then it doesn't
            var pc = PlayerController.I; if (pc == null || pc.Carrier != null || Cutscene.I != null && Cutscene.I.Blocking) return;
            var s = Deep; var p = pc.transform.position; float r = Isles.Away(s, p.x, p.z); if (r > 200f + s.Wider || r < s.Film - 1.6f) return;
            var home = new Vector3(s.centre.x - p.x, 0f, s.centre.y - p.z).normalized; float over = r - (s.Film - 1.6f);
            if (over > 6f) { pc.Warp(s.Landing, s.Yaw); return; }
            pc.Slide(home * Mathf.Min(over, 0.4f));
            if (Time.time > tapped) { tapped = Time.time + 0.9f; AudioHub.Play(AudioHub.Plop, 0.3f, 0.5f); }
        }
    }
}
