using UnityEngine;

namespace LanternCove
{
    /// The sea chart: drawn once from the real islands, in ink on old paper. Only what you have heard of
    /// is on it: the rest is blank paper until somebody tells you.
    public static class MapArt
    {
        /// The world area on the chart (x, z of the lower left corner, then the size).
        public static readonly Rect Area = new Rect(-130f, -260f, 836f, 550f);
        static Texture2D tex; static Color32[] full; static byte[] owner; static int drawn = -1;

        static bool Told(int isle) => Chapter.NameOf(Isles.All[isle]) != "???";
        static bool StormTold => Chapter.Done("snow") || Isles.Been(Isles.All[3]);
        static int Sign { get { int k = StormTold ? 1 : 0; for (int i = 0; i < Isles.All.Length; i++) if (Told(i)) k |= 2 << i; return k; } }

        /// Draws in what you have been told since the last time.
        public static void Refresh()
        {
            if (tex == null || full == null || Sign == drawn) return;
            drawn = Sign; bool storm = StormTold; var told = new bool[Isles.All.Length]; for (int i = 0; i < told.Length; i++) told[i] = Told(i);
            var px = new Color32[full.Length]; Color paper = new Color(0.93f, 0.86f, 0.71f);
            for (int i = 0; i < px.Length; i++) { int o = owner[i]; bool show = (o & 16) != 0 ? storm : told[o & 15]; px[i] = show ? full[i] : Color.Lerp(full[i], paper, 1f) * (0.97f + 0.03f * Mathf.PerlinNoise(i % 608 * 0.05f, i / 608 * 0.05f)); px[i].a = 255; }
            tex.SetPixels32(px); tex.Apply();
        }

        /// Is this name (Labels) one you know?
        public static bool Knows(string name) { if (name == "Stormy waters") return StormTold; foreach (var s in Isles.All) if (s.name == name) return Told(s.index); return true; }

        public static Vector2 ToUv(Vector3 w) => new Vector2((w.x - Area.x) / Area.width, (w.z - Area.y) / Area.height);

        public static Texture2D Chart
        {
            get
            {
                if (tex != null) return tex;
                const int W = 608, H = 400;
                tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "SeaChart" };
                var px = new Color32[W * H]; owner = new byte[W * H];
                Color paper = new Color(0.96f, 0.9f, 0.76f), sea = new Color(0.74f, 0.84f, 0.86f), deep = new Color(0.6f, 0.74f, 0.8f);
                Color ink = new Color(0.28f, 0.2f, 0.16f), land = new Color(0.86f, 0.78f, 0.56f), green = new Color(0.62f, 0.72f, 0.46f), snowC = new Color(0.94f, 0.96f, 1f);
                Color storm = new Color(0.36f, 0.36f, 0.44f);
                float cell = Area.width / W;
                var heights = new float[W * H];
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                        heights[y * W + x] = Island.Height(Area.x + (x + 0.5f) * cell, Area.y + (y + 0.5f) * cell);
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        float wx = Area.x + (x + 0.5f) * cell, wz = Area.y + (y + 0.5f) * cell;
                        float h = heights[y * W + x];
                        float grain = Mathf.PerlinNoise(x * 0.11f, y * 0.11f) * 0.06f + Mathf.PerlinNoise(x * 0.9f, y * 0.9f) * 0.03f;
                        Color c;
                        var isle = Isles.At(wx, wz);
                        if (h > 0f)
                        {
                            c = isle.climate == Climate.Snow ? snowC : isle.climate == Climate.Jungle ? Color.Lerp(land, green, 0.7f) : Color.Lerp(land, green, Mathf.InverseLerp(1f, 4f, h) * 0.6f);
                            if (h > 4f) c = Color.Lerp(c, ink, 0.12f);
                        }
                        else c = Color.Lerp(sea, deep, Mathf.InverseLerp(-1f, -8f, h));
                        // the coast in ink: where land meets water within a pixel or two
                        bool coast = false;
                        if (x > 1 && y > 1 && x < W - 2 && y < H - 2)
                        {
                            bool me = h > 0f;
                            coast = (heights[y * W + x + 1] > 0f) != me || (heights[y * W + x - 1] > 0f) != me || (heights[(y + 1) * W + x] > 0f) != me || (heights[(y - 1) * W + x] > 0f) != me;
                        }
                        if (coast) c = ink;
                        // ice round the snow island: little blue dots
                        if (h <= 0f && isle.climate == Climate.Snow) { float d = Isles.Away(isle, wx, wz); if (d > Isles.IceIn && d < Isles.IceOut && ((x / 3 + y / 3) % 3 == 0)) c = Color.Lerp(c, Color.white, 0.6f); }
                        // the stormy waters: dark scribbles, thicker towards the edge of the chart
                        float st = Isles.Storm(new Vector3(wx, 0f, wz)); owner[y * W + x] = (byte)(isle.index | (st > 0.05f ? 16 : 0));
                        if (st > 0.05f && h <= 0f)
                        {
                            float swirl = Mathf.Sin(wx * 0.25f + Mathf.Sin(wz * 0.08f) * 3f) * Mathf.Sin(wz * 0.22f + Mathf.Cos(wx * 0.07f) * 3f);
                            c = Color.Lerp(c, storm, st * 0.7f);
                            if (swirl > 0.55f) c = Color.Lerp(c, ink, st * 0.5f);
                        }
                        c = Color.Lerp(c, paper, 0.18f) * (1f - grain);
                        // a worn, darker edge
                        float ex = Mathf.Min(x, W - 1 - x) / (float)W, ey = Mathf.Min(y, H - 1 - y) / (float)H;
                        c = Color.Lerp(c, new Color(0.62f, 0.48f, 0.32f), Mathf.InverseLerp(0.05f, 0f, Mathf.Min(ex, ey * 1.4f)) * 0.7f);
                        c.a = 1f;
                        px[y * W + x] = c;
                    }
                full = px; drawn = -1; Refresh();
                return tex;
            }
        }

        /// Where to write the names on the chart.
        public static (string name, Vector2 uv)[] Labels()
        {
            var l = new System.Collections.Generic.List<(string, Vector2)>();
            foreach (var s in Isles.All)
            {
                if (s.index > 2) continue;      // beyond the storms: not on the chart
                l.Add((s.name, ToUv(s.Centre3 + new Vector3(0f, 0f, -s.radius - 26f))));
            }
            l.Add(("Stormy waters", ToUv(new Vector3(565f, 0f, 60f))));
            return l.ToArray();
        }
    }

    /// The little table in the village with the sea chart on it. E: look at it close up (HudView.Compass.cs).
    public class MapTable : MonoBehaviour
    {
        public static MapTable Near { get; private set; }
        public static bool Open { get; private set; }

        public Renderer chart;
        float shut;

        void Start()
        {
            if (chart != null)
            {
                var m = chart.material;
                if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", MapArt.Chart);
                m.mainTexture = MapArt.Chart;
            }
        }

        void OnDisable() { if (Near == this) Near = null; Open = false; }

        void Update()
        {
            var loop = GameLoop.I; var pc = PlayerController.I; var fc = FishingController.I;
            if (loop == null || pc == null) return;
            if (Open && Near == this)
            {
                shut -= Time.unscaledDeltaTime;
                if (shut <= 0f && (Act.Interact || Act.Cancel || Act.Pause || Act.Confirm)) { Open = false; loop.SetCutscene(false); AudioHub.Play(AudioHub.Page, 0.6f, 0.9f); }
                return;
            }
            float d = Vector3.Distance(pc.transform.position, transform.position); if (d < 14f) MapArt.Refresh();
            bool can = loop.State == RunState.Running && d < 2.6f && (fc == null || fc.State == FishState.Idle) && (Boat.I == null || !Boat.I.Aboard);
            if (can) Near = this; else if (Near == this) Near = null;
            if (Near == this && Hand.Use(Hand.Thing.Map))
            {
                Open = true; shut = 0.35f;
                loop.SetCutscene(true);
                AudioHub.Play(AudioHub.Page, 0.7f, 1f);
            }
        }
    }
}
