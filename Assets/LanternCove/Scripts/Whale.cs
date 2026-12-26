using System.Collections.Generic;
using UnityEngine;

namespace LanternCove
{
    /// The old whale of Bubble Isle, nine metres of her. She has a skeleton (ArtSource/whale_rig.py): the head leads, every
    /// joint behind it follows the one in front, and the beat of the flukes runs through her from the shoulders to the tail.
    /// In the fight she rolls along the surface, throws herself out of the water and comes down like a house
    /// (Beast, FishingController.Worm.cs; the water is WhaleFx). Under the sea she only swims by (Glide).
    public class Whale : Beast
    {
        public static Whale I { get; private set; }
        public const float Big = 5.2f;
        enum Mode { Swim, Gather, Arc, Rise, Hold, Lie, Glide }
        Mode mode = Mode.Swim;

        // the middle of her, and the way she points. The spine makes the rest of it
        Vector3 pos, goal, from, to, vel; float yaw, pitch, roll, t = 1f, time = 1f, hold, speed = 3f, ride, beat, breath = 1f, goneT = -1f, turn, g = 10f; bool beached, hit, wasUp, noseUp, tailUp;
        public float Born { get; private set; }
        /// Scenes: she holds quite still and looks at somebody.
        public bool Still { get; set; }
        public WhaleFx Fx { get; private set; }

        public override bool Airborne => mode == Mode.Arc && !hit;
        public override Vector3 Head => At(0, new Vector3(0f, 0f, 0.6f));
        public override Vector3 Mouth { get { var m = At(0, new Vector3(0f, 0.01f, 0.815f)); if (mode != Mode.Glide) m.y = Mathf.Max(m.y, Waves.Height(m.x, m.z) + 0.06f); return m; } }
        /// Just inside her lips, where the hook sits: the line ends here, over or under water.
        public Vector3 Lip => At(0, new Vector3(0f, 0.022f, 0.8f));
        /// She came down on the water here, this hard.
        public static event System.Action<Vector3, float> Fell;
        /// The one on the side of `p`, for looking her in the eye.
        public Vector3 EyeOn(Vector3 p) { bool r = Vector3.Dot(p - pos, turnOf[0] * Vector3.right) >= 0f; var e = r ? eyeR : eyeL; return e != null ? e.position : Head; }
        /// Straight out from that eye.
        public Vector3 Out(Vector3 p) { var x = turnOf[0] * Vector3.right; return Vector3.Dot(p - pos, x) >= 0f ? x : -x; }
        public Vector3 Hole => At(0, HoleAt);
        public Vector3 Facing => Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
        static readonly Vector3 HoleAt = new Vector3(0f, 0.225f, 0.475f);

        // ------------------------------------------------------------------ her bones

        const int N = 10;
        class Bone { public Transform t; public Vector3 at; public Quaternion rest; }
        readonly Dictionary<string, Bone> bones = new Dictionary<string, Bone>();
        readonly Bone[] spine = new Bone[N]; readonly float[] len = new float[N];
        readonly Vector3[] chain = new Vector3[N + 1], line = new Vector3[N + 1]; readonly Quaternion[] turnOf = new Quaternion[N]; readonly float[] lean = new float[N];
        Transform rig, eyeL, eyeR; bool ready;

        public static Whale Create(Vector3 at, float facing)
        {
            if (I != null) Destroy(I.gameObject);
            var w = Make(at); w.yaw = facing; I = w; w.Straight(); w.Pose(0f); return w;
        }
        /// One that only swims about.
        public static Whale Swimmer(Vector3 at) { var w = Make(at); w.mode = Mode.Glide; w.Straight(); w.Pose(0f); return w; }

        static Whale Make(Vector3 at)
        {
            var w = new GameObject("GreatWhale").AddComponent<Whale>(); w.pos = w.goal = at; w.Born = Time.time; for (int i = 0; i < N; i++) w.turnOf[i] = Quaternion.identity;
            w.Build(); w.Fx = WhaleFx.On(w.gameObject); return w;
        }

        void Build()
        {
            var lib = FishModels.I; if (lib == null || lib.whale == null) { Debug.LogError("Whale: her model is missing in FishModels. Run Lantern Cove/Rebuild Fish Library."); return; }
            var o = Instantiate(lib.whale); rig = o.transform; rig.SetPositionAndRotation(Vector3.zero, Quaternion.identity); rig.localScale = Vector3.one;
            foreach (var b in o.GetComponentsInChildren<Transform>()) if (!bones.ContainsKey(b.name)) bones[b.name] = new Bone { t = b, at = b.position, rest = b.rotation };
            foreach (var r in o.GetComponentsInChildren<SkinnedMeshRenderer>()) { r.sharedMaterials = new[] { lib.whaleSkin != null ? lib.whaleSkin : lib.skin, lib.outline }; r.updateWhenOffscreen = true; r.quality = SkinQuality.Bone4; }
            for (int i = 0; i < N; i++) if (!bones.TryGetValue("Spine" + i, out spine[i])) { Debug.LogError("Whale: no bone Spine" + i); return; }
            for (int i = 0; i < N; i++) len[i] = (i + 1 < N ? spine[i].at.z - spine[i + 1].at.z : 0.34f) * Big;
            eyeL = Get("EyeL")?.t; eyeR = Get("EyeR")?.t; rig.SetParent(transform, false); rig.localScale = Vector3.one * Big; ready = true;
        }
        Bone Get(string n) => bones.TryGetValue(n, out var b) ? b : null;
        void OnDestroy() { if (I == this) I = null; }

        /// A point on her, given as on the model (nose at +z), carried by one joint of the spine.
        Vector3 At(int i, Vector3 p) => ready ? line[i] + turnOf[i] * (p - Vector3.forward * spine[i].at.z) * Big : pos + Quaternion.Euler(pitch, yaw, roll) * p * Big;

        // how thick she is, every tenth from the tail (-.85) to the nose (.85): half as wide, the middle of it, half as high
        static readonly float[] Wide = { .03f, .034f, .07f, .095f, .123f, .154f, .19f, .22f, .24f, .26f, .27f, .28f, .275f, .27f, .25f, .2f, .15f, .07f }, Mid = { .034f, .038f, .036f, .033f, .026f, .016f, .005f, -.005f, -.02f, -.023f, -.025f, -.025f, -.024f, -.02f, -.015f, -.014f, .01f, .017f }, Tall = { .035f, .07f, .092f, .117f, .142f, .168f, .22f, .255f, .255f, .26f, .263f, .263f, .256f, .245f, .23f, .193f, .135f, .062f };
        static float Of(float[] a, float z) { float u = Mathf.Clamp((z + .85f) * 10f, 0f, a.Length - 1.001f); int i = (int)u; return Mathf.Lerp(a[i], a[i + 1], u - i); }
        public override Vector3 Clear(Vector3 p, float room)
        {
            if (!ready) return p; room /= Big;
            for (int i = 0; i < N; i++)
            {
                var q = Quaternion.Inverse(turnOf[i]) * (p - line[i]) / Big + Vector3.forward * spine[i].at.z; float hi = i == 0 ? .86f : spine[i].at.z, lo = i == N - 1 ? -.85f : spine[i + 1].at.z; if (q.z > hi || q.z < lo) continue;
                float a = Of(Wide, q.z) + room, b = Of(Tall, q.z) + room, c = Of(Mid, q.z); var u = new Vector2(q.x / a, (q.y - c) / b); float m = u.magnitude; if (m >= 1f) continue;
                u += (Vector2)(Quaternion.Inverse(turnOf[i]) * Vector3.up) * (.35f * (1f - m)); u = u.sqrMagnitude < 1e-6f ? Vector2.up : u.normalized; return At(i, new Vector3(u.x * a, c + u.y * b, q.z));      // rather over her back than under her
            }
            return p;
        }

        /// All in one line, the way she faces: after she has been put somewhere.
        void Straight()
        {
            if (!ready) return; var f = Quaternion.Euler(pitch, yaw, 0f) * Vector3.forward; chain[0] = pos + f * (spine[0].at.z * Big);
            for (int i = 0; i < N; i++) { chain[i + 1] = chain[i] - f * len[i]; lean[i] = roll; }
        }

        // ------------------------------------------------------------------ where there is room for her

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

        // ------------------------------------------------------------------ what she is told to do

        public override void SwimTo(Vector3 p) => goal = p;
        public void Glide(Vector3 p) { if (mode != Mode.Glide) { mode = Mode.Glide; pos = p; } goal = p; }
        /// Puts her somewhere, facing something (scenes).
        public void Place(Vector3 at, Vector3 look) { pos = goal = at; pos.y = 0.3f; var d = Flat(look - at); yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; pitch = roll = 0f; mode = Mode.Lie; beached = Weary = true; Straight(); Pose(0f); }

        /// She goes under and lines herself up. The water over her begins to rise: that is the warning.
        public override void Gather(Vector3 land)
        {
            if (mode == Mode.Rise || mode == Mode.Hold || mode == Mode.Arc) return;
            to = land; from = pos; t = 0f; mode = Mode.Gather; Weary = beached = false; Fx.Footprint(Flat(pos), 3f);
        }

        public override void Leap(float seconds, float height, Vector3 land)
        {
            to = land; to.y = -2.4f; from = pos; float high = Mathf.Max(0.5f, height - (from.y + to.y) * 0.5f);
            time = Mathf.Max(seconds, Mathf.Sqrt(8f * high / 10.5f)); g = 8f * high / (time * time);      // she falls no faster than anything else does
            vel = Flat(to - from) / time; vel.y = (to.y - from.y) / time + g * time * 0.5f; t = 0f; hit = false; side = -side; wasUp = pos.y > 0f; Weary = beached = false; mode = Mode.Arc;
            AudioHub.Play(AudioHub.Whoosh, 0.9f, 0.45f);
        }
        /// The rope stops her: head over tail out of the water, from wherever she is.
        public void Yank(Vector3 land) { if (mode != Mode.Arc) { pos.y = Mathf.Max(pos.y, -2.6f); Leap(1.25f, 2.6f, land); } }
        public override void Rise(Vector3 at, float seconds)
        {
            from = Flat(at) + Vector3.down * 8.5f; to = Flat(at) + Vector3.up * 0.9f; pos = from; Weary = beached = false; var pc = PlayerController.I; if (pc != null) { var d = Flat(pc.transform.position - at); yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; }
            pitch = -74f; roll = 50f; Straight(); t = 0f; time = 2.1f; hold = seconds; wasUp = false; mode = Mode.Rise;
        }
        public override void Beach(Vector3 at) { goal = at; beached = Weary = true; Depth = 0f; Stage = 0; }
        public override void Sink()
        {
            if (goneT >= 0f) return;
            goneT = 0f; Watched = Weary = beached = Spout = Still = false; Stage = 0; Depth = 1f; mode = Mode.Swim;
            var pc = PlayerController.I; var away = pc != null ? Flat(pos - pc.transform.position).normalized : Vector3.forward; goal = pos + away * 70f;
        }

        /// She breathes out: a tall wet cloud, and a handful of bubbles.
        public void Breathe(int bubbles = 5)
        {
            Fx.BlowAt(Vent, 1f); breath = Random.Range(3f, 5f); puff = 1f; AudioHub.Play(AudioHub.Whoosh, 0.8f, 0.6f); AudioHub.Play(AudioHub.Splash, 0.3f, 1.5f);
            for (int i = 0; i < bubbles; i++) FloatBubble.Make(Hole + Random.insideUnitSphere * 0.5f, new Vector3(Random.Range(-1.4f, 1.4f), Random.Range(1.6f, 3.4f), Random.Range(-1.4f, 1.4f)), Random.Range(0.14f, 0.5f), Random.Range(3f, 7f));
        }
        Transform vent; Transform Vent { get { if (vent == null) { vent = new GameObject("Vent").transform; vent.SetParent(transform, false); vent.SetPositionAndRotation(Hole, turnOf[0]); } return vent; } }

        // ------------------------------------------------------------------ every frame

        float Sea(Vector3 p) => Waves.Height(p.x, p.z);
        static float K(float rate, float dt) => 1f - Mathf.Exp(-rate * dt);
        /// Turns her towards a heading, no faster than a big animal can, and leans her into it.
        void Steer(Vector3 way, float most, float dt)
        {
            if (way.sqrMagnitude < 1e-4f) { turn = Mathf.Lerp(turn, 0f, K(3f, dt)); return; }
            float off = Mathf.DeltaAngle(yaw, Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg); turn = Mathf.Lerp(turn, Mathf.Clamp(off * 2.4f, -most, most), K(4.5f, dt)); yaw += turn * dt;
        }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f); if (dt <= 0f) return;
            var pc = PlayerController.I; var you = pc != null ? pc.transform.position : pos; float wantPitch = 0f, wantRoll = 0f, wag = 1.6f, firm = 3f, swing = 1f;
            if (goneT >= 0f && (goneT += dt) > 7f) { Destroy(gameObject); return; }
            float sea = Sea(pos); breath -= dt; bool blowNow = false;
            switch (mode)
            {
                case Mode.Glide:
                {
                    var d = goal - pos; pos = goal; vel = Vector3.Lerp(vel, d / dt, K(6f, dt)); if (d.sqrMagnitude > 1e-6f) { Steer(Flat(d), 120f, dt); wantPitch = -Mathf.Atan2(vel.y, Mathf.Max(0.2f, Flat(vel).magnitude)) * Mathf.Rad2Deg; }
                    wantRoll = Mathf.Sin(Time.time * 0.4f) * 7f - turn * 0.25f; wag = 1.5f + Mathf.Min(1.4f, vel.magnitude * 0.18f); break;
                }
                case Mode.Gather:
                {
                    // down, round, and up from below: a second or so
                    t += dt; var way = Flat(to - pos); Steer(way, 230f, dt); speed = Mathf.MoveTowards(speed, 7f, dt * 8f); float k = Mathf.SmoothStep(0f, 1f, t / 0.55f);
                    pos += Facing * (speed * 0.5f * dt); pos.y = Mathf.Lerp(pos.y, -5.2f, K(4.2f, dt)); wantPitch = t < 0.5f ? 42f * k : -46f; firm = 5f; wag = 5f; swing = 1.3f; wantRoll = -turn * 0.2f;
                    if (t > 0.3f) Fx.Bulge(Flat(pos) + Facing * 1.6f, Mathf.Lerp(0f, 1.1f, (t - 0.3f) / 0.6f), 3.4f);
                    if (t > 2.4f) mode = Mode.Swim; break;
                }
                case Mode.Arc:
                {
                    t += dt; pos += vel * dt;
                    if (!hit)
                    {
                        vel.y -= g * dt; Steer(Flat(vel), 260f, dt); float slope = -Mathf.Atan2(vel.y, Mathf.Max(0.5f, Flat(vel).magnitude)) * Mathf.Rad2Deg;
                        // up nose first, over on her side, and down flat
                        float over = Mathf.InverseLerp(time * 0.3f, time * 0.75f, t); wantPitch = Mathf.Lerp(slope, slope * 0.3f, over); wantRoll = Mathf.SmoothStep(0f, 105f, over) * side; firm = 6f; wag = 2.2f; swing = Mathf.Lerp(1.5f, 0.3f, over);
                        if (!wasUp && Head.y > Sea(Head)) { wasUp = true; Fx.Exit(Flat(Head) + Vector3.up * Sea(Head), vel, 3f); AudioHub.Play(AudioHub.Splash, 1f, 0.45f); PlayerController.Shake(0.4f); }
                        if (vel.y < 0f && pos.y < sea + 0.7f)
                        {
                            hit = true; if (this == I) Fell?.Invoke(Flat(pos), 3.6f); Fx.Crash(Flat(pos) + Vector3.up * sea, vel, 3.6f); AudioHub.Play(AudioHub.Thud, 1f, 0.4f); AudioHub.Play(AudioHub.Splash, 1f, 0.42f); PlayerController.Shake(0.8f); t = 0f;
                        }
                    }
                    else
                    {
                        // the sea catches her: it takes her speed, and then it closes over her
                        vel.x *= Mathf.Exp(-2.2f * dt); vel.z *= Mathf.Exp(-2.2f * dt); vel.y = Mathf.Lerp(vel.y, (sea - 2.3f - pos.y) * 1.6f, K(5f, dt)); wantRoll = Mathf.Lerp(105f, 0f, t / 0.9f) * side; wantPitch = 8f; firm = 2.5f; wag = 2f; swing = 0.5f;
                        if (t > 0.9f) { mode = Mode.Swim; ride = 0f; speed = Mathf.Max(2f, Flat(vel).magnitude); }
                    }
                    break;
                }
                case Mode.Rise:
                {
                    t = Mathf.Min(1f, t + dt / time); float e = 1f - Mathf.Pow(1f - t, 2.2f); pos = Vector3.Lerp(from, to, e); pos.y += Mathf.Lerp(0f, sea, t); wantPitch = -74f; wantRoll = Mathf.Lerp(50f, 0f, e); firm = 5f; wag = 3f; swing = 1f - t * 0.6f; Steer(Flat(you - pos), 40f, dt);
                    if (Head.y < Sea(Head)) Fx.Bulge(Flat(pos), Mathf.InverseLerp(-9f, -1f, Head.y) * 1.3f, 3.2f);
                    else if (!wasUp) { wasUp = true; Fx.Exit(Flat(Head) + Vector3.up * Sea(Head), Vector3.up * 5f, 2.6f); AudioHub.Play(AudioHub.Splash, 1f, 0.45f); PlayerController.Shake(0.5f); blowNow = true; }
                    if (t >= 1f) mode = Mode.Hold; break;
                }
                case Mode.Hold:
                    // she stands in the water and looks at you
                    wantPitch = -72f + Mathf.Sin(Time.time * 1.1f) * 3f; pos.y = Mathf.Lerp(pos.y, to.y + sea + Mathf.Sin(Time.time * 1.3f) * 0.22f, K(4f, dt)); Steer(Flat(you - pos), 40f, dt); wantRoll = Mathf.Sin(Time.time * 0.8f) * 9f; wag = 3.4f; swing = 0.5f;
                    if ((hold -= dt) <= 0f) { var across = Vector3.Cross(Vector3.up, Flat(you - pos).normalized) * side; Leap(1f, 1.4f, pos + across * 6f - Flat(you - pos).normalized * 2f); wasUp = true; }
                    break;
                default:
                    if (Weary)
                    {
                        // worn out, floating: she comes in nose first and has a look at who did that
                        mode = Mode.Lie; var g0 = Flat(goal); var away = beached && Still ? -Facing : Flat(pos - you).normalized; g0 += away * (0.72f * Big);
                        if (!Still) { var m = Vector3.MoveTowards(Flat(pos), g0, dt * 3f * Mathf.Clamp01((g0 - Flat(pos)).magnitude * 0.5f + 0.1f)); pos = new Vector3(m.x, pos.y, m.z); Steer(Flat(you - pos), 60f, dt); } else turn = 0f;
                        pos.y = Mathf.Lerp(pos.y, 0.3f + sea * 0.7f + Mathf.Sin(Time.time * 0.9f) * 0.14f, K(2f, dt)); wantRoll = Mathf.Sin(Time.time * 0.6f) * 5f; wantPitch = Mathf.Sin(Time.time * 0.9f + 0.8f) * 1.8f; wag = 0.9f; swing = 0.45f; break;
                    }
                    mode = Mode.Swim;
                    {
                        var d = Flat(goal - pos); float far = d.magnitude, off = Mathf.Abs(Mathf.DeltaAngle(yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg));
                        float want = goneT >= 0f ? 9f : Mathf.Lerp(2.2f, 8.5f, Mathf.InverseLerp(1.5f, 7f, far)) * Mathf.Lerp(1f, 0.6f, off / 150f); speed = Mathf.MoveTowards(speed, want, dt * 6f);
                        Steer(far > 0.8f ? d : Vector3.zero, Mathf.Lerp(70f, 125f, Mathf.InverseLerp(2f, 8f, speed)), dt);
                        float go = speed * dt; ride += go; pos += Facing * go; float s = ride * Mathf.PI * 2f / 17f, was = pos.y;
                        // over and under: the back comes up, arches, and slides away again
                        float y = sea - 1.45f + 1.05f * Mathf.Sin(s) - Depth * 5f; pos.y = Mathf.Lerp(pos.y, y, K(2.6f, dt)); float climb = (pos.y - was) / Mathf.Max(0.02f, go); wantPitch = Mathf.Clamp(-Mathf.Atan(climb) * Mathf.Rad2Deg * 1.15f, -38f, 58f); wantRoll = -turn * 0.32f; wag = 1.7f + speed * 0.26f; swing = Mathf.Lerp(0.75f, 1.25f, speed / 8.5f); firm = 4f;
                    }
                    break;
            }
            pitch = Mathf.LerpAngle(pitch, wantPitch, K(firm, dt)); roll = Mathf.Lerp(roll, wantRoll, K(firm * 0.8f, dt)); beat += dt * wag; stroke = Mathf.Lerp(stroke, swing, K(3f, dt));
            Pose(dt); Water(dt, blowNow);
            if (Watched && pc != null) pc.EaseLook(new Vector3(pos.x, Mathf.Max(pos.y, 0.8f), pos.z), 5f);
        }
        float side = 1f, stroke = 1f, puff;

        /// What the sea does about her.
        void Water(float dt, bool blowNow)
        {
            if (!ready || mode == Mode.Glide) return;
            var hole = Hole; float up = hole.y - Sea(hole); if (vent != null) vent.SetPositionAndRotation(hole, turnOf[0]);
            // she blows as she comes up, the way they do
            if (blowNow || up > 0.1f && breath < 0f && mode != Mode.Arc && !Still) { Breathe(Stage == 2 ? 6 : 3); if (Weary) breath = Random.Range(2.4f, 3.6f); }
            if (Spout) FxLibrary.Water(hole, 7);
            var nose = At(0, new Vector3(0f, 0f, 0.75f)); var flukes = line[N]; float ns = nose.y - Sea(nose), fs = flukes.y - Sea(flukes), top = At(3, new Vector3(0f, 0.25f, spine[3].at.z)).y - sea0(pos);
            if (mode == Mode.Swim && top > -0.3f) Fx.Wake(Flat(At(0, new Vector3(0f, 0f, 0.6f))), Facing, speed, 2.6f, Mathf.Clamp01((top + 0.3f) / 0.8f));
            if (Airborne && wasUp || top > 0.5f && mode != Mode.Lie) Fx.Pour(At(1, new Vector3(0f, -0.2f, spine[1].at.z)), At(7, new Vector3(0f, -0.1f, spine[7].at.z)), Airborne ? 1f : 0.45f, mode == Mode.Arc ? vel : Facing * speed);
            if (mode == Mode.Swim && noseUp && ns < -0.4f && Depth < 0.3f) Fx.Footprint(Flat(nose), 1.6f);
            if (tailUp && fs < 0f && mode == Mode.Swim) { Fx.Slap(Flat(flukes) + Vector3.up * Sea(flukes), 1.6f); Fx.Footprint(Flat(flukes), 2.6f); AudioHub.Play(AudioHub.Splash, 0.7f, 0.7f); }
            noseUp = ns > 0f || noseUp && ns > -0.4f; tailUp = fs > 0.7f || tailUp && fs > 0f;
            float sea0(Vector3 p) => Sea(p);
        }

        // ------------------------------------------------------------------ the spine and everything on it

        void Pose(float dt)
        {
            if (!ready) return; rig.position = pos;
            // the head leads; every joint behind it is drawn along by the one before, and bends only so far
            var lead = Quaternion.Euler(pitch, yaw, 0f); var ahead = lead * Vector3.forward; var heave = pos - wasPos; wasPos = pos; if (mode == Mode.Lie && heave.sqrMagnitude < 1f) for (int i = 1; i <= N; i++) chain[i] += heave * 0.94f;      // afloat, the sea lifts all of her at once
            chain[0] = pos + ahead * (spine[0].at.z * Big); float ease = mode == Mode.Lie ? 2.6f : mode == Mode.Arc ? 2.2f : 0.7f; lean[0] = roll;
            for (int i = 1; i <= N; i++)
            {
                var d = (chain[i - 1] - chain[i]).normalized; d = Vector3.Slerp(d, ahead, K(ease, dt)); float most = i == 1 ? 7f : Mathf.Lerp(10f, 17f, i / (float)N), off = Vector3.Angle(ahead, d);
                if (off > most) d = Vector3.Slerp(ahead, d, most / off).normalized; chain[i] = chain[i - 1] - d * len[i - 1]; ahead = d; if (i < N) lean[i] = Mathf.Lerp(lean[i], lean[i - 1], K(9f, dt));
            }
            // the beat: hardly there at the shoulders, and all of it at the flukes
            float dive = mode == Mode.Swim ? Mathf.Clamp01(Depth * 1.3f) * Mathf.Clamp01(1f - (pos.y < -5.5f ? 1f : 0f)) : 0f, idle = Mathf.Sin(Time.time * 0.9f); arch = Mathf.Lerp(arch, dive, K(2.5f, dt)); puff = Mathf.MoveTowards(puff, 0f, dt * 0.9f);
            line[0] = chain[0]; var frame = lead; var last = lead * Vector3.forward;
            for (int i = 0; i < N; i++)
            {
                float w = Mathf.Pow(i / (N - 1f), 1.7f), a = (Mathf.Sin(beat - i * 0.42f) * 13f * w - 1.4f * Mathf.Sin(beat) * (1f - w)) * stroke;
                a += arch * (i > 4 ? -9f : 3f); if (mode == Mode.Lie) a += -1.6f * w * 6f / N + idle * 0.5f;                    // going down she shows her tail; resting, it hangs
                var d = (chain[i] - chain[i + 1]).normalized; frame = Quaternion.FromToRotation(last, d) * frame; last = d; var f = frame * Quaternion.Euler(a, 0f, 0f);
                turnOf[i] = f * Quaternion.Euler(0f, 0f, lean[i]); line[i + 1] = line[i] - f * Vector3.forward * len[i];
                var b = spine[i]; b.t.SetPositionAndRotation(line[i] + turnOf[i] * (b.at - Vector3.forward * b.at.z) * Big, turnOf[i] * b.rest);
            }
            Fins(dt); Face(dt);
        }
        Vector3 wasPos; float arch, finUp, finBack, finUpV, finBackV, flex, flexV, wasTail, jaw, blink = 2f, shut; Vector2 gaze;

        void Fins(float dt)
        {
            float up, back, scull = Mathf.Sin(beat * 0.5f + 0.6f);
            switch (mode)
            {
                case Mode.Arc: up = hit ? 10f : Mathf.Lerp(-10f, 42f, Mathf.InverseLerp(0.1f, 0.9f, t)) + Mathf.Sin(t * 5f) * 8f; back = hit ? 25f : Mathf.Lerp(45f, 4f, Mathf.InverseLerp(0.1f, 0.8f, t)); break;
                case Mode.Gather: up = -12f; back = 48f; break;
                case Mode.Rise: case Mode.Hold: up = 8f + scull * 12f; back = 6f + Mathf.Cos(beat * 0.5f) * 10f; break;
                case Mode.Lie: up = -16f + Mathf.Sin(Time.time * 0.8f) * 7f; back = 14f + Mathf.Sin(Time.time * 0.8f + 1.1f) * 6f; break;
                default: up = -8f + scull * 9f; back = Mathf.Lerp(18f, 34f, speed / 8f); break;
            }
            finUp = Mathf.SmoothDamp(finUp, up, ref finUpV, 0.28f, 999f, Mathf.Max(dt, 1e-4f)); finBack = Mathf.SmoothDamp(finBack, back, ref finBackV, 0.3f, 999f, Mathf.Max(dt, 1e-4f));
            float lag = Mathf.Clamp(-finUpV * 0.09f, -16f, 16f), bank = Mathf.Clamp(turn * 0.16f, -20f, 20f);
            for (int k = 0; k < 2; k++)
            {
                string n = k == 0 ? "FinL" : "FinR"; float s = k == 0 ? -1f : 1f; var r = turnOf[2];
                for (int j = 0; j < 3; j++) { var b = Get(n + j); if (b == null) break; r *= j == 0 ? Quaternion.Euler(0f, s * finBack, s * (finUp + s * bank)) : Quaternion.Euler(0f, s * finBack * 0.12f, s * lag * (j == 1 ? 0.8f : 1.1f)); b.t.rotation = r * b.rest; }
            }
            // the tips of the flukes come after the rest
            float tail = Vector3.Dot(line[N] - line[N - 3], turnOf[4] * Vector3.up), v = dt > 0f ? (tail - wasTail) / dt : 0f; wasTail = tail; flex = Mathf.SmoothDamp(flex, Mathf.Clamp(-v * 7f, -24f, 24f), ref flexV, 0.09f, 9999f, Mathf.Max(dt, 1e-4f));
            for (int k = 0; k < 2; k++)
            {
                float s = k == 0 ? -1f : 1f; string n = k == 0 ? "L" : "R"; var r = turnOf[N - 1]; var a = Get("Fluke" + n); if (a != null) { r *= Quaternion.Euler(flex * 0.6f, 0f, s * flex * 0.4f); a.t.rotation = r * a.rest; }
                var e = Get("FlukeTip" + n); if (e != null) { r *= Quaternion.Euler(flex * 0.8f, 0f, s * flex * 0.7f); e.t.rotation = r * e.rest; }
            }
        }

        /// Eyes, lids and mouth: how you can tell there is somebody in there.
        void Face(float dt)
        {
            var pc = PlayerController.I; var h = turnOf[0]; blink -= dt; if (blink < 0f) blink = Weary ? Random.Range(1.6f, 3.4f) : Random.Range(2.5f, 6f);
            float lid = Mathf.Max(Weary && !Still ? 0.32f : 0.06f, blink < 0.26f ? 1f - Mathf.Abs(blink / 0.13f - 1f) : 0f); if (mode == Mode.Arc && !hit) lid = 0f; shut = Mathf.Lerp(shut, lid, dt > 0f ? K(26f, dt) : 1f);
            float gape = mode == Mode.Rise || mode == Mode.Hold ? 9f + 5f * Mathf.Sin(Time.time * 2.1f) : mode == Mode.Arc && !hit ? 7f : puff * 4f; jaw = Mathf.Lerp(jaw, gape, K(4f, dt)); var j = Get("Jaw"); if (j != null) j.t.rotation = h * Quaternion.Euler(jaw, 0f, 0f) * j.rest;
            for (int k = 0; k < 2; k++)
            {
                string n = k == 0 ? "L" : "R"; float s = k == 0 ? -1f : 1f; var e = Get("Eye" + n);
                if (e != null && pc != null)
                {
                    var d = Quaternion.Inverse(h) * (pc.transform.position + Vector3.up * 1.4f - e.t.position).normalized; float x = Mathf.Clamp(Mathf.Atan2(d.z, Mathf.Max(0.15f, d.x * s)) * Mathf.Rad2Deg, -12f, 12f), y = Mathf.Clamp(Mathf.Asin(Mathf.Clamp(d.y, -1f, 1f)) * Mathf.Rad2Deg, -10f, 12f); if (d.x * s < 0f) x = y = 0f;
                    e.t.rotation = h * Quaternion.Euler(0f, -s * x, s * y) * e.rest;
                }
                var a = Get("LidTop" + n); if (a != null) a.t.rotation = h * Quaternion.Euler(0f, 0f, -s * shut * LidTop) * a.rest; var b = Get("LidLow" + n); if (b != null) b.t.rotation = h * Quaternion.Euler(0f, 0f, s * shut * LidLow) * b.rest;
            }
        }
        const float LidTop = 39f, LidLow = 39f;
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
