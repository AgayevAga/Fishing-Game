using System.Collections.Generic;
using System.Globalization;
using LanternCove;
using UnityEditor;
using UnityEngine;

namespace LanternCove.EditorTools
{
    /// Fathom, the great city under its glass (ArtSource/city.py, city_plan.py, city_ground.py). This writes down what stands where;
    /// CityBlocks puts the houses together when the game runs.
    public static partial class CoveSceneBuilder
    {
        static float Num(string s) => float.Parse(s, CultureInfo.InvariantCulture);
        static string[] Lines(string s) => s.Split('\n');
        static Color32 Hue(string[] of, int i) { var c = Color.white; if (i >= 0) ColorUtility.TryParseHtmlString(of[i], out c); return c; }
        static Mesh CityMesh(string file, string name) { foreach (var m in ModelMeshes("City/" + file)) if (m.name == name) return m; return null; }

        static Material CityMat(string name, float mode)
        {
            var m = Mat(name, "LanternCove/CityToon"); m.SetTexture("_Detail", DetailArt); m.SetFloat("_DetailStrength", mode > 0f ? 0.7f : 0.45f); m.SetFloat("_DetailMode", mode); m.SetFloat("_AmbientStrength", 0.7f); m.SetFloat("_VertexColorAmount", 1f); return m;
        }
        /// A model of the kit that stands for itself (what moves, and what is as big as the town).
        static Transform CityModel(string file, Transform parent, Vector3 at, float yaw, Material body, Material lit, bool line)
        {
            var g = new GameObject(file).transform; g.SetParent(parent, false); g.position = at; g.eulerAngles = new Vector3(0f, yaw, 0f);
            foreach (var m in ModelMeshes("City/" + file))
            {
                bool shine = m.name.EndsWith("_Window"), film = m.name.EndsWith("_Bubble"); var p = new GameObject(m.name); p.transform.SetParent(g, false); p.AddComponent<MeshFilter>().sharedMesh = m;
                p.AddComponent<MeshRenderer>().sharedMaterials = film ? new[] { mBubble } : shine ? new[] { lit } : line ? new[] { body, mOutline } : new[] { body }; if (film || shine) NoShadow(p);
            }
            return g;
        }

        static void CityIsle(Isle s, Transform things, Transform veg, Transform folk, Vector2 v, List<Light> lanterns)
        {
            var mid = s.Centre3; Vector2 W(float x, float y) => s.World(x, y); Vector3 P(float x, float y, float h) { var w = s.World(x, y); return new Vector3(w.x, h, w.y); }
            var town = new GameObject("Fathom").transform; town.SetParent(things, false);
            Material body = CityMat("CityToon", 0f), ground = CityMat("CityGround", 4f), lit = Mat("CityLit", "LanternCove/CityLit"), halo = Mat("CityHalo", "LanternCove/CityHalo");

            // the ground, the rail, the ribs of the glass, the pipes with the sea in them
            CityModel("CityGround", town, mid, s.Yaw, ground, lit, false);
            var floor = new GameObject("CityFloor"); floor.transform.SetParent(town, false); floor.transform.position = mid; floor.transform.eulerAngles = new Vector3(0f, s.Yaw, 0f); foreach (var m in ModelMeshes("City/CityFloor")) floor.AddComponent<MeshCollider>().sharedMesh = m;
            CityModel("CityRail", town, mid, s.Yaw, body, lit, true); CityModel("CityGlass", town, mid, s.Yaw, body, lit, true); CityModel("CityPipes", town, mid, s.Yaw, body, lit, true);

            // the houses and everything in the streets
            var kit = new List<CityBlocks.Piece>(); var at = new Dictionary<string, int>(); var puts = new List<CityBlocks.Put>();
            foreach (var line in Lines(CityPlan.Things))
            {
                var a = line.Trim().Split(' '); if (a.Length < 10) continue; string n = a[0];
                if (!at.TryGetValue(n, out int k)) { at[n] = k = kit.Count; string l = n + "_L"; kit.Add(new CityBlocks.Piece { name = n, hi = CityMesh(n, n), hiLit = CityMesh(n, n + "_Window"), lo = CityMesh(l, l), loLit = CityMesh(l, l + "_Window"), air = n is "Laundry" or "Bunting" || n.StartsWith("Sign") }); if (kit[k].hi == null || kit[k].lo == null) throw new System.Exception("City kit piece without a body: " + n); }
                float x = Num(a[1]), y = Num(a[2]), h = Num(a[3]); int wall = int.Parse(a[8]), acc = int.Parse(a[9]);
                puts.Add(new CityBlocks.Put { piece = k, at = P(x, y, h), yaw = s.Yaw + Num(a[4]), size = new Vector3(Num(a[5]), Num(a[6]), Num(a[7])), street = n.StartsWith("Lock") ? 0f : CityLand.Inland(new Vector2(x, y)) > 0f ? CityLand.Street(new Vector2(x, y)) : CityLand.Low, wall = Hue(CityPlan.Walls, wall), accent = Hue(CityPlan.Accents, acc) });
            }
            var blocks = new GameObject("Blocks").AddComponent<CityBlocks>(); blocks.transform.SetParent(town, false); blocks.kit = kit.ToArray(); blocks.puts = puts.ToArray(); blocks.body = body; blocks.lit = lit; blocks.outline = mOutline;

            // the lamps
            var lamps = new List<Vector4>(); foreach (var line in Lines(CityPlan.Lamps)) { var a = line.Trim().Split(' '); if (a.Length > 3) lamps.Add(new Vector4(Num(a[0]), Num(a[2]), Num(a[1]), Num(a[3]))); }
            var power = new GameObject("CityLights").AddComponent<CityLights>(); power.transform.SetParent(town, false); power.lamps = lamps.ToArray(); power.halo = halo; power.lit = lit;

            // the lock, the tram, the crowd, the fish in the pipes
            var door = CityModel("LockDoor", town, P(0f, -139.4f, 10.5f), s.Yaw, body, lit, true); var gate = new GameObject("LockGate").transform; gate.SetParent(town, false); gate.SetPositionAndRotation(mid, Quaternion.Euler(0f, s.Yaw, 0f)); var roll = new GameObject("Roll").transform; roll.SetParent(gate, false); roll.SetPositionAndRotation(door.position, door.rotation); door.SetParent(roll, true); gate.gameObject.AddComponent<LockGate>().door = roll;
            var tram = new GameObject("Tram").AddComponent<CityTram>(); tram.transform.SetParent(town, false); tram.cars = new Transform[4]; for (int i = 0; i < 4; i++) tram.cars[i] = CityModel("TramCar", tram.transform, P(0f, 104.6f, 14.1f), 0f, body, lit, true);
            var life = new GameObject("Life").AddComponent<CityLife>(); life.transform.SetParent(town, false); life.body = body; life.outline = mOutline; life.people = System.Array.ConvertAll(new[] { "WalkerCrab", "WalkerOcto", "WalkerHorse", "WalkerJelly", "WalkerFish" }, n => CityMesh(n, n));
            var ways = new List<CityLife.Way>(); foreach (var line in Lines(CityPlan.Walks)) { var a = line.Trim().Split(' '); if (a.Length < 5) continue; var w = new CityLife.Way { wide = Num(a[0]), line = new Vector3[(a.Length - 1) / 2] }; for (int i = 0; i < w.line.Length; i++) { float x = Num(a[1 + i * 2]), y = Num(a[2 + i * 2]); w.line[i] = P(x, y, CityLand.Street(new Vector2(x, y))); } ways.Add(w); } life.walks = ways.ToArray();
            ways.Clear(); foreach (var line in Lines(CityPlan.Tubes)) { var a = line.Trim().Split(' '); if (a.Length < 6) continue; var w = new CityLife.Way { line = new Vector3[a.Length / 3] }; for (int i = 0; i < w.line.Length; i++) w.line[i] = P(Num(a[i * 3]), Num(a[i * 3 + 1]), Num(a[i * 3 + 2])); ways.Add(w); } life.pipes = ways.ToArray();

            // the shop, the workbench, the chest and the bin
            var shopAt = W(-14.2f, -55.5f); float look = YawTo(shopAt, v); var seller = Folk(folk, s.seller, shopAt + Dir2(look) * -0.55f, look, 1.05f, Villager.Habit.Stand); seller.transform.position += Vector3.up * 0.2f; var sells = seller.gameObject.AddComponent<Merchant>(); sells.merchantName = s.seller; sells.body2 = seller; sells.talkRadius = 4.1f;
            var bench = W(14.4f, -56f); var b = BuildBooth(things, bench, YawTo(bench, v), ZoneKind.Shack, lanterns); var z = b.gameObject.AddComponent<MarketZone>(); z.kind = ZoneKind.Shack; z.color = ZoneColor(ZoneKind.Shack); z.font = TitleFont;
            PutChest(things, W(9.6f, -50.6f), YawTo(W(9.6f, -50.6f), v)); PutBin(things, W(-9.5f, -51f));

            // the people with names
            Villager Who(string who, float x, float y, float yaw, float tall, Villager.Habit habit, float speed = 1.1f, params Vector2[] path)
            {
                if (!System.IO.File.Exists(ModelDir + "Folk/" + who + ".fbx")) { Debug.LogWarning("Fathom: nobody made " + who + " yet"); return null; }
                return Folk(folk, who, W(x, y), s.Yaw + yaw, tall, habit, speed, path);
            }
            var dorsa = Who("Dorsa", -39.75f, -42.83f, 78.2f, 1.12f, Villager.Habit.Stand); if (dorsa != null) dorsa.transform.position += Vector3.up * 0.2f;       // behind her counter, the saddle on the wall at her back
            var bosun = Who("Bosun", -1.9f, -124.5f, 40f, 1.2f, Villager.Habit.Stand); if (bosun != null) { var p = bosun.transform.position; p.y = CityLand.Low; bosun.transform.position = p; }      // on the pier, which is not land
            Who("Ori", 5.5f, 25.5f, 200f, 0.9f, Villager.Habit.Stand); Who("Sepia", 3.4f, 62.6f, 190f, 1.15f, Villager.Habit.Stand); Who("Tank", -31.4f, -46.6f, 300f, 1.25f, Villager.Habit.Stand); Who("Quill", 10.8f, -73.6f, 250f, 1f, Villager.Habit.Stand);
            Who("Pip", -5f, -72f, 90f, 0.6f, Villager.Habit.Play, 2.4f, W(-5f, -72f), W(4f, -76f), W(9f, -68f), W(3f, -70.5f)); Who("Dot", 6f, -78f, 0f, 0.62f, Villager.Habit.Play, 2.2f, W(6f, -78f), W(-3f, -76.5f), W(-8f, -69f), W(-2f, -71f));

            // the skin of the air, and the sea behind it
            float br = shBall.bounds.extents.x; NoShadow(Shape(shBall, "AirSkin", things, mid, new Vector3(144.5f, 100.5f, 144.5f) / br, Mat("AirSkin", "LanternCove/AirSkin"))); NoShadow(Shape(shBall, "DeepSea", things, mid + Vector3.up * 4f, new Vector3(330f, 300f, 330f) / br, Mat("DeepSea", "LanternCove/DeepSea")));
            var u = new GameObject("Undersea").AddComponent<Undersea>(); u.transform.SetParent(things, false); u.ball = shBall; u.bubble = mBubble; u.isle = s.id;
        }
    }
}
