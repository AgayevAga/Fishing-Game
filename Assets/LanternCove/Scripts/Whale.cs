using UnityEngine;

namespace LanternCove
{
    /// The old whale of Bubble Isle, ten metres of her. In the fight she rolls along the surface, throws herself out of the
    /// water and comes down like a house (Beast, FishingController.Worm.cs). Under the sea she only swims by (Glide).
    public class Whale : Beast
    {
        public static Whale I { get; private set; }
        public const float Big = 5.2f;
        enum Mode { Swim, Arc, Rise, Hold, Lie, Glide }
        Mode mode = Mode.Swim;
        Transform body, tail, lids;
        Vector3 pos, goal, from, to; float yaw, pitch, roll, t = 1f, time = 1f, high, hold, speed = 3f, ride, beat, blow = 4f, goneT = -1f, wake; bool beached;
        public float Born { get; private set; }
        /// Scenes: she holds quite still and looks at somebody.
        public bool Still { get; set; }

        public override bool Airborne => mode == Mode.Arc && t < 1f;
        public override Vector3 Head => body.position + body.forward * (0.6f * Big);
        public override Vector3 Mouth { get { var m = body.position + body.forward * (0.8f * Big) - body.up * (0.06f * Big); if (mode != Mode.Glide) m.y = Mathf.Max(m.y, 0.06f); return m; } }
        /// The one on the side of `p`, for looking her in the eye.
        public Vector3 EyeOn(Vector3 p) { float s = Vector3.Dot(p - body.position, body.right) >= 0f ? 1f : -1f; return body.TransformPoint(new Vector3(0.33f * s, -0.03f, 0.55f)); }
        /// Straight out from that eye.
        public Vector3 Out(Vector3 p) => body.right * (Vector3.Dot(p - body.position, body.right) >= 0f ? 1f : -1f);
        public Vector3 Hole => body.TransformPoint(new Vector3(0f, 0.36f, 0.45f));
        public Vector3 Facing => Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;

        public static Whale Create(Vector3 at, float facing)
        {
            if (I != null) Destroy(I.gameObject);
            var w = Make(at); w.yaw = facing; I = w; w.Pose(0f); return w;
        }
        /// One that only swims about.
        public static Whale Swimmer(Vector3 at) { var w = Make(at); w.mode = Mode.Glide; w.Pose(0f); return w; }

        static Whale Make(Vector3 at)
        {
            var w = new GameObject("GreatWhale").AddComponent<Whale>(); w.pos = w.goal = at; w.Born = Time.time;
            var lib = FishModels.I; var e = lib != null ? lib.Find("GreatWhale") : null;
            Transform Part(string n, Mesh m, Transform p) { var g = new GameObject(n); g.transform.SetParent(p, false); g.AddComponent<MeshFilter>().sharedMesh = m; if (lib != null) g.AddComponent<MeshRenderer>().sharedMaterials = new[] { lib.skin, lib.outline }; return g.transform; }
            w.body = Part("Body", e?.body, w.transform); w.body.localScale = Vector3.one * Big;
            w.tail = Part("Tail", e?.tail, w.body); w.tail.localPosition = e != null ? e.tailPivot : Vector3.back * 0.66f;
            return w;
        }
        void OnDestroy() { if (I == this) I = null; }

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        /// She needs this much water under her.
        public const float Draught = 3.6f;
        /// How far out from here the sea is deep enough for her, 12 m at the least. Turns `dir` a little when that is nearer.
        public static float Deep(Vector3 from, ref Vector3 dir)
        {
            float best = 99f, cost = 99f; var way = dir;
            for (int i = 0; i < 9; i++)
            {
                var d = Quaternion.Euler(0f, (i % 2 == 0 ? 1 : -1) * ((i + 1) / 2) * 15f, 0f) * dir; float k = 12f;
                while (k < 40f && Island.Height(from.x + d.x * k, from.z + d.z * k) > -Draught) k += 0.5f;
                float c = k + ((i + 1) / 2) * 2.5f; if (c < cost) { cost = c; best = k; way = d; }
            }
            dir = way; return best;
        }

        public override void SwimTo(Vector3 p) => goal = p;
        public void Glide(Vector3 p) { goal = p; mode = Mode.Glide; }
        /// Puts her somewhere, facing something (scenes).
        public void Place(Vector3 at, Vector3 look) { pos = goal = at; pos.y = 0.3f; var d = Flat(look - at); yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; mode = Mode.Lie; beached = Weary = true; Pose(0f); }

        public override void Leap(float seconds, float height, Vector3 land)
        {
            from = pos; to = land; to.y = -2.6f; high = height + 2.6f; t = 0f; time = seconds; mode = Mode.Arc; Burst(from, 2.6f);
            AudioHub.Play(AudioHub.Whoosh, 0.9f, 0.45f); AudioHub.Play(AudioHub.Splash, 1f, 0.45f); PlayerController.Shake(0.4f);
        }
        public override void Rise(Vector3 at, float seconds) { from = Flat(at) + Vector3.down * 7f; to = Flat(at) + Vector3.up * 1.2f; pos = from; var pc = PlayerController.I; if (pc != null) { var d = Flat(pc.transform.position - at); yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; } t = 0f; time = 1.5f; hold = seconds; mode = Mode.Rise; }
        public override void Beach(Vector3 at) { goal = at; beached = Weary = true; Depth = 0f; Stage = 0; }
        public override void Sink()
        {
            if (goneT >= 0f) return;
            goneT = 0f; Watched = Weary = beached = Spout = Still = false; Stage = 0; Depth = 1f; mode = Mode.Swim;
            var pc = PlayerController.I; var away = pc != null ? Flat(pos - pc.transform.position).normalized : Vector3.forward; goal = pos + away * 70f;
        }

        void Burst(Vector3 p, float k) { p.y = 0f; for (int i = 0; i < 9; i++) { float a = i * Mathf.PI * 2f / 9f; FxLibrary.Splash(p + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 2f, k); } }

        /// She breathes out: water, and a handful of bubbles.
        public void Breathe(int bubbles = 5)
        {
            FxLibrary.Water(Hole, 16); AudioHub.Play(AudioHub.Whoosh, 0.7f, 0.6f); AudioHub.Play(AudioHub.Splash, 0.35f, 1.5f);
            for (int i = 0; i < bubbles; i++) FloatBubble.Make(Hole + Random.insideUnitSphere * 0.5f, new Vector3(Random.Range(-1.4f, 1.4f), Random.Range(1.6f, 3.4f), Random.Range(-1.4f, 1.4f)), Random.Range(0.14f, 0.5f), Random.Range(3f, 7f));
        }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f); if (dt <= 0f) return;
            var pc = PlayerController.I; var you = pc != null ? pc.transform.position : pos; float wantPitch = 0f, wantRoll = 0f, wag = 1.6f;
            if (goneT >= 0f && (goneT += dt) > 6f) { Destroy(gameObject); return; }
            switch (mode)
            {
                case Mode.Glide:
                {
                    var d = goal - pos; pos = goal; if (d.sqrMagnitude > 1e-6f) { yaw = Mathf.LerpAngle(yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 1f - Mathf.Exp(-3f * dt)); wantPitch = -Mathf.Atan2(d.y, Flat(d).magnitude) * Mathf.Rad2Deg; }
                    wantRoll = Mathf.Sin(Time.time * 0.4f) * 6f; wag = 1.9f; break;
                }
                case Mode.Arc:
                {
                    t = Mathf.Min(1f, t + dt / time); var was = pos; pos = Vector3.Lerp(from, to, t); pos.y += high * 4f * t * (1f - t);
                    var d = pos - was; if (Flat(d).sqrMagnitude > 1e-5f) yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; wantPitch = pitch = -Mathf.Atan2(d.y, Mathf.Max(0.01f, Flat(d).magnitude)) * Mathf.Rad2Deg * 0.85f; roll = Mathf.Lerp(0f, 70f, Mathf.Sin(t * Mathf.PI)); wantRoll = roll;
                    if (t >= 1f) { mode = Mode.Swim; ride = 0f; speed = 7f; Burst(to, 3.4f); FxLibrary.Water(Flat(to), 40); AudioHub.Play(AudioHub.Thud, 1f, 0.4f); AudioHub.Play(AudioHub.Splash, 1f, 0.42f); PlayerController.Shake(0.75f); }
                    break;
                }
                case Mode.Rise:
                {
                    bool under = pos.y < -1f; t = Mathf.Min(1f, t + dt / time); pos = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t)); wantPitch = pitch = -68f;
                    if (under && pos.y >= -1f) { Burst(pos, 2.8f); AudioHub.Play(AudioHub.Splash, 1f, 0.45f); PlayerController.Shake(0.5f); }
                    if (t >= 1f) mode = Mode.Hold; break;
                }
                case Mode.Hold:
                    wantPitch = -68f + Mathf.Sin(Time.time * 1.3f) * 3f; pos.y = to.y + Mathf.Sin(Time.time * 1.1f) * 0.2f; { var d = Flat(you - pos); yaw = Mathf.LerpAngle(yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 1f - Mathf.Exp(-2f * dt)); }
                    if ((hold -= dt) <= 0f) { var side = Vector3.Cross(Vector3.up, Flat(you - pos).normalized); Leap(1.3f, 0.6f, pos + side * 7f - Flat(you - pos).normalized * 3f); }
                    break;
                default:
                    if (Weary)
                    {
                        // worn out, floating: she comes in nose first and has a look at who did that
                        mode = Mode.Lie; var g = Flat(goal); var away = beached && Still ? -Facing : Flat(pos - you).normalized; g += away * (0.72f * Big);
                        if (!Still) { var m = Vector3.MoveTowards(Flat(pos), g, dt * 3.6f); pos = new Vector3(m.x, pos.y, m.z); var d = Flat(you - pos); yaw = Mathf.LerpAngle(yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 1f - Mathf.Exp(-1.8f * dt)); }
                        pos.y = Mathf.Lerp(pos.y, 0.5f + Mathf.Sin(Time.time * 1.1f) * 0.12f, 1f - Mathf.Exp(-2.5f * dt)); wantRoll = Mathf.Sin(Time.time * 0.7f) * 4f; wag = 0.7f; break;
                    }
                    mode = Mode.Swim;
                    {
                        var d = Flat(goal - pos); float far = d.magnitude, want = goneT >= 0f ? 10f : Mathf.Lerp(2.4f, 9f, Mathf.InverseLerp(1.5f, 6f, far)); speed = Mathf.MoveTowards(speed, want, dt * 9f);
                        if (far > 0.6f) yaw = Mathf.MoveTowardsAngle(yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, dt * Mathf.Lerp(80f, 170f, Mathf.InverseLerp(3f, 9f, speed)));
                        float go = speed * dt; ride += go; var p = pos + Facing * go; float s = ride * Mathf.PI * 2f / 15f;
                        float y = -1.35f + 0.75f * Mathf.Sin(s) - Depth * 4f; pos = new Vector3(p.x, Mathf.Lerp(pos.y, y, 1f - Mathf.Exp(-3f * dt)), p.z); wantPitch = -Mathf.Cos(s) * 13f + Depth * 22f; wag = 2.4f + speed * 0.25f;
                        if ((wake -= dt) < 0f && pos.y > -2.4f) { wake = 0.12f; FxLibrary.Splash(Flat(Head) + Vector3.Cross(Vector3.up, Facing) * Random.Range(-1.3f, 1.3f), 0.5f); }
                    }
                    break;
            }
            pitch = Mathf.LerpAngle(pitch, wantPitch, 1f - Mathf.Exp(-3f * dt)); roll = Mathf.Lerp(roll, wantRoll, 1f - Mathf.Exp(-3f * dt)); beat += dt * wag;
            Pose(dt);
            if (mode != Mode.Glide && mode != Mode.Arc && Hole.y > 0f && !Still && (blow -= dt) < 0f) { blow = Weary ? Random.Range(3f, 5f) : Stage == 2 ? Random.Range(1.2f, 2.2f) : Random.Range(3f, 6f); Breathe(Stage == 2 ? 9 : 4); }
            if (Spout) { FxLibrary.Water(Hole, 7); }
            if (Watched && pc != null) pc.EaseLook(new Vector3(pos.x, Mathf.Max(pos.y, 0.8f), pos.z), 5f);
        }

        void Pose(float dt)
        {
            body.SetPositionAndRotation(pos, Quaternion.Euler(pitch, yaw, roll));
            tail.localRotation = Quaternion.Euler(Mathf.Sin(beat) * (mode == Mode.Lie ? 7f : 17f), 0f, 0f);
        }
    }

    /// One loose soap bubble: drifts, wobbles, pops on your nose or when its time is up.
    public class FloatBubble : MonoBehaviour
    {
        static Mesh ball; static Material film;
        Vector3 v; float r, life, age, seed;
        public static bool Look(out Mesh m, out Material f) { if (ball == null) { var h = FindAnyObjectByType<BubbleHorn>(FindObjectsInactive.Include); if (h != null) { ball = h.ball; film = h.film; } } m = ball; f = film; return ball != null; }
        /// An empty bubble of this radius, for scenes to move about themselves.
        public static Transform Plain(string name, float radius)
        {
            var g = new GameObject(name); if (Look(out var m, out var f)) { g.AddComponent<MeshFilter>().sharedMesh = m; var q = g.AddComponent<MeshRenderer>(); q.sharedMaterial = f; q.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
            g.transform.localScale = Vector3.one * (radius * 2f); return g.transform;
        }
        public static FloatBubble Make(Vector3 p, Vector3 v, float radius, float life)
        {
            var t = Plain("FloatBubble", radius); t.position = p; var b = t.gameObject.AddComponent<FloatBubble>(); b.v = v; b.r = radius; b.life = life; b.seed = Random.value * 20f; return b;
        }
        void Update()
        {
            float dt = Time.deltaTime; age += dt; v = Vector3.Lerp(v, new Vector3(Mathf.Sin(age * 0.8f + seed) * 0.5f, 0.35f, Mathf.Cos(age * 0.7f + seed) * 0.5f), 1f - Mathf.Exp(-1.3f * dt)); transform.position += v * dt;
            float j = Mathf.Sin(age * 5f + seed) * 0.06f; transform.localScale = new Vector3(1f + j, 1f - j, 1f + j) * (r * 2f * Mathf.Clamp01(age * 3f));
            var cam = Camera.main; bool nose = cam != null && (cam.transform.position - transform.position).sqrMagnitude < (r + 0.35f) * (r + 0.35f);
            if (age > life || nose) { AudioHub.Play(AudioHub.Plop, nose ? 0.4f : 0.18f, 1.9f - r); FxLibrary.Sparkle(transform.position, r * 1.4f); Destroy(gameObject); }
        }
    }
}
