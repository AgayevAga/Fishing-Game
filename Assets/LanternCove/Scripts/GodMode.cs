using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace LanternCove
{
    /// Test tool. F1 toggles god mode:
    ///   fly anywhere (WASD, Space/E up, Ctrl/Q down, Shift fast, mouse wheel = fly speed), G = fly / walk
    ///   1-8 teleport to each place · [ ] time -/+ 1 hour · , . clock speed · Y next weather
    ///   B bite now · K catch a fish you haven't found · H hide HUD
    /// While on, fish bite fast and the line can't snap.
    public class GodMode : MonoBehaviour
    {
        public static GodMode I { get; private set; }
        public bool On { get; private set; }

        public Font font;
        public Font titleFont;

        static readonly float[] ClockSpeeds = { 0f, 1f, 10f, 60f, 240f };
        int clockIdx = 1;

        CanvasGroup panel;
        Text status;
        Canvas hudCanvas;

        struct Place { public string name; public Vector2 water; public float radius; public float level; }
        readonly List<Place> places = new List<Place>();

        void Awake()
        {
            I = this;
            places.Add(new Place { name = "Lantern Village", water = Island.Village + new Vector2(0f, -30f), radius = 0f });
            places.Add(new Place { name = "Coral Lagoon", water = Island.Lagoon, radius = Island.LagoonRadius + 6f, level = 0f });
            places.Add(new Place { name = "Willow Pond", water = Island.Pond, radius = Island.PondRadius + 5f, level = Island.PondLevel });
            places.Add(new Place { name = "Whispering River", water = Island.River[3], radius = 17f, level = 0f });
            places.Add(new Place { name = "Misty Lake", water = Island.Mountain, radius = Island.LakeRadius + 5f, level = Island.LakeLevel });
            places.Add(new Place { name = "Lighthouse Point", water = Island.Lighthouse + new Vector2(-45f, 32f), radius = 0f });
            places.Add(new Place { name = "Windmill Meadow", water = Island.Windmill, radius = 0f });
            places.Add(new Place { name = "Waterfall", water = Island.River[0], radius = 22f, level = 0f });
        }

        void Start()
        {
            var hud = FindAnyObjectByType<HudView>();
            if (hud != null)
            {
                if (font == null) font = hud.font;
                if (titleFont == null) titleFont = hud.titleFont;
                hudCanvas = hud.GetComponentInChildren<Canvas>();
            }
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (titleFont == null) titleFont = font;
            BuildPanel();
        }

        void OnDestroy()
        {
            if (I == this) I = null;
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.f1Key.wasPressedThisFrame || kb.backquoteKey.wasPressedThisFrame) Toggle();
            panel.alpha = Mathf.MoveTowards(panel.alpha, On ? 1f : 0f, Time.unscaledDeltaTime * 6f);
            panel.gameObject.SetActive(panel.alpha > 0.001f);
            if (!On) return;

            var pc = PlayerController.I;
            var clock = WorldClock.I;
            var weather = Weather.I;
            var loop = GameLoop.I;
            bool running = loop != null && loop.State == RunState.Running;

            if (pc != null)
            {
                if (kb.gKey.wasPressedThisFrame) pc.Flying = !pc.Flying;
                float wheel = Mouse.current != null ? Mouse.current.scroll.ReadValue().y : 0f;
                if (Mathf.Abs(wheel) > 0.01f) pc.flySpeed = Mathf.Clamp(pc.flySpeed * (wheel > 0f ? 1.25f : 0.8f), 3f, 200f);
            }

            for (int i = 0; i < places.Count && i < 8; i++)
                if (kb[(Key)((int)Key.Digit1 + i)].wasPressedThisFrame) Teleport(i);

            if (clock != null)
            {
                if (kb.rightBracketKey.wasPressedThisFrame) clock.SetHour(clock.Hour + 1f);
                if (kb.leftBracketKey.wasPressedThisFrame) clock.SetHour(clock.Hour - 1f);
                if (kb.periodKey.wasPressedThisFrame) clockIdx = Mathf.Min(clockIdx + 1, ClockSpeeds.Length - 1);
                if (kb.commaKey.wasPressedThisFrame) clockIdx = Mathf.Max(clockIdx - 1, 0);
                clock.speed = ClockSpeeds[clockIdx];
            }
            if (weather != null && kb.yKey.wasPressedThisFrame)
                weather.Set((WeatherKind)(((int)weather.Current + 1) % 5), true);

            var fc = FishingController.I;
            if (running && kb.kKey.wasPressedThisFrame && loop != null)
            {
                var missing = new List<FishSpecies>();
                foreach (var f in FishTable.All) if (!loop.Discovered.Contains(f.name)) missing.Add(f);
                if (missing.Count == 0) missing.AddRange(FishTable.All);
                loop.AddCatch(missing[Random.Range(0, missing.Count)]);
                AudioHub.Play(AudioHub.Chime, 0.8f);
            }
            if (kb.hKey.wasPressedThisFrame && hudCanvas != null) hudCanvas.enabled = !hudCanvas.enabled;
            if (running && kb.vKey.wasPressedThisFrame && loop != null && loop.SellBag() > 0) AudioHub.Play(AudioHub.Fanfare, 0.6f);
            if (running && kb.lKey.wasPressedThisFrame) Progression.I?.GrantLevel();
            if (running && kb.mKey.wasPressedThisFrame && loop != null) loop.AddCoinsDebug(500);

            // Status.
            if (pc != null && status != null)
            {
                Vector3 p = pc.transform.position;
                string place = Island.PlaceAt(p, out _);
                string clockText = clock != null ? $"{clock.ClockText}  ·  clock x{ClockSpeeds[clockIdx]:0}" : "";
                string wText = weather != null ? $"{weather.Current}  ·  wind {weather.WindNow:0.00}  ·  waves {Waves.Amplitude:0.00} m" : "";
                string aim = fc != null && fc.AimZone != WaterZone.None ? Island.ZoneName(fc.AimZone) : "-";
                status.text =
                    $"<b>{(pc.Flying ? "Flying" : "Walking")}</b>  ·  speed {pc.flySpeed:0}  ·  {place}\n" +
                    $"{p.x:0}, {p.y:0}, {p.z:0}  ·  aiming at: {aim}\n" +
                    $"{clockText}\n{wText}\n" +
                    "<color=#7a6a72>WASD fly · Space/E up · Ctrl/Q down · Shift fast · wheel speed\n" +
                    "G fly/walk · 1-8 teleport · [ ] hour · , . clock speed\n" +
                    "Y weather · B bite now · K catch new fish · V sell bag · L +level · M +500c · H hide HUD · F1 off</color>";
            }
        }

        public void Toggle()
        {
            On = !On;
            var pc = PlayerController.I;
            if (pc != null) pc.Flying = On;
            var fc = FishingController.I;
            if (fc != null) fc.GodMode = On;
            if (!On)
            {
                clockIdx = 1;
                if (WorldClock.I != null) WorldClock.I.speed = 1f;
                if (hudCanvas != null) hudCanvas.enabled = true;
            }
            AudioHub.Play(AudioHub.Tick, 0.6f, On ? 1.5f : 0.8f);
        }

        /// Puts the player on the shore of a place, facing its water.
        public void Teleport(int index)
        {
            var pc = PlayerController.I;
            if (pc == null || index < 0 || index >= places.Count) return;
            var pl = places[index];
            Vector2 stand = pl.water;
            Vector2 look = pl.water;
            if (pl.radius > 0f)
            {
                // Try around the water, starting from the side facing the island's middle.
                float a0 = Mathf.Atan2(-pl.water.y, -pl.water.x);
                for (int k = 0; k < 24; k++)
                {
                    float a = a0 + (k % 2 == 0 ? 1 : -1) * (k / 2) * (Mathf.PI / 12f);
                    var c = pl.water + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * pl.radius;
                    float h = Island.Height(c.x, c.y);
                    if (h > pl.level + 0.3f && Island.WaterAt(c.x, c.y, out _) == WaterZone.None) { stand = c; break; }
                }
            }
            else
            {
                // Fixed spots: village dock end, lighthouse cliff, meadow.
                if (index == 0) { stand = Island.Village + new Vector2(0.5f, -18f); look = Island.Village + new Vector2(0f, -80f); }
                else if (index == 5) { stand = Island.Lighthouse + new Vector2(-14f, 12f); look = pl.water; }
                else { stand = pl.water + new Vector2(-14f, -10f); look = pl.water; }
            }
            Vector3 pos = new Vector3(stand.x, Island.Height(stand.x, stand.y) + 0.3f, stand.y);
            if (index == 0) pos.y = Mathf.Max(pos.y, 1.2f);
            float yaw = Mathf.Atan2(look.x - stand.x, look.y - stand.y) * Mathf.Rad2Deg;
            pc.Warp(pos, yaw, 8f);
            AudioHub.Play(AudioHub.Whoosh, 0.5f, 1.2f);
        }

        // ------------------------------------------------------------------ UI

        void BuildPanel()
        {
            var canvasGo = new GameObject("GodMode Canvas", typeof(Canvas), typeof(CanvasScaler));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            var root = new GameObject("Panel", typeof(RectTransform), typeof(CanvasGroup));
            root.transform.SetParent(canvasGo.transform, false);
            var rt = (RectTransform)root.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(36f, -190f);
            rt.sizeDelta = new Vector2(560f, 250f);
            panel = root.GetComponent<CanvasGroup>();
            panel.alpha = 0f;
            panel.blocksRaycasts = false;

            var bg = Img(rt, UiArt.Bubble(26), Palette.Cream, Vector2.zero, new Vector2(560f, 250f));
            bg.type = Image.Type.Sliced;
            var ribbon = Img(rt, UiArt.Bubble(22), Palette.FishRay, new Vector2(20f, 22f), new Vector2(220f, 58f));
            ribbon.type = Image.Type.Sliced;
            var title = Label(ribbon.rectTransform, titleFont, 32, Palette.Cream, new Vector2(0f, 4f), new Vector2(220f, 50f), TextAnchor.MiddleCenter);
            title.text = "GOD MODE";
            var o = title.gameObject.AddComponent<ThickOutline>();
            o.size = 3.5f;
            o.shadowOffset = new Vector2(0f, -4f);
            status = Label(rt, font, 18, Palette.Cocoa, new Vector2(24f, -42f), new Vector2(520f, 200f), TextAnchor.UpperLeft);
            status.lineSpacing = 1.15f;
            root.SetActive(false);
        }

        static Image Img(RectTransform parent, Sprite sprite, Color color, Vector2 pos, Vector2 size)
        {
            var go = new GameObject("Img", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var r = (RectTransform)go.transform;
            r.anchorMin = r.anchorMax = new Vector2(0f, 1f);
            r.pivot = new Vector2(0f, 1f);
            r.anchoredPosition = pos;
            r.sizeDelta = size;
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        static Text Label(RectTransform parent, Font f, int size, Color color, Vector2 pos, Vector2 box, TextAnchor anchor)
        {
            var go = new GameObject("Text", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var r = (RectTransform)go.transform;
            r.anchorMin = r.anchorMax = new Vector2(0f, 1f);
            r.pivot = new Vector2(0f, 1f);
            r.anchoredPosition = pos;
            r.sizeDelta = box;
            var t = go.GetComponent<Text>();
            t.font = f;
            t.fontSize = size;
            t.color = color;
            t.alignment = anchor;
            t.supportRichText = true;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }
    }
}
