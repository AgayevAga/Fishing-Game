using UnityEngine;

namespace LanternCove
{
    /// Where things are in Under, for the builder and for the films: table, switch, crates, bell (the ground before its door), landing, film (the lamp rock out in the Moat).
    public static class UnderPlaces
    {
        public static Isle Isle => Isles.Named("deep");
        /// Where the bell itself stands.
        public static Vector2 BellSpot => Isle.World(12f, Isle.DockY + 9f);
        public static Vector2 Flat(string n)
        {
            var s = Isle;
            switch (n)
            {
                case "table": return s.World(0f, -19f);
                case "switch": return s.World(4.6f, -14.4f);
                case "crates": return s.World(7f, -21f);
                case "film": return s.World(-7f, -69f);
                case "landing": var l = s.Landing; return new Vector2(l.x, l.z);
                case "bell": var b = BellSpot; return b + (s.World(3f, s.DockY + 14f) - b).normalized * 3.1f;
                default: return s.World(s.village);
            }
        }
        public static Vector3 At(string n)
        {
            if (Isle == null) return default; var p = Flat(n); float y = Island.Height(p.x, p.y); return new Vector3(p.x, n == "film" ? Mathf.Max(y, 0.72f) : y, p.y);
        }
        /// Which way it looks (yaw).
        public static float Look(string n)
        {
            var from = n == "bell" ? BellSpot : Flat(n); var to = n switch { "bell" => Flat("bell"), "switch" => Flat("table"), "landing" or "film" => Isle.centre, _ => from + Isle.outward }; var d = to - from; return Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg;
        }
    }
}
