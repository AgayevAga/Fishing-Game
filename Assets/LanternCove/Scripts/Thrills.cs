using System;
using System.Collections.Generic;
using UnityEngine;

namespace LanternCove
{
    /// The small reasons to cast "just once more": a catch streak that multiplies coins, rare golden
    /// fish, three stars per species with Barnaby's gifts at star milestones, a fish of the day that
    /// sells for triple, and sunken chests.
    public class Thrills : MonoBehaviour
    {
        public static Thrills I { get; private set; }

        public const int StarCaught = 1, StarBig = 2, StarGolden = 4;
        public const float DailyMult = 3f, GoldenMult = 4f;

        public int Streak { get; private set; }
        public int BestStreak { get; private set; }
        public float StreakMult => 1f + Mathf.Min(10, Streak) * 0.1f;   // x1 .. x2

        /// Species name -> star bits.
        public readonly Dictionary<string, int> Stars = new Dictionary<string, int>();
        public int GiftsGiven { get; private set; }
        public int GoldenLures { get; private set; }     // the next N real fish are golden
        public int ChestsOpened { get; private set; }

        public event Action<int> StreakLost;                 // the streak that was lost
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
            public int coins, slots, lures;
            public float golden, sell;
        }

        public static readonly Gift[] Gifts =
        {
            new Gift { stars = 5,  name = "Pocket money",       desc = "+150 coins",                          coins = 150 },
            new Gift { stars = 10, name = "Lucky charm",        desc = "Golden fish +2%",                     golden = 0.02f },
            new Gift { stars = 16, name = "Barnaby's good word",desc = "Every fish sells for 10% more",       sell = 0.1f },
            new Gift { stars = 22, name = "Old Bell net",       desc = "Each bag slot holds 5 more fish",     slots = 5 },
            new Gift { stars = 28, name = "Golden lures",       desc = "Your next 3 fish are golden",         lures = 3 },
            new Gift { stars = 36, name = "Gilded hook",        desc = "Golden fish +2%, sells +10%",         golden = 0.02f, sell = 0.1f },
            new Gift { stars = 44, name = "Pip's ribbon",       desc = "Bag slots hold 5 more, +600 coins",   slots = 5, coins = 600 },
            new Gift { stars = 54, name = "Master of the Cove", desc = "+2,000 coins and a golden lure each", coins = 2000, lures = 5 },
        };

        public int ExtraStack { get { int n = 0; for (int i = 0; i < GiftsGiven; i++) n += Gifts[i].slots; return n; } }
        public float GiftGolden { get { float n = 0f; for (int i = 0; i < GiftsGiven; i++) n += Gifts[i].golden; return n; } }
        public float SellBonus { get { float n = 0f; for (int i = 0; i < GiftsGiven; i++) n += Gifts[i].sell; return n; } }
        public Gift NextGift => GiftsGiven < Gifts.Length ? Gifts[GiftsGiven] : null;

        public float GoldenChance => 0.03f + Mathf.Min(10, Streak) * 0.004f + GiftGolden;

        public static int MaxStars { get { int n = 0; foreach (var f in FishTable.All) if (!f.junk) n += 3; return n; } }
        public int StarTotal { get { int n = 0; foreach (var kv in Stars) n += Bits(kv.Value); return n; } }
        public int StarsOf(FishSpecies f) => f != null && Stars.TryGetValue(f.name, out int b) ? b : 0;
        static int Bits(int b) => (b & 1) + ((b >> 1) & 1) + ((b >> 2) & 1);

        // ------------------------------------------------------------- fish of the day

        int dailyDay = -1, dailyLevel = -1;
        FishSpecies daily;

        /// One species a day sells for triple. It is always one the player can reach right now.
        public FishSpecies Daily
        {
            get
            {
                int day = WorldClock.I != null ? WorldClock.I.Day : 1;
                int lvl = Progression.I != null ? Progression.I.Level : 1;
                if (day != dailyDay || lvl != dailyLevel || daily == null)
                {
                    dailyDay = day; dailyLevel = lvl;
                    var pool = new List<FishSpecies>();
                    var open = Progression.OpenMask;
                    foreach (var f in FishTable.All) if (!f.junk && (f.zones & open) != 0) pool.Add(f);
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
            if (FishingController.I != null) FishingController.I.Lost += OnLost;
            if (Legends.I != null) Legends.I.Landed += _ => { Streak++; if (Streak > BestStreak) BestStreak = Streak; };
        }

        /// Coins multiplier for one catch, applied when it goes in the bag.
        public float CoinMult(FishSpecies f, bool golden)
        {
            float m = StreakMult * (1f + SellBonus);
            if (golden) m *= GoldenMult;
            if (f != null && f == Daily) m *= DailyMult;
            return m;
        }

        public void AddGoldenLure() => GoldenLures++;

        public bool RollGolden()
        {
            if (GoldenLures > 0) { GoldenLures--; return true; }
            return UnityEngine.Random.value < GoldenChance;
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
            Streak++;
            if (Streak > BestStreak) BestStreak = Streak;
            int had = StarsOf(c.fish);
            int bits = had | StarCaught | (c.tier >= 1 ? StarBig : 0) | (c.golden ? StarGolden : 0);
            if (bits != had)
            {
                Stars[c.fish.name] = bits;
                int gained = Bits(bits) - Bits(had);
                if (had != 0) FishingController.I?.Notify($"+{gained} star{(gained > 1 ? "s" : "")} for the {c.fish.name}!", true);
                AudioHub.Play(AudioHub.Ding, 0.6f, 1.25f);
                CheckGifts();
            }
            if (Streak == 5 || Streak == 10 || Streak == 20)
                FishingController.I?.Notify($"{Streak} in a row! Coins x{StreakMult:0.0}", true);
        }

        void OnLost()
        {
            if (Streak >= 3)
            {
                StreakLost?.Invoke(Streak);
                FishingController.I?.Notify($"Streak of {Streak} lost.", false);
            }
            Streak = 0;
        }

        void CheckGifts()
        {
            while (NextGift != null && StarTotal >= NextGift.stars)
            {
                var g = NextGift;
                GiftsGiven++;
                if (g.coins > 0) GameLoop.I?.AddBonus(g.coins);
                GoldenLures += g.lures;
                if (g.slots > 0) Progression.I?.ApplyBag();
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
                GoldenLures += 1;
                FishingController.I?.Notify("A golden lure! Your next fish will be golden.", true);
            }
            else if (r < 0.32f)
            {
                int c = 220 + lvl * 60;
                GameLoop.I?.AddBonus(c);
                FishingController.I?.Notify($"Treasure! {c} old coins.", true);
            }
            else
            {
                int c = UnityEngine.Random.Range(35, 80) + lvl * 15;
                GameLoop.I?.AddBonus(c);
                FishingController.I?.Notify($"The chest held {c} coins.", true);
            }
            Progression.I?.AddXp(10);
        }

        public void LoadState(List<string> names, List<int> bits, int gifts, int lures, int best)
        {
            Stars.Clear();
            if (names != null && bits != null)
                for (int i = 0; i < names.Count && i < bits.Count; i++) Stars[names[i]] = bits[i];
            GiftsGiven = Mathf.Clamp(gifts, 0, Gifts.Length);
            GoldenLures = Mathf.Max(0, lures);
            BestStreak = Mathf.Max(0, best);
            Streak = 0;
        }

        public void Capture(List<string> names, List<int> bits, out int gifts, out int lures, out int best)
        {
            foreach (var kv in Stars) { names.Add(kv.Key); bits.Add(kv.Value); }
            gifts = GiftsGiven; lures = GoldenLures; best = BestStreak;
        }
    }
}
