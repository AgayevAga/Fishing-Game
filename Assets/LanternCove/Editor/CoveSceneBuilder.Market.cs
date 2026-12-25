using System.Collections.Generic;
using LanternCove;
using UnityEditor;
using UnityEngine;

namespace LanternCove.EditorTools
{
    /// The village square: open in the middle, with three unattended stalls (bait, baskets, carpenter)
    /// facing it. You sell to Barnaby at his own
    /// stall. Nothing glows on the ground and nothing floats.
    public static partial class CoveSceneBuilder
    {
        // offsets from the plaza centre (Island.Village); also read by the dressing pass to keep clear
        internal const float StallRing = 12.5f;
        internal static readonly (ZoneKind kind, float angle)[] Stalls =
        {
            (ZoneKind.Shack, 22f), (ZoneKind.Bags, 152f),
        };
        internal static readonly List<Vector2> MarketSpots = new List<Vector2>();

        static Color ZoneColor(ZoneKind k) => k switch
        {
            ZoneKind.Bags => Palette.FishFrog,
            _ => Palette.Roof,
        };

        static Vector2 AngleOff(float deg, float r) => new Vector2(Mathf.Cos(deg * Mathf.Deg2Rad), Mathf.Sin(deg * Mathf.Deg2Rad)) * r;

        static void BuildSquare(Transform parent, Vector2 plaza, List<Light> lanterns)
        {
            MarketSpots.Clear();
            var square = new GameObject("VillageSquare").transform;
            square.SetParent(parent, false);
            var font = AssetDatabase.LoadAssetAtPath<Font>(Root + "/Fonts/LilitaOne-Regular.ttf");
            // The small village keeps its middle open: the lanterns stand out at sea (SmallSea).
            if (!Island.VillageOnly) BuildLanternTree(square, plaza, lanterns);
            MarketSpots.Add(plaza);
            foreach (var (kind, angle) in Stalls)
            {
                var at = plaza + AngleOff(angle, StallRing);
                var b = BuildBooth(square, at, YawTo(at, plaza), kind, lanterns);
                var z = b.gameObject.AddComponent<MarketZone>();
                z.kind = kind; z.color = ZoneColor(kind); z.font = font;
                MarketSpots.Add(at);
                MarketSpots.Add(plaza + AngleOff(angle, StallRing - 3f));   // keep the way in clear
            }
        }

        /// The middle of the village: a stout old tree hung with small lanterns, in a ring of stone.
        static void BuildLanternTree(Transform parent, Vector2 at, List<Light> lanterns)
        {
            var t = new GameObject("LanternTree").transform;
            t.SetParent(parent, false);
            t.position = Ground(at);
            Reserve(at, 5f);
            if (Island.VillageOnly)
            {
                Model("LanternTree", "Tree0", t, Vector3.zero, 20f, 1f, true);
                for (int i = 0; i < 10; i++)   // little lanterns on strings, at different heights
                {
                    var o = AngleOff(i * 36f, 1.5f + 0.5f * (i % 3));
                    float drop = 0.35f + 0.28f * (i % 3);
                    var line = new GameObject("String").transform;
                    line.SetParent(t, false); line.localPosition = new Vector3(o.x, 3.75f, o.y);
                    Shape(shCyl, "String", line, new Vector3(0f, -drop * 0.5f, 0f), new Vector3(0.025f, drop, 0.025f), mRope);
                    HangLantern(line, new Vector3(0f, -drop, 0f), 0.75f, 0f, false);
                }
            }
            else
            {
            Shape(Msh("WellRing", () => CozyMeshes.RoundedCylinder(1.1f, 0.9f, 0.12f, 24)), "StoneRing", t, new Vector3(0f, 0.12f, 0f), new Vector3(1.75f, 0.75f, 1.75f), mStone, default, true);
            Shape(shCyl, "Moss", t, new Vector3(0f, 0.44f, 0f), new Vector3(3.5f, 0.08f, 3.5f), Toon("SquareMoss", Palette.Moss, rim: 0.2f));
            var bark = mWoodDark;
            Shape(shCyl, "Trunk", t, new Vector3(0f, 1.7f, 0f), new Vector3(0.85f, 2.8f, 0.85f), bark, new Vector3(0f, 0f, 3f), true);
            for (int i = 0; i < 5; i++)   // roots
            {
                var o = AngleOff(i * 72f + 10f, 0.5f);
                Shape(shBall, "Root", t, new Vector3(o.x, 0.5f, o.y), new Vector3(0.55f, 0.4f, 0.55f), bark, default, true);
            }
            var leaf = Toon("SquareLeaf", Color.Lerp(Palette.Moss, Palette.FishFrog, 0.35f), rim: 0.3f);
            Shape(shBall, "Crown", t, new Vector3(0f, 4.6f, 0f), new Vector3(4.2f, 3f, 4.2f), leaf, default, true);
            for (int i = 0; i < 6; i++)
            {
                float a = i * 60f + 15f;
                var o = AngleOff(a, 1.75f);
                Shape(shCyl, "Branch", t, new Vector3(o.x * 0.5f, 3.2f, o.y * 0.5f), new Vector3(0.22f, 1.7f, 0.22f), bark, Quaternion.FromToRotation(Vector3.up, new Vector3(o.x, 1.5f, o.y)).eulerAngles, true);
                Shape(shBall, "Leaves", t, new Vector3(o.x, 4.15f + 0.35f * (i % 2), o.y), Vector3.one * (2.3f + 0.25f * (i % 3)), leaf, default, true);
            }
            for (int i = 0; i < 9; i++)   // little lanterns on strings, at different heights
            {
                var o = AngleOff(i * 40f, 1.5f + 0.6f * (i % 3) * 0.7f);
                float drop = 0.45f + 0.28f * (i % 3);
                var hang = new GameObject("Hanging").transform;
                hang.SetParent(t, false);
                hang.localPosition = new Vector3(o.x, 3.35f, o.y);
                var sway = hang.gameObject.AddComponent<Bob>();
                sway.amplitude = 0.004f; sway.frequency = 0.3f + 0.03f * i; sway.roll = 4f;
                Shape(shCyl, "String", hang, new Vector3(0f, -drop * 0.5f, 0f), new Vector3(0.025f, drop, 0.025f), mRope);
                Shape(shCube, "Cap", hang, new Vector3(0f, -drop, 0f), new Vector3(0.22f, 0.06f, 0.22f), mWoodDark, default, true);
                Shape(shCube, "Glass", hang, new Vector3(0f, -drop - 0.14f, 0f), new Vector3(0.16f, 0.22f, 0.16f), mLantern, default, true);
            }
            for (int i = 0; i < 7; i++)
            {
                var o = AngleOff(i * 51f, 1.25f);
                FlowerCluster(t, new Vector3(o.x, 0.48f, o.y), 5, 0.22f, 0.9f);
            }
            }
            var lg = new GameObject("TreeLight").AddComponent<Light>();
            lg.transform.SetParent(t, false);
            lg.transform.localPosition = new Vector3(0f, 2.6f, 0f);
            lg.type = LightType.Point; lg.color = Palette.Lantern; lg.range = 12f; lg.intensity = 0.3f; lg.shadows = LightShadows.None;
            lanterns.Add(lg);
            var col = t.gameObject.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 1.6f, 0f); col.radius = 1.95f; col.height = 4.4f;
        }

        /// A little wooden stall: counter, posts, striped awning, its wares and a honesty box.
        static Transform BuildBooth(Transform parent, Vector2 at, float yaw, ZoneKind kind, List<Light> lanterns)
        {
            var c = ZoneColor(kind);
            var b = new GameObject("Booth_" + kind).transform;
            b.SetParent(parent, false);
            b.position = Ground(at);
            b.eulerAngles = new Vector3(0f, yaw, 0f);
            var paint = Toon("Booth" + kind, c, rim: 0.25f, spec: 0.15f);
            Reserve(at, 4.5f);

            if (Island.VillageOnly) Model("Stall" + kind, "Stall", b, Vector3.zero);
            else
            {
                Shape(shCube, "Counter", b, new Vector3(0f, 0.55f, 0.35f), new Vector3(2.8f, 1.1f, 0.8f), mWood, default, true);
                Shape(shCube, "CounterTop", b, new Vector3(0f, 1.14f, 0.4f), new Vector3(3.0f, 0.1f, 1.0f), paint, default, true);
                Shape(shCube, "Back", b, new Vector3(0f, 1.3f, -0.75f), new Vector3(2.8f, 2.6f, 0.15f), mWoodAlt, default, true);
                foreach (float x in new[] { -1.4f, 1.4f })
                foreach (float zz in new[] { -0.75f, 0.85f })
                    Shape(shCyl, "Post", b, new Vector3(x, 1.3f, zz), new Vector3(0.12f, 2.6f, 0.12f), mWoodDark, default, true);
                for (int i = 0; i < 6; i++)
                    Shape(shCube, "Awning", b, new Vector3(-1.25f + i * 0.5f, 2.62f, 0.1f), new Vector3(0.5f, 0.08f, 2.1f), i % 2 == 0 ? paint : mAwningB, new Vector3(-14f, 0f, 0f), true);

                // the honesty box: a small tin with a slot and one coin left on top
                Shape(shCube, "HonestyBox", b, new Vector3(1.2f, 1.3f, 0.6f), new Vector3(0.3f, 0.24f, 0.24f), mWoodDark, new Vector3(0f, -12f, 0f), true);
                Shape(shCyl, "Coin", b, new Vector3(1.2f, 1.435f, 0.6f), new Vector3(0.12f, 0.02f, 0.12f), Toon("CoinGold", Palette.Raincoat, rim: 0.3f, spec: 0.5f));

                if (kind == ZoneKind.Shack)
                {
                    for (int i = 0; i < 4; i++)   // planks on the counter, tools on the wall
                        Shape(shCube, "Plank", b, new Vector3(-0.45f, 1.23f + i * 0.09f, 0.4f), new Vector3(1.5f - i * 0.15f, 0.08f, 0.3f), i % 2 == 0 ? mWood : mWoodAlt, new Vector3(0f, i * 7f - 10f, 0f), true);
                    Shape(shCyl, "HammerGrip", b, new Vector3(-0.6f, 1.9f, -0.62f), new Vector3(0.07f, 0.6f, 0.07f), mWood, new Vector3(0f, 0f, 20f), true);
                    Shape(shCube, "HammerHead", b, new Vector3(-0.7f, 2.18f, -0.62f), new Vector3(0.36f, 0.15f, 0.15f), mStone, new Vector3(0f, 0f, 20f), true);
                    Shape(shCube, "Saw", b, new Vector3(0.45f, 1.95f, -0.64f), new Vector3(0.8f, 0.22f, 0.04f), mStone, new Vector3(0f, 0f, -8f), true);
                    Shape(shCube, "SawGrip", b, new Vector3(0.9f, 1.89f, -0.62f), new Vector3(0.2f, 0.28f, 0.1f), paint, new Vector3(0f, 0f, -8f), true);
                }
                else if (kind == ZoneKind.Bags)
                    for (int i = 0; i < 3; i++)   // three baskets, small to big
                    {
                        float s = 0.7f + i * 0.25f;
                        Shape(shBarrel, "Basket", b, new Vector3(-0.85f + i * 0.85f, 1.19f + 0.24f * s, 0.4f), new Vector3(s, s * 0.6f, s), mWoodAlt, default, true);
                        Shape(shRope, "Rim", b, new Vector3(-0.85f + i * 0.85f, 1.19f + 0.48f * s, 0.4f), Vector3.one * s * 1.9f, paint);
                    }
                else
                    for (int i = 0; i < 3; i++)   // bait buckets with something wriggly
                    {
                        var x = -0.8f + i * 0.8f;
                        Shape(Msh("Bucket", () => CozyMeshes.RoundedCylinder(0.2f, 0.3f, 0.05f, 20, 0.02f)), "Bucket", b, new Vector3(x, 1.35f, 0.4f), Vector3.one * 1.2f, i == 1 ? paint : mCoral, default, true);
                        Shape(shBall, "Bait", b, new Vector3(x, 1.55f, 0.4f), new Vector3(0.36f, 0.1f, 0.36f), Toon("BaitPink", Palette.Blush, rim: 0.3f), default, false);
                    }
            }
            var col = b.gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 1.2f, -0.05f);
            col.size = new Vector3(3f, 2.4f, 1.8f);

            // lanterns either side of the booth
            foreach (float s in new[] { -1f, 1f })
                lanterns.Add(LanternPost(b, new Vector3(2.2f * s, 0f, 0.9f)));
            return b;
        }
    }
}
