using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace LanternCove
{
    /// Bubble Isle's own story (Design/Story.md). It has nothing to do with Besbu: it is about two sisters who
    /// have not spoken for nine years, one at each end of the same bubbles. It leads to the island below.
    /// way5 Suds -> fizz -> w1 w2 w3 (words in the golden bubbles) -> words -> soap -> whale -> dive -> wobble
    public partial class Chapter
    {
        public const string WhaleFish = "Bubble Whale", Soap = "Soap Bream";
        public const int SoapNeed = 3;
        static int WordsCaught { get { int n = 0; for (int i = 1; i <= 3; i++) if (Done("w" + i)) n++; return n; } }
        static int SoapHeld => GameLoop.I != null ? GameLoop.I.Bag.Count(FishTable.Find(Soap)) : 0;
        static bool BubbleTale => Reached("bubble") && Done("way5") && !Done("dive") && Isles.Here.id == "bubble";
        static readonly string[] Letters =
        {
            "Fizz? It's Marina. I kept your cup. The blue one.",
            "I'm not cross about the fight any more, Fizz. I just miss you.",
            "You don't have to say anything. Just blow one back. So I know you heard me.",
        };

        string BubbleTitle => !Done("fizz") ? "Goal: ask Fizz for a big bubble" : !Done("words") ? WordsCaught < 3 ? "Goal: Marina's golden bubbles" : "Goal: tell Fizz what Marina said" : !Done("soap") ? SoapHeld < SoapNeed ? "Goal: three Soap Breams" : "Goal: take the fish to Fizz" : !Done("whale") ? "Goal: the old whale's breath" : "Goal: go back to Fizz";
        string BubbleCount => Done("fizz") && !Done("words") ? $"{WordsCaught}/3" : Done("words") && !Done("soap") ? $"{Mathf.Min(SoapNeed, SoapHeld)}/{SoapNeed}" : "";
        string BubbleFoot => !Done("fizz") ? "A bubble is the only way down to Under. She blows them with the horn on the hill." : !Done("words") ? WordsCaught < 3 ? "Her sister's voice is inside them. The round bubbles by the path are good for bouncing." : "Marina isn't cross any more. Fizz should know." : !Done("soap") ? SoapHeld < SoapNeed ? "They bite all round the island. Blip thinks fresh soap will stop the wobble." : "Fizz promised one try." : !Done("whale") ? "She has breath enough for the big bubble. Cast from the end of the dock, where it's deep." : "She's ready to blow the big one.";

        // ------------------------------------------------------------------ what they say in between

        string[] BubbleTalk(string who)
        {
            if (who != "Fizz" && who != "Blip" && who != "Suds" || !Done("way5")) return null;
            if (Done("dive"))
            {
                if (who == "Fizz" && !Done("wobble")) { if (asking) return null; asking = true; StartCoroutine(WobbleScene()); return new[] { "Well?" }; }
                return null;                                  // Villager.Talk has their new everyday
            }
            if (who == "Fizz")
            {
                if (!Done("fizz")) { if (asking) return null; asking = true; StartCoroutine(FizzScene()); return new[] { "If it's about the horn, it's broken." }; }
                if (!Done("words"))
                {
                    if (WordsCaught < 3) return new[] { WordsCaught == 0 ? "It's the wind. I told you. Very chatty wind we get here." : "You've been listening to her, haven't you? What did she... No. Don't tell me." };
                    if (asking) return null; asking = true; StartCoroutine(WordsScene()); return new[] { "What? What are you looking at me like that for?" };
                }
                if (!Done("soap"))
                {
                    if (SoapHeld < SoapNeed) return new[] { SoapHeld == 0 ? "Soap breams, three. Take your time. Take a YEAR." : $"That's {SoapHeld}. I can count. I was hoping you couldn't." };
                    if (asking) return null; asking = true; StartCoroutine(SoapScene()); return new[] { "...You found three. Of course you did." };
                }
                if (!Done("whale")) return new[] { Nag("Fizz") ? "Off the end of the dock, where it's deep. She'll know. She always knows." : "Be polite. She's older than the island." };
                if (asking) return null; asking = true; StartCoroutine(HornScene()); return new[] { "She's waiting. She's not good at waiting." };
            }
            if (who == "Blip")
            {
                if (!Done("fizz")) return null;
                if (!Done("words") && WordsCaught < 3) return new[] { Nag("Blip") ? "I can't get them. I'm not too short. They're too HIGH." : "Bounce and THEN bounce. That's how I'd do it. If I was you. Which I'm not." };
                if (!Done("words")) return new[] { "Tell Fizz! Tell her what Marina said! I'll stand behind you." };
                if (!Done("soap")) return new[] { Nag("Blip") ? "The soap breams are the ones with foam on! They sneeze when you tickle them!" : "If the soap works, Fizz can blow a big one again. And then you can go and see Marina!" };
                if (!Done("whale")) return new[] { "Go right to the END of the dock! She likes it deep! I'll come and shout. I'm really good at shouting." };
            }
            if (who == "Suds" && Done("fizz") && Nag("Suds"))
                return new[] { !Done("words") ? "The golden ones? That's Marina, calling her sister. Every night for nine years. I thought it was manners not to listen." : !Done("soap") ? "She laughed yesterday. I nearly fell in." : !Done("whale") ? "You're going to fish for WHO? ...I'll move the boats." : "Go on up, she's got her good apron on." };
            return null;
        }

        // ------------------------------------------------------------------ the golden bubbles

        readonly List<WordBubble> golden = new List<WordBubble>(); float wordWait;
        void BubbleTick()
        {
            bool want = Done("fizz") && WordsCaught < 3 && Isles.Here.id == "bubble";
            golden.RemoveAll(b => b == null);
            if (!want) { foreach (var b in golden) Destroy(b.gameObject); golden.Clear(); return; }
            if (golden.Count >= 3 - WordsCaught || (wordWait -= Time.deltaTime) > 0f || hearing) return;
            var s = Isles.Named("bubble"); foreach (var b in golden) Destroy(b.gameObject); golden.Clear();
            // two of them where only a good bounce gets you, one that strolls along the beach
            Vector3 Over(float x, float y, float up) { var p = s.World(x, y); return new Vector3(p.x, Island.Height(p.x, p.y) + up, p.y); }
            var spots = new[] { (Over(-26.5f, 9f, 6.3f), 0.35f, "ga"), (Over(19f, 7f, 5.5f), 0.35f, "gb"), (Over(-13f, s.DockY + 5f, 1.7f), 3.4f, "gc") };
            foreach (var (at, drift, key) in spots) if (!Done(key)) golden.Add(WordBubble.Make(at, drift, () => { if (!Done(key)) { Mark(key); StartCoroutine(HearWord(at)); } }));
        }
        bool hearing;

        /// It pops round your ears, and there is a voice in it.
        IEnumerator HearWord(Vector3 at)
        {
            hearing = true; int n = WordsCaught; Mark("w" + (n + 1)); SaveGame.Save(); var cs = Cutscene.I; var pc = PlayerController.I;
            for (float t = 0f; t < 4f && !(pc.OnGround && t > 0.5f); t += Time.deltaTime) yield return null;
            if (cs == null || pc.Swimming) { hearing = false; yield break; }
            yield return Clear(cs); Survey(pc.transform.position, pc.transform.right, 16f);
            var y = Enter(cs, pc.transform.position + pc.transform.forward * 4f); side = pc.transform.right; y.Ahead(); y.Feel(Mood.Calm).Do(Gest.Gasp, 1.1f);
            cs.Look(Cutscene.Tone.Gold); Medium(cs, y, y.Feet + y.Front * 4f + Vector3.up);
            // what is left of it goes round your head while it speaks
            var bits = new List<Transform>(); for (int i = 0; i < 7; i++) bits.Add(WordBubble.Gold("Bit", 0.05f + 0.03f * (i % 3)));
            var ring = StartCoroutine(Ring(bits, y)); yield return cs.Hold(0.8f);
            if (n == 1) y.Look(y.Face + y.Front * 3f + Vector3.up * 2f); if (n == 2) { y.Feel(Mood.Sad); y.Do(Gest.LookDown, 3.2f); Close(cs, y, y.Face + y.Front * 3f, 1.1f); }
            yield return cs.Say(L("Marina", Letters[n]));
            y.Feel(n == 0 ? Mood.Calm : Mood.Sad); if (n < 2) { y.Do(Gest.Shrug, 1.3f); yield return cs.Hold(1.1f); } else yield return cs.Hold(1.8f);
            StopCoroutine(ring); foreach (var b in bits) { FxLibrary.Sparkle(b.position, 0.3f); Destroy(b.gameObject); } AudioHub.Play(AudioHub.Plop, 0.3f, 1.8f);
            yield return Exit(cs); SaveGame.Save(); hearing = false; wordWait = 1f;
        }
        static IEnumerator Ring(List<Transform> bits, Puppet y)
        {
            for (float t = 0f; ; t += Time.deltaTime)
            {
                for (int i = 0; i < bits.Count; i++) { float a = i * Mathf.PI * 2f / bits.Count + t * 0.8f; bits[i].position = y.Face + new Vector3(Mathf.Cos(a) * 0.85f, 0.25f + Mathf.Sin(t * 1.6f + i) * 0.22f, Mathf.Sin(a) * 0.85f); }
                yield return null;
            }
        }

        // ------------------------------------------------------------------ Suds on the beach

        IEnumerator SudsTalk(Cutscene cs, Puppet y, Puppet p, Isle here)
        {
            var sea = y.Feet + new Vector3(here.outward.x, 0f, here.outward.y) * 40f + Vector3.up * 2f; var dark = y.Feet + new Vector3(1f, 0f, -0.35f).normalized * 50f + Vector3.up * 3f; var horn = here.World(4f, 26f); var up = new Vector3(horn.x, Island.Height(horn.x, horn.y) + 4f, horn.y);
            yield return Talk(cs,
                L("Suds", "Oh! A boat! With somebody IN it!").M(Mood.Excited).G(Gest.ArmsUp),
                L("Suds", "Sorry. We mostly get driftwood.").M(Mood.Shy).G(Gest.Cover).C(Cutscene.Cut.Close),
                L("You", "What's past here?").M(Mood.Calm).C(Cutscene.Cut.Over),
                L("Suds", "Black water. I've seen the planks it sends back. Some of them had names on.").M(Mood.Worried).G(Gest.Point, dark),
                L("Suds", "No, the only way on from here is down.").M(Mood.Calm).G(Gest.Shrug).C(Cutscene.Cut.Close),
                L("You", "Down?").M(Mood.Worried).C(Cutscene.Cut.Close));
            y.Look(sea); p.Look(sea); Two(cs, y, p, 1.7f); yield return cs.Hold(1.1f);
            yield return Talk(cs,
                L("Suds", "There's a village on the sea bed. Under, it's called. You can see its lights from the dock at night.").M(Mood.Happy).C(Cutscene.Cut.Close),
                L("You", "How do you get down there?").M(Mood.Calm).C(Cutscene.Cut.Over),
                L("Suds", "In a bubble! Fizz blew them big as a house, you just walked in. She hasn't since her sister left. Nine years, that is.").M(Mood.Happy).G(Gest.Point, up),
                L("Suds", "Go up and ask her. She'll tell you the horn's broken. She tells everybody that.").M(Mood.Calm).G(Gest.Secret).C(Cutscene.Cut.Close));
        }

        // ------------------------------------------------------------------ Fizz at the horn

        /// You, Fizz and Blip by the horn. Blip stands where he is in the picture but not in the way.
        Puppet AtHorn(Cutscene cs, out Puppet y, out Puppet blip, out Vector3 horn)
        {
            var h = FindAnyObjectByType<BubbleHorn>(); horn = h != null ? h.transform.position : PlayerController.I.transform.position; var f = Meet(cs, "Fizz", out _, 1.8f); y = You; blip = null; if (f == null) return null;
            var to = Flat(y.Feet - f.Feet).normalized; blip = Cast("Blip"); if (blip != null) { var at = Spot(f.Feet, Quaternion.Euler(0f, Vector3.Dot(side, Vector3.Cross(Vector3.up, to)) > 0f ? -75f : 75f, 0f) * to, 1.7f); blip.At(at, y.Feet).Look(y).Feel(Mood.Calm); }
            return f;
        }
        void Open(Cutscene cs) { if (moved_) { cs.Dark(1f, Cutscene.Night); StartCoroutine(cs.FadeTo(0f, 0.6f)); } }

        IEnumerator FizzScene()
        {
            var cs = Cutscene.I; if (cs == null) { Mark("fizz"); asking = false; yield break; }
            yield return new WaitForSeconds(1.7f); yield return Clear(cs);
            var f = AtHorn(cs, out var y, out var b, out var horn); if (f == null) { cs.End(); asking = false; yield break; } Mark("fizz");
            var mouth = horn + Vector3.up * 5f; if (b != null) b.At(b.Feet + Flat(b.Feet - y.Feet).normalized * 1.4f, y.Feet);
            cs.Score("cue_library", 0.4f); cs.Look(Cutscene.Tone.Warm); y.Feel(Mood.Calm); f.Feel(Mood.Stern).Look(horn + Vector3.up * 2f); Open(cs);
            // the broken horn, blowing bubbles
            var e = Eye(horn + Vector3.up * 2.4f, y.Feet - horn, 8.5f, 1.4f); cs.Look(e, horn + Vector3.up * 2.9f, 50f); cs.Lit(null); cs.Hand = 0.25f; cs.Blur = 0.2f;
            for (int i = 0; i < 6; i++) { FloatBubble.Make(mouth, new Vector3(Random.Range(-1f, 1f), 1.6f, Random.Range(-1f, 1f)), Random.Range(0.2f, 0.45f), 8f); AudioHub.Play(AudioHub.Plop, 0.25f, 1.2f + i * 0.08f); yield return cs.Hold(0.32f); }
            y.Look(mouth); Two(cs, y, f, 1.7f); yield return cs.Hold(1.1f);
            yield return Talk(cs,
                L("You", "I need a bubble. A big one, to go down to Under.").M(Mood.Calm).C(Cutscene.Cut.Over),
                L("Fizz", "Can't help you. It only does little ones now.").M(Mood.Stern).G(Gest.Hips).C(Cutscene.Cut.Close));
            // a golden one drifts in over the edge of the hill, and pops between you
            var g = WordBubble.Gold("Golden", 0.42f); var end = Vector3.Lerp(y.Face, f.Face, 0.5f) + Vector3.up * 0.25f; var from = end + side * 0.9f + Vector3.up * 2.6f; Two(cs, y, f, 2.6f, 40f); cs.Focus = end; y.Look(g); f.Look(g); if (b != null) b.Look(g);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 3.2f) { g.position = Vector3.Lerp(from, end, Mathf.SmoothStep(0f, 1f, t)) + Vector3.up * Mathf.Sin(t * 9f) * 0.12f; if (cs.Skipping) break; yield return null; }
            FxLibrary.Sparkle(g.position, 1.4f); AudioHub.Play(AudioHub.Plop, 0.8f, 1.2f); Destroy(g.gameObject); y.Do(Gest.Gasp, 1f); yield return cs.Hold(0.35f);
            f.Feel(Mood.Sad); f.Turn(y.Feet); f.Look(y.Face + side * 1.2f + Vector3.down * 0.9f); Close(cs, f, y.Face, 1.1f); yield return cs.Say(L("Marina", "Fizz? It's Marina. Are you still up there?")); yield return cs.Hold(0.9f);
            yield return Talk(cs,
                L("You", "Who's Marina?").M(Mood.Worried).C(Cutscene.Cut.Close),
                L("Fizz", "Nobody. That was the wind.").M(Mood.Stern).C(Cutscene.Cut.Close));
            if (b != null)
            {
                b.At(Spot(f.Feet, y.Feet - f.Feet + side * 2f, 1.25f), y.Feet); b.Hop(0.4f); partner = "Fizz";
                yield return Talk(cs,
                    L("Blip", "It is NOT the wind! It's your SISTER! She calls you every single night!").M(Mood.Excited).G(Gest.Stomp).To("Fizz"),
                    L("Fizz", "Blip. Supper.").M(Mood.Stern).G(Gest.Point, f.Feet + side * 6f).To("Blip"),
                    L("Blip", "I HAD supper!").M(Mood.Worried).To("Fizz").C(Cutscene.Cut.Close));
                // Fizz goes back to polishing something that is already clean
                f.WalkTo(Spot(f.Feet, horn - f.Feet, 2.2f), 1.5f); f.Feel(Mood.Sad); Two(cs, y, b, 2.4f, 42f); yield return cs.Hold(1.9f); f.Look(horn + Vector3.up); partner = "Blip";
                yield return Talk(cs,
                    L("Blip", "They had a big fight, and Marina went to live down there. Fizz never answers her. Not once.").M(Mood.Worried).G(Gest.Secret).To("You").C(Cutscene.Cut.Close),
                    L("Blip", "There's three more gold ones on the island. If Fizz knew what they said, I bet she'd answer!").M(Mood.Excited).To("You").C(Cutscene.Cut.Close),
                    L("Blip", "But they're so high, and I'm so...").M(Mood.Shy).G(Gest.LookDown).To("You").C(Cutscene.Cut.Close),
                    L("Blip", "YOU could get them!").M(Mood.Excited).G(Gest.ArmsUp).To("You").C(Cutscene.Cut.Over));
                y.Feel(Mood.Happy).Do(Gest.Nod, 1.4f); Close(cs, y, b.Face); yield return cs.Hold(1.2f);
            }
            yield return Exit(cs, mouth); asking = false; News("");
        }

        IEnumerator WordsScene()
        {
            var cs = Cutscene.I; if (cs == null) { Mark("words"); asking = false; yield break; }
            yield return new WaitForSeconds(1.7f); yield return Clear(cs);
            var f = AtHorn(cs, out var y, out var b, out var horn); if (f == null) { cs.End(); asking = false; yield break; } Mark("words"); if (b != null) b.At(b.Feet + Flat(b.Feet - y.Feet).normalized * 1.6f, y.Feet);
            cs.Score("cue_hum", 0.5f); cs.Look(Cutscene.Tone.Warm); Two(cs, y, f, 1.8f); Open(cs); f.Feel(Mood.Calm); yield return cs.Hold(1.4f);
            yield return Talk(cs,
                L("Fizz", "You've got soap on your nose.").M(Mood.Calm).C(Cutscene.Cut.Over),
                L("You", "Marina kept your cup.").M(Mood.Calm).C(Cutscene.Cut.Close));
            f.Feel(Mood.Sad); f.Ahead(); Close(cs, f, y.Face, 1.1f); yield return cs.Hold(2.2f);
            yield return Talk(cs,
                L("Fizz", "...The blue one?").M(Mood.Sad).C(Cutscene.Cut.Keep),
                L("You", "She isn't cross about the fight. She misses you.").M(Mood.Calm).C(Cutscene.Cut.Close),
                L("Fizz", "...She said that? After what I said to her?").M(Mood.Shy).G(Gest.LookDown).C(Cutscene.Cut.Close));
            // one more comes up over the hill, all by itself
            var g = WordBubble.Gold("Golden", 0.42f); var end = f.Face + side * 1.1f + Vector3.up * 0.15f + Flat(y.Face - f.Face).normalized * 0.5f; var from = end + side * 3.4f + Vector3.up * 1.2f; Two(cs, y, f, 2.2f, 38f); f.Look(g); y.Look(g);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 3.4f) { g.position = Vector3.Lerp(from, end, Mathf.SmoothStep(0f, 1f, t)) + Vector3.up * Mathf.Sin(t * 8f) * 0.1f; if (cs.Skipping) break; yield return null; }
            f.Do(Gest.Reach, 2f, g.position); Close(cs, f, g.position, 1f); yield return cs.Hold(0.9f); FxLibrary.Sparkle(g.position, 1.2f); AudioHub.Play(AudioHub.Plop, 0.6f, 1.3f); Destroy(g.gameObject);
            yield return cs.Say(L("Marina", "Fizz? Are you still cross with me?")); yield return cs.Hold(1.8f);
            // she sits down. This is going to take a while
            f.Do(Gest.Sigh, 2f); Cutscene.Sfx("sfx_sigh", 0.5f, 1f); yield return cs.Hold(1.5f);
            var sea = f.Feet + new Vector3(Isles.Named("bubble").outward.x, 0f, Isles.Named("bubble").outward.y) * 40f; f.Look(sea); y.Look(f);
            yield return Talk(cs,
                L("Fizz", "Cross? With HER?").M(Mood.Sad).C(Cutscene.Cut.Close),
                L("Fizz", "She only wanted to visit home. One week. And I...").M(Mood.Sad).G(Gest.LookDown).C(Cutscene.Cut.Close));
            yield return Quarrel(cs, f, y, b);
            yield return Talk(cs,
                L("Fizz", "You can't blow when you're cross. It wobbled, all the way down.").M(Mood.Sad).C(Cutscene.Cut.Close),
                L("You", "But she got there.").M(Mood.Calm).C(Cutscene.Cut.Close),
                L("Fizz", "She did. And I was too ashamed to answer. Then it was a year. Then it was nine.").M(Mood.Sad).C(Cutscene.Cut.Over),
                L("You", "Blow one now. I'll take your answer down to her.").M(Mood.Happy).C(Cutscene.Cut.Close));
            yield return cs.Hold(0.9f); f.HoldL = new Vector3(-58f, 0f, 12f); f.HoldR = new Vector3(-58f, 0f, -12f); f.Look(f.Face + f.Front * 0.6f + Vector3.down * 0.7f); Close(cs, f, y.Face, 0.85f);
            yield return Talk(cs,
                L("Fizz", "With these? They've shaken ever since. Anything bigger than a bucket goes pop.").M(Mood.Sad).C(Cutscene.Cut.Keep),
                L("Fizz", "There's nothing wrong with the horn. It's me.").M(Mood.Calm).C(Cutscene.Cut.Keep));
            f.HoldL = f.HoldR = null; y.Feel(Mood.Sad); Close(cs, y, f.Face, 1.1f); yield return cs.Hold(1.7f);
            if (b != null)
            {
                b.At(Spot(f.Feet, y.Feet - f.Feet + side * 2f, 1.3f), f.Feet); b.Hop(0.35f); partner = "Fizz";
                yield return Talk(cs,
                    L("Blip", "Maybe it's the SOAP! Fresh soap wouldn't wobble!").M(Mood.Excited).G(Gest.ArmsUp).To("Fizz"),
                    L("Fizz", "It isn't the soap, Blip.").M(Mood.Weary).To("Blip").C(Cutscene.Cut.Close),
                    L("Blip", "It's really OLD soap. Can't we just try? Please?").M(Mood.Worried).G(Gest.Secret).To("Fizz").C(Cutscene.Cut.Close));
            }
            f.Look(b != null ? b : y); Close(cs, f, y.Face); yield return cs.Hold(1.4f); f.Do(Gest.Sigh, 1.5f); partner = "Fizz";
            yield return Talk(cs,
                L("Fizz", "...Bring me three Soap Breams, then. They make the best soap.").M(Mood.Weary).To("You").C(Cutscene.Cut.Over),
                L("Fizz", "One try. And then you'll both see that it's my paws.").M(Mood.Stern).G(Gest.Hips).To("You").C(Cutscene.Cut.Close));
            if (b != null) { b.Feel(Mood.Excited).Hop(0.45f); Two(cs, b, y, 1.4f); y.Do(Gest.Laugh, 1.3f); yield return cs.Hold(1.4f); }
            yield return Exit(cs, f.Face); asking = false; News("");
        }

        /// Nine years ago on the beach: what Fizz said, and the bubble that wobbled. Everybody is back at the horn afterwards.
        IEnumerator Quarrel(Cutscene cs, Puppet f, Puppet y, Puppet b)
        {
            if (cs.Skipping) yield break;
            // her island is far off and asleep (IsleDetail): wake only her, for as long as this lasts
            GameObject woken = null; if (Villager.Named("Marina") == null) foreach (var v in FindObjectsByType<Villager>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (v.who == "Marina") { woken = v.gameObject; woken.SetActive(true); }
            var m = Cast("Marina"); if (m == null) yield break;
            Vector3 fAt = f.Feet, fTo = f.Feet + f.Front, side0 = side; var pale = new Color(1f, 0.93f, 0.8f);
            yield return cs.FadeTo(1f, 0.7f, pale); cs.Look(Cutscene.Tone.Dusty);
            Beachside(out var at, out var d); side = Vector3.Cross(Vector3.up, d); Vector3 P(float ahead, float across) => Puppet.Ground(at + d * ahead + side * across + Vector3.up);
            f.At(P(-2.2f, -0.8f), P(-0.4f, 0.6f)); m.At(P(-0.4f, 0.6f), f.Feet); Survey(at, side, 26f); partner = "Fizz"; framed = null; f.Look(m).Feel(Mood.Stern); m.Look(f).Feel(Mood.Worried);
            Two(cs, f, m, 1.8f); yield return cs.FadeTo(0f, 0.7f); yield return cs.Hold(0.5f);
            yield return Talk(cs,
                L("Marina", "It's only a week, Fizz. I want to see home.").M(Mood.Worried).To("Fizz").C(Cutscene.Cut.Close),
                L("Fizz", "Then GO! And don't bother coming back!").M(Mood.Stern).G(Gest.Stomp).To("Marina").C(Cutscene.Cut.Close));
            m.Feel(Mood.Sad).Do(Gest.LookDown, 2f); Close(cs, m, f.Face, 1.05f); yield return cs.Hold(1.6f);
            // she goes, in the bubble Fizz blew while she was cross
            yield return cs.FadeTo(1f, 0.35f, pale); m.Pinned = true; var c0 = at + d * 6.5f; c0.y = 1.1f; var big = FloatBubble.Plain("Wobbler", 2f); m.At(c0 + Vector3.down * 1.5f, c0 + d * 5f, false); m.Ahead();
            f.At(P(0.2f, -0.4f), c0); f.Turn(c0).Look(big).Feel(Mood.Stern); cs.Look(at - d * 4.5f + side * 3.4f + Vector3.up * 2.3f, c0 + Vector3.up * 0.2f, 50f); cs.Lit(null); cs.Blur = 0.1f; cs.Hand = 0.35f;
            void Wobble(Vector3 c, float t, float k) { float j = Mathf.Sin(t * 13f) * Mathf.Lerp(0.05f, 0.17f, k); big.position = c; big.localScale = new Vector3(1f + j, 1f - j, 1f + j * 0.5f) * 4f; m.transform.position = c + Vector3.down * 1.5f; }
            StartCoroutine(cs.FadeTo(0f, 0.5f));
            for (float t = 0f; t < 3.8f && !cs.Skipping; t += Time.deltaTime) { float k = t / 3.8f; Wobble(c0 + d * (k * k * 9f) + side * (Mathf.Sin(t * 2.1f) * 0.4f), t, k * 0.5f); yield return null; }
            f.Feel(Mood.Worried).Do(Gest.Reach, 3f, big.position); Close(cs, f, big.position, 1f); AudioHub.Play(AudioHub.Whoosh, 0.4f, 0.6f); yield return cs.Say(L("Fizz", "Marina? Marina, it's wobbling!"));
            // far out over the deep it goes under, and there is nothing Fizz can do
            f.Feel(Mood.Sad); cs.Look(at - d * 5f + side * 2.2f + Vector3.up * 2.4f, at + d * 34f + Vector3.up * 0.6f, 30f); cs.Lit(null); cs.Blur = 0.1f;
            for (float t = 0f; t < 4.4f && !cs.Skipping; t += Time.deltaTime) { float k = t / 4.4f; var c = at + d * (34f + k * 4f) + side * (Mathf.Sin(t * 2.1f) * 0.4f); c.y = 1f - k * k * 6f; Wobble(c, t, 1f); if (k < 0.7f && Random.value < Time.deltaTime * 6f) FxLibrary.Splash(new Vector3(c.x, 0f, c.z) + Random.insideUnitSphere, 0.4f); yield return null; }
            yield return cs.Hold(1.4f);
            yield return cs.FadeTo(1f, 0.7f, pale); Destroy(big.gameObject); m.Release(); if (woken != null) woken.SetActive(false);
            // and now again
            side = side0; f.At(fAt, fTo); Survey(fAt, side, 24f); partner = "Fizz"; framed = null; f.Look(y).Feel(Mood.Sad); y.Look(f).Feel(Mood.Sad); if (b != null) b.Look(f); cs.Look(Cutscene.Tone.Warm);
            Two(cs, y, f, 1.8f); yield return cs.FadeTo(0f, 0.7f); yield return cs.Hold(0.6f);
        }

        // ------------------------------------------------------------------ the soap

        IEnumerator SoapScene()
        {
            var cs = Cutscene.I; var fish = FishTable.Find(Soap); for (int i = 0; i < SoapNeed; i++) GameLoop.I.Bag.TakeOne(fish); Mark("soap"); SaveGame.Save();
            if (cs == null) { asking = false; yield break; }
            yield return new WaitForSeconds(1.7f); yield return Clear(cs);
            var f = AtHorn(cs, out var y, out var b, out var horn); if (f == null) { cs.End(); asking = false; yield break; }
            var foam = new GameObject("Foam").transform; var hub = Vector3.Lerp(horn, f.Feet, 0.45f); hub = Puppet.Ground(hub + Vector3.up); var open = Flat(y.Feet - horn).normalized;
            var pot = new GameObject("Pot").transform; pot.SetParent(foam, false); pot.position = Spot(f.Feet, horn - f.Feet + side, 1.15f, 0.2f);
            PropKit.Part(pot, PrimitiveType.Sphere, new Vector3(0f, 0.36f, 0f), new Vector3(0.95f, 0.78f, 0.95f), Vector3.zero, new Color(0.32f, 0.5f, 0.66f)); PropKit.Part(pot, PrimitiveType.Cylinder, new Vector3(0f, 0.7f, 0f), new Vector3(0.82f, 0.05f, 0.82f), Vector3.zero, new Color(0.24f, 0.4f, 0.56f)); var soup = PropKit.Part(pot, PrimitiveType.Sphere, new Vector3(0f, 0.72f, 0f), new Vector3(0.68f, 0.16f, 0.68f), Vector3.zero, new Color(0.95f, 0.98f, 1f), false);
            if (b != null) { b.At(Spot(pot.position, f.Feet - pot.position + side * 1.5f, 0.95f, 0.2f), pot.position).Look(pot.position + Vector3.up * 0.7f); }
            cs.Score("cue_strange", 0.45f); cs.Look(Cutscene.Tone.Warm); f.Look(pot.position + Vector3.up * 0.7f).Feel(Mood.Stern); y.Look(pot.position + Vector3.up * 0.7f); Crane(cs, pot.position + Vector3.up * 0.8f, open + side, 4.6f, 1f, 1.8f, 3f, 42f); Open(cs); yield return cs.Hold(1.7f);
            // three sneezes, three drops
            for (int i = 0; i < 3; i++) { FxLibrary.Splash(pot.position + Vector3.up * 0.8f, 0.25f); AudioHub.Play(AudioHub.Plop, 0.6f, 1.3f + i * 0.12f); soup.transform.localScale += Vector3.up * 0.05f; yield return cs.Hold(0.5f); }
            partner = "Blip"; yield return Talk(cs, L("Fizz", "One drop each. ONE.").M(Mood.Stern).G(Gest.Hips).To("Blip").C(Cutscene.Cut.Close));
            if (b != null)
            {
                b.Do(Gest.Reach, 1.6f, pot.position); Close(cs, b, pot.position, 0.8f); yield return cs.Hold(0.9f);
                cs.Look(pot.position + (open + side).normalized * 3.4f + Vector3.up * 1.3f, pot.position + Vector3.up * 0.6f, 40f); cs.Lit(null);
                var axis = Vector3.Cross(Vector3.up, Flat(horn - pot.position).normalized); for (float t = 0f; t < 1f; t += Time.deltaTime / 0.55f) { pot.rotation = Quaternion.AngleAxis(Mathf.SmoothStep(0f, 104f, t), axis); yield return null; }
                AudioHub.Play(AudioHub.Thud, 0.7f, 1.2f); AudioHub.Play(AudioHub.Splash, 0.8f, 1.1f); soup.SetActive(false); f.Do(Gest.Gasp, 1.2f); y.Do(Gest.Gasp, 1f);
                yield return Talk(cs, L("Blip", "...Whoops.").M(Mood.Shy).G(Gest.Cover).C(Cutscene.Cut.Close));
            }
            // the horn swallows, thinks about it, and gives everything back
            cs.Look(Eye(horn + Vector3.up * 2f, open, 9f, 1.2f), horn + Vector3.up * 2.6f, 52f); cs.Lit(null); cs.Blur = 0.15f;
            for (int i = 0; i < 4; i++) { AudioHub.Play(AudioHub.Thud, 0.35f + i * 0.12f, 0.8f - i * 0.05f); PlayerController.Shake(0.1f + i * 0.06f); AllLook(horn + Vector3.up * 4f); yield return cs.Hold(0.42f - i * 0.05f); }
            AudioHub.Play(AudioHub.Whoosh, 1f, 0.6f); AudioHub.Play(AudioHub.Splash, 0.8f, 1.5f); PlayerController.Shake(0.5f); var blob = new List<(Transform t, float size, float when, Vector3 from, Vector3 to)>(); var white = new Color(0.96f, 0.985f, 1f);
            for (int i = 0; i < 96; i++)
            {
                float a = i * 2.4f, r = 0.8f + Mathf.Sqrt(i) * 0.95f; var to = Puppet.Ground(hub + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r + Vector3.up); float size = Random.Range(0.8f, 1.7f) * Mathf.Lerp(1.1f, 0.6f, i / 96f); bool clear = true;
                foreach (var p in Puppet.All) if (Flat(p.Feet - to).magnitude < 0.55f + size * 0.4f) clear = false; if (!clear) size *= 0.45f;
                var g = PropKit.Part(foam, PrimitiveType.Sphere, Vector3.zero, Vector3.zero, Vector3.zero, i % 5 == 0 ? new Color(1f, 0.93f, 0.97f) : i % 7 == 0 ? new Color(0.88f, 0.97f, 1f) : white, false); for (int c = 0; c < 3; c++) { float h = c * 2.1f + i; PropKit.Part(g.transform, PrimitiveType.Sphere, new Vector3(Mathf.Cos(h) * 0.42f, 0.12f + 0.09f * c, Mathf.Sin(h) * 0.42f), Vector3.one * (0.72f - 0.12f * c), Vector3.zero, white, false); } blob.Add((g.transform, size, i * 0.018f + Random.value * 0.2f, horn + Vector3.up * 4.8f, to));
            }
            bool cut = false;
            for (float t = 0f; t < 3.6f; t += Time.deltaTime)
            {
                foreach (var o in blob) { float k = Mathf.Clamp01((t - o.when) / 0.9f); o.t.position = Vector3.Lerp(o.from, o.to, k) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * 2.6f); o.t.localScale = new Vector3(1f, 0.85f, 1f) * (o.size * Mathf.SmoothStep(0.15f, 1f, k)); }
                if (t < 2.2f && Random.value < Time.deltaTime * 14f) FloatBubble.Make(horn + Vector3.up * 4.8f, Random.insideUnitSphere * 2.5f + Vector3.up * 2f, Random.Range(0.1f, 0.35f), 9f);
                if (!cut && t > 1.5f) { cut = true; Crane(cs, hub + Vector3.up * 1.2f, open, 9f, 3.4f, 5f, 3f, 50f, 20f); }
                yield return null;
            }
            // Suds, from somewhere underneath
            var s = Cast("Suds"); if (s != null) { s.At(Spot(f.Feet, y.Feet - f.Feet + side * 1.4f, 2.3f), f.Feet).Feel(Mood.Excited); s.Hop(0.4f); }
            foreach (var p in Puppet.All) { var hat = PropKit.Part(p.head, PrimitiveType.Sphere, new Vector3(0f, 0.62f, 0f) * p.size, new Vector3(0.5f, 0.26f, 0.5f) * p.size, new Vector3(0f, 0f, 8f), white, false); p.held.Add(hat); }
            partner = "Fizz";
            if (s != null) yield return Talk(cs,
                L("Suds", "WHO LEFT THE...").M(Mood.Stern).G(Gest.Stomp).To("Fizz"),
                L("Suds", "...oh. It's warm.").M(Mood.Happy).To("Fizz").C(Cutscene.Cut.Close));
            y.Feel(Mood.Happy).Do(Gest.Laugh, 2.2f); Two(cs, y, f, 1.7f); yield return cs.Hold(1f); f.Feel(Mood.Happy).Do(Gest.Laugh, 1.9f); Cutscene.Sfx("sfx_giggle", 0.6f, 0.8f); Close(cs, f, y.Face, 1.05f); yield return cs.Hold(1.7f);
            if (b != null) yield return Talk(cs,
                L("Blip", "You LAUGHED!").M(Mood.Excited).G(Gest.Clap).To("Fizz").C(Cutscene.Cut.Close),
                L("Fizz", "I did not.").M(Mood.Stern).To("Blip").C(Cutscene.Cut.Close));
            // so then, with new soap: she takes a breath
            cs.Score("cue_hum", 0.45f); var mouth = horn + Vector3.up * 4.9f; f.WalkTo(Spot(horn, f.Feet - horn, 1.5f), 1.6f); yield return cs.Hold(1.2f); f.Feel(Mood.Worried).Look(mouth); Medium(cs, f, y.Face); f.Do(Gest.Offer, 2.4f); yield return cs.Hold(1.3f);
            var big = FloatBubble.Plain("Test", 0.1f); AllLook(mouth); cs.Look(Eye(horn + Vector3.up * 3f, open + side * 0.4f, 11.5f, 0.2f), horn + Vector3.up * 4.3f, 50f); cs.Lit(null); AudioHub.Play(AudioHub.Whoosh, 0.5f, 0.7f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 4.6f)
            {
                float r = Mathf.Lerp(0.12f, 1.55f, Mathf.SmoothStep(0f, 1f, t)), j = Mathf.Sin(t * 46f) * Mathf.InverseLerp(0.45f, 1f, t) * 0.2f; big.localScale = new Vector3(1f + j, 1f - j, 1f + j * 0.5f) * (r * 2f); big.position = mouth + Vector3.up * r * 0.9f + side * j;
                if (cs.Skipping) break; yield return null;
            }
            FxLibrary.Sparkle(big.position, 3f); AudioHub.Play(AudioHub.Plop, 1f, 0.6f); Destroy(big.gameObject); foreach (var p in Puppet.All) p.Do(Gest.Gasp, 0.9f); yield return cs.Hold(1f);
            y.At(Spot(f.Feet, y.Feet - f.Feet, 1.8f), f.Feet); f.Look(y).Turn(y.Feet); f.Feel(Mood.Sad).Do(Gest.LookDown, 2f); Close(cs, f, y.Face); yield return cs.Hold(1.3f); partner = "Fizz";
            yield return Talk(cs,
                L("Fizz", "There. It isn't the soap. It's my paws.").M(Mood.Sad).To("You").C(Cutscene.Cut.Over),
                L("Fizz", "It needs one long, steady breath, and I haven't got one. Nobody here has.").M(Mood.Sad).G(Gest.Shake).To("You").C(Cutscene.Cut.Close));
            // and far out, somebody clears a very large throat
            var o2 = Isles.Named("bubble"); var rim = o2.World(0f, -o2.radius - 34f); var eye2 = new Vector3(rim.x, 2.6f, rim.y); var out2 = new Vector3(o2.outward.x, 0f, o2.outward.y);
            Cutscene.Sfx("sfx_whale", 0.9f); yield return cs.Hold(0.5f); AllLook(f.Feet + out2 * 60f); Two(cs, f, y, 1.6f); foreach (var p in Puppet.All) p.Feel(Mood.Calm); yield return cs.Hold(1.5f);
            cs.Look(eye2, eye2 + out2 * 40f, 40f, out2 * 0.5f); cs.Lit(null); cs.Blur = 0f; for (int i = 0; i < 4; i++) { FxLibrary.Water(eye2 + out2 * 17f + Vector3.down * 2.5f, 40); yield return cs.Hold(0.3f); } AudioHub.Play(AudioHub.Splash, 0.4f, 1.2f); yield return cs.Hold(1.2f);
            if (b != null) yield return Talk(cs, L("Blip", "...SHE does.").M(Mood.Excited).G(Gest.Point, f.Feet + out2 * 40f + Vector3.up * 2f).To("Fizz"));
            f.Look(y); Close(cs, f, y.Face); f.Feel(Mood.Worried); yield return cs.Hold(1.6f);
            yield return Talk(cs,
                L("Fizz", "The old whale? No. No, no. She's as old as the hill.").M(Mood.Worried).G(Gest.Shake).To("You").C(Cutscene.Cut.Close),
                L("Fizz", "She'd have the breath for it. But she never holds still. She thinks everything's a game.").M(Mood.Calm).To("You").C(Cutscene.Cut.Over),
                L("Fizz", "You'd have to play with her till she's tired. With a ROD. Off the end of the dock, where it's deep.").M(Mood.Worried).G(Gest.Shrug).To("You").C(Cutscene.Cut.Close));
            y.Feel(Mood.Proud).Do(Gest.Nod, 1.5f); Hero(cs, y, f.Face); yield return cs.Hold(1.5f); f.Do(Gest.Sigh, 1.4f); if (b != null) { b.Feel(Mood.Excited).Hop(0.5f); } Two(cs, f, y, 1.6f); yield return cs.Hold(1.2f);
            if (cs.Fade < 0.9f) yield return cs.FadeTo(1f, 0.5f, Cutscene.Night); Destroy(foam.gameObject); yield return Exit(cs, horn); asking = false; News("");
        }

        // ------------------------------------------------------------------ the whale

        /// Is she down there? Only while somebody needs her breath, and only from the end of the dock, where the water is deep enough for her.
        public bool WhaleCast(Vector3 p, WaterZone zone)
        {
            if (zone != WaterZone.Bubble || !Done("soap") || Done("whale") || Isles.Here.id != "bubble" || Boat.I != null && Boat.I.Aboard) return false;
            var pc = PlayerController.I.transform.position; return Along(pc) > 16f && Flat(pc - Planks(Along(pc), 0f)).magnitude < 2.6f && Flat(p - pc).magnitude > 4f && Island.Height(p.x, p.z) < -1.5f;
        }

        /// Bubble Isle's dock: how many metres along it a spot is (it is 23 long) ...
        public static float Along(Vector3 p) { var s = Isles.Named("bubble"); var r = s.World(0f, s.DockY); return Vector2.Dot(new Vector2(p.x, p.z) - r, s.outward); }
        /// ... and a spot on its planks, so far along and so far to the side.
        public static Vector3 Planks(float along, float across) { var s = Isles.Named("bubble"); var r = s.World(0f, s.DockY) + s.outward * along + new Vector2(s.outward.y, -s.outward.x) * across; return Puppet.Ground(new Vector3(r.x, 2f, r.y)); }

        public IEnumerator WhaleFilm(Cutscene cs, Whale w, Vector3 middle, Vector3 dir, Vector3 right)
        {
            Survey(middle, right, 30f); var y = Enter(cs, middle); y.Pinned = true; y.Look(middle); var b = Cast("Blip"); if (b != null) b.Look(middle).Feel(Mood.Excited); moved_ = false;
            Vector3 At(float ahead, float across, float up) { var p = y.Feet + dir * ahead + right * across; p.y = Mathf.Max(up, Island.Height(p.x, p.z) + 0.7f); return p; }
            if (Spoiled(middle + Vector3.up, At(-3f, -2.4f, 2f)) < Spoiled(middle + Vector3.up, At(-3f, 2.4f, 2f))) right = -right; side = right;
            cs.Score("cue_hum", 0.35f); cs.Look(Cutscene.Tone.Gold);
            // the float. Nothing at all happens to it
            var f = FishingController.I != null ? FishingController.I.CastPoint : middle; f.y = 0f; cs.Look(f + right * 1.9f - dir * 1.7f + Vector3.up * 0.7f, f + Vector3.up * 0.1f, 32f); cs.Lit(null); cs.Blur = 0.7f; yield return new WaitForSeconds(1.5f);
            Close(cs, y, middle, 1f); yield return new WaitForSeconds(0.9f);
            // then the water under it goes dark, and keeps on going dark
            w.Place(middle + dir * 13f, middle); w.Still = true; cs.Look(f - dir * 6f + right * 3f + Vector3.up * 6.5f, f + dir * 3f, 54f); cs.Blur = 0f; AudioHub.Play(AudioHub.Thud, 0.35f, 0.4f);
            w.Weary = false; w.Still = false; w.Beach(f); w.Weary = false; w.Depth = 0.32f; w.SwimTo(f - dir * 1f); for (float t = 0f; t < 2.6f; t += Time.deltaTime) { if (t > 1.6f) w.SwimTo(middle + right * 9f); yield return null; }
            for (int i = 0; i < 3; i++) FloatBubble.Make(f + Random.insideUnitSphere, Vector3.up * 1.5f, 0.3f, 4f); AudioHub.Play(AudioHub.Plop, 0.7f, 0.6f);
            Two(cs, y, y, 3f, 40f); y.Do(Gest.LookDown, 1.2f); if (b != null) { Two(cs, y, b, 1.8f, 40f); } yield return new WaitForSeconds(1.3f);
            // an eye the size of a plate comes up, right in front of you
            var near = middle - dir * 2f + right * 0.5f; near.y = 0f; w.Place(near, near + right * 5f); w.Still = true; FxLibrary.Splash(near, 2f); AudioHub.Play(AudioHub.Splash, 0.7f, 0.6f);
            var ey = w.EyeOn(y.Face); cs.Look(ey - dir * 2.6f + right * 0.6f + Vector3.up * 0.55f, ey, 36f); cs.Focus = ey; cs.Blur = 0.5f; y.Look(ey); yield return new WaitForSeconds(1.7f);
            Close(cs, y, ey, 1.2f); y.Feel(Mood.Calm).Do(Gest.Wave, 1.6f); yield return new WaitForSeconds(1.5f);
            // she sneezes
            cs.Look(At(-2.6f, 2.8f, 2.4f), near + Vector3.up * 1f, 40f); cs.Blur = 0.15f; cs.Hand = 0.6f; yield return new WaitForSeconds(0.5f); Cutscene.Sfx("sfx_whale", 0.6f, 1.35f); yield return new WaitForSeconds(0.55f);
            for (int i = 0; i < 4; i++) { w.Breathe(9); FxLibrary.Splash(y.Feet + dir * 1.5f, 1f); PlayerController.Shake(0.25f); yield return new WaitForSeconds(0.13f); } y.Do(Gest.Cover, 1.3f); if (b != null) b.Do(Gest.Laugh, 2f); yield return new WaitForSeconds(1.1f);
            // and now she has seen the line
            w.Still = false; w.Weary = false; w.Beach(middle); w.Weary = false; w.Leap(2.1f, 5.4f, middle + dir * 6f - right * 6f); cs.Look(At(-3.4f, 1.6f, 1f), near + Vector3.up * 3f, 50f); cs.Follow(() => Vector3.Lerp(middle, w.Head, 0.6f) + Vector3.up * 1.6f); cs.Hand = 0.9f; Cutscene.Sfx("sfx_whale", 1f, 1.1f);
            for (float k = 0f; k < 2.6f; k += Time.deltaTime) { y.Look(w.Head); yield return null; }
            y.Feel(Mood.Stern); Hero(cs, y, middle); y.Do(Gest.Offer, 1.5f); yield return new WaitForSeconds(1.2f); cs.Score(null); w.Rise(middle, 0.7f); PlayerController.I.LookAtPoint(middle + Vector3.up * 1.2f);
        }

        // ------------------------------------------------------------------ the breath, and the way down

        /// A bit of beach beside the dock with deep water in front of it.
        public static void Beachside(out Vector3 beach, out Vector3 water)
        {
            var s = Isles.Named("bubble"); float y = s.DockY + 7f; while (y > -s.radius - 14f) { var q = s.World(-12f, y); if (Island.Height(q.x, q.y) < 0.75f) break; y -= 0.25f; }
            var a = s.World(-12f, y); beach = new Vector3(a.x, Island.Height(a.x, a.y), a.y); water = new Vector3(s.outward.x, 0f, s.outward.y);
        }

        IEnumerator HornScene()
        {
            var cs = Cutscene.I; Mark("whale"); SaveGame.Save(); if (cs == null) { Mark("dive"); asking = false; yield break; }
            yield return new WaitForSeconds(asking ? 1.7f : 1.4f); yield return Clear(cs); asking = true;
            cs.Begin(); yield return cs.FadeTo(1f, 0.6f, Cutscene.Night); if (Whale.I != null) Destroy(Whale.I.gameObject);
            Beachside(out var at, out var d); var beach = at; var pc = PlayerController.I; pc.Warp(at - d * 2f + Vector3.up * 0.2f, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg); yield return new WaitForSeconds(0.7f);
            at = Planks(21.6f, 0f);      // first at the end of the dock, where she can come close
            side = Vector3.Cross(Vector3.up, d); Survey(at, side, 30f); var y = Enter(cs, at + d * 9f); y.Pinned = false; Vector3 P(float ahead, float across) => Puppet.Ground(at + d * ahead + side * across + Vector3.up);
            var sea = d; float bay = Whale.Deep(beach, ref sea) + 3f; var w = Whale.Create(at + d * 11f, 0f); w.Place(at + d * 11f, at); w.Still = true; var nose = at + d * 7f;
            var f = Cast("Fizz"); var b = Cast("Blip"); var s = Cast("Suds"); y.At(P(-1.6f, 0.2f), nose); if (b != null) b.At(P(-0.5f, 1.1f), nose).Feel(Mood.Excited); if (f != null) f.At(P(-6.5f, -0.5f), nose).Feel(Mood.Worried);
            foreach (var p in Puppet.All) p.Look(w.EyeOn(p.Face)); if (f != null) f.Look(w.transform.position); cs.Look(Cutscene.Tone.Gold);
            // she lies there puffing, very pleased with herself
            cs.Look(at + d * 7.5f + side * 13f + Vector3.up * 1.4f, at + d * 6f + Vector3.up * 0.5f, 46f, d * 0.25f); cs.Lit(null); cs.Hand = 0.25f; cs.Blur = 0.15f; yield return cs.FadeTo(0f, 0.8f); w.Breathe(5); yield return cs.Hold(1.9f);
            y.Feel(Mood.Happy); y.WalkTo(P(0.5f, 0.3f), 1.4f); y.Look(w.EyeOn(y.Face)); yield return cs.Hold(1.2f); Close(cs, y, nose, 1.05f); y.Do(Gest.Wave, 2f); yield return cs.Hold(1.6f); partner = "Fizz"; framed = null;
            if (f == null) { yield return Dive(cs, w); yield break; }
            f.WalkTo(P(-0.2f, -1.1f), 2f);
            yield return Talk(cs, L("Blip", "Fizz! FIZZ! We GOT her!").M(Mood.Excited).G(Gest.ArmsUp).To("Fizz"), L("Fizz", "Don't you dare shout at her.").M(Mood.Stern).To("Blip"));
            // nobody says anything for a moment. Then Fizz hums
            cs.Score("cue_hum", 0.75f); y.Feel(Mood.Calm).Look(f); if (b != null) b.Feel(Mood.Calm).Look(f); f.Feel(Mood.Shy).Look(w.EyeOn(f.Face)); f.Turn(nose); Close(cs, f, nose, 1f); yield return cs.Hold(4.2f);
            var eye = w.EyeOn(f.Face); cs.Look(eye - d * 1.7f + w.Out(f.Face) * 2.1f + Vector3.up * 0.45f, eye, 36f); cs.Focus = eye; cs.Lit(null); cs.Blur = 0.5f; yield return cs.Hold(2.4f); Cutscene.Sfx("sfx_whale", 0.7f); w.Breathe(3); yield return cs.Hold(1.7f); f.Do(Gest.Gasp, 1.2f); y.Look(w.EyeOn(y.Face));
            yield return Talk(cs,
                L("Fizz", "Marina and I used to sing that off the end of the dock.").M(Mood.Happy).To("You").C(Cutscene.Cut.Close),
                L("Fizz", "She's the only one who ever joined in.").M(Mood.Happy).To("You").C(Cutscene.Cut.Over));
            yield return cs.FadeTo(1f, 0.5f, Cutscene.Night);
            // the horn has come down to the beach, and she waits out in the bay
            at = beach; nose = at + d * (bay - 4f); Survey(at, side, 30f);
            var src = FindAnyObjectByType<BubbleHorn>(); var horn = new GameObject("HornOnBeach").transform; if (src != null) foreach (var mf in src.GetComponentsInChildren<MeshFilter>()) { var g = new GameObject(mf.name); g.transform.SetParent(horn, false); g.transform.localPosition = src.transform.InverseTransformPoint(mf.transform.position); g.transform.localRotation = Quaternion.Inverse(src.transform.rotation) * mf.transform.rotation; g.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh; g.AddComponent<MeshRenderer>().sharedMaterials = mf.GetComponent<MeshRenderer>().sharedMaterials; }
            horn.localScale = Vector3.one * 1f; horn.position = P(1.6f, -4.2f) + Vector3.down * 0.1f; horn.rotation = Quaternion.LookRotation(-side); var top = horn.position + Vector3.up * 3.6f;
            if (s != null) s.At(P(-1.7f, -1.1f), y.Feet).Feel(Mood.Weary); f.At(P(0.7f, -2.4f), nose).Feel(Mood.Worried); y.At(P(-0.3f, 0.7f), nose); if (b != null) b.At(P(0.4f, 2f), nose).Feel(Mood.Excited); AllLook(horn.position + Vector3.up * 2f); w.Place(at + d * bay - side * 2f, horn.position); w.Still = true;
            cs.Look(at - d * 3f + side * 7.5f + Vector3.up * 2.2f, at + d * 6.5f - side * 1.5f + Vector3.up * 1.2f, 54f, -side * 0.2f); cs.Lit(null); cs.Blur = 0.15f; yield return cs.FadeTo(0f, 0.6f); yield return cs.Hold(1.3f);
            if (s != null) yield return Talk(cs,
                L("Suds", "We carried it. All the way down. I'm fine. Nobody asked.").M(Mood.Weary).G(Gest.Sigh).To("Fizz").C(Cutscene.Cut.Keep),
                L("Fizz", "Hush. Everybody hush.").M(Mood.Worried).To("Suds").C(Cutscene.Cut.Close));
            // one long breath
            f.Look(w.EyeOn(f.Face)); Close(cs, f, nose, 1.05f); yield return cs.Hold(1.1f); eye = w.EyeOn(f.Face); cs.Look(eye + w.Out(f.Face) * 2.6f + w.Facing * 1.5f + Vector3.up * 0.6f, eye + Vector3.up * 0.25f, 40f); cs.Focus = eye; cs.Lit(null); yield return cs.Hold(1.2f);
            AudioHub.Play(AudioHub.Whoosh, 0.9f, 0.4f); var big = FloatBubble.Plain("TheBigOne", 0.1f); AllLook(horn.position + Vector3.up * 5.4f); cs.Look(at - d * 4f + side * 6f + Vector3.up * 1.2f, top + d * 1f + Vector3.up * 0.4f, 56f); cs.Move(at - d * 5.5f + side * 7.5f + Vector3.up * 1.4f, top + d * 1f + Vector3.up * 0.9f, 58f, 7f); cs.Blur = 0f; float puff = 0f; bool cut = false;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 7.6f)
            {
                float r = Mathf.Lerp(0.1f, 2.3f, Mathf.SmoothStep(0f, 1f, t)); big.localScale = Vector3.one * (r * 2f); big.position = top + Vector3.up * r * 0.94f;
                if ((puff -= Time.deltaTime) < 0f && t < 0.9f) { puff = 0.07f; var h = w.Hole; FloatBubble.Make(h, (horn.position + Vector3.up * 1f - h) * 1.35f + Vector3.up * 2.4f, 0.12f + Random.value * 0.14f, 1.7f); }
                if (!cut && t > 0.55f) { cut = true; cs.Hand = 0.2f; f.HoldL = new Vector3(-88f, 0f, 24f); f.HoldR = new Vector3(-88f, 0f, -24f); Close(cs, f, y.Face, 0.9f); }
                if (cs.Skipping) break; yield return null;
            }
            f.HoldL = f.HoldR = null; big.localScale = Vector3.one * 4.6f; big.position = top + Vector3.up * 2.16f; Crane(cs, at + Vector3.up * 2.6f, -d + side * 0.8f, 12f, 1.6f, 3.4f, 4f, 56f, 12f); foreach (var p in Puppet.All) p.Feel(Mood.Calm); yield return cs.Hold(2.6f);
            if (b != null) yield return Talk(cs, L("Blip", "It isn't wobbling.").M(Mood.Calm).G(Gest.Secret).To("Fizz").C(Cutscene.Cut.Close), L("Fizz", "Ssh. Don't tell it.").M(Mood.Worried).G(Gest.Secret).To("Blip").C(Cutscene.Cut.Close));
            // she blows a small one herself, into her own two paws
            y.At(Spot(f.Feet, y.Feet - f.Feet, 1.7f), f.Feet).Look(f); f.Look(y).Feel(Mood.Calm); var small = WordBubble.Gold("Answer", 0.02f); f.HoldL = new Vector3(-66f, 0f, 10f); f.HoldR = new Vector3(-66f, 0f, -10f); Close(cs, f, y.Face, 0.85f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 2.2f) { small.localScale = Vector3.one * Mathf.Lerp(0.04f, 0.42f, t); small.position = f.Face + f.Front * 0.62f + Vector3.down * 0.32f; if (cs.Skipping) break; yield return null; }
            small.localScale = Vector3.one * 0.42f; small.position = f.Face + f.Front * 0.62f + Vector3.down * 0.32f;
            yield return Talk(cs, L("Fizz", "This is for Marina. It's my answer. Don't pop it.").M(Mood.Shy).To("You").C(Cutscene.Cut.Keep), L("Fizz", "...And don't listen to it. It's for her.").M(Mood.Stern).To("You").C(Cutscene.Cut.Close));
            y.HoldL = new Vector3(-66f, 0f, 10f); y.HoldR = new Vector3(-66f, 0f, -10f); f.HoldL = f.HoldR = null; Two(cs, y, f, 1.5f); { var a0 = small.position; for (float t = 0f; t < 1f; t += Time.deltaTime / 1.1f) { small.position = Vector3.Lerp(a0, y.Face + y.Front * 0.62f + Vector3.down * 0.32f, Mathf.SmoothStep(0f, 1f, t)); yield return null; } } y.Do(Gest.Nod, 1.2f); yield return cs.Hold(1f);
            if (b != null)
            {
                partner = "Fizz"; yield return Talk(cs,
                    L("Blip", "Can I come?").M(Mood.Excited).G(Gest.ArmsUp).To("Fizz").C(Cutscene.Cut.Close), L("Fizz", "No.").M(Mood.Stern).To("Blip").C(Cutscene.Cut.Close), L("Blip", "Can I come TOMORROW?").M(Mood.Excited).To("Fizz").C(Cutscene.Cut.Close));
            }
            // in you go. They roll you down the beach
            yield return cs.FadeTo(1f, 0.35f, Cutscene.Night); y.Pinned = true; var c0 = at + Vector3.up * 2.3f; big.position = c0; y.At(c0 + Vector3.down * 1.7f, c0 + d * 9f, false); y.Look(nose); Destroy(horn.gameObject);
            var line = new[] { (f, -0.5f), (b, 1.3f), (s, -2f) }; foreach (var (p, x) in line) if (p != null) { p.At(P(-2.7f, x), nose); p.HoldL = new Vector3(-84f, 0f, 6f); p.HoldR = new Vector3(-84f, 0f, -6f); p.Look(big); p.Feel(Mood.Stern); }
            w.Place(at + d * (bay + 2f) + side * 8f, at); w.Still = true; cs.Look(at + d * 5f + side * 9f + Vector3.up * 1.6f, at + d * 1f + Vector3.up * 1.8f, 52f); cs.Lit(null); cs.Hand = 0.4f; yield return cs.FadeTo(0f, 0.4f); bool said = false;
            var bob = Vector3.zero;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 5.2f)
            {
                float k = t * t * (3f - 2f * t), go = k * 9f; var c = c0 + d * go; float ground = Island.Height(c.x, c.z); c.y = Mathf.Max(ground + 2.3f, 0.7f); float j = Mathf.Sin(t * 20f) * 0.03f; big.position = c; big.localScale = new Vector3(1f + j, 1f - j, 1f + j) * 4.6f; y.transform.position = c + Vector3.down * 1.7f; small.position = y.Face + y.Front * 0.62f + Vector3.down * 0.32f;
                foreach (var (p, x) in line) if (p != null) { float ahead = Mathf.Min(-2.7f + go, 1.6f); p.transform.position = P(ahead, x); p.Trudge = go < 4.2f ? 1f : 0f; }
                if (!said && t > 0.5f) { said = true; foreach (var (p, _) in line) if (p != null) { p.HoldL = p.HoldR = null; p.Trudge = 0f; p.Do(Gest.Wave, 3f); p.Feel(p == f ? Mood.Worried : Mood.Happy); } FxLibrary.Splash(c, 2f); AudioHub.Play(AudioHub.Splash, 0.6f, 0.8f); }
                yield return null;
            }
            Single(cs, f, big.position, 1f, 30f); yield return cs.Hold(1.2f);
            // out over the bay, with her swimming alongside
            y.HoldL = new Vector3(-66f, 0f, 10f); y.HoldR = new Vector3(-66f, 0f, -10f); w.Still = false;
            void Ride(Vector3 c, float wob) { float j = Mathf.Sin(Time.time * 3f) * wob; big.position = c; big.localScale = new Vector3(1f + j, 1f - j, 1f + j) * 4.6f; y.transform.position = c + Vector3.down * 1.7f; small.position = y.Face + y.Front * 0.62f + Vector3.down * 0.32f; }
            Vector3 Out(float far, float up) { var p = at + d * far; p.y = up; return p; }
            for (float t = 0f; t < 1f && !cs.Skipping; t += Time.deltaTime / 5.5f)
            {
                var c = Out(Mathf.Lerp(bay + 1f, bay + 12f, t), 0.75f + Mathf.Sin(t * 9f) * 0.12f); Ride(c, 0.02f); w.Glide(c + side * 8.5f - d * Mathf.Lerp(5f, 0.5f, t) + Vector3.up * (-1.15f + Mathf.Sin(t * 7f) * 0.35f)); y.Look(w.Head);
                cs.Drive(c - d * Mathf.Lerp(8f, 10f, t) - side * 6f + Vector3.up * 1.7f, c + side * 2.4f + d * 1f, 52f); if (Random.value < Time.deltaTime * 8f) FxLibrary.Splash(new Vector3(w.Head.x, 0f, w.Head.z), 0.7f); yield return null;
            }
            // and down, both of them, where the bottom is a long way off
            y.Look(Out(bay + 20f, -12f)); FxLibrary.Splash(Out(bay + 12f, 0f), 2f); AudioHub.Play(AudioHub.Splash, 0.6f, 0.6f); cs.Look(Out(bay + 2.5f, 2.6f) - side * 6.5f, Out(bay + 13f, 0f) + side * 2f, 52f); cs.Lit(null);
            for (float t = 0f; t < 1f && !cs.Skipping; t += Time.deltaTime / 4.2f)
            {
                var c = Out(bay + 12f + t * 3.5f, 0.75f - t * t * 7.5f); Ride(c, 0.03f); w.Glide(Out(bay + 11.5f + t * 9f, -0.4f - t * t * 8f) + side * 8.5f); if (t < 0.75f && Random.value < Time.deltaTime * 9f) FxLibrary.Splash(new Vector3(c.x, 0f, c.z) + Random.insideUnitSphere * 2f, 0.5f); yield return null;
            }
            f.Feel(Mood.Worried).Look(big.position); Medium(cs, f, big.position); yield return cs.Hold(1.7f);
            yield return cs.FadeTo(1f, 0.9f, new Color(0.04f, 0.14f, 0.24f)); Destroy(big.gameObject); Destroy(small.gameObject); yield return Dive(cs, w);
        }

        /// Where the bubble sets you down in Under, and how high it comes from.
        const float FromHigh = 74f;

        IEnumerator Dive(Cutscene cs, Whale w)
        {
            if (w != null) Destroy(w.gameObject); Puppet.ReleaseAll(); var s = Isles.Named("deep"); var pc = PlayerController.I; flames.Clear();
            pc.Warp(s.Landing, s.Yaw); yield return new WaitForSeconds(1.2f);
            var y = Enter(cs, s.Centre3); y.Pinned = true; cs.Score("cue_dive", 0.9f); cs.Look(Cutscene.Tone.None); cs.Hand = 0.3f; cs.Lit(() => y != null ? y.Face : s.Landing, 0.9f, new Color(0.8f, 0.95f, 1f)); cs.Blur = 0f;
            var into = new Vector3(s.Inward.x, 0f, s.Inward.y); var r = Vector3.Cross(Vector3.up, into); var land = s.Landing; var big = FloatBubble.Plain("Diving", 2f); var small = WordBubble.Gold("Answer", 0.21f); y.HoldL = new Vector3(-66f, 0f, 10f); y.HoldR = new Vector3(-66f, 0f, -10f); y.Feel(Mood.Calm);
            var glow = new GameObject("Glow").AddComponent<Light>(); glow.type = LightType.Point; glow.range = 9f; glow.intensity = 1.5f; glow.color = new Color(1f, 0.85f, 0.5f);
            var top = land - into * 20f + Vector3.up * FromHigh; Vector3 Way(float t) { var p = Vector3.Lerp(top, land + Vector3.up * 2.1f, t); return p + r * (Mathf.Sin(t * 5f) * 5f * (1f - t)); }
            Vector3 At(float t) { var p = Way(t); big.position = p; float j = Mathf.Sin(Time.time * 2.4f) * 0.025f; big.localScale = new Vector3(1f + j, 1f - j, 1f + j) * 4f; y.transform.position = p + Vector3.down * 1.55f; small.position = y.Face + y.Front * 0.62f + Vector3.down * 0.32f; glow.transform.position = p; return p; }
            // eleven seconds of dark water: only you and a small gold light
            var c = At(0f); y.At(c + Vector3.down * 1.55f, c + into * 5f, false); y.Look(c + into * 6f + Vector3.down * 5f); var whale = Whale.Swimmer(c + r * 60f); cs.Look(c + into * 9f + r * 3f + Vector3.up * 1f, c, 44f); yield return cs.FadeTo(0f, 1.6f);      // the lens goes down first: no beach in the dark
            float T = 0f; const float Long = 41f; int shot = 0;
            IEnumerator Fall(float until, System.Action<float, Vector3> film)
            {
                float t0 = T; for (; T < until; T += Time.deltaTime) { if (cs.Skipping) { T = until; break; } var p = At(Mathf.SmoothStep(0f, 1f, T / Long) * 0.65f + T / Long * 0.35f); film(Mathf.InverseLerp(t0, until, T), p); yield return null; } shot++;
            }
            yield return Fall(6.5f, (k, p) => cs.Drive(p + into * Mathf.Lerp(9f, 6.5f, k) + r * 3f + Vector3.up * 1f, p, 44f));
            yield return Fall(11.5f, (k, p) => cs.Drive(p + into * 2.9f + r * 1.1f + Vector3.up * 0.1f, y.Face, 32f));
            // somebody comes to see you off
            y.Look(whale.transform); yield return Fall(19f, (k, p) => { whale.Glide(p + r * Mathf.Lerp(-34f, 30f, k) + into * 11f + Vector3.up * (Mathf.Sin(k * 3f) * 2f)); y.Look(whale.Head); cs.Drive(p - into * 6f + Vector3.up * 1.1f + r * Mathf.Lerp(-1.5f, 1.5f, k), p + into * 5f + Vector3.up * 0.4f, 58f); }); Cutscene.Sfx("sfx_whale", 0.7f);
            Destroy(whale.gameObject); y.Do(Gest.Wave, 2f); yield return Fall(21.8f, (k, p) => cs.Drive(p + into * 3f - r * 1f, y.Face, 34f));
            // and there it is
            var mid = s.Centre3; y.Look(mid); y.Feel(Mood.Excited); yield return Fall(30f, (k, p) => cs.Drive(p - into * Mathf.Lerp(5.6f, 7f, k) + Vector3.up * Mathf.Lerp(1.6f, 2.8f, k) + r * 1.4f, Vector3.Lerp(p, mid + Vector3.up * 5f, 0.55f), 60f));
            yield return Fall(33.5f, (k, p) => cs.Drive(p + into * 3f + r * 1.2f + Vector3.up * 0.2f, y.Face, 34f));
            yield return Fall(Long, (k, p) => cs.Drive(land + into * 9f + r * 5f + Vector3.up * Mathf.Lerp(3f, 1.7f, k), Vector3.Lerp(p, land + Vector3.up * 1.5f, 0.35f), 52f));
            FxLibrary.Sparkle(big.position, 3f); AudioHub.Play(AudioHub.Plop, 1f, 0.5f); Destroy(big.gameObject); Destroy(glow.gameObject); Isles.Visited.Add("deep"); Mark("dive"); SaveGame.Save();
            yield return Below(cs, y, small, s, land, into);
        }

        /// Otto by the landing, and then Marina.
        IEnumerator Below(Cutscene cs, Puppet y, Transform small, Isle s, Vector3 land, Vector3 into)
        {
            void Carry() { small.position = y.Face + y.Front * 0.62f + Vector3.down * 0.32f; }
            y.Pinned = false; var o = Cast("Otto"); var m = Cast("Marina"); y.At(land, land + into); side = Vector3.Cross(Vector3.up, into); Survey(land, side, 26f); y.Feel(Mood.Calm); Carry(); y.Hop(0.12f);
            if (o != null) { o.At(Spot(y.Feet, into + side * 0.4f, 1.9f), y.Feet).Look(y).Feel(Mood.Happy); y.Look(o); partner = "Otto"; framed = null; cs.During = null; Carry(); yield return Talk(cs, L("Otto", "Mind the step.").M(Mood.Calm).G(Gest.Point, y.Feet).To("You")); Carry(); y.Look(y.Feet + into); Two(cs, y, o, 1.7f); yield return cs.Hold(1.2f); Carry(); yield return Talk(cs, L("Otto", "There isn't one. That's why you mind it.").M(Mood.Happy).G(Gest.Shrug).To("You").C(Cutscene.Cut.Close)); }
            yield return cs.FadeTo(1f, 0.5f, Cutscene.Night);
            if (m != null)
            {
                // her table: two cups, as always
                var v = s.World(s.village + new Vector2(2.2f, 1.6f)); var tab = Puppet.Ground(new Vector3(v.x, Island.Height(v.x, v.y) + 1f, v.y)); var set = new GameObject("TeaTable").transform; set.position = tab;
                PropKit.Part(set, PrimitiveType.Cylinder, new Vector3(0f, 0.62f, 0f), new Vector3(1.1f, 0.04f, 1.1f), Vector3.zero, new Color(0.93f, 0.78f, 0.62f)); PropKit.Part(set, PrimitiveType.Cylinder, new Vector3(0f, 0.3f, 0f), new Vector3(0.16f, 0.3f, 0.16f), Vector3.zero, new Color(0.72f, 0.5f, 0.42f));
                var blue = new Color(0.27f, 0.47f, 0.82f); void Cup(Vector3 p, Color c) { PropKit.Part(set, PrimitiveType.Cylinder, p, new Vector3(0.2f, 0.09f, 0.2f), Vector3.zero, c); PropKit.Part(set, PrimitiveType.Sphere, p + new Vector3(0.13f, 0f, 0f), new Vector3(0.09f, 0.11f, 0.04f), Vector3.zero, c); PropKit.Part(set, PrimitiveType.Cylinder, p + Vector3.up * 0.086f, new Vector3(0.16f, 0.006f, 0.16f), Vector3.zero, new Color(0.62f, 0.36f, 0.2f), false); }
                Cup(new Vector3(-0.26f, 0.75f, 0.05f), new Color(0.97f, 0.93f, 0.86f)); Cup(new Vector3(0.27f, 0.75f, -0.02f), blue); PropKit.Part(set, PrimitiveType.Cube, new Vector3(0.27f, 0.84f, -0.115f), new Vector3(0.05f, 0.035f, 0.03f), new Vector3(0f, 0f, 38f), new Color(0.97f, 0.95f, 0.92f), false);
                m.At(Puppet.Ground(tab + into * 0.95f + Vector3.up), land).Feel(Mood.Calm).Look(tab + Vector3.up * 0.7f); y.At(Puppet.Ground(tab - into * 1.35f + Vector3.up), tab).Look(m); if (o != null) o.At(Puppet.Ground(tab - into * 0.6f - side * 2.6f + Vector3.up), tab).Look(m); Survey(tab, side, 24f); clutter.Clear(); Carry();
                cs.Score("cue_hum", 0.6f); cs.Look(Cutscene.Tone.Warm); Crane(cs, tab + Vector3.up * 1f, side * 0.55f - into, 4.7f, 1.2f, 1.7f, 4f, 50f, 8f); yield return cs.FadeTo(0f, 0.7f); m.Do(Gest.LookDown, 1.5f); yield return cs.Hold(1.6f); m.Look(y); m.Do(Gest.Gasp, 1.2f); Close(cs, m, y.Face); yield return cs.Hold(1.2f); partner = "Marina"; framed = null;
                yield return Talk(cs, L("Marina", "...You came down in a bubble?").M(Mood.Calm).To("You").C(Cutscene.Cut.Close), L("Marina", "Nobody can blow one that big. Only my sister.").M(Mood.Worried).To("You").C(Cutscene.Cut.Over)); Carry();
                y.Do(Gest.None); y.Look(small); Two(cs, y, m, 1.5f); var from = small.position; var to = Vector3.Lerp(y.Face, m.Face, 0.62f) + Vector3.up * 0.05f; y.HoldL = y.HoldR = null; y.Do(Gest.Offer, 2f); m.Look(small); for (float t = 0f; t < 1f; t += Time.deltaTime / 2.6f) { small.position = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t)) + Vector3.up * Mathf.Sin(t * 7f) * 0.05f; if (cs.Skipping) break; yield return null; }
                Close(cs, m, small.position, 1.15f); m.Do(Gest.Reach, 1.8f, small.position); yield return cs.Hold(1.1f); FxLibrary.Sparkle(small.position, 1.2f); AudioHub.Play(AudioHub.Plop, 0.5f, 1.4f); Destroy(small.gameObject); m.Feel(Mood.Calm);
                yield return cs.Say(L("Fizz", "Marina? It's Fizz. I heard you. Every night.")); yield return cs.Hold(0.8f); m.Feel(Mood.Sad); yield return cs.Say(L("Fizz", "I'm sorry I told you not to come back. I miss you too.")); m.Do(Gest.Sigh, 2.2f); yield return cs.Hold(2.4f);
                yield return Talk(cs, L("Marina", "...She answered.").M(Mood.Sad).To("You").C(Cutscene.Cut.Close), L("You", "And it didn't wobble.").M(Mood.Happy).To("Marina").C(Cutscene.Cut.Close));
                m.Look(tab + new Vector3(0f, 0.75f, 0f)); m.Feel(Mood.Happy); m.Do(Gest.Laugh, 1.6f); Close(cs, m, y.Face, 1.05f); yield return cs.Hold(1.7f);
                yield return Talk(cs, L("Marina", "Well. Sit down, then. You've come a long way, and there's a cup going spare.").M(Mood.Happy).G(Gest.Offer).To("You").C(Cutscene.Cut.Over));
                y.Do(Gest.Reach, 1.8f, tab + Vector3.up * 0.8f); y.Look(tab + Vector3.up * 0.75f); cs.Look(tab + side * 1.9f - into * 0.7f + Vector3.up * 1.35f, tab + Vector3.up * 0.76f, 38f); cs.Lit(null); yield return cs.Hold(1.2f);
                yield return Talk(cs, L("Marina", "Not that one.").M(Mood.Stern).To("You").C(Cutscene.Cut.Close), L("Marina", "That one's for Fizz.").M(Mood.Happy).To("You").C(Cutscene.Cut.Close));
                y.Feel(Mood.Happy).Do(Gest.Nod, 1.6f); Crane(cs, tab + Vector3.up * 1.2f, side - into * 0.5f, 6f, 1.5f, 5.5f, 6f, 50f, 22f); yield return cs.Hold(4.6f); yield return cs.FadeTo(1f, 0.8f, Cutscene.Night); Destroy(set.gameObject);
            }
            else Destroy(small.gameObject);
            moved_ = true; PlayerController.I.Warp(s.Landing + into * 3f, s.Yaw); yield return Exit(cs, s.Centre3 + Vector3.up * 4f); asking = false; SaveGame.Save();
        }

        IEnumerator WobbleScene()
        {
            var cs = Cutscene.I; Mark("wobble"); if (cs == null) { asking = false; yield break; } yield return new WaitForSeconds(1.3f); yield return Clear(cs);
            var f = AtHorn(cs, out var y, out var b, out var horn); if (f == null) { cs.End(); asking = false; yield break; } cs.Look(Cutscene.Tone.Warm); cs.Score("cue_hum", 0.4f); Two(cs, y, f, 1.7f); Open(cs); f.Feel(Mood.Worried); yield return cs.Hold(1f);
            yield return Talk(cs, L("Fizz", "Did it wobble?").M(Mood.Worried).To("You").C(Cutscene.Cut.Close), L("You", "No.").M(Mood.Happy).To("Fizz").C(Cutscene.Cut.Close), L("Fizz", "And Marina? What did she say?").M(Mood.Shy).To("You").C(Cutscene.Cut.Close), L("You", "She won't let anybody use your cup.").M(Mood.Happy).To("Fizz").C(Cutscene.Cut.Close), L("Fizz", "Hm.").M(Mood.Calm).C(Cutscene.Cut.Close));
            f.Ahead(); f.Look(horn + Vector3.up * 4f); yield return cs.Hold(1.6f); f.Feel(Mood.Happy); f.Hop(0.12f); yield return Talk(cs, L("Fizz", "HM!").M(Mood.Proud).G(Gest.Hips).To("You").C(Cutscene.Cut.Close)); if (b != null) { b.Do(Gest.Laugh, 2f); } y.Do(Gest.Laugh, 1.6f); Two(cs, y, f, 1.7f); yield return cs.Hold(1.6f);
            yield return Exit(cs, horn + Vector3.up * 3f); asking = false; SaveGame.Save();
        }

        // ------------------------------------------------------------------ every other time

        public void TakeBubble(bool down) { StartCoroutine(Trip(down)); }

        IEnumerator Trip(bool down)
        {
            var cs = Cutscene.I; var pc = PlayerController.I; var deep = Isles.Named("deep"); var s = down ? deep : Isles.Named("bubble"); var blue = new Color(0.04f, 0.14f, 0.24f);
            cs.Begin(); yield return cs.FadeTo(1f, 0.5f, blue);
            if (down) pc.Warp(deep.Landing, deep.Yaw); yield return new WaitForSeconds(down ? 1f : 0.2f);
            var y = Enter(cs, deep.Centre3); y.Pinned = true; y.Feel(Mood.Calm); cs.Look(Cutscene.Tone.None); cs.Lit(null); cs.Hand = 0.3f; cs.Blur = 0f; var into = new Vector3(deep.Inward.x, 0f, deep.Inward.y); var r = Vector3.Cross(Vector3.up, into); var low = deep.Landing + Vector3.up * 2.1f; var high = low - into * 14f + Vector3.up * 52f; var big = FloatBubble.Plain("Diving", 2f);
            y.At((down ? high : low) + Vector3.down * 1.55f, low + into * 5f, false); y.Look(down ? deep.Centre3 : high + Vector3.up * 20f); StartCoroutine(cs.FadeTo(0f, 0.7f)); AudioHub.Play(AudioHub.Whoosh, 0.4f, 0.6f);
            const float Long = 7.5f; bool dark = false;
            for (float t = 0f; t < Long && !cs.Skipping; t += Time.deltaTime)
            {
                float k = t / Long, e = down ? 1f - (1f - k) * (1f - k) : k * k; var p = Vector3.Lerp(down ? high : low, down ? low : high, e) + r * (Mathf.Sin(k * 5f) * 2.5f * (down ? 1f - k : k)); big.position = p; y.transform.position = p + Vector3.down * 1.55f;
                if (k < 0.55f) cs.Drive(p - into * 5.5f + r * 1.5f + Vector3.up * (down ? 2.2f : -1.2f), down ? Vector3.Lerp(p, deep.Centre3 + Vector3.up * 4f, 0.45f) : p + Vector3.up * 1.6f, 58f); else cs.Drive(p + into * 4f + r * 1.6f + Vector3.up * 0.3f, y.Face, 42f);
                if (!dark && t > Long - 0.7f) { dark = true; StartCoroutine(cs.FadeTo(1f, 0.6f, blue)); }
                yield return null;
            }
            cs.Dark(1f, blue); Destroy(big.gameObject); if (!down) { pc.Warp(s.Landing, s.Yaw); yield return new WaitForSeconds(0.8f); } else pc.Warp(s.Landing, s.Yaw);
            AudioHub.Play(AudioHub.Plop, 0.8f, 0.55f); moved_ = true; yield return Exit(cs, s.Centre3 + Vector3.up * 4f); SaveGame.Save();
        }
    }
}
