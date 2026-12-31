using System.Collections.Generic;
using System.Globalization;
using LanternCove;
using UnityEditor;
using UnityEngine;

namespace LanternCove.EditorTools
{
    /// Thunder Isle. Where things stand comes from VoltPlan (written by ArtSource/volt_plan.py, which also walks the island);
    /// here they get their materials, their colliders, their lights and the people.
    public static partial class CoveSceneBuilder
    {
        static Material mVoltSpark, mVoltBulb;
        static readonly HashSet<string> VoltLeafy = new HashSet<string> { "VoltTreeA", "VoltTreeB", "VoltTreeC", "VoltBush", "VoltReed", "VoltFern", "VoltFlowers", "VoltBanner" };

        static void VoltIsle(Isle s, Transform things, Transform veg, Transform folk, Vector2 v, List<Light> lanterns)
        {
            Color violet = new Color(0.82f, 0.7f, 1f);
            mVoltSpark = Toon("VoltSpark", violet, rim: 0.2f, vcol: 0.6f, wind: 0.35f, emission: new Color(0.5f, 0.36f, 0.95f) * 0.5f, ambient: 0.7f);
            mVoltBulb = Toon("VoltBulb", Palette.Lantern, rim: 0.3f, vcol: 1f, wind: 0.35f, emission: Palette.Lantern * 0.3f, ambient: 0.6f);
            // the shader lives in Shaders/, so a build only takes it along through this material
            var bolt = Mat("VoltBolt", "LanternCove/VoltBolt"); var cloud = Toon("VoltCloud", new Color(0.72f, 0.64f, 0.9f), rim: 0.35f, vcol: 0.7f, emission: Color.black, ambient: 0.7f, shadowTint: new Color(0.5f, 0.44f, 0.74f), ramp: 0.2f);

            Transform Part(Transform parent, string name, bool melt)
            {
                var t = new GameObject(name).transform; t.SetParent(parent, false); t.position = s.Centre3; if (melt) t.gameObject.AddComponent<StaticMerge>(); return t;
            }
            var town = Part(things, "VoltTown", true); var solid = Part(things, "VoltSolids", false); var green = Part(veg, "VoltGreen", true); var small = Part(veg, "VoltSmall", true); small.GetComponent<StaticMerge>().goneBeyond = 52f; small.GetComponent<StaticMerge>().square = 22f;
            var lamps = new List<Light>(); var posts = new List<Vector3>(); var gaps = new List<Vector3>(); var towers = new List<Vector3>(); Vector3 step = Vector3.zero, across = Vector3.right;
            Vector3 At(Vector2 l, float h) { var p = s.World(l.x, l.y); return new Vector3(p.x, h, p.y); }
            float High(Vector2 l) { var p = s.World(l.x, l.y); return Island.Height(p.x, p.y); }

            foreach (var t in VoltPlan.Things)
            {
                var l = new Vector2(t.x, t.y); float h = (float.IsNaN(t.h) ? High(l) : t.h) - t.sink; var at = At(l, h); bool leafy = VoltLeafy.Contains(t.m);
                var g = VoltModel(t.m, leafy ? t.m is "VoltFern" or "VoltFlowers" or "VoltReed" or "VoltBush" ? small : green : town, at, s.Yaw + t.yaw, t.k, leafy); VoltSolid(t.m, solid, g.transform);
                Vector3 On(float x, float y, float z) => g.transform.TransformPoint(new Vector3(x, y, z));
                if (t.lamp == 2) lamps.Add(VoltLight(solid, On(0f, 2.2f, 0.7f), 10f)); else if (t.lamp == 3) lamps.Add(VoltLight(solid, On(0f, 1.2f, 0f), 8f));
                switch (t.m)
                {
                    case "VoltWall3": case "VoltWall6": foreach (float x in new[] { -1.015f, 1.015f }) posts.Add(On(x, 1.05f, -0.02f)); break;
                    case "VoltGate": gaps.Add(On(-0.42f, 5.4f, 0f)); gaps.Add(On(0.42f, 5.4f, 0f)); break;
                    case "VoltCoil": towers.Add(On(0f, VoltPlaces.CoilTall, 0f)); break;
                    case "VoltStepsA": step = On(0f, 3f * 2.6f / 9f, 5.2f - 2.5f * 5.2f / 9f); across = g.transform.right * 3f; break;       // the third of nine
                }
                Claim(s.World(l.x, l.y), t.m.StartsWith("VoltHouse") ? 5f : t.m == "VoltSpire" ? 9f : 1f);
            }
            // a spark runs along a rail from neighbour to neighbour: the posts in rows, each row from west to east
            posts.Sort((a, b) => { var p = s.Local(a.x, a.z); var q = s.Local(b.x, b.z); int c = Mathf.RoundToInt(a.y).CompareTo(Mathf.RoundToInt(b.y)); return c != 0 ? c : p.x.CompareTo(q.x); });

            // the wires and the sea cable were made in the island's own frame
            var wires = VoltModel("VoltWires", town, s.Centre3, s.Yaw, 1f, true); foreach (var r in wires.GetComponentsInChildren<MeshRenderer>()) r.sharedMaterials = new[] { r.name == "Glow" ? mVoltBulb : mVertexWind }; NoShadow(wires);
            VoltSolid("VoltCable", solid, VoltModel("VoltCable", town, s.Centre3, s.Yaw, 1f, false).transform);

            // the dock
            var dockAt = s.World(0f, s.DockY); SmallDock(things, new Vector3(dockAt.x, 0f, dockAt.y), 12, lanterns).rotation = Quaternion.Euler(0f, s.Yaw, 0f);
            for (float y = s.DockY - 1f; y < s.village.y; y += 2f) Claim(s.World(0f, y), 2.8f);

            // the shop, the workbench, the chest and the bin
            var shopAt = s.World(-9.6f, -42.6f); float face = YawTo(shopAt, s.World(0f, -45.5f));
            var stall = VoltModel("VoltStall", things, Ground(shopAt), face, 1f, false); stall.name = "Shop"; var col = stall.AddComponent<BoxCollider>(); col.center = new Vector3(0f, 0.6f, 0.45f); col.size = new Vector3(3.2f, 1.2f, 1.1f);
            var seller = Folk(folk, s.seller, shopAt + Dir2(face) * -0.55f, face, 1.08f, Villager.Habit.Stand); seller.transform.position += Vector3.up * 0.2f;
            var m = seller.gameObject.AddComponent<Merchant>(); m.merchantName = s.seller; m.body2 = seller; m.talkRadius = 4.1f; Claim(shopAt, 4f);
            var bench = s.World(9.4f, -42.6f); var booth = BuildBooth(things, bench, YawTo(bench, s.World(0f, -45.5f)), ZoneKind.Shack, lanterns); var z = booth.gameObject.AddComponent<MarketZone>(); z.kind = ZoneKind.Shack; z.color = ZoneColor(ZoneKind.Shack); z.font = TitleFont; Claim(bench, 3.4f);
            PutChest(things, s.World(-4.9f, -52.6f), YawTo(s.World(-4.9f, -52.6f), v)); PutBin(things, s.World(6.8f, -53f));

            // the people
            Vector2 W(float x, float y) => s.World(x, y);
            Folk(folk, s.keeper, W(5.2f, -69f), s.Yaw + 160f, 1.35f, Villager.Habit.Work);
            Folk(folk, "Wick", W(-4f, -39.5f), s.Yaw + 180f, 0.95f, Villager.Habit.Stroll, 0.9f, W(-4f, -39.5f), W(-4.8f, -47.5f), W(4.8f, -47.8f), W(4f, -39.5f));
            Folk(folk, "Sable", W(-7.4f, -19.6f), s.Yaw + 180f, 1.05f, Villager.Habit.Stand);
            Folk(folk, "Tama", W(-19f, -69f), s.Yaw + 170f, 0.72f, Villager.Habit.Play, 1.6f, W(-19f, -69f), W(-26f, -67.5f), W(-23f, -70.5f));

            // the beetles: a dark back and a lamp behind
            var swarm = Part(things, "Beetles", false); var bugs = new List<Transform>(); var shell = Toon("VoltBeetle", new Color(0.24f, 0.17f, 0.34f), rim: 0.4f, spec: 0.5f);
            foreach (var p in new[] { new Vector2(-48f, -2f), new Vector2(-53f, -1f), new Vector2(-46f, 7f), new Vector2(-51f, 10f), new Vector2(-42f, 18f), new Vector2(-33f, 28f), new Vector2(0.6f, -13f), new Vector2(-10f, -60f), new Vector2(60f, 6f), new Vector2(-40f, -25f) })
            {
                var b = new GameObject("Beetle").transform; b.SetParent(swarm, false); b.position = At(p, High(p) + 1.7f);
                foreach (var (name, at, size, mat) in new[] { ("Shell", new Vector3(0f, 0.02f, 0.04f), new Vector3(0.1f, 0.08f, 0.13f), shell), ("Lamp", new Vector3(0f, -0.01f, -0.05f), new Vector3(0.1f, 0.09f, 0.12f), mVoltBulb) })
                { var q = new GameObject(name); q.transform.SetParent(b, false); q.transform.localPosition = at; q.transform.localScale = size; q.AddComponent<MeshFilter>().sharedMesh = shBallLow; q.AddComponent<MeshRenderer>().sharedMaterial = mat; NoShadow(q); }
                bugs.Add(b);
            }

            lanterns.AddRange(lamps);
            var life = things.gameObject.AddComponent<VoltLife>(); life.posts = posts.ToArray(); life.gaps = gaps.ToArray(); life.lamps = lamps.ToArray(); life.beetles = bugs.ToArray(); life.step = step; life.stepAcross = across;

            // the sky belongs to the world, not to the island's things: it must go on when those are asleep
            var sky = new GameObject("VoltSky").AddComponent<VoltSky>(); sky.transform.SetParent(things.parent, false);
            sky.bolt = bolt; sky.spark = mVoltSpark; sky.bulbs = mVoltBulb; sky.cloud = cloud; sky.dot = MatParticle("FxDot", MakeTexture("DotTex", false), true); sky.towers = towers.ToArray(); sky.clouds = new[] { ModelMeshes("VoltCloud")[0], ModelMeshes("VoltCloudB")[0] };
            VoltNine(s, things, folk, lanterns);
        }

        /// Model(), with one layer more: _Spark is the violet light that follows the storm.
        static GameObject VoltModel(string model, Transform parent, Vector3 at, float yaw, float scale, bool leafy)
        {
            var go = new GameObject(model); go.transform.SetParent(parent, false); go.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f)); go.transform.localScale = Vector3.one * scale;
            foreach (var m in ModelMeshes(model))
            {
                bool glow = m.name.EndsWith("_Glow"), window = m.name.EndsWith("_Window"), spark = m.name.EndsWith("_Spark"); var part = go;
                if (glow || window || spark) { part = new GameObject(glow ? "Glow" : window ? "Window" : "Spark"); part.transform.SetParent(go.transform, false); }
                part.AddComponent<MeshFilter>().sharedMesh = m;
                part.AddComponent<MeshRenderer>().sharedMaterials = spark ? new[] { mVoltSpark } : window ? new[] { mWindow } : glow ? new[] { mLantern, mOutline } : leafy ? new[] { mVertexWind, mOutlineFoliage } : new[] { mVertex, mOutline };
                if (part != go) NoShadow(part);
            }
            return go;
        }

        static Light VoltLight(Transform parent, Vector3 at, float range)
        {
            var l = new GameObject("LampLight").AddComponent<Light>(); l.transform.SetParent(parent, false); l.transform.position = at; l.type = LightType.Point; l.color = Palette.Lantern; l.range = range; l.intensity = 0.2f; l.shadows = LightShadows.None; return l;
        }

        /// The colliders of one thing, from the words in VoltPlan.Solid.
        static void VoltSolid(string model, Transform parent, Transform like)
        {
            if (!VoltPlan.Solid.TryGetValue(model, out var words)) return;
            var g = new GameObject(model); g.transform.SetParent(parent, false); g.transform.SetPositionAndRotation(like.position, like.rotation); g.transform.localScale = like.localScale;
            foreach (var one in words.Split(';'))
            {
                var w = one.Split(' '); float F(int i) => float.Parse(w[i], CultureInfo.InvariantCulture);
                switch (w[0])
                {
                    case "b":
                        var host = g; if (F(7) != 0f) { host = new GameObject("Ramp"); host.transform.SetParent(g.transform, false); host.transform.localPosition = new Vector3(F(1), F(2), F(3)); host.transform.localEulerAngles = new Vector3(F(7), 0f, 0f); }
                        var b = host.AddComponent<BoxCollider>(); b.center = host == g ? new Vector3(F(1), F(2), F(3)) : Vector3.zero; b.size = new Vector3(F(4), F(5), F(6)); break;
                    case "c": var c = g.AddComponent<CapsuleCollider>(); c.radius = F(1); c.height = F(2) + F(1); c.center = Vector3.up * (F(2) * 0.5f); break;
                    case "d": // a round slab: radius, bottom, top
                        var d = new GameObject("Round").AddComponent<MeshCollider>(); d.transform.SetParent(g.transform, false); d.transform.localPosition = Vector3.up * ((F(2) + F(3)) * 0.5f); d.transform.localScale = new Vector3(F(1) * 2f, (F(3) - F(2)) * 0.5f, F(1) * 2f); d.sharedMesh = Resources.GetBuiltinResource<Mesh>("Cylinder.fbx"); d.convex = true; break;
                    default: var m = g.AddComponent<MeshCollider>(); var mesh = like.GetComponent<MeshFilter>().sharedMesh; m.sharedMesh = w[0] == "h" ? Hull(mesh) : mesh; m.convex = w[0] == "h"; break;
                }
            }
        }
    }
}
