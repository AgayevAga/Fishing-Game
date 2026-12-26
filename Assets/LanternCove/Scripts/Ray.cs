using UnityEngine;

namespace LanternCove
{
    /// Biscuit, Dorsa's old racing ray: six metres from wing to wing (Ray.fbx, ArtSource/shark_rig.py). His wings beat in a wave that runs
    /// from the shoulder to the tip and from the front edge to the back; the tail trails after him. Moved like the shark: Glide or Ride.
    /// There can be more than one (the racers of the Great Ring are his cousins).
    public class Biscuit : MonoBehaviour
    {
        // ------------------------------------------------------------------ numbers to tune
        public const float Big = 3f;                                     // half a wingspan in metres
        const float SlowBeat = 0.3f, FastBeat = 0.95f, FastAt = 18f;     // wing beats a second, resting and at so many m/s
        const float SlowSwing = 6f, FastSwing = 11f;                     // degrees at the shoulder; the tips get more
        const float TipLater = 0.95f, BackLater = 0.6f;                  // radians each joint and each row is behind

        const int T = 9; static readonly string[] Rows = { "F", "M", "B" };
        RigBones rig; RigBones.Bone body, headB, rear; readonly RigBones.Bone[] wing = new RigBones.Bone[18], tail = new RigBones.Bone[T], lobe = new RigBones.Bone[2], eyes = new RigBones.Bone[2], lidTop = new RigBones.Bone[2], lidLow = new RigBones.Bone[2];
        readonly Vector3[] chain = new Vector3[T + 1]; Quaternion face = Quaternion.identity, trunk = Quaternion.identity; Vector3 at, goal, was, vel; float yaw, pitch, turn, speed, beat, amp = 1f, lean, blink = 2f, shut, posed = -1f, nod, seed; bool ridden;

        public Transform Back { get; private set; }
        /// The grip on his strap.
        public Transform Hold { get; private set; }
        /// Degrees over; 180 is on his back.
        public float Roll { get; set; }
        /// 0..1: on his back he goes quiet.
        public float Calm { get; set; }
        /// Up to 1.5: beats harder (climbing, racing).
        public float Effort { get; set; } = 1f;
        public Vector3 Facing => face * Vector3.forward;
        public Vector3 Face => at + trunk * new Vector3(0f, 0.05f, 0.5f) * Big;

        public static Biscuit Create(Vector3 at, float yaw)
        {
            var b = new GameObject("Biscuit").AddComponent<Biscuit>(); b.at = b.goal = b.was = at; b.yaw = yaw; b.seed = Random.value * 9f; b.beat = b.seed; b.face = b.trunk = Quaternion.Euler(0f, yaw, 0f); b.Build(); b.Straight(); b.Pose(0f); return b;
        }
        void Build()
        {
            Back = new GameObject("Back").transform; Hold = new GameObject("Hold").transform; Back.SetParent(transform, false); Hold.SetParent(transform, false);
            rig = RigBones.Load(FishModels.I != null ? FishModels.I.ray : null, transform, Big); if (rig == null) return; body = rig.Get("Body"); headB = rig.Get("Head"); rear = rig.Get("Rear"); if (body == null) { rig = null; return; }
            for (int k = 0; k < 2; k++) { string n = k == 0 ? "L" : "R"; for (int r = 0; r < 3; r++) for (int j = 0; j < 3; j++) wing[k * 9 + r * 3 + j] = rig.Get("Wing" + n + Rows[r] + j); lobe[k] = rig.Get("Lobe" + n); eyes[k] = rig.Get("Eye" + n); lidTop[k] = rig.Get("LidTop" + n); lidLow[k] = rig.Get("LidLow" + n); }
            for (int i = 0; i < T; i++) tail[i] = rig.Get("Tail" + i);
        }
        /// Another colour for a cousin of his.
        public void Paint(Color c) { if (rig == null) return; var m = new MaterialPropertyBlock(); m.SetColor("_BaseColor", c); foreach (var r in rig.Root.GetComponentsInChildren<SkinnedMeshRenderer>()) r.SetPropertyBlock(m, 0); }

        static readonly Vector3 TailRoot = new Vector3(0f, 0.015f, -0.47f); const float Link = 0.155f;
        void Straight() { chain[0] = at + trunk * TailRoot * Big; for (int i = 0; i < T; i++) chain[i + 1] = chain[i] - face * Vector3.forward * (Link * Big); was = at; vel = Vector3.zero; }

        /// Every frame: he goes there. A jump of more than a few metres puts him there in one piece.
        public void Glide(Vector3 p)
        {
            ridden = false; goal = p; var d = p - at; if (d.sqrMagnitude < 36f) return;
            yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; pitch = 0f; face = trunk = Quaternion.Euler(0f, yaw, 0f); at = p; Straight();
        }
        /// Turns him on the spot (scenes, while he waits).
        public void Look(Vector3 p) { var d = p - at; yaw = Mathf.LerpAngle(yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, RigBones.K(1.6f, Time.deltaTime)); }
        /// Exactly here and this way, right now: Back and Hold are true as soon as this returns.
        public void Ride(Vector3 middle, Quaternion facing, float dt)
        {
            ridden = true; face = facing; yaw = facing.eulerAngles.y; pitch = Mathf.DeltaAngle(0f, facing.eulerAngles.x); at = goal = middle; if ((at - was).sqrMagnitude > 36f) { trunk = face; Straight(); } Move(dt); Pose(dt); posed = Time.frameCount;
        }

        void LateUpdate() { float dt = Mathf.Min(Time.deltaTime, 0.05f); if (dt <= 0f || rig == null || Time.frameCount - posed <= 1) return; ridden = false; at = goal; Move(dt); Pose(dt); }

        void Move(float dt)
        {
            if (dt <= 0f) return; vel = Vector3.Lerp(vel, (at - was) / dt, RigBones.K(8f, dt)); was = at; speed = vel.magnitude; float y0 = yaw;
            if (ridden) { turn = Mathf.Lerp(turn, 0f, RigBones.K(4f, dt)); return; }
            if (speed > 0.4f && Calm < 0.5f) { var flat = new Vector2(vel.x, vel.z).magnitude; yaw = Mathf.LerpAngle(yaw, Mathf.Atan2(vel.x, vel.z) * Mathf.Rad2Deg, RigBones.K(5f, dt)); pitch = Mathf.Lerp(pitch, -Mathf.Atan2(vel.y, Mathf.Max(0.5f, flat)) * Mathf.Rad2Deg, RigBones.K(4f, dt)); } else pitch = Mathf.Lerp(pitch, 0f, RigBones.K(1.5f, dt));
            turn = Mathf.Lerp(turn, Mathf.DeltaAngle(y0, yaw) / dt, RigBones.K(5f, dt)); face = Quaternion.Euler(pitch, yaw, 0f);
        }

        void Pose(float dt)
        {
            if (rig == null) return; float now = Time.time + seed, awake = 1f - Calm * 0.85f, f = Mathf.Lerp(SlowBeat, FastBeat, speed / FastAt) * Mathf.Lerp(1f, 1.4f, Effort - 1f); beat += dt * f * Mathf.PI * 2f;
            amp = Mathf.Lerp(amp, Mathf.Lerp(SlowSwing, FastSwing, speed / 12f) * Mathf.Clamp(Effort, 0f, 1.35f) * awake * (0.86f + 0.14f * Mathf.Sin(now * 0.7f)), dt > 0f ? RigBones.K(3f, dt) : 1f);
            lean = Mathf.LerpAngle(lean, Roll - (ridden ? 0f : Mathf.Clamp(turn * 0.5f, -40f, 40f)), dt > 0f ? RigBones.K(9f, dt) : 1f);
            // the body rides up as the wings go down
            float heave = Mathf.Sin(beat - 1.9f) * amp * 0.0045f; nod = Mathf.Sin(beat - 1.2f) * amp * 0.18f; trunk = face * Quaternion.Euler(nod, 0f, lean); var c = at + trunk * Vector3.up * (heave * Big);
            body.t.SetPositionAndRotation(c + trunk * body.at * Big, trunk * body.rest); RigBones.Turn(headB, trunk * Quaternion.Euler(-nod * 0.8f, Mathf.Clamp(turn * 0.08f, -6f, 6f), 0f)); RigBones.Turn(rear, trunk * Quaternion.Euler(nod, 0f, 0f));
            for (int k = 0; k < 2; k++)
            {
                float s = k == 0 ? -1f : 1f, bank = Mathf.Clamp(turn * s * 0.05f, -5f, 5f);
                for (int r = 0; r < 3; r++) { var q = trunk; for (int j = 0; j < 3; j++) { float a = amp * (0.75f + 0.4f * j) * Mathf.Sin(beat - j * TipLater - (r - 1) * BackLater) + (j == 0 ? 2.5f - bank : -1f) + Calm * (j + 1) * 3f; q *= Quaternion.Euler(0f, 0f, s * a); RigBones.Turn(wing[k * 9 + r * 3 + j], q); } }
                var h = trunk * Quaternion.Euler(-nod * 0.8f, 0f, 0f); RigBones.Turn(lobe[k], h * Quaternion.Euler(Mathf.Sin(now * 1.1f + k) * 7f + Mathf.Clamp(speed, 0f, 16f) * 0.7f, s * (Mathf.Sin(now * 0.8f + k * 2f) * 4f - 3f), 0f));
                if (k == 0) { blink -= dt; if (blink < 0f) blink = Random.Range(2f, 5.5f); shut = Mathf.Lerp(shut, Mathf.Max(0.06f, Calm * 0.8f, blink < 0.28f ? 1f - Mathf.Abs(blink / 0.14f - 1f) : 0f), dt > 0f ? RigBones.K(22f, dt) : 1f); }
                var ax = new Vector3(0f, -0.139f, 0.99f); RigBones.Turn(eyes[k], h * Quaternion.Euler(0f, Mathf.Sin(now * 0.45f) * 5f, 0f)); RigBones.Turn(lidTop[k], h * Quaternion.AngleAxis(-s * shut * 54f, ax)); RigBones.Turn(lidLow[k], h * Quaternion.AngleAxis(s * shut * 34f, ax));
            }
            // the tail: a rope that follows, never bent sharply
            chain[0] = c + trunk * TailRoot * Big; var prev = trunk * Quaternion.Euler(nod, 0f, 0f) * Vector3.forward; var up = trunk * Vector3.up;
            for (int i = 0; i < T; i++)
            {
                if (tail[i] == null) break; var way = (chain[i] - chain[i + 1]).normalized; if (dt > 0f) way = Vector3.Slerp(way, prev, dt * 1.2f); if (Vector3.Angle(prev, way) > 13f) way = Vector3.RotateTowards(prev, way, 13f * Mathf.Deg2Rad, 0f); chain[i + 1] = chain[i] - way * (Link * Big); prev = way;
                tail[i].t.SetPositionAndRotation(chain[i], Quaternion.LookRotation(way, up) * Quaternion.Euler(Mathf.Sin(now * 1.2f - i * 0.6f) * 3f, 0f, 0f) * tail[i].rest);
            }
            Back.SetPositionAndRotation(c + trunk * new Vector3(0f, 0.165f, -0.36f) * Big, trunk); Hold.SetPositionAndRotation(c + trunk * new Vector3(0f, 0.26f, -0.035f) * Big, trunk);
        }
    }
}
