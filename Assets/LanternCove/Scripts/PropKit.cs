using UnityEngine;

namespace LanternCove
{
    /// Builds small toon props from primitives at runtime, in the game's ink-outlined style.
    public static class PropKit
    {
        static MaterialPropertyBlock mpb;

        public static GameObject Part(Transform parent, PrimitiveType type, Vector3 pos, Vector3 scale, Vector3 euler, Color color, bool outline = true, bool keepCollider = false)
        {
            var go = GameObject.CreatePrimitive(type);
            if (!keepCollider) Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localEulerAngles = euler;
            go.transform.localScale = scale;
            var r = go.GetComponent<Renderer>();
            var fc = FishingController.I;
            if (fc != null && fc.fishMaterial != null)
                r.sharedMaterials = outline && fc.outlineMaterial != null ? new[] { fc.fishMaterial, fc.outlineMaterial } : new[] { fc.fishMaterial };
            Tint(r, color);
            return go;
        }

        public static void Tint(Renderer r, Color color)
        {
            if (mpb == null) mpb = new MaterialPropertyBlock();
            r.GetPropertyBlock(mpb);
            mpb.SetColor("_BaseColor", color);
            r.SetPropertyBlock(mpb);
        }

        /// A small hanging lantern with its own warm light. Returns the light.
        public static Light HangingLantern(Transform parent, Vector3 pos, float range = 5f)
        {
            var root = new GameObject("Lantern").transform;
            root.SetParent(parent, false);
            root.localPosition = pos;
            Part(root, PrimitiveType.Cylinder, new Vector3(0f, 0.32f, 0f), new Vector3(0.03f, 0.18f, 0.03f), Vector3.zero, Palette.Ink, false);
            Part(root, PrimitiveType.Cube, new Vector3(0f, 0.1f, 0f), new Vector3(0.26f, 0.05f, 0.26f), Vector3.zero, Palette.DockDark);
            Part(root, PrimitiveType.Cube, new Vector3(0f, -0.08f, 0f), new Vector3(0.2f, 0.28f, 0.2f), Vector3.zero, Palette.Lantern);
            Part(root, PrimitiveType.Cube, new Vector3(0f, -0.25f, 0f), new Vector3(0.26f, 0.05f, 0.26f), Vector3.zero, Palette.DockDark);
            var l = new GameObject("Light").AddComponent<Light>();
            l.transform.SetParent(root, false);
            l.transform.localPosition = new Vector3(0f, -0.08f, 0.3f);
            l.type = LightType.Point;
            l.color = new Color(1f, 0.78f, 0.45f);
            l.range = range;
            l.intensity = 0f;
            l.shadows = LightShadows.None;
            return l;
        }

        /// Ground height under a point (terrain, or the water surface if that's higher).
        public static float GroundY(float x, float z)
        {
            float h = Island.Height(x, z);
            if (Island.WaterAt(x, z, out float lvl) != WaterZone.None) h = Mathf.Max(h, lvl);
            return h;
        }
    }
}
