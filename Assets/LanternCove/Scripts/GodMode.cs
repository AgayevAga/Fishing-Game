using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace LanternCove
{
    /// The test menu (editor and development builds only). F1 opens it, and everything is a button:
    /// go somewhere, jump to a part of the story, get gear, change the day. While it is closed,
    /// F2 flies (WASD, Space up, Ctrl down, Shift fast, wheel = speed) and F1 brings it back.
    /// Anything that cheats makes this a test run: it isn't saved, so the real save stays as it was.
    public class GodMode : MonoBehaviour
    {
        public static GodMode I { get; private set; }
        public bool Open { get; private set; }

        public Font font;
        public Font titleFont;

        class Btn { public RectTransform rt; public Image bg; public Text text; public Action act; public Func<bool> on; }
        readonly List<Btn> buttons = new List<Btn>();
        CanvasGroup panel; RectTransform window;
        Text status, badge; GameObject badgeBox;
        Canvas hudCanvas;
        float clockSpeed = 1f;
        bool hudOff;

        void Awake()
        {
            // a test tool: never in a release build (players would get flying and instant fish)
            SaveGame.Paused = false;
            if (!Application.isEditor && !Debug.isDebugBuild) { Destroy(gameObject); return; }
            I = this;
        }

        void Start()
        {
            var hud = FindAnyObjectByType<HudView>();
            if (hud != null)
            {
                if (font == null) font = hud.font;
                if (titleFont == null) titleFont = hud.titleFont;
                hudCanvas = hud.GetComponentInChildren<Canvas>();
            }
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (titleFont == null) titleFont = font;
            Build();
        }

        void OnDestroy() { if (I == this) I = null; }

        // ------------------------------------------------------------------ what the buttons do

        static PlayerController Pc => PlayerController.I;
        static FishingController Fc => FishingController.I;
        static void Test() => SaveGame.Paused = true;

        static void Ashore() { Fc?.ResetLine(); if (Boat.I != null) Boat.I.Leave(); if (Pc != null) Pc.Flying = false; }

        /// Stand at a spot on the ground and look at another.
        static void Stand(Vector2 at, Vector2 look)
        {
            Ashore();
            Pc.Warp(new Vector3(at.x, Mathf.Max(1.2f, Island.Height(at.x, at.y) + 0.2f), at.y), Mathf.Atan2(look.x - at.x, look.y - at.y) * Mathf.Rad2Deg, 6f);
            AudioHub.Play(AudioHub.Whoosh, 0.5f, 1.2f);
        }

        static void GoIsle(string id)
        {
            var s = Isles.Named(id);
            if (s.index == 0) { Stand(Island.Village + new Vector2(0.5f, -18f), Island.Village + new Vector2(0f, -80f)); return; }
            var l = s.Landing; Stand(new Vector2(l.x, l.z), s.World(s.village));
            if (Tackle.I.HasBoat && Boat.I != null) { var h = Boat.Harbour(s); Boat.I.Warp(h.Berth, h.BerthYaw); }
        }

        static void GoSea(Vector3 at, float yaw)
        {
            Ashore();
            var b = Boat.I;
            if (b != null && Tackle.I.HasBoat) { b.Mend(); b.Warp(at, yaw); Pc.Warp(b.Seat, yaw, 2f); b.Board(Pc); }
            else { Pc.Flying = true; Pc.Warp(at + Vector3.up * 6f, yaw, 4f); }
        }

        /// The shark by himself: null is the fight in the square of Under, otherwise a course of SharkRide.
        static void TestRide(string course)
        {
            if (course == null) { Landlord("shark", "deep"); return; }      // as in the story, with the film of how it ends
            Test(); GoIsle("city"); GameLoop.I.SetTool(false);
            SharkRide.Play(course, ok => { if (Shark.I != null) Destroy(Shark.I.gameObject); if (course == "landlord") { Landlord("ridden", "city"); Chapter.I.Surface(); } });      // and then the film of how it ends
        }

        static void GoStorm() => GoSea(new Vector3(600f, 0f, -5f), 50f);
        static void GoRocks() => GoSea(new Vector3(Isles.FireRock.x - 22f, 0f, Isles.FireRock.y + 20f), 130f);
        static void GoPit() { var s = Isles.Named("sand"); Stand(s.World(Island.SandPit + new Vector2(13f, 0f)), s.World(Island.SandPit)); }

        static void GoHorn() { var s = Isles.Named("bubble"); Stand(s.World(5f, 12f), s.World(4f, 25f)); }

        static readonly string[] JungleKeys = { "way1", "jungle", Chapter.Blind, Chapter.Deaf, Chapter.Silent, "lulu" }, SnowKeys = { "way2", "snowask", "snow" }, DuneKeys = { "way3", "dune" }, WordKeys = { "way5", "fizz", "ga", "gb", "gc", "w1", "w2", "w3" }, SoapKeys = { "words" }, WhaleKeys = { "soap" }, DiveKeys = { "whale", "dive" };

        /// Sets the whole story to one point: what has happened, the boat and the line you would have by then.
        static void Story(int stage, int hull, int line, string isle, params string[][] done)
        {
            Test(); Ashore();
            Villager.Helped.RemoveWhere(k => k.StartsWith("q:"));
            foreach (var set in done) foreach (var k in set) Villager.Helped.Add("q:" + k);
            if (stage > 0) foreach (var k in new[] { "intro", "open", "supper0", "supper1", "supper2" }) Villager.Helped.Add("q:" + k); else GameLoop.I.Discovered.Clear();
            var here = Isles.Named(isle);
            Isles.Visited.Clear();
            for (int i = 0; i <= here.index; i++) Isles.Visited.Add(Isles.All[i].id);
            var t = Tackle.I; int gear = Mathf.Min(3, here.index);
            t.LoadState(new SaveGame.Data { tiers = new List<int> { gear, gear, gear, line, gear, hull, hull > 0 ? Mathf.Min(3, here.index) : 0, hull > 0 ? 1 : 0, 0 }, shed = new List<int>(t.Shed) });
            Chapter.I.LoadState(stage, stage > 0, stage > 1 ? 1 : 0, stage > 2, here.index >= 5);
            Lanterns.I?.LoadState(Lanterns.LitAt(here));
            if (Goal.I != null) Goal.I.Shown = Goal.I.Part;
            if (Fc != null) Fc.WormStage = Fc.WhaleStage = 0;
            Boat.I?.Mend();
            GoIsle(isle);
        }

        static void Ray(int stage) { Story(3, 4, Chapter.AnchorLine, "sand", JungleKeys, SnowKeys, new[] { "way3" }); GoPit(); Fc.WormStage = stage; Fc.Notify("Cast into the sand pit.", true); }

        static void Bub(params string[][] more) { var l = new List<string[]> { JungleKeys, SnowKeys, DuneKeys }; l.AddRange(more); Story(3, 4, Chapter.AnchorLine, "bubble", l.ToArray()); }
        /// Into the story of the shark. n: how many of its keys have already happened.
        static readonly string[] SharkKeys = { "feast", "lampson", "shark", "lost", "fathom", "pip", "no1", "no2", "dorsa", "ride1", "ride2", "notch", "ori", "hum1", "hum2", "hum3", "truth", "dark", "ridden", "surface", "volt" };
        static void Landlord(string upTo, string isle, Func<Vector3> at = null)
        {
            Chapter.I.UnderReset(); int n = upTo == null ? 0 : Array.IndexOf(SharkKeys, upTo) + 1;
            Story(3, 4, Chapter.AnchorLine, isle, JungleKeys, SnowKeys, DuneKeys, WordKeys, SoapKeys, WhaleKeys, DiveKeys, new ArraySegment<string>(SharkKeys, 0, n).ToArray());
            if (at != null) { var p = at(); var c = Isles.Named(isle).Centre3; Pc.Warp(p + Vector3.up * 0.2f, Mathf.Atan2(c.x - p.x, c.z - p.z) * Mathf.Rad2Deg, 6f); }
        }
        static void Feast() { Landlord("feast", "deep", () => Chapter.InUnder("table")); var f = FishTable.Find(Chapter.Sprat); for (int i = 0; i < Chapter.SpratNeed; i++) GameLoop.I.Bag.Take(new BagItem { fish = f, coins = f.Price }); }

        /// Thunder Isle with the rod that catches lightning, and a grey kettle when the story's own is not there.
        static void VoltTest() { Landlord("volt", "volt"); Villager.Helped.Add("q:vfork"); VoltRod.On = true; var s = Isles.Named("volt"); Stand(s.World(-1f, -66f), s.World(18.5f, -64.5f)); VoltGuard.TestKettle(s.World(4f, -72f)); }
        static void GuardTest() { Landlord("volt", "volt"); VoltRod.On = true; foreach (var k in new[] { "vkite", "vfork", "bite", "goodnight", "ready" }) Villager.Helped.Add("q:" + k); Hour(22.5f); var m = Isles.Named("volt").World(VoltLand.Bridge); var l = Isles.Named("volt").World(66f, -70f); Pc.Warp(new Vector3(m.x, VoltLand.BridgeH + 1.4f, m.y), Mathf.Atan2(l.x - m.x, l.y - m.y) * Mathf.Rad2Deg, 0f); GameLoop.I.SetTool(false); VoltGuard.Play(null); }

        /// The blue boat. n: how many of its keys have already happened; a few steps away from where it goes on. film: one of its films at once.
        static void BlueBoat(int n, string spot, float hour, string film = null)
        {
            Landlord("volt", "volt"); for (int i = 0; i < n; i++) Villager.Helped.Add("q:" + Chapter.VoltKeys[i]); VoltGuard.Stage = 0; Hour(hour); Sky(WeatherKind.Cloudy);
            var s = Isles.Named("volt"); Vector3 to = spot switch { "beach" => s.Berth, "kettle" => VoltPlaces9.At("kettle"), "table" => VoltPlaces9.At("table"), "bridge" => VoltPlaces9.At("lamp"), _ => VoltPlaces9.At("shed") };
            Vector2 from = spot switch { "beach" => s.World(0.5f, -62f), "kettle" => s.World(-46.5f, -9f), "table" => s.World(-3f, -18.4f), "bridge" => s.World(27f, -36f), _ => s.World(0f, -60f) }; Stand(from, new Vector2(to.x, to.z));
            if (n >= Chapter.VoltKeys.Length && Boat.I != null) Boat.I.Warp(s.Berth, s.BerthYaw); if (film != null) { GameLoop.I.SetTool(false); Chapter.I.VoltFilm(film); }
        }

        static void IcingBoxes() { Test(); Ashore(); IcingTest.Place(); GameLoop.I.SetTool(false); }

        static int cakeFish; static readonly string[] CakeFish = { "Polite Perch", "Blanket Sole", "Knot Eel", "Puff Bream", "" };
        /// Every water is cake mix and this fish comes; the fifth press puts everything back.
        static void NextCakeFish() { Test(); FishingController.CakeTest = CakeFish[cakeFish++ % 5]; Fc.Notify(FishingController.CakeTest.Length > 0 ? FishingController.CakeTest + " bites everywhere now" : "The sea is water again"); }
        static void RisingSea(int stage) { Test(); Ashore(); GameLoop.I.SetTool(false); CakeSea.Real = null; CakeSea.Stage = stage; Icing.Wipe(); CakeSea.Play(() => Fc.Notify("The sea sat down.", true)); }

        static void GoShore() { var s = Isles.Named("bubble"); var p = Chapter.Planks(20f, 0f); Ashore(); Pc.Warp(p + Vector3.up * 0.2f, Mathf.Atan2(s.outward.x, s.outward.y) * Mathf.Rad2Deg, 6f); }

        static void Hull(int tier)
        {
            Test();
            var t = Tackle.I; var l = new List<int>(); for (int i = 0; i < Tackle.Tracks.Length; i++) l.Add(t.Tier(i));
            l[Tackle.Hull] = tier; if (tier == 0) l[Tackle.Sail] = l[Tackle.Lamp] = l[Tackle.Box] = 0;
            t.LoadState(new SaveGame.Data { tiers = l, shed = new List<int>(t.Shed) });
            Boat.I?.Mend();
        }

        static void Gear(bool best)
        {
            Test();
            var t = Tackle.I; var l = new List<int>();
            for (int i = 0; i < Tackle.Tracks.Length; i++) l.Add(i == Tackle.Hull || (i > Tackle.Hull && !t.HasBoat) ? t.Tier(i) : best ? Tackle.Tracks[i].steps.Length - 1 : 0);
            t.LoadState(new SaveGame.Data { tiers = l, shed = new List<int>(t.Shed) });
        }

        static void NewFish()
        {
            Test();
            var missing = new List<FishSpecies>();
            foreach (var f in FishTable.All) if (!f.junk && !f.quest && !GameLoop.I.Discovered.Contains(f.name)) missing.Add(f);
            if (missing.Count == 0) foreach (var f in FishTable.All) if (!f.junk && !f.quest) missing.Add(f);
            GameLoop.I.AddCatch(missing[UnityEngine.Random.Range(0, missing.Count)]);
        }

        static void FireFish() { Test(); var f = FishTable.Find(Chapter.Fire); for (int i = 0; i < Chapter.FireNeed; i++) GameLoop.I.Bag.Take(new BagItem { fish = f, coins = f.Price }); }

        static void Hour(float h) => WorldClock.I?.SetHour(h);
        static void Sky(WeatherKind k) => Weather.I?.Set(k, true);
        void Speed(float s) { clockSpeed = s; if (WorldClock.I != null) WorldClock.I.speed = s; }
        static void Fly() { if (Pc == null) return; Ashore0(); Pc.Flying = !Pc.Flying; }
        static void Ashore0() { if (Boat.I != null && Boat.I.Aboard) Boat.I.Leave(); }

        // ------------------------------------------------------------------ running

        void Update()
        {
            var kb = Keyboard.current; var loop = GameLoop.I;
            if (kb == null || loop == null || panel == null) return;
            if (kb.f1Key.wasPressedThisFrame || kb.backquoteKey.wasPressedThisFrame) Show(!Open);
            if (Open && loop.State != RunState.Tool) Open = false;          // Esc, or a scene took over
            panel.alpha = Mathf.MoveTowards(panel.alpha, Open ? 1f : 0f, Time.unscaledDeltaTime * 8f);
            panel.gameObject.SetActive(panel.alpha > 0.001f);

            var pc = Pc;
            if (!Open && loop.State == RunState.Running && pc != null)
            {
                if (kb.f2Key.wasPressedThisFrame) Fly();
                float wheel = pc.Flying && Mouse.current != null ? Mouse.current.scroll.ReadValue().y : 0f;
                if (Mathf.Abs(wheel) > 0.01f) pc.flySpeed = Mathf.Clamp(pc.flySpeed * (wheel > 0f ? 1.25f : 0.8f), 3f, 200f);
            }
            UpdateBadge(loop);
            if (!Open) return;

            var mouse = Mouse.current; Vector2 mp = mouse != null ? mouse.position.ReadValue() : Vector2.zero;
            Btn hit = null;
            foreach (var b in buttons)
            {
                bool over = RectTransformUtility.RectangleContainsScreenPoint(b.rt, mp, null), on = b.on != null && b.on();
                if (over) hit = b;
                b.bg.color = on ? Palette.Good : over ? Palette.Lantern : Color.white;
                b.text.color = on ? Palette.Cream : Palette.Cocoa;
                b.rt.localScale = Vector3.one * (over ? 1.03f : 1f);
            }
            var w = Weather.I; var c = WorldClock.I; Vector3 p = pc != null ? pc.transform.position : Vector3.zero;
            status.text = $"{Island.PlaceAt(p, out _)}  ({p.x:0}, {p.z:0})    {(c != null ? c.ClockText : "")}    {(w != null ? w.Here.ToString() : "")}    {Goal.I?.Title}\n"
                + (SaveGame.Paused ? "<color=#B4442F>Test run: nothing is saved. Stop and press Play to get your own game back.</color>" : "Your game is being saved as usual. Any story, gear or fish button turns saving off.");
            if (hit != null && mouse.leftButton.wasPressedThisFrame) { AudioHub.Play(AudioHub.Tick, 0.6f, 1.3f); hit.act(); }
        }

        void Show(bool on)
        {
            var loop = GameLoop.I;
            if (on && loop.State != RunState.Running) return;
            loop.SetTool(on);
            Open = on;
            AudioHub.Play(AudioHub.Tick, 0.6f, on ? 1.5f : 0.8f);
        }

        void UpdateBadge(GameLoop loop)
        {
            string s = "";
            void Add(bool yes, string what) { if (yes) s += (s.Length > 0 ? "  ·  " : "") + what; }
            Add(Pc != null && Pc.Flying, "flying"); Add(Fc != null && Fc.GodMode, "can't lose"); Add(Fc != null && Fc.AutoFight, "auto fight");
            Add(clockSpeed != 1f, clockSpeed == 0f ? "clock stopped" : $"clock x{clockSpeed:0}"); Add(SaveGame.Paused, "not saving");
            bool show = s.Length > 0 && !Open && !hudOff && loop.State != RunState.Ready && loop.State != RunState.Cutscene;
            if (badgeBox.activeSelf != show) badgeBox.SetActive(show);
            if (show) badge.text = "TEST   " + s + "   (F1)";
        }

        // ------------------------------------------------------------------ UI

        const float W = 1790f, H = 904f, ColW = 234f;

        void Build()
        {
            var canvasGo = new GameObject("GodMode Canvas", typeof(Canvas), typeof(CanvasScaler));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            badgeBox = new GameObject("Badge", typeof(RectTransform)); badgeBox.transform.SetParent(canvasGo.transform, false);
            var br = (RectTransform)badgeBox.transform; br.anchorMin = br.anchorMax = br.pivot = new Vector2(0f, 0f); br.anchoredPosition = new Vector2(30f, 24f); br.sizeDelta = new Vector2(700f, 34f);
            badge = Label(br, titleFont, 20, Palette.Cream, Vector2.zero, new Vector2(700f, 34f), TextAnchor.MiddleLeft);
            badge.gameObject.AddComponent<ThickOutline>().size = 2.5f;

            var root = new GameObject("Panel", typeof(RectTransform), typeof(CanvasGroup));
            root.transform.SetParent(canvasGo.transform, false);
            window = (RectTransform)root.transform;
            window.anchorMin = window.anchorMax = window.pivot = new Vector2(0.5f, 0.5f);
            window.sizeDelta = new Vector2(W, H);
            panel = root.GetComponent<CanvasGroup>(); panel.alpha = 0f; panel.blocksRaycasts = false;
            Img(window, UiArt.Bubble(26), Palette.Cream, Vector2.zero, new Vector2(W, H)).type = Image.Type.Sliced;
            Label(window, titleFont, 38, Palette.Cocoa, new Vector2(34f, -18f), new Vector2(500f, 50f), TextAnchor.MiddleLeft).text = "Test menu";
            status = Label(window, font, 19, Palette.Cocoa, new Vector2(270f, -18f), new Vector2(1330f, 54f), TextAnchor.UpperLeft);

            Column(0, "Go to",
                ("Lantern Cove", () => GoIsle("cove"), null), ("Parrot Isle", () => GoIsle("jungle"), null), ("Snowdrift Isle", () => GoIsle("snow"), null),
                ("The Smoking Rocks", GoRocks, null), ("The Stormy Seas", GoStorm, null), ("Dune Isle", () => GoIsle("sand"), null), ("The sand pit", GoPit, null), ("The Library", () => GoIsle("library"), null), ("Bubble Isle", () => GoIsle("bubble"), null), ("Under", () => GoIsle("deep"), null), ("The bubble horn", GoHorn, null), ("Fathom", () => GoIsle("city"), null), ("Thunder Isle", () => GoIsle("volt"), null));
            Column(1, "Story: start from",
                ("The very beginning", () => Story(0, 0, 0, "cove"), null), ("The fire dream", () => { Test(); GameLoop.I.SetTool(false); Chapter.I.PlayDream(); }, null), ("The dream, the flash", () => { Test(); GameLoop.I.SetTool(false); Chapter.I.PlayBrief(false); }, null), ("The happy dream", () => { Test(); GameLoop.I.SetTool(false); Chapter.I.PlayBrief(true); }, null),
                ("The golden fish", () => Story(1, 0, 0, "cove"), null), ("Your first boat", () => Story(3, 1, 0, "cove"), null),
                ("Parrot Isle", () => Story(3, 1, 1, "jungle"), null), ("Snowdrift Isle", () => Story(3, 3, 2, "snow", JungleKeys), null),
                ("Into the Stormy Seas", () => { Story(3, 4, 3, "snow", JungleKeys, SnowKeys); GoStorm(); }, null), ("Dune Isle", () => Story(3, 4, 3, "sand", JungleKeys, SnowKeys), null),
                ("Dune Worm, stage 1", () => Ray(0), null), ("Dune Worm, stage 2", () => Ray(1), null), ("Dune Worm, stage 3", () => Ray(2), null),
                ("The Library", () => Story(3, 4, 4, "library", JungleKeys, SnowKeys, DuneKeys), null),
                ("Bubble Isle, Fizz", () => Bub(), null), ("Bubble Whale", () => { Bub(WordKeys, SoapKeys, WhaleKeys); GoShore(); }, null),
                ("The Landlord bites", () => TestRide(null), null), ("Ride: lesson 1", () => TestRide("lesson1"), null), ("Ride: lesson 2", () => TestRide("lesson2"), null), ("Ride: the Landlord", () => TestRide("landlord"), null));
            Column(2, "Boat and gear",
                ("+500 coins", () => { Test(); GameLoop.I.AddCoinsDebug(500); }, null), ("+5 of each material", () => { Test(); for (int i = 0; i < 5; i++) Tackle.I.Store(new List<FishSpecies>(Finds.All)); }, null),
                ("No boat", () => Hull(0), () => Tackle.I.Tier(Tackle.Hull) == 0), ("The Tern", () => Hull(1), () => Tackle.I.Tier(Tackle.Hull) == 1), ("The Ice Tern", () => Hull(3), () => Tackle.I.Tier(Tackle.Hull) == 3), ("The Storm Tern", () => Hull(4), () => Tackle.I.Tier(Tackle.Hull) == 4),
                ("Repair the boat", () => Boat.I?.Mend(), null), ("Best gear", () => Gear(true), null), ("First gear", () => Gear(false), null));
            Column(3, "Fish and help",
                ("Fly  (F2)", Fly, () => Pc != null && Pc.Flying), ("Can't lose", () => { Test(); Fc.GodMode = !Fc.GodMode; }, () => Fc != null && Fc.GodMode), ("Fights play themselves", () => { Test(); Fc.AutoFight = !Fc.AutoFight; }, () => Fc != null && Fc.AutoFight),
                ("A fish you haven't met", NewFish, null), ("5 fire fish", FireFish, null), ("Icing test", IcingBoxes, null), ("Icing: save and load", () => { Test(); IcingTest.PackAndUnpack(); }, null), ("Icing: wipe it all", () => { Test(); Icing.Wipe(); }, null), ("Cake: the sea rises (boxes)", () => RisingSea(0), null), ("Cake: only the last cast (boxes)", () => RisingSea(4), null), ("Cake: next cake fish", NextCakeFish, null), ("Sell everything", () => { Test(); GameLoop.I.SellBag(out _, out _, out _); }, null),
                ("Hide the HUD", () => { hudOff = !hudOff; if (hudCanvas != null) hudCanvas.enabled = !hudOff; }, () => hudOff));
            Column(4, "Day and weather",
                ("Dawn", () => Hour(6f), null), ("Noon", () => Hour(12f), null), ("Dusk", () => Hour(19f), null), ("Night", () => Hour(23f), null),
                ("Clear", () => Sky(WeatherKind.Clear), () => Weather.I.Current == WeatherKind.Clear), ("Rain", () => Sky(WeatherKind.Rain), () => Weather.I.Current == WeatherKind.Rain), ("Storm", () => Sky(WeatherKind.Storm), () => Weather.I.Current == WeatherKind.Storm), ("Fog", () => Sky(WeatherKind.Fog), () => Weather.I.Current == WeatherKind.Fog),
                ("Stop the clock", () => Speed(0f), () => clockSpeed == 0f), ("Normal clock", () => Speed(1f), () => clockSpeed == 1f), ("Fast clock", () => Speed(60f), () => clockSpeed == 60f));
            Column(5, "Story: the shark",
                ("Lamps for Under", () => Landlord(null, "deep"), null), ("The Lamp Feast", Feast, null), ("The attack", () => Landlord("lampson", "deep", () => Chapter.InUnder("table")), null), ("Arrival in Fathom", () => Landlord("lost", "deep", () => Chapter.InUnder("bell")), null),
                ("Dorsa", () => Landlord("pip", "city", () => Chapter.InFathom("noodles")), null), ("First lesson", () => Landlord("dorsa", "city", () => Chapter.InFathom("rail")), null), ("The Great Ring", () => Landlord("ride1", "city", () => Chapter.InFathom("rail")), null),
                ("Ori", () => Landlord("notch", "city", () => Chapter.InFathom("tower")), null), ("Lamp at the glass", () => Landlord("ori", "city", () => Chapter.InFathom("tower")), null), ("The blackout", () => Landlord("truth", "city", () => Chapter.InFathom("cafe")), null), ("Ride the Landlord", () => Landlord("dark", "city", () => Chapter.InFathom("locks")), null),
                ("The surface", () => Landlord("ridden", "city"), null), ("Waking up", () => Landlord("surface", "city"), null), ("Thunder Isle, after", () => Landlord("volt", "volt"), null), ("Lightning on the rod", VoltTest, null), ("The lightning show", () => { VoltTest(); GameLoop.I.SetTool(false); VoltRod.Demo(null); }, null), ("The guard on the bridge", GuardTest, null));
            Column(6, "Story: the blue boat",
                ("Ask Rook for a boat", () => BlueBoat(0, "shed", 15f), null), ("Hook the plank", () => BlueBoat(1, "beach", 15f), null), ("Tama's kite", () => BlueBoat(2, "bridge", 18.5f), null), ("Fork and kettle", () => BlueBoat(3, "kettle", 18.8f), null),
                ("Throw some lightning", () => BlueBoat(5, "kettle", 19f), null), ("One plate too many", () => BlueBoat(6, "table", 21.5f), null), ("It's a bite", () => BlueBoat(7, "bridge", 22f), null), ("Fetch Rook", () => BlueBoat(8, "beach", 22f), null),
                ("She says it every night", () => BlueBoat(9, "bridge", 23f), null), ("Everybody has a job", () => BlueBoat(10, "bridge", 9f), null), ("The two old poles", () => BlueBoat(11, "bridge", 11f), null), ("Bring Nell home", () => BlueBoat(12, "bridge", 21.5f), null),
                ("Film: the boat arrives", () => BlueBoat(13, "bridge", 4.6f, "home"), null), ("Nell at the harbour", () => BlueBoat(13, "beach", 9.5f), null), ("Film: the evening", () => BlueBoat(14, "beach", 18f, "evening"), null), ("After the blue boat", () => BlueBoat(14, "beach", 22f), null));
            Label(window, font, 19, Palette.Cocoa, new Vector2(34f, -H + 46f), new Vector2(1400f, 30f), TextAnchor.MiddleLeft).text = "F1 or Esc closes.  Flying: WASD, Space up, Ctrl down, Shift fast, mouse wheel changes the speed.";
            root.SetActive(false); badgeBox.SetActive(false);
        }

        void Column(int n, string title, params (string name, Action act, Func<bool> on)[] items)
        {
            float x = 34f + n * (ColW + 13f), step = Mathf.Min(54f, 716f / items.Length);      // a long column stands closer together
            Label(window, titleFont, 25, Palette.Cocoa, new Vector2(x + 4f, -88f), new Vector2(ColW, 36f), TextAnchor.MiddleLeft).text = title;
            for (int i = 0; i < items.Length; i++)
            {
                var bg = Img(window, UiArt.Bubble(16), Color.white, new Vector2(x, -130f - i * step), new Vector2(ColW, step - 7f)); bg.type = Image.Type.Sliced;
                bg.rectTransform.pivot = new Vector2(0.5f, 0.5f); bg.rectTransform.anchoredPosition += new Vector2(ColW * 0.5f, -(step - 7f) * 0.5f);
                var t = Label(bg.rectTransform, titleFont, 18, Palette.Cocoa, new Vector2(16f, 0f), new Vector2(ColW - 32f, step - 9f), TextAnchor.MiddleLeft);
                t.text = items[i].name;
                buttons.Add(new Btn { rt = bg.rectTransform, bg = bg, text = t, act = items[i].act, on = items[i].on });
            }
        }

        static Image Img(RectTransform parent, Sprite sprite, Color color, Vector2 pos, Vector2 size)
        {
            var go = new GameObject("Img", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var r = (RectTransform)go.transform;
            r.anchorMin = r.anchorMax = new Vector2(0f, 1f);
            r.pivot = new Vector2(0f, 1f);
            r.anchoredPosition = pos;
            r.sizeDelta = size;
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        static Text Label(RectTransform parent, Font f, int size, Color color, Vector2 pos, Vector2 box, TextAnchor anchor)
        {
            var go = new GameObject("Text", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var r = (RectTransform)go.transform;
            r.anchorMin = r.anchorMax = new Vector2(0f, 1f);
            r.pivot = new Vector2(0f, 1f);
            r.anchoredPosition = pos;
            r.sizeDelta = box;
            var t = go.GetComponent<Text>();
            t.font = f;
            t.fontSize = size;
            t.color = color;
            t.alignment = anchor;
            t.supportRichText = true;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }
    }
}
