using UnityEngine;
using UnityEngine.Rendering;

namespace LanternCove
{
    /// All the water a whale moves: crowns and walls of water, her breath, the wake, the slick she leaves behind.
    /// Sheets of water are little meshes whose rows follow real throws (9.8 m/s2); drops, mist and foam are four pooled
    /// particle systems. Everything is in world space and lies on Waves.Height. Sizes are in metres, about how far
    /// from the middle the water is broken: 3 where she comes out, 3.6 where she falls flat, 1.6 for her flukes.
    [DefaultExecutionOrder(650)]        // after everybody who poses her
    public class WhaleFx : MonoBehaviour
    {
        const float G = 9.8f, Drag = 3.4f;
        const int MaxDrops = 420, MaxPuffs = 120, MaxFoam = 210, MaxRings = 60;      // 810 together

        static readonly Color32 White = new Color32(255, 255, 255, 255);
        static readonly Color Pale = new Color(0.78f, 0.93f, 0.99f);

        ParticleSystem drops, puffs, foam, rings;
        ParticleSystem.Particle[] buf;
        Transform root;
        Material dropMat, puffMat, foamMat, ringMat, stripMat, wakeMat, sheetMat, flowMat, plainMat;
        bool ready;
        Vector3 wind; Color tint = Color.white; Vector3 toSun = Vector3.up;

        public static WhaleFx On(GameObject whale)
        {
            if (whale == null) return null;
            if (whale.TryGetComponent<WhaleFx>(out var had)) return had;
            var fx = whale.AddComponent<WhaleFx>(); fx.Ready(); return fx;
        }

        // ------------------------------------------------------------------ the public effects

        /// She bursts out of the water at p, moving with v.
        public void Exit(Vector3 p, Vector3 v, float size)
        {
            if (!Ready()) return;
            Focus(p); size = Mathf.Max(0.1f, size / 3f); p.y = Sea(p.x, p.z);
            Vector3 flat = Flat(v), dir = flat.sqrMagnitude > 0.01f ? flat.normalized : Flat(transform.forward).normalized;
            float high = Mathf.Clamp(v.y * v.y / (2f * G) * 0.5f, 1.4f, 3.2f) * size, up = Mathf.Sqrt(2f * G * high), k = Mathf.Sqrt(size), seed = Random.value * 50f;
            Vector3 carry = Vector3.ClampMagnitude(flat, 9f) * 0.3f;

            var s = Open(p, 0.34f, 2f * up / G * 1.15f, 0.9f);
            for (int i = 0; i <= Cols; i++)
            {
                Vector3 o = Round(i / (float)Cols); float front = 1f + 0.22f * Vector3.Dot(o, dir), rag = Rag(i, seed);
                s.root[i] = p + o * (1.35f * size) + Vector3.down * 0.1f;
                s.vel[i] = Vector3.up * (up * rag * front) + o * (2.3f * k * rag) + carry; s.power[i] = 1f;
            }
            Vector3 throwUp = Vector3.up * up * 1.12f + flat * 0.45f;
            for (int i = 0; i < 55; i++) CrownDrop(p, throwUp, size);
            Later(0, 0f, 0.38f, 70, p, throwUp, size);
            for (int i = 0; i < 12; i++) { Vector3 o = Round(Random.value); Puff(p + o * size * 1.2f + Vector3.up * 0.4f, o * 3.5f * k + Vector3.up * Random.Range(3f, 8f) * k + flat * 0.5f, Random.Range(1f, 1.9f) * size, Random.Range(0.9f, 1.6f), 0.7f); }
            Ring(p, dir, 1.4f * size, 6.5f * size, 1.1f * size, 2.4f * size, 0.22f * size, 0.95f, 2.2f, 0f);
            Patches(p, dir, 26, 2.4f * size, 2.4f * size, 0.9f, 2.2f, 3.6f, size);
        }

        /// Nine metres of her falls flat on the sea at p, travelling along v.
        public void Crash(Vector3 p, Vector3 v, float size)
        {
            if (!Ready()) return;
            Focus(p); size = Mathf.Max(0.1f, size / 3.6f); p.y = Sea(p.x, p.z);
            Vector3 dir = Flat(v).sqrMagnitude > 0.01f ? Flat(v).normalized : Flat(transform.forward).normalized; if (dir == Vector3.zero) dir = Vector3.forward;
            Vector3 side = Vector3.Cross(Vector3.up, dir); float k = Mathf.Sqrt(size), up = Mathf.Sqrt(2f * G * 3f * size);     // walls three metres high
            for (int h = -1; h <= 1; h += 2)
            {
                var s = Open(p + side * (h * 2f * size), 0.42f, 2f * up / G * 1.15f, 0.95f); float seed = Random.value * 50f;
                for (int i = 0; i <= Cols; i++)
                {
                    float a = i / (float)Cols * 2f - 1f, round = Mathf.Sqrt(1f - 0.92f * a * a), rag = Rag(i, seed);
                    s.root[i] = p + dir * (a * 4.3f * size) + side * (h * 1.25f * size * round) + Vector3.down * 0.1f;
                    s.vel[i] = Vector3.up * (up * round * rag) + (side * (h * 4.2f * (0.55f + 0.45f * round)) + dir * (a * 2.4f)) * (k * rag);
                    s.power[i] = Mathf.Clamp01((1f - Mathf.Abs(a)) * 7f);
                }
                for (int i = 0; i < 48; i++)
                {
                    float a = Random.Range(-1f, 1f), round = Mathf.Sqrt(1f - 0.9f * a * a), m = Random.Range(0.6f, 1.18f);
                    Drop(p + dir * (a * 4.3f * size) + side * (h * 1.3f * size * round), (Vector3.up * (up * round) + side * (h * Random.Range(3.2f, 6.6f) * k) + dir * (a * 2.6f * k)) * m, DropSize(size));
                }
                for (int i = 0; i < 9; i++) { float a = Random.Range(-0.9f, 0.9f); Puff(p + dir * (a * 4f * size) + side * (h * 1.6f * size) + Vector3.up * 0.4f, side * (h * Random.Range(4f, 9f) * k) + Vector3.up * Random.Range(3f, 7f) * k, Random.Range(1.3f, 2.4f) * size, Random.Range(1.6f, 3f), 0.6f); }
            }
            Later(1, 0.25f, 0.3f, 60, p, dir, size);
            Ring(p, dir, 2f * size, 9.5f * size, 1.4f * size, 3f * size, 0.4f * size, 1f, 3f, 0.9f);
            Ring(p, dir, 1f * size, 5.5f * size, 1f * size, 2f * size, 0.18f * size, 0.75f, 3.4f, 0.9f);
            Patches(p, dir, 58, 5.2f * size, 2.8f * size, 0.5f, 3.4f, 5f, size);
        }

        /// One breath from a hole that stays where it is.
        public void Blow(Vector3 hole, Vector3 up, float strength) => StartBlow(null, hole, up, strength);
        /// One breath that follows the hole while it lasts.
        public void BlowAt(Transform hole, float strength) { if (hole != null) StartBlow(hole, hole.position, hole.up, strength); }

        /// Call every frame while part of her is at the surface. bow: where her head meets the water, speed in m/s,
        /// width: how wide she is there (m), breadth: how much of her is out of the water, 0..1.
        public void Wake(Vector3 bow, Vector3 forward, float speed, float width, float breadth)
        {
            if (!Ready()) return;
            Focus(bow); wBow = bow; forward = Flat(forward); if (forward.sqrMagnitude > 1e-4f) wDir = forward.normalized;
            wSpeed = Mathf.Max(0f, speed); wWidth = Mathf.Max(0.2f, width); wShown = Mathf.Clamp01(breadth); wFrame = Time.frameCount;
        }

        /// Call every frame while water runs off her, anywhere along a to b. amount 1 is a good soaking. inherit: her own speed.
        public void Pour(Vector3 a, Vector3 b, float amount, Vector3 inherit = default)
        {
            if (amount <= 0f || !Ready()) return;
            Focus(a); pour += Mathf.Min(amount, 3f) * 26f * Mathf.Min(Time.deltaTime, 0.05f);
            while (pour >= 1f)
            {
                pour -= 1f; if (drops.particleCount > MaxDrops * 0.75f) continue;
                // a short string of drops, the way water leaves a wet back
                Vector3 p = Vector3.Lerp(a, b, Random.value) + Random.insideUnitSphere * 0.22f, v = inherit * 0.8f + new Vector3(Random.Range(-0.5f, 0.5f), Random.Range(-1f, 0.2f), Random.Range(-0.5f, 0.5f)); float s = Random.Range(0.1f, 0.22f); if (p.y < Sea(p.x, p.z)) continue;
                for (int i = 0; i < 3; i++) Drop(p + Vector3.down * (i * 0.17f), v + Vector3.down * (i * 0.35f), s * (1f - 0.25f * i));
            }
        }

        /// Her flukes hit the water.
        public void Slap(Vector3 p, float size)
        {
            if (!Ready()) return;
            Focus(p); size = Mathf.Max(0.1f, size / 1.6f); p.y = Sea(p.x, p.z); float k = Mathf.Sqrt(size), up = Mathf.Sqrt(2f * G * 1.1f * size), seed = Random.value * 50f;
            var s = Open(p, 0.2f, 2f * up / G * 1.2f, 0.9f);
            for (int i = 0; i <= Cols; i++) { Vector3 o = Round(i / (float)Cols); float rag = Rag(i, seed); s.root[i] = p + o * (0.9f * size) + Vector3.down * 0.08f; s.vel[i] = (Vector3.up * up + o * (5.2f * k)) * rag; s.power[i] = 1f; }
            for (int i = 0; i < 60; i++) { Vector3 o = Round(Random.value); Drop(p + o * (Random.Range(0.4f, 1.1f) * size), o * (Random.Range(3f, 8.5f) * k) + Vector3.up * (up * Random.Range(0.45f, 1.45f)), DropSize(size) * 0.85f); }
            for (int i = 0; i < 6; i++) { Vector3 o = Round((i + Random.value) / 6f); Puff(p + o * size + Vector3.up * 0.25f, o * (7f * k) + Vector3.up * Random.Range(1f, 3f), Random.Range(0.8f, 1.4f) * size, Random.Range(0.7f, 1.2f), 0.6f); }
            Ring(p, Vector3.forward, 0.8f * size, 5f * size, 0.6f * size, 1.3f * size, 0.16f * size, 1f, 1.5f, 0f);
            Patches(p, Vector3.forward, 14, 1.7f * size, 1.7f * size, 0.8f, 1.6f, 2.8f, size * 0.8f);
        }

        /// The smooth round print she leaves when she dives.
        public void Footprint(Vector3 p, float size)
        {
            if (!Ready()) return;
            Focus(p); size = Mathf.Max(0.1f, size / 2.6f); p.y = Sea(p.x, p.z);
            var d = Ring(p, Vector3.forward, 1.1f * size, 3.6f * size, 0f, 0f, 0f, 0.5f, 5f, 0f); d.slick = true; d.render.sharedMaterial = plainMat;
            Ring(p, Vector3.forward, 1.1f * size, 3.6f * size, 0.7f * size, 0.9f * size, 0.05f, 0.7f, 5f, 0f);
            for (int i = 0; i < 12; i++) { Vector3 o = Round((i + Random.value * 0.7f) / 12f); Foam(p + o * (1.5f * size), o * (1.5f * size), Random.Range(0.4f, 0.9f) * size, Random.Range(2f, 3.6f), 0.7f); }
        }

        /// Call every frame just before she comes up: the sea rises over her in a smooth dome.
        public void Bulge(Vector3 p, float height, float radius)
        {
            if (!Ready()) return;
            Focus(p); bAt = p; bWant = Mathf.Max(0f, height); bRadius = Mathf.Max(0.3f, radius); bFrame = Time.frameCount;
        }

        /// Ends everything that goes on; what is in the air falls and fades by itself.
        public void Stop()
        {
            foreach (var b in blows) b.on = false;
            foreach (var l in later) l.on = false;
            wFrame = bFrame = -100; pour = 0f; bWant = 0f;
        }

        // ------------------------------------------------------------------ things that go on for a moment

        class Going { public bool on; public int kind, count, done; public float t, dur, size; public Vector3 p, v; }
        readonly Going[] later = { new Going(), new Going(), new Going(), new Going() };

        void Later(int kind, float delay, float dur, int count, Vector3 p, Vector3 v, float size)
        {
            Going g = later[0]; foreach (var l in later) { if (!l.on) { g = l; break; } if (l.t > g.t) g = l; }
            g.on = true; g.kind = kind; g.t = -delay; g.dur = dur; g.count = count; g.done = 0; g.p = p; g.v = v; g.size = size;
        }

        void CrownDrop(Vector3 p, Vector3 v, float size)
        {
            Vector3 o = Round(Random.value); float k = Mathf.Sqrt(size);
            Drop(p + o * (Random.Range(0.5f, 1.4f) * size), v * Random.Range(0.5f, 1.12f) + o * (Random.Range(0.8f, 4.2f) * k), DropSize(size));
        }

        void RunLater(float dt)
        {
            foreach (var g in later)
            {
                if (!g.on) continue;
                bool was = g.t < 0f; g.t += dt; if (g.t < 0f) continue;
                float k = Mathf.Sqrt(g.size);
                if (g.kind == 1 && was)
                {
                    // the hole she made closes, and the middle shoots up: 4.5 m
                    var at = g.p; at.y = Sea(at.x, at.z); float up = Mathf.Sqrt(2f * G * 4.5f * g.size), seed = Random.value * 50f; var s = Open(at, 0.3f, 2f * up / G * 0.95f, 0.95f);
                    for (int i = 0; i <= Cols; i++) { Vector3 o = Round(i / (float)Cols); float rag = Rag(i, seed); s.root[i] = at + (o + g.v * (Vector3.Dot(o, g.v) * 0.8f)) * (0.7f * g.size) + Vector3.down * 0.1f; s.vel[i] = Vector3.up * (up * rag) + o * (1.1f * k); s.power[i] = 1f; }
                    for (int i = 0; i < 9; i++) Puff(at + Random.insideUnitSphere * 0.6f * g.size + Vector3.up * 0.6f, Vector3.up * (Random.Range(5f, 13f) * k) + Random.insideUnitSphere * 2.5f, Random.Range(1.2f, 2.1f) * g.size, Random.Range(1.8f, 3.2f), 0.6f);
                }
                int want = Mathf.Min(g.count, Mathf.CeilToInt(g.count * Mathf.Clamp01(g.t / g.dur)));
                float left = 1f - 0.45f * Mathf.Clamp01(g.t / g.dur);
                for (; g.done < want; g.done++)
                {
                    if (g.kind == 0) CrownDrop(g.p, g.v * left, g.size);
                    else { Vector3 o = Round(Random.value); Drop(g.p + o * (Random.value * 0.7f * g.size) + Vector3.up * 0.1f, Vector3.up * (Mathf.Sqrt(2f * G * Random.Range(1.2f, 5.6f) * g.size) * left) + o * (Random.Range(0.3f, 2.6f) * k), DropSize(g.size)); }
                }
                if (g.t >= g.dur) g.on = false;
            }
        }

        class Breath { public bool on; public Transform hole; public Vector3 at, up, side; public float t, strength, owed; }
        readonly Breath[] blows = { new Breath(), new Breath() };
        const float BlowTime = 0.5f, BlowHigh = 3.6f;

        void StartBlow(Transform hole, Vector3 at, Vector3 up, float strength)
        {
            if (strength <= 0f || !Ready()) return;
            Focus(at); var b = !blows[0].on || (blows[1].on && blows[0].t > blows[1].t) ? blows[0] : blows[1];
            b.on = true; b.hole = hole; b.at = at; b.up = Up(up); b.t = 0f; b.strength = Mathf.Min(strength, 2.5f); b.owed = 1f;
            // two nostrils: the V opens across her, or across the view when nobody says which way she lies
            var cam = Camera.main; b.side = Vector3.ProjectOnPlane(hole != null ? hole.right : cam != null ? cam.transform.right : Vector3.right, b.up).normalized;
        }
        /// A breath goes up, whatever she is doing.
        static Vector3 Up(Vector3 u) => (u.normalized + Vector3.up * 1.05f).normalized;

        void RunBlows(float dt)
        {
            if (dt <= 0f) return;
            foreach (var b in blows)
            {
                if (!b.on) continue;
                Vector3 was = b.at, move = Vector3.zero;
                if (b.hole != null) { b.at = b.hole.position; b.up = Up(b.hole.up); move = Vector3.ClampMagnitude((b.at - was) / dt, 8f) * 0.5f; }
                b.t += dt; float q = Mathf.Clamp01(b.t / BlowTime), force = Mathf.Lerp(1f, 0.55f, q * q); b.owed += 72f * dt;
                while (b.owed >= 1f)
                {
                    b.owed -= 1f; Vector3 p = Vector3.Lerp(was, b.at, Random.value); p.y = Mathf.Max(p.y, Sea(p.x, p.z) + 0.05f);
                    // drag stops a puff v / Drag metres up, so this many metres is what it climbs
                    float reach = Mathf.Lerp(0.35f, 1f, Mathf.Sqrt(Random.value)), high = BlowHigh * b.strength * force * reach, lean = (Random.value < 0.5f ? -1f : 1f) * Random.Range(0.1f, 0.34f);
                    Vector3 way = (b.up + b.side * lean + Random.insideUnitSphere * 0.1f).normalized;
                    Puff(p + way * 0.15f, way * (high * Drag) + move, Mathf.Lerp(0.6f, 1.55f, reach) * Mathf.Sqrt(b.strength) * Random.Range(0.8f, 1.15f), Random.Range(1.6f, 2.8f), 0.62f);
                    if (Random.value < 0.7f) Drop(p, (b.up + Random.insideUnitSphere * 0.2f).normalized * (Mathf.Sqrt(2f * G * high * Random.Range(0.3f, 0.8f))) + move, Random.Range(0.05f, 0.13f));
                }
                if (b.t >= BlowTime) { b.on = false; b.hole = null; }
            }
        }

        // ------------------------------------------------------------------ sheets of water

        const int Cols = 32, Rows = 9;
        class Sheet { public GameObject go; public Mesh mesh; public readonly Vector3[] v = new Vector3[(Cols + 1) * (Rows + 1)], root = new Vector3[Cols + 1], vel = new Vector3[Cols + 1]; public readonly Color32[] c = new Color32[(Cols + 1) * (Rows + 1)]; public readonly float[] power = new float[Cols + 1]; public Vector3 at; public float t, dur, end, alpha; public bool on; }
        readonly Sheet[] sheets = new Sheet[6];

        Sheet Open(Vector3 at, float dur, float end, float alpha)
        {
            Sheet s = sheets[0]; foreach (var x in sheets) { if (!x.on) { s = x; break; } if (x.t > s.t) s = x; }
            s.at = at; s.t = 0f; s.dur = dur; s.end = end; s.alpha = alpha; s.on = true; return s;
        }

        /// Row j left the sea j/Rows*dur seconds after the lip, and flies on its own from there: together they are a
        /// wall that climbs, curls outward and falls over.
        void RunSheets(float dt)
        {
            foreach (var s in sheets)
            {
                if (!s.on) continue;
                s.t += dt; if (s.t >= s.end) { s.on = false; s.go.SetActive(false); continue; }
                float h = Sea(s.at.x, s.at.z), hx = (Sea(s.at.x + 3f, s.at.z) - h) / 3f, hz = (Sea(s.at.x, s.at.z + 3f) - h) / 3f, fade = 1f - S(s.end * 0.42f, s.end, s.t), torn = S(s.dur, s.dur + 0.4f, s.t);
                Vector3 min = s.at, max = s.at;
                for (int i = 0; i <= Cols; i++)
                {
                    Vector3 vel = s.vel[i], o = Flat(vel); float lit = 0.9f + 0.1f * Vector3.Dot(o.normalized, toSun);
                    for (int j = 0; j <= Rows; j++)
                    {
                        float r = j / (float)Rows, a = Mathf.Max(0f, s.t - r * s.dur), k = 1f - 0.4f * r; Vector3 p = s.root[i] + vel * (k * a); p.y -= 0.5f * G * a * a;
                        float floor = h + (p.x - s.at.x) * hx + (p.z - s.at.z) * hz + 0.03f, above = p.y - floor; if (above < 0f) p.y = floor;
                        // gone where it has fallen back, torn off the sea when nothing follows
                        float al = s.alpha * s.power[i] * fade * Mathf.Max(Mathf.Clamp01(above / 0.3f), 1f - a / 0.22f) * (1f - torn * r * r);
                        int n = i * (Rows + 1) + j; s.v[n] = p; s.c[n] = Lin(Color.Lerp(White, Pale, r * 0.8f) * lit, al);
                        min = Vector3.Min(min, p); max = Vector3.Max(max, p);
                    }
                }
                Push(s.mesh, s.v, s.c, min, max); if (!s.go.activeSelf) s.go.SetActive(true);
            }
        }

        // ------------------------------------------------------------------ rings and slicks on the sea

        const int Seg = 40, Band = 4;
        class Disc { public GameObject go; public MeshRenderer render; public Mesh mesh; public readonly Vector3[] v = new Vector3[(Seg + 1) * (Band + 1)]; public readonly Color32[] c = new Color32[(Seg + 1) * (Band + 1)]; public Vector3 at, axis; public float t, life, r0, r1, w0, w1, bump, alpha, stretch; public bool on, slick; }
        readonly Disc[] discs = new Disc[8];

        Disc Ring(Vector3 at, Vector3 axis, float r0, float r1, float w0, float w1, float bump, float alpha, float life, float stretch)
        {
            Disc d = discs[0]; foreach (var x in discs) { if (!x.on) { d = x; break; } if (x.t / x.life > d.t / d.life) d = x; }
            d.at = at; d.axis = axis; d.r0 = r0; d.r1 = r1; d.w0 = w0; d.w1 = w1; d.bump = bump; d.alpha = alpha; d.life = life; d.stretch = stretch; d.t = 0f; d.on = true; d.slick = false; d.render.sharedMaterial = stripMat; return d;
        }

        void RunDiscs(float dt)
        {
            foreach (var d in discs)
            {
                if (!d.on) continue;
                d.t += dt; if (d.t >= d.life) { d.on = false; d.go.SetActive(false); continue; }
                float q = d.t / d.life, e = 1f - (1f - q) * (1f - q), r = Mathf.Lerp(d.r0, d.r1, e), w = Mathf.Lerp(d.w0, d.w1, e), al = d.alpha * Mathf.Clamp01(q * 12f) * (1f - S(0.35f, 1f, q)), bump = d.bump * (1f - q) * (1f - q), stretch = d.stretch * (1f - 0.6f * e);
                for (int i = 0; i <= Seg; i++)
                {
                    Vector3 o = Round(i / (float)Seg), far = o + d.axis * (Vector3.Dot(o, d.axis) * stretch);
                    for (int j = 0; j <= Band; j++)
                    {
                        float x = j / (float)Band; Vector3 p = d.slick ? d.at + far * (r * x) : d.at + far * r + o * ((x - 0.5f) * w);
                        p.y = Sea(p.x, p.z) + Lift + (d.slick ? 0f : bump * Mathf.Sin(x * Mathf.PI));
                        int n = i * (Band + 1) + j; d.v[n] = p; d.c[n] = d.slick ? Lin(Palette.WaterLight * 0.94f, al * (j == Band ? 0f : j == Band - 1 ? 0.75f : 1f)) : Lin(White, al);
                    }
                }
                float reach = r * (1f + stretch) + w; Push(d.mesh, d.v, d.c, d.at - new Vector3(reach, 3f, reach), d.at + new Vector3(reach, 3f, reach)); if (!d.go.activeSelf) d.go.SetActive(true);
            }
        }

        // ------------------------------------------------------------------ the wake

        const int Marks = 48, Across = 4, Arm = 12;
        const float TrailLife = 5f, Step = 1f;
        struct Mark { public Vector3 p, side; public float narrow, wide, power, born, along; }
        readonly Mark[] marks = new Mark[Marks]; int markCount; bool trailing;
        Vector3 wBow, wDir = Vector3.forward; float wSpeed, wWidth = 1f, wShown = 1f, bowPower, owedDrops, owedFoam, owedMist; int wFrame = -100;
        GameObject trailGo, bowGo; Mesh trailMesh, bowMesh;
        readonly Vector3[] trailV = new Vector3[(Marks + 1) * (Across + 1)], bowV = new Vector3[2 * (Arm + 1) * 4];
        readonly Color32[] trailC = new Color32[(Marks + 1) * (Across + 1)], bowC = new Color32[2 * (Arm + 1) * 4];
        readonly Vector2[] trailUv = new Vector2[(Marks + 1) * (Across + 1)], bowUv = new Vector2[2 * (Arm + 1) * 4];

        void AddMark(Mark m)
        {
            if (markCount == Marks) { System.Array.Copy(marks, 1, marks, 0, Marks - 1); markCount--; }
            marks[markCount++] = m;
        }

        void RunWake(float dt)
        {
            bool called = Time.frameCount - wFrame <= 1; float power = called ? S(0.6f, 5.5f, wSpeed) * wShown : 0f;
            bowPower = Mathf.Lerp(bowPower, power, 1f - Mathf.Exp(-(called ? 5f : 3f) * dt));
            Vector3 side = Vector3.Cross(Vector3.up, wDir);
            var live = new Mark { p = wBow, side = side, narrow = wWidth * 0.36f, wide = wWidth * 0.8f, power = bowPower, born = Time.time };

            // the trail: marks dropped on the water every metre, the newest one still under her nose
            if (called)
            {
                bool jump = trailing && markCount > 0 && Flat(wBow - marks[markCount - 1].p).sqrMagnitude > 25f;
                if (jump) { marks[markCount - 1].power = 0f; trailing = false; }
                if (!trailing) { live.along = markCount > 0 ? marks[markCount - 1].along : 0f; var m = live; m.power = 0f; AddMark(m); trailing = true; }
                float gone = Flat(wBow - marks[markCount - 1].p).magnitude; live.along = marks[markCount - 1].along + gone;
                if (gone > Step) AddMark(live);
            }
            else if (trailing) { trailing = false; if (markCount > 0) { live.along = marks[markCount - 1].along + Flat(wBow - marks[markCount - 1].p).magnitude; live.power = 0f; AddMark(live); } }
            int dead = 0; while (dead < markCount - (trailing ? 1 : 0) && Time.time - marks[dead].born > TrailLife) dead++;
            if (dead > 0) { System.Array.Copy(marks, dead, marks, 0, markCount - dead); markCount -= dead; }

            if (markCount > 1 || trailing)
            {
                Vector3 min = wBow, max = wBow;
                for (int i = 0; i <= Marks; i++)
                {
                    var m = i < markCount ? marks[i] : trailing ? live : marks[markCount - 1];
                    float age = Time.time - m.born, half = Mathf.Lerp(m.narrow, m.wide, 1f - Mathf.Exp(-0.9f * age)) + 0.12f * age, left = Mathf.Clamp01(1f - age / TrailLife), al = 0.85f * m.power * left * Mathf.Sqrt(left);
                    for (int j = 0; j <= Across; j++)
                    {
                        float x = j / (float)Across; Vector3 p = m.p + m.side * ((x * 2f - 1f) * half); p.y = Sea(p.x, p.z) + Lift; int n = i * (Across + 1) + j;
                        trailV[n] = p; trailC[n] = Lin(White, al); trailUv[n] = new Vector2(x, m.along / 3.5f); min = Vector3.Min(min, p); max = Vector3.Max(max, p);
                    }
                }
                trailMesh.SetUVs(0, trailUv); Push(trailMesh, trailV, trailC, min, max); if (!trailGo.activeSelf) trailGo.SetActive(true);
            }
            else { markCount = 0; if (trailGo.activeSelf) trailGo.SetActive(false); }

            // the bow wave: a ridge of water folded back from both sides of her head
            if (bowPower > 0.02f)
            {
                float len = 2f + 3.6f * bowPower, thick = (0.5f + 0.6f * bowPower) * Mathf.Sqrt(wWidth / 3f), high = 0.8f * bowPower * wWidth / 3f; Vector3 min = wBow, max = wBow;
                for (int h = 0; h < 2; h++)
                for (int i = 0; i <= Arm; i++)
                {
                    float s = i / (float)Arm, sign = h * 2f - 1f; Vector3 line = BowLine(s, len, side, sign); float lift = high * S(0f, 0.1f, s) * Mathf.Pow(1f - s, 1.2f), al = bowPower * Mathf.Min(1f, (1f - s) * 1.8f);
                    for (int j = 0; j < 4; j++)
                    {
                        float off = j == 0 ? -0.7f : j == 1 ? -0.15f : j == 2 ? 0.35f : 1f, y = j == 1 ? 1f : j == 2 ? 0.75f : 0f; Vector3 p = line + side * (sign * off * thick * (0.5f + s)); p.y = Sea(p.x, p.z) + Lift + lift * y;
                        int n = (h * (Arm + 1) + i) * 4 + j; bowV[n] = p; bowC[n] = Lin(White, al); bowUv[n] = new Vector2(s * 1.4f - Mathf.Repeat(Time.time * 0.9f, 1f), j / 3f); min = Vector3.Min(min, p); max = Vector3.Max(max, p);
                    }
                }
                bowMesh.SetUVs(0, bowUv); Push(bowMesh, bowV, bowC, min, max); if (!bowGo.activeSelf) bowGo.SetActive(true);

                if (called)
                {
                    float hard = bowPower * bowPower; owedDrops += hard * 60f * dt; owedFoam += bowPower * 13f * dt; owedMist += hard * 6f * dt;
                    while (owedDrops >= 1f)
                    {
                        owedDrops -= 1f; if (drops.particleCount > MaxDrops * 0.75f) continue;
                        float sign = Random.value < 0.5f ? -1f : 1f, s = Random.value * Random.value * 0.6f; Vector3 p = BowLine(s, len, side, sign); p.y = Sea(p.x, p.z) + high * (1f - s);
                        Drop(p, wDir * (wSpeed * Random.Range(0.3f, 0.7f)) + side * (sign * Random.Range(0.8f, 2.8f)) + Vector3.up * (Random.Range(1f, 3.6f) * bowPower), Random.Range(0.06f, 0.2f));
                    }
                    while (owedFoam >= 1f)
                    {
                        // left on the water along her flanks, where it draws out into streaks as she passes
                        owedFoam -= 1f; if (foam.particleCount > MaxFoam * 0.8f) continue;
                        float sign = Random.value < 0.5f ? -1f : 1f; Foam(wBow - wDir * Random.Range(0.3f, 5f) + side * (sign * wWidth * Random.Range(0.42f, 0.62f)), side * (sign * 0.5f) + wDir * (wSpeed * 0.15f), Random.Range(0.45f, 1f), Random.Range(1.6f, 3f), 0.75f * bowPower);
                    }
                    while (owedMist >= 1f) { owedMist -= 1f; float sign = Random.value < 0.5f ? -1f : 1f; Vector3 p = BowLine(Random.value * 0.4f, len, side, sign); p.y = Sea(p.x, p.z) + 0.25f; Puff(p, wDir * wSpeed + side * (sign * 2f) + Vector3.up * 1.5f, Random.Range(0.5f, 0.9f), Random.Range(0.6f, 1.1f), 0.45f); }
                }
            }
            else if (bowGo.activeSelf) bowGo.SetActive(false);
        }

        Vector3 BowLine(float s, float len, Vector3 side, float sign) => wBow + wDir * (0.35f - s * len) + side * (sign * (wWidth * 0.46f * Mathf.Sqrt(Mathf.Min(1f, s * 3f)) + 0.36f * s * len));

        // ------------------------------------------------------------------ the dome over her

        const int DomeSeg = 28, DomeRow = 8;
        GameObject domeGo; Mesh domeMesh; Vector3 bAt; float bWant, bRadius = 1f, bNow, owedRim, pour; int bFrame = -100;
        readonly Vector3[] domeV = new Vector3[(DomeSeg + 1) * (DomeRow + 1)]; readonly Color32[] domeC = new Color32[(DomeSeg + 1) * (DomeRow + 1)]; readonly Vector2[] domeUv = new Vector2[(DomeSeg + 1) * (DomeRow + 1)];

        void RunDome(float dt)
        {
            bool called = Time.frameCount - bFrame <= 1; bNow = Mathf.Lerp(bNow, called ? bWant : 0f, 1f - Mathf.Exp(-(called ? 11f : 4.5f) * dt));
            if (bNow < 0.03f) { if (domeGo.activeSelf) domeGo.SetActive(false); return; }
            float flow = Mathf.Repeat(Time.time * 0.55f, 1f), show = Mathf.Clamp01(bNow / 0.35f);
            for (int i = 0; i <= DomeSeg; i++)
            {
                Vector3 o = Round(i / (float)DomeSeg);
                for (int j = 0; j <= DomeRow; j++)
                {
                    float r = j / (float)DomeRow, f = 1f - r * r; Vector3 p = bAt + o * (r * bRadius); p.y = Sea(p.x, p.z) + Lift + bNow * f * f;
                    float slope = 4f * bNow * r * f / bRadius, lit = 0.9f + 0.1f * Vector3.Dot(new Vector3(o.x * slope, 1f, o.z * slope).normalized, toSun);
                    int n = i * (DomeRow + 1) + j; domeV[n] = p; domeC[n] = Lin(Color.Lerp(Palette.WaterLight, White, S(0.35f, 0.9f, r)) * lit, show * 0.8f * (1f - S(0.72f, 1f, r))); domeUv[n] = new Vector2(i * 3f / DomeSeg, r * 1.1f - flow);
                }
            }
            Vector3 b = new Vector3(bRadius, bNow + 2f, bRadius); domeMesh.SetUVs(0, domeUv); Push(domeMesh, domeV, domeC, bAt - b, bAt + b); if (!domeGo.activeSelf) domeGo.SetActive(true);
            owedRim += Mathf.Min(1.5f, bNow) * 24f * dt;
            while (owedRim >= 1f)
            {
                owedRim -= 1f; if (foam.particleCount > MaxFoam * 0.8f) continue;
                Vector3 o = Round(Random.value); Foam(bAt + o * (bRadius * Random.Range(0.8f, 1f)), o * Random.Range(0.8f, 2f), Random.Range(0.5f, 1.1f), Random.Range(1.2f, 2.2f), 0.8f);
            }
        }

        // ------------------------------------------------------------------ every frame

        void LateUpdate()
        {
            if (!ready) return;
            float dt = Mathf.Min(Time.deltaTime, 0.05f); FreshSea(); Light();
            RunLater(dt); RunBlows(dt); RunSheets(dt); RunDiscs(dt); RunWake(dt); RunDome(dt);
            if (dt <= 0f) return;

            int n = drops.GetParticles(buf); float top = Waves.Amplitude * 2.1f + Waves.Swell + 0.1f; bool any = false;
            for (int i = 0; i < n; i++)
            {
                Vector3 p = buf[i].position; if (p.y > top || buf[i].velocity.y > 0f) continue;
                float y = Sea(p.x, p.z); if (p.y > y) continue;
                float s = buf[i].startSize; buf[i].remainingLifetime = 0f; any = true;
                if (Random.value < (s > 0.16f ? 0.4f : 0.1f)) rings.Emit(new ParticleSystem.EmitParams { position = new Vector3(p.x, y + Lift, p.z), velocity = Vector3.zero, startSize = 0.35f + s * 2.6f, startLifetime = Random.Range(0.5f, 0.9f), startColor = White }, 1);
            }
            if (any) drops.SetParticles(buf, n);

            n = puffs.GetParticles(buf); float keep = Mathf.Exp(-Drag * dt); Vector3 drift = wind + Vector3.down * 0.12f;
            for (int i = 0; i < n; i++) { buf[i].velocity = drift + (buf[i].velocity - drift) * keep; Vector3 p = buf[i].position; if (p.y < top + 0.3f) { p.y = Mathf.Max(p.y, Sea(p.x, p.z) + 0.15f); buf[i].position = p; } }
            if (n > 0) puffs.SetParticles(buf, n);

            n = foam.GetParticles(buf); keep = Mathf.Exp(-1.1f * dt);
            for (int i = 0; i < n; i++) { buf[i].velocity *= keep; Vector3 p = buf[i].position; p.y = Sea(p.x, p.z) + Lift; buf[i].position = p; }
            if (n > 0) foam.SetParticles(buf, n);

            n = rings.GetParticles(buf);
            for (int i = 0; i < n; i++) { Vector3 p = buf[i].position; p.y = Sea(p.x, p.z) + Lift; buf[i].position = p; }
            if (n > 0) rings.SetParticles(buf, n);
        }

        /// Spray is not lit by anything, so it takes the light of the hour from here: white by day, blue at night.
        void Light()
        {
            var w = Weather.I; Vector2 wd = w != null ? w.WindDir : new Vector2(0.8f, 0.6f); wind = new Vector3(wd.x, 0f, wd.y) * Mathf.Min(1.6f, (w != null ? w.WindNow : 0.3f) * 1.4f);
            var dc = DayCycle.I; Color c = Color.white;
            if (dc != null && dc.sun != null)
            {
                c = RenderSettings.ambientSkyColor * 0.55f + dc.sun.color * (dc.sun.intensity * 0.6f); toSun = -dc.sun.transform.forward;
                c = new Color(Mathf.Clamp(c.r, 0.3f, 1f), Mathf.Clamp(c.g, 0.34f, 1f), Mathf.Clamp(c.b, 0.42f, 1f), 1f);
            }
            if (Mathf.Abs(c.r - tint.r) + Mathf.Abs(c.g - tint.g) + Mathf.Abs(c.b - tint.b) < 0.01f) return;
            tint = c; Tint(dropMat); Tint(puffMat); Tint(foamMat); Tint(ringMat); Tint(stripMat); Tint(wakeMat); Tint(sheetMat); Tint(flowMat); Tint(plainMat);
        }
        void Tint(Material m) => m.SetColor(BaseColor, tint);
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor"), BaseMap = Shader.PropertyToID("_BaseMap");

        // ------------------------------------------------------------------ single particles

        static float DropSize(float size) { float r = Random.value; return Mathf.Lerp(0.07f, 0.36f, r * r * r) * Mathf.Sqrt(size); }

        void Drop(Vector3 p, Vector3 v, float s)
        {
            // it lives until it is back at the sea, and a moment more in case the sea has dropped away
            float above = Mathf.Max(0f, p.y - Sea(p.x, p.z)), life = (v.y + Mathf.Sqrt(v.y * v.y + 2f * G * above)) / G + 0.15f;
            drops.Emit(new ParticleSystem.EmitParams { position = p, velocity = v, startSize = s, startLifetime = Mathf.Clamp(life, 0.2f, 4f), startColor = Color.Lerp(Color.white, Pale, Random.value) }, 1);
        }
        void Puff(Vector3 p, Vector3 v, float s, float life, float alpha) => puffs.Emit(new ParticleSystem.EmitParams { position = p, velocity = v, startSize = s, startLifetime = life, rotation = Random.Range(-25f, 25f), startColor = new Color(1f, 1f, 1f, alpha) }, 1);
        void Foam(Vector3 p, Vector3 v, float s, float life, float alpha) { p.y = Sea(p.x, p.z) + Lift; v.y = 0f; foam.Emit(new ParticleSystem.EmitParams { position = p, velocity = v, startSize = s, startLifetime = life, rotation = Random.Range(0f, 360f), startColor = new Color(1f, 1f, 1f, alpha) }, 1); }

        /// Foam lying about in an oval: big pieces in the middle, small ones that go first at the rim.
        void Patches(Vector3 p, Vector3 dir, int n, float along, float across, float drift, float short_, float long_, float size)
        {
            Vector3 side = Vector3.Cross(Vector3.up, dir);
            for (int i = 0; i < n; i++)
            {
                float a = Random.value * Mathf.PI * 2f, r = Mathf.Sqrt(Random.value); Vector3 o = dir * (Mathf.Cos(a) * r * along) + side * (Mathf.Sin(a) * r * across);
                Foam(p + o, o * (drift * 0.5f), Mathf.Lerp(2.3f, 0.7f, r) * Random.Range(0.75f, 1.25f) * size, Random.Range(short_, long_) * (1.05f - 0.3f * r), 0.9f);
            }
        }

        // ------------------------------------------------------------------ the height of the sea, asked for often

        const int GridN = 48; const float Cell = 2f;
        readonly float[] seaH = new float[GridN * GridN]; readonly int[] seaAt = new int[GridN * GridN];
        Vector3 focus; float gridX, gridZ, Lift = 0.05f; int gridFrame = -1, gridStamp;

        void Focus(Vector3 p) { focus = p; if (gridFrame != Time.frameCount || Mathf.Abs(p.x - gridX - GridN) > 30f || Mathf.Abs(p.z - gridZ - GridN) > 30f) { gridFrame = -1; FreshSea(); } }
        void FreshSea()
        {
            if (gridFrame == Time.frameCount) return;
            gridFrame = Time.frameCount; gridStamp++; gridX = (Mathf.Floor(focus.x / Cell) - GridN / 2) * Cell; gridZ = (Mathf.Floor(focus.z / Cell) - GridN / 2) * Cell; Lift = 0.05f + 0.04f * Waves.Swell;
        }
        float Sea(float x, float z)
        {
            float u = (x - gridX) / Cell, w = (z - gridZ) / Cell; int i = Mathf.FloorToInt(u), k = Mathf.FloorToInt(w);
            if (i < 0 || k < 0 || i > GridN - 2 || k > GridN - 2) return Waves.Height(x, z);
            u -= i; w -= k; return Mathf.Lerp(Mathf.Lerp(Knot(i, k), Knot(i + 1, k), u), Mathf.Lerp(Knot(i, k + 1), Knot(i + 1, k + 1), u), w);
        }
        float Knot(int i, int k) { int n = k * GridN + i; if (seaAt[n] != gridStamp) { seaAt[n] = gridStamp; seaH[n] = Waves.Height(gridX + i * Cell, gridZ + k * Cell); } return seaH[n]; }

        // ------------------------------------------------------------------ small sums

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }
        static Vector3 Round(float turn) { float a = turn * Mathf.PI * 2f; return new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); }
        static float S(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * (3f - 2f * x); }
        /// How much harder than the rest this column of a sheet is thrown; meets itself after a whole turn.
        static float Rag(int i, float seed) => 0.86f + 0.2f * Noise(i * 5f / Cols, seed, 5, 64) + 0.07f * Noise(i * 11f / Cols, seed + 9.5f, 11, 64);
        /// Mesh colours reach the shader as they are, so they are made linear here.
        static Color32 Lin(Color c, float a) { if (linear) c = c.linear; c.a = Mathf.Clamp01(a); return c; }
        static bool linear;
        static void Push(Mesh m, Vector3[] v, Color32[] c, Vector3 min, Vector3 max) { m.SetVertices(v); m.SetColors(c); var b = new Bounds(); b.SetMinMax(min - Vector3.one, max + Vector3.one); m.bounds = b; }

        // ------------------------------------------------------------------ building it once

        bool Ready()
        {
            if (ready) return true;
            var lib = FxLibrary.I; if (lib == null || lib.particleMaterial == null) return false;
            linear = QualitySettings.activeColorSpace == ColorSpace.Linear; Paint();
            root = new GameObject("WhaleFx").transform; buf = new ParticleSystem.Particle[MaxDrops];
            Material Mat(Texture t, int queue) { var m = new Material(lib.particleMaterial) { renderQueue = queue }; if (t != null) m.SetTexture(BaseMap, t); m.SetFloat("_Cull", 0f); return m; }
            plainMat = Mat(Texture2D.whiteTexture, 3000); wakeMat = Mat(wakeTex, 3001); foamMat = Mat(foamTex, 3002); stripMat = Mat(stripTex, 3003); ringMat = Mat(lib.ringMaterial != null ? lib.ringMaterial.GetTexture(BaseMap) : null, 3004);
            flowMat = Mat(flowTex, 3005); sheetMat = Mat(sheetTex, 3006); puffMat = Mat(puffTex, 3007); dropMat = Mat(dropTex, 3008);

            drops = Pool("Drops", dropMat, MaxDrops, out var r); r.renderMode = ParticleSystemRenderMode.Stretch; r.lengthScale = 1f; r.velocityScale = 0.014f; r.cameraVelocityScale = 0f;
            var main = drops.main; main.gravityModifier = G / Mathf.Max(0.01f, Physics.gravity.magnitude);
            Fade(drops, 1f, 0f, 0.82f); Grow(drops, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.8f, 1f), new Keyframe(1f, 0.55f)));
            puffs = Pool("Mist", puffMat, MaxPuffs, out r); r.renderMode = ParticleSystemRenderMode.Billboard; r.flip = new Vector3(0.5f, 0f, 0f); r.maxParticleSize = 0.6f; r.sortMode = ParticleSystemSortMode.Distance;
            Fade(puffs, 1f, 0.05f, 0.35f); Grow(puffs, new AnimationCurve(new Keyframe(0f, 0.18f, 0f, 3.6f), new Keyframe(0.3f, 0.8f, 0.9f, 0.9f), new Keyframe(1f, 1.2f, 0.2f, 0f)));
            foam = Pool("Foam", foamMat, MaxFoam, out r); r.renderMode = ParticleSystemRenderMode.HorizontalBillboard; r.maxParticleSize = 5f;
            Fade(foam, 1f, 0.06f, 0.5f); Grow(foam, new AnimationCurve(new Keyframe(0f, 0.4f, 0f, 3f), new Keyframe(0.25f, 0.85f, 0.6f, 0.6f), new Keyframe(1f, 1.1f, 0.2f, 0f)));
            rings = Pool("Rings", ringMat, MaxRings, out r); r.renderMode = ParticleSystemRenderMode.HorizontalBillboard; r.maxParticleSize = 5f;
            Fade(rings, 0.8f, 0f, 0.1f); Grow(rings, AnimationCurve.EaseInOut(0f, 0.2f, 1f, 1f));

            var uv = new Vector2[(Cols + 1) * (Rows + 1)]; for (int i = 0; i <= Cols; i++) for (int j = 0; j <= Rows; j++) uv[i * (Rows + 1) + j] = new Vector2(i * 2f / Cols, j / (float)Rows);
            for (int i = 0; i < sheets.Length; i++) { var s = sheets[i] = new Sheet(); s.go = Part("Sheet", sheetMat, out s.mesh, out _); Weave(s.mesh, Cols, Rows, 1, uv); }
            uv = new Vector2[(Seg + 1) * (Band + 1)]; for (int i = 0; i <= Seg; i++) for (int j = 0; j <= Band; j++) uv[i * (Band + 1) + j] = new Vector2(i * 4f / Seg, j / (float)Band);
            for (int i = 0; i < discs.Length; i++) { var d = discs[i] = new Disc(); d.go = Part("Ring", stripMat, out d.mesh, out d.render); Weave(d.mesh, Seg, Band, 1, uv); }
            trailGo = Part("Trail", wakeMat, out trailMesh, out _); Weave(trailMesh, Marks, Across, 1, trailUv);
            bowGo = Part("BowWave", stripMat, out bowMesh, out _); Weave(bowMesh, Arm, 3, 2, bowUv);
            domeGo = Part("Dome", flowMat, out domeMesh, out _); Weave(domeMesh, DomeSeg, DomeRow, 1, domeUv);
            return ready = true;
        }

        ParticleSystem Pool(string name, Material mat, int max, out ParticleSystemRenderer r)
        {
            var go = new GameObject(name); go.layer = gameObject.layer; go.transform.SetParent(root, false); var ps = go.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main; main.playOnAwake = false; main.loop = true; main.simulationSpace = ParticleSystemSimulationSpace.World; main.maxParticles = max; main.startSpeed = 0f; main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            var em = ps.emission; em.rateOverTime = 0f; var shape = ps.shape; shape.enabled = false;
            r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; ps.Play(); return ps;
        }
        static void Fade(ParticleSystem ps, float alpha, float full, float until)
        {
            var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                full > 0f ? new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(alpha, full), new GradientAlphaKey(alpha, until), new GradientAlphaKey(0f, 1f) } : new[] { new GradientAlphaKey(alpha, 0f), new GradientAlphaKey(alpha, until), new GradientAlphaKey(0f, 1f) });
            var col = ps.colorOverLifetime; col.enabled = true; col.color = new ParticleSystem.MinMaxGradient(g);
        }
        static void Grow(ParticleSystem ps, AnimationCurve c) { var s = ps.sizeOverLifetime; s.enabled = true; s.size = new ParticleSystem.MinMaxCurve(1f, c); }

        GameObject Part(string name, Material mat, out Mesh mesh, out MeshRenderer r)
        {
            var go = new GameObject(name); go.layer = gameObject.layer; go.transform.SetParent(root, false); mesh = new Mesh { name = name }; mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh = mesh; r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; go.SetActive(false); return go;
        }
        /// `pieces` separate cloths of cols x rows squares, column by column.
        static void Weave(Mesh m, int cols, int rows, int pieces, Vector2[] uv)
        {
            int w = rows + 1; var normals = new Vector3[uv.Length]; for (int i = 0; i < normals.Length; i++) normals[i] = Vector3.up;
            var tri = new int[pieces * cols * rows * 6]; int n = 0;
            for (int p = 0; p < pieces; p++) for (int i = 0; i < cols; i++) for (int j = 0; j < rows; j++)
            {
                int a = (p * (cols + 1) + i) * w + j, b = a + w; tri[n++] = a; tri[n++] = a + 1; tri[n++] = b; tri[n++] = b; tri[n++] = a + 1; tri[n++] = b + 1;
            }
            m.SetVertices(new Vector3[uv.Length]); m.SetNormals(normals); m.SetUVs(0, uv); m.SetTriangles(tri, 0, false);
        }

        void OnEnable() { if (root == null) return; root.gameObject.SetActive(true); drops.Play(); puffs.Play(); foam.Play(); rings.Play(); }
        void OnDisable() { if (root != null) root.gameObject.SetActive(false); }
        void OnDestroy()
        {
            if (!ready) return;
            foreach (var s in sheets) Destroy(s.mesh); foreach (var d in discs) Destroy(d.mesh); Destroy(trailMesh); Destroy(bowMesh); Destroy(domeMesh);
            Destroy(dropMat); Destroy(puffMat); Destroy(foamMat); Destroy(ringMat); Destroy(stripMat); Destroy(wakeMat); Destroy(sheetMat); Destroy(flowMat); Destroy(plainMat);
            if (root != null) Destroy(root.gameObject);
        }

        // ------------------------------------------------------------------ painted once, kept for every whale

        static Texture2D dropTex, puffTex, foamTex, stripTex, wakeTex, sheetTex, flowTex;
        delegate Color Brush(float u, float v);

        /// Paints the textures ahead of time (they take a few milliseconds), if a loading moment is at hand.
        public static void Paint()
        {
            if (dropTex != null && flowTex != null) return;
            dropTex = Canvas("WhaleDrop", 64, 64, false, false, DropAt); puffTex = Canvas("WhalePuff", 64, 64, false, false, PuffAt); foamTex = Canvas("WhaleFoam", 128, 128, false, false, FoamAt);
            stripTex = Canvas("WhaleStrip", 128, 32, true, false, StripAt); wakeTex = Canvas("WhaleWake", 64, 128, false, true, WakeAt); sheetTex = Canvas("WhaleSheet", 128, 64, true, false, SheetAt); flowTex = Canvas("WhaleFlow", 64, 64, true, true, FlowAt);
        }
        static Texture2D Canvas(string name, int w, int h, bool repeatU, bool repeatV, Brush at)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, true) { name = name, wrapModeU = repeatU ? TextureWrapMode.Repeat : TextureWrapMode.Clamp, wrapModeV = repeatV ? TextureWrapMode.Repeat : TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, anisoLevel = 4 };
            t.SetPixels32(Pixels(w, h, at)); t.Apply(true, true); return t;
        }
        static Color32[] Pixels(int w, int h, Brush at)
        {
            var px = new Color32[w * h]; for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) px[y * w + x] = at((x + 0.5f) / w, (y + 0.5f) / h); return px;
        }
        static Color Ink(float white, float a) { var c = Color.Lerp(new Color(0.62f, 0.86f, 0.96f), new Color(1f, 1f, 1f), white); c.a = Mathf.Clamp01(a); return c; }

        /// A round drop: white, with a pale blue edge.
        static Color DropAt(float u, float v) { float d = Dist(u - 0.5f, v - 0.5f) * 2f; return Ink(1f - S(0.45f, 0.85f, d) * 0.55f, 1f - S(0.76f, 0.97f, d)); }

        /// A bushy little cloud, a shade bluer underneath.
        static Color PuffAt(float u, float v)
        {
            float x = u * 2f - 1f, y = v * 2f - 1f, f = 0f;
            void Ball(float cx, float cy, float r) { float q = Mathf.Max(0f, 1f - ((x - cx) * (x - cx) + (y - cy) * (y - cy)) / (r * r)); f += q * q; }
            Ball(0f, 0f, 0.8f); Ball(-0.4f, -0.2f, 0.55f); Ball(0.46f, -0.12f, 0.5f); Ball(-0.3f, 0.32f, 0.56f); Ball(0.22f, 0.4f, 0.52f); Ball(0.1f, -0.44f, 0.5f); Ball(-0.56f, 0.1f, 0.38f); Ball(0.52f, 0.24f, 0.38f);
            return Ink(0.4f + 0.6f * S(-0.75f, 0.1f, y + 0.25f * Noise(u * 5f, v * 5f, 64, 64)), S(0.04f, 1.6f, f + (Noise(u * 7f + 3f, v * 7f, 64, 64) - 0.5f) * 0.5f * Mathf.Min(1f, f * 4f)));
        }

        /// Sea foam from above: ragged rim, and holes that get bigger toward it.
        static Color FoamAt(float u, float v)
        {
            float d = Dist(u - 0.5f, v - 0.5f) * 2f, b = 1f - d + (Noise(u * 7f, v * 7f, 64, 64) - 0.5f) * 0.6f + (Noise(u * 17f, v * 17f, 64, 64) - 0.5f) * 0.25f, a = S(0.18f, 0.27f, b) * (1f - S(0.84f, 0.97f, d));
            float near = 9f, gx = u * 11f + 1.6f * Noise(u * 6f + 9f, v * 6f, 64, 64), gy = v * 11f + 1.6f * Noise(u * 6f, v * 6f + 9f, 64, 64), big = Mathf.Lerp(0.05f, 0.62f, d); int ix = Mathf.FloorToInt(gx), iy = Mathf.FloorToInt(gy);
            for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++) { int cx = ix + i, cy = iy + j; near = Mathf.Min(near, Dist(cx + 0.1f + 0.8f * Hash(cx, cy) - gx, cy + 0.1f + 0.8f * Hash(cx + 57, cy + 31) - gy) - big * Mathf.Pow(Hash(cx + 13, cy + 71), 1.5f)); }
            return Ink(S(0f, 0.2f, near), a * Mathf.Lerp(0.2f, 1f, S(-0.05f, 0.05f, near)));
        }

        /// A ragged line of foam. u runs along it.
        static Color StripAt(float u, float v)
        {
            float q = 1f - Mathf.Abs(2f * v - 1f), n = Noise(u * 9f, v * 3f, 9, 64) * 0.65f + Noise(u * 22f, v * 6f + 11f, 22, 64) * 0.35f, a = S(0.4f, 0.56f, q * 0.8f + (n - 0.5f) * 1.3f) * S(0f, 0.16f, q);
            return Ink(S(0.45f, 0.8f, q + (n - 0.5f) * 0.6f), a);
        }

        /// What a big body leaves on the water: two foamy borders, streaks and lace between. v runs along it.
        static Color WakeAt(float u, float v)
        {
            float x = Mathf.Abs(2f * u - 1f), n = Noise(u * 5f, v * 6f, 64, 6), fine = Noise(u * 11f + 20f, v * 14f, 64, 14), rim = 1f - S(0.84f, 0.99f, x + (fine - 0.5f) * 0.12f);
            float border = S(0.5f, 0.78f, x) * S(0.28f, 0.46f, n * 0.6f + fine * 0.4f), mix = Noise(u * 12f + 40f, v * 7f, 64, 7) * 0.6f + Noise(u * 21f + 60f, v * 15f, 64, 15) * 0.4f, streak = S(0.5f, 0.62f, mix) * 0.75f, lace = S(0.72f, 0.9f, 1f - Mathf.Abs(2f * fine - 1f)) * 0.3f;
            float a = Mathf.Max(border, Mathf.Max(streak, lace)); return Ink(0.55f + 0.45f * a, a * rim);
        }

        /// Water thrown up: fingers at the lip (v 0), white streaks in pale blue below.
        static Color SheetAt(float u, float v)
        {
            float lip = 0.03f + 0.34f * Mathf.Pow(Noise(u * 10f, 3.5f, 10, 64), 1.6f) + 0.08f * Noise(u * 26f, 7.5f, 26, 64), streak = Noise(u * 18f, v * 2.6f, 18, 64), torn = Noise(u * 12f, v * 5f + 20f, 12, 64);
            float white = Mathf.Max(S(0.38f, 0.6f, streak), 1f - S(0.05f, 0.3f, v - lip)), a = S(lip, lip + 0.07f, v) * Mathf.Lerp(0.8f, 1f, white) * (1f - 0.55f * S(0.68f, 0.78f, torn) * (1f - S(0.4f, 0.8f, v)));
            return Ink(white, a);
        }

        /// Water running down a dome.
        static Color FlowAt(float u, float v) { float s = S(0.54f, 0.7f, Noise(u * 10f, v * 3f, 10, 3) * 0.7f + Noise(u * 20f, v * 6f, 20, 6) * 0.3f); return Ink(s, Mathf.Lerp(0.55f, 1f, s)); }

        static float Dist(float x, float y) => Mathf.Sqrt(x * x + y * y);
        static float Hash(int x, int y) { unchecked { uint h = (uint)(x * 374761393 + y * 668265263); h = (h ^ (h >> 13)) * 1274126177u; return ((h ^ (h >> 16)) & 0xffff) / 65535f; } }
        /// Smooth noise 0..1 that repeats after px and py.
        static float Noise(float x, float y, int px, int py)
        {
            int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y); float fx = x - ix, fy = y - iy; fx = fx * fx * (3f - 2f * fx); fy = fy * fy * (3f - 2f * fy);
            int x0 = (int)Mathf.Repeat(ix, px), x1 = (x0 + 1) % px, y0 = (int)Mathf.Repeat(iy, py), y1 = (y0 + 1) % py;
            return Mathf.Lerp(Mathf.Lerp(Hash(x0, y0), Hash(x1, y0), fx), Mathf.Lerp(Hash(x0, y1), Hash(x1, y1), fx), fy);
        }
    }
}
