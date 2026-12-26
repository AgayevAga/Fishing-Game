using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace LanternCove
{
    /// What happens to Under: the forty lamps from the city, the skin of the air tearing, the houses that break, and the village afterwards.
    /// The falls were worked out in Blender (ArtSource/sea2.py, Resources/Wreck) and are only played back, so they look the same on every machine.
    public class UnderWreck : MonoBehaviour
    {
        public static UnderWreck I { get; private set; }

        [System.Serializable] public class Home { public string key; public GameObject whole; public Transform pieces; public string track; }
        public Home[] homes = System.Array.Empty<Home>();
        public MeshRenderer[] bulbs = System.Array.Empty<MeshRenderer>();             // in the order they go on; the last is the one on the rock
        public GameObject[] crated = System.Array.Empty<GameObject>(), standing = System.Array.Empty<GameObject>();    // before the lamps are put up, and from then on
        public Transform[] leans = System.Array.Empty<Transform>(); public Vector3[] leanBy = System.Array.Empty<Vector3>();
        public GameObject lastLamp, bellModel; public Transform lever, skin, root;
        public Vector3 skinSize = new Vector3(88f, 50f, 88f);
        public Material lit, dark, halo, fall, flood, puff, shard; public Mesh ball, shardMesh;

        // ------------------------------------------------------------------ what others call

        /// So many of the forty are on.
        public void Lamps(int n)
        {
            if (!ready) Prepare(); n = Mathf.Clamp(n, 0, bulbs.Length); if (ruined) n = 0; if (n > 0) Stage();
            for (int i = 0; i < bulbs.Length; i++) { bool now = i < n; if (now && i >= on) popT[i] = 1f; if (now != i < on || !shownOnce) Bulb(i, now); }
            on = n; shownOnce = true;
        }
        public int Lit => on;
        /// 0 to 1: how loud they hum, and how much they tremble with it.
        public float Hum { get; set; } = 1f;

        /// The skin tears, on the side of this point, and the sea comes in.
        public void Tear(Vector3 at)
        {
            if (!ready) Prepare();
            var c = Isles.Named("deep").Centre3; var d = at - c; d.y = 0f; d = d.sqrMagnitude > 1f ? d.normalized : Vector3.back; const float High = 12f; float r = skinSize.x * Mathf.Sqrt(1f - High * High / (skinSize.y * skinSize.y));
            hole = c + d * r + Vector3.up * High; inward = -d; torn = true; tearT = 0f; floodTo = floor + 0.24f; if (lastLamp != null) lastLamp.SetActive(false); BuildFall();
            for (int i = 0; i < 10; i++) Puff(hole + Random.insideUnitSphere * 5f + inward * 2f, inward * Random.Range(3f, 8f) + Vector3.up * Random.Range(0f, 3f), Random.Range(1.4f, 2.6f), 1.6f);
        }

        /// "shop", "teapot", "helmet", "ship" or "all". The pieces fall at their own speed and lie still after five or six seconds; below half a second they are down at once (somebody skips).
        public void Break(string what, float seconds)
        {
            if (!ready) Prepare(); float wait = 0f;
            foreach (var h in runs)
            {
                if (what != "all" && h.home.key != what || h.begun) continue;
                Begin(h); if (seconds < 0.5f) End(h); else { h.t = -wait; if (what == "all") wait += 0.4f; }
            }
        }

        /// The village as it stays afterwards (true), or whole again (false). At once, nothing moves: call it behind a black picture.
        public void Set(bool now)
        {
            if (!ready) Prepare(); ruined = now; told = true; foreach (var b in puffs) b.Hide(); foreach (var b in bits) b.Hide();
            foreach (var h in runs) { if (now) { Begin(h); End(h); } else Mend(h); }
            for (int i = 0; i < leans.Length; i++) { leanT[i] = now ? 1f : -1f; Lean(i); }
            if (now) { for (int i = 0; i < bulbs.Length; i++) Bulb(i, false); on = 0; }
            WarmLights(!now);
            // until he has dragged you through it the sea still comes in; later the skin has closed again, smaller
            bool pours = now && !Chapter.Done("lost"); if (pours) { if (!torn) Tear(UnderPlaces.At("film")); tearT = 99f; water.localScale = Vector3.one; } else { torn = false; if (water != null) water.gameObject.SetActive(false); }
            if (skin != null && ball != null) skin.localScale = skinSize * (now && !pours ? 0.955f : 1f) / ball.bounds.extents.x;
            Stage(); if (lastLamp != null) lastLamp.SetActive(!now && Stood); level = floodTo = now ? floor + (pours ? 0.24f : 0f) : floor - 6f; Shown();
        }

        // ------------------------------------------------------------------ getting ready

        class Run { public Home home; public Transform[] part; public short[] key; public int frames, hit; public int[] hitF, hitI; public float[] hitS, far; public float t; public bool begun, started, down; public MeshCollider[] solid; }
        readonly List<Run> runs = new List<Run>();
        int on; bool shownOnce, ruined, told, ready, torn, warm = true; float[] popT, leanT; Quaternion[] leanFrom; float floor, level, floodTo, tearT, check, sprayT; Vector3 hole, inward = Vector3.forward;
        Transform[] halos; Light fill, nearA, nearB; AudioSource hum; Transform water, lake; Material litNow, floodNow;
        static readonly int Tear_ = Shader.PropertyToID("_LC_Tear"), Level_ = Shader.PropertyToID("_Level"), Emission = Shader.PropertyToID("_EmissionColor"); static readonly Color Cold = new Color(0.66f, 0.88f, 1f);
        static bool Stood => Chapter.Done("feast");

        void Awake() { I = this; Shader.SetGlobalVector(Tear_, Vector4.zero); }
        void OnDestroy() { if (I == this) I = null; Shader.SetGlobalVector(Tear_, Vector4.zero); if (litNow != null) Destroy(litNow); if (floodNow != null) Destroy(floodNow); }

        void Prepare()
        {
            ready = true; floor = UnderPlaces.At("table").y; level = floodTo = floor - 6f; popT = new float[bulbs.Length]; leanT = new float[leans.Length]; leanFrom = new Quaternion[leans.Length]; for (int i = 0; i < leans.Length; i++) { leanFrom[i] = leans[i].localRotation; leanT[i] = -1f; }
            litNow = new Material(lit); floodNow = new Material(flood); foreach (var h in homes) runs.Add(new Run { home = h });
            var quad = new Mesh { name = "Halo" }; quad.vertices = new[] { new Vector3(-1f, -1f), new Vector3(1f, -1f), new Vector3(1f, 1f), new Vector3(-1f, 1f) }; quad.uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up }; quad.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            halos = new Transform[bulbs.Length]; for (int i = 0; i < bulbs.Length; i++) halos[i] = Thing("Halo", quad, halo);
            Light L(string n, float range) { var l = new GameObject(n).AddComponent<Light>(); l.transform.SetParent(transform, false); l.type = LightType.Point; l.shadows = LightShadows.None; l.color = Cold; l.range = range; l.intensity = 0f; l.enabled = false; return l; }
            fill = L("CityGlow", 60f); fill.transform.position = UnderPlaces.At("table") + Vector3.up * 13f; nearA = L("NearLamp", 11f); nearB = L("NearLamp", 11f);
            hum = gameObject.AddComponent<AudioSource>(); hum.loop = true; hum.playOnAwake = false; hum.spatialBlend = 0f; hum.volume = 0f;
            for (int i = 0; i < puffs.Length; i++) puffs[i] = new Bit { t = Thing("Puff", ball, puff) }; for (int i = 0; i < bits.Length; i++) bits[i] = new Bit { t = Thing("Shard", shardMesh, shard) }; BuildLake();
        }
        Transform Thing(string n, Mesh m, Material mat) { var g = new GameObject(n); g.transform.SetParent(transform, false); g.AddComponent<MeshFilter>().sharedMesh = m; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.Off; g.SetActive(false); return g.transform; }

        /// In crates until the feast is on, then on their poles.
        void Stage() { bool up = Stood; foreach (var g in standing) if (g != null && g.activeSelf != up) g.SetActive(up); foreach (var g in crated) if (g != null && g.activeSelf == up) g.SetActive(!up); if (lastLamp != null && !torn && !ruined && lastLamp.activeSelf != up) lastLamp.SetActive(up); }

        void Bulb(int i, bool now)
        {
            var r = bulbs[i]; if (r == null) return; var m = r.sharedMaterials; m[0] = now ? litNow : dark; r.sharedMaterials = m; halos[i].gameObject.SetActive(now && r.gameObject.activeInHierarchy);
        }
        /// A lamp post before somebody's nose spoils a scene: the ones this near go away for good.
        public void Clear(Vector3 at, float within) { foreach (var g in standing) if (g != null && g.name == "CityLamp" && (g.transform.position - at).sqrMagnitude < within * within) g.SetActive(false); }
        // the old warm lights: windows, glow shells, lanterns
        readonly List<(MeshRenderer r, Material[] was)> warmSkins = new List<(MeshRenderer, Material[])>(); readonly List<Light> warmLights = new List<Light>();
        void WarmLights(bool now)
        {
            if (now == warm || root == null) return; warm = now;
            if (now) { foreach (var (r, was) in warmSkins) if (r != null) r.sharedMaterials = was; foreach (var l in warmLights) if (l != null) l.enabled = true; warmSkins.Clear(); warmLights.Clear(); return; }
            var mid = Isles.Named("deep").Centre3; bool Far(Vector3 p) { p -= mid; p.y = 0f; return p.sqrMagnitude > 120f * 120f; }      // root holds the whole world: the other islands keep their lights
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (Far(r.transform.position)) continue;
                if (r.name != "Glow" && r.name != "Window" || System.Array.IndexOf(bulbs, r) >= 0) continue;
                var was = r.sharedMaterials; warmSkins.Add((r, was)); var m = (Material[])was.Clone(); m[0] = dark; r.sharedMaterials = m;
            }
            foreach (var l in root.GetComponentsInChildren<Light>(true)) if (l.enabled && l.transform.parent != transform && !Far(l.transform.position)) { warmLights.Add(l); l.enabled = false; }
        }

        // ------------------------------------------------------------------ breaking

        bool Load(Run h)
        {
            if (h.key != null) return true; var a = Resources.Load<TextAsset>("Wreck/" + h.home.track); if (a == null || h.home.pieces == null) return false;
            using var b = new System.IO.BinaryReader(new System.IO.MemoryStream(a.bytes)); int n = b.ReadInt32(); h.frames = b.ReadInt32(); b.ReadInt32(); h.key = new short[n * h.frames * 7]; for (int i = 0; i < h.key.Length; i++) h.key[i] = b.ReadInt16();
            int k = b.ReadInt32(); h.hitF = new int[k]; h.hitI = new int[k]; h.hitS = new float[k]; for (int i = 0; i < k; i++) { h.hitF[i] = b.ReadInt32(); h.hitI[i] = b.ReadInt32(); h.hitS[i] = b.ReadSingle(); }
            n = Mathf.Min(n, h.home.pieces.childCount); h.part = new Transform[n]; h.far = new float[n]; h.solid = new MeshCollider[n];
            for (int i = 0; i < n; i++) { h.part[i] = h.home.pieces.GetChild(i); h.solid[i] = h.part[i].GetComponent<MeshCollider>(); h.far[i] = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.1f, 0.6f, (Key(h, 0, i) - Key(h, h.frames - 1, i)).magnitude)); }
            return true;
        }
        static Vector3 Key(Run h, int f, int i) { int o = (f * (h.key.Length / h.frames / 7) + i) * 7; return new Vector3(h.key[o], h.key[o + 1], h.key[o + 2]) * 0.001f; }
        static Quaternion Turn(Run h, int f, int i) { int o = (f * (h.key.Length / h.frames / 7) + i) * 7; return new Quaternion(h.key[o + 3], h.key[o + 4], h.key[o + 5], h.key[o + 6]).normalized; }

        void Begin(Run h)
        {
            if (h.begun || !Load(h)) return; h.begun = true; h.started = h.down = false; h.hit = 0; h.t = 0f; if (h.home.whole != null) h.home.whole.SetActive(false); h.home.pieces.gameObject.SetActive(true); foreach (var c in h.solid) if (c != null) c.enabled = false; Pose(h, 0f);
        }
        void End(Run h) { if (!h.begun) return; h.started = h.down = true; Pose(h, h.frames - 1); foreach (var c in h.solid) if (c != null) c.enabled = true; }
        void Mend(Run h) { h.begun = h.started = h.down = false; if (h.home.pieces != null) h.home.pieces.gameObject.SetActive(false); if (h.home.whole != null) h.home.whole.SetActive(true); }
        /// The pieces at frame f. They fell on a flat floor in Blender; here each one comes down on the ground that is under it.
        void Pose(Run h, float f)
        {
            int a = Mathf.Clamp((int)f, 0, h.frames - 1), b = Mathf.Min(a + 1, h.frames - 1); float k = Mathf.Clamp01(f - a), ramp = Mathf.SmoothStep(0f, 1f, f / 36f); var home = h.home.pieces; float y0 = home.position.y;
            for (int i = 0; i < h.part.Length; i++)
            {
                var p = home.TransformPoint(Vector3.Lerp(Key(h, a, i), Key(h, b, i), k)); if (h.far[i] > 0f) p.y += (Island.Height(p.x, p.z) - y0) * ramp * h.far[i];
                h.part[i].SetPositionAndRotation(p, home.rotation * Quaternion.Slerp(Turn(h, a, i), Turn(h, b, i), k));
            }
        }
        void Smash(Run h)
        {
            h.started = true; var c = h.home.pieces.position; Cutscene.Sfx("sfx_crack", Near(c) * 0.9f, 0.95f, AudioHub.Snap);
            for (int i = 0; i < 14; i++) { var o = Random.insideUnitSphere; o.y = Mathf.Abs(o.y); Puff(c + Vector3.up * 1.6f + o * 2f, o * 4.5f, Random.Range(0.7f, 1.5f), 1.3f); }
            for (int i = 0; i < 16; i++) { var o = Random.insideUnitSphere; o.y = Mathf.Abs(o.y) + 0.5f; Shard(c + Vector3.up * 2.4f + o * 1.4f, o * 6f); }
            for (int i = 0; i < leans.Length; i++) if (leanT[i] < 0f && (leans[i].position - c).sqrMagnitude < 14f * 14f) leanT[i] = 0f;
            for (int i = 0; i < bulbs.Length; i++) if (bulbs[i] != null && ((bulbs[i].bounds.center - c).sqrMagnitude < 9f * 9f || !bulbs[i].gameObject.activeInHierarchy)) Bulb(i, false);
        }
        static float Near(Vector3 p) { var c = Camera.main; return c == null ? 1f : Mathf.Clamp01(1.25f - (c.transform.position - p).magnitude / 90f); }
        void Lean(int i) { float k = leanT[i]; if (k < 0f) { leans[i].localRotation = leanFrom[i]; return; } leans[i].localRotation = Quaternion.Euler(leanBy[i] * (k >= 1f ? 1f : 1f - Mathf.Exp(-k * 5f) * Mathf.Cos(k * 11f))) * leanFrom[i]; }

        // ------------------------------------------------------------------ dust and splinters

        class Bit { public Transform t; public Vector3 v, spin; public float age, life, size; public void Hide() { life = 0f; if (t != null) t.gameObject.SetActive(false); } }
        readonly Bit[] puffs = new Bit[40], bits = new Bit[36]; int nextPuff, nextBit;
        void Puff(Vector3 p, Vector3 v, float size, float life) { var cam = Camera.main; if (cam != null && (cam.transform.position - p).sqrMagnitude < 49f) return; var b = puffs[nextPuff++ % puffs.Length]; b.t.position = p; b.v = v; b.size = size; b.life = life * Random.Range(0.8f, 1.25f); b.age = 0f; b.t.localScale = Vector3.zero; b.t.gameObject.SetActive(true); }
        void Shard(Vector3 p, Vector3 v) { var b = bits[nextBit++ % bits.Length]; b.t.SetPositionAndRotation(p, Random.rotation); b.v = v; b.spin = Random.insideUnitSphere * 700f; b.size = Random.Range(0.6f, 1.5f); b.life = Random.Range(4f, 6f); b.age = 0f; b.t.localScale = Vector3.one * b.size; b.t.gameObject.SetActive(true); }
        void Dust(float dt)
        {
            foreach (var b in puffs) { if (b.life <= 0f) continue; b.age += dt; float k = b.age / b.life; if (k >= 1f) { b.Hide(); continue; } b.v *= Mathf.Exp(-2.6f * dt); b.v.y += 0.35f * dt; b.t.position += b.v * dt; b.t.localScale = Vector3.one * (b.size / ball.bounds.extents.x * 0.5f * Mathf.Sin(Mathf.PI * Mathf.Pow(k, 0.45f))); }
            foreach (var b in bits)
            {
                if (b.life <= 0f) continue; b.age += dt; if (b.age >= b.life) { b.Hide(); continue; }
                b.v.y -= 9.8f * dt; var p = b.t.position + b.v * dt; float g = Island.Height(p.x, p.z) + 0.05f;
                if (p.y < g)
                {
                    p.y = g; if (b.v.y < -1f) { b.v = new Vector3(b.v.x * 0.5f, -b.v.y * 0.32f, b.v.z * 0.5f); b.spin *= 0.5f; }
                    else { b.v = Vector3.zero; b.spin = Vector3.zero; b.t.rotation = Quaternion.Slerp(b.t.rotation, Quaternion.Euler(0f, b.t.eulerAngles.y, 0f), 12f * dt); }
                }
                b.t.position = p; b.t.Rotate(b.spin * dt, Space.World); b.t.localScale = Vector3.one * (b.size * Mathf.Clamp01((b.life - b.age) * 2f));
            }
        }

        // ------------------------------------------------------------------ the sea

        /// The falling water: thick bent sheets, one inside the other, from the hole down into the Moat.
        void BuildFall()
        {
            if (water == null)
            {
                const int N = 13, M = 18; var v = new List<Vector3>(); var uv = new List<Vector2>(); var c = new List<Color>(); var t = new List<int>();
                foreach (var (wide, thick, push) in new[] { (5.2f, 2.3f, 0f), (4.2f, -1.2f, -0.6f), (6f, 0.9f, -1.3f) })
                {
                    int o = v.Count;
                    for (int j = 0; j < M; j++) for (int i = 0; i < N; i++)
                    {
                        float x = i / (N - 1f), s = j / (M - 1f), a = (x * 2f - 1f) * 1.45f, w = wide * Mathf.Lerp(1f, 1.18f, s); v.Add(new Vector3(Mathf.Sin(a) * w, 3.4f * (1f - s) * Mathf.Cos(a) - s * s * 14f - 2.5f * (1f - s), -0.6f + push + 7.5f * s + Mathf.Cos(a) * thick * (0.7f + 0.5f * s))); uv.Add(new Vector2(x, s * 5.2f)); c.Add(new Color(1f, 1f, 1f, s));
                    }
                    for (int j = 0; j < M - 1; j++) for (int i = 0; i < N - 1; i++) { int k = o + j * N + i; t.Add(k); t.Add(k + 1); t.Add(k + N); t.Add(k + 1); t.Add(k + N + 1); t.Add(k + N); }
                }
                var m = new Mesh { name = "Sea coming in" }; m.SetVertices(v); m.SetUVs(0, uv); m.SetColors(c); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds(); water = Thing("Fall", m, fall);
            }
            water.SetPositionAndRotation(hole, Quaternion.LookRotation(inward)); water.localScale = new Vector3(0.3f, 0.05f, 0.4f); water.gameObject.SetActive(true);
        }
        void BuildLake()
        {
            const int N = 70; const float Step = 1f; var c = UnderPlaces.At(""); var v = new Vector3[N * N]; var uv = new Vector2[N * N]; var t = new List<int>();
            for (int j = 0; j < N; j++) for (int i = 0; i < N; i++) { float x = c.x + (i - N / 2) * Step, z = c.z + (j - N / 2) * Step, h = Island.Height(x, z); v[j * N + i] = new Vector3(x, h, z); uv[j * N + i] = new Vector2(h, (Mathf.PerlinNoise(x * 0.23f + 40f, z * 0.23f + 900f) - 0.42f) * 0.34f); }
            for (int j = 0; j < N - 1; j++) for (int i = 0; i < N - 1; i++) { int k = j * N + i; t.Add(k); t.Add(k + N); t.Add(k + 1); t.Add(k + 1); t.Add(k + N); t.Add(k + N + 1); }
            var m = new Mesh { name = "Flood" }; m.vertices = v; m.uv = uv; m.SetTriangles(t, 0); m.RecalculateBounds(); lake = Thing("Flood", m, floodNow); lake.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        }
        void Shown() { bool wet = level > floor - 1f; if (lake.gameObject.activeSelf != wet) lake.gameObject.SetActive(wet); floodNow.SetFloat(Level_, level); Shader.SetGlobalVector(Tear_, torn ? new Vector4(hole.x, hole.y, hole.z, Gape) : Vector4.zero); }
        /// Where the falling water lands; the shark drags nobody into it.
        public bool Pours => torn && water != null && water.gameObject.activeSelf;
        public Vector3 Foot => hole + inward * 6.5f;
        float Gape => 6.2f * (1f - Mathf.Exp(-tearT * 4f) * Mathf.Cos(tearT * 9f)) + Mathf.Sin(tearT * 3f) * 0.15f * Mathf.Clamp01(tearT);

        void Sea(float dt)
        {
            if (!torn) return; tearT += dt; float k = Mathf.SmoothStep(0f, 1f, (tearT - 0.15f) / 0.9f); water.localScale = new Vector3(Mathf.Lerp(0.3f, 1f, k), Mathf.Max(0.05f, k), Mathf.Lerp(0.4f, 1f, k)); level = Mathf.MoveTowards(Mathf.Max(level, floor - 1.2f), floodTo, dt * (level < floor ? 0.35f : 0.03f)); Shown();
            sprayT -= dt; if (sprayT > 0f || k < 0.7f) return; sprayT = 0.09f; var foot = hole + inward * 7.5f; foot.y = 0.2f; foot += Vector3.Cross(Vector3.up, inward) * Random.Range(-6f, 6f);
            FxLibrary.Water(foot, 5); Puff(foot, Vector3.up * Random.Range(1f, 4f) + inward * Random.Range(1f, 4f), Random.Range(1.2f, 2.8f), 1.1f);
        }

        // ------------------------------------------------------------------ every frame

        void Update()
        {
            var pc = PlayerController.I; if (pc == null || Isles.Named("deep") == null) return; if (!ready) Prepare(); float dt = Mathf.Min(Time.deltaTime, 0.05f);
            // the story tells us when it can; after loading, or without it, we look for ourselves
            check -= dt;
            if (check <= 0f)
            {
                check = 0.5f;
                if (Cutscene.I == null || !Cutscene.I.Blocking) { bool gone = Chapter.Done("shark"); if (!told || gone != ruined) { Set(gone); if (!gone) Lamps(Chapter.Done("lampson") ? bulbs.Length : 0); } if (ruined && torn && Chapter.Done("lost")) Set(true); Stage(); }
            }
            foreach (var h in runs)
            {
                if (!h.begun || h.down) continue; h.t += dt; if (h.t < 0f) continue; if (!h.started) Smash(h);
                float f = h.t * 30f; Pose(h, f);
                while (h.hit < h.hitF.Length && h.hitF[h.hit] <= f)
                {
                    int i = h.hitI[h.hit]; float s = h.hitS[h.hit]; h.hit++; if (i >= h.part.Length || h.t > 5f) continue; var p = h.part[i].position; p.y = Island.Height(p.x, p.z) + 0.2f;
                    AudioHub.Play(AudioHub.Thud, Mathf.Clamp01(0.2f + s * 0.09f) * Near(p), Random.Range(0.6f, 0.95f)); for (int q = 0; q < 4; q++) { var o = Quaternion.Euler(0f, q * 90f + i * 40f, 0f) * Vector3.forward; Puff(p + o * 0.5f, o * Random.Range(1.6f, 3f) + Vector3.up * 0.7f, Random.Range(0.5f, 1f), 0.9f); }
                    if (s > 5f) { Shard(p, new Vector3(1.5f, 3f, 1f)); Shard(p, new Vector3(-1f, 3.4f, -1.4f)); }
                }
                if (f >= h.frames - 1) End(h);
            }
            for (int i = 0; i < leans.Length; i++) if (leanT[i] >= 0f && leanT[i] < 1f) { leanT[i] = Mathf.Min(1f, leanT[i] + dt * 0.7f); Lean(i); }
            Dust(dt); Sea(dt); Glow(dt);
        }

        void Glow(float dt)
        {
            float part = bulbs.Length > 0 ? on / (float)bulbs.Length : 0f; float shake = 1f + Hum * (0.05f * Mathf.Sin(Time.time * 7f) + 0.03f * Mathf.Sin(Time.time * 23f));
            if (lever != null) lever.localRotation = Quaternion.RotateTowards(lever.localRotation, Quaternion.Euler(on > 0 || ruined ? 158f : 0f, 0f, 0f), dt * 420f);
            float want = on > 0 && Isles.Here.id == "deep" ? Hum * 0.16f * (0.3f + 0.7f * part) : 0f; if (want > 0f && hum.clip == null) hum.clip = Cutscene.Clip("sfx_hum"); hum.volume = Mathf.MoveTowards(hum.volume, want, dt * 0.2f); if (hum.clip != null) { if (hum.volume > 0.001f && !hum.isPlaying) hum.Play(); else if (hum.volume <= 0.001f && hum.isPlaying) hum.Stop(); }
            fill.enabled = nearA.enabled = nearB.enabled = on > 0; if (on == 0) return;
            litNow.SetColor(Emission, new Color(0.75f, 1.15f, 1.5f) * shake); fill.intensity = Mathf.MoveTowards(fill.intensity, 46f * part * shake, dt * 40f);
            var cam = Camera.main; if (cam == null) return; var eye = cam.transform.position; int a = -1, b = -1; float da = float.MaxValue, db = float.MaxValue; var face = cam.transform.rotation;
            for (int i = 0; i < on; i++)
            {
                if (bulbs[i] == null || !halos[i].gameObject.activeSelf) continue; if (!bulbs[i].gameObject.activeInHierarchy) { halos[i].gameObject.SetActive(false); continue; }
                var bo = bulbs[i].bounds; popT[i] = Mathf.MoveTowards(popT[i], 0f, dt * 2.2f); float d = (bo.center - eye).sqrMagnitude; halos[i].SetPositionAndRotation(bo.center - face * Vector3.forward * 0.1f, face); halos[i].localScale = Vector3.one * (bo.extents.y * 3.4f * (1f + 1.6f * popT[i] * popT[i]) * shake);
                if (d < da) { db = da; b = a; da = d; a = i; } else if (d < db) { db = d; b = i; }
            }
            Follow(nearA, a, dt); Follow(nearB, b, dt);
        }
        /// Two real lights stay with the two nearest lamps: out, over, and on again.
        void Follow(Light l, int i, float dt)
        {
            if (i < 0) { l.intensity = 0f; return; } var at = bulbs[i].bounds.center; bool there = (l.transform.position - at).sqrMagnitude < 0.3f; if (!there && l.intensity <= 0.05f) { l.transform.position = at; there = true; } l.intensity = Mathf.MoveTowards(l.intensity, there ? 5f : 0f, dt * 14f);
        }
    }
}
