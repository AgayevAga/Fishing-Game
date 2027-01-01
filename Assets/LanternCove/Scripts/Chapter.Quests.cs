using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace LanternCove
{
    /// The user's story past the cove (Design/Story.md): the blind, the deaf and the silent fish on Parrot
    /// Isle, five fire fish for cold Snowdrift, and the Dune Worm that dried up the oasis. What has happened
    /// is kept in Villager.Helped ("q:..." keys), so it is saved with everything else.
    public partial class Chapter
    {
        public enum Quest { None, Jungle, Snow, Dune, Library, Bubble, Under, Volt }

        public const string Blind = "Blind Cavefish", Deaf = "Deaf Drumfish", Silent = "Silent Moth", Fire = "Fire Fish", Worm = "Dune Worm";
        public const int FireNeed = 5, FireLine = 3, AnchorLine = 4;
        static readonly string[] Three = { Blind, Deaf, Silent };

        public static bool Done(string key) => Villager.Helped.Contains("q:" + key);
        static void Mark(string key) => Villager.Helped.Add("q:" + key);
        static int HullTier => Tackle.I != null ? Tackle.I.Tier(Tackle.Hull) : 0;
        static int LineTier => Tackle.I != null ? Tackle.I.Tier(Tackle.Line) : 0;
        public static int ThreeCaught { get { int n = 0; foreach (var f in Three) if (Done(f)) n++; return n; } }
        static int FireHeld => GameLoop.I != null ? GameLoop.I.Bag.Count(FishTable.Find(Fire)) : 0;
        static bool Reached(string id) => Isles.Been(Isles.Named(id));

        /// What the story asks for now. A boat good enough for the next crossing means you managed without.
        public Quest Now2
        {
            get
            {
                if (Now < Stage.Boat) return Quest.None;
                if (Reached("jungle") && ThreeCaught < 3 && HullTier < 3) return Quest.Jungle;
                if (Reached("snow") && !Done("snow") && HullTier < 4) return Quest.Snow;
                if (Reached("sand") && !Done("dune")) return Quest.Dune;
                if (Reached("library") && !LibraryHeard) return Quest.Library;
                if (BubbleTale) return Quest.Bubble;
                if (UnderTale) return Quest.Under;
                if (VoltTale) return Quest.Volt;
                return Quest.None;
            }
        }

        public string QuestTitle => Now2 switch
        {
            Quest.Jungle => Done("jungle") ? "Goal: three strange fish" : "Goal: ask Sol about Besbu",
            Quest.Snow => Done("snowask") ? "Goal: five fire fish" : Done("way2") ? "Goal: talk to Yuki" : "Goal: ask for Halvar",
            Quest.Dune => Done("way3") ? "Goal: bring the water back" : "Goal: find the old library",
            Quest.Bubble => BubbleTitle, Quest.Under => UnderTitle, Quest.Volt => VoltTitle,
            _ => "Goal: read the old books",
        };

        public string QuestCount => Now2 == Quest.Bubble ? BubbleCount : Now2 == Quest.Under ? UnderCount : Now2 == Quest.Volt ? "" : Now2 == Quest.Jungle && Done("jungle") ? $"{ThreeCaught}/3" : Now2 == Quest.Snow && Done("snowask") ? $"{Mathf.Min(FireNeed, FireHeld)}/{FireNeed}" : "";

        public string QuestFoot
        {
            get
            {
                switch (Now2)
                {
                    case Quest.Jungle:
                        if (!Done("jungle")) return "He is a sloth, and older than anybody. If somebody has heard of it, he has.";
                        return !Done(Blind) ? "The blind one has driftwood for Bram. Make a lot of noise with the float." : !Done(Deaf) ? "The deaf one has rope. It sees every move: keep the float still." : "The silent one has brass. Don't listen. Watch the float.";
                    case Quest.Snow:
                        if (!Done("snowask")) return Done("way2") ? "Halvar's books are frozen shut. Yuki knows why." : "He writes down every word he hears. Besbu might be one of them.";
                        if (FireHeld >= FireNeed) return "Bring them to Yuki, quick, while they're hot! Then Halvar can open his books.";
                        if (LineTier < FireLine) return "They burn through a plain line. The workbench on Snowdrift Isle has a fireproof one.";
                        return "They live round the smoking rocks."; 
                    case Quest.Dune:
                        if (!Done("way3")) return "Halvar says the word came out of a book, and the book went this way.";
                        return LineTier < FireLine ? "The Dune Worm needs a heavy line. First a fireproof one, from the workbench on Snowdrift Isle." : LineTier < AnchorLine ? "The Dune Worm needs a Weighted Anchor-Line. The workbench on Dune Isle has one." : "Cast into the sand pit. Hold on tight.";
                    case Quest.Bubble: return BubbleFoot;
                    case Quest.Under: return UnderFoot;
                    case Quest.Volt: return VoltFoot;
                    default: return "One of them must know Besbu. The door is open.";
                }
            }
        }

        public bool QuestTarget(out Vector3 at, out string label)
        {
            at = default; label = "";
            Villager v = null;
            switch (Now2)
            {
                case Quest.Jungle: if (Done("jungle")) return false; v = Villager.Named("Sol"); break;
                case Quest.Snow:
                    if (!Done("snowask")) v = Villager.Named(Done("way2") ? "Yuki" : "Halvar"); else if (FireHeld >= FireNeed) v = Villager.Named("Yuki");
                    else if (LineTier < FireLine) return Bench("snow", out at, out label);
                    else return false;
                    break;
                case Quest.Dune:
                    if (!Done("way3")) return false;
                    if (LineTier < AnchorLine) return Bench(LineTier < FireLine ? "snow" : "sand", out at, out label);
                    if (Isles.Here.id != "sand") return false;
                    var p = Isles.Named("sand").World(Island.SandPit); at = new Vector3(p.x, 3f, p.y); label = "The sand pit"; return true;
                case Quest.Bubble: case Quest.Under: case Quest.Volt: return false;
                case Quest.Library:
                    if (BookDoor.I == null) return false;
                    at = BookDoor.I.transform.position + Vector3.up * 2.2f; label = "The library"; return true;
            }
            if (v == null)
            {
                return false;
            }
            at = v.transform.position + Vector3.up * 2f; label = v.who;
            return true;
        }

        static bool Bench(string isle, out Vector3 at, out string label)
        {
            at = default; label = "The workbench";
            foreach (var z in MarketZone.All) if (z.kind == ZoneKind.Shack && Isles.Here.id == isle && Isles.At(z.transform.position).id == isle) { at = z.transform.position + Vector3.up * 2.6f; return true; }
            return false;
        }

        // ------------------------------------------------------------------ talk

        bool asking;
        string nagged;
        /// The story line comes first and then every second time, for each person on their own.
        bool Nag(string who) { if (nagged == who) { nagged = null; return false; } nagged = who; return true; }

        /// "Give Yuki 5 Fire Fish", or null.
        public string GiveLabel(string who) => who == "Yuki" && Done("snowask") && !Done("snow") && FireHeld >= FireNeed ? $"Give Yuki {FireNeed} Fire Fish" : who == "Fizz" && Done("words") && !Done("soap") && SoapHeld >= SoapNeed ? $"Give Fizz {SoapNeed} Soap Breams" : null;

        string[] QuestTalk(string who)
        {
            if (Now < Stage.Boat) return null;
            if (BubbleTalk(who) is string[] b) return b;
            if (UnderTalk(who) is string[] deep) return deep;
            if (VoltTalk(who) is string[] storm) return storm;
            if (who == "Sol" && ThreeCaught < 3)
            {
                if (!Done("jungle"))
                {
                    if (asking) return null;
                    asking = true; StartCoroutine(SolScene()); return new[] { "Hmm? ...oh. Hello." };
                }
                if (Nag(who)) return new[] { !Done(Blind) ? "The blind one... wants noise. Click, click, click." : !Done(Deaf) ? "The deaf one... keep still. Very still. I'm good at that." : "The silent one... no sound at all. Eyes on the float." };
            }
            if (who == "Yuki" && !Done("snow"))
            {
                if (!Done("snowask"))
                {
                    if (asking) return null;
                    asking = true; StartCoroutine(YukiScene()); return new[] { "Oh! A v-v-visitor!" };
                }
                if (FireHeld >= FireNeed) { StartCoroutine(SnowScene()); return new[] { "Are those... they ARE! Quick, everybody, come here!" }; }
                if (Nag(who)) return new[] { $"Five fire fish, by the smoking rocks. You have {FireHeld}. Brrr." };
            }
            if (who == "Halvar" && Reached("snow") && !Done("snow") && Nag(who)) return new[] { "Besbu... B... it would be on the second shelf. I hit the second shelf with a hammer this morning. The hammer lost." };
            if ((who == "Bram" || who == "Lulu" || who == "Kiki") && !Done("jungle") && ThreeCaught < 3 && Nag(who))
                return new[] { who == "Bram" ? "You still have word? Take word to Sol. Bram only has bananas." : who == "Lulu" ? "Besbu? Nope. Sol might, he was here before the palms were. He says they were very short." : "Bes-WHAT? Haha! Ask Sol! Bring a chair, he talks slooow!" };
            if (who == "Lulu" && Done("lulu") && Nag(who)) return new[] { "You're really going? Then come back. Promise me." };
            return null;
        }

        /// A new goal: a ding, and the goal note in the corner says the rest (no pop-up on top of it).
        static void News(string s) { SaveGame.Save(); AudioHub.Play(AudioHub.Ding, 0.6f, 1.2f); }

        // ------------------------------------------------------------------ the fish

        int strangeCasts, askedCasts;

        /// A fish somebody asked you for comes up more often than luck alone would have it: about every other bite.
        static FishSpecies AskedFor(WaterZone zone)
        {
            if (GameLoop.I == null || Random.value > 0.45f) return null;
            var time = WorldClock.I != null ? WorldClock.I.BandMask : TimeMask.Day; var sky = Weather.I != null ? Weather.I.CurrentMask : WeatherMask.Clear;
            var l = new List<FishSpecies>(); foreach (var f in FishTable.All) if (f.CanBite(zone, time, sky) && Villager.Missing(f) > GameLoop.I.Bag.Count(f)) l.Add(f);
            return l.Count > 0 ? l[Random.Range(0, l.Count)] : null;
        }

        /// A fish the story puts on the line here, or null.
        public FishSpecies Bite(Vector3 at, WaterZone zone, bool sand)
        {
            if (sand) return FishTable.Find(Worm);
            if (UnderBite(at, zone) is FishSpecies caught) return caught;
            if (Isles.NearFire(at)) return Random.value < 0.75f ? FishTable.Find(Fire) : null;
            if (zone == WaterZone.Bubble && Done("words") && !Done("soap") && SoapHeld < SoapNeed) return ++askedCasts % 2 == 0 || Random.value < 0.6f ? FishTable.Find(Soap) : null;   // every second bite at the latest
            if (zone != WaterZone.Jungle || !Done("jungle") || ThreeCaught >= 3) return Now >= Stage.Boat ? AskedFor(zone) : null;
            if (++strangeCasts % 2 != 0 && Random.value > 0.3f) return null;         // every second bite at the latest
            var left = new List<string>(); foreach (var f in Three) if (!Done(f)) left.Add(f);
            return FishTable.Find(left[Random.Range(0, left.Count)]);
        }

        /// Is this the sand pit, with the worm still in it? `why`: what stops you, or null when the line holds.
        public bool SandCast(Vector3 p, out string why)
        {
            why = null;
            var s = Isles.Named("sand");
            if (Now < Stage.Boat || Done("dune") || Vector2.Distance(s.Local(p.x, p.z), Island.SandPit) > 11f) return false;
            if (LineTier < AnchorLine) why = "Something huge moves under the sand. Only a Weighted Anchor-Line would hold it.";
            return true;
        }

        /// The fire fish burn a plain line. True when that just happened.
        public bool Burns(FishSpecies f)
        {
            if (f == null || f.name != Fire || LineTier >= FireLine) return false;
            FishingController.I?.Notify("A fire fish! It burned right through your line. You need the Fireproof Line from Snowdrift Isle.", false);
            return true;
        }

        /// A story fish was landed. True when the story keeps it.
        public bool LandedStory(FishSpecies f)
        {
            if (f == null) return false;
            int i = System.Array.IndexOf(Three, f.name);
            if (i >= 0 && !Done(f.name)) { GameLoop.I?.Record(f); StartCoroutine(StrangeScene(i)); return true; }
            if (f.name == Worm) { GameLoop.I?.Record(f); StartCoroutine(DuneScene()); return true; }
            if (f.name == WhaleFish) { GameLoop.I?.Record(f); StartCoroutine(HornScene()); return true; }
            return false;
        }

        static void Give(int wood, int rope, int glass, int brass)
        {
            var l = new List<FishSpecies>(); var n = new[] { wood, rope, glass, brass };
            for (int i = 0; i < 4; i++) for (int k = 0; k < n[i]; k++) l.Add(Finds.All[i]);
            Tackle.I?.Store(l);
        }

        // ------------------------------------------------------------------ the scenes

        IEnumerator StrangeScene(int i)
        {
            Mark(Three[i]);
            if (i == 0) Give(3, 0, 0, 0); else if (i == 1) Give(0, 3, 0, 0); else Give(0, 0, 0, 3);
            SaveGame.Save();
            var cs = Cutscene.I;
            if (cs == null) yield break;
            yield return new WaitForSeconds(1.6f);
            var fc = FishingController.I;
            for (float t = 0f; t < 2.5f && fc != null && fc.State != FishState.Idle; t += Time.deltaTime) yield return null;
            yield return Clear(cs);
            var spot = WaterAhead(); cs.Begin(); Survey(spot, Vector3.right, 18f);
            var y = Enter(cs, spot); y.Look(spot); side = Vector3.Cross(Vector3.up, Flat(spot - y.Feet)).normalized; if (Spoiled(y.Face, y.Face + side * 3f) > Spoiled(y.Face, y.Face - side * 3f)) side = -side;
            cs.Score("cue_strange"); cs.Look(Cutscene.Tone.Warm);
            // the blind one talks to the wrong side; the deaf one shouts; the silent one says nothing at all
            cs.Look(spot + Quaternion.Euler(0f, 30f, 0f) * Flat(y.Feet - spot).normalized * 2.5f + Vector3.up * 0.9f, spot + Vector3.up * 0.2f, 42f);
            for (int k = 0; k < 3; k++) { FxLibrary.Ripple(spot, 0.7f + k * 0.4f); yield return cs.Hold(0.4f); }
            var a = Actor.Make(FishTable.Find(Three[i]), false, spot, PlayerController.I.transform.position, i == 0 ? 80f : 0f);
            FishShot(cs, a, 0.85f); if (i != 2) { FxLibrary.Splash(a.spot, 1.4f); AudioHub.Play(AudioHub.Splash, 0.6f, 1.2f); } else FxLibrary.Ripple(a.spot, 1.5f);
            yield return cs.Hold(1.7f);
            if (i == 0)
            {
                FishOver(cs, a); y.Feel(Mood.Calm).Do(Gest.Shrug, 1.6f);
                yield return FishSays(cs, a, L("Blind fish", "Hello? Was that you, making all that racket? I thought it was a party."));
                // you wave. It does not help.
                Close(cs, y, a.Face); y.Do(Gest.Wave, 2f); AudioHub.Play(AudioHub.Tick, 0.3f, 1.3f); yield return cs.Hold(1.7f);
                FishShot(cs, a, 1f); a.yaw -= 160f; yield return cs.Hold(0.9f); a.yaw += 80f; a.nod = 1f; yield return cs.Hold(0.5f);
                yield return FishSays(cs, a, L("Blind fish", "Oh, are you over there? I bump into driftwood all day long. Here, take it. Please."));
                Two(cs, y, y, 3.4f, 40f); yield return Toss(Finds.Wood, a.spot, 3, 0.6f, AudioHub.Thud);
            }
            else if (i == 1)
            {
                FishShot(cs, a, 1.25f, 0.4f, 30f, 12f); PlayerController.Shake(0.5f);
                bool blown = false; cs.During = t => { if (blown || t < 0.42f) return; blown = true; y.Feel(Mood.Worried).Do(Gest.Cover, 3.4f); Close(cs, y, a.Face); PlayerController.Shake(0.35f); };
                yield return FishSays(cs, a, L("Deaf fish", "WHAT? SPEAK UP! NO, DON'T BOTHER! YOU HAVE A STILL PAW! I LIKE THAT!")); cs.During = null;
                y.Feel(Mood.Calm); FishOver(cs, a); PlayerController.Shake(0.3f);
                yield return FishSays(cs, a, L("Deaf fish", "NOBODY TELLS ME WHEN A ROPE IS COMING! TAKE THEM ALL!"));
                Two(cs, y, y, 3.4f, 40f); yield return Toss(Finds.Rope, a.spot, 3, 0.55f, AudioHub.Thud);
            }
            else
            {
                // it looks at you. You look at it. For rather a long time
                y.Ahead().Look(a.transform); FishShot(cs, a, 1.15f, 0.4f, 28f, 10f); yield return cs.Hold(1.7f);
                Close(cs, y, a.Face); yield return cs.Hold(1.6f);
                FishShot(cs, a, 1.7f, 0.42f, 24f, 6f); yield return cs.Say(L("Silent fish", "..."));
                Close(cs, y, a.Face, 1.4f); y.Do(Gest.Nod, 1.4f); yield return cs.Hold(1.5f);
                Two(cs, y, y, 3.4f, 40f); yield return Toss(Finds.Brass, a.spot, 3, 0.9f, null);
                FishShot(cs, a, 1.2f, 0.4f, 28f, 10f); a.nod = 1f; yield return cs.Hold(1.6f);
            }
            FishOver(cs, a); cs.Follow(() => a != null ? a.transform.position : spot); y.Do(Gest.Wave, 1.8f); a.Dive();
            yield return cs.Hold(1.7f);
            string[] got = { "3 driftwood", "3 rope", "3 brass" };
            if (ThreeCaught >= 3)
            {
                Mark("lulu"); yield return Plea(cs);
            }
            yield return Exit(cs, spot + Vector3.up);
            fc?.Notify($"+{got[i]}", true);
            SaveGame.Save();
        }

        /// Sol has never heard of Besbu, but he knows who writes words down. The way there is shut, and he knows
        /// who has what it takes to open it. That is why you fish for the three.
        IEnumerator SolScene()
        {
            var cs = Cutscene.I; if (cs == null) { Mark("jungle"); asking = false; yield break; }
            yield return new WaitForSeconds(1.4f); yield return Clear(cs);
            var here = Isles.All[1]; var next = Isles.All[2];
            var p = Meet(cs, "Sol", out _, 1.8f); if (p == null) { cs.End(); asking = false; yield break; } var y = You; Mark("jungle");
            cs.Score("cue_arrive"); cs.Look(Cutscene.Tone.Warm); Two(cs, y, p, 2.1f, 40f); if (moved_) { cs.Dark(1f, Cutscene.Night); StartCoroutine(cs.FadeTo(0f, 0.6f)); }
            y.Feel(Mood.Calm); yield return cs.Hold(1.2f); framed = null; partner = "Sol";
            yield return Talk(cs,
                L("You", "Are you Sol? Have you ever heard of Besbu?").M(Mood.Worried).C(Cutscene.Cut.Close),
                L("Sol", "Bes... bu...").M(Mood.Calm).G(Gest.LookDown).C(Cutscene.Cut.Close));
            // he thinks. It takes him a while
            Two(cs, y, p, 2.1f, 40f); yield return cs.Hold(1.2f); yield return CoatPause(cs, p, y); Two(cs, y, p, 2.1f, 40f); y.Do(Gest.Shrug, 1.2f); yield return cs.Hold(1.2f);
            var out_ = y.Feet + new Vector3(next.centre.x - here.centre.x, 0f, next.centre.y - here.centre.y).normalized * 50f + Vector3.up * 3f;
            yield return Talk(cs,
                L("Sol", "...no. ...no, that's gone. If it was ever there.").M(Mood.Sad).G(Gest.Shake).C(Cutscene.Cut.Close),
                L("Sol", "But there's Halvar. Writes things down. Every word he hears. He wrote down my yawn... once.").M(Mood.Calm).G(Gest.Nod).C(Cutscene.Cut.Over),
                L("Sol", "Snowdrift Isle. Go where the sun gets up... and then a bit colder. If the sea goes hard... you're there.").M(Mood.Calm).G(Gest.Point, out_).C(Cutscene.Cut.Close));
            y.Feel(Mood.Worried).Look(out_); Hero(cs, y, out_); yield return cs.Hold(1.5f); y.Look(p);
            yield return Talk(cs,
                L("You", "My boat's just wood.").M(Mood.Sad).C(Cutscene.Cut.Close),
                L("Sol", "Bram makes... iron noses. For boats. He'll want wood, and rope, and something shiny.").M(Mood.Calm).C(Cutscene.Cut.Over),
                L("Sol", "There are three odd ones... out by the reef. Everything drifts to them. They never... ask for it.").M(Mood.Happy).G(Gest.Secret).C(Cutscene.Cut.Close),
                L("Sol", "The blind one... keeps hitting its head on driftwood. It can't see your float. It likes... a good splash.").G(Gest.Nod).C(Cutscene.Cut.Over),
                L("Sol", "The deaf one is always wearing somebody's rope. Sees everything. If you wiggle... it goes home.").C(Cutscene.Cut.Close),
                L("Sol", "And the quiet one... takes buttons. Brass ones. You won't hear a thing. I never have.").M(Mood.Happy).C(Cutscene.Cut.Over));
            y.Feel(Mood.Proud).Do(Gest.Nod, 1.5f); Close(cs, y, p.Face, 1.1f); yield return cs.Hold(1.4f);
            yield return Exit(cs, p.Face); asking = false;
            News("New goal: the blind, the deaf and the silent fish");
        }

        /// Why the books don't open, and what five fire fish would change.
        IEnumerator YukiScene()
        {
            var cs = Cutscene.I; if (cs == null) { Mark("snowask"); asking = false; yield break; }
            yield return new WaitForSeconds(1.4f); yield return Clear(cs);
            var here = Isles.Named("snow");
            var p = Meet(cs, "Yuki", out _, 1.7f); if (p == null) { cs.End(); asking = false; yield break; } var y = You; Mark("snowask");
            cs.Score("cue_arrive"); cs.Look(Cutscene.Tone.Cold); Two(cs, y, p, 2f, 40f); if (moved_) { cs.Dark(1f, Cutscene.Night); StartCoroutine(cs.FadeTo(0f, 0.6f)); }
            p.Feel(Mood.Cold).Do(Gest.Shiver, 1.8f); y.Feel(Mood.Calm); yield return cs.Hold(1.6f); framed = null; partner = "Yuki";
            var rock = y.Feet + new Vector3(Isles.FireRock.x - here.centre.x, 0f, Isles.FireRock.y - here.centre.y).normalized * 50f + Vector3.up * 3f;
            yield return Talk(cs,
                L("You", "Can't Halvar get his books open at all?").M(Mood.Worried).C(Cutscene.Cut.Over),
                L("Yuki", "He tried with a s-spoon. The spoon broke. It's been like this since the fires went out.").M(Mood.Cold).G(Gest.Shake).C(Cutscene.Cut.Close),
                L("Yuki", "You can't light ice. We've t-tried. Pim tried telling it a joke.").M(Mood.Cold).G(Gest.Shiver).C(Cutscene.Cut.Over));
            y.Feel(Mood.Sad); Close(cs, y, p.Face, 1.15f); yield return cs.Hold(1.1f);
            yield return Talk(cs,
                L("Yuki", "But there's a rock out there that smokes! You can see it from the shore! And the fish round it are on FIRE!").M(Mood.Excited).G(Gest.Point, rock).C(Cutscene.Cut.Close),
                L("Yuki", "One for every fire pit! That's f-five! And then I could take this hat off! I've forgotten what's under it!").M(Mood.Happy).G(Gest.Clap).C(Cutscene.Cut.Over),
                L("Yuki", "They'll burn right through your line, though. There's a fireproof one on the workbench. It was meant for a kite.").M(Mood.Worried).G(Gest.Secret).C(Cutscene.Cut.Close));
            y.Feel(Mood.Proud).Do(Gest.Nod, 1.5f); Two(cs, y, p, 1.7f); yield return cs.Hold(1.5f);
            yield return Exit(cs, p.Face); asking = false;
            News("New goal: five fire fish for Snowdrift Isle");
        }

        /// Lulu does not want you to go.
        IEnumerator Plea(Cutscene cs)
        {
            yield return cs.FadeTo(1f, 0.6f, Cutscene.Night); Puppet.ReleaseAll(); framed = null; bool aboard = Boat.I != null && Boat.I.Aboard;
            cs.Score("cue_plea"); cs.Look(Cutscene.Tone.Sad); var l = Meet(cs, "Lulu", out bool walks, 1.8f); var y = You; l.Feel(Mood.Worried); y.Feel(Mood.Calm); if (aboard) moved_ = true;
            Two(cs, l, y, 1.9f, 38f); yield return cs.FadeTo(0f, 0.7f); yield return cs.Hold(walks ? 1.9f : 1.1f);
            var sea = y.Feet + new Vector3(Isles.All[2].centre.x - Isles.All[1].centre.x, 0f, Isles.All[2].centre.y - Isles.All[1].centre.y).normalized * 40f + Vector3.up * 3f;
            yield return Talk(cs,
                L("Lulu", "You got all three. I hoped you wouldn't. Is that bad?").M(Mood.Sad).C(Cutscene.Cut.Over),
                L("Lulu", "There's ice out there. It creeps up while you're having your lunch, and then you live there.").M(Mood.Worried).G(Gest.Point, sea).C(Cutscene.Cut.Close),
                L("Lulu", "My uncle went to have a look. He came back on a door. No hat, either.").M(Mood.Sad));
            // you look at your paw, and there is the fire again
            y.Feel(Mood.Sad).Do(Gest.LookDown, 2.4f); Close(cs, y, l.Face, 1.3f); yield return cs.Hold(1.6f);
            yield return cs.LidsTo(1f, 0.3f);
            cs.LookOff(); cs.Lit(null); framed = null;
            yield return InDream(cs, true);
            cs.Look(Cutscene.Tone.Sad); Close(cs, y, l.Face, 1.3f); y.Feel(Mood.Sad).Look(l); yield return cs.LidsTo(0f, 0.5f);
            yield return cs.Say(L("You", "My mom said it.").M(Mood.Sad)); yield return cs.Hold(0.6f); partner = "Lulu"; framed = null;
            yield return Talk(cs, L("Lulu", "And where were you?").M(Mood.Calm).C(Cutscene.Cut.Close)); y.Feel(Mood.Sad); y.Ahead(); Close(cs, y, l.Face, 1.3f); yield return cs.Hold(1.5f);
            yield return cs.Say(L("You", "...I was there.").M(Mood.Sad)); y.Do(Gest.LookDown, 1.8f); yield return cs.Hold(1.4f);
            l.Do(Gest.Sigh, 1.9f); Cutscene.Sfx("sfx_sigh", 0.5f, 1.25f); Close(cs, l, y.Face); yield return cs.Hold(1.5f);
            yield return Talk(cs,
                L("Lulu", "...Then you'd better go. Bram's got the iron hot. He's been humming all morning.").M(Mood.Sad).C(Cutscene.Cut.Over),
                L("Lulu", "And come back. Promise.").M(Mood.Worried).G(Gest.Reach).C(Cutscene.Cut.Close));
            y.Feel(Mood.Calm).Do(Gest.Heart, 2.4f); Two(cs, l, y, 1.6f); yield return cs.Hold(0.8f); y.Do(Gest.Nod, 1.6f); l.Feel(Mood.Happy); yield return cs.Hold(1.8f);
        }

        IEnumerator SnowScene()
        {
            var cs = Cutscene.I; var f = FishTable.Find(Fire);
            for (int i = 0; i < FireNeed; i++) GameLoop.I.Bag.TakeOne(f);
            WhenDone.Held = "snow";                    // the fires are lit one by one below
            Mark("snow"); Give(4, 4, 0, 3);
            SaveGame.Save();
            if (cs == null) { WhenDone.Held = null; yield break; }
            yield return new WaitForSeconds(1.7f);
            yield return Clear(cs); WhenDone.Held = "snow";
            cs.Begin(); cs.Score("cue_snow"); cs.Look(Cutscene.Tone.Cold);
            yield return cs.FadeTo(1f, 0.6f, Cutscene.Night);
            var pits = WhenDone.Of("snow"); int n = pits != null ? pits.show.Length : 0; var here = Cast("Yuki"); var hub = here.Feet;
            // the pit nearest to Yuki is where they all stand round
            int main = 0; for (int i = 1; i < n; i++) if ((pits.show[i].transform.position - hub).sqrMagnitude < (pits.show[main].transform.position - hub).sqrMagnitude) main = i;
            var pit = n > 0 ? pits.show[main].transform.position : hub; Survey(pit, Vector3.back, 26f); var eye0 = Eye(pit + Vector3.up, Vector3.back, 6.5f, 1.6f); var open = Flat(eye0 - pit).normalized; side = open; moved_ = true; stood = PlayerController.I.transform.position;
            Vector3 Ring(float a, float r = 2.3f) => Puppet.Ground(pit + Quaternion.Euler(0f, a, 0f) * -open * r + Vector3.up);
            var y = You.At(Ring(62f), pit); var yuki = Cast("Yuki").At(Ring(26f), pit); var hal = Cast("Halvar").At(Ring(-12f), pit); var sig = Cast("Sigrid").At(Ring(-50f, 2.6f), pit); var pim = Cast("Pim")?.At(Ring(-88f), pit); var pom = Cast("Pom")?.At(Ring(98f), pit);
            foreach (var p in Puppet.All) p.Feel(p == y ? Mood.Calm : Mood.Cold).Look(pit + Vector3.up * 0.4f);
            // cold ashes, and everybody shivering round them
            cs.Look(eye0 + Vector3.up * 0.9f, pit + Vector3.up * 0.75f, 46f); cs.Hand = 0.25f; cs.Blur = 0.3f; yield return cs.FadeTo(0f, 0.7f); yield return cs.Hold(1f);
            yuki.Do(Gest.Shiver, 1.6f); Close(cs, yuki, pit); yield return cs.Until(1.9f);
            var order = new List<int> { main }; for (int i = 0; i < n; i++) if (i != main) order.Add(i);
            for (int o = 0; o < order.Count; o++)
            {
                var at = pits.show[order[o]].transform.position; var start = o == 0 ? y.Face + y.Front * 0.5f + Vector3.down * 0.4f : at + Quaternion.Euler(0f, 50f, 0f) * open * 2.4f + Vector3.up * 1.2f;
                if (o == 0) { y.Do(Gest.Offer, 1.2f); cs.Look(Eye(pit + Vector3.up * 0.6f, open, 3.6f, 0.45f), pit + Vector3.up * 0.75f, 46f); cs.Lit(null); }
                else { var from = Eye(at + Vector3.up * 0.8f, open, 5.4f, 1f); cs.Look(from, at + Vector3.up * 1f, 48f); cs.Lit(null); }
                yield return cs.Hold(0.25f);
                // the fire fish jumps in by itself
                var g = FishingController.I.BuildFish(f); g.transform.localScale = Vector3.one * 1.6f; AudioHub.Play(AudioHub.Whoosh, 0.6f, 1.2f);
                for (float t = 0f; t < 1f; t += Time.deltaTime / 0.7f)
                {
                    g.transform.position = Vector3.Lerp(start, at + Vector3.up * 0.2f, t) + Vector3.up * Mathf.Sin(t * Mathf.PI) * 1.5f;
                    var d = at - start; g.transform.rotation = Quaternion.Euler(Mathf.Lerp(-55f, 70f, t), Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 0f);
                    if (Random.value < Time.deltaTime * 25f) FxLibrary.Sparkle(g.transform.position, 0.4f);
                    yield return null;
                }
                Destroy(g); pits.show[order[o]].SetActive(true); flames.Add(at); PlayerController.Shake(0.2f);
                FxLibrary.Sparkle(at + Vector3.up * 0.5f, 2.5f); AudioHub.Play(AudioHub.Whoosh, 0.9f, 0.7f); AudioHub.Play(AudioHub.Chime, 0.5f, 0.9f + o * 0.15f);
                if (o == 0)
                {
                    // the light reaches their faces
                    cs.Look(Cutscene.Tone.Warm); foreach (var p in Puppet.All) if (p != y) { p.Feel(Mood.Calm); p.Do(Gest.Gasp, 1.6f); }
                    yield return cs.Hold(0.9f); Close(cs, yuki, pit); cs.Lit(() => yuki != null ? yuki.Face : pit, 1.5f, new Color(1f, 0.62f, 0.25f)); Cutscene.Sfx("sfx_gasp", 0.6f); yield return cs.Hold(1.3f);
                    if (pim != null && pom != null) { Two(cs, hal, yuki, 1.3f); hal.Feel(Mood.Happy); yuki.Feel(Mood.Excited); yield return cs.Hold(1f); }
                }
                else yield return cs.Hold(0.8f);
            }
            WhenDone.Held = null; cs.Look(Cutscene.Tone.Gold); Cutscene.Sfx("sfx_cheer", 0.7f, 1f, AudioHub.Fanfare); framed = null; partner = "Yuki";
            foreach (var p in Puppet.All) { p.Feel(Mood.Happy); p.Hop(0.3f); if (p != y) p.Do(Gest.ArmsUp, 2.4f); }
            Crane(cs, pit + Vector3.up * 0.9f, open, 7.4f, 1.3f, 4.6f, 4.6f, 48f, 24f); yield return cs.Hold(3.8f);
            yuki.Look(y); y.Look(yuki);
            yield return Talk(cs, L("Yuki", "It's WARM! Pim, Pom, come and feel this! It's really warm!").M(Mood.Excited).G(Gest.Clap));
            if (pim != null && pom != null) { pim.Feel(Mood.Excited).Hop(0.3f); pom.Feel(Mood.Excited).Hop(0.35f); Medium(cs, pim, pit); Cutscene.Sfx("sfx_giggle", 0.6f, 1.1f); yield return cs.Hold(1.2f); }
            var wall = pit + new Vector3(Isles.StormWay[1].x - pit.x, 0f, Isles.StormWay[1].y - pit.z).normalized * 60f + Vector3.up * 5f;
            yield return Talk(cs, L("Halvar", "Hoo. I have TOES. I'd quite forgotten. And listen to that! The books are dripping!").M(Mood.Happy).G(Gest.Clap).To("Yuki"));
            yield return HalvarReads(cs, y, hal, pit);
            partner = "Sigrid"; var sv = side; side = Vector3.Cross(Vector3.up, Flat(sig.Feet - y.Feet)).normalized; if (Vector3.Dot(side, sv) < 0f) side = -side; y.At(Spot(sig.Feet, sig.Front, 1.7f), sig.Feet).Look(sig);
            yield return Talk(cs,
                L("Sigrid", "So you're off through the storm. No, don't tell me you're not, I've seen that face. I had it myself, once.").M(Mood.Proud).G(Gest.Hips),
                L("Sigrid", "See the black bit? That's the Stormy Seas. People say wait till it clears. My grandmother waited. It spins boats round like corks.").M(Mood.Stern).G(Gest.Point, wall).C(Cutscene.Cut.Close));
            // what she is pointing at
            var far = Flat(wall - pit).normalized; var out_ = Isles.Named("snow"); var rim = new Vector3(out_.centre.x, 0f, out_.centre.y) + far * (out_.radius + 6f) + Vector3.up * 5f; cs.Look(rim, rim + far * 60f + Vector3.up * 4f, 50f, far * 0.7f); cs.Lit(null); cs.Look(Cutscene.Tone.Cold); cs.Blur = 0f; AudioHub.Play(AudioHub.Thunder, 0.5f, 0.7f); yield return cs.Hold(2.8f);
            cs.Look(Cutscene.Tone.Gold); y.Feel(Mood.Worried); Close(cs, y, sig.Face); yield return cs.Hold(1f);
            yield return Talk(cs, L("Sigrid", "I drew a boat for that water when I was young. Nobody was silly enough to need it. Take the wood, take the rope. And when a big one comes, put your bow INTO it.").M(Mood.Proud).G(Gest.Offer));
            y.Feel(Mood.Proud).Do(Gest.Nod, 1.4f); Two(cs, y, sig, 1.7f); yield return cs.Hold(1.6f);
            yield return Exit(cs, pit);
            FishingController.I?.Notify("+4 driftwood, 4 rope, 3 brass", true);
            SaveGame.Save();
        }

        /// The book of words has thawed. Besbu is in it, once, and next to it the name of the one who said it.
        IEnumerator HalvarReads(Cutscene cs, Puppet y, Puppet hal, Vector3 pit)
        {
            var sv = side; partner = "Halvar"; framed = null; y.At(Spot(hal.Feet, hal.Front, 1.7f), hal.Feet).Look(hal); hal.Look(y);
            side = Vector3.Cross(Vector3.up, Flat(hal.Feet - y.Feet)).normalized; if (Vector3.Dot(side, sv) < 0f) side = -side;
            // nobody stands between the two of them
            foreach (var o in Puppet.All)
            {
                if (o == y || o == hal) continue; var ab = hal.Feet - y.Feet; float k = Mathf.Clamp01(Vector3.Dot(o.Feet - y.Feet, ab) / Mathf.Max(0.01f, ab.sqrMagnitude)); var off = Flat(o.Feet - (y.Feet + ab * k));
                if (off.magnitude < 1.3f) { var away = off.sqrMagnitude > 0.01f ? off.normalized : side; o.At(Puppet.Ground(o.Feet + away * (1.6f - off.magnitude) + Vector3.up), hal.Feet); }
            }
            yield return Talk(cs, L("You", "Halvar? Is Besbu in there?").M(Mood.Worried).C(Cutscene.Cut.Two));
            var book = new GameObject("WordBook").transform; var f = hal.Front; book.position = hal.Face + f * 0.55f + Vector3.down * 0.42f; book.rotation = Quaternion.LookRotation(-f) * Quaternion.Euler(-24f, 0f, 0f);
            PropKit.Part(book, PrimitiveType.Cube, new Vector3(0f, -0.03f, 0f), new Vector3(0.62f, 0.03f, 0.42f), Vector3.zero, Palette.Roof);
            for (int i = -1; i <= 1; i += 2) PropKit.Part(book, PrimitiveType.Cube, new Vector3(0.145f * i, 0f, 0f), new Vector3(0.27f, 0.04f, 0.37f), new Vector3(0f, 0f, 8f * i), Palette.Cream);
            hal.Cup(0.7f, 0.16f, 0.42f); hal.Look(book.position); y.Look(book.position); Medium(cs, hal, book.position);
            for (int i = 0; i < 3; i++) { Cutscene.Sfx("sfx_page", 0.8f, 0.9f + i * 0.08f, AudioHub.Page); yield return cs.Hold(0.55f); }
            yield return Talk(cs,
                L("Halvar", "Barley... bell... here. BESBU. I wrote it down once, long ago.").To("You").M(Mood.Excited).C(Cutscene.Cut.Close));
            y.Feel(Mood.Excited).Do(Gest.Gasp, 1.4f).Look(hal); Close(cs, y, hal.Face, 1.05f); Cutscene.Sfx("sfx_gasp", 0.6f); yield return cs.Hold(1.4f);
            yield return BookShut(cs, y, hal, book); framed = null;
            yield return Talk(cs,
                L("Halvar", "What it means... no. I only wrote down where I read it. The old library. I had to stand on a chair.").M(Mood.Calm).G(Gest.Shrug).C(Cutscene.Cut.Close),
                L("Halvar", "It's out past the sand people. Wear something you don't mind sneezing in.").M(Mood.Happy).G(Gest.Nod).C(Cutscene.Cut.Over));
            Destroy(book.gameObject); hal.Let(); hal.Look(y); y.Feel(Mood.Proud).Do(Gest.Nod, 1.3f); Close(cs, y, hal.Face, 1.1f); yield return cs.Hold(1.1f); side = sv;
        }

        /// The first time you meet it. You have a rod; it has the rest of the pit.
        public IEnumerator WormFilm(Cutscene cs, SandWorm worm, Vector3 middle, Vector3 dir, Vector3 right)
        {
            Vector3 Sand(Vector3 p) { p.y = Island.Height(p.x, p.z); return p; }
            Survey(middle, right, 30f); var y = Enter(cs, middle); y.Pinned = true; y.Look(middle);
            // whichever side has no old stones in the way
            float Free(Vector3 r) => Spoiled(middle + Vector3.up * 2.5f, y.Feet - dir * 3f + r * 2.2f + Vector3.up * 1f) + Spoiled(middle + Vector3.up * 2.5f, middle - dir * 7f + r * 2f + Vector3.up * 0.8f);
            if (Free(-right) < Free(right)) right = -right;
            side = right; cs.Score("cue_worm", 0.8f); cs.Look(Cutscene.Tone.Desert);
            var t = Cast("Tarik"); if (t != null) t.At(Sand(y.Feet - dir * 1.6f - right * 2.3f), middle).Feel(Mood.Worried).Look(middle);
            // the sand by the float jumps, grain by grain
            var f = Sand(FishingController.I != null ? FishingController.I.CastPoint : middle); cs.Look(f + right * 2f - dir * 1.5f + Vector3.up * 0.6f, f + Vector3.up * 0.15f, 30f); cs.Hand = 0.3f; cs.Blur = 0.8f; cs.Lit(null);
            for (int i = 0; i < 3; i++) { AudioHub.Play(AudioHub.Thud, 0.35f + i * 0.15f, 0.7f - i * 0.06f); PlayerController.Shake(0.16f + i * 0.1f); FxLibrary.Splash(f + Random.insideUnitSphere * 0.4f, 0.2f + 0.12f * i); yield return new WaitForSeconds(0.55f); }
            Close(cs, y, middle, 1.05f); y.Do(Gest.LookDown, 0.8f); yield return new WaitForSeconds(0.8f); if (t != null) { t.Do(Gest.Gasp, 1.3f); y.Look(t); } yield return new WaitForSeconds(0.45f);
            // something long goes round you under the ground
            worm.Depth = 0f; cs.Look(Sand(middle - dir * 10f + right * 3f) + Vector3.up * 2.4f, middle + Vector3.up * 0.5f, 56f); cs.Follow(() => Vector3.Lerp(middle, worm.Head, 0.5f) + Vector3.up * 0.5f); cs.Blur = 0.15f; cs.Hand = 0.7f; y.Look(worm.transform);
            for (int i = 0; i < 4; i++) { float a = i * 1.35f; var p = Sand(middle + (right * Mathf.Cos(a) + dir * Mathf.Sin(a)) * (7.5f - i * 0.6f)); worm.SwimTo(p); FxLibrary.Splash(p, 1f + i * 0.3f); y.Look(p); if (t != null) t.Look(p); AudioHub.Play(AudioHub.Thud, 0.5f + i * 0.1f, 0.6f); PlayerController.Shake(0.22f); yield return new WaitForSeconds(0.55f); }
            // right over your head
            float s = Vector3.Dot(worm.Head - middle, right) > 0f ? -1f : 1f; worm.Leap(1.9f, 5.6f, middle + right * (s * 7f)); Cutscene.Sfx("sfx_worm_roar", 0.55f, 1.25f);
            cs.Look(Sand(middle - dir * 8f + right * 1.4f) + Vector3.up * 0.75f, middle + Vector3.up * 3f, 64f); cs.Follow(() => Vector3.Lerp(middle, worm.Head, 0.6f) + Vector3.up * 2.2f); cs.Hand = 1f; y.Look(worm.Head); y.Do(Gest.Gasp, 1.7f); if (t != null) t.Do(Gest.Cover, 2.6f);
            for (float k = 0f; k < 2.2f; k += Time.deltaTime) { y.Look(worm.Head); yield return null; }
            // quiet. One breath
            Close(cs, y, middle, 1.2f); y.Feel(Mood.Worried); cs.Hand = 0.2f; yield return cs.Until(8f); if (cs.ScoreTime > 90f) yield return new WaitForSeconds(0.6f);
            // and it stands up
            worm.SwimTo(middle); worm.Rise(middle - dir * 0.5f, 3f);
            cs.Look(Sand(middle - dir * 7.5f + right * 2.6f) + Vector3.up * 0.6f, middle + Vector3.up * 1.4f, 60f); cs.Move(Sand(middle - dir * 10f + right * 1.6f) + Vector3.up * 0.6f, middle + Vector3.up * 4.9f, 66f, 2.4f); cs.Hand = 0.8f; cs.Blur = 0.1f; y.Look(worm.transform);
            yield return cs.Until(9f); Cutscene.Sfx("sfx_worm_roar", 1f); PlayerController.Shake(1f); if (t != null) t.Do(Gest.Cover, 3f); y.Do(Gest.Gasp, 2.2f);
            bool turn = false;
            for (float k = 0f; k < 3.1f; k += Time.deltaTime)
            {
                y.Look(worm.Head); if (k > 0.3f && k < 1.5f) PlayerController.Shake(Time.deltaTime * 1.6f);
                // and from up there: one very small bear
                if (!turn && k > 1.5f) { turn = true; cs.Look(worm.Head + dir * 4.2f + right * 4f + Vector3.up * 1.8f, y.Face, 40f); cs.Follow(() => y.Face - right * 0.8f + Vector3.up * 0.6f); cs.Hand = 0.5f; cs.Blur = 0.2f; }
                yield return null;
            }
            // you take the rod in both paws
            y.Feel(Mood.Stern); y.Look(worm.Head); Hero(cs, y, middle); y.Do(Gest.Offer, 1.6f); yield return new WaitForSeconds(1.25f);
            cs.Score(null); PlayerController.I.LookAtPoint(middle + Vector3.up * 1.5f);
        }

        IEnumerator DuneScene()
        {
            var cs = Cutscene.I;
            WhenDone.Held = "dune";                    // the oasis fills before your eyes below
            Mark("dune");
            SaveGame.Save();
            if (cs == null) { WhenDone.Held = null; yield break; }
            var worm = SandWorm.I; var pc = PlayerController.I; var isle = Isles.Named("sand"); var tarik = Villager.Named("Tarik"); var tarikAt = tarik != null ? tarik.transform.position : pc.transform.position;
            cs.Begin(); cs.Score("cue_dune"); cs.Look(Cutscene.Tone.Desert);
            if (worm != null)
            {
                // it lies there, panting. You go up to it. Then it gives back what it drank.
                Survey(worm.Head, pc.transform.right, 30f); var y = Enter(cs, worm.Head); flames.Clear(); var you = Flat(y.Feet - worm.Head).normalized; side = Vector3.Cross(Vector3.up, you); y.Look(worm.Head + Vector3.up * 0.6f);
                var h = worm.Head; cs.Move(h + side * 6f + you * 4.6f + Vector3.up * 1.3f, h + you * 1.4f + Vector3.up * 0.6f, 44f, 2.2f); cs.Hand = 0.3f; cs.Blur = 0.35f;
                y.WalkTo(h + you * 3f, 1.7f); yield return cs.Hold(3f);
                y.Feel(Mood.Sad); Close(cs, y, h + Vector3.up * 0.5f, 1.05f); yield return cs.Hold(1.5f);
                y.Do(Gest.Reach, 3f); cs.Look(y.Face + you * 3f + side * 1.5f + Vector3.up * 0.3f, worm.Head + Vector3.up * 0.7f, 46f); cs.Focus = worm.Head; cs.Lit(null); cs.Blur = 0.6f; yield return cs.Hold(1.6f);
                for (int i = 0; i < 3; i++) { AudioHub.Play(AudioHub.Thud, 0.4f + i * 0.15f, 0.6f - i * 0.05f); PlayerController.Shake(0.2f + 0.08f * i); if (i == 1) { y.Do(Gest.Gasp, 1.2f); y.WalkTo(y.Feet + you * 1.8f, 2.6f); } yield return new WaitForSeconds(0.42f); }
                yield return cs.Until(7.8f);
                cs.Look(h + side * 8.5f + you * 7f + Vector3.up * 1f, h + Vector3.up * 3.4f, 56f); cs.Move(h + side * 5f + you * 10f + Vector3.up * 3.2f, h + Vector3.up * 3f, 54f, 5.5f); cs.Blur = 0.15f;
                worm.Spout = true; AudioHub.Play(AudioHub.Splash, 1f, 0.5f); PlayerController.Shake(0.6f); y.Feel(Mood.Excited);
                yield return new WaitForSeconds(2.2f);
                Close(cs, y, h + Vector3.up * 2f); y.Look(h + Vector3.up * 4f).Do(Gest.Laugh, 2.2f); for (int i = 0; i < 6; i++) { FxLibrary.Splash(y.Feet + Random.insideUnitSphere * 0.7f, 0.35f); yield return new WaitForSeconds(0.25f); }
                worm.Spout = false;
                cs.Look(h + side * 7f + you * 7.5f + Vector3.up * 1.6f, h + Vector3.up * 0.6f, 46f); y.Feel(Mood.Calm).Look(h + Vector3.up * 0.5f).Do(Gest.Wave, 2.6f);
                yield return cs.Hold(0.9f);
                worm.Sink(); AudioHub.Play(AudioHub.Thud, 0.8f, 0.6f); PlayerController.Shake(0.3f);
                yield return cs.Hold(2.4f);
            }
            yield return cs.FadeTo(1f, 0.9f, Cutscene.Night);
            Puppet.ReleaseAll(); tarik?.Home(); flames.Clear();

            // the oasis: the water comes back
            var a = isle.World(isle.village + Island.Oasis); var pool = new Vector3(a.x, Island.Height(a.x, a.y), a.y);
            var b = isle.World(isle.village + Island.Oasis + new Vector2(8.5f, -5f));
            pc.Warp(new Vector3(b.x, Island.Height(b.x, b.y) + 0.1f, b.y), Mathf.Atan2(a.x - b.x, a.y - b.y) * Mathf.Rad2Deg, 12f);
            yield return new WaitForSeconds(0.6f);
            Survey(pool, pc.transform.position - pool, 26f); var eye = Eye(pool + Vector3.up, pc.transform.position - pool, 10f, 3.4f); var o = Flat(eye - pool).normalized; side = o; moved_ = false; stood = pc.transform.position;
            Vector3 Rim(float a2, float r = 5.7f) => Puppet.Ground(pool + Quaternion.Euler(0f, a2, 0f) * -o * r + Vector3.up);
            var me = You.At(Rim(58f), pool); var zah = Cast("Zahra").At(Rim(12f), pool); var tar = Cast("Tarik").At(Rim(-14f), pool); foreach (var p in Puppet.All) p.Feel(Mood.Sad).Look(pool + Vector3.up * 0.2f);
            cs.Look(eye, pool + Vector3.up * 0.4f, 48f); cs.Hand = 0.2f; cs.Blur = 0.25f; cs.Lit(null);
            yield return cs.FadeTo(0f, 1f);
            zah.Do(Gest.Sigh, 1.8f); yield return cs.Hold(1.1f);
            // first one drop, then the ground remembers
            cs.Look(pool + o * 1.9f + Vector3.up * 0.75f, pool + Vector3.up * 0.1f, 38f); for (int i = 0; i < 3; i++) { AudioHub.Play(AudioHub.Plop, 0.35f + i * 0.15f, 1.5f - i * 0.15f); FxLibrary.Splash(pool + Vector3.up * 0.1f, 0.25f + i * 0.2f); yield return cs.Hold(0.55f); }
            zah.Feel(Mood.Calm).Do(Gest.Gasp, 1.4f); tar.Feel(Mood.Calm); Two(cs, tar, zah, 1.5f); Cutscene.Sfx("sfx_gasp", 0.6f); yield return cs.Hold(1.1f); cs.Look(Cutscene.Tone.Warm);
            var w = WhenDone.Of("dune");
            if (w != null && w.show.Length > 0)
            {
                Crane(cs, pool + Vector3.up * 0.4f, o, 10.5f, 1.5f, 5.4f, 5.4f, 52f, 26f);
                var full = w.show[0].transform; full.gameObject.SetActive(true); AudioHub.Play(AudioHub.Waves, 0.9f, 1.2f);
                for (float t = 0f; t < 1f; t += Time.deltaTime / 3.4f)
                {
                    float k = Mathf.SmoothStep(0.06f, 1f, t); full.localScale = new Vector3(k, 1f, k);
                    if (Random.value < Time.deltaTime * 9f) FxLibrary.Sparkle(pool + Random.insideUnitSphere * 3f * k + Vector3.up * 0.4f, 0.5f);
                    if (Random.value < Time.deltaTime * 6f) { var e = Quaternion.Euler(0f, Random.value * 360f, 0f) * Vector3.forward * 4.4f * k; FxLibrary.Splash(pool + e + Vector3.up * 0.15f, 0.3f); }
                    yield return null;
                }
                full.localScale = Vector3.one; foreach (var g in w.hide) g.SetActive(false);
            }
            WhenDone.Held = null; Cutscene.Sfx("sfx_cheer", 0.7f, 1f, AudioHub.Fanfare); foreach (var p in Puppet.All) { p.Feel(Mood.Excited); p.Hop(0.35f); p.Do(Gest.ArmsUp, 2.4f); }
            yield return cs.Hold(1.6f);
            var lib = Isles.Named("library"); framed = null; me.At(Spot(tar.Feet, tar.Feet - zah.Feet, 1.6f), tar.Feet).Feel(Mood.Happy);
            yield return Talk(cs,
                L("Zahra", "Water! WATER! The oasis is full again!").M(Mood.Excited).G(Gest.ArmsUp).To("Tarik"),
                L("Tarik", "I will never complain about rain again. Well. Not this week.").M(Mood.Happy).G(Gest.Shrug).To("Zahra"));
            me.Look(pool + Vector3.up * 0.2f).Feel(Mood.Calm); Close(cs, me, pool, 1.1f); yield return cs.Hold(1.5f); partner = "Tarik"; tar.Look(me).Feel(Mood.Calm);
            var lw = pool + new Vector3(lib.centre.x - isle.centre.x, 0f, lib.centre.y - isle.centre.y).normalized * 50f + Vector3.up * 3f;
            yield return Talk(cs,
                L("Tarik", "Your barrel's full. I filled it twice, for the noise. And here. The book. Tell them... tell them it was the worm.").M(Mood.Proud).G(Gest.Offer).C(Cutscene.Cut.Over),
                L("Tarik", "It's the lonely one, out under the morning sun. Nobody's looked after it for years. Nobody's locked it, either.").M(Mood.Happy).G(Gest.Point, lw).C(Cutscene.Cut.Close));
            me.Feel(Mood.Proud).Look(lw); Hero(cs, me, lw); yield return cs.Hold(2f);
            yield return cs.FadeTo(1f, 0.5f, Cutscene.Night);
            yield return Exit(cs, pool);
            SaveGame.Save();
        }

        // ------------------------------------------------------------------ somebody points the way on

        float ashoreFor;

        /// Do you know which way this island lies? Then the compass marks it.
        public bool Knows(Isle s) => s != null && s.index > 0 && HasCompass && (s.index == 1 || Isles.Been(s) || (s.id is "bubble" or "deep" or "city" or "volt" ? false : s.id == "library" ? Done("dune") : Done(s.id == "snow" ? "jungle" : "snow") || HullTier > s.index));
        /// The name of an island you have heard of. Otherwise nobody has told you yet.
        public static string NameOf(Isle s) => s.index == 0 || Isles.Been(s) || I != null && I.Knows(s) ? s.name : "???";
        /// Has anybody told you why you would build this boat?
        public static bool HullKnown(int tier) => tier < 3 || Done(tier == 3 ? "jungle" : "snow") || Isles.Been(Isles.All[Mathf.Min(tier - 1, 3)]);

        float waveIn;
        /// Whoever meets you on an island is down by the dock before you can see it, and waves you in.
        void Welcome(PlayerController pc)
        {
            if (Now < Stage.Boat) return;
            waveIn -= Time.deltaTime;
            foreach (var s in Isles.All)
            {
                if (s.index == 0 || s.Boatless || s.id is "library" or "volt" || Done("way" + s.index) || s.id == "sand" && Done("dune")) continue;
                var h = Villager.Named(Host(s)); if (h == null || h.Acting) continue;
                if (!h.Posted)
                {
                    var w = s.World(0.3f, s.DockY + 2.5f); var sea = s.World(1f, s.DockY - 16f); var at = Puppet.Ground(new Vector3(w.x, 1.2f, w.y));
                    if (!Villager.Watched(h.transform.position) && !Villager.Watched(at)) h.Post(at, new Vector3(sea.x, at.y, sea.y));
                }
                else if (waveIn <= 0f && Flat(h.transform.position - pc.transform.position).magnitude < 60f) { waveIn = 5f; h.Wave(); }
            }
        }

        /// You went ashore far from the dock: they come round to you, out of your sight.
        static bool ComeRound(Villager h, PlayerController pc)
        {
            var me = pc.transform.position; if (Villager.Watched(h.transform.position)) return false;
            for (int i = 0; i < 12; i++)
            {
                var at = Spot(me, Quaternion.Euler(0f, i * 30f, 0f) * -pc.transform.forward, 8f);
                if (at.y < 0.45f || Mathf.Abs(at.y - me.y) > 1.5f || Villager.Watched(at) || Physics.CheckSphere(at + Vector3.up * 0.7f, 0.34f, ~0, QueryTriggerInteraction.Ignore)) continue;
                h.Post(at, me); return true;
            }
            return false;
        }

        void Arrivals(bool idle)
        {
            BubbleTick(); UnderTick(idle); VoltTick(idle); Welcome(PlayerController.I);
            var here = Isles.Here; var pc = PlayerController.I;
            bool can = idle && Now >= Stage.Boat && here.index > 0 && here.id != "library" && here.id != "volt" && !here.Boatless && !Done("way" + here.index) && !(here.id == "sand" && Done("dune")) && !BoatScene.On && !pc.Flying && !pc.Swimming
                && Isles.Away(here, pc.transform.position.x, pc.transform.position.z) < here.radius + 6f;
            ashoreFor = can ? ashoreFor + Time.deltaTime : 0f;
            var host = Villager.Named(Host(here));
            if (ashoreFor < 2f || host == null) return;          // they are still asleep far off: wait, do not lose the scene
            float off = Flat(host.transform.position - pc.transform.position).magnitude;
            if (off > 24f && ComeRound(host, pc)) off = 8f;
            if (off > 10f && ashoreFor < 7f) return;             // walk up to them, or they come to you
            ashoreFor = 0f;
            Mark("way" + here.index);
            StartCoroutine(ArriveScene(here));
        }

        static string Host(Isle s) => s.id == "jungle" ? "Bram" : s.id == "snow" ? "Sigrid" : s.id == "bubble" ? "Suds" : "Tarik";

        IEnumerator ArriveScene(Isle here)
        {
            var cs = Cutscene.I; if (cs == null) yield break; bool last = here.index + 1 >= Isles.All.Length || Isles.All[here.index + 1].Boatless;
            var to = here.id == "snow" ? Isles.StormWay[1] : last ? Isles.Beyond : Isles.All[here.index + 1].centre;
            string host = Host(here);
            var p = Meet(cs, host, out bool walks, here.id == "jungle" ? 2f : 1.75f, true); if (p == null) { cs.End(); Villager.Helped.Remove("q:way" + here.index); yield break; } var y = You;
            cs.Score("cue_arrive"); cs.Look(here.id == "snow" ? Cutscene.Tone.Cold : here.id == "jungle" ? Cutscene.Tone.Warm : here.id == "bubble" ? Cutscene.Tone.Gold : Cutscene.Tone.Desert);
            // from behind you: the island, and somebody coming down the path
            var d = Flat(p.Feet - y.Feet).normalized; var e = y.Face - d * 2.6f + side * 1.5f + Vector3.up * 0.55f; bool near = Spoiled(y.Face, e, y) < 5f;
            if (near) { cs.Move(e, y.Face + d * 3f + Vector3.up * 0.1f, 50f, 1.6f); cs.Focus = p.Face; } else Two(cs, y, p, 2.6f, 44f);
            if (moved_) { cs.Dark(1f, Cutscene.Night); StartCoroutine(cs.FadeTo(0f, 0.6f)); }
            y.Look(p); p.Do(Gest.Wave, 1.8f); yield return cs.Hold(walks ? 2.5f : 1.5f); for (float t = 0f; t < 2.5f && p.Walking; t += Time.deltaTime) yield return null;
            var way3 = y.Feet + new Vector3(to.x - here.centre.x, 0f, to.y - here.centre.y).normalized * 50f + Vector3.up * 3f; partner = host; framed = null;
            if (here.id == "jungle") yield return Talk(cs,
                L("Bram", "New face! Bram see you come. Nice boat. Small boat. What you look for?").M(Mood.Happy).G(Gest.Belly),
                L("You", "Besbu. My mom said it. In a dream, but... she said it.").M(Mood.Worried).C(Cutscene.Cut.Close),
                L("Bram", "Besbu? Is banana? ...Not banana. Then Bram not know.").M(Mood.Calm).G(Gest.Shrug).C(Cutscene.Cut.Close),
                L("Bram", "Ask Sol. Sol up there. Sol older than tree Sol is in. You ask, you eat, you sleep, Sol answer.").M(Mood.Happy).G(Gest.Nod).C(Cutscene.Cut.Over));
            else if (here.id == "snow") yield return Talk(cs,
                L("Sigrid", "Ha! Through the ice! In THAT! Either you're lost or you're my kind of idiot.").M(Mood.Cold),
                L("You", "I'm looking for a word. Sol says there's somebody here who writes them down.").M(Mood.Worried).C(Cutscene.Cut.Close),
                L("Sigrid", "Halvar? Oh, he's got shelves of words. You could break a window with them. Frozen solid.").M(Mood.Cold).G(Gest.Shake).C(Cutscene.Cut.Close),
                L("Sigrid", "Yuki's the one to talk to, if you can understand her through the scarf. Warm us up and you can have your book.").M(Mood.Stern).G(Gest.Hips).C(Cutscene.Cut.Over));
            else if (here.id == "bubble") yield return SudsTalk(cs, y, p, here);
            else
            {
                SaveGame.Save();
                yield return Talk(cs,
                    L("Tarik", "You came out of THAT? In THAT? Sit. Sit down. You're dripping on my only dry chair. ...They're all dry. Sit.").M(Mood.Worried).G(Gest.Shrug),
                    L("You", "I'm trying to get to the old library.").M(Mood.Worried).C(Cutscene.Cut.Close),
                    L("Tarik", "The library! I had a book out from there. It's... overdue. Let's not go into how much.").M(Mood.Happy).G(Gest.Nod).C(Cutscene.Cut.Close),
                    L("Tarik", "It's a dry way out, though, and I can't fill your barrel. I can't fill my own cup. Look. Sand.").M(Mood.Sad).G(Gest.Shake).C(Cutscene.Cut.Over),
                    L("Tarik", "We had a whole oasis. Then something came up under the pit, and it was thirsty. You can see where it lay. It goes past my house. Twice.").M(Mood.Worried).G(Gest.LookDown).C(Cutscene.Cut.Close),
                    L("Tarik", "My brother made a line for it. Weighted, heavy as an anchor. Then he looked at the pit for a while and took up pottery.").M(Mood.Stern).G(Gest.Hips).C(Cutscene.Cut.Over),
                    L("Tarik", "If you got it to spit all that out... I'd draw you a map to that library myself. I'd even let you take my book back.").M(Mood.Excited).G(Gest.ArmsUp).C(Cutscene.Cut.Close));
            }
            y.Do(Gest.Nod, 1.4f); Two(cs, y, p, 1.7f); p.Feel(here.id == "snow" ? Mood.Cold : Mood.Happy).Look(y); yield return cs.Hold(1.6f);
            yield return Exit(cs, p.Face); Villager.Named(host)?.Home();          // back to work, once you look away
            if (here.id != "bubble") News(here.id == "sand" ? "New goal: bring the water back" : here.id == "snow" ? "New goal: talk to Yuki about the frozen books" : "New goal: ask Sol about Besbu");
            SaveGame.Save();
        }
    }
}
