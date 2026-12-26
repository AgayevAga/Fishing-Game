using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace LanternCove
{
    /// The Landlord, parts two and three (Design/UnderStory.md): Fathom, the city under glass. Dorsa, who used to ride, and Ori,
    /// who sent the lamps.   fathom -> pip no1 no2 dorsa -> ride1 ride2 notch -> ori hum1..3 truth dark -> the ride (Chapter.Surface.cs)
    public partial class Chapter
    {
        static Isle City => Isles.Named("city");
        /// Fathom: locks, noodles, tower, glass1..3, cafe, square, bell, rail.
        public static Vector3 InFathom(string n)
        {
            var l = n switch { "locks" => new Vector2(0f, -104f), "bell" => new Vector2(7f, -102f), "rail" => new Vector2(-14f, -106f), "noodles" => new Vector2(-16f, -58f), "cafe" => new Vector2(15f, -56f), "tower" => new Vector2(0f, 40f), "glass1" => new Vector2(-98f, -66f), "glass2" => new Vector2(-116f, 10f), "glass3" => new Vector2(-70f, 92f), _ => new Vector2(0f, -62f) };
            return Place(CityPlaces.At(n), "city", l.x, l.y);
        }

        // ------------------------------------------------------------------ what they say

        string[] FathomTalk(string who)
        {
            switch (Under)
            {
                case Step.Ask:
                    if (who == "Pip" || who == "Dot") { if (asking) return null; Run(PipScene(who)); return new[] { who == "Pip" ? "Are you the one from Under? Did it have TEETH?" : "Pip, that's rude. ...Did it, though?" }; }
                    if (who == "Dorsa") return new[] { "Noodles. Small or large.", "No, I don't know anything about sharks. That's not a size." };
                    if (!Nag(who)) return null;
                    switch (who)
                    {
                        case "Bosun": return new[] { "Sharks? Keep them on the outside. That's my whole method.", "Forty years, and not one has got in. Not one has asked, mind." };
                        case "Tank": return new[] { "A shark? Here? HERE here?", "Have you tried being somewhere else?" };
                        case "Quill": return new[] { "Shark news! Read all about it! \"Village thrilled with new lamps.\"", "...That's yesterday's. They're all yesterday's. Come back tomorrow for today." };
                        case "Madam Sepia": case "Sepia": return new[] { "Ssh. We don't say that word on the terrace. We say \"the weather\".", "My cousin knew a man who fought the weather with a soup spoon. We have the spoon. It's very clean." };
                        case "Coral": return new[] { "For sharks I'd recommend a bigger hat. They go for the hat first. I also sell hats." };
                        case "Ori": return new[] { "Can't talk, soldering! Is it about a lamp? If it isn't about a lamp I can't talk even more!" };
                        case "Marina": return new[] { "I've asked at the café. They were very kind, and nobody knew a thing. Try the children. Children look at walls." };
                        case "Otto": return new[] { "I asked the lobster. He showed me a form." };
                        case "Finn": return new[] { "There's two kids here called Pip and Dot. They know EVERYTHING. I had to give them a button." };
                    }
                    return null;
                case Step.Dorsa:
                    if (who == "Pip" || who == "Dot") return Nag(who) ? new[] { who == "Pip" ? "Did you see it? It's got STIRRUPS!" : "She winked at it once. Nobody winks at a chair." } : null;
                    if (who != "Dorsa" || asking) return null;
                    if (!Done("no1")) { Run(ChairScene()); return new[] { "Noodles. Small or large." }; }
                    if (!Done("no2")) { Mark("no2"); SaveGame.Save(); return new[] { "Still closed.", "Him? He isn't eating. He's waiting for a bus.", "...You're dripping on my floor. Sit somewhere else. That stool's fine." }; }
                    Run(DorsaScene()); return new[] { "You again. Eat, then. It's only going cold." };
                case Step.First: case Step.Second: case Step.Strap:
                    if (who == "Dorsa" && !asking) { Run(Under == Step.Strap ? NotchScene() : LessonScene(Under == Step.First ? 1 : 2)); return new[] { Under == Step.First ? "You're late. So am I. Thirty years." : "Hm. You came back." }; }
                    if ((who == "Pip" || who == "Dot") && Done("ride1") && Nag(who)) return new[] { who == "Pip" ? "You went round the post BACKWARDS! Can you do it again?" : "Biscuit likes you. He only sits on people he likes." };
                    return null;
                case Step.Ori:
                    if (who == "Ori" && !asking) { Run(OriScene()); return new[] { "Don't touch that! Or that. That's fine, that's a sandwich." }; }
                    if (who == "Dorsa") return new[] { "The Lamp Tower. Tall thing. Lamps on it. You'll manage." };
                    return null;
                case Step.Hum:
                    if (who == "Ori") return new[] { Nag(who) ? "Right up to the glass! It has to nearly touch!" : "It isn't the brightness. I made them soft on purpose. So what is it?" };
                    return null;
                case Step.Dark:
                    if (who == "Madam Sepia" || who == "Sepia") { if (!asking) Run(DarkScene()); return new[] { "Close? My dear, I don't know how the door GOES." }; }
                    if (who == "Ori") return new[] { "Madam Sepia first. If she goes dark, everybody will want to. She started the thing with the hats, too." };
                    if (who == "Dorsa") return new[] { "I can reach my own switch. Go and get hers." };
                    return null;
                case Step.Lock:
                    if (who == "Bosun") { if (!asking) Run(RideScene(true)); return new[] { "Lock's ready. I've oiled it. I never oil it." }; }
                    if (who == "Dorsa") return new[] { "The notch. Both paws. You know the rest." };
                    if (who == "Ori") return new[] { "It's still humming. Your lamp. It's the only one that is." };
                    if (who == "Finn") return new[] { "If you see First Mate, tell him I'm not cross." };
                    if (who == "Marina") return new[] { "There's a cup of tea with your name on it. Well. It says Hotel Fathom on it. But it's yours." };
                    if (who == "Tank") return new[] { "I'm holding this lamp post. It's not scared if I hold it." };
                    return new[] { "Ssh. We're being dark." };
            }
            return null;
        }

        // ------------------------------------------------------------------ the city as the story has left it

        class Home3 { public Transform parent; public Vector3 at; public float yaw; public Vector3[] path; }
        readonly Dictionary<Villager, Home3> guests = new Dictionary<Villager, Home3>(); readonly HashSet<string> waits = new HashSet<string>(); CityLights cityWas; float cityDark = -1f;

        void FathomWorld()
        {
            // who had to leave Under lives here now. The test menu can go back in time, and then they go home
            if (!Done("fathom")) { if (guests.Count > 0) { foreach (var kv in guests) if (kv.Key != null) { kv.Key.transform.SetParent(kv.Value.parent, true); kv.Key.Settle(kv.Value.at, kv.Value.yaw, kv.Value.path, false); var shop = kv.Key.GetComponent<Merchant>(); if (shop != null) shop.enabled = true; kv.Key.gameObject.SetActive(kv.Value.parent == null || kv.Value.parent.gameObject.activeInHierarchy); } guests.Clear(); } }
            else if (Isles.Here.id == "city")
            {
                if (guests.Count == 0) MoveIn();
                foreach (var g in guests.Keys) if (g != null) { var shop = g.GetComponent<Merchant>(); if (shop != null && shop.enabled && !shop.InRange) shop.enabled = false; }      // she's only here for the tea
            }
            if (Isles.Here.id != "city") { cityWas = null; return; }
            var li = CityLights.I; float dark = Done("dark") && !Done("surface") ? 1f : 0f;
            if (li != null && (li != cityWas || dark != cityDark)) { cityWas = li; cityDark = dark; if (dark > 0f) li.Out(0.05f); else li.On(0.05f); if (Done("truth")) li.Crack(0.45f); }
            // who waits for you where
            var step = Under; var want = new Dictionary<string, (Vector3 at, Vector3 look)>(); var rail = InFathom("rail"); var into = -Away(City, rail);
            if (step == Step.First || step == Step.Second || step == Step.Strap) want["Dorsa"] = (OnGround(rail + into * 0.9f), rail - into * 8f);
            if (step == Step.Hum || step == Step.Knock) { var g = InFathom("glass" + Mathf.Min(3, Hums + 1)); var inn = -Away(City, g); want["Ori"] = (OnGround(g + Vector3.Cross(Vector3.up, inn) * 1.5f + inn * 0.4f), g - inn * 9f); }
            if (step == Step.Dark) { var c = InFathom("cafe"); want["Ori"] = (OnGround(Vector3.Lerp(c, InFathom("square"), 0.3f)), c); }
            if (step == Step.Lock) { var k = InFathom("locks"); int i = 0; foreach (var n in new[] { "Dorsa", "Ori", "Marina", "Finn", "Tank" }) { var o = Quaternion.Euler(0f, -60f + 30f * i++, 0f) * -Away(City, k); want[n] = (OnGround(k + o * 4.2f), k); } }
            foreach (var kv in want) { var v = Villager.Named(kv.Key); if (v == null || v.Acting) continue; waits.Add(kv.Key); if (Flat(v.transform.position - kv.Value.at).magnitude > 1.2f && !Villager.Watched(v.transform.position) && !Villager.Watched(kv.Value.at)) v.Post(kv.Value.at, kv.Value.look); }
            foreach (var n in new List<string>(waits)) if (!want.ContainsKey(n)) { waits.Remove(n); Villager.Named(n)?.Home(); }
        }

        void MoveIn()
        {
            var host = Villager.Named("Bosun") ?? Villager.Named("Dorsa") ?? Villager.Named("Coral"); if (host == null) return;      // the city is still waking up
            var cafe = InFathom("cafe"); var sq = InFathom("square"); var bell = InFathom("bell");
            foreach (var v in FindObjectsByType<Villager>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (v.who != "Marina" && v.who != "Otto" && v.who != "Finn" || guests.ContainsKey(v)) continue;
                var h = new Home3 { parent = v.transform.parent, at = v.transform.position, yaw = v.transform.eulerAngles.y, path = v.path }; guests[v] = h; v.transform.SetParent(host.transform.parent, true); v.gameObject.SetActive(true);
                Vector3 to, look; Vector3[] way = System.Array.Empty<Vector3>();
                if (v.who == "Marina") { to = Spot(cafe, sq - cafe, 4.2f); look = sq; } else if (v.who == "Otto") { to = Spot(bell, City.Centre3 - bell, 2.6f); look = bell; }
                else { to = Spot(sq, cafe - sq + Vector3.right * 3f, 4.5f); look = sq; way = new[] { to, Spot(sq, Vector3.forward, 5.5f), Spot(sq, Vector3.left, 5f) }; }
                v.Settle(to, YawAt(to, look), way, true);
            }
        }

        // ------------------------------------------------------------------ the lamp in your paws, and who comes to look at it

        Transform inPaws; Shoal round; AudioSource humming;
        void DropLamp() { if (inPaws != null) Destroy(inPaws.gameObject); inPaws = null; if (round != null) round.Leave(Vector3.up + Vector3.forward); round = null; if (humming != null) humming.Stop(); }
        void FathomTick()
        {
            var cam = Camera.main; bool want = Under == Step.Hum && !asking && cam != null && Isles.Here.id == "city" && GameLoop.I.State == RunState.Running && (FishingController.I == null || FishingController.I.State == FishState.Idle);
            if (!want) { if (inPaws != null) DropLamp(); return; }
            if (inPaws == null)
            {
                inPaws = LampThing(0.62f, true, out var li); li.range = 5f; li.intensity = 1.1f; inPaws.SetParent(cam.transform, false);
                if (humming == null) { humming = gameObject.AddComponent<AudioSource>(); humming.loop = true; humming.spatialBlend = 0f; } humming.clip = Cutscene.Clip("sfx_hum"); humming.volume = 0f; if (humming.clip != null) humming.Play();
            }
            // the nearer the glass, the higher you hold it, and the more there are of them out there
            var me = PlayerController.I.transform.position; float gap = City.Film - Isles.Away(City, me.x, me.z), close = Mathf.InverseLerp(30f, 7f, gap), t = Time.time;
            inPaws.localPosition = Vector3.Lerp(inPaws.localPosition, new Vector3(-0.34f, Mathf.Lerp(-0.34f, -0.17f, close) + Mathf.Sin(t * 1.7f) * 0.008f, 0.78f), 1f - Mathf.Exp(-6f * Time.deltaTime)); inPaws.localRotation = Quaternion.Euler(Mathf.Sin(t * 1.3f) * 3f, 24f, Mathf.Sin(t * 1.1f) * 4f);
            humming.volume = Mathf.Lerp(0.05f, 0.32f, close) * (AudioHub.Mute ? 0f : 1f);
            var at = Outside(City, me, 3.6f, 2.3f);
            if (gap < 32f) { if (round == null) round = Shoal.Make(true, 2 + Hums * 4, at + Away(City, me) * 24f + Vector3.up * 4f, at, me + Vector3.up, 2.2f + Hums, 1.5f); round.centre = Vector3.Lerp(round.centre, at, 1f - Mathf.Exp(-1.6f * Time.deltaTime)); round.gaze = me + Vector3.up * 1.3f; }
            else if (round != null) { round.Leave(Away(City, me)); round = null; }
        }

        // ------------------------------------------------------------------ where you are, what happens

        void FathomStep(string here, Vector3 me)
        {
            bool Near(Vector3 p, float r) => Flat(p - me).magnitude < r;
            if (Under == Step.Rise) { Run(SurfaceScene()); return; }
            if (Under == Step.Wake) { Run(WakeScene()); return; }
            if (here == "deep") { Run(BackToCity()); return; } if (here != "city") return;      // elsewhere only with the test menu
            switch (Under)
            {
                case Step.First: case Step.Second: if (Near(InFathom("rail"), 3.8f)) Run(LessonScene(Under == Step.First ? 1 : 2)); break;
                case Step.Strap: if (Near(InFathom("rail"), 3.8f)) Run(NotchScene()); break;
                case Step.Hum: if (Near(InFathom("glass" + (Hums + 1)), 4.6f)) Run(HumScene(Hums + 1)); break;
                case Step.Knock: Run(TruthScene()); break;
                case Step.Dark: if (Near(InFathom("cafe"), 5.5f)) Run(DarkScene()); break;
                case Step.Lock: if (Near(InFathom("locks"), 3.2f)) Run(RideScene(true)); break;
            }
        }
        IEnumerator BackToCity()
        {
            var cs = Cutscene.I; if (cs != null) { yield return Travel(cs, InFathom("locks"), City.Yaw); yield return Exit(cs); } else PlayerController.I.Warp(InFathom("locks"), City.Yaw);
            asking = false;
        }

        // ------------------------------------------------------------------ the bell, and the city

        IEnumerator BellScene()
        {
            var cs = Cutscene.I; if (cs == null) { Mark("fathom"); Isles.Visited.Add("city"); PlayerController.I.Warp(InFathom("locks"), City.Yaw); asking = false; yield break; }
            yield return Clear(cs); var s = Isles.Named("deep"); var into = Dir3(s.Inward); var b = InUnder("bell"); var way = Flat(s.Centre3 - b).normalized; cs.Begin(); yield return cs.FadeTo(1f, 0.4f, Cutscene.Night); UnderWreck.I?.Clear(b, 9f);
            var y = Enter(cs, b); moved_ = true; side = Vector3.Cross(Vector3.up, way); Survey(b, side, 24f); Vector3 P(float ahead, float across) => Spot(b, way * ahead + side * across, new Vector2(ahead, across).magnitude, 0.3f);
            var o = Put("Otto", P(2f, 1f), b, Mood.Worried); y.At(P(2.6f, -0.5f), b); var m = Put("Marina", P(3.1f, 0.9f), b, Mood.Sad); var f = Put("Finn", P(4f, 0.1f), b, Mood.Sad); var ship = s.Centre3 + into * 30f + Vector3.up * 5f; f?.Turn(ship); f?.Look(ship);
            cs.Score("cue_lost", 0.4f); cs.Look(Cutscene.Tone.Sad); Two(cs, y, o ?? y, 2f); yield return cs.FadeTo(0f, 0.6f); yield return cs.Hold(0.8f); partner = "Otto";
            if (f != null)
            {
                // the captain is last off
                Close(cs, f, ship, 1.05f); yield return cs.Hold(1.6f); yield return Talk(cs, L("Finn", "The captain's last off. That's the rule.").M(Mood.Sad).To("Otto").C(Cutscene.Cut.Close)); if (o != null) yield return Talk(cs, L("Otto", "Then mind the step, Captain.").M(Mood.Calm).G(Gest.Bow).To("Finn").C(Cutscene.Cut.Over));
                f.Do(Gest.Nod, 1.2f); Two(cs, f, o ?? y, 1.6f); yield return cs.Hold(1.3f);
            }
            if (o != null) yield return Talk(cs, L("Finn", "Is there one?").M(Mood.Calm).To("Otto").C(Cutscene.Cut.Close), L("Otto", "There is now. It's the way out.").M(Mood.Sad).To("Finn").C(Cutscene.Cut.Close));
            yield return cs.FadeTo(1f, 0.7f, Cutscene.Night); AudioHub.Play(AudioHub.Thud, 0.8f, 0.6f);
            // from out there: Under, with nobody in it, and one small light going away
            Transform bell = BellAt(s.Centre3 - into * 78f + Vector3.up * 26f); var glow = Glow(bell); cs.Free = true; cs.Look(s.Centre3 - into * 96f + Vector3.up * 34f - side * 14f, s.Centre3 + Vector3.up * 6f, 52f); cs.Lit(null); cs.Blur = 0f; cs.Hand = 0.1f; StartCoroutine(cs.FadeTo(0f, 0.9f));
            for (float t = 0f; t < 6.4f; t += Time.deltaTime) { bell.position = s.Centre3 - into * (78f + t * 5.4f) + Vector3.up * (26f - t * 1.1f) + side * (Mathf.Sin(t * 0.9f) * 1.2f); bell.rotation = Quaternion.Euler(Mathf.Sin(t * 1.1f) * 4f, 0f, Mathf.Sin(t * 1.4f) * 4f); if (cs.Skipping) break; yield return null; }
            yield return cs.FadeTo(1f, 0.9f, Color.black); Destroy(bell.gameObject); cs.Free = false; yield return ArriveFilm(cs);
        }

        static Transform BellAt(Vector3 at)
        {
            object made = DivingBell.Make(at); var t = made is GameObject g ? g.transform : (made as Component) != null ? ((Component)made).transform : null; if (t != null) return t;
            t = new GameObject("Bell").transform; t.position = at; var brass = new Color(0.86f, 0.62f, 0.3f); PropKit.Part(t, PrimitiveType.Sphere, new Vector3(0f, 1.6f, 0f), new Vector3(3.4f, 3.2f, 3.4f), Vector3.zero, brass); PropKit.Part(t, PrimitiveType.Cylinder, new Vector3(0f, 0.7f, 0f), new Vector3(3.4f, 0.8f, 3.4f), Vector3.zero, brass); PropKit.Part(t, PrimitiveType.Sphere, new Vector3(0f, 1.7f, 1.35f), new Vector3(1.3f, 1.3f, 0.8f), Vector3.zero, new Color(1f, 0.93f, 0.66f)); return t;
        }
        static Light Glow(Transform on) { var l = new GameObject("Glow").AddComponent<Light>(); l.transform.SetParent(on, false); l.transform.localPosition = new Vector3(0f, 2f, 3f); l.type = LightType.Point; l.range = 16f; l.intensity = 2f; l.color = new Color(1f, 0.84f, 0.55f); l.shadows = LightShadows.None; return l; }

        /// The longest picture so far: out of the black comes a city of light.
        IEnumerator ArriveFilm(Cutscene cs)
        {
            var s = City; Isles.Visited.Add("city"); yield return Travel(cs, InFathom("locks"), s.Yaw, 0.1f); cs.Dark(1f, Color.black);
            var outw = Dir3(s.outward); var right = Vector3.Cross(Vector3.up, -outw); var c = s.Centre3; var y = Enter(cs, c); moved_ = true; y.Pinned = true;
            // the three of them still live in a village that is far off and asleep: fetch them first
            if (guests.Count == 0) MoveIn(); var m = Cast("Marina"); var o = Cast("Otto"); var f = Cast("Finn");
            // inside: half a ring of brass, a bench, a lantern that swings. Filmed towards the dark
            var cab = new GameObject("Cabin").transform; cab.position = c + outw * (s.Film + 46f) + right * 34f + Vector3.up * 44f; cab.rotation = Quaternion.LookRotation(outw);
            for (int i = 0; i < 9; i++) { float a = (-80f + 20f * i) * Mathf.Deg2Rad; PropKit.Part(cab, PrimitiveType.Capsule, new Vector3(Mathf.Sin(a) * 1.75f, 1f, Mathf.Cos(a) * 1.75f), new Vector3(0.13f, 1.15f, 0.13f), Vector3.zero, new Color(0.8f, 0.58f, 0.3f)); if (i < 8) { float a2 = a + 10f * Mathf.Deg2Rad; for (int k = 0; k < 2; k++) PropKit.Part(cab, PrimitiveType.Capsule, new Vector3(Mathf.Sin(a2) * 1.72f, 0.2f + 1.75f * k, Mathf.Cos(a2) * 1.72f), new Vector3(0.16f, 0.36f, 0.16f), new Vector3(0f, a2 * Mathf.Rad2Deg, 90f), new Color(0.66f, 0.46f, 0.26f)); } }
            var lan = PropKit.HangingLantern(cab, new Vector3(0f, 1.95f, 0.5f), 6f); lan.intensity = 1.6f; var lt = lan.transform.parent;
            Vector3 In(float x, float z) => cab.TransformPoint(new Vector3(x, 0f, z)); void Ride(Puppet p, float x, float z, float sit, Mood md) { if (p == null) return; p.Pinned = true; p.At(In(x, z), In(x * 0.3f, -3f), false); p.Ahead(); p.Feel(md); }
            Ride(o, -0.95f, 0.75f, 0f, Mood.Stern); Ride(m, 0.35f, 0.85f, 0f, Mood.Sad); Ride(f, 0.8f, 0.25f, 0f, Mood.Worried); Ride(y, -0.3f, 0.2f, 0f, Mood.Sad); var from = cab.TransformPoint(new Vector3(0.1f, 1.25f, -3.1f));
            Vector3 b0 = c + outw * (s.Film + 58f) + Vector3.up * 74f, b1 = InFathom("locks") + outw * 12f + Vector3.up * 5f; var bell = BellAt(b0); Glow(bell); Vector3 Fall(float k) { var p = Vector3.Lerp(b0, b1, k); return p + right * (Mathf.Sin(k * 7f) * 5f * (1f - k)); }
            // 1. nothing but black, and the smallest light in it
            cs.Free = true; cs.Look(Cutscene.Tone.Cold); cs.Lit(null); cs.Blur = 0f; cs.Hand = 0.12f; cs.Look(b0 - right * 24f + outw * 6f, b0 + right * 3f, 40f); yield return cs.FadeTo(0f, 1.6f);
            for (float t = 0f; t < 5f && !cs.Skipping; t += Time.deltaTime) { bell.position = b0 + Vector3.down * (t * 1.1f) + right * Mathf.Sin(t) * 0.8f; bell.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 1.4f) * 5f); cs.Drive(b0 - right * 24f + outw * 6f + Vector3.down * t * 0.5f, bell.position + Vector3.up * 1.4f, 40f); yield return null; }
            // 2. four people who have nothing to say
            IEnumerator Swing(float sec) { for (float t = 0f; t < sec; t += Time.deltaTime) { if (lt != null) lt.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 1.3f) * 9f, 0f, Mathf.Sin(Time.time * 1.7f) * 12f); if (t > 0.6f && (Act.Confirm || Act.Interact || Act.Down)) break; yield return null; } }
            cs.Look(from, cab.TransformPoint(new Vector3(0f, 1.05f, 0.5f)), 44f); cs.Blur = 0.2f; yield return Swing(3f); framed = null; partner = "Otto";
            if (o != null)
            {
                o.Look(In(-0.95f, -2f) + Vector3.up * 1.5f); cs.Look(cab.TransformPoint(new Vector3(-0.5f, 1.4f, -1.6f)), o.Face, 36f); yield return Swing(1.1f); yield return cs.Say(L("Otto", "Nobody fidget. She doesn't like fidgeting."));
                if (f != null) { f.Feel(Mood.Shy); cs.Look(cab.TransformPoint(new Vector3(0.9f, 1.1f, -1.7f)), f.Face, 32f); yield return Swing(1.3f); yield return cs.Say(L("Finn", "...My nose itches.")); yield return cs.Say(L("Otto", "Save it for the city.")); if (m != null) { f.Look(m); m.Look(f); m.Do(Gest.Reach, 1.6f, f.Face); } yield return Swing(1.8f); }
            }
            // 3. it starts on their faces
            cs.Score("cue_fathom", 0.9f); var dawn = new GameObject("Dawn").AddComponent<Light>(); dawn.type = LightType.Point; dawn.range = 9f; dawn.color = new Color(0.62f, 0.86f, 1f); dawn.intensity = 0f; dawn.transform.position = cab.TransformPoint(new Vector3(0.4f, 0.1f, -2.4f)); var who = f ?? y; cs.Look(who.Face + who.Front * 1.5f + Vector3.up * 0.1f, who.Face, 32f); who.Look(In(0.4f, -6f)); for (float t = 0f; t < 3.4f && !cs.Skipping; t += Time.deltaTime) { dawn.intensity = 3.2f * Mathf.SmoothStep(0f, 1f, t / 3f); if (t > 1.2f) who.Feel(Mood.Excited); yield return null; }
            framed = null; yield return cs.Say(L("Finn", "Is that the SUN?"));
            if (m != null) { m.Feel(Mood.Calm).Look(In(0.4f, -6f)); cs.Look(m.Face + m.Front * 1.5f + right * 0.2f, m.Face, 32f); yield return cs.Say(L("Marina", "No, love. That's Fathom.")); }
            // 4. and there it is
            Destroy(dawn.gameObject); var tower = InFathom("tower"); var hill = tower + Vector3.up * 18f; const float Long = 21f; var eye0 = Fall(0.18f) + outw * 9f + Vector3.up * 5f;
            for (float t = 0f; t < Long && !cs.Skipping; t += Time.deltaTime)
            {
                float k = t / Long, fall = Mathf.Lerp(0.18f, 0.93f, k * k * (3f - 2f * k)); var p = Fall(fall); bell.position = p; bell.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 1.2f) * 4f * (1f - k));
                if (k < 0.42f) { float e = k / 0.42f; e = e * e * (3f - 2f * e); cs.Drive(Vector3.Lerp(p + outw * 7f + Vector3.up * 2.5f, p + outw * 15f + Vector3.up * 7f, e) + right * 4f, Vector3.Lerp(p + Vector3.up, c + Vector3.up * 14f, 0.25f + 0.6f * e), Mathf.Lerp(46f, 62f, e)); }       // over the roof of the bell, further and further back
                else if (k < 0.78f) { float e = (k - 0.42f) / 0.36f; e = e * e * (3f - 2f * e); var road = Vector3.Lerp(c + outw * 104f, c + outw * 18f, e) + right * Mathf.Lerp(-20f, 16f, e) + Vector3.up * Mathf.Lerp(27f, 34f, e); cs.Drive(road, Vector3.Lerp(InFathom("square") + Vector3.up * 5f, hill, e), 60f); }      // low over the roofs, up the hill to the tower
                else { float e = (k - 0.78f) / 0.22f; cs.Drive(b1 - outw * 13f - right * Mathf.Lerp(9f, 7f, e) + Vector3.up * Mathf.Lerp(0f, -1.5f, e), Vector3.Lerp(p, b1, 0.3f) + Vector3.up * 1.5f, 56f); }          // from the quay: home comes a very small bell
                yield return null;
            }
            yield return cs.FadeTo(1f, 0.5f, Cutscene.Night); AudioHub.Play(AudioHub.Thud, 0.7f, 0.7f); Cutscene.Sfx("sfx_bell", 0.6f); Destroy(bell.gameObject); Destroy(cab.gameObject); cs.Free = false; Mark("fathom"); SaveGame.Save();
            yield return LockFilm(cs, y, m, o, f);
        }

        IEnumerator LockFilm(Cutscene cs, Puppet y, Puppet m, Puppet o, Puppet f)
        {
            var k = InFathom("locks"); var inn = -Away(City, k); side = Vector3.Cross(Vector3.up, inn); Survey(k, side, 24f); y.Pinned = false; foreach (var p in new[] { m, o, f }) if (p != null) p.Pinned = false;
            var b = Cast("Bosun"); y.At(k, k + inn * 3f); y.Feel(Mood.Calm); if (b != null) { b.At(Spot(k, inn, 1.9f), k).Feel(Mood.Stern); b.Look(y); y.Look(b); }
            m?.At(Spot(k, -inn + side, 1.5f), k + inn * 2f); o?.At(Spot(k, -inn - side, 1.6f), k + inn * 2f); f?.At(Spot(k, -inn + side * 0.1f, 1.4f), k + inn * 2f);
            // the book, as wide as the lobster
            Transform book = null; if (b != null) { book = new GameObject("LockBook").transform; PropKit.Part(book, PrimitiveType.Cube, new Vector3(0f, -0.03f, 0f), new Vector3(0.66f, 0.04f, 0.44f), Vector3.zero, new Color(0.5f, 0.24f, 0.24f)); for (int i = -1; i <= 1; i += 2) PropKit.Part(book, PrimitiveType.Cube, new Vector3(0.155f * i, 0f, 0f), new Vector3(0.29f, 0.04f, 0.39f), new Vector3(0f, 0f, 7f * i), Palette.Cream); var hold = Carried.Give(book, b); hold.off = new Vector3(0f, -0.4f, 0.52f); b.Look(book); }
            cs.Look(Cutscene.Tone.Warm); if (b != null) Two(cs, y, b, 2.2f, 40f); else Medium(cs, y, k + inn * 3f); yield return cs.FadeTo(0f, 0.7f); yield return cs.Hold(1.2f); partner = "Bosun"; framed = null;
            if (b != null)
            {
                yield return Talk(cs, L("Bosun", "Name. Number of legs. Purpose of visit.").M(Mood.Stern).C(Cutscene.Cut.Close)); y.Feel(Mood.Sad); Close(cs, y, b.Face, 1.1f); yield return cs.Hold(0.9f);
                yield return Talk(cs, L("You", "Shark.").M(Mood.Stern).C(Cutscene.Cut.Keep), L("Bosun", "...Business or pleasure?").M(Mood.Calm).C(Cutscene.Cut.Close)); y.Do(Gest.None); Two(cs, y, b, 1.7f); yield return cs.Hold(1.7f); b.Look(y);
                if (m != null) yield return Talk(cs, L("Marina", "We're from Under. He took it. The Landlord.").M(Mood.Sad).To("Bosun").C(Cutscene.Cut.Close));
                // the pencil stops
                b.Feel(Mood.Worried); Close(cs, b, y.Face, 1.1f); yield return cs.Hold(1.9f); b.Look(book); b.Do(Gest.Sigh, 1.5f);
                yield return Talk(cs, L("Bosun", "There's a line here, \"Under, village, four people\". The rule is I cross it out.").M(Mood.Sad).To("Marina").C(Cutscene.Cut.Close)); yield return cs.Hold(0.8f);
                yield return Talk(cs, L("Bosun", "My pencil's broken.").M(Mood.Calm).To("Marina").C(Cutscene.Cut.Close)); if (m != null) { m.Feel(Mood.Calm).Do(Gest.Nod, 1.6f); Close(cs, m, b.Face); yield return cs.Hold(1.4f); }
                yield return Talk(cs, L("You", "Who here knows about sharks?").M(Mood.Worried).To("Bosun").C(Cutscene.Cut.Over), L("Bosun", "Everybody does. Nine thousand people, nine thousand opinions. Not one of them's wet.").M(Mood.Calm).G(Gest.Shrug).To("You").C(Cutscene.Cut.Close));
            }
            if (m != null) { partner = "Marina"; yield return Talk(cs, L("Marina", "You go and ask. I'll find somewhere to put the kettle on.").M(Mood.Calm).To("You").C(Cutscene.Cut.Over)); }
            if (f != null) { y.Look(f); yield return Talk(cs, L("Finn", "Ask if any of them ever beat one.").M(Mood.Worried).To("You").C(Cutscene.Cut.Close)); }
            y.Feel(Mood.Worried).Do(Gest.Nod, 1.4f); y.Turn(k + inn * 9f); y.Look(InFathom("tower") + Vector3.up * 14f); var e = k - inn * 3.4f + side * 1.2f + Vector3.up * 1.4f; cs.Look(e, k + inn * 22f + Vector3.up * 7f, 58f); cs.Move(e + Vector3.up * 2.6f - inn * 1.4f, k + inn * 26f + Vector3.up * 9f, 56f, 5f); cs.Lit(null); cs.Blur = 0f; yield return cs.Hold(3.8f);
            yield return cs.FadeTo(1f, 0.5f, Cutscene.Night); if (book != null) Destroy(book.gameObject); PlayerController.I.Warp(k + Vector3.up * 0.1f, YawAt(k, InFathom("square"))); worldT = 0f; yield return Exit(cs, InFathom("square") + Vector3.up * 3f); asking = false; News("");
        }

        // ------------------------------------------------------------------ the saddle

        IEnumerator PipScene(string who)
        {
            var cs = Cutscene.I; if (cs == null) { Mark("pip"); asking = false; yield break; }
            yield return new WaitForSeconds(1.4f); yield return Clear(cs); var p = Meet(cs, who, out _, 1.7f); if (p == null) { cs.End(); asking = false; yield break; } var y = You; Mark("pip");
            string other = who == "Pip" ? "Dot" : "Pip"; var d = Cast(other); d?.At(Spot(p.Feet, side + Flat(p.Feet - y.Feet).normalized * 0.4f, 0.95f, 0.22f), y.Feet).Look(y).Feel(Mood.Excited); cs.Score("cue_strange", 0.35f); cs.Look(Cutscene.Tone.Warm); Two(cs, y, p, 2f, 38f); Open(cs); yield return cs.Hold(1f); framed = null; partner = "Pip";
            var stall = InFathom("noodles") + Vector3.up * 2f; yield return Talk(cs,
                L("You", "It had a lot of teeth. Who here knows about sharks?").M(Mood.Calm).To("Pip").C(Cutscene.Cut.Over),
                L("Pip", "The noodle lady! Dorsa! She's got a SADDLE on her wall!").M(Mood.Excited).G(Gest.ArmsUp).To("You").C(Cutscene.Cut.Close),
                L("Dot", "She says it's a chair.").M(Mood.Calm).To("Pip").C(Cutscene.Cut.Close),
                L("Pip", "It's got STIRRUPS!").M(Mood.Excited).To("Dot").C(Cutscene.Cut.Close),
                L("Dot", "She says it's a chair for short people.").M(Mood.Calm).To("Pip").C(Cutscene.Cut.Close));
            y.Feel(Mood.Calm); y.Look(stall); Close(cs, y, stall); yield return cs.Hold(1.5f); yield return Talk(cs, L("You", "Where does she cook?").M(Mood.Calm).To("Pip").C(Cutscene.Cut.Close), L("Pip", "Just go where it smells of soup! And then where she's SHOUTING!").M(Mood.Excited).G(Gest.Point, stall).To("You"));
            yield return Exit(cs, stall); asking = false; News("");
        }

        /// "It's a chair."
        IEnumerator ChairScene()
        {
            var cs = Cutscene.I; if (cs == null) { Mark("no1"); asking = false; yield break; }
            yield return new WaitForSeconds(1.5f); yield return Clear(cs); var p = Meet(cs, "Dorsa", out _, 1.8f); if (p == null) { cs.End(); asking = false; yield break; } var y = You; Mark("no1"); var wall = p.Face - Flat(y.Feet - p.Feet).normalized * -1.6f + side * -1.2f + Vector3.up * 1.4f; wall = p.Face + Flat(p.Feet - y.Feet).normalized * 1.6f + Vector3.up * 0.9f;
            cs.Look(Cutscene.Tone.Warm); p.Feel(Mood.Stern); Two(cs, y, p, 1.9f, 38f); Open(cs); yield return cs.Hold(0.9f); framed = null; partner = "Dorsa"; y.Look(wall); Close(cs, y, wall); yield return cs.Hold(1.2f);
            yield return Talk(cs, L("You", "What's that on your wall?").M(Mood.Calm).C(Cutscene.Cut.Keep), L("Dorsa", "A chair.").M(Mood.Stern).C(Cutscene.Cut.Close), L("You", "It's got a belly strap.").M(Mood.Calm).C(Cutscene.Cut.Close), L("Dorsa", "It's a nervous chair.").M(Mood.Stern).C(Cutscene.Cut.Close));
            y.Feel(Mood.Worried); yield return Talk(cs, L("You", "A shark took Under. They call him the Landlord. I need to know how to stop him.").M(Mood.Worried).C(Cutscene.Cut.Over));
            // the ladle stops
            p.Do(Gest.None); p.Look(p.Face + p.Front + Vector3.down * 0.8f); Close(cs, p, y.Face, 1.15f); yield return cs.Hold(2.3f); p.Look(y);
            yield return Talk(cs, L("Dorsa", "Large, then.").M(Mood.Calm).C(Cutscene.Cut.Keep), L("You", "I'm not hungry. Did you ever ride...").M(Mood.Worried).C(Cutscene.Cut.Close), L("Dorsa", "I watched. From the rail. Like everybody.").M(Mood.Stern).C(Cutscene.Cut.Close));
            p.Do(Gest.Stomp, 1f); AudioHub.Play(AudioHub.Thud, 0.6f, 1.3f); yield return Talk(cs, L("Dorsa", "And now I'm closed.").M(Mood.Stern).G(Gest.Hips).C(Cutscene.Cut.Close)); y.Look(y.Face + side * 3f); Two(cs, y, p, 1.8f); yield return cs.Hold(1.5f);
            yield return Exit(cs, p.Face); asking = false; News("");
        }

        /// The line on the counter.
        IEnumerator DorsaScene()
        {
            var cs = Cutscene.I; if (cs == null) { Mark("dorsa"); asking = false; yield break; }
            yield return new WaitForSeconds(1.6f); yield return Clear(cs); var p = Meet(cs, "Dorsa", out _, 1.6f); if (p == null) { cs.End(); asking = false; yield break; } var y = You; Mark("dorsa"); var way = Flat(p.Feet - y.Feet).normalized;
            cs.Look(Cutscene.Tone.Warm); y.Feel(Mood.Sad); p.Feel(Mood.Stern); Two(cs, y, p, 1.8f, 38f); Open(cs); yield return cs.Hold(1.2f);
            // you have nothing left to say, so you put down what you have
            var mid = Vector3.Lerp(y.Face, p.Face, 0.5f) + Vector3.down * 0.42f; var line = new GameObject("Line").transform; line.position = mid; Vector3 Bend(float u) => side * ((u - 0.5f) * 0.62f) + way * (Mathf.Sin(u * 7f) * 0.05f) + Vector3.down * (Mathf.Sin(u * Mathf.PI) * 0.07f);
            for (int i = 0; i < 16; i++) { Vector3 a = Bend(i / 16f), b = Bend((i + 1) / 16f); PropKit.Part(line, PrimitiveType.Capsule, (a + b) * 0.5f, new Vector3(0.02f, (b - a).magnitude * 0.62f, 0.02f), Quaternion.FromToRotation(Vector3.up, b - a).eulerAngles, new Color(0.96f, 0.95f, 0.88f), false); }
            y.HoldL = new Vector3(-62f, 0f, 8f); y.HoldR = new Vector3(-62f, 0f, -8f); y.Look(mid); cs.Look(mid + side * 1.35f + Vector3.up * 0.6f - way * 0.3f, mid, 34f); cs.Focus = mid; cs.Lit(null); cs.Blur = 0.8f; yield return cs.Hold(2.2f); framed = null; partner = "Dorsa";
            yield return Talk(cs, L("Dorsa", "You want a fork with...").M(Mood.Stern).C(Cutscene.Cut.Close)); cs.Score("cue_dorsa", 0.65f); p.Feel(Mood.Calm).Look(mid); yield return cs.Hold(2f);
            p.Do(Gest.Reach, 2.4f, mid); yield return Talk(cs, L("Dorsa", "That's anchor-line. Nothing snaps that.").M(Mood.Worried).C(Cutscene.Cut.Close), L("You", "He didn't even hurry.").M(Mood.Sad).C(Cutscene.Cut.Close));
            // the mark across your paws. She holds hers beside it. It's the same mark, only older
            var paw = mid + Vector3.up * 0.12f; p.HoldL = new Vector3(-62f, 0f, 8f); p.HoldR = new Vector3(-62f, 0f, -8f); y.Look(paw); p.Look(paw); cs.Look(paw + side * 0.9f + Vector3.up * 0.75f, paw, 40f, side * -0.03f); cs.Focus = paw; cs.Lit(() => mid + Vector3.up * 0.4f, 0.7f); yield return cs.Hold(3f);
            Close(cs, p, y.Face, 1.25f); yield return cs.Hold(1.7f); y.HoldL = y.HoldR = p.HoldL = p.HoldR = null;
            yield return Talk(cs, L("Dorsa", "...You tried to PULL him?").M(Mood.Worried).C(Cutscene.Cut.Keep), L("You", "It's what I do.").M(Mood.Shy).C(Cutscene.Cut.Close), L("Dorsa", "Nobody pulls him. I've seen a tugboat try. You get ON. Then he has to listen.").M(Mood.Stern).C(Cutscene.Cut.Over));
            y.Feel(Mood.Calm); Close(cs, y, p.Face, 1.2f); yield return cs.Hold(1.5f);
            yield return Talk(cs, L("You", "You rode him.").M(Mood.Calm).C(Cutscene.Cut.Keep)); p.Look(p.Face + side * 4f); p.Feel(Mood.Sad); Close(cs, p, p.Face + side * 4f, 1.1f); yield return cs.Hold(2.2f);
            yield return Talk(cs,
                L("Dorsa", "There was a girl. Fastest thing that ever went round the Great Ring, and about as clever as a bucket.").M(Mood.Sad).C(Cutscene.Cut.Keep),
                L("Dorsa", "One morning the Landlord took her brother's boat. So she went out there and got on.").M(Mood.Sad).C(Cutscene.Cut.Close),
                L("You", "What happened to her?").M(Mood.Worried).C(Cutscene.Cut.Close));
            p.Look(y); yield return Talk(cs, L("Dorsa", "She opened a noodle stall.").M(Mood.Calm).C(Cutscene.Cut.Close)); yield return cs.Hold(1.6f);
            // her sign goes round. This time she means it
            AudioHub.Play(AudioHub.Tick, 0.6f, 0.9f); p.Feel(Mood.Stern).Do(Gest.Hips, 2f); yield return Talk(cs, L("Dorsa", "The rail, by the locks. Don't bring anything that smells of fish.").M(Mood.Stern).To("You").C(Cutscene.Cut.Over));
            y.Do(Gest.LookDown, 1.3f); Two(cs, y, p, 1.6f); yield return cs.Hold(1.4f); yield return Talk(cs, L("Dorsa", "...Bring less of it.").M(Mood.Calm).To("You").C(Cutscene.Cut.Close)); y.Feel(Mood.Proud).Do(Gest.Nod, 1.3f); Close(cs, y, p.Face); yield return cs.Hold(1.1f);
            if (cs.Fade < 0.9f) yield return cs.FadeTo(1f, 0.4f, Cutscene.Night); Destroy(line.gameObject); worldT = 0f; yield return Exit(cs, p.Face); asking = false; News("");
        }

        // ------------------------------------------------------------------ the lessons

        /// You and Dorsa at the rail, and the big friendly ray on the other side of it.
        Puppet AtRail(Cutscene cs, out Puppet y, out Transform ray, out Vector3 rail, out Vector3 sea, bool wet)
        {
            rail = InFathom("rail"); sea = Away(City, rail); moved_ = true; y = Enter(cs, rail + sea * 9f); moved_ = true; side = Vector3.Cross(Vector3.up, sea); Survey(rail, side, 24f); var d = Cast("Dorsa"); y.At(Spot(rail, -sea - side * 0.5f, 0.9f), rail + sea * 9f); d?.At(Spot(rail, -sea + side * 1.4f, 1.5f), rail + sea * 9f).Look(y);
            var at = Outside(City, rail, 5f, 1.6f); object made = Biscuit.Create(at + side * 24f + Vector3.up * 8f, YawAt(at, at - side)); ray = made is Component c && c != null ? c.transform : null; return d;
        }
        static void RayTo(Transform ray, Vector3 p) { if (ray != null && ray.TryGetComponent<Biscuit>(out var b)) b.Glide(p); }
        IEnumerator RayGo(Transform ray, Vector3 a, Vector3 b, float sec) { for (float t = 0f; t < 1f; t += Time.deltaTime / sec) { RayTo(ray, Vector3.Lerp(a, b, Mathf.SmoothStep(0f, 1f, t))); yield return null; } }

        IEnumerator LessonScene(int n)
        {
            var cs = Cutscene.I; if (cs == null) { yield return Played(done => SharkRide.Play("lesson" + n, done)); Mark("ride" + n); asking = false; yield break; }
            if (Villager.Line.Length > 0) yield return new WaitForSeconds(1.4f); yield return Clear(cs); cs.Begin(); yield return cs.FadeTo(1f, 0.4f, Cutscene.Night); var d = AtRail(cs, out var y, out var ray, out var rail, out var sea, false); var at = Outside(City, rail, 5f, 1.6f);
            cs.Look(Cutscene.Tone.Warm); cs.Score("cue_dorsa", 0.4f); Two(cs, y, d ?? y, 2.2f, 40f); y.Look(rail + sea * 12f + Vector3.up * 3f); yield return cs.FadeTo(0f, 0.6f); partner = "Dorsa"; framed = null;
            if (n == 1)
            {
                yield return cs.Hold(1f); if (d != null) { d.Look(rail + sea * 20f + Vector3.up * 6f); d.Do(Gest.Beckon, 1.6f); } AudioHub.Play(AudioHub.Chime, 0.5f, 1.6f); yield return cs.Hold(0.9f);
                // first a shadow over both of you, then a very large smile against the glass
                cs.Look(rail - sea * 4.6f + side * 1.4f + Vector3.up * 1.5f, at + Vector3.up * 1f, 56f); cs.Lit(null); cs.Blur = 0f; y.Do(Gest.Gasp, 1.8f); yield return RayGo(ray, at + side * 22f + Vector3.up * 9f, at + Vector3.up * 0.6f, 3.4f); AudioHub.Play(AudioHub.Plop, 0.8f, 0.6f); yield return cs.Hold(0.8f);
                yield return Talk(cs, L("Dorsa", "This is Biscuit. He isn't a shark. He'd like you to know that.").M(Mood.Calm).C(Cutscene.Cut.Over), L("You", "Hello, Biscuit.").M(Mood.Happy).G(Gest.Wave).C(Cutscene.Cut.Close));
                cs.Look(rail - sea * 1.2f + side * 2.4f + Vector3.up * 1.3f, at + Vector3.up * 0.8f, 50f); cs.Lit(null); for (int i = 0; i < 4; i++) FloatBubble.Make(at + Random.insideUnitSphere * 1.4f, Vector3.up * 1.5f, 0.25f, 4f); RayTo(ray, at + Vector3.up * 1.4f); yield return cs.Hold(0.7f); RayTo(ray, at); yield return cs.Hold(0.9f);
                yield return Talk(cs,
                    L("Dorsa", "Three things. Hold on. Lean where you want to go. When you pass an air-bell, breathe.").M(Mood.Stern).C(Cutscene.Cut.Close),
                    L("You", "And if I let go?").M(Mood.Worried).C(Cutscene.Cut.Close),
                    L("Dorsa", "Then you've had a swim.").M(Mood.Calm).C(Cutscene.Cut.Close));
            }
            else
            {
                RayTo(ray, at); if (d != null) { d.Turn(rail - sea * 6f); d.Look(rail - sea * 6f + Vector3.up); } yield return cs.Hold(1.2f); var kids = Cast("Pip"); kids?.At(Spot(rail, -sea - side * 2f, 2.6f), rail + sea * 9f).Feel(Mood.Excited); if (kids != null) kids.Look(ray != null ? ray.position : at);
                yield return Talk(cs,
                    L("Dorsa", "The Great Ring. Once round the city, as fast as he'll go. I've not been near it for thirty years.").M(Mood.Calm).C(Cutscene.Cut.Over),
                    L("Dorsa", "Pull up on his fin and he has to climb. He can't help it. Nothing with a fin can.").M(Mood.Stern).C(Cutscene.Cut.Close),
                    L("Dorsa", "Turn him on his back and he goes quiet as a baby. Remember that. It's the only polite way to stop one.").M(Mood.Stern).C(Cutscene.Cut.Over),
                    L("You", "Will you be watching?").M(Mood.Happy).C(Cutscene.Cut.Close),
                    L("Dorsa", "No.").M(Mood.Stern).C(Cutscene.Cut.Close));
            }
            y.Feel(Mood.Proud).Do(Gest.Nod, 1.2f); Hero(cs, y, rail + sea * 9f); yield return cs.Hold(1.1f); if (cs.Fade < 0.9f) yield return cs.FadeTo(1f, 0.5f, Cutscene.Night); if (ray != null) Destroy(ray.gameObject); Curtain(cs); cs.Dark(1f); StartCoroutine(Lift(cs));
            yield return Played(done => SharkRide.Play("lesson" + n, done)); cs.Begin(); cs.Dark(1f, Cutscene.Night); if (!won) { yield return RideOver("rail"); yield break; }
            Mark("ride" + n); SaveGame.Save(); if (n == 2) { yield return NotchScene(); yield break; }
            // back at the rail, with weed on your hat
            cs.Begin(); cs.Dark(1f, Cutscene.Night); PlayerController.I.Warp(InFathom("rail") + Vector3.up * 0.1f, 0f); yield return new WaitForSeconds(0.8f); d = AtRail(cs, out y, out ray, out rail, out sea, true); at = Outside(City, rail, 5f, 1.6f); if (ray != null) { ray.position = at; RayTo(ray, at); }
            var weed = PropKit.Part(y.head, PrimitiveType.Capsule, new Vector3(0.16f, 0.62f, 0.12f), new Vector3(0.09f, 0.22f, 0.09f), new Vector3(0f, 0f, 62f), new Color(0.35f, 0.62f, 0.36f)); y.held.Add(weed); y.Feel(Mood.Weary).Do(Gest.Shiver, 1.6f); if (d != null) y.Look(d); partner = "Dorsa"; framed = null; Two(cs, y, d ?? y, 1.9f, 38f); cs.Look(Cutscene.Tone.Warm); yield return cs.FadeTo(0f, 0.6f); yield return cs.Hold(1.6f);
            yield return Talk(cs, L("Dorsa", "You screamed.").M(Mood.Calm).C(Cutscene.Cut.Close), L("You", "That was Biscuit.").M(Mood.Shy).C(Cutscene.Cut.Close)); cs.Look(rail - sea * 1.2f + side * 2.4f + Vector3.up * 1.3f, at + Vector3.up * 0.8f, 50f); cs.Lit(null); yield return cs.Hold(1.4f);
            if (d != null) { d.Look(y); d.Feel(Mood.Happy); Close(cs, d, y.Face, 1.15f); yield return cs.Hold(0.9f); d.Feel(Mood.Stern); } yield return Talk(cs, L("Dorsa", "Your elbows are wrong, and you talk to him too much. Again. The Ring this time.").M(Mood.Stern).C(Cutscene.Cut.Over));
            yield return cs.FadeTo(1f, 0.4f, Cutscene.Night); if (ray != null) Destroy(ray.gameObject); yield return Exit(cs, rail + sea * 9f); asking = false; restT = 5f; News("");
        }
        /// You climbed off half way: you are back where it began, and can try again.
        IEnumerator RideOver(string where)
        {
            var cs = Cutscene.I; var p = InFathom(where); p = OnGround(p - Away(City, p) * 5f); if (cs != null) { cs.Begin(); cs.Dark(1f, Cutscene.Night); } PlayerController.I.Warp(p + Vector3.up * 0.1f, YawAt(p, InFathom(where))); yield return new WaitForSeconds(0.8f); if (cs != null) yield return Exit(cs, InFathom(where) + Vector3.up); asking = false; restT = 4f;
        }

        /// The strap, and why he never came before.
        IEnumerator NotchScene()
        {
            var cs = Cutscene.I; if (cs == null) { Mark("notch"); asking = false; yield break; }
            if (!cs.Blocking) { if (Villager.Line.Length > 0) yield return new WaitForSeconds(1.4f); yield return Clear(cs); } cs.Begin(); if (cs.Fade < 0.9f) yield return cs.FadeTo(1f, 0.4f, Cutscene.Night); PlayerController.I.Warp(InFathom("rail") + Vector3.up * 0.1f, 0f); yield return new WaitForSeconds(0.8f);
            var d = AtRail(cs, out var y, out var ray, out var rail, out var sea, true); Mark("notch"); var at = Outside(City, rail, 5f, 1.4f); if (ray != null) { ray.position = at; RayTo(ray, at); ray.rotation = Quaternion.Euler(0f, 0f, 180f); } cs.Look(Cutscene.Tone.Warm); y.Feel(Mood.Excited); partner = "Dorsa"; framed = null;
            var pip = Cast("Pip"); var dot = Cast("Dot"); pip?.At(Spot(rail, -sea - side * 2f, 2.4f), rail + sea * 9f).Feel(Mood.Excited); dot?.At(Spot(rail, -sea - side * 2.6f, 3f), rail + sea * 9f).Feel(Mood.Excited); if (d != null) { d.At(d.Feet, rail - sea * 7f); d.Look(rail - sea * 7f + Vector3.up); }
            cs.Look(rail - sea * 5.4f + side * 1.6f + Vector3.up * 1.5f, rail + sea * 3f + Vector3.up * 1.1f, 52f); cs.Lit(null); cs.Blur = 0.1f; yield return cs.FadeTo(0f, 0.6f); if (pip != null) { pip.Hop(0.4f); pip.Do(Gest.ArmsUp, 2f); dot?.Hop(0.35f); Cutscene.Sfx("sfx_cheer", 0.4f, 1.2f); } yield return cs.Hold(1.8f);
            yield return Talk(cs, L("You", "Were you watching?").M(Mood.Excited).C(Cutscene.Cut.Close), L("Dorsa", "No.").M(Mood.Stern).C(Cutscene.Cut.Close)); yield return cs.Hold(0.7f); yield return Talk(cs, L("Dorsa", "You were late into the fourth bend.").M(Mood.Calm).C(Cutscene.Cut.Close));
            // she has had it under her apron the whole time
            y.Do(Gest.Laugh, 1.4f); Two(cs, y, d ?? y, 1.7f); yield return cs.Hold(1.3f); cs.Score("cue_dorsa", 0.7f); var strap = new GameObject("Strap").transform; for (int i = 0; i < 9; i++) { float a = (i - 4) * 0.36f; PropKit.Part(strap, PrimitiveType.Capsule, new Vector3(Mathf.Sin(a) * 0.24f, -Mathf.Cos(a) * 0.17f + 0.1f, 0f), new Vector3(0.075f, 0.055f, 0.03f), new Vector3(0f, 0f, 90f + a * Mathf.Rad2Deg), new Color(0.62f, 0.36f, 0.24f)); } PropKit.Part(strap, PrimitiveType.Cube, new Vector3(0f, -0.08f, 0.03f), new Vector3(0.12f, 0.11f, 0.03f), Vector3.zero, new Color(0.9f, 0.7f, 0.34f));
            if (d != null) { d.Turn(y.Feet); d.Look(y); y.Turn(d.Feet); strap.position = d.Face + d.Front * 0.5f + Vector3.down * 0.3f; Carried.Give(strap, d); } yield return cs.Hold(0.4f);
            yield return Talk(cs, L("Dorsa", "Here. The strap. The rest of it really is a chair by now.").M(Mood.Calm).C(Cutscene.Cut.Over)); Carried.Give(strap, y); y.Look(strap); yield return cs.Hold(1.6f);
            yield return Talk(cs, L("Dorsa", "He's got a notch in his top fin. Your paw fits in it. That's where I held on.").M(Mood.Sad).C(Cutscene.Cut.Close)); y.Feel(Mood.Calm).Look(d); Close(cs, y, d != null ? d.Face : rail, 1.2f); yield return cs.Hold(2f);      // I, she said. Not a girl
            if (d != null) d.Look(rail + sea * 20f + Vector3.up * 12f);
            yield return Talk(cs,
                L("Dorsa", "All the way up. I could see the light. It was green. I'd have been the first in a hundred years to see the top.").M(Mood.Sad).C(Cutscene.Cut.Close),
                L("Dorsa", "And I got frightened, and I let go.").M(Mood.Sad).G(Gest.LookDown).C(Cutscene.Cut.Keep)); yield return cs.Hold(1.9f);
            if (d != null) d.Look(y); yield return Talk(cs, L("Dorsa", "Don't let go.").M(Mood.Stern).To("You").C(Cutscene.Cut.Close)); y.Do(Gest.Nod, 1.5f); Close(cs, y, d != null ? d.Face : rail, 1.2f); yield return cs.Hold(1.6f);
            yield return Talk(cs, L("Dorsa", "Now. Riding's no use if he doesn't come. Thirty years he never bothered with Under. What did you have down there that he wanted?").M(Mood.Stern).To("You").C(Cutscene.Cut.Over));
            Destroy(strap.gameObject); var bit = LampThing(1f, true, out var li); li.intensity = 0.8f; bit.position = y.Face + y.Front * 0.5f + Vector3.down * 0.4f; Carried.Give(bit, y); y.Look(bit); y.Feel(Mood.Worried); cs.Score(null); Cutscene.Sfx("sfx_hum", 0.6f); Medium(cs, y, bit.position + y.Front); yield return cs.Hold(1.8f);
            if (d != null) { d.Look(bit); d.Feel(Mood.Worried); } yield return Talk(cs, L("You", "Lamps. They came from here.").M(Mood.Calm).C(Cutscene.Cut.Close), L("Dorsa", "That's one of Ori's. The boy in the Lamp Tower. Take it to him. And go easy. He's very proud of them.").M(Mood.Calm).To("You").C(Cutscene.Cut.Over));
            yield return cs.FadeTo(1f, 0.5f, Cutscene.Night); Destroy(bit.gameObject); if (ray != null) Destroy(ray.gameObject); worldT = 0f; yield return Exit(cs, InFathom("tower") + Vector3.up * 8f); asking = false; News("");
        }

        // ------------------------------------------------------------------ Ori

        IEnumerator Sparks(Puppet p, float seconds, float often) { for (float t = 0f; t < seconds && p != null; t += Time.deltaTime) { if (Random.value < Time.deltaTime * often) { FxLibrary.Sparkle(p.Face + Random.insideUnitSphere * 0.5f, 0.25f); Cutscene.Sfx("sfx_spark", 0.3f, Random.Range(0.9f, 1.3f)); } yield return null; } }

        IEnumerator OriScene()
        {
            var cs = Cutscene.I; if (cs == null) { Mark("ori"); asking = false; yield break; }
            yield return new WaitForSeconds(1.8f); yield return Clear(cs); var o = Meet(cs, "Ori", out _, 1.8f); if (o == null) { cs.End(); asking = false; yield break; } var y = You; Mark("ori");
            cs.Score("cue_ori", 0.6f); cs.Look(Cutscene.Tone.Warm); Two(cs, y, o, 2f, 38f); Open(cs); o.Feel(Mood.Excited); StartCoroutine(Sparks(o, 9f, 1.4f)); yield return cs.Hold(0.9f); framed = null; partner = "Ori";
            yield return Talk(cs,
                L("You", "Are you Ori? I've come from Under.").M(Mood.Calm).C(Cutscene.Cut.Over),
                L("Ori", "From UNDER? You got them? Did they all come on? All forty?").M(Mood.Excited).C(Cutscene.Cut.Close));
            y.Feel(Mood.Worried); Close(cs, y, o.Face, 1.1f); yield return cs.Hold(1f);
            yield return Talk(cs, L("Ori", "One after another, right? I did that on purpose! I thought, if it's one after another, then everybody gets to go \"ooh\" forty times!").M(Mood.Excited).G(Gest.ArmsUp).C(Cutscene.Cut.Keep));
            Close(cs, o, y.Face); yield return Talk(cs, L("Ori", "And there's a boy down there, isn't there? Did he pull the switch? I made it low so he could reach!").M(Mood.Happy).C(Cutscene.Cut.Keep));
            // you could say something here. You can't think what
            cs.Score(null); y.Feel(Mood.Sad).Do(Gest.None); y.Look(y.Face + y.Front * 0.8f + Vector3.down); Close(cs, y, o.Face, 1.25f); yield return cs.Hold(2.6f);
            var bit = LampThing(1f, true, out var li); li.intensity = 0.8f; bit.position = y.Face + y.Front * 0.45f + Vector3.down * 0.55f; Carried.Give(bit, y); o.Look(bit); Cutscene.Sfx("sfx_hum", 0.45f); Two(cs, y, o, 1.6f); yield return cs.Hold(1.7f);
            yield return Talk(cs, L("Ori", "Oh. You dropped one. That's all right, I drop them all the t...").M(Mood.Happy).C(Cutscene.Cut.Close)); o.Feel(Mood.Worried); Carried.Give(bit, o); yield return cs.Hold(0.8f);
            // his fingers go along the marks. One, two, three, four. They don't reach
            o.Look(bit); var bp = o.Face + o.Front * 0.6f + Vector3.down * 0.4f; cs.Look(bp + side * 0.95f - o.Front * -0.5f + Vector3.up * 0.35f, bp, 34f); cs.Focus = bp; cs.Lit(null); cs.Blur = 0.8f; for (int i = 0; i < 4; i++) { AudioHub.Play(AudioHub.Tick, 0.4f, 0.9f - i * 0.05f); yield return cs.Hold(0.55f); } yield return cs.Hold(0.9f);
            Close(cs, o, y.Face, 1.2f); yield return cs.Hold(1.3f); yield return Talk(cs,
                L("Ori", "...These are teeth.").M(Mood.Worried).C(Cutscene.Cut.Keep),
                L("You", "It was the Landlord. The night we switched them on.").M(Mood.Sad).C(Cutscene.Cut.Close),
                L("Ori", "Is everybody...").M(Mood.Worried).C(Cutscene.Cut.Close),
                L("You", "Everybody's here. The village isn't.").M(Mood.Sad).C(Cutscene.Cut.Close));
            o.Feel(Mood.Sad).Look(bit); Close(cs, o, y.Face, 1.3f); yield return cs.Hold(2.8f); cs.Score("cue_ori", 0.3f);
            yield return Talk(cs,
                L("Ori", "I tested them for water. I tested them for sand. I threw one down the stairs.").M(Mood.Sad).To("You").C(Cutscene.Cut.Keep),
                L("Ori", "Why would he want a LAMP? They're not even warm.").M(Mood.Sad).To("You").C(Cutscene.Cut.Close),
                L("You", "He didn't look at them. It was more like he was listening.").M(Mood.Calm).C(Cutscene.Cut.Over));
            o.Look(bit); Close(cs, o, bit.position, 1.15f); Cutscene.Sfx("sfx_hum", 0.7f); yield return cs.Hold(1.7f); o.Feel(Mood.Worried); StartCoroutine(Sparks(o, 4f, 3f));
            yield return Talk(cs, L("Ori", "The little dogfish outside are sharks too. Sort of. If we hold it up to the glass, they'll show us what he liked.").M(Mood.Calm).To("You").C(Cutscene.Cut.Over),
                L("Ori", "You carry it. My hands keep going off.").M(Mood.Shy).To("You").C(Cutscene.Cut.Close));
            Carried.Give(bit, y); y.Feel(Mood.Calm).Do(Gest.Nod, 1.3f); Two(cs, y, o, 1.7f); yield return cs.Hold(1.2f); if (cs.Fade < 0.9f) yield return cs.FadeTo(1f, 0.45f, Cutscene.Night); Destroy(bit.gameObject); worldT = 0f; yield return Exit(cs, o.Face); asking = false; News("");
        }

        /// The lamp against the glass: once it is funny, once it is strange, and once it is not funny at all.
        IEnumerator HumScene(int n)
        {
            var cs = Cutscene.I; if (cs == null) { Mark("hum" + n); asking = false; yield break; }
            yield return Clear(cs); var g = InFathom("glass" + n); var sea = Away(City, g); var pc = PlayerController.I; var y = Enter(cs, g + sea * 8f); moved_ = false; side = Vector3.Cross(Vector3.up, sea); Survey(g, side, 20f); if (Spoiled(g + Vector3.up, g + side * 4f + Vector3.up * 1.2f) > Spoiled(g + Vector3.up, g - side * 4f + Vector3.up * 1.2f)) side = -side;
            var o = Cast("Ori"); y.At(g, g + sea * 8f); moved_ = true; cs.Dark(1f, Cutscene.Night); StartCoroutine(cs.FadeTo(0f, 0.5f)); o?.At(Spot(g, -side - sea * 0.2f, 1.25f), g + sea * 8f).Feel(Mood.Calm); var bit = LampThing(1f, true, out _); bit.position = y.Face + sea * 0.6f; var hold = Carried.Give(bit, y); hold.off = new Vector3(0f, -0.12f, 0.66f); y.HoldL = new Vector3(-88f, 0f, 12f); y.HoldR = new Vector3(-88f, 0f, -12f);
            var at = Outside(City, g, 2.6f, 1.35f); var gaze = y.Face + sea * 0.6f; var s = Shoal.Make(true, n == 1 ? 1 : n == 2 ? 9 : 14, at + sea * 22f + side * 6f + Vector3.up * 5f, at, gaze, n == 1 ? 0.8f : n == 2 ? 2.6f : 3.6f, 1.6f); Mark("hum" + n); partner = "Ori"; framed = null; y.Look(at); o?.Look(at);
            cs.Look(n == 3 ? Cutscene.Tone.Cold : Cutscene.Tone.Warm); Cutscene.Sfx("sfx_hum", 0.6f); cs.Look(g - sea * 3.4f + side * 2.6f + Vector3.up * 1.7f, at + Vector3.up * 0.1f, 48f); cs.Lit(() => bit != null ? bit.position : g, 0.7f, new Color(0.75f, 0.92f, 1f)); cs.Blur = 0.1f; yield return cs.Hold(2.6f);
            void Lower() { hold.off = new Vector3(0f, -0.52f, 0.56f); y.HoldL = new Vector3(-60f, 0f, 12f); y.HoldR = new Vector3(-60f, 0f, -12f); }      // while they talk, the lamp is not before anybody's face
            if (n == 1)
            {
                // it cannot stop in time
                s.centre = at - sea * 2.1f; yield return cs.Hold(0.7f); AudioHub.Play(AudioHub.Plop, 0.8f, 1.5f); s.centre = at - sea * 1.2f; y.Do(Gest.Gasp, 0.9f); yield return cs.Hold(1.1f); s.centre = at - sea * 2f; cs.Look(g + sea * 0.2f + side * 1.9f + Vector3.up * 1.3f, at - sea * 1.2f, 44f); yield return cs.Hold(0.8f); AudioHub.Play(AudioHub.Plop, 0.8f, 1.6f); yield return cs.Hold(0.8f);
                Lower(); if (o != null) { yield return Talk(cs, L("Ori", "He bumped his nose! Twice! Look at his FACE!").M(Mood.Excited).To("You").C(Cutscene.Cut.Over)); s.More(3, at + sea * 18f - side * 5f); s.wide = 1.5f; yield return cs.Hold(1.6f); yield return Talk(cs, L("Ori", "They LIKE it. See? They're only saying hello!").M(Mood.Happy).To("You").C(Cutscene.Cut.Close)); }
                y.Feel(Mood.Happy).Do(Gest.Laugh, 1.4f); Close(cs, y, at); yield return cs.Hold(1.3f); if (o != null) yield return Talk(cs, L("Ori", "Come on! There's a better bit of glass further round!").M(Mood.Excited).G(Gest.Beckon).To("You").C(Cutscene.Cut.Two));
            }
            else if (n == 2)
            {
                Lower(); if (o != null) yield return Talk(cs, L("Ori", "Nine! It's the light, it has to be. Watch, I'll switch it off, and off they'll go.").M(Mood.Happy).To("You").C(Cutscene.Cut.Over));
                o?.Do(Gest.Reach, 1.2f, bit.position); yield return cs.Hold(0.5f); Cutscene.Sfx("sfx_lampoff", 0.8f, 1f, AudioHub.Tick); Shine(bit, false); cs.Look(Cutscene.Tone.Cold); cs.Lit(null); cs.Look(g - sea * 2.6f + side * 0.9f + Vector3.up * 1.6f, at + Vector3.up * 0.2f, 50f); yield return cs.Hold(2.4f);
                // off they don't go
                s.centre = at - sea * 1.3f; s.wide = 2f; yield return cs.Hold(2.2f); if (o != null) { o.Feel(Mood.Worried); Close(cs, o, at); yield return cs.Hold(1.1f); }
                yield return Talk(cs, L("Ori", "But it's off.").M(Mood.Worried).To("You").C(Cutscene.Cut.Close), L("You", "It's still humming.").M(Mood.Calm).To("Ori").C(Cutscene.Cut.Close), L("Ori", "That's only the current. You can't switch that off, that's just... in there.").M(Mood.Worried).To("You").C(Cutscene.Cut.Close)); y.Look(bit); Cutscene.Sfx("sfx_hum", 0.6f); Close(cs, y, at, 1.15f); yield return cs.Hold(1.8f);
            }
            else
            {
                Shine(bit, false); var rag = PropKit.Part(bit, PrimitiveType.Sphere, new Vector3(0f, 0.06f, 0f), new Vector3(0.46f, 0.52f, 0.46f), Vector3.zero, new Color(0.62f, 0.5f, 0.62f)); s.More(18, at + sea * 26f + Vector3.up * 8f);
                Lower(); if (o != null) yield return Talk(cs, L("Ori", "It's off. It's got my jumper over it. They can't see a thing.").M(Mood.Worried).G(Gest.Secret).To("You").C(Cutscene.Cut.Over));
                // thirty of them, and every one has the same face
                cs.Look(at + sea * 7f + side * 2f + Vector3.up * 1.4f, gaze, 48f, sea * -0.25f); cs.Free = true; cs.Lit(null); cs.Blur = 0f; yield return cs.Hold(3.2f); cs.Free = false; cs.Look(g - sea * 3f + side * 1.6f + Vector3.up * 1.6f, at + Vector3.up * 0.2f, 52f); yield return cs.Hold(1.6f);
                s.Turn(at + sea * 40f + side * 30f + Vector3.down * 6f); yield return cs.Hold(1.6f); s.Leave(-side + Vector3.up * 0.3f - sea * 0.05f); s = null; AudioHub.Play(AudioHub.Whoosh, 0.5f, 0.6f); yield return cs.Hold(1.6f); y.Feel(Mood.Worried); Close(cs, y, at, 1.15f); yield return cs.Hold(1f);
                yield return Talk(cs, L("You", "They did that at home. Right before.").M(Mood.Worried).To("Ori").C(Cutscene.Cut.Keep), L("Ori", "Before what?").M(Mood.Worried).To("You").C(Cutscene.Cut.Close)); SaveGame.Save(); yield return Knock(cs, g, sea, y, o, bit); yield break;
            }
            if (cs.Fade < 0.9f) yield return cs.FadeTo(1f, 0.45f, Cutscene.Night); if (s != null) s.Leave(sea); Destroy(bit.gameObject); worldT = 0f; yield return Exit(cs, at); asking = false; restT = 5f; News("");
        }

        /// Loaded just before it.
        IEnumerator TruthScene()
        {
            var cs = Cutscene.I; if (cs == null) { Mark("truth"); asking = false; yield break; }
            yield return Clear(cs); var g = InFathom("glass3"); var sea = Away(City, g); yield return Travel(cs, g, YawAt(Vector3.zero, sea)); var y = Enter(cs, g + sea * 8f); moved_ = true; side = Vector3.Cross(Vector3.up, sea); Survey(g, side, 20f); y.At(g, g + sea * 8f); var o = Cast("Ori"); o?.At(Spot(g, -side - sea * 0.2f, 1.25f), g + sea * 8f).Feel(Mood.Worried);
            var bit = LampThing(1f, true, out _); Shine(bit, false); bit.position = y.Face + sea * 0.6f; Carried.Give(bit, y); partner = "Ori"; framed = null; Two(cs, y, o ?? y, 1.8f); yield return cs.FadeTo(0f, 0.6f); yield return Knock(cs, g, sea, y, o, bit);
        }

        IEnumerator Knock(Cutscene cs, Vector3 g, Vector3 sea, Puppet y, Puppet o, Transform bit)
        {
            var at = Outside(City, g, 5f, 4f); cs.Score(null); cs.Look(Cutscene.Tone.Cold); if (o != null) { o.Look(bit); Close(cs, o, y.Face, 1.15f); yield return cs.Hold(1.4f); }
            yield return Talk(cs, L("Ori", "It isn't the light. It's the hum. They can FEEL it.").M(Mood.Worried).To("You").C(Cutscene.Cut.Close)); o?.Look(o.Face + o.Front); yield return cs.Hold(1.2f);
            yield return Talk(cs, L("Ori", "I rang a dinner bell. I packed it in straw and I put a bow on it. And I sent it to their TABLE.").M(Mood.Sad).To("You").C(Cutscene.Cut.Keep)); y.Feel(Mood.Sad); Two(cs, y, o ?? y, 1.6f); y.Do(Gest.Reach, 1.5f, o != null ? o.Face + Vector3.down * 0.3f : g); yield return cs.Hold(1.7f);
            // and behind the two of you
            var town = InFathom("square") + Vector3.up * 8f; yield return Talk(cs, L("You", "Ori. How many lamps are there in Fathom?").M(Mood.Worried).To("Ori").C(Cutscene.Cut.Close)); y.Turn(town); y.Look(town); o?.Turn(town); o?.Look(town); cs.Look(g + sea * 1.6f + Vector3.up * 1.5f, town, 46f); cs.Move(g - sea * 1.8f + Vector3.up * 3.6f, InFathom("tower") + Vector3.up * 8f, 60f, 4f); cs.Lit(null); cs.Blur = 0f; Cutscene.Sfx("sfx_hum", 0.9f, 0.7f); yield return cs.Hold(4f);
            yield return Talk(cs, L("Ori", "...Nine thousand.").M(Mood.Sad).To("You").C(Cutscene.Cut.Close)); yield return cs.Hold(0.8f);
            // the first knock
            var k = Him(at + sea * 30f + Vector3.up * 6f, g, true); cs.Look(g - sea * 4.2f + side * 1.2f + Vector3.up * 1.2f, at, 56f); cs.Hand = 0.2f; yield return Swim(k, at + sea * 30f + Vector3.up * 7f, at + sea * 9f + Vector3.up * 2f, at - sea * 1.2f, 1.25f); AudioHub.Play(AudioHub.Thud, 1f, 0.4f); Cutscene.Sfx("sfx_crack", 1f, 1f, AudioHub.Snap); PlayerController.Shake(1f); cs.Jolt(1f); CityLights.I?.Crack(0.45f); y.Do(Gest.Cover, 1.6f); o?.Do(Gest.Cover, 2f); yield return cs.Hold(1.6f);
            if (k != null) { k.Stare(y.Face); k.Glide(at + sea * 3f + side * 5f); } yield return cs.Hold(1.6f); yield return Swim(k, at + sea * 3f + side * 5f, at + sea * 12f + side * 22f, at + sea * 60f + side * 40f + Vector3.up * 5f, 3.4f); NoShark(); Mark("truth"); SaveGame.Save();
            // everybody in the city has put down whatever they were holding
            var sq = InFathom("square"); cs.Look(sq + new Vector3(7f, 1.6f, 7f), sq + Vector3.up * 1.4f, 52f); cs.Lit(null); foreach (var n in new[] { "Quill", "Tank", "Pip", "Dot", "Coral", "Madam Sepia", "Sepia", "Marina" }) { var p = Cast(n); if (p != null) p.Feel(Mood.Worried).Look(at); } yield return cs.Hold(2.4f);
            var tank = Cast("Tank"); if (tank != null) { Close(cs, tank, at); yield return cs.Hold(0.8f); yield return cs.Say(L("Tank", "That was the pipes. Somebody say it was the pipes.")); }
            var d = Cast("Dorsa"); if (d != null) { d.At(Spot(g, -sea + side, 1.9f), y.Feet); d.Feel(Mood.Stern); } y.At(g, g - sea * 4f); o?.At(Spot(g, -side - sea * 0.3f, 1.3f), g - sea * 2f); partner = "Ori"; framed = null; foreach (var p in Puppet.All) if (p != d) p.Look(d ?? y); d?.Look(y);
            yield return Talk(cs, L("Dorsa", "That's him. He's found the glass. He'll knock till it opens.").M(Mood.Stern).To("You"), L("Ori", "It's my hum he hears. All nine thousand of it.").M(Mood.Sad).To("Dorsa").C(Cutscene.Cut.Close)); yield return cs.Hold(0.7f);
            if (o != null) { o.Feel(Mood.Excited).Do(Gest.Gasp, 1.2f); StartCoroutine(Sparks(o, 5f, 5f)); }
            yield return Talk(cs,
                L("Ori", "So we stop. We turn everything off! Every lamp in Fathom! And then we switch on ONE. Out there. And he'd come to that one.").M(Mood.Excited).G(Gest.ArmsUp).To("Dorsa").C(Cutscene.Cut.Close),
                L("Dorsa", "On whose back?").M(Mood.Stern).To("Ori").C(Cutscene.Cut.Close));
            // nobody says it
            if (o != null) { o.Look(y); d?.Look(y); Two(cs, o, d ?? y, 1.6f); yield return cs.Hold(1.8f); } y.Feel(Mood.Worried); y.Look(y.Face + y.Front * 0.6f + Vector3.down); Close(cs, y, d != null ? d.Face : g, 1.2f); yield return cs.Hold(1.9f); y.Look(d ?? o); y.Feel(Mood.Stern).Do(Gest.Nod, 1.4f); yield return cs.Hold(1.5f);
            yield return Talk(cs, L("Ori", "They'll never do it, though. It's never been dark here. Not once.").M(Mood.Worried).To("You").C(Cutscene.Cut.Close), L("Dorsa", "Start with Madam Sepia. Whatever she does, the whole street does it by Tuesday.").M(Mood.Calm).To("You").C(Cutscene.Cut.Over));
            yield return cs.FadeTo(1f, 0.5f, Cutscene.Night); Destroy(bit.gameObject); PlayerController.I.Warp(g - sea * 1.5f + Vector3.up * 0.1f, YawAt(g, InFathom("cafe"))); worldT = 0f; yield return Exit(cs, InFathom("cafe") + Vector3.up * 3f); asking = false; News("");
        }

        // ------------------------------------------------------------------ nine thousand lamps

        IEnumerator DarkScene()
        {
            var cs = Cutscene.I; if (cs == null) { Mark("dark"); asking = false; yield break; }
            if (Villager.Line.Length > 0) yield return new WaitForSeconds(1.6f); yield return Clear(cs); cs.Begin(); yield return cs.FadeTo(1f, 0.45f, Cutscene.Night); var c = InFathom("cafe"); var sq = InFathom("square"); var way = Flat(sq - c); way = way.sqrMagnitude > 1f ? way.normalized : Vector3.forward; var y = Enter(cs, c); moved_ = true; side = Vector3.Cross(Vector3.up, way); Survey(c, side, 26f);
            Puppet Stand(string n, float ahead, float across, Mood md) { var p = Cast(n); if (p == null) return null; p.At(Spot(c + way * 1.5f, way * ahead + side * across, Mathf.Max(0.3f, new Vector2(ahead, across).magnitude)), c); p.Feel(md); return p; }
            y.At(OnGround(c + way * 3.4f), c); var sepia = Cast("Madam Sepia") ?? Cast("Sepia"); string S = sepia != null ? sepia.who : "Madam Sepia"; sepia?.At(OnGround(c + way * 1.3f), y.Feet).Feel(Mood.Proud);
            var ori = Stand("Ori", 1.6f, 1.6f, Mood.Worried); var tank = Stand("Tank", 0.8f, -2.4f, Mood.Worried); var quill = Stand("Quill", 2.6f, -3f, Mood.Worried); var dorsa = Stand("Dorsa", 3.6f, 1.7f, Mood.Stern); var pip = Stand("Pip", 3.4f, -1.6f, Mood.Worried); var dot = Stand("Dot", 4.1f, -1.2f, Mood.Worried); var m = Stand("Marina", 4.4f, 0.6f, Mood.Worried); var f = Stand("Finn", 4.8f, 1.4f, Mood.Worried); var bosun = Stand("Bosun", 5f, -2.4f, Mood.Stern); Stand("Otto", 5.2f, 2.4f, Mood.Worried); Stand("Coral", 1f, 3f, Mood.Worried);
            foreach (var p in Puppet.All) if (p != sepia) p.Look(sepia ?? y); sepia?.Look(y); cs.Look(Cutscene.Tone.Warm); var hub = c + way * 3f + Vector3.up; Crane(cs, hub, way + side * 0.5f, 8.5f, 1f, 2.4f, 4f, 50f, 10f); yield return cs.FadeTo(0f, 0.6f); yield return cs.Hold(2f); partner = S; framed = null;
            yield return Talk(cs, L("You", "We need you to turn your lamps off. All of them.").M(Mood.Worried).To(S).C(Cutscene.Cut.Over), L(S, "Off? My dear, this café has been lit since before there were tables.").M(Mood.Proud).To("You").C(Cutscene.Cut.Close), L(S, "People would think we were... an alley.").M(Mood.Stern).To("You").C(Cutscene.Cut.Close));
            // knock
            AudioHub.Play(AudioHub.Thud, 1f, 0.38f); Cutscene.Sfx("sfx_crack", 0.7f, 1f, AudioHub.Snap); CityLights.I?.Crack(0.6f); PlayerController.Shake(0.7f); cs.Jolt(0.6f); foreach (var p in Puppet.All) p.Do(Gest.Gasp, 1f); Crane(cs, hub, way - side * 0.4f, 6f, 1.2f, 1.6f, 3f, 50f, 6f); yield return cs.Hold(1.8f);
            if (ori != null)
            {
                foreach (var p in Puppet.All) if (p != ori) p.Look(ori); ori.Look(sepia ?? y); Close(cs, ori, c, 1.05f); yield return cs.Hold(0.8f); partner = S;
                yield return Talk(cs, L("Ori", "They're mine. The lamps. They hum, and he can hear it. It's my fault about Under. It's my fault he's here.").M(Mood.Sad).To(S).C(Cutscene.Cut.Close), L("Ori", "I'll build you new ones. Quiet ones. I'll do it every night till they're done. But please. Now.").M(Mood.Worried).To(S).C(Cutscene.Cut.Keep));
            }
            // nobody moves. It has never been dark here
            cs.Score("cue_dark", 0.75f); Crane(cs, hub, way + side, 7f, 1.3f, 1.3f, 4f, 48f, 8f); foreach (var p in Puppet.All) if (p != y) p.Look(p.Feet + p.Front * 2f); yield return cs.Hold(2.4f);
            var lamps = new List<Transform>(); Transform Lamp(Puppet p, float across) { if (p == null) return null; var l = LampThing(1.1f, false, out var li); li.range = 4f; l.position = OnGround(p.Feet + p.Front * 0.75f + side * across) + Vector3.up * 0.26f; lamps.Add(l); return l; } IEnumerator Click(Puppet p, Transform l) { if (l == null) yield break; p.Look(l); p.Do(Gest.Reach, 1.1f, l.position); yield return cs.Hold(0.55f); Cutscene.Sfx("sfx_lampoff", 0.9f, 1f, AudioHub.Tick); Shine(l, false); yield return cs.Hold(0.5f); }
            if (tank != null)
            {
                var l = Lamp(tank, 0.2f); foreach (var p in Puppet.All) if (p != tank) p.Look(tank); tank.Feel(Mood.Worried).Do(Gest.Shiver, 3f); Medium(cs, tank, y.Face); yield return cs.Hold(1.5f);
                yield return Talk(cs, L("Tank", "I'm scared of the dark. I should say that first.").M(Mood.Worried).To("Ori").C(Cutscene.Cut.Close)); yield return Click(tank, l); Close(cs, tank, y.Face); yield return cs.Hold(1.1f);
                yield return Talk(cs, L("Tank", "...Oh. You can't see any of the things you're scared of.").M(Mood.Calm).To("Ori").C(Cutscene.Cut.Close));
            }
            if (dorsa != null) { var l = Lamp(dorsa, -0.2f); foreach (var p in Puppet.All) if (p != dorsa) p.Look(dorsa); Medium(cs, dorsa, c); yield return Click(dorsa, l); yield return Talk(cs, L("Dorsa", "Closed.").M(Mood.Calm).To("Ori").C(Cutscene.Cut.Close)); }
            if (quill != null) { quill.Feel(Mood.Excited); yield return Talk(cs, L("Quill", "Lights out in Fathom! Read all about it! ...I'm on TIME. I've never been on time!").M(Mood.Excited).G(Gest.ArmsUp).To("Dorsa").C(Cutscene.Cut.Close)); }
            if (sepia != null)
            {
                var l = Lamp(sepia, 0.1f); foreach (var p in Puppet.All) if (p != sepia) p.Look(sepia); sepia.Feel(Mood.Worried); Close(cs, sepia, y.Face, 1.05f); yield return cs.Hold(1.7f); sepia.Do(Gest.Sigh, 1.4f); yield return cs.Hold(0.9f);
                yield return Talk(cs, L(S, "Well. I'm told I look very well in black.").M(Mood.Proud).To("You").C(Cutscene.Cut.Close)); yield return Click(sepia, l);
            }
            yield return Blackout(cs, c, sq); foreach (var l in lamps) if (l != null) Destroy(l.gameObject); yield return OneLamp(cs, c, sq, y, ori, dorsa, tank, pip, dot, m, f, bosun);
        }

        /// The big picture of the whole story: window after window, street after street.
        IEnumerator Blackout(Cutscene cs, Vector3 c, Vector3 sq)
        {
            var hill = InFathom("tower"); var up = Vector3.up; var o = Dir3(City.outward); var r = Vector3.Cross(up, -o); const float Long = 19f; cs.Lit(null); cs.Blur = 0f; cs.Hand = 0.08f; cs.Look(Cutscene.Tone.None); bool off = false; float tick = 0f; Vector3 mid = City.Centre3;
            for (float t = 0f; t < Long && !cs.Skipping; t += Time.deltaTime)
            {
                float k = t / Long; if (!off && t > 2.2f) { off = true; CityLights.I?.Out(13f); }
                if (off && t < 15f && (tick -= Time.deltaTime) < 0f) { tick = Mathf.Lerp(0.7f, 0.12f, Mathf.InverseLerp(2f, 11f, t)); Cutscene.Sfx("sfx_lampoff", Mathf.Lerp(0.7f, 0.2f, k), Random.Range(0.8f, 1.2f), AudioHub.Tick); }
                if (k < 0.3f) { float e = Mathf.SmoothStep(0f, 1f, k / 0.3f); cs.Drive(Vector3.Lerp(sq + o * 9f + r * 5f + up * 2f, sq + o * 15f + r * 7f + up * 8f, e), Vector3.Lerp(c + up * 4f, hill + up * 8f, e), 56f); }          // a street
                else if (k < 0.84f) { float e = Mathf.SmoothStep(0f, 1f, (k - 0.3f) / 0.54f); cs.Drive(mid + o * Mathf.Lerp(92f, 112f, e) + r * Mathf.Lerp(-34f, 24f, e) + up * Mathf.Lerp(40f, 47f, e), Vector3.Lerp(mid + up * 6f, hill + up * 14f, e), 60f); }      // the whole city
                else { float e = Mathf.SmoothStep(0f, 1f, (k - 0.84f) / 0.16f); var top = hill + up * 44f; cs.Drive(top + o * Mathf.Lerp(40f, 30f, e) + up * 5f, top, 46f); }                       // and last of all the tower
                yield return null;
            }
            if (!off || cs.Skipping) CityLights.I?.Out(0.1f); Mark("dark"); cityDark = 1f; cityWas = CityLights.I; SaveGame.Save(); if (cs.Fade < 0.9f) yield return cs.FadeTo(1f, 0.8f, Color.black);
        }

        IEnumerator OneLamp(Cutscene cs, Vector3 c, Vector3 sq, Puppet y, Puppet ori, Puppet dorsa, Puppet tank, Puppet pip, Puppet dot, Puppet m, Puppet f, Puppet bosun)
        {
            // black. You only hear them
            cs.Score(null); cs.Look(c + Vector3.up * 30f, c + Vector3.up * 40f, 40f); yield return cs.Hold(2f); framed = null;
            if (dot != null && pip != null) { yield return cs.Say(L("Dot", "Pip? Is that your hand?"), L("Pip", "No.")); yield return cs.Hold(0.9f); yield return cs.Say(L("Dot", "...Whose is it?")); if (tank != null) yield return cs.Say(L("Tank", "Sorry.")); }
            yield return cs.Hold(1f); cs.Score("cue_hum", 0.4f); yield return cs.Hold(4.2f);                 // somebody hums. It's Marina's tea song, and then it isn't only Marina
            var way = Flat(sq - c); way = way.sqrMagnitude > 1f ? way.normalized : Vector3.forward; var mid = OnGround(c + way * 4f); y.At(mid, mid + way * 3f); ori?.At(Spot(mid, -way + side * 0.3f, 0.95f, 0.25f), mid); dorsa?.At(Spot(mid, way, 1.25f, 0.25f), mid); y.Feel(Mood.Calm).Look(dorsa ?? y);
            foreach (var (p, a) in new[] { (m, 60f), (f, 85f), (tank, -65f), (pip, -95f), (dot, -120f), (bosun, 130f) }) p?.At(OnGround(mid + Quaternion.Euler(0f, a, 0f) * way * 2.3f), mid).Look(y);
            // one lamp, and all their faces round it
            var lamp = LampThing(0.95f, false, out var li); li.range = 6.5f; li.intensity = 0f; Shine(lamp, false); Vector3 OnBack() => y.Feet + Vector3.up * 0.92f - y.Front * 0.52f; lamp.position = ori != null ? ori.Face + ori.Front * 0.45f + Vector3.down * 0.35f : OnBack(); if (ori != null) Carried.Give(lamp, ori); cs.Look(mid + side * 4.4f - way * 0.6f + Vector3.up * 1.7f, mid + Vector3.up * 0.95f, 46f); cs.Lit(null); cs.Blur = 0.2f; cs.Look(Cutscene.Tone.Cold); yield return cs.FadeTo(0f, 0.8f); yield return cs.Hold(0.8f);
            Cutscene.Sfx("sfx_lampon", 0.8f, 1f, AudioHub.Ding); Cutscene.Sfx("sfx_hum", 0.5f); Shine(lamp, true); for (float t = 0f; t < 1.2f; t += Time.deltaTime) { li.intensity = 2.4f * Mathf.SmoothStep(0f, 1f, t / 1.2f); yield return null; } yield return cs.Hold(1.2f); partner = "Ori";
            // the lamp goes on your back, and a little bottle of air beside it
            var c0 = lamp.GetComponent<Carried>(); if (c0 != null) Destroy(c0); yield return null; lamp.position = OnBack(); lamp.rotation = Quaternion.LookRotation(y.Front); lamp.SetParent(y.rig, true); y.held.Add(lamp.gameObject); var air = PropKit.Part(y.rig, PrimitiveType.Capsule, Vector3.zero, new Vector3(0.17f, 0.21f, 0.17f), Vector3.zero, new Color(0.95f, 0.78f, 0.4f)); air.transform.position = OnBack() + Vector3.Cross(Vector3.up, y.Front) * 0.27f; y.held.Add(air);
            if (ori != null)
            {
                ori.Do(Gest.Reach, 2f, lamp.position); yield return Talk(cs, L("Ori", "The bottle's good for as long as it's good for. I didn't have time to test it.").M(Mood.Worried).To("You").C(Cutscene.Cut.Close), L("Ori", "The lamp I tested. The lamp's the loudest one I've got.").M(Mood.Sad).To("You").C(Cutscene.Cut.Keep));
                y.Look(ori); y.Feel(Mood.Calm).Do(Gest.Heart, 1.8f); Two(cs, y, ori, 1.5f); yield return cs.Hold(1.4f);
            }
            partner = "Dorsa"; if (dorsa != null)
            {
                // the strap. Once, twice, and a third pull to be sure
                y.Look(dorsa); dorsa.Look(y.Face + Vector3.down * 0.6f); Single(cs, dorsa, y.Face, 0.8f, 30f, 34f); for (int i = 0; i < 3; i++) { dorsa.Do(Gest.Reach, 0.6f, y.Face + Vector3.down * 0.55f); AudioHub.Play(AudioHub.Tick, 0.7f, 0.8f); y.Hop(0.05f); yield return cs.Hold(0.6f); } dorsa.Look(y);
                yield return Talk(cs, L("Dorsa", "The big cable goes all the way to the top. When it's done, knock on it. Three times. I'll hear.").M(Mood.Stern).To("You").C(Cutscene.Cut.Close), L("You", "And if it isn't done?").M(Mood.Worried).C(Cutscene.Cut.Close)); yield return cs.Hold(0.9f); yield return Talk(cs, L("Dorsa", "Three times.").M(Mood.Sad).To("You").C(Cutscene.Cut.Close));
            }
            if (f != null) { y.Look(f); f.Look(y); yield return Talk(cs, L("Finn", "If you see First Mate, tell him I'm coming back for him.").M(Mood.Worried).To("You").C(Cutscene.Cut.Close)); y.Do(Gest.Nod, 1.3f).Feel(Mood.Proud); Close(cs, y, f.Face); yield return cs.Hold(1.2f); }
            if (m != null) yield return Talk(cs, L("Marina", "I'll put the kettle on. It takes twenty minutes in this place. So.").M(Mood.Worried).To("You").C(Cutscene.Cut.Close));
            Hero(cs, y, y.Feet + way * 6f); y.Feel(Mood.Stern); yield return cs.Hold(1.6f); yield return cs.FadeTo(1f, 0.6f, Color.black); var k = InFathom("locks"); PlayerController.I.Warp(k + Vector3.up * 0.1f, YawAt(k, k + Away(City, k))); SaveGame.Save(); yield return new WaitForSeconds(0.3f); Puppet.ReleaseAll(); yield return RideScene(false);
        }

        // ------------------------------------------------------------------ the lock

        /// cold: you come back to it (loaded, or climbed off), so first of all you see where you are.
        IEnumerator RideScene(bool cold)
        {
            var cs = Cutscene.I; if (cs == null) { yield return Played(done => SharkRide.Play("landlord", done)); if (won) Mark("ridden"); asking = false; yield break; }
            if (cold) { if (Villager.Line.Length > 0) yield return new WaitForSeconds(1.6f); yield return Clear(cs); cs.Begin(); yield return cs.FadeTo(1f, 0.4f, Color.black); }
            var k = InFathom("locks"); var sea = Away(City, k); var y = Enter(cs, k + sea * 8f); moved_ = true; side = Vector3.Cross(Vector3.up, sea); Survey(k, side, 20f); y.At(k, k + sea * 8f); y.Feel(Mood.Stern); var b = Cast("Bosun"); b?.At(Spot(k, -side - sea * 0.4f, 1.5f), k).Look(y).Feel(Mood.Stern);
            var lamp = LampThing(0.95f, false, out var li); li.range = 6f; li.intensity = 2.2f; lamp.position = y.Feet + Vector3.up * 0.92f - y.Front * 0.52f; lamp.SetParent(y.rig, true); y.held.Add(lamp.gameObject); Cutscene.Sfx("sfx_hum", 0.5f); cs.Look(Cutscene.Tone.Cold); partner = "Bosun"; framed = null;
            if (b != null) { b.Look(y); y.Look(b); Two(cs, y, b, 1.8f, 36f); yield return cs.FadeTo(0f, 0.6f); yield return cs.Hold(1f); yield return Talk(cs, L("Bosun", "Purpose of visit?").M(Mood.Calm).C(Cutscene.Cut.Close), L("You", "Shark.").M(Mood.Stern).C(Cutscene.Cut.Close)); b.Do(Gest.Nod, 1.5f); b.Feel(Mood.Proud); Close(cs, b, y.Face, 1.1f); yield return cs.Hold(1.2f); yield return Talk(cs, L("Bosun", "Business, then.").M(Mood.Proud).C(Cutscene.Cut.Keep)); } else yield return cs.FadeTo(0f, 0.6f);
            // the door, and behind it nothing
            y.Look(k + sea * 12f + Vector3.up * 2f); y.Turn(k + sea * 12f); cs.Look(k - sea * 3f + Vector3.up * 1.9f + side * 0.7f, k + sea * 10f + Vector3.up * 1.5f, 50f); cs.Lit(null); cs.Blur = 0.1f; AudioHub.Play(AudioHub.Thud, 0.9f, 0.5f); Cutscene.Sfx("sfx_flood", 0.35f, 0.8f); y.WalkTo(k + sea * 3f, 1.1f); Cutscene.Sfx("sfx_heart", 0.6f); yield return cs.Hold(2.6f); yield return cs.FadeTo(1f, 0.8f, Color.black);
            Curtain(cs); cs.Dark(1f, Color.black); StartCoroutine(Lift(cs)); yield return Played(done => SharkRide.Play("landlord", done)); cs.Begin(); cs.Dark(1f, Color.black); if (!won) { yield return RideOver("locks"); yield break; }
            Mark("ridden"); SaveGame.Save(); yield return SurfaceScene();
        }
    }
}
