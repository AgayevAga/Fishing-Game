using System.Collections.Generic;
using UnityEngine;

namespace LanternCove
{
    /// Things that aren't fish: they come up on the line, take room in the bag, and are what the
    /// workbench builds with. They can't be sold.
    public static class Finds
    {
        static FishSpecies Make(string n, float strength, Color c, string flavor) => new FishSpecies
        { name = n, value = 0, weight = 0f, strength = strength, size = 0.5f, color = c, accent = Palette.Oat, junk = true, find = true, zones = ZoneMask.None, flavor = flavor };

        public static readonly FishSpecies Wood = Make("Driftwood", 0.15f, Palette.Dock, "Smooth and dry. Good for bags and rods.");
        public static readonly FishSpecies Rope = Make("Rope", 0.2f, Palette.Oat, "Somebody's knots are still in it. Good for lines.");
        public static readonly FishSpecies Glass = Make("Sea Glass", 0.15f, Palette.WaterLight, "The sea sanded it for years. Good for floats.");
        public static readonly FishSpecies Brass = Make("Brass", 0.35f, Palette.Lantern, "Off a boat nobody talks about. Good for reels.");

        public static readonly FishSpecies[] All = { Wood, Rope, Glass, Brass };
        public static int Index(FishSpecies f) => System.Array.IndexOf(All, f);

        /// How often a bite is a find and not a fish (Design/Balance.md).
        public const float Chance = 0.22f;

        // weights per water: wood, rope, glass, brass
        static int[] Weights(WaterZone z) => z switch
        {
            WaterZone.Lagoon => new[] { 3, 1, 4, 0 },
            WaterZone.OpenSea => new[] { 1, 3, 2, 4 },
            WaterZone.Deeps => new[] { 0, 1, 3, 6 },
            WaterZone.Harbor => Island.VillageOnly ? new[] { 4, 4, 2, 1 } : new[] { 4, 4, 1, 0 },
            WaterZone.Jungle => new[] { 4, 3, 2, 3 },
            WaterZone.Frost => new[] { 2, 2, 4, 4 },
            WaterZone.Dune => new[] { 3, 2, 4, 3 },
            WaterZone.Bubble => new[] { 2, 3, 5, 2 },
            WaterZone.City => new[] { 1, 2, 4, 5 },
            WaterZone.Volt => new[] { 3, 2, 3, 5 },
            WaterZone.Deep => new[] { 3, 2, 4, 4 },
            _ => new[] { 4, 4, 0, 0 },
        };

        /// "the harbor and the pond" style hint for the workbench.
        public static string Where(FishSpecies f) => f == Wood ? "most often at Lantern Cove and Parrot Isle" : f == Rope ? "most often at Lantern Cove" : f == Glass ? "most often at Snowdrift Isle" : "most often at Parrot Isle and Snowdrift Isle";

        public static FishSpecies Roll(WaterZone z)
        {
            var w = Weights(z);
            int r = Random.Range(0, w[0] + w[1] + w[2] + w[3]);
            for (int i = 0; i < 4; i++) { r -= w[i]; if (r < 0) return All[i]; }
            return Wood;
        }
    }
}
