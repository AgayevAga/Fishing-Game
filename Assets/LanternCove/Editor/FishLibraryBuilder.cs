using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace LanternCove.EditorTools
{
    /// Collects the Blender fish into one FishModels asset and photographs each with the game's own
    /// shader, so the pictures in the journal, bag and cards are the very fish you pull out.
    public static class FishLibraryBuilder
    {
        const string Dir = "Assets/LanternCove/Models/Fish/", ArtDir = "Assets/LanternCove/Art/Fish/";
        public const string AssetPath = "Assets/LanternCove/Models/Fish/FishModels.asset";

        /// What can still be met in the game. The retired fish keep their models in the folder, not in the build.
        static HashSet<string> Kept
        {
            get
            {
                var k = new HashSet<string> { "OldBoot", "SunkenChest", "MessageBottle" };      // The whale has a skeleton: lib.whale
                foreach (var f in FishTable.All) k.Add(FishModels.Id(f.name));
                foreach (var f in Finds.All) k.Add(FishModels.Id(f.name));
                return k;
            }
        }

        [MenuItem("Lantern Cove/Rebuild Fish Library")]
        public static string Build()
        {
            var lib = AssetDatabase.LoadAssetAtPath<FishModels>(AssetPath);
            if (lib == null) { lib = ScriptableObject.CreateInstance<FishModels>(); AssetDatabase.CreateAsset(lib, AssetPath); }
            const string mats = "Assets/LanternCove/Materials/";
            lib.skin = AssetDatabase.LoadAssetAtPath<Material>(mats + "FishSkin.mat");
            lib.outline = AssetDatabase.LoadAssetAtPath<Material>(mats + "Outline.mat");
            if (lib.skin == null)
            {
                lib.skin = new Material(Shader.Find("LanternCove/CozyToon")) { name = "FishSkin" };
                AssetDatabase.CreateAsset(lib.skin, mats + "FishSkin.mat");
            }
            lib.skin.CopyPropertiesFromMaterial(AssetDatabase.LoadAssetAtPath<Material>(mats + "Fish.mat"));
            lib.skin.SetFloat("_VertexColorAmount", 1f);
            lib.skin.SetColor("_BaseColor", Color.white);
            lib.skin.SetFloat("_Cull", 0f);                 // the worm's open mouth and thin tails have only one side
            CoveSceneBuilder.Paint(lib.skin, "FishSkin");
            lib.glow = AssetDatabase.LoadAssetAtPath<Material>(mats + "FishGlow.mat");
            if (lib.glow == null) { lib.glow = new Material(lib.skin) { name = "FishGlow" }; AssetDatabase.CreateAsset(lib.glow, mats + "FishGlow.mat"); }
            lib.glow.CopyPropertiesFromMaterial(lib.skin);
            lib.glow.SetColor("_EmissionColor", new Color(0.55f, 0.5f, 0.38f));
            if (lib.whaleSkin == null) { lib.whaleSkin = new Material(lib.skin) { name = "WhaleSkin" }; AssetDatabase.CreateAsset(lib.whaleSkin, mats + "WhaleSkin.mat"); }
            lib.whaleSkin.CopyPropertiesFromMaterial(lib.skin); lib.whaleSkin.SetFloat("_DetailStrength", 0f); lib.whaleSkin.SetFloat("_SpecStrength", 0.62f); lib.whaleSkin.SetFloat("_Cull", 2f); EditorUtility.SetDirty(lib.whaleSkin);
            EditorUtility.SetDirty(lib.skin); EditorUtility.SetDirty(lib.glow);

            lib.whale = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/LanternCove/Models/Whale/GreatWhaleRig.fbx");
            if (lib.whale == null) Debug.LogError("The whale's model is missing: Models/Whale/GreatWhaleRig.fbx");
            lib.shark = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/LanternCove/Models/Shark/Shark.fbx"); lib.ray = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/LanternCove/Models/Shark/Ray.fbx");
            if (lib.shark == null || lib.ray == null) Debug.LogError("The shark or the ray is missing: Models/Shark/Shark.fbx, Ray.fbx");

            var list = new List<FishModels.Entry>();
            foreach (var path in Directory.GetFiles(Dir, "*.fbx"))
            {
                var p = path.Replace('\\', '/');
                if (!Kept.Contains(Path.GetFileNameWithoutExtension(p))) continue;
                var e = new FishModels.Entry { id = Path.GetFileNameWithoutExtension(p) };
                foreach (var a in AssetDatabase.LoadAllAssetsAtPath(p))
                    if (a is Mesh m) { if (m.name.EndsWith("_Tail")) e.tail = m; else if (m.name.EndsWith("_Glow")) e.glow = m; else e.body = m; }
                if (e.id == "DuneWorm")
                {
                    // the big one's own skin (WormBody), so the picture is the very worm you fight
                    const string at = "Assets/LanternCove/Models/Fish/DuneWormSmall.asset"; var small = WormBody.Small(); var had = AssetDatabase.LoadAssetAtPath<Mesh>(at); if (had == null) { AssetDatabase.CreateAsset(small, at); had = small; } else { EditorUtility.CopySerialized(small, had); had.name = "DuneWormSmall"; EditorUtility.SetDirty(had); } e.body = had; e.tail = null; e.glow = null;
                }
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(p);
                foreach (var t in go.GetComponentsInChildren<Transform>(true)) if (t.name.EndsWith("_Tail")) e.tailPivot = t.localPosition;
                list.Add(e);
            }
            list.Sort((a, b) => string.CompareOrdinal(a.id, b.id));
            lib.all = list.ToArray();
            lib.OnDisableForEditor();

            Directory.CreateDirectory(ArtDir);
            foreach (var e in list) File.WriteAllBytes(ArtDir + e.id + ".png", Photograph(lib, e, 256));
            AssetDatabase.Refresh();
            foreach (var e in list)
            {
                var ti = (TextureImporter)AssetImporter.GetAtPath(ArtDir + e.id + ".png");
                if (ti.textureType != TextureImporterType.Sprite || !ti.mipmapEnabled)
                {
                    ti.textureType = TextureImporterType.Sprite; ti.spriteImportMode = SpriteImportMode.Single;
                    ti.mipmapEnabled = true; ti.alphaIsTransparency = true; ti.wrapMode = TextureWrapMode.Clamp;
                    ti.textureCompression = TextureImporterCompression.CompressedHQ; ti.SaveAndReimport();
                }
                e.art = AssetDatabase.LoadAssetAtPath<Sprite>(ArtDir + e.id + ".png");
            }
            EditorUtility.SetDirty(lib);
            AssetDatabase.SaveAssets();
            return list.Count + " fish";
        }

        static byte[] Photograph(FishModels lib, FishModels.Entry e, int size)
        {
            var root = new GameObject("Photo") { hideFlags = HideFlags.HideAndDontSave };
            void Part(Mesh m, Material mat, Vector3 at)
            {
                if (m == null) return;
                var g = new GameObject("p") { hideFlags = HideFlags.HideAndDontSave };
                g.transform.SetParent(root.transform, false); g.transform.localPosition = at;
                g.AddComponent<MeshFilter>().sharedMesh = m;
                g.AddComponent<MeshRenderer>().sharedMaterials = new[] { mat, lib.outline };
            }
            Part(e.body, lib.skin, Vector3.zero); Part(e.tail, lib.skin, e.tailPivot); Part(e.glow, lib.glow, Vector3.zero);
            bool upright = e.id is "OldBoot" or "StarlightJelly" or "KrakenSquidling" or "SunkenChest" or "Moonmaw" or "BubblegumPuffer" or "PuddleFrogfish" or "AbyssAngler" or "PenguinPuffer" or "SnowballSmelt" or "CactusPuffer" or "PopcornPuffer";
            float yaw = e.id is "SunsetRay" or "DuneRay" or "DuneWorm" or "SandDab" or "SlipperSole" ? -138f : e.id == "PearlSeahorse" ? -118f : upright ? -142f : -112f, pitch = e.id is "SandDab" or "SlipperSole" ? 62f : e.id is "SunsetRay" or "DuneRay" ? 42f : e.id == "SunkenChest" ? 24f : 8f;
            return PhotoBooth.Shoot(root, yaw, pitch, size);
        }
    }

    /// Takes a picture of one object on a clear background, lit the same way every time.
    public static class PhotoBooth
    {
        /// yaw turns the model (nose at +z) in front of the camera; the picture is cropped square.
        public static byte[] Shoot(GameObject root, float yaw, float pitch, int size, float margin = 1.06f, float outline = 1f, float aspect = 1f, float sunPower = 1.15f, float sky = 1f)
        {
            const int layer = 31; const int up = 3;
            var at = new Vector3(0f, -600f, 0f);
            root.transform.position = at;
            root.transform.rotation = Quaternion.Euler(-pitch, 0f, 0f) * Quaternion.Euler(0f, yaw, 0f);
            foreach (var t in root.GetComponentsInChildren<Transform>()) t.gameObject.layer = layer;
            Vector3 lo = Vector3.one * 1e9f, hi = -lo;                                              // true silhouette bounds, not boxes of boxes
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>())
                foreach (var v in mf.sharedMesh.vertices) { var w = mf.transform.TransformPoint(v); lo = Vector3.Min(lo, w); hi = Vector3.Max(hi, w); }
            var mid = (lo + hi) * 0.5f;
            float half = Mathf.Max((hi.y - lo.y) * 0.5f, (hi.x - lo.x) * 0.5f / aspect) * margin;

            var off = new List<Light>();
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.enabled) { l.enabled = false; off.Add(l); }
            bool fog = RenderSettings.fog; RenderSettings.fog = false;
            var am = RenderSettings.ambientMode; var ac = RenderSettings.ambientLight; var probe = RenderSettings.ambientProbe;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.62f, 0.62f, 0.68f) * sky;
            var lg = new GameObject("PhotoSun") { hideFlags = HideFlags.HideAndDontSave };
            var sun = lg.AddComponent<Light>(); sun.type = LightType.Directional; sun.intensity = sunPower; sun.color = new Color(1f, 0.97f, 0.9f); sun.shadows = LightShadows.None;
            lg.transform.rotation = Quaternion.Euler(46f, 28f, 0f);
            var cg = new GameObject("PhotoCam") { hideFlags = HideFlags.HideAndDontSave };
            var cam = cg.AddComponent<Camera>();
            cam.orthographic = true; cam.orthographicSize = half; cam.aspect = aspect; cam.cullingMask = 1 << layer;
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.clear; cam.nearClipPlane = 0.01f; cam.farClipPlane = 30f;
            cam.transform.position = new Vector3(mid.x, mid.y, mid.z - 12f); cam.transform.rotation = Quaternion.identity;
            int W = Mathf.RoundToInt(size * aspect);
            var rt = RenderTexture.GetTemporary(W * up, size * up, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB, 4);
            cam.targetTexture = rt;
            var mats = new Dictionary<Material, float>();
            foreach (var r in root.GetComponentsInChildren<Renderer>())
                foreach (var m in r.sharedMaterials) if (m.HasProperty("_OutlineWidth") && !mats.ContainsKey(m)) mats[m] = m.GetFloat("_OutlineWidth");
            foreach (var m in mats.Keys) m.SetFloat("_OutlineWidth", 0.011f * size * up * outline);
            byte[] png;
            try
            {
                cam.Render();
                var prev = RenderTexture.active; RenderTexture.active = rt;
                var big = new Texture2D(W * up, size * up, TextureFormat.RGBA32, false);
                big.ReadPixels(new Rect(0, 0, W * up, size * up), 0, 0); big.Apply();
                RenderTexture.active = prev;
                var src = big.GetPixels32(); var dst = new Color32[W * size];
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < W; x++)
                    {
                        float r = 0, g = 0, b = 0, a = 0;                                           // alpha-weighted shrink, so edges don't go dark
                        for (int j = 0; j < up; j++) for (int i = 0; i < up; i++) { var c = src[(y * up + j) * W * up + x * up + i]; float q = c.a / 255f; r += c.r * q; g += c.g * q; b += c.b * q; a += q; }
                        dst[y * W + x] = a > 0f ? new Color32((byte)(r / a), (byte)(g / a), (byte)(b / a), (byte)(a / (up * up) * 255f)) : new Color32(46, 34, 51, 0);
                    }
                var tex = new Texture2D(W, size, TextureFormat.RGBA32, false); tex.SetPixels32(dst); tex.Apply();
                png = tex.EncodeToPNG();
                Object.DestroyImmediate(big); Object.DestroyImmediate(tex);
            }
            finally
            {
                foreach (var kv in mats) kv.Key.SetFloat("_OutlineWidth", kv.Value);
                foreach (var l in off) l.enabled = true;
                RenderSettings.fog = fog; RenderSettings.ambientMode = am; RenderSettings.ambientLight = ac; RenderSettings.ambientProbe = probe;
                cam.targetTexture = null; RenderTexture.ReleaseTemporary(rt);
                Object.DestroyImmediate(cg); Object.DestroyImmediate(lg); Object.DestroyImmediate(root);
            }
            return png;
        }
    }
}
