using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace LanternCove
{
    /// Title screen and pause menu in the "Tide & Tackle" style: a slow camera over the harbor, a
    /// chunky logo with a bobbing float, and big sea-teal buttons that light up sunny yellow.
    /// Also owns the settings (saved in PlayerPrefs), the FPS readout, and the
    /// "Click to keep fishing" prompt shown when the game needs a click to take the mouse back.
    public class MenuScreen : MonoBehaviour
    {
        public static MenuScreen I { get; private set; }

        /// True on a frame where Esc was used to leave a sub-page, so the pause menu stays open.
        public bool TookEscape => escFrame == Time.frameCount;

        static Color Ink => UiArt.Ink;
        static Color Foam => UiSkin.Foam;

        Font font, titleFont;
        Canvas canvas, promptCanvas;
        CanvasGroup group;
        RectTransform column, list, bobber, logoRow, resumePill;
        Text title, ribbonText, summary, foot, fpsText;
        Image wash, dim, ribbon;
        Camera menuCam;
        float shown, camT, fpsTimer, fpsFrames, resumeShown;
        int escFrame = -1;

        enum Page { Main, Settings, ConfirmNew }
        Page page = Page.Main;
        bool lastPaused;

        class Item
        {
            public System.Action act;
            public System.Func<float> get;
            public System.Action<float> set;
            public System.Func<string> value;
            public RectTransform rt, knob;
            public Image bg, frame, icon, fill, track;
            public Text text, valueText;
            public float hover;
        }
        readonly List<Item> items = new List<Item>();
        int focus;

        const string KMaster = "lc_master", KMusic = "lc_music", KSfx = "lc_sfx", KSens = "lc_sens", KVsync = "lc_vsync", KFps = "lc_fps";
        float baseMusic = -1f, baseSfx = -1f, baseSens = -1f;

        public void Init(Font body, Font display) { font = body; titleFont = display; }

        void Awake() { I = this; }
        void OnDestroy() { if (I == this) I = null; if (menuCam != null) Destroy(menuCam.gameObject); }

        void Start()
        {
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (titleFont == null) titleFont = font;
            Build();
            ApplySettings();
            Rebuild();
        }

        // ------------------------------------------------------------------ settings

        static float Pref(string k, float d) => PlayerPrefs.GetFloat(k, d);

        void ApplySettings()
        {
            AudioListener.volume = Pref(KMaster, 0.9f);
            if (Soundscape.I != null) { if (baseMusic < 0f) baseMusic = Soundscape.I.musicVolume; Soundscape.I.musicVolume = baseMusic * Pref(KMusic, 1f); }
            if (AudioHub.I != null) { if (baseSfx < 0f) baseSfx = AudioHub.I.sfxVolume; AudioHub.I.sfxVolume = baseSfx * Pref(KSfx, 1f); }
            if (PlayerController.I != null) { if (baseSens < 0f) baseSens = PlayerController.I.mouseSensitivity; PlayerController.I.mouseSensitivity = baseSens * Mathf.Lerp(0.3f, 2.5f, Pref(KSens, 0.318f)); }
            QualitySettings.vSyncCount = Pref(KVsync, 1f) > 0.5f ? 1 : 0;
            if (fpsText != null) fpsText.gameObject.SetActive(Pref(KFps, 0f) > 0.5f);
        }

        void SetPref(string k, float v) { PlayerPrefs.SetFloat(k, Mathf.Clamp01(v)); PlayerPrefs.Save(); ApplySettings(); }
        void Toggle(string k, float def) => SetPref(k, Pref(k, def) > 0.5f ? 0f : 1f);
        static string OnOff(string k, float def) => Pref(k, def) > 0.5f ? "On" : "Off";

        // ------------------------------------------------------------------ pages

        void Rebuild()
        {
            foreach (var it in items) Destroy(it.rt.gameObject);
            items.Clear();
            var loop = GameLoop.I;
            bool paused = loop != null && loop.State == RunState.Paused;
            bool hasSave = loop != null && loop.HasSave;

            switch (page)
            {
                case Page.Main when paused:
                    Add("Keep fishing", () => loop.SetPaused(false));
                    Add("Settings", () => Go(Page.Settings));
                    Add("Save & title screen", () => loop.Restart());
                    Add("Quit game", Quit);
                    break;
                case Page.Main:
                    if (hasSave) Add("Continue", () => loop.StartRun());
                    Add("New game", () => { if (hasSave) Go(Page.ConfirmNew); else loop.StartRun(); });
                    Add("Settings", () => Go(Page.Settings));
                    Add("Quit", Quit);
                    break;
                case Page.Settings:
                    Slider("Master volume", KMaster, 0.9f);
                    Slider("Music", KMusic, 1f);
                    Slider("Sound effects", KSfx, 1f);
                    Slider("Mouse sensitivity", KSens, 0.318f);
                    Add("VSync", () => Toggle(KVsync, 1f), () => OnOff(KVsync, 1f), true);
                    Add("Show FPS", () => Toggle(KFps, 0f), () => OnOff(KFps, 0f), true);
                    Add("Display", () => Screen.fullScreen = !Screen.fullScreen, () => Screen.fullScreen ? "Fullscreen" : "Windowed", true);
                    Add("Back", () => Go(Page.Main));
                    break;
                case Page.ConfirmNew:
                    Add("Keep my save", () => Go(Page.Main));
                    Add("Erase and start over", () => loop.NewGame());
                    break;
            }
            focus = 0;
            float y = 0f;
            foreach (var it in items)
            {
                it.rt.anchoredPosition = new Vector2(0f, -y);
                y += it.rt.sizeDelta.y + (page == Page.Settings ? 9f : 12f);
            }
        }

        void Go(Page p) { page = p; Rebuild(); }

        static void Quit()
        {
            if (SaveGame.Enabled && GameLoop.I != null && GameLoop.I.State != RunState.Ready) SaveGame.Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void Slider(string label, string key, float def)
        {
            Add(label, null, () => Mathf.RoundToInt(Pref(key, def) * 100f) + "%", true, () => Pref(key, def), v => SetPref(key, v));
        }

        void Add(string label, System.Action act, System.Func<string> value = null, bool row = false, System.Func<float> get = null, System.Action<float> set = null)
        {
            var it = new Item { act = act, value = value, get = get, set = set };
            float w = row ? 700f : 460f, h = row ? 58f : (page == Page.Settings ? 64f : 80f);
            it.rt = Rect(list, label, new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(w, h));
            it.bg = Img(it.rt, "Panel", UiArt.Bubble(28), UiSkin.Sea, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            Stretch(it.bg.rectTransform); it.bg.type = Image.Type.Sliced;
            it.frame = Img(it.bg.rectTransform, "Rim", UiArt.Frame(21), new Color(1f, 1f, 1f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            Stretch(it.frame.rectTransform); it.frame.type = Image.Type.Sliced;
            it.icon = Img(it.rt, "Bobber", UiArt.Bobber(), Color.white, new Vector2(0f, 0.5f), new Vector2(42f, 2f), new Vector2(row ? 40f : 48f, row ? 40f : 48f));
            it.icon.preserveAspect = true;
            it.text = Label(it.rt, titleFont, row ? 28 : 40, Foam, TextAnchor.MiddleLeft, new Vector2(0f, 0.5f), new Vector2(row ? 70f : 76f, 3f), new Vector2(row ? 300f : 380f, h));
            it.text.text = label;
            if (get != null)
            {
                it.track = Img(it.rt, "Track", UiArt.Track(9, 2), UiSkin.Deep, new Vector2(0f, 0.5f), new Vector2(370f, 0f), new Vector2(220f, 18f));
                it.track.type = Image.Type.Sliced; it.track.rectTransform.pivot = new Vector2(0f, 0.5f);
                it.fill = Img(it.track.rectTransform, "Fill", UiArt.Track(9, 2), UiSkin.Kelp, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(0f, 18f));
                it.fill.type = Image.Type.Sliced; it.fill.rectTransform.pivot = new Vector2(0f, 0.5f);
                var k = Img(it.track.rectTransform, "Knob", UiArt.Bobber(), Color.white, new Vector2(0f, 0.5f), new Vector2(0f, 4f), new Vector2(38f, 38f));
                k.preserveAspect = true;
                it.knob = k.rectTransform;
            }
            if (value != null)
            {
                it.valueText = Label(it.rt, font, 24, Foam, TextAnchor.MiddleRight, new Vector2(1f, 0.5f), new Vector2(-30f, 2f), new Vector2(200f, 40f));
                it.valueText.rectTransform.pivot = new Vector2(1f, 0.5f);
            }
            items.Add(it);
        }

        // ------------------------------------------------------------------ build

        void Build()
        {
            canvas = NewCanvas("Menu Canvas", 200);
            group = canvas.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            var root = (RectTransform)canvas.transform;

            dim = Img(root, "Dim", Pixel(), new Color(Ink.r, Ink.g, Ink.b, 0f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            Stretch(dim.rectTransform);
            wash = Img(root, "Wash", Gradient(), new Color(Ink.r, Ink.g, Ink.b, 0.6f), new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);
            wash.rectTransform.anchorMin = Vector2.zero; wash.rectTransform.anchorMax = new Vector2(0.58f, 1f);
            wash.rectTransform.offsetMin = wash.rectTransform.offsetMax = Vector2.zero;

            column = Rect(root, "Column", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(130f, 30f), new Vector2(900f, 900f));
            logoRow = Rect(column, "Logo", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 250f), new Vector2(1000f, 170f));
            title = Label(logoRow, titleFont, 140, Foam, TextAnchor.MiddleLeft, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(1000f, 170f));
            var o = title.gameObject.AddComponent<ThickOutline>();
            o.color = Ink; o.size = 7f; o.steps = 16; o.shadowOffset = new Vector2(0f, -9f); o.shadowAlpha = 0.55f;
            var bob = Img(logoRow, "Bobber", UiArt.Bobber(), Color.white, new Vector2(0f, 0.5f), new Vector2(800f, 30f), new Vector2(96f, 96f));
            bob.preserveAspect = true;
            bobber = bob.rectTransform;

            ribbon = Img(column, "Ribbon", UiArt.Bubble(24), UiSkin.Bobber, new Vector2(0f, 0.5f), new Vector2(6f, 150f), new Vector2(380f, 58f));
            ribbon.type = Image.Type.Sliced; ribbon.rectTransform.pivot = new Vector2(0f, 0.5f);
            var rr = Img(ribbon.rectTransform, "Rim", UiArt.Frame(18), new Color(1f, 1f, 1f, 0.45f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            Stretch(rr.rectTransform); rr.type = Image.Type.Sliced;
            ribbonText = Label(ribbon.rectTransform, font, 22, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), new Vector2(380f, 50f));
            ribbonText.rectTransform.pivot = new Vector2(0.5f, 0.5f);

            summary = Label(column, font, 25, Foam, TextAnchor.UpperLeft, new Vector2(0f, 0.5f), new Vector2(8f, 92f), new Vector2(860f, 70f));
            var so = summary.gameObject.AddComponent<ThickOutline>(); so.color = Ink; so.size = 2.5f; so.shadowOffset = new Vector2(0f, -3f); so.shadowAlpha = 0.5f;
            list = Rect(column, "List", new Vector2(0f, 0.5f), new Vector2(0f, 1f), new Vector2(0f, 30f), new Vector2(720f, 600f));

            var footPill = Img(root, "FootPill", UiArt.Bubble(24), new Color(Ink.r, Ink.g, Ink.b, 0.55f), new Vector2(0f, 0f), new Vector2(122f, 30f), new Vector2(1180f, 54f));
            footPill.type = Image.Type.Sliced; footPill.rectTransform.pivot = new Vector2(0f, 0f);
            foot = Label(footPill.rectTransform, font, 19, Foam, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, 3f), new Vector2(1180f, 40f));
            foot.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            foot.text = "<b>WASD</b> move    <b>Shift</b> run    <b>Space</b> jump    <b>Left click</b> cast    <b>Right click</b> reel    <b>E</b> talk    <b>Tab</b> journal    <b>U</b> tackle";
            var ver = Label(root, font, 17, new Color(1f, 1f, 1f, 0.55f), TextAnchor.LowerRight, new Vector2(1f, 0f), new Vector2(-40f, 40f), new Vector2(300f, 30f));
            ver.rectTransform.pivot = new Vector2(1f, 0f);
            ver.text = "v" + Application.version;

            // always-on layer: the resume prompt and the FPS readout
            promptCanvas = NewCanvas("Menu Prompt Canvas", 190);
            var proot = (RectTransform)promptCanvas.transform;
            var pill = Img(proot, "Resume", UiArt.Bubble(28), UiSkin.Sun, new Vector2(0.5f, 0.5f), new Vector2(0f, -120f), new Vector2(470f, 84f));
            pill.type = Image.Type.Sliced;
            var prim = Img(pill.rectTransform, "Rim", UiArt.Frame(21), new Color(1f, 1f, 1f, 0.55f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            Stretch(prim.rectTransform); prim.type = Image.Type.Sliced;
            var pb = Img(pill.rectTransform, "Bobber", UiArt.Bobber(), Color.white, new Vector2(0f, 0.5f), new Vector2(50f, 3f), new Vector2(52f, 52f));
            pb.preserveAspect = true;
            var pt = Label(pill.rectTransform, titleFont, 36, Ink, TextAnchor.MiddleLeft, new Vector2(0f, 0.5f), new Vector2(88f, 3f), new Vector2(380f, 60f));
            pt.text = "Click to keep fishing";
            resumePill = pill.rectTransform;
            resumePill.gameObject.SetActive(false);
            fpsText = Label(proot, font, 20, Foam, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(14f, -6f), new Vector2(200f, 30f));
            fpsText.rectTransform.pivot = new Vector2(0f, 1f);
            var fo = fpsText.gameObject.AddComponent<ThickOutline>(); fo.color = Ink; fo.size = 2.5f; fo.shadowAlpha = 0f;
        }

        Canvas NewCanvas(string name, int order)
        {
            var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler));
            go.transform.SetParent(transform, false);
            var c = go.GetComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = order;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            return c;
        }

        // ------------------------------------------------------------------ update

        void Update()
        {
            var loop = GameLoop.I;
            if (loop == null || canvas == null) return;
            bool ready = loop.State == RunState.Ready, paused = loop.State == RunState.Paused;
            bool open = ready || paused;
            float dt = Time.unscaledDeltaTime, t = Time.unscaledTime;

            UpdatePrompt(loop, dt, t);

            if (paused != lastPaused || (!open && page != Page.Main)) { lastPaused = paused; page = Page.Main; Rebuild(); }
            shown = Mathf.MoveTowards(shown, open ? 1f : 0f, dt * (open ? 3f : 5f));
            group.alpha = Mathf.SmoothStep(0f, 1f, shown);
            canvas.enabled = shown > 0.001f;
            HideHud(ready || paused);
            Cinematic(ready, dt);
            if (!canvas.enabled) return;

            dim.color = new Color(Ink.r, Ink.g, Ink.b, paused ? 0.35f : 0f);
            column.anchoredPosition = new Vector2(130f - 40f * (1f - group.alpha), 30f);

            bool settings = page == Page.Settings, confirm = page == Page.ConfirmNew;
            title.text = settings ? "Settings" : confirm ? "Start over?" : paused ? "Paused" : "Lantern Cove";
            title.fontSize = settings || confirm || paused ? 112 : 140;
            bobber.anchoredPosition = new Vector2(Mathf.Min(title.preferredWidth, 960f) + 56f, 30f + Mathf.Sin(t * 1.8f) * 7f);
            bobber.localEulerAngles = new Vector3(0f, 0f, Mathf.Sin(t * 1.3f) * 6f);
            ribbon.gameObject.SetActive(!settings && !confirm);
            ribbonText.text = paused ? "TAKING A BREATHER" : "A COZY FISHING TALE";
            summary.text = confirm ? "Your journal, coins, tackle and level will be erased.\nThis can't be undone."
                : settings ? "Changes are saved as you make them."
                : Summary(loop);
            summary.rectTransform.anchoredPosition = new Vector2(8f, settings || confirm ? 150f : 92f);
            list.anchoredPosition = new Vector2(0f, settings ? 100f : 30f);
            foot.transform.parent.gameObject.SetActive(!settings && !confirm);

            if (open) Navigate(dt);
        }

        void UpdatePrompt(GameLoop loop, float dt, float t)
        {
            bool want = loop.State == RunState.Running && loop.AwaitingClick;
            resumeShown = Mathf.MoveTowards(resumeShown, want ? 1f : 0f, dt * 6f);
            resumePill.gameObject.SetActive(resumeShown > 0.01f);
            resumePill.localScale = Vector3.one * (Mathf.Lerp(0.85f, 1f, resumeShown) + 0.03f * Mathf.Sin(t * 4f));

            if (fpsText.gameObject.activeSelf)
            {
                fpsFrames++; fpsTimer += dt;
                if (fpsTimer >= 0.5f) { fpsText.text = Mathf.RoundToInt(fpsFrames / fpsTimer) + " fps"; fpsFrames = 0f; fpsTimer = 0f; }
            }
        }

        static string Summary(GameLoop loop)
        {
            if (Progression.I == null || (!loop.HasSave && loop.State == RunState.Ready))
                return "The lanterns are going out, one by one. Barnaby needs a fisher.";
            return $"Level {Progression.I.Level}   ·   {loop.Discovered.Count} of {FishTable.All.Length} fish   ·   {loop.Coins:N0} coins";
        }

        void Navigate(float dt)
        {
            var kb = Keyboard.current; var mouse = Mouse.current; var pad = Gamepad.current;
            if (items.Count == 0) return;
            bool up = (kb != null && (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame)) || (pad != null && pad.dpad.up.wasPressedThisFrame);
            bool down = (kb != null && (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame)) || (pad != null && pad.dpad.down.wasPressedThisFrame);
            bool left = (kb != null && (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame)) || (pad != null && pad.dpad.left.wasPressedThisFrame);
            bool right = (kb != null && (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame)) || (pad != null && pad.dpad.right.wasPressedThisFrame);
            bool enter = (kb != null && (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)) || (pad != null && pad.buttonSouth.wasPressedThisFrame);
            bool back = (kb != null && kb.escapeKey.wasPressedThisFrame) || (pad != null && pad.buttonEast.wasPressedThisFrame);

            if (back && page != Page.Main) { escFrame = Time.frameCount; Go(Page.Main); return; }
            if (up) focus = (focus + items.Count - 1) % items.Count;
            if (down) focus = (focus + 1) % items.Count;

            if (mouse != null)
            {
                Vector2 mp = mouse.position.ReadValue();
                bool moved = mouse.delta.ReadValue().sqrMagnitude > 0.5f;
                for (int i = 0; i < items.Count; i++)
                {
                    var it = items[i];
                    if (!RectTransformUtility.RectangleContainsScreenPoint(it.rt, mp, null)) continue;
                    if (moved || mouse.leftButton.wasPressedThisFrame) focus = i;
                    if (it.get != null && mouse.leftButton.isPressed && RectTransformUtility.ScreenPointToLocalPointInRectangle(it.track.rectTransform, mp, null, out var local))
                    {
                        if (local.x > -30f && local.x < it.track.rectTransform.rect.width + 30f) it.set(Mathf.Clamp01(local.x / it.track.rectTransform.rect.width));
                    }
                    else if (mouse.leftButton.wasPressedThisFrame && it.act != null) { Click(); it.act(); return; }
                }
            }

            var f = items[Mathf.Clamp(focus, 0, items.Count - 1)];
            if (f.get != null && (left || right)) f.set(f.get() + (right ? 0.05f : -0.05f));
            if (f.get != null && pad != null) { float x = pad.leftStick.ReadValue().x; if (Mathf.Abs(x) > 0.4f) f.set(f.get() + x * dt * 0.6f); }
            if (enter && f.act != null) { Click(); f.act(); return; }

            for (int i = 0; i < items.Count; i++)
            {
                var it = items[i];
                it.hover = Mathf.MoveTowards(it.hover, i == focus ? 1f : 0f, dt * 8f);
                float h = Mathf.SmoothStep(0f, 1f, it.hover);
                it.bg.color = Color.Lerp(UiSkin.Sea, UiSkin.Sun, h);
                it.frame.color = new Color(1f, 1f, 1f, Mathf.Lerp(0.45f, 0.7f, h));
                it.text.color = Color.Lerp(Foam, Ink, h);
                it.rt.localScale = Vector3.one * Mathf.Lerp(1f, 1.05f, h);
                it.text.rectTransform.anchoredPosition = new Vector2((it.get != null || it.value != null ? 70f : 76f) + 6f * h, 3f);
                it.icon.color = new Color(1f, 1f, 1f, h);
                it.icon.rectTransform.localEulerAngles = new Vector3(0f, 0f, Mathf.Sin(Time.unscaledTime * 3f) * 8f * h);
                if (it.fill != null)
                {
                    float v = it.get();
                    it.fill.rectTransform.sizeDelta = new Vector2(Mathf.Max(18f, 220f * v), 18f);
                    it.knob.anchoredPosition = new Vector2(220f * v, 5f);
                }
                if (it.valueText != null) { it.valueText.text = it.value(); it.valueText.color = Color.Lerp(Foam, Ink, h); }
            }
        }

        static void Click()
        {
            if (AudioHub.I != null) AudioHub.Play(AudioHub.Plop, 0.45f, 1.3f);
        }

        // ------------------------------------------------------------------ cinematic camera + HUD

        Canvas hudCanvas;
        bool hudHidden;

        void HideHud(bool hide)
        {
            if (hudCanvas == null)
            {
                var hud = GetComponent<HudView>();
                if (hud != null) foreach (var c in hud.GetComponentsInChildren<Canvas>(true)) if (c.isRootCanvas && c.name == "HUD Canvas") hudCanvas = c;
                if (hudCanvas == null) return;
            }
            if (hide == hudHidden) return;
            hudHidden = hide;
            hudCanvas.enabled = !hide;
        }

        void Cinematic(bool on, float dt)
        {
            var main = Camera.main;
            if (on && menuCam == null && main != null)
            {
                var go = new GameObject("Menu Camera");
                menuCam = go.AddComponent<Camera>();
                menuCam.CopyFrom(main);
                menuCam.depth = main.depth + 5f;
                menuCam.fieldOfView = 42f;
                var src = main.GetUniversalAdditionalCameraData();
                var dst = menuCam.GetUniversalAdditionalCameraData();
                dst.renderPostProcessing = src.renderPostProcessing;
                dst.antialiasing = src.antialiasing;
                dst.antialiasingQuality = src.antialiasingQuality;
                camT = 0f;
            }
            if (!on && menuCam != null) { Destroy(menuCam.gameObject); menuCam = null; }
            if (menuCam == null) return;

            camT += dt;
            Vector3 c = new Vector3(Island.Village.x, 0f, Island.Village.y);
            float a = (180f + Mathf.Sin(camT * 0.035f) * 22f) * Mathf.Deg2Rad;
            var pos = c + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * (62f + Mathf.Sin(camT * 0.05f) * 6f);
            pos.y = Mathf.Max(PropKit.GroundY(pos.x, pos.z), 0f) + 5.5f + Mathf.Sin(camT * 0.3f) * 0.4f;
            menuCam.transform.position = pos;
            var look = c + new Vector3(0f, 7f, 0f) - menuCam.transform.right * 20f;
            menuCam.transform.rotation = Quaternion.LookRotation(look - pos);
        }

        // ------------------------------------------------------------------ helpers

        static Sprite pixel, gradient;

        static Sprite Pixel()
        {
            if (pixel == null) pixel = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));
            return pixel;
        }

        static Sprite Gradient()
        {
            if (gradient != null) return gradient;
            const int w = 256;
            var tex = new Texture2D(w, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            for (int x = 0; x < w; x++) { float u = x / (w - 1f); tex.SetPixel(x, 0, new Color(1f, 1f, 1f, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((1f - u) * 1.3f)))); }
            tex.Apply();
            gradient = Sprite.Create(tex, new Rect(0, 0, w, 1), new Vector2(0.5f, 0.5f));
            return gradient;
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        static RectTransform Rect(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        static Image Img(Transform parent, string name, Sprite sprite, Color color, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var rt = Rect(parent, name, anchor, new Vector2(0.5f, 0.5f), pos, size);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        static Text Label(Transform parent, Font f, int size, Color color, TextAnchor align, Vector2 anchor, Vector2 pos, Vector2 box)
        {
            var rt = Rect(parent, "Text", anchor, new Vector2(0f, 0.5f), pos, box);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = f;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.supportRichText = true;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }
    }
}
