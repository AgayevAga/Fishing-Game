using System;
using System.Collections.Generic;
using UnityEngine;

namespace LanternCove
{
    public enum GearResult { Ok, Owned, NeedCoins, NeedFinds, NeedLanterns, NotAtStall, NeedBoat, Gift, NotHere }

    /// One thing you can make at the workbench. Numbers in Design/Balance.md ("The workbench").
    public class BenchStep
    {
        public string name, gives, desc;
        public int lanterns;                 // lanterns lit (beyond the first) before it can be made
        public long coins;
        public int[] finds = new int[4];     // wood, rope, glass, brass
        // what it does
        public string space;                 // bag: the grid
        public string opens; public float luck = 1f, pull = 1f;   // rod
        public float arc, slow;              // reel
        public int strain, danger = 2;       // line
        public float sooner, big;            // float
        // the boat
        public float speed, range;           // m/s, and how far she went from the big island
        public float tough = 1f; public bool ice;   // knocks hurt this much less; breaks ice
        public int only;                     // sold on this island alone (Isle.index), 0 anywhere
        public int box;                      // fish the box holds
        public float lamp;                   // night at sea: bites sooner by this much, and more luck
        public string[] talk;                // what Barnaby says when he sees it
    }

    public class BenchTrack
    {
        public string id, name, what;
        public BenchStep[] steps;            // steps[0] is what you start with
    }

    /// The workbench. Five lines of upgrades, built from coins and from finds you
    /// fished up yourself; lit lanterns open the later steps. Everything built stays yours.
    public class Tackle : MonoBehaviour
    {
        public static Tackle I { get; private set; }
        public const int Bag = 0, RodLine = 1, Reel = 2, Line = 3, Float = 4;
        /// The boatyard's lines. The first GearTracks are the workbench's.
        public const int Hull = 5, Sail = 6, Lamp = 7, Box = 8, GearTracks = 5;

        static BenchStep S(string name, string gives, string desc, int lanterns = 0, long coins = 0, int w = 0, int r = 0, int g = 0, int b = 0) =>
            new BenchStep { name = name, gives = gives, desc = desc, lanterns = lanterns, coins = coins, finds = new[] { w, r, g, b } };
        static BenchStep With(BenchStep s, Action<BenchStep> set) { set(s); return s; }

        public static readonly BenchTrack[] Tracks =
        {
            new BenchTrack { id = "bag", name = "Bag", what = "More room to pack.", steps = new[]
            {
                With(S("Old Sack", "18 squares", "Holds a little. Smells of a lot."), s => s.space = ".XXX./XXXXX/XXXXX/XXXXX"),
                With(S("Wicker Basket", "26 squares", "Woven by Barnaby's aunt. Don't mention the hole.", 0, 10, w: 1), s => s.space = ".XXXX./XXXXXX/XXXXXX/XXXXXX/.XXXX."),
                With(S("Fisher's Creel", "33 squares", "A proper creel with a strap.", 2, 35, w: 2, r: 2), s => s.space = ".XXXXX./XXXXXXX/XXXXXXX/XXXXXXX/XXXXXXX"),
                With(S("Cold Crate", "38 squares", "Packed with sea ice. Long fish lie flat in it.", 4, 70, r: 2, g: 2), s => s.space = ".XXXXXX./XXXXXXXX/XXXXXXXX/XXXXXXXX/XXXXXXXX"),
                With(S("Twins' Wagon", "50 squares", "Nettie and Nib's old toy wagon. The wheel squeaks. It still rolls.", 6, 120, w: 3, b: 2), s => s.space = ".XXXXXXX./XXXXXXXXX/XXXXXXXXX/XXXXXXXXX/XXXXXXXXX/.XXXXXXX."),
            } },
            new BenchTrack { id = "rod", name = "Rod", what = "A stronger pull, and bigger fish.", steps = new[]
            {
                With(S("Twig Rod", "Good enough for a start", "Barnaby's old spare. It bends, it mostly works."), s => s.opens = "the sea"),
                With(S("Willow Rod", "Pulls harder, bigger fish bite", "Cut from the old willow by the lagoon. Light and springy.", 0, 15, w: 2), s => { s.opens = "the Open Sea, off the north shore"; s.luck = 1.25f; s.pull = 1.15f;
                    s.talk = new[] { "You made the willow one! I cut that branch myself, years ago.", "It'll hold a good deal more than that twig. Go and see." }; }),
                With(S("Keeper's Rod", "Strong enough for island fish", "Heavy brass rings. Very old, very strong.", 2, 50, r: 2, b: 1), s => { s.opens = "the Western Deeps"; s.luck = 1.5f; s.pull = 1.3f;
                    s.talk = new[] { "That's the old lighthouse keeper's rod. She'd be glad it's fishing again.", "The fish out on the islands pull like mules. That one will hold them." }; }),
                With(S("Tidewalker Rod", "The big ones come up", "Washed up on the beach, still strung.", 4, 90, g: 2, b: 2), s => { s.opens = "the big fish"; s.luck = 1.8f; s.pull = 1.45f;
                    s.talk = new[] { "Washed up, did it? The sea gives things back sometimes.", "That one could lift a cow. Please don't." }; }),
                With(S("Lantern Rod", "The strongest there is", "A tiny light burns in the tip.", 6, 150, g: 3, b: 3), s => { s.opens = "the biggest fish"; s.luck = 2.2f; s.pull = 1.6f;
                    s.talk = new[] { "A light in the tip! They'll come up just to see what it is.", "Go and see what bites. Then come and tell me!" }; }),
            } },
            new BenchTrack { id = "reel", name = "Reel", what = "A calmer line, a slower fish.", steps = new[]
            {
                S("Squeaky Reel", "It turns, at least", "Complains with every click."),
                With(S("Oiled Reel", "The line strains a little less", "One drop of fish oil. It stopped complaining.", 0, 12, r: 1), s => s.arc = 0.08f),
                With(S("Brass Reel", "The line strains less", "Runs smooth and sounds expensive.", 2, 35, r: 1, b: 1), s => s.arc = 0.16f),
                With(S("Steady Reel", "Strains less, and fish run slower", "It waits for you. Most things don't.", 4, 70, b: 2), s => { s.arc = 0.22f; s.slow = 0.07f; }),
                With(S("Clockwork Reel", "The calmest line, the slowest runs", "It ticks like the clock in an empty house.", 6, 120, g: 1, b: 2), s => { s.arc = 0.3f; s.slow = 0.14f; }),
            } },
            new BenchTrack { id = "line", name = "Line", what = "Holds longer while it's red.", steps = new[]
            {
                S("Thin Line", "Snaps after 1.5 s in the red", "More hope than line."),
                With(S("Twisted Line", "Snaps after 1.75 s in the red", "Two thin lines make a better one.", 0, 12, r: 2), s => s.strain = 1),
                With(S("Waxed Line", "Snaps after 2 s in the red", "Water runs right off it.", 3, 40, r: 2, g: 1), s => s.strain = 2),
                With(S("Fireproof Line", "Fire fish can't burn it. 2.25 s in the red", "Spun from ice-goat wool. Leaping fish can't hurt it as much, either.", 5, 90, r: 2, g: 1), s => { s.strain = 3; s.danger = 1; s.only = 2; }),
                With(S("Weighted Anchor-Line", "Holds a Dune Worm. 2.5 s in the red", "Little anchors all along it. Heavy as a promise.", 6, 150, r: 3, b: 2), s => { s.strain = 4; s.danger = 1; s.only = 3; }),
            } },
            new BenchTrack { id = "float", name = "Float", what = "Fish come sooner, and bigger.", steps = new[]
            {
                S("Old Cork", "It floats", "From a bottle. Best not ask which."),
                With(S("Painted Float", "Fish come a little sooner", "Red on top, so the fish know it's you.", 0, 10, w: 1), s => s.sooner = 0.1f),
                With(S("Feather Float", "Sooner, and more big ones", "A gull left it on the windowsill.", 2, 30, w: 1, g: 1), s => { s.sooner = 0.18f; s.big = 0.25f; }),
                With(S("Glass Float", "Sooner still, bigger still", "There's a little weather inside.", 4, 65, g: 2), s => { s.sooner = 0.26f; s.big = 0.5f; }),
                With(S("Firefly Float", "They can't wait to meet you", "Three fireflies moved in. They pay no rent.", 6, 110, g: 2, b: 1), s => { s.sooner = 0.35f; s.big = 0.8f; }),
            } },
            new BenchTrack { id = "hull", name = "Boat", what = "How far she goes, and what she survives.", steps = new[]
            {
                S("No boat yet", "You fish from the shore", "The sea starts where the dock ends."),
                With(S("The Tern", "Your own boat!", "Small, dry and stubborn. The whole village built her for you.", 0, 30, w: 2, r: 1), s => { s.range = 92f;
                    s.talk = new[] { "The Tern! The whole village had a paw in her.", "Parrot Isle first. Past that... I never went past that." }; }),
                With(S("The Sea Tern", "A tougher hull that takes knocks", "Wider in the hip. She shrugs at waves.", 3, 80, w: 3, r: 2), s => { s.range = 128f; s.tough = 1.6f; }),
                With(S("The Ice Tern", "Breaks through ice!", "An iron beak on the bow. Ice gets out of her way.", 4, 190, w: 3, r: 3, b: 3), s => { s.range = 185f; s.tough = 2.4f; s.ice = true;
                    s.talk = new[] { "An icebreaker. From our own little dock. Well I never.", "So that's what it takes to go and ask this Halvar. She'll get you through.", "Wear something warm. And come back and tell me what it's like." }; }),
                With(S("The Storm Tern", "Holds her course in the Stormy Seas!", "A deep keel, a heavy rudder and a lot of rope. Big waves shove her about far less.", 6, 320, w: 4, r: 4, b: 3), s => { s.range = 260f; s.tough = 3.4f; s.ice = true;
                    s.talk = new[] { "A storm boat! Past the snow the sea never sleeps, they say.", "There is an old library out there, my mother said. Full of books, and nobody in it.", "Come back, mind. We'd miss you." }; }),
            } },
            new BenchTrack { id = "sail", name = "Sail", what = "A quicker way out, and home.", steps = new[]
            {
                With(S("Two Oars", "Slow and honest", "They squeak in time."), s => s.speed = 4f),
                With(S("Patched Sail", "Half again as fast", "Three bedsheets and a tablecloth.", 0, 35, w: 1, r: 2), s => s.speed = 6f),
                With(S("Red Sail", "Twice as fast as oars", "You can see it from the village. Everyone waves.", 2, 75, r: 3, b: 1), s => s.speed = 8f),
                With(S("Storm Sail", "As fast as the wind", "The wind asks first before it lets go.", 5, 130, r: 3, g: 1, b: 2), s => s.speed = 10.5f),
            } },
            new BenchTrack { id = "lamp", name = "Lamp", what = "For fishing at sea in the dark.", steps = new[]
            {
                S("No lamp", "Dark is dark", "The moon does what it can."),
                With(S("Bow Lamp", "Night fish come sooner to the boat", "Fish are nosy. So is the dark.", 1, 45, g: 2, b: 1), s => s.lamp = 0.2f),
                With(S("Keeper's Lens", "Sooner still, and stranger ones", "Cut from the old lighthouse glass.", 4, 95, g: 3, b: 2), s => s.lamp = 0.4f),
            } },
            new BenchTrack { id = "box", name = "Fish box", what = "Room for more on board.", steps = new[]
            {
                S("No box", "Only your bag", "The bilge doesn't count."),
                With(S("Fish Box", "Holds 6 fish when the bag is full", "Planks, nails and a lid that mostly shuts.", 0, 30, w: 3), s => s.box = 6),
                With(S("Ice Box", "Holds 14 fish", "Tilda won't say where the ice comes from in summer.", 3, 80, w: 2, r: 1, g: 1), s => s.box = 14),
            } },
        };

        // ------------------------------------------------------------------ the workbench

        readonly int[] tiers = new int[9];
        /// Finds kept in the chest (every chest, on land and on the boat, is the same one): wood, rope, glass, brass.
        public readonly int[] Shed = new int[4];

        public int Tier(int track) => tiers[track];
        public BenchStep Now(int track) => Tracks[track].steps[tiers[track]];
        /// The Sea Tern (step 2) is not sold any more: what Sol's three fish give is just enough for the Ice Tern.
        int NextTier(int track) => track == Hull && tiers[track] == 1 ? 3 : tiers[track] + 1;
        public BenchStep Next(int track) => NextTier(track) < Tracks[track].steps.Length ? Tracks[track].steps[NextTier(track)] : null;
        public int RodTier => tiers[RodLine];
        public int BuiltCount { get { int n = 0; for (int i = 0; i < GearTracks; i++) n += tiers[i]; return n; } }

        // the boat
        public bool HasBoat => tiers[Hull] > 0;
        public float BoatSpeed => Now(Sail).speed;
        public float BoatRange => Now(Hull).range;
        public float BoatTough => Now(Hull).tough;
        public bool BreaksIce => Now(Hull).ice;
        /// Holds her course in the Stormy Seas (the Storm Tern).
        public bool Steady => tiers[Hull] >= 4;
        public float LampPower => Now(Lamp).lamp;

        /// (track, the step just made)
        public event Action<int, BenchStep> Built;
        public event Action Changed;

        void Awake() { I = this; }
        void OnDestroy() { if (I == this) I = null; }

        static long Coins => GameLoop.I != null ? GameLoop.I.Coins : 0;
        static int Lit => Lanterns.I != null ? Lanterns.I.Lit : 0;
        public static bool AtStall => MarketZone.InShop || Merchant.AnyNear;

        /// The next step belongs to a part of the story you have not come to yet: the workbench doesn't tell.
        public bool Veiled(int track)
        {
            var s = Next(track); if (s == null) return false;
            return s.only > 0 && !Isles.Been(Isles.All[s.only]) || track == Hull && HasBoat && !Chapter.HullKnown(NextTier(Hull));
        }

        /// What stands between you and the next step of this track.
        public GearResult Check(int track, bool requireStall = true)
        {
            var s = Next(track);
            if (s == null) return GearResult.Owned;
            if (track == Hull && !HasBoat) return GearResult.Gift;   // the first boat is the village's gift (Chapter.cs)
            if (track > Hull && !HasBoat) return GearResult.NeedBoat;
            if (Veiled(track) || s.only > 0 && Isles.Here.index != s.only) return GearResult.NotHere;
            if (Lit < s.lanterns) return GearResult.NeedLanterns;
            for (int i = 0; i < 4; i++) if (Shed[i] < s.finds[i]) return GearResult.NeedFinds;
            if (Coins < s.coins) return GearResult.NeedCoins;
            if (requireStall && !AtStall) return GearResult.NotAtStall;
            return GearResult.Ok;
        }

        /// A step given, not bought: the village's boat.
        public void Gift(int track)
        {
            var s = Next(track);
            if (s == null) return;
            tiers[track]++;
            Changed?.Invoke();
            Built?.Invoke(track, s);
        }

        public GearResult Build(int track, bool requireStall = true)
        {
            var r = Check(track, requireStall);
            if (r != GearResult.Ok) return r;
            var s = Next(track);
            if (!GameLoop.I.Spend(s.coins)) return GearResult.NeedCoins;
            for (int i = 0; i < 4; i++) Shed[i] -= s.finds[i];
            tiers[track] = NextTier(track);
            if (track == Bag || track == Box) ApplyBag();
            Changed?.Invoke();
            Built?.Invoke(track, s);
            return GearResult.Ok;
        }

        /// Puts finds away in the chest. Returns how many came in.
        public int Store(List<FishSpecies> finds)
        {
            foreach (var f in finds) { int i = Finds.Index(f); if (i >= 0) Shed[i]++; }
            if (finds.Count > 0) Changed?.Invoke();
            return finds.Count;
        }

        /// Gives the live bag its size. Fish with no room (only after an old save) are paid for.
        public void ApplyBag()
        {
            var loop = GameLoop.I;
            if (loop == null) return;
            loop.Bag.BoxSize = Now(Box).box;
            long paid = 0;
            foreach (var i in loop.Bag.SetSpace(Now(Bag).space)) paid += i.coins;
            if (paid > 0) loop.AddBonus(paid);
        }

        // what the gear does
        public float Pull => Now(RodLine).pull;
        public float ArcBonus => Now(Reel).arc;
        public float Slow => Now(Reel).slow;
        /// Seconds of extreme force before the line snaps, and how fast a leaping fish wears it.
        public float LineHold => 1.5f + 0.25f * Now(Line).strain;
        public float LeapWear => Now(Line).danger > 1 ? 1f : 0.6f;
        public float BiteSooner => Now(Float).sooner;
        public float BigBonus => Now(Float).big;
        /// Luck from the rod and how far you cast (0..1).
        /// A better rod and a long cast bring up the bigger fish.
        public float BigFish(float castPower01) => (Luck(castPower01) - 1f) * 0.6f;
        public float Luck(float castPower01 = 0f) => Now(RodLine).luck * (1f + 0.25f * Mathf.Clamp01(castPower01));

        /// The first rod that can fish this water.
        public static int RodFor(WaterZone z) => Island.VillageOnly ? 0 : z switch
        {
            WaterZone.River => 1, WaterZone.OpenSea => 2, WaterZone.Deeps => 2, WaterZone.Lake => 3, _ => 0,
        };


        /// How many kinds of fish are in the journal (the boot doesn't count).
        public static int Found
        {
            get
            {
                int n = 0;
                if (GameLoop.I != null) foreach (var s in GameLoop.I.Discovered) { var f = FishTable.Find(s); if (f != null && !f.junk) n++; }
                return n;
            }
        }

        // ------------------------------------------------------------------ save

        public void Capture(SaveGame.Data d)
        {
            d.tiers = new List<int>(tiers);
            d.shed = new List<int>(Shed);
        }

        public void LoadState(SaveGame.Data d)
        {
            for (int i = 0; i < tiers.Length; i++) tiers[i] = i < d.tiers.Count ? Mathf.Clamp(d.tiers[i], 0, Tracks[i].steps.Length - 1) : 0;
            for (int i = 0; i < Shed.Length; i++) Shed[i] = i < d.shed.Count ? Mathf.Max(0, d.shed[i]) : 0;
            Changed?.Invoke();
        }
    }
}
