using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace LanternCove
{
    /// The played finale on the bridge: the blue boat comes in by her wire, one turn of the winch for every beat of the drum, and the player
    /// takes the bolts that are meant for her out of the clouds and gives them to the poles. About three minutes. It cannot be lost: a bolt that
    /// is missed hits the sea and the wave costs her a few metres. The story hangs on Staged; this class says nothing itself.
    ///   0 the first bolt   1 two clouds at once   2 the wire goes slack   3 fast   4 under the bridge   5 the last bolt, for the spire
    public class VoltGuard : MonoBehaviour
    {
        /// The things on stage. VoltStage gives the real ones (GuardLink.cs); without it there are grey ones to test with.
        public class Set
        {
            public Transform Blue, Winch, Kettle; public Vector3[] WirePath, Way; public Func<int, Vector3> Pole;
            public Action<float> Lamp, Storm, Far, Wave; public Action<bool> Wire, Winched;
        }
        public static Func<Set> Real;

        static VoltGuard I;
        /// Where it is, or where it goes on if it is played again. The story may set it before Play.
        public static int Stage { get; set; }
        public static bool Playing => I != null;
        public static event Action<int> Staged;
        /// One beat of the drum: the winch turns, the boat comes on.
        public static Action Beat;
        /// The boat was thrown back by a wave (somebody may shout). How far she is: 0 the far rock, 1 under the bridge.
        public static event Action Pushed; public static float Way { get; private set; }

        Set set; Action done; bool grey; float u, uTo, speed, kick, sway, beatIn, sinceBeat = 9f, crank, crankTo, sinceStrike = 9f, hidden; int caught, thrown; string landed; bool pulling, slack, hideBoat; Vector3 mid; readonly List<Vector3> way = new List<Vector3>(); float length;
        class Storm { public Transform t; public MeshRenderer r; public RodTargets.Target target; public Vector3 at; public float k, grow, danger, rest, size; public bool dead, gone; }
        readonly List<Storm> clouds = new List<Storm>(); class Post { public RodTargets.Target t; public int has; public Vector3 at; }
        readonly List<Post> posts = new List<Post>(); readonly List<RodTargets.Target> silenced = new List<RodTargets.Target>(); MaterialPropertyBlock block; int parts;

        static Isle S => Isles.Named("volt"); static FishingController Fc => FishingController.I;
        static Vector3 W(float x, float y, float h) { var p = S.World(x, y); return new Vector3(p.x, h, p.y); }

        public static void Play(Action finished)
        {
            if (I != null) Destroy(I.gameObject); I = new GameObject("VoltGuard").AddComponent<VoltGuard>(); I.done = finished; I.StartCoroutine(I.Run(Mathf.Clamp(Stage, 0, 5)));
        }
        /// Breaks off at once and puts everything back (a scene takes over, the test menu).
        public static void Stop() { if (I != null) Destroy(I.gameObject); }

        void OnDestroy()
        {
            if (I == this) I = null; GuardMusic.Boom -= Drum; VoltRod.Caught -= OnCaught; VoltRod.Thrown -= OnThrown; GuardMusic.Stop(1.5f); VoltSky.Quiet = false; VoltRod.Wait = VoltRod.Size = 1f; VoltRod.HoldLimit = FishingController.HoldFor; VoltRod.Drags = null; if (VoltRod.Feeling) VoltRod.Unwire();
            foreach (var p in posts) RodTargets.Remove(p.t.id); foreach (var c in clouds) if (c.target != null) RodTargets.Remove(c.target.id); foreach (var t in silenced) t.On = true; if (grey && root != null) Destroy(root.gameObject);
        }

        // ------------------------------------------------------------------ the course of it

        IEnumerator Run(int from)
        {
            block = new MaterialPropertyBlock(); set = Real?.Invoke(); if (set == null || set.Blue == null) { set = Grey(); grey = true; } mid = W(VoltLand.Bridge.x, VoltLand.Bridge.y, VoltLand.BridgeH + 1.6f);
            if (set.Way != null && set.Way.Length > 3) way.AddRange(set.Way); else foreach (var p in new[] { new Vector2(128f, -199f), new Vector2(104f, -150f), new Vector2(82f, -104f), new Vector2(66f, -72f), new Vector2(54.5f, -51f), new Vector2(47.5f, -35f), new Vector2(45.5f, -27.5f), new Vector2(43.5f, -20f) }) way.Add(W(p.x, p.y, 0f)); for (int i = 1; i < way.Count; i++) length += Vector3.Distance(way[i - 1], way[i]);
            VoltRod.On = true; VoltRod.Caught += OnCaught; VoltRod.Thrown += OnThrown; VoltSky.Quiet = true; GuardMusic.Prepare(); GuardMusic.Boom += Drum; yield return null; yield return null;
            for (int i = 0; i < 3; i++) { var at = i < 2 ? set.Pole(i) : VoltSky.I != null && VoltSky.I.towers.Length > 0 ? VoltSky.I.towers[0] : W(18.5f, -64.5f, 16.3f); var p = new Post { at = at }; p.t = RodTargets.Add(i < 2 ? "guardpole" + (i + 1) : "guardcoil", () => at, 4f); p.t.Bolt = s => Fill(p, s); posts.Add(p); var own = RodTargets.Find("coil0"); if (own != null && i == 2) { own.On = false; silenced.Add(own); } }
            float[] start = { 0f, 0.2f, 0.47f, 0.5f, 0.93f, 1f }; u = uTo = start[from]; for (int i = 0; i < from && i < 5; i++) if (i != 2 && i != 4) for (int k = 0; k < 2; k++) posts[i == 3 ? 2 : i].has++; foreach (var p in posts) p.t.Full = p.has >= 2;
            set.Lamp(from == 0 ? 1f : 0f); set.Storm(1f - 0.16f * from); set.Far(1f); GuardMusic.Play(0); set.Blue.gameObject.SetActive(true); pulling = true;
            for (int st = from; st <= 5; st++)
            {
                Stage = st; Staged?.Invoke(st);
                switch (st)
                {
                    case 0:
                        yield return Wait_(2.2f); set.Wire(false); set.Winched(true); for (float t = 1f; t > 0f; t -= Time.deltaTime * 1.4f) { set.Lamp(t * (Mathf.Sin(t * 40f) > 0f ? 1f : 0.4f)); yield return null; } set.Lamp(0f); AudioHub.Play(AudioHub.Thud, 0.4f, 0.7f);
                        speed = 0.0085f; uTo = 0.2f; yield return Wait_(3f); VoltRod.Wait = 0.75f; yield return Bolts(1, 1, 7.5f, 0.2f); set.Storm(0.84f); break;
                    case 1:
                        GuardMusic.Level = 1; speed = 0.0095f; uTo = 0.47f; VoltRod.Wait = 0.6f; yield return Bolts(3, 2, 7f, 0.47f); set.Storm(0.62f); break;
                    case 2: yield return Slack(); break;
                    case 3:
                        GuardMusic.Slack = false; GuardMusic.Level = 2; slack = false; pulling = true; hideBoat = false; set.Blue.gameObject.SetActive(true); speed = 0.019f; uTo = 0.93f; VoltRod.Wait = 0.45f; yield return Wait_(1.6f); yield return Bolts(3, 2, 5.2f, 0.8f); set.Storm(0.3f); break;
                    case 4: speed = Mathf.Max(0.02f, (1f - u) / 7f); uTo = 1f; for (float t = 0f; t < 12f && u < 0.985f; t += Time.deltaTime) yield return null; pulling = false; GuardMusic.Level = 1; yield return Wait_(2.4f); break;
                    case 5: yield return Last(); break;
                }
            }
            Stage = 0; pulling = false; var d = done; done = null; Destroy(gameObject); d?.Invoke();
        }

        static IEnumerator Wait_(float s) { for (float t = 0f; t < s; t += Time.deltaTime) yield return null; }

        /// Clouds come for her until n bolts have been taken from them and thrown away again.
        IEnumerator Bolts(int n, int together, float danger, float nearly)
        {
            caught = thrown = 0; float next = 0f, idle = 0f, dry = 0f; int made = 0;
            while (thrown < n || caught < n || VoltRod.Holding)
            {
                // nobody has caught anything for a long time: one jumps on the rod by itself, and nobody can be stuck here
                dry = VoltRod.Holding || caught >= n ? 0f : dry + Time.deltaTime; if (dry > 32f) { dry = 0f; Mercy(1f); }
                int up = 0; foreach (var c in clouds) if (!c.dead) up++;
                next -= Time.deltaTime; if (up < together && caught + up < n && next <= 0f) { Cloud(danger, made, together); made++; next = 1.3f; }
                idle = caught >= n && !VoltRod.Holding ? idle + Time.deltaTime : 0f; if (idle > 2.5f) break; yield return null;
            }
            for (float t = 0f; t < 14f && u < nearly - 0.012f; t += Time.deltaTime) yield return null;
        }

        IEnumerator Slack()
        {
            // the wire hangs loose. No drum, no boat, only rain
            var b = set.Blue.position; SeaStrike(b + W2(4f)); for (int i = 0; i < 4; i++) VoltThings.Mist(b + Vector3.up * 1.5f, 16, 7f); yield return Wait_(0.5f); hideBoat = true; pulling = false; slack = true; GuardMusic.Slack = true; set.Blue.gameObject.SetActive(false);
            float t0 = 0f; while (VoltRod.Holding && t0 < 6f) { t0 += Time.deltaTime; yield return null; } yield return Wait_(1.4f);
            float nod = 0f, line = 0f; float N() => nod; VoltRod.Wire(set.WirePath, N); float[] knocks = { 8.6f, 8.9f, 11.7f }; int done_ = 0;
            for (float t = 0f; t < 12.9f; t += Time.deltaTime)
            {
                nod = Mathf.MoveTowards(nod, 0.02f + 0.02f * Mathf.PerlinNoise(t * 0.8f, 1f), Time.deltaTime * 4.5f); if (!VoltRod.Feeling || Fc.VoltPhase == "") { line += Time.deltaTime; if (line > 0.9f && Fc.State == FishState.Idle) { line = 0f; VoltRod.Wire(set.WirePath, N); } }
                if (done_ < 3 && t >= knocks[done_]) { nod = 1f; done_++; AudioHub.Play(AudioHub.Bite, 0.55f, 0.8f); VoltRod.Sound("sfx_knock", 0.8f, 0.9f, "sfx_knock"); VoltRod.Pulse(set.WirePath[set.WirePath.Length - 1], -1); PlayerController.Shake(0.12f); }
                yield return null;
            }
            VoltRod.Unwire();
        }
        Vector3 W2(float r) { float a = UnityEngine.Random.value * 6.28f; return new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r); }

        IEnumerator Last()
        {
            // all that is left of the storm, over the bridge. Every pole is full: whatever it is thrown at sends it on to the spire
            GuardMusic.Level = 3; foreach (var p in posts) { p.has = 2; p.t.Full = true; } foreach (var t in RodTargets.All) if (t.On && t.Bolt != null && t.id != "spire" && !t.id.StartsWith("guard")) { t.On = false; silenced.Add(t); }
            VoltRod.Size = 2.3f; VoltRod.Wait = 0.95f; VoltRod.HoldLimit = 24f; caught = 0; landed = null; Cloud(999f, 0, 0); var spire = VoltPlaces.SpireCrown;
            foreach (var p in posts) { p.t.Full = false; p.t.Bolt = _ => { }; }      // they pass it on themselves, below
            int astray = 0; float empty = 0f, wait = 0f;
            while (true)
            {
                VoltRod.Drags = VoltRod.Holding ? spire : (Vector3?)null; empty = caught > 0 && !VoltRod.Holding && Fc.State == FishState.Idle ? empty + Time.deltaTime : 0f;
                if (caught == 0 && (wait += Time.deltaTime) > 36f) Mercy(2.3f); if (landed == null && empty > 3f) landed = "nowhere"; if (landed == null) { yield return null; continue; }
                if (landed.StartsWith("spire")) break;
                Post via = null; foreach (var p in posts) if (p.t.id == landed) via = p;
                if (via != null)
                {
                    // pole, coil, spire: you can follow it with your eyes
                    var coil = posts[2].at; yield return Wait_(0.3f); StartCoroutine(Turn(spire)); if (via != posts[2]) { VoltRod.Jump(via.at, coil, 0.15f, 0.6f); VoltSky.Sparks(coil, 20, 7f); VoltRod.SoundAt(coil, "sfx_ring", 1f, 1.1f, "sfx_spark"); PlayerController.Shake(0.2f); yield return Wait_(0.45f); }
                    VoltRod.Jump(coil, spire, 0.2f, 0.8f); VoltThings.Ringing(spire, 2.3f); break;
                }
                landed = null; empty = 0f; if (astray++ > 0) { yield return Wait_(1.2f); VoltSky.Strike(spire, 0.9f); VoltThings.Ringing(spire, 2.3f); break; }
                yield return Wait_(1.2f); VoltRod.Give(2.3f); PlayerController.Shake(0.3f);      // the sky does not want it: once more
            }
            VoltRod.Drags = null; GuardMusic.End(); set.Storm(0f); yield return Home(spire);
        }

        /// Through the spire, down every wire, along the cable and into the sea.
        IEnumerator Home(Vector3 spire)
        {
            PlayerController.Shake(0.6f); VoltRod.Bang(spire, Vector3.up, 2.4f, 1f); VoltThings.Wave(spire, 30f); var pts = new List<Vector3> { spire }; var tw = VoltSky.I != null ? VoltSky.I.towers : null; if (tw != null && tw.Length > 1) { pts.Add(tw[1]); pts.Add(tw[0]); } pts.Add(W(11.5f, -69.5f, 5.2f)); var sea = W(11f, -84f, 0f); pts.Add(sea);
            StartCoroutine(Rising()); StartCoroutine(Turn(spire)); yield return Wait_(0.5f);
            for (int i = 1; i < pts.Count; i++) { VoltRod.Jump(pts[i - 1], pts[i], 0.13f, 0.6f); VoltSky.Sparks(pts[i], 20, 7f); VoltRod.SoundAt(pts[i], "sfx_ring", 0.7f, 0.7f + 0.12f * i, "sfx_spark"); yield return Wait_(0.32f); }
            if (Island.WaterAt(sea.x, sea.z, out float l) != WaterZone.None) { sea.y = l; VoltThings.Water(sea, 2f); } yield return Wait_(4.2f);
        }
        /// The spire stands behind whoever has thrown at the poles: the view swings round to it.
        static IEnumerator Turn(Vector3 to) { for (float t = 0f; t < 2.6f; t += Time.deltaTime) { PlayerController.I?.EaseLook(to + Vector3.down * 3f, 3.2f); yield return null; } }
        IEnumerator Rising() { for (float t = 0f; t < 1f; t += Time.deltaTime / 3.2f) { set?.Wave(Mathf.Lerp(parts * 0.22f, 1f, Mathf.SmoothStep(0f, 1f, t))); yield return null; } set?.Wave(1f); }

        // ------------------------------------------------------------------ clouds

        void Cloud(float danger, int n, int together)
        {
            bool last = together == 0; var g = new GameObject("GuardCloud"); g.transform.SetParent(transform, false); var c = new Storm { t = g.transform, danger = danger, size = last ? 0.95f : 0.6f, rest = 0f }; var sky = VoltSky.I;
            g.AddComponent<MeshFilter>().sharedMesh = sky.clouds[n % sky.clouds.Length]; c.r = g.AddComponent<MeshRenderer>(); c.r.sharedMaterial = sky.cloud; c.r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var to = Flat(Boat(u) - mid); float d = to.magnitude, off = last ? 0f : (n % 2 == 0 ? -1f : 1f) * (together > 1 ? 17f : 8f); to = d > 1f ? to / d : Flat(way[3] - mid).normalized; if (u > 0.9f) to = Flat(way[3] - mid).normalized; float r = last ? 34f : Mathf.Clamp(d * 0.55f, 34f, 62f);
            c.at = mid + Quaternion.Euler(0f, off, 0f) * to * r; c.at.y = last ? 38f : 27f + 5f * (n % 3) * 0.5f; g.transform.SetPositionAndRotation(c.at, Quaternion.LookRotation(to) * Quaternion.Euler(0f, UnityEngine.Random.Range(-14f, 14f), 0f)); g.transform.localScale = Vector3.one * 0.01f;
            c.target = RodTargets.Add("cloud" + n, () => c.t != null ? c.t.position + Vector3.down * (3.4f * c.size) : c.at, last ? 13f : 7.5f, RodKind.Tower); c.target.far = 120f; clouds.Add(c); AudioHub.Play(AudioHub.Thunder, 0.35f, 1.15f);
        }
        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        void Clouds(float dt)
        {
            for (int i = clouds.Count - 1; i >= 0; i--)
            {
                var c = clouds[i]; c.grow = Mathf.MoveTowards(c.grow, c.dead ? 0f : 1f, dt * (c.dead ? 1.7f : 0.9f)); if (c.dead && c.grow <= 0f) { Destroy(c.t.gameObject); clouds.RemoveAt(i); continue; }
                bool held = c.target.Held; if (c.rest > 0f) c.rest -= dt; else if (!c.dead) c.k = held ? Mathf.MoveTowards(c.k, 0.8f, dt * 0.5f) : Mathf.Min(1f, c.k + dt / c.danger);
                c.t.position = c.at + new Vector3(Mathf.Sin(Time.time * 0.5f + i) * 1.2f, Mathf.Sin(Time.time * 0.8f + i * 2f) * 0.5f, 0f); c.t.localScale = new Vector3(1f, 1.15f, 1f) * (c.size * Mathf.SmoothStep(0f, 1f, c.grow) * (1f + 0.05f * c.k * Mathf.Sin(Time.time * 11f)));
                float lit = Mathf.Clamp01((0.25f + 0.75f * c.k) * (0.6f + 0.4f * Mathf.PerlinNoise(Time.time * 7f, i * 3f)) + (c.dead ? c.grow : 0f)); block.Clear(); block.SetColor("_EmissionColor", new Color(0.5f, 0.38f, 0.95f) * (lit * 0.75f)); c.r.SetPropertyBlock(block); if (c.dead) continue;
                // it reaches for her: a finger of light that gets longer and longer
                var belly = c.target.at(); var V = Crackle.Violet; for (int q = 0; q < 2; q++) { float a = Mathf.Sin((int)(Time.time * 6f) * 7.7f + q * 3f + i) * 3.1f; V.Arc(belly + new Vector3(Mathf.Cos(a), 0.3f, Mathf.Sin(a)) * (6f * c.size), belly + new Vector3(Mathf.Cos(a + 2f), -0.1f, Mathf.Sin(a + 2f)) * (7f * c.size), 0.03f + 0.03f * c.k, 0.15f, 0.35f + 0.65f * c.k, 500 + i * 4 + q); }
                if (!held && c.k > 0.35f && !hideBoat && c.danger < 900f) { var her = Boat(u) + Vector3.up * 1.6f; float reach = Mathf.InverseLerp(0.35f, 1f, c.k); V.Arc(belly, Vector3.Lerp(belly, her, reach * 0.85f), 0.025f + 0.03f * reach, 0.07f, 0.35f + 0.5f * reach, 540 + i, 0, 0.2f); }
                if (c.k < 1f || sinceStrike < 1.1f) continue; c.k = 0f; c.rest = 1.4f; var spot = Boat(u) + W2(5.5f); SeaStrike(spot); kick = 1f; Pushed?.Invoke();
            }
        }

        void SeaStrike(Vector3 p) { sinceStrike = 0f; if (Island.WaterAt(p.x, p.z, out float l) != WaterZone.None) p.y = l; VoltSky.Strike(p, 0.8f); FxLibrary.Splash(p, 3f); FxLibrary.Water(p, 14); VoltThings.Water(p, 1f); PlayerController.Shake(0.15f); }

        void OnCaught(string id)
        {
            caught++; Storm c = null; foreach (var q in clouds) if (!q.dead && (c == null || q.target.id == id || c.target.id != id && q.k > c.k)) c = q; if (c == null) return; c.dead = true; c.target.On = false; VoltSky.Sparks(c.t.position, 18, 7f); set.Storm(Mathf.Clamp01(1f - 0.16f * Stage - 0.05f * caught));
        }
        void Mercy(float size) { VoltRod.Give(size); OnCaught(""); PlayerController.Shake(0.3f); VoltRod.Sound("sfx_catch", 0.8f, 1f, "sfx_spark"); }
        void OnThrown(string id) { thrown++; landed = id; }

        // ------------------------------------------------------------------ the poles

        void Fill(Post p, float size)
        {
            p.has++; VoltRod.SoundAt(p.at, "sfx_ring", 0.9f, p.has > 1 ? 1.25f : 0.9f, "sfx_bell"); var at = p.at; for (int i = 0; i < 3; i++) { int n = i; Crackle.Violet.For(0.7f + 0.2f * i, t => { float e = 1f - (1f - t) * (1f - t); Crackle.Violet.Ring(at + Vector3.down * n, Vector3.up, 0.8f + (7f - n) * e, 0.08f * (1f - t), 1f - t, 0.04f, n); }); }
            if (p.has < 2 || p.t.Full) return; p.t.Full = true; parts++; set.Wave(Mathf.Clamp01(parts * 0.22f)); VoltThings.Wave(at, 30f, 12); PlayerController.Shake(0.2f); AudioHub.Play(AudioHub.Fanfare, 0.25f, 1.2f);
        }
        void Posts()
        {
            var V = Crackle.Violet; foreach (var p in posts) { if (p.has <= 0) continue; float k = Mathf.Min(2, p.has) * 0.5f, t = Time.time; V.Ball(p.at, 0.13f * k * (1f + 0.15f * Mathf.Sin(t * 9f))); for (int i = 0; i < 1 + (p.has > 1 ? 3 : 0); i++) { float a = t * 1.3f + i * 1.57f, y = Mathf.Repeat(t * 0.6f + i * 0.25f, 1f); V.Arc(p.at + new Vector3(Mathf.Cos(a) * 0.7f, -4f * y, Mathf.Sin(a) * 0.7f), p.at + new Vector3(Mathf.Cos(a + 1.4f) * 0.7f, -4f * y - 0.3f, Mathf.Sin(a + 1.4f) * 0.7f), 0.03f, 0.2f, 1f - y, 560 + i); } }
        }

        // ------------------------------------------------------------------ the boat, the winch, the drum

        void Drum() { if (slack || !pulling) return; Beat_(); }
        void Beat_() { sinceBeat = 0f; crankTo += 90f; Beat?.Invoke(); if (Cutscene.Clip("guard_0") == null) { AudioHub.Play(AudioHub.Thud, 0.55f, 0.42f); } if (VoltSound.Clip("sfx_winch") != null) VoltSound.Play("sfx_winch", 0.35f, 1f); }

        Vector3 Boat(float at) { float d = Mathf.Clamp01(at) * length; for (int i = 1; i < way.Count; i++) { float l = Vector3.Distance(way[i - 1], way[i]); if (d <= l || i == way.Count - 1) return Vector3.Lerp(way[i - 1], way[i], d / l); d -= l; } return way[way.Count - 1]; }

        void Update()
        {
            if (set == null || way.Count == 0) return; VoltRod.On = true; float dt = Time.deltaTime; sinceBeat += dt; sinceStrike += dt; beatIn -= dt;
            if ((!GuardMusic.Playing || sinceBeat > 1.9f) && pulling && !slack && beatIn <= 0f)      // the sound clock can stand still (no sound card, window in the background): she turns all the same
                { beatIn = 1.25f; Beat_(); }
            // she comes in jerks: a pull on every beat, and between them she glides
            float pull = Mathf.Exp(-sinceBeat * 2.4f) * 2.3f + 0.12f; kick = Mathf.MoveTowards(kick, 0f, dt * 0.9f); if (pulling) u = Mathf.MoveTowards(u, uTo, dt * speed * pull); u = Mathf.Max(0f, u - kick * kick * dt * 0.055f); Way = u;
            crank = Mathf.Lerp(crank, crankTo, 1f - Mathf.Exp(-7f * dt)); var handle = set.Winch != null ? set.Winch.Find("Handle") : null; if (handle != null) handle.localRotation = Quaternion.Euler(crank, 0f, 0f);
            if (set.Blue != null && !hideBoat)
            {
                var p = Boat(u); var ahead = Boat(u + 0.02f) - Boat(u - 0.02f); p.y = Waves.Height(p.x, p.z, 0f) + 0.05f; float yaw = Mathf.Atan2(ahead.x, ahead.z) * Mathf.Rad2Deg; float open = Mathf.InverseLerp(0.75f, 0.4f, u); sway = Mathf.Sin(Time.time * 1.7f) * (4f + 7f * open) + kick * 22f * Mathf.Sin(Time.time * 9f);
                set.Blue.SetPositionAndRotation(p, Quaternion.Slerp(set.Blue.rotation, Quaternion.Euler(Mathf.Sin(Time.time * 1.3f) * (3f + 6f * open) - 5f * pull * 0.3f, yaw + Mathf.Sin(Time.time * 0.7f) * 6f, sway), 1f - Mathf.Exp(-4f * dt))); if (pulling && sinceBeat < dt * 1.5f) FxLibrary.Splash(p + ahead.normalized * 2f, 0.9f);
                // her lamp is in the boat now: the one warm light out there, so you always see how far she is
                var eye = Fc.view.position; var lamp = p + set.Blue.up * 1.5f - ahead.normalized * 1.3f; float far = Vector3.Distance(eye, lamp), burn = 0.92f + 0.08f * Mathf.Sin(Time.time * 6.1f), dim = Mathf.InverseLerp(4f, 30f, far); if (dim > 0f) { Crackle.Amber.Ball(lamp, (0.05f + 0.0052f * far) * burn, dim); Crackle.Amber.Disc(p + Vector3.up * 0.12f, Vector3.up, 9f, burn * dim, 0.2f); Crackle.Amber.Disc(p + Vector3.up * 0.14f, Vector3.up, 4f, burn * dim, 0.2f); }
            }
            Clouds(dt); Posts();
            // the bridge is his place now
            var pc = PlayerController.I; if (pc != null && !pc.Flying) { var off = Flat(mid - pc.transform.position); if (pc.transform.position.y < mid.y - 4.5f) { pc.Warp(mid + Vector3.up * 0.3f, pc.Yaw, pc.Pitch); return; } if (off.magnitude > 8.5f) pc.Slide(off.normalized * Mathf.Min(9f, (off.magnitude - 8.5f) * 4f) * dt); }
        }

        // ------------------------------------------------------------------ grey things to test with

        static Transform root;
        static Transform Part(Transform parent, PrimitiveType t, Vector3 at, Vector3 size, Color c, string name = "Part") { var g = PropKit.Part(parent, t, at, size, Vector3.zero, c); g.name = name; return g.transform; }
        static Set Grey()
        {
            if (root != null) Destroy(root.gameObject); root = new GameObject("GreyStage").transform; Color dark = new Color(0.36f, 0.34f, 0.42f), blue = new Color(0.32f, 0.52f, 0.78f);
            var boat = new GameObject("Blue").transform; boat.SetParent(root, false); Part(boat, PrimitiveType.Cube, new Vector3(0f, 0.25f, 0f), new Vector3(1.5f, 0.7f, 3.6f), blue); Part(boat, PrimitiveType.Sphere, new Vector3(0f, 1.1f, -0.3f), new Vector3(0.6f, 1.1f, 0.6f), new Color(0.8f, 0.8f, 0.86f));
            var winch = new GameObject("Winch").transform; winch.SetParent(root, false); winch.position = W(43.6f, -26f, VoltLand.BridgeH + 0.9f); Part(winch, PrimitiveType.Cylinder, Vector3.up * 0.6f, new Vector3(0.5f, 0.6f, 0.5f), dark); var h = new GameObject("Handle").transform; h.SetParent(winch, false); h.localPosition = Vector3.up * 0.9f; Part(h, PrimitiveType.Cube, new Vector3(0.4f, 0.25f, 0f), new Vector3(0.1f, 0.5f, 0.1f), Palette.Lantern);
            Vector3[] pole = { W(55f, -68f, 9f), W(80f, -66f, 10f) }; foreach (var p in pole) Part(root, PrimitiveType.Cylinder, new Vector3(p.x, p.y * 0.5f - 1f, p.z), new Vector3(0.35f, p.y * 0.5f + 1f, 0.35f), dark);
            var lamp = Part(root, PrimitiveType.Sphere, W(47.3f, -29.3f, VoltLand.BridgeH + 3.4f), Vector3.one * 0.5f, Palette.Lantern); var wire = new[] { lamp.position, W(48f, -32f, 6f), W(51f, -43f, 3f), W(57f, -56f, 1.4f), W(66f, -72f, 0f), W(82f, -104f, -1f) };
            return new Set { Blue = boat, Winch = winch, WirePath = wire, Pole = i => pole[i], Lamp = k => { if (lamp != null) lamp.localScale = Vector3.one * (0.3f + 0.3f * k); }, Storm = _ => { }, Far = _ => { }, Wave = _ => { }, Wire = _ => { }, Winched = _ => { } };
        }

        static Transform testKettle;
        /// The test menu: the story's kettle if there is one, else a grey one here.
        public static void TestKettle(Vector2 at)
        {
            var real = Real?.Invoke(); if (real != null && real.Kettle != null) { VoltThings.Kettle(real.Kettle); return; } if (testKettle != null) { VoltThings.Kettle(testKettle); return; }
            var k = new GameObject("TestKettle").transform; k.position = new Vector3(at.x, Island.Height(at.x, at.y) + 0.75f, at.y); var copper = new Color(0.86f, 0.5f, 0.3f); var dark = new Color(0.36f, 0.34f, 0.42f); testKettle = k;
            var stand = new GameObject("KettleStand").transform; stand.position = k.position; Part(stand, PrimitiveType.Cylinder, Vector3.down * 0.45f, new Vector3(1.1f, 0.35f, 1.1f), dark); Part(k, PrimitiveType.Sphere, Vector3.up * 0.3f, new Vector3(0.95f, 0.8f, 0.95f), copper); Part(k, PrimitiveType.Cylinder, new Vector3(0.55f, 0.45f, 0f), new Vector3(0.14f, 0.24f, 0.14f), copper).localRotation = Quaternion.Euler(0f, 0f, -48f);
            var lid = new GameObject("Lid").transform; lid.SetParent(k, false); lid.localPosition = Vector3.up * 0.68f; Part(lid, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.55f, 0.04f, 0.55f), copper); Part(lid, PrimitiveType.Sphere, Vector3.up * 0.1f, Vector3.one * 0.16f, dark); foreach (var c in k.GetComponentsInChildren<Collider>()) Destroy(c); foreach (var c in stand.GetComponentsInChildren<Collider>()) Destroy(c); VoltThings.Kettle(k);
        }
    }
}
