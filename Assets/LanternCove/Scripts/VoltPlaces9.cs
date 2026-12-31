using UnityEngine;

namespace LanternCove
{
    /// More named spots on Thunder Isle, for the story of the blue boat: where to stand, and which way to look from there.
    /// The numbers are those of ArtSource/volt9_plan.py, in the island's own frame.
    public static class VoltPlaces9
    {
        static Isle isle; static Isle S => isle ??= Isles.Named("volt");
        /// The bridge runs this way (the turn from "inland").
        public static readonly float BridgeTurn = Mathf.Atan2(VoltLand.BridgeB.x - VoltLand.BridgeA.x, VoltLand.BridgeB.y - VoltLand.BridgeA.y) * Mathf.Rad2Deg;
        public static readonly Vector2 Shed = new Vector2(-12.8f, -69.3f), Table = new Vector2(-12.5f, -22.9f), Fire = new Vector2(-46.8f, 1f), Pole1 = new Vector2(55f, -68f), Pole2 = new Vector2(80f, -66f), FarRock = new Vector2(128f, -199f);
        /// The way a boat comes home: from the far rock to the mouth of the gorge, up the gorge, under the bridge.
        public static readonly Vector2[] Way = { new Vector2(124f, -188f), new Vector2(88f, -117f), new Vector2(74f, -87f), new Vector2(66f, -70f), new Vector2(54f, -50f), new Vector2(47f, -34f), new Vector2(45.5f, -27.5f), new Vector2(43.4f, -19f) };

        static Vector3 Up(Vector2 l, float y) { var p = S.World(l); return new Vector3(p.x, y, p.y); }
        /// A point of the bridge: x to the sea side, y above the boards, z along it from the town.
        public static Vector3 OnBridge(float x, float y, float z)
        {
            var q = Quaternion.Euler(0f, BridgeTurn, 0f) * new Vector3(x, 0f, z); float u = 2f * z / 18f;
            return Up(VoltLand.Bridge + new Vector2(q.x, q.z), VoltLand.BridgeH + 0.06f + 0.9f * (1f - u * u) + y);
        }

        static (Vector2 at, float turn) Spot(string name)
        {
            switch (name)
            {
                case "shed": return (new Vector2(-10.2f, -70.7f), -58f);              // in front of it, looking in
                case "table": return (new Vector2(-12.4f, -20.7f), 181f);
                case "kettle": return (new Vector2(-46f, -1.1f), -21f);
                case "pole1": return (Pole1, 205f);
                case "pole2": return (Pole2, 170f);
                default: return (new Vector2(3.6f, S.DockY - 15f), 180f);             // the berth
            }
        }

        public static Vector3 At(string name)
        {
            switch (name)
            {
                case "bridge": return OnBridge(0.45f, 0f, 0f);
                case "lamp": return OnBridge(0.75f, 0f, 1.5f);
                case "winch": return OnBridge(1f, 0f, -4.1f);                          // where he stands and turns it
                case "berth": return S.Berth;
                case "pole1": return Up(Pole1, 0f);
                case "pole2": return Up(Pole2, 0f);
            }
            var p = S.World(Spot(name).at); return new Vector3(p.x, Mathf.Max(Island.Height(p.x, p.y), 0f), p.y);
        }

        public static float Look(string name) => S.Yaw + (name is "bridge" or "lamp" ? BridgeTurn + 90f : name == "winch" ? BridgeTurn : Spot(name).turn);
    }
}
