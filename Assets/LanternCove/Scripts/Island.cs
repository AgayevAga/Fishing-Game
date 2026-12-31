using System;
using UnityEngine;

namespace LanternCove
{
    /// Where a cast lands. Fish are tied to these.
    public enum WaterZone { None, Harbor, Lagoon, Pond, River, Lake, Deeps, OpenSea, Jungle, Frost, Dune, Bubble, Deep, City, Volt }

    [Flags]
    public enum ZoneMask
    {
        None = 0, Harbor = 1, Lagoon = 2, Pond = 4, River = 8, Lake = 16, Deeps = 32, OpenSea = 64, Jungle = 128, Frost = 256, Dune = 512, Bubble = 1024, Deep = 2048, City = 4096, Volt = 8192,
        Sea = Harbor | Lagoon | Deeps | OpenSea,
        Any = 4095,
    }

    public enum Ground { Seabed, Sand, Grass, Path, Rock, Snow }

    /// The one island, as pure functions shared by the editor builder (meshes, scatter) and gameplay
    /// (where water is, which zone a cast lands in, the name of the place you are standing).
    /// Sea level is y = 0. Everything is deterministic.
    public static class Island
    {
        public const int Zones = 12;                // WaterZone values after None

        /// One small island with just the village on it. Set to false (and rebuild the scene) for the
        /// big island with the mountain, river, lake, windmill and lighthouse; all of it is still here.
        public static readonly bool VillageOnly = true;

        public static readonly float Extent = VillageOnly ? 110f : 215f;           // terrain mesh half-size
        public static readonly float CoastRadius = VillageOnly ? 46f : 140f;       // average distance of the shoreline from the centre
        public static readonly Vector2 Centre = VillageOnly ? new Vector2(0f, 18f) : Vector2.zero;
        public const float MountH = 34f;            // plateau height of Misty Peak

        public static readonly Vector2 Village = VillageOnly ? Vector2.zero : new Vector2(0f, -124f);
        public static readonly Vector2 Pond = VillageOnly ? new Vector2(-27f, 22f) : new Vector2(-72f, -18f);
        public static readonly float PondLevel = VillageOnly ? 2.4f : 5f, PondRadius = VillageOnly ? 10f : 15f;
        // The small island has no pond any more (you fish the sea); this is where Fen's garden grows.
        // Its round bay stands in for the mountain lake (the Well, the glow at night).
        public static readonly Vector2 Mountain = VillageOnly ? new Vector2(43f, 8f) : new Vector2(10f, 62f);
        public static readonly float LakeLevel = VillageOnly ? 0f : 30f, LakeRadius = VillageOnly ? 11f : 18f;
        public static readonly Vector2 Lagoon = VillageOnly ? new Vector2(43f, 8f) : new Vector2(78f, -76f);
        public static readonly float LagoonRadius = VillageOnly ? 15f : 34f;
        public static readonly Vector2[] LagoonIslets = VillageOnly
            ? new[] { new Vector2(50f, 2f), new Vector2(51f, 16f) }
            : new[] { new Vector2(90f, -94f), new Vector2(68f, -88f), new Vector2(95f, -66f) };
        // Only places to hang story notes on when VillageOnly: none of these are built there.
        public static readonly Vector2 Lighthouse = VillageOnly ? new Vector2(3f, 58f) : new Vector2(-104f, 102f);
        public static readonly Vector2 Windmill = VillageOnly ? new Vector2(10f, 44f) : new Vector2(-28f, -58f);
        public static readonly Vector2 Bridge = VillageOnly ? new Vector2(36f, 24f) : new Vector2(117f, 56f);

        public static readonly Vector2[] River =
        {
            new Vector2(88f, 62f), new Vector2(104f, 54f), new Vector2(122f, 57f), new Vector2(140f, 50f), new Vector2(162f, 52f), new Vector2(200f, 46f),
        };

        public static readonly Vector2[][] Paths = VillageOnly ? new[]
        {
            new[] { new Vector2(-4f, 3f), new Vector2(-13f, 11f), new Vector2(-17f, 14f) },                                              // the pond
            new[] { new Vector2(4f, -9f), new Vector2(14f, -13f), new Vector2(24f, -8f), new Vector2(28.5f, 0f) },                       // the lagoon
            new[] { new Vector2(0f, 5f), new Vector2(0f, 18f), new Vector2(1f, 32f), new Vector2(3f, 44f), new Vector2(2f, 56f) },       // over the hill to the north shore
            new[] { new Vector2(-13f, 11f), new Vector2(-21f, 7.5f), new Vector2(-31f, 6f), new Vector2(-40f, 8f) },                     // the west rocks
        } : new[]
        {
            new[] { new Vector2(0f, -118f), new Vector2(-6f, -102f), new Vector2(-17f, -80f), new Vector2(-28f, -60f), new Vector2(-42f, -36f), new Vector2(-55f, -27f) },
            new[] { new Vector2(4f, -118f), new Vector2(24f, -110f), new Vector2(47f, -99f), new Vector2(60f, -88f) },
            new[] { new Vector2(-28f, -60f), new Vector2(-37f, -24f), new Vector2(-46f, 10f), new Vector2(-52f, 36f), new Vector2(-46f, 58f), new Vector2(-30f, 66f), new Vector2(-14f, 63f) },
            new[] { new Vector2(-52f, 36f), new Vector2(-68f, 62f), new Vector2(-84f, 82f), new Vector2(-98f, 96f) },
            new[] { new Vector2(-28f, -60f), new Vector2(0f, -37f), new Vector2(30f, -7f), new Vector2(58f, 22f), new Vector2(92f, 40f), new Vector2(117f, 46f) },
            new[] { new Vector2(117f, 66f), new Vector2(112f, 80f), new Vector2(104f, 92f) },
        };

        // ------------------------------------------------------------------ Misty Falls
        // The crater lake spills east through a notch, drops off a cliff into a plunge pool cut into a
        // gorge, runs along a rocky spur and drops again into the river pool. Distances are along +X from Mountain.
        public const float Lip1 = 27f, Lip2 = 66f;
        public const float FallsPoolLevel = 16f, FallsPoolRadius = 7f, FallsPoolX = 35f;
        public static Vector2 FallsPool => Mountain + new Vector2(FallsPoolX, 0f);
        public static Vector3 WaterfallLip => new Vector3(Mountain.x + Lip1, LakeLevel, Mountain.y);

        /// Water surface along the falls axis (mx = distance east of the mountain centre).
        public static float FallsWater(float mx)
        {
            if (mx < Lip1) return LakeLevel;
            if (mx < FallsPoolX + 6f) return FallsPoolLevel;
            return Mathf.Lerp(FallsPoolLevel - 0.1f, FallsPoolLevel - 1.4f, Mathf.Clamp01((mx - FallsPoolX - 6f) / (Lip2 - FallsPoolX - 6f)));
        }

        /// The falls' own landform: stream bed, banks, plunge-pool bowl and the spur's steep shoulders.
        static float FallsTerrain(float mx, float ay)
        {
            float w = Mathf.Lerp(LakeLevel, FallsWater(Mathf.Max(mx, Lip1 + 0.01f)), S(Lip1, Lip1 + 1.6f, mx));
            bool notch = mx < Lip1 + 0.8f;
            float bankTop = w + (notch ? 1.4f : 2.8f);
            float h = Mathf.Lerp(w - (notch ? 1.8f : 0.75f), bankTop, S(2.2f, 5f, ay));
            float pr = Mathf.Sqrt((mx - FallsPoolX) * (mx - FallsPoolX) + ay * ay);
            if (pr < FallsPoolRadius + 2.5f && mx > Lip1 + 1.2f)
            {
                float bowl = pr < FallsPoolRadius
                    ? FallsPoolLevel - 0.4f - 1.8f * (1f - (pr / FallsPoolRadius) * (pr / FallsPoolRadius))
                    : Mathf.Lerp(FallsPoolLevel - 0.4f, bankTop, S(FallsPoolRadius, FallsPoolRadius + 2.5f, pr));
                h = Mathf.Min(h, bowl);
            }
            if (ay > 9f) h = bankTop - (ay - 9f) * 1.7f;
            return h;
        }

        public static bool InFallsCorridor(float x, float z, float halfWidth = 9.5f)
        {
            if (VillageOnly) return false;
            float mx = x - Mountain.x, ay = Mathf.Abs(z - Mountain.y);
            return mx > LakeRadius && mx < Lip2 + 1.5f && ay < halfWidth;
        }

        // ------------------------------------------------------------------ noise

        static float N(float x, float z) => Mathf.PerlinNoise(x + 37.13f, z + 91.71f);

        public static float Fbm(float x, float z)
        {
            float s = 0f, a = 0.5f, f = 1f;
            for (int i = 0; i < 4; i++) { s += a * N(x * f, z * f); a *= 0.5f; f *= 2.03f; }
            return s / 0.9375f;
        }

        static float S(float e0, float e1, float x)
        {
            float t = Mathf.Clamp01((x - e0) / (e1 - e0));
            return t * t * (3f - 2f * t);
        }

        public static float DistToPolyline(Vector2 p, Vector2[] line, out float along01)
        {
            float best = float.MaxValue, total = 0f, bestAlong = 0f, acc = 0f;
            for (int i = 0; i < line.Length - 1; i++) total += Vector2.Distance(line[i], line[i + 1]);
            for (int i = 0; i < line.Length - 1; i++)
            {
                Vector2 a = line[i], b = line[i + 1], ab = b - a;
                float len = ab.magnitude;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / (len * len));
                float d = Vector2.Distance(p, a + ab * t);
                if (d < best) { best = d; bestAlong = (acc + t * len) / total; }
                acc += len;
            }
            along01 = bestAlong;
            return best;
        }

        // ------------------------------------------------------------------ shape

        /// Distance inland from the coastline (negative out at sea).
        public static float Inland(float x, float z)
        {
            if (VillageOnly)
            {
                var isle = Isles.At(x, z);
                if (isle.index > 0) return IsleInland(isle, isle.Local(x, z));
                x -= Centre.x; z -= Centre.y;
                float t = Mathf.Atan2(z, x);
                return CoastRadius + 2.5f * Mathf.Sin(3f * t + 1f) + 1.5f * Mathf.Sin(5f * t + 2.3f)
                       + (N(Mathf.Cos(t) * 2.2f + 5f, Mathf.Sin(t) * 2.2f + 5f) - 0.5f) * 5f - Mathf.Sqrt(x * x + z * z);
            }
            float th = Mathf.Atan2(z, x);
            float coast = CoastRadius + 13f * Mathf.Sin(3f * th + 1f) + 8f * Mathf.Sin(5f * th + 2.3f)
                          + (N(Mathf.Cos(th) * 2.2f + 5f, Mathf.Sin(th) * 2.2f + 5f) - 0.5f) * 16f;
            return coast - Mathf.Sqrt(x * x + z * z);
        }

        // ------------------------------------------------------------------ roads
        // Each path is a graded road: a smoothed height profile along it (never steeper than
        // RoadGrade), flat across its width, blended into the land on both sides. So paths up the
        // peak and the headland are walkable even though raw slopes there are too steep to climb.

        public const float RoadHalfWidth = 2.4f, RoadBlend = 7f;
        const float RoadGrade = 0.445f;   // tan 24°
        static float[][] roadProfile;
        static float[] roadLength;
        static Rect[] roadBounds;

        static void BuildRoads()
        {
            roadProfile = new float[Paths.Length][];
            roadLength = new float[Paths.Length];
            roadBounds = new Rect[Paths.Length];
            for (int k = 0; k < Paths.Length; k++)
            {
                var path = Paths[k];
                float total = 0f;
                for (int i = 0; i < path.Length - 1; i++) total += Vector2.Distance(path[i], path[i + 1]);
                roadLength[k] = total;
                int n = Mathf.CeilToInt(total) + 1;
                var raw = new float[n];
                for (int i = 0; i < n; i++)
                {
                    var c = PointAlong(path, Mathf.Min(i, total));
                    raw[i] = BaseHeight(c.x, c.y);
                }
                // smooth, then limit the grade both ways
                var h = new float[n];
                for (int i = 0; i < n; i++)
                {
                    float sum = 0f; int cnt = 0;
                    for (int j = Mathf.Max(0, i - 5); j <= Mathf.Min(n - 1, i + 5); j++) { sum += raw[j]; cnt++; }
                    h[i] = sum / cnt;
                }
                // a road that branches off an earlier one starts (or ends) at that road's height
                float pinStart = float.NaN, pinEnd = float.NaN;
                for (int j = 0; j < k; j++)
                {
                    float dj = DistToPolyline(path[0], Paths[j], out float aj);
                    if (dj < 1.5f) pinStart = RoadHeightOf(roadProfile[j], aj * roadLength[j]);
                    dj = DistToPolyline(path[path.Length - 1], Paths[j], out aj);
                    if (dj < 1.5f) pinEnd = RoadHeightOf(roadProfile[j], aj * roadLength[j]);
                }
                for (int pass = 0; pass < 3; pass++)
                {
                    if (!float.IsNaN(pinStart)) h[0] = pinStart;
                    if (!float.IsNaN(pinEnd)) h[n - 1] = pinEnd;
                    for (int i = 1; i < n; i++) h[i] = Mathf.Clamp(h[i], h[i - 1] - RoadGrade, h[i - 1] + RoadGrade);
                    for (int i = n - 2; i >= 0; i--) h[i] = Mathf.Clamp(h[i], h[i + 1] - RoadGrade, h[i + 1] + RoadGrade);
                }
                roadProfile[k] = h;
                float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
                foreach (var q in path) { minX = Mathf.Min(minX, q.x); minY = Mathf.Min(minY, q.y); maxX = Mathf.Max(maxX, q.x); maxY = Mathf.Max(maxY, q.y); }
                roadBounds[k] = Rect.MinMaxRect(minX - RoadBlend - 1f, minY - RoadBlend - 1f, maxX + RoadBlend + 1f, maxY + RoadBlend + 1f);
            }
        }

        public static Vector2 PointAlong(Vector2[] path, float dist)
        {
            for (int i = 0; i < path.Length - 1; i++)
            {
                float len = Vector2.Distance(path[i], path[i + 1]);
                if (dist <= len || i == path.Length - 2) return Vector2.Lerp(path[i], path[i + 1], Mathf.Clamp01(dist / len));
                dist -= len;
            }
            return path[path.Length - 1];
        }

        /// The graded road surface height under a point near path k, at distance `dist` along it.
        public static float RoadHeight(int k, float dist)
        {
            if (roadProfile == null) BuildRoads();
            return RoadHeightOf(roadProfile[k], dist);
        }

        static float RoadHeightOf(float[] h, float dist)
        {
            float f = Mathf.Clamp(dist, 0f, h.Length - 1);
            int i = Mathf.Min(Mathf.FloorToInt(f), h.Length - 2);
            return Mathf.Lerp(h[i], h[i + 1], f - i);
        }

        public static float RoadLength(int k) { if (roadProfile == null) BuildRoads(); return roadLength[k]; }

        public static float Height(float x, float z)
        {
            if (VillageOnly) { var isle = Isles.At(x, z); if (isle.index > 0) return IsleHeight(isle, x, z); }
            float b = BaseHeight(x, z);
            if (roadProfile == null) BuildRoads();
            var p = new Vector2(x, z);
            // where roads overlap (junctions) their heights are blended by closeness, so no seams
            float wSum = 0f, hSum = 0f, wMax = 0f;
            for (int k = 0; k < Paths.Length; k++)
            {
                if (!roadBounds[k].Contains(p)) continue;
                float d = DistToPolyline(p, Paths[k], out float along);
                if (d >= RoadBlend) continue;
                float wk = S(RoadBlend, RoadHalfWidth, d);
                float rk = 1f / (0.25f + d * d);
                hSum += RoadHeight(k, along * roadLength[k]) * rk;
                wSum += rk;
                wMax = Mathf.Max(wMax, wk);
            }
            if (wSum <= 0f) return b;
            float roadH = hSum / wSum;
            // roads only shape dry land; shores, rivers and ponds keep their own banks
            float w = wMax * S(0.4f, 1.4f, Mathf.Min(b, roadH));
            return Mathf.Lerp(b, roadH, w);
        }

        /// The small island: a flat square by the harbor, a low hill to the north, a pond and a lagoon.
        static float SmallHeight(float x, float z)
        {
            var p = new Vector2(x, z);
            float d = Inland(x, z);
            float h;
            if (d < 0f)
            {
                h = -0.9f + Mathf.Max(d, -25f) * 0.15f - Mathf.Max(0f, -d - 25f) * 0.6f + (N(x * 0.05f, z * 0.05f) - 0.5f) * 1.2f * S(-4f, -20f, d);
                if (WestSide(p)) h += Mathf.Max(d, -14f) * 0.45f * S(0.65f, 1.1f, -(x - Centre.x) / Mathf.Max(1f, Mathf.Abs(z - Centre.y)));   // the deep water
            }
            else
                h = -0.9f + 1.7f * S(0f, 8f, d) + S(5f, 28f, d) * (0.8f + Fbm(x * 0.03f, z * 0.03f) * 2f)
                    + (Fbm(x * 0.08f, z * 0.08f) - 0.5f) * 0.5f * Mathf.Clamp01(d / 8f);
            h += 3f * S(17f, 3f, Vector2.Distance(p, new Vector2(8f, 42f))) * S(2f, 12f, d);    // the lookout hill

            h = Mathf.Lerp(h, 1.8f + (Fbm(x * 0.1f, z * 0.1f) - 0.5f) * 0.25f, S(31f, 21f, p.magnitude) * S(-2f, 6f, d));   // the village

            float ld = Vector2.Distance(p, Lagoon);
            if (ld < LagoonRadius + 5f)
            {
                h = Mathf.Lerp(Mathf.Min(h, -1.5f + Mathf.Pow(ld / LagoonRadius, 4f) * 2.6f), h, S(LagoonRadius - 4f, LagoonRadius + 5f, ld));
                foreach (var isl in LagoonIslets)
                {
                    float di = Vector2.Distance(p, isl);
                    if (di < 7f) h = Mathf.Max(h, 0.9f - (di / 4.5f) * (di / 4.5f) * 1.5f);
                }
            }
            return h;
        }

        // ------------------------------------------------------------------ the other islands

        static float IsleInland(Isle s, Vector2 l)
        {
            if (s.id == "city") return CityLand.Inland(l);
            float t = Mathf.Atan2(l.y, l.x), k = s.index * 3.7f;
            // calm on the dock side, wilder round the back
            float wild = 0.35f + 0.65f * S(-0.9f, 0.2f, Mathf.Sin(t));
            return s.radius + wild * (3.5f * Mathf.Sin(3f * t + 1f + k) + 2.5f * Mathf.Sin(5f * t + 2.3f * k)
                   + (N(Mathf.Cos(t) * 2.2f + k * 5f, Mathf.Sin(t) * 2.2f + k * 5f) - 0.5f) * 7f) - l.magnitude;
        }

        /// The dry sand pit on the sand island, in its local frame (the Dune Worm lives under it).
        public static readonly Vector2 SandPit = new Vector2(-18f, 30f);

        /// The oasis pool on the sand island, seen from its village.
        public static readonly Vector2 Oasis = new Vector2(0f, 17.6f);

        static float IsleHeight(Isle s, float x, float z)
        {
            var l = s.Local(x, z);
            float d = IsleInland(s, l), ox = s.index * 211f;
            float wx = l.x + ox, wz = l.y + ox;
            float far = l.magnitude - s.Wider; if (s.sunk && far > 62f) return Mathf.Lerp(-3.2f, 1.6f + Fbm(wx * 0.035f, wz * 0.035f) * 4.2f + 5f * S(84f, 126f, far), S(65f, 80f, far));   // the sea floor outside
            if (d < 0f) { float bed = -0.9f + Mathf.Max(d, -25f) * 0.15f - Mathf.Max(0f, -d - 25f) * 0.6f + (N(wx * 0.05f, wz * 0.05f) - 0.5f) * 1.2f * S(-4f, -20f, d); return s.id == "volt" ? VoltLand.Dig(l, bed) : bed; }
            float h = -0.9f + 1.8f * S(0f, 8f, d) + S(5f, 28f, d) * (0.9f + Fbm(wx * 0.03f, wz * 0.03f) * 2.2f)
                + (Fbm(wx * 0.08f, wz * 0.08f) - 0.5f) * 0.6f * Mathf.Clamp01(d / 8f);
            if (s.id == "city") return CityLand.Height(s, l, d, h);
            if (s.id == "volt") return VoltLand.Height(s, l, d, h);
            if (s.climate == Climate.Sand)
            {
                // rolling dunes; on the big island a dry sand pit inland, on the library islet one round hill
                h += (Fbm(wx * 0.045f + 3f, wz * 0.045f) - 0.4f) * 4.5f * S(4f, 18f, d);
                if (s.radius > 40f)
                {
                    float pit = Vector2.Distance(l, SandPit);
                    h = Mathf.Lerp(h, 0.4f + pit * 0.06f, S(17f, 7f, pit) * S(3f, 10f, d));   // the sand pit: a wide bowl
                    h += 3.5f * S(13f, 18f, pit) * S(9f, 13f, pit) * S(3f, 12f, d);             // with a lip of dunes round it
                }
                else h += 7f * S(18f, 2f, Vector2.Distance(l, new Vector2(0f, 6f))) * S(2f, 10f, d);
            }
            else if (s.climate == Climate.Jungle)
            {
                h += 6.5f * S(23f, 5f, Vector2.Distance(l, new Vector2(0f, 25f))) * S(3f, 15f, d);      // the temple hill
                h += 2.4f * S(13f, 3f, Vector2.Distance(l, new Vector2(-31f, 6f))) * S(2f, 10f, d);
            }
            else if (s.sunk)
            {
                h += 5f * S(22f, 5f, Vector2.Distance(l, new Vector2(-2f, 28f))) * S(3f, 15f, d);
                h += 2.6f * S(13f, 3f, Vector2.Distance(l, new Vector2(-30f, 14f))) * S(2f, 10f, d);
            }
            else if (s.climate == Climate.Bubble)
            {
                h += 6.5f * S(24f, 5f, Vector2.Distance(l, new Vector2(4f, 25f))) * S(3f, 15f, d);      // the horn's hill, round as a bun
                h += 2.8f * S(13f, 3f, Vector2.Distance(l, new Vector2(-30f, 9f))) * S(2f, 10f, d);
                h += 2.2f * S(11f, 3f, Vector2.Distance(l, new Vector2(30f, 12f))) * S(2f, 10f, d);
            }
            else
            {
                h += 10f * S(26f, 3f, Vector2.Distance(l, new Vector2(8f, 23f))) * S(3f, 15f, d);       // the white hill
                h += 3f * S(14f, 3f, Vector2.Distance(l, new Vector2(-24f, 18f))) * S(2f, 10f, d);
            }
            h = Mathf.Lerp(h, 1.9f + (Fbm(wx * 0.1f, wz * 0.1f) - 0.5f) * 0.2f, S(27f, 17f, Vector2.Distance(l, s.village)) * S(-2f, 7f, d));
            // the oasis pool lies on flat ground
            return s.id == "sand" ? Mathf.Lerp(h, 1.9f, S(13f, 6f, Vector2.Distance(l, s.village + Oasis))) : h;
        }

        static float IslePath(Isle s, float x, float z)
        {
            var l = s.Local(x, z); float best = float.MaxValue;
            foreach (var path in s.paths) best = Mathf.Min(best, DistToPolyline(l, path, out _));
            return best;
        }

        static bool WestSide(Vector2 p) { var d = p - Centre; return d.x < -Mathf.Abs(d.y) * 0.65f; }

        static float BaseHeight(float x, float z)
        {
            if (VillageOnly) return SmallHeight(x, z);
            var p = new Vector2(x, z);
            float d = Inland(x, z);
            float h;
            if (d < 0f) h = -0.9f + Mathf.Max(d, -100f) * 0.22f - Mathf.Max(0f, -d - 35f) * 0.25f + (N(x * 0.05f, z * 0.05f) - 0.5f) * 1.5f * S(-4f, -20f, d);
            else
            {
                h = -0.9f + 1.6f * S(0f, 14f, d)
                    + S(8f, 50f, d) * (2.5f + Fbm(x * 0.016f, z * 0.016f) * 6f)
                    + (Fbm(x * 0.08f, z * 0.08f) - 0.5f) * 0.7f * Mathf.Clamp01(d / 10f);
            }

            // Windmill hill.
            float wd = Vector2.Distance(p, Windmill);
            h += 4f * S(32f, 0f, wd) * S(0f, 15f, d);

            // Misty Peak: a plateau, gentle on the west (walkable), a cliff on the east (waterfall).
            Vector2 m = p - Mountain;
            float sx = m.x > 0f ? 1.4f : 0.8f;
            float md = Mathf.Sqrt(m.x * sx * m.x * sx + m.y * m.y);
            float mount = MountH * S(86f, 38f, md) + (Fbm(x * 0.05f, z * 0.05f) - 0.5f) * 4f * S(90f, 60f, md) * S(30f, 42f, md);
            // Terraces: stepped rocky cliff bands with grassy ledges on the north and east faces
            // (the west stays a gentle walk up to the lake).
            float tw = S(-22f, 6f, m.x + m.y * 0.35f) * S(3f, 10f, mount) * 0.9f;
            if (tw > 0f)
            {
                const float step = 7f;
                float tt = (mount - MountH) / step + (Fbm(x * 0.03f + 7f, z * 0.03f) - 0.5f) * 0.5f;
                float fl = Mathf.Floor(tt), fr = tt - fl;
                float terr = MountH + (fl + S(0.58f, 0.9f, fr)) * step - (Fbm(x * 0.03f + 7f, z * 0.03f) - 0.5f) * 0.5f * step;
                mount = Mathf.Lerp(mount, Mathf.Min(terr, MountH), tw);
            }
            h = Mathf.Max(h, mount - 1f + Mathf.Min(0f, h) * (1f - S(0f, 20f, mount)));

            // Crater lake on top.
            float cr = m.magnitude;
            if (cr < 32f)
            {
                float rr = LakeRadius + 3f;
                float crater = cr < rr ? LakeLevel - 0.5f - 3.5f * (1f - (cr / rr) * (cr / rr)) : LakeLevel - 0.5f + (cr - rr) * 0.9f;
                h = Mathf.Min(h, crater);
            }
            // Whispering River: a sea-level channel from the waterfall pool to the east coast.
            float rd = DistToPolyline(p, River, out float along);
            float w = Mathf.Lerp(6.5f, 13f, along);
            // Banks steepen away from the water so the valley never carves the peak.
            float river = rd < w ? -1.7f + 2.5f * (rd / w) * (rd / w) : 0.8f + (rd - w) * 0.7f + Mathf.Max(0f, rd - w - 18f) * 2.5f;
            h = Mathf.Min(h, river);
            float pool = Vector2.Distance(p, River[0]);
            h = Mathf.Min(h, pool < 13f ? -2.2f + (pool / 13f) * (pool / 13f) * 3f : 0.8f + (pool - 13f) * 0.9f + Mathf.Max(0f, pool - 31f) * 2.5f);

            // Misty Falls: notch, upper cliff, plunge pool in a gorge, stream along a spur, lower cliff.
            float fay = Mathf.Abs(m.y);
            if (m.x > 16f && m.x < Lip2 + 2f && fay < 32f)
            {
                float fh = FallsTerrain(m.x, fay);
                float on = S(16f, 20f, m.x) * (1f - S(Lip2, Lip2 + 1.5f, m.x));
                float inW = 1f - S(8f, 10f, fay);
                if (m.x < Lip1) h = Mathf.Lerp(h, Mathf.Min(h, fh), on * inW);
                else h = Mathf.Lerp(h, Mathf.Lerp(Mathf.Max(h, fh), fh, inW), on);
            }


            // Willow Pond: raised freshwater pond with a soft rim.
            float pd = Vector2.Distance(p, Pond);
            if (pd < PondRadius) h = PondLevel + 0.4f - 3.2f * (1f - (pd / PondRadius) * (pd / PondRadius));
            else if (pd < PondRadius + 16f)
            {
                float rim = PondLevel + 0.4f + (pd - PondRadius) * 0.22f;
                float floor = PondLevel + 0.4f - S(PondRadius + 4f, PondRadius + 14f, pd) * 12f;
                h = Mathf.Max(Mathf.Lerp(rim, h, S(PondRadius, PondRadius + 16f, pd)), floor);
            }

            // Coral Lagoon: a wide shallow basin open to the sea, with sandy islets.
            float ld = Vector2.Distance(p, Lagoon);
            if (ld < LagoonRadius + 6f)
            {
                float lag = -1.3f + Mathf.Pow(ld / LagoonRadius, 4f) * 3.5f;
                h = Mathf.Lerp(Mathf.Min(h, lag), h, S(LagoonRadius - 6f, LagoonRadius + 6f, ld));
                foreach (var isl in LagoonIslets)
                {
                    float di = Vector2.Distance(p, isl);
                    if (di < 9f) h = Mathf.Max(h, 0.9f - (di / 7f) * (di / 7f) * 1.6f);
                }
            }

            // Lantern Village: a flat plaza by the harbor.
            float vd = Vector2.Distance(p, Village);
            h = Mathf.Lerp(h, 1.8f + (Fbm(x * 0.1f, z * 0.1f) - 0.5f) * 0.3f, S(36f, 20f, vd) * S(-3f, 8f, d));

            // Lighthouse Point: a grassy headland with cliffs down to deep water.
            float hd = Vector2.Distance(p, Lighthouse);
            float plateau = 15f * S(30f, 18f, hd);
            h = Mathf.Max(h, plateau - 0.5f + (Fbm(x * 0.1f, z * 0.1f) - 0.5f) * 0.8f * S(0f, 8f, plateau) + Mathf.Min(0f, h) * (1f - S(0f, 8f, plateau)));

            return h;
        }

        public static float SlopeNormalY(float x, float z)
        {
            const float e = 0.75f;
            float dx = (Height(x + e, z) - Height(x - e, z)) / (2f * e);
            float dz = (Height(x, z + e) - Height(x, z - e)) / (2f * e);
            return 1f / Mathf.Sqrt(1f + dx * dx + dz * dz);
        }

        public static float PathDistance(float x, float z)
        {
            var p = new Vector2(x, z);
            if (VillageOnly) { var isle = Isles.At(x, z); if (isle.index > 0) return IslePath(isle, x, z); }
            float best = float.MaxValue;
            foreach (var path in Paths) best = Mathf.Min(best, DistToPolyline(p, path, out _));
            return best;
        }

        public static Ground GroundAt(float x, float z, float h, float ny)
        {
            if (!VillageOnly)
            {
                // Cliff faces under both falls stay rock all the way down, even below the water line.
                float fmx = x - Mountain.x, fay2 = Mathf.Abs(z - Mountain.y);
                bool nearCliff = (Mathf.Abs(fmx - Lip1 - 0.8f) < 2.6f || Mathf.Abs(fmx - Lip2 - 0.8f) < 2.6f) && fay2 < 12f;
                if (nearCliff && h > -3f) return Ground.Rock;
            }
            if (h < -0.05f) return Ground.Seabed;
            if (ny < 0.72f && h > 0.3f) return Ground.Rock;
            if (InFallsCorridor(x, z, 3.3f) && h > 1.5f) return Ground.Rock;   // stream bed
            if (h < 0.55f) return Ground.Sand;
            if (VillageOnly)
            {
                var isle = Isles.At(x, z);
                if (isle.index > 0)
                {
                    if (isle.sunk && Isles.Away(isle, x, z) - isle.Wider > 60f) return Ground.Sand;
                    if (isle.id == "city") return Ground.Path;
                    if (IslePath(isle, x, z) < 1.7f || Vector2.Distance(isle.Local(x, z), isle.village) < 8.5f) return Ground.Path;
                    if (isle.climate == Climate.Sand) return Vector2.Distance(isle.Local(x, z), isle.village) < 15f ? Ground.Grass : Ground.Sand;
                    return isle.climate == Climate.Snow ? Ground.Snow : Ground.Grass;
                }
                if (PathDistance(x, z) < RoadHalfWidth - 0.3f || Vector2.Distance(new Vector2(x, z), Village) < 15f) return Ground.Path;
                return Ground.Grass;
            }
            float pd = Vector2.Distance(new Vector2(x, z), Pond);
            if (pd < PondRadius + (VillageOnly ? 0.7f : 2.5f) && h < PondLevel + 0.6f) return Ground.Sand;
            float cr = Vector2.Distance(new Vector2(x, z), Mountain);
            if (cr < LakeRadius + 5f && h < LakeLevel + 0.6f) return Ground.Sand;
            if (PathDistance(x, z) < RoadHalfWidth - 0.3f) return Ground.Path;
            if (Vector2.Distance(new Vector2(x, z), Village) < 15f) return Ground.Path;
            return Ground.Grass;
        }

        public static readonly Color PathColor = new Color(0.89f, 0.75f, 0.53f);

        public static Color ColorAt(float x, float z, float h, float ny)
        {
            var g = GroundAt(x, z, h, ny);
            Color c;
            if (VillageOnly) { var isle = Isles.At(x, z); if (isle.index > 0) return IsleColor(isle, g, x, z, h); }
            switch (g)
            {
                case Ground.Seabed: c = Color.Lerp(Palette.Seabed, Palette.WaterShallow, Mathf.Clamp01(-h * 0.2f)); break;
                case Ground.Sand: c = Palette.Sand; break;
                case Ground.Path: c = PathColor; break;
                case Ground.Rock: c = Color.Lerp(Palette.Rock, Palette.RockDark, Fbm(x * 0.1f, z * 0.1f) * 0.6f); break;
                default:
                    float n = Fbm(x * 0.03f + 11f, z * 0.03f);
                    c = Color.Lerp(Palette.GrassDark, Palette.Grass, S(0.3f, 0.55f, n));
                    c = Color.Lerp(c, Palette.GrassLight, S(0.62f, 0.8f, n));
                    if (h > 20f) c = Color.Lerp(c, Palette.Moss, 0.5f);
                    c = Color.Lerp(Palette.Sand, c, S(0.55f, 0.95f, h));
                    break;
            }
            return c;
        }

        static Color Hex(float r, float g, float b) => new Color(r / 255f, g / 255f, b / 255f);
        static readonly Color JungleDark = Hex(46, 110, 62), JungleMid = Hex(70, 146, 72), JungleLight = Hex(118, 178, 78), JunglePath = Hex(196, 148, 98), JungleSand = Hex(250, 222, 160),
            DuneDark = Hex(226, 168, 96), DuneMid = Hex(240, 196, 120), DuneLight = Hex(252, 224, 162), DunePath = Hex(206, 150, 98), DuneRock = Hex(196, 120, 82), DuneOasis = Hex(170, 176, 88),
            SnowWhite = Hex(240, 246, 255), SnowBlue = Hex(200, 220, 244), SnowPath = Hex(214, 208, 220), SnowShore = Hex(176, 192, 214), IceRock = Hex(128, 140, 172);

        static readonly Color DeepSand = Hex(236, 214, 176), DeepBlue = Hex(92, 122, 170), DeepViolet = Hex(134, 112, 176), DeepMoss = Hex(48, 128, 116), DeepTeal = Hex(84, 172, 146), DeepPath = Hex(248, 230, 206);
        static readonly Color FoamMint = Hex(122, 206, 168), FoamDeep = Hex(84, 182, 160), FoamLilac = Hex(186, 160, 226), FoamSand = Hex(244, 200, 204), FoamPath = Hex(236, 204, 176), FoamRock = Hex(168, 140, 206);
        static Color IsleColor(Isle s, Ground g, float x, float z, float h)
        {
            bool snow = s.climate == Climate.Snow;
            float n = Fbm(x * 0.04f + 11f, z * 0.04f);
            if (s.id == "volt") return VoltLand.Paint(s, g, x, z, h, n);
            if (s.climate == Climate.Sand)
            {
                switch (g)
                {
                    case Ground.Seabed: return Color.Lerp(DuneLight, Palette.WaterShallow, Mathf.Clamp01(-h * 0.25f));
                    case Ground.Path: return DunePath;
                    case Ground.Rock: return Color.Lerp(DuneRock, DuneDark, 0.3f * n);
                    case Ground.Grass: return Color.Lerp(DuneOasis, DuneLight, S(0.5f, 0.85f, n) * 0.5f);   // the oasis: dry, yellowing grass
                    default: return Color.Lerp(Color.Lerp(DuneDark, DuneMid, S(0.3f, 0.6f, n)), DuneLight, S(0.62f, 0.85f, n));
                }
            }
            if (s.sunk)
            {
                if (s.id == "city" && CityLand.Paint(s, g, x, z, h, n) is Color street) return street;
                float out_ = S(60f, 76f, Isles.Away(s, x, z) - s.Wider);
                switch (g)
                {
                    case Ground.Seabed: return Color.Lerp(DeepSand, DeepBlue, 0.25f + 0.4f * out_);
                    case Ground.Sand: return Color.Lerp(DeepSand, Color.Lerp(DeepBlue, DeepViolet, S(0.4f, 0.65f, n)), out_);
                    case Ground.Path: return DeepPath;
                    case Ground.Rock: return Color.Lerp(DeepViolet, DeepBlue, n);
                    default: return Color.Lerp(DeepSand, Color.Lerp(Color.Lerp(DeepMoss, DeepTeal, S(0.3f, 0.52f, n)), DeepViolet, S(0.62f, 0.8f, n) * 0.6f), S(0.55f, 0.95f, h));
                }
            }
            if (s.climate == Climate.Bubble)
            {
                switch (g)
                {
                    case Ground.Seabed: return Color.Lerp(FoamSand, Palette.WaterShallow, Mathf.Clamp01(-h * 0.22f));
                    case Ground.Sand: return FoamSand;
                    case Ground.Path: return FoamPath;
                    case Ground.Rock: return Color.Lerp(FoamRock, FoamLilac, 0.4f * n);
                    default:
                        var f = Color.Lerp(Color.Lerp(FoamDeep, FoamMint, S(0.3f, 0.5f, n)), FoamLilac, S(0.6f, 0.78f, n) * 0.85f);
                        return Color.Lerp(FoamSand, f, S(0.55f, 0.95f, h));
                }
            }
            switch (g)
            {
                case Ground.Seabed: return Color.Lerp(snow ? SnowShore : Palette.Seabed, Palette.WaterShallow, Mathf.Clamp01(-h * 0.2f));
                case Ground.Sand: return snow ? Color.Lerp(SnowShore, SnowBlue, S(0.1f, 0.5f, h)) : JungleSand;
                case Ground.Path: return snow ? SnowPath : JunglePath;
                case Ground.Rock: return snow ? IceRock : Color.Lerp(Palette.RockDark, JungleDark, 0.35f + 0.3f * n);
                case Ground.Snow: return Color.Lerp(SnowBlue, SnowWhite, S(0.35f, 0.6f, n));
                default:
                    var c = Color.Lerp(Color.Lerp(JungleDark, JungleMid, S(0.3f, 0.55f, n)), JungleLight, S(0.62f, 0.85f, n));
                    return Color.Lerp(JungleSand, c, S(0.55f, 0.95f, h));
            }
        }

        // ------------------------------------------------------------------ water and places

        /// Is there water at this spot? Returns its zone and surface height.
        public static WaterZone WaterAt(float x, float z, out float level)
        {
            var p = new Vector2(x, z);
            float h = Height(x, z);
            if (!VillageOnly && Vector2.Distance(p, Mountain) < LakeRadius + 4.5f)
            {
                level = LakeLevel;
                return h < LakeLevel - 0.08f ? WaterZone.Lake : WaterZone.None;
            }
            if (!VillageOnly && Vector2.Distance(p, Pond) < PondRadius + 1.5f)
            {
                level = PondLevel;
                return h < PondLevel - 0.08f ? WaterZone.Pond : WaterZone.None;
            }
            if (InFallsCorridor(x, z) && h > 5f)
            {
                level = FallsWater(x - Mountain.x);
                return h < level - 0.08f ? WaterZone.River : WaterZone.None;
            }
            level = 0f;
            if (h >= -0.08f) return WaterZone.None;
            return SeaZone(p);
        }

        static WaterZone SeaZone(Vector2 p)
        {
            if (VillageOnly) return Isles.WaterOf(p.x, p.y);     // one water round each island
            float rd = DistToPolyline(p, River, out _);
            if (rd < 20f && p.x < River[River.Length - 1].x - 25f) return WaterZone.River;
            if (Vector2.Distance(p, Lagoon) < LagoonRadius + 10f) return WaterZone.Lagoon;
            if (Vector2.Distance(p, Village) < 58f) return WaterZone.Harbor;
            if (Vector2.Distance(p, Lighthouse) < 75f) return WaterZone.Deeps;
            return WaterZone.OpenSea;
        }

        public static string ZoneName(WaterZone z)
        {
            switch (z)
            {
                case WaterZone.Harbor: return "Lantern Harbor";
                case WaterZone.Lagoon: return "Coral Lagoon";
                case WaterZone.Pond: return "Willow Pond";
                case WaterZone.River: return "Whispering River";
                case WaterZone.Lake: return "Misty Lake";
                case WaterZone.Deeps: return VillageOnly ? "Western Deeps" : "Lighthouse Deeps";
                case WaterZone.OpenSea: return "Open Sea";
                case WaterZone.Jungle: return "Parrot Sound";
                case WaterZone.Frost: return "Frost Sea";
                case WaterZone.Dune: return "the Dune Shallows";
                case WaterZone.Bubble: return "the Bubble Shallows";
                case WaterZone.Deep: return "the Moat";
                case WaterZone.City: return "the Locks";
                case WaterZone.Volt: return "the Humming Sea";
                default: return "";
            }
        }

        public static ZoneMask MaskOf(WaterZone z) => z == WaterZone.None ? ZoneMask.None : (ZoneMask)(1 << ((int)z - 1));

        /// Name and a one-line hint for the place you are standing.
        public static string PlaceAt(Vector3 pos, out string hint)
        {
            var p = new Vector2(pos.x, pos.z);
            float d = Inland(pos.x, pos.z);
            if (VillageOnly)
            {
                var isle = Isles.At(pos.x, pos.z);
                if (Isles.Storm(pos) > 0.3f) { hint = "It never clears out here."; return "The Stormy Seas"; }
                if (Isles.NearFire(pos)) { hint = "The water is warm here. Something glows in it."; return "The Smoking Rocks"; }
                if (Isles.Away(isle, pos.x, pos.z) > isle.radius + 48f) { hint = "The sea goes on."; return "The Open Sea"; }
                if (isle.index > 0) { hint = isle.hint; return isle.name; }
                if (Vector2.Distance(p, Pond) < 13f) { hint = "Beans, mostly. Ask before you pick."; return "Fen's Garden"; }
                if (p.y > 29f && d > 0f && p.y < 54f) { hint = "You can see the whole village from up here."; return "Lookout Hill"; }
                hint = "Home harbor. Perch and minnows love the dock.";
                return "Lantern Village";
            }
            if (Vector2.Distance(p, Village) < 40f) { hint = "Home harbor. Perch and minnows love the dock."; return "Lantern Village"; }
            if (Vector2.Distance(p, Lagoon) < 46f) { hint = "Warm shallows. Bright fish by day, glowing ones at night."; return "Coral Lagoon"; }
            if (Vector2.Distance(p, Pond) < 32f) { hint = "Koi drift here on sunny days. Frogs sing in the rain."; return "Willow Pond"; }
            if (Vector2.Distance(p, Lighthouse) < 40f) { hint = "The deep water below hides strange night fish."; return "Lighthouse Point"; }
            if (Vector2.Distance(p, Mountain) < 34f && pos.y > LakeLevel - 8f) { hint = "Cold, clear water. Something pale swims in the fog."; return "Misty Lake"; }
            if (InFallsCorridor(pos.x, pos.z, 18f) || Vector2.Distance(p, River[0]) < 18f) { hint = "Two waterfalls tumble off the peak. Trout leap in the spray."; return "Misty Falls"; }
            if (DistToPolyline(p, River, out _) < 20f) { hint = "Trout and salmon run with the current at dawn."; return "Whispering River"; }
            var m = p - Mountain;
            if (Mathf.Sqrt(m.x * (m.x > 0 ? 1.4f : 0.8f) * m.x * (m.x > 0 ? 1.4f : 0.8f) + m.y * m.y) < 86f && pos.y > 10f) { hint = "A long climb to the crater lake. Follow the path west."; return "Misty Peak"; }
            if (Vector2.Distance(p, Windmill) < 36f) { hint = "The heart of the island. Paths lead everywhere."; return "Windmill Meadow"; }
            if (d < 12f) { hint = "Cast into the open sea. Storms bring the big ones."; return "Sandy Shore"; }
            hint = "Butterflies by day, fireflies by night.";
            return "Sunny Woods";
        }

        /// Spawn: at the land end of the village dock, looking out to sea.
        public static Vector3 SpawnPoint => new Vector3(Village.x + 3f, 2.2f, Village.y - 8f);
    }
}
