using System;
using System.Collections.Generic;
using UnityEngine;

namespace LanternCove
{
    /// Small nice surprises: two stars per species with Barnaby's gifts at star
    /// milestones, a fish Barnaby fancies today, and sunken chests. Nothing here punishes a lost fish.
    public class Thrills : MonoBehaviour
    {
        public static Thrills I { get; private set; }

        public const int StarCaught = 1, StarBig = 2;
        public const float DailyMult = 1.5f, GoldenMult = 2f;

        /// Species name -> star bits.
        public readonly Dictionary<string, int> Stars = new Dictionary<string, int>();
        public int GiftsGiven { get; private set; }
        public int GoldenLures { get; private set; }     // the next N real fish are golden
        public int ChestsOpened { get; private set; }

        public event Action<Gift> GiftGiven;

        /// A chest hooked from the bottom. Handled like the bottle: never goes in the bag.
        public static readonly FishSpecies Chest = new FishSpecies
        {
            name = "Sunken Chest", value = 0, weight = 0f, strength = 0.3f, size = 0.75f,
            color = new Color(0.55f, 0.36f, 0.2f), accent = new Color(0.95f, 0.75f, 0.3f), flavor = "Heavy. Something rattles inside.",
        };

        public class Gift
        {
            public int stars;
            public string name, desc;
            public int coins, finds, lures;
            public float big;
        }

        public static readonly Gift[] Gifts =
        {
            new Gift { stars = 5,  name = "Pocket money",        desc = "+20 coins",                            coins = 20 },
            new Gift { stars = 10, name = "Lucky charm",         desc = "Big fish bite a little more often",    big = 0.25f },
            new Gift { stars = 16, name = "Barnaby's good word", desc = "+40 coins",                            coins = 40 },
            new Gift { stars = 22, name = "Juniper's old net",        desc = "3 driftwood, rope, glass and brass",   finds = 3 },
            new Gift { stars = 28, name = "Fen's spare change",  desc = "+50 coins",                            coins = 50 },
            new Gift { stars = 34, name = "Barbed hook",         desc = "Big fish bite more often still",       big = 0.25f },
            new Gift { stars = 40, name = "Nettie's ribbon",        desc = "2 of every find, and +60 coins",      finds = 2, coins = 60 },
            new Gift { stars = 48, name = "Master of the Cove",  desc = "+150 coins",                           coins = 150 },
        };

        public float GiftBig { get { float n = 0f; for (int i = 0; i < GiftsGiven && i < Gifts.Length; i++) n += Gifts[i].big; return n; } }
        public Gift NextGift => GiftsGiven < Gifts.Length ? Gifts[GiftsGiven] : null;

        public static int MaxStars { get { int n = 0; foreach (var f in FishTable.All) if (!f.junk) n += 2; return n; } }
        public int StarTotal { get { int n = 0; foreach (var f in FishTable.All) n += Bits(StarsOf(f)); return n; } }
        public int StarsOf(FishSpecies f) => f != null && Stars.TryGetValue(f.name, out int b) ? b : 0;
        static int Bits(int b) => (b & 1) + ((b >> 1) & 1);

        // ------------------------------------------------------------- fish of the day

        int dailyDay = -1, dailyLevel = -1;
        FishSpecies daily;

        /// The fish Barnaby fancies today (he pays half again for it). Always one you can reach now.
        public FishSpecies Daily
        {
            get
            {
                int day = WorldClock.I != null ? WorldClock.I.Day : 1;
                int lvl = Tackle.I != null ? Tackle.I.RodTier : 0;
                if (day != dailyDay || lvl != dailyLevel || daily == null)
                {
                    dailyDay = day; dailyLevel = lvl;
                    var pool = new List<FishSpecies>();
                    var open = Progression.OpenMask;
                    foreach (var f in FishTable.All) if (FishTable.Askable(f) && (f.zones & open) != 0) pool.Add(f);
                    var r = new System.Random(day * 7919 + 13);
                    daily = pool.Count > 0 ? pool[r.Next(pool.Count)] : null;
                }
                return daily;
            }
        }

        void Awake()
        {
            I = this;
        }

        void OnDestroy() { if (I == this) I = null; }

        void Start()
        {
            if (GameLoop.I != null) GameLoop.I.Caught += OnCaught;
        }

        /// Coins multiplier for one catch, applied when it goes in the bag.
        public float CoinMult(FishSpecies f, bool golden)
        {
            float m = 1f;
            if (golden) m *= GoldenMult;
            if (f != null && f == Daily) m *= DailyMult;
            return m;
        }

        /// A junk bite sometimes turns out to be a chest instead; very rarely any bite does.
        public bool RollChest(FishSpecies rolled)
        {
            if (rolled == null) return false;
            if (rolled.junk) return UnityEngine.Random.value < 0.45f;
            return UnityEngine.Random.value < 0.015f;
        }

        void OnCaught(CatchInfo c)
        {
            if (c.fish.junk) return;
            int had = StarsOf(c.fish);
            int bits = had | StarCaught | (c.tier >= 1 ? StarBig : 0);
            if (bits != had)
            {
                Stars[c.fish.name] = bits;
                AudioHub.Play(AudioHub.Ding, 0.6f, 1.25f);
                CheckGifts();
            }
        }

        void CheckGifts()
        {
            while (NextGift != null && StarTotal >= NextGift.stars)
            {
                var g = NextGift;
                GiftsGiven++;
                if (g.coins > 0) GameLoop.I?.AddBonus(g.coins);
                if (g.finds > 0 && Tackle.I != null) { var l = new List<FishSpecies>(); for (int k = 0; k < g.finds; k++) l.AddRange(Finds.All); Tackle.I.Store(l); }
                GiftGiven?.Invoke(g);
                FishingController.I?.Notify($"Barnaby's gift: {g.name}! {g.desc}", true);
                AudioHub.Play(AudioHub.Coin, 0.9f);
                AudioHub.Play(AudioHub.Chime, 0.8f, 1.2f);
                FxLibrary.Festival();
            }
        }

        /// What was in the chest.
        public void OpenChest(Vector3 at)
        {
            ChestsOpened++;
            int lvl = Progression.I != null ? Progression.I.Level : 1;
            float r = UnityEngine.Random.value;
            FxLibrary.Sparkle(at, 1.6f);
            AudioHub.Play(AudioHub.Coin, 1f, 0.9f);
            if (r < 0.2f)
            {
                long c = GameLoop.I != null ? GameLoop.I.AddBonus(18 + lvl) : 0;
                FishingController.I?.Notify($"A purse with {Num.Short(c)} coins in it.", true);
            }
            else if (r < 0.32f)
            {
                long c = GameLoop.I != null ? GameLoop.I.AddBonus(30 + lvl * 2) : 0;
                FishingController.I?.Notify($"Treasure! {Num.Short(c)} old coins.", true);
            }
            else
            {
                long c = GameLoop.I != null ? GameLoop.I.AddBonus(UnityEngine.Random.Range(6, 13) + lvl) : 0;
                FishingController.I?.Notify($"The chest held {Num.Short(c)} coins.", true);
            }
        }

        public void LoadState(List<string> names, List<int> bits, int gifts, int lures)
        {
            Stars.Clear();
            if (names != null && bits != null)
                for (int i = 0; i < names.Count && i < bits.Count; i++) Stars[names[i]] = bits[i];
            GiftsGiven = Mathf.Clamp(gifts, 0, Gifts.Length);
            GoldenLures = Mathf.Max(0, lures);
        }

        public void Capture(List<string> names, List<int> bits, out int gifts, out int lures)
        {
            foreach (var kv in Stars) { names.Add(kv.Key); bits.Add(kv.Value); }
            gifts = GiftsGiven; lures = GoldenLures;
        }
    }
}
