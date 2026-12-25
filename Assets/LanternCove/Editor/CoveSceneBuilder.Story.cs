using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace LanternCove.EditorTools
{
    /// The user's story in the world: the fire dream's stage (far out of sight), the map table in the
    /// village, Dune Isle with its dry oasis and sand pit, and the Library islet.
    public static partial class CoveSceneBuilder
    {
        // ------------------------------------------------------------------ people without a life of their own

        /// A folk.py model as loose parts under "Rig", for scenes: no Villager brain.
        static Transform Puppet(Transform parent, string who, Vector3 localPos, float yaw, float tall = 1f)
        {
            var go = new GameObject(who).transform;
            go.SetParent(parent, false);
            go.localPosition = localPos; go.localEulerAngles = new Vector3(0f, yaw, 0f); go.localScale = Vector3.one * tall;
            var rig = new GameObject("Rig").transform; rig.SetParent(go, false);
            var mat = FolkSkin(who);
            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(ModelDir + "Folk/" + who + ".fbx");
            if (fbx == null) throw new System.Exception("Model missing: " + who + " (run ArtSource/folk.py)");
            Transform head = null, blink = null;
            foreach (var mf in fbx.GetComponentsInChildren<MeshFilter>())
            {
                string n = mf.sharedMesh.name; n = n.Substring(n.IndexOf('_') + 1);
                var part = new GameObject(n).transform;
                part.SetParent(rig, false);
                part.localPosition = fbx.transform.InverseTransformPoint(mf.transform.position);
                part.gameObject.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
                part.gameObject.AddComponent<MeshRenderer>().sharedMaterials = new[] { mat, mOutline };
                if (n == "Head") head = part; if (n == "Blink") blink = part;
            }
            if (blink != null) { if (head != null) blink.SetParent(head, true); blink.gameObject.SetActive(false); }
            return go;
        }

        // ------------------------------------------------------------------ the fire dream

        static readonly Vector3 DreamAt = new Vector3(-1600f, 40f, -1600f);

        static void BuildDream(Transform world)
        {
            var root = new GameObject("DreamSet").transform;
            root.SetParent(world, false);
            root.position = DreamAt;
            var earth = Toon("DreamEarth", new Color(0.32f, 0.22f, 0.16f), rim: 0.1f);
            var sand = Toon("DreamSand", new Color(0.5f, 0.38f, 0.26f), rim: 0.1f);
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube); Object.DestroyImmediate(ground.GetComponent<Collider>());
            ground.name = "Ground"; ground.transform.SetParent(root, false);
            ground.transform.localPosition = new Vector3(0f, -0.5f, 0f); ground.transform.localScale = new Vector3(120f, 1f, 120f);
            ground.GetComponent<Renderer>().sharedMaterial = earth;
            var shore = GameObject.CreatePrimitive(PrimitiveType.Cube); Object.DestroyImmediate(shore.GetComponent<Collider>());
            shore.name = "Shore"; shore.transform.SetParent(root, false);
            shore.transform.localPosition = new Vector3(0f, -0.49f, 16f); shore.transform.localScale = new Vector3(120f, 1f, 14f);
            shore.GetComponent<Renderer>().sharedMaterial = sand;

            // Besbu: a ring of little houses, burning
            var fires = new List<Transform>();
            foreach (var (m, x, z, yaw) in new[] { ("CottageA", -7.5f, 5f, 70f), ("CottageB", 8.5f, 6.5f, -60f), ("CottageC", -6f, -6.5f, 140f), ("CottageA", 7f, -5.5f, 220f), ("HutA", -13f, 12f, 40f), ("CottageB", 13f, 13f, -30f), ("HutA", -2f, -12f, 180f) })
            {
                var h = Model(m, m, root, new Vector3(x, 0f, z), yaw);
                var f = new GameObject("Fire").transform;
                f.SetParent(root, false);
                f.localPosition = new Vector3(x, 3.6f, z);
                var l = new GameObject("FireLight").AddComponent<Light>();
                l.transform.SetParent(f, false); l.transform.localPosition = new Vector3(0f, 1.5f, 0f);
                l.type = LightType.Point; l.color = new Color(1f, 0.5f, 0.2f); l.range = 20f; l.intensity = 7f; l.shadows = LightShadows.None;
                fires.Add(f);
            }
            var boat = Model("Rowboat", "Boat", root, new Vector3(0.6f, 0f, 14f), 0f).transform;

            var set = root.gameObject.AddComponent<DreamSet>();
            set.mom = Puppet(root, "Mom", new Vector3(0.25f, 0f, 2.1f), 180f);
            set.takerA = Puppet(root, "TakerA", new Vector3(-1.35f, 0f, 3.3f), 10f);
            set.takerB = Puppet(root, "TakerB", new Vector3(1.9f, 0f, 3.4f), -10f);
            set.boat = boat;
            set.fires = fires.ToArray();

            var eye = new GameObject("DreamEye").AddComponent<Camera>();
            eye.transform.SetParent(root, false);
            eye.transform.localPosition = new Vector3(0f, 0.85f, 0f);
            eye.fieldOfView = 62f; eye.nearClipPlane = 0.05f; eye.farClipPlane = 220f;
            eye.clearFlags = CameraClearFlags.SolidColor; eye.backgroundColor = new Color(0.2f, 0.07f, 0.04f);
            eye.depth = 5f;
            eye.enabled = false;
            set.eye = eye;
        }

        // ------------------------------------------------------------------ the map table

        static void MapTableProp(Vector2 at, float yaw)
        {
            var parent = dressRoot != null ? dressRoot : GameObject.Find("LanternVillage").transform;
            var root = new GameObject("MapTable").transform;
            root.SetParent(parent, false);
            root.position = Ground(at); root.eulerAngles = new Vector3(0f, yaw, 0f);
            var wood = Toon("TableWood", new Color(0.66f, 0.45f, 0.28f), rim: 0.2f);
            GameObject Box(string n, Vector3 p, Vector3 s, Material m)
            {
                var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = n;
                g.transform.SetParent(root, false); g.transform.localPosition = p; g.transform.localScale = s;
                g.GetComponent<Renderer>().sharedMaterials = new[] { m, mOutline };
                return g;
            }
            Box("Top", new Vector3(0f, 0.86f, 0f), new Vector3(1.9f, 0.09f, 1.25f), wood);
            foreach (var (x, z) in new[] { (-0.82f, -0.5f), (0.82f, -0.5f), (-0.82f, 0.5f), (0.82f, 0.5f) })
                Object.DestroyImmediate(Box("Leg", new Vector3(x, 0.41f, z), new Vector3(0.1f, 0.82f, 0.1f), wood).GetComponent<Collider>());
            var chart = GameObject.CreatePrimitive(PrimitiveType.Quad); chart.name = "Chart";
            Object.DestroyImmediate(chart.GetComponent<Collider>());
            chart.transform.SetParent(root, false);
            chart.transform.localPosition = new Vector3(0f, 0.912f, 0f); chart.transform.localEulerAngles = new Vector3(90f, 0f, 1.5f);
            chart.transform.localScale = new Vector3(1.72f, 1.13f, 1f);
            var m = Mat("SeaChart", "Universal Render Pipeline/Unlit");
            m.SetColor("_BaseColor", Color.white);
            chart.GetComponent<Renderer>().sharedMaterial = m;
            // a pebble on each corner so it doesn't blow away
            foreach (var (x, z) in new[] { (-0.8f, -0.5f), (0.8f, 0.5f) })
                Object.DestroyImmediate(Box("Pebble", new Vector3(x, 0.94f, z), new Vector3(0.12f, 0.06f, 0.1f), Toon("Pebble", new Color(0.55f, 0.55f, 0.6f))).GetComponent<Collider>());
            root.gameObject.AddComponent<MapTable>().chart = chart.GetComponent<Renderer>();
            Claim(at, 1.8f);
        }

        // ------------------------------------------------------------------ Dune Isle

        static void SandHomes(Isle s, Transform things, Transform veg, Transform folk, Vector2 v, List<Light> lanterns)
        {
            Vector2 L(float x, float y) => s.World(s.village + new Vector2(x, y));
            foreach (var (x, y) in new[] { (-15f, 10f), (16f, -4f), (-16.5f, -6f), (14f, 12f) })
            {
                var p = L(x, y); float yaw = YawTo(p, v);
                Solid("HutA", things, p, yaw, 1f, 0.12f, 4.6f);
                Claim(p + Dir2(yaw) * 4f, 2f);
            }
            foreach (var (x, y) in new[] { (-3.6f, 5.2f), (4.6f, 6.4f), (-2.6f, -8.6f), (3.4f, -6.8f) }) { lanterns.Add(Torch(things, L(x, y))); Claim(L(x, y), 0.8f); }
            // the oasis: its old well, dry now
            Solid("Well", things, L(0f, 12f), s.Yaw + 180f, 1.1f, 0.1f, 2.4f, true);
            foreach (var (x, y) in new[] { (-7f, 13f), (6f, 15f), (-9f, 16f), (8.5f, 11f) }) Model("Pot", "Pot", things, Ground(L(x, y)), R(0f, 360f), R(0.9f, 1.2f));
            // the pool behind it: cracked mud, until the Dune Worm is gone
            var pool = L(Island.Oasis.x, Island.Oasis.y); var oasis = new GameObject("Oasis").transform; oasis.SetParent(things, false); oasis.position = Ground(pool) + Vector3.up * 0.02f;
            var dry = Shape(shCyl, "DryPool", oasis, Vector3.zero, new Vector3(8.6f, 0.1f, 8.6f), Toon("DryMud", new Color(0.62f, 0.44f, 0.3f), rim: 0.1f));
            var full = new GameObject("FullPool"); full.transform.SetParent(oasis, false);
            Shape(shCyl, "Water", full.transform, new Vector3(0f, 0.05f, 0f), new Vector3(8.6f, 0.12f, 8.6f), Toon("OasisWater", new Color(0.3f, 0.78f, 0.86f), rim: 0.5f, spec: 0.7f));
            Shape(shCyl, "Shine", full.transform, new Vector3(-0.6f, 0.07f, 0.5f), new Vector3(5.6f, 0.12f, 5.2f), Toon("OasisShine", new Color(0.5f, 0.9f, 0.92f), rim: 0.5f, spec: 0.7f));
            for (int i = 0; i < 5; i++) { float q = i * 1.3f; Shape(shCyl, "Lily", full.transform, new Vector3(Mathf.Cos(q) * 2.9f, 0.13f, Mathf.Sin(q) * 2.7f), new Vector3(0.8f, 0.03f, 0.8f), mLeaf, default, true); }
            full.SetActive(false);
            for (int i = 0; i < 13; i++) { float q = i * Mathf.PI * 2f / 13f; var o = pool + new Vector2(Mathf.Cos(q), Mathf.Sin(q)) * 4.4f; Model(Pick("RockA", "RockB", "RockC"), "Edge", things, Ground(o) + Vector3.down * 0.08f, R(0f, 360f), R(0.45f, 0.75f)); }
            Claim(pool, 5.4f);
            var back = things.gameObject.AddComponent<WhenDone>(); back.key = "dune"; back.show = new[] { full }; back.hide = new[] { dry };
            // the sand pit: old stones round the rim
            var pit = s.World(Island.SandPit);
            Solid("RuinArch", things, s.World(Island.SandPit + new Vector2(0f, -15f)), YawTo(s.World(Island.SandPit + new Vector2(0f, -15f)), pit), 1.1f, 0.25f, 3.4f);
            Solid("Totem", things, s.World(Island.SandPit + new Vector2(-14f, -4f)), YawTo(s.World(Island.SandPit + new Vector2(-14f, -4f)), pit), 1f, 0.2f, 1.8f, true);
            Solid("Totem", things, s.World(Island.SandPit + new Vector2(13f, 3f)), YawTo(s.World(Island.SandPit + new Vector2(13f, 3f)), pit), 1.1f, 0.2f, 1.8f, true);
            Claim(pit, 15f);

            Scatter(s, 22, 1.3f, 5f, 0.5f, 3.6f, (p, h) => h > 0.4f && Vector2.Distance(s.Local(p.x, p.y), s.village) < 30f, (p, h) =>
            {
                var t = Model("Palm", "Palm", veg, Ground(p) + Vector3.down * 0.1f, R(0f, 360f), R(0.95f, 1.35f), true); Trunk(t, 0.3f, 3f); Claim(p, 1.3f);
            });
            Scatter(s, 24, 0.8f, 5f, 2f, 4f, (p, h) => h > 0.3f, (p, h) => { float k = R(0.8f, 2.4f); Solid(Pick("RockA", "RockB", "RockC"), things, p, R(0f, 360f), k, 0.15f * k, k * 0.8f, true); });
            Scatter(s, 18, 0.8f, 4f, 3f, 3f, (p, h) => h > 0.6f, (p, h) => { Detail(Model("BushB", "Bush", veg, Ground(p) + Vector3.down * 0.15f, R(0f, 360f), R(0.6f, 0.9f), true)); Claim(p, 0.7f); });
        }

        // ------------------------------------------------------------------ the Library islet

        static void LibraryIsle(Isle s, Transform things, Transform veg, Transform folk, List<Light> lanterns)
        {
            var top = s.World(0f, 6f);
            // the library (ArtSource/isles.py), its door facing the dock
            var lib = Model("Library", "Library", things, Ground(top) + Vector3.down * 0.25f, s.Yaw + 180f);
            var col = lib.AddComponent<CapsuleCollider>(); col.center = new Vector3(0f, 3f, 0f); col.radius = 3.8f; col.height = 7f;
            var lamp = new GameObject("DoorLight").AddComponent<Light>();
            lamp.transform.SetParent(lib.transform, false); lamp.transform.localPosition = new Vector3(0f, 2.9f, 4.3f);
            lamp.type = LightType.Point; lamp.color = Palette.Lantern; lamp.range = 8f; lamp.intensity = 0.3f; lamp.shadows = LightShadows.None;
            lanterns.Add(lamp);
            Claim(top, 6f);
            // Morrow the librarian. You think the place is empty, until you wake up under a blanket
            var hide = new GameObject("Librarian"); hide.transform.SetParent(folk, false); var m = Folk(hide.transform, "Morrow", s.World(2.6f, 0.2f), s.Yaw + 200f, 0.98f, Villager.Habit.Stand); hide.AddComponent<Shy>().who = m.gameObject;
            var door = new GameObject("BookDoor"); door.transform.SetParent(things, false); door.transform.position = Ground(s.World(0f, 1.2f)); door.AddComponent<BookDoor>();

            Scatter(s, 8, 1.3f, 5f, 0.5f, 3.6f, (p, h) => h > 0.4f, (p, h) =>
            {
                var t = Model("Palm", "Palm", veg, Ground(p) + Vector3.down * 0.1f, R(0f, 360f), R(0.9f, 1.2f), true); Trunk(t, 0.3f, 3f); Claim(p, 1.3f);
            });
            Scatter(s, 8, 0.8f, 4f, -2f, 3f, (p, h) => h > -1f && h < 1.2f, (p, h) => { float k = R(0.8f, 1.8f); Solid(Pick("RockA", "RockB", "RockC"), things, p, R(0f, 360f), k, 0.15f * k, k * 0.8f, true); });
        }

        // ------------------------------------------------------------------ the smoking rocks

        /// Where the fire fish live: black rocks with a red heart, south of Snowdrift Isle.
        static void SmokingRocks(Transform world, List<Light> lanterns)
        {
            var root = new GameObject("SmokingRocks").transform;
            root.SetParent(world, false); root.position = new Vector3(Isles.FireRock.x, 0f, Isles.FireRock.y);
            var hot = Toon("Lava", new Color(1f, 0.42f, 0.12f), rim: 0.6f);
            hot.SetColor("_EmissionColor", new Color(1.5f, 0.5f, 0.1f)); EditorUtility.SetDirty(hot);
            var black = Toon("BurntRock", new Color(0.3f, 0.24f, 0.28f), rim: 0.25f);
            foreach (var (m, x, z, k) in new[] { ("RockA", 0f, 0f, 5.2f), ("RockB", 5.2f, 2.2f, 3.6f), ("RockC", -4.6f, 3f, 3.9f), ("RockB", -1.8f, -5f, 3.2f), ("RockA", 9.5f, -4f, 1.9f), ("RockC", -9f, -3.4f, 2.2f) })
            {
                var g = Model(m, "Rock", root, new Vector3(x, -0.5f, z), R(0f, 360f), k);
                g.GetComponent<MeshRenderer>().sharedMaterials = new[] { black, mOutline };
                var mc = g.AddComponent<MeshCollider>(); mc.sharedMesh = Hull(g.GetComponent<MeshFilter>().sharedMesh); mc.convex = true;
            }
            foreach (var (x, y, z, k) in new[] { (0.4f, 0.25f, 2.9f, 1.9f), (2.7f, 0.3f, 0.6f, 1.6f), (-2.6f, 0.2f, 0.7f, 1.8f), (-0.6f, 0.25f, -2.8f, 1.6f), (3.4f, 0.2f, 4.2f, 1.3f), (7.4f, 0.2f, -1.4f, 1.7f), (-6.8f, 0.2f, -0.6f, 1.8f), (1.2f, 3.6f, 1.2f, 1f) })
                NoShadow(Shape(shBallLow, "Lava", root, new Vector3(x, y, z), new Vector3(k * 1.5f, k * 0.6f, k * 1.5f), hot));
            foreach (var (x, y, z) in new[] { (0f, 4f, 0f), (5f, 2.6f, 2f) })
            {
                var smoke = new GameObject("Smoke").AddComponent<SmokePuffs>(); smoke.transform.SetParent(root, false); smoke.transform.localPosition = new Vector3(x, y, z); smoke.transform.localScale = Vector3.one * 3f;
                smoke.puffMesh = shBallLow; smoke.puffMaterial = mPuff;
            }
            var l = new GameObject("LavaLight").AddComponent<Light>(); l.transform.SetParent(root, false); l.transform.localPosition = new Vector3(0f, 3f, 5f);
            l.type = LightType.Point; l.color = new Color(1f, 0.45f, 0.18f); l.range = 26f; l.intensity = 4f; l.shadows = LightShadows.None;
        }

        // ------------------------------------------------------------------ little secrets

        static EasterEgg Egg(Transform world, string id, string look, string text, Vector3 at, float yaw = 0f)
        {
            var g = new GameObject("Secret_" + id); g.transform.SetParent(world, false);
            g.transform.position = at; g.transform.eulerAngles = new Vector3(0f, yaw, 0f);
            var e = g.AddComponent<EasterEgg>(); e.id = id; e.look = look; e.text = text;
            return e;
        }

        /// A free bit of ground near a place, away from paths and everything already standing there.
        static Vector3 FreeSpot(Vector2 near, float from, float to)
        {
            for (int tries = 0; tries < 4000; tries++)
            {
                float a = R(0f, Mathf.PI * 2f), d = R(from, to); var p = near + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d;
                if (Reserved(p) || Island.Height(p.x, p.y) < 0.9f || Island.SlopeNormalY(p.x, p.y) < 0.9f || Island.PathDistance(p.x, p.y) < 3f) continue;
                bool crowd = false; for (int i = 0; i < dressPts.Count && !crowd; i++) crowd = (dressPts[i] - p).magnitude < dressRad[i] + 0.6f;
                if (crowd) continue;
                Claim(p, 1f);
                return Ground(p);
            }
            Debug.LogWarning("Lantern Cove: no free spot for a secret near " + near);
            return Ground(near);
        }

        static void BuildEggs(Transform world)
        {
            var root = new GameObject("Secrets").transform; root.SetParent(world, false);
            Isle I(string id) => Isles.Named(id);
            var yellow = Toon("Duck", new Color(1f, 0.82f, 0.2f), rim: 0.3f, spec: 0.4f); var orange = Toon("DuckBeak", new Color(1f, 0.5f, 0.16f), rim: 0.3f);
            var ink = Toon("DuckEye", Palette.Ink); var sand = Toon("Sandcastle", new Color(0.93f, 0.76f, 0.48f), rim: 0.2f); var straw = Toon("Straw", new Color(0.9f, 0.76f, 0.42f), rim: 0.2f);

            var boot = Egg(root, "boot", "Look at the old boot", "The other boot! So THIS is where it hopped off to.", FreeSpot(Isles.Cove.centre, 18f, 34f), 40f).transform;
            foreach (var m in AssetDatabase.LoadAllAssetsAtPath(ModelDir + "Fish/OldBoot.fbx")) if (m is Mesh mesh) Shape(mesh, "Boot", boot, new Vector3(0f, 0.36f, 0f), Vector3.one * 0.85f, mVertex, default, true);

            var ban = Egg(root, "banana", "Look closer", "The ninth banana! Mango still owes it to Kiki.", FreeSpot(I("jungle").centre, 12f, 40f)).transform;
            for (int i = 0; i < 7; i++) { float q = (i - 3) * 0.42f; Shape(shBall, "Banana", ban, new Vector3(Mathf.Sin(q) * 0.42f, 0.5f - Mathf.Cos(q) * 0.34f, 0f), new Vector3(0.2f, 0.26f, 0.2f) * (1f - Mathf.Abs(i - 3) * 0.14f), yellow, new Vector3(0f, 0f, -q * 57f), true); }

            var sp = FreeSpot(I("snow").centre, 14f, 40f);
            var man = Egg(root, "snowman", "Look at the tiny snowman", "A tiny snowman in a yellow raincoat. It looks just like you.", sp, R(0f, 360f)).transform;
            Model("Snowman", "Snowman", man, Vector3.zero, 0f, 0.42f);
            Shape(dCone, "Hood", man, new Vector3(0f, 0.74f, 0f), new Vector3(0.34f, 0.3f, 0.34f), yellow, default, true);

            var hat = Egg(root, "hat", "Pick up the straw hat", "A straw hat, half buried. The label says: Lulu's uncle.", FreeSpot(I("sand").centre, 14f, 50f), 30f).transform;
            Shape(shCyl, "Brim", hat, new Vector3(0f, 0.1f, 0f), new Vector3(1.05f, 0.05f, 1.05f), straw, new Vector3(9f, 0f, 6f), true);
            Shape(shBall, "Crown", hat, new Vector3(0f, 0.2f, 0f), new Vector3(0.56f, 0.44f, 0.56f), straw, new Vector3(9f, 0f, 6f), true);
            Shape(shCyl, "Band", hat, new Vector3(0f, 0.15f, 0f), new Vector3(0.58f, 0.07f, 0.58f), mCoral, new Vector3(9f, 0f, 6f));

            var castle = Egg(root, "castle", "Look at the sandcastle", "A sandcastle library. There's a tiny bear inside, reading.", FreeSpot(I("library").centre, 9f, 22f), R(0f, 360f)).transform;
            Shape(shCube, "Wall", castle, new Vector3(0f, 0.22f, 0f), new Vector3(0.8f, 0.44f, 0.8f), sand, default, true);
            foreach (var (x, z) in new[] { (-0.42f, -0.42f), (0.42f, -0.42f), (-0.42f, 0.42f), (0.42f, 0.42f) })
            {
                Shape(shCyl, "Tower", castle, new Vector3(x, 0.36f, z), new Vector3(0.3f, 0.72f, 0.3f), sand, default, true);
                Shape(dCone, "Roof", castle, new Vector3(x, 0.72f, z), new Vector3(0.38f, 0.3f, 0.38f), sand, default, true);
            }
            Shape(shCyl, "Pole", castle, new Vector3(0f, 0.75f, 0f), new Vector3(0.03f, 0.7f, 0.03f), mWoodDark); Shape(shCube, "Flag", castle, new Vector3(0.14f, 0.98f, 0f), new Vector3(0.28f, 0.18f, 0.02f), mCoral, default, true);

            // out at sea
            var duck = Egg(root, "duck", "", "A rubber duck! The storm hasn't bothered it at all.", new Vector3(702f, 0.1f, 58f), 200f); duck.atSea = true; duck.reach = 13f;
            var d = new GameObject("Duck").transform; d.SetParent(duck.transform, false); d.localScale = Vector3.one * 1.7f;
            Shape(shBall, "Body", d, new Vector3(0f, 0.4f, 0f), new Vector3(1.1f, 0.9f, 1.5f), yellow, default, true); Shape(shBall, "Tail", d, new Vector3(0f, 0.66f, -0.72f), new Vector3(0.4f, 0.3f, 0.5f), yellow, new Vector3(35f, 0f, 0f), true);
            Shape(shBall, "Head", d, new Vector3(0f, 1.12f, 0.42f), Vector3.one * 0.82f, yellow, default, true); Shape(shBall, "Beak", d, new Vector3(0f, 1.05f, 0.88f), new Vector3(0.4f, 0.16f, 0.38f), orange, default, true);
            foreach (float x in new[] { -1f, 1f }) { Shape(shBall, "Eye", d, new Vector3(x * 0.24f, 1.26f, 0.74f), Vector3.one * 0.13f, ink); Shape(shBall, "Wing", d, new Vector3(x * 0.54f, 0.48f, -0.1f), new Vector3(0.2f, 0.45f, 0.8f), yellow, new Vector3(-12f, 0f, 0f), true); }
            duck.gameObject.AddComponent<Floater>().spin = 9f;

            var mallow = Egg(root, "marshmallow", "", "Somebody left a marshmallow by the lava. Perfectly toasted.", new Vector3(Isles.FireRock.x - 3f, 1.6f, Isles.FireRock.y + 4.6f)); mallow.atSea = true; mallow.reach = 17f;
            Shape(shCyl, "Stick", mallow.transform, new Vector3(0f, 0.6f, 0f), new Vector3(0.09f, 2.4f, 0.09f), mWoodDark, new Vector3(0f, 0f, 38f), true);
            Shape(shBarrel, "Marshmallow", mallow.transform, new Vector3(-0.76f, 1.58f, 0f), Vector3.one * 0.7f, mCream, new Vector3(0f, 0f, 38f), true);
        }
    }
}
