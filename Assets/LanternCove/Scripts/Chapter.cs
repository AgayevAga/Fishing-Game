using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace LanternCove
{
    /// The user's story, island one (Design/Story.md). You come to Lantern Cove with a rod and no idea where you are
    /// from. Barnaby asks for three fish for supper. The first one bites; on the second cast nothing comes, you
    /// nod off and dream: fire, mom, one word, BESBU. From then on you ask everybody about it. Nobody in the
    /// cove knows, but old Sol on Parrot Isle might, and that takes a boat. The golden fish grants a wish; you
    /// spend it on the village, and the village builds you the boat.
    /// Also: when you stand still for a long while you doze off.
    public partial class Chapter : MonoBehaviour
    {
        public static Chapter I { get; private set; }

        public enum Stage { Arrived = 0, Heard = 1, Wished = 2, Boat = 3 }
        public Stage Now { get; set; }
        public bool Dreamed { get; set; }
        /// 0 none yet, 1 food, 2 coins.
        public int Wish { get; set; }
        public bool HasCompass { get; set; }
        /// You have found Besbu on the old map in the library.
        public bool LibraryHeard { get; set; }

        /// Random golden fish only swim once the wish is made, so the first gold one is THE golden fish.
        public bool GoldOk => Now >= Stage.Wished;

        const float FirstDoze = 12f, LaterDoze = 75f;
        /// Someone who never stands still gets sleepy too: after this long, two quiet seconds are enough.
        const float Tired = 240f;
        /// So long you sit still over a float that nothing bites before you are asleep.
        const float NodOff = 10f;
        float still, awake, nodding; bool yawned;
        /// The first dream is still to come: after the first fish nothing bites any more until you have had it.
        public bool Drowsy => !Dreamed && Now < Stage.Wished && Caught > 0 && (Tackle.I == null || !Tackle.I.HasBoat);
        bool moved;
        int goldCasts;
        Vector3 lastPos;
        Quaternion lastRot;

        void Awake() { I = this; }
        void OnDestroy() { if (I == this) I = null; }

        /// After loading: an old save that already has a boat skips the golden fish.
        public void LoadState(int stage, bool dreamed, int wish, bool compass, bool library = false)
        {
            LibraryHeard = library;
            Now = (Stage)Mathf.Clamp(stage, 0, 3);
            Dreamed = dreamed; Wish = wish; HasCompass = compass;
            // nothing caught yet: such a game may as well begin at the beginning, with the first scene
            if (Now == Stage.Heard && !Done("intro") && !Dreamed && Caught == 0) Now = Stage.Arrived;
            if (Tackle.I != null && Tackle.I.HasBoat && Now < Stage.Boat) { Now = Stage.Boat; HasCompass = true; }
        }

        // ------------------------------------------------------------------ the goal note

        public const int SupperNeed = 3;
        static int Caught => GameLoop.I != null ? GameLoop.I.Discovered.Count : 0;
        /// Fish brought to Barnaby for the village's supper.
        int Brought { get { int n = 0; while (n < SupperNeed && Done("supper" + n)) n++; return n; } }
        /// ... and those still in the bag.
        int Supper => Mathf.Min(SupperNeed, Brought + (GameLoop.I != null ? GameLoop.I.Bag.TotalCount : 0));

        /// For the tutorial: a fish you have sold still counts.
        public int SupperFish => Now == Stage.Arrived ? Supper : SupperNeed;
        public bool SupperBrought => Now != Stage.Arrived || Brought >= SupperNeed;

        public string Title => Now == Stage.Arrived ? "Goal: fish for supper" : Now == Stage.Heard ? "Goal: catch the golden fish" : "Goal: the village's thank-you";
        public string Count => Now == Stage.Arrived ? $"{Supper}/{SupperNeed}" : "";

        public string Foot => Now == Stage.Arrived
            ? Supper >= SupperNeed ? Dreamed ? "Bring them to Barnaby in the square. And ask him about Besbu." : "Bring them to Barnaby in the square."
                : Dreamed ? "Then ask Barnaby about Besbu. He has met a lot of sailors." : "Barnaby needs three fish so everybody can eat tonight. They bite off the dock."
            : Now == Stage.Heard ? "It grants a wish, and a wish could take you to Sol, who may know Besbu. Fish off the dock." : "Wait for the village.";

        public bool Target(out Vector3 at, out string label)
        {
            at = default; label = "";
            if (Now != Stage.Arrived) return false;
            if (Supper >= SupperNeed && Merchant.I != null) { at = Merchant.I.transform.position + Vector3.up * 2.6f; label = "Barnaby"; return true; }
            // no arrow once you stand on the dock: you are there
            if (PlayerController.I != null) { var me = PlayerController.I.transform.position; var on = Isles.Cove.Local(me.x, me.z); if (Mathf.Abs(on.x) < 4f && on.y < Isles.Cove.DockY + 1f) return false; }
            var d = Isles.Cove.World(0f, Isles.Cove.DockY - 12f); at = new Vector3(d.x, 2.4f, d.y); label = "The dock"; return true;
        }

        void Start() { if (GameLoop.I != null) GameLoop.I.Sold += Sold; }
        void Sold(int fish, long coins)
        {
            if (Now != Stage.Arrived) return;
            for (int i = Brought, n = 0; i < SupperNeed && n < fish; i++, n++) Mark("supper" + i);
            SaveGame.Save();          // the sale itself was saved before these were counted
        }

        // ------------------------------------------------------------------ talk

        /// Story lines for a villager, or null for their normal talk.
        public string[] Talk(string who)
        {
            // before the dream you have nothing to ask; after it, everybody gets the same question
            if (Now == Stage.Arrived && who != "Nettie" && who != "Nib")
            {
                if (!Dreamed) return who == "Tilda" ? null : new[] { who == "Fen" ? "You're the one with the rod! He's told everyone. Twice. No pressure." : who == "Juniper" ? "I've got the water boiling. It's very nice water. It could do with a fish." : "New here, aren't you? The dock is that way. We're all hungry, so no pressure." };
                if (Nag(who)) return new[] { who == "Fen" ? "I asked the beans about your word. Nothing. Try Barnaby." : who == "Marlow" ? "Besbu? Not on my round. And I've got a round that goes to a rock with one seagull on it." : who == "Juniper" ? "Besbu? Is there cinnamon in it? No? Then I can't help you, love." : "Besbu? Never heard of it. Ask Barnaby." };
            }
            if (Now == Stage.Arrived) return new[] { who == "Nettie" ? "You came in on the mailboat! Do you know any pirates?" : "...hi. Are you staying?" };
            if (QuestTalk(who) is string[] quest) return quest;
            if (Now == Stage.Heard && (who == "Nettie" || who == "Nib"))
                return new[] { who == "Nettie" ? "Did you get it? Did you? What are you standing HERE for?" : "...it likes it when you wait." };
            return null;
        }

        // ------------------------------------------------------------------ the golden fish

        /// The fishing code asks this when a fish is about to bite: true makes it THE golden fish.
        public bool WantsGolden(WaterZone zone, FishSpecies fish)
        {
            if (Now != Stage.Heard || fish == null || fish.junk || fish.find) return false;
            var isle = Isles.Of(zone);
            if (isle != null && isle.index != 0) return false;
            return ++goldCasts >= 2;
        }

        /// A golden fish was landed. True when the story takes it (it is let go after the wish).
        public bool Landed(FishSpecies fish)
        {
            if (Now != Stage.Heard) return false;
            StartCoroutine(WishScene(fish));
            return true;
        }

        /// Somebody opened a book at the library's door (BookDoor).
        public void ReadBooks() { if (reading || LibraryHeard || Cutscene.I == null || Cutscene.I.Blocking) return; reading = true; StartCoroutine(LibraryScene()); }

        /// The library is empty, or so you think. You read until your eyes fall shut, the dream comes back, and when
        /// you wake up the librarian stands there: you talked in your sleep, and Besbu is not a word but an island.
        IEnumerator LibraryScene()
        {
            var cs = Cutscene.I; yield return Clear(cs); var pc = PlayerController.I;
            cs.Begin(); cs.Score("cue_library"); cs.Look(Cutscene.Tone.Dusty);
            yield return cs.FadeTo(1f, 0.7f, Color.black);
            var lib = Isles.Named("library"); var c2 = lib.World(-0.2f, 0.3f); var spot = new Vector3(c2.x, Island.Height(c2.x, c2.y), c2.y); var o2 = lib.World(-0.2f, -4f); var way = Flat(new Vector3(o2.x, spot.y, o2.y) - spot).normalized;
            Survey(spot, way, 18f); var y = Enter(cs, spot + way * 3f); y.At(spot, spot + way * 3f); moved_ = true; side = Vector3.Cross(Vector3.up, way);
            var props = new GameObject("Books").transform; var desk = Puppet.Ground(spot + way * 0.72f);
            Color[] cover = { Palette.Roof, Palette.Dock, new Color(0.35f, 0.5f, 0.7f), new Color(0.45f, 0.62f, 0.42f), new Color(0.55f, 0.4f, 0.6f) };
            for (int i = 0; i < 5; i++) PropKit.Part(props, PrimitiveType.Cube, desk + Vector3.up * (0.07f + i * 0.13f), new Vector3(0.52f - i * 0.02f, 0.12f, 0.4f), new Vector3(0f, i * 37f % 50f, 0f), cover[i]);
            var open = new GameObject("Open").transform; open.SetParent(props, false); open.position = desk + Vector3.up * 0.72f; open.rotation = Quaternion.LookRotation(way) * Quaternion.Euler(-14f, 0f, 0f);
            for (int s = -1; s <= 1; s += 2) PropKit.Part(open, PrimitiveType.Cube, new Vector3(0.14f * s, 0f, 0f), new Vector3(0.27f, 0.03f, 0.36f), new Vector3(0f, 0f, 9f * s), Palette.Cream);
            // the hours go by over one book after another, and the pile beside you grows
            y.Feel(Mood.Calm).Look(open.position); var clock = WorldClock.I;
            for (int i = 0; i < 4; i++)
            {
                if (i == 1) { var f = y.Face; cs.Look(f - way * 0.9f + side * 1.25f + Vector3.up * 0.75f, Vector3.Lerp(open.position, f, 0.2f), 38f); cs.Focus = open.position; cs.Lit(() => open != null ? open.position + Vector3.up * 0.4f : f, 0.9f); }
                else if (i == 3) Close(cs, y, open.position, 1.1f); else Medium(cs, y, open.position);
                for (int k = 0; k < i * 2; k++) PropKit.Part(props, PrimitiveType.Cube, Puppet.Ground(spot + side * (0.95f + 0.1f * i)) + Vector3.up * (0.07f + k * 0.13f) + way * 0.2f, new Vector3(0.5f, 0.12f, 0.38f), new Vector3(0f, k * 53f % 60f, 0f), cover[(k + i) % 5]);
                y.Feel(i < 2 ? Mood.Calm : i == 2 ? Mood.Sad : Mood.Weary); y.Do(i == 0 ? Gest.Nod : i == 1 ? Gest.LookDown : i == 2 ? Gest.Shake : Gest.Sigh, 1.8f);
                if (clock != null && i > 0) clock.SetHour((clock.Hour + 1.5f) % 24f);
                yield return cs.FadeTo(0f, 0.35f);
                for (int k = 0; k < 2; k++) { Cutscene.Sfx("sfx_page", 0.8f, 0.9f + (i + k) * 0.07f, AudioHub.Page); yield return cs.Hold(0.7f); }
                if (i == 2) { framed = "You"; yield return cs.Say(L("You", "Bell. Berry. Besom. What's a besom?").M(Mood.Weary)); }
                yield return cs.FadeTo(1f, 0.3f, Color.black);
            }
            // your head goes down on the page
            y.Sitting = true; y.Feel(Mood.Weary); Close(cs, y, open.position, 1.1f); y.Do(Gest.LookDown, 9f); Cutscene.Sfx("sfx_sigh", 0.45f, 0.85f); yield return cs.FadeTo(0f, 0.5f); yield return cs.Hold(1.2f); y.Eyes(true); yield return cs.Hold(1.6f);
            yield return cs.CloseEyes(2f);
            cs.LookOff(); cs.Lit(null); framed = null;
            yield return InDream(cs, true, true);
            // awake, with the page stuck to your cheek. There is a blanket round your shoulders, and you never brought one
            Woken = true; yield return null; yield return null;
            var m = Cast("Morrow"); var shawl = PropKit.Part(y.rig, PrimitiveType.Sphere, new Vector3(0f, 0.78f, -0.13f), new Vector3(0.84f, 0.38f, 0.62f), Vector3.zero, new Color(0.55f, 0.36f, 0.55f)); y.held.Add(shawl);
            Vector3 there = spot + way * 1.75f + side * 0.35f; if (m != null) { m.At(there, y.Feet); m.Look(y).Feel(Mood.Calm); } partner = "Morrow"; clutter.Clear();
            y.Eyes(false); y.Feel(Mood.Weary).Look(open.position); Close(cs, y, open.position, 1.2f); cs.Look(Cutscene.Tone.Dusty); y.Do(Gest.Gasp, 1f);
            Cutscene.Sfx("sfx_gasp", 0.4f, 1f, AudioHub.Page); yield return cs.LidsTo(0f, 0.25f); yield return cs.Hold(1.1f);
            y.Do(Gest.LookDown, 1.4f); yield return cs.Hold(1.3f);                     // whose blanket is this?
            Cutscene.Sfx("sfx_page", 0.7f, 0.8f, AudioHub.Page);
            yield return Talk(cs, L("Morrow", "Shh. Don't jump. You're dribbling on the Bs.").M(Mood.Calm).C(Cutscene.Cut.Over));
            y.Sitting = false; y.Feel(Mood.Shy); y.Look(m);
            yield return Talk(cs,
                L("You", "Sorry! I thought nobody lived here.").M(Mood.Shy).G(Gest.Cover).C(Cutscene.Cut.Close),
                L("Morrow", "Most people think so. It's very peaceful.").M(Mood.Happy).G(Gest.Shrug).C(Cutscene.Cut.Close));
            y.Feel(Mood.Calm); Two(cs, y, m, 1.5f); m.Look(open.position); yield return cs.Hold(1.2f);
            yield return Talk(cs,
                L("Morrow", "You talk in your sleep. Oh, you said. Besbu, Besbu, Besbu.").M(Mood.Calm).C(Cutscene.Cut.Over));
            y.Feel(Mood.Worried).Do(Gest.Gasp, 1.2f); Close(cs, y, m.Face, 1.25f); yield return cs.Hold(1f);
            yield return Talk(cs,
                L("You", "You know that word?").M(Mood.Worried).C(Cutscene.Cut.Close),
                L("Morrow", "Word? No, no. You won't find it under words. It's the island.").M(Mood.Calm).G(Gest.Shake).C(Cutscene.Cut.Close));
            Close(cs, y, m.Face, 1.35f); y.Feel(Mood.Sad); yield return cs.Hold(1.5f);
            // she turns your book round, and there it is
            m.Look(open.position).Do(Gest.Offer, 2.4f); y.Look(open.position);
            var map = OldMap(open); cs.Look(open.position + Vector3.up * 0.95f - way * 0.32f, open.position, 34f); cs.Focus = open.position; cs.Blur = 0.1f; cs.Lit(() => open != null ? open.position + Vector3.up * 0.6f : spot, 1.1f);
            Cutscene.Sfx("sfx_page", 0.8f, 0.8f, AudioHub.Page); yield return cs.Hold(0.9f);
            for (int i = 0; i < map.Count; i++) { bool last = i == map.Count - 1; map[i].localScale *= last ? 2.1f : 1.5f; if (last) FxLibrary.Sparkle(map[i].position, 0.3f); AudioHub.Play(last ? AudioHub.Chime : AudioHub.Tick, last ? 0.6f : 0.35f, 0.9f + i * 0.08f); yield return cs.Hold(last ? 0.6f : 0.25f); }
            framed = "Morrow"; yield return cs.Say(L("Morrow", "Far out east, see, where the paper stops. That's not a stain. That's Besbu."));
            yield return Talk(cs,
                L("Morrow", "Bears live there. Fishers, all of them. They wear yellow coats.").M(Mood.Calm).To("You").C(Cutscene.Cut.Over));
            y.Feel(Mood.Sad).Ahead(); y.Do(Gest.LookDown, 2.2f); Close(cs, y, m.Face, 1.2f); yield return cs.Hold(2.2f);
            yield return Talk(cs,
                L("You", "I've always had this coat.").M(Mood.Sad).G(Gest.Heart).C(Cutscene.Cut.Keep),
                L("Morrow", "Yes. I did wonder.").M(Mood.Calm).G(Gest.Nod).C(Cutscene.Cut.Close));
            Two(cs, y, m, 1.7f); yield return cs.Hold(1.7f);
            yield return Talk(cs,
                L("You", "Is it far?").M(Mood.Worried).C(Cutscene.Cut.Close),
                L("Morrow", "Six islands. Could be seven. Keep the blanket.").M(Mood.Happy).G(Gest.Shrug).C(Cutscene.Cut.Close));
            var east = y.Feet + new Vector3(30f, 3f, 0f); y.Feel(Mood.Proud).Look(east); y.Turn(east); m.Look(y); Hero(cs, y, east); yield return cs.Hold(2.4f);
            LibraryHeard = true; reading = false; Woken = false;
            SaveGame.Save();
            yield return cs.FadeTo(1f, 0.6f, Cutscene.Night); Destroy(props.gameObject);
            yield return Exit(cs);
            News("New goal: Besbu");
        }

        /// The sea on two pages: a row of little islands, and at the far end one with a house and a red cross.
        static List<Transform> OldMap(Transform book)
        {
            var l = new List<Transform>(); PropKit.Part(book, PrimitiveType.Cube, new Vector3(0f, 0.035f, 0f), new Vector3(0.5f, 0.012f, 0.31f), Vector3.zero, new Color(0.62f, 0.8f, 0.82f));
            var at = new[] { new Vector2(-0.21f, -0.07f), new Vector2(-0.15f, 0.02f), new Vector2(-0.09f, -0.05f), new Vector2(-0.02f, 0.04f), new Vector2(0.05f, -0.03f), new Vector2(0.11f, 0.05f), new Vector2(0.19f, 0.08f) };
            for (int i = 0; i < at.Length; i++) l.Add(PropKit.Part(book, PrimitiveType.Sphere, new Vector3(at[i].x, 0.045f, at[i].y), new Vector3(0.024f, 0.012f, 0.022f), Vector3.zero, i == at.Length - 1 ? Palette.Roof : new Color(0.55f, 0.68f, 0.38f)).transform);
            return l;
        }
        bool reading;
        /// The librarian has come out of hiding.
        public bool Woken { get; private set; }

        void GiveBoat()
        {
            Now = Stage.Boat;
            HasCompass = true;
            if (Tackle.I != null && !Tackle.I.HasBoat) Tackle.I.Gift(Tackle.Hull);
        }

        // ------------------------------------------------------------------ dozing off

        void Update()
        {
            var loop = GameLoop.I; var pc = PlayerController.I; var fc = FishingController.I;
            if (loop == null || pc == null || Cutscene.I == null || Cutscene.I.Blocking) { still = 0f; return; }
            bool idle = loop.State == RunState.Running && (fc == null || fc.State == FishState.Idle) && (Boat.I == null || !Boat.I.Aboard) && !MarketZone.InShop
                && !pc.Swimming && !pc.Flying && Villager.Line.Length == 0 && !Merchant.AnyTalking && !BoatScene.On;
            if (idle && Now == Stage.Wished && Tackle.I != null && !Tackle.I.HasBoat) { StartCoroutine(ResumeThanks()); return; }
            Intro(idle); Arrivals(idle); Opening(idle);
            if (loop.State == RunState.Running) awake += Time.deltaTime;
            if (Cutscene.I.Blocking) { still = 0f; return; }
            bool input = AnyInput() || (pc.transform.position - lastPos).sqrMagnitude > 0.0004f || Quaternion.Angle(pc.transform.rotation, lastRot) > 0.2f;
            lastPos = pc.transform.position; lastRot = pc.transform.rotation;
            if (input && loop.State == RunState.Running) moved = true;
            // the second cast: nothing bites, the float bobs, and your eyes get heavy
            if (Drowsy && fc != null && fc.State == FishState.Waiting && loop.State == RunState.Running)
            {
                nodding += Time.deltaTime; still = input ? 0f : still + Time.deltaTime;
                if (!yawned && still > 4.5f) { yawned = true; Cutscene.Sfx("sfx_sigh", 0.45f, 0.85f); }
                if (still >= NodOff || nodding >= 26f) { still = nodding = 0f; StartCoroutine(Dream()); }
                return;
            }
            if (!Drowsy) nodding = 0f;             // reeling in and casting again does not wake you up for good
            yawned = false;
            if (!idle || input || !moved || !Dreamed && Now == Stage.Arrived) { still = 0f; return; }
            still += Time.deltaTime;
            if (still >= (Dreamed ? LaterDoze : awake > Tired ? 2f : FirstDoze)) { still = 0f; StartCoroutine(Dreamed ? Nap() : Dream()); }
        }

        static bool AnyInput()
        {
            var k = Keyboard.current; var m = Mouse.current;
            if (k != null && k.anyKey.isPressed) return true;
            if (m != null && (m.leftButton.isPressed || m.rightButton.isPressed || m.delta.ReadValue().sqrMagnitude > 1f)) return true;
            var g = Gamepad.current;
            return g != null && (g.leftStick.ReadValue().sqrMagnitude > 0.04f || g.rightStick.ReadValue().sqrMagnitude > 0.04f || g.buttonSouth.isPressed);
        }

        /// Goes to the dream stage and back. Eyes shut before and after. brief: only the flash of it.
        static IEnumerator InDream(Cutscene cs, bool brief, bool happy = false)
        {
            var set = DreamSet.I ?? FindAnyObjectByType<DreamSet>(FindObjectsInactive.Include);
            if (set == null)
            {
                // no stage in this scene: only the glow of the fire and her voice
                if (!brief) cs.Score("cue_dream", 0.75f);
                yield return cs.FireTo(1f, 1f);
                yield return cs.Say(new Cutscene.Line("Mom", happy ? "Under you go. Not a peep." : "BESBU!"));
                yield return cs.FireTo(0f, 1f);
                yield break;
            }
            DayCycle.Dreaming = true;
            yield return null;
            yield return happy ? set.Happy(cs) : brief ? set.Flash(cs) : set.Play(cs);
            DayCycle.Dreaming = false;
        }

        /// Test menu: one of the short dreams, and back.
        public void PlayBrief(bool happy) { if (!Cutscene.I.Blocking) StartCoroutine(Brief(happy)); }
        IEnumerator Brief(bool happy)
        {
            var cs = Cutscene.I; cs.Begin(); yield return cs.CloseEyes(0.6f); yield return InDream(cs, true, happy); cs.LookOff(); cs.Look(Cutscene.Tone.None); yield return cs.LidsTo(0f, 0.4f); cs.End();
        }

        /// Test menu: the fire dream, now.
        public void PlayDream() { if (!Cutscene.I.Blocking) StartCoroutine(Dream()); }

        IEnumerator Dream()
        {
            var cs = Cutscene.I;
            cs.Begin();
            yield return cs.CloseEyes(3f);
            if (FishingController.I != null && FishingController.I.State != FishState.Idle) FishingController.I.ResetLine();
            if (Soundscape.I != null) Soundscape.I.Dread = 1f;
            yield return new WaitForSeconds(0.8f);
            yield return InDream(cs, false);
            Dreamed = true;
            SaveGame.Save();
            yield return new WaitForSeconds(0.5f);
            // awake: seen from outside, both paws shut tight round nothing
            var pc = PlayerController.I; Survey(pc.transform.position, pc.transform.right, 12f); var y = Enter(cs, pc.transform.position + pc.transform.forward * 4f);
            y.Sitting = true; y.Eyes(true); y.Ahead(); y.PoseL = y.PoseR = new Paw(0.13f, 0.62f, 0.36f, new Vector3(-1f, 0.1f, 0f), curl: 1f, fingers: new Vector3(-0.15f, 0.05f, 1f)); Single(cs, y, y.Face + y.Front * 3f, 0.95f, 32f, 32f); cs.Look(Cutscene.Tone.Sad);
            yield return cs.OpenEyes(1.6f); AudioHub.Play(AudioHub.Waves, 0.6f, 1f);
            y.Eyes(false); y.Sitting = false; Cutscene.Sfx("sfx_gasp", 0.35f, 0.9f); if (Soundscape.I != null) Soundscape.I.Dread = 0f; yield return ShutPaws(cs, y);
            Close(cs, y, y.Face + y.Front * 3f, 1.25f); yield return cs.Hold(0.8f);
            framed = "You"; yield return cs.Say(L("You", "...Besbu?"));
            if (Now == Stage.Arrived) yield return WhatIsBesbu(cs);
            yield return Exit(cs);
            if (Now == Stage.Arrived) News("New goal: ask Barnaby about Besbu");
        }

        IEnumerator Nap()
        {
            var cs = Cutscene.I;
            cs.Begin();
            yield return cs.CloseEyes(2.5f);
            yield return cs.FadeTo(1f, 0.3f, Color.black);
            yield return new WaitForSeconds(1.2f);
            var clock = WorldClock.I;
            if (clock != null) clock.SetHour((clock.Hour + 1f) % 24f);
            yield return WakeUp(cs);
            cs.End();
        }

        /// Gulls, waves and a stretch: the wake-up sounds, then the eyes open with a blink.
        static IEnumerator WakeUp(Cutscene cs)
        {
            AudioHub.Play(AudioHub.Waves, 0.6f, 1f);
            yield return new WaitForSeconds(0.4f);
            AudioHub.Play(AudioHub.Chime, 0.45f, 1.9f);
            yield return new WaitForSeconds(0.25f);
            AudioHub.Play(AudioHub.Chime, 0.35f, 2.2f);
            if (Soundscape.I != null) Soundscape.I.Dread = 0f;
            yield return cs.FadeTo(0f, 0.2f);
            PlayerController.Shake(0.15f);
            yield return cs.OpenEyes(2.4f);
            AudioHub.Play(AudioHub.Step, 0.4f, 0.7f);
        }
    }
}
