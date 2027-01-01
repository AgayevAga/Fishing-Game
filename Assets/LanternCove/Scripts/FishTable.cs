using System.Collections.Generic;
using UnityEngine;

namespace LanternCove
{
    /// How a species fights (FishingController.Fight): which moves, in what order, how fast.
    public enum FightStyle { Steady, Darter, Puffer, Drifter, Twin, Surger, Eel, Ghost, Lure }

    public class FishSpecies
    {
        public FightStyle style = FightStyle.Steady;
        public int grit;              // 0 comes in quietly, 1 puts up a fight, 2 a hard one
        public string name;
        public int value;             // sets the coin price
        /// Coins for one normal-sized fish: 2 for a minnow, about 20 for a big one from far out.
        public int Price => junk || value <= 0 ? 0 : Mathf.Max(1, Mathf.RoundToInt(Mathf.Sqrt(value) * worth));
        public float worth = 1f;      // fish from farther islands sell for more (Isle.worth)
        public float weight;          // base chance among the fish that can bite here and now
        public float strength;        // 0..1 how hard it fights
        public float size;
        public Color color;
        public Color accent;
        public bool junk;
        public bool find;             // driftwood, rope, glass, brass: for the workbench, not for sale
        public bool quest;            // only the story puts it on the line (Chapter.Quests)
        public string flavor;
        public ZoneMask zones = ZoneMask.Any;
        public TimeMask times = TimeMask.Any;
        public WeatherMask weather = WeatherMask.Any;

        public bool CanBite(WaterZone zone, TimeMask time, WeatherMask w) =>
            !quest && (zones & Island.MaskOf(zone)) != 0 && (times & time) != 0 && (weather & w) != 0;

        /// "Willow Pond · Night · Clear" style hint for the journal.
        public string Hint
        {
            get
            {
                var parts = new List<string>();
                parts.Add(ZonesText(zones));
                if (times != TimeMask.Any) parts.Add(TimesText(times));
                if (weather != WeatherMask.Any) parts.Add(WeatherText(weather, Snowy));
                return string.Join("  ·  ", parts);
            }
        }

        /// Lives where rain falls as snow.
        public bool Snowy => zones == ZoneMask.Frost;

        public static string ZonesText(ZoneMask z)
        {
            if (z == ZoneMask.Any) return "Anywhere";
            if (z == ZoneMask.Sea) return "The sea";
            var names = new List<string>();
            for (int i = 1; i <= Island.Zones; i++)
                if ((z & (ZoneMask)(1 << (i - 1))) != 0) names.Add(Island.ZoneName((WaterZone)i));
            return string.Join(", ", names);
        }

        public static string TimesText(TimeMask t)
        {
            var names = new List<string>();
            if ((t & TimeMask.Dawn) != 0) names.Add("Dawn");
            if ((t & TimeMask.Day) != 0) names.Add("Day");
            if ((t & TimeMask.Dusk) != 0) names.Add("Dusk");
            if ((t & TimeMask.Night) != 0) names.Add("Night");
            return string.Join("/", names);
        }

        public static string WeatherText(WeatherMask w, bool snow = false)
        {
            var names = new List<string>();
            if ((w & WeatherMask.Clear) != 0) names.Add("Clear");
            if ((w & WeatherMask.Cloudy) != 0) names.Add("Cloudy");
            if ((w & WeatherMask.Rain) != 0) names.Add(snow ? "Snowfall" : "Rain");
            if ((w & WeatherMask.Storm) != 0) names.Add(snow ? "Blizzard" : "Storm");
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

        static FightStyle StyleFor(string n) => n switch
        {
            "Silver Mackerel" or "Coral Clownfin" or "Glassfin Trout" => FightStyle.Darter,
            "Bubblegum Puffer" or "Puddle Frogfish" => FightStyle.Puffer,
            "Starlight Jelly" or "Lily Koi" or "Sunset Ray" => FightStyle.Drifter,
            "Rosy Salmon" or "Crystal Trout" or "Moonscale Koi" => FightStyle.Twin,
            "Thunder Pike" or "Storm Marlin" => FightStyle.Surger,
            "Lantern Eel" => FightStyle.Eel,
            "Misty Ghostfish" => FightStyle.Ghost,
            "Abyss Angler" or "Void Lanternfish" or "Candlefish" => FightStyle.Lure,
            "Pearl Seahorse" or "Penguin Puffer" or "Woolly Cod" => FightStyle.Puffer,
            "Banana Guppy" or "Ruby Piranha" or "Snowball Smelt" => FightStyle.Darter,
            "Orchid Betta" or "Aurora Discus" => FightStyle.Drifter,
            "Toucan Fish" or "Snowflake Angel" => FightStyle.Twin,
            "Vine Arowana" => FightStyle.Eel,
            "Icicle Swordfish" or "Narwhal Pup" => FightStyle.Surger,
            "Winter Spirit" => FightStyle.Ghost,
            "Bluefin Bonito" or "Ember Snapper" => FightStyle.Darter,
            "Mud Loach" => FightStyle.Eel,
            "Jade Gar" => FightStyle.Surger,
            "Golden Tench" => FightStyle.Drifter,
            "Coral Dragonet" or "Sun Emperor" => FightStyle.Twin,
            "Ironjaw Sturgeon" or "Abyssal Leviathan" => FightStyle.Surger,
            "Kraken Squidling" => FightStyle.Eel,
            "Ancient Koi" => FightStyle.Drifter,
            "Prism Spirit" => FightStyle.Ghost,
            "Sand Dab" or "Scarab Tang" => FightStyle.Darter, "Cactus Puffer" => FightStyle.Puffer, "Camel Carp" or "Mirage Angel" or "Silent Moth" => FightStyle.Drifter,
            "Scorpion Perch" or "Deaf Drumfish" => FightStyle.Twin, "Pharaoh Gar" or "Dune Worm" or "Fire Fish" => FightStyle.Surger, "Blind Cavefish" => FightStyle.Eel,
            "Fizz Minnow" or "Rainbow Wrasse" => FightStyle.Darter, "Foamhead Goby" or "Popcorn Puffer" => FightStyle.Puffer, "Balloon Betta" => FightStyle.Drifter, "Soda Swordtail" => FightStyle.Twin, "Bubble Whale" => FightStyle.Surger,
            "Static Sprat" => FightStyle.Darter, "Copper Catfish" => FightStyle.Eel, "Button Sprat" => FightStyle.Darter, "Pillow Puffer" => FightStyle.Puffer, "Keyhole Angel" => FightStyle.Drifter, "Ribbon Oarfish" => FightStyle.Eel, "Anchor Grouper" => FightStyle.Puffer, "Teapot Snapper" => FightStyle.Twin, "Moonlight Coelacanth" => FightStyle.Surger,
            "Polite Perch" or "Blanket Sole" => FightStyle.Drifter, "Knot Eel" => FightStyle.Eel, "Puff Bream" => FightStyle.Puffer,
            _ => FightStyle.Steady,
        };

        /// How hard it is to land. Everything round the cove comes in quietly.
        static int GritFor(string n) => n switch
        {
            "Crystal Trout" or "Scorpion Perch" or "Scarab Tang" or "Soda Swordtail" or "Rainbow Wrasse" or "Ribbon Oarfish" or "Anchor Grouper" or "Fire Fish" or "Teapot Snapper" or "Copper Catfish" or "Thunder Pike" => 1,
            "Blind Cavefish" or "Deaf Drumfish" or "Silent Moth" or "Dune Worm" or "Bubble Whale" or "Moonlight Coelacanth" or "Storm Marlin" => 2,
            _ => 0,
        };

        static FishTable()
        {
            foreach (var f in Every) { f.style = StyleFor(f.name); f.grit = GritFor(f.name); }
            Junk = Find("Old Boot");
            All = Settle();
        }

        /// The islands: four fish live round each of them, and they bite at any hour and in any weather. (The times and
        /// places written in the table below belong to the old big island.)
        static FishSpecies[] Settle()
        {
            var all = new List<FishSpecies>();
            void Live(WaterZone z, params string[] names)
            {
                var isle = Isles.Of(z);
                foreach (var n in names)
                {
                    var f = Find(n);
                    if (f == null) { Debug.LogError("Lantern Cove: no such fish: " + n); continue; }
                    f.zones = Island.MaskOf(z); f.times = TimeMask.Any; f.weather = WeatherMask.Any; f.worth = isle.worth * 1.2f;   // the dear ones are gone: the rest pay a little more
                    f.strength = Mathf.Min(0.97f, f.strength + isle.harder);
                    all.Add(f);
                }
            }
            Live(WaterZone.Harbor, "Sunny Minnow", "Pebble Perch", "Sea Bream", "Coral Clownfin");
            Live(WaterZone.Jungle, "Banana Guppy", "Rust Carp", "Mud Loach", "Ruby Piranha", Chapter.Blind, Chapter.Deaf, Chapter.Silent);
            Live(WaterZone.Frost, "Snowball Smelt", "Frostfin Char", "Woolly Cod", "Crystal Trout", "Fire Fish");
            Live(WaterZone.Dune, "Sand Dab", "Camel Carp", "Scorpion Perch", "Scarab Tang", "Dune Worm");
            Live(WaterZone.Bubble, "Fizz Minnow", "Soap Bream", "Soda Swordtail", "Rainbow Wrasse", "Bubble Whale");
            Live(WaterZone.Deep, "Button Sprat", "Slipper Sole", "Ribbon Oarfish", "Anchor Grouper");
            Live(WaterZone.Volt, "Static Sprat", "Copper Catfish", "Thunder Pike", "Storm Marlin");
            Live(WaterZone.City, "Pillow Puffer", "Keyhole Angel", "Teapot Snapper", "Moonlight Coelacanth");
            Junk.zones = ZoneMask.Any; all.Add(Junk);
            return all.ToArray();
        }

        /// Fish a request or the fish of the day may ask for.
        public static bool Askable(FishSpecies f) => f != null && !f.junk && !f.quest && System.Array.IndexOf(All, f) >= 0;

        /// The fish you can catch: four round each island, and the story's own. In the journal's order.
        public static readonly FishSpecies[] All;

        /// Every species there ever was. The ones without a home are retired (2026-12-24): nothing brings them to
        /// the line any more, but a fish from an old save can still be found by name.
        static readonly FishSpecies[] Every =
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
                zones = Lagoon, times = Dawn | Day | Dusk, flavor = "Never goes far from home. Home is one particular rock." },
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
            new FishSpecies { name = "Pearl Seahorse", value = 110, weight = 1f, strength = 0.7f, size = 0.4f, color = new Color(1f, 0.93f, 0.86f), accent = Palette.FishPuffer,
                zones = Lagoon | Harbor, flavor = "Carries a pearl for luck. Won't say whose." },

            // Anywhere, any time: one of these keeps every rarity possible in every water
            new FishSpecies { name = "Lamp Sprat", value = 6, weight = 6f, strength = 0.2f, size = 0.25f, color = new Color(0.85f, 0.9f, 0.6f), accent = Palette.Lantern,
                zones = Deeps | Sea, flavor = "Swims in clouds of a thousand. This one wandered off." },
            new FishSpecies { name = "Sea Bream", value = 20, weight = 3f, strength = 0.4f, size = 0.45f, color = new Color(0.95f, 0.72f, 0.75f), accent = Palette.WaterDeep,
                zones = Harbor | Sea | Deeps, flavor = "Pink, plump and pleased to meet you." },
            new FishSpecies { name = "Mud Loach", value = 18, weight = 3f, strength = 0.35f, size = 0.4f, color = new Color(0.66f, 0.55f, 0.42f), accent = new Color(0.9f, 0.8f, 0.55f),
                zones = Pond | River | Lake | Lagoon, flavor = "Wriggles out of every hand. Including yours, nearly." },
            new FishSpecies { name = "Bluefin Bonito", value = 42, weight = 2f, strength = 0.6f, size = 0.55f, color = new Color(0.3f, 0.5f, 0.85f), accent = new Color(0.75f, 0.9f, 1f),
                zones = Harbor | Lagoon | Sea | Deeps, flavor = "Fast enough to outswim gossip." },
            new FishSpecies { name = "Golden Tench", value = 40, weight = 2f, strength = 0.55f, size = 0.5f, color = new Color(0.95f, 0.78f, 0.35f), accent = new Color(0.5f, 0.6f, 0.3f),
                zones = Pond | River | Lake, flavor = "Old fishers rub its scales for luck. It hates that." },
            new FishSpecies { name = "Ember Snapper", value = 95, weight = 1f, strength = 0.75f, size = 0.6f, color = new Color(1f, 0.45f, 0.25f), accent = Palette.Lantern,
                zones = Harbor | Lagoon | Sea | Deeps, flavor = "Warm to hold, like a coal from the fire." },
            new FishSpecies { name = "Jade Gar", value = 100, weight = 1f, strength = 0.75f, size = 0.7f, color = new Color(0.35f, 0.75f, 0.5f), accent = new Color(0.85f, 1f, 0.8f),
                zones = Pond | River | Lake, flavor = "A long green grin full of very small teeth." },

            // Mythic: seen once a season, if that
            new FishSpecies { name = "Coral Dragonet", value = 220, weight = 1f, strength = 0.85f, size = 0.6f, color = new Color(1f, 0.42f, 0.5f), accent = Palette.Lantern,
                zones = Lagoon | Harbor | Sea, flavor = "Has frills like a dragon and the temper to match." },
            new FishSpecies { name = "Ironjaw Sturgeon", value = 240, weight = 1f, strength = 0.85f, size = 0.85f, color = new Color(0.5f, 0.55f, 0.62f), accent = new Color(0.85f, 0.88f, 0.92f),
                zones = River | Lake | Pond, flavor = "Older than the mill. Bites through hooks for fun." },
            new FishSpecies { name = "Kraken Squidling", value = 260, weight = 1f, strength = 0.85f, size = 0.6f, color = new Color(0.72f, 0.3f, 0.62f), accent = new Color(1f, 0.75f, 0.85f),
                zones = Deeps | Sea, flavor = "Just a baby. Somewhere down there is its mother." },

            // Legendary: stories people tell at the harbor
            new FishSpecies { name = "Sun Emperor", value = 600, weight = 1f, strength = 0.88f, size = 0.8f, color = new Color(1f, 0.78f, 0.2f), accent = new Color(1f, 0.45f, 0.2f),
                zones = Harbor | Lagoon | Sea, times = Dawn | Day | Dusk, flavor = "Its scales are warm, like it swallowed the sun." },
            new FishSpecies { name = "Ancient Koi", value = 650, weight = 1f, strength = 0.88f, size = 0.85f, color = new Color(0.98f, 0.95f, 0.9f), accent = new Color(0.95f, 0.3f, 0.25f),
                zones = Pond | River | Lake, flavor = "The village painted it on the shrine. Then it swam off the wall." },
            new FishSpecies { name = "Abyssal Leviathan", value = 700, weight = 1f, strength = 0.9f, size = 1f, color = new Color(0.2f, 0.27f, 0.45f), accent = new Color(0.4f, 1f, 0.9f),
                zones = Deeps | Sea, flavor = "It looked at the boat. The boat apologised." },

            // Mystic: not quite of this world
            new FishSpecies { name = "Prism Spirit", value = 1500, weight = 1f, strength = 0.85f, size = 0.6f, color = new Color(0.75f, 0.95f, 1f), accent = new Color(1f, 0.6f, 0.95f),
                zones = ZoneMask.Any, flavor = "Every colour at once. You can hear it humming." },
            new FishSpecies { name = "Void Lanternfish", value = 1800, weight = 1f, strength = 0.85f, size = 0.7f, color = new Color(0.16f, 0.12f, 0.28f), accent = new Color(0.55f, 1f, 0.95f),
                zones = ZoneMask.Any, times = Night, flavor = "Its light shows you places that aren't there." },

            // Parrot Isle
            new FishSpecies { name = "Banana Guppy", value = 6, weight = 8f, strength = 0.22f, size = 0.3f, color = new Color(1f, 0.85f, 0.25f), accent = new Color(0.45f, 0.75f, 0.3f), flavor = "Small and yellow, and there is always another one." },
            new FishSpecies { name = "Ruby Piranha", value = 24, weight = 5f, strength = 0.5f, size = 0.45f, color = new Color(0.85f, 0.2f, 0.25f), accent = new Color(0.3f, 0.35f, 0.5f), flavor = "Mind your fingers. Really." },
            new FishSpecies { name = "Toucan Fish", value = 34, weight = 4f, strength = 0.45f, size = 0.5f, color = new Color(0.2f, 0.17f, 0.35f), accent = new Color(1f, 0.6f, 0.15f), flavor = "Up before everyone. Makes sure everyone knows." },
            new FishSpecies { name = "Orchid Betta", value = 32, weight = 4f, strength = 0.45f, size = 0.45f, color = new Color(0.75f, 0.2f, 0.65f), accent = new Color(1f, 0.85f, 0.95f), flavor = "Dresses up whenever the sky behaves." },
            new FishSpecies { name = "Vine Arowana", value = 60, weight = 2.5f, strength = 0.6f, size = 0.65f, color = new Color(0.25f, 0.6f, 0.35f), accent = new Color(0.85f, 0.7f, 0.3f), flavor = "In the fog you can't tell it from the jungle. Neither can it." },

            // Snowdrift Isle
            new FishSpecies { name = "Snowball Smelt", value = 6, weight = 8f, strength = 0.22f, size = 0.3f, color = new Color(0.88f, 0.94f, 1f), accent = new Color(0.5f, 0.7f, 0.95f), flavor = "Comes in shoals so thick they look like snow." },
            new FishSpecies { name = "Woolly Cod", value = 26, weight = 5f, strength = 0.5f, size = 0.55f, color = new Color(0.92f, 0.88f, 0.8f), accent = new Color(0.85f, 0.3f, 0.3f), flavor = "Lives where the water is coldest and has never once complained." },
            new FishSpecies { name = "Narwhal Pup", value = 55, weight = 2.5f, strength = 0.6f, size = 0.6f, color = new Color(0.5f, 0.6f, 0.82f), accent = new Color(0.95f, 0.88f, 0.7f), flavor = "Practises jousting at first light." },
            new FishSpecies { name = "Penguin Puffer", value = 36, weight = 4f, strength = 0.5f, size = 0.5f, color = new Color(0.2f, 0.22f, 0.4f), accent = new Color(1f, 0.7f, 0.2f), flavor = "Wears earmuffs. Can't hear you. Doesn't mind." },
            new FishSpecies { name = "Candlefish", value = 45, weight = 3f, strength = 0.5f, size = 0.5f, color = new Color(0.95f, 0.82f, 0.62f), accent = new Color(1f, 0.7f, 0.25f), flavor = "Lights itself when the sun goes, so the others find home." },
            new FishSpecies { name = "Aurora Discus", value = 60, weight = 2.5f, strength = 0.55f, size = 0.6f, color = new Color(0.3f, 0.75f, 0.7f), accent = new Color(0.6f, 0.35f, 0.85f), flavor = "Folds up the northern lights and sleeps in them." },
            new FishSpecies { name = "Snowflake Angel", value = 58, weight = 2.5f, strength = 0.55f, size = 0.55f, color = new Color(0.75f, 0.87f, 1f), accent = new Color(1f, 1f, 1f), flavor = "No two are alike. They compare, politely." },
            new FishSpecies { name = "Icicle Swordfish", value = 95, weight = 1.2f, strength = 0.78f, size = 0.8f, color = new Color(0.25f, 0.4f, 0.7f), accent = new Color(0.8f, 0.95f, 1f), flavor = "Duels with the blizzard. The blizzard is losing." },
            new FishSpecies { name = "Winter Spirit", value = 1700, weight = 1f, strength = 0.8f, size = 0.65f, color = new Color(0.75f, 0.85f, 1f), accent = new Color(0.85f, 0.75f, 1f), flavor = "It was snowing before it came up. It stopped to look at you." },

            // Dune Isle
            new FishSpecies { name = "Sand Dab", value = 7, weight = 8f, strength = 0.24f, size = 0.35f, color = new Color(0.91f, 0.77f, 0.54f), accent = new Color(0.72f, 0.5f, 0.27f), flavor = "Lies on the bottom and pretends to be the bottom." },
            new FishSpecies { name = "Cactus Puffer", value = 26, weight = 5f, strength = 0.42f, size = 0.45f, color = new Color(0.43f, 0.71f, 0.42f), accent = new Color(1f, 0.5f, 0.63f), flavor = "Flowers once a year. Today, apparently." },
            new FishSpecies { name = "Camel Carp", value = 28, weight = 5f, strength = 0.5f, size = 0.55f, color = new Color(0.85f, 0.65f, 0.4f), accent = new Color(0.6f, 0.38f, 0.2f), flavor = "Has lived in water you could step over." },
            new FishSpecies { name = "Scorpion Perch", value = 56, weight = 3f, strength = 0.58f, size = 0.5f, color = new Color(0.66f, 0.27f, 0.24f), accent = new Color(1f, 0.84f, 0.35f), flavor = "Looks like a rock. Would rather you thought so." },
            new FishSpecies { name = "Mirage Angel", value = 58, weight = 3f, strength = 0.55f, size = 0.55f, color = new Color(1f, 0.79f, 0.66f), accent = new Color(0.5f, 0.81f, 0.91f), flavor = "You were sure there were two of them." },
            new FishSpecies { name = "Scarab Tang", value = 98, weight = 1.2f, strength = 0.7f, size = 0.5f, color = new Color(0.12f, 0.65f, 0.63f), accent = new Color(0.88f, 0.64f, 0.23f), flavor = "Turns the colour of a beetle in the sun." },
            new FishSpecies { name = "Pharaoh Gar", value = 680, weight = 1f, strength = 0.86f, size = 0.85f, color = new Color(0.95f, 0.76f, 0.24f), accent = new Color(0.17f, 0.35f, 0.69f), flavor = "Expects you to bow. Go on. It's waiting." },

            // Bubble Isle
            new FishSpecies { name = "Fizz Minnow", value = 7, weight = 8f, strength = 0.24f, size = 0.3f, color = new Color(0.24f, 0.77f, 0.85f), accent = new Color(1.00f, 0.61f, 0.72f), flavor = "Keeps to the top, where the bubbles come up." },
            new FishSpecies { name = "Soap Bream", value = 10, weight = 7f, strength = 0.32f, size = 0.45f, color = new Color(0.72f, 0.61f, 0.94f), accent = new Color(0.95f, 0.69f, 0.86f), flavor = "The cleanest fish in the sea, and it won't let you forget it." },
            new FishSpecies { name = "Foamhead Goby", value = 28, weight = 5f, strength = 0.42f, size = 0.4f, color = new Color(0.88f, 0.55f, 0.27f), accent = new Color(0.50f, 0.86f, 0.75f), flavor = "Does its hair every morning. The tide does it again every noon." },
            new FishSpecies { name = "Balloon Betta", value = 30, weight = 5f, strength = 0.42f, size = 0.5f, color = new Color(0.91f, 0.27f, 0.50f), accent = new Color(0.60f, 0.42f, 0.84f), flavor = "Holds its breath until it gets its way." },
            new FishSpecies { name = "Soda Swordtail", value = 60, weight = 3f, strength = 0.58f, size = 0.55f, color = new Color(0.18f, 0.69f, 0.56f), accent = new Color(0.97f, 0.75f, 0.29f), flavor = "All that tail, and it still goes everywhere in a hurry." },
            new FishSpecies { name = "Rainbow Wrasse", value = 62, weight = 3f, strength = 0.55f, size = 0.55f, color = new Color(0.96f, 0.72f, 0.24f), accent = new Color(0.50f, 0.77f, 0.94f), flavor = "Swims through every bubble it meets. Has never popped one." },
            new FishSpecies { name = "Popcorn Puffer", value = 108, weight = 1.2f, strength = 0.7f, size = 0.5f, color = new Color(1.00f, 0.81f, 0.29f), accent = new Color(1.00f, 1.00f, 1.00f), flavor = "Goes off in bad weather. Please stand back." },
            new FishSpecies { name = "Bubble Whale", value = 760, weight = 1f, quest = true, strength = 0.86f, size = 1.05f, color = new Color(0.31f, 0.53f, 0.84f), accent = new Color(0.95f, 0.96f, 1.00f), flavor = "Every bubble on the island was once a sneeze." },

            // Under
            new FishSpecies { name = "Button Sprat", value = 8, weight = 8f, strength = 0.24f, size = 0.32f, color = new Color(0.95f, 0.47f, 0.55f), accent = new Color(0.25f, 0.56f, 0.66f), flavor = "Four round spots on each side. Count them, everybody does." },
            new FishSpecies { name = "Slipper Sole", value = 11, weight = 7f, strength = 0.32f, size = 0.42f, color = new Color(0.54f, 0.44f, 0.82f), accent = new Color(0.96f, 0.78f, 0.4f), flavor = "There's always just the one. Nobody has ever found the other." },
            new FishSpecies { name = "Pillow Puffer", value = 30, weight = 5f, strength = 0.42f, size = 0.48f, color = new Color(0.8f, 0.85f, 1f), accent = new Color(0.5f, 0.63f, 0.91f), flavor = "Puffs up at bedtime. Cool on both sides." },
            new FishSpecies { name = "Keyhole Angel", value = 32, weight = 5f, strength = 0.44f, size = 0.5f, color = new Color(0.25f, 0.65f, 0.63f), accent = new Color(0.88f, 0.65f, 0.23f), flavor = "It doesn't mind if you look. It's looking too." },
            new FishSpecies { name = "Ribbon Oarfish", value = 66, weight = 3f, strength = 0.58f, size = 0.75f, color = new Color(0.85f, 0.89f, 0.96f), accent = new Color(1f, 0.37f, 0.43f), flavor = "Comes undone if you pull the wrong end." },
            new FishSpecies { name = "Anchor Grouper", value = 68, weight = 3f, strength = 0.6f, size = 0.7f, color = new Color(0.5f, 0.58f, 0.67f), accent = new Color(0.79f, 0.39f, 0.24f), flavor = "Has stayed in one place for thirty years. Regrets nothing." },
            new FishSpecies { name = "Teapot Snapper", value = 118, weight = 1.2f, strength = 0.7f, size = 0.52f, color = new Color(0.98f, 0.97f, 0.93f), accent = new Color(0.25f, 0.44f, 0.78f), flavor = "Short, stout, and it has heard the song." },
            new FishSpecies { name = "Moonlight Coelacanth", value = 820, weight = 1f, strength = 0.86f, size = 0.95f, color = new Color(0.29f, 0.37f, 0.75f), accent = new Color(0.95f, 0.94f, 0.82f), flavor = "Everyone was sure it had died out. It was sure they had." },
            // Thunder Isle (the pike and the marlin are further up)
            new FishSpecies { name = "Static Sprat", value = 14, weight = 8f, strength = 0.28f, size = 0.34f, color = new Color(0.66f, 0.65f, 0.84f), accent = new Color(0.95f, 0.91f, 0.65f), flavor = "Every one of them has its scales standing up." },
            new FishSpecies { name = "Copper Catfish", value = 40, weight = 5f, strength = 0.5f, size = 0.58f, color = new Color(0.66f, 0.4f, 0.24f), accent = new Color(0.82f, 0.54f, 0.32f), flavor = "Lift it by the rubber glove. You didn't bring a glove." },
            // Cake Island
            new FishSpecies { name = "Polite Perch", value = 16, weight = 8f, strength = 0.26f, size = 0.36f, color = new Color(0.62f, 0.78f, 0.72f), accent = new Color(0.94f, 0.9f, 0.8f), flavor = "Always leaves the last bite for somebody else." },
            new FishSpecies { name = "Blanket Sole", value = 34, weight = 5f, strength = 0.4f, size = 0.52f, color = new Color(0.86f, 0.62f, 0.56f), accent = new Color(0.97f, 0.9f, 0.8f), flavor = "Five more minutes." },
            new FishSpecies { name = "Knot Eel", value = 58, weight = 3f, strength = 0.52f, size = 0.66f, color = new Color(0.46f, 0.4f, 0.6f), accent = new Color(0.86f, 0.74f, 0.9f), flavor = "Knows eleven knots. Is nine of them." },
            new FishSpecies { name = "Puff Bream", value = 76, weight = 2f, strength = 0.55f, size = 0.55f, color = new Color(0.93f, 0.66f, 0.42f), accent = new Color(1f, 0.93f, 0.78f), flavor = "Rises if you raise your voice." },
            // the story's fish
            new FishSpecies { name = "Blind Cavefish", value = 70, weight = 1f, strength = 0.5f, size = 0.5f, color = new Color(0.95f, 0.73f, 0.77f), accent = new Color(0.88f, 0.5f, 0.61f), quest = true, flavor = "Has never seen the sea. Says it sounds big." },
            new FishSpecies { name = "Deaf Drumfish", value = 70, weight = 1f, strength = 0.55f, size = 0.6f, color = new Color(0.31f, 0.65f, 0.63f), accent = new Color(0.85f, 0.28f, 0.24f), quest = true, flavor = "Sees everything. Hears nothing. Shouts." },
            new FishSpecies { name = "Silent Moth", value = 70, weight = 1f, strength = 0.5f, size = 0.5f, color = new Color(0.42f, 0.37f, 0.66f), accent = new Color(0.86f, 0.83f, 1f), quest = true, flavor = "..." },
            new FishSpecies { name = "Fire Fish", value = 50, weight = 1f, strength = 0.55f, size = 0.45f, color = new Color(1f, 0.42f, 0.14f), accent = new Color(1f, 0.88f, 0.4f), quest = true, flavor = "Keep away from curtains." },
            new FishSpecies { name = "Dune Worm", value = 250, weight = 1f, strength = 0.86f, size = 1.1f, color = new Color(0.84f, 0.6f, 0.32f), accent = new Color(0.27f, 0.78f, 0.75f), quest = true, flavor = "It drank a whole oasis and was still thirsty." },
        };

        public static FishSpecies Junk { get; }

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

        /// Picks what bites here. All four of an island come about as often; now and then it is the boot.
        public static FishSpecies Roll(WaterZone zone, TimeMask time, WeatherMask weather)
        {
            var all = Available(zone, time, weather).FindAll(f => !f.junk);
            return all.Count == 0 || Random.value < 0.05f ? Junk : Pick(all);
        }

        static FishSpecies Pick(List<FishSpecies> list)
        {
            float total = 0f;
            var w = new float[list.Count];
            for (int i = 0; i < list.Count; i++)
            {
                w[i] = Mathf.Sqrt(Mathf.Max(0.1f, list[i].weight));     // the small ones only a little more often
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
            foreach (var f in Every) if (f.name == name) return f;
            return null;
        }
    }
}
