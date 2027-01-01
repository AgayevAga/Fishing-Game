using UnityEngine;

namespace LanternCove
{
    /// The Landlord. Ten metres of old shark with a skeleton (ArtSource/shark_rig.py). The head leads, every joint follows the
    /// one in front, and a wave runs through him that grows towards the tail: faster and wider the faster he swims, and between
    /// the strokes he glides. Before he strikes he coils. Films and games move him with Glide (the head goes there and the body
    /// bends along its way) or Ride (exactly this place and facing, for somebody on his back).
    public class Shark : Beast
    {
        // ------------------------------------------------------------------ numbers to tune
        public const float Big = 5.2f;                                  // model units to metres: 10.7 m from nose to tail
        const float SlowBeat = 0.42f, FastBeat = 2.1f, FastAt = 20f;    // tail strokes a second, standing and at so many m/s
        const float HeadSwing = 3.2f, TailSwing = 21f;                  // degrees each way
        const float WaveStep = 0.42f;                                   // how much later (radians) each joint is than the one in front
        const float MostTurn = 190f;                                    // degrees a second the head may turn
        const float CoilTime = 0.35f, BurstTime = 1.3f, DieTime = 5.5f; // seconds

        public static Shark I { get; private set; }
        const int N = 14; const float Step = 0.09f, Front = 0.36f, HeadZ = 0.6f;   // as in shark_rig.py
        enum Mode { Free, Glide, Ride, Arc, Rise, Lie, Gone }
        Mode mode = Mode.Glide;
        RigBones rig; readonly RigBones.Bone[] spine = new RigBones.Bone[N];
        readonly RigBones.Bone[] finL = new RigBones.Bone[3], finR = new RigBones.Bone[3], eyes = new RigBones.Bone[2], lidTop = new RigBones.Bone[2], lidLow = new RigBones.Bone[2]; RigBones.Bone jawB, gumB, dor0, dor1, tu0, tu1, td0, td1;
        readonly Vector3[] chain = new Vector3[N + 1], line = new Vector3[N + 1]; readonly Quaternion[] turnOf = new Quaternion[N]; readonly float[] lean = new float[N];
        Quaternion face = Quaternion.identity; Vector3 head, goal, was, vel, from, to; float yaw, pitch, turn, speed, beat, amp = 0.6f, rest = 3f, t, time = 1f, g = 11f, gliding = -9f, posed = -1f;
        float coilT = 99f, biteT = 99f, deadT, stareT = -9f, blink = 3f, shut, jaw, gum, roll0, flex, flexV, wasTail, swept, sweptV, lift, liftV, dorsal; Vector3 stare; Vector2 gaze, look; bool splashed;

        /// Jaws, 0 shut .. 1 wide open. Bite() plays over it.
        public float Maw { get; set; }
        /// Degrees he lies over: 0 upright, 180 belly up.
        public float Roll { get; set; }
        /// Limp: no stroke, slack jaw, and slowly he turns belly up.
        public bool Dead { get; set; }
        /// 0..1: awake but still. Turned on their back they go quiet as babies.
        public float Calm { get; set; }
        /// How hard he works: 1 is what his speed asks for, more when he fights somebody on his back.
        public float Effort { get; set; } = 1f;
        /// Where a rider sits (behind the fin) and the notch in the fin that he holds. Both face the way he swims.
        public Transform Back { get; private set; }
        public Transform Notch { get; private set; }
        /// The lamp from Under between his teeth, off until a scene wants it.
        public GameObject Lamp { get; private set; }
        /// 0..1 of the bite: 1 at the moment the jaws meet.
        public bool Biting => biteT < 0.9f;
        public float Speed => speed;
        /// Where his head is told to be: a new way begins here.
        public Vector3 Goal => goal;

        public override bool Airborne => mode == Mode.Arc && t < time;
        public override Vector3 Head => rig != null ? At(0, new Vector3(0f, 0.02f, HeadZ)) : head;
        public override Vector3 Mouth => rig != null ? At(0, new Vector3(0f, -0.1f, 0.7f)) : head;
        public Vector3 EyeOn(Vector3 p) => At(0, new Vector3(Vector3.Dot(p - line[0], turnOf[0] * Vector3.right) >= 0f ? 0.2f : -0.2f, 0.066f, 0.55f));
        public Vector3 Facing => face * Vector3.forward;

        public static Shark Create(Vector3 at, float facing)
        {
            if (I != null) Destroy(I.gameObject);
            var s = new GameObject("Landlord").AddComponent<Shark>(); I = s; s.head = s.goal = s.was = at; s.yaw = facing; s.face = Quaternion.Euler(0f, facing, 0f); s.Build(); s.Straight(); s.Pose(0f); SeaSleeve.On(s); return s;
        }
        void OnDestroy() { if (I == this) I = null; }

        void Build()
        {
            Back = new GameObject("Back").transform; Notch = new GameObject("Notch").transform; Back.SetParent(transform, false); Notch.SetParent(transform, false); for (int i = 0; i < N; i++) turnOf[i] = face;
            Lamp = new GameObject("StolenLamp"); Lamp.transform.SetParent(transform, false); Lamp.SetActive(false);
            rig = RigBones.Load(FishModels.I != null ? FishModels.I.shark : null, transform, Big); if (rig == null) return;
            for (int i = 0; i < N; i++) if ((spine[i] = rig.Get("Spine" + i)) == null) { Debug.LogError("Shark: no bone Spine" + i); rig = null; return; }
            for (int k = 0; k < 2; k++) { string n = k == 0 ? "L" : "R"; for (int j = 0; j < 3; j++) (k == 0 ? finL : finR)[j] = rig.Get("Fin" + n + j); eyes[k] = rig.Get("Eye" + n); lidTop[k] = rig.Get("LidTop" + n); lidLow[k] = rig.Get("LidLow" + n); }
            jawB = rig.Get("Jaw"); gumB = rig.Get("Gum"); dor0 = rig.Get("Dorsal0"); dor1 = rig.Get("Dorsal1"); tu0 = rig.Get("TailU0"); tu1 = rig.Get("TailU1"); td0 = rig.Get("TailD0"); td1 = rig.Get("TailD1");
            var ball = PropKit.Part(Lamp.transform, PrimitiveType.Sphere, Vector3.zero, Vector3.one * 0.62f, Vector3.zero, new Color(0.72f, 0.95f, 1f)); if (FishModels.I.glow != null) { var r = ball.GetComponent<MeshRenderer>(); r.sharedMaterials = new[] { FishModels.I.glow, FishModels.I.outline }; }
            PropKit.Part(Lamp.transform, PrimitiveType.Cylinder, Vector3.up * 0.33f, new Vector3(0.3f, 0.07f, 0.3f), Vector3.zero, new Color(0.35f, 0.3f, 0.34f));
            var l = Lamp.AddComponent<Light>(); l.type = LightType.Point; l.color = new Color(0.6f, 0.9f, 1f); l.range = 13f; l.intensity = 2.6f; l.shadows = LightShadows.None;
        }

        /// A point on him, given as on the model (nose at +z), carried by one joint of the spine.
        Vector3 At(int i, Vector3 p) => line[i] + turnOf[i] * (p - Vector3.forward * (Front - Step * i)) * Big;

        /// The middle of the three long scars on his side, and the way that side faces (the leap out of the deep).
        public Vector3 Scars(out Vector3 away)
        {
            float s = eyes[0] != null && eyes[0].at.x > 0f ? 1f : -1f; const int i = 5; away = (turnOf[i] * new Vector3(s, 0.35f, 0f)).normalized; return At(i, new Vector3(0.21f * s, 0.12f, -0.1f));
        }

        // how thick he is every fifth from the tail (-.9) to the nose (.9): half as wide, top, bottom
        static readonly float[] Wide = { .024f, .07f, .14f, .22f, .27f, .28f, .235f, .14f, .035f }, Top = { .045f, .1f, .16f, .23f, .27f, .265f, .22f, .13f, .045f }, Low = { .026f, .06f, .12f, .2f, .255f, .255f, .19f, .08f, .005f };
        static float Of(float[] a, float z) { float u = Mathf.Clamp((z + 0.9f) / 0.225f, 0f, a.Length - 1.001f); int i = (int)u; return Mathf.Lerp(a[i], a[i + 1], u - i); }
        public override Vector3 Clear(Vector3 p, float room)
        {
            if (rig == null || (p - line[4]).sqrMagnitude > 64f) return p; room /= Big;
            for (int i = 0; i < N; i++)
            {
                float z0 = Front - Step * i; var q = Quaternion.Inverse(turnOf[i]) * (p - line[i]) / Big; q.z += z0; if (q.z > (i == 0 ? 0.9f : z0) || q.z < (i == N - 1 ? -0.9f : z0 - Step)) continue;
                float a = Of(Wide, q.z) + room, b = (q.y > 0f ? Of(Top, q.z) : Of(Low, q.z)) + room; var u = new Vector2(q.x / a, q.y / b); if (u.sqrMagnitude >= 1f) continue;
                u = u.sqrMagnitude < 1e-6f ? Vector2.up : u.normalized; return At(i, new Vector3(u.x * a, u.y * b, q.z));
            }
            return p;
        }

        /// All in one line, the way he faces: after he has been put somewhere.
        void Straight()
        {
            var f = face * Vector3.forward; chain[0] = head - f * ((HeadZ - Front) * Big); for (int i = 0; i < N; i++) { chain[i + 1] = chain[i] - f * (Step * Big); lean[i] = Roll; } was = head; vel = Vector3.zero; speed = 0f;
        }

        // ------------------------------------------------------------------ what he is told to do

        /// Every frame: the head goes there, the body comes after. A jump of more than a few metres puts him there in one piece.
        public void Glide(Vector3 p)
        {
            mode = Mode.Glide; gliding = Time.time; goal = p; if ((p - head).sqrMagnitude < 64f) return;
            var d = p - head; if (Calm < 0.5f && !Dead) Face(d); head = p; Straight();
        }
        void Face(Vector3 d) { if (d.sqrMagnitude < 1e-6f) return; yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; pitch = -Mathf.Asin(Mathf.Clamp(d.normalized.y, -1f, 1f)) * Mathf.Rad2Deg; face = Quaternion.Euler(pitch, yaw, 0f); }
        /// Puts him somewhere, facing something (scenes).
        public void Place(Vector3 at, Vector3 toward) { head = goal = at; Face(toward - at); mode = Mode.Glide; Straight(); Pose(0f); }
        /// Exactly here (the middle of him) and exactly this way, right now: Back and Notch are true as soon as this returns.
        public void Ride(Vector3 middle, Quaternion facing, float dt)
        {
            mode = Mode.Ride; face = facing; var e = facing.eulerAngles; yaw = e.y; pitch = Mathf.DeltaAngle(0f, e.x); head = goal = middle + facing * Vector3.forward * (HeadZ * Big);
            if ((head - was).sqrMagnitude > 64f) Straight(); Move(dt); Pose(dt); posed = Time.frameCount;
        }
        /// He looks at this point: eyes first, then the head. Call it every frame for as long as he should.
        public void Stare(Vector3 p) { stare = p; stareT = Time.time; }
        /// Jaws open wide, the gums come forward, the eyes roll back, and shut. With the mouth already open it snaps at once.
        public void Bite() { biteT = Maw > 0.4f ? 0.28f : 0f; }
        /// He coils like a spring, and goes. The way itself is up to whoever moves him: wait CoilTime first.
        public void Burst() { coilT = 0f; }
        public static float Coil => CoilTime;

        public override void SwimTo(Vector3 p) { if (Time.time - gliding < 0.25f || mode == Mode.Ride) return; goal = p; if (mode != Mode.Arc && mode != Mode.Rise) mode = Mode.Free; }
        public override void Leap(float seconds, float height, Vector3 land)
        {
            from = head; to = land; float high = Mathf.Max(0.5f, height - (from.y + to.y) * 0.5f); time = Mathf.Max(seconds, Mathf.Sqrt(8f * high / g)); float a = 8f * high / (time * time);
            vel = (to - from) / time; vel.y = (to.y - from.y) / time + a * time * 0.5f; fall = a; t = 0f; splashed = from.y > 0.3f; mode = Mode.Arc; AudioHub.Play(AudioHub.Whoosh, 0.9f, 0.4f);
        }
        float fall = 11f;
        public override void Rise(Vector3 at, float seconds) { from = at + Vector3.down * 14f; to = at; head = goal = from; pitch = -80f; face = Quaternion.Euler(pitch, yaw, 0f); Straight(); t = 0f; time = Mathf.Max(0.5f, seconds); mode = Mode.Rise; }
        public override void Beach(Vector3 at) { goal = head = at; pitch = 0f; face = Quaternion.Euler(0f, yaw, 0f); mode = Mode.Lie; Straight(); }
        public override void Sink() { if (mode == Mode.Gone) return; mode = Mode.Gone; t = 0f; goal = head + Quaternion.Euler(0f, yaw, 0f) * new Vector3(0f, Isles.At(head.x, head.z).sunk ? 14f : -12f, 90f); }      // over a sea floor there is no down

        // ------------------------------------------------------------------ every frame

        static float K(float rate, float dt) => 1f - Mathf.Exp(-rate * dt);

        void LateUpdate()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f); if (dt <= 0f || rig == null || Time.frameCount - posed <= 1) return;
            if (mode == Mode.Ride) mode = Mode.Glide;          // nobody rides him any more
            switch (mode)
            {
                case Mode.Glide: head = goal; break;
                case Mode.Free: case Mode.Gone:
                {
                    var d = goal - head; float want = Mathf.Min(d.magnitude, mode == Mode.Gone ? 13f : 9f); head += Facing * (Mathf.MoveTowards(speed, want, dt * 9f) * dt) + d.normalized * (Mathf.Min(want, 1.5f) * dt);
                    if (mode == Mode.Gone && (t += dt) > 8f) { Destroy(gameObject); return; } break;
                }
                case Mode.Arc:
                    t += dt; vel.y -= fall * dt; head += vel * dt;
                    if (!splashed && head.y > 0f) { splashed = true; FxLibrary.Splash(new Vector3(head.x, 0f, head.z), 3.4f); AudioHub.Play(AudioHub.Splash, 1f, 0.45f); }
                    if (t >= time) { mode = Mode.Free; goal = head + new Vector3(vel.x, -2f, vel.z); if (to.y < 1f) { FxLibrary.Splash(new Vector3(head.x, 0f, head.z), 3.8f); AudioHub.Play(AudioHub.Splash, 1f, 0.4f); PlayerController.Shake(0.6f); } } break;
                case Mode.Rise: t += dt / time; head = Vector3.Lerp(from, to, 1f - Mathf.Pow(1f - Mathf.Clamp01(t), 2f)); if (t >= 1f) { mode = Mode.Glide; goal = to; } break;
            }
            Move(dt); Pose(dt);
        }

        /// Degrees he may point his nose up. Close over a sea floor he first rises flat: otherwise his tail goes into the ground.
        float Climb()
        {
            room = 1f; if (mode != Mode.Glide || !Isles.At(head.x, head.z).sunk) return 90f; float ground = Mathf.Max(Island.Height(head.x, head.z), Island.Height(chain[N / 2].x, chain[N / 2].z), Island.Height(chain[N].x, chain[N].z));
            room = Mathf.Clamp01((Mathf.Min(head.y, chain[N / 2].y) - ground - 1.8f) / 3.5f); return Mathf.Asin(Mathf.Clamp01((head.y - ground - 2.1f) / 9f)) * Mathf.Rad2Deg;
        }
        float room = 1f;      // 0..1: how far he may lie over in a turn before a fin touches the ground

        /// From where the head went: speed, facing, and the chain that follows it.
        void Move(float dt)
        {
            if (dt <= 0f) return; var d = head - was; was = head; vel = mode == Mode.Arc ? vel : Vector3.Lerp(vel, d / dt, K(9f, dt)); speed = vel.magnitude;
            float y0 = yaw;
            if (mode != Mode.Ride && mode != Mode.Lie && !Dead && Calm < 0.5f && speed > 0.25f)
            {
                // no faster than so big an animal can, and slower when he only drifts
                var flat = new Vector2(vel.x, vel.z); float most = MostTurn * Mathf.Clamp01(0.15f + speed / 6f) * dt; if (flat.magnitude > 0.2f) yaw += Mathf.Clamp(Mathf.DeltaAngle(yaw, Mathf.Atan2(vel.x, vel.z) * Mathf.Rad2Deg) * K(9f, dt), -most, most);
                float nose = Mathf.Max(-Mathf.Atan2(vel.y, Mathf.Max(0.3f, flat.magnitude)) * Mathf.Rad2Deg, -Climb()); pitch += Mathf.Clamp((nose - pitch) * K(7f, dt), -most, most);
            }
            else if (Dead || mode == Mode.Lie) pitch = Mathf.Lerp(pitch, 0f, K(0.8f, dt));
            if (mode == Mode.Ride) turn = Mathf.Lerp(turn, -Mathf.DeltaAngle(0f, face.eulerAngles.z) * 0.8f, K(5f, dt)); else { face = Quaternion.Euler(pitch, yaw, 0f); turn = Mathf.Lerp(turn, Mathf.DeltaAngle(y0, yaw) / dt, K(6f, dt)); }
            chain[0] = head - face * Vector3.forward * ((HeadZ - Front) * Big); var prev = face * Vector3.forward;
            for (int i = 0; i < N; i++)
            {
                var way = i == 0 ? prev : (chain[i] - chain[i + 1]).normalized; float most = i < 4 ? 4.5f : i < 9 ? 7f : 9f;      // the skin must never fold
                if (Vector3.Angle(prev, way) > most) way = Vector3.RotateTowards(prev, way, most * Mathf.Deg2Rad, 0f); if (Dead) way = Vector3.Slerp(way, prev, dt * 0.4f); chain[i + 1] = chain[i] - way * (Step * Big); prev = way;
            }
        }

        void Pose(float dt)
        {
            if (rig == null) return; coilT += dt; biteT += dt; deadT = Dead ? deadT + dt : 0f; float now = Time.time;
            // ---- the stroke: between strokes he glides, unless he is in a hurry
            rest -= dt; float hurry = Mathf.InverseLerp(4f, 11f, speed) + Mathf.Abs(turn) / 60f; if (rest < -1.7f) rest = Random.Range(3f, 6.5f);
            bool drift = rest < 0f && hurry < 0.6f; float burst = coilT > CoilTime && coilT < CoilTime + BurstTime ? 1f - (coilT - CoilTime) / BurstTime : 0f, coil = coilT < CoilTime ? Mathf.Sin(coilT / CoilTime * Mathf.PI * 0.5f) : burst > 0f ? Mathf.Clamp01(1f - (coilT - CoilTime) / 0.14f) : 0f;
            float awake = Dead ? Mathf.Clamp01(1f - deadT / 1.6f) * 0.8f : 1f - Calm * 0.93f, wantAmp = (drift ? 0.2f : Mathf.Lerp(0.5f, 1f, speed / 11f)) * Mathf.Clamp(Effort, 0f, 1.35f) + burst * 0.35f; amp = Mathf.Lerp(amp, Mathf.Min(1.3f, wantAmp) * awake * (1f - coil * 0.8f), dt > 0f ? K(drift ? 1.6f : 5f, dt) : 1f);
            beat += dt * Mathf.PI * 2f * Mathf.Lerp(SlowBeat, FastBeat, speed / FastAt) * (1f + burst * 0.7f) * Mathf.Lerp(1f, 1.35f, Effort - 1f);
            // ---- the head: it looks where he stares, lifts for the bite, and shakes what it has
            bool eyesOn = now - stareT < 0.4f && !Dead; Vector2 wantLook = Vector2.zero;
            if (eyesOn) { var q = Quaternion.Inverse(face) * (stare - Head); wantLook = new Vector2(Mathf.Clamp(Mathf.Atan2(q.x, Mathf.Max(0.1f, q.z)) * Mathf.Rad2Deg, -17f, 17f), Mathf.Clamp(-Mathf.Atan2(q.y, new Vector2(q.x, q.z).magnitude) * Mathf.Rad2Deg, -12f, 12f)); }
            look = Vector2.Lerp(look, wantLook, K(3.2f, dt)); float up = 0f, shake = 0f, open = Mathf.Clamp01(Maw), push = Mathf.Clamp01(Maw * 0.5f), white = 0f;
            if (biteT < 0.95f)
            {
                float opens = Mathf.SmoothStep(0f, 1f, biteT / 0.22f), shuts = Mathf.SmoothStep(0f, 1f, (biteT - 0.36f) / 0.07f); open = Mathf.Max(open, opens) * (1f - shuts); push = opens * (1f - Mathf.SmoothStep(0f, 1f, (biteT - 0.5f) / 0.4f)); up = -11f * opens * (1f - shuts) + 5f * shuts * (1f - Mathf.InverseLerp(0.45f, 0.8f, biteT));
                white = Mathf.InverseLerp(0.06f, 0.2f, biteT) * (1f - Mathf.InverseLerp(0.6f, 0.95f, biteT)); if (biteT > 0.43f) { float s = (biteT - 0.43f) / 0.5f; shake = Mathf.Sin(s * 19f) * 9f * (1f - s); }
            }
            float side = Mathf.Sin(beat) >= 0f ? 1f : -1f; if (coilT < dt * 1.5f) coilSide = side;
            // ---- the spine
            float roll = Roll + (mode == Mode.Ride ? Mathf.DeltaAngle(0f, face.eulerAngles.z) : -Mathf.Clamp(turn * 0.42f, -38f, 38f) * room); if (Dead) { float k = Mathf.SmoothStep(0f, 1f, (deadT - 0.8f) / DieTime); roll = Mathf.Lerp(roll, 176f, k) + Mathf.Sin(now * 0.6f) * 3f * k; }
            Vector3 up0 = mode == Mode.Ride ? Quaternion.LookRotation(face * Vector3.forward) * Vector3.up : face * Vector3.up; var frame = Quaternion.LookRotation(face * Vector3.forward, up0); var last = frame * Vector3.forward; line[0] = chain[0];
            for (int i = 0; i < N; i++)
            {
                float u = i / (N - 1f), w = Mathf.Pow(u, 1.5f), a = i == 0 ? -HeadSwing * 0.8f * amp * Mathf.Sin(beat + 0.5f) : Mathf.Lerp(-HeadSwing, TailSwing, w) * amp * Mathf.Sin(beat - i * WaveStep);      // the head answers the tail, a little
                a += coil * coilSide * Mathf.Sin(u * Mathf.PI * 1.7f) * 17f; float x = Mathf.Sin(now * 0.5f - u * 2f) * 1.2f * (1f - Mathf.Abs(amp)); if (Dead) x += -7f * w * Mathf.Clamp01(deadT / 3f);
                if (i < 2) { float k = i == 0 ? 1f : 0.45f; a += (look.x + shake) * k; x += (look.y + up) * k; }
                lean[i] = i == 0 ? Mathf.LerpAngle(lean[0], roll, dt > 0f ? K(8f, dt) : 1f) : Mathf.LerpAngle(lean[i], lean[i - 1], dt > 0f ? K(26f, dt) : 1f);
                var d = (chain[i] - chain[i + 1]).normalized; frame = Quaternion.FromToRotation(last, d) * frame; last = d; turnOf[i] = frame * Quaternion.Euler(x, a, 0f) * Quaternion.Euler(0f, 0f, lean[i]); line[i + 1] = line[i] - turnOf[i] * Vector3.forward * (Step * Big);
                var b = spine[i]; b.t.SetPositionAndRotation(line[i] + turnOf[i] * new Vector3(b.at.x, b.at.y, 0f) * Big, turnOf[i] * b.rest);
            }
            Fins(dt, burst, coil); Mouthing(dt, open, push, white, eyesOn);
            // ---- places on him. The rider feels half of the stroke
            var seat = Quaternion.Slerp(turnOf[4], turnOf[8], 0.5f); Back.SetPositionAndRotation(At(6, new Vector3(0f, 0.2f, -0.27f)), seat); Notch.SetPositionAndRotation(At(4, new Vector3(0f, 0.362f, -0.07f)), turnOf[4]);
            if (Lamp.activeSelf) Lamp.transform.SetPositionAndRotation(At(0, new Vector3(0f, -0.125f - 0.05f * jaw / 34f, 0.64f)), turnOf[0] * Quaternion.Euler(0f, 0f, 80f));
        }
        float coilSide = 1f;

        /// Fins hold him level, steer, and lie back when he shoots off. Tail tips and the back fin come after everything else.
        void Fins(float dt, float burst, float coil)
        {
            float d1 = Mathf.Max(dt, 1e-4f), limp = Dead ? 1f : Calm; swept = Mathf.SmoothDamp(swept, Mathf.Lerp(4f, 17f, speed / 16f) + burst * 14f - coil * 8f, ref sweptV, 0.22f, 999f, d1);
            lift = Mathf.SmoothDamp(lift, Mathf.Sin(beat * 0.5f) * 3f + Mathf.Clamp(-pitch * 0.12f, -7f, 7f) + limp * (14f + Mathf.Sin(Time.time * 0.7f) * 5f), ref liftV, 0.3f, 999f, d1); float bank = Mathf.Clamp(turn * 0.16f, -15f, 15f), lag = Mathf.Clamp(-liftV * 0.12f, -10f, 10f);
            for (int k = 0; k < 2; k++)
            {
                float s = k == 0 ? -1f : 1f; var f = k == 0 ? finL : finR; var r = turnOf[2] * Quaternion.Euler(0f, s * swept, s * (lift - s * bank)); RigBones.Turn(f[0], r);
                r *= Quaternion.Euler(0f, s * swept * 0.2f, s * (lag + 2f)); RigBones.Turn(f[1], r); r *= Quaternion.Euler(0f, s * swept * 0.2f, s * (lag * 1.3f + 2f)); RigBones.Turn(f[2], r);
            }
            // sideways speed of the tail bends its tips back
            float tail = Vector3.Dot(line[N] - line[N - 4], turnOf[5] * Vector3.right), v = dt > 0f ? (tail - wasTail) / dt : 0f; wasTail = tail; flex = Mathf.SmoothDamp(flex, Mathf.Clamp(v * 5.5f, -18f, 18f), ref flexV, 0.07f, 9999f, d1);
            var e = turnOf[N - 1]; RigBones.Turn(tu0, e * Quaternion.Euler(0f, flex * 0.45f, 0f)); RigBones.Turn(tu1, e * Quaternion.Euler(0f, flex * 1.15f, 0f)); RigBones.Turn(td0, e * Quaternion.Euler(0f, flex * 0.4f, 0f)); RigBones.Turn(td1, e * Quaternion.Euler(0f, flex, 0f));
            dorsal = Mathf.Lerp(dorsal, Mathf.Clamp(turn * 0.05f, -5f, 5f) + limp * 8f, K(4f, dt)); RigBones.Turn(dor0, turnOf[4] * Quaternion.Euler(0f, 0f, dorsal * 0.5f)); RigBones.Turn(dor1, turnOf[4] * Quaternion.Euler(0f, 0f, dorsal * 1.4f));
        }

        static readonly Vector3 LidAxis = new Vector3(0f, -0.342f, 0.94f);
        void Mouthing(float dt, float open, float push, float white, bool eyesOn)
        {
            var h = turnOf[0]; float limp = Dead ? Mathf.Clamp01(deadT / 2f) : Calm; open = Mathf.Max(open, limp * 0.34f); bool snap = biteT < 0.95f;
            // breathing: the mouth is never quite shut
            jaw = Mathf.Lerp(jaw, open * 34f + (1f - open) * (1.8f + 1.4f * Mathf.Sin(Time.time * 1.3f)), dt > 0f ? K(snap ? 45f : 9f, dt) : 1f); gum = Mathf.Lerp(gum, push, dt > 0f ? K(snap ? 30f : 8f, dt) : 1f);
            RigBones.Turn(jawB, h * Quaternion.Euler(jaw, 0f, 0f)); if (gumB != null) gumB.t.SetPositionAndRotation(At(0, gumB.at + new Vector3(0f, -0.012f, 0.022f) * gum), h * Quaternion.Euler(7f * gum, 0f, 0f) * gumB.rest);
            blink -= dt; if (blink < 0f) blink = Random.Range(4f, 9f); shut = Mathf.Lerp(shut, Mathf.Max(limp * 0.6f, white * 0.25f, eyesOn ? 0.1f : 0f, blink < 0.24f && !eyesOn ? 1f - Mathf.Abs(blink / 0.12f - 1f) : 0f), dt > 0f ? K(24f, dt) : 1f);
            for (int k = 0; k < 2; k++)
            {
                float s = k == 0 ? -1f : 1f; if (eyes[k] == null) continue; float x = 0f, y = 0f;
                if (eyesOn) { var q = Quaternion.Inverse(h) * (stare - eyes[k].t.position).normalized; if (q.x * s > -0.25f) { x = Mathf.Clamp(Mathf.Atan2(q.z, Mathf.Max(0.1f, q.x * s)) * Mathf.Rad2Deg - 18f, -20f, 24f); y = Mathf.Clamp(Mathf.Asin(Mathf.Clamp(q.y, -1f, 1f)) * Mathf.Rad2Deg, -14f, 12f); } }
                if (k == 0) gaze = Vector2.Lerp(gaze, new Vector2(x, y), K(7f, dt)); else gazeR = Vector2.Lerp(gazeR, new Vector2(x, y), K(7f, dt)); var z = k == 0 ? gaze : gazeR;
                RigBones.Turn(eyes[k], h * Quaternion.Euler(0f, s * (white * 82f - z.x * (1f - white)), s * z.y)); RigBones.Turn(lidTop[k], h * Quaternion.AngleAxis(-s * shut * 29f, LidAxis)); RigBones.Turn(lidLow[k], h * Quaternion.AngleAxis(s * shut * 26f, LidAxis));
            }
        }
        Vector2 gazeR;
    }
}
