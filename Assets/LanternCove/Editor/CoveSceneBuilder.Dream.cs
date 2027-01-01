using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LanternCove.EditorTools
{
    /// The stage of the fire dream, far out of sight: a village street that runs down to the sea, every roof
    /// alight, the moon over the water. DreamSet.cs plays on it.
    public static partial class CoveSceneBuilder
    {
        static readonly Vector3 DreamAt = new Vector3(-1600f, 40f, -1600f);

        /// Puts a fresh dream stage into the open scene and leaves everything else alone.
        [MenuItem("Lantern Cove/Rebuild Dream")]
        public static string RebuildDream()
        {
            Material M(string n) => AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/" + n + ".mat");
            mVertex = M("VertexToon"); mVertexBoth = M("VertexBoth"); mVertexWind = M("Foliage"); mOutline = M("Outline"); mOutlineFoliage = M("OutlineFoliage"); mLantern = M("Lantern"); mWindow = M("Window");
            shBallLow = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/LanternCove/Meshes/BallLow.asset");
            if (shBallLow == null) throw new System.Exception("BallLow mesh missing");
            var old = Object.FindAnyObjectByType<DreamSet>(FindObjectsInactive.Include);
            var world = old != null ? old.transform.parent : null; int at = old != null ? old.transform.GetSiblingIndex() : 0;
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var root = BuildDream(world); if (old is not null) root.SetSiblingIndex(at);
            EditorSceneManager.MarkSceneDirty(root.gameObject.scene);
            return "dream rebuilt: " + root.GetComponentsInChildren<Transform>(true).Length + " objects";
        }

        static Transform BuildDream(Transform world)
        {
            var dice = new System.Random(77); float R(float a, float b) => a + (float)dice.NextDouble() * (b - a);
            var root = new GameObject("DreamSet").transform;
            root.SetParent(world, false);
            root.position = DreamAt;
            void Ground_(Material m, Brush k, float strength) { m.SetTexture("_Detail", DetailArt); m.SetFloat("_DetailStrength", strength); m.SetFloat("_DetailMode", 0f); m.SetFloat("_DetailLayer", (float)k); m.SetFloat("_DetailScale", 1f); m.SetFloat("_DetailLocal", 0f); EditorUtility.SetDirty(m); }
            var earth = Toon("DreamEarth", new Color(0.44f, 0.33f, 0.3f), rim: 0.05f); Ground_(earth, Brush.Path, 0.9f);
            var sand = Toon("DreamSand", new Color(0.62f, 0.5f, 0.42f), rim: 0.05f); Ground_(sand, Brush.Sand, 0.8f);
            Material Copy(string n, Material from, Color tint) { var m = Mat(n, "LanternCove/CozyToon"); m.CopyPropertiesFromMaterial(from); m.SetColor("_BaseColor", tint); EditorUtility.SetDirty(m); return m; }
            var sooty = Copy("DreamHouse", mVertexBoth, new Color(0.62f, 0.5f, 0.52f));
            var flame = Copy("DreamFlame", mVertex, Color.white); flame.SetColor("_EmissionColor", new Color(1.15f, 0.42f, 0.06f)); flame.SetFloat("_RimStrength", 0f);
            var hot = Toon("DreamWindow", new Color(1f, 0.66f, 0.22f), rim: 0f, emission: new Color(1.5f, 0.62f, 0.12f));
            var smoke = Toon("DreamSmoke", new Color(0.36f, 0.26f, 0.36f), rim: 0.3f, ambient: 0.5f, rimColor: new Color(1f, 0.45f, 0.2f));
            var tongue = ModelMeshes("Prop_Flame")[0];

            GameObject Slab(string n, Vector3 at, Vector3 size, Material m) { var g = GameObject.CreatePrimitive(PrimitiveType.Cube); Object.DestroyImmediate(g.GetComponent<Collider>()); g.name = n; g.transform.SetParent(root, false); g.transform.localPosition = at; g.transform.localScale = size; g.GetComponent<Renderer>().sharedMaterial = m; return g; }
            Slab("Ground", new Vector3(0f, -0.5f, 0f), new Vector3(120f, 1f, 120f), earth);
            Slab("Shore", new Vector3(0f, -0.49f, 16f), new Vector3(120f, 1f, 14f), sand);

            void Tongue(Transform under, Vector3 world, float size, float lean = 0f)
            {
                var g = Shape(tongue, "Flame", under, Vector3.zero, new Vector3(size * R(0.8f, 1f), size * R(1f, 1.45f), size * R(0.8f, 1f)), flame, new Vector3(R(-8f, 8f), R(0f, 360f), R(-8f, 8f) + lean));
                g.transform.position = world; NoShadow(g); g.AddComponent<Fire>();
            }

            // Besbu: two rows of little houses, burning
            var fires = new List<Transform>();
            foreach (var (m, x, z, yaw, burn) in new[] {
                ("CottageA", -7.5f, 5f, 70f, 15), ("CottageB", 8.5f, 6.5f, -60f, 15), ("CottageC", -6.5f, -5.5f, 100f, 14), ("CottageA", 7f, -4.5f, 260f, 14),
                ("HutA", -14f, 12f, 40f, 7), ("CottageB", 14.5f, 13f, -30f, 8), ("CottageB", -7f, -16f, 80f, 11), ("CottageC", 7.5f, -15f, 280f, 11), ("HutA", 0.5f, -23f, 180f, 10) })
            {
                var h = Model(m, m, root, new Vector3(x, 0f, z), yaw);
                foreach (var r in h.GetComponentsInChildren<MeshRenderer>())
                {
                    if (r.name == "Window" || r.name == "Glow") { r.sharedMaterials = new[] { hot }; NoShadow(r.gameObject); }
                    else { var l = r.sharedMaterials; l[0] = sooty; r.sharedMaterials = l; }
                }
                var f = new GameObject("Fire").transform; f.SetParent(root, false); f.localPosition = new Vector3(x, 3.6f, z);
                // tongues all over the roof, big ones on the ridge
                var mesh = h.GetComponent<MeshFilter>().sharedMesh; var v = mesh.vertices; var t = mesh.triangles; var sum = new List<float>(); var tri = new List<int>(); float all = 0f;
                for (int i = 0; i < t.Length; i += 3)
                {
                    Vector3 a = h.transform.TransformPoint(v[t[i]]) - root.position, b = h.transform.TransformPoint(v[t[i + 1]]) - root.position, c = h.transform.TransformPoint(v[t[i + 2]]) - root.position, n = Vector3.Cross(b - a, c - a); float area = n.magnitude;
                    if (area < 1e-5f || n.y / area < 0.25f || (a.y + b.y + c.y) / 3f < 2.3f) continue;
                    all += area; sum.Add(all); tri.Add(i);
                }
                var put = new List<Vector3>();
                for (int tries = 0; tries < 900 && put.Count < burn && tri.Count > 0; tries++)
                {
                    float pick = R(0f, all); int k = sum.FindIndex(q => q >= pick); if (k < 0) k = tri.Count - 1; int i = tri[k]; float u = R(0f, 1f), w = R(0f, 1f); if (u + w > 1f) { u = 1f - u; w = 1f - w; }
                    var p = h.transform.TransformPoint(v[t[i]] + (v[t[i + 1]] - v[t[i]]) * u + (v[t[i + 2]] - v[t[i]]) * w);
                    if (put.Exists(q => (q - p).sqrMagnitude < 0.8f)) continue;
                    put.Add(p); Tongue(f, p + Vector3.down * 0.15f, Mathf.Lerp(0.9f, 2.7f, Mathf.InverseLerp(2.6f, 5.2f, p.y - root.position.y)) * R(0.8f, 1.15f));
                }
                // and out of the windows, up the wall
                var win = h.transform.Find("Window"); int shown = 0;
                if (win != null)
                {
                    var wm = win.GetComponent<MeshFilter>().sharedMesh; var wv = wm.vertices; var spots = new List<Vector3>();
                    foreach (var q in wv) { var p = h.transform.TransformPoint(q); int near = spots.FindIndex(o => (o - p).sqrMagnitude < 1.4f); if (near < 0) spots.Add(p); }
                    foreach (var p in spots) { if (shown++ >= 4) break; var o = p - h.transform.position; o.y = 0f; Tongue(f, p + o.normalized * 0.12f + Vector3.down * 0.1f, R(0.6f, 0.85f)); }
                }
                var li = new GameObject("FireLight").AddComponent<Light>();
                li.transform.SetParent(f, false); li.transform.localPosition = new Vector3(-Mathf.Sign(x) * 2.6f, 0.6f, 0f);
                li.type = LightType.Point; li.color = new Color(1f, 0.48f, 0.18f); li.range = 17f; li.intensity = 9f; li.shadows = LightShadows.None;
                var s = new GameObject("Smoke").AddComponent<SmokePuffs>(); s.transform.SetParent(f, false); s.transform.localPosition = new Vector3(0f, 2.6f, 0f);
                s.puffMesh = shBallLow; s.puffMaterial = smoke; s.count = 11; s.life = 8f; s.rise = 1.5f; s.size = 2.7f; s.drift = new Vector3(0.45f, 0f, -0.35f);
                fires.Add(f);
            }

            // what stood in the street an hour ago
            void Thing(string m, float x, float z, float yaw, float scale = 1f, Vector3 fell = default, float lift = 0f)
            { var g = Model(m, m, root, new Vector3(x, lift, z), yaw, scale); if (fell != default) g.transform.localEulerAngles = fell; }
            Thing("Barrel", -3.7f, 4.2f, 20f); Thing("Barrel", -3.5f, 2.9f, 0f, 1f, new Vector3(90f, 40f, 0f), 0.36f); Thing("Crate", 4.4f, 3.6f, 25f); Thing("Crate", 3.7f, 4.6f, 70f, 0.85f);
            Thing("Fence", -4f, -0.4f, 86f); Thing("Fence", 4.3f, -0.2f, 94f); Thing("Fence", -3.9f, -10.5f, 92f); Thing("Fence", 4f, -9.8f, 88f);
            Thing("Well", 3.4f, -8f, 30f, 0.9f); Thing("Bench", -3.6f, -2.8f, 95f); Thing("Pot", 3.5f, 1.2f, 0f, 1f, new Vector3(82f, 20f, 0f), 0.2f); Thing("Pot", -3.5f, 1.9f, 60f);
            Thing("FishBox", -3.2f, 8.6f, 15f); Thing("FishBox", 3.9f, 9.3f, -30f); Thing("Oar", 2.5f, 9.6f, 35f, 1f, default, 0.06f);
            Thing("RockA", -6.2f, 13.6f, 10f, 0.8f, default, -0.25f); Thing("RockB", 7.2f, 13.8f, 120f, 0.9f, default, -0.25f); Thing("RockC", -9.5f, 15.6f, 60f, 1.1f, default, -0.5f);
            foreach (var (x, z, s) in new[] { (-12.5f, -1f, 1f), (13f, 0.5f, 1.1f), (-13f, -11f, 1.1f), (13.5f, -10f, 1f) }) { var g = Model("Pine", "Pine", root, new Vector3(x, 0f, z), R(0f, 360f), s); foreach (var r in g.GetComponentsInChildren<MeshRenderer>()) { var l = r.sharedMaterials; l[0] = sooty; r.sharedMaterials = l; } }
            // small fires on the ground, along the way
            var low = new GameObject("GroundFire").transform; low.SetParent(root, false);
            foreach (var (x, z, s) in new[] { (-3.9f, 0.6f, 0.7f), (4.2f, 0.9f, 0.6f), (-3.3f, -6.5f, 0.9f), (3.1f, -11.5f, 0.8f), (4.5f, 4.1f, 0.7f), (-3.6f, -3.1f, 0.6f), (2.9f, -4.4f, 0.5f), (-2.9f, -12.8f, 0.8f) }) { Tongue(low, root.position + new Vector3(x, -0.03f, z), s); Tongue(low, root.position + new Vector3(x + 0.3f, -0.03f, z + 0.22f), s * 0.6f); }

            var boat = Model("Rowboat", "Boat", root, new Vector3(0.6f, 0f, 14f), 0f).transform;
            var set = root.gameObject.AddComponent<DreamSet>();
            set.mom = Puppet(root, "Mom", new Vector3(0.25f, 0f, 2.1f), 180f);
            set.takerA = Puppet(root, "TakerA", new Vector3(-1.35f, 0f, 3.3f), 10f);
            set.takerB = Puppet(root, "TakerB", new Vector3(1.9f, 0f, 3.4f), -10f);
            set.kid = Puppet(root, "Fisher", new Vector3(0.1f, 0f, 1.2f), 0f, 0.6f);      // you, when you were small
            set.boat = boat;
            set.bears = new[] { Puppet(root, "BearC", new Vector3(0.6f, 0f, -3f), 0f), Puppet(root, "BearA", new Vector3(0.6f, 0f, -5f), 0f), Puppet(root, "BearB", new Vector3(0.6f, 0f, -7f), 0f) };
            set.crew = new[] { Puppet(root, "TakerC", new Vector3(-1.3f, 0f, 7f), 90f), Puppet(root, "TakerD", new Vector3(1.6f, 0f, 11f), 268f), Puppet(root, "TakerE", new Vector3(3.2f, 0f, 9.2f), 262f), Puppet(root, "TakerF", new Vector3(-1.7f, 0f, 3.4f), 90f) };
            set.fires = fires.ToArray();
            return root;
        }
    }
}
