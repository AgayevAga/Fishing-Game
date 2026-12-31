using System.Collections.Generic;
using UnityEngine;

namespace LanternCove
{
    public enum Climate { Meadow, Jungle, Snow, Sand, Bubble, Deep, Volt }

    /// One island of the chain. Every island is laid out in its own frame: the dock is at local -y, so the
    /// same layout code works whichever way its dock faces. Add another entry to Isles.All to add an island
    /// (its water needs a WaterZone, its people a Blender model and a layout in CoveSceneBuilder.Isles).
    public class Isle
    {
        public int index;
        public string id, name, hint;
        public Climate climate;
        public WaterZone water;
        public Vector2 centre, outward;      // outward: from the middle to the dock
        public float radius;
        public Vector2 village;              // local: the middle of the clearing
        public int hull;                     // the boat step (Tackle.Hull) that gets there
        public float worth, harder;          // fish sell for this much more, and fight this much harder
        public string seller, keeper;        // who buys fish, who looks after boats
        public bool sunk;                    // on the sea floor: no boat gets there, only a bubble
        public bool lone;                    // cut off by its storms: no boat of yours gets there or away
        public bool Boatless => sunk || lone && !Chapter.Done("blue");
        public Vector2[][] paths = new Vector2[0][];
        public Vector2[] route = new Vector2[0];   // how you sail here from the island before

        public Vector2 Inward => -outward;
        public Vector2 Right => new Vector2(-outward.y, outward.x);
        /// Turns local +z to the island's inward direction.
        public float Yaw => Mathf.Atan2(Inward.x, Inward.y) * Mathf.Rad2Deg;

        public Vector2 World(Vector2 l) => centre + Right * l.x + Inward * l.y;
        public Vector2 World(float x, float y) => World(new Vector2(x, y));
        public Vector2 Local(float x, float z) { var d = new Vector2(x - centre.x, z - centre.y); return new Vector2(Vector2.Dot(d, Right), Vector2.Dot(d, Inward)); }

        float dockY = float.NaN;
        /// Local y where the dock leaves the beach.
        public float DockY
        {
            get
            {
                if (!float.IsNaN(dockY)) return dockY;
                float y = village.y;
                while (y > -radius - 20f) { var p = World(0f, y); if (Island.Height(p.x, p.y) <= 1f) break; y -= 0.5f; }
                return dockY = y;
            }
        }
        /// How far out the skin of the air bubble hangs round a sunken island.
        public float Film => radius + 25f;
        /// How much wider than the village Under a sunken island is: its air, its sea floor and its fish move out by this much.
        public float Wider => radius - 46f;
        /// Where your boat waits, beside the dock, and which way she points.
        public Vector3 Berth { get { var p = World(3.6f, DockY - 15f); return new Vector3(p.x, 0.1f, p.y); } }
        public float BerthYaw => Yaw + 180f;
        /// Where you stand when you are put ashore here: the land end of the dock.
        public Vector3 Landing { get { var p = World(2.4f, Mathf.Min(village.y - 10f, DockY + 5f)); return new Vector3(p.x, Island.Height(p.x, p.y) + 0.1f, p.y); } }
        public Vector3 Centre3 => new Vector3(centre.x, 0f, centre.y);
    }

    /// The islands, in the order you reach them. The last one is not the end: the sea goes on.
    public static class Isles
    {
        static Vector2 V(float x, float y) => new Vector2(x, y);

        public static readonly Isle[] All =
        {
            new Isle { id = "cove", name = "Lantern Cove", hint = "Home harbor. Perch and minnows love the dock.", climate = Climate.Meadow, water = WaterZone.Harbor,
                centre = V(0f, 18f), outward = V(0f, -1f), radius = 46f, village = V(0f, -18f), hull = 0, worth = 1f, harder = 0f, seller = "Barnaby", keeper = "Tilda" },
            new Isle { id = "jungle", name = "Parrot Isle", hint = "Warm rain, loud birds, fish with strong opinions.", climate = Climate.Jungle, water = WaterZone.Jungle,
                centre = V(250f, -150f), outward = V(-0.9f, 0.436f), radius = 51f, village = V(0f, -21f), hull = 1, worth = 1.8f, harder = 0.1f, seller = "Mango", keeper = "Bram",
                paths = new[] { new[] { V(0f, -44f), V(0f, -21f) }, new[] { V(4f, -14f), V(13f, -2f), V(10f, 12f), V(0f, 21f) }, new[] { V(-8f, -20f), V(-24f, -15f), V(-33f, -2f) } },
                route = new[] { V(34f, -68f), V(78f, -84f), V(122f, -98f), V(164f, -109f) } },
            new Isle { id = "snow", name = "Snowdrift Isle", hint = "So quiet you can hear the snow land.", climate = Climate.Snow, water = WaterZone.Frost,
                centre = V(470f, 90f), outward = V(-0.83f, -0.558f), radius = 50f, village = V(0f, -20f), hull = 3, worth = 3f, harder = 0.18f, seller = "Olga", keeper = "Sigrid",
                paths = new[] { new[] { V(0f, -44f), V(0f, -20f) }, new[] { V(-4f, -13f), V(-15f, 0f), V(-20f, 14f) }, new[] { V(8f, -18f), V(24f, -12f), V(32f, 2f) } },
                route = new[] { V(204f, -62f), V(262f, -28f), V(320f, 2f), V(367f, 22f) } },
            // past the snow: the Stormy Seas. Without the Storm Tern the waves throw you about.
            new Isle { id = "sand", name = "Dune Isle", hint = "Hot sand, a dry oasis, and something moving under the dunes.", climate = Climate.Sand, water = WaterZone.Dune,
                centre = V(910f, 310f), outward = V(-0.874f, -0.486f), radius = 66f, village = V(0f, -24f), hull = 4, worth = 4f, harder = 0.24f, seller = "Zahra", keeper = "Tarik",
                paths = new[] { new[] { V(0f, -62f), V(0f, -24f) }, new[] { V(-5f, -16f), V(-12f, 4f), V(-16f, 16f) }, new[] { V(7f, -20f), V(22f, -8f), V(30f, 8f) } },
                route = new[] { V(530f, -30f), V(640f, 20f), V(745f, 115f), V(838f, 240f) } },
            new Isle { id = "library", name = "Library Islet", hint = "One round hill, one old library, nobody home.", climate = Climate.Sand, water = WaterZone.Dune,
                centre = V(1075f, 185f), outward = V(-0.8f, 0.6f), radius = 27f, village = V(0f, -8f), hull = 4, worth = 4f, harder = 0.24f, seller = "Zahra", keeper = "Tarik",   // no shop here: Dune Isle is the nearest
                paths = new[] { new[] { V(0f, -26f), V(0f, -4f) } },
                route = new[] { V(870f, 220f), V(950f, 195f), V(1010f, 200f) } },
            // round the north of the library, then on to the east
            new Isle { id = "bubble", name = "Bubble Isle", hint = "Everything here floats a little. Mind the big ones.", climate = Climate.Bubble, water = WaterZone.Bubble,
                centre = V(1330f, 60f), outward = V(-0.914f, 0.406f), radius = 50f, village = V(0f, -20f), hull = 4, worth = 4.6f, harder = 0.25f, seller = "Pearl", keeper = "Suds",
                paths = new[] { new[] { V(0f, -44f), V(0f, -20f) }, new[] { V(5f, -13f), V(14f, 0f), V(12f, 12f), V(5f, 20f) }, new[] { V(-7f, -17f), V(-20f, -9f), V(-27f, 4f) } },
                route = new[] { V(1085f, 232f), V(1150f, 197f), V(1200f, 142f), V(1240f, 108f) } },
            // straight down. It is far off to the side in the world, but nobody can tell: you only get there by bubble
            new Isle { id = "deep", name = "Under", hint = "The sea is the sky here. It leaks a little.", climate = Climate.Deep, water = WaterZone.Deep, sunk = true,
                centre = V(2100f, -600f), outward = V(0f, -1f), radius = 60f, village = V(0f, -14f), hull = 4, worth = 5.2f, harder = 0.27f, seller = "Marina", keeper = "Otto",
                paths = new[] { new[] { V(0f, -54f), V(0f, -14f) }, new[] { V(5f, -8f), V(16f, 4f), V(14f, 18f), V(3f, 26f) }, new[] { V(-7f, -11f), V(-21f, -3f), V(-25f, 12f) }, new[] { V(3f, -36f), V(14f, -29f), V(24f, -20f), V(23f, -2f), V(16f, 4f) }, new[] { V(-3f, -36f), V(-13f, -29f), V(-27f, -22f), V(-31f, -13f) } } },
            // Fathom, the great city under its glass: the lower town round the locks, the upper town on the hill (CityLand)
            new Isle { id = "city", name = "Fathom", hint = "A city that never sees the sun and never goes to bed.", climate = Climate.Deep, water = WaterZone.City, sunk = true,
                centre = V(2900f, -1000f), outward = V(0f, -1f), radius = 116f, village = V(0f, -62f), hull = 4, worth = 6f, harder = 0.29f, seller = "Coral", keeper = "Bosun",
                paths = new[] { new[] { V(0f, -108f), V(0f, -62f) }, new[] { V(0f, -52f), V(0f, -20f), V(0f, 6f), V(0f, 40f) }, new[] { V(-10f, -62f), V(-46f, -52f), V(-78f, -22f), V(-72f, 22f), V(-40f, 44f), V(0f, 40f) }, new[] { V(10f, -62f), V(46f, -52f), V(78f, -22f), V(72f, 22f), V(40f, 44f), V(0f, 40f) } } },
            // and up again, where the shark lets you go: the city of storms (VoltLand)
            new Isle { id = "volt", name = "Thunder Isle", hint = "The sky never sleeps here. Neither do the lamps.", climate = Climate.Volt, water = WaterZone.Volt, lone = true,
                centre = V(1760f, 420f), outward = V(-0.6f, -0.8f), radius = 84f, village = V(0f, -44f), hull = 4, worth = 6.6f, harder = 0.31f, seller = "Amber", keeper = "Rook", route = new[] { V(1290f, 150f), V(1400f, 230f), V(1560f, 300f) },
                paths = new[] { new[] { V(0f, -80f), V(0f, -61f) }, new[] { V(0f, -37f), V(0f, -23f), V(8f, -14.5f), V(15.8f, -9f) }, new[] { V(12f, 6f), V(0f, 8.5f), V(0f, 40f) }, new[] { V(-8f, -43f), V(-21f, -39.6f), V(-36f, -32f), V(-49f, -10f), V(-50f, 4f), V(-41f, 21f), V(-28f, 32f), V(-12f, 37f) }, new[] { V(8f, -42f), V(17f, -39.6f), V(27f, -36f), V(37.25f, -31.1f) }, new[] { V(53.75f, -23.9f), V(61f, -16f), V(64f, -6f), V(62f, 4f) }, new[] { V(-27f, -12.5f), V(-13f, -17.5f), V(0f, -19.2f), V(13f, -17.5f), V(24f, -13.5f) }, new[] { V(-26f, 15.2f), V(-13f, 8.2f), V(0f, 7f), V(12f, 6f), V(24f, 13.5f) }, new[] { V(-13f, -65f), V(0f, -65f), V(13f, -65f) } } },
        };

        static Isles() { for (int i = 0; i < All.Length; i++) { All[i].index = i; All[i].outward.Normalize(); } }

        public static Isle Cove => All[0];
        /// Out beyond the last island: a lantern nobody has reached. Where it leads is not decided yet.
        public static readonly Vector2 Beyond = new Vector2(1485f, 20f);   // towards Besbu

        // the ring of ice round the snow island
        public const float IceIn = 78f, IceOut = 112f;

        /// The island this spot belongs to (the nearest coast).
        public static Isle At(float x, float z)
        {
            Isle best = All[0]; float bd = float.MaxValue;
            foreach (var s in All)
            {
                float dx = x - s.centre.x, dz = z - s.centre.y, d = Mathf.Sqrt(dx * dx + dz * dz) - s.radius;
                if (d < bd) { bd = d; best = s; }
            }
            return best;
        }
        public static Isle At(Vector3 p) => At(p.x, p.z);

        /// Whose fish swim here. Snow fish stay behind the ice.
        public static WaterZone WaterOf(float x, float z)
        {
            if (NearFire(new Vector3(x, 0f, z))) return WaterZone.Frost;
            var s = At(x, z);
            if (s.id == "sand" && x < s.centre.x && Away(s, x, z) > s.radius + 70f) return WaterZone.Frost;   // the storm belt fishes like the cold sea
            if (s.climate == Climate.Snow && Away(s, x, z) > IceOut + 4f) s = All[s.index - 1];
            return s.water;
        }

        public static float Away(Isle s, float x, float z) => Vector2.Distance(new Vector2(x, z), s.centre);

        public static Isle Of(WaterZone z) { foreach (var s in All) if (s.water == z) return s; return null; }
        public static Isle Named(string id) { foreach (var s in All) if (s.id == id) return s; return null; }

        // ------------------------------------------------------------------ where you are, where you have been

        public static readonly HashSet<string> Visited = new HashSet<string> { "cove" };
        public static bool Been(Isle s) => s.index == 0 || Visited.Contains(s.id);
        /// The next island you have not set foot on, or null.
        public static Isle Next { get { foreach (var s in All) if (!Been(s)) return s; return null; } }
        public static bool CanReach(Isle s) => s.index == 0 || Been(s) || s.id == "deep" && Chapter.Done("dive") || !s.Boatless && (Tackle.I != null && Tackle.I.Tier(Tackle.Hull) >= s.hull);

        /// The island under your feet or close by.
        public static Isle Here
        {
            get { var pc = PlayerController.I; return pc != null ? At(pc.transform.position) : All[0]; }
        }
        /// On land (or on a dock): not out sailing.
        public static bool NearShore(Vector3 p) { var s = At(p); return Away(s, p.x, p.z) < s.radius + 32f; }

        /// The nearest island you have been to.
        public static Isle Refuge(Vector3 p, bool yard = false)
        {
            Isle best = All[0]; float bd = float.MaxValue;
            foreach (var s in All) { if (!Been(s) || yard && (s.id == "library" || s.Boatless)) continue; float d = Away(s, p.x, p.z); if (d < bd) { bd = d; best = s; } }
            return best;
        }

        /// The middle of the Stormy Seas, along the way from Snowdrift to the sand.
        public static readonly Vector2[] StormWay = { V(640f, 20f), V(745f, 115f), V(800f, 190f) };
        /// Where the giant swell comes from and goes to: against you on the way out, behind you on the way home.
        public static readonly Vector2 SwellDir = new Vector2(-0.75f, -0.66f).normalized;

        /// The Stormy Seas between Snowdrift and the sand: 0 calm, 1 in the thick of it.
        public static float Storm(Vector3 p)
        {
            var q = new Vector2(p.x, p.z); float side = float.MaxValue;
            for (int i = 0; i + 1 < StormWay.Length; i++) side = Mathf.Min(side, Vector2.Distance(q, Near(q, StormWay[i], StormWay[i + 1])));
            float k = Mathf.InverseLerp(190f, 115f, side);
            if (k <= 0f) return 0f;
            k *= Mathf.InverseLerp(110f, 165f, Away(All[2], p.x, p.z)) * Mathf.InverseLerp(105f, 155f, Away(All[3], p.x, p.z));
            return Mathf.SmoothStep(0f, 1f, k);
        }

        /// The smoking rocks south of Snowdrift Isle: fire fish live round them.
        public static readonly Vector2 FireRock = new Vector2(477f, -50f);
        public static bool NearFire(Vector3 p) => Vector2.Distance(new Vector2(p.x, p.z), FireRock) < 48f;

        /// "south-east": which way one island lies from another.
        public static string Bearing(Vector2 from, Vector2 to)
        {
            var d = to - from; int k = Mathf.RoundToInt(Mathf.Repeat(Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg, 360f) / 45f) % 8;
            return new[] { "north", "north-east", "east", "south-east", "south", "south-west", "west", "north-west" }[k];
        }

        /// How much of a climate there is at a spot, 0..1: the sky, the music and the weather fade with it.
        public static float Blend(Climate c, Vector3 p)
        {
            float most = 0f;
            foreach (var s in All) if (s.climate == c) most = Mathf.Max(most, Mathf.InverseLerp(190f, 118f, Away(s, p.x, p.z) - Mathf.Max(0f, s.radius - 66f)));
            return Mathf.SmoothStep(0f, 1f, most);
        }

        // ------------------------------------------------------------------ the sea between them

        /// 0 on the good sea, 1 where nothing floats for long. The deadly seas lie all round the islands,
        /// and round the ones your boat isn't fit for yet: black water, waves like hills.
        public static float Deadly(Vector3 p) => Blend(Climate.Deep, p) > 0f ? 0f : Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-15f, 60f, Outside(p, out _)));

        /// How far outside the good sea a spot is (less than 0: inside), and the way back.
        public static float Outside(Vector3 p, out Vector3 back)
        {
            var q = new Vector2(p.x, p.z);
            float best = float.MaxValue; Vector2 to = All[0].centre;
            void Try(Vector2 at, float reach) { float d = Vector2.Distance(q, at) - reach; if (d < best) { best = d; to = at; } }
            foreach (var s in All)
            {
                if (s.lone && Been(s)) Try(new Vector2(1743f, 184f), 110f);      // the far rock belongs to it
                if (s.lone && s.Boatless && Been(s)) { Try(s.centre, 215f); continue; }
                if (s.Boatless || s.index > 0 && !CanReach(s) && !CanReach(Before(s))) continue;
                Try(s.centre, 215f);
                if (s.index == 0) continue;
                var from = Before(s).Berth;
                Vector2 a = new Vector2(from.x, from.z);
                foreach (var b in s.route) { Try(Near(q, a, b), 130f); a = b; }
                var end = s.Berth; Try(Near(q, a, new Vector2(end.x, end.z)), 130f);
            }
            var v = to - q; back = new Vector3(v.x, 0f, v.y).normalized;
            return best;
        }

        /// The island a boat comes from: the one before, but not one on the sea floor.
        static Isle Before(Isle s) { int i = s.index - 1; while (i > 0 && All[i].sunk) i--; return All[i]; }

        static Vector2 Near(Vector2 p, Vector2 a, Vector2 b) { var ab = b - a; return a + ab * Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude); }
    }
}
