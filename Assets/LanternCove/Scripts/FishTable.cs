using System.Collections.Generic;
using UnityEngine;

namespace LanternCove
{
    /// How a species fights on the Reel Ring. Each one asks for a different skill, so new fish feel new.
    public enum FightStyle { Steady, Darter, Puffer, Drifter, Twin, Surger, Eel, Ghost, Lure }

    public class FishSpecies
    {
        public FightStyle style = FightStyle.Steady;
        public string name;
        public int value;
        public float weight;          // base chance among the fish that can bite here and now
        public float strength;        // 0..1 how hard it fights
        public float size;
        public Color color;
        public Color accent;
        public bool junk;
        public string flavor;
        public ZoneMask zones = ZoneMask.Any;
        public TimeMask times = TimeMask.Any;
        public WeatherMask weather = WeatherMask.Any;

        public bool CanBite(WaterZone zone, TimeMask time, WeatherMask w) =>
            (zones & Island.MaskOf(zone)) != 0 && (times & time) != 0 && (weather & w) != 0;

        /// "Willow Pond · Night · Clear" style hint for the journal.
        public string Hint
        {
            get
            {
                var parts = new List<string>();
                parts.Add(ZonesText(zones));
                if (times != TimeMask.Any) parts.Add(TimesText(times));
                if (weather != WeatherMask.Any) parts.Add(WeatherText(weather));
                return string.Join("  ·  ", parts);
            }
        }

        static string ZonesText(ZoneMask z)
        {
            if (z == ZoneMask.Any) return "Anywhere";
            if (z == ZoneMask.Sea) return "The sea";
            var names = new List<string>();
            for (int i = 1; i <= 7; i++)
                if ((z & (ZoneMask)(1 << (i - 1))) != 0) names.Add(Island.ZoneName((WaterZone)i));
            return string.Join(", ", names);
        }

        static string TimesText(TimeMask t)
        {
            var names = new List<string>();
            if ((t & TimeMask.Dawn) != 0) names.Add("Dawn");
            if ((t & TimeMask.Day) != 0) names.Add("Day");
            if ((t & TimeMask.Dusk) != 0) names.Add("Dusk");
            if ((t & TimeMask.Night) != 0) names.Add("Night");
            return string.Join("/", names);
        }

        static string WeatherText(WeatherMask w)
        {
            var names = new List<string>();
            if ((w & WeatherMask.Clear) != 0) names.Add("Clear");
            if ((w & WeatherMask.Cloudy) != 0) names.Add("Cloudy");
            if ((w & WeatherMask.Rain) != 0) names.Add("Rain");
            if ((w & WeatherMask.Storm) != 0) names.Add("Storm");
            if ((w & WeatherMask.Fog) != 0) names.Add("Fog");
            return string.Join("/", names);
        }
    }

    /// Every fish on the island, and where / when / in what weather it bites.
    public static class FishTable
    {
        const ZoneMask Harbor = ZoneMask.Harbor, Lagoon = ZoneMask.Lagoon, Pond = ZoneMask.Pond, River = ZoneMask.River,
                       Lake = ZoneMask.Lake, Deeps = ZoneMask.Deeps, Sea = ZoneMask.OpenSea;
        const TimeMask Dawn = TimeMask.Dawn, Day = TimeMask.Day, Dusk = TimeMask.Dusk, Night = TimeMask.Night;
        const WeatherMask Clear = WeatherMask.Clear, Cloudy = WeatherMask.Cloudy, Rain = WeatherMask.Rain, Storm = WeatherMask.Storm, Fog = WeatherMask.Fog;

        public static string StyleName(FightStyle s) => s switch
        {
            FightStyle.Darter => "Darter", FightStyle.Puffer => "Puffer", FightStyle.Drifter => "Drifter",
            FightStyle.Twin => "Twin-tail", FightStyle.Surger => "Surger", FightStyle.Eel => "Wriggler",
            FightStyle.Ghost => "Ghost", FightStyle.Lure => "Deep-glow", _ => "",
        };

        /// One-line tip shown the first time a style is hooked each session.
        public static string StyleTip(FightStyle s) => s switch
        {
            FightStyle.Darter => "Darter! It turns around after every tug.",
            FightStyle.Puffer => "Puffer! Click when the green zone is big.",
            FightStyle.Drifter => "Drifter! The green zone slides around.",
            FightStyle.Twin => "Twin-tail! Two green zones. Either works.",
            FightStyle.Surger => "Surger! Hits speed it up, misses calm it.",
            FightStyle.Eel => "Wriggler! It flips direction without warning.",
            FightStyle.Ghost => "Ghost! The zone fades. Remember where it was.",
            FightStyle.Lure => "Deep-glow! The zone only shows in the flash.",
            _ => "",
        };

        static FightStyle StyleFor(string n) => n switch
        {
            "Silver Mackerel" or "Coral Clownfin" or "Glassfin Trout" => FightStyle.Darter,
            "Bubblegum Puffer" or "Puddle Frogfish" => FightStyle.Puffer,
            "Starlight Jelly" or "Lily Koi" or "Sunset Ray" => FightStyle.Drifter,
            "Rosy Salmon" or "Crystal Trout" or "Moonscale Koi" => FightStyle.Twin,
            "Thunder Pike" or "Storm Marlin" => FightStyle.Surger,
            "Lantern Eel" => FightStyle.Eel,
            "Misty Ghostfish" => FightStyle.Ghost,
            "Abyss Angler" => FightStyle.Lure,
            _ => FightStyle.Steady,
        };

        static FishTable()
        {
            foreach (var f in All) f.style = StyleFor(f.name);
        }

        public static readonly FishSpecies[] All =
        {
            // Everywhere-ish commons
            new FishSpecies { name = "Sunny Minnow", value = 4, weight = 10f, strength = 0.2f, size = 0.3f, color = Palette.Lantern, accent = Palette.Coat,
                zones = Harbor | Lagoon | River | Sea, flavor = "Small, bright, and very pleased with itself." },
            new FishSpecies { name = "Pebble Perch", value = 8, weight = 8f, strength = 0.3f, size = 0.4f, color = Palette.FishPerch, accent = Palette.DockDark,
                zones = Harbor | River | Pond, flavor = "Lives under the dock. Knows everyone." },
            new FishSpecies { name = "Old Boot", value = 0, weight = 3f, strength = 0.15f, size = 0.45f, color = Palette.DockDark, accent = Palette.Dock, junk = true,
                zones = ZoneMask.Any, flavor = "Someone out there is hopping." },
            new FishSpecies { name = "Silver Mackerel", value = 12, weight = 6f, strength = 0.4f, size = 0.45f, color = Palette.FishMackerel, accent = Palette.WaterDeep,
                zones = Harbor | Sea | Deeps, times = Dawn | Day, weather = Clear | Cloudy, flavor = "Travels in gossiping schools." },

            // Coral Lagoon
            new FishSpecies { name = "Coral Clownfin", value = 16, weight = 6f, strength = 0.35f, size = 0.35f, color = Palette.FishClown, accent = Palette.White,
                zones = Lagoon, times = Dawn | Day | Dusk, flavor = "Tells the same three jokes. They're good jokes." },
            new FishSpecies { name = "Bubblegum Puffer", value = 22, weight = 5f, strength = 0.4f, size = 0.5f, color = Palette.FishPuffer, accent = Palette.PetalYellow,
                zones = Lagoon, times = Day, weather = Clear | Cloudy, flavor = "Puffs up when complimented." },
            new FishSpecies { name = "Sunset Ray", value = 45, weight = 2f, strength = 0.6f, size = 0.7f, color = Palette.FishRay, accent = Palette.HorizonDusk,
                zones = Lagoon | Harbor, times = Dusk, weather = Clear | Cloudy, flavor = "Glides in only when the sky turns peach." },
            new FishSpecies { name = "Starlight Jelly", value = 35, weight = 2.5f, strength = 0.3f, size = 0.5f, color = Palette.FishJelly, accent = Palette.Lantern,
                zones = Lagoon | Sea, times = Night, weather = Clear, flavor = "Holds a tiny piece of the night sky." },

            // Willow Pond
            new FishSpecies { name = "Rust Carp", value = 14, weight = 7f, strength = 0.45f, size = 0.55f, color = Palette.FishCarp, accent = Palette.Lantern,
                zones = Pond | River, flavor = "Stubborn as an anchor chain." },
            new FishSpecies { name = "Lily Koi", value = 28, weight = 4f, strength = 0.45f, size = 0.55f, color = Palette.FishLily, accent = Palette.White,
                zones = Pond, times = Day, weather = Clear | Cloudy, flavor = "Naps under lily pads, wakes up for snacks." },
            new FishSpecies { name = "Puddle Frogfish", value = 24, weight = 5f, strength = 0.35f, size = 0.45f, color = Palette.FishFrog, accent = Palette.PetalYellow,
                zones = Pond, weather = Rain | Storm, flavor = "Only comes out to sing in the rain." },
            new FishSpecies { name = "Moonscale Koi", value = 90, weight = 0.9f, strength = 0.9f, size = 0.75f, color = Palette.FishKoi, accent = Palette.Coat,
                zones = Pond, times = Night, weather = Clear, flavor = "Old fishers say it only bites under a clear moon." },

            // Whispering River
            new FishSpecies { name = "Glassfin Trout", value = 25, weight = 5f, strength = 0.55f, size = 0.55f, color = Palette.FishTrout, accent = Palette.WaterLight,
                zones = River | Lake, times = Dawn | Day | Dusk, flavor = "You can almost see the sunset through it." },
            new FishSpecies { name = "Rosy Salmon", value = 38, weight = 3.5f, strength = 0.65f, size = 0.65f, color = Palette.FishSalmon, accent = Palette.PetalWhite,
                zones = River, times = Dawn, flavor = "Swims upstream at first light, every single day." },
            new FishSpecies { name = "Thunder Pike", value = 70, weight = 1.6f, strength = 0.85f, size = 0.7f, color = Palette.FishPike, accent = Palette.Eye,
                zones = River | Sea, weather = Storm, flavor = "Gets braver with every thunderclap." },

            // Misty Lake
            new FishSpecies { name = "Frostfin Char", value = 30, weight = 5f, strength = 0.5f, size = 0.5f, color = Palette.FishChar, accent = Palette.White,
                zones = Lake, flavor = "Cold to the touch, warm of heart." },
            new FishSpecies { name = "Crystal Trout", value = 50, weight = 2f, strength = 0.65f, size = 0.6f, color = Palette.FishCrystal, accent = Palette.PetalLilac,
                zones = Lake, times = Dawn | Dusk, weather = Clear | Cloudy, flavor = "Sparkles like the lake at golden hour." },
            new FishSpecies { name = "Misty Ghostfish", value = 65, weight = 2f, strength = 0.6f, size = 0.55f, color = Palette.FishGhost, accent = Palette.SkyWarm,
                zones = Lake, weather = Fog, flavor = "Is it there? It's there. Probably." },

            // Lighthouse Deeps and the open sea
            new FishSpecies { name = "Lantern Eel", value = 40, weight = 3f, strength = 0.75f, size = 0.7f, color = Palette.FishEel, accent = Palette.Lantern,
                zones = Deeps | Sea, times = Dusk | Night, flavor = "Glows faintly when it's annoyed. It's annoyed." },
            new FishSpecies { name = "Abyss Angler", value = 75, weight = 1.5f, strength = 0.8f, size = 0.7f, color = Palette.FishAngler, accent = Palette.Lantern,
                zones = Deeps, times = Night, flavor = "Brings its own lamp. Very considerate." },
            new FishSpecies { name = "Storm Marlin", value = 85, weight = 1.2f, strength = 0.95f, size = 0.8f, color = Palette.FishMarlin, accent = Palette.White,
                zones = Deeps | Sea, weather = Rain | Storm, flavor = "Rides the biggest waves just for fun." },
        };

        public static FishSpecies Junk => All[2];

        /// Not a fish and not in the journal: carries a story note (see Story).
        public static readonly FishSpecies Bottle = new FishSpecies { name = "Message in a Bottle", value = 0, weight = 0f, strength = 0.15f, size = 0.4f,
            color = new Color(0.6f, 0.9f, 0.85f), accent = Palette.Oat, junk = true, zones = ZoneMask.None, flavor = "Someone wanted this found." };

        /// Fish that could bite here and now.
        public static List<FishSpecies> Available(WaterZone zone, TimeMask time, WeatherMask weather)
        {
            var list = new List<FishSpecies>();
            foreach (var f in All) if (f.CanBite(zone, time, weather)) list.Add(f);
            return list;
        }

        /// Picks what bites. Longer casts (power01) favour the valuable fish.
        public static FishSpecies Roll(WaterZone zone, TimeMask time, WeatherMask weather, float power01, float rareBonus = 0f)
        {
            var list = Available(zone, time, weather);
            if (list.Count == 0) return Junk;
            float total = 0f;
            var w = new float[list.Count];
            for (int i = 0; i < list.Count; i++)
            {
                var f = list[i];
                float rareBoost = f.junk ? Mathf.Lerp(1.3f, 0.6f, power01) : 1f + power01 * f.value / 30f;
                w[i] = f.weight * rareBoost * (f.value >= 30 ? 1f + rareBonus : 1f);
                total += w[i];
            }
            float r = Random.value * total;
            for (int i = 0; i < list.Count; i++)
            {
                r -= w[i];
                if (r <= 0f) return list[i];
            }
            return list[list.Count - 1];
        }

        public static FishSpecies Find(string name)
        {
            foreach (var f in All) if (f.name == name) return f;
            return null;
        }
    }
}
