using System.Collections.Generic;
using LanternCove;
using UnityEngine;

namespace LanternCove.EditorTools
{
    /// Under, the village on the sea floor (ArtSource/sea.py): old diving helmets and teapots to live in, kelp for
    /// trees, one ship that came down and stayed, and the great air bubble over it all.
    public static partial class CoveSceneBuilder
    {
        static GameObject Diver(Transform parent)
        {
            var g = new GameObject("DiveBubble"); g.transform.SetParent(parent, false); var d = g.AddComponent<DiveBubble>(); d.ball = shBall; d.film = mBubble; return g;
        }

        static Light GlowLamp(Transform parent, Vector2 p, float yaw)
        {
            var t = Model("GlowLamp", "GlowLamp", parent, Ground(p), yaw - 90f, 1.05f); var c = t.AddComponent<CapsuleCollider>(); c.center = new Vector3(0f, 1f, 0f); c.radius = 0.13f; c.height = 2f;
            var l = new GameObject("LampLight").AddComponent<Light>(); l.transform.SetParent(t.transform, false); l.transform.localPosition = new Vector3(0.57f, 2.2f, 0f);
            l.type = LightType.Point; l.color = new Color(1f, 0.8f, 0.5f); l.range = 10f; l.intensity = 0.2f; l.shadows = LightShadows.None; return l;
        }

        static void DeepIsle(Isle s, Transform things, Transform veg, Transform folk, Vector2 v, List<Light> lanterns)
        {
            Vector2 W(float x, float y) => s.World(x, y); Vector2 L(float x, float y) => s.World(s.village + new Vector2(x, y));
            var land = new Vector2(s.Landing.x, s.Landing.z); Claim(land, 4f); Claim(v, 5.5f); for (float y = s.DockY; y < s.village.y; y += 2f) Claim(W(0f, y), 2.8f);

            // the shop, the workbench, the chest and the bin
            var shopAt = L(-7.2f, 3.2f); var stall = Model("StallShell", "Shop", things, Ground(shopAt), YawTo(shopAt, v)).transform; var col = stall.gameObject.AddComponent<BoxCollider>(); col.center = new Vector3(0f, 0.6f, 0.45f); col.size = new Vector3(3.2f, 1.2f, 1.1f); Claim(shopAt, 4f);
            var seller = Folk(folk, s.seller, shopAt + Dir2(YawTo(shopAt, v)) * -0.55f, YawTo(shopAt, v), 1.05f, Villager.Habit.Stand); seller.transform.position += Vector3.up * 0.2f; var m = seller.gameObject.AddComponent<Merchant>(); m.merchantName = s.seller; m.body2 = seller; m.talkRadius = 4.1f;
            var bench = L(7.4f, 3f); var b = BuildBooth(things, bench, YawTo(bench, v), ZoneKind.Shack, lanterns); var z = b.gameObject.AddComponent<MarketZone>(); z.kind = ZoneKind.Shack; z.color = ZoneColor(ZoneKind.Shack); z.font = TitleFont; Claim(bench, 3.4f);
            PutChest(things, W(-11f, -16.5f), YawTo(W(-11f, -16.5f), v)); PutBin(things, W(10.8f, -15.4f));

            // Otto, who looks after the landing. There is no way back up, and no boat
            Folk(folk, s.keeper, W(-8.6f, s.DockY + 7.2f), s.Yaw + 150f, 1.1f, Villager.Habit.Work); Claim(W(-8.6f, s.DockY + 7.2f), 1.6f);

            // the square: the feast table right across the street, the switch, the crates; then everything that breaks and everything that shines
            var town = new Town { things = things, wreck = new GameObject("UnderWreck").AddComponent<UnderWreck>() }; town.wreck.transform.SetParent(things, false);
            town.homes.Add(Wrecked(town, "shop", "ShopBroken", stall.gameObject));

            // houses. They stand a little deeper where the ground slopes
            GameObject House(string k, Vector2 p, Vector2 to, float room) { float yaw = YawTo(p, to), low = 9f; for (int i = 0; i < 8; i++) { var q = p + Dir2(i * 45f) * 2.2f; low = Mathf.Min(low, Island.Height(q.x, q.y)); } var g = Solid(k, things, p, yaw, 1f, 0.12f + Mathf.Clamp(Island.Height(p.x, p.y) - low, 0f, 0.8f) * 0.6f, room); Claim(p + Dir2(yaw) * 3.8f, 2f); return g; }
            town.homes.Add(Wrecked(town, "helmet", "HelmetBroken", House("HelmetHouse", L(-14.5f, 10.5f), v, 4.6f)));
            town.homes.Add(Wrecked(town, "teapot", "TeapotBroken", House("TeapotHouse", L(15.5f, -3.5f), v, 4.6f)));
            House("TeapotHouse", L(-16.5f, -5f), v, 4.6f); House("HelmetHouse", L(13f, 14f), v, 4.6f);
            var nautilus = House("NautilusHouse", W(-20f, -35f), W(-11f, -29f), 4.6f); var boot = House("BootHouse", W(22f, -35f), W(14f, -28f), 5f); var bottle = House("BottleHouse", W(32f, -11f), W(23f, -10f), 5.4f); var sub = House("SubHouse", W(30f, 9f), W(21f, 2f), 5.4f); var bottle2 = House("BottleHouse", W(-38f, -9f), W(-28f, -12f), 5.4f);
            var privy = House("Privy", W(-17f, -45f), W(-8f, -44f), 1.8f);
            foreach (var (x, y, a) in new[] { (-28f, -29f, 40f), (15f, -39f, -20f), (26f, -22f, 80f), (-34f, -19f, 10f) }) Solid("SeaGarden", things, W(x, y), s.Yaw + a, 1f, 0.06f, 2.2f);
            Solid("AirPump", things, W(-12f, -39f), s.Yaw + 160f, 1f, 0.05f, 1.6f);
            foreach (var (x, y) in new[] { (-3.6f, 5.8f), (3.8f, 6.6f) }) { lanterns.Add(GlowLamp(things, L(x, y), YawTo(L(x, y), v))); Claim(L(x, y), 0.8f); }
            foreach (var (x, y) in new[] { (-6.8f, -31f), (6.5f, -33.5f) }) { lanterns.Add(GlowLamp(things, W(x, y), YawTo(W(x, y), W(0f, y)))); Claim(W(x, y), 0.8f); }

            // the ship on the hill, with her captain
            var ship = W(-3f, 30f); var shipAt = Solid("SunkShip", things, ship, s.Yaw + 62f, 1f, 0.35f, 7.5f); town.homes.Add(Wrecked(town, "ship", "ShipBroken", shipAt));
            var deck = W(4.5f, 21.5f); Folk(folk, "Finn", deck, YawTo(deck, v), 0.62f, Villager.Habit.Play, 2.6f, deck, W(7f, 18f), W(3f, 17f), W(0.5f, 20f)); Claim(deck, 1.4f);
            var clam = W(-30f, 14f); Solid("PearlClam", things, clam, YawTo(clam, v), 1.15f, 0.1f, 2.4f);

            // the feast. The table is bare: the film lays it (Chapter.Under)
            var table = UnderPlaces.Flat("table"); var tab = Model("FeastTable", "FeastTable", things, Ground(table), s.Yaw); var tc = tab.AddComponent<BoxCollider>(); tc.center = new Vector3(0f, 0.38f, 0f); tc.size = new Vector3(4.9f, 0.76f, 1.05f); Claim(table, 4f); town.standing.Add(tab);
            foreach (var (x, y, a) in new[] { (-5.6f, -20.5f, 78f), (1.6f, -3.3f, 4f) }) { var b2 = Model("FeastBench", "FeastBench", things, Ground(W(x, y)), s.Yaw + a); var c2 = b2.AddComponent<BoxCollider>(); c2.center = new Vector3(0f, 0.24f, 0f); c2.size = new Vector3(2.6f, 0.48f, 0.4f); Claim(W(x, y), 1.4f); }
            var sw = UnderPlaces.Flat("switch"); var board = Solid("LampSwitch", things, sw, UnderPlaces.Look("switch"), 1f, 0.02f, 1.6f); town.wreck.lever = Model("SwitchLever", "SwitchLever", board.transform, new Vector3(0f, 1.12f, 0.17f)).transform; town.standing.Add(board);
            Claim(UnderPlaces.Flat("crates"), 4.4f); foreach (var (x, y, up, a) in new[] { (6.2f, -17.4f, 0f, 8f), (8f, -17.2f, 0f, -14f), (7.1f, -17.3f, 0.83f, 20f), (3.9f, -21f, 0f, 84f), (3.8f, -22.9f, 0f, 100f) }) { var g = Model("LampCrate", "LampCrate", things, Ground(W(x, y)) + Vector3.up * up, s.Yaw + a); var c3 = g.AddComponent<BoxCollider>(); c3.center = new Vector3(0f, 0.43f, 0f); c3.size = new Vector3(1.6f, 0.86f, 0.9f); town.crated.Add(g); }

            // the forty: fourteen on poles, sixteen on strings, ten wherever there was a hook left
            foreach (var (x, y) in new[] { (-4.8f, -27f), (4.8f, -27f), (-5.2f, -15f), (0f, -1.5f), (-10f, -28f), (9.4f, -36f), (-22.5f, -14f), (20.5f, -24f), (18.6f, 3f), (11f, 22f), (-22f, 8f), (28f, 2f), (-4f, -45f) })
            {
                var g = Model("CityLamp", "CityLamp", things, Ground(W(x, y)), R(0f, 360f)); Trunk(g, 0.17f, 3.4f); Claim(W(x, y), 0.9f); town.standing.Add(g); town.Bulb(g); town.Lean(g.transform, R(4f, 17f));
            }
            foreach (var (x, y, a) in new[] { (0f, -5f, 0f), (-10.4f, -22.6f, -40f), (13f, -27.6f, 30f), (9f, 13f, -62f) })
            {
                var at = W(x, y); var g = new GameObject("LampString"); g.transform.SetParent(things, false); g.transform.SetPositionAndRotation(Ground(at), Quaternion.Euler(0f, s.Yaw + a, 0f)); Model("LampString", "Wire", g.transform, Vector3.zero);
                foreach (float e in new[] { -4f, 4f }) { var c4 = g.AddComponent<CapsuleCollider>(); c4.center = new Vector3(e, 1.7f, 0f); c4.radius = 0.12f; c4.height = 3.6f; var q = g.transform.TransformPoint(new Vector3(e, 0f, 0f)); Claim(new Vector2(q.x, q.z), 0.8f); }
                foreach (float e in new[] { -2.4f, -0.8f, 0.8f, 2.4f }) town.Small(g.transform, new Vector3(e, 3.4f - 0.42f * (1f - e * e / 16f), 0f), 0f, false);
                town.standing.Add(g); town.Lean(g.transform, 5f);
            }
            town.Small(nautilus.transform, new Vector3(-0.75f, 2.42f, 1.33f), 0f, true); town.Small(boot.transform, new Vector3(1.53f, 2.56f, 1.38f), 82f, true); town.Small(bottle.transform, new Vector3(0.35f, 2.54f, 1.93f), 0f, true); town.Small(bottle2.transform, new Vector3(0.35f, 2.54f, 1.93f), 0f, true); town.Small(sub.transform, new Vector3(0.55f, 2.6f, 1.73f), 0f, true); town.Small(privy.transform, new Vector3(0f, 1.9f, 0.62f), 0f, true);
            town.Small(stall, new Vector3(-1.78f, 2.62f, 0.92f), 0f, false); town.Small(shipAt.transform, new Vector3(-3.96f, 4.53f, -1.36f), 0f, false); town.Small(shipAt.transform, new Vector3(-0.01f, 6.7f, -1.4f), 0f, false);
            foreach (var (g, k) in new[] { (nautilus, 3f), (boot, 4.5f), (sub, 5f) }) town.Lean(g.transform, k);

            // Otto's bell, under its arm by the landing
            var bellAt = UnderPlaces.BellSpot; var dock = Solid("BellDock", things, bellAt, UnderPlaces.Look("bell"), 1f, 0.05f, 4.4f); Claim(UnderPlaces.Flat("bell"), 3.2f); town.Small(dock.transform, new Vector3(-0.8f, 5.99f, -0.25f), 0f, false);
            Bell(dock.transform, new Vector3(0f, 0.08f, 0f), 1); var spare = Bell(town.wreck.transform, Vector3.zero, 8); spare.SetActive(false); town.wreck.bellModel = spare;

            // and the last lamp, on a rock out in the Moat, right by the skin of the air
            var rock = UnderPlaces.Flat("film"); Solid("LampRock", things, rock, s.Yaw + 30f, 1f, Island.Height(rock.x, rock.y), 3.6f); var last = Model("CityLamp", "CityLamp", things, new Vector3(rock.x, 0.68f, rock.y), 0f); Trunk(last, 0.17f, 3.4f); town.wreck.lastLamp = last;
            // bubbles to bounce on here too
            Pad(things, W(19f, 12f), 1.2f, 13f); Pad(things, W(-28f, 3f), 1f, 11.5f); Pad(things, W(-30f, 7.5f), 1.1f, 12f);

            for (int i = 1; i < s.paths.Length; i++) foreach (float at in new[] { 8f, 20f, 32f, 44f })
            {
                var a = Island.PointAlong(s.paths[i], at); var a2 = Island.PointAlong(s.paths[i], at + 1f); if ((a2 - a).sqrMagnitude < 0.01f) continue; var n = (a2 - a).normalized; var p = s.World(a + new Vector2(n.y, -n.x) * 2.4f); if (Reserved(p) || Island.Height(p.x, p.y) < 0.8f) continue;
                lanterns.Add(GlowLamp(things, p, YawTo(p, s.World(a)))); Claim(p, 0.9f);
            }

            Scatter(s, 34, 1.4f, 5f, 3f, 3.6f, (p, h) => h > 0.6f, (p, h) => { var t = Model("Kelp", "Tree", veg, Ground(p) + Vector3.down * 0.15f, R(0f, 360f), R(0.75f, 1.25f), true); Trunk(t, 0.24f, 3f); Claim(p, 1.2f); });
            Scatter(s, 62, 0.5f, 2.4f, 1.5f, 2.6f, (p, h) => h > 0.4f, (p, h) => { Detail(Model("KelpBush", "Bush", veg, Ground(p) + Vector3.down * 0.05f, R(0f, 360f), R(0.8f, 1.5f), true)); Claim(p, 0.5f); });
            Scatter(s, 48, 0.7f, 3f, -1f, 3f, (p, h) => h > -0.4f, (p, h) => { float k = R(0.8f, 1.7f); var kind = Pick("FanCoral", "TubeCoral", "BrainCoral", "Anemone"); if (kind == "Anemone") Detail(Model(kind, kind, things, Ground(p) + Vector3.down * 0.05f, R(0f, 360f), k)); else Solid(kind, things, p, R(0f, 360f), k, 0.08f, 1f, true); Claim(p, 0.7f * k); });
            Scatter(s, 12, 0.8f, 6f, -1f, 4f, (p, h) => h > -0.5f && h < 1.6f, (p, h) => { float k = R(0.7f, 1.5f); Solid(Pick("RockA", "RockB", "RockC"), things, p, R(0f, 360f), k, 0.15f * k, k * 0.8f, true); });

            // out there, where you can only look: a forest of kelp and coral in the dark
            for (int i = 0; i < 140; i++)
            {
                float a = i * 2.399f, r = Mathf.Lerp(78f + s.Wider, 122f + s.Wider, Mathf.Repeat(i * 0.618f, 1f)); var p = s.centre + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r; string kind = i % 3 == 0 ? "Kelp" : i % 3 == 1 ? Pick("FanCoral", "TubeCoral", "BrainCoral") : Pick("RockA", "RockB", "KelpBush");
                float k = kind == "Kelp" ? R(1.1f, 2f) : kind.StartsWith("Rock") ? R(2f, 5f) : R(2f, 4.4f); NoShadow(Model(kind, kind, veg, Ground(p) + Vector3.down * 0.3f, R(0f, 360f), k, kind.StartsWith("Kelp")));
            }

            // the skin of the bubble, and the sea behind it
            float br = shBall.bounds.extents.x; var mid = new Vector3(s.centre.x, 0f, s.centre.y);
            var size = new Vector3(s.Film + 3f, 50f, s.Film + 3f); var skin = Shape(shBall, "AirSkin", things, mid, size / br, Mat("AirSkin", "LanternCove/AirSkin")); NoShadow(skin);
            NoShadow(Shape(shBall, "DeepSea", things, mid + Vector3.up * 4f, new Vector3(131f + s.Wider, 126f + s.Wider, 131f + s.Wider) / br, Mat("DeepSea", "LanternCove/DeepSea")));
            town.Finish(last, table, skin.transform, size, folk.parent != null ? folk.parent : things);
            var u = new GameObject("Undersea").AddComponent<Undersea>(); u.transform.SetParent(things, false); u.ball = shBall; u.bubble = mBubble;
        }

        /// Everything UnderWreck needs to know, gathered while the village is built.
        class Town
        {
            public Transform things; public UnderWreck wreck; public readonly List<UnderWreck.Home> homes = new List<UnderWreck.Home>(); public readonly List<GameObject> standing = new List<GameObject>(), crated = new List<GameObject>();
            readonly List<MeshRenderer> bulbs = new List<MeshRenderer>(); readonly List<Transform> leans = new List<Transform>(); readonly List<Vector3> by = new List<Vector3>();
            Material dark;
            public MeshRenderer Bulb(GameObject g) { dark ??= Toon("CityLampOff", new Color(0.5f, 0.62f, 0.74f), rim: 0.35f, spec: 0.7f); var r = g.transform.Find("Glow").GetComponent<MeshRenderer>(); r.sharedMaterials = new[] { dark, mOutline }; NoShadow(r.gameObject); bulbs.Add(r); return r; }
            /// One of the small ones, hung at this point (on a little arm of its own if there is only a wall).
            public void Small(Transform on, Vector3 at, float yaw, bool arm)
            {
                var g = new GameObject("SmallLamp").transform; g.SetParent(on, false); g.localPosition = at; g.localRotation = Quaternion.Euler(0f, yaw, 0f); if (arm) Model("LampHook", "Arm", g, Vector3.zero); Bulb(Model("SmallLamp", "Lamp", g, arm ? new Vector3(0f, 0f, 0.36f) : Vector3.zero)); if (on.name != "LampString") standing.Add(g.gameObject);
            }
            public void Lean(Transform t, float by_) { float a = R(0f, 360f) * Mathf.Deg2Rad; leans.Add(t); by.Add(new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * by_); }
            public void Finish(GameObject last, Vector2 from, Transform skin, Vector3 size, Transform root)
            {
                bulbs.Sort((a, b) => Far(a, from).CompareTo(Far(b, from))); Bulb(last); if (bulbs.Count != 40) Debug.LogError("Under should have forty lamps, not " + bulbs.Count);
                var w = wreck; w.homes = homes.ToArray(); w.bulbs = bulbs.ToArray(); w.standing = standing.ToArray(); w.crated = crated.ToArray(); w.leans = leans.ToArray(); w.leanBy = by.ToArray(); w.skin = skin; w.skinSize = size; w.root = root; w.ball = shBall; w.dark = dark; w.puff = mPuff; w.shard = mVertex; w.shardMesh = ModelMeshes("Shard")[0];
                w.lit = Toon("CityLampOn", new Color(0.86f, 0.96f, 1f), rim: 0.1f, emission: new Color(0.75f, 1.15f, 1.5f)); w.halo = Mat("CityHalo", "LanternCove/Glow"); w.halo.SetColor("_Color", new Color(0.42f, 0.72f, 1f)); w.halo.SetFloat("_Power", 0.5f); w.fall = Mat("SeaFall", "LanternCove/CozyWaterfall"); w.fall.SetFloat("_Ink", 0.006f); w.flood = Mat("Flood", "LanternCove/Flood");
                foreach (var g in standing) g.SetActive(false); last.SetActive(false);
            }
            static float Far(MeshRenderer r, Vector2 from) { var c = r.bounds.center; return (new Vector2(c.x, c.z) - from).sqrMagnitude; }
        }

        /// The broken version of a house, standing in the same place, piece by piece (name_00, name_01 ...) and switched off.
        static UnderWreck.Home Wrecked(Town town, string key, string model, GameObject whole)
        {
            var g = new GameObject(model).transform; g.SetParent(whole.transform.parent, false); g.SetPositionAndRotation(whole.transform.position, whole.transform.rotation);
            var parts = ModelMeshes(model); parts.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            foreach (var m in parts) { var p = new GameObject(m.name); p.transform.SetParent(g, false); p.AddComponent<MeshFilter>().sharedMesh = m; p.AddComponent<MeshRenderer>().sharedMaterials = new[] { mVertex, mOutline }; var c = p.AddComponent<MeshCollider>(); c.sharedMesh = m; c.enabled = false; }
            g.gameObject.SetActive(false); return new UnderWreck.Home { key = key, whole = whole, pieces = g, track = model };
        }

        static GameObject Bell(Transform parent, Vector3 at, int chains)
        {
            var g = Model("DivingBell", "DivingBell", parent, at); var c = g.AddComponent<MeshCollider>(); c.sharedMesh = g.GetComponent<MeshFilter>().sharedMesh; var b = g.AddComponent<DivingBell>();
            b.hatch = Model("BellHatch", "Hatch", g.transform, new Vector3(-0.836f, 0f, 1.364f)).transform; for (int i = 0; i < chains; i++) Model("BellChain", "Chain", g.transform, new Vector3(0f, 3.92f + i * 1.5f, 0f)); return g;
        }
    }
}
