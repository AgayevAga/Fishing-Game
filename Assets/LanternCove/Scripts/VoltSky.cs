using System.Collections.Generic;
using UnityEngine;

namespace LanternCove
{
    /// The air of Thunder Isle: big slow clouds that turn round the spire, lightning far out over the sea, now and then a
    /// strike on a coil tower that makes the blossoms glow before it and the lamps stumble after it.
    /// Strike() draws one bolt anywhere in the world, Arc() a small spark between two points.
    /// Light stays kind to the eyes: the sky swells once per strike, never more than twice a second, never to white.
    public class VoltSky : MonoBehaviour
    {
        public static VoltSky I { get; private set; }
        public Material bolt, spark, bulbs, cloud, dot;
        public Mesh[] clouds;
        public Vector3[] towers;                 // tips the lightning likes

        /// 0..1: how much of the island's air you are in. Reach: how clear the air is far out, so the city shows from the sea. 0..1: light rain. 1: lamps burn, less: they stumble. 0..1: the sky lit up.
        public static float Here, Reach, Shower, Lamp = 1f, Flash;
        /// 0..1: the charge in the air just before a tower is struck.
        public static float Charge;
        /// 0..1: somebody has a line up there and the air fills round it. The towers wait for that one.
        public static float Held;
        /// The story can have the sky to itself: no strikes of its own while this is on.
        public static bool Quiet;

        class Bolt { public GameObject go; public Mesh mesh; public MeshRenderer r; public Vector3 at, top; public float size, age = 9f, life; public int shape; public bool small; }
        class Puff { public Transform t; public MeshRenderer r; public Vector3 at; public float seed, lit; }
        readonly List<Bolt> pool = new List<Bolt>(); readonly List<Puff> puffs = new List<Puff>();
        readonly List<Vector3> vs = new List<Vector3>(), ns = new List<Vector3>(); readonly List<Vector2> us = new List<Vector2>(); readonly List<Color> cs = new List<Color>(); readonly List<int> ts = new List<int>();
        readonly Vector3[] line = new Vector3[24];
        readonly float[] boom = new float[6], boomV = new float[6], boomP = new float[6]; int boomN;
        MaterialPropertyBlock block; ParticleSystem sparks; Light lamp; float lampAge = 9f, lampPower;
        Transform sky; Material sparkI, bulbI; Transform cam;
        float flashAge = 9f, flashTop, sinceFlash = 9f, nextFar = 3f, nextTower = 16f, charge = -1f, stumble = 9f; int tower;

        static readonly int CoreId = Shader.PropertyToID("_Core"), HaloId = Shader.PropertyToID("_Halo"), EmitId = Shader.PropertyToID("_EmissionColor");

        void Awake()
        {
            I = this; block = new MaterialPropertyBlock(); Here = Reach = Shower = Flash = Charge = Held = 0f; Lamp = 1f; Quiet = false;
            sparkI = Own(spark); bulbI = Own(bulbs);
        }
        void OnDestroy() { if (I == this) { I = null; Here = Reach = Shower = Flash = Charge = 0f; Lamp = 1f; } }

        /// A copy of a shared material for this run, so play mode never edits the asset.
        static Material Own(Material shared)
        {
            if (shared == null) return null;
            var mine = new Material(shared);
            foreach (var r in FindObjectsByType<Renderer>(FindObjectsInactive.Include)) if (r.sharedMaterial == shared) { var m = r.sharedMaterials; for (int i = 0; i < m.Length; i++) if (m[i] == shared) m[i] = mine; r.sharedMaterials = m; }
            return mine;
        }

        // ------------------------------------------------------------------ what others call

        /// Lightning strikes this spot. size 1 is a full bolt (60 m tall); 0.3 a small one, 2 a monster.
        public static void Strike(Vector3 at, float size = 1f)
        {
            if (I == null) new GameObject("VoltSky").AddComponent<VoltSky>();
            I.Hit(at, Mathf.Max(0.05f, size));
        }

        /// A little spark from one point to another, over in a blink.
        public static void Arc(Vector3 a, Vector3 b, float width = 0.03f, float seconds = 0.14f)
        {
            if (I == null) return;
            var q = I.Free(true); if (q == null) return; q.at = b; q.top = a; q.size = width; q.life = seconds; q.age = 0f; q.shape = -1;
        }

        /// A burst of falling sparks.
        public static void Sparks(Vector3 at, int n, float speed = 6f)
        {
            if (I == null) return; I.Ready();
            for (int i = 0; i < n; i++)
            {
                var v = Random.onUnitSphere; v.y = Mathf.Abs(v.y) * 0.9f + 0.15f;
                I.sparks.Emit(new ParticleSystem.EmitParams { position = at, velocity = v * (speed * Random.Range(0.35f, 1f)), startSize = Random.Range(0.05f, 0.13f), startLifetime = Random.Range(0.35f, 0.95f), startColor = Color.Lerp(new Color(0.72f, 0.55f, 1f), Color.white, Random.value) }, 1);
            }
        }

        /// All lamps lose their footing for a moment.
        public static void Stumble() { if (I != null) I.stumble = 0f; }

        /// The cloud nearest to this spot lights up from inside.
        public static void Glow(Vector3 at, float k)
        {
            if (I == null) return; Puff best = null; float b = 1e9f; foreach (var p in I.puffs) { float d = (p.t.position - at).sqrMagnitude; if (d < b) { b = d; best = p; } } if (best != null) best.lit = Mathf.Max(best.lit, k);
        }

        /// The nearest cloud from here, or straight up when there is none.
        public static Vector3 Nearest(Vector3 from) { var at = from + Vector3.up * 30f; if (I == null) return at; float b = 1e9f; foreach (var p in I.puffs) { float d = (p.t.position - from).sqrMagnitude; if (d < b) { b = d; at = p.t.position; } } return at; }

        /// The cloud you look at, if any is that near to the middle of the view.
        public static bool CloudNear(Vector3 eye, Vector3 look, float cone, float far, out Transform cloud)
        {
            cloud = null; if (I == null) return false; foreach (var p in I.puffs) { var d = p.t.position - eye; if (d.magnitude > far) continue; float a = Vector3.Angle(look, d); if (a < cone) { cone = a; cloud = p.t; } } return cloud != null;
        }

        // ------------------------------------------------------------------ one strike

        void Hit(Vector3 at, float size)
        {
            Ready(); FindCam();
            var b = Free(false); b.at = at; b.size = size; b.age = 0f; b.life = 0.85f; b.shape = -1;
            b.top = at + new Vector3(Random.Range(-12f, 12f), 60f, Random.Range(-12f, 12f)) * Mathf.Min(1.6f, Mathf.Sqrt(size));
            float far = cam != null ? Vector3.Distance(cam.position, at) : 100f;
            bool soon = lampAge < 0.9f && lampPower > 1f; Swell(Mathf.Clamp(size * 55f / (far + 40f), 0.05f, 0.34f) * Comfort.Flash);
            lamp.transform.position = at + Vector3.up * (2.5f * size); lamp.range = 34f * Mathf.Sqrt(size) + 8f; lampPower = (soon ? 2.5f : 7f) * Comfort.Flash; lampAge = 0f;
            if (far < 160f) Sparks(at + Vector3.up * 0.2f, Mathf.RoundToInt(Mathf.Lerp(12f, 34f, size)), 6f + 4f * size);
            // the crack at once when it is close, the thunder when it gets here
            if (far < 60f) { Cutscene.Sfx("sfx_bolt", Mathf.Lerp(0.8f, 0.35f, far / 60f), Random.Range(0.94f, 1.06f), AudioHub.Snap); PlayerController.Shake(0.3f * Mathf.Clamp01(1f - far / 60f) * Mathf.Min(1f, size)); }
            int k = boomN++ % boom.Length; boom[k] = 0.06f + far / 190f; boomV[k] = Mathf.Lerp(0.85f, 0.1f, Mathf.Sqrt(far / 460f)) * Mathf.Lerp(0.6f, 1f, Mathf.Clamp01(size)); boomP[k] = Mathf.Lerp(1.02f, 0.66f, far / 420f) * Random.Range(0.94f, 1.06f);
            foreach (var p in puffs) { float d = Vector2.Distance(new Vector2(p.t.position.x, p.t.position.z), new Vector2(at.x, at.z)); if (d < 90f) p.lit = Mathf.Max(p.lit, 1f - d / 110f); }
        }

        /// One soft swell of light over everything. A second one too soon is swallowed.
        void Swell(float top) { if (sinceFlash < 0.5f) return; sinceFlash = 0f; flashAge = 0f; flashTop = top; }

        void Ready()
        {
            if (bolt == null) { var s = Shader.Find("LanternCove/VoltBolt"); if (s != null) bolt = new Material(s); }
            if (lamp == null) { lamp = new GameObject("BoltLight").AddComponent<Light>(); lamp.transform.SetParent(transform, false); lamp.type = LightType.Point; lamp.color = new Color(0.78f, 0.68f, 1f); lamp.shadows = LightShadows.None; lamp.enabled = false; }
            if (sparks != null) return;
            var go = new GameObject("BoltSparks"); go.transform.SetParent(transform, false);
            sparks = go.AddComponent<ParticleSystem>(); sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = sparks.main; m.playOnAwake = false; m.loop = false; m.simulationSpace = ParticleSystemSimulationSpace.World; m.maxParticles = 260; m.gravityModifier = 1.1f;
            var e = sparks.emission; e.enabled = false; var sh = sparks.shape; sh.enabled = false;
            var z = sparks.sizeOverLifetime; z.enabled = true; z.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.1f));
            var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = dot != null ? dot : FxLibrary.I != null ? FxLibrary.I.particleMaterial : null; r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.05f; r.lengthScale = 1.6f; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        Bolt Free(bool small)
        {
            Ready(); if (bolt == null) return null;
            int n = 0; Bolt old = null;
            foreach (var b in pool) { if (b.small != small) continue; n++; if (b.age >= b.life) return b; if (old == null || b.age > old.age) old = b; }
            if (n >= (small ? 7 : 4)) return old;
            var q = new Bolt { small = small, go = new GameObject(small ? "Arc" : "Bolt"), mesh = new Mesh { name = "Bolt" } }; q.mesh.MarkDynamic(); q.go.transform.SetParent(transform, false); q.go.AddComponent<MeshFilter>().sharedMesh = q.mesh;
            q.r = q.go.AddComponent<MeshRenderer>(); q.r.sharedMaterial = bolt; q.r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; q.r.receiveShadows = false; q.r.enabled = false; pool.Add(q); return q;
        }

        // ------------------------------------------------------------------ the shape of it

        void Begin() { vs.Clear(); ns.Clear(); us.Clear(); cs.Clear(); ts.Clear(); }
        void End(Mesh m) { m.Clear(); m.SetVertices(vs); m.SetNormals(ns); m.SetUVs(0, us); m.SetColors(cs); m.SetTriangles(ts, 0); m.RecalculateBounds(); var b = m.bounds; b.Expand(8f); m.bounds = b; }

        /// A zigzag into line[0..n]: long strokes and sharp corners, not noise. It swings across the view: a stroke that runs
        /// straight at the lens has no width to show and tears the ribbon.
        void Zig(Vector3 a, Vector3 b, int n, float wild)
        {
            var d = b - a; float L = d.magnitude; d /= Mathf.Max(0.001f, L); var see = cam != null ? Vector3.Cross(d, (a + b) * 0.5f - cam.position) : Vector3.zero; var x = see.sqrMagnitude > 0.01f ? see.normalized : Vector3.Cross(d, Mathf.Abs(d.y) > 0.9f ? Vector3.right : Vector3.up).normalized; var y = Vector3.Cross(d, x) * 0.25f; float turn = Random.Range(-0.6f, 0.6f), swing = Random.value < 0.5f ? 1f : -1f;
            for (int i = 0; i <= n; i++)
            {
                float u = (float)i / n; if (i > 0 && i < n) u += Random.Range(-0.2f, 0.2f) / n;
                float off = i == 0 || i == n ? 0f : swing * Random.Range(0.45f, 1f) * wild * L * (0.35f + 0.65f * Mathf.Sin(u * 3.1f)); swing = -swing; turn = Mathf.Clamp(turn + Random.Range(-0.7f, 0.7f), -0.9f, 0.9f);
                line[i] = a + d * (L * u) + (x * Mathf.Cos(turn) + y * Mathf.Sin(turn)) * off;
            }
        }

        void Ribbon(int n, float w0, float w1, float a0, float a1)
        {
            int at = vs.Count;
            for (int i = 0; i <= n; i++)
            {
                var t = ((i < n ? line[i + 1] - line[i] : Vector3.zero).normalized + (i > 0 ? line[i] - line[i - 1] : Vector3.zero).normalized).normalized; float u = (float)i / n, w = Mathf.Lerp(w0, w1, u) * (i % 2 == 0 ? 1.12f : 0.86f); var c = new Color(1f, 1f, 1f, Mathf.Lerp(a0, a1, u));
                for (int s = -1; s <= 1; s += 2) { vs.Add(line[i]); ns.Add(t); us.Add(new Vector2(s, w)); cs.Add(c); }
                if (i == n) break; int k = at + i * 2; ts.Add(k); ts.Add(k + 2); ts.Add(k + 1); ts.Add(k + 1); ts.Add(k + 2); ts.Add(k + 3);
            }
        }

        static readonly Vector3[] roots = new Vector3[6];
        void Draw(Bolt b, bool again)
        {
            Begin();
            if (b.small) { Zig(b.top, b.at, 5, 0.13f); Ribbon(5, b.size, b.size * 0.6f, 1f, 1f); End(b.mesh); return; }
            float k = Mathf.Sqrt(b.size), w = 0.34f * k * (again ? 0.7f : 1f); const int n = 13;
            Zig(b.top, b.at, n, 0.055f); var way = b.at - b.top; int forks = again ? 2 : 5;
            for (int i = 0; i < forks; i++) roots[i] = line[2 + i * 2];
            Ribbon(n, w * 0.75f, w * 1.15f, 0.9f, 1f);
            for (int i = 0; i < forks; i++)
            {
                float a = Random.value * 6.28f; var d = (way.normalized * 0.8f + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * Random.Range(0.55f, 0.95f)).normalized; float L = way.magnitude * Random.Range(0.16f, 0.36f) * (1f - i * 0.1f);
                Zig(roots[i], roots[i] + d * L, 6, 0.085f); var twig = line[3]; Ribbon(6, w * 0.55f, w * 0.05f, 0.95f, 0.5f);
                if (i % 2 == 0) { Zig(twig, twig + (d + new Vector3(Mathf.Sin(a), -0.25f, Mathf.Cos(a)) * 0.9f).normalized * (L * 0.42f), 4, 0.1f); Ribbon(4, w * 0.3f, w * 0.03f, 0.9f, 0.4f); }
            }
            End(b.mesh);
        }

        void Bolts(float dt)
        {
            foreach (var b in pool)
            {
                if (b.age >= b.life) { if (b.r.enabled) b.r.enabled = false; continue; }
                float t = b.age; b.age += dt; int want; float core, halo;
                if (b.small) { want = (int)(t / 0.05f); core = 1f; halo = 1f - t / b.life; }
                else
                {
                    // struck, a breath, struck again along nearly the same way, then only the glow is left hanging
                    want = t < 0.13f ? 0 : 1; core = t < 0.09f ? 1f : t < 0.13f ? 0.3f : t < 0.27f ? 1f : Mathf.Clamp01(1f - (t - 0.27f) / 0.1f); halo = t < 0.27f ? 1f : Mathf.Pow(Mathf.Clamp01(1f - (t - 0.27f) / (b.life - 0.27f)), 1.6f) * 0.8f;
                }
                if (want != b.shape) { b.shape = want; Draw(b, want > 0); }
                b.r.enabled = true; block.Clear(); block.SetFloat(CoreId, core); block.SetFloat(HaloId, halo); b.r.SetPropertyBlock(block);
            }
        }

        // ------------------------------------------------------------------ every day here

        void FindCam() { if (cam == null && Camera.main != null) cam = Camera.main.transform; }

        void Update()
        {
            float dt = Time.deltaTime, now = Time.time; FindCam();
            Here = cam != null && !DayCycle.Dreaming ? Isles.Blend(Climate.Volt, cam.position) : 0f;
            Reach = cam != null && !DayCycle.Dreaming ? Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(230f, 330f, Isles.Away(Isles.Named("volt"), cam.position.x, cam.position.z))) : 0f; if (cam != null && cam.position.y < -4f) Reach = 0f;
            Shower = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.52f, 0.7f, Mathf.PerlinNoise(now * 0.011f, 5.3f)));

            sinceFlash += dt; flashAge += dt; Flash = flashTop * Mathf.SmoothStep(0f, 1f, flashAge / 0.07f) * Mathf.Pow(Mathf.Clamp01(1f - (flashAge - 0.07f) / 0.55f), 2f);
            if (lamp != null) { lampAge += dt; float k = Mathf.Clamp01(1f - lampAge / 0.5f); lamp.enabled = k > 0f; lamp.intensity = lampPower * k * k; }
            for (int i = 0; i < boom.Length; i++) if (boom[i] > 0f && (boom[i] -= dt) <= 0f) AudioHub.Play(AudioHub.Thunder, boomV[i], boomP[i]);
            Bolts(dt);

            var s = Isles.Named("volt"); bool near = cam != null && !DayCycle.Dreaming && Isles.Away(s, cam.position.x, cam.position.z) < 460f && cam.position.y > -20f;
            Sky(s, near, dt); if (!near) { Lamp = 1f; Charge = 0f; charge = -1f; return; }

            // far out over the sea, mostly where you are looking
            nextFar -= dt;
            if (nextFar <= 0f && Here > 0.05f && !Quiet)
            {
                nextFar = Random.Range(2.6f, 7.5f);
                if (Random.value < 0.3f && puffs.Count > 0) { var p = puffs[Random.Range(0, puffs.Count)]; p.lit = Mathf.Max(p.lit, 0.8f); }        // only a cloud lighting up from inside
                else
                {
                    float a = cam.eulerAngles.y * Mathf.Deg2Rad + Random.Range(-1.1f, 1.1f), r = Random.Range(190f, 400f); var at = cam.position + new Vector3(Mathf.Sin(a) * r, 0f, Mathf.Cos(a) * r);
                    var c = new Vector2(at.x, at.z) - s.centre; if (c.magnitude < s.radius + 45f) c = c.normalized * (s.radius + Random.Range(60f, 150f)); at = new Vector3(s.centre.x + c.x, 0f, s.centre.y + c.y); Hit(at, Random.Range(1.1f, 2f));
                }
            }

            // a coil tower gets it: the air fills, the blossoms brighten, then
            if (towers != null && towers.Length > 0 && Here > 0.6f && !Quiet)
            {
                nextTower -= dt;
                if (nextTower <= 0f && charge < 0f && Held <= 0f)
                {
                    charge = 0f; int best = Random.Range(0, towers.Length); for (int i = 0; i < 3; i++) { int q = Random.Range(0, towers.Length); if (Vector3.Angle(cam.forward, towers[q] - cam.position) < Vector3.Angle(cam.forward, towers[best] - cam.position)) best = q; }
                    tower = best; Cutscene.Sfx("sfx_hum", 0.3f, 1.2f);
                }
            }
            if (charge >= 0f)
            {
                float was = charge; charge += dt / 2.1f;
                if ((int)(was * 9f) != (int)(charge * 9f) && charge > 0.35f) { var o = towers[tower] - Vector3.up * 3.6f; float a = Random.value * 6.28f; Arc(o + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 1.3f, o + new Vector3(Mathf.Cos(a + 1f) * 0.3f, 2.2f, Mathf.Sin(a + 1f) * 0.3f), 0.05f, 0.12f); }
                if (charge >= 1f) { charge = -1f; nextTower = Random.Range(24f, 55f); stumble = 0f; Hit(towers[tower], 0.85f); }
            }
            Charge = charge >= 0f ? charge * charge : Mathf.MoveTowards(Charge, 0f, dt * 1.4f); if (Held > 0f) { Charge = Mathf.Max(Charge, Held); nextTower = Mathf.Max(nextTower, 9f); }
            // the lamps lose their footing twice and find it again
            stumble += dt; Lamp = stumble < 0.14f ? 0.25f : stumble < 0.42f ? 0.8f : stumble < 0.56f ? 0.4f : Mathf.Lerp(0.7f, 1f, (stumble - 0.56f) / 0.7f);
        }

        void LateUpdate()
        {
            if (Here <= 0f && Charge <= 0f) return;
            float night = DayCycle.I != null ? DayCycle.I.NightGlow : 0.5f, breathe = 0.92f + 0.08f * Mathf.Sin(Time.time * 1.7f);
            if (sparkI != null) sparkI.SetColor(EmitId, new Color(0.5f, 0.36f, 0.95f) * ((0.3f + 0.45f * night) * breathe * (0.6f + 0.4f * Lamp) + 1.1f * Charge));
            if (bulbI != null) bulbI.SetColor(EmitId, Palette.Lantern * ((0.2f + 1.2f * night) * Lamp));
        }

        // ------------------------------------------------------------------ the clouds

        void Sky(Isle s, bool near, float dt)
        {
            if (clouds == null || clouds.Length == 0) return;
            if (sky == null)
            {
                if (!near) return;
                sky = new GameObject("StormClouds").transform; sky.SetParent(transform, false); sky.position = s.Centre3;
                for (int i = 0; i < 17; i++)
                {
                    float a = i * 2.399f, r = Mathf.Lerp(62f, 250f, Mathf.Repeat(i * 0.618f, 1f)), k = Mathf.Lerp(1f, 2.3f, r / 250f) * Random.Range(0.85f, 1.15f);
                    var g = new GameObject("StormCloud"); g.transform.SetParent(sky, false); var at = new Vector3(Mathf.Cos(a) * r, Mathf.Lerp(92f, 66f, r / 250f) + Random.Range(-7f, 7f), Mathf.Sin(a) * r); g.transform.localPosition = at; g.transform.localRotation = Quaternion.Euler(0f, 90f - a * Mathf.Rad2Deg + Random.Range(-14f, 14f), 0f); g.transform.localScale = new Vector3(k, k * 0.9f, k);
                    g.AddComponent<MeshFilter>().sharedMesh = clouds[i % clouds.Length]; var m = g.AddComponent<MeshRenderer>(); m.sharedMaterial = cloud; m.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; m.receiveShadows = false; puffs.Add(new Puff { t = g.transform, r = m, at = at, seed = Random.value * 9f });
                }
            }
            if (sky.gameObject.activeSelf != near) sky.gameObject.SetActive(near); if (!near) return;
            sky.Rotate(0f, dt * 0.32f, 0f, Space.World);
            foreach (var p in puffs)
            {
                p.t.localPosition = p.at + Vector3.up * (Mathf.Sin(Time.time * 0.13f + p.seed) * 1.8f);
                if (p.lit <= 0f) continue;
                p.lit = Mathf.Max(0f, p.lit - dt * 1.7f); if (p.lit <= 0f) { p.r.SetPropertyBlock(null); continue; }
                block.Clear(); block.SetColor(EmitId, new Color(0.5f, 0.42f, 0.85f) * (p.lit * p.lit * 0.55f)); p.r.SetPropertyBlock(block);
            }
        }
    }
}
