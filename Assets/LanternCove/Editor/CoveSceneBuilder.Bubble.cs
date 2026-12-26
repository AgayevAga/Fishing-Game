using System.Collections.Generic;
using LanternCove;
using UnityEditor;
using UnityEngine;

namespace LanternCove.EditorTools
{
    /// Bubble Isle, and the painted detail (Art/Detail.png) on every material.
    public static partial class CoveSceneBuilder
    {
        static Material mBubble => bubbleMat != null ? bubbleMat : bubbleMat = MakeBubble();
        static Material bubbleMat;
        static Material MakeBubble()
        {
            var m = Mat("Bubble", "LanternCove/Bubble"); m.enableInstancing = true; EditorUtility.SetDirty(m); return m;
        }

        // ------------------------------------------------------------------ painted detail

        public enum Brush { Grass, Sand, Rock, Snow, Path, Wood, Leaf, Knit, Fur, Plaster, Scales, Soap }

        static Texture2DArray detail;
        public static Texture2DArray DetailArt
        {
            get
            {
                if (detail != null) return detail;
                const string path = Root + "/Art/Detail.png";
                var im = (TextureImporter)AssetImporter.GetAtPath(path);
                if (im.textureShape != TextureImporterShape.Texture2DArray || im.sRGBTexture)
                {
                    var set = new TextureImporterSettings(); im.ReadTextureSettings(set);
                    set.textureShape = TextureImporterShape.Texture2DArray; set.flipbookColumns = 4; set.flipbookRows = 3; set.sRGBTexture = false; set.mipmapEnabled = true;
                    set.wrapMode = TextureWrapMode.Repeat; set.filterMode = FilterMode.Trilinear; set.aniso = 4; set.alphaSource = TextureImporterAlphaSource.None; set.npotScale = TextureImporterNPOTScale.None;
                    im.SetTextureSettings(set); im.maxTextureSize = 2048; im.textureCompression = TextureImporterCompression.Compressed; im.SaveAndReimport();
                }
                return detail = AssetDatabase.LoadAssetAtPath<Texture2DArray>(path);
            }
        }

        /// The painted tiles a material wears, by its name. Eyes, lamps, flames, clouds and paint stay plain.
        public static void Paint(Material m, string name)
        {
            float mode = 0f, strength = 0f, scale = 1f, local = 0f; var b = Brush.Plaster;
            void One(Brush k, float s, float size = 1f) { b = k; strength = s; scale = size; }
            if (name == "Terrain") { mode = 1f; strength = 0.62f; }
            else if (name is "VertexToon" or "VertexBoth" or "Foliage") { mode = 2f; strength = 0.6f; }
            else if (name.StartsWith("Folk")) { mode = 3f; strength = 0.5f; b = name == "FolkFur" ? Brush.Fur : Brush.Plaster; if (b == Brush.Plaster) { strength = 0.3f; scale = 0.4f; } }
            else if (name.StartsWith("Wood") || name.StartsWith("Booth")) One(Brush.Wood, 0.6f);
            else if (name.StartsWith("Wall") || name == "Cream") One(Brush.Plaster, 0.55f);
            else if (name.StartsWith("Roof")) One(Brush.Scales, 0.6f, 3.2f);
            else if (name == "Stone") One(Brush.Rock, 0.6f);
            else if (name.StartsWith("Awning") || name == "Rope") One(Brush.Knit, 0.5f, 1.4f);
            else if (name == "Fur") One(Brush.Fur, 0.5f);
            else if (name == "FishSkin") { One(Brush.Scales, 0.42f); local = 1f; }
            m.SetTexture("_Detail", DetailArt); m.SetFloat("_DetailStrength", strength); m.SetFloat("_DetailMode", mode); m.SetFloat("_DetailLayer", (float)b); m.SetFloat("_DetailScale", scale); m.SetFloat("_DetailLocal", local);
            EditorUtility.SetDirty(m);
        }

        /// Fur for the furry ones; frogs, axolotls and the like are smooth.
        static Material FolkSkin(string who) => Toon(who is "Fen" or "Pearl" or "Blip" or "Fizz" or "Suds" or "Olga" or "Marina" or "Otto" or "Finn" or "Tarik" or "Lulu" or "Dorsa" or "Ori" or "Coral" or "Bosun" or "Pip" or "Dot" or "Sepia" or "Tank" or "Quill" or "Wick" ? "FolkSmooth" : "FolkFur", Color.white, rim: 0.28f, spec: 0.12f, vcol: 1f);

        // ------------------------------------------------------------------ Bubble Isle

        static Light BubbleLamp(Transform parent, Vector2 p, float yaw)
        {
            var t = Model("BubbleLamp", "BubbleLamp", parent, Ground(p), yaw - 90f, 1.05f);
            var c = t.AddComponent<CapsuleCollider>(); c.center = new Vector3(0f, 1f, 0f); c.radius = 0.12f; c.height = 2f;
            var l = new GameObject("LampLight").AddComponent<Light>(); l.transform.SetParent(t.transform, false); l.transform.localPosition = new Vector3(0.44f, 2.2f, 0f);
            l.type = LightType.Point; l.color = new Color(1f, 0.82f, 0.62f); l.range = 8.5f; l.intensity = 0.2f; l.shadows = LightShadows.None;
            return l;
        }

        static void Pad(Transform things, Vector2 p, float size, float power)
        {
            var g = Model("BubblePad", "BubblePad", things, Ground(p) + Vector3.down * 0.04f, R(0f, 360f), size); g.AddComponent<MeshCollider>().sharedMesh = g.GetComponent<MeshFilter>().sharedMesh;
            float r = shBall.bounds.extents.x;
            var dome = NoShadowed(Shape(shBall, "Dome", g.transform, new Vector3(0f, 0.12f, 0f), new Vector3(0.84f, 0.62f, 0.84f) / r, mBubble));
            var pad = g.AddComponent<BubblePad>(); pad.dome = dome.transform; pad.power = power;
            Claim(p, 1.6f * size);
        }
        static GameObject NoShadowed(GameObject g) { NoShadow(g); return g; }

        static void BubbleHomes(Isle s, Transform things, Transform veg, Transform folk, Vector2 v, List<Light> lanterns)
        {
            Vector2 L(float x, float y) => s.World(s.village + new Vector2(x, y));
            foreach (var (x, y) in new[] { (-12.5f, 14f), (16f, -4f), (-16f, -5.5f), (16.5f, 12.5f) })
            {
                var p = L(x, y); float yaw = YawTo(p, v);
                Solid("BubbleHouse", things, p, yaw, 1f, 0.1f, 4.4f);
                Claim(p + Dir2(yaw) * 3.8f, 2f);
            }
            foreach (var (x, y) in new[] { (-3.6f, 5.6f), (3.8f, 6.6f), (-2.8f, -8.4f), (3.6f, -7f) }) { lanterns.Add(BubbleLamp(things, L(x, y), YawTo(L(x, y), v))); Claim(L(x, y), 0.8f); }

            // bubbles to bounce on: by the square, along the west path, and one that throws you up the hill
            Pad(things, L(0.4f, 8.6f), 1.15f, 11.5f); Pad(things, L(5.2f, 9.6f), 0.95f, 10f);
            Pad(things, s.World(-23.5f, -3f), 1.1f, 12f); Pad(things, s.World(-26.5f, 9f), 1.35f, 15f); Pad(things, s.World(-32f, 6f), 1f, 12f); Pad(things, s.World(19f, 7f), 1.25f, 14f);

            // the old horn on the hill
            var at = s.World(4f, 26f); float face = s.Yaw + 180f;
            var horn = Solid("BubbleHorn", things, at, face, 1.35f, 0.15f, 3.4f);
            var mouth = new GameObject("Mouth").transform; mouth.SetParent(horn.transform, false); mouth.localPosition = new Vector3(0f, 3.55f, 0f);
            var b = horn.AddComponent<BubbleHorn>(); b.mouth = mouth; b.ball = shBall; b.film = mBubble;
            var wait = s.World(8.6f, 23f); b.wait = Ground(wait) + Vector3.up * 1.5f; Claim(wait, 2.4f);
            Vector3 Fly(float x, float y, float up) { var p = s.World(x, y); return new Vector3(p.x, up, p.y); }
            var end = Ground(L(-1f, 4.2f)) + Vector3.up * 1.5f;
            b.way = new[] { Fly(14f, 28f, 15f), Fly(2f, 42f, 21f), Fly(-26f, 28f, 20f), Fly(-40f, 0f, 17f), Fly(-24f, -34f, 14f), Fly(6f, -46f, 12f), Fly(17f, -30f, 9f), Fly(6f, -19f, 5.5f), end };

            Folk(folk, "Blip", L(2.5f, 0f), 0f, 0.62f, Villager.Habit.Play, 3.1f, L(2.5f, 0f), L(1.4f, 3.4f), L(-2.4f, 2f), L(-3f, -2f), L(1f, -3.4f));
            Folk(folk, "Fizz", s.World(0.4f, 21.6f), s.Yaw + 165f, 1f, Villager.Habit.Stand);

            Chapter.Beachside(out var stage, out _); Claim(new Vector2(stage.x, stage.z), 6.5f);   // where the whale is met: no coral in the picture
            // the bubble down to Under, once there is one, and the lights you see down there at night
            var by = s.World(-6.5f, s.DockY + 3f); var gate = new GameObject("DiveGate"); gate.transform.SetParent(things, false); gate.transform.position = Ground(by); Claim(by, 2.6f);
            var dive = Diver(gate.transform); dive.SetActive(false); var wd = gate.AddComponent<WhenDone>(); wd.key = "dive"; wd.show = new[] { dive };
            var far = new GameObject("SeaLights"); far.transform.SetParent(things, false); var glow = Mat("SeaGlow", "LanternCove/Glow"); var sl = far.AddComponent<SeaLights>(); var spots = new List<MeshRenderer>();
            for (int i = 0; i < 11; i++)
            {
                var o = s.World(R(-13f, 15f), -s.radius - R(30f, 62f)); var q = GameObject.CreatePrimitive(PrimitiveType.Quad); Object.DestroyImmediate(q.GetComponent<Collider>()); q.name = "Light"; q.transform.SetParent(far.transform, false); q.transform.position = new Vector3(o.x, 0.05f, o.y); q.transform.rotation = Quaternion.Euler(90f, R(0f, 360f), 0f);
                float k = R(2.4f, 7f); q.transform.localScale = new Vector3(k, k * 0.8f, 1f); var mr = q.GetComponent<MeshRenderer>(); mr.sharedMaterial = glow; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.enabled = false; spots.Add(mr);
            }
            sl.lights = spots.ToArray();

            IsleHamlet(s, things, v, lanterns);
            Scatter(s, 15, 2f, 7f, 6f, 4.4f, (p, h) => h > 1f, (p, h) =>
            {
                var t = Model(Pick("BubbleTreeA", "BubbleTreeB"), "Tree", veg, Ground(p) + Vector3.down * 0.12f, R(0f, 360f), R(0.85f, 1.2f), true); Trunk(t, 0.4f, 3f); Claim(p, 1.7f);
            });
            Scatter(s, 46, 0.5f, 2.6f, 3f, 2.7f, (p, h) => h > 0.7f, (p, h) => { Detail(Model("BubbleReed", "Bush", veg, Ground(p) + Vector3.down * 0.04f, R(0f, 360f), R(0.85f, 1.4f), true)); Claim(p, 0.5f); });
            Scatter(s, 20, 0.8f, 4.4f, -3f, 3.6f, (p, h) => h > -0.9f && h < 1.6f, (p, h) => { Solid("SoapCoral", things, p, R(0f, 360f), R(0.9f, 1.9f), 0.08f, 1f, true); });
            Scatter(s, 9, 0.8f, 6f, -3f, 4f, (p, h) => h > -1f && h < 1f, (p, h) => { float k = R(0.7f, 1.6f); Solid(Pick("RockA", "RockB", "RockC"), things, p, R(0f, 360f), k, 0.15f * k, k * 0.8f, true); });
        }
    }
}
