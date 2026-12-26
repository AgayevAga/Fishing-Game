using System.Collections.Generic;
using UnityEngine;

namespace LanternCove
{
    /// Where things happen in Fathom. Numbers from ArtSource/city_plan.py, in the isle's own frame.
    public static class CityPlaces
    {
        const float Street = -99f;
        // x, y inland, height (or on the street), the way you look
        static readonly Dictionary<string, Vector4> all = new Dictionary<string, Vector4>
        {
            ["kiosk"] = new Vector4(12.2f, -76.4f, Street, 40f), ["noodles"] = new Vector4(-35.6f, -41.9f, Street, 258.179f), ["cafe"] = new Vector4(0f, 60.5f, Street, 0f),
            ["bell"] = new Vector4(-13f, -103.6f, 1.6f, 180f), ["locks"] = new Vector4(0f, -131.5f, 1.6f, 180f), ["square"] = new Vector4(0f, -73.5f, Street, 0f), ["tower"] = new Vector4(0f, 29.5f, Street, 0f),
            ["glass1"] = new Vector4(-112.47f, -78.752f, 1.6f, 235f), ["glass2"] = new Vector4(120.085f, -66.564f, 1.6f, 119f), ["glass3"] = new Vector4(0f, 137.3f, 1.6f, 0f), ["rail"] = new Vector4(52.542f, -126.849f, 1.6f, 157.5f),
            ["avenue"] = new Vector4(0f, -40f, Street, 0f), ["view"] = new Vector4(0f, -7f, Street, 180f),
        };
        public static Vector3 World(float x, float y, float h) { var w = Isles.Named("city").World(x, y); return new Vector3(w.x, h, w.y); }
        /// The ground there; nothing (zero) for a name nobody knows.
        public static Vector3 At(string name) => all.TryGetValue(name, out var p) ? World(p.x, p.y, p.z > -90f ? p.z : CityLand.Street(new Vector2(p.x, p.y))) : Vector3.zero;
        /// The way you look when you stand there, as a yaw.
        public static float Look(string name) => Isles.Named("city").Yaw + (all.TryGetValue(name, out var p) ? p.w : 0f);
    }
}
