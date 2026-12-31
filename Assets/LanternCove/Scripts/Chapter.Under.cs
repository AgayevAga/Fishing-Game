using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace LanternCove
{
    /// The Landlord, part one (Design/UnderStory.md): the Lamp Feast in Under, the shark, and the fight you lose.
    /// feast -> fish1..3 lampson -> shark -> lost, then Otto's bell to Fathom (Chapter.Fathom.cs) and the ride (Chapter.Surface.cs).
    /// Every step is a key in Villager.Helped, and UnderTick finds the way back in from any of them after loading.
    public partial class Chapter
    {
        public const string Sprat = "Button Sprat"; public const int SpratNeed = 3; const int UnderLamps = 40;
        static int SpratHeld => GameLoop.I != null ? GameLoop.I.Bag.Count(FishTable.Find(Sprat)) : 0;
        static int Hums => (Done("hum1") ? 1 : 0) + (Done("hum2") ? 1 : 0) + (Done("hum3") ? 1 : 0);
        static bool UnderTale => Done("dive") && !Done("volt");

        enum Step { Rest, Sprats, Bring, Attack, Bell, Ask, Dorsa, First, Second, Strap, Ori, Hum, Knock, Dark, Lock, Rise, Wake, Over }
        static Step Under => !Done("feast") ? Step.Rest : !Done("lampson") ? SpratHeld < SpratNeed ? Step.Sprats : Step.Bring : !Done("lost") ? Step.Attack : !Done("fathom") ? Step.Bell
            : !Done("pip") && !Done("dorsa") ? Step.Ask : !Done("dorsa") ? Step.Dorsa : !Done("ride1") ? Step.First : !Done("ride2") ? Step.Second : !Done("notch") ? Step.Strap
            : !Done("ori") ? Step.Ori : Hums < 3 ? Step.Hum : !Done("truth") ? Step.Knock : !Done("dark") ? Step.Dark : !Done("ridden") ? Step.Lock : !Done("surface") ? Step.Rise : !Done("volt") ? Step.Wake : Step.Over;

        // ------------------------------------------------------------------ the note in the corner

        string UnderTitle => Under switch
        {
            Step.Rest => "Goal: have a look round Under", Step.Sprats => "Goal: three Button Sprats", Step.Bring => "Goal: take the fish to Marina", Step.Attack => "Goal: stop the Landlord", Step.Bell => "Goal: get in Otto's bell",
            Step.Ask => "Goal: ask about sharks", Step.Dorsa => "Goal: the noodle lady, Dorsa", Step.First => "Goal: learn to ride Biscuit", Step.Second => "Goal: ride the Great Ring", Step.Strap => "Goal: talk to Dorsa",
            Step.Ori => "Goal: find Ori, the lamp maker", Step.Hum or Step.Knock => "Goal: lamp up to the glass", Step.Dark => "Goal: get Madam Sepia to help", Step.Lock => "Goal: meet the Landlord", _ => "Goal: hold on",
        };
        string UnderCount => Under == Step.Sprats || Under == Step.Bring ? $"{Mathf.Min(SpratNeed, SpratHeld)}/{SpratNeed}" : Under == Step.Hum ? $"{Hums}/3" : "";
        string UnderFoot => Under switch
        {
            Step.Rest => "Marina has the shop and the teapot, Otto looks after the landing, and Finn lives on the old ship.",
            Step.Sprats => "For Marina's Lamp Feast. They bite all round the Moat, the water at the edge of the village.",
            Step.Bring => "Everybody's hungry, and Finn can't wait to switch the new lamps on.",
            Step.Attack => "The shark is at the lamps. You've got your rod.",
            Step.Bell => "The air is running out. Marina, Otto and Finn are waiting at the landing.",
            Step.Ask => "The Landlord took Under. Somebody in Fathom must know what to do about a shark.",
            Step.Dorsa => !Done("no1") ? "Pip and Dot say there's a saddle on her wall." : !Done("no2") ? "She says the saddle is a chair, and that she's closed. She's still cooking, though." : "She sent you away twice. Third time's noodles.",
            Step.First => "Dorsa is waiting at the rail by the locks, with her old racing ray.",
            Step.Second => "The old race course round the city. Dorsa is at the rail. She says she isn't watching.",
            Step.Strap => "She's at the rail by the locks, and she has something behind her back.",
            Step.Ori => "He works in the Lamp Tower. Show him the lamp the Landlord bit.",
            Step.Hum => "What called the Landlord to Under? Ori runs ahead along the great glass. Hold the lamp up where he stops.",
            Step.Knock => "The dogfish left all at once. Ori is waiting at the glass.",
            Step.Dark => "If her café goes dark, everybody will switch off. Then the Landlord hears only one lamp: yours.",
            Step.Lock => "Bosun has the lock ready. Dorsa's strap, Ori's lamp, one bottle of air.",
            _ => "Don't let go.",
        };

        // ------------------------------------------------------------------ places, also when somebody forgot to build them

        static Vector3 OnGround(Vector3 p) => Puppet.Ground(new Vector3(p.x, Mathf.Max(p.y, Island.Height(p.x, p.z)) + 0.3f, p.z));
        static Vector3 Place(Vector3 p, string isle, float x, float y)
        {
            var s = Isles.Named(isle); if (p.sqrMagnitude < 1f || Isles.Away(s, p.x, p.z) > s.Film + 60f) { var w = s.World(x, y); p = new Vector3(w.x, 0f, w.y); }
            return OnGround(p);
        }
        /// Under: table, switch, bell, landing, film, crates.
        public static Vector3 InUnder(string n)
        {
            var s = Isles.Named("deep"); var l = n switch { "table" => new Vector2(0f, -13f), "switch" => new Vector2(4.6f, -9f), "bell" => new Vector2(5.5f, s.DockY + 5f), "landing" => new Vector2(2.4f, s.DockY + 5f), "film" => new Vector2(0f, -66f), _ => new Vector2(3.6f, -16f) };
            var p = Place(UnderPlaces.At(n), "deep", l.x, l.y); if (n == "table" || n == "switch") p.y = Island.Height(p.x, p.z);      // the floor under it, not its top
            return p;
        }
        static Vector3 Dir3(Vector2 v) => new Vector3(v.x, 0f, v.y);
        static Vector3 Away(Isle s, Vector3 p) { var d = Flat(p - s.Centre3); return d.sqrMagnitude > 1f ? d.normalized : Dir3(s.outward); }
        /// Outside the skin of the air, level with whoever stands at p.
        static Vector3 Outside(Isle s, Vector3 p, float beyond, float up) { var o = s.Centre3 + Away(s, p) * (s.Film + beyond); o.y = Mathf.Max(p.y + up, Island.Height(o.x, o.z) + 1.5f); return o; }

        // ------------------------------------------------------------------ small tools for all three parts

        static float Dread { set { if (Soundscape.I != null) Soundscape.I.Dread = value; } }

        /// One of the new lamps: a chunky glass bulb in a brass cage, with a handle.
        static Transform LampThing(float k, bool bitten, out Light light)
        {
            var g = new GameObject("CityLamp").transform; Color brass = new Color(0.86f, 0.66f, 0.32f), dark = new Color(0.36f, 0.3f, 0.36f), glass = new Color(0.8f, 0.95f, 1f);
            PropKit.Part(g, PrimitiveType.Cylinder, new Vector3(0f, -0.19f, 0f) * k, new Vector3(0.3f, 0.045f, 0.3f) * k, Vector3.zero, dark); PropKit.Part(g, PrimitiveType.Cylinder, new Vector3(0f, -0.12f, 0f) * k, new Vector3(0.23f, 0.04f, 0.23f) * k, Vector3.zero, brass);
            var b = PropKit.Part(g, PrimitiveType.Sphere, new Vector3(0f, 0.04f, 0f) * k, new Vector3(0.27f, 0.31f, 0.27f) * k, Vector3.zero, glass); b.name = "Bulb";
            PropKit.Part(g, PrimitiveType.Cylinder, new Vector3(0f, 0.2f, 0f) * k, new Vector3(0.17f, 0.03f, 0.17f) * k, Vector3.zero, brass);
            for (int i = 0; i < 4; i++) { if (bitten && i == 1) continue; float a = i * 90f + 45f; var o = Quaternion.Euler(0f, a, 0f) * Vector3.forward; PropKit.Part(g, PrimitiveType.Capsule, (o * 0.14f + Vector3.up * 0.04f) * k, new Vector3(0.028f, 0.15f, 0.028f) * k, bitten && i == 2 ? new Vector3(24f, a, 0f) : Vector3.zero, brass, false); }
            if (bitten) for (int i = 0; i < 4; i++) PropKit.Part(g, PrimitiveType.Sphere, new Vector3(-0.1f + i * 0.066f, -0.13f + 0.012f * (i % 2), 0.115f) * k, Vector3.one * (0.045f * k), Vector3.zero, dark, false);      // tooth marks, all in a row
            else PropKit.Part(g, PrimitiveType.Sphere, new Vector3(0f, 0.27f, 0f) * k, new Vector3(0.1f, 0.08f, 0.1f) * k, Vector3.zero, dark);
            light = new GameObject("Shine").AddComponent<Light>(); light.transform.SetParent(g, false); light.transform.localPosition = Vector3.up * 0.1f; light.type = LightType.Point; light.shadows = LightShadows.None; light.color = new Color(0.72f, 0.9f, 1f); light.range = 7f; light.intensity = 1.7f; return g;
        }
        static void Shine(Transform lamp, bool on)
        {
            if (lamp == null) return; var l = lamp.GetComponentInChildren<Light>(true); if (l != null) l.enabled = on; var b = lamp.Find("Bulb"); if (b != null) PropKit.Tint(b.GetComponent<Renderer>(), on ? new Color(0.88f, 0.98f, 1f) : new Color(0.33f, 0.42f, 0.5f));
        }

        static Puppet Put(string who, Vector3 at, Vector3 face, Mood m = Mood.Calm) { var p = Cast(who); if (p == null) return null; p.WalkTo(at); p.At(at, face).Feel(m); return p; }
        /// Somebody takes it in, without a word.
        IEnumerator React(Cutscene cs, Puppet p, Vector3 at, Mood m, Gest g, float hold, float tight = 1.05f)
        {
            if (p == null) yield break;
            p.Look(at); p.Feel(m); if (g != Gest.None) p.Do(g, Mathf.Clamp(hold, 1.1f, 3f), at); framed = null; if (Seated(p)) Across(cs, p); else Close(cs, p, at, tight); yield return cs.Hold(hold);
        }
        /// Black, everybody off the stage, you somewhere else, and the island there awake.
        IEnumerator Travel(Cutscene cs, Vector3 to, float yaw, float dark = 0.6f)
        {
            cs.Begin(); if (cs.Fade < 0.97f) yield return cs.FadeTo(1f, dark, Cutscene.Night);
            Puppet.ReleaseAll(); cs.LookOff(); cs.Lit(null); framed = null; PlayerController.I.Warp(to + Vector3.up * 0.1f, yaw); yield return new WaitForSeconds(1.2f);
        }
        static float YawAt(Vector3 from, Vector3 to) { var d = Flat(to - from); return d.sqrMagnitude < 0.001f ? 0f : Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; }

        /// Something you play in the middle of the story. Whatever happens to it, the story goes on.
        bool won;
        IEnumerator Played(System.Action<System.Action<bool>> start, float atMost = float.MaxValue)
        {
            bool over = false; won = false;
            try { start(ok => { won = ok; over = true; }); } catch (System.Exception e) { Debug.LogException(e); won = over = true; }
            for (float t = 0f; !over && t < atMost; t += Time.deltaTime) yield return null;
            if (!over) won = true;
        }

        static Shark Him(Vector3 at, Vector3 look, bool lamp)
        {
            var k = Shark.I != null ? Shark.I : Shark.Create(at, YawAt(at, look)); if (k == null) return null;
            k.transform.gameObject.SetActive(true); k.Dead = false; k.Roll = 0f; k.Maw = 0f; k.Place(at, look); if (k.Lamp != null) k.Lamp.SetActive(lamp); return k;
        }
        static void NoShark() { if (Shark.I != null) Destroy(Shark.I.gameObject); }
        /// He swims from where he is through all these points, never jumping. pace: his speed at the start against the middle one (0.3 sets off slowly, 1.8 comes to rest).
        /// In Under stay less than 140 m from the middle: there hangs the painted sea (DeepSea, 145 m), and he would come out of it like out of a wall.
        static IEnumerator Course(Shark k, float seconds, float pace, params Vector3[] points)
        {
            if (k == null) { yield return new WaitForSeconds(seconds); yield break; }
            const int Fine = 16; var q = new List<Vector3> { k.Goal }; q.AddRange(points); int n = q.Count - 1; var way = new Vector3[n * Fine + 1]; var far = new float[way.Length];
            for (int i = 0; i < way.Length; i++)
            {
                int j = Mathf.Min(i / Fine, n - 1); float u = i / (float)Fine - j; Vector3 b = q[j], c = q[j + 1], a = j > 0 ? q[j - 1] : b * 2f - c, d = j + 2 <= n ? q[j + 2] : c * 2f - b;
                way[i] = 0.5f * (2f * b + (c - a) * u + (2f * a - 5f * b + 4f * c - d) * (u * u) + (3f * b - a - 3f * c + d) * (u * u * u)); if (i > 0) far[i] = far[i - 1] + Vector3.Distance(way[i - 1], way[i]);
            }
            int at = 1; for (float t = 0f; t < 1f && k != null; ) { t = Mathf.Min(1f, t + Time.deltaTime / seconds); float s = far[^1] * (pace * t + (1f - pace) * t * t); while (at < way.Length - 1 && far[at] < s) at++; k.Glide(Vector3.Lerp(way[at - 1], way[at], Mathf.InverseLerp(far[at - 1], far[at], s))); yield return null; }
        }
        /// He swims a curve from a over mid to b.
        IEnumerator Swim(Shark k, Vector3 a, Vector3 mid, Vector3 b, float seconds, System.Action<float, Vector3> film = null)
        {
            var c = mid * 2f - (a + b) * 0.5f;
            for (float t = 0f; t < 1f; t += Time.deltaTime / seconds) { var p = Vector3.Lerp(Vector3.Lerp(a, c, t), Vector3.Lerp(c, b, t), t); if (k != null) k.Glide(p); film?.Invoke(t, p); yield return null; }
        }

        // ------------------------------------------------------------------ what they say in between

        string[] UnderTalk(string who)
        {
            if (!UnderTale) return null;
            if (Under >= Step.Ask) return FathomTalk(who);
            switch (Under)
            {
                case Step.Sprats: case Step.Bring:
                    if (who == "Finn") return new[] { Nag(who) ? "Is it lamp time? Is it lamp time NOW?" : "This one's mine. He's called First Mate. He doesn't do anything yet." };
                    if (who == "Otto" && Nag(who)) return new[] { "I counted those lamps. Forty. If one goes missing I want it to be the one that hums." };
                    break;
                case Step.Bell:
                    if (who == "Otto") return new[] { "In you get. Mind the... no. Just get in." };
                    if (who == "Finn") return new[] { "He ate First Mate." };
                    break;
            }
            return null;
        }

        // ------------------------------------------------------------------ the fish

        int spratCasts;
        FishSpecies UnderBite(Vector3 at, WaterZone zone)
        {
            if (zone == WaterZone.Deep && Under == Step.Sprats) return ++spratCasts % 2 == 0 || Random.value < 0.6f ? FishTable.Find(Sprat) : null;      // every second bite at the latest
            // Finn and Otto live in Fathom now. What they asked you for has moved with them
            if (zone == WaterZone.City && Random.value < 0.35f) foreach (var n in new[] { Sprat, "Slipper Sole" }) { var f = FishTable.Find(n); if (f != null && Villager.Missing(f) > GameLoop.I.Bag.Count(f)) return f; }
            return null;
        }
        /// Fish that are not for sale: Marina wants them for the feast.
        public static int UnderMissing(FishSpecies f) => f != null && f.name == Sprat && Done("feast") && !Done("lampson") ? SpratNeed : 0;

        // ------------------------------------------------------------------ every frame, and after loading

        float restFor, restT, worldT; UnderWreck wreckSeen; bool wreckWas;
        /// The test menu has jumped: whatever was going on is over.
        public void UnderReset() { StopAllCoroutines(); VoltReset(); asking = false; restFor = 0f; restT = 1.5f; worldT = 0f; wreckSeen = null; across = null; NoShark(); RideMusic.Stop(0.3f); DropLamp(); Dread = 0f; if (Cutscene.I != null && Cutscene.I.Blocking) Curtain(Cutscene.I); }

        void UnderTick(bool idle)
        {
            if (!Done("dive")) return;
            if (!asking && (worldT -= Time.deltaTime) <= 0f) { worldT = 0.6f; UnderWorld(); }
            FathomTick();
            if (asking || Now < Stage.Boat || Under == Step.Over) return;
            restT -= Time.deltaTime; if (!idle || restT > 0f) return;
            var me = PlayerController.I.transform.position; var here = Isles.Here.id; bool Near(Vector3 p, float r) => Flat(p - me).magnitude < r;
            if (here == "deep") switch (Under)
            {
                case Step.Rest:
                    // a minute to look round, or as soon as you call on Marina
                    restFor += Time.deltaTime; var m = Villager.Named("Marina"); if (m != null && (restFor > 60f || restFor > 6f && Near(m.transform.position, 4.2f))) Run(CratesScene()); break;
                case Step.Bring: var m2 = Villager.Named("Marina"); if (m2 != null && Near(m2.transform.position, 5f) || Near(InUnder("table"), 3.6f)) Run(FeastScene()); break;
                case Step.Attack: Run(Done("shark") ? FightScene(true) : AttackScene()); break;
                case Step.Bell: if (Near(InUnder("bell"), 4.6f)) Run(BellScene()); break;
            }
            else if (Under == Step.Bell && here == "city" && Cutscene.I != null) Run(ArriveFilm(Cutscene.I));      // you left the game half way down
            else if (Under >= Step.Ask) FathomStep(here, me);
        }
        void Run(IEnumerator scene) { asking = true; restT = 2f; StartCoroutine(scene); }

        /// The world as the story has left it: the wreck, the guests, who waits where.
        void UnderWorld()
        {
            bool wreck = Done("shark"); if (UnderWreck.I != null && (UnderWreck.I != wreckSeen || wreck != wreckWas)) { wreckSeen = UnderWreck.I; wreckWas = wreck; UnderWreck.I.Set(wreck); if (!wreck) UnderWreck.I.Lamps(Done("lampson") ? UnderLamps : 0); }
            FathomWorld();
            if (Under != Step.Bell || Isles.Here.id != "deep") return;
            var b = InUnder("bell"); var land = InUnder("landing"); int i = 0;
            foreach (var n in new[] { "Otto", "Marina", "Finn" }) { var v = Villager.Named(n); if (v != null && !v.Posted && !v.Acting) { var at = Spot(b, Quaternion.Euler(0f, -50f + 50f * i, 0f) * Flat(Isles.Named("deep").Centre3 - b), 2.3f); v.Post(at, land); } i++; }
        }

        // ------------------------------------------------------------------ 1. lamps from the city

        IEnumerator CratesScene()
        {
            var cs = Cutscene.I; if (cs == null) { Mark("feast"); asking = false; yield break; }
            yield return Clear(cs); var s = Isles.Named("deep"); var into = Dir3(s.Inward); var c = InUnder("crates");
            if (Cast("Marina") == null) { Puppet.ReleaseAll(); asking = false; restT = 5f; yield break; }
            cs.Begin(); yield return cs.FadeTo(1f, 0.45f, Cutscene.Night); var y = Enter(cs, c); moved_ = true; var o = Cast("Otto"); var m = Cast("Marina"); var f = Cast("Finn"); Mark("feast");
            side = Vector3.Cross(Vector3.up, into); Vector3 P(float ahead, float across) => Puppet.Ground(c + into * ahead + side * across + Vector3.up);
            Survey(c, side, 24f); y.At(P(-1.9f, 0.5f), c); m.At(P(-0.7f, -1.5f), c); o?.At(P(1.3f, -1.2f), c); f?.At(P(0.5f, 0.9f), c); foreach (var p in Puppet.All) p.Look(c + Vector3.up * 0.5f);
            // straw, and in the middle of it a very excited pair of ears
            var straw = new GameObject("Straw").transform; straw.position = c; for (int i = 0; i < 26; i++) { var r = Random.insideUnitCircle * 1.7f; if (r.magnitude < 0.5f) continue; PropKit.Part(straw, PrimitiveType.Capsule, new Vector3(r.x, 0.05f, r.y), new Vector3(0.05f, 0.16f, 0.05f), new Vector3(90f, Random.value * 360f, 0f), new Color(1f, 0.86f, 0.47f), false); }
            var lamp = LampThing(1f, false, out _); Shine(lamp, false); lamp.position = c + Vector3.up * 0.3f;
            cs.Score("cue_lamps", 0.28f); cs.Look(Cutscene.Tone.Warm); cs.Look(c + side * 3.6f - into * 1.6f + Vector3.up * 0.7f, c + Vector3.up * 0.75f, 46f, side * -0.12f); cs.Lit(null); cs.Blur = 0.4f; yield return cs.FadeTo(0f, 0.6f);
            for (int i = 0; i < 3; i++) { AudioHub.Play(AudioHub.Thud, 0.35f, 1.5f + i * 0.1f); f?.Hop(0.25f + 0.1f * i); yield return cs.Hold(0.4f); }
            if (f != null) { Carried.Give(lamp, f); f.Feel(Mood.Excited); f.Look(y); }
            partner = "Finn"; framed = null;
            yield return Talk(cs,
                L("Finn", "LAMPS! Fathom sent us LAMPS! There's a whole forty!").M(Mood.Excited).To("You").C(Cutscene.Cut.Close),
                L("You", "What's Fathom?").M(Mood.Calm).C(Cutscene.Cut.Close),
                L("Marina", "The city. You go down till your ears pop, and then you go down some more.").M(Mood.Happy).G(Gest.Shrug).To("You"),
                L("Finn", "And they don't need a MATCH! You pull a switch and they just GO!").M(Mood.Excited).To("You").C(Cutscene.Cut.Close));
            if (o != null)
            {
                // Otto holds one as far away from himself as he has arms
                var second = LampThing(0.95f, false, out _); Shine(second, false); second.position = o.Face + o.Front * 0.6f; var hold = Carried.Give(second, o); hold.off = new Vector3(0f, -0.22f, 0.72f); o.Feel(Mood.Stern); o.Tilt = -6f; o.Look(second); Cutscene.Sfx("sfx_hum", 0.35f); Medium(cs, o, second.position); yield return cs.Hold(1.4f);
                partner = "Marina"; yield return Talk(cs,
                    L("Otto", "They hum.").M(Mood.Stern).To("Marina").C(Cutscene.Cut.Close),
                    L("Marina", "You hum.").M(Mood.Calm).To("Otto").C(Cutscene.Cut.Close),
                    L("Otto", "I hum when I'm happy. What's THAT got to be happy about?").M(Mood.Worried).To("Marina").C(Cutscene.Cut.Two));
                o.Tilt = 0f; Destroy(hold); second.position = P(1.1f, -0.2f) + Vector3.up * 0.25f; second.SetParent(straw, true); AudioHub.Play(AudioHub.Thud, 0.4f, 1.4f);
            }
            yield return Talk(cs,
                L("Marina", "Well, nobody's pulling any switch on an empty stomach. We'll have a supper. A proper one, all at one table.").M(Mood.Happy).G(Gest.Hips).To("Otto"),
                L("Finn", "There's four of us.").M(Mood.Calm).To("Marina").C(Cutscene.Cut.Close),
                L("Marina", "Then we'll sit far apart.").M(Mood.Happy).To("Finn").C(Cutscene.Cut.Close));
            m.Look(y); y.Look(m); partner = "Marina"; framed = null;
            yield return Talk(cs,
                L("Marina", "Would you catch me three Button Sprats? They bite all round the Moat. I'll see to the rest.").M(Mood.Happy).To("You").C(Cutscene.Cut.Over),
                L("You", "What's the rest?").M(Mood.Happy).C(Cutscene.Cut.Close),
                L("Marina", "Tea.").M(Mood.Proud).To("You").C(Cutscene.Cut.Close));
            if (f != null)
            {
                f.Look(lamp); f.Feel(Mood.Happy); Close(cs, f, y.Face, 1.1f); yield return cs.Hold(0.9f);
                yield return Talk(cs, L("Finn", "This one's mine. I'm the captain, so he's First Mate.").M(Mood.Proud).To("You").C(Cutscene.Cut.Keep), L("Finn", "He's a bit quiet. He'll be all right when he's on.").M(Mood.Happy).To("You").C(Cutscene.Cut.Close));
                y.Do(Gest.Nod, 1.3f).Feel(Mood.Happy); Two(cs, y, f, 1.7f); yield return cs.Hold(1.2f);
            }
            if (cs.Fade < 0.9f) yield return cs.FadeTo(1f, 0.45f, Cutscene.Night); Destroy(straw.gameObject); Destroy(lamp.gameObject); yield return Exit(cs, c + Vector3.up); asking = false; restT = 6f; News("");
        }

        // ------------------------------------------------------------------ 2. the feast

        /// The table with everything on it. If the village has put one there already, only the supper.
        static Transform Supper_(Vector3 t, Vector3 along)
        {
            var set = new GameObject("Supper").transform; set.position = t; set.rotation = Quaternion.LookRotation(Vector3.Cross(along, Vector3.up)); float top = 0.72f; bool there = Physics.Raycast(t + Vector3.up * 1.6f, Vector3.down, out var hit, 1.35f, ~0, QueryTriggerInteraction.Ignore) && !Person(hit.collider); if (there) top = hit.point.y - t.y;
            if (!there)
            {
                PropKit.Part(set, PrimitiveType.Cube, new Vector3(0f, 0.66f, 0f), new Vector3(4.6f, 0.1f, 1.05f), Vector3.zero, new Color(0.78f, 0.55f, 0.38f)); PropKit.Part(set, PrimitiveType.Cube, new Vector3(0f, 0.713f, 0f), new Vector3(3.9f, 0.02f, 0.86f), Vector3.zero, new Color(0.98f, 0.93f, 0.85f), false);
                foreach (float x in new[] { -1.9f, 1.9f }) PropKit.Part(set, PrimitiveType.Cylinder, new Vector3(x, 0.32f, 0f), new Vector3(0.3f, 0.32f, 0.3f), Vector3.zero, new Color(0.62f, 0.42f, 0.34f));
            }
            var tea = new Color(0.62f, 0.36f, 0.2f); Color[] cup = { new Color(0.97f, 0.93f, 0.86f), new Color(0.95f, 0.62f, 0.5f), new Color(0.27f, 0.47f, 0.82f), new Color(0.98f, 0.82f, 0.45f), new Color(0.62f, 0.8f, 0.62f) };
            for (int i = 0; i < 5; i++)
            {
                float x = -1.7f + i * 0.85f; var p = new Vector3(x, top + 0.09f, 0.2f); PropKit.Part(set, PrimitiveType.Cylinder, p, new Vector3(0.19f, 0.085f, 0.19f), Vector3.zero, cup[i]); PropKit.Part(set, PrimitiveType.Cylinder, p + Vector3.up * 0.082f, new Vector3(0.15f, 0.006f, 0.15f), Vector3.zero, tea, false); PropKit.Part(set, PrimitiveType.Sphere, p + new Vector3(0.125f, 0f, 0f), new Vector3(0.085f, 0.11f, 0.04f), Vector3.zero, cup[i]);
                if (i != 2) PropKit.Part(set, PrimitiveType.Cylinder, new Vector3(x - 0.3f, top + 0.015f, 0.12f), new Vector3(0.32f, 0.012f, 0.32f), Vector3.zero, new Color(0.9f, 0.95f, 0.97f));
            }
            // the pot, and three sprats that are mostly tail
            PropKit.Part(set, PrimitiveType.Sphere, new Vector3(-1.3f, top + 0.17f, -0.22f), new Vector3(0.42f, 0.36f, 0.42f), Vector3.zero, new Color(0.88f, 0.42f, 0.38f)); PropKit.Part(set, PrimitiveType.Sphere, new Vector3(-1.3f, top + 0.38f, -0.22f), Vector3.one * 0.08f, Vector3.zero, new Color(0.98f, 0.9f, 0.7f)); PropKit.Part(set, PrimitiveType.Capsule, new Vector3(-1.05f, top + 0.2f, -0.22f), new Vector3(0.08f, 0.13f, 0.08f), new Vector3(0f, 0f, -50f), new Color(0.88f, 0.42f, 0.38f));
            var fish = FishTable.Find(Sprat); if (fish != null && FishingController.I != null) for (int i = 0; i < 3; i++) { var g = FishingController.I.BuildFish(fish); g.transform.SetParent(set, false); g.transform.localPosition = new Vector3(-0.55f + i * 0.2f, top + 0.07f, -0.15f); g.transform.localRotation = Quaternion.Euler(0f, 90f + i * 14f, 88f); Pile.Lay(g.transform, set.TransformPoint(new Vector3(0f, top + 0.0f, 0f)).y); }
            return set;
        }

        IEnumerator FeastScene()
        {
            var cs = Cutscene.I; var fish = FishTable.Find(Sprat); if (cs == null) { for (int i = 1; i <= 3; i++) Mark("fish" + i); Mark("lampson"); asking = false; yield break; }
            yield return Clear(cs); if (Cast("Marina") == null) { Puppet.ReleaseAll(); asking = false; restT = 5f; yield break; }
            var s = Isles.Named("deep"); var into = Dir3(s.Inward); var right = Vector3.Cross(Vector3.up, into); var t = InUnder("table"); var sw = InUnder("switch");
            cs.Begin(); yield return cs.FadeTo(1f, 0.5f, Cutscene.Night); for (int i = 1; i <= 3; i++) { GameLoop.I.Bag.TakeOne(fish); Mark("fish" + i); }
            var y = Enter(cs, t); moved_ = true; UnderWreck.I?.Lamps(0); var set = Supper_(t, right); var m = Cast("Marina"); var o = Cast("Otto"); var f = Cast("Finn"); var box = PropKit.Part(null, PrimitiveType.Cube, Puppet.Ground(t + into * 0.98f + right * 0.95f + Vector3.up) + Vector3.up * 0.19f, new Vector3(0.62f, 0.38f, 0.55f), Vector3.zero, new Color(0.8f, 0.6f, 0.4f)); box.transform.rotation = Quaternion.LookRotation(into);
            Vector3 Seat(float x) => Puppet.Ground(t + into * 1.02f + right * x + Vector3.up); side = -into; Survey(t, side, 24f); clutter.Clear(); across = -into; tableAt = t;
            o?.At(Seat(-2.15f), t - into * 6f); m.At(Seat(-0.7f), t - into * 6f); f?.At(box.transform.position + Vector3.up * 0.19f, t - into * 6f, false); y.At(Seat(2.2f), t - into * 6f); var lamp = LampThing(0.8f, false, out _); Shine(lamp, false); lamp.position = t + right * 1.5f + into * 0.1f + Vector3.up * (0.73f + 0.19f);      // First Mate has a place at the table
            foreach (var p in Puppet.All) p.Feel(Mood.Happy).Look(t + Vector3.up * 0.8f); var mid = t + Vector3.up * 0.95f;
            // one long table, like a painting of one, and a cup where nobody sits
            cs.Score("cue_lamps", 0.4f); cs.Look(Cutscene.Tone.Warm); cs.Look(mid - into * 5.6f + Vector3.up * 0.5f, mid + Vector3.up * 0.12f, 42f, into * 0.12f); cs.Lit(null); cs.Blur = 0.25f; cs.Hand = 0.15f; yield return cs.FadeTo(0f, 0.8f); o?.Do(Gest.Belly, 2f); m.Do(Gest.Offer, 1.8f); yield return cs.Hold(2.2f);
            partner = "Marina"; framed = null;
            yield return Talk(cs, L("Marina", "Three! And fat ones! Sit, sit, before Otto eats the tablecloth.").M(Mood.Happy).To("You").C(Cutscene.Cut.Close));
            if (o != null) yield return Talk(cs, L("Otto", "That was once. It had gravy on it.").M(Mood.Shy).To("Marina").C(Cutscene.Cut.Close));
            // five cups for four people. She turns the blue one so its mended handle points the right way
            var blue = t + Vector3.up * 0.85f + into * 0.2f; m.Look(blue); m.Do(Gest.Reach, 2f, blue); cs.Look(blue - into * 1.5f + right * 0.55f + Vector3.up * 0.4f, blue, 34f, into * 0.05f); cs.Focus = blue; cs.Lit(null); cs.Blur = 0.8f; yield return cs.Hold(2.1f);
            if (f != null) yield return Talk(cs,
                L("Finn", "I've finished! I'm full! Can I pull it now?").M(Mood.Excited).G(Gest.ArmsUp).To("Marina").C(Cutscene.Cut.Close),
                L("Marina", "There's a whole sprat up your sleeve.").M(Mood.Stern).To("Finn").C(Cutscene.Cut.Close),
                L("Finn", "...He's for later.").M(Mood.Shy).To("Marina").C(Cutscene.Cut.Close),
                L("Marina", "Go on, then, Captain.").M(Mood.Happy).To("Finn").C(Cutscene.Cut.Two));
            // the switch is taller than he is
            across = null;
            if (f != null)
            {
                Carried.Give(lamp, null); f.Let(); lamp.position = Puppet.Ground(sw + Flat(t - sw).normalized * 1.15f - right * 0.75f + Vector3.up) + Vector3.up * 0.19f; lamp.rotation = Quaternion.identity;      // First Mate waits on the ground: it takes both paws
                f.At(Puppet.Ground(sw + Flat(t - sw).normalized * 3f + Vector3.up), sw); f.Pinned = false; f.WalkTo(sw + Flat(t - sw).normalized * 0.75f, 2.6f); f.Feel(Mood.Excited); f.Look(sw + Vector3.up * 1.2f); var sd = Flat(t - sw).normalized; var mid2 = sw + sd * 0.65f + Vector3.up * 0.85f; var se = Eye(mid2, sd * 0.6f + Vector3.Cross(Vector3.up, sd), 3.1f, 0.25f); cs.Look(se, mid2, 42f); cs.Lit(null); cs.Blur = 0.4f; yield return cs.Hold(1.5f);
                for (int i = 0; i < 2; i++) { f.Hop(0.4f); f.Do(Gest.Reach, 0.8f, sw + Vector3.up * 1.4f); yield return cs.Hold(0.55f); }
            }
            AudioHub.Play(AudioHub.Thud, 0.8f, 1.3f); cs.Score(null); AllLook(sw + Vector3.up * 2f); yield return cs.Hold(1.6f); across = -into;
            if (o != null) { yield return Talk(cs, L("Otto", "Well. That's that, then. Pass the...").M(Mood.Calm).To("Marina").C(Cutscene.Cut.Close)); }
            // and then: a cough, a hum, and one lamp
            Cutscene.Sfx("sfx_spark", 0.6f); Cutscene.Sfx("sfx_hum", 0.5f); yield return cs.Hold(0.4f); Cutscene.Sfx("sfx_lampon", 0.8f, 1f, AudioHub.Ding); across = null; UnderWreck.I?.Lamps(1); Shine(lamp, true); if (UnderWreck.I != null) UnderWreck.I.Hum = 0.3f;
            if (f != null) { f.Feel(Mood.Excited); f.Look(lamp); Single(cs, f, t, 0.62f, 30f, 20f); cs.Lit(() => lamp != null ? lamp.position : t, 1.4f, new Color(0.75f, 0.92f, 1f)); f.Do(Gest.Gasp, 1.6f); yield return cs.Hold(1.9f); }
            yield return LampsGoOn(cs, t, into, right);
            // each of them, in a light they have never seen each other in
            foreach (var p in Puppet.All) p.Feel(Mood.Happy).Look(s.Centre3 + Vector3.up * 16f); m.At(Seat(-0.7f), t - into * 6f); y.At(Seat(2.2f), t - into * 6f); across = -into;
            yield return React(cs, m, m.Face - into * 5f + Vector3.up * 3f, Mood.Calm, Gest.None, 1.6f); partner = "Marina";
            yield return Talk(cs, L("Marina", "Nine years, and I never knew the roof was green.").M(Mood.Happy).To("You").C(Cutscene.Cut.Keep));
            if (o != null) { yield return Talk(cs, L("Otto", "...All right. They're nice.").M(Mood.Happy).To("Marina").C(Cutscene.Cut.Close), L("Otto", "They still hum.").M(Mood.Calm).To("Marina").C(Cutscene.Cut.Keep)); }
            y.At(Seat(2.2f), t - into * 6f); y.Feel(Mood.Proud).Look(t - into * 14f + Vector3.up * 5f); Across(cs, y); yield return cs.Hold(1.6f); Mark("lampson"); SaveGame.Save();
            if (f != null) f.At(box.transform.position + Vector3.up * 0.19f, t - into * 6f, false); yield return FishLeave(cs, s, t, into, right, y, f, m);
            yield return FortyOne(cs, s, t, into, right, y, m, o, f, lamp); across = null; Destroy(box); if (set != null) Destroy(set.gameObject);
            if (lamp != null) Destroy(lamp.gameObject); yield return AttackFilm(cs);
        }

        /// The big picture of the first part: one after another, from the square out to the ship on the hill.
        IEnumerator LampsGoOn(Cutscene cs, Vector3 t, Vector3 into, Vector3 right)
        {
            cs.Score("cue_lamps", 0.85f); cs.Lit(null); cs.Blur = 0f; cs.Hand = 0.12f; int lit = 1; const float Long = 13f; int shot = -1; var hub = t + into * 12f;
            for (float a = 0f; a < Long && !cs.Skipping; a += Time.deltaTime)
            {
                float k = a / Long; int want = 1 + Mathf.RoundToInt(Mathf.Pow(k / 0.86f, 1.35f) * (UnderLamps - 1)); want = Mathf.Min(want, UnderLamps);
                while (lit < want) { lit++; UnderWreck.I?.Lamps(lit); if (lit < 12 || lit % 3 == 0) Cutscene.Sfx("sfx_lampon", Mathf.Lerp(0.6f, 0.25f, k), 0.9f + 0.03f * (lit % 9), AudioHub.Tick); if (UnderWreck.I != null) UnderWreck.I.Hum = 0.3f + 0.7f * lit / UnderLamps; }
                // low by the table, then up over the roofs, then from outside: one bright bead on the bottom of the sea
                int now = k < 0.3f ? 0 : k < 0.72f ? 1 : 2; float e = k < 0.3f ? k / 0.3f : k < 0.72f ? (k - 0.3f) / 0.42f : (k - 0.72f) / 0.28f; e = e * e * (3f - 2f * e);
                if (now != shot) { shot = now; if (now == 2) cs.Free = true; }
                if (now == 0) cs.Drive(t - into * Mathf.Lerp(5f, 6.4f, e) - right * Mathf.Lerp(4.4f, 2.2f, e) + Vector3.up * Mathf.Lerp(0.9f, 1.8f, e), hub + Vector3.up * Mathf.Lerp(1.2f, 2.6f, e), 56f);
                else if (now == 1) cs.Drive(t - into * Mathf.Lerp(9f, 24f, e) + right * Mathf.Lerp(-6f, 12f, e) + Vector3.up * Mathf.Lerp(5f, 17f, e), hub + Vector3.up * Mathf.Lerp(2f, 1f, e), 54f);
                else cs.Drive(t - into * Mathf.Lerp(74f, 82f, e) + right * 26f + Vector3.up * Mathf.Lerp(16f, 21f, e), hub + Vector3.up * 5f, 52f);
                yield return null;
            }
            UnderWreck.I?.Lamps(UnderLamps); if (UnderWreck.I != null) UnderWreck.I.Hum = 1f; cs.Free = false;
        }

        /// Outside, the whole shoal turns its back on you. Nobody says why.
        IEnumerator FishLeave(Cutscene cs, Isle s, Vector3 t, Vector3 into, Vector3 right, Puppet y, Puppet f, Puppet m)
        {
            var at = s.Centre3 - into * (s.Film + 7f) + Vector3.up * 11f; var sprats = Shoal.Make(false, 26, at + right * 14f, at, t + Vector3.up * 3f, 4.6f, 2.1f); y.Look(at); if (f != null) f.Look(at);
            cs.Look(at + into * 13f - right * 3f + Vector3.down * 1.5f, at, 46f, into * -0.2f); cs.Lit(null); cs.Blur = 0f; yield return cs.Hold(3.2f);
            if (f != null) { f.Look(at); f.Do(Gest.Wave, 2f); if (Seated(f)) Across(cs, f, y); else Two(cs, f, y, 1.8f); yield return cs.Hold(1.4f); }
            cs.Look(at + into * 11f - right * 2f + Vector3.down * 1.5f, at, 42f); cs.Lit(null); sprats.Turn(at - into * 40f + right * 6f); yield return cs.Hold(1.7f); sprats.Leave(-into + right * 0.2f + Vector3.up * 0.15f); yield return cs.Hold(2.4f);
            if (f != null) { partner = "Finn"; framed = null; yield return Talk(cs, L("Finn", "Where are they all going?").M(Mood.Calm).To("Marina").C(Cutscene.Cut.Close), L("Marina", "Bed, I expect.").M(Mood.Calm).To("Finn").C(Cutscene.Cut.Close)); }
            y.Feel(Mood.Worried); y.Look(at); if (Seated(y)) Across(cs, y); else Close(cs, y, at, 1.05f); yield return cs.Hold(1.5f);
        }

        /// Otto counts.
        IEnumerator FortyOne(Cutscene cs, Isle s, Vector3 t, Vector3 into, Vector3 right, Puppet y, Puppet m, Puppet o, Puppet f, Transform lamp)
        {
            var at = s.Centre3 - into * (s.Film + 9f) + right * 11f + Vector3.up * 8f; at.y = Mathf.Max(at.y, Island.Height(at.x, at.z) + 4f); cs.Score(null); if (f != null && lamp != null) lamp.position = t + right * 1.5f + into * 0.1f + Vector3.up * 0.92f;
            var glint = PropKit.Part(null, PrimitiveType.Sphere, at, Vector3.one * 0.9f, Vector3.zero, new Color(0.9f, 1f, 0.92f), false).transform;
            if (o != null)
            {
                o.At(Puppet.Ground(t - into * 1.5f - right * 2.9f + Vector3.up), at); foreach (var p in Puppet.All) if (p != o) p.Look(o); partner = "Marina"; framed = null; side = right; o.Turn(o.Feet + into * 5f); o.Look(t + into * 9f + right * 3f + Vector3.up * 3f); cs.Look(o.Face + into * 2.5f - right * 0.7f + Vector3.up * 0.15f, o.Face - Vector3.up * 0.1f, 38f, into * -0.08f); cs.Lit(null); cs.Focus = o.Face; cs.Blur = 0.3f; yield return cs.Hold(0.5f);
                yield return Talk(cs, L("Otto", "Thirty-eight. Thirty-nine. Forty. They're all on, even the one by the privy.").M(Mood.Happy).To("Marina").C(Cutscene.Cut.Keep));
                o.Look(at); Single(cs, o, at, 1.05f, 30f, 38f); yield return cs.Say(L("Otto", "Forty-one.")); o.Feel(Mood.Worried); yield return cs.Hold(1.3f);
                yield return Talk(cs, L("Otto", "...We've only got forty.").M(Mood.Worried).To("Marina").C(Cutscene.Cut.Close));
            }
            if (UnderWreck.I != null) UnderWreck.I.Hum = 1f; Cutscene.Sfx("sfx_hum", 0.7f, 0.8f);
            // a light that is not a lamp
            cs.Look(Cutscene.Tone.Cold); cs.Look(at + into * 26f + Vector3.down * 3f, at, 26f); cs.Lit(null); cs.Blur = 0f; cs.Hand = 0.2f; RideMusic.Play(true); RideMusic.Phase = 5; yield return cs.Hold(2f);
            glint.gameObject.SetActive(false); Vector3 By(float beyond, float across, float up) { var p = at - into * beyond + right * across + Vector3.up * up; p.y = Mathf.Max(p.y, Island.Height(p.x, p.z) + 3.6f); return p; } var k = Him(By(20f, 52f, 3f), By(23f, 26f, 2f), false);      // from the side, outside the picture
            StartCoroutine(Course(k, 5f, 1.6f, By(23f, 26f, 2f), By(16f, 6f, 1f), at - into * 3f)); yield return cs.Hold(1.7f); Destroy(glint.gameObject);
            RideMusic.Phase = 0; k?.Stare(y.Face); Cutscene.Sfx("sfx_shark", 0.4f, 0.8f); cs.Move(at + into * 9f + right * 3f + Vector3.down * 1.5f, at, 40f, 2.6f); yield return cs.Hold(3.5f);
            Dread = 1f; foreach (var p in Puppet.All) p.Feel(Mood.Worried).Look(at); if (o != null) { Two(cs, o, m, 1.6f); yield return cs.Hold(0.6f); }
            partner = "Otto"; framed = null; yield return Talk(cs, L("Otto", "Oh no. Oh no, no. It's the Landlord.").M(Mood.Worried).To("Marina").C(Cutscene.Cut.Close), L("You", "The who?").M(Mood.Worried).C(Cutscene.Cut.Close));
            yield return Talk(cs, L("Marina", "He's a shark. He comes round, he takes what he likes, and you never get it back.").M(Mood.Stern).To("You").C(Cutscene.Cut.Close));
            if (f != null) yield return Talk(cs, L("Marina", "Finn. Switch it off, love.").M(Mood.Worried).To("Finn").C(Cutscene.Cut.Two), L("Finn", "He's only got an ON!").M(Mood.Worried).To("Marina").C(Cutscene.Cut.Close));
        }

        // ------------------------------------------------------------------ 3. the Landlord

        /// After loading: the lamps are on, and there he is.
        IEnumerator AttackScene()
        {
            var cs = Cutscene.I; if (cs == null) { Mark("shark"); asking = false; yield break; }
            yield return Clear(cs); yield return Travel(cs, InUnder("table") - Dir3(Isles.Named("deep").Inward) * 2f, Isles.Named("deep").Yaw + 180f); yield return AttackFilm(cs);
        }

        IEnumerator AttackFilm(Cutscene cs)
        {
            var s = Isles.Named("deep"); var into = Dir3(s.Inward); var right = Vector3.Cross(Vector3.up, into); var t = InUnder("table"); var film = InUnder("film"); var bell = InUnder("bell"); var c = s.Centre3;
            var y = You ?? Enter(cs, c); if (y == null) y = Enter(cs, c); moved_ = true; UnderWreck.I?.Lamps(UnderLamps); Vector3 Round(float a, float r, float up) => c + Quaternion.Euler(0f, a, 0f) * -into * r + Vector3.up * up;
            Vector3 P(float ahead, float across) => Puppet.Ground(t + into * (ahead - 1.3f) + right * across + Vector3.up); /* before the table, not on it */ var m = Put("Marina", P(-0.8f, -1f), film, Mood.Worried); var o = Put("Otto", P(-0.2f, 0.4f), film, Mood.Worried); var f = Put("Finn", P(-1.4f, 0.1f), film, Mood.Worried); y.At(P(-2.5f, -2.3f), film); y.Feel(Mood.Worried); side = right;      /* on the far side: the camera stands to the right */ Survey(t, side, 26f);
            var lamp = LampThing(0.8f, false, out _); lamp.position = P(-1.4f, 0.1f) + Vector3.up; if (f != null) Carried.Give(lamp, f); if (cs.Fade > 0.5f) StartCoroutine(cs.FadeTo(0f, 0.5f));
            cs.Score(null); RideMusic.Play(true); RideMusic.Phase = 0; cs.Look(Cutscene.Tone.Cold); Dread = 1f; float R = s.Film + 8f; var k = Him(Round(-62f, R, 9f), Round(-50f, R, 9f), false);
            // he goes round once, slowly, the way you look at a house you mean to buy
            cs.Look(t + into * 5f + Vector3.up * 1.5f, Round(-40f, R, 9f), 62f); cs.Lit(null); cs.Blur = 0f; cs.Hand = 0.3f;
            for (float a = 0f; a < 1f; a += Time.deltaTime / 6.4f) { var h = Round(Mathf.Lerp(-62f, 40f, a), R, 9f + Mathf.Sin(a * 5f)); k?.Glide(h); if (k != null) k.Stare(t); foreach (var p in Puppet.All) p.Look(h); cs.Drive(t + into * 5.5f + Vector3.up * Mathf.Lerp(1.6f, 1.3f, a), Vector3.Lerp(t + Vector3.up * 3f, h, 0.72f), 60f); yield return null; }
            if (m != null) { framed = null; yield return Talk(cs, L("Marina", "Nobody move. Sometimes he only looks.").M(Mood.Worried).G(Gest.Secret).To("Finn").C(Cutscene.Cut.Close)); }
            // the lamp nearest the skin of the air. It hums
            var bite = film + Vector3.up * 2.4f; cs.Look(film + into * 6.5f + right * 3.4f + Vector3.up * 1.2f, bite, 48f); cs.Lit(null); cs.Hand = 0.15f;
            // a wide turn out there, and then straight at you
            if (k != null) { k.Place(bite - into * 42f - right * 58f + Vector3.up * 10f, bite - into * 34f - right * 20f + Vector3.up * 7f); StartCoroutine(Course(k, 3f, 0.55f, bite - into * 34f - right * 20f + Vector3.up * 7f, bite - into * 16f - right * 1.5f + Vector3.up * 1.8f, bite - into * 1.5f)); for (float a = 0f; a < 3f; a += Time.deltaTime) { k.Maw = Mathf.InverseLerp(2.5f, 2.9f, a); yield return null; } k.Bite(); } else yield return cs.Hold(1.2f);
            RideMusic.Phase = 1; Cutscene.Sfx("sfx_bite", 1f, 1f, AudioHub.Thud); Cutscene.Sfx("sfx_tear", 1f, 1f, AudioHub.Splash); PlayerController.Shake(1f); cs.Jolt(0.9f); UnderWreck.I?.Tear(bite); foreach (var p in Puppet.All) p.Do(Gest.Cover, 2f); yield return cs.Hold(1.1f);
            // the sea comes in
            Cutscene.Sfx("sfx_flood", 1f, 1f, AudioHub.Waves); cs.Look(t + into * 3f - right * 5f + Vector3.up * 1.8f, film + Vector3.up * 5f, 56f, into * 0.5f); cs.Hand = 0.7f; for (int i = 0; i < 7; i++) { FxLibrary.Water(film + into * (i * 1.1f) + Random.insideUnitSphere * 2f, 34); PlayerController.Shake(0.25f); yield return cs.Hold(0.24f); }
            // three times over the roofs, and the sea with him (SeaSleeve)
            if (o != null) { framed = null; yield return Talk(cs, L("Otto", "He's bringing the sea in with him!").M(Mood.Worried).To("Marina").C(Cutscene.Cut.Close)); } RideMusic.Phase = 3;
            var town = s.World(s.village + new Vector2(-7.2f, 3.2f)); var shop = OnGround(new Vector3(town.x, 0f, town.y)); town = s.World(s.village + new Vector2(15.5f, -3.5f)); var pot = OnGround(new Vector3(town.x, 0f, town.y)); town = s.World(-3f, 30f); var ship = OnGround(new Vector3(town.x, 0f, town.y));
            foreach (var (what, over, high, a0, a1, sec) in new[] { ("shop", shop, 4.2f, -20f, 150f, 2.7f), ("teapot", pot, 4.6f, 165f, 40f, 2.5f), ("ship", ship, 8.5f, 40f, -130f, 3f) })
            {
                if (cs.Skipping) { UnderWreck.I?.Break(what, 0.1f); continue; }
                var hit = over + Vector3.up * high; bool done = false; var low = Puppet.Ground(over + Flat(t - over).normalized * (what == "ship" ? 15f : 8.5f) + Vector3.up) + Vector3.up * 0.9f; cs.Look(low, hit, 64f); cs.Lit(null); cs.Hand = 0.9f; Cutscene.Sfx("sfx_shark", 0.8f, 0.9f);
                yield return Swim(k, Round(a0, R, 13f), hit, Round(a1, R, 12f), sec, (a, p) =>
                {
                    cs.Drive(low + Random.insideUnitSphere * 0.02f, Vector3.Lerp(hit, p, 0.55f), 64f); foreach (var q in Puppet.All) q.Look(p); if (k != null) k.Maw = Mathf.InverseLerp(0.3f, 0.45f, a) * Mathf.InverseLerp(0.62f, 0.52f, a);
                    if (done || a < 0.47f) return; done = true; k?.Bite(); UnderWreck.I?.Break(what, 1.2f); Cutscene.Sfx("sfx_bite", 1f, 0.9f, AudioHub.Thud); AudioHub.Play(AudioHub.Snap, 0.9f, 0.6f); PlayerController.Shake(0.9f); cs.Jolt(0.8f); FxLibrary.Water(hit, 40);
                });
                // and after each of them: who it belonged to
                if (what == "shop" && m != null) { m.At(P(-0.8f, -1f), shop); yield return React(cs, m, shop + Vector3.up * 3f, Mood.Sad, Gest.Gasp, 1.1f); m.Look(t + Vector3.up * 0.8f); m.Do(Gest.Reach, 1.2f, t + Vector3.up * 0.8f); Medium(cs, m, t); yield return cs.Hold(0.9f); }      // the two cups go into her apron
                if (what == "ship" && f != null) { framed = null; f.At(P(-2.1f, 2.1f), ship); yield return React(cs, f, ship + Vector3.up * 6f, Mood.Sad, Gest.Gasp, 0.8f); yield return Talk(cs, L("Finn", "My SHIP!").M(Mood.Sad).To("Otto").C(Cutscene.Cut.Close)); }
            }
            if (o != null) { framed = null; yield return Talk(cs, L("Otto", "My bell! Everybody in my bell! NOW!").M(Mood.Stern).G(Gest.Point, bell + Vector3.up)); }
            // they run one way
            RideMusic.Phase = 1;
            var way = Flat(bell - t).normalized; foreach (var (p, i) in new[] { (o, 0), (m, 1), (f, 2) }) if (p != null) { var off = Vector3.Cross(Vector3.up, way) * ((i - 1f) * 1.15f); p.At(Puppet.Ground(t + way * (4.7f - i * 1.3f) + off + Vector3.up), bell); p.WalkTo(i == 2 ? t + way * 4.4f + off : bell + off, i == 2 ? 1.9f : 3.6f); p.Look(bell); p.Dash = 1f; }
            if (lamp != null) { var c0 = lamp.GetComponent<Carried>(); if (c0 != null) Destroy(c0); lamp.position = Puppet.Ground(t + way * 1.35f + Vector3.up) + Vector3.up * 0.24f; lamp.rotation = Quaternion.Euler(0f, 0f, 78f); }
            cs.Look(t + way * 0.75f + Vector3.Cross(Vector3.up, way) * 1.3f + Vector3.up * 0.75f, t + way * 6f + Vector3.up * 0.9f, 52f); cs.Lit(null); cs.Hand = 0.8f; cs.Blur = 0.2f; yield return cs.Hold(1.7f); foreach (var p in Puppet.All) if (p != y) p.Dash = 0f;
            if (f != null) { f.Turn(lamp.position); f.Look(lamp.position); f.Feel(Mood.Sad); f.Do(Gest.Reach, 1.4f, lamp.position); var back = Flat(lamp.position - f.Feet).normalized; cs.Look(f.Face + back * 2.1f + Vector3.Cross(Vector3.up, back) * 0.5f + Vector3.up * 0.1f, f.Face, 40f, back * -0.1f); cs.Lit(null); cs.Focus = f.Face; yield return cs.Hold(0.9f); framed = null; yield return Talk(cs, L("Finn", "First Mate!").M(Mood.Sad).To("Otto").C(Cutscene.Cut.Keep)); f.WalkTo(bell + Vector3.Cross(Vector3.up, way) * 1.15f, 3.6f); f.Look(bell); if (o != null) { o.Do(Gest.Beckon, 1.4f); } }
            // and you look at the bell, and at him, and at what you have in your paws
            RideMusic.Phase = 5;
            y.At(P(-2.4f, 0.4f), film); y.Feel(Mood.Worried).Look(bell); Close(cs, y, film, 1.05f); yield return cs.Hold(0.9f); y.Look(film + Vector3.up * 8f); yield return cs.Hold(1f); y.Feel(Mood.Stern).Do(Gest.LookDown, 1f); yield return cs.Hold(1f);
            partner = "Marina"; framed = null; yield return Talk(cs, L("Marina", "What are you DOING?").M(Mood.Worried).To("You").C(Cutscene.Cut.Close), L("You", "The only thing I'm good at.").M(Mood.Proud).To("Marina").C(Cutscene.Cut.Close));
            Hero(cs, y, film); cs.Hand = 0.4f; y.WalkTo(y.Feet - into * 3.5f, 1.9f); yield return cs.Hold(1.5f);
            if (cs.Fade < 0.9f) yield return cs.FadeTo(1f, 0.35f, Cutscene.Night); if (lamp != null) Destroy(lamp.gameObject);
            if (cs.Skipping) UnderWreck.I?.Break("all", 0.1f);
            Mark("shark"); SaveGame.Save(); yield return FightScene(false);
        }

        /// The fight nobody could win. again: loaded in the middle of it, so first of all you see where he is.
        IEnumerator FightScene(bool again)
        {
            var cs = Cutscene.I; var pc = PlayerController.I; var s = Isles.Named("deep"); var land = InUnder("landing"); var film = InUnder("film"); if (cs == null) { Mark("lost"); asking = false; yield break; }
            if (again) { yield return Clear(cs); cs.Begin(); yield return cs.FadeTo(1f, 0.4f, Cutscene.Night); UnderWreck.I?.Set(true); }
            Curtain(cs); cs.Dark(1f); var o = Outside(s, land, 7f, 7.5f); Him(o, o + Vector3.Cross(Away(s, land), Vector3.up), false); pc.Warp(land + Vector3.up * 0.1f, YawAt(land, film)); pc.LookAtPoint(o); yield return new WaitForSeconds(0.4f); StartCoroutine(Lift(cs));
            if (FishingController.I != null) yield return Played(done => FishingController.I.SharkBite(() => done(true)), 240f);
            FishingController.I?.ResetLine(); yield return LostFilm();
        }

        // ------------------------------------------------------------------ 5. afterwards

        IEnumerator LostFilm()
        {
            var cs = Cutscene.I; var s = Isles.Named("deep"); var into = Dir3(s.Inward); var land = InUnder("landing"); var film = InUnder("film"); Mark("lost"); SaveGame.Save(); if (cs == null) { asking = false; yield break; }
            cs.Begin(); cs.Score(null); if (cs.Fade < 0.95f) yield return cs.FadeTo(1f, 0.15f, Cutscene.Night); PlayerController.I.Warp(land + Vector3.up * 0.1f, YawAt(land, film)); yield return new WaitForSeconds(0.5f); UnderWreck.I?.Set(true); wreckSeen = UnderWreck.I; wreckWas = true;
            var y = Enter(cs, film); moved_ = true; var way = Flat(film - land).normalized; if (way.sqrMagnitude < 0.5f) way = -into; side = Vector3.Cross(Vector3.up, way); Survey(land, side, 24f); y.At(land, film); y.Sitting = true; y.Feel(Mood.Worried);
            // he comes to have a look at who that was. One long breath
            var nose = land + way * 5.4f + Vector3.up * 1.6f; var k = Him(land + way * 36f + Vector3.up * 8f, land + Vector3.up * 3f, false); cs.Look(Cutscene.Tone.Cold); cs.Look(y.Face - way * 1.5f + side * 0.9f + Vector3.up * 0.35f, nose, 46f); cs.Lit(null); cs.Hand = 0.12f; cs.Blur = 0.4f;
            if (k != null) y.Look(nose); StartCoroutine(Course(k, 4.2f, 1.75f, land + way * 18f + Vector3.up * 4.4f, nose)); yield return cs.FadeTo(0f, 0.8f); Cutscene.Sfx("sfx_heart", 0.5f); yield return cs.Hold(2.2f); k?.Stare(y.Face); Cutscene.Sfx("sfx_heart", 0.7f); yield return cs.Hold(1.6f);
            RideMusic.Play(true); RideMusic.Phase = 4; y.Do(Gest.None); Close(cs, y, nose, 1.35f); y.Look(nose); yield return cs.Hold(2.4f);
            // Finn's lamp lies between you, still humming. He takes that. He doesn't want anything else
            var lamp = LampThing(1f, false, out _); lamp.position = Puppet.Ground(land + way * 2.3f - side * 0.7f + Vector3.up) + Vector3.up * 0.22f; lamp.rotation = Quaternion.Euler(0f, 20f, 74f); Cutscene.Sfx("sfx_hum", 0.5f); cs.Look(lamp.position - way * 1.1f + side * 1.6f + Vector3.up * 0.5f, lamp.position + way * 0.9f + Vector3.up * 0.4f, 42f); cs.Focus = lamp.position; yield return cs.Hold(1.5f);
            if (k != null) { k.Maw = 0.7f; for (float a = 0f; a < 1.1f; a += Time.deltaTime) { k.Glide(Vector3.Lerp(nose, lamp.position + way * 0.5f + Vector3.up * 0.9f, a / 1.1f)); yield return null; } k.Bite(); }
            Cutscene.Sfx("sfx_bite", 0.7f, 1.2f, AudioHub.Snap); if (k != null && k.Lamp != null) k.Lamp.SetActive(true); Destroy(lamp.gameObject); yield return cs.Hold(0.8f);
            // and the last you see of him is that light, getting smaller
            cs.Look(y.Face - way * 3f + side * 1f + Vector3.up * 0.6f, land + way * 20f + Vector3.up * 5f, 44f); cs.Blur = 0f; if (k != null) k.Maw = 0f;
            // round you in one wide turn, past your shoulder, and out again. Nobody moves him while you look: he goes on swimming until the camera has turned away
            Vector3 By(float ahead, float across, float up) => land + way * ahead + side * across + Vector3.up * up;
            StartCoroutine(Course(k, 9.5f, 0.35f, By(-1f, -3.8f, 5f), By(0.5f, -10f, 7f), By(8f, -12.5f, 8f), By(20f, -9f, 9f), By(42f, -3f, 12f), By(68f, 0f, 17f), By(94f, 2f, 21f))); 
            Vector3 stand = y.Face - way * 3f + side * 1f + Vector3.up * 0.6f, see = land + way * 20f + Vector3.up * 5f; for (float a = 0f; a < 8.6f; a += Time.deltaTime) { if (k != null) see = Vector3.Lerp(see, stand + (k.Head - stand).normalized * 20f, 1f - Mathf.Exp(-2.6f * Time.deltaTime)); cs.Drive(stand, see, 50f); yield return null; }      // your eyes stay on him
            Dread = 0f; RideMusic.Stop(1.2f);
            // cue_lost begins where he ends: water dripping, nothing else
            cs.Score("cue_lost", 0.6f); cs.Look(Cutscene.Tone.Sad); var line = new GameObject("SnappedLine").transform; for (int i = 0; i < 9; i++) PropKit.Part(line, PrimitiveType.Capsule, y.Feet + way * (0.55f + i * 0.13f) + side * Mathf.Sin(i * 1.3f) * 0.16f + Vector3.up * 0.03f, new Vector3(0.018f, 0.085f, 0.018f), new Vector3(90f, YawAt(Vector3.zero, way) + Mathf.Cos(i * 1.3f) * 50f, 0f), new Color(0.95f, 0.95f, 0.9f), false);
            y.Feel(Mood.Sad); y.Do(Gest.LookDown, 5f); cs.Look(y.Feet + way * 2.6f + side * 0.7f + Vector3.up * 0.35f, y.Feet + way * 0.6f + Vector3.up * 0.42f, 44f); cs.Lit(null); NoShark(); cs.Focus = y.Feet + way * 0.9f; for (int i = 0; i < 4; i++) { AudioHub.Play(AudioHub.Plop, 0.25f, 0.8f + 0.1f * (i % 3)); yield return cs.Hold(0.85f); }
            // Finn first. He doesn't know yet that you're not supposed to ask
            var f = Put("Finn", Puppet.Ground(land - way * 3.6f + side * 0.6f + Vector3.up), land, Mood.Sad); var m = Put("Marina", Puppet.Ground(land - way * 5.4f - side * 0.7f + Vector3.up), land, Mood.Sad); var o = Put("Otto", Puppet.Ground(land - way * 6.4f + side * 0.8f + Vector3.up), land, Mood.Worried);
            if (f != null)
            {
                f.WalkTo(Puppet.Ground(land + side * 1.05f + way * 0.15f + Vector3.up), 1.1f); f.Look(y); cs.Look(land + way * 4.6f + Vector3.up * 0.9f, land + Vector3.up * 0.8f, 40f, way * -0.1f); yield return cs.Hold(3.4f); f.Sitting = true; f.Turn(film); y.Look(f); partner = "Finn"; framed = null; side = way;
                yield return Talk(cs, L("Finn", "You had him.").M(Mood.Sad).To("You").C(Cutscene.Cut.Close), L("You", "No. He had me.").M(Mood.Sad).To("Finn").C(Cutscene.Cut.Close)); Two(cs, y, f, 1.5f); yield return cs.Hold(1.6f);
                yield return Talk(cs, L("Finn", "...He ate First Mate.").M(Mood.Sad).G(Gest.LookDown).To("You").C(Cutscene.Cut.Close)); f.Sitting = false;
            }
            y.Sitting = false; side = Vector3.Cross(Vector3.up, way); y.At(land, land - way * 4f);
            if (m != null)
            {
                // two cups out of an apron. One of them is only a cup now
                m.At(Puppet.Ground(land - way * 1.9f + Vector3.up), land); m.Look(m.Face + m.Front * 0.6f + Vector3.down * 0.7f); y.Look(m); var cups = new GameObject("Cups").transform; void Cup(float x, Color c, bool handle) { PropKit.Part(cups, PrimitiveType.Cylinder, new Vector3(x, 0f, 0f), new Vector3(0.19f, 0.085f, 0.19f), Vector3.zero, c); PropKit.Part(cups, PrimitiveType.Cylinder, new Vector3(x, 0.082f, 0f), new Vector3(0.15f, 0.005f, 0.15f), Vector3.zero, Color.Lerp(c, Color.black, 0.25f), false); if (handle) PropKit.Part(cups, PrimitiveType.Sphere, new Vector3(x + 0.12f, 0f, 0f), new Vector3(0.085f, 0.11f, 0.04f), Vector3.zero, c); }
                Cup(-0.13f, new Color(0.97f, 0.93f, 0.86f), true); Cup(0.13f, new Color(0.27f, 0.47f, 0.82f), false); cups.position = m.Face + m.Front * 0.5f; Carried.Give(cups, m); yield return null; cs.Look(m.Face + m.Front * 1.35f + side * 0.55f + Vector3.up * 0.15f, m.Face + m.Front * 0.45f + Vector3.down * 0.3f, 38f); cs.Focus = m.Face + m.Front * 0.5f + Vector3.down * 0.3f; cs.Lit(() => m != null ? m.Face : land, 0.6f, new Color(0.7f, 0.85f, 1f)); yield return cs.Hold(2.2f);
                partner = "Marina"; framed = null; yield return Talk(cs, L("Marina", "It's only the handle. It's always the handle with that one.").M(Mood.Sad).To("You").C(Cutscene.Cut.Close)); yield return cs.Hold(1f); Destroy(cups.gameObject); m.Do(Gest.Heart, 2f);
            }
            if (o != null)
            {
                o.At(Puppet.Ground(land - way * 1.7f + side * 1.4f + Vector3.up), land); o.Look(o.Face + Vector3.up * 6f); Medium(cs, o, land); yield return cs.Hold(1.2f); partner = "Otto";
                yield return Talk(cs,
                    L("Otto", "There's a leak, and the bubble's shrinking. We've an hour of air. Less, if I keep talking.").M(Mood.Worried).To("Marina"),
                    L("Otto", "My bell still works. She goes down to Fathom, and there's room for five.").M(Mood.Calm).To("Marina").C(Cutscene.Cut.Close),
                    L("Finn", "There's FOUR of us.").M(Mood.Sad).To("Otto").C(Cutscene.Cut.Close),
                    L("Marina", "And a cup.").M(Mood.Sad).To("Finn").C(Cutscene.Cut.Close),
                    L("Otto", "Somebody there will know what to do about him. It's a big place. Somebody always knows.").M(Mood.Worried).To("You").C(Cutscene.Cut.Over));
            }
            // they go. You stay a moment, and pick up what is left of a lamp
            foreach (var (p, i) in new[] { (o, 0), (m, 1), (f, 2) }) if (p != null) { p.Turn(InUnder("bell")); p.WalkTo(Puppet.Ground(p.Feet + Flat(InUnder("bell") - p.Feet).normalized * 7f + Vector3.up), 1.3f); p.Look(InUnder("bell")); }
            var bit = LampThing(1f, true, out var li); li.intensity = 0.6f; bit.position = Puppet.Ground(land + way * 1.1f + Vector3.up) + Vector3.up * 0.2f; bit.rotation = Quaternion.Euler(0f, 30f, 70f); y.At(land, bit.position); y.Look(bit); Two(cs, y, y, 2.4f, 40f); yield return cs.Hold(1.3f); y.Do(Gest.Reach, 1.6f, bit.position); yield return cs.Hold(0.9f); Carried.Give(bit, y); Cutscene.Sfx("sfx_hum", 0.45f, 0.95f);
            y.Look(bit); Close(cs, y, bit.position + way, 1.1f); cs.Lit(() => bit != null ? bit.position + Vector3.up * 0.3f : land, 0.8f, new Color(0.7f, 0.9f, 1f)); yield return cs.Hold(1.9f); framed = null; partner = "Marina"; yield return cs.Say(L("You", "I said I was good at it."));
            y.Feel(Mood.Sad); yield return cs.Hold(1.6f); cs.Look(land + way * 9f + Vector3.up * 5f, land - way * 8f + Vector3.up * 2f, 52f); cs.Lit(null); cs.Blur = 0f; cs.Move(land + way * 13f + Vector3.up * 9f, land - way * 10f, 54f, 5f); yield return cs.Hold(3.6f);
            yield return cs.FadeTo(1f, 0.8f, Cutscene.Night); Destroy(bit.gameObject); Destroy(line.gameObject); worldT = 0f; yield return Exit(cs, InUnder("bell") + Vector3.up); asking = false; restT = 3f; News("");
        }
    }
}
