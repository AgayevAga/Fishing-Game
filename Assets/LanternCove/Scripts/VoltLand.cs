using UnityEngine;

namespace LanternCove
{
    /// The ground of Thunder Isle, in the island's own frame (the sea and the dock at -y): black sand, a harbour, three
    /// terraces and the court of the great spire, one long cone of a mountain round them, a gorge with the sea in it and a
    /// headland beyond. The terraces are flat and end behind their stone walls (VoltPlan); everything else can be walked up.
    /// ArtSource/volt_plan.py holds the same sums: change both, then run it again.
    public static class VoltLand
    {
        public const float Harbour = 2f, Square = 4.6f, Middle = 9.4f, Upper = 14.6f, Court = 20.4f;
        public static readonly Vector2 Spire = new Vector2(0f, 40f), Mid = new Vector2(0f, 38f), View = new Vector2(62f, 4f), Clearing = new Vector2(-50f, 2f);
        /// The bridge over the gorge: its middle and its two ends.
        public static readonly Vector2 Bridge = new Vector2(45.5f, -27.5f), BridgeA = new Vector2(37.25f, -31.1f), BridgeB = new Vector2(53.75f, -23.9f);
        public const float BridgeH = 6f;
        static readonly Vector2[] Gorge = { new Vector2(37f, 13f), new Vector2(38.5f, 0f), new Vector2(43f, -18f), new Vector2(47f, -34f), new Vector2(54f, -50f), new Vector2(66f, -70f) };

        /// The way a boat comes in from the sea, dug out so that she never touches ground.
        static readonly Vector2[] Channel = { new Vector2(54f, -50f), new Vector2(66f, -70f), new Vector2(74f, -87f), new Vector2(88f, -117f) };
        public static float Dig(Vector2 l, float h) { if (h < -2.2f || l.x < 40f || l.y > -38f) return h; float g = Island.DistToPolyline(l, Channel, out _); return g < 9f ? Mathf.Min(h, -2.2f + Mathf.Max(0f, g - 5f) * 3f) : h; }

        static readonly Vector2[][] Climbs = { new[] { new Vector2(26f, -36.3f), new Vector2(38f, -30.8f) }, new[] { new Vector2(-24f, -39f), new Vector2(-36f, -32f), new Vector2(-49f, -10f), new Vector2(-50f, 2f) }, new[] { new Vector2(-50f, 3f), new Vector2(-41f, 21f), new Vector2(-28f, 32f), new Vector2(-16f, 36f) }, new[] { new Vector2(56.8f, -20.6f), new Vector2(61f, -16f), new Vector2(64f, -6f), new Vector2(62.5f, 0.5f) } };
        static readonly Vector2[] ClimbH = { new Vector2(4.6f, 6f), new Vector2(4.6f, 10f), new Vector2(10f, Court), new Vector2(6f, 14.6f) };

        static float S(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3f - 2f * t); }
        /// Where the wall of a terrace runs: it bows out toward the sea.
        public static float Edge(float y, float x) => y + x * x / 90f;

        public static float Height(Isle s, Vector2 l, float d, float h)
        {
            float rr = Vector2.Distance(l, new Vector2(0f, 42f)), r = Mathf.Max(1f, l.magnitude);
            // the mountain: one even slope, a little rough away from the paths
            float path = Mathf.Min(Mathf.Min(PathGap(s, l), Vector2.Distance(l, Clearing) - 5f), Vector2.Distance(l, View) - 5f);
            float lin = Mathf.Max(2f, 20.4f * Mathf.Clamp01((104f - rr) / 87f)) + (Island.Fbm(l.x * 0.05f + 700f, l.y * 0.05f + 300f) - 0.5f) * 4f * S(2.5f, 9f, path) * S(9f, 18f, d);
            // the coast: a beach in front, cliffs at the back and round the headland
            float cliff = Mathf.Max(S(-0.15f, 0.3f, l.y / r), S(40f, 54f, l.x));
            // west of the harbour the sand is wide
            float wide = S(-8f, -26f, l.x) * S(-30f, -48f, l.y);
            float beach = Mathf.Lerp(-0.9f + 1.8f * S(0f, 8f, d) + Mathf.Max(0f, d - 8f) * 0.5f, -0.9f + 1.42f * S(0f, 11f, d) + Mathf.Max(0f, d - 15f) * 0.3f, wide);
            h = Mathf.Min(lin, Mathf.Lerp(beach, -0.9f + d * 2.6f, cliff));
            // the headland, and two horns of rock behind the spire
            h += 7.6f * S(31f, 5f, Vector2.Distance(l, View)) * S(1f, 7f, d);
            h += 11f * S(14f, 3f, Vector2.Distance(l, new Vector2(-13f, 66f))) + 8f * S(12f, 3f, Vector2.Distance(l, new Vector2(15f, 65f)));
            h = Mathf.Lerp(h, 10f, S(12f, 6f, Vector2.Distance(l, Clearing)));
            h = Mathf.Lerp(h, 14.6f, S(13f, 5.5f, Vector2.Distance(l, View)) * S(4f, 10f, d));
            // a hollow above the gorge, so the headland looks over the city
            h = Mathf.Min(h, Mathf.Lerp(h, 8f, S(19f, 7f, Vector2.Distance(l, new Vector2(47f, 9f)))));

            // the town
            float side = S(42f, 31f, Mathf.Abs(l.x));
            if (side > 0f && l.y > Edge(-56.5f, l.x) - 4f && l.y < 36f)
            {
                float level = l.y < Edge(-56.5f, l.x) + 1.7f ? Harbour : l.y < Edge(-27f, l.x) + 1.7f ? Square : l.y < Edge(1f, l.x) + 1.7f ? Middle : Upper;
                h = Mathf.Lerp(h, level, side * S(36f, 26f, l.y));
            }
            float c = Vector2.Distance(l, Mid);
            if (c < 24f) h = Mathf.Lerp(h, Court, c < 15.3f ? 1f : S(24f, 15.3f, c) * S(27f, 36f, l.y));

            // the long climbs stay even under the feet
            for (int i = 0; i < Climbs.Length; i++)
            {
                float away = Island.DistToPolyline(l, Climbs[i], out float up); if (away >= 7f) continue;
                h = Mathf.Lerp(h, Mathf.Lerp(ClimbH[i].x, ClimbH[i].y, up), S(7f, 2.2f, away) * (c > 16f ? 1f : S(14f, 16f, c)));
            }

            // the gorge: the sea comes in under the bridge
            float g = Island.DistToPolyline(l, Gorge, out float along);
            if (g < 16f)
            {
                float floor = Mathf.Lerp(8f, -2.2f, S(0f, 0.3f, along)), w = Mathf.Lerp(1.5f, 5f, along);
                h = Mathf.Min(h, floor + Mathf.Max(0f, g - w) * 3f);
            }
            float ends = Mathf.Min(Vector2.Distance(l, BridgeA), Vector2.Distance(l, BridgeB));
            if (ends < 4.5f) h = Mathf.Lerp(h, BridgeH, S(4.5f, 1.8f, ends));
            return Dig(l, h);
        }

        static float PathGap(Isle s, Vector2 l) { float best = 99f; foreach (var p in s.paths) best = Mathf.Min(best, Island.DistToPolyline(l, p, out _)); return best; }

        static Color C(int r, int g, int b) => new Color(r / 255f, g / 255f, b / 255f);
        static readonly Color Sand = C(74, 66, 92), SandWet = C(48, 44, 68), SandDry = C(104, 92, 122), Rock = C(92, 84, 126), RockD = C(66, 58, 98), Pave = C(190, 168, 176), PaveD = C(158, 138, 156),
            Grass = C(70, 118, 132), GrassD = C(58, 88, 122), GrassV = C(112, 96, 166), Bed = C(56, 62, 104);

        public static Color Paint(Isle s, Ground g, float x, float z, float h, float n)
        {
            switch (g)
            {
                case Ground.Seabed: return Color.Lerp(Bed, C(60, 110, 150), Mathf.Clamp01(-h * 0.18f));
                case Ground.Sand: return Color.Lerp(SandWet, Color.Lerp(Sand, SandDry, S(0.45f, 0.75f, n)), S(0f, 0.4f, h));
                case Ground.Path: return Color.Lerp(PaveD, Pave, S(0.3f, 0.6f, n));
                case Ground.Rock: return Color.Lerp(RockD, Rock, S(0.3f, 0.65f, n));
                default:
                    var c = Color.Lerp(Color.Lerp(GrassD, Grass, S(0.3f, 0.52f, n)), GrassV, S(0.58f, 0.76f, n) * 0.85f);
                    return Color.Lerp(SandDry, c, S(0.55f, 1.1f, h));
            }
        }
    }
}
