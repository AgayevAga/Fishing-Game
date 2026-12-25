using System.Collections.Generic;
using LanternCove;
using UnityEngine;
using UnityEngine.Rendering;

namespace LanternCove.EditorTools
{
    /// Set dressing: the small lived-in things that make the island feel inhabited.
    /// Every prop is baked into one vertex-coloured mesh (one renderer each), placed on free ground
    /// and reserved so the tree scatter that runs after keeps clear of it.
    public static partial class CoveSceneBuilder
    {
        static Mesh dBox, dCyl, dBall, dRing, dCone;
        static Transform dressRoot;

        static CozyMeshes.Part P(Mesh m, Vector3 pos, Vector3 scale, Color c, Vector3 euler = default)
            => new CozyMeshes.Part { mesh = m, matrix = Matrix4x4.TRS(pos, Quaternion.Euler(euler), scale), color = c };

        static Color Vary(Color c, float amt)
        {
            float k = 1f + R(-amt, amt);
            return new Color(Mathf.Clamp01(c.r * k), Mathf.Clamp01(c.g * k), Mathf.Clamp01(c.b * k), c.a);
        }

        static GameObject Prop(string mesh, System.Func<List<CozyMeshes.Part>> make, Vector3 at, float yaw, float scale = 1f, bool collide = false, bool detail = false, bool shadow = true)
        {
            var m = Msh("Prop_" + mesh, () => CozyMeshes.Combine(make()));
            m = Finer("Prop_" + mesh) ?? m;
            var go = Shape(m, mesh, dressRoot, at, Vector3.one * scale, mVertex, new Vector3(0f, yaw, 0f), true);
            if (collide) go.AddComponent<BoxCollider>();
            if (detail) Detail(go);
            if (!shadow) NoShadow(go);
            return go;
        }

        static Material mFlame;
        /// A fire (Prop_Flame in ArtSource/props.py): it burns, see Fire.cs.
        static void Flame(Transform parent, Vector3 at, Vector3 size, Vector3 lean = default)
        {
            if (mFlame == null) { mFlame = Mat("Flame", "LanternCove/CozyToon"); mFlame.CopyPropertiesFromMaterial(mVertex); mFlame.SetColor("_EmissionColor", new Color(0.62f, 0.3f, 0.06f)); UnityEditor.EditorUtility.SetDirty(mFlame); }
            var go = Shape(ModelMeshes("Prop_Flame")[0], "Flame", parent, at, size, mFlame, lean); NoShadow(go); go.AddComponent<Fire>();
        }

        /// The modelled version of a small prop (ArtSource/props.py), if there is one.
        static Mesh Finer(string name) => System.IO.File.Exists(ModelDir + name + ".fbx") ? ModelMeshes(name)[0] : null;

        /// A random point near `center` on the wanted ground, off the paths and away from other things.
        static readonly List<Vector2> dressPts = new List<Vector2>();
        static readonly List<float> dressRad = new List<float>();

        /// Inside the village (one big reservation) props test against built colliders and each other instead.
        static bool Crowded(Vector2 p, float clear)
        {
            for (int i = 0; i < dressPts.Count; i++)
                if ((dressPts[i] - p).sqrMagnitude < (clear + dressRad[i]) * (clear + dressRad[i]) * 0.5f) return true;
            var g = Ground(p);
            return Physics.CheckBox(g + Vector3.up * 1.6f, new Vector3(clear, 1.2f, clear), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
        }

        static bool Spot(Vector2 center, float radius, LanternCove.Ground want, float clear, out Vector2 p, float pathClear = 3.2f, int tries = 80)
        {
            bool village = (center - Island.Village).magnitude < 45f;
            if (village) Physics.SyncTransforms();
            for (int i = 0; i < tries; i++)
            {
                p = center + Random2() * radius;
                float h = Island.Height(p.x, p.y);
                if (h < 0.25f) continue;
                if (village ? Crowded(p, clear) : Reserved(p)) continue;
                if (pathClear > 0f && Island.PathDistance(p.x, p.y) < pathClear) continue;
                float ny = Island.SlopeNormalY(p.x, p.y);
                if (ny < 0.88f) continue;
                if (Island.WaterAt(p.x, p.y, out _) != WaterZone.None) continue;
                if (Island.GroundAt(p.x, p.y, h, ny) != want) continue;
                Reserve(p, clear);
                dressPts.Add(p); dressRad.Add(clear);
                return true;
            }
            p = default;
            return false;
        }

        static void InitDressing(Transform world)
        {
            dressPts.Clear(); dressRad.Clear();
            dressRoot = new GameObject("Dressing").transform;
            dressRoot.SetParent(world, false);
            dBox = Msh("D_Box", () => CozyMeshes.RoundedBox(Vector3.one, 0.14f, 2));
            dCyl = Msh("D_Cyl", () => CozyMeshes.RoundedCylinder(0.5f, 1f, 0.08f, 14));
            dBall = Msh("D_Ball", () => CozyMeshes.Blob(1, 0.08f, 7));
            dRing = Msh("D_Ring", () => CozyMeshes.Torus(0.5f, 0.07f, 22, 6));
            dCone = Msh("D_Cone", () => CozyMeshes.Lathe(new[] { new Vector2(0.5f, 0f), new Vector2(0.0001f, 1f) }, 12, true, false));
        }

        static void BuildDressing(Transform world, List<Light> lanterns)
        {
            InitDressing(world);
            // keep the tree and the stalls clear of benches, boards and crates
            foreach (var m in MarketSpots) { dressPts.Add(m); dressRad.Add(4f); }
            var v = Island.Village;

            // ---------------- the village: benches, a notice board, a laundry line, a drying rack, pots
            // benches between the stalls, facing the lantern tree
            foreach (var off in new[] { new Vector2(5.5f, 7.5f), new Vector2(-5.5f, 7.8f), new Vector2(-6f, -6f) })
            {
                var p = v + off;
                if (Island.PathDistance(p.x, p.y) < 1.4f) continue;
                Prop("Bench", Bench, Ground(p), YawTo(p, v), 1f, true);
            }
            if (Spot(v + new Vector2(17f, -8f), 4f, LanternCove.Ground.Grass, 2f, out var nb, 1.5f) || Spot(v + new Vector2(17f, -8f), 4f, LanternCove.Ground.Sand, 2f, out nb, 1.5f))
                Prop("NoticeBoard", NoticeBoard, Ground(nb), YawTo(nb, v), 1f, true);
            Laundry(v + new Vector2(-21f, 13f), v + new Vector2(-14f, 21f));
            Laundry(v + new Vector2(22f, 10f), v + new Vector2(16f, 20f));

            for (int i = 0; i < 3; i++)
                if (Spot(v + new Vector2(0f, -16f), 12f, LanternCove.Ground.Sand, 2.4f, out var p, 2f) || Spot(v + new Vector2(0f, -8f), 14f, LanternCove.Ground.Grass, 2.4f, out p, 2f))
                {
                    if (i == 0) Prop("FishRack", FishRack, Ground(p), R(0f, 360f), 1f, true);
                    else if (i == 1) Prop("Traps", TrapStack, Ground(p), R(0f, 360f), 1f, true);
                    else Prop("Barrels", Barrels, Ground(p), R(0f, 360f), 1f, true);
                }
            for (int i = 0; i < 2; i++)
                if (Spot(v + new Vector2(i == 0 ? -22f : 24f, -10f), 10f, LanternCove.Ground.Sand, 3.5f, out var p, 2f))
                    Prop("Rowboat" + i, () => Rowboat(i), Ground(p) + Vector3.up * 0.1f, R(0f, 360f), 1f, true);

            // a beach campfire: a warm, safe light on the shore at night
            if (Spot(v + new Vector2(-30f, -6f), 12f, LanternCove.Ground.Sand, 4f, out var fire, 2f))
            {
                var f = Prop("Campfire", Campfire, Ground(fire), R(0f, 360f), 1f, false);
                Flame(f.transform, new Vector3(0f, 0.1f, 0f), new Vector3(0.75f, 0.95f, 0.75f));
                NoShadow(Shape(dBall, "Embers", f.transform, new Vector3(0f, 0.1f, 0f), new Vector3(0.42f, 0.1f, 0.42f), mLantern));
                var lg = new GameObject("FireLight").AddComponent<Light>();
                lg.transform.SetParent(f.transform, false);
                lg.transform.localPosition = new Vector3(0f, 0.8f, 0f);
                lg.type = LightType.Point; lg.color = new Color(1f, 0.62f, 0.3f); lg.range = 9f; lg.intensity = 2.2f;
                lg.shadows = LightShadows.None;
                lanterns.Add(lg);
                foreach (var k in new[] { 0, 1, 2 })
                {
                    float a = k * 2.1f + 0.4f;
                    var lp = fire + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 2.1f;
                    Prop("SitLog", SitLog, Ground(lp), YawTo(lp, fire) + 90f, 1f, true);
                }
            }

            // ---------------- the windmill farm: a vegetable garden, a scarecrow, hay and a wheelbarrow
            var mill = Island.Windmill;
            if (Spot(mill + new Vector2(12f, 4f), 6f, LanternCove.Ground.Grass, 6f, out var garden, 2.5f))
            {
                float gy = YawTo(garden, mill);
                Prop("Garden", Garden, Ground(garden), gy, 1f, false);
                var sc = garden + (Vector2)(Quaternion.Euler(0f, 0f, -gy) * new Vector2(3.6f, 0f));
                Prop("Scarecrow", Scarecrow, Ground(sc), gy + 180f, 1f, true);
            }
            for (int i = 0; i < 4; i++)
                if (Spot(mill, 16f, LanternCove.Ground.Grass, 2.6f, out var p))
                    Prop(i == 3 ? "Wheelbarrow" : "Hay" + (i % 2), i == 3 ? (System.Func<List<CozyMeshes.Part>>)Wheelbarrow : () => Hay(i), Ground(p), R(0f, 360f), 1f, true);

            // ---------------- the pond: a picnic
            if (Spot(Island.Pond, Island.PondRadius + 8f, LanternCove.Ground.Grass, 3.5f, out var pic))
            {
                Prop("Picnic", Picnic, Ground(pic) + Vector3.up * 0.02f, YawTo(pic, Island.Pond), 1f, false);
            }

            // ---------------- the lighthouse: supplies stacked against the wind
            for (int i = 0; i < 2; i++)
                if (Spot(Island.Lighthouse, 9f, i == 0 ? LanternCove.Ground.Grass : LanternCove.Ground.Rock, 2.4f, out var p, 1.5f) || Spot(Island.Lighthouse, 12f, LanternCove.Ground.Grass, 2.4f, out p, 1.5f))
                    Prop(i == 0 ? "Barrels" : "Traps", i == 0 ? (System.Func<List<CozyMeshes.Part>>)Barrels : TrapStack, Ground(p), R(0f, 360f), 1f, true);

            BuildRoadEdges();

            // ---------------- signposts where paths begin, and fences along them
            foreach (var path in Island.Paths)
            {
                if (path.Length < 2) continue;
                foreach (int end in new[] { 0, path.Length - 1 })
                {
                    var a = path[end];
                    var b = path[end == 0 ? 1 : path.Length - 2];
                    var dir = (b - a).normalized;
                    var side = new Vector2(dir.y, -dir.x);
                    var sp = a + dir * 5f + side * (Island.RoadHalfWidth + 1f);
                    if (Reserved(sp) || Island.Height(sp.x, sp.y) < 0.4f || Island.WaterAt(sp.x, sp.y, out _) != WaterZone.None) continue;
                    Reserve(sp, 1.2f);
                    Prop("Signpost", Signpost, Ground(sp), YawTo(sp, sp + dir) + 90f, 1f, true);
                }
                // fence runs on the grassy stretches
                for (int s = 0; s < path.Length - 1; s++)
                {
                    if (R() > 0.45f) continue;
                    var a = path[s]; var b = path[s + 1];
                    float len = (b - a).magnitude;
                    var dir = (b - a) / len;
                    var side = new Vector2(dir.y, -dir.x) * (R() < 0.5f ? 1f : -1f) * (Island.RoadHalfWidth + 1.1f);
                    float run = Mathf.Min(len * 0.8f, R(9f, 18f));
                    float t0 = R(0.1f, 0.9f) * Mathf.Max(0f, len - run);
                    for (float t = t0; t < t0 + run; t += 2.4f)
                    {
                        var fp = a + dir * (t + 1.2f) + side;
                        float h = Island.Height(fp.x, fp.y);
                        float ny = Island.SlopeNormalY(fp.x, fp.y);
                        if (h < 0.6f || ny < 0.85f || Reserved(fp) || Island.WaterAt(fp.x, fp.y, out _) != WaterZone.None) continue;
                        if (Island.GroundAt(fp.x, fp.y, h, ny) != LanternCove.Ground.Grass) continue;
                        var go = Prop("Fence", Fence, Ground(fp), YawTo(a, b) + 90f, 1f, true, true);
                        // tilt with the slope so posts don't float
                        float h1 = Island.Height(fp.x + dir.x * 1.2f, fp.y + dir.y * 1.2f), h0 = Island.Height(fp.x - dir.x * 1.2f, fp.y - dir.y * 1.2f);
                        go.transform.rotation = Quaternion.FromToRotation(Vector3.right, new Vector3(dir.x * 2.4f, h1 - h0, dir.y * 2.4f).normalized) ;
                    }
                }
            }

            // ---------------- scatter: forest floor, beach, mountain
            float E = Island.Extent - 20f;
            int mush = 0, logs = 0, stumps = 0, flowers = 0, shells = 0, drift = 0, cairns = 0;
            for (int tries = 0; tries < 30000; tries++)
            {
                var p = new Vector2(R(-E, E), R(-E, E));
                float h = Island.Height(p.x, p.y);
                if (h < 0.2f || Reserved(p) || Island.WaterAt(p.x, p.y, out _) != WaterZone.None) continue;
                float ny = Island.SlopeNormalY(p.x, p.y);
                var g = Island.GroundAt(p.x, p.y, h, ny);
                bool nearPath = Island.PathDistance(p.x, p.y) < 3.2f;
                if (nearPath) continue;
                if (g == LanternCove.Ground.Grass && ny > 0.85f)
                {
                    float roll = R();
                    if (roll < 0.35f && mush < 70) { mush++; Prop("Mushrooms" + (mush % 3), () => Mushrooms(mush % 3), Ground(p), R(0f, 360f), R(0.8f, 1.3f), false, true, false); }
                    else if (roll < 0.45f && logs < 16) { logs++; Reserve(p, 2.5f); Prop("Log" + (logs % 2), () => FallenLog(logs % 2), Ground(p) + Vector3.up * 0.05f, R(0f, 360f), R(0.9f, 1.2f), true); }
                    else if (roll < 0.6f && stumps < 26) { stumps++; Reserve(p, 1.2f); Prop("Stump", Stump, Ground(p), R(0f, 360f), R(0.8f, 1.3f), true, true); }
                    else if (roll < 0.85f && flowers < 60)
                    {
                        flowers++;
                        var root = new GameObject("Wildflowers");
                        root.transform.SetParent(dressRoot, false);
                        root.transform.position = Ground(p);
                        FlowerCluster(root.transform, Vector3.zero, (int)R(5f, 10f), 0.9f, R(1.2f, 1.8f));
                        Detail(root); NoShadow(root);
                    }
                }
                else if (g == LanternCove.Ground.Sand && h < 2.2f)
                {
                    float roll = R();
                    if (roll < 0.6f && shells < 70) { shells++; Prop("Shell" + (shells % 4), () => Shells(shells % 4), Ground(p) + Vector3.up * 0.02f, R(0f, 360f), R(0.8f, 1.2f), false, true, false); }
                    else if (drift < 18) { drift++; Reserve(p, 2f); Prop("Driftwood" + (drift % 2), () => Driftwood(drift % 2), Ground(p) + Vector3.up * 0.05f, R(0f, 360f), R(0.8f, 1.3f), false, true); }
                }
                else if (g == LanternCove.Ground.Rock && cairns < 9 && h > 12f && ny > 0.8f)
                {
                    cairns++; Reserve(p, 1.5f);
                    Prop("Cairn" + (cairns % 2), () => Cairn(cairns % 2), Ground(p), R(0f, 360f), R(0.9f, 1.3f), true);
                }
                if (mush >= 70 && logs >= 16 && stumps >= 26 && flowers >= 60 && shells >= 70 && drift >= 18 && cairns >= 9) break;
            }

            // ---------------- the water: a line of channel buoys and moored boats off the harbor
            for (int i = 0; i < 6; i++)
            {
                var bp = v + new Vector2(-16f + (i % 2) * 32f, -48f - (i / 2) * 16f);
                if (Island.Height(bp.x, bp.y) > -0.6f) continue;
                var b = Prop("Buoy" + (i % 2), () => Buoy(i % 2), new Vector3(bp.x, -0.25f, bp.y), R(0f, 360f), 1f, false, false, false);
                b.AddComponent<Bob>();
            }
            for (int i = 0; i < 2; i++)
            {
                var bp = v + new Vector2(i == 0 ? -14f : 13f, -30f - i * 6f);
                if (Island.Height(bp.x, bp.y) > -0.6f) continue;
                var b = Prop("Sailboat", Sailboat, new Vector3(bp.x, -0.05f, bp.y), R(0f, 360f), 1f, true);
                b.AddComponent<Bob>();
            }
        }

        /// Low stone edging along both sides of every road (merged into chunks), and lamp posts.
        static void BuildRoadEdges()
        {
            var root = new GameObject("RoadEdges").transform;
            root.SetParent(dressRoot, false);
            for (int k = 0; k < Island.Paths.Length; k++)
            {
                var path = Island.Paths[k];
                float total = Island.RoadLength(k);
                var parts = new List<CozyMeshes.Part>();
                Vector3 origin = Vector3.zero;
                int chunk = 0, lampSide = 1;
                float nextLamp = 22f;
                void Flush()
                {
                    if (parts.Count == 0) return;
                    var m = CozyMeshes.Save(CozyMeshes.Combine(parts), $"Prop_RoadEdge_{k}_{chunk++}");
                    var go = Shape(m, "Edging", root, origin, Vector3.one, mVertex, default, true);
                    Detail(go); NoShadow(go);
                    parts.Clear();
                }
                for (float d = 1.5f; d < total - 1.5f; d += 1.15f)
                {
                    var c = Island.PointAlong(path, d);
                    var dir = (Island.PointAlong(path, d + 0.6f) - Island.PointAlong(path, d - 0.6f)).normalized;
                    var side = new Vector2(dir.y, -dir.x);
                    if ((c - Island.Village).magnitude < (Island.VillageOnly ? 16f : 22f)) continue;     // the plaza has no kerbs
                    foreach (float sgn in new[] { -1f, 1f })
                    {
                        var e = c + side * sgn * (Island.RoadHalfWidth + 0.2f + R(-0.08f, 0.08f));
                        float h = Island.Height(e.x, e.y);
                        if (h < 0.6f || Island.WaterAt(e.x, e.y, out _) != WaterZone.None) continue;
                        if (parts.Count == 0) origin = new Vector3(e.x, h, e.y);
                        var local = new Vector3(e.x, h + 0.04f, e.y) - origin;
                        float s = R(0.85f, 1.2f);
                        parts.Add(P(dBall, local, new Vector3(0.3f, 0.15f, 0.26f) * s, Vary(Color.Lerp(Palette.Rock, Palette.Cream, 0.25f), 0.08f), new Vector3(0f, R(0f, 180f), 0f)));
                        if (parts.Count >= 70) Flush();
                    }
                    if (d >= nextLamp && !Island.VillageOnly)
                    {
                        nextLamp = d + R(34f, 44f);
                        var lp = c + side * lampSide * (Island.RoadHalfWidth + 0.9f);
                        lampSide = -lampSide;
                        float lh = Island.Height(lp.x, lp.y);
                        if (lh > 0.6f && Island.WaterAt(lp.x, lp.y, out _) == WaterZone.None && !Reserved(lp))
                        {
                            Reserve(lp, 1f);
                            var post = Prop("RoadLamp", RoadLamp, new Vector3(lp.x, lh, lp.y), YawTo(lp, c) + 180f, 1f, true);
                            NoShadow(Shape(dBox, "Glow", post.transform, new Vector3(0f, 2.05f, 0.62f), new Vector3(0.2f, 0.26f, 0.2f), mLantern));
                        }
                    }
                }
                Flush();
            }
        }

        static List<CozyMeshes.Part> RoadLamp()
        {
            var l = new List<CozyMeshes.Part>();
            l.Add(P(dCyl, new Vector3(0f, 0.12f, 0f), new Vector3(0.36f, 0.24f, 0.36f), Palette.Rock));
            l.Add(P(dBox, new Vector3(0f, 1.3f, 0f), new Vector3(0.13f, 2.6f, 0.13f), Palette.DockDark));
            l.Add(P(dBox, new Vector3(0f, 2.55f, 0.3f), new Vector3(0.08f, 0.08f, 0.7f), Palette.DockDark));
            l.Add(P(dBox, new Vector3(0f, 2.35f, 0.62f), new Vector3(0.03f, 0.3f, 0.03f), Palette.DockDark));
            l.Add(P(dBox, new Vector3(0f, 2.22f, 0.62f), new Vector3(0.3f, 0.06f, 0.3f), Palette.Ink));
            l.Add(P(dBox, new Vector3(0f, 1.88f, 0.62f), new Vector3(0.3f, 0.06f, 0.3f), Palette.Ink));
            l.Add(P(dCone, new Vector3(0f, 2.24f, 0.62f), new Vector3(0.34f, 0.16f, 0.34f), Palette.Roof));
            return l;
        }

        // ======================================================================= props

        static List<CozyMeshes.Part> Bench()
        {
            var w = Palette.Dock; var d = Palette.DockDark;
            var l = new List<CozyMeshes.Part>();
            for (int k = 0; k < 3; k++) l.Add(P(dBox, new Vector3(0f, 0.48f, -0.18f + k * 0.18f), new Vector3(1.9f, 0.07f, 0.16f), Vary(w, 0.06f)));
            for (int k = 0; k < 2; k++) l.Add(P(dBox, new Vector3(0f, 0.78f + k * 0.2f, 0.3f), new Vector3(1.9f, 0.13f, 0.06f), Vary(w, 0.06f), new Vector3(-10f, 0f, 0f)));
            foreach (float x in new[] { -0.8f, 0.8f })
            {
                l.Add(P(dBox, new Vector3(x, 0.24f, -0.12f), new Vector3(0.09f, 0.48f, 0.09f), d));
                l.Add(P(dBox, new Vector3(x, 0.5f, 0.22f), new Vector3(0.09f, 1f, 0.09f), d, new Vector3(-10f, 0f, 0f)));
                l.Add(P(dBox, new Vector3(x, 0.62f, 0.02f), new Vector3(0.08f, 0.06f, 0.5f), d));
            }
            return l;
        }

        static List<CozyMeshes.Part> NoticeBoard()
        {
            var l = new List<CozyMeshes.Part>();
            foreach (float x in new[] { -0.75f, 0.75f }) l.Add(P(dBox, new Vector3(x, 0.9f, 0f), new Vector3(0.12f, 1.8f, 0.12f), Palette.DockDark));
            l.Add(P(dBox, new Vector3(0f, 1.2f, 0f), new Vector3(1.5f, 1f, 0.08f), Palette.Dock));
            l.Add(P(dBox, new Vector3(0f, 1.82f, -0.05f), new Vector3(1.8f, 0.1f, 0.4f), Palette.Roof, new Vector3(-12f, 0f, 0f)));
            Color[] paper = { Palette.Cream, Palette.PetalYellow, Palette.White, Palette.PetalPink };
            for (int k = 0; k < 5; k++)
                l.Add(P(dBox, new Vector3(-0.48f + k * 0.24f + R(-0.04f, 0.04f), 1.18f + (k % 2) * 0.22f, -0.05f), new Vector3(0.22f, 0.28f, 0.015f), paper[k % 4], new Vector3(0f, 0f, R(-8f, 8f))));
            return l;
        }

        static int lines;
        static void Laundry(Vector2 a, Vector2 b)
        {
            float ha = Island.Height(a.x, a.y), hb = Island.Height(b.x, b.y);
            if (ha < 0.4f || hb < 0.4f) return;
            var mid = (a + b) * 0.5f;
            float len = (b - a).magnitude;
            var l = new List<CozyMeshes.Part>();
            l.Add(P(dBox, new Vector3(-len * 0.5f, 1.1f, 0f), new Vector3(0.1f, 2.2f, 0.1f), Palette.DockDark));
            l.Add(P(dBox, new Vector3(len * 0.5f, 1.1f + (hb - ha) * 0f, 0f), new Vector3(0.1f, 2.2f, 0.1f), Palette.DockDark));
            l.Add(P(dCyl, new Vector3(0f, 2.05f, 0f), new Vector3(0.025f, len, 0.025f), Palette.Cream, new Vector3(0f, 0f, 90f)));
            Color[] cloth = { Palette.Raincoat, Palette.White, Palette.PetalPink, Palette.WaterLight, Palette.PetalYellow, Palette.Roof };
            int n = Mathf.FloorToInt(len / 0.9f) - 1;
            for (int k = 0; k < n; k++)
            {
                float x = -len * 0.5f + 0.9f * (k + 1);
                float w = R(0.45f, 0.7f), h = R(0.5f, 0.85f);
                l.Add(P(dBox, new Vector3(x, 2.02f - h * 0.5f, 0f), new Vector3(w, h, 0.03f), cloth[(int)(R() * cloth.Length)], new Vector3(R(-6f, 6f), 0f, R(-3f, 3f))));
            }
            var m = CozyMeshes.Save(CozyMeshes.Combine(l), "Prop_Laundry_" + Mathf.RoundToInt(a.x) + "_" + Mathf.RoundToInt(a.y));
            m = Finer(lines++ % 2 == 0 ? "Prop_LaundryA" : "Prop_LaundryB") ?? m;
            Shape(m, "Laundry", dressRoot, Ground(mid) + Vector3.up * ((hb + ha) * 0.5f - Island.Height(mid.x, mid.y)), Vector3.one, mVertex, new Vector3(0f, YawTo(a, b) - 90f, 0f), true);
            Reserve(mid, len * 0.5f + 1f);
        }

        static List<CozyMeshes.Part> FishRack()
        {
            var l = new List<CozyMeshes.Part>();
            foreach (float x in new[] { -1.1f, 1.1f })
            {
                l.Add(P(dBox, new Vector3(x, 0.8f, -0.25f), new Vector3(0.08f, 1.7f, 0.08f), Palette.DockDark, new Vector3(-12f, 0f, 0f)));
                l.Add(P(dBox, new Vector3(x, 0.8f, 0.25f), new Vector3(0.08f, 1.7f, 0.08f), Palette.DockDark, new Vector3(12f, 0f, 0f)));
            }
            l.Add(P(dCyl, new Vector3(0f, 1.58f, 0f), new Vector3(0.06f, 2.5f, 0.06f), Palette.Dock, new Vector3(0f, 0f, 90f)));
            Color[] fish = { Palette.FishMackerel, Palette.FishPerch, Palette.FishTrout, Palette.FishSalmon, Palette.FishMackerel };
            for (int k = 0; k < 5; k++)
            {
                float x = -0.85f + k * 0.42f;
                l.Add(P(dCyl, new Vector3(x, 1.47f, 0f), new Vector3(0.012f, 0.2f, 0.012f), Palette.Cream));
                l.Add(P(dBall, new Vector3(x, 1.15f, 0f), new Vector3(0.09f, 0.24f, 0.05f), fish[k]));
                l.Add(P(dBall, new Vector3(x, 0.88f, 0f), new Vector3(0.09f, 0.06f, 0.03f), fish[k] * 0.8f));
            }
            return l;
        }

        static List<CozyMeshes.Part> TrapStack()
        {
            var l = new List<CozyMeshes.Part>();
            void Trap(Vector3 at, float yaw)
            {
                var rot = Quaternion.Euler(0f, yaw, 0f);
                l.Add(new CozyMeshes.Part { mesh = dBox, matrix = Matrix4x4.TRS(at + rot * new Vector3(0f, 0.04f, 0f), rot, new Vector3(0.9f, 0.08f, 0.6f)), color = Palette.DockDark });
                for (int k = 0; k < 3; k++)
                    l.Add(new CozyMeshes.Part { mesh = dRing, matrix = Matrix4x4.TRS(at + rot * new Vector3(-0.32f + k * 0.32f, 0.1f, 0f), rot * Quaternion.Euler(0f, 0f, 90f), new Vector3(0.6f, 1.6f, 0.6f)), color = Palette.Dock });
                l.Add(new CozyMeshes.Part { mesh = dBox, matrix = Matrix4x4.TRS(at + rot * new Vector3(0f, 0.38f, 0f), rot, new Vector3(0.9f, 0.04f, 0.08f)), color = Palette.Dock });
                l.Add(new CozyMeshes.Part { mesh = dBall, matrix = Matrix4x4.TRS(at + rot * new Vector3(0.35f, 0.2f, 0.36f), rot, new Vector3(0.14f, 0.18f, 0.14f)), color = Palette.Roof });
            }
            Trap(Vector3.zero, 0f);
            Trap(new Vector3(0.9f, 0f, 0.2f), 20f);
            Trap(new Vector3(0.4f, 0.42f, 0.1f), 8f);
            l.Add(P(dRing, new Vector3(-0.7f, 0.06f, 0.5f), new Vector3(0.7f, 1.4f, 0.7f), Palette.Cream));
            l.Add(P(dRing, new Vector3(-0.7f, 0.14f, 0.5f), new Vector3(0.55f, 1.4f, 0.55f), Palette.Cream));
            return l;
        }

        static List<CozyMeshes.Part> Barrels()
        {
            var l = new List<CozyMeshes.Part>();
            var at = new[] { new Vector3(0f, 0.5f, 0f), new Vector3(0.78f, 0.5f, 0.2f), new Vector3(0.38f, 1.43f, 0.1f) };
            for (int k = 0; k < at.Length; k++)
            {
                var c = Vary(Palette.Dock, 0.1f);
                l.Add(P(shBarrel, at[k], Vector3.one * 0.85f, c));
                foreach (float y in new[] { -0.28f, 0.28f }) l.Add(P(dRing, at[k] + new Vector3(0f, y, 0f), new Vector3(0.83f, 0.8f, 0.83f), Palette.RockDark));
            }
            l.Add(P(dBox, new Vector3(-0.7f, 0.3f, 0.5f), new Vector3(0.6f, 0.6f, 0.6f), Palette.DockDark, new Vector3(0f, 25f, 0f)));
            return l;
        }

        static List<CozyMeshes.Part> Rowboat(int style)
        {
            var hull = style == 0 ? Palette.Raincoat : new Color(0.38f, 0.62f, 0.7f);
            var l = new List<CozyMeshes.Part>();
            l.Add(P(dBall, new Vector3(0f, 0.25f, 0f), new Vector3(0.85f, 0.38f, 2f), hull));
            l.Add(P(dBall, new Vector3(0f, 0.42f, 0f), new Vector3(0.72f, 0.2f, 1.82f), Palette.Dock));
            l.Add(P(dBox, new Vector3(0f, 0.5f, 0.3f), new Vector3(1.35f, 0.07f, 0.3f), Palette.DockDark));
            l.Add(P(dBox, new Vector3(0f, 0.5f, -0.6f), new Vector3(1.2f, 0.07f, 0.28f), Palette.DockDark));
            l.Add(P(dRing, new Vector3(0f, 0.47f, 0f), new Vector3(1.72f, 1f, 3.95f), Palette.White));
            l.Add(P(dCyl, new Vector3(0.55f, 0.55f, -0.1f), new Vector3(0.05f, 2.2f, 0.05f), Palette.DockDark, new Vector3(80f, 10f, 0f)));
            l.Add(P(dBox, new Vector3(0.62f, 0.5f, -1.15f), new Vector3(0.16f, 0.03f, 0.45f), Palette.Dock, new Vector3(-10f, 10f, 0f)));
            return l;
        }

        static List<CozyMeshes.Part> Campfire()
        {
            var l = new List<CozyMeshes.Part>();
            for (int k = 0; k < 9; k++)
            {
                float a = k * Mathf.PI * 2f / 9f;
                l.Add(P(dBall, new Vector3(Mathf.Cos(a) * 0.62f, 0.08f, Mathf.Sin(a) * 0.62f), new Vector3(0.2f, 0.13f, 0.17f), Vary(Palette.Rock, 0.12f), new Vector3(0f, R(0f, 180f), 0f)));
            }
            for (int k = 0; k < 4; k++)
                l.Add(P(dCyl, new Vector3(0f, 0.25f, 0f), new Vector3(0.11f, 0.9f, 0.11f), Palette.DockDark, new Vector3(62f, k * 90f + 20f, 0f)));
            return l;
        }

        static List<CozyMeshes.Part> SitLog()
        {
            var l = new List<CozyMeshes.Part>();
            l.Add(P(dCyl, new Vector3(0f, 0.24f, 0f), new Vector3(0.48f, 1.5f, 0.48f), Palette.DockDark, new Vector3(0f, 0f, 90f)));
            foreach (float x in new[] { -0.76f, 0.76f }) l.Add(P(dCyl, new Vector3(x, 0.24f, 0f), new Vector3(0.4f, 0.02f, 0.4f), Palette.Oat, new Vector3(0f, 0f, 90f)));
            return l;
        }

        static List<CozyMeshes.Part> Garden()
        {
            var l = new List<CozyMeshes.Part>();
            var soil = new Color(0.5f, 0.36f, 0.27f);
            for (int r = 0; r < 4; r++)
            {
                float z = -1.8f + r * 1.2f;
                l.Add(P(dBox, new Vector3(0f, 0.08f, z), new Vector3(5.2f, 0.28f, 0.75f), Vary(soil, 0.05f)));
                for (int k = 0; k < 6; k++)
                {
                    float x = -2.15f + k * 0.86f;
                    if (r % 2 == 0)   // cabbages
                    {
                        l.Add(P(dBall, new Vector3(x, 0.32f, z), new Vector3(0.26f, 0.22f, 0.26f), Vary(new Color(0.52f, 0.78f, 0.4f), 0.08f)));
                        l.Add(P(dBall, new Vector3(x, 0.38f, z), new Vector3(0.16f, 0.15f, 0.16f), new Color(0.75f, 0.9f, 0.55f)));
                    }
                    else              // carrots: leafy tops and an orange shoulder
                    {
                        l.Add(P(dBall, new Vector3(x, 0.24f, z), new Vector3(0.09f, 0.06f, 0.09f), new Color(1f, 0.55f, 0.2f)));
                        for (int f = 0; f < 3; f++)
                            l.Add(P(dCone, new Vector3(x, 0.24f, z), new Vector3(0.07f, 0.4f, 0.07f), Palette.Foliage, new Vector3(R(-25f, 25f), f * 120f, R(-25f, 25f))));
                    }
                }
            }
            // a low picket fence round the patch
            foreach (float s in new[] { -1f, 1f })
            {
                l.Add(P(dBox, new Vector3(0f, 0.35f, s * 2.55f), new Vector3(5.8f, 0.07f, 0.05f), Palette.Cream));
                l.Add(P(dBox, new Vector3(s * 2.9f, 0.35f, 0f), new Vector3(0.05f, 0.07f, 5.1f), Palette.Cream));
                for (int k = 0; k <= 10; k++)
                {
                    l.Add(P(dBox, new Vector3(-2.9f + k * 0.58f, 0.3f, s * 2.55f), new Vector3(0.09f, 0.6f, 0.04f), Palette.Cream));
                    if (k > 0 && k < 9) l.Add(P(dBox, new Vector3(s * 2.9f, 0.3f, -2.55f + k * 0.57f), new Vector3(0.04f, 0.6f, 0.09f), Palette.Cream));
                }
            }
            return l;
        }

        static List<CozyMeshes.Part> Scarecrow()
        {
            var l = new List<CozyMeshes.Part>();
            l.Add(P(dBox, new Vector3(0f, 0.95f, 0f), new Vector3(0.1f, 1.9f, 0.1f), Palette.DockDark));
            l.Add(P(dBox, new Vector3(0f, 1.45f, 0f), new Vector3(1.4f, 0.08f, 0.08f), Palette.DockDark));
            l.Add(P(dBall, new Vector3(0f, 1.3f, 0f), new Vector3(0.36f, 0.42f, 0.26f), new Color(0.42f, 0.55f, 0.75f)));
            l.Add(P(dBox, new Vector3(0f, 1.48f, 0f), new Vector3(1.1f, 0.22f, 0.22f), new Color(0.42f, 0.55f, 0.75f)));
            foreach (float x in new[] { -0.62f, 0.62f }) l.Add(P(dBall, new Vector3(x, 1.46f, 0f), new Vector3(0.1f, 0.14f, 0.1f), Palette.Oat));
            l.Add(P(dBall, new Vector3(0f, 1.95f, 0f), new Vector3(0.44f, 0.46f, 0.44f), new Color(0.9f, 0.8f, 0.6f)));
            foreach (float x in new[] { -0.08f, 0.08f }) l.Add(P(dBall, new Vector3(x, 1.98f, 0.205f), Vector3.one * 0.05f, Palette.Ink));
            l.Add(P(dCyl, new Vector3(0f, 2.15f, 0f), new Vector3(0.62f, 0.04f, 0.62f), Palette.Oat));
            l.Add(P(dCone, new Vector3(0f, 2.15f, 0f), new Vector3(0.34f, 0.3f, 0.34f), Palette.Oat));
            l.Add(P(dRing, new Vector3(0f, 2.19f, 0f), new Vector3(0.36f, 0.6f, 0.36f), Palette.Roof));
            for (int k = 0; k < 4; k++) l.Add(P(dCone, new Vector3(0f, 0.98f, 0f), new Vector3(0.05f, 0.25f, 0.05f), Palette.Oat, new Vector3(180f + R(-20f, 20f), k * 90f, 0f)));
            return l;
        }

        static List<CozyMeshes.Part> Hay(int style)
        {
            var l = new List<CozyMeshes.Part>();
            var hay = new Color(0.93f, 0.78f, 0.42f);
            if (style == 0)
            {
                l.Add(P(dCyl, new Vector3(0f, 0.55f, 0f), new Vector3(1.1f, 1.3f, 1.1f), hay, new Vector3(0f, 0f, 90f)));
                foreach (float x in new[] { -0.66f, 0.66f }) l.Add(P(dCyl, new Vector3(x, 0.55f, 0f), new Vector3(0.9f, 0.02f, 0.9f), Color.Lerp(hay, Palette.Dock, 0.3f), new Vector3(0f, 0f, 90f)));
                l.Add(P(dRing, new Vector3(0f, 0.55f, 0f), new Vector3(1.12f, 0.5f, 1.12f), Palette.Roof, new Vector3(0f, 0f, 90f)));
            }
            else
            {
                l.Add(P(dBall, new Vector3(0f, 0.6f, 0f), new Vector3(1.2f, 0.95f, 1.2f), hay));
                l.Add(P(dBall, new Vector3(0f, 1.35f, 0f), new Vector3(0.6f, 0.55f, 0.6f), Color.Lerp(hay, Palette.White, 0.15f)));
            }
            return l;
        }

        static List<CozyMeshes.Part> Wheelbarrow()
        {
            var l = new List<CozyMeshes.Part>();
            l.Add(P(dBox, new Vector3(0f, 0.55f, 0f), new Vector3(0.75f, 0.32f, 1f), Palette.Raincoat, new Vector3(-6f, 0f, 0f)));
            l.Add(P(dBall, new Vector3(0f, 0.7f, 0f), new Vector3(0.32f, 0.12f, 0.42f), new Color(0.52f, 0.36f, 0.27f)));
            l.Add(P(dRing, new Vector3(0f, 0.25f, 0.65f), new Vector3(0.5f, 1.2f, 0.5f), Palette.Ink, new Vector3(0f, 0f, 90f)));
            foreach (float x in new[] { -0.3f, 0.3f })
            {
                l.Add(P(dBox, new Vector3(x, 0.5f, -0.55f), new Vector3(0.06f, 0.06f, 1.3f), Palette.DockDark, new Vector3(-12f, 0f, 0f)));
                l.Add(P(dBox, new Vector3(x, 0.2f, -0.25f), new Vector3(0.06f, 0.4f, 0.06f), Palette.DockDark));
            }
            return l;
        }

        static List<CozyMeshes.Part> Picnic()
        {
            var l = new List<CozyMeshes.Part>();
            for (int x = 0; x < 4; x++)
            for (int z = 0; z < 4; z++)
                l.Add(P(dBox, new Vector3(-0.75f + x * 0.5f, 0.02f, -0.75f + z * 0.5f), new Vector3(0.5f, 0.03f, 0.5f), (x + z) % 2 == 0 ? Palette.Roof : Palette.White));
            l.Add(P(dBox, new Vector3(0.3f, 0.2f, 0.2f), new Vector3(0.5f, 0.32f, 0.36f), Palette.Oat));
            l.Add(P(dRing, new Vector3(0.3f, 0.36f, 0.2f), new Vector3(0.36f, 1.6f, 0.36f), Palette.DockDark, new Vector3(90f, 0f, 0f)));
            l.Add(P(dCyl, new Vector3(-0.4f, 0.12f, -0.2f), new Vector3(0.16f, 0.22f, 0.16f), new Color(0.55f, 0.8f, 0.6f)));
            l.Add(P(dBall, new Vector3(-0.2f, 0.06f, 0.45f), Vector3.one * 0.08f, Palette.Roof));
            l.Add(P(dBall, new Vector3(-0.08f, 0.06f, 0.5f), Vector3.one * 0.08f, Palette.Roof));
            l.Add(P(dCyl, new Vector3(0.45f, 0.03f, -0.5f), new Vector3(0.3f, 0.02f, 0.3f), Palette.White));
            return l;
        }

        static List<CozyMeshes.Part> Signpost()
        {
            var l = new List<CozyMeshes.Part>();
            l.Add(P(dBox, new Vector3(0f, 1.05f, 0f), new Vector3(0.12f, 2.1f, 0.12f), Palette.DockDark));
            l.Add(P(dBox, new Vector3(0.35f, 1.75f, 0f), new Vector3(0.85f, 0.22f, 0.06f), Palette.Dock, new Vector3(0f, 0f, 3f)));
            l.Add(P(dBox, new Vector3(0.82f, 1.75f, 0f), new Vector3(0.2f, 0.2f, 0.06f), Palette.Dock, new Vector3(0f, 0f, 48f)));
            l.Add(P(dBox, new Vector3(-0.32f, 1.4f, 0f), new Vector3(0.8f, 0.22f, 0.06f), Palette.Cream, new Vector3(0f, 0f, -4f)));
            l.Add(P(dBox, new Vector3(-0.76f, 1.4f, 0f), new Vector3(0.2f, 0.2f, 0.06f), Palette.Cream, new Vector3(0f, 0f, 41f)));
            l.Add(P(dCyl, new Vector3(0f, 2.15f, 0f), new Vector3(0.2f, 0.06f, 0.2f), Palette.Roof));
            return l;
        }

        static List<CozyMeshes.Part> Fence()
        {
            var l = new List<CozyMeshes.Part>();
            l.Add(P(dBox, new Vector3(-1.2f, 0.5f, 0f), new Vector3(0.13f, 1f, 0.13f), Palette.DockDark));
            l.Add(P(dBox, new Vector3(0f, 0.72f, 0f), new Vector3(2.5f, 0.1f, 0.06f), Palette.Dock, new Vector3(0f, 0f, 1.5f)));
            l.Add(P(dBox, new Vector3(0f, 0.4f, 0f), new Vector3(2.5f, 0.1f, 0.06f), Palette.Dock, new Vector3(0f, 0f, -1.5f)));
            return l;
        }

        static List<CozyMeshes.Part> Mushrooms(int style)
        {
            var l = new List<CozyMeshes.Part>();
            Color cap = style == 0 ? Palette.Roof : style == 1 ? new Color(0.85f, 0.6f, 0.4f) : Palette.PetalLilac;
            int n = 3 + style;
            for (int k = 0; k < n; k++)
            {
                var at = new Vector3(R(-0.3f, 0.3f), 0f, R(-0.3f, 0.3f));
                float s = R(0.6f, 1.2f);
                l.Add(P(dCyl, at + new Vector3(0f, 0.09f * s, 0f), new Vector3(0.07f, 0.18f, 0.07f) * s, Palette.Cream));
                l.Add(P(dBall, at + new Vector3(0f, 0.19f * s, 0f), new Vector3(0.16f, 0.08f, 0.16f) * s, cap));
                if (style == 0) for (int d = 0; d < 3; d++) l.Add(P(dBall, at + new Vector3(R(-0.07f, 0.07f) * s, 0.25f * s, R(-0.07f, 0.07f) * s), Vector3.one * 0.022f * s, Palette.White));
            }
            return l;
        }

        static List<CozyMeshes.Part> FallenLog(int style)
        {
            var l = new List<CozyMeshes.Part>();
            float len = style == 0 ? 3.2f : 2.3f;
            l.Add(P(dCyl, new Vector3(0f, 0.32f, 0f), new Vector3(0.62f, len, 0.62f), Vary(Palette.DockDark, 0.06f), new Vector3(0f, 0f, 90f)));
            foreach (float x in new[] { -len * 0.5f, len * 0.5f }) l.Add(P(dCyl, new Vector3(x, 0.32f, 0f), new Vector3(0.52f, 0.02f, 0.52f), Palette.Oat, new Vector3(0f, 0f, 90f)));
            for (int k = 0; k < 5; k++) l.Add(P(dBall, new Vector3(R(-len * 0.4f, len * 0.4f), 0.55f, R(-0.15f, 0.15f)), new Vector3(0.28f, 0.1f, 0.22f), Palette.Moss));
            l.Add(P(dCyl, new Vector3(len * 0.15f, 0.5f, 0.28f), new Vector3(0.1f, 0.5f, 0.1f), Palette.DockDark, new Vector3(50f, 0f, 0f)));
            if (style == 1) l.Add(P(dBall, new Vector3(0.3f, 0.28f, 0.33f), new Vector3(0.18f, 0.06f, 0.12f), new Color(0.85f, 0.6f, 0.4f), new Vector3(0f, 0f, 80f)));
            return l;
        }

        static List<CozyMeshes.Part> Stump()
        {
            var l = new List<CozyMeshes.Part>();
            l.Add(P(dCyl, new Vector3(0f, 0.25f, 0f), new Vector3(0.7f, 0.5f, 0.7f), Palette.DockDark));
            l.Add(P(dCyl, new Vector3(0f, 0.5f, 0f), new Vector3(0.6f, 0.02f, 0.6f), Palette.Oat));
            l.Add(P(dRing, new Vector3(0f, 0.51f, 0f), new Vector3(0.36f, 0.2f, 0.36f), Color.Lerp(Palette.Oat, Palette.Dock, 0.5f)));
            for (int k = 0; k < 4; k++)
            {
                float a = k * 90f + 30f;
                l.Add(P(dBall, Quaternion.Euler(0f, a, 0f) * new Vector3(0.36f, 0.06f, 0f), new Vector3(0.22f, 0.12f, 0.12f), Palette.DockDark, new Vector3(0f, a, 0f)));
            }
            return l;
        }

        static List<CozyMeshes.Part> Shells(int style)
        {
            var l = new List<CozyMeshes.Part>();
            if (style == 0)   // starfish
            {
                var c = new Color(1f, 0.55f, 0.42f);
                l.Add(P(dBall, Vector3.zero, new Vector3(0.09f, 0.04f, 0.09f), c));
                for (int k = 0; k < 5; k++)
                    l.Add(P(dBall, Quaternion.Euler(0f, k * 72f, 0f) * new Vector3(0f, 0f, 0.12f), new Vector3(0.05f, 0.03f, 0.13f), c, new Vector3(0f, k * 72f, 0f)));
            }
            else if (style == 1)   // scallop
            {
                l.Add(P(dBall, Vector3.zero, new Vector3(0.13f, 0.04f, 0.11f), Palette.PetalPink));
                for (int k = -2; k <= 2; k++) l.Add(P(dBox, new Vector3(k * 0.045f, 0.03f, 0f), new Vector3(0.015f, 0.02f, 0.18f), Color.Lerp(Palette.PetalPink, Palette.Roof, 0.4f), new Vector3(0f, k * 14f, 0f)));
            }
            else   // a few pebbles and a spiral shell
            {
                for (int k = 0; k < 3; k++) l.Add(P(dBall, new Vector3(R(-0.2f, 0.2f), 0f, R(-0.2f, 0.2f)), new Vector3(0.07f, 0.04f, 0.06f), Vary(Palette.Rock, 0.15f)));
                l.Add(P(dCone, new Vector3(0f, 0f, 0f), new Vector3(0.1f, 0.18f, 0.1f), Palette.Cream, new Vector3(80f, 0f, 0f)));
            }
            return l;
        }

        static List<CozyMeshes.Part> Driftwood(int style)
        {
            var l = new List<CozyMeshes.Part>();
            var c = new Color(0.78f, 0.72f, 0.64f);
            l.Add(P(dCyl, new Vector3(0f, 0.12f, 0f), new Vector3(0.24f, style == 0 ? 2.2f : 1.5f, 0.24f), c, new Vector3(0f, 0f, 88f)));
            l.Add(P(dCyl, new Vector3(0.4f, 0.18f, 0.25f), new Vector3(0.1f, 0.8f, 0.1f), c, new Vector3(60f, 30f, 0f)));
            if (style == 0) l.Add(P(dBall, new Vector3(-0.6f, 0.1f, -0.2f), new Vector3(0.35f, 0.06f, 0.2f), new Color(0.35f, 0.5f, 0.35f)));
            return l;
        }

        static List<CozyMeshes.Part> Cairn(int style)
        {
            var l = new List<CozyMeshes.Part>();
            float y = 0f;
            int n = style == 0 ? 4 : 5;
            for (int k = 0; k < n; k++)
            {
                float s = Mathf.Lerp(0.5f, 0.2f, k / (float)n);
                y += s * 0.42f;
                l.Add(P(dBall, new Vector3(R(-0.04f, 0.04f), y, R(-0.04f, 0.04f)), new Vector3(s, s * 0.45f, s * 0.9f), Vary(Palette.Rock, 0.1f), new Vector3(0f, R(0f, 180f), 0f)));
                y += s * 0.42f;
            }
            return l;
        }

        static List<CozyMeshes.Part> Buoy(int style)
        {
            var l = new List<CozyMeshes.Part>();
            var c = style == 0 ? Palette.Roof : new Color(0.38f, 0.7f, 0.5f);
            l.Add(P(dCyl, new Vector3(0f, 0.4f, 0f), new Vector3(0.8f, 0.8f, 0.8f), c));
            l.Add(P(dRing, new Vector3(0f, 0.55f, 0f), new Vector3(0.85f, 1.4f, 0.85f), Palette.White));
            l.Add(P(dCone, new Vector3(0f, 0.8f, 0f), new Vector3(0.45f, 0.8f, 0.45f), c));
            l.Add(P(dBall, new Vector3(0f, 1.65f, 0f), Vector3.one * 0.1f, Palette.Lantern));
            return l;
        }

        static List<CozyMeshes.Part> Sailboat()
        {
            var l = new List<CozyMeshes.Part>();
            l.Add(P(dBall, new Vector3(0f, 0.3f, 0f), new Vector3(1.15f, 0.55f, 2.8f), Palette.White));
            l.Add(P(dRing, new Vector3(0f, 0.4f, 0f), new Vector3(2.3f, 1f, 5.5f), new Color(0.38f, 0.55f, 0.75f)));
            l.Add(P(dBall, new Vector3(0f, 0.68f, 0f), new Vector3(0.98f, 0.12f, 2.55f), Palette.Dock));
            l.Add(P(dBox, new Vector3(0f, 0.85f, -0.5f), new Vector3(0.9f, 0.4f, 1f), Palette.Cream));
            l.Add(P(dBox, new Vector3(0f, 1.08f, -0.5f), new Vector3(1f, 0.08f, 1.1f), new Color(0.38f, 0.55f, 0.75f)));
            l.Add(P(dCyl, new Vector3(0f, 2.8f, 0.5f), new Vector3(0.1f, 4.4f, 0.1f), Palette.DockDark));
            l.Add(P(dCyl, new Vector3(0f, 1.3f, -0.2f), new Vector3(0.07f, 1.5f, 0.07f), Palette.DockDark, new Vector3(90f, 0f, 0f)));
            l.Add(P(dBox, new Vector3(0f, 1.38f, -0.2f), new Vector3(0.3f, 0.22f, 1.4f), Palette.White));
            l.Add(P(dCone, new Vector3(0f, 5.05f, 0.5f), new Vector3(0.12f, 0.35f, 0.12f), Palette.Roof));
            return l;
        }
    }
}
