using System.Collections.Generic;
using LanternCove;
using UnityEditor;
using UnityEngine;

namespace LanternCove.EditorTools
{
    /// The islands past the cove (Isles.All): Parrot Isle and Snowdrift Isle, and the things every island
    /// has: a shopkeeper, a boat keeper, a workbench, a chest and a bin. Everything is placed
    /// in the island's own frame (Isle.World), where the dock is at -y.
    public static partial class CoveSceneBuilder
    {
        static Font TitleFont => AssetDatabase.LoadAssetAtPath<Font>(Root + "/Fonts/LilitaOne-Regular.ttf");

        static void BuildIsles(Transform world, List<Light> lanterns)
        {
            foreach (var s in Isles.All) if (s.index > 0) BuildIsle(world, s, lanterns);
            SmokingRocks(world, lanterns);
            BuildEggs(world);
        }

        static Transform IslePart(Transform world, Isle s, string name)
        {
            var t = new GameObject(s.name + name).transform;
            t.SetParent(world, false);
            t.gameObject.AddComponent<IsleDetail>().isle = s.index;
            return t;
        }

        static void BuildIsle(Transform world, Isle s, List<Light> lanterns)
        {
            bool snow = s.climate == Climate.Snow;
            var things = IslePart(world, s, ""); var veg = IslePart(world, s, " Plants"); var folk = IslePart(world, s, " Folk");
            var keep = dressRoot; dressRoot = things;
            Vector2 v = s.World(s.village);
            if (s.id == "library")
            {
                // one small dock, the library and its bear: no shop, no boatyard
                var ld = s.World(0f, s.DockY);
                SmallDock(things, new Vector3(ld.x, 0f, ld.y), 10, lanterns).rotation = Quaternion.Euler(0f, s.Yaw, 0f);
                for (float y = s.DockY - 1f; y < s.village.y; y += 2f) Claim(s.World(0f, y), 2.8f);
                LibraryIsle(s, things, veg, folk, lanterns);
                dressRoot = keep;
                return;
            }
            if (s.id == "city") { CityIsle(s, things, veg, folk, v, lanterns); dressRoot = keep; return; }
            if (s.id == "volt") { VoltIsle(s, things, veg, folk, v, lanterns); dressRoot = keep; return; }
            if (s.sunk) { DeepIsle(s, things, veg, folk, v, lanterns); dressRoot = keep; return; }
            Vector2 W(float x, float y) => s.World(x, y);
            float Face(Vector2 a, Vector2 b) => YawTo(a, b);

            // the dock
            var dockAt = W(0f, s.DockY);
            var dock = SmallDock(things, new Vector3(dockAt.x, 0f, dockAt.y), 12, lanterns);
            dock.rotation = Quaternion.Euler(0f, s.Yaw, 0f);
            for (float y = s.DockY - 1f; y < s.village.y; y += 2f) Claim(W(0f, y), 2.8f);
            Claim(new Vector2(s.Landing.x, s.Landing.z), 2.4f);
            Claim(v, 5f);

            // the shop
            var shopAt = s.World(s.village + new Vector2(-7.2f, 3.2f));
            var stall = Model(snow ? "StallSnow" : s.climate == Climate.Bubble ? "StallBubble" : s.climate == Climate.Sand ? "SandStall" : "StallJungle", "Shop", things, Ground(shopAt), Face(shopAt, v)).transform;
            var col = stall.gameObject.AddComponent<BoxCollider>(); col.center = new Vector3(0f, 0.6f, 0.45f); col.size = new Vector3(3.2f, 1.2f, 1.1f);
            Claim(shopAt, 4f);
            var behind = shopAt + Dir2(Face(shopAt, v)) * -0.55f;
            var seller = Folk(folk, s.seller, behind, Face(shopAt, v), snow ? 1.14f : 1.08f, Villager.Habit.Stand);
            if (!snow) seller.transform.position += Vector3.up * 0.2f;
            var m = seller.gameObject.AddComponent<Merchant>();
            m.merchantName = s.seller; m.body2 = seller; m.talkRadius = 4.1f;

            // the workbench
            foreach (var (kind, at) in new[] { (ZoneKind.Shack, new Vector2(7.4f, 3f)) })
            {
                var p = s.World(s.village + at);
                var b = BuildBooth(things, p, Face(p, v), kind, lanterns);
                var z = b.gameObject.AddComponent<MarketZone>(); z.kind = kind; z.color = ZoneColor(kind); z.font = TitleFont;
                Claim(p, 3.4f);
            }

            // the boat keeper by the dock
            var yardAt = W(6.8f, s.DockY + 0.8f);
            Claim(yardAt, 4f);
            Yard(things, yardAt, s.Yaw);
            Folk(folk, s.keeper, yardAt, s.Yaw - 60f, snow ? 1.14f : 1.2f, Villager.Habit.Work);

            PutChest(things, s.World(s.village + new Vector2(-4.4f, -5.4f)), Face(s.World(s.village + new Vector2(-4.4f, -5.4f)), v));
            PutBin(things, W(-3f, s.DockY + 3.4f));

            if (snow) SnowHomes(s, things, veg, folk, v, lanterns); else if (s.climate == Climate.Sand) SandHomes(s, things, veg, folk, v, lanterns); else if (s.climate == Climate.Bubble) BubbleHomes(s, things, veg, folk, v, lanterns); else JungleHomes(s, things, veg, folk, v, lanterns);

            // lamps along the paths
            for (int i = 1; i < s.paths.Length; i++)
                foreach (float at in new[] { 9f, 22f, 35f })
                {
                    var a = Island.PointAlong(s.paths[i], at); var b = Island.PointAlong(s.paths[i], at + 1f);
                    if ((b - a).sqrMagnitude < 0.01f) continue;
                    var n = (b - a).normalized; var p = s.World(a + new Vector2(n.y, -n.x) * 2.4f);
                    if (Reserved(p) || Island.Height(p.x, p.y) < 0.8f) continue;
                    if (s.climate == Climate.Sand && Vector2.Distance(p, s.World(s.village + Island.Oasis)) < 7.5f) continue;      // the film at the oasis
                    if (snow) lanterns.Add(LampPost(things, Ground(p), Face(p, s.World(a)))); else if (s.climate == Climate.Bubble) lanterns.Add(BubbleLamp(things, p, Face(p, s.World(a)))); else if (s.climate == Climate.Sand) lanterns.Add(SandLight(things, p, Face(p, s.World(a)))); else lanterns.Add(Torch(things, p));
                    Claim(p, 0.9f);
                }
            dressRoot = keep;
        }

        static Vector2 Dir2(float yaw) => new Vector2(Mathf.Sin(yaw * Mathf.Deg2Rad), Mathf.Cos(yaw * Mathf.Deg2Rad));

        static Light Torch(Transform parent, Vector2 p)
        {
            var t = Model("TikiTorch", "Torch", parent, Ground(p), R(0f, 360f), 1.1f);
            var c = t.AddComponent<CapsuleCollider>(); c.center = new Vector3(0f, 1f, 0f); c.radius = 0.1f; c.height = 2f;
            var l = new GameObject("TorchLight").AddComponent<Light>();
            l.transform.SetParent(t.transform, false); l.transform.localPosition = new Vector3(0f, 2.5f, 0f);
            l.type = LightType.Point; l.color = new Color(1f, 0.66f, 0.32f); l.range = 8f; l.intensity = 0.2f; l.shadows = LightShadows.None;
            return l;
        }

        static void PutChest(Transform parent, Vector2 p, float yaw)
        {
            var c = MakeChest(parent, Ground(p) + Vector3.down * 0.03f, yaw, 1.15f);
            var b = c.gameObject.AddComponent<BoxCollider>(); b.center = new Vector3(0f, 0.35f, 0f); b.size = new Vector3(1.05f, 0.75f, 0.66f);
            Claim(p, 1.5f);
        }

        static Transform MakeChest(Transform parent, Vector3 pos, float yaw, float scale)
        {
            var c = Model("Chest", "Chest", parent, pos, yaw, scale).transform;
            var lid = Model("ChestLid", "Lid", c, new Vector3(0f, 0.515f, -0.31f)).transform;
            c.gameObject.AddComponent<Chest>().lid = lid;
            return c;
        }

        static void PutBin(Transform parent, Vector2 p)
        {
            var b = Model("Bin", "Bin", parent, Ground(p), R(0f, 360f), 1.1f);
            var c = b.AddComponent<CapsuleCollider>(); c.center = new Vector3(0f, 0.5f, 0f); c.radius = 0.36f; c.height = 1f;
            b.AddComponent<Bin>();
            Claim(p, 1.3f);
        }

        static Transform Yard(Transform parent, Vector2 at, float yaw)
        {
            var yard = new GameObject("Boatyard").transform;
            yard.SetParent(parent, false);
            yard.position = Ground(at); yard.eulerAngles = new Vector3(0f, yaw, 0f);
            var z = yard.gameObject.AddComponent<MarketZone>();
            z.kind = ZoneKind.Boat; z.standAt = new Vector3(-1.2f, 0f, 0.4f); z.radius = 3.1f; z.color = Palette.WaterDeep; z.font = TitleFont;
            foreach (var (model, off, turn) in new[] { ("Crate", new Vector3(1.5f, 0f, 1f), 24f), ("Barrel", new Vector3(2.4f, 0f, 0.2f), 70f) })
            {
                var w = yard.TransformPoint(off);
                Model(model, model, yard, new Vector3(off.x, Island.Height(w.x, w.z) - yard.position.y, off.z), turn).AddComponent<BoxCollider>();
            }
            return yard;
        }

        static GameObject Solid(string model, Transform parent, Vector2 p, float yaw, float scale, float sink, float clear, bool hull = false)
        {
            var g = Model(model, model, parent, Ground(p) + Vector3.down * sink, yaw, scale);
            foreach (var mf in g.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.name is "Glow" or "Window" or "Bubble") continue;
                var mc = mf.gameObject.AddComponent<MeshCollider>();
                mc.sharedMesh = hull ? Hull(mf.sharedMesh) : mf.sharedMesh; mc.convex = hull;
            }
            Claim(p, clear);
            return g;
        }

        /// Throws something about the island until there are n of it.
        static void Scatter(Isle s, int n, float clear, float apart, float minInland, float pathClear, System.Func<Vector2, float, bool> ok, System.Action<Vector2, float> put)
        {
            var at = new List<Vector2>();
            for (int tries = 0; tries < 9000 && at.Count < n; tries++)
            {
                var p = s.centre + Random2() * (s.radius + 4f);
                float h = Island.Height(p.x, p.y);
                if (Island.Inland(p.x, p.y) < minInland || Reserved(p) || Island.PathDistance(p.x, p.y) < pathClear || Island.SlopeNormalY(p.x, p.y) < 0.8f || (ok != null && !ok(p, h))) continue;
                if (Vector2.Distance(p, s.World(s.village)) < 11f + clear) continue;
                bool near = false; foreach (var q in at) near |= (q - p).sqrMagnitude < apart * apart;
                if (near) continue;
                bool crowd = false; for (int i = 0; i < dressPts.Count && !crowd; i++) crowd = (dressPts[i] - p).magnitude < dressRad[i] + clear;
                if (crowd) continue;
                at.Add(p); put(p, h);
            }
        }

        static void Trunk(GameObject t, float r, float h) { var c = t.AddComponent<CapsuleCollider>(); c.center = new Vector3(0f, h * 0.5f, 0f); c.radius = r; c.height = h; }

        // ------------------------------------------------------------------ Parrot Isle

        static void JungleHomes(Isle s, Transform things, Transform veg, Transform folk, Vector2 v, List<Light> lanterns)
        {
            Vector2 L(float x, float y) => s.World(s.village + new Vector2(x, y));
            foreach (var (x, y) in new[] { (-14.5f, 11f), (15.5f, -4f), (-16f, -5f) })
            {
                var p = L(x, y); float yaw = YawTo(p, v);
                Solid("HutA", things, p, yaw, 1f, 0.12f, 4.6f);
                Claim(p + Dir2(yaw) * 4f, 2f);
            }
            foreach (var (x, y) in new[] { (-3.6f, 5.2f), (4.6f, 6.4f), (-2.6f, -8.6f), (3.4f, -6.8f) }) { lanterns.Add(Torch(things, L(x, y))); Claim(L(x, y), 0.8f); }

            // the temple on the hill: a broken arch and two old faces
            var arch = s.World(0f, 21f); float face = s.Yaw + 180f;
            Solid("RuinArch", things, arch, face, 1.15f, 0.25f, 3.4f);
            Solid("Totem", things, s.World(-4.6f, 23f), face + 8f, 1.1f, 0.2f, 1.8f, true);
            Solid("Totem", things, s.World(4.8f, 23.6f), face - 10f, 0.95f, 0.2f, 1.8f, true);
            Solid("Totem", things, s.World(-31f, 3f), s.Yaw + 120f, 1.2f, 0.2f, 1.8f, true);

            Folk(folk, "Lulu", s.World(12f, -2f), 0f, 0.92f, Villager.Habit.Stroll, 1f, s.World(12.4f, -2f), s.World(11.5f, 6f), s.World(9f, 12.5f), s.World(12f, 4f));
            Folk(folk, "Sol", s.World(-23.4f, -13.2f), s.Yaw + 180f, 1f, Villager.Habit.Stand);
            Folk(folk, "Kiki", L(2.5f, 0f), 0f, 0.7f, Villager.Habit.Play, 3.2f, L(2.5f, 0f), L(1.4f, 3.4f), L(-2.4f, 2f), L(-3f, -2f), L(1f, -3.4f));

            IsleHamlet(s, things, v, lanterns);
            Scatter(s, 17, 2.2f, 7.2f, 7f, 4.5f, (p, h) => h > 1f, (p, h) =>
            {
                var t = Model(Pick("JungleTreeA", "JungleTreeB"), "Tree", veg, Ground(p) + Vector3.down * 0.15f, R(0f, 360f), R(0.85f, 1.2f), true); Trunk(t, 0.55f, 4f); Claim(p, 1.8f);
            });
            Scatter(s, 13, 1.3f, 5f, 0.5f, 3.6f, (p, h) => h > 0.4f && h < 1.7f, (p, h) =>
            {
                var t = Model("Palm", "Palm", veg, Ground(p) + Vector3.down * 0.1f, R(0f, 360f), R(0.95f, 1.3f), true); Trunk(t, 0.3f, 3f); Claim(p, 1.3f);
            });
            Scatter(s, 14, 1.2f, 4.4f, 6f, 3.4f, (p, h) => h > 0.9f, (p, h) => { var t = Model("Banana", "Banana", veg, Ground(p) + Vector3.down * 0.08f, R(0f, 360f), R(0.85f, 1.2f), true); Trunk(t, 0.25f, 2f); Claim(p, 1.1f); });
            Scatter(s, 12, 1.2f, 5f, 5f, 3.4f, (p, h) => h > 0.9f, (p, h) => { Model("Bamboo", "Bamboo", veg, Ground(p) + Vector3.down * 0.08f, R(0f, 360f), R(0.9f, 1.25f), true); Claim(p, 1.1f); });
            Scatter(s, 84, 0.5f, 2.2f, 5f, 2.7f, (p, h) => h > 0.85f, (p, h) =>
            {
                var g = Model(Pick("Fern", "Fern", "BigLeaf", "JungleFlower"), "Bush", veg, Ground(p) + Vector3.down * 0.05f, R(0f, 360f), R(0.85f, 1.5f), true); Detail(g); Claim(p, 0.5f);
            });
            Scatter(s, 16, 0.8f, 5f, -3f, 4f, (p, h) => h > -1f && h < 1f, (p, h) => { float k = R(0.7f, 1.9f); Solid(Pick("RockA", "RockB", "RockC"), things, p, R(0f, 360f), k, 0.15f * k, k * 0.8f, true); });
        }

        // ------------------------------------------------------------------ Snowdrift Isle

        static void SnowHomes(Isle s, Transform things, Transform veg, Transform folk, Vector2 v, List<Light> lanterns)
        {
            Vector2 L(float x, float y) => s.World(s.village + new Vector2(x, y));
            foreach (var (x, y) in new[] { (-14.5f, 9.5f), (16.5f, -3.5f) })
            {
                var p = L(x, y); float yaw = YawTo(p, v);
                var c = Model("SnowCabin", "Cottage", things, Ground(p) + Vector3.down * 0.12f, yaw).transform;
                var box = c.gameObject.AddComponent<BoxCollider>(); box.center = new Vector3(0f, 2f, 0f); box.size = new Vector3(4.95f, 4f, 3.95f);
                var step = c.gameObject.AddComponent<BoxCollider>(); step.center = new Vector3(0.95f, 0.12f, 2.27f); step.size = new Vector3(1.5f, 0.24f, 0.7f);
                var smoke = new GameObject("Smoke").AddComponent<SmokePuffs>(); smoke.transform.SetParent(c, false); smoke.transform.localPosition = new Vector3(-1.45f, 5.3f, -0.7f);
                smoke.puffMesh = shBallLow; smoke.puffMaterial = mPuff;
                lanterns.Add(LampPost(c, new Vector3(2.25f, 0.1f, 2.75f)));
                Claim(p, 4.6f); Claim(p + Dir2(yaw) * 3.6f, 1.8f);
            }
            foreach (var (x, y) in new[] { (-16f, -4.5f), (12.5f, 13f) }) { var p = L(x, y); Solid("Igloo", things, p, YawTo(p, v), 1.05f, 0.08f, 3.6f); Claim(p + Dir2(YawTo(p, v)) * 4f, 1.8f); }
            foreach (var (x, y) in new[] { (-3.4f, 6f), (3.6f, -7f) }) { var p = L(x, y); lanterns.Add(LampPost(things, Ground(p), YawTo(p, v))); Claim(p, 0.9f); }
            Solid("Snowman", things, L(4.6f, 7.2f), YawTo(L(4.6f, 7.2f), v), 1.1f, 0.05f, 1.2f, true);
            Solid("Snowman", things, s.World(-21.5f, 16.5f), s.Yaw + 150f, 0.9f, 0.05f, 1.2f, true);
            Solid("Sled", things, L(9.6f, -5.6f), R(0f, 360f), 1.15f, 0.02f, 1.6f, true);
            var fire = L(-10f, -9.5f);
            var f = Prop("Campfire", Campfire, Ground(fire), 0f);
            Flame(f.transform, new Vector3(0f, 0.1f, 0f), new Vector3(0.75f, 0.95f, 0.75f));
            var lg = new GameObject("FireLight").AddComponent<Light>(); lg.transform.SetParent(f.transform, false); lg.transform.localPosition = new Vector3(0f, 0.8f, 0f);
            lg.type = LightType.Point; lg.color = new Color(1f, 0.62f, 0.3f); lg.range = 9f; lg.intensity = 2.2f; lg.shadows = LightShadows.None; lanterns.Add(lg);
            Claim(fire, 2.6f);

            // fire pits, cold until the fire fish come (Chapter.Quests)
            var warm = new List<GameObject>();
            foreach (var (x, y) in new[] { (0f, 1.5f), (9f, 9.5f), (-9.5f, 2f) })
            {
                var p = L(x, y); if (Mathf.Abs(x) < 1f) p = L(0f, 8.6f);
                var pit2 = Prop("Campfire", Campfire, Ground(p), R(0f, 360f));
                var on = new GameObject("Burning"); on.transform.SetParent(pit2.transform, false);
                var orange = Toon("FireOrange", new Color(1f, 0.52f, 0.14f), rim: 0.4f); orange.SetColor("_EmissionColor", new Color(0.7f, 0.22f, 0.03f)); EditorUtility.SetDirty(orange);
                Flame(on.transform, new Vector3(0f, 0.1f, 0f), new Vector3(0.85f, 1.45f, 0.85f));
                for (int i = 0; i < 4; i++)
                {
                    float q = i * Mathf.PI / 2f; var o = new Vector3(Mathf.Cos(q), 0f, Mathf.Sin(q));
                    var lean = new Vector3(o.z * 14f, 0f, -o.x * 14f);
                    Flame(on.transform, o * (i % 2 == 0 ? 0.26f : 0.32f) + Vector3.up * 0.1f, i % 2 == 0 ? new Vector3(0.5f, 0.9f, 0.5f) : new Vector3(0.38f, 0.58f, 0.38f), lean);
                }
                var glow = new GameObject("FireLight").AddComponent<Light>(); glow.transform.SetParent(on.transform, false); glow.transform.localPosition = new Vector3(0f, 1.2f, 0f);
                glow.type = LightType.Point; glow.color = new Color(1f, 0.62f, 0.3f); glow.range = 13f; glow.intensity = 3.4f; glow.shadows = LightShadows.None;
                warm.Add(on); on.SetActive(false); Claim(p, 2.4f);
            }
            var heat = things.gameObject.AddComponent<WhenDone>(); heat.key = "snow"; heat.show = warm.ToArray();

            Folk(folk, "Halvar", s.World(-19f, 12f), s.Yaw + 170f, 0.98f, Villager.Habit.Stand);
            Folk(folk, "Yuki", s.World(21f, -13.4f), 0f, 1f, Villager.Habit.Stroll, 1.2f, s.World(21f, -13.4f), s.World(27f, -7f), s.World(31f, 0f), s.World(26f, -8.5f));
            Folk(folk, "Pim", L(3f, 1f), 0f, 0.64f, Villager.Habit.Play, 3f, L(3f, 1f), L(1f, 3.8f), L(-2.6f, 2f), L(-2.6f, -2.4f), L(1f, -3.6f));
            Folk(folk, "Pom", L(-2.6f, -2.4f), 0f, 0.6f, Villager.Habit.Play, 2.9f, L(-2.6f, -2.4f), L(1f, -3.6f), L(3f, 1f), L(1f, 3.8f), L(-2.6f, 2f));

            IsleHamlet(s, things, v, lanterns);
            Scatter(s, 42, 1.4f, 4.3f, 6f, 4.2f, (p, h) => h > 1f, (p, h) =>
            {
                var t = Model(Pick("SnowPineA", "SnowPineA", "SnowPineB"), "Tree", veg, Ground(p) + Vector3.down * 0.1f, R(0f, 360f), R(0.85f, 1.35f), true); Trunk(t, 0.35f, 3f); Claim(p, 1.4f);
            });
            Scatter(s, 26, 0.6f, 3.4f, 4f, 3f, (p, h) => h > 0.8f, (p, h) => { Detail(Model("SnowBush", "Bush", veg, Ground(p) + Vector3.down * 0.05f, R(0f, 360f), R(0.85f, 1.4f), true)); Claim(p, 0.7f); });
            Scatter(s, 30, 0.6f, 4f, 3f, 2.8f, (p, h) => h > 0.6f, (p, h) => { var g = Model("SnowDrift", "Drift", veg, Ground(p) + Vector3.down * 0.06f, R(0f, 360f), R(0.8f, 1.6f)); Detail(g); Claim(p, 0.7f); });
            Scatter(s, 18, 0.8f, 5f, -3f, 4f, (p, h) => h > -1f && h < 3.5f, (p, h) => { float k = R(0.9f, 2.2f); Solid(Pick("SnowRockA", "SnowRockB"), things, p, R(0f, 360f), k, 0.15f * k, k * 0.8f, true); });

            Ice(things.parent, s);
        }

        /// The ring of floes, thick where the dock is, with a few bergs standing in it.
        static void Ice(Transform world, Isle s)
        {
            var ice = new GameObject("Ice").transform;
            ice.SetParent(world, false); ice.position = s.Centre3;
            var floes = new List<Transform>(); var size = new List<float>(); var at = new List<Vector2>(); var bergs = new List<Vector2>();
            float dock = Mathf.Atan2(s.outward.y, s.outward.x);
            foreach (var (turn, r, scale) in new[] { (28f, 92f, 1.5f), (-34f, 99f, 1.2f), (64f, 86f, 1.7f), (-72f, 92f, 1.8f), (112f, 96f, 2f), (-118f, 90f, 1.6f), (160f, 94f, 2.1f), (-158f, 98f, 1.5f), (50f, 118f, 1f), (-55f, 121f, 1.1f) })
            {
                float a = dock + turn * Mathf.Deg2Rad; var p = s.centre + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                var b = Model(Pick("IcebergA", "IcebergB"), "Iceberg", ice, Vector3.zero, R(0f, 360f), scale);
                b.transform.position = new Vector3(p.x, -0.1f, p.y);
                var mc = b.AddComponent<MeshCollider>(); mc.sharedMesh = Hull(b.GetComponent<MeshFilter>().sharedMesh); mc.convex = true;
                bergs.Add(p);
            }
            for (int tries = 0; tries < 16000 && floes.Count < 150; tries++)
            {
                // three in four on the side you come from
                float a = dock + (R() < 0.75f ? R(-0.95f, 0.95f) : R(-Mathf.PI, Mathf.PI)), r = R(Isles.IceIn, Isles.IceOut), k = R(1.5f, 2.9f);
                var p = s.centre + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                bool near = false;
                foreach (var b in bergs) near |= (b - p).magnitude < 7.5f;
                for (int i = 0; i < at.Count && !near; i++) near = (at[i] - p).magnitude < size[i] + k * 1.2f + 0.35f;
                if (near) continue;
                string model = Pick("FloeA", "FloeB", "FloeC"); float own = model == "FloeA" ? 1.5f : model == "FloeB" ? 1.1f : 0.75f, want = k * 1.2f;
                var f = Model(model, "Floe", ice, Vector3.zero, R(0f, 360f), want / own);
                f.transform.localScale = new Vector3(want / own, Mathf.Min(1.6f, want / own), want / own);
                f.transform.position = new Vector3(p.x, 0f, p.y);
                NoShadow(f);
                floes.Add(f.transform); size.Add(want); at.Add(p);
            }
            var field = ice.gameObject.AddComponent<IceField>(); field.floes = floes.ToArray(); field.size = size.ToArray();
        }

        // ------------------------------------------------------------------ you, seen from outside

        /// The bear in the yellow raincoat: only seen in the little films (BoatScene).
        static void BuildFisher(Transform world, GameObject game)
        {
            var v = Folk(world, "Fisher", Isles.Cove.World(0f, 0f), 0f, 1.08f, Villager.Habit.Stand);
            var b = game.AddComponent<BoatScene>();
            b.fisher = v.transform; b.rig = v.rig; b.head = v.head; b.armL = v.armL; b.armR = v.armR; b.legL = v.legL; b.legR = v.legR;
            b.titleFont = TitleFont; b.font = AssetDatabase.LoadAssetAtPath<Font>(Root + "/Fonts/Nunito-ExtraBold.ttf");
            Object.DestroyImmediate(v.GetComponent<Collider>()); Object.DestroyImmediate(v);
            b.fisher.gameObject.SetActive(false);
        }

        static void BuildMusic(GameObject audio)
        {
            var s = audio.GetComponent<Soundscape>(); if (s == null) s = audio.AddComponent<Soundscape>();
            AudioClip C(string n) => AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/Audio/" + n + ".ogg");
            s.islands = new[]
            {
                new Soundscape.IsleMusic { climate = Climate.Jungle, day = C("JungleDay"), night = C("JungleNight"), air = C("JungleAmbience") },
                new Soundscape.IsleMusic { climate = Climate.Snow, day = C("SnowDay"), night = C("SnowNight") },
                new Soundscape.IsleMusic { climate = Climate.Bubble, day = C("BubbleDay"), night = C("BubbleNight") },
                new Soundscape.IsleMusic { climate = Climate.Deep, day = C("DeepDay"), night = C("DeepNight") },
                new Soundscape.IsleMusic { climate = Climate.Deep, isle = "city", day = C("CityDay"), night = C("CityNight") },
                new Soundscape.IsleMusic { climate = Climate.Volt, day = C("VoltDay"), night = C("VoltNight") },
            };
        }
    }
}
