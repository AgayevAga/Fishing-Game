using UnityEngine;

namespace LanternCove
{
    /// The ground of Fathom: the lower town by the locks, the slope, and the upper town on its hill round the Lamp Tower.
    /// The same sums as ArtSource/city_plan.py, which places the houses: change both together.
    public static class CityLand
    {
        public const float Low = 1.6f, Mid = 8f, Top = 14f, Shore = 116f;
        public static readonly Vector2 Tower = new Vector2(0f, 40f);
        static float S(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3f - 2f * t); }
        static float Soft(float t) { t = Mathf.Clamp01(t); return t + (t * t * (3f - 2f * t) - t) * 0.4f; }
        /// How far down the hill from the tower.
        public static float Hill(Vector2 l) { float dy = l.y - Tower.y; dy += 0.35f * Mathf.Max(0f, dy - 16f); return Mathf.Sqrt(l.x * l.x + dy * dy); }
        /// Metres in from the water: a round isle with the square basin of the locks cut into it.
        public static float Inland(Vector2 l)
        {
            float ax = Mathf.Abs(l.x), basin = ax > 22f && l.y > -90f ? new Vector2(ax - 22f, l.y + 90f).magnitude : Mathf.Max(ax - 22f, l.y + 90f);
            return Mathf.Min(Shore - l.magnitude, basin);
        }
        /// l: local (x right, y inland). A quay all round, straight down into the water.
        public static float Height(Isle s, Vector2 l, float d, float h) => Street(l);
        public static float Street(Vector2 l)
        {
            float t = Hill(l), h = Top - (Top - Mid) * Soft((t - 32f) / 20f) - (Mid - Low) * Soft((t - 58f) / 30f);
            return Mathf.Lerp(h, Low, S(96f, 111f, l.magnitude));
        }
        /// The streets are a model of their own (CityGround): the plain terrain keeps out of its way underneath.
        public static float Under(Isle s, float x, float z) { if (s.id != "city") return 0f; float d = Inland(s.Local(x, z)); return d > 0f ? 3.2f : 0f; }
        public static Color? Paint(Isle s, Ground g, float x, float z, float h, float n) => Inland(s.Local(x, z)) > 0f ? new Color(0.36f, 0.3f, 0.4f) : (Color?)null;
    }
}
