using System.Collections.Generic;
using UnityEngine;

namespace LanternCove
{
    public enum Mood { Calm, Happy, Excited, Sad, Worried, Shy, Proud, Cold, Stern, Weary }
    public enum Gest { None, Nod, Shake, Point, ArmsUp, Shrug, Wave, Hips, Secret, Gasp, Sigh, Belly, Shiver, Clap, Heart, Offer, Bow, LookDown, Laugh, Beckon, Reach, Cover, Stomp }

    /// An actor in a scene. It takes over one of the loose-part people (a villager, Barnaby, you in the yellow
    /// raincoat, mom) for as long as the scene runs and gives them back afterwards. Every joint is on a
    /// spring, so a move starts with a little wind-up, overshoots and settles; moods change the whole posture;
    /// the head leads, the eyes blink on a turn, the body follows; the mouth opens with the voice.
    [DefaultExecutionOrder(560)]
    public class Puppet : MonoBehaviour
    {
        public static readonly List<Puppet> All = new List<Puppet>();

        public string who;
        public Mood mood;
        public Transform rig, head, armL, armR, legL, legR, tail;
        public GameObject blink;
        /// 1 for a grown-up of ordinary size (the twins are about 0.66).
        public float size = 1f;

        class Joint
        {
            public Vector3 a, v;
            public void To(Vector3 want, float hz, float damp, float dt)
            {
                float w = hz * 2f * Mathf.PI; int n = Mathf.Max(1, Mathf.CeilToInt(dt / 0.012f)); float h = dt / n;
                for (int i = 0; i < n; i++) { v += ((want - a) * (w * w) - v * (2f * damp * w)) * h; a += v * h; }
            }
        }
        readonly Joint jHead = new Joint(), jL = new Joint(), jR = new Joint(), jRig = new Joint(), jTail = new Joint(), jSquash = new Joint();

        Villager villager; Merchant shop; Collider body; bool bodyWas, wasActive;
        Vector3 backAt; Quaternion backRot; Vector3 rigPos, rigScale; Quaternion rigRot, headRot;
        Transform mouth, tongue; bool beak;
        float t, seed, yaw, yawV, blinkIn = 1.5f, shut, open, hop = 1f, hopHigh = 0.3f, phase, stride, beat; int beats;
        bool eyesShut, ghost;

        Gest gest; float gestT = 1f, gestFor = 1f; Vector3 gestAt;
        Puppet lookP; Transform lookT; Vector3 lookV; bool looks;
        Vector3? walk; float walkSpeed; Vector3 lastLook; public bool Walking => walk.HasValue;
        /// Keeps the feet where they are put (in a boat, sitting).
        public bool Pinned; public bool Sitting;
        /// Arms kept in one place (degrees), and legs that walk although somebody else moves the body.
        public Vector3? HoldL, HoldR; public float Trudge;
        /// Paws that have hold of something, a spot in the world: the arm points at it and reaches.
        public Vector3? GripL, GripR;
        /// The body leans by this much more (degrees, + forward): dragged along, rowing.
        public float Tilt;
        /// How far down the legs hang when sitting (84: straight out on the ground, less on a bench).
        public float SitLegs = 84f;
        float run;

        static readonly Dictionary<string, float> snouts = new Dictionary<string, float> { ["Pearl"] = .06f, ["Suds"] = .06f, ["Olga"] = .1f, ["Tilda"] = .1f, ["Morrow"] = .24f, ["Marina"] = .05f, ["Otto"] = .05f, ["Finn"] = .05f, ["Blip"] = .05f, ["Fizz"] = .07f, ["Fen"] = .1f, ["Marlow"] = .085f, ["Nettie"] = .08f, ["Nib"] = .08f, ["Bram"] = .1f, ["Lulu"] = .06f, ["Sol"] = .09f, ["Kiki"] = .09f, ["Sigrid"] = .17f, ["Yuki"] = .13f, ["Zahra"] = .13f, ["Tarik"] = .08f, ["TakerA"] = .18f, ["TakerB"] = .18f };

        // ------------------------------------------------------------------ coming and going

        /// The actor for a name: "You" is the bear in the raincoat.
        public static Puppet Of(string name)
        {
            foreach (var p in All) if (p.who == name) return p;
            if (name == "You")
            {
                var b = BoatScene.I; if (b == null || b.fisher == null) return null;
                var p = b.fisher.gameObject.AddComponent<Puppet>();
                b.fisher.gameObject.SetActive(true);
                p.Take(name, b.rig, b.head, b.armL, b.armR, b.legL, b.legR); return p;
            }
            if (name == "Barnaby" && Merchant.I != null)
            {
                var m = Merchant.I; var p = m.gameObject.AddComponent<Puppet>(); p.shop = m; m.Acting = true;
                p.Take(name, m.body, m.head, null, null, null, null); p.blink = m.blink; p.size = 1.25f; return p;
            }
            var v = Villager.Named(name);
            if (v == null) return null;
            var q = v.gameObject.AddComponent<Puppet>(); q.villager = v; v.Acting = true; q.blink = v.blink;
            q.Take(name, v.rig, v.head, v.armL, v.armR, v.legL, v.legR); q.tail = v.tail; return q;
        }

        /// A bare model with its parts under "Rig" (the dream).
        public static Puppet Wrap(string name, Transform root)
        {
            var p = root.GetComponent<Puppet>(); if (p != null) return p;
            var r = root.Find("Rig"); p = root.gameObject.AddComponent<Puppet>(); p.Pinned = true;
            p.Take(name, r, r.Find("Head"), r.Find("ArmL"), r.Find("ArmR"), r.Find("LegL"), r.Find("LegR")); p.tail = r.Find("Tail"); return p;
        }

        void Take(string name, Transform r, Transform h, Transform al, Transform ar, Transform ll, Transform lr)
        {
            who = name; rig = r; head = h; armL = al; armR = ar; legL = ll; legR = lr; All.Add(this);
            backAt = transform.position; backRot = transform.rotation; rigPos = rig.localPosition; rigScale = rig.localScale; rigRot = rig.localRotation; headRot = head.localRotation;
            body = GetComponent<Collider>(); if (body != null) { bodyWas = body.enabled; body.enabled = false; }
            if (blink == null) { var b = head.Find("Blink"); if (b != null) blink = b.gameObject; }
            if (shop == null) size = head.localPosition.y / 0.93f;
            seed = Random.value * 20f; t = seed; yaw = transform.eulerAngles.y;
            beak = name == "Mango" || name == "Halvar" || name == "Pim" || name == "Pom" || shop != null;
            if (!beak) MakeMouth(snouts.TryGetValue(name, out var s) ? s : .12f);
            Tick(0f);
        }

        void OnDestroy() { All.Remove(this); }

        /// Gives the body back to its everyday life, where it was.
        public void Release()
        {
            All.Remove(this);
            if (mouth != null) Destroy(mouth.gameObject);
            if (blink != null) blink.SetActive(false);
            // a neighbour is not whisked home under your eyes
            bool stay = villager != null && !Pinned && !Sitting && (transform.position - backAt).sqrMagnitude > 0.5f && (Villager.Watched(transform.position) || Villager.Watched(backAt));
            if (!stay) transform.SetPositionAndRotation(backAt, backRot);
            rig.localPosition = rigPos; rig.localScale = rigScale; rig.localRotation = rigRot; head.localRotation = headRot;
            foreach (var l in new[] { armL, armR, legL, legR, tail }) if (l != null) l.localRotation = Quaternion.identity;
            foreach (var l in new[] { armL, armR }) if (l != null) l.localScale = Vector3.one;
            if (body != null) body.enabled = bodyWas;
            if (villager != null) { villager.Acting = false; if (stay) villager.StayThen(backAt, backRot.eulerAngles.y); }
            if (shop != null) shop.Acting = false;
            foreach (var h in held) if (h != null) Destroy(h); held.Clear();
            foreach (var r in GetComponentsInChildren<Renderer>(true)) r.enabled = true;
            if (who == "You") gameObject.SetActive(false);
            Destroy(this);
        }
        /// Things in the paws: put away when the scene is over.
        public readonly List<GameObject> held = new List<GameObject>();
        public void Ghost(bool near)
        {
            if (near == ghost) return;
            ghost = near; foreach (var x in GetComponentsInChildren<Renderer>(true)) x.enabled = !near;
        }
        public static void ReleaseAll() { foreach (var p in All.ToArray()) if (p != null) p.Release(); All.Clear(); }

        void MakeMouth(float snout)
        {
            float k = size; mouth = new GameObject("Mouth").transform; mouth.SetParent(head, false);
            mouth.localPosition = new Vector3(0f, .118f, .208f + snout * .93f) * k;
            PropKit.Part(mouth, PrimitiveType.Sphere, Vector3.zero, new Vector3(.105f, .1f, .05f) * k, Vector3.zero, new Color(.24f, .07f, .1f), false);
            tongue = PropKit.Part(mouth, PrimitiveType.Sphere, new Vector3(0f, -.026f, .009f) * k, new Vector3(.066f, .036f, .04f) * k, Vector3.zero, new Color(1f, .5f, .52f), false).transform;
            foreach (var r in mouth.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mouth.localScale = new Vector3(1f, 0f, 1f); mouth.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------ direction

        /// Between the eyes.
        public Vector3 Face => head.position + transform.up * (.25f * size) + head.forward * (.1f * size);
        public Vector3 Feet => transform.position;
        public Vector3 Front => Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;

        /// Where a foot would stand: planks, sand or grass.
        public static Vector3 Ground(Vector3 p)
        {
            float y = Island.Height(p.x, p.z);
            foreach (var h in Physics.RaycastAll(new Vector3(p.x, Mathf.Max(p.y, y) + 1.3f, p.z), Vector3.down, 4f, ~0, QueryTriggerInteraction.Ignore))
                if (!(h.collider is CharacterController) && h.normal.y > .6f && h.collider.GetComponentInParent<Villager>() == null && h.collider.GetComponentInParent<Boat>() == null) y = Mathf.Max(y, h.point.y);
            p.y = y; return p;
        }

        public Puppet At(Vector3 p, Vector3 facing, bool ground = true)
        {
            transform.position = ground ? Ground(p) : p; var d = facing - p; d.y = 0f;
            if (d.sqrMagnitude > .001f) yaw = Quaternion.LookRotation(d).eulerAngles.y;
            transform.rotation = Quaternion.Euler(0f, yaw, 0f); walk = null; yawV = 0f; return this;
        }
        public Puppet Feel(Mood m) { mood = m; return this; }
        public Puppet Look(Puppet p) { if (lookP != p) Blinks(); lookP = p; lookT = null; looks = p != null && p != this; return this; }
        public Puppet Look(Transform p) { if (lookT != p) Blinks(); lookT = p; lookP = null; looks = p != null; return this; }
        public Puppet Look(Vector3 p) { Blinks(); lookV = p; lookP = null; lookT = null; looks = true; return this; }
        public Puppet Ahead() { looks = false; return this; }
        public Puppet Turn(Vector3 to) { var d = to - transform.position; d.y = 0f; if (d.sqrMagnitude > .001f) faceTo = Quaternion.LookRotation(d).eulerAngles.y; return this; }
        float? faceTo;
        /// Eyes closed, content (or asleep).
        public Puppet Eyes(bool closed) { eyesShut = closed; return this; }
        void Blinks() { if (blinkIn > .1f) blinkIn = .04f; }

        public Puppet Do(Gest g, float seconds = 1.4f, Vector3 at = default) { gest = g; gestT = 0f; gestFor = seconds; gestAt = at; if (g == Gest.Gasp) { Hop(.16f); shut = 0f; } return this; }
        public Puppet Hop(float high = .3f) { hop = 0f; hopHigh = high; return this; }
        public Puppet WalkTo(Vector3 p, float speed = 1.6f) { walk = p; walkSpeed = speed; return this; }

        /// One syllable of speech, 0..1 loud.
        public void Syllable(float k)
        {
            open = Mathf.Max(open, Mathf.Lerp(.45f, 1f, k));
            jHead.v += new Vector3(Random.Range(-46f, -18f), Random.Range(-14f, 14f), Random.Range(-12f, 12f)) * (beak ? 1.7f : 1f) * (.5f + k);
            if (--beats > 0) return;
            beats = Random.Range(4, 9);
            var kick = new Vector3(-150f, 0f, 0f) * Random.Range(.5f, 1f);
            if (Random.value < .5f) jR.v += kick + Vector3.forward * 60f; else jL.v += kick + Vector3.back * 60f;
        }

        // ------------------------------------------------------------------ every frame

        void LateUpdate() { Tick(Time.deltaTime); }

        void Tick(float dt)
        {
            dt = Mathf.Min(dt, .1f); t += dt;
            Step(dt);
            if (Pinned && who != "You") yaw = transform.eulerAngles.y;

            // ---- the head leads: it finds what it looks at, the body follows when that is too far round
            Vector3 lookAng = Vector3.zero;
            if (looks)
            {
                Vector3 p = lookP != null ? lookP.Face : lookT != null ? lookT.position : lookV, d = p - Face; float want = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, off = Mathf.DeltaAngle(yaw, want);
                if (!walk.HasValue && !Pinned && faceTo == null && Mathf.Abs(off) > 38f) faceTo = want - Mathf.Sign(off) * 14f;
                float up = Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg, reach = shop != null ? 45f : 66f;
                lookAng = new Vector3(Mathf.Clamp(-up, -20f, 30f), Mathf.Clamp(off, -reach, reach), 0f);
            }
            if (faceTo.HasValue && !walk.HasValue && shop == null)
            {
                float left = Mathf.DeltaAngle(yaw, faceTo.Value);
                yaw = Mathf.SmoothDampAngle(yaw, faceTo.Value, ref yawV, .2f, 540f, Mathf.Max(dt, .0001f)); stride = Mathf.Max(stride, Mathf.Clamp01(Mathf.Abs(left) / 40f) * .45f); phase += dt * 11f * Mathf.Clamp01(Mathf.Abs(left) / 25f);
                if (Mathf.Abs(left) < 1f) faceTo = null;
            }
            if (!(Pinned && who != "You") && shop == null) transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            // ---- the posture of the mood
            float br = Mathf.Sin(t * 1.9f), lean = 0f, chin = 0f, tilt = 0f, bob = 0f, slow = Mathf.Sin(t * .73f), hz = 2.6f; Vector3 l = new Vector3(-4f, 0f, -7f + br * 1.5f), r = new Vector3(-4f, 0f, 7f - br * 1.5f); float squash = 1f + br * .012f;
            switch (mood)
            {
                case Mood.Happy: lean = -3f; chin = -5f; tilt = slow * 5f; bob = Mathf.Abs(Mathf.Sin(t * 3.4f)) * .022f; l.z -= 9f; r.z += 9f; break;
                case Mood.Excited: lean = 4f; chin = -6f; bob = Mathf.Abs(Mathf.Sin(t * 5.6f)) * .06f; l = new Vector3(-62f + Mathf.Sin(t * 11f) * 10f, 0f, -16f); r = new Vector3(-62f - Mathf.Sin(t * 11f) * 10f, 0f, 16f); hz = 3.4f; break;
                case Mood.Sad: lean = 8f; chin = 15f; tilt = 4f + slow * 2f; l.x = r.x = -10f; l.z = -2f; r.z = 2f; squash = .975f + br * .01f; hz = 1.5f; break;
                case Mood.Weary: lean = 6f + br * 2f; chin = 9f + br * 3f; squash = .97f + br * .022f; l.x = r.x = -7f; l.z = -3f; r.z = 3f; hz = 1.5f; break;
                case Mood.Worried: lean = 4f; chin = 4f; tilt = 7f + slow * 3f; l = new Vector3(-58f + Mathf.Sin(t * 4.2f) * 4f, 0f, 24f); r = new Vector3(-58f - Mathf.Sin(t * 4.2f) * 4f, 0f, -24f); break;
                case Mood.Shy: lean = 3f; chin = 10f; tilt = slow * 7f; l = new Vector3(26f, 0f, 8f); r = new Vector3(26f, 0f, -8f); break;
                case Mood.Proud: lean = -7f; chin = -7f; squash = 1.03f + br * .015f; l = new Vector3(8f, 0f, -46f); r = new Vector3(8f, 0f, 46f); break;
                case Mood.Stern: lean = -2f; chin = 2f; l = new Vector3(6f, 0f, -44f); r = new Vector3(6f, 0f, 44f); break;
                case Mood.Cold: float sh = Mathf.Sin(t * 47f) * 1.6f; lean = 5f; chin = 7f + sh; tilt = sh; squash = .965f; l = new Vector3(-66f + sh * 2f, 0f, 42f); r = new Vector3(-60f - sh * 2f, 0f, -42f); hz = 5f; break;
            }

            // ---- a gesture on top: in with a wind-up, out softly
            if (gest != Gest.None)
            {
                gestT += dt / Mathf.Max(.2f, gestFor); float k = Mathf.Clamp01(gestT);
                float e = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(k / .16f)) * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((1f - k) / .22f)), w = t * 10f;
                void Arms(Vector3 L, Vector3 R) { l = Vector3.LerpUnclamped(l, L, e); r = Vector3.LerpUnclamped(r, R, e); }
                switch (gest)
                {
                    case Gest.Nod: chin += Mathf.Sin(k * Mathf.PI * 4f) * 15f * e; break;
                    case Gest.Shake: lookAng.y += Mathf.Sin(k * Mathf.PI * 5f) * 22f * e; break;
                    case Gest.Point:
                        { var d = transform.InverseTransformDirection(gestAt - transform.position); float a = Mathf.Clamp(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, -80f, 80f); if (a >= 0f) Arms(l, new Vector3(-88f + Mathf.Sin(w * .5f) * 3f, a, 4f)); else Arms(new Vector3(-88f + Mathf.Sin(w * .5f) * 3f, a, -4f), r); lean -= 3f * e; break; }
                    case Gest.ArmsUp: Arms(new Vector3(0f, 0f, -152f + Mathf.Sin(w * 1.3f) * 10f), new Vector3(0f, 0f, 152f - Mathf.Sin(w * 1.3f) * 10f)); chin -= 12f * e; squash += .04f * e; break;
                    case Gest.Shrug: Arms(new Vector3(-48f, 0f, -50f), new Vector3(-48f, 0f, 50f)); tilt += 12f * e; squash -= .03f * e; break;
                    case Gest.Wave: Arms(l, new Vector3(0f, 0f, 146f + Mathf.Sin(w * 1.3f) * 22f)); tilt += 7f * e; break;
                    case Gest.Hips: Arms(new Vector3(8f, 0f, -48f), new Vector3(8f, 0f, 48f)); lean -= 5f * e; break;
                    case Gest.Secret: Arms(l, new Vector3(-126f, -24f, -12f)); lean += 11f * e; chin -= 4f * e; tilt += 9f * e; break;
                    case Gest.Gasp: Arms(new Vector3(-104f, 0f, 26f), new Vector3(-104f, 0f, -26f)); lean -= 9f * e; chin -= 9f * e; open = Mathf.Max(open, .9f * e); break;
                    case Gest.Sigh: { float s = k < .4f ? Mathf.SmoothStep(0f, 1f, k / .4f) : Mathf.SmoothStep(1f, -.55f, (k - .4f) / .35f) * (1f - Mathf.SmoothStep(0f, 1f, (k - .8f) / .2f)); squash += .05f * s; lean -= 6f * s; chin -= 10f * s; if (k > .4f && k < .75f) open = Mathf.Max(open, .35f); break; }
                    case Gest.Belly: Arms(new Vector3(-46f + Mathf.Sin(w) * 9f, 0f, 24f), new Vector3(-46f + Mathf.Cos(w) * 9f, 0f, -24f)); lean -= 6f * e; break;
                    case Gest.Shiver: tilt += Mathf.Sin(t * 52f) * 3f * e; lean += Mathf.Sin(t * 44f) * 1.5f * e; Arms(new Vector3(-66f, 0f, 42f), new Vector3(-60f, 0f, -42f)); break;
                    case Gest.Clap: { float c = Mathf.Abs(Mathf.Sin(w * .95f)) * 30f; Arms(new Vector3(-82f, 0f, 34f - c), new Vector3(-82f, 0f, -34f + c)); chin -= 5f * e; break; }
                    case Gest.Heart: Arms(new Vector3(-74f, 0f, 38f), new Vector3(-70f, 0f, -40f)); tilt += 7f * e; chin += 3f * e; break;
                    case Gest.Offer: Arms(new Vector3(-74f, 0f, 9f), new Vector3(-74f, 0f, -9f)); lean += 7f * e; break;
                    case Gest.Bow: lean += 26f * e; chin += 10f * e; break;
                    case Gest.LookDown: chin += 17f * e; break;
                    case Gest.Laugh: chin -= 14f * e; lean -= 7f * e + Mathf.Abs(Mathf.Sin(w * 1.2f)) * 3f * e; bob += Mathf.Abs(Mathf.Sin(w * 1.2f)) * .035f * e; Arms(new Vector3(-46f, 0f, 24f), new Vector3(-46f, 0f, -24f)); open = Mathf.Max(open, (.4f + .5f * Mathf.Abs(Mathf.Sin(w * 1.2f))) * e); break;
                    case Gest.Beckon: Arms(l, new Vector3(-108f + Mathf.Sin(w * 1.1f) * 32f, 0f, 18f)); break;
                    case Gest.Reach: Arms(new Vector3(-92f + slow * 5f, 0f, 5f), new Vector3(-96f - slow * 5f, 0f, -5f)); lean += 13f * e; chin -= 10f * e; break;
                    case Gest.Cover: Arms(new Vector3(-138f, 0f, 32f), new Vector3(-138f, 0f, -32f)); chin += 12f * e; lean += 7f * e; break;
                    case Gest.Stomp: bob += Mathf.Abs(Mathf.Sin(w)) * .1f * e; Arms(new Vector3(-30f, 0f, -40f), new Vector3(-30f, 0f, 40f)); break;
                }
                if (gestT >= 1f) gest = Gest.None;
            }

            // ---- walking
            float s1 = Mathf.Sin(phase);
            l.x -= s1 * 32f * stride; r.x += s1 * 32f * stride; lean += 6f * stride; bob += Mathf.Abs(Mathf.Cos(phase)) * .055f * stride;
            if (run > .01f)
            {
                // running: paws up and pumping, body thrown forward, and off the ground between two steps
                l = Vector3.Lerp(l, new Vector3(-62f - s1 * 58f, 0f, 14f), run); r = Vector3.Lerp(r, new Vector3(-62f + s1 * 58f, 0f, -14f), run);
                lean += 13f * run; chin -= 7f * run; bob += Mathf.Abs(Mathf.Cos(phase)) * .1f * run; squash += (Mathf.Abs(Mathf.Cos(phase)) - .5f) * .07f * run; hz = Mathf.Lerp(hz, 5.5f, run);
            }
            lean += Tilt;
            if (legL != null)
            {
                float far = Mathf.Lerp(36f, 60f, run), drag = Mathf.Max(0f, -Tilt) * 1.5f;      // dragged backwards: the heels trail in front
                legL.localRotation = Quaternion.Euler(Sitting ? -SitLegs : s1 * far * stride - drag, 0f, Sitting ? -5f : 0f); legR.localRotation = Quaternion.Euler(Sitting ? -SitLegs : -s1 * far * stride - drag, 0f, Sitting ? 5f : 0f);
            }

            // ---- arms that hold on to something
            if (HoldL.HasValue) l = HoldL.Value; if (HoldR.HasValue) r = HoldR.Value;

            // ---- a hop: squash, stretch, squash
            if (hop < 1f)
            {
                hop = Mathf.Min(1f, hop + dt / .5f);
                if (hop < .2f) squash -= .16f * Mathf.Sin(hop / .2f * Mathf.PI);
                else { float a = (hop - .2f) / .8f; bob += Mathf.Sin(a * Mathf.PI) * hopHigh; squash += Mathf.Sin(a * Mathf.PI) * .07f; if (a > .93f) jSquash.v.x -= .45f; }
            }

            // ---- all of it through the springs
            jRig.To(new Vector3(lean, 0f, Mathf.Cos(phase) * 3f * stride + slow * .8f), hz * .8f, .7f, dt);
            jHead.To(lookAng + new Vector3(chin - lean * .5f, slow * 1.5f, tilt), hz, .62f, dt);
            jL.To(l, hz * .95f, .52f, dt); jR.To(r, hz * .95f, .52f, dt);
            jSquash.To(new Vector3(squash, 0f, 0f), 4.5f, .42f, dt);
            float q = Mathf.Clamp(jSquash.a.x < .5f ? squash : jSquash.a.x, .75f, 1.25f); if (jSquash.a.x < .5f) jSquash.a.x = squash;
            var basis = rigScale; float wide = 1f / Mathf.Sqrt(q);
            rig.localPosition = rigPos + Vector3.up * (bob * size) + (Sitting ? Vector3.down * .16f * size : Vector3.zero); rig.localScale = new Vector3(basis.x * wide, basis.y * q, basis.z * wide); rig.localRotation = Quaternion.Euler(jRig.a);
            head.localRotation = headRot * Quaternion.Euler(jHead.a.x, jHead.a.y, jHead.a.z);
            if (armL != null)
            {
                armL.localRotation = Quaternion.Euler(jL.a); armR.localRotation = Quaternion.Euler(jR.a);
                if (GripL.HasValue) Reach(armL, GripL.Value, -1f, size); else armL.localScale = Vector3.one;
                if (GripR.HasValue) Reach(armR, GripR.Value, 1f, size); else armR.localScale = Vector3.one;
            }
            if (tail != null) { jTail.To(new Vector3(0f, Mathf.Sin(t * (mood == Mood.Happy || mood == Mood.Excited ? 9f : 2.4f)) * (mood == Mood.Sad ? 3f : 15f), 0f), 2.2f, .4f, dt); tail.localRotation = Quaternion.Euler(jTail.a); }

            // ---- the camera is inside your head: nobody wants to see the back of your nose
            // (the camera calls Ghost itself, once it knows where it is this frame)

            // ---- eyes and mouth
            blinkIn -= dt; if (blinkIn <= 0f) { shut = .11f; blinkIn = Random.value < .18f ? .2f : Random.Range(1.8f, 4.6f); }
            shut -= dt; if (blink != null) { bool c = eyesShut || shut > 0f || gest == Gest.Laugh && gestT > .15f && gestT < .85f; if (blink.activeSelf != c) blink.SetActive(c); }
            if (mouth != null)
            {
                bool on = open > .06f; if (mouth.gameObject.activeSelf != on) mouth.gameObject.SetActive(on);
                mouth.localScale = new Vector3(Mathf.Lerp(.75f, 1.05f, open), open, 1f);
            }
            open = Mathf.MoveTowards(open, 0f, dt * 6.5f);
        }

        /// Points an arm at a spot and stretches it a little, so the paw really is there.
        public static void Reach(Transform arm, Vector3 at, float side, float size = 1f)
        {
            Vector3 d = arm.parent.InverseTransformPoint(at) - arm.localPosition, rest = new Vector3(.09f * side, -.43f, .045f) * size;
            arm.localRotation = Quaternion.FromToRotation(rest, d); arm.localScale = new Vector3(1f, Mathf.Clamp(d.magnitude / rest.magnitude, .7f, 1.55f), 1f);
        }

        void Step(float dt)
        {
            float want = 0f, fast = 0f;
            if (walk.HasValue)
            {
                var d = walk.Value - transform.position; d.y = 0f; float left = d.magnitude, go = Mathf.Min(walkSpeed, .35f + left * 3.2f);
                if (left < .06f) { walk = null; }
                else
                {
                    yaw = Mathf.LerpAngle(yaw, Quaternion.LookRotation(d).eulerAngles.y, 1f - Mathf.Exp(-9f * dt)); var p = transform.position + d.normalized * Mathf.Min(left, go * dt);
                    var g = Ground(p); p.y = Mathf.Lerp(p.y, g.y, 1f - Mathf.Exp(-16f * dt)); transform.position = p; want = Mathf.Clamp01(go / 1.4f) * Mathf.Clamp(go / 2f, .8f, 1.3f); fast = Mathf.InverseLerp(2.3f, 3.4f, go); phase += dt * go * Mathf.Lerp(5.4f, 3.9f, fast) / Mathf.Max(.45f, size);
                    float b = Mathf.Repeat(phase / Mathf.PI, 1f); if (b < beat) AudioHub.Footstep(transform.position, .12f, 1.3f - size * .3f); beat = b;
                }
            }
            if (Trudge > 0f) { want = Trudge; phase += dt * 8.5f; }
            stride = Mathf.MoveTowards(stride, want, dt * 5f); run = Mathf.MoveTowards(run, fast, dt * 5f);
        }
    }
}
