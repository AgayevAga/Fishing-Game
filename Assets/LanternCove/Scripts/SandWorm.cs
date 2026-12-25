using System.Collections.Generic;
using UnityEngine;

namespace LanternCove
{
    /// The Dune Worm: a jawed head and a long chain of armour rings. The body always follows the very path
    /// the head took, through the sand and over it, so nothing of it can hang in the air: what is up is an
    /// arch with both ends in the sand, and after a leap the head swims on until the tail is down as well.
    /// FishingController.Worm.cs runs the fight and says where it should be.
    public class SandWorm : Beast
    {
        public static SandWorm I { get; private set; }

        const int Rings = 27;
        const float Thick = 1.15f;
        enum Mode { Swim, Arc, Rise, Hold, Lie }

        public override bool Airborne => mode == Mode.Arc && t < 1f;
        public override Vector3 Head => pos;
        /// Where the line ends: its mouth, or the sand above it.
        public override Vector3 Mouth { get { var m = head.position + head.forward * 0.9f * Thick; m.y = Mathf.Max(m.y, Floor(m) + 0.05f); return m; } }

        Transform head; readonly Transform[] jaws = new Transform[3], rings = new Transform[Rings];
        readonly float[] size = new float[Rings], back = new float[Rings];
        readonly List<Vector3> trail = new List<Vector3>();      // where the head has been, newest last
        float length;
        Mode mode = Mode.Swim;
        Vector3 pos, goal, from, mid, to;
        float yaw, speed = 3f, ride, t = 1f, time = 1f, high, hold, rush, lie, maw, dust, storm, goneT = -1f, pant;
        bool beached;

        public static SandWorm Create(Vector3 at, float facing)
        {
            if (I != null) Destroy(I.gameObject);
            var w = new GameObject("DuneWorm").AddComponent<SandWorm>();
            w.Build(at, facing);
            return w;
        }

        void Awake() { I = this; }
        void OnDestroy() { if (I == this) { I = null; DayCycle.SandStorm = 0f; } }

        void Build(Vector3 at, float facing)
        {
            Transform Part(string id, Transform under)
            {
                var g = new GameObject(id); g.transform.SetParent(under, false);
                var lib = FishModels.I; var e = lib != null ? lib.Find(id) : null;
                g.AddComponent<MeshFilter>().sharedMesh = e?.body;
                if (lib != null) g.AddComponent<MeshRenderer>().sharedMaterials = new[] { lib.skin, lib.outline };
                return g.transform;
            }
            head = Part("WormHead", transform); head.localScale = Vector3.one * Thick;
            for (int i = 0; i < 3; i++) jaws[i] = Part("WormPetal", head);
            float d = 0.95f * Thick;
            for (int i = 0; i < Rings; i++)
            {
                float k = i / (Rings - 1f);
                size[i] = Thick * Mathf.Lerp(1f, 0.3f, Mathf.Pow(Mathf.InverseLerp(0.45f, 1f, k), 1.4f)) * (1f + 0.06f * Mathf.Sin(k * Mathf.PI));
                back[i] = d; d += size[i] * 0.86f;
                rings[i] = Part("WormRing", transform);
            }
            length = d;
            pos = goal = at; yaw = facing;
            var f = Quaternion.Euler(0f, facing, 0f) * Vector3.forward;
            for (float s = length + 4f; s > 0f; s -= 0.4f) { var p = at - f * s; p.y = Mathf.Min(at.y, Floor(p) - 3f); trail.Add(p); }
            Pose(0f);
        }

        static float Floor(Vector3 p) => Island.Height(p.x, p.z);
        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        // ------------------------------------------------------------------ what it is told to do

        public override void SwimTo(Vector3 p) => goal = p;

        /// Out of the sand, over, and back in at `land`.
        public override void Leap(float seconds, float height, Vector3 land)
        {
            from = pos; to = land; to.y = Floor(land) - 1.8f; high = height + 1.8f; t = 0f; time = seconds; mode = Mode.Arc;
            Burst(from, 2f);
            AudioHub.Play(AudioHub.Whoosh, 0.9f, 0.5f); AudioHub.Play(AudioHub.Splash, 1f, 0.5f);
            PlayerController.Shake(0.45f);
        }

        /// Straight up out of the sand, jaws open, looking down at you; then it topples back in.
        public override void Rise(Vector3 at, float seconds)
        {
            from = pos; at.y = Floor(at); mid = at + Vector3.down * 9f;
            var pc = PlayerController.I; var you = pc != null ? Flat(pc.transform.position - at).normalized : Vector3.forward;
            to = at + Vector3.up * 5.4f + you * 1.7f; t = 0f; time = 1.2f; hold = seconds; mode = Mode.Rise;
        }

        /// It lies there and has lost.
        public override void Beach(Vector3 at) { goal = at; beached = true; Weary = true; Depth = 0f; Stage = 0; }

        /// Down into the sand, and gone.
        public override void Sink()
        {
            if (goneT >= 0f) return;
            goneT = 0f; Watched = false; Weary = beached = false; Spout = false; Stage = 0; Depth = 1f; rush = 60f;
            var pc = PlayerController.I; var away = pc != null ? Flat(pos - pc.transform.position).normalized : Vector3.forward;
            goal = pos + away * 60f;
            if (mode == Mode.Hold || mode == Mode.Rise) Leap(1.2f, 0.5f, pos + away * 7f);
        }

        void Burst(Vector3 p, float k)
        {
            for (int i = 0; i < 7; i++) { float a = i * Mathf.PI * 2f / 7f; FxLibrary.Splash(p + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 1.3f, k); }
        }

        // ------------------------------------------------------------------ moving

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (dt <= 0f) return;
            var pc = PlayerController.I; var you = pc != null ? pc.transform.position : pos;
            if (goneT >= 0f && (goneT += dt) > 4.5f) { Destroy(gameObject); return; }

            if (mode == Mode.Arc)
            {
                t = Mathf.Min(1f, t + dt / time);
                var p = Vector3.Lerp(from, to, t); p.y += high * 4f * t * (1f - t);
                var d = Flat(to - from); if (d.sqrMagnitude > 0.1f) yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
                pos = p;
                if (t >= 1f) { mode = Mode.Swim; rush = Mathf.Max(rush, length + 3f); speed = 12f; ride = 0f; Burst(to, 2.4f); AudioHub.Play(AudioHub.Thud, 1f, 0.5f); AudioHub.Play(AudioHub.Splash, 0.8f, 0.55f); PlayerController.Shake(0.55f); }
            }
            else if (mode == Mode.Rise)
            {
                bool under = pos.y < Floor(pos);
                t = Mathf.Min(1f, t + dt / time);
                float u = Mathf.SmoothStep(0f, 1f, t);
                pos = from * ((1f - u) * (1f - u)) + mid * (2f * u * (1f - u)) + to * (u * u);
                if (under && pos.y >= Floor(pos)) { Burst(pos, 2.6f); AudioHub.Play(AudioHub.Splash, 1f, 0.5f); PlayerController.Shake(0.7f); }
                if (t >= 1f) { mode = Mode.Hold; AudioHub.Play(AudioHub.Thunder, 0.9f, 0.45f); PlayerController.Shake(0.8f); }
            }
            else if (mode == Mode.Hold)
            {
                hold -= dt;
                if (hold <= 0f) { var side = Vector3.Cross(Vector3.up, Flat(you - pos).normalized); Leap(1.1f, 0.6f, pos + side * 6f - Flat(you - pos).normalized * 3f); }
            }
            else if (Weary && rush <= 0f)
            {
                // worn out on top of the sand: dragged along by the line, facing you
                mode = Mode.Lie;
                var g = Vector3.MoveTowards(Flat(pos), Flat(goal), dt * 5f);
                pos = new Vector3(g.x, Mathf.Lerp(pos.y, Floor(g) + 0.62f * Thick, 1f - Mathf.Exp(-5f * dt)), g.z);
                var d = Flat(you - pos); yaw = Mathf.LerpAngle(yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 1f - Mathf.Exp(-3f * dt));
            }
            else
            {
                mode = Mode.Swim;
                var d = Flat(goal - pos); float far = d.magnitude;
                float want = rush > 0f ? 12f : Mathf.Lerp(3f, 10f, Mathf.InverseLerp(1.5f, 6f, far));
                speed = Mathf.MoveTowards(speed, want, dt * 14f);
                yaw = Mathf.MoveTowardsAngle(yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, dt * Mathf.Lerp(110f, 260f, Mathf.InverseLerp(3f, 12f, speed)));
                float go = speed * dt; rush -= go; ride += go;
                var p = pos + Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * go;
                // its back rolls out of the sand and in again, like a sea serpent in a slow swell
                float y = -1.35f + (Stage == 2 ? 1.75f : 1.45f) * Mathf.Sin(ride * Mathf.PI * 2f / 10f - 1.2f) - Depth * 3f - (rush > 0f ? 1.6f : 0f);
                pos = new Vector3(p.x, Mathf.Lerp(pos.y, Floor(p) + y, 1f - Mathf.Exp(-4f * dt)), p.z);
            }

            if ((pos - trail[trail.Count - 1]).sqrMagnitude > 0.06f) trail.Add(pos);
            if (trail.Count > 1200) trail.RemoveRange(0, 400);
            lie = Mathf.MoveTowards(lie, mode == Mode.Lie ? 1f : 0f, dt * 1.4f);
            pant += dt * (Weary ? 2.2f : 5f);
            float open = Spout ? 1f : mode == Mode.Hold ? 0.92f + 0.08f * Mathf.Sin(pant * 5f) : mode == Mode.Rise ? t : mode == Mode.Arc ? 0.75f : mode == Mode.Lie ? 0.3f + 0.16f * Mathf.Sin(pant) : 0.05f;
            maw = Mathf.Lerp(maw, open, 1f - Mathf.Exp(-7f * dt));
            Pose(dt);
            if (Watched && pc != null) pc.EaseLook(new Vector3(pos.x, Mathf.Max(pos.y, Floor(pos) + 0.6f), pos.z), 5f);
            Storm(you, dt);
            if (Spout) { FxLibrary.Water(Mouth, 9); if (Random.value < dt * 5f) AudioHub.Play(AudioHub.Splash, 0.6f, Random.Range(0.6f, 0.9f)); }
        }

        /// Lays the head and the rings along the trail.
        void Pose(float dt)
        {
            int at = trail.Count - 1; Vector3 a = pos; float done = 0f;
            Vector3 Along(float dist)
            {
                while (at >= 0)
                {
                    float step = (trail[at] - a).magnitude;
                    if (done + step >= dist) return step < 1e-4f ? a : Vector3.Lerp(a, trail[at], (dist - done) / step);
                    done += step; a = trail[at]; at--;
                }
                return a;
            }
            Vector3 Ground(Vector3 p, float i, float r)
            {
                if (lie <= 0f) return p;
                float under = Mathf.InverseLerp(0.4f, 0.75f, i / Rings);          // the tail stays in the sand
                float y = Floor(p) + Mathf.Lerp(0.55f, -1.3f, under) * r;
                p.y = Mathf.Lerp(p.y, y, lie); return p;
            }
            var spot = new Vector3[Rings];
            for (int i = 0; i < Rings; i++) spot[i] = Ground(Along(back[i]), i, size[i]);
            var turned = Quaternion.Euler(0f, yaw, 0f); var right = turned * Vector3.right;
            var look = (pos - spot[0]).normalized;
            if (mode == Mode.Lie || look.sqrMagnitude < 0.5f) look = Vector3.Slerp(look, turned * Vector3.forward, lie).normalized;
            if (mode == Mode.Hold || mode == Mode.Rise) { var pc = PlayerController.I; if (pc != null) look = Vector3.Slerp(look, (pc.transform.position + Vector3.up - pos).normalized, 0.6f * maw); }
            Vector3 Up(Vector3 f) { right = (right - f * Vector3.Dot(right, f)).normalized; return Vector3.Cross(f, right); }
            head.SetPositionAndRotation(pos, Quaternion.LookRotation(look, Up(look)));
            for (int i = 0; i < 3; i++)
            {
                var z = Quaternion.Euler(0f, 0f, -120f * i);
                jaws[i].localPosition = z * new Vector3(0f, 0.9f, 0.74f); jaws[i].localRotation = z * Quaternion.Euler(-78f * maw, 0f, 0f);
            }
            bool puff = (dust -= dt) <= 0f && dt > 0f; if (puff) dust = 0.09f;
            for (int i = 0; i < Rings; i++)
            {
                var before = i == 0 ? pos : spot[i - 1]; var after = i == Rings - 1 ? spot[i] : spot[i + 1];
                var f = (before - after).normalized; if (f.sqrMagnitude < 0.5f) f = turned * Vector3.forward;
                rings[i].SetPositionAndRotation(spot[i], Quaternion.LookRotation(f, Up(f)));
                float k = size[i] * (1f + (Weary ? 0.05f : 0.03f) * Mathf.Sin(pant * 1.5f - i * 0.6f));
                rings[i].localScale = new Vector3(k, k, size[i]);
                // sand flies where it goes in and comes out
                if (puff && i % 2 == 0 && mode != Mode.Lie && mode != Mode.Hold && Mathf.Abs(spot[i].y - Floor(spot[i])) < size[i] && Random.value < 0.6f) FxLibrary.Splash(spot[i] + right * Random.Range(-1f, 1f) * size[i], 0.55f);
            }
        }

        /// The last stage brings a sandstorm.
        void Storm(Vector3 you, float dt)
        {
            storm = Mathf.MoveTowards(storm, Stage == 2 && !beached && goneT < 0f ? 1f : 0f, dt * 0.7f);
            DayCycle.SandStorm = storm;
            if (storm > 0.3f && Random.value < dt * 14f) FxLibrary.Splash(you + Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward * Random.Range(3f, 9f), 0.35f);
        }
    }
}
