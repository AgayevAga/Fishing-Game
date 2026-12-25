using System.IO;
using UnityEditor;
using UnityEngine;

namespace LanternCove.EditorTools
{
    /// Photographs the Blender UI kit (ArtSource/uikit.py) into sprites, with the game's own shader.
    public static class UiKitBuilder
    {
        const string Dir = "Assets/LanternCove/Models/Ui/", ArtDir = "Assets/LanternCove/Art/Ui/";

        [MenuItem("Lantern Cove/Rebuild UI Pictures")]
        public static string Build()
        {
            Directory.CreateDirectory(ArtDir);
            const string mats = "Assets/LanternCove/Materials/";
            var skin = AssetDatabase.LoadAssetAtPath<Material>(mats + "FishSkin.mat");
            var glow = AssetDatabase.LoadAssetAtPath<Material>(mats + "FishGlow.mat");
            var line = AssetDatabase.LoadAssetAtPath<Material>(mats + "Outline.mat");
            int n = 0;
            foreach (var path in Directory.GetFiles(Dir, "*.fbx"))
            {
                var p = path.Replace('\\', '/');
                string id = Path.GetFileNameWithoutExtension(p);
                var root = new GameObject("Photo") { hideFlags = HideFlags.HideAndDontSave };
                var b = new Bounds(); bool first = true;
                foreach (var a in AssetDatabase.LoadAllAssetsAtPath(p))
                    if (a is Mesh m)
                    {
                        var g = new GameObject("p") { hideFlags = HideFlags.HideAndDontSave };
                        g.transform.SetParent(root.transform, false);
                        g.AddComponent<MeshFilter>().sharedMesh = m;
                        g.AddComponent<MeshRenderer>().sharedMaterials = new[] { m.name.EndsWith("_Glow") ? glow : skin, line };
                        if (first) { b = m.bounds; first = false; } else b.Encapsulate(m.bounds);
                    }
                bool icon = id.StartsWith("Icon");
                bool flat = !icon || id is "IconSun" or "IconMoon" or "IconCloud" or "IconRain" or "IconStorm" or "IconFog" or "IconStar" or "IconRod" or "IconBobber";
                float yaw = flat ? 180f : id == "IconCoin" ? 158f : id == "IconPin" ? 235f : id == "IconBook" ? 156f : 152f, pitch = flat ? 0f : 14f;
                float aspect = icon ? 1f : b.size.x / b.size.y;
                int h = icon ? 192 : Mathf.RoundToInt(b.size.y * 170f);
                File.WriteAllBytes(ArtDir + id + ".png", PhotoBooth.Shoot(root, yaw, pitch, h, icon ? 1.08f : 1.05f, icon ? 1f : 2.1f / h * 100f * 1.05f, aspect, icon ? 1.05f : 0.82f, icon ? 1f : 0.8f));
                n++;
            }
            foreach (var id in new[] { "PanelPaper", "PillPaper", "SlotPaper", "RibbonBlue" }) Plain(id);
            AssetDatabase.Refresh();
            return n + " UI pictures, " + Library() + " in the library";
        }

        public const string AssetPath = "Assets/LanternCove/Models/Ui/UiPictures.asset";

        /// What the paper look uses. Only these end up in a build; the wood and clay pieces stay out.
        static readonly string[] Used =
        {
            "PlainPanelPaper", "PlainPillPaper", "PlainSlotPaper", "PlainRibbonBlue", "SlotPaper", "KeyCap",
            "IconCoin", "IconJar", "IconSun", "IconMoon", "IconCloud", "IconRain", "IconStorm", "IconFog",
            "IconStar", "IconRod", "IconBait", "IconBook", "IconBobber", "IconPin", "IconBag", "IconShack", "IconLantern", "IconBoat", "IconSail", "IconFishBox", "IconBin",
        };

        /// A grey copy whose face is white, so one picture can be cream, yellow, green or coral.
        static void Plain(string id)
        {
            var tex = new Texture2D(2, 2);
            tex.LoadImage(File.ReadAllBytes(ArtDir + id + ".png"));
            var px = tex.GetPixels();
            float V(Color c) => Mathf.Max(c.r, Mathf.Max(c.g, c.b));
            bool slot = id.StartsWith("Slot");
            float face = V(tex.GetPixel(slot ? tex.width / 20 : tex.width / 2, tex.height / 2));
            for (int i = 0; i < px.Length; i++)
            {
                float v = Mathf.Clamp01(V(px[i]) / face);
                px[i] = new Color(v, v, v, px[i].a);
            }
            tex.SetPixels(px);
            File.WriteAllBytes(ArtDir + "Plain" + id + ".png", tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        public static int Library()
        {
            var lib = AssetDatabase.LoadAssetAtPath<UiPictures>(AssetPath);
            if (lib == null) { lib = ScriptableObject.CreateInstance<UiPictures>(); AssetDatabase.CreateAsset(lib, AssetPath); }
            var list = new System.Collections.Generic.List<Sprite>();
            foreach (var id in Used)
            {
                string p = ArtDir + id + ".png";
                if (!(AssetImporter.GetAtPath(p) is TextureImporter im)) { Debug.LogError("Missing UI picture " + p); continue; }
                im.textureType = TextureImporterType.Sprite;
                im.spriteImportMode = SpriteImportMode.Single;
                im.npotScale = TextureImporterNPOTScale.None;
                im.mipmapEnabled = true;
                im.alphaIsTransparency = true;
                im.wrapMode = TextureWrapMode.Clamp;
                im.filterMode = FilterMode.Trilinear;
                im.textureCompression = TextureImporterCompression.Uncompressed;
                var st = new TextureImporterSettings();
                im.ReadTextureSettings(st); st.spriteMeshType = SpriteMeshType.FullRect; im.SetTextureSettings(st);
                im.SaveAndReimport();
                list.Add(AssetDatabase.LoadAssetAtPath<Sprite>(p));
            }
            lib.all = list.ToArray();
            UiPictures.I = lib; UiPictures.Forget();
            EditorUtility.SetDirty(lib);
            AssetDatabase.SaveAssetIfDirty(lib);
            return list.Count;
        }
    }
}
