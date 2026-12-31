using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace LanternCove
{
    /// The Blue Boat (Design/ThunderStory.md, words in Staging/tale/script.md): how you learn to fish for lightning and bring Nell home.
    ///   vask vplank vkite vfork tea vscare plate bite vfetch goodnight vjobs ready home blue
    /// Every step is a key in Villager.Helped. VoltTick finds the way back into any of them after loading; a step you play (rod in your
    /// hands, no black bars) always starts again from its own beginning, and every wait in it ends by itself after a while.
    public partial class Chapter
    {
        enum VStep { Ask, Plank, Kite, Fork, Kettle, Free, Plate, Bite, Fetch, Show, Meet, Poles, Boat, Gift, Over }
        /// In order. The test menu uses it too.
        public static readonly string[] VoltKeys = { "vask", "vplank", "vkite", "vfork", "tea", "vscare", "plate", "bite", "vfetch", "goodnight", "vjobs", "ready", "home", "blue" };
        static VStep Vs { get { for (int i = 0; i < VoltKeys.Length; i++) if (!Done(VoltKeys[i])) return (VStep)i; return VStep.Over; } }
        static bool VoltTale => Done("volt") && !Done("blue");
        static VoltStage Set9 => VoltStage.I;

        // ------------------------------------------------------------------ the note in the corner

        string VoltTitle => Vs switch
        {
            VStep.Ask => "Goal: ask Rook for a boat", VStep.Plank => "Goal: hook the plank for Rook", VStep.Kite => "Goal: get Tama's kite", VStep.Fork => "Goal: tea with Tama", VStep.Kettle => "Goal: lightning in the kettle",
            VStep.Free => "Goal: throw some lightning", VStep.Plate => "Goal: ask Sable about Rook", VStep.Bite => "Goal: feel the lamp wire", VStep.Fetch => "Goal: fetch Rook", VStep.Show => "Goal: show Rook the knocking",
            VStep.Meet => "Goal: meet everybody on the bridge", VStep.Poles => "Goal: fill the two old poles", VStep.Boat => "Goal: bring Nell home", _ => "Goal: see Nell at the harbour",
        };
        string VoltFoot => Vs switch
        {
            VStep.Ask => "You want to sail on. Rook looks after the harbour here.", VStep.Plank => "It floats by the harbour. Cast at it, and pull it in.", VStep.Kite => "It hangs on the lamp wire on the bridge. Your rod can reach it.",
            VStep.Fork => "Up at the old tower. Tama wants to boil a kettle with lightning.", VStep.Kettle => "Cast up at a cloud. Click when the lightning comes. Then throw it into the kettle.", VStep.Free => "You can catch it now. Try the lamps, the drums, the water.",
            VStep.Plate => "Lightning scares him, and he won't say why. Sable was there. Her table is by the big ear.", VStep.Bite => "A lamp blinks on the bridge, and there is no thunder. Put your line on its wire.",
            VStep.Fetch => "Somebody on the far rock knocks on the lamp wire. Rook has to feel it. He's at the harbour.", VStep.Show => "Put your line on the lamp wire again. He's on the bridge.", VStep.Meet => "Nell is alive. She's on the far rock. Rook has a plan.",
            VStep.Poles => "Lightning will go for Nell's boat. Practise: catch it, and throw it at the poles by the sea.", VStep.Boat => "Rook winds in her boat. You catch the lightning. Go to the winch on the bridge.", _ => "She's home. She wants to give you something.",
        };

        // ------------------------------------------------------------------ places

        const float BridgeTurn = 66.43f;
        /// On the bridge: x towards the sea (the rails are at 1.6), z along it, -9 at the village end.
        static Vector3 OnBridge(float x, float z)
        {
            float q = BridgeTurn * Mathf.Deg2Rad; var w = Volt.World(45.5f + Mathf.Cos(q) * x + Mathf.Sin(q) * z, -27.5f - Mathf.Sin(q) * x + Mathf.Cos(q) * z); float k = z / 9f;
            return Puppet.Ground(new Vector3(w.x, 6.06f + 0.9f * Mathf.Max(0f, 1f - k * k) + 0.2f, w.y));
        }
        static Vector3 BridgeWay(float x, float z) => Flat(OnBridge(x, z) - OnBridge(0f, 0f)).normalized;
        static Vector3 ToSea => BridgeWay(1f, 0f);
        static Vector3 V9(string n) => VoltPlaces9.At(n);
        static Vector3 OnV(Vector2 l) => OnVolt(l.x, l.y);
        /// The things themselves (VoltPlaces9.At gives the spot in front of them).
        static Vector3 KettleAt => OnV(VoltPlaces9.Fire);
        static Vector3 TableAt => OnV(VoltPlaces9.Table);
        static Vector3 OnVolt(float x, float y) { var w = Volt.World(x, y); return OnGround(new Vector3(w.x, 0f, w.y)); }
        /// The bit of beach beside the dock where things are pulled ashore: the last dry step.
        const float ShoreX = 5.7f; static float shoreY = float.NaN;
        static Vector3 Shore(float x = ShoreX, float inland = 0f)
        {
            if (float.IsNaN(shoreY)) { shoreY = -70f; for (int i = 0; i < 80; i++) { var w = Volt.World(ShoreX, shoreY); if (Island.Height(w.x, w.y) < 0.35f) break; shoreY -= 0.2f; } }
            return OnVolt(x, shoreY + inland);
        }
        static Vector3 Outward => Dir3(Volt.outward);
        static Vector3 VRight => Dir3(Volt.Right);
        static Vector3 LampFoot => Set9 != null && Set9.NellLamp != null ? Set9.NellLamp.position : OnBridge(1.86f, 1.5f);
        static Vector3 LampGlass => LampFoot + Vector3.up * 2.2f - ToSea * 0.35f + BridgeWay(0f, 1f) * 0.62f;
        static Vector3[] LampWire { get { var w = Set9 != null ? Set9.WirePath : null; if (w != null && w.Length > 1) return w; var a = LampFoot + Vector3.up * 3.6f; var s = Volt.World(61.2f, -62.6f); return new[] { a, new Vector3(s.x, 0f, s.y) }; } }
        static Vector3 FarRock { get { if (Set9 != null && Set9.Rock != null) return Set9.Rock.position; var w = Volt.World(VoltPlaces9.FarRock); return new Vector3(w.x, 0f, w.y); } }
        static Vector3 PoleTip(int i) => Set9 != null ? Set9.Pole(i) : V9(i == 0 ? "pole1" : "pole2") + Vector3.up * 12.9f;
        static bool VNear(Vector3 p, float r) => Flat(p - PlayerController.I.transform.position).magnitude < r;
        static bool VHigh => PlayerController.I.transform.position.y > 3f;
        static bool VLive => GameLoop.I != null && GameLoop.I.State == RunState.Running && (Cutscene.I == null || !Cutscene.I.Blocking);

        // ------------------------------------------------------------------ her knock: two quick, a pause, one

        /// 0..1: how far the lamp dips and the rod nods, t seconds after the knock began.
        static float KnockK(float t) { float k = 0f; foreach (float a in VoltSound.Knock) { float d = t - a; if (d >= 0f && d < 0.3f) k = Mathf.Max(k, d < 0.05f ? d / 0.05f : 1f - (d - 0.05f) / 0.25f); } return k; }
        static void LampAt(float k) { if (Set9 != null) Set9.Lamp(k); }
        /// Somebody knocks. p: the arm goes with it. lamp: the lamp blinks with it.
        static IEnumerator Knocks(bool lamp, Puppet p = null, float volume = 0.7f, float pitch = 1f)
        {
            if (p != null) p.Do(Gest.Knock, 1.4f); int n = 0;
            for (float t = 0f; t < 1.35f; t += Time.deltaTime) { while (n < 3 && t >= VoltSound.Knock[n]) { VoltSound.Play("sfx_knock", volume, pitch); n++; } if (lamp) LampAt(1f - 0.85f * KnockK(t)); yield return null; }
            if (lamp) LampAt(1f);
        }

        // ------------------------------------------------------------------ what you play

        float vRest, vWorldT, lampT = 9f, lampEvery = 7f, bend; bool vplay, laid; int vClicks, vThrows, vCaught; string vHit; readonly List<string> vMine = new List<string>();
        void VThrown(string id) { vHit = id; vThrows++; }
        void VCaught(string id) { vCaught++; }
        void VKnocked() { vClicks++; }
        void Listen(bool on)
        {
            VoltRod.Caught -= VCaught; VoltRod.Thrown -= VThrown; VoltRod.Knock -= VKnocked; vHit = null; vThrows = vCaught = vClicks = 0;
            if (on) { VoltRod.Caught += VCaught; VoltRod.Thrown += VThrown; VoltRod.Knock += VKnocked; }
        }
        RodTargets.Target Mine(string id, Func<Vector3> at, float reach, RodKind kind = RodKind.Thing) { if (!vMine.Contains(id)) vMine.Add(id); return RodTargets.Add(id, at, reach, kind); }
        /// Everything of ours off the rod.
        void Unplay() { DropLine(); foreach (var id in vMine) RodTargets.Remove(id); vMine.Clear(); VoltRod.Wait = 1f; bend = 0f; Listen(false); vplay = false; }
        /// The test menu has jumped (called by UnderReset, which has already stopped all scenes).
        void VoltReset()
        {
            Unplay(); VoltGuard.Staged -= GuardShout; VoltGuard.Stop(); VoltGuard.Stage = 0; VoltSky.Quiet = false; Boat.Blue = false; if (Set9 != null) Set9.Rage = 1f; vHeld = false; vRest = 1f; vWorldT = 0f; lampT = 9f; foreach (var g in vProps) if (g != null) Destroy(g); vProps.Clear();
        }
        /// For the test menu: one of the two long films at once.
        public void VoltFilm(string name) { var cs = Cutscene.I; if (cs == null || asking) return; VRun(FilmNow(cs, name)); }
        IEnumerator FilmNow(Cutscene cs, string name) { yield return Clear(cs); cs.Begin(); yield return cs.FadeTo(1f, 0.3f, Color.black); yield return name == "home" ? HomeFilm(cs) : EveningFilm(cs); }
        void VPlay(IEnumerator play) { vplay = true; Listen(true); StartCoroutine(play); }
        void VRun(IEnumerator scene) { Unplay(); vRest = 2f; Run(scene); }
        /// Things made for a film; put away by it, or by the test menu when it jumps out of the middle.
        readonly List<GameObject> vProps = new List<GameObject>();
        Transform Prop(string name) { var g = new GameObject(name); vProps.Add(g); return g.transform; }

        static void Shout(string who, string text) => FishingController.I?.Call(who, text, 1.8f + text.Length * 0.05f);
        /// Waits, but the clock stands still while the game does.
        static IEnumerator Live(float seconds) { for (float t = 0f; t < seconds; ) { if (VLive) t += Time.deltaTime; yield return null; } }
        IEnumerator Later(float seconds, string who, string text) { yield return Live(seconds); Shout(who, text); }
        /// A talk with E is still going on: let them finish.
        static IEnumerator Hush() { for (float t = 0f; t < 7f && Villager.Line.Length > 0; t += Time.deltaTime) yield return null; }

        /// The line hangs over the lamp wire and feels it, until it is let go.
        void LayLine() { laid = true; vClicks = 0; lampT = 99f; VoltRod.Wire(LampWire, () => Mathf.Max(bend, KnockK(lampT))); }
        void DropLine() { if (!laid) return; laid = false; VoltRod.Unwire(); }

        // ------------------------------------------------------------------ every frame, and after loading

        void VoltTick(bool idle)
        {
            if (!Done("volt") || Now < Stage.Boat) return; VoltRod.On = Done("vfork"); if (Boat.Blue != Done("blue")) Boat.Blue = Done("blue"); if (Done("home")) FarLight.Wake();
            if (VoltGuard.Playing && !asking && !vplay) return;      // the finale from the test menu: nobody tidies the stage meanwhile
            if (Isles.Here.id != "volt" || Set9 == null) { if (vHeld) { vHeld = false; VoltSky.Quiet = false; } return; }
            var step = Vs; float dt = Time.deltaTime; if (asking || vplay) still = 0f;
            if (!asking) { LampLife(step, dt); if ((vWorldT -= dt) <= 0f) { vWorldT = 0.6f; VoltWorld(); } }
            if (!asking && !vplay) { if (step == VStep.Gift) Beach(0f); else if (step == VStep.Plank) Float(0f); }     // they lie or float where the story wants them, every frame
            if (asking || vplay) return; vRest -= dt; if (!idle || vRest > 0f || !VLive) return;
            switch (step)
            {
                case VStep.Ask: var r = Villager.Named("Rook"); if (r != null && VNear(r.transform.position, 4.4f)) VRun(AskScene()); break;
                case VStep.Plank: if (VNear(Shore(), 45f)) VPlay(PlankPlay()); break;
                case VStep.Kite: if (VNear(V9("lamp"), 16f) && VHigh) VPlay(KitePlay()); break;
                case VStep.Fork: if (VNear(V9("kettle"), 5.4f)) VRun(ForkScene()); break;
                case VStep.Kettle: if (VNear(V9("kettle"), 40f)) VPlay(KettlePlay()); break;
                case VStep.Free: VPlay(FreePlay()); break;
                case VStep.Plate: if (VNear(V9("table"), 4.8f)) VRun(PlateScene()); break;
                case VStep.Bite: if (VNear(V9("lamp"), 9f) && VHigh) VPlay(BitePlay()); break;
                case VStep.Fetch: var k = Villager.Named("Rook"); if (k != null && VNear(k.transform.position, 4.6f)) VRun(FetchScene()); break;
                case VStep.Show: if (VNear(V9("lamp"), 14f) && VHigh) VPlay(ShowPlay()); break;
                case VStep.Meet: if (VNear(V9("winch"), 7f) && VHigh) VRun(JobsScene()); break;
                case VStep.Poles: if (VNear(V9("winch"), 26f)) VPlay(PolesPlay()); break;
                case VStep.Boat: if (VNear(V9("winch"), 2.3f) && VHigh) VRun(BoatScene9()); break;
                case VStep.Gift: if (VNear(Shore(ShoreX - 1f, 1f), 5.2f)) VRun(GiftScene()); break;
                case VStep.Over: BoatHome(); vRest = 3f; break;
            }
        }

        /// The third lamp on the bridge. Until she is home it knocks; afterwards it burns, and very rarely Wick has been there.
        void LampLife(VStep step, float dt)
        {
            lampT += dt; bool much = step is VStep.Kite or VStep.Plate or VStep.Bite or VStep.Fetch or VStep.Show; bool night = WorldClock.I == null || WorldClock.I.Hour > 19f || WorldClock.I.Hour < 6f;
            if (!laid && step != VStep.Gift && lampT > lampEvery && (much || night || step == VStep.Over)) { lampT = 0f; lampEvery = step == VStep.Over ? Random.Range(200f, 420f) : much ? 6.5f : Random.Range(16f, 26f); if (much && VNear(LampFoot, 22f)) StartCoroutine(Knocks(false, null, 0.22f)); }
            LampAt(1f - 0.85f * Mathf.Max(bend > 0f ? 0.5f + 0.5f * Mathf.Sin(Time.time * 13f) : 0f, KnockK(lampT)));
        }

        bool vHeld; readonly HashSet<string> vStands = new HashSet<string>();
        void Stand(string who, Vector3 at, Vector3 look, bool happy = false)
        {
            vStands.Add(who); var v = Villager.Named(who); if (v == null || v.Acting) return; if (v.Posted && Flat(v.transform.position - at).magnitude < 0.5f) return;
            bool far = !VNear(at, 40f) && !VNear(v.transform.position, 40f); if (!far && (Villager.Watched(v.transform.position) || Villager.Watched(at) || VNear(at, 1.2f))) return; v.Post(at, look, happy);
        }
        static readonly string[] VFolk = { "Rook", "Wick", "Sable", "Tama", "Nell" };

        /// The island as the story has left it: what stands where, who waits where, and whether the sky is quiet.
        void VoltWorld()
        {
            var g = Set9; if (g == null) return; var step = Vs; bool home = Done("home"), blue = Done("blue"); void See(Transform t, bool on) { if (t != null && t.gameObject.activeSelf != on) t.gameObject.SetActive(on); }
            See(g.Plank, step == VStep.Plank); See(g.Kite, step <= VStep.Kite); g.Wire(!home); g.Winched(Done("goodnight") && !blue); g.Rower(!home); g.Storm(home ? 0f : 1f); g.Far(Done("bite") && !home ? 1f : 0f);
            See(g.Blue, step == VStep.Gift); NellHere(home);
            // the quiet night: no thunder, and it does not get light before you have understood it
            bool hold = step is VStep.Plate or VStep.Bite or VStep.Fetch or VStep.Show; if (hold || vHeld) { vHeld = hold; VoltSky.Quiet = hold; g.Rage = hold ? 0f : 1f; }
            var clock = WorldClock.I; if (hold && clock != null) { float h = clock.Hour; if (h > 4f && h < 20.5f) clock.SetHour(21.5f); else if (h > 2.6f && h <= 4f) clock.SetHour(2.2f); }
            vStands.Clear(); var lamp = V9("lamp"); var sea = OnBridge(0f, 0f) + ToSea * 30f;
            switch (step)
            {
                case VStep.Kite: Stand("Tama", OnBridge(0.5f, 3.2f), LampFoot); Stand("Wick", OnBridge(-0.9f, -5.5f), lamp); break;
                case VStep.Fork: case VStep.Kettle: case VStep.Free: Stand("Tama", Kettle9(1.9f, 35f), KettleAt); break;
                case VStep.Plate: Stand("Sable", TableSide(1.5f, 330f), TableAt); break;
                case VStep.Bite: case VStep.Fetch: Stand("Wick", OnBridge(-0.9f, 2.6f), LampFoot); break;
                case VStep.Show: Stand("Wick", OnBridge(-0.9f, 4f), LampFoot); Stand("Rook", OnBridge(0.3f, 0.2f), LampFoot); break;
                case VStep.Meet: case VStep.Poles: case VStep.Boat: Stand("Rook", V9("winch"), sea); Stand("Sable", OnBridge(-1f, -5.4f), sea); Stand("Tama", OnBridge(0.9f, 4.4f), sea); Stand("Wick", OnBridge(-0.9f, 2.4f), LampFoot); break;
                case VStep.Gift: Stand("Nell", Shore(ShoreX - 1.5f, 0.7f), Shore(ShoreX, 4f), true); Stand("Rook", Shore(ShoreX + 1.6f, 1.2f), Shore(ShoreX, -1f), true); break;
            }
            foreach (var n in VFolk) if (!vStands.Contains(n)) { var v = Villager.Named(n); if (v != null && v.Posted && !v.Acting) v.Home(); }
        }

        static void NellHere(bool on) { var n = Set9 != null ? Set9.nell : null; if (n != null && !n.Acting && n.gameObject.activeSelf != on) Set9.NellHere(on); }
        /// The same at once, behind black: the stage as the keys have it, then what this scene adds.
        void Fit9() { if (Set9 != null) { Set9.Fit(); VoltWorld(); } }
        /// Round the kettle, `far` off it; turn 0 is the side towards the middle of the island.
        static Vector3 Kettle9(float far, float turn) { var k = KettleAt; return OnGround(k + Quaternion.Euler(0f, turn, 0f) * Flat(Volt.Centre3 - k).normalized * far); }
/// Round Sable's table: her stools stand at 0, 60, 120, 180 and 240, Nell's place (300) is free. So people stand in between, at 330, 30, 90, 150 or 210.
        static Vector3 TableSide(float far, float turn) => OnGround(TableAt + Quaternion.Euler(0f, Volt.Yaw + 20f + turn, 0f) * Vector3.forward * far);

        /// The blue boat with her nose on the sand. off: metres she is still away from there.
        static void Beach(float off)
        {
            var b = Set9 != null ? Set9.Blue : null; if (b == null) return; b.gameObject.SetActive(true); var p = Shore() + Outward * (1.55f + off); float dry = Mathf.Clamp01(1f - off / 1.6f); p.y = Mathf.Lerp(Waves.Height(p.x, p.z) + 0.06f, 0.2f, dry);
            b.SetPositionAndRotation(p, Quaternion.LookRotation(-Outward) * Quaternion.Euler(-4f * dry + (1f - dry) * Mathf.Sin(Time.time * 1.7f) * 2f, 0f, (1f - dry) * Mathf.Sin(Time.time * 1.2f) * 3f));
        }
        /// The plank: 0 where it floats past, 1 on the sand before Rook's feet. On the water the stage rocks it; on the sand it lies still.
        static void Float(float u)
        {
            var p = Set9 != null ? Set9.Plank : null; if (p == null) return; p.gameObject.SetActive(true); var a = Set9.Drift(0.86f + 0.1f * Mathf.Sin(Time.time * 0.1f)); var b = Shore(ShoreX + 0.3f, 0.55f); var at = Vector3.Lerp(a, b, u); float land = Mathf.InverseLerp(0.88f, 1f, u); at.y = Mathf.Lerp(0f, b.y + 0.06f, land);
            p.SetPositionAndRotation(at, Quaternion.Euler(0f, YawAt(Vector3.zero, Outward) + 90f + 80f * (1f - u), 0f)); Still(p, land);
        }
        /// Takes the plank out of the waves' hands (after the stage has moved it): 1 lies exactly where we put it.
        static void Still(Transform p, float k) { var body = p != null ? p.Find("Body") : null; if (body == null || k <= 0f) return; body.position = Vector3.Lerp(body.position, p.position, k); body.rotation = Quaternion.Slerp(body.rotation, p.rotation, k); }

        /// After the story your boat waits here, however far she has drifted.
        void BoatHome() { var b = Boat.I; if (b == null || b.Aboard || b.Wrecked) return; var at = Volt.Berth; if (Flat(b.transform.position - at).magnitude < 45f || Villager.Watched(b.transform.position) || Villager.Watched(at)) return; b.Warp(at, Volt.BerthYaw); }

        /// A coloured light far out over the sea that never goes off. The storm stood in front of it for years. Seen on clear nights from Thunder Isle and its water.
        class FarLight : MonoBehaviour
        {
            static FarLight me; Transform core, halo; Material a, b; float seen;
            public static void Wake() { if (me == null && VoltSky.I != null && VoltSky.I.dot != null) me = new GameObject("FarLight").AddComponent<FarLight>(); }
            /// Which way it lies from here. It is so far off that it does not move when you do.
            public static Vector3 Way => Flat(VRight * 0.6f + Outward * 0.8f).normalized;
            void Start() { core = Quad("Core", out a); halo = Quad("Halo", out b); }
            Transform Quad(string n, out Material m)
            {
                var g = GameObject.CreatePrimitive(PrimitiveType.Quad); g.name = n; Destroy(g.GetComponent<Collider>()); g.transform.SetParent(transform, false); var r = g.GetComponent<MeshRenderer>(); m = new Material(VoltSky.I.dot); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; return g.transform;
            }
            void OnDestroy() { if (a != null) Destroy(a); if (b != null) Destroy(b); }
            static void Paint(Material m, Color c) { if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c); if (m.HasProperty("_Color")) m.SetColor("_Color", c); }
            void LateUpdate()
            {
                var cam = Camera.main; if (cam == null || core == null) return; var e = cam.transform.position; float dark = DayCycle.I != null ? DayCycle.I.NightGlow : 0f; bool clear = Weather.I == null || Weather.I.Here is WeatherKind.Clear or WeatherKind.Cloudy; bool on = Done("home") && clear && Isles.Away(Volt, e.x, e.z) < 900f;
                seen = Mathf.MoveTowards(seen, on ? Mathf.InverseLerp(0.35f, 0.85f, dark) : 0f, Time.deltaTime * 0.4f); core.gameObject.SetActive(seen > 0.01f); halo.gameObject.SetActive(seen > 0.01f); if (seen <= 0.01f) return;
                // slowly from one colour into the next, never off
                float t = Time.time * 0.11f; var c = Color.HSVToRGB(Mathf.Lerp(0.52f, 0.94f, 0.5f + 0.5f * Mathf.Sin(t)), 0.72f, 1f); var p = e + Way * 330f; p.y = e.y + 8f; var turn = Quaternion.LookRotation(p - e);
                core.SetPositionAndRotation(p, turn); core.localScale = new Vector3(13f, 8f, 1f); halo.SetPositionAndRotation(p + Vector3.up * 1.5f, turn); halo.localScale = new Vector3(96f, 40f, 1f); Paint(a, Color.Lerp(c, Color.white, 0.35f) * seen); Paint(b, c * (0.55f * seen));
            }
        }

        // ------------------------------------------------------------------ what they say in between

        string[] VoltTalk(string who)
        {
            if (!Done("volt")) return null;
            if (Done("blue"))
            {
                var b = Boat.I; if (who != "Rook" || b == null || asking || !(b.Needs(Volt) is Boat.Service.Raise or Boat.Service.Mend)) return null;
                b.Mend(); b.Warp(Volt.Berth, Volt.BerthYaw); FxLibrary.Splash(Volt.Berth, 1.2f); AudioHub.Play(AudioHub.Thud, 0.5f, 1.2f); SaveGame.Save(); return new[] { "She's got holes in her. I've got planks." };
            }
            string s = VoltSays(who); if (s == null) return null; bool tense = Vs >= VStep.Plate || who == "Rook" && Vs == VStep.Ask; return tense || Nag(who) ? new[] { s } : null;
        }
        static string VoltSays(string who) => (Vs, who) switch
        {
            (VStep.Ask, "Rook") => "Mind the third step.", (VStep.Ask, "Wick") => "A boat? Ask Rook. He's down at the harbour, with his planks.", (VStep.Ask, "Sable") => "Nobody rows out from here, dear. If you want a boat, ask Rook.",
            (VStep.Ask, "Tama") or (VStep.Plank, "Tama") => "Rook HAD a boat! It's in lots of little pieces now!", (VStep.Plank, "Rook") => "That plank. Quick, before it floats off.",
            (VStep.Kite, "Tama") => "It's right THERE! Throw your line over the wire!", (VStep.Kite, "Wick") => "Tama's kite? It's been up there since Tuesday. The lamp likes the company.", (VStep.Kite, "Rook") => "I've got planks to count.", (VStep.Kite, "Sable") => "That kite went round my ear twice. I hear everything up here, dear.",
            (VStep.Fork, "Wick") or (VStep.Kettle, "Wick") => "Tama's making tea? Stand well back. Further.", (VStep.Kettle, "Tama") or (VStep.Free, "Tama") => "Up at the cloud! Not at ME!", (VStep.Fork, "Rook") or (VStep.Kettle, "Rook") or (VStep.Free, "Rook") => "Is that Tama's kettle? ...I didn't see it. I didn't see anything.",
            (VStep.Fork, "Sable") or (VStep.Kettle, "Sable") or (VStep.Free, "Sable") => "Tama asked me what boils faster, water or lightning. I said soup.",
            (VStep.Plate, "Rook") or (VStep.Bite, "Rook") => "Not now.", (VStep.Plate, "Tama") => "He never says. Ask Sable. She was there.", (VStep.Plate, "Wick") => "Rook's a good bird. He counts his planks, and we let him.",
            (VStep.Bite, "Wick") => "Put your line on the wire. It doesn't mind.", (VStep.Bite, "Sable") => "I can't see the bridge from here, dear. You go and look.", (VStep.Bite, "Tama") => "I can't sleep! I drank the SKY!",
            (VStep.Fetch, "Wick") => "I'm not leaving this lamp. You go and get Rook.", (VStep.Fetch, "Sable") or (VStep.Show, "Sable") => "Somebody knocked back? Go and get Rook. Don't run. ...Yes. Run.", (VStep.Fetch, "Tama") or (VStep.Show, "Tama") => "Who's out there? Is it a PIRATE?",
            (VStep.Show, "Rook") => "Give me a moment.", (VStep.Show, "Wick") => "Put your line on the wire. For him.",
            (VStep.Meet, "Wick") => "Every night, for three years. And I said I liked it.", (VStep.Meet, "Tama") => "Nell's ALIVE! Did you know? I'm telling EVERYBODY!", (VStep.Meet, "Sable") => "He's been hammering since it got light. Go up to the bridge, dear.",
            (VStep.Poles, "Rook") => "The two old poles by the sea. Fill them both.", (VStep.Poles, "Sable") => "Big swing, dear. They're a long way off.", (VStep.Poles, "Tama") => "Hit the far one! Hit the FAR one!", (VStep.Poles, "Wick") => "If a pole glows, it's full. Even I can see that from here.",
            (VStep.Boat, "Rook") => "Come to the winch when you're ready. I've been ready for three years.", (VStep.Boat, "Sable") => "One beat, one turn. I'm shaking, dear. Don't tell anybody.", (VStep.Boat, "Tama") => "I haven't blinked since LUNCH!", (VStep.Boat, "Wick") => "When the lamp goes out, that's her.",
            (VStep.Gift, "Rook") => "She's at the harbour. She's telling the boat off.", (VStep.Gift, "Wick") => "Nell's asking for you. Down at the harbour.", (VStep.Gift, "Sable") => "Go and see Nell, dear. She's got something for you.", (VStep.Gift, "Tama") => "Nell wants you! At the HARBOUR! Can I come?",
            _ => null,
        };

        // ------------------------------------------------------------------ tools for these scenes

        /// Black, everybody off the stage, you on your mark. Then the people are put where they belong and the picture opens.
        IEnumerator Black(Cutscene cs, Vector3 you, Vector3 look, float hour = -1f)
        {
            if (!cs.Blocking) yield return Clear(cs); cs.Begin(); if (cs.Fade < 0.97f) yield return cs.FadeTo(1f, 0.5f, Cutscene.Night); Puppet.ReleaseAll(); cs.LookOff(); cs.Lit(null); framed = null; if (hour >= 0f) WorldClock.I?.SetHour(hour);
            PlayerController.I.Warp(you + Vector3.up * 0.1f, YawAt(you, look)); Fit9(); for (int i = 0; i < 4; i++) yield return null;
        }
        /// Over: everybody home, the note changes, and whoever waits for you next is already there.
        IEnumerator Done9(Cutscene cs, Vector3 look) { Fit9(); yield return Exit(cs, look); asking = false; vRest = 1.5f; vWorldT = 0f; VoltWorld(); News(""); }
        /// Somebody is missing on the stage: leave quietly, and try again in a while.
        void Nobody(Cutscene cs) { Curtain(cs); asking = false; vRest = 6f; }
        bool NoFilm(Cutscene cs, params string[] keys) { if (cs != null) return false; foreach (var k in keys) Mark(k); asking = false; SaveGame.Save(); return true; }

        /// Smoke does not shine: no light spot and no bright rim.
        static void Matt(Transform all) { var b = new MaterialPropertyBlock(); foreach (var r in all.GetComponentsInChildren<Renderer>()) { r.GetPropertyBlock(b); b.SetFloat("_SpecStrength", 0f); b.SetFloat("_RimStrength", 0f); b.SetFloat("_RampSmooth", 0.7f); r.SetPropertyBlock(b); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; } }
        List<Transform> vSmoke;
        /// Grey clouds low over the water that slowly thin out.
        void Smoke(Vector3 at, Vector3 along, float wide, int n, float seconds)
        {
            var all = Prop("Smoke9"); vSmoke = new List<Transform>();
            for (int i = 0; i < n; i++) { float a = i * 2.399f, r = wide * Mathf.Sqrt((i + 0.5f) / n); var p = at + along * (Mathf.Cos(a) * r) + Vector3.Cross(Vector3.up, along) * (Mathf.Sin(a) * r * 0.45f) + Vector3.up * (0.1f + 1.3f * Mathf.Repeat(i * 0.37f, 1f)); vSmoke.Add(PropKit.Part(all, PrimitiveType.Sphere, p, new Vector3(1.5f, 0.85f, 1.5f) * Random.Range(1.2f, 2.6f), Vector3.zero, Color.Lerp(new Color(0.42f, 0.4f, 0.5f), new Color(0.62f, 0.6f, 0.68f), Random.value), false).transform); }
            Matt(all); StartCoroutine(Drift(all, vSmoke, along, seconds));
        }
        static IEnumerator Drift(Transform all, List<Transform> l, Vector3 along, float seconds)
        {
            var size = new List<Vector3>(); foreach (var t in l) size.Add(t.localScale);
            for (float s = 0f; s < seconds && all != null; s += Time.deltaTime) { for (int i = 0; i < l.Count; i++) if (l[i] != null) { float k = Mathf.Clamp01((s / seconds - 0.35f * (i / (float)l.Count)) / 0.65f); l[i].localScale = size[i] * (1f - Mathf.SmoothStep(0f, 1f, k)); l[i].position += (along * ((0.1f + 0.05f * (i % 3)) * (i % 2 == 0 ? 1f : -1f)) + Vector3.up * 0.16f) * Time.deltaTime; } yield return null; }
            if (all != null) Destroy(all.gameObject);
        }
        /// A white puff of steam.
        IEnumerator Steam(Vector3 at, int n = 9)
        {
            var all = Prop("Steam9"); var l = new List<(Transform t, Vector3 v, float s)>(); for (int i = 0; i < n; i++) l.Add((PropKit.Part(all, PrimitiveType.Sphere, at, Vector3.zero, Vector3.zero, new Color(0.93f, 0.92f, 0.96f), false).transform, new Vector3(Random.Range(-1f, 1f), Random.Range(1.4f, 3.2f), Random.Range(-1f, 1f)), Random.Range(0.4f, 0.95f)));
            Matt(all); for (float t = 0f; t < 2.4f && all != null; t += Time.deltaTime) { float k = Mathf.Sin(Mathf.Clamp01(t / 2.4f) * Mathf.PI); foreach (var x in l) { x.t.position += x.v * (Time.deltaTime * Mathf.Exp(-t)); x.t.localScale = Vector3.one * (x.s * k); } yield return null; } if (all != null) Destroy(all.gameObject);
        }

        /// A rod to hold in a film: one bent piece, the thick end between the paws, the line up to the wire.
        Transform FilmRod(Puppet p, Vector3 to, out LineRenderer line)
        {
            var g = Prop("Rod9"); Color wood = new Color(0.5f, 0.33f, 0.22f); Vector3 a = Vector3.zero, d = new Vector3(0f, 0.6f, 0.8f);
            for (int i = 0; i < 9; i++) { float r = Mathf.Lerp(0.024f, 0.009f, i / 8f); PropKit.Part(g, PrimitiveType.Capsule, a + d * 0.11f, new Vector3(r * 2f, 0.125f, r * 2f), Quaternion.FromToRotation(Vector3.up, d).eulerAngles, wood, false); a += d * 0.22f; d = (d + new Vector3(0f, 0.012f * i, -0.004f * i)).normalized; }
            var tip = new GameObject("Tip").transform; tip.SetParent(g, false); tip.localPosition = a; var skin = g.GetComponentInChildren<MeshRenderer>(); line = g.gameObject.AddComponent<LineRenderer>(); line.positionCount = 2; line.startWidth = line.endWidth = 0.012f; line.useWorldSpace = true; if (skin != null) line.sharedMaterial = skin.sharedMaterial; line.startColor = line.endColor = new Color(0.93f, 0.9f, 0.98f); Grip(g, p, to, line); return g;
        }
        /// Both paws on the rod, held low before the chest.
        static void Grip(Transform rod, Puppet p, Vector3 to, LineRenderer line, float shake = 0f)
        {
            if (rod == null || p == null) return; var f = Flat(to - p.Feet); f = f.sqrMagnitude > 0.01f ? f.normalized : p.Front; var turn = Quaternion.LookRotation(f) * Quaternion.Euler(8f + shake * 14f + Mathf.Sin(Time.time * 37f) * shake * 3f, 0f, Mathf.Sin(Time.time * 29f) * shake * 2f); rod.SetPositionAndRotation(p.Feet + Vector3.up * (0.6f * p.size) + f * (0.27f * p.size) + Vector3.Cross(Vector3.up, f) * (0.1f * p.size), turn);
            p.PoseL = p.PoseR = new Paw(0.12f, 0.62f, 0.36f, new Vector3(-0.8f, 0f, 0.2f), curl: 0.85f); p.GripR = rod.position; p.GripL = rod.position + turn * new Vector3(0f, 0.6f, 0.8f) * (0.27f * p.size); var tip = rod.Find("Tip"); if (line != null && tip != null) { line.SetPosition(0, tip.position); line.SetPosition(1, to); }
        }

        /// Where a line can be laid over the wire: a few steps out from the lamp.
        static Vector3 WireNear() => AlongWire(0.028f);
        /// The point u (0..1) of the way along the wire.
        static Vector3 AlongWire(float u) { var w = LampWire; float all = 0f; for (int i = 1; i < w.Length; i++) all += Vector3.Distance(w[i - 1], w[i]); float d = Mathf.Clamp01(u) * all; for (int i = 1; i < w.Length; i++) { float l = Vector3.Distance(w[i - 1], w[i]); if (d <= l || i == w.Length - 1) return Vector3.Lerp(w[i - 1], w[i], l > 0f ? d / l : 0f); d -= l; } return w[0]; }

        // ------------------------------------------------------------------ 1. not blue

        IEnumerator AskScene()
        {
            var cs = Cutscene.I; if (NoFilm(cs, "vask")) yield break; yield return Hush(); yield return Clear(cs); var r = Meet(cs, "Rook", out bool walks, 1.8f, true); if (r == null) { Nobody(cs); yield break; }
            var y = You; cs.Look(Cutscene.Tone.Cold); r.Feel(Mood.Weary); Two(cs, y, r, 1.9f, 38f); yield return cs.Hold(walks ? 1.8f : 1f); framed = null; partner = "Rook";
            yield return Talk(cs,
                L("You", "Rook, I need a boat. Have you got one?").M(Mood.Calm).C(Cutscene.Cut.Close),
                L("Rook", "A boat? Out there lightning hits the tallest thing. That would be you.").M(Mood.Stern).G(Gest.PointUp).C(Cutscene.Cut.Over),
                L("You", "I could duck.").M(Mood.Calm).G(Gest.Shrug).C(Cutscene.Cut.Close),
                L("Rook", "I ducked.").M(Mood.Weary).C(Cutscene.Cut.Close));
            yield return React(cs, y, r.Face, Mood.Worried, Gest.None, 1.2f);
            // a plank. He forgets that you are there
            bool drifts = true; IEnumerator Bob() { while (drifts) { Float(0f); yield return null; } } StartCoroutine(Bob()); var plank = Set9 != null && Set9.Plank != null ? Set9.Plank.position : Shore() + Outward * 10f;
            r.Look(plank); r.Feel(Mood.Worried); r.Do(Gest.Gasp, 1f); framed = null; Close(cs, r, plank, 1.1f); yield return cs.Hold(1f);
            cs.Look(plank - Outward * 4.6f + VRight * 2.2f + Vector3.up * 1.7f, plank, 36f); cs.Lit(null); cs.Blur = 0.3f; yield return cs.Hold(1.9f); y.Look(plank);
            yield return Talk(cs, L("Rook", "Wait. A plank. Over there. Can you get it in with that rod?").M(Mood.Worried).G(Gest.Point, plank).To("You").C(Cutscene.Cut.Close));
            y.Look(r); y.Do(Gest.Nod, 1.2f); Medium(cs, y, plank); yield return cs.Hold(1.1f); drifts = false; Mark("vask"); yield return Done9(cs, plank);
        }

        IEnumerator PlankPlay()
        {
            float u = 0f, near = 0f; bool on = false, said = false; var t = Mine("plank", () => Set9 != null && Set9.Plank != null ? Set9.Plank.position + Vector3.up * 0.15f : Shore() + Outward * 10f, 1.7f);
            t.Hooked = () => on = true; t.LetGo = () => on = false; t.Pulled = d => u += 0.055f * Mathf.Clamp(d.magnitude, 0.4f, 2f);
            while (u < 1f && Vs == VStep.Plank)
            {
                if (VLive) { if (VNear(Shore(), 45f)) near += Time.deltaTime; if (on) { u += Time.deltaTime * 0.03f; if (!said) { said = true; Shout("Rook", "Slowly. Don't turn it over. I'll do that."); } } else if (near > 90f) u += Time.deltaTime * 0.08f; }       // in the end the waves bring it
                Float(Mathf.Clamp01(u)); yield return null;
            }
            Unplay(); if (Vs != VStep.Plank) yield break; asking = true; FishingController.I?.ResetLine(); AudioHub.Play(AudioHub.Thud, 0.6f, 1.1f); for (float k = 0f; k < 0.4f; k += Time.deltaTime) { Float(1f); yield return null; } VRun(PlankScene());
        }

        IEnumerator PlankScene()
        {
            var cs = Cutscene.I; if (NoFilm(cs, "vplank")) yield break; var p = Shore(ShoreX + 0.3f, 0.55f); var inn = -Outward; var rr = VRight; yield return Black(cs, OnGround(p + inn * 1.5f - rr * 1.7f), p); if (Cast("Rook") == null) { Nobody(cs); yield break; }
            var plank = Set9 != null ? Set9.Plank : null; Float(1f); bool lies = true; IEnumerator Lie() { while (lies && plank != null) { Still(plank, 1f); yield return null; } } StartCoroutine(Lie()); Vector3 at = plank != null ? plank.position : p; var flat = plank != null ? plank.rotation : Quaternion.identity; Survey(p, Outward, 20f); var y = Enter(cs, p); moved_ = true; var r = Put("Rook", OnGround(p + inn * 0.75f), p, Mood.Worried); y.Look(p); r.Look(p); partner = "Rook"; side = rr;
            cs.Score("cue_strange", 0.35f); cs.Look(Cutscene.Tone.Cold); cs.Look(p + rr * 3.3f + Outward * 1.7f + Vector3.up * 1f, p + inn * 0.7f + Vector3.up * 0.8f, 44f); cs.Lit(() => r != null ? r.Face : p); cs.Blur = 0.4f; yield return cs.FadeTo(0f, 0.6f); r.Do(Gest.Bow, 6f); yield return cs.Hold(1.6f);
            // he holds his breath
            framed = null; Close(cs, r, p + Outward * 2f, 1.2f); yield return cs.Hold(1.7f); Close(cs, y, r.Face); yield return cs.Hold(1f);
            cs.Look(p + rr * 1.5f + Outward * 1.2f + Vector3.up * 0.95f, p + Vector3.up * 0.1f, 34f); cs.Lit(null); AudioHub.Play(AudioHub.Tick, 0.5f, 0.7f); for (float t = 0f; t < 1f && plank != null; t += Time.deltaTime / 1.5f) { float k = Mathf.SmoothStep(0f, 1f, t); plank.SetPositionAndRotation(at + Vector3.up * (Mathf.Sin(k * Mathf.PI) * 0.22f), flat * Quaternion.Euler(180f * k, 0f, 0f)); yield return null; }
            AudioHub.Play(AudioHub.Thud, 0.4f, 1.3f); yield return cs.Hold(0.9f); r.Feel(Mood.Calm); r.Do(Gest.Sigh, 1.8f); Cutscene.Sfx("sfx_sigh", 0.45f, 0.8f); Close(cs, r, y.Face, 1.15f); yield return cs.Hold(1.7f); cs.Score(null);
            yield return Talk(cs,
                L("Rook", "Not blue. Good.").M(Mood.Weary).C(Cutscene.Cut.Close),
                L("You", "Why not blue?").M(Mood.Calm).C(Cutscene.Cut.Over));
            yield return React(cs, r, y.Face, Mood.Sad, Gest.LookDown, 1.9f);
            yield return Talk(cs, L("Rook", "Thank you for the plank.").M(Mood.Stern).C(Cutscene.Cut.Close));
            var t9 = Put("Tama", OnGround(p + inn * 8.5f + rr * 2f), p, Mood.Excited); if (t9 != null)
            {
                t9.WalkTo(OnGround(p + inn * 1.9f + rr * 0.6f), 3.6f); y.Look(t9); r.Look(t9); cs.Look(p + Outward * 2.6f - rr * 2.6f + Vector3.up * 1.5f, p + inn * 1.7f + Vector3.up * 0.7f, 50f); cs.Lit(null); yield return cs.Hold(2.2f); partner = "Tama";
                yield return Talk(cs,
                    L("Tama", "You got a plank OUT! With a STRING! Can you get a kite?").M(Mood.Excited).G(Gest.ArmsUp).To("You").C(Cutscene.Cut.Close),
                    L("You", "Where is it?").M(Mood.Calm).C(Cutscene.Cut.Close),
                    L("Tama", "On the bridge! It's stuck on the lamp wire! Rook won't get it. Rook NEVER goes on the bridge.").M(Mood.Excited).G(Gest.Point, V9("bridge") + Vector3.up * 3f).To("You").C(Cutscene.Cut.Close));
            }
            yield return React(cs, r, V9("bridge"), Mood.Sad, Gest.None, 1.5f); partner = "Rook"; yield return Talk(cs, L("Rook", "I've got planks to count.").M(Mood.Stern).To("You").C(Cutscene.Cut.Close));
            Close(cs, y, r.Face); y.Feel(Mood.Worried); yield return cs.Hold(1.1f); yield return cs.FadeTo(1f, 0.4f, Cutscene.Night); lies = false; if (plank != null) plank.gameObject.SetActive(false); Mark("vplank"); yield return Done9(cs, V9("bridge") + Vector3.up * 2f);
        }

        // ------------------------------------------------------------------ 2. the lamp that bites

        IEnumerator KitePlay()
        {
            Shout("Tama", "There! Throw your line over the wire!"); var g = Set9; Vector3 At() => g != null && g.Kite != null ? g.Kite.position : LampFoot + Vector3.up * 3f; var t = Mine("kite", At, 2f, RodKind.Wire); t.Hooked = LayLine; t.LetGo = DropLine; bool gone = false; float near = 0f, felt = 0f; int stage = 0, since = 0;
            while (!gone && Vs == VStep.Kite)
            {
                if (VLive)
                {
                    float dt = Time.deltaTime; if (VNear(LampFoot, 24f)) near += dt; if (near > 110f) gone = true;       // the wind does it for you
                    if (!laid) { felt = 0f; bend = 0f; }
                    else
                    {
                        felt += dt; if (stage == 0 && felt > 1.7f) { stage = 1; felt = 0f; lampT = 0f; StartCoroutine(Knocks(false, null, 0.8f)); }                  // you keep still, and it bites
                        else if (stage == 1 && felt > 2.2f) { stage = 2; felt = 0f; Shout("Tama", "That lamp BIT you!"); }
                        else if (stage == 2 && felt > 2.4f) { stage = 3; felt = 0f; since = vClicks; Shout("Tama", "Now pull! Pull it DOWN!"); }
                        else if (stage == 3) { since = Mathf.Min(since, vClicks); bend = vClicks > since ? 0.35f : 0f; if (vClicks - since >= 2 || felt > 9f) gone = true; }
                    }
                }
                yield return null;
            }
            Unplay(); if (Vs != VStep.Kite) yield break; FishingController.I?.ResetLine(); VRun(KiteScene());
        }

        IEnumerator KiteScene()
        {
            var cs = Cutscene.I; if (NoFilm(cs, "vkite")) yield break; var g = Set9; var kite = g != null ? g.Kite : null; Vector3 from = kite != null ? kite.position : LampFoot + Vector3.up * 3f; var turn = kite != null ? kite.rotation : Quaternion.identity;
            yield return Black(cs, OnBridge(0f, -0.6f), OnBridge(0f, 4f)); var t = Put("Tama", OnBridge(0.4f, 1.6f), OnBridge(0f, -0.6f), Mood.Excited); if (t == null) { Nobody(cs); yield break; } g?.FreeKite();
            var along = BridgeWay(0f, 1f); Survey(OnBridge(0f, 0.5f), -ToSea, 18f); var y = Enter(cs, t.Feet); moved_ = true; y.At(OnBridge(0f, -0.6f), t.Feet); partner = "Tama"; var w = Put("Wick", OnBridge(0f, 6.4f), t.Feet, Mood.Calm); cs.Look(Cutscene.Tone.Gold); y.Look(from); t.Look(from);
            // down it comes, on the head that asked for it
            cs.Look(OnBridge(-1.1f, -3f) + Vector3.up * 1.6f, OnBridge(0.5f, 1.6f) + Vector3.up * 1.6f, 52f); cs.Lit(null); StartCoroutine(cs.FadeTo(0f, 0.3f)); AudioHub.Play(AudioHub.Snap, 0.5f, 1.2f); Vector3 Hat() => t.Face + Vector3.up * (0.3f * t.size) - t.Front * 0.12f; Quaternion Lie() => Quaternion.LookRotation(Vector3.up, t.Front) * Quaternion.Euler(8f, 0f, 12f);
            for (float k = 0f; k < 1f; k += Time.deltaTime / 1.1f) { if (kite != null) kite.SetPositionAndRotation(Vector3.Lerp(from, Hat(), k * k) + along * (Mathf.Sin(k * 9f) * 0.35f * (1f - k)), Quaternion.Slerp(turn, Lie(), k)); yield return null; }
            bool worn = true; IEnumerator Wear() { while (worn && kite != null && t != null) { kite.SetPositionAndRotation(Hat(), Lie()); yield return null; } } StartCoroutine(Wear()); AudioHub.Play(AudioHub.Plop, 0.7f, 0.8f); t.Hop(0.1f); t.Do(Gest.Gasp, 0.8f); y.Look(t); y.Do(Gest.Laugh, 1.6f); framed = null; Medium(cs, t, y.Face); yield return cs.Hold(1.7f);
            if (w != null)
            {
                w.WalkTo(OnBridge(-0.6f, 3.6f), 1.7f); t.Look(w); yield return Talk(cs, L("Tama", "Wick! Your lamp BITES!").M(Mood.Excited).G(Gest.Point, LampGlass).To("Wick").C(Cutscene.Cut.Close)); yield return cs.Hold(0.4f);
                yield return Talk(cs,
                    L("Wick", "Oh, that's only the one that stumbles. It blinks like that every night, about bedtime. I'd miss it.").M(Mood.Happy).To("You").C(Cutscene.Cut.Close),
                    L("You", "It pulled my line.").M(Mood.Worried).To("Wick").C(Cutscene.Cut.Close),
                    L("Wick", "It's an old lamp. They do all sorts of things.").M(Mood.Calm).G(Gest.Shrug).To("You").C(Cutscene.Cut.Close));
                y.Look(LampGlass); w.Look(LampGlass); Close(cs, y, LampGlass, 1.1f); yield return cs.Hold(1.6f); cs.Look(LampGlass - ToSea * 1.9f - along * 0.9f + Vector3.down * 0.25f, LampGlass, 34f); cs.Lit(null); yield return cs.Hold(1.6f);
            }
            yield return Talk(cs,
                L("Tama", "Now I've got a kite, a fork and a kettle. Do you know what that makes?").M(Mood.Excited).G(Gest.Hips).To("You").C(Cutscene.Cut.Close),
                L("You", "A mess?").M(Mood.Calm).To("Tama").C(Cutscene.Cut.Close),
                L("Tama", "TEA! Come up to the old tower! Bring the rod!").M(Mood.Excited).G(Gest.ArmsUp).To("You").C(Cutscene.Cut.Close));
            t.WalkTo(OnBridge(-0.9f, -8f), 3.4f); Medium(cs, y, t.Face); y.Do(Gest.Shrug, 1.4f); yield return cs.Hold(1.4f); yield return cs.FadeTo(1f, 0.4f, Cutscene.Night); worn = false; yield return null; if (kite != null) kite.gameObject.SetActive(false); Mark("vkite"); yield return Done9(cs, OnBridge(0f, -9f) + Vector3.up);
        }

        // ------------------------------------------------------------------ 3. tea from the sky

        IEnumerator ForkScene()
        {
            var cs = Cutscene.I; if (NoFilm(cs, "vfork")) yield break; yield return Hush(); yield return Clear(cs); var t = Meet(cs, "Tama", out _, 1.5f, true); if (t == null) { Nobody(cs); yield break; }
            var y = You; var k = KettleAt; cs.Look(Cutscene.Tone.Gold); t.Feel(Mood.Excited); Two(cs, y, t, 1.7f, 38f); yield return cs.Hold(1.1f); framed = null; partner = "Tama"; AudioHub.Play(AudioHub.Tick, 0.5f, 1.4f);
            yield return Talk(cs,
                L("Tama", "Hold still. I'm tying my fork to your line.").M(Mood.Stern).G(Gest.Wring).C(Cutscene.Cut.Close),
                L("You", "Why a fork?").M(Mood.Worried).C(Cutscene.Cut.Close),
                L("Tama", "Lightning LOVES forks. Throw it up at a cloud. When it goes BANG, grab it! Then throw it in my kettle!").M(Mood.Excited).G(Gest.PointUp).C(Cutscene.Cut.Close));
            cs.Look(k + Flat(y.Feet - k).normalized * 2.2f + Vector3.up * 1.2f, k + Vector3.up * 0.5f, 36f); cs.Lit(null); yield return cs.Hold(1.4f);
            yield return Talk(cs, L("You", "Is this safe?").M(Mood.Worried).C(Cutscene.Cut.Close), L("Tama", "No!").M(Mood.Happy).C(Cutscene.Cut.Close));
            yield return React(cs, y, SpireTip, Mood.Worried, Gest.None, 1.2f); Mark("vfork"); VoltRod.On = true; yield return Done9(cs, VoltSky.Nearest(k));       // you look at a cloud when you may move again
        }

        IEnumerator KettlePlay()
        {
            if (Set9 != null && Set9.Kettle != null) VoltThings.Kettle(Set9.Kettle); Shout("Tama", "Up! Throw it UP! At the cloud!"); float t = 0f, said = 0f, dry = 0f; int caught = 0, thrown = 0, missed = 0; bool boiled = false;
            while (!boiled && Vs == VStep.Kettle)
            {
                if (VLive && VNear(V9("kettle"), 60f))
                {
                    float dt = Time.deltaTime; t += dt; said += dt; dry = VoltRod.Holding ? 0f : dry + dt;
                    if (vCaught > caught) { caught = vCaught; said = 0f; Shout("Tama", "You've GOT it! It's on your line! The kettle! The KETTLE!"); }
                    if (vThrows > thrown) { thrown = vThrows; if (vHit == "kettle") boiled = true; else { missed++; said = 0f; Shout("Tama", vHit == "ground" ? "It jumped off! Get another one! There's LOADS!" : "That's not the kettle! Do it AGAIN!"); } }
                    if (said > 20f) { said = 0f; if (!VoltRod.Holding) Shout("Tama", "Up! Throw it UP! At the cloud!"); }
                    if (dry > 45f) { dry = 0f; VoltRod.Give(); }                                                                                      // nothing caught for a long time: one jumps on by itself
                    if (!boiled && !VoltRod.Holding && (t > 150f || missed >= 4 && said > 2.5f)) { VoltSky.Strike(KettleAt + Vector3.up * 0.8f, 0.8f); RodTargets.Find("kettle")?.Bolt?.Invoke(1f); boiled = true; }     // and at last the sky does it alone
                }
                yield return null;
            }
            if (Vs != VStep.Kettle) { Unplay(); yield break; } yield return Live(4.4f); VRun(TeaScene());       // it shivers, swells and blows its lid and the lid comes down again, all before your eyes
        }

        IEnumerator TeaScene()
        {
            var cs = Cutscene.I; if (NoFilm(cs, "tea")) yield break; var k = KettleAt; var inn = Flat(Volt.Centre3 - k).normalized; var rr = Vector3.Cross(Vector3.up, inn); yield return Black(cs, Kettle9(2.7f, -30f), k); var t = Put("Tama", Kettle9(1.9f, 35f), k, Mood.Excited); if (t == null) { Nobody(cs); yield break; }
            Survey(k, inn, 20f); var y = Enter(cs, k); moved_ = true; y.Look(k); t.Look(k); partner = "Tama"; cs.Look(Cutscene.Tone.Gold);
            cs.Look(k + inn * 4.8f + rr * 0.7f + Vector3.up * 1.5f, k + inn * 0.6f + Vector3.up * 0.8f, 46f); cs.Lit(null); StartCoroutine(cs.FadeTo(0f, 0.2f)); StartCoroutine(Steam(k + Vector3.up * 0.95f, 14)); t.Do(Gest.Gasp, 1f); t.Hop(0.3f); t.WalkTo(Kettle9(2.8f, 35f), 2.2f); y.Do(Gest.Cover, 1.2f);
            yield return cs.Hold(1.6f); AudioHub.Play(AudioHub.Ding, 0.6f, 1.5f); yield return cs.Hold(0.8f);
            yield return Talk(cs, L("Tama", "The sky made TEA!").M(Mood.Excited).G(Gest.ArmsUp).C(Cutscene.Cut.Close));
            // a cup. You drink first
            yield return cs.FadeTo(1f, 0.35f, Cutscene.Night); y.At(Kettle9(2.1f, -28f), Kettle9(2.1f, 30f)); t.At(Kettle9(2.1f, 30f), y.Feet); var cup = Prop("Cup9"); PropKit.Part(cup, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.17f, 0.085f, 0.17f), Vector3.zero, new Color(0.95f, 0.88f, 0.74f)); PropKit.Part(cup, PrimitiveType.Cylinder, Vector3.up * 0.08f, new Vector3(0.14f, 0.006f, 0.14f), Vector3.zero, new Color(0.72f, 0.42f, 0.24f), false); cup.position = y.Face + y.Front * 0.4f + Vector3.down * 0.4f; Carried.Give(cup, y); framed = null; Two(cs, y, t, 1.5f); yield return cs.FadeTo(0f, 0.4f); y.Do(Gest.LookDown, 1f); yield return cs.Hold(1.5f);
            yield return Talk(cs,
                L("You", "It tastes like a fork.").M(Mood.Worried).C(Cutscene.Cut.Close),
                L("Tama", "That's the FORK! Now do the lamps! Do the drums! Do EVERYTHING!").M(Mood.Excited).G(Gest.Clap).C(Cutscene.Cut.Close));
            y.Look(V9("bridge") + Vector3.up * 5f); y.Feel(Mood.Excited); Close(cs, y, V9("bridge") + Vector3.up * 5f); yield return cs.Hold(1.3f); yield return cs.FadeTo(1f, 0.4f, Cutscene.Night); y.Let(); Destroy(cup.gameObject); Mark("tea"); yield return Done9(cs, Volt.Centre3 + Vector3.up * 14f);
        }

        /// Do everything. Three throws, or a minute and a half, and somebody has seen you.
        IEnumerator FreePlay()
        {
            float t = 0f, since = 0f; int thrown = 0;
            while (Vs == VStep.Free && !((vThrows >= 3 || t > 90f) && since > 2.5f && !VoltRod.Holding))
            {
                if (VLive) { t += Time.deltaTime; since += Time.deltaTime; if (vThrows > thrown) { thrown = vThrows; since = 0f; if (thrown == 1) Shout("Tama", "AGAIN!"); else if (thrown == 2) Shout("Tama", "Do the drum! Do the DRUM!"); } } yield return null;
            }
            if (Vs != VStep.Free) { Unplay(); yield break; } while (PlayerController.I.Swimming || PlayerController.I.Flying || Boat.I != null && Boat.I.Aboard) yield return null; VRun(ScareScene());
        }

        IEnumerator ScareScene()
        {
            var cs = Cutscene.I; if (NoFilm(cs, "vscare")) yield break; yield return Clear(cs); var r = Meet(cs, "Rook", out bool walks, 2.6f); if (r == null) { Nobody(cs); yield break; }
            var y = You; cs.Look(Cutscene.Tone.Cold); cs.Score("cue_strange", 0.35f); r.Feel(Mood.Worried); r.Do(Gest.Cover, 1.2f); var t = Cast("Tama"); if (t != null) { t.At(Spot(y.Feet, Quaternion.Euler(0f, 100f, 0f) * Flat(r.Feet - y.Feet), 1.6f), r.Feet); t.Look(r); t.Feel(Mood.Calm); }
            Two(cs, y, r, 1.8f, 38f); yield return cs.Hold(walks ? 0.9f : 0.4f); framed = null; partner = "Rook";
            yield return Talk(cs,
                L("Rook", "Put it down! Put that rod DOWN!").M(Mood.Worried).G(Gest.Reach).C(Cutscene.Cut.Close),
                L("You", "It's all right. I throw it away again.").M(Mood.Calm).G(Gest.Shrug).C(Cutscene.Cut.Close));
            yield return React(cs, r, y.Face, Mood.Worried, Gest.Shiver, 1.4f);
            yield return Talk(cs, L("Rook", "Twice, that got me. Twice.").M(Mood.Sad).C(Cutscene.Cut.Close)); if (t != null) yield return Talk(cs, L("Tama", "Where were you going?").M(Mood.Calm).To("Rook").C(Cutscene.Cut.Close));
            // he looks at the sea. Then at his feet
            var sea = r.Feet + Outward * 60f; cs.Score(null, fade: 2f); r.Feel(Mood.Sad); r.Look(sea); framed = null; Close(cs, r, sea, 1.1f); yield return cs.Hold(2.6f); r.Do(Gest.LookDown, 2.4f); yield return cs.Hold(1.7f); Close(cs, y, r.Face); y.Feel(Mood.Worried); yield return cs.Hold(1.2f);
            yield return Talk(cs, L("Rook", "...Mind the third step.").M(Mood.Weary).C(Cutscene.Cut.Close)); var away = Spot(r.Feet, Flat(r.Feet - y.Feet), 5.5f); r.Ahead(); r.WalkTo(away, 1.1f); r.Feel(Mood.Weary); y.Look(r); if (!Over(cs, y, r)) Two(cs, y, r, 2.4f, 44f); yield return cs.Hold(2.6f);
            if (t != null) { partner = "Tama"; yield return Talk(cs, L("Tama", "He never says. Ask Sable. She was there.").M(Mood.Calm).G(Gest.Shrug).To("You").C(Cutscene.Cut.Close)); }
            y.Look(V9("table") + Vector3.up * 2f); Close(cs, y, V9("table") + Vector3.up * 2f); yield return cs.Hold(1f); yield return cs.FadeTo(1f, 0.5f, Cutscene.Night); WorldClock.I?.SetHour(21.5f); Weather.I?.Set(WeatherKind.Cloudy); Mark("vscare"); yield return Done9(cs, V9("table") + Vector3.up * 2f);
        }

        // ------------------------------------------------------------------ 4. one plate too many

        IEnumerator PlateScene()
        {
            var cs = Cutscene.I; if (NoFilm(cs, "plate")) yield break; yield return Hush(); var c = TableAt; var see = Flat(V9("bridge") - c).normalized; yield return Black(cs, TableSide(1.45f, 150f), c); var s = Put("Sable", TableSide(1.45f, 330f), c, Mood.Calm); if (s == null) { Nobody(cs); yield break; }
            VoltSky.Quiet = true; see = -see; Survey(c, see, 20f); var y = Enter(cs, c); moved_ = true; y.At(TableSide(1.45f, 150f), c); partner = "Sable"; side = see; cs.Look(Cutscene.Tone.Sad); cs.Score("cue_plate", 0.75f);
            // three plates, and one of them is blue. She looks at it, and takes it away again
            var top = c + Vector3.up * 0.72f; var hers = Set9 != null && Set9.plates.Length > 0 ? Set9.plates[Set9.plates.Length - 1] : null; var place = hers != null ? hers.transform.position : top + TableSide(0.68f, 300f) - c; Set9?.Plates(2, true); s.Look(place); s.Do(Gest.Offer, 1.2f); AudioHub.Play(AudioHub.Tick, 0.4f, 1.1f);
            cs.Look(top + see * 3.2f + Vector3.up * 0.95f, top + Vector3.up * 0.16f, 46f); cs.Lit(() => s != null ? s.Face : top, 0.7f); cs.Blur = 0.3f; yield return cs.FadeTo(0f, 1f); yield return cs.Hold(1.8f);
            Close(cs, s, place, 1.05f); s.Feel(Mood.Sad); yield return cs.Hold(2.4f); y.Look(s); Close(cs, y, s.Face); yield return cs.Hold(1.1f);
            var third = Prop("Plate9"); if (hers != null) { var copy = Instantiate(hers, third); copy.SetActive(true); copy.transform.localPosition = Vector3.zero; copy.transform.localRotation = hers.transform.rotation; copy.transform.localScale = hers.transform.lossyScale; } third.position = s.Face + s.Front * 0.42f + Vector3.down * 0.4f; Set9?.Plates(2, false); Carried.Give(third, s);
            s.WalkTo(TableSide(3.1f, 335f), 0.9f); cs.Look(top + see * 3.2f + Vector3.up * 0.95f, top + Vector3.up * 0.16f, 46f); yield return cs.Hold(1.9f); Close(cs, y, s.Face); yield return null; s.Let(); Destroy(third.gameObject); AudioHub.Play(AudioHub.Tick, 0.4f, 0.9f); s.At(TableSide(1.45f, 330f), c); yield return cs.Hold(1.4f); s.Look(y);
            yield return Talk(cs,
                L("Sable", "Sit down, dear. There's soup.").M(Mood.Calm).G(Gest.Offer).C(Cutscene.Cut.Close),
                L("You", "Who was that plate for?").M(Mood.Calm).C(Cutscene.Cut.Close));
            yield return React(cs, s, top, Mood.Sad, Gest.None, 1.6f);
            yield return Talk(cs,
                L("Sable", "Nell. Rook's wife. My hand still does it.").M(Mood.Sad).C(Cutscene.Cut.Close),
                L("Sable", "Three years ago she rowed out to light the lamp on the far rock. The storm came in behind her.").M(Mood.Sad).G(Gest.Point, c + Outward * 60f + Vector3.up * 3f).C(Cutscene.Cut.Close),
                L("Sable", "He rowed after her. The lightning hit his boat, and we pulled him out of the water. The next day he went again.").M(Mood.Sad).C(Cutscene.Cut.Close),
                L("You", "Twice.").M(Mood.Sad).C(Cutscene.Cut.Close),
                L("Sable", "Twice. Everybody else has stopped waiting.").M(Mood.Sad).C(Cutscene.Cut.Close)); yield return cs.Hold(1f);
            yield return Talk(cs,
                L("You", "Why does he count the planks?").M(Mood.Worried).C(Cutscene.Cut.Close),
                L("Sable", "Her boat was blue. He painted it for her. As long as no plank is blue, he can go on waiting.").M(Mood.Sad).C(Cutscene.Cut.Close));
            y.Feel(Mood.Sad); y.Look(top); y.Do(Gest.LookDown, 2.6f); framed = null; Close(cs, y, top, 1.1f); yield return cs.Hold(2.8f);
            yield return Talk(cs, L("Sable", "Listen. No thunder at all. It's never this quiet.").M(Mood.Calm).G(Gest.PointUp).C(Cutscene.Cut.Close));
            // and down on the bridge
            s.Look(LampGlass); y.Look(LampGlass); cs.Look(OnBridge(-1.1f, -6.5f) + Vector3.up * 2f, LampGlass, 30f); cs.Lit(null); cs.Blur = 0.2f; yield return cs.Hold(0.9f); yield return Knocks(true, null, 0.35f); yield return cs.Hold(1.1f); framed = null;
            yield return Talk(cs, L("You", "Then why is that lamp blinking?").M(Mood.Worried).C(Cutscene.Cut.Close)); yield return React(cs, s, LampGlass, Mood.Worried, Gest.None, 1.6f);
            yield return cs.FadeTo(1f, 0.6f, Cutscene.Night); PlayerController.I.Warp(TableSide(2.6f, 30f) + Vector3.up * 0.1f, YawAt(c, V9("bridge"))); Mark("plate"); yield return Done9(cs, LampGlass);
        }

        // ------------------------------------------------------------------ 5. it's a bite

        IEnumerator BitePlay()
        {
            Shout("Wick", "There. It's at it again. Put your line on the wire, if you like."); var t = Mine("lampwire", WireNear, 2.4f, RodKind.Wire); t.Hooked = LayLine; t.LetGo = DropLine; float near = 0f, felt = 0f, last = 0f; int stage = 0, heard = 0; bool over = false; lampT = 5f;
            while (!over && Vs == VStep.Bite)
            {
                if (VLive)
                {
                    float dt = Time.deltaTime; if (VNear(LampFoot, 24f)) near += dt; if (!laid) { stage = 0; felt = bend = 0f; if (near > 80f) over = true; }
                    else
                    {
                        float was = felt; felt += dt;
                        switch (stage)
                        {
                            case 0: if (felt > 1.8f) { stage = 1; felt = 0f; lampT = 0f; StartCoroutine(Knocks(false, null, 0.85f)); } break;
                            case 1: if (felt > 2.4f) { stage = 2; felt = last = 0f; heard = vClicks; Shout("Wick", "Two quick, a bit of nothing, one. It's always the same."); } break;
                            case 2:
                                // now you. Any clicks will do; if you only listen she asks again, and in the end your paw does it by itself
                                last = vClicks > heard ? last + dt : 0f; if (vClicks - heard >= 3 && last > 0.6f || last > 3.5f) { stage = 3; felt = 0f; } else if (felt > 16f) { stage = 3; felt = 0f; StartCoroutine(Knocks(false, null, 0.7f, 1.12f)); } else if (felt > 8f && was <= 8f && vClicks == heard) { lampT = 0f; StartCoroutine(Knocks(false, null, 0.85f)); } break;
                            case 3: if (felt > 5.2f) { stage = 4; felt = 0f; VoltSound.Play("sfx_catch", 0.8f, 0.7f); } break;                            // a long nothing
                            case 4: bend = Mathf.Clamp01(felt / 0.15f); PlayerController.Shake(dt * 0.9f); if (felt > 1.5f) over = true; break;               // and then the rod bends double
                        }
                    }
                }
                yield return null;
            }
            if (Vs != VStep.Bite) { Unplay(); yield break; } VRun(BiteFilm());
        }

        IEnumerator BiteFilm()
        {
            var cs = Cutscene.I; if (NoFilm(cs, "bite")) yield break; var me = OnBridge(-0.35f, 0.2f); yield return Clear(cs); cs.Begin(); yield return cs.FadeTo(1f, 0.15f, Color.black); yield return Black(cs, me, LampFoot); var w = Put("Wick", OnBridge(-0.6f, 3.4f), LampFoot, Mood.Calm); if (w == null) { Nobody(cs); yield break; }
            VoltSky.Quiet = true; var along = BridgeWay(0f, 1f); Survey(me, -ToSea, 16f); var y = Enter(cs, LampFoot); moved_ = true; y.At(me, WireNear()); partner = "Wick"; side = -along; y.Feel(Mood.Worried); y.Look(WireNear()); w.Look(LampGlass); var rod = FilmRod(y, WireNear(), out var line); bool tears = true; IEnumerator Tear() { while (rod != null && y != null) { Grip(rod, y, WireNear(), line, tears ? 1f : 0f); if (tears) LampAt(0.35f + 0.65f * Mathf.PerlinNoise(Time.time * 5f, 3f)); yield return null; } } StartCoroutine(Tear());
            // she tears at it with everything she has. The music was written to this: 14 the wire, 22.6 off the bridge, 31 down the gorge, 48.3 the storm
            cs.Look(Cutscene.Tone.Cold); cs.Score("cue_bite", 0.95f, 13.7f, 0.2f); y.Tilt = -9f; cs.Look(me - along * 2.7f - ToSea * 0.5f + Vector3.up * 1.5f, me + ToSea * 0.5f + Vector3.up * 1.4f, 46f); cs.Hand = 0.8f; cs.Lit(() => y != null ? y.Face : me); yield return cs.FadeTo(0f, 0.12f); PlayerController.Shake(0.35f); yield return cs.Until(16.6f);
            cs.Look(LampGlass - ToSea * 2f - along * 0.9f + Vector3.down * 0.4f, LampGlass, 36f); cs.Lit(null); cs.Hand = 0.6f; yield return cs.Until(18.9f); framed = null; w.Feel(Mood.Worried); w.Do(Gest.Gasp, 1.2f); Close(cs, w, LampGlass, 1.1f); yield return cs.Until(20.8f); Close(cs, y, WireNear(), 1.1f); yield return cs.Until(22.6f);
            // along the wire: off the bridge, down the gorge, into the sea, and on to the black storm
            if (Set9 != null) { Set9.Storm(1f); Set9.Far(1f); } cs.Blur = 0f; cs.Hand = 0.25f; cs.Lit(null); var rock = FarRock; var end = AlongWire(1f); var across = Vector3.Cross(Vector3.up, Flat(rock - end).normalized); Vector3 seen = LampFoot + Vector3.up * 3.6f; float began = Time.time;
            while (!cs.Skipping && Time.time - began < 10.9f) { float u = (Time.time - began) / 10.9f, e = u * u * (1.6f - 0.6f * u); var p = AlongWire(e); var ahead = AlongWire(e + 0.16f); var way = Flat(ahead - p); way = way.sqrMagnitude > 0.01f ? way.normalized : Flat(rock - p).normalized; seen = Vector3.Lerp(seen, e > 0.8f ? Vector3.Lerp(ahead, rock + Vector3.up * 5f, (e - 0.8f) / 0.2f) : ahead, 1f - Mathf.Exp(-5f * Time.deltaTime)); cs.Drive(p - way * 2.4f + Vector3.Cross(Vector3.up, way) * 1.1f + Vector3.up * 1.5f, seen, 54f); yield return null; }
            var a = cs.Eye; began = Time.time; float over = cs.ScoreTime < 48f ? Mathf.Clamp(48.3f - cs.ScoreTime, 6f, 15f) : 12f; var b = rock - Flat(rock - end).normalized * 34f + across * 9f + Vector3.up * 5f;
            while (!cs.Skipping && Time.time - began < over) { float u = (Time.time - began) / over, e = Mathf.SmoothStep(0f, 1f, u); var p = Vector3.Lerp(a, b, e); p.y = Mathf.Max(Waves.Height(p.x, p.z) + 1.1f, Mathf.Lerp(a.y, 1.6f, Mathf.Clamp01(u * 3f)) + 3.4f * Mathf.Clamp01(u * 2f - 1f)); cs.Drive(p, Vector3.Lerp(seen, rock + Vector3.up * 6f, Mathf.Clamp01(u * 2f)), Mathf.Lerp(54f, 40f, e)); yield return null; }
            // one very small light
            cs.Look(b, rock + Vector3.up * 5.5f, 34f, (rock - b).normalized * 0.5f); yield return cs.Hold(4.6f);
            // and your face. The lamp has gone still again
            tears = false; y.Tilt = 0f; LampAt(1f); y.Feel(Mood.Worried); y.Look(LampGlass + ToSea * 20f); framed = null; Close(cs, y, WireNear(), 1.25f); cs.Hand = 0.15f; yield return cs.Hold(2.8f); cs.Score(null, fade: 3f); y.Look(w); w.Look(y);
            yield return Talk(cs, L("Wick", "It's an old lamp.").M(Mood.Calm).C(Cutscene.Cut.Close)); yield return React(cs, y, w.Face, Mood.Stern, Gest.Shake, 1.7f, 1.2f);
            yield return Talk(cs, L("You", "No. That's a bite.").M(Mood.Stern).C(Cutscene.Cut.Keep));
            // silence
            framed = null; Close(cs, w, y.Face, 1.15f); yield return cs.Hold(2.6f); Two(cs, y, w, 1.7f); yield return cs.Hold(1.8f);
            yield return Talk(cs, L("You", "Somebody's out there.").M(Mood.Worried).C(Cutscene.Cut.Close), L("Wick", "On the far rock? Nobody's out there. Nobody's been out there since...").M(Mood.Calm).G(Gest.Shake).C(Cutscene.Cut.Close));
            // he looks at his lamp as if he had never seen it
            w.Look(LampGlass); w.Feel(Mood.Worried); yield return cs.Hold(1.8f); cs.Look(LampGlass - ToSea * 1.7f + along * 0.8f + Vector3.down * 0.2f, LampGlass, 32f); cs.Lit(null); yield return cs.Hold(2.2f); framed = null; w.Feel(Mood.Sad); Close(cs, w, LampGlass, 1.3f); yield return cs.Hold(2.4f);
            yield return Talk(cs,
                L("You", "We have to get Rook.").M(Mood.Stern).C(Cutscene.Cut.Close),
                L("Wick", "He won't come. He never comes up here.").M(Mood.Sad).G(Gest.Shake).C(Cutscene.Cut.Close),
                L("You", "I'll ask him.").M(Mood.Stern).C(Cutscene.Cut.Close));
            yield return cs.FadeTo(1f, 0.5f, Cutscene.Night); Destroy(rod.gameObject); yield return null; y.Let(); Mark("bite"); yield return Done9(cs, OnBridge(0f, -9f) + Vector3.up);
        }

        // ------------------------------------------------------------------ 6. she's saying goodnight

        IEnumerator FetchScene()
        {
            var cs = Cutscene.I; if (NoFilm(cs, "vfetch")) yield break; yield return Hush(); yield return Clear(cs); var r = Meet(cs, "Rook", out _, 1.8f, true); if (r == null) { Nobody(cs); yield break; }
            var y = You; cs.Look(Cutscene.Tone.Cold); r.Feel(Mood.Weary); r.Do(Gest.LookDown, 1.6f); Two(cs, y, r, 1.8f, 38f); yield return cs.Hold(1.2f); framed = null; partner = "Rook";
            yield return Talk(cs,
                L("You", "Rook, come up to the bridge.").M(Mood.Stern).C(Cutscene.Cut.Close),
                L("Rook", "No.").M(Mood.Stern).C(Cutscene.Cut.Close),
                L("You", "Somebody's on the lamp wire. I knocked, and they knocked back.").M(Mood.Worried).C(Cutscene.Cut.Close),
                L("Rook", "That's the wind.").M(Mood.Stern).G(Gest.Shake).C(Cutscene.Cut.Close));
            Close(cs, y, r.Face, 1.15f); yield return cs.Hold(1.2f);
            yield return Talk(cs, L("You", "Two quick. Then nothing. Then one.").M(Mood.Calm).C(Cutscene.Cut.Keep));
            // he stops counting
            r.Ahead(); r.Feel(Mood.Worried); framed = null; Close(cs, r, y.Face, 1.3f); yield return cs.Hold(3.4f); r.Look(V9("bridge") + Vector3.up * 3f); yield return cs.Hold(1.8f); r.Look(y);
            yield return Talk(cs, L("Rook", "...Show me.").M(Mood.Sad).C(Cutscene.Cut.Keep)); yield return cs.Hold(0.7f);
            // he stops where the bridge begins
            yield return Black(cs, OnBridge(-0.6f, -6.6f), OnBridge(0f, -9f)); r = Put("Rook", OnBridge(0.1f, -9.6f), OnBridge(0f, 0f), Mood.Worried); if (r == null) { Nobody(cs); yield break; } y = Enter(cs, r.Feet); moved_ = true; y.At(OnBridge(-0.6f, -6.6f), r.Feet); y.Look(r); var along = BridgeWay(0f, 1f); Survey(OnBridge(0f, -8f), -ToSea, 14f); partner = "Rook";
            r.Look(LampGlass); cs.Look(OnBridge(1.1f, -4.2f) + Vector3.up * 1.6f, r.Face, 40f); cs.Lit(() => r != null ? r.Face : y.Face); yield return cs.FadeTo(0f, 0.8f); yield return cs.Hold(2f); framed = null; r.Look(OnBridge(1.2f, 0f) + ToSea * 14f); Close(cs, r, LampGlass, 1.15f); yield return cs.Hold(1.6f);
            yield return Talk(cs, L("Rook", "This is where she waved.").M(Mood.Sad).C(Cutscene.Cut.Keep)); yield return cs.Hold(1.6f);
            // one foot. Then the other one
            var foot = OnBridge(0.1f, -9f); cs.Look(foot + along * 1.7f - ToSea * 0.9f + Vector3.up * 0.4f, foot + Vector3.up * 0.25f, 40f); cs.Lit(null); r.WalkTo(OnBridge(0.1f, -9.1f), 0.5f); AudioHub.Play(AudioHub.Step, 0.6f, 0.8f); yield return cs.Hold(1.7f); r.WalkTo(OnBridge(0.1f, -8.3f), 0.5f); AudioHub.Play(AudioHub.Step, 0.6f, 0.75f); yield return cs.Hold(1.7f); Close(cs, y, r.Face); y.Feel(Mood.Calm); y.Do(Gest.Nod, 1.3f); yield return cs.Hold(1.2f);
            yield return cs.FadeTo(1f, 0.5f, Cutscene.Night); PlayerController.I.Warp(OnBridge(-0.5f, -3f) + Vector3.up * 0.1f, YawAt(OnBridge(-0.5f, -3f), LampFoot)); Mark("vfetch"); yield return Done9(cs, LampGlass);
        }

        IEnumerator ShowPlay()
        {
            var t = Mine("lampwire", WireNear, 2.4f, RodKind.Wire); t.Hooked = LayLine; t.LetGo = DropLine; float near = 0f, felt = 0f;
            while (Vs == VStep.Show && felt < 1.3f && near < 75f) { if (VLive) { if (VNear(LampFoot, 24f)) near += Time.deltaTime; felt = laid ? felt + Time.deltaTime : 0f; } yield return null; }
            if (Vs != VStep.Show) { Unplay(); yield break; } VRun(GoodnightFilm());
        }

        IEnumerator GoodnightFilm()
        {
            var cs = Cutscene.I; if (NoFilm(cs, "goodnight")) yield break; var spot = OnBridge(-0.2f, 0.3f); yield return Black(cs, OnBridge(-0.5f, -1.3f), spot); var r = Put("Rook", spot, LampFoot, Mood.Worried); if (r == null) { Nobody(cs); yield break; }
            VoltSky.Quiet = true; Weather.I?.Set(WeatherKind.Clear); var along = BridgeWay(0f, 1f); var w = Put("Wick", OnBridge(-0.7f, 3.6f), LampFoot, Mood.Worried); Survey(spot, -along, 16f); var y = Enter(cs, spot); moved_ = true; y.At(OnBridge(-0.5f, -1.3f), spot); y.Look(r); r.Look(y); partner = "Rook"; side = -ToSea; LampAt(1f);
            var rod = FilmRod(y, WireNear(), out var line); var holder = y; float dip = 0f; IEnumerator Holds() { while (rod != null) { Grip(rod, holder, WireNear(), line, dip); yield return null; } } StartCoroutine(Holds()); void Pass(Puppet to) { holder.Let(); holder = to; }
            cs.Look(Cutscene.Tone.Cold); Two(cs, y, r, 1.6f, 38f); cs.Hand = 0.12f; yield return cs.FadeTo(0f, 0.8f); yield return cs.Hold(1f); framed = null;
            yield return Talk(cs, L("You", "Here. Keep still, and wait.").M(Mood.Calm).C(Cutscene.Cut.Close));
            // the rod goes from your paws to his wings, between two pictures
            Pass(r); r.Look(WireNear()); r.Feel(Mood.Worried); cs.Look(spot - along * 2.2f - ToSea * 1f + Vector3.up * 1.45f, spot + ToSea * 0.35f + Vector3.up * 1.2f, 40f); cs.Lit(() => r != null ? r.Face : spot); y.At(OnBridge(-0.9f, 1.7f), spot); y.Look(r); yield return cs.Hold(2f);
            IEnumerator Click(bool lamp, float pitch, float volume) { int n = 0; for (float t = 0f; t < 1.35f; t += Time.deltaTime) { while (n < 3 && t >= VoltSound.Knock[n]) { VoltSound.Play("sfx_knock", volume, pitch); n++; } float k = KnockK(t); dip = k * (lamp ? 0.8f : 0.35f); if (lamp) LampAt(1f - 0.85f * k); yield return null; } dip = 0f; if (lamp) LampAt(1f); }
            // he knocks. Two quick, a pause, one
            Close(cs, r, WireNear(), 1.2f); yield return cs.Hold(1.2f); yield return Click(false, 0.9f, 0.75f);
            // nothing. He looks at the water. Nothing
            yield return cs.Hold(3f); r.Look(LampFoot + ToSea * 30f + Vector3.down * 4f); cs.Look(OnBridge(1.2f, 0.2f) + Vector3.up * 1.9f - along * 0.8f, LampFoot + ToSea * 30f, 48f); cs.Lit(null); cs.Blur = 0.2f; yield return cs.Hold(3f); Close(cs, y, r.Face, 1.1f); y.Feel(Mood.Worried); yield return cs.Hold(1.8f); Close(cs, r, WireNear(), 1.3f); r.Feel(Mood.Sad); yield return cs.Hold(2.6f);
            // two quick. A pause. One
            cs.Look(OnBridge(-1.2f, -2.2f) + Vector3.up * 1.5f, Vector3.Lerp(spot + Vector3.up * 1.3f, LampGlass, 0.55f), 50f); cs.Lit(() => r != null ? r.Face : spot, 0.8f); yield return cs.Hold(0.8f); yield return Click(true, 1.12f, 0.9f); r.Look(LampGlass); framed = null; Close(cs, r, LampGlass, 1.35f); r.Do(Gest.Gasp, 0.9f); yield return cs.Hold(3f);
            // he straightens his collar, as if she could see him
            Close(cs, y, r.Face); Pass(y); yield return cs.Hold(0.9f); r.Feel(Mood.Proud); r.PoseR = new Paw(0.07f, 0.88f, 0.24f, new Vector3(-0.2f, 0f, -1f), curl: 0.3f, fingers: new Vector3(-0.3f, 0.9f, 0f)); Medium(cs, r, LampGlass); yield return cs.Hold(2.4f); r.Let();
            yield return Talk(cs, L("Rook", "That's Nell.").M(Mood.Proud).To("You").C(Cutscene.Cut.Close)); yield return cs.Hold(1.6f);
            yield return Talk(cs, L("Rook", "That's how she says goodnight.").M(Mood.Happy).To("You").C(Cutscene.Cut.Keep));
            // silence
            r.Look(LampGlass); Close(cs, y, r.Face, 1.15f); y.Feel(Mood.Sad); yield return cs.Hold(2.4f);
            if (w != null) { w.Look(LampGlass); w.Feel(Mood.Sad); framed = null; Close(cs, w, LampGlass, 1.2f); yield return cs.Hold(2.4f); w.Look(r); yield return Talk(cs, L("Wick", "...She says it every night, Rook.").M(Mood.Sad).To("Rook").C(Cutscene.Cut.Keep)); yield return cs.Hold(1f); }
            // nobody says anything more
            r.Ahead(); r.Feel(Mood.Sad); framed = null; Close(cs, r, LampGlass, 1.4f); yield return cs.Hold(4.2f); if (w != null) { w.Do(Gest.LookDown, 2.6f); Close(cs, w, r.Face, 1.1f); yield return cs.Hold(2f); }
            // he asks (cello), she answers (flute), and then both
            Pass(r); y.At(OnBridge(-0.6f, -1.5f), spot); y.Look(r); r.Look(LampGlass); r.Feel(Mood.Calm); cs.Score("cue_goodnight", 0.85f); cs.Look(spot - along * 2.2f + ToSea * 0.9f + Vector3.up * 1.4f, spot + ToSea * 0.3f + Vector3.up * 1.35f, 40f, along * 0.05f); cs.Lit(() => r != null ? r.Face : spot); yield return cs.Hold(0.8f); yield return Click(false, 0.9f, 0.6f); yield return cs.Until(7.4f);
            cs.Look(LampGlass - ToSea * 2.1f - along * 0.9f + Vector3.down * 0.35f, LampGlass, 36f); cs.Lit(null); yield return Click(true, 1.12f, 0.6f); yield return cs.Until(13.5f); framed = null; r.Feel(Mood.Happy); Close(cs, r, LampGlass, 1.3f); yield return Click(false, 0.9f, 0.5f); yield return cs.Until(19.7f);
            cs.Blur = 0f; cs.Look(LampFoot + ToSea * 4f + Vector3.up * 4f, FarRock + Vector3.up * 5f, 16f); cs.Lit(null); yield return Click(true, 1.12f, 0.4f); yield return cs.Until(25.8f);
            // Rook under the lamp, and you a step away
            y.Feel(Mood.Happy); var from = LampFoot + ToSea * 6.5f - along * 2.5f; cs.Look(from + Vector3.up * 2.6f, spot + Vector3.up * 1.2f, 40f); cs.Move(from + ToSea * 9f + Vector3.up * 6f, spot + Vector3.up * 1.4f, 40f, 17f); cs.Hand = 0.06f; cs.Blur = 0.1f; yield return cs.Until(31f); yield return Click(true, 1.12f, 0.45f); yield return cs.Until(38.5f); yield return Click(false, 0.9f, 0.4f); yield return cs.Until(44f); yield return Click(true, 1.12f, 0.35f); yield return cs.Until(50f);
            cs.Score(null, fade: 4f); yield return cs.FadeTo(1f, 2f, Color.black); Destroy(rod.gameObject); yield return null; r.Let(); y.Let(); Mark("goodnight"); SaveGame.Save(); yield return cs.Hold(0.6f);
            // the next morning you hear a hammer
            WorldClock.I?.SetHour(9f); for (int i = 0; i < 5; i++) { AudioHub.Play(AudioHub.Thud, 0.4f, 1.5f); yield return cs.Hold(0.42f); } var at = OnVolt(27f, -36f); Puppet.ReleaseAll(); PlayerController.I.Warp(at + Vector3.up * 0.1f, YawAt(at, V9("bridge"))); yield return Done9(cs, V9("winch") + Vector3.up);
        }

        // ------------------------------------------------------------------ 7. everybody has a job

        IEnumerator JobsScene()
        {
            var cs = Cutscene.I; if (NoFilm(cs, "vjobs")) yield break; yield return Hush(); var c = V9("winch"); yield return Black(cs, OnBridge(-0.7f, -5.2f), c); var r = Put("Rook", OnBridge(0.4f, -4.1f), OnBridge(-0.7f, -5.2f), Mood.Proud); if (r == null) { Nobody(cs); yield break; }
            var along = BridgeWay(0f, 1f); Survey(c, -ToSea, 16f); var w = Put("Wick", OnBridge(-0.8f, 0.6f), c, Mood.Worried); var s = Put("Sable", OnBridge(0.9f, -7.2f), c, Mood.Calm); var t = Put("Tama", OnBridge(0.9f, -0.2f), c, Mood.Excited); var a = Put("Amber", OnBridge(-0.4f, -8f), c, Mood.Calm); var y = Enter(cs, c); moved_ = true; y.At(OnBridge(-0.7f, -5.2f), r.Feet); AllLook(r); r.Look(y); partner = "Rook";
            Vector3 at = Set9 != null && Set9.Winch != null ? Set9.Winch.position : OnBridge(1f, -2.9f); cs.Look(Cutscene.Tone.Warm); cs.Look(at - ToSea * 2f - along * 1.6f + Vector3.up * 1.5f, at + Vector3.up * 0.8f, 44f); cs.Lit(null); yield return cs.FadeTo(0f, 0.6f); VoltSound.Play("sfx_winch", 0.5f); yield return cs.Hold(1.8f);
            yield return Talk(cs,
                L("Rook", "I pull the wire. She ties it to her boat. Then we bring her home.").M(Mood.Proud).G(Gest.Point, at + Vector3.up * 0.8f).To("You").C(Cutscene.Cut.Close),
                L("You", "How will she know?").M(Mood.Worried).To("Rook").C(Cutscene.Cut.Close),
                L("Rook", "She's always been quicker than me.").M(Mood.Happy).To("You").C(Cutscene.Cut.Close));
            if (w != null) yield return Talk(cs, L("Wick", "When she unties it, the lamp goes out. Then we'll know.").M(Mood.Calm).G(Gest.Point, LampGlass).To("Rook").C(Cutscene.Cut.Close));
            if (a != null) { yield return Talk(cs, L("Amber", "You'll need rope. For you, nearly...").M(Mood.Calm).G(Gest.Hips).To("Rook").C(Cutscene.Cut.Close)); yield return React(cs, a, r.Face, Mood.Shy, Gest.None, 1.7f); yield return Talk(cs, L("Amber", "...Nothing. It costs nothing.").M(Mood.Shy).To("Rook").C(Cutscene.Cut.Keep)); yield return React(cs, r, a.Face, Mood.Happy, Gest.Nod, 1.2f); }
            if (s != null)
            {
                yield return Talk(cs, L("Sable", "I'll beat the drum. One beat, one turn.").M(Mood.Proud).To("Rook").C(Cutscene.Cut.Close));
                if (t != null) yield return Talk(cs, L("Tama", "And ME? What do I do?").M(Mood.Excited).G(Gest.ArmsUp).To("Sable").C(Cutscene.Cut.Close), L("Sable", "You've got the best eyes, dear. You shout when you see her.").M(Mood.Happy).To("Tama").C(Cutscene.Cut.Close));
            }
            if (t != null) yield return React(cs, t, r.Face, Mood.Proud, Gest.Salute, 1.2f);
            if (w != null) yield return Talk(cs, L("Wick", "And the lightning?").M(Mood.Worried).To("Rook").C(Cutscene.Cut.Close));
            // nobody answers. One after another they look at you
            yield return cs.Hold(0.6f); foreach (var p in new[] { r, s, t }) if (p != null) yield return React(cs, p, y.Face, Mood.Calm, Gest.None, 1f); AllLook(y); y.Look(r); framed = null; Close(cs, y, r.Face, 1.1f); y.Feel(Mood.Shy); yield return cs.Hold(1.6f);
            yield return Talk(cs, L("You", "...Right.").M(Mood.Worried).To("Rook").C(Cutscene.Cut.Keep));
            var poles = Vector3.Lerp(PoleTip(0), PoleTip(1), 0.5f); cs.Look(OnBridge(1.4f, 0f) + ToSea * 1.2f + Vector3.up * 2.4f, poles, 38f); cs.Lit(null); cs.Blur = 0f; yield return cs.Hold(0.8f); r.Look(poles); yield return cs.Say(L("Rook", "Those two old poles by the sea. Throw it there. It got me twice. It's not getting her once.")); framed = null; y.Look(poles); y.Feel(Mood.Proud); Hero(cs, y, poles); yield return cs.Hold(1.6f);
            yield return cs.FadeTo(1f, 0.5f, Cutscene.Night); PlayerController.I.Warp(OnBridge(0.7f, -0.6f) + Vector3.up * 0.1f, YawAt(OnBridge(0f, 0f), poles)); Mark("vjobs"); yield return Done9(cs, poles);
        }

        /// Fill both, wherever you stand; then two clouds, that is: two more bolts, one after the other.
        IEnumerator PolesPlay()
        {
            var full = new bool[2]; int more = 0; float t = 0f, dry = 0f, pulse = 0f; bool first = false, two = false;
            for (int i = 0; i < 2; i++)
            {
                int n = i; var p = Mine("vpole" + n, () => PoleTip(n), 5f); p.Bolt = _ => { VoltSound.Play("sfx_ring", 0.8f, n == 0 ? 1f : 0.84f); VoltSky.Sparks(PoleTip(n), 22, 7f); dry = 0f; if (!full[n]) full[n] = true; else if (two) more++; };
            }
            while (Vs == VStep.Poles && more < 2)
            {
                if (VLive)
                {
                    float dt = Time.deltaTime; if (VNear(V9("winch"), 60f)) { t += dt; dry = VoltRod.Holding ? 0f : dry + dt; } pulse += dt; bool spark = pulse > 1.4f; if (spark) pulse = 0f;
                    for (int i = 0; i < 2; i++) { Set9?.Full(i, full[i] ? 1f : 0f); if (spark && full[i]) VoltSky.Arc(PoleTip(i), PoleTip(i) + Random.onUnitSphere * 1.6f, 0.04f, 0.2f); }
                    int lit = (full[0] ? 1 : 0) + (full[1] ? 1 : 0); if (lit == 1 && !first) { first = true; Shout("Tama", "That one's LIT!"); StartCoroutine(Later(3.6f, "Sable", "Now the other one. Big swing, dear.")); }
                    if (lit == 2 && !two) { two = true; dry = 0f; Shout("Sable", "Now two clouds. Don't look at the loud one."); VoltRod.Wait = 0.6f; }
                    if (dry > 45f) { dry = 0f; VoltRod.Give(1.2f); }
                    if (t > 240f) { if (!full[0]) full[0] = true; else if (!full[1]) full[1] = true; else more = 2; t = 225f; }       // the storm fills them itself
                }
                yield return null;
            }
            if (Vs != VStep.Poles) { Unplay(); yield break; } Shout("Sable", "That's it. That's exactly it."); yield return Live(3.2f); VRun(TonightScene());
        }

        IEnumerator TonightScene()
        {
            var cs = Cutscene.I; if (NoFilm(cs, "ready")) yield break; yield return Black(cs, OnBridge(-0.6f, -4.6f), V9("winch"), 19.6f); var r = Put("Rook", OnBridge(0.6f, -4.1f), OnBridge(-0.6f, -4.6f), Mood.Calm); if (r == null) { Nobody(cs); yield break; }
            Weather.I?.Set(WeatherKind.Cloudy); Survey(r.Feet, -ToSea, 14f); var y = Enter(cs, r.Feet); moved_ = true; y.At(OnBridge(-0.6f, -4.6f), r.Feet); var sea = LampFoot + ToSea * 40f; y.Look(sea); r.Look(sea); partner = "Rook"; cs.Look(Cutscene.Tone.Gold); Two(cs, y, r, 1.7f); yield return cs.FadeTo(0f, 0.8f); yield return cs.Hold(2.2f); framed = null;
            yield return Talk(cs, L("Rook", "Tonight, then.").M(Mood.Calm).C(Cutscene.Cut.Close)); yield return cs.Hold(0.6f); yield return Talk(cs, L("You", "Tonight.").M(Mood.Proud).G(Gest.Nod).C(Cutscene.Cut.Close)); yield return cs.FadeTo(1f, 0.8f, Cutscene.Night); WorldClock.I?.SetHour(21.5f); PlayerController.I.Warp(OnBridge(-0.5f, -8f) + Vector3.up * 0.1f, YawAt(OnBridge(-0.5f, -8f), V9("winch"))); Mark("ready"); vRest = 2f; yield return Done9(cs, V9("winch") + Vector3.up);
        }

        // ------------------------------------------------------------------ 8. the blue boat

        void GuardShout(int stage) => StartCoroutine(GuardShouts(stage));
        /// What the others call while you fight for her. They only shout when there is time to listen.
        IEnumerator GuardShouts(int stage)
        {
            switch (stage)
            {
                case 0: yield return Live(2.5f); Shout("Tama", "There! By the rock! A BOAT! It's TINY!"); yield return Live(5.5f); if (VoltGuard.Stage == 0) Shout("Rook", "Don't look at me. Look at the sky!"); break;
                case 1: Shout("Sable", "Now two clouds. Don't look at the loud one."); break;
                case 2: yield return Live(1.6f); Shout("Wick", "It's gone loose. The wire's gone loose."); yield return Live(4f); if (VoltGuard.Stage == 2) Shout("Tama", "Where is she? I can't see her!"); break;
                case 3: Shout("Rook", "PULL!"); yield return Live(5.5f); if (VoltGuard.Stage == 3) Shout("Tama", "She's shaking an OAR at it!"); yield return Live(4.5f); if (VoltGuard.Stage == 3) Shout("Rook", "That's her. That's HER!"); break;
                case 4: Shout("Wick", "She's under! She's under the bridge!"); break;
                case 5: yield return Live(0.6f); Shout("Rook", "Both poles are full! The SPIRE! Throw it at the SPIRE!"); break;
            }
        }

        IEnumerator BoatScene9()
        {
            var cs = Cutscene.I; yield return Hush(); var stand = OnBridge(0.6f, -0.4f); var sea = LampFoot + ToSea * 60f;
            if (cs != null)
            {
                yield return Black(cs, stand, sea, 22.5f); var r = Put("Rook", V9("winch"), sea, Mood.Stern); if (r == null) { Nobody(cs); yield break; }
                var along = BridgeWay(0f, 1f); var w = Put("Wick", OnBridge(-0.7f, 2.6f), LampFoot, Mood.Worried); Put("Sable", OnBridge(-0.9f, -6f), r.Feet, Mood.Stern); Put("Tama", OnBridge(0.9f, 5f), sea, Mood.Excited); Weather.I?.Set(WeatherKind.Storm); Survey(r.Feet, -ToSea, 16f); var y = Enter(cs, sea); moved_ = true; y.At(OnBridge(-0.8f, -0.7f), r.Feet); y.Look(r); partner = "Rook"; cs.Look(Cutscene.Tone.Cold); LampAt(1f);
                cs.Look(OnBridge(-1.2f, -4.6f) + Vector3.up * 2.3f, OnBridge(0.6f, 0.5f) + Vector3.up * 1.3f, 50f); cs.Lit(null); yield return cs.FadeTo(0f, 0.8f); yield return cs.Hold(1.4f);
                // he knocks. She answers. He pulls, hard, once
                framed = null; Close(cs, r, sea, 1.1f); yield return cs.Hold(0.7f); yield return Knocks(false, r, 0.8f, 0.9f); yield return cs.Hold(1.2f); cs.Look(LampGlass - ToSea * 2f - along * 0.8f + Vector3.down * 0.3f, LampGlass, 36f); cs.Lit(null); yield return Knocks(true, null, 0.8f, 1.12f); yield return cs.Hold(0.6f);
                Medium(cs, r, sea); r.Do(Gest.HoldOn, 1.6f); VoltSound.Play("sfx_winch", 0.9f); var handle = Set9 != null && Set9.Winch != null ? Set9.Winch.Find("Handle") : null; for (float t = 0f; t < 1.5f; t += Time.deltaTime) { if (handle != null) handle.Rotate(-150f * Time.deltaTime, 0f, 0f, Space.Self); yield return null; } yield return cs.Hold(1f);
                // the lamp shines, blinks once, and goes out
                cs.Look(LampGlass - ToSea * 2f - along * 0.8f + Vector3.down * 0.3f, LampGlass, 34f); cs.Lit(null); yield return cs.Hold(1.6f); LampAt(0.1f); AudioHub.Play(AudioHub.Tick, 0.6f, 0.7f); yield return cs.Hold(0.35f); LampAt(1f); yield return cs.Hold(0.9f); LampAt(0f); AudioHub.Play(AudioHub.Tick, 0.8f, 0.5f); yield return cs.Hold(1.8f);
                if (w != null) yield return Talk(cs, L("Wick", "The lamp's out. She's untied it.").M(Mood.Worried).To("Rook").C(Cutscene.Cut.Close)); yield return React(cs, r, sea, Mood.Stern, Gest.None, 1.5f, 1.2f);
                yield return Talk(cs, L("Rook", "Then she can't go back. Sable. The drum.").M(Mood.Stern).To("Sable").C(Cutscene.Cut.Keep)); VoltSound.Play("sfx_drum", 1f); y.Look(sea); y.Feel(Mood.Stern); Hero(cs, y, sea); yield return cs.Hold(1.6f);
                yield return cs.FadeTo(1f, 0.3f, Color.black); PlayerController.I.Warp(stand + Vector3.up * 0.1f, YawAt(stand, sea)); PlayerController.I.LookAtPoint(sea); Curtain(cs); cs.Dark(1f, Color.black); VoltWorld(); LampAt(0f); StartCoroutine(Lift(cs));
            }
            if (Set9 != null && Set9.Blue != null) Set9.Blue.gameObject.SetActive(true); VoltGuard.Staged -= GuardShout; VoltGuard.Staged += GuardShout;
            yield return Played(done => VoltGuard.Play(() => done(true)), 600f); VoltGuard.Staged -= GuardShout; VoltGuard.Stop(); VoltGuard.Stage = 0; if (cs == null) { Mark("home"); asking = false; SaveGame.Save(); yield break; }
            while (cs.Blocking) yield return null; cs.Begin(); yield return cs.FadeTo(1f, 0.5f, Color.black); FishingController.I?.ResetLine(); Mark("home"); SaveGame.Save(); Fit9(); yield return FlareFilm(cs); yield return HomeFilm(cs);
        }

        /// Down in Fathom every lamp flares, and somebody looks up from her noodles.
        IEnumerator FlareFilm(Cutscene cs)
        {
            yield return Travel(cs, InFathom("square"), City.Yaw, 0.1f); cs.Dark(1f, Color.black); UnderWorld(); yield return null; yield return null; CityLights.I?.Out(0.05f); var stall = InFathom("noodles"); var y = Enter(cs, stall); moved_ = true; Rider.On(y, () => (City.Centre3 + Vector3.down * 40f, Quaternion.identity)); var d = Cast("Dorsa");
            var u = Dir3(City.outward); var rr = Vector3.Cross(Vector3.up, -u); var mid = City.Centre3; cs.Look(Cutscene.Tone.Cold); cs.Free = true; cs.Lit(null); cs.Look(mid + u * 92f + rr * 18f + Vector3.up * 40f, mid + Vector3.up * 9f, 56f, -u * 1.2f); cs.Blur = 0f; cs.Hand = 0.05f; yield return cs.FadeTo(0f, 0.5f); yield return cs.Hold(0.9f); Cutscene.Sfx("sfx_lampon", 1f, 0.9f, AudioHub.Ding); VoltSound.Play("sfx_ring", 0.6f, 0.7f); CityLights.I?.On(1.4f); yield return cs.Hold(2.6f); cs.Free = false;
            if (d != null)
            {
                Survey(d.Feet, d.Front, 12f); d.Feel(Mood.Calm); d.Look(d.Feet + d.Front * 0.8f + Vector3.up * 0.7f); var shine = Prop("Flare9").gameObject.AddComponent<Light>(); shine.type = LightType.Point; shine.shadows = LightShadows.None; shine.color = new Color(1f, 0.86f, 0.6f); shine.range = 11f; shine.transform.position = d.Face + d.Front * 1.4f + Vector3.up * 1.6f; shine.intensity = 1f; cs.Look(Cutscene.Tone.Warm); framed = null; Medium(cs, d, d.Face + d.Front * 3f); yield return cs.Hold(0.9f);
                for (float t = 0f; t < 1f; t += Time.deltaTime / 0.8f) { shine.intensity = Mathf.Lerp(1f, 1f + 4f * Comfort.Flash, t); yield return null; } d.Look(d.Face + d.Front * 1.4f + Vector3.up * 3f); yield return cs.Hold(2.8f); Destroy(shine.gameObject);
            }
            yield return cs.FadeTo(1f, 0.6f, Color.black); CityLights.I?.On(0.05f); Rider.Off(y); Puppet.ReleaseAll(); cs.LookOff();
        }

        IEnumerator HomeFilm(Cutscene cs)
        {
            // cue_blue: rain, 1.6 one key knocks, 10.7 the horn: a boat, 17.3 "Blue.", 28.8 everybody, 40.2, 51.6 the top, 63 they bicker, 73.5 home
            var shore = Shore(); var inn = -Outward; var rr = VRight; yield return Travel(cs, OnBridge(-0.6f, -2f), Volt.Yaw, 0.1f); cs.Dark(1f, Color.black); WorldClock.I?.SetHour(4.6f); Weather.I?.Set(WeatherKind.Rain, true); VoltSky.Quiet = true; Fit9(); yield return null; yield return null;
            var boat = Set9 != null ? Set9.Blue : null; var r = Put("Rook", OnBridge(0.9f, -0.6f), OnBridge(0.9f, -0.6f) + ToSea * 10f, Mood.Worried); var n = Cast("Nell"); if (r == null || n == null || boat == null) { VoltSky.Quiet = false; Nobody(cs); yield break; }
            Survey(OnBridge(0f, 0f), ToSea, 14f); var y = Enter(cs, shore); moved_ = true; y.At(OnBridge(-0.6f, -2f), r.Feet); float off = 40f; bool afloat = true, up = false; float rise = 0f; IEnumerator Boat9() { while (afloat) { Beach(off); yield return null; } } StartCoroutine(Boat9());
            Rider.On(n, () => { rise = Mathf.MoveTowards(rise, up ? 1f : 0f, Time.deltaTime / 1.6f); float k = Mathf.SmoothStep(0f, 1f, rise); return (boat.TransformPoint(new Vector3(0f, Mathf.Lerp(-0.03f, 0.08f, k), Mathf.Lerp(-0.5f, 0.1f, k))), Quaternion.LookRotation(Flat(boat.forward))); }); n.Sitting = true; n.SitLegs = 62f; n.Feel(Mood.Weary);
            // silence. Soft rain. Smoke under the bridge, and nothing in it
            var gorge = OnBridge(0f, 0f); gorge.y = Waves.Height(gorge.x, gorge.z); Smoke(gorge + ToSea * 3f, BridgeWay(0f, 1f), 5f, 34, 14f); cs.Look(Cutscene.Tone.Sad); cs.Lit(null); cs.Score("cue_blue", 0.9f); cs.Look(gorge + ToSea * 15f + BridgeWay(0f, 1f) * 1.5f + Vector3.up * 2.2f, gorge + Vector3.up * 3.2f, 48f, -ToSea * 0.15f); cs.Blur = 0f; cs.Hand = 0.08f; yield return cs.FadeTo(0f, 1.2f); yield return cs.Until(4f);
            framed = null; r.Look(gorge + ToSea * 4f); Close(cs, r, r.Feet + ToSea * 5f, 1.15f); yield return cs.Until(8f); r.Do(Gest.Gasp, 0.8f); yield return cs.Until(9f); r.WalkTo(OnBridge(0f, -8.5f), 3.2f); y.Look(r); cs.Look(OnBridge(-1.1f, 4f) + Vector3.up * 1.8f, OnBridge(0f, -4f) + Vector3.up * 1f, 46f); yield return cs.Until(10.2f); yield return cs.FadeTo(1f, 0.35f, Color.black);
            // the harbour. He stands on the sand. The front of a boat comes out of the smoke
            var wait = Shore(ShoreX + 1.05f, 0.35f); r.At(wait, shore + Outward * 10f); r.Look(shore + Outward * 12f + Vector3.up); r.Feel(Mood.Worried); y.At(Shore(ShoreX + 3.6f, 4.2f), shore); y.Look(r); y.Feel(Mood.Worried); Survey(shore, rr, 14f); Smoke(shore + Outward * 7.5f, rr, 5.5f, 40, 17f);
            cs.Look(Shore(ShoreX - 1.6f, 3.2f) + Vector3.up * 1.7f, shore + Outward * 5f + Vector3.up * 0.6f, 48f, Outward * 0.07f); off = 9f; yield return cs.FadeTo(0f, 0.5f); for (float t = 0f; t < 1f; t += Time.deltaTime / 4.6f) { off = Mathf.Lerp(9f, 0f, 1f - (1f - t) * (1f - t)); if (Random.value < Time.deltaTime * 3f) FxLibrary.Ripple(boat.position + boat.forward * 1.8f, 1.2f); yield return null; } off = 0f; AudioHub.Play(AudioHub.Thud, 0.5f, 0.6f); PlayerController.Shake(0.08f); yield return cs.Hold(0.4f);
            // one wing on the wet wood
            Vector3 Wood() => boat.TransformPoint(new Vector3(boat.InverseTransformPoint(r.Feet).x > 0f ? 0.5f : -0.5f, 0.42f, 1.05f)); r.Look(boat.TransformPoint(new Vector3(0f, 0.3f, 1.2f))); r.At(wait, boat.TransformPoint(new Vector3(0f, 0f, 1.6f))); bool right = Vector3.Dot(Vector3.Cross(Vector3.up, r.Front), Wood() - r.Feet) > 0f; var palm = new Paw(0.2f, 0.7f, 0.42f, new Vector3(0f, -1f, 0.1f), curl: 0.08f, fingers: new Vector3(0f, 0f, 1f)); if (right) { r.PoseR = palm; r.GripR = Wood(); } else { r.PoseL = palm; r.GripL = Wood(); }
            cs.Look(Shore(ShoreX - 1.7f, 0.2f) + Outward * 1.4f + Vector3.up * 1.15f, Vector3.Lerp(r.Face, Wood(), 0.36f) + Vector3.up * 0.05f, 48f); cs.Lit(() => r != null ? r.Face : shore); yield return cs.Until(17.3f);
            framed = null; yield return Talk(cs, L("Rook", "Blue.").M(Mood.Sad).C(Cutscene.Cut.Keep)); yield return cs.Hold(1.2f); r.Look(boat.TransformPoint(new Vector3(0f, 0.8f, 0f))); Close(cs, r, boat.TransformPoint(new Vector3(0f, 0.8f, 0f)), 1.35f); yield return cs.Hold(3.4f); Close(cs, y, r.Face); yield return cs.Until(27.5f);
            // she stands up in it
            up = true; n.Sitting = false; n.Look(r); r.Let(); r.Look(n); var sideOn = Flat(inn * 0.25f - rr).normalized; var mid = Vector3.Lerp(shore, boat.position, 0.6f) + Vector3.up * 0.95f; cs.Look(mid + sideOn * 7.6f + Vector3.up * 0.5f, mid + Vector3.up * 0.1f, 36f); cs.Lit(() => n != null && r != null ? (n.Face + r.Face) * 0.5f : mid, 0.8f); cs.Blur = 0.2f; cs.Hand = 0.05f; yield return cs.Until(32.5f); framed = null; Close(cs, n, r.Face, 1.1f); yield return cs.Until(35.2f);
            // her knock, on the side of the boat. And his, on the wood in front of him
            cs.Look(mid + sideOn * 6.4f + Vector3.up * 0.4f, mid + Vector3.up * 0.1f, 36f); yield return Knocks(false, n, 0.9f, 1.12f); yield return cs.Until(38.2f); Close(cs, r, n.Face, 1.25f); yield return cs.Until(40.2f); yield return Knocks(false, r, 0.9f, 0.9f); r.Feel(Mood.Happy); yield return cs.Until(43.5f);
            Close(cs, n, r.Face, 1.35f); n.Feel(Mood.Happy); yield return cs.Until(47.4f); Close(cs, r, n.Face, 1.35f); yield return cs.Until(51.6f);
            // from far off: two old birds, one boat, and the sky opening behind them
            cs.Look(mid + sideOn * 9f + Vector3.up * 2f, mid, 42f); cs.Move(mid + sideOn * 17f + inn * 5f + Vector3.up * 8f, mid + Vector3.up * 0.5f, 42f, 11f); cs.Blur = 0f; cs.Lit(null); Weather.I?.Set(WeatherKind.Clear); WorldClock.I?.SetHour(6f); yield return cs.Until(63f);
            partner = "Rook"; framed = null; r.Look(n); n.Look(r); yield return Talk(cs, L("Nell", "You're late.").M(Mood.Stern).G(Gest.Hips).To("Rook").C(Cutscene.Cut.Close), L("Rook", "I was struck.").M(Mood.Shy).To("Nell").C(Cutscene.Cut.Close), L("Nell", "I know. I SAW. And then you came AGAIN, you silly bird.").M(Mood.Stern).To("Rook").C(Cutscene.Cut.Close));
            // he has not laughed for three years
            yield return cs.Hold(0.6f); r.Feel(Mood.Happy); r.Do(Gest.Laugh, 3f); Cutscene.Sfx("sfx_giggle", 0.4f, 0.7f); Close(cs, r, n.Face, 1.15f); yield return cs.Hold(2.6f); n.Feel(Mood.Happy); n.Do(Gest.Laugh, 1.6f); Close(cs, n, r.Face, 1.15f); yield return cs.Hold(1.6f);
            var t9 = Put("Tama", Shore(ShoreX - 2.4f, 6.5f), n.Feet, Mood.Excited); if (t9 != null)
            {
                t9.WalkTo(Shore(ShoreX - 1.4f, 0.8f), 3.4f); cs.Look(mid + sideOn * 6.8f + inn * 2f + Vector3.up * 1f, mid + inn * 0.5f, 42f); yield return cs.Hold(2.2f); n.Look(t9); partner = "Tama";
                yield return Talk(cs, L("Tama", "Were you DEAD?").M(Mood.Excited).To("Nell").C(Cutscene.Cut.Close), L("Nell", "No, love. I was on a rock.").M(Mood.Happy).To("Tama").C(Cutscene.Cut.Close), L("Tama", "What did you EAT?").M(Mood.Excited).To("Nell").C(Cutscene.Cut.Close), L("Nell", "Fish. Three years of fish. I never want to see another fish.").M(Mood.Weary).G(Gest.Shake).To("Tama").C(Cutscene.Cut.Close));
            }
            // everybody looks at you, and at your rod
            var rod = FilmRod(y, y.Face + y.Front * 2.2f, out var line); line.enabled = false; foreach (var p in Puppet.All) if (p != y) p.Look(y); y.Look(n); framed = null; Medium(cs, n, y.Face); yield return cs.Hold(1.4f); y.Feel(Mood.Shy); Medium(cs, y, n.Face); yield return cs.Hold(2.6f);
            cs.Score(null, fade: 4f); yield return cs.FadeTo(1f, 1.4f, Cutscene.Night); afloat = false; Rider.Off(n); n.Sitting = false; y.Let(); Destroy(rod.gameObject); VoltSky.Quiet = false; Puppet.ReleaseAll(); WorldClock.I?.SetHour(9.5f); var home = OnVolt(0f, -58f); PlayerController.I.Warp(home + Vector3.up * 0.1f, YawAt(home, shore)); yield return null; yield return Done9(cs, shore + Vector3.up);
        }

        // ------------------------------------------------------------------ 9. after

        IEnumerator GiftScene()
        {
            var cs = Cutscene.I; if (NoFilm(cs, "blue")) { GiveBlue(); yield break; } yield return Hush(); NellHere(true); var shore = Shore(); var inn = -Outward; var rr = VRight; var me = Shore(ShoreX - 1.9f, 2.4f); yield return Black(cs, me, shore); var n = Put("Nell", Shore(ShoreX - 1.45f, 0.5f), me, Mood.Happy); var r = Put("Rook", Shore(ShoreX + 1.5f, 1f), shore, Mood.Happy); var boat = Set9 != null ? Set9.Blue : null; if (n == null || r == null || boat == null) { Mark("blue"); GiveBlue(); SaveGame.Save(); Nobody(cs); yield break; }
            Beach(0f); Survey(shore, inn, 16f); var y = Enter(cs, n.Feet); moved_ = true; y.At(me, n.Feet); y.Look(n); n.Look(y); r.Look(n); partner = "Nell"; side = -rr; cs.Look(Cutscene.Tone.Warm); var see = shore + inn * 0.6f + Vector3.up * 0.7f; cs.Look(see + inn * 6f - rr * 2.6f + Vector3.up * 1.4f, see, 44f); cs.Lit(null); yield return cs.FadeTo(0f, 0.7f); yield return cs.Hold(1.6f);
            yield return Talk(cs, L("Nell", "There you are. I'm done with boats. Take her.").M(Mood.Happy).G(Gest.Offer).To("You").C(Cutscene.Cut.Close)); yield return React(cs, y, boat.position + Vector3.up * 0.4f, Mood.Worried, Gest.None, 1.4f);
            yield return Talk(cs,
                L("You", "Your boat? Really?").M(Mood.Shy).To("Nell").C(Cutscene.Cut.Close),
                L("Nell", "She always comes back. I'd like her to see something nice first.").M(Mood.Calm).To("You").C(Cutscene.Cut.Close));
            yield return React(cs, y, n.Face, Mood.Happy, Gest.Heart, 1.9f); yield return Talk(cs, L("Rook", "She's got holes in her. I've got planks.").M(Mood.Proud).G(Gest.Hips).To("You").C(Cutscene.Cut.Close)); yield return cs.FadeTo(1f, 0.4f, Cutscene.Night);
            // one plank each. Tama's is the crooked one
            float left = Vector3.Dot(boat.right, rr) > 0f ? -1f : 1f; var nailed = new List<GameObject>(); var who = new[] { "Sable", "Amber", "Tama" }; var line = new[] { L("Sable", "Mine's the straight one.").M(Mood.Proud), L("Amber", "Mine's the expensive one.").M(Mood.Happy), L("Tama", "Mine's the crooked one!").M(Mood.Excited).G(Gest.ArmsUp) }; Color[] col = { new Color(0.9f, 0.45f, 0.3f), new Color(0.95f, 0.78f, 0.35f), new Color(0.5f, 0.72f, 0.45f) }; float[] zs = { 1.05f, 0.35f, -0.35f }, tilt = { 0f, -2f, 17f };
            y.At(Shore(ShoreX - 4.2f, 3.4f), shore); n.At(Shore(ShoreX - 5.4f, 3.8f), shore); r.At(Shore(ShoreX + 1.7f, 0.6f), shore);
            foreach (int i in new[] { 2, 1, 0 })
            {
                var g = PropKit.Part(boat, PrimitiveType.Cube, Skin(boat, left, zs[i], 0.2f), new Vector3(0.05f, 0.15f, 0.62f), new Vector3(tilt[i], 0f, 0f), col[i]); nailed.Add(g); vProps.Add(g); foreach (float e in new[] { -0.42f, 0.42f }) PropKit.Part(g.transform, PrimitiveType.Sphere, new Vector3(left * 0.55f, 0f, e), new Vector3(0.5f, 0.2f, 0.05f), Vector3.zero, new Color(0.3f, 0.3f, 0.36f), false);
                var p = Cast(who[i]); if (p == null) continue; var plank = g.transform.position; var at = OnGround(boat.TransformPoint(new Vector3(left * 1.45f, 0f, zs[i] + 0.3f))); at.y = Mathf.Max(at.y, 0f); p.At(at, plank, false); p.Pinned = true; p.Look(plank); framed = null;
                cs.Look(at - rr * 2.6f + inn * 1.7f + Vector3.up * 1.1f, Vector3.Lerp(p.Face, plank, 0.45f), 40f); cs.Lit(() => p != null ? p.Face : at); cs.Blur = 0.3f; yield return cs.FadeTo(0f, 0.25f); for (int h = 0; h < 3; h++) { p.Do(Gest.Knock, 0.7f); yield return cs.Hold(0.18f); AudioHub.Play(AudioHub.Thud, 0.6f, 1.5f + 0.1f * h); cs.Jolt(0.05f); yield return cs.Hold(0.4f); }
                p.Look(y); if (line[i].gest != Gest.None) p.Do(line[i].gest, 1.6f); cs.Syllable = (w, k) => { if (p != null && w == p.who) p.Syllable(k); }; yield return cs.Say(line[i]); yield return cs.Hold(0.4f); yield return cs.FadeTo(1f, 0.25f, Cutscene.Night); p.Pinned = false; p.At(Shore(ShoreX - 7f - i, 9f), shore);
            }
            // she has a look at it. Then the wind turns, and comes in from the sea
            n.At(Shore(ShoreX - 1.45f, 1.5f), shore); y.At(Shore(ShoreX - 2.6f, 2.95f), n.Feet); n.Look(boat.position); y.Look(boat.position); framed = null; cs.Look(see + inn * 5f - rr * 3.6f + Vector3.up * 1.6f, see + Outward * 0.8f, 44f); cs.Lit(null); yield return cs.FadeTo(0f, 0.4f); yield return cs.Hold(2.2f); y.Look(n);
            var past = Shore() + (Flat(FarRock - shore).normalized * 60f) + Vector3.up * 3f; AudioHub.Play(AudioHub.Whoosh, 0.22f, 0.5f); n.Look(past); Close(cs, n, past, 1.1f); yield return cs.Hold(1.5f);
            yield return Talk(cs, L("Nell", "Can you smell that?").M(Mood.Calm).To("You").C(Cutscene.Cut.Keep)); y.Look(past); Close(cs, y, past, 1.1f); yield return cs.Hold(1.1f);
            yield return Talk(cs,
                L("You", "It smells sweet.").M(Mood.Happy).To("Nell").C(Cutscene.Cut.Keep),
                L("Nell", "Every morning, from out there, past my rock. Like somebody's baking. And I had FISH.").M(Mood.Weary).G(Gest.Point, past).To("You").C(Cutscene.Cut.Close),
                L("You", "What is it?").M(Mood.Calm).To("Nell").C(Cutscene.Cut.Close),
                L("Nell", "I never found out. You've got a boat. Go and look, and tell me.").M(Mood.Happy).To("You").C(Cutscene.Cut.Close));
            yield return React(cs, y, n.Face, Mood.Happy, Gest.Heart, 1.8f);
            yield return cs.FadeTo(1f, 0.7f, Color.black); foreach (var g in nailed) if (g != null) Destroy(g); Puppet.ReleaseAll(); boat.gameObject.SetActive(false); Mark("blue"); GiveBlue(); SaveGame.Save(); yield return EveningFilm(cs);
        }

        /// Where the hull's skin is at (z, y), on the left (-1) or right side. From the mesh when it can be read, otherwise about right.
        static Vector3 Skin(Transform boat, float s, float z, float y)
        {
            float x = 0f; foreach (var f in boat.GetComponentsInChildren<MeshFilter>()) { if (f.sharedMesh == null || !f.sharedMesh.isReadable) continue; foreach (var v in f.sharedMesh.vertices) { var p = boat.InverseTransformPoint(f.transform.TransformPoint(v)); if (Mathf.Abs(p.z - z) < 0.22f && Mathf.Abs(p.y - y) < 0.12f) x = Mathf.Max(x, p.x * s); } } return new Vector3(s * ((x > 0.2f ? Mathf.Min(x, 1.1f) : 0.8f) + 0.02f), y, z);
        }
        static void GiveBlue() { Boat.Blue = true; var b = Boat.I; if (b == null) return; b.Leave(); b.Mend(); b.Warp(Volt.Berth, Volt.BerthYaw); }

        /// cue_leave from its violins on: 23.9 her new coat, 42.3 the open sea and a light on it, 60.8 the steps, 72.7 the lamp stumbles.
        IEnumerator EveningFilm(Cutscene cs)
        {
            var b = Volt.Berth; var rr = VRight; var o = Outward; var dock = OnVolt(0f, Volt.DockY + 3f); yield return Black(cs, dock, b, 18.2f); Weather.I?.Set(WeatherKind.Clear, true); FarLight.Wake(); var y = Enter(cs, b); moved_ = true; cs.Look(Cutscene.Tone.Gold); cs.Lit(null);
            Vector3 Deck(float x, float out_) => OnVolt(x, Volt.DockY - out_); cs.Score("cue_leave", 0.85f, 23.6f, 0.3f); y.At(Deck(0.4f, 11.5f), b); y.Look(b); y.Feel(Mood.Happy); cs.Look(b + rr * 4.6f + o * 2.6f + Vector3.up * 1.5f, b + Vector3.up * 0.6f, 42f); cs.Move(b + rr * 5.4f - o * 2.4f + Vector3.up * 1.9f, b + Vector3.up * 0.7f, 40f, 8f); cs.Hand = 0.06f; cs.Blur = 0.1f; yield return cs.FadeTo(0f, 0.9f); yield return cs.Until(32f); yield return cs.FadeTo(1f, 0.4f, Cutscene.Night);
            // night, and for the first time in years you can see all the way to where the sky ends
            WorldClock.I?.SetHour(22f); var way = FarLight.Way; var s = Put("Sable", Deck(-0.65f, 20.5f), Deck(-0.65f, 20.5f) + way * 5f, Mood.Calm); y.At(Deck(0.6f, 20.2f), Deck(0.6f, 20.2f) + way * 5f); var far = y.Face + way * 200f + Vector3.up * 3f; y.Look(far); s?.Look(far); Survey(y.Feet, way, 12f); partner = "Sable"; var back = Vector3.Lerp(Deck(-0.65f, 20.5f), Deck(0.6f, 20.2f), 0.5f) + Vector3.up * 1.25f; cs.Look(Cutscene.Tone.Cold);
            cs.Look(back - way * 4.2f + Vector3.up * 0.35f, back + way * 30f + Vector3.up * 1.6f, 44f); cs.Lit(null); cs.Blur = 0f; yield return cs.Hold(1.2f); yield return cs.FadeTo(0f, 0.8f); yield return cs.Hold(1.2f); framed = null;
            if (s != null) { yield return Talk(cs, L("Sable", "See that light, far out? The storm was always in the way.").M(Mood.Calm).G(Gest.Point, far).To("You").C(Cutscene.Cut.Close)); y.Look(far); s.Look(far); }
            cs.Look(back + way * 1.2f + Vector3.up * 0.9f, back + way * 200f + Vector3.up * 5f, 17f); cs.Lit(null); cs.Blur = 0f; yield return cs.Hold(3.6f); framed = null; if (s != null) { yield return Talk(cs, L("You", "Who needs a light that big?").M(Mood.Calm).To("Sable").C(Cutscene.Cut.Close)); y.Look(far); Close(cs, y, far); yield return cs.Hold(1.5f); }
            // two old cranes come up the steps with one kettle
            var step = InVolt("step"); Vector3 St(float x, float up) => OnGround(step + rr * x - o * up); yield return Black(cs, St(3f, -6f), step, 19.8f); y = Enter(cs, step); moved_ = true; Rider.On(y, () => (step + Vector3.down * 40f, Quaternion.identity)); Survey(step, o, 14f); cs.Look(Cutscene.Tone.Gold); var r = Put("Rook", St(-0.75f, -3.4f), St(-0.75f, 4f), Mood.Calm); var n = Put("Nell", St(0.75f, -3.9f), St(0.75f, 4f), Mood.Happy); Transform pot = null;
            if (r != null && n != null)
            {
                if (Set9 != null && Set9.Kettle != null) { pot = Instantiate(Set9.Kettle.gameObject).transform; vProps.Add(pot.gameObject); pot.gameObject.SetActive(true); pot.localScale = Set9.Kettle.lossyScale * 0.62f; pot.position = r.Face + r.Front * 0.45f + Vector3.down * 0.6f; Carried.Give(pot, r).off = new Vector3(0f, -0.6f, 0.5f); }
                r.WalkTo(St(-0.75f, 1.4f), 0.9f); n.WalkTo(St(0.75f, 1.4f), 0.9f); cs.Look(St(2.6f, -5.6f) + Vector3.up * 0.9f, St(0f, -0.6f) + Vector3.up * 1f, 42f); cs.Lit(() => r != null ? r.Face : step, 0.7f); yield return cs.FadeTo(0f, 0.6f); yield return cs.Hold(1.8f); r.Look(n); n.Look(r); framed = null; cs.Syllable = (w, k) => { foreach (var p in Puppet.All) if (p.who == w) p.Syllable(k); };
                yield return cs.Say(L("Rook", "Mind the third step."), L("Nell", "I KNOW about the third step.")); r.Do(Gest.Laugh, 1.6f); yield return cs.Hold(0.8f);
                yield return cs.FadeTo(1f, 0.35f, Cutscene.Night); foreach (var (p, x) in new[] { (r, -0.6f), (n, 0.6f) }) { p.Let(); p.At(St(x, 1.2f), St(x, 1.2f) + o * 8f); p.Sitting = true; p.SitLegs = 58f; p.Look(step + o * 40f + Vector3.up * 3f); p.Feel(Mood.Happy); } if (pot != null) { var c = pot.GetComponent<Carried>(); if (c != null) { c.by = null; Destroy(c); } r.Let(); pot.SetPositionAndRotation(St(0f, 1.1f), Quaternion.LookRotation(o)); }
                var sit = St(0f, 1.2f); cs.Look(sit + o * 6.4f + rr * 1.2f + Vector3.up * 1.6f, sit + Vector3.up * 0.8f, 40f); cs.Move(sit + o * 9.5f + rr * 1.6f + Vector3.up * 2.6f, sit + Vector3.up * 1.4f, 42f, 8f); yield return cs.FadeTo(0f, 0.5f); yield return cs.Hold(5f); n.Look(r); yield return cs.Hold(1.4f); r.Look(n); yield return cs.Hold(1.4f); yield return cs.FadeTo(1f, 0.5f, Cutscene.Night);
            }
            if (pot != null) Destroy(pot.gameObject); Rider.Off(y); yield return Black(cs, OnBridge(-0.6f, -7f), LampFoot, 21.5f);
            // the lamp burns, perfectly steady. He does miss it
            LampAt(1f); var w9 = Put("Wick", OnBridge(0.55f, 1.4f), LampFoot, Mood.Calm); y = Enter(cs, LampFoot); moved_ = true; var hide = OnBridge(0f, 0f) + Vector3.down * 40f; Rider.On(y, () => (hide, Quaternion.identity)); var along = BridgeWay(0f, 1f); Survey(OnBridge(0f, 1f), -ToSea, 12f); if (cs.ScoreTime > 66f || cs.ScoreTime < 58f) cs.Score("cue_leave", 0.8f, 61f, 1.5f); var eye = OnBridge(-1.2f, -2.6f) + Vector3.up * 1.5f; var whole = Vector3.Lerp(OnBridge(0.55f, 1.4f) + Vector3.up * 0.9f, LampGlass, 0.5f);
            if (w9 != null)
            {
                w9.Look(LampGlass); cs.Look(eye, whole, 48f); cs.Lit(null); yield return cs.FadeTo(0f, 0.7f); yield return cs.Hold(2.2f); framed = null; Close(cs, w9, LampGlass, 1.15f); yield return cs.Hold(0.8f); cs.Syllable = (w, k) => { if (w == "Wick" && w9 != null) w9.Syllable(k); }; yield return cs.Say(L("Wick", "...I do miss it.")); cs.Look(eye, whole, 48f); cs.Lit(null); yield return cs.Until(71.6f); w9.Do(Gest.Reach, 1.1f, LampGlass); yield return cs.Hold(0.55f); AudioHub.Play(AudioHub.Tick, 0.7f, 1.6f); yield return cs.Until(72.7f); yield return Knocks(true, null, 0.12f, 1.3f); w9.Feel(Mood.Happy); w9.Hop(0.12f); yield return cs.Hold(0.7f); w9.Ahead(); w9.WalkTo(OnBridge(-0.4f, 9f), 1.5f); yield return cs.Hold(1.7f);
            }
            // the last picture belongs to the lamp
            cs.Score(null, fade: 5f); cs.Look(LampGlass - ToSea * 3f - along * 1.1f + Vector3.down * 0.5f, LampGlass, 40f); cs.Move(LampGlass - ToSea * 2.2f - along * 0.8f + Vector3.down * 0.3f, LampGlass, 36f, 5f); cs.Lit(null); if (cs.Fade > 0.1f) yield return cs.FadeTo(0f, 0.5f); yield return cs.Hold(2.4f); StartCoroutine(Knocks(true, null, 0f)); yield return cs.Hold(2.6f); yield return cs.FadeTo(1f, 1.8f, Color.black); Rider.Off(y); Puppet.ReleaseAll();
            WorldClock.I?.SetHour(8f); PlayerController.I.Warp(dock + Vector3.up * 0.1f, Volt.BerthYaw); lampT = 9f; lampEvery = 240f; yield return cs.Hold(0.6f); yield return Done9(cs, Volt.Berth + Vector3.up * 0.8f);
        }
    }
}
