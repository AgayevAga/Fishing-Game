using UnityEngine;

namespace LanternCove
{
    /// Named spots on Thunder Isle, for the story: where to stand, and which way to look from there.
    public static class VoltPlaces
    {
        static Isle isle; static Isle S => isle ??= Isles.Named("volt");

        // the island's own frame, and the turn from there: 0 looks inland to the spire, 180 out to sea
        static (Vector2 at, float turn) Spot(string name)
        {
            switch (name)
            {
                case "dock": return (new Vector2(0f, S.DockY + 2.5f), 180f);
                case "harbour": return (new Vector2(3.4f, -66f), 0f);
                case "square": return (new Vector2(0f, -45f), 0f);
                case "shop": return (new Vector2(-7.2f, -45f), -45f);
                case "step": return (new Vector2(0f, -61.4f), 0f);
                case "middle": return (new Vector2(0f, -20f), 180f);
                case "ear": return (new Vector2(-8.4f, -19f), 200f);
                case "upper": return (new Vector2(0f, 7f), 0f);
                case "spire": return (new Vector2(0f, 27.5f), 0f);
                case "bridge": return (new Vector2(36f, -31.8f), 66f);
                case "clearing": return (new Vector2(-48.6f, -1f), 200f);
                case "view": return (new Vector2(62f, 2f), -112f);       // back over the gorge to the whole city
                default:
                    // the beach: just above the foam, whatever the coast does there
                    var p = new Vector2(-24f, -66f); for (int i = 0; i < 60 && Island.Height(S.World(p).x, S.World(p).y) > 0.55f; i++) p += p.normalized * 0.4f;
                    return (p, 24f);
            }
        }

        public static Vector3 At(string name) { var p = S.World(Spot(name).at); return new Vector3(p.x, Mathf.Max(Island.Height(p.x, p.y), 0f), p.y); }
        public static float Look(string name) => S.Yaw + Spot(name).turn;
        /// The tip of the great spire, the glass ball in its crown, and the tops of the coil towers: for the lens and for lightning.
        public static Vector3 SpireTop => Up(VoltLand.Spire, VoltLand.Court + SpireTall);
        public static Vector3 SpireCrown => Up(VoltLand.Spire, VoltLand.Court + 34.95f);
        public const float SpireTall = 44f, CoilTall = 14.4f;
        static Vector3 Up(Vector2 l, float y) { var p = S.World(l); return new Vector3(p.x, y, p.y); }
    }
}
