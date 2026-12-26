using System.Collections.Generic;
using LanternCove;
using UnityEditor;
using UnityEngine;

namespace LanternCove.EditorTools
{
    /// The one-village island (Island.VillageOnly), dressed with the Blender models in Models/
    /// (sources in ArtSource/: village.py, barnaby.py). The big island's builders are untouched.
    public static partial class CoveSceneBuilder
    {
        const string ModelDir = Root + "/Models/";

        /// Places a Blender model. Parts named *_Glow and *_Window get the materials the day cycle lights up.
        /// Models with open shells (ridge tiles): both sides are drawn, or you look through them from below.
        static readonly HashSet<string> Open = new HashSet<string> { "CottageA", "CottageB", "CottageC", "Well", "StallJungle" };
        static Material mVertexBoth;

        static GameObject Model(string model, string name, Transform parent, Vector3 pos, float yaw = 0f, float scale = 1f, bool leafy = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localEulerAngles = new Vector3(0f, yaw, 0f);
            go.transform.localScale = Vector3.one * scale;
            foreach (var m in ModelMeshes(model))
            {
                bool glow = m.name.EndsWith("_Glow"), window = m.name.EndsWith("_Window"), film = m.name.EndsWith("_Bubble");
                var part = go;
                if (glow || window || film)
                {
                    part = new GameObject(film ? "Bubble" : glow ? "Glow" : "Window");
                    part.transform.SetParent(go.transform, false);
                }
                part.AddComponent<MeshFilter>().sharedMesh = m;
                part.AddComponent<MeshRenderer>().sharedMaterials = film ? new[] { mBubble } : window ? new[] { mWindow }
                    : glow ? new[] { mLantern, mOutline } : leafy ? new[] { mVertexWind, mOutlineFoliage } : new[] { Open.Contains(model) ? mVertexBoth : mVertex, mOutline };
                if (film) NoShadow(part);
            }
            return go;
        }

        static List<Mesh> ModelMeshes(string model)
        {
            var list = new List<Mesh>();
            foreach (var a in AssetDatabase.LoadAllAssetsAtPath(ModelDir + model + ".fbx")) if (a is Mesh m) list.Add(m);
            if (list.Count == 0) throw new System.Exception("Model missing: " + ModelDir + model + ".fbx (run ArtSource/village.py)");
            return list;
        }

        static T Pick<T>(params T[] a) => a[rng.Next(a.Length)];

        // ---------------------------------------------------------------- lanterns

        static Light HangLantern(Transform parent, Vector3 at, float scale, float range, bool light = true)
        {
            var hang = new GameObject("Hanging").transform;
            hang.SetParent(parent, false);
            hang.localPosition = at;
            var sway = hang.gameObject.AddComponent<Bob>();
            sway.amplitude = 0.004f; sway.frequency = R(0.3f, 0.5f); sway.roll = 4f;
            Model("Lantern", "Lantern", hang, Vector3.zero, 0f, scale);
            if (!light) return null;
            var l = new GameObject("LanternLight").AddComponent<Light>();
            l.transform.SetParent(hang, false);
            l.transform.localPosition = new Vector3(0f, -0.3f * scale, 0f);
            l.type = LightType.Point; l.color = Palette.Lantern; l.range = range; l.intensity = 0.2f; l.shadows = LightShadows.None;
            return l;
        }

        static Light LampPost(Transform parent, Vector3 basePos, float yaw = 0f)
        {
            var post = Model("LampPost", "LanternPost", parent, basePos, yaw);
            var c = post.AddComponent<CapsuleCollider>();
            c.center = new Vector3(0f, 1.2f, 0f); c.radius = 0.12f; c.height = 2.4f;
            return HangLantern(post.transform, new Vector3(0f, 2.47f, 0.45f), 0.9f, 7.5f);
        }

        // ---------------------------------------------------------------- the whole island

        static Vector3 BuildSmallVillage(Transform world, List<Light> lanterns, out float spawnYaw)
        {
            var v = Island.Village;
            var village = new GameObject("LanternVillage").transform;
            village.SetParent(world, false);
            InitDressing(world);

            // the dock, from where the square meets the beach
            float startZ = v.y;
            while (Island.Height(v.x, startZ) > 1.0f && startZ > v.y - 80f) startZ -= 0.5f;
            SmallDock(village, new Vector3(v.x, 0f, startZ), 12, lanterns);
            Claim(new Vector2(v.x, startZ), 4f); Claim(new Vector2(v.x, startZ + 5f), 2.5f);

            // four houses round the square, doors facing the middle
            var houses = new[] { (new Vector2(-17.5f, 1.5f), "CottageA"), (new Vector2(17.5f, -1.5f), "CottageB"), (new Vector2(-8.5f, 21f), "CottageC"), (new Vector2(11.5f, 20.5f), "CottageA") };
            foreach (var (off, model) in houses) SmallCottage(village, v + off, YawTo(v + off, v), model, lanterns);

            Claim(BoatyardAt(startZ), 4.5f);
            var sp = v + new Vector2(-12f, -8f);
            SmallFishStall(village, sp, YawTo(sp, v));
            Claim(sp, 4f);
            BuildSquare(village, v, lanterns);
            foreach (var m in MarketSpots) Claim(m, 3.6f);

            var wellAt = v + new Vector2(5.5f, 15f);
            var well = Model("Well", "Well", village, Ground(wellAt), YawTo(wellAt, v));
            var wc = well.AddComponent<CapsuleCollider>();
            wc.center = new Vector3(0f, 1.2f, 0f); wc.radius = 1.15f; wc.height = 2.6f;
            Claim(wellAt, 2.4f);
            var spawn = new Vector2(v.x + 2.5f, v.y - 10.5f);
            Claim(spawn, 3.5f);

            var chestAt = v + new Vector2(-8.6f, -12.6f);
            PutChest(village, chestAt, YawTo(chestAt, v));
            PutBin(village, new Vector2(v.x - 3.2f, startZ + 3.4f));
            for (float z = startZ; z < v.y - 4f; z += 2f) Claim(new Vector2(v.x, z), 6.5f);      // the way from the square to the dock stays open
            SmallDressing(v, lanterns);
            SmallFolk(village, v, startZ);
            CoveHamlet(village, v, startZ, lanterns);
            SmallGreenery(world);
            SmallRocks(world);
            SmallBoats(world, startZ);
            SmallBoatyard(village, world, startZ);
            BuildIsles(world, lanterns);
            MakeSolid(world);
            BuildDream(world);

            spawnYaw = -14f;
            return Ground(spawn) + Vector3.up * 0.1f;
        }

        /// Keeps both the scatter and the dressing off a spot.
        static void Claim(Vector2 p, float r) { Reserve(p, r); dressPts.Add(p); dressRad.Add(r); }

        static Transform SmallDock(Transform parent, Vector3 start, int pieces, List<Light> lanterns)
        {
            var dock = new GameObject("Dock").transform;
            dock.SetParent(parent, false);
            dock.position = new Vector3(start.x, 0f, start.z);
            float len = pieces * 2f;
            for (int i = 0; i < pieces; i++) Model("Dock", "Planks", dock, new Vector3(0f, 0f, -2f * i));
            for (float z = 1.2f; z <= len; z += 3.6f)
                foreach (float x in new[] { -1.5f, 1.5f })
                    Model("DockPost", "Post", dock, new Vector3(x, 0f, -z), R(0f, 360f)).transform.localScale = new Vector3(1f, 1.05f, 1f);
            var col = dock.gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.85f, -len * 0.5f);
            col.size = new Vector3(3.1f, 0.3f, len);

            var barrel = Model("Barrel", "Barrel", dock, new Vector3(1.05f, 1f, -6f), 20f);
            barrel.AddComponent<CapsuleCollider>().radius = 0.34f;
            Model("Crate", "Crate", dock, new Vector3(1.05f, 1f, -7f), 12f, 0.9f).AddComponent<BoxCollider>();
            for (int k = 0; k < 4; k++)
                Shape(shRope, "Coil", dock, new Vector3(-0.95f, 1.03f + k * 0.045f, -len + 2f), Vector3.one * (2.4f - k * 0.35f), mRope);
            lanterns.Add(LampPost(dock, new Vector3(-1.3f, 1f, -2.5f), 90f));
            lanterns.Add(LampPost(dock, new Vector3(1.3f, 1f, -len * 0.55f), -90f));
            lanterns.Add(LampPost(dock, new Vector3(-1.3f, 1f, -len + 0.5f), 90f));
            return dock;
        }

        static void SmallCottage(Transform parent, Vector2 at, float yaw, string model, List<Light> lanterns)
        {
            var c = Model(model, "Cottage", parent, Ground(at) + Vector3.down * 0.12f, yaw).transform;
            var box = c.gameObject.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 2f, 0f); box.size = new Vector3(4.95f, 4f, 3.95f);
            var step = c.gameObject.AddComponent<BoxCollider>();
            step.center = new Vector3(0.95f, 0.12f, 2.27f); step.size = new Vector3(1.5f, 0.24f, 0.7f);
            var smoke = new GameObject("Smoke").AddComponent<SmokePuffs>();
            smoke.transform.SetParent(c, false);
            smoke.transform.localPosition = new Vector3(-1.45f, 5.6f, -0.7f);
            smoke.puffMesh = shBallLow; smoke.puffMaterial = mPuff;
            lanterns.Add(LampPost(c, new Vector3(2.25f, 0.1f, 2.75f)));
            var pot = Model("Pot", "Pot", c, new Vector3(2.0f, 0.12f, 2.25f), R(0f, 360f));
            Detail(pot);
            Claim(at, 4.6f);
            var f = (Vector2)(Quaternion.Euler(0f, 0f, -yaw) * new Vector2(0.95f, 3.4f));
            Claim(at + f, 1.8f);   // the doorstep
        }

        static void SmallFishStall(Transform parent, Vector2 at, float yaw)
        {
            var s = Model("StallFish", "MarketStall", parent, Ground(at), yaw).transform;
            var col = s.gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.6f, 0.45f); col.size = new Vector3(3.2f, 1.2f, 1.1f);
            foreach (float x in new[] { -1.52f, 1.52f }) { var post = s.gameObject.AddComponent<CapsuleCollider>(); post.center = new Vector3(x, 1.5f, 0.95f); post.radius = 0.16f; post.height = 3f; }      // film cameras look for a way past them

            // Barnaby stands on a crate to see over the counter
            Model("Crate", "MerchantCrate", s, new Vector3(0f, 0f, -0.4f)).transform.localScale = new Vector3(1.7f, 0.68f, 1.25f);
            var root = new GameObject("Merchant").transform;
            root.SetParent(s, false);
            root.localPosition = new Vector3(0f, 0.45f, -0.35f);
            root.localScale = Vector3.one * 1.2f;
            var body = new GameObject("BodyPivot").transform;
            body.SetParent(root, false);
            var mat = FolkSkin("");
            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(ModelDir + "Barnaby.fbx");
            Transform head = null, blink = null;
            foreach (var mf in fbx.GetComponentsInChildren<MeshFilter>())
            {
                var part = new GameObject(mf.sharedMesh.name).transform;
                part.SetParent(body, false);
                part.localPosition = fbx.transform.InverseTransformPoint(mf.transform.position);
                part.gameObject.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
                part.gameObject.AddComponent<MeshRenderer>().sharedMaterials = new[] { mat, mOutline };
                if (part.name == "Head") head = part; else if (part.name == "Blink") blink = part;
            }
            blink.SetParent(head, true);
            blink.gameObject.SetActive(false);
            var m = root.gameObject.AddComponent<Merchant>();
            m.body = body; m.head = head; m.blink = blink.gameObject;
        }

        static void SmallPondDeck(Transform world, List<Light> lanterns)
        {
            var path = Island.Paths[0];
            var dir = (path[path.Length - 1] - Island.Pond).normalized;
            var start = Island.Pond + dir * (Island.PondRadius + 1.6f);
            var deck = new GameObject("PondDeck").transform;
            deck.SetParent(world, false);
            deck.position = new Vector3(start.x, Island.PondLevel - 0.45f, start.y);
            deck.rotation = Quaternion.LookRotation(new Vector3(dir.x, 0f, dir.y));   // planks run along -z, out over the water
            for (int i = 0; i < 3; i++) Model("Dock", "Planks", deck, new Vector3(0f, 0f, -2f * i)).transform.localScale = new Vector3(0.68f, 1f, 1f);
            foreach (float x in new[] { -1.02f, 1.02f })
            foreach (float z in new[] { 2.2f, 5.7f })
                Model("DockPost", "Post", deck, new Vector3(x, 0f, -z), R(0f, 360f), 0.9f);
            var bc = deck.gameObject.AddComponent<BoxCollider>();
            bc.center = new Vector3(0f, 0.85f, -3f); bc.size = new Vector3(2.1f, 0.3f, 6f);
            var side = new Vector2(dir.y, -dir.x);
            lanterns.Add(LampPost(world, Ground(start + side * 2.1f + dir * 0.6f), YawTo(side, Vector2.zero)));
            Claim(start, 3f);
        }

        // ---------------------------------------------------------------- lived-in things

        static void SmallDressing(Vector2 v, List<Light> lanterns)
        {
            GameObject Put(string model, Vector2 p, float yaw, float scale = 1f, bool box = true, float clear = 1.3f)
            {
                var go = Model(model, model, dressRoot, Ground(p), yaw, scale);
                if (box) go.AddComponent<BoxCollider>();
                Claim(p, clear);
                return go;
            }
            foreach (var off in new[] { new Vector2(6.2f, 8f), new Vector2(-4.6f, 8.4f), new Vector2(-6.2f, -5.4f), new Vector2(6.6f, -3f) })
                Put("Bench", v + off, YawTo(v + off, v));
            var bo = v + new Vector2(-6f, -23.5f);
            if (Island.Height(bo.x, bo.y) > 0.3f) Put("Bench", bo, 180f);          // and one looking out to sea

            foreach (var (off, yaw) in new[] { (new Vector2(-15.2f, -10.8f), 10f), (new Vector2(-9.4f, -11f), 60f), (new Vector2(14.4f, 7f), 0f) })
                Put("Barrel", v + off, yaw, 1f, true, 0.8f);
            foreach (var (off, yaw, s) in new[] { (new Vector2(-15.9f, -9.9f), 25f, 1f), (new Vector2(14.6f, 8.2f), 40f, 1.05f), (new Vector2(-14.2f, 8.2f), 15f, 0.95f) })
                Put("Crate", v + off, yaw, s, true, 0.8f);
            foreach (var off in new[] { new Vector2(3.4f, 12.8f), new Vector2(8.2f, 13.4f), new Vector2(-2.9f, 13.5f), new Vector2(-13.7f, 5.2f), new Vector2(14f, -5f), new Vector2(3f, -14.5f), new Vector2(-3f, -14.5f) })
                Put("Pot", v + off, R(0f, 360f), R(1f, 1.25f), false, 0.7f);

            if (Spot(v + new Vector2(8f, -14f), 5f, LanternCove.Ground.Grass, 1.8f, out var nb, 3f)) Prop("NoticeBoard", NoticeBoard, Ground(nb), YawTo(nb, v), 1f, true);
            if (Spot(v + new Vector2(-6f, -13f), 5f, LanternCove.Ground.Grass, 2.2f, out var mt, 3f)) MapTableProp(mt, YawTo(mt, v));
            Laundry(v + new Vector2(-16f, 18.5f), v + new Vector2(-14.5f, 25.5f));
            Laundry(v + new Vector2(19.5f, 11f), v + new Vector2(18f, 18.5f));
            for (int k = 0; k < 4; k++) { Claim(Vector2.Lerp(v + new Vector2(-16f, 18.5f), v + new Vector2(-14.5f, 25.5f), k / 3f), 1.6f); Claim(Vector2.Lerp(v + new Vector2(19.5f, 11f), v + new Vector2(18f, 18.5f), k / 3f), 1.6f); }

            // a little vegetable garden with its scarecrow, behind the houses
            if (Spot(Island.Pond, 5f, LanternCove.Ground.Grass, 3.4f, out var garden, 4.5f))
            {
                float gy = YawTo(garden, v);
                Prop("Garden", Garden, Ground(garden), gy);
                var sc = garden + (Vector2)(Quaternion.Euler(0f, 0f, -gy) * new Vector2(3.4f, 0f));
                Prop("Scarecrow", Scarecrow, Ground(sc), gy + 180f, 1f, true);
                Claim(sc, 1.2f);
            }
            if (Spot(Island.Pond + new Vector2(4f, 15f), 6f, LanternCove.Ground.Grass, 2.6f, out var pic)) Prop("Picnic", Picnic, Ground(pic) + Vector3.up * 0.02f, YawTo(pic, Island.Pond));

            // nets, traps and a drying rack on the beach; a campfire to sit by
            if (Spot(v + new Vector2(-11f, -20f), 6f, LanternCove.Ground.Sand, 1.9f, out var rk, 2f)) Prop("FishRack", FishRack, Ground(rk), R(0f, 360f), 1f, true);
            if (Spot(v + new Vector2(8f, -22f), 5f, LanternCove.Ground.Sand, 1.6f, out var tr, 2f)) Prop("Traps", TrapStack, Ground(tr), R(0f, 360f), 1f, true);
            if (Spot(v + new Vector2(14f, -21f), 5f, LanternCove.Ground.Sand, 2f, out var rb, 2f))
            {
                var boat = Model("Rowboat", "BeachedBoat", dressRoot, Ground(rb) + Vector3.up * 0.25f, R(20f, 70f));
                boat.transform.Rotate(0f, 0f, 14f, Space.Self);
                boat.AddComponent<BoxCollider>();
            }
            if (Spot(v + new Vector2(-21f, -13f), 8f, LanternCove.Ground.Sand, 2.6f, out var fire, 2f))
            {
                fire += new Vector2(2f, 1.8f);      // up the beach: the sea used to wash over one of the logs
                var f = Prop("Campfire", Campfire, Ground(fire), R(0f, 360f));
                Flame(f.transform, new Vector3(0f, 0.1f, 0f), new Vector3(0.75f, 0.95f, 0.75f));
                NoShadow(Shape(dBall, "Embers", f.transform, new Vector3(0f, 0.1f, 0f), new Vector3(0.42f, 0.1f, 0.42f), mLantern));
                var lg = new GameObject("FireLight").AddComponent<Light>();
                lg.transform.SetParent(f.transform, false);
                lg.transform.localPosition = new Vector3(0f, 0.8f, 0f);
                lg.type = LightType.Point; lg.color = new Color(1f, 0.62f, 0.3f); lg.range = 9f; lg.intensity = 2.2f; lg.shadows = LightShadows.None;
                lanterns.Add(lg);
                for (int k = 0; k < 3; k++)
                {
                    float a = k * 2.1f + 0.4f;
                    var lp = fire + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 2f;
                    Prop("SitLog", SitLog, Ground(lp), YawTo(lp, fire) + 90f, 1f, true);
                }
            }

            // paths: stone edging, a lamp halfway, a signpost where they leave the square, a few fences
            BuildRoadEdges();
            foreach (var (path, at) in new[] { (1, 14f), (1, 27f), (2, 27f), (2, 43f), (3, 13f), (3, 25f) })
            {
                var c = Island.PointAlong(Island.Paths[path], at);
                var d = (Island.PointAlong(Island.Paths[path], at + 1f) - c).normalized;
                var p = c + new Vector2(d.y, -d.x) * (Island.RoadHalfWidth + 0.7f);
                if (Island.Height(p.x, p.y) < 0.6f) continue;
                lanterns.Add(LampPost(dressRoot, Ground(p), YawTo(p, c)));
                Claim(p, 1f);
            }
            foreach (var (path, at) in new[] { (0, 11f), (1, 6f), (2, 14f) })
            {
                var c = Island.PointAlong(Island.Paths[path], at);
                var d = (Island.PointAlong(Island.Paths[path], at + 1f) - c).normalized;
                var p = c - new Vector2(d.y, -d.x) * (Island.RoadHalfWidth + 0.8f);
                if (Crowded(p, 0.5f)) continue;
                Prop("Signpost", Signpost, Ground(p), YawTo(p, p + d) + 90f, 1f, true);
                Claim(p, 1f);
            }
            foreach (var (path, from, n, side) in new[] { (2, 21f, 4, 1f), (2, 34f, 3, -1f), (3, 10f, 3, 1f), (1, 17f, 3, 1f) })
                for (int i = 0; i < n; i++)
                {
                    var line = Island.Paths[path];
                    float s = from + i * 2.35f;
                    var c = Island.PointAlong(line, s);
                    var d = (Island.PointAlong(line, s + 1f) - Island.PointAlong(line, s - 1f)).normalized;
                    var p = c + new Vector2(d.y, -d.x) * side * (Island.RoadHalfWidth + 1f);
                    float h = Island.Height(p.x, p.y);
                    if (h < 0.7f || Reserved(p) || Island.WaterAt(p.x, p.y, out _) != WaterZone.None) continue;
                    var go = Model("Fence", "Fence", dressRoot, Ground(p));
                    float h1 = Island.Height(p.x + d.x * 1.2f, p.y + d.y * 1.2f), h0 = Island.Height(p.x - d.x * 1.2f, p.y - d.y * 1.2f);
                    go.transform.rotation = Quaternion.FromToRotation(Vector3.right, new Vector3(d.x * 2.4f, h1 - h0, d.y * 2.4f).normalized);
                    go.AddComponent<BoxCollider>();
                    Detail(go);
                }

            // small finds underfoot
            for (int i = 0; i < 14; i++) if (Spot(Island.Centre, 42f, LanternCove.Ground.Sand, 0.5f, out var p, 2.6f)) { var g = Prop("Shell" + (i % 4), () => Shells(i % 4), Ground(p) + Vector3.up * 0.02f, R(0f, 360f), R(0.8f, 1.2f), false, true, false); }
            for (int i = 0; i < 4; i++) if (Spot(Island.Centre, 42f, LanternCove.Ground.Sand, 1.5f, out var p, 2.6f)) Prop("Driftwood" + (i % 2), () => Driftwood(i % 2), Ground(p) + Vector3.up * 0.05f, R(0f, 360f), R(0.8f, 1.2f), false, true);
            for (int i = 0; i < 12; i++) if (Spot(Island.Centre + new Vector2(0f, 8f), 34f, LanternCove.Ground.Grass, 0.5f, out var p)) Prop("Mushrooms" + (i % 3), () => Mushrooms(i % 3), Ground(p), R(0f, 360f), R(0.8f, 1.3f), false, true, false);
        }

        // ---------------------------------------------------------------- trees, flowers, rocks, boats

        static void SmallGreenery(Transform world)
        {
            var veg = new GameObject("Vegetation").transform;
            veg.SetParent(world, false);
            var palmAt = new List<Vector2>();
            void Palm(Vector2 p)
            {
                var t = Model("Palm", "Palm", veg, Ground(p) + Vector3.down * 0.1f, R(0f, 360f), R(0.9f, 1.2f), true);
                var c = t.AddComponent<CapsuleCollider>(); c.center = new Vector3(0f, 1.5f, 0f); c.radius = 0.3f; c.height = 3f;
                Claim(p, 1.8f); palmAt.Add(p);
            }
            foreach (var isl in Island.LagoonIslets) Palm(isl + Random2() * 0.8f);
            for (int tries = 0; tries < 3000 && palmAt.Count < 11; tries++)
            {
                var p = tries % 3 == 0 ? Island.Village + new Vector2(R(-28f, 28f), R(-26f, -17f)) : Island.Lagoon + Random2() * 24f;
                float h = Island.Height(p.x, p.y);
                if (h < 0.45f || h > 1.5f || Mathf.Abs(p.x) < 5f || Reserved(p) || Island.PathDistance(p.x, p.y) < 3.6f) continue;
                bool near = false; foreach (var q in palmAt) near |= (q - p).magnitude < 5f;
                if (!near) Palm(p);
            }

            var trees = new List<Vector2>();
            for (int tries = 0; tries < 20000 && trees.Count < 40; tries++)
            {
                var p = Island.Centre + Random2() * 46f;
                float h = Island.Height(p.x, p.y);
                if (Island.Inland(p.x, p.y) < 6.5f || h < 1f || (p - Island.Village).magnitude < 17f || Reserved(p) || Island.PathDistance(p.x, p.y) < 4.2f) continue;
                if (Island.WaterAt(p.x, p.y, out _) != WaterZone.None) continue;
                if (Island.GroundAt(p.x, p.y, h, Island.SlopeNormalY(p.x, p.y)) != LanternCove.Ground.Grass || Crowded(p, 1.3f)) continue;
                if ((p - new Vector2(8f, 42f)).magnitude < 6f) continue;    // the lookout keeps its view
                bool near = false; foreach (var q in trees) near |= (q - p).magnitude < 4.6f;
                if (near) continue;
                trees.Add(p); Reserve(p, 1.6f);
                bool pine = p.y > 34f && R() < 0.65f;
                var t = Model(pine ? "Pine" : Pick("TreeA", "TreeA", "TreeB", "TreeC"), "Tree", veg, Ground(p) + Vector3.down * 0.08f, R(0f, 360f), pine ? R(0.9f, 1.25f) : R(0.9f, 1.3f), true);
                var c = t.AddComponent<CapsuleCollider>(); c.center = new Vector3(0f, 1.5f, 0f); c.radius = 0.35f; c.height = 3f;
            }

            int bushes = 0, flowers = 0;
            for (int tries = 0; tries < 20000 && (bushes < 42 || flowers < 46); tries++)
            {
                var p = Island.Centre + Random2() * 46f;
                float h = Island.Height(p.x, p.y);
                if (h < 0.9f || Reserved(p) || Island.PathDistance(p.x, p.y) < 3.1f || Island.WaterAt(p.x, p.y, out _) != WaterZone.None) continue;
                if (Island.GroundAt(p.x, p.y, h, Island.SlopeNormalY(p.x, p.y)) != LanternCove.Ground.Grass) continue;
                bool bush = bushes < 42 && R() < 0.5f;
                if (Crowded(p, bush ? 0.9f : 0.5f)) continue;
                if (!bush && flowers >= 46) continue;
                var go = Model(bush ? Pick("BushA", "BushB") : "FlowerPatch", bush ? "Bush" : "Flowers", veg, Ground(p) + Vector3.down * 0.04f, R(0f, 360f), bush ? R(0.8f, 1.3f) : R(0.9f, 1.4f), true);
                Detail(go);
                if (!bush) NoShadow(go);
                Claim(p, bush ? 1.1f : 0.7f);
                if (bush) bushes++; else flowers++;
            }
        }

        static void SmallRocks(Transform world)
        {
            var rocks = new GameObject("Rocks").transform;
            rocks.SetParent(world, false);
            void Rock(Vector2 p, float s, float sink)
            {
                var r = Model(Pick("RockA", "RockB", "RockC"), "Rock", rocks, Ground(p) + Vector3.down * (sink * s), R(0f, 360f), s);
                if (s > 1f)
                {
                    var mc = r.AddComponent<MeshCollider>();
                    mc.sharedMesh = Hull(r.GetComponent<MeshFilter>().sharedMesh); mc.convex = true;
                }
                else Detail(r);
                Reserve(p, s);
            }
            int coast = 0, west = 0;
            for (int tries = 0; tries < 20000 && (coast < 26 || west < 20); tries++)
            {
                var p = Island.Centre + Random2() * 60f;
                if (Reserved(p) || Island.PathDistance(p.x, p.y) < 3.4f) continue;
                float d = Island.Inland(p.x, p.y);
                var c = p - Island.Centre;
                if ((p - Island.Lagoon).magnitude < Island.LagoonRadius + 3f) continue;
                if (c.x < -Mathf.Abs(c.y) * 0.65f) { if (d > -7f && d < 3.5f && west++ < 20) Rock(p, R(1.3f, 3.2f), 0.2f); }
                else if (d > -3f && d < 4f && !(Mathf.Abs(p.x) < 7f && p.y < 0f) && coast++ < 26) Rock(p, R(0.6f, 1.9f), 0.15f);
            }
        }

        // ---------------------------------------------------------------- the boatyard, your boat, the sea lanterns

        /// Tilda's place: on the sand beside the foot of the dock.
        static Vector2 BoatyardAt(float dockZ) => new Vector2(6.8f, dockZ + 0.5f);

        static void SmallBoatyard(Transform village, Transform world, float dockZ)
        {
            var at = BoatyardAt(dockZ);
            var yard = new GameObject("Boatyard").transform;
            yard.SetParent(village, false);
            yard.position = Ground(at);
            var z = yard.gameObject.AddComponent<MarketZone>();
            z.kind = ZoneKind.Boat; z.standAt = new Vector3(-1.2f, 0f, 0.4f); z.radius = 3.1f;
            z.color = Palette.WaterDeep; z.font = AssetDatabase.LoadAssetAtPath<Font>(Root + "/Fonts/LilitaOne-Regular.ttf");
            Model("Crate", "Crate", yard, new Vector3(1.5f, Island.Height(at.x + 1.5f, at.y + 1f) - yard.position.y, 1f), 24f, 1f).AddComponent<BoxCollider>();
            Model("Barrel", "Barrel", yard, new Vector3(2.4f, Island.Height(at.x + 2.4f, at.y + 0.2f) - yard.position.y, 0.2f), 70f, 1f).AddComponent<BoxCollider>();

            var go = new GameObject("PlayerBoat");
            go.transform.SetParent(world, false);
            var boat = go.AddComponent<Boat>();
            string[] hull = { "BoatTern", "BoatSeaTern", "BoatIceTern", "BoatStormTern" }, sail = { "SailPatched", "SailRed", "SailStorm", "SailStorm" };
            float[] mastZ = { 0.55f, 0.7f, 0.85f, 0.85f };
            boat.hulls = new GameObject[4]; boat.sails = new GameObject[4]; boat.masts = new Transform[4];
            for (int i = 0; i < 4; i++)
            {
                boat.hulls[i] = Model(hull[i], hull[i], go.transform, Vector3.zero);
                boat.masts[i] = new GameObject("Mast" + i).transform;
                boat.masts[i].SetParent(go.transform, false);
                boat.masts[i].localPosition = new Vector3(0f, 0.02f, mastZ[i]);
                boat.sails[i] = Model(sail[i], sail[i], go.transform, boat.masts[i].localPosition);
                boat.sails[i].SetActive(false);
                if (i > 0) boat.hulls[i].SetActive(false);
            }
            boat.oarL = Model("Oar", "OarL", go.transform, new Vector3(-0.86f, 0.5f, 0.1f), -90f).transform;
            boat.oarR = Model("Oar", "OarR", go.transform, new Vector3(0.86f, 0.5f, 0.1f), 90f).transform;
            boat.box = Model("FishBox", "FishBox", go.transform, Vector3.zero); boat.box.SetActive(false);
            boat.lamp = Model("BoatLamp", "BowLamp", go.transform, Vector3.zero);
            boat.lampLight = new GameObject("BowLight").AddComponent<Light>();
            boat.lampLight.transform.SetParent(boat.lamp.transform, false);
            boat.lampLight.transform.localPosition = new Vector3(0f, 0.6f, 0f);
            boat.lampLight.type = LightType.Point; boat.lampLight.color = Palette.Lantern; boat.lampLight.range = 13f; boat.lampLight.intensity = 0.2f; boat.lampLight.shadows = LightShadows.None;
            boat.lamp.SetActive(false);
            boat.chest = MakeChest(go.transform, new Vector3(0f, 0.1f, 1f), 180f, 0.72f);
            boat.berth = new Vector3(3.6f, 0.1f, dockZ - 15f); boat.berthYaw = 180f;
            var sale = at + new Vector2(5f, 3f);          // pulled up on the sand, just above the waves
            while (Island.Height(sale.x, sale.y) > 0.45f && sale.y > at.y - 8f) sale.y -= 0.1f;
            boat.forSale = Ground(sale) + Vector3.up * 0.3f; boat.forSaleYaw = 112f;
            go.transform.SetPositionAndRotation(boat.forSale, Quaternion.Euler(0f, boat.forSaleYaw, 6f));
        }

        // ---------------------------------------------------------------- the neighbours

        /// A villager from ArtSource/folk.py: loose parts with their pivots at the joints.
        static Villager Folk(Transform parent, string who, Vector2 at, float yaw, float tall, Villager.Habit habit, float speed = 1.15f, params Vector2[] path)
        {
            var go = new GameObject(who);
            go.transform.SetParent(parent, false);
            go.transform.position = Ground(at);
            go.transform.eulerAngles = new Vector3(0f, yaw, 0f);
            var rig = new GameObject("Rig").transform;
            rig.SetParent(go.transform, false);
            var mat = FolkSkin(who);
            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(ModelDir + "Folk/" + who + ".fbx");
            if (fbx == null) throw new System.Exception("Villager missing: " + who + " (run ArtSource/folk.py)");
            var v = go.AddComponent<Villager>();
            Claim(at, 1.2f); for (int i = 0; i < path.Length && path.Length > 1; i++) { var a = path[i]; var b = path[(i + 1) % path.Length]; for (float d = 0f; d < Vector2.Distance(a, b); d += 1.4f) Claim(Vector2.MoveTowards(a, b, d), 0.9f); }      // nothing is put down where somebody walks
            v.who = who; v.habit = habit; v.walkSpeed = speed; v.height = 1.5f * tall; v.rig = rig;
            foreach (var mf in fbx.GetComponentsInChildren<MeshFilter>())
            {
                string n = mf.sharedMesh.name; n = n.Substring(n.IndexOf('_') + 1);
                var part = new GameObject(n).transform;
                part.SetParent(rig, false);
                part.localPosition = fbx.transform.InverseTransformPoint(mf.transform.position);
                part.gameObject.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
                part.gameObject.AddComponent<MeshRenderer>().sharedMaterials = new[] { mat, mOutline };
                switch (n)
                {
                    case "Head": v.head = part; break;
                    case "Blink": v.blink = part.gameObject; break;
                    case "ArmL": v.armL = part; break;
                    case "ArmR": v.armR = part; break;
                    case "LegL": v.legL = part; break;
                    case "LegR": v.legR = part; break;
                    case "Tail": v.tail = part; break;
                }
            }
            v.blink.transform.SetParent(v.head, true);
            v.blink.SetActive(false);
            var c = go.AddComponent<CapsuleCollider>(); c.center = new Vector3(0f, 0.7f * tall, 0f); c.radius = 0.32f * tall; c.height = 1.4f * tall;
            v.path = System.Array.ConvertAll(path, p => Ground(p));
            return v;
        }

        static void SmallFolk(Transform parent, Vector2 v, float dockZ)
        {
            var folk = new GameObject("Folk").transform;
            folk.SetParent(parent, false);
            var y = BoatyardAt(dockZ);
            Folk(folk, "Tilda", y, -60f, 1.06f, Villager.Habit.Work);
            Vector2 P(int path, float d, float side = 0f)
            {
                var a = Island.PointAlong(Island.Paths[path], d); var b = Island.PointAlong(Island.Paths[path], d + 0.5f);
                var n = (b - a).normalized;
                return a + new Vector2(n.y, -n.x) * side;
            }
            // Fen potters between the pond and the square; Marlow does the round of the houses
            Folk(folk, "Fen", P(0, 12f), 0f, 1f, Villager.Habit.Stroll, 0.75f, P(0, 12f), P(0, 7f, 0.8f), P(0, 2f), P(0, 7f, -0.8f));
            Folk(folk, "Marlow", v + new Vector2(2f, 6f), 180f, 1.1f, Villager.Habit.Stroll, 1.35f,
                v + new Vector2(2f, 6f), v + new Vector2(9f, 3f), v + new Vector2(7.5f, -6f), v + new Vector2(1f, -8f), v + new Vector2(-7.5f, -2f), v + new Vector2(-9f, 3f), v + new Vector2(-2f, 6.5f));
            Folk(folk, "Juniper", v + new Vector2(8.8f, 10.5f), 215f, 0.96f, Villager.Habit.Stroll, 0.95f,
                v + new Vector2(8.8f, 10.5f), v + new Vector2(4.2f, 11f), v + new Vector2(5f, 6f), v + new Vector2(10f, 6.5f));
            Vector2 c = v + new Vector2(-1f, -1f);
            Folk(folk, "Nettie", c + new Vector2(3f, 0f), 0f, 0.68f, Villager.Habit.Play, 3.1f, c + new Vector2(3f, 0f), c + new Vector2(1.2f, 3f), c + new Vector2(-2.6f, 2f), c + new Vector2(-2.8f, -2f), c + new Vector2(1.2f, -3.2f));
            Folk(folk, "Nib", c + new Vector2(-2.8f, -2f), 0f, 0.64f, Villager.Habit.Play, 2.9f, c + new Vector2(-2.8f, -2f), c + new Vector2(1.2f, -3.2f), c + new Vector2(3f, 0f), c + new Vector2(1.2f, 3f), c + new Vector2(-2.6f, 2f));
        }

        static void SmallBoats(Transform world, float dockZ)
        {
            foreach (var p in new[] { new Vector2(-15f, -50f), new Vector2(17f, -58f), new Vector2(-62f, 34f), new Vector2(-66f, -2f), new Vector2(20f, 84f), new Vector2(70f, 10f) })
            {
                if (Island.Height(p.x, p.y) > -0.8f) continue;
                var go = Model("Buoy", "Buoy", world, new Vector3(p.x, 0f, p.y), R(0f, 360f)); var cap = go.AddComponent<CapsuleCollider>(); cap.center = Vector3.up * 0.4f; cap.radius = 0.45f; cap.height = 1.5f;
                var f = go.AddComponent<Floater>(); f.tilt = 1f; f.spin = 4f; f.drift = 0.6f;
            }
            // a neighbour's boat at anchor, with her sail up
            var sail = new GameObject("Sailboat"); sail.transform.SetParent(world, false); sail.transform.position = new Vector3(-20f, 0.12f, -62f); sail.transform.eulerAngles = new Vector3(0f, 130f, 0f);
            Model("BoatSeaTern", "Hull", sail.transform, Vector3.zero); Model("SailRed", "Sail", sail.transform, new Vector3(0f, 0f, 0.55f));
            var rail = sail.AddComponent<BoxCollider>(); rail.center = new Vector3(0f, 0.3f, 0f); rail.size = new Vector3(2.1f, 1f, 5.4f);
            sail.AddComponent<Bob>();
        }
    }
}
