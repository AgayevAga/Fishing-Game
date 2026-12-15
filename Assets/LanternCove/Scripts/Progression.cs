using System;
using System.Collections.Generic;
using UnityEngine;

namespace LanternCove
{
    /// One node of the Tackle Tree. Each branch is a chain: a node needs the one above it,
    /// a minimum angler level and coins.
    public class UpgradeDef
    {
        public string id, name, desc;
        public int branch, tier, level, cost;
        public string Requires => tier > 0 ? Upgrades.Branch(branch)[tier - 1].id : null;
    }

    /// Tackle Tree data. Numbers come from the balance sim (Design/Balance.md): every upgrade is a
    /// small step, branches cap well short of trivialising a fight, and late nodes are paid for by
    /// the late game's richer water rather than being affordable on arrival.
    public static class Upgrades
    {
        public static readonly string[] BranchNames = { "Bag", "Rod", "Line", "Reel", "Bait", "Shack" };
        public static readonly string[] BranchBlurb =
        {
            "Carry more fish per trip",
            "Fewer tugs to land a fish",
            "Survive more mistakes",
            "Bigger, calmer catch zone",
            "What bites, and how soon",
            "Your own place by the harbor",
        };

        public static readonly UpgradeDef[] All =
        {
            U("sack",     0, 0, 1,   45, "Sturdy Sack",    "+2 bag slots (5 to 7)."),
            U("pockets",  0, 1, 3,  190, "Deep Pockets",   "Each slot holds 12 fish instead of 8."),
            U("pack",     0, 2, 5,  650, "Fisher's Pack",  "+2 bag slots (7 to 9)."),
            U("crate",    0, 3, 7, 1700, "Cold Crate",     "+1 slot (10), and each holds 16 fish."),

            U("ash",      1, 0, 2,   70, "Ash Rod",        "Every good tug pulls 15% harder."),
            U("willow",   1, 1, 4,  280, "Willow Rod",     "Tugs pull another 15% harder (+30%)."),
            U("oak",      1, 2, 6, 1000, "Old Oak Rod",    "Tugs pull another 20% harder (+50%)."),
            U("lantern",  1, 3, 9, 2900, "Lantern Rod",    "Tugs pull another 25% harder (+75%)."),

            U("braid",    2, 0, 2,   90, "Braided Line",   "The line takes 4 strain before it snaps (was 3)."),
            U("silk",     2, 1, 5,  600, "Silk Line",      "Red thrash zones only cost 1 strain, not 2."),
            U("steel",    2, 2, 8, 2200, "Steel Line",     "The line takes 5 strain before it snaps."),

            U("smooth",   3, 0, 2,   60, "Smooth Reel",    "Green catch zones are 10% wider."),
            U("bearings", 3, 1, 4,  300, "Brass Bearings", "Catch zones another 10% wider (+20%)."),
            U("drag",     3, 2, 6, 1000, "Steady Drag",    "The ring spins 12% slower."),
            U("golden",   3, 3, 9, 2600, "Golden Reel",    "Catch zones another 15% wider (+35%)."),

            U("worm",     4, 0, 1,   30, "Worm Tin",       "Fish come to the bobber 15% sooner."),
            U("spinner",  4, 1, 3,  180, "Shiny Spinner",  "Rare fish (worth 30+) bite 25% more often."),
            U("glow",     4, 2, 6,  900, "Glow Lure",      "Big and HUGE fish are 50% more common."),
            U("abyss",    4, 3, 8, 2000, "Abyss Bait",     "Fish come another 20% sooner (35% total), and rare fish bite 25% more often again."),

            // The Shack: things to spend on that don't make fishing easier. Your own corner of the harbor.
            U("shack",    5, 0, 2,  150, "Fisher's Shack", "A little shack by the stall, with a lamp for night."),
            U("tank",     5, 1, 4,  450, "Trophy Tank",    "Show one of every fish you catch. Press E at the tank to add one."),
            U("chimes",   5, 2, 6, 1000, "Shell Chimes",   "Wind chimes and flower boxes. They sing when the wind picks up."),
            U("arch",     5, 3, 8, 2200, "Lantern Arch",   "A string of lanterns over your shack. Everyone can see it from the sea."),
        };

        static UpgradeDef U(string id, int branch, int tier, int level, int cost, string name, string desc) =>
            new UpgradeDef { id = id, branch = branch, tier = tier, level = level, cost = cost, name = name, desc = desc };

        public static UpgradeDef Find(string id)
        {
            foreach (var u in All) if (u.id == id) return u;
            return null;
        }

        public static List<UpgradeDef> Branch(int b)
        {
            var l = new List<UpgradeDef>();
            foreach (var u in All) if (u.branch == b) l.Add(u);
            l.Sort((a, c) => a.tier.CompareTo(c.tier));
            return l;
        }
    }

    public enum BuyResult { Ok, Owned, NeedLevel, NeedPrevious, NeedCoins, NotAtStall }

    /// Angler level (skill) and owned upgrades. Level gates which water you may fish and which
    /// upgrades you may buy; XP comes from landing fish, finishing requests and finding notes.
    public class Progression : MonoBehaviour
    {
        public static Progression I { get; private set; }

        public const int MaxLevel = 10;   // this island's cap; later islands raise it
        /// XP needed to go from level L to L+1 (index L). Paced for ~2h15 to level 10 (balance sim).
        static readonly int[] XpNext = { 0, 70, 160, 270, 400, 580, 760, 980, 1240, 1520 };

        public int Level { get; private set; } = 1;
        public int Xp { get; private set; }
        public int XpToNext => Level >= MaxLevel ? 0 : XpNext[Level];
        public readonly HashSet<string> Owned = new HashSet<string>();

        public event Action<int> LeveledUp;
        public event Action<int> XpGained;
        public event Action<UpgradeDef> Bought;

        void Awake() { I = this; }
        void OnDestroy() { if (I == this) I = null; }

        void Start()
        {
            var loop = GameLoop.I;
            if (loop != null) { loop.Caught += OnCaught; loop.BonusAdded += OnBonus; }
        }

        void OnCaught(CatchInfo c)
        {
            if (c.fish.junk) { AddXp(1); return; }
            float tierK = c.tier == 2 ? 1.8f : c.tier == 1 ? 1.3f : 1f;
            int xp = Mathf.RoundToInt((4f + 0.6f * c.fish.value) * tierK);
            if (c.isNew) xp += 30;   // discovery is the main reward: new water, new fish, new fight style
            AddXp(xp);
        }

        void OnBonus(int coins) => AddXp(Mathf.Max(1, coins / 2));   // request rewards

        public void AddXp(int amount)
        {
            if (amount <= 0 || Level >= MaxLevel) return;
            Xp += amount;
            XpGained?.Invoke(amount);
            while (Level < MaxLevel && Xp >= XpToNext)
            {
                Xp -= XpToNext;
                Level++;
                if (Level >= MaxLevel) Xp = 0;
                LeveledUp?.Invoke(Level);
            }
        }

        /// Debug / god mode: jump straight to the next level.
        public void GrantLevel() { if (Level < MaxLevel) AddXp(XpToNext - Xp); }

        public void LoadState(int level, int xp, IEnumerable<string> owned)
        {
            Level = Mathf.Clamp(level, 1, MaxLevel);
            Xp = Mathf.Max(0, xp);
            Owned.Clear();
            if (owned != null) foreach (var o in owned) if (Upgrades.Find(o) != null) Owned.Add(o);
            ApplyBag();
        }

        // ---------------------------------------------------------------- water gates

        public static int ZoneLevel(WaterZone z) => z switch
        {
            WaterZone.OpenSea => 2,
            WaterZone.Pond => 2,
            WaterZone.River => 3,
            WaterZone.Lake => 5,
            WaterZone.Deeps => 7,
            _ => 1,
        };

        public bool ZoneOpen(WaterZone z) => z == WaterZone.None || Level >= ZoneLevel(z);

        public static bool Open(WaterZone z) => I == null || I.ZoneOpen(z);

        /// Every water the player may fish right now.
        public static ZoneMask OpenMask
        {
            get
            {
                ZoneMask m = ZoneMask.None;
                for (int i = 1; i <= 7; i++) if (Open((WaterZone)i)) m |= Island.MaskOf((WaterZone)i);
                return m;
            }
        }

        // ---------------------------------------------------------------- stats

        public bool Has(string id) => Owned.Contains(id);
        // A slot holds one species, so slots matter more than stack size early on.
        public int BagSlots => 5 + (Has("sack") ? 2 : 0) + (Has("pack") ? 2 : 0) + (Has("crate") ? 1 : 0);
        public int StackMax => (Has("crate") ? 16 : Has("pockets") ? 12 : 8) + (Thrills.I != null ? Thrills.I.ExtraStack : 0);
        public float Pull => 1f + (Has("ash") ? 0.15f : 0f) + (Has("willow") ? 0.15f : 0f) + (Has("oak") ? 0.2f : 0f) + (Has("lantern") ? 0.25f : 0f);
        public int StrainMax => 3 + (Has("braid") ? 1 : 0) + (Has("steel") ? 1 : 0);
        public int DangerCost => Has("silk") ? 1 : 2;
        public float ArcBonus => (Has("smooth") ? 0.1f : 0f) + (Has("bearings") ? 0.1f : 0f) + (Has("golden") ? 0.15f : 0f);
        public float Slow => Has("drag") ? 0.12f : 0f;
        public float BiteSooner => (Has("worm") ? 0.15f : 0f) + (Has("abyss") ? 0.2f : 0f);
        public float RareBonus => (Has("spinner") ? 0.25f : 0f) + (Has("abyss") ? 0.25f : 0f);
        public float BigBonus => Has("glow") ? 0.5f : 0f;

        // ---------------------------------------------------------------- buying

        public BuyResult Check(UpgradeDef u, bool requireStall = true)
        {
            if (Owned.Contains(u.id)) return BuyResult.Owned;
            if (u.Requires != null && !Owned.Contains(u.Requires)) return BuyResult.NeedPrevious;
            if (Level < u.level) return BuyResult.NeedLevel;
            if (GameLoop.I == null || GameLoop.I.Coins < u.cost) return BuyResult.NeedCoins;
            if (requireStall && (Merchant.I == null || !Merchant.I.NearStall)) return BuyResult.NotAtStall;
            return BuyResult.Ok;
        }

        public BuyResult Buy(UpgradeDef u, bool requireStall = true)
        {
            var r = Check(u, requireStall);
            if (r != BuyResult.Ok) return r;
            if (!GameLoop.I.Spend(u.cost)) return BuyResult.NeedCoins;
            Owned.Add(u.id);
            ApplyBag();
            Bought?.Invoke(u);
            return BuyResult.Ok;
        }

        public void ApplyBag()
        {
            var loop = GameLoop.I;
            if (loop == null) return;
            loop.Bag.slotCount = BagSlots;
            loop.Bag.stackMax = StackMax;
            loop.Bag.Resize();
        }

        /// Upgrades that become buyable (level-wise) exactly at this level.
        public static List<UpgradeDef> UnlockedAt(int level)
        {
            var l = new List<UpgradeDef>();
            foreach (var u in Upgrades.All) if (u.level == level) l.Add(u);
            return l;
        }
    }
}
