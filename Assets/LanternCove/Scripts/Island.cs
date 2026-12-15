using System;
using UnityEngine;

namespace LanternCove
{
    /// Where a cast lands. Fish are tied to these.
    public enum WaterZone { None, Harbor, Lagoon, Pond, River, Lake, Deeps, OpenSea }

    [Flags]
    public enum ZoneMask
    {
        None = 0, Harbor = 1, Lagoon = 2, Pond = 4, River = 8, Lake = 16, Deeps = 32, OpenSea = 64,
        Sea = Harbor | Lagoon | Deeps | OpenSea,
        Any = 127,
    }

    public enum Ground { Seabed, Sand, Grass, Path, Rock }

    /// The one island, as pure functions shared by the editor builder (meshes, scatter) and gameplay
    /// (where water is, which zone a cast lands in, the name of the place you are standing).
    /// Sea level is y = 0. Everything is deterministic.
    public static class Island
    {
        public const float Extent = 215f;           // terrain mesh half-size
        public const float CoastRadius = 140f;      // average distance of the shoreline from the centre
        public const float MountH = 34f;            // plateau height of Misty Peak

        public static readonly Vector2 Village = new Vector2(0f, -124f);
        public static readonly Vector2 Mountain = new Vector2(10f, 62f);
        public const float LakeLevel = 30f, LakeRadius = 18f;
        public static readonly Vector2 Pond = new Vector2(-72f, -18f);
        public const float PondLevel = 5f, PondRadius = 15f;
        public static readonly Vector2 Lagoon = new Vector2(78f, -76f);
        public const float LagoonRadius = 34f;
        public static readonly Vector2[] LagoonIslets = { new Vector2(90f, -94f), new Vector2(68f, -88f), new Vector2(95f, -66f) };
        public static readonly Vector2 Lighthouse = new Vector2(-104f, 102f);
        public static readonly Vector2 Windmill = new Vector2(-28f, -58f);
        public static readonly Vector2 Bridge = new Vector2(117f, 56f);

        public static readonly Vector2[] River =
        {
            new Vector2(88f, 62f), new Vector2(104f, 54f), new Vector2(122f, 57f), new Vector2(140f, 50f), new Vector2(162f, 52f), new Vector2(200f, 46f),
        };

        public static readonly Vector2[][] Paths =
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

        static float BaseHeight(float x, float z)
        {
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
            float best = float.MaxValue;
            foreach (var path in Paths) best = Mathf.Min(best, DistToPolyline(p, path, out _));
            return best;
        }

        public static Ground GroundAt(float x, float z, float h, float ny)
        {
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
            float pd = Vector2.Distance(new Vector2(x, z), Pond);
            if (pd < PondRadius + 2.5f && h < PondLevel + 0.6f) return Ground.Sand;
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

        // ------------------------------------------------------------------ water and places

        /// Is there water at this spot? Returns its zone and surface height.
        public static WaterZone WaterAt(float x, float z, out float level)
        {
            var p = new Vector2(x, z);
            float h = Height(x, z);
            if (Vector2.Distance(p, Mountain) < LakeRadius + 4.5f)
            {
                level = LakeLevel;
                return h < LakeLevel - 0.08f ? WaterZone.Lake : WaterZone.None;
            }
            if (Vector2.Distance(p, Pond) < PondRadius + 1.5f)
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
                case WaterZone.Deeps: return "Lighthouse Deeps";
                case WaterZone.OpenSea: return "Open Sea";
                default: return "";
            }
        }

        public static ZoneMask MaskOf(WaterZone z) => z == WaterZone.None ? ZoneMask.None : (ZoneMask)(1 << ((int)z - 1));

        /// Name and a one-line hint for the place you are standing.
        public static string PlaceAt(Vector3 pos, out string hint)
        {
            var p = new Vector2(pos.x, pos.z);
            float d = Inland(pos.x, pos.z);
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
