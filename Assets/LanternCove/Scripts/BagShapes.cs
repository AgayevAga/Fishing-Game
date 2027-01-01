using System.Collections.Generic;

namespace LanternCove
{
    /// How each catch lies in the bag: rows of cells, X = taken. The shapes were
    /// measured from each fish's own picture (head left, tail right): the cells it really covers. Turning goes clockwise in quarter turns.
    public static class BagShapes
    {
        static readonly Dictionary<string, string> Map = new Dictionary<string, string>
        {
            // common
            ["Sunny Minnow"] = "XX", ["Lamp Sprat"] = "XX", ["Pebble Perch"] = "X", ["Silver Mackerel"] = "XX",
            ["Rust Carp"] = "XX/XX", ["Frostfin Char"] = "XXX/XXX",
            // uncommon
            ["Coral Clownfin"] = "X", ["Bubblegum Puffer"] = "XX/XX", ["Lily Koi"] = "XXX/XXX", ["Puddle Frogfish"] = "XX/XX",
            ["Glassfin Trout"] = "XXX/XXX", ["Sea Bream"] = "XX/XX", ["Mud Loach"] = "XXX",
            // rare
            ["Sunset Ray"] = "XXX/XXX/XXX", ["Starlight Jelly"] = "XXX/XXX/.X.", ["Rosy Salmon"] = "XXX/XXX", ["Crystal Trout"] = "XXX/XXX",
            ["Lantern Eel"] = "XXX", ["Bluefin Bonito"] = "XXX/XXX", ["Golden Tench"] = "XXX/XXX",
            // epic
            ["Moonscale Koi"] = "XXX/XXX", ["Thunder Pike"] = ".XXXX/XXXXX", ["Misty Ghostfish"] = "XXX/XXX", ["Abyss Angler"] = "XX./XXX/XXX",
            ["Storm Marlin"] = ".XXX/XXXX", ["Pearl Seahorse"] = "XX/XX/XX", ["Ember Snapper"] = ".XX./XXXX/XXXX", ["Jade Gar"] = "XXX",
            // mythic and up
            ["Coral Dragonet"] = ".XX./XXXX/XXXX/.XX.", ["Ironjaw Sturgeon"] = "XXXX/XXXX", ["Kraken Squidling"] = ".XX./.XX./.XX./XXXX",
            ["Sun Emperor"] = "XXXX/XXXX/XXXX", ["Ancient Koi"] = ".XXX/XXXX/XXXX", ["Abyssal Leviathan"] = "....X/XXXXX/XXXX.",
            ["Prism Spirit"] = ".XXX/XXXX/XXXX", ["Void Lanternfish"] = "XXX./XXXX/XXXX",
            // Parrot Isle and Snowdrift Isle
            ["Banana Guppy"] = "XX", ["Snowball Smelt"] = "X",
            ["Ruby Piranha"] = "XX/XX", ["Toucan Fish"] = "XX", ["Orchid Betta"] = "XX/XX", ["Woolly Cod"] = "XXX/XX.", ["Penguin Puffer"] = "XX/XX",
            ["Vine Arowana"] = "XX", ["Candlefish"] = "XX./XXX", ["Narwhal Pup"] = "XXXX/.XX.", ["Aurora Discus"] = "XX/XX", ["Snowflake Angel"] = ".X./XXX/XXX/.X.",
            ["Icicle Swordfish"] = ".XXX/XXXX", ["Winter Spirit"] = "..X../XXXXX/XXXXX/.XX..",
            // Dune Isle and the story's fish
            ["Sand Dab"] = "XX", ["Cactus Puffer"] = "XX/XX", ["Camel Carp"] = ".X./XXX", ["Scorpion Perch"] = "X../XXX", ["Mirage Angel"] = ".X/XX/.X", ["Scarab Tang"] = "XX/XX", ["Pharaoh Gar"] = "XXXXX/.XXX.",
            ["Blind Cavefish"] = "XXX", ["Deaf Drumfish"] = "XX/XX", ["Silent Moth"] = "XXX", ["Fire Fish"] = "XX", ["Dune Worm"] = "XXXX/XXXX/.XX.",
            // Fathom and Thunder Isle
            ["Pillow Puffer"] = "XX/XX", ["Keyhole Angel"] = "XX/XX", ["Teapot Snapper"] = "XXX/XX.", ["Moonlight Coelacanth"] = "XXXX/XXXX", ["Static Sprat"] = "XX", ["Copper Catfish"] = "XXX/XXX",
            ["Polite Perch"] = "XX", ["Blanket Sole"] = "XX/XX", ["Knot Eel"] = "XXX", ["Puff Bream"] = "XX/XX",
            // finds
            ["Driftwood"] = "XXX", ["Rope"] = "XXX/XXX", ["Sea Glass"] = "X", ["Brass"] = "XX",
        };

        static readonly Dictionary<string, bool[,]> cache = new Dictionary<string, bool[,]>();

        public static bool Has(FishSpecies f) => f != null && Map.ContainsKey(f.name);

        /// Cells as [x, y] with y going down, after `rot` quarter turns clockwise.
        public static bool[,] Of(FishSpecies f, int rot)
        {
            rot &= 3;
            string key = f.name + rot;
            if (cache.TryGetValue(key, out var c)) return c;
            c = rot == 0 ? Parse(Map.TryGetValue(f.name, out var s) ? s : "XX") : Turn(Of(f, rot - 1));
            return cache[key] = c;
        }

        public static bool[,] Parse(string rows)
        {
            var r = rows.Split('/');
            var c = new bool[r[0].Length, r.Length];
            for (int y = 0; y < r.Length; y++) for (int x = 0; x < r[0].Length; x++) c[x, y] = r[y][x] == 'X';
            return c;
        }

        static bool[,] Turn(bool[,] a)
        {
            int w = a.GetLength(0), h = a.GetLength(1);
            var b = new bool[h, w];
            for (int x = 0; x < w; x++) for (int y = 0; y < h; y++) b[h - 1 - y, x] = a[x, y];
            return b;
        }

        public static int Count(bool[,] c) { int n = 0; foreach (var v in c) if (v) n++; return n; }
    }
}
