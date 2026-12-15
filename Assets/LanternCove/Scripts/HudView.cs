using UnityEngine;
using UnityEngine.UI;

namespace LanternCove
{
    /// The whole HUD plus title/pause/end screens, in the "sticker" style that matches the world:
    /// chunky bubbles with bold ink borders and a pressed-in lip, Lilita One numbers and titles,
    /// hand-made icons (coin, smiling sun, fish), key-cap prompts and bouncy feedback.
    /// All art comes from UiArt; all colors from Palette.
    public partial class HudView : MonoBehaviour
    {
        public Camera uiCamera;
        [Tooltip("Render the HUD through the camera (gets post-processing). Off = crisp overlay.")]
        public bool renderThroughCamera = false;
        [Tooltip("Body text (descriptions).")]
        public Font font;
        [Tooltip("Chunky display font for numbers, titles and prompts.")]
        public Font titleFont;

        static readonly Color Ink = UiArt.Ink;
        static readonly Color TrackTint = new Color(0.93f, 0.85f, 0.76f);

        RectTransform canvasRect;

        // Coins
        RectTransform coinWidget, coinIcon;
        Text coinsText;
        float shownCoins, coinPunch;

        // Clock + weather
        RectTransform sunIcon, weatherIcon;
        Image sunImg, weatherImg;
        Text clockText, clockLabel;
        WeatherKind shownWeather = (WeatherKind)(-1);
        float weatherPop;

        // Location banner
        RectTransform bannerRect;
        CanvasGroup bannerGroup;
        Text bannerName, bannerHint;
        string currentPlace = "";
        float bannerAge = 99f, placeCheck;

        // Crosshair
        RectTransform crossRect;
        Image crossImg;
        Text crossLabel;

        // Journal panel
        CanvasGroup bookGroup;
        RectTransform bookCard;
        Text bookNow, bookCount, bookFoot;
        Image[] bookIcons;
        Text[] bookNames, bookHints, bookValues;
        Image[] bookCards;

        // Journal
        Image journalFish;
        Text journalText;
        RectTransform journalRect;
        float journalPunch;

        // Prompt
        RectTransform promptRect, promptKey;
        CanvasGroup promptGroup;
        Text promptText, promptKeyText;
        string lastPrompt = "";
        float promptPop;

        // Charge
        GameObject chargeBar;
        RectTransform chargeFill;
        Image chargeFillImg;

        // Bite
        RectTransform bangRect;

        // Toast
        RectTransform toastRect, newBadge;
        CanvasGroup toastGroup;
        Text toastTitle, toastValue, toastFlavor;
        Image toastFish;
        float toastAge = 99f, toastHold = 2.6f;

        // Notices from the fishing controller
        string notice;
        float noticeAge = 99f;
        bool noticeGood;

        // Catch details and the requests board
        Text toastSize, newBadgeText;
        CanvasGroup reqGroup;
        RectTransform[] reqCards;
        Image[] reqBg, reqDot;
        Text[] reqText, reqReward;
        Goals.Request[] reqShown;
        float[] reqPop;

        // Bag (inventory)
        RectTransform bagRect;
        Image[] bagSlots, bagIcons;
        Text[] bagCounts;
        Text bagValue;
        int[] bagShown;
        float[] bagPop;

        // Merchant speech
        RectTransform speechRect;
        CanvasGroup speechGroup;
        Text speechText;
        string shownSpeech = "";
        float speechPop;


        // Overlay
        CanvasGroup overlayGroup;
        Image overlayDim;
        RectTransform overlayCard, titleRect, startButton, startKey;
        Text bigTitle, bigSub, startText, startKeyText, footText;

        void Awake()
        {
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (titleFont == null) titleFont = font;
            if (GetComponent<UiSkinner>() == null) gameObject.AddComponent<UiSkinner>();
            if (GetComponent<MenuScreen>() == null) gameObject.AddComponent<MenuScreen>().Init(font, titleFont);
            Build();
        }

        void Start()
        {
            if (GameLoop.I != null) { GameLoop.I.FishCaught += OnCatch; GameLoop.I.Caught += OnCatchInfo; GameLoop.I.BonusAdded += OnBonus; GameLoop.I.Sold += OnSold; }
            if (FishingController.I != null) { FishingController.I.Notice += OnNotice; FishingController.I.GoodNews += OnGoodNews; }
            if (Progression.I != null) { Progression.I.LeveledUp += OnLevelUp; Progression.I.XpGained += OnXp; }
        }

        void OnDestroy()
        {
            if (GameLoop.I != null) { GameLoop.I.FishCaught -= OnCatch; GameLoop.I.Caught -= OnCatchInfo; GameLoop.I.BonusAdded -= OnBonus; GameLoop.I.Sold -= OnSold; }
            if (FishingController.I != null) { FishingController.I.Notice -= OnNotice; FishingController.I.GoodNews -= OnGoodNews; }
            if (Progression.I != null) { Progression.I.LeveledUp -= OnLevelUp; Progression.I.XpGained -= OnXp; }
        }

        void OnCatch(FishSpecies f, bool isNew)
        {
            toastAge = 0f;
            toastHold = 2.6f;
            coinPunch = 1f;
            if (isNew) journalPunch = 1f;
            toastTitle.text = f.name;
            toastTitle.color = f.junk ? Palette.Cream : Palette.Roof;
            toastValue.text = f.value > 0 ? $"+{f.value}" : "+0";
            toastFlavor.text = f.flavor;
            toastFish.color = f.color;
            if (!f.junk) journalFish.color = f.color;
            newBadge.gameObject.SetActive(isNew && !f.junk);
        }

        void OnNotice(string msg)
        {
            notice = msg;
            noticeAge = 0f;
            noticeGood = false;
        }

        void OnGoodNews(string msg)
        {
            notice = msg;
            noticeAge = 0f;
            noticeGood = true;
        }

        void OnCatchInfo(CatchInfo c)
        {
            toastValue.text = c.fish.junk ? "tossed" : c.stored ? $"worth {c.coins}" : "bag full!";
            string tier = CatchInfo.TierName(c.tier);
            toastSize.text = c.fish.junk ? "" : $"{c.sizeCm:0.#} cm" + (tier.Length > 0 ? $"  <color=#{Hex(Palette.Roof)}>{tier}</color>" : "");
            bool badge = (c.isNew || c.isRecord) && !c.fish.junk;
            newBadge.gameObject.SetActive(badge);
            newBadgeText.text = c.isNew ? "NEW!" : "RECORD!";
            newBadgeText.fontSize = c.isNew ? 34 : 24;
            if (c.golden)
            {
                toastTitle.text = "Golden " + c.fish.name;
                toastTitle.color = new Color(0.9f, 0.62f, 0.1f);
                toastFish.color = new Color(1f, 0.8f, 0.28f);
            }
        }

        void OnBonus(int coins)
        {
            coinPunch = 1f;
        }

        void OnSold(int count, int coins)
        {
            coinPunch = 1f;
            for (int i = 0; i < bagPop.Length; i++) bagPop[i] = 1f;
        }

        // ================================================================== per frame

        void Update()
        {
            var loop = GameLoop.I;
            var fc = FishingController.I;
            if (loop == null) return;
            float dt = Time.unscaledDeltaTime;
            float t = Time.unscaledTime;
            bool running = loop.State == RunState.Running;

            // ---- coins: count up, punch the coin
            shownCoins = Mathf.MoveTowards(shownCoins, loop.Coins, Mathf.Max(30f, Mathf.Abs(loop.Coins - shownCoins) * 4f) * dt);
            if (loop.Coins == 0) shownCoins = 0f;
            coinsText.text = Mathf.RoundToInt(shownCoins).ToString();
            coinPunch = Mathf.MoveTowards(coinPunch, 0f, dt * 2.2f);
            float cp = Elastic(1f - coinPunch);
            coinIcon.localScale = Vector3.one * (1f + 0.35f * (1f - cp));
            coinIcon.localEulerAngles = new Vector3(0, 0, (1f - cp) * 20f);
            coinWidget.localScale = Vector3.one * (1f + 0.06f * (1f - cp));

            // ---- clock: time of day, day number, weather
            var clock = WorldClock.I;
            var weather = Weather.I;
            if (clock != null)
            {
                clockText.text = clock.ClockText;
                string wName = weather != null ? WeatherName(weather.Current) : "";
                clockLabel.text = $"Day {clock.Day}  ·  {WorldClock.BandName(clock.Band)}" + (wName.Length > 0 ? $"  ·  {wName}" : "");
                bool night = clock.Band == TimeBand.Night;
                sunImg.sprite = night ? UiArt.Moon() : UiArt.Sun();
                sunImg.color = clock.Band == TimeBand.Dusk || clock.Band == TimeBand.Dawn ? new Color(1f, 0.85f, 0.78f) : Color.white;
            }
            sunIcon.localEulerAngles = Vector3.zero;
            if (weather != null && weather.Current != shownWeather)
            {
                shownWeather = weather.Current;
                weatherImg.sprite = WeatherIcon(shownWeather);
                weatherPop = 1f;
            }
            weatherPop = Mathf.MoveTowards(weatherPop, 0f, dt * 2f);
            weatherIcon.localScale = Vector3.one * (1f + 0.3f * (1f - Elastic(1f - weatherPop)));
            weatherIcon.localEulerAngles = Vector3.zero;

            // ---- location banner
            placeCheck -= dt;
            if (placeCheck <= 0f && Camera.main != null && running)
            {
                placeCheck = 0.5f;
                string place = Island.PlaceAt(Camera.main.transform.position, out string hint);
                if (place != currentPlace)
                {
                    currentPlace = place;
                    bannerName.text = place;
                    bannerHint.text = hint;
                    bannerAge = 0f;
                    float half = bannerName.preferredWidth * 0.5f;
                    bannerOrnL.anchoredPosition = new Vector2(-half - 34f, 20f);
                    bannerOrnR.anchoredPosition = new Vector2(half + 34f, 20f);
                    bannerLineL.anchoredPosition = new Vector2(-half - 56f, 20f);
                    bannerLineR.anchoredPosition = new Vector2(half + 56f, 20f);
                }
            }
            bannerAge += dt;
            float ba = bannerAge < 0.2f ? bannerAge / 0.2f : bannerAge < 3.6f ? 1f : 1f - (bannerAge - 3.6f) / 0.6f;
            bannerGroup.alpha = running ? Mathf.Clamp01(ba) : 0f;
            bannerRect.localScale = Vector3.one * Mathf.LerpUnclamped(0.7f, 1f, Elastic(Mathf.Clamp01(bannerAge / 0.7f)));

            // ---- requests board, bag and merchant
            UpdateRequests(running, dt, t);
            UpdateBag(loop, running, dt, t);
            UpdateSpeech(running, dt);
            UpdateLevel(running, dt, t);
            UpdateTutorial(running, dt, t);
            UpdateTree(loop, dt, t);
            UpdateReader(loop, dt);
            UpdateThrills(loop, running, dt, t);
            UpdateNight(loop, dt, t);

            // ---- journal
            journalText.text = $"{loop.Discovered.Count}/{FishTable.All.Length}";
            if (loop.State == RunState.Journal || bookGroup.alpha > 0f) UpdateBook(loop, dt);
            journalPunch = Mathf.MoveTowards(journalPunch, 0f, dt * 2f);
            journalRect.localScale = Vector3.one * (1f + 0.25f * (1f - Elastic(1f - journalPunch)));

            // ---- prompt (key cap + text)
            var st = fc != null ? fc.State : FishState.Idle;
            noticeAge += dt;
            string key = "", text = "";
            Color tc = Palette.Cocoa;
            if (running && noticeAge < 1.8f && !string.IsNullOrEmpty(notice)) { text = notice; tc = noticeGood ? Palette.Roof : Palette.Danger; }
            else if (running)
            {
                switch (st)
                {
                    case FishState.Idle:
                        var mer = Merchant.I;
                        var noteProp = NoteProp.Focused;
                        if (noteProp != null)
                        {
                            key = "E";
                            text = (Story.I != null && Story.I.Has(noteProp.note.id) ? "Read again: " : "Read: ") + noteProp.note.title;
                        }
                        else if (TrophyTank.I != null && TrophyTank.I.Prompt != null)
                        {
                            key = "E";
                            text = TrophyTank.I.Prompt;
                        }
                        else if (mer != null && mer.InRange && LongNight.I != null && LongNight.I.State == LongNight.Phase.Night)
                        {
                            key = "E";
                            text = "Tell Barnaby what you'll do";
                        }
                        else if (mer != null && mer.InRange && LongNight.I != null && LongNight.I.State == LongNight.Phase.Pending && loop.Bag.TotalCount == 0)
                        {
                            key = "E";
                            text = "Tell Barnaby you're ready for the Long Night";
                        }
                        else if (mer != null && mer.InRange)
                        {
                            key = "E";
                            text = loop.Bag.TotalCount > 0 ? $"Sell {loop.Bag.TotalCount} fish for {loop.Bag.TotalValue} coins" : $"Chat with {mer.merchantName}";
                        }
                        else if (fc != null && fc.BagFull) { text = "Bag full! Sell at Barnaby's fish stall"; tc = Palette.Roof; }
                        else if (fc != null && fc.AimZone != WaterZone.None) { key = "LMB"; text = "Hold to charge a cast"; }
                        break;
                    case FishState.Charging: text = fc != null && fc.AimZone == WaterZone.None ? "Aim at water!" : "Let go to cast!"; break;
                    case FishState.Waiting: text = fc.Nibbling ? "Just a nibble... wait for it!" : "Watch the shadow... wait for the splash"; break;
                    case FishState.Bite: key = "LMB"; text = "Hook it!"; tc = Palette.Roof; break;
                    case FishState.Reeling: key = "LMB"; text = "Click when the marker is in the green!"; break;
                }
            }
            if (key + text != lastPrompt) { lastPrompt = key + text; promptPop = 1f; }
            promptPop = Mathf.MoveTowards(promptPop, 0f, dt * 3f);
            promptText.text = text;
            promptText.color = tc;
            bool hasKey = key.Length > 0;
            promptKey.gameObject.SetActive(hasKey);
            promptKeyText.text = key;
            float textW = Mathf.Min(promptText.preferredWidth, 900f);
            float keyW = hasKey ? promptKey.sizeDelta.x + 18f : 0f;
            promptRect.sizeDelta = new Vector2(64f + keyW + textW, promptRect.sizeDelta.y);
            promptKey.anchoredPosition = new Vector2(30f, 3f);
            promptText.rectTransform.anchoredPosition = new Vector2(32f + keyW, 3f);
            promptText.rectTransform.sizeDelta = new Vector2(textW + 10f, 60f);
            promptKey.localScale = Vector3.one * (1f + 0.05f * Mathf.Sin(t * 5f));
            promptGroup.alpha = Mathf.MoveTowards(promptGroup.alpha, text.Length == 0 ? 0f : 1f, dt * 6f);
            promptRect.localScale = Vector3.one * (1f + 0.12f * promptPop * promptPop);

            // ---- charge meter
            chargeBar.SetActive(running && st == FishState.Charging);
            if (fc != null && st == FishState.Charging)
            {
                float c = fc.Charge01;
                SetFill(chargeFill, c);
                chargeFillImg.color = c < 0.5f ? Color.Lerp(Palette.Good, Palette.Lantern, c * 2f) : Color.Lerp(Palette.Lantern, Palette.Roof, (c - 0.5f) * 2f);
            }

            // ---- crosshair: lights up over water and names the spot
            bool aiming = running && fc != null && (st == FishState.Idle || st == FishState.Charging);
            crossRect.gameObject.SetActive(running);
            bool overWater = aiming && fc.AimZone != WaterZone.None;
            crossImg.color = Color.Lerp(crossImg.color, overWater ? Palette.Lantern : Palette.WithAlpha(Color.white, aiming ? 0.55f : 0.25f), 1f - Mathf.Exp(-dt * 14f));
            crossRect.localScale = Vector3.one * (overWater ? 1.15f + 0.05f * Mathf.Sin(t * 5f) : 0.85f);
            bool hotAim = overWater && Goals.I != null && Goals.I.IsHot(fc.AimPoint);
            bool lockedAim = overWater && !Progression.Open(fc.AimZone);
            if (lockedAim) crossImg.color = Palette.WithAlpha(Palette.Danger, 0.8f);
            crossLabel.text = !overWater ? "" : lockedAim ? $"{Island.ZoneName(fc.AimZone)}  <color=#{Hex(Palette.Danger)}>Level {Progression.ZoneLevel(fc.AimZone)}</color>"
                : (hotAim ? $"<color=#{Hex(Palette.Lantern)}>Hot spot!</color>  " : "") + Island.ZoneName(fc.AimZone);

            // ---- Reel Ring
            UpdateRing(fc, running && fc != null && st == FishState.Reeling, dt, t);

            // ---- "!" bubble over the bobber
            bool bite = running && st == FishState.Bite && fc != null && fc.bobber != null && uiCamera != null;
            bangRect.gameObject.SetActive(bite);
            if (bite)
            {
                Vector3 sp = uiCamera.WorldToScreenPoint(fc.bobber.position + Vector3.up * 1.2f);
                if (sp.z < 0f) sp = new Vector3(Screen.width * 0.5f, Screen.height * 0.62f, 1f);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, sp, renderThroughCamera ? uiCamera : null, out var local);
                bangRect.anchoredPosition = local + new Vector2(0f, 40f);
                bangRect.localScale = Vector3.one * (1f + 0.12f * Mathf.Abs(Mathf.Sin(t * 10f)));
                bangRect.localEulerAngles = new Vector3(0, 0, Mathf.Sin(t * 20f) * 9f);
            }

            // ---- catch toast
            toastAge += dt;
            float a = toastAge < 0.12f ? toastAge / 0.12f : toastAge < toastHold ? 1f : 1f - (toastAge - toastHold) / 0.4f;
            toastGroup.alpha = Mathf.Clamp01(a) * (1f - overlayGroup.alpha);
            toastRect.localScale = Vector3.one * Mathf.LerpUnclamped(0.5f, 1f, Elastic(Mathf.Clamp01(toastAge / 0.6f)));
            toastFish.rectTransform.localEulerAngles = Vector3.zero;
            newBadge.localEulerAngles = new Vector3(0, 0, -8f);
            newBadge.localScale = Vector3.one;

            // ---- title / pause / end overlay
            bool showOverlay = MenuScreen.I == null && (loop.State == RunState.Ready || loop.State == RunState.Paused);
            overlayGroup.alpha = Mathf.MoveTowards(overlayGroup.alpha, showOverlay ? 1f : 0f, dt * 4f);
            overlayGroup.gameObject.SetActive(overlayGroup.alpha > 0.001f);
            float cardH = 300f;
            switch (loop.State)
            {
                case RunState.Ready:
                    bigTitle.text = "Lantern Cove";
                    bool cont = loop.HasSave && Progression.I != null;
                    bigSub.text = cont
                        ? $"Welcome back, fisher. <color=#{Hex(Palette.Roof)}>Level {Progression.I.Level}</color>  ·  {loop.Coins} coins  ·  {loop.Discovered.Count}/{FishTable.All.Length} fish\nBarnaby kept your lantern lit."
                        : $"Barnaby needs a fisher! Fill your journal with <color=#{Hex(Palette.Roof)}>{FishTable.All.Length} fish</color>,\nlevel up, upgrade your tackle... and keep your lantern lit.";
                    footText.text = Controls;
                    startKeyText.text = "CLICK"; startText.text = cont ? "Continue" : "Start fishing";
                    cardH = 300f;
                    break;
                case RunState.Paused:
                    bigTitle.text = "Paused";
                    bigSub.text = Summary(loop);
                    footText.text = Controls + "   ·   Del  new game (erases save)";
                    startKeyText.text = "ESC"; startText.text = "Keep fishing";
                    cardH = 260f;
                    break;
            }
            float h = Mathf.Lerp(overlayCard.sizeDelta.y, cardH, 1f - Mathf.Exp(-dt * 12f));
            overlayCard.sizeDelta = new Vector2(overlayCard.sizeDelta.x, h);
            bigSub.rectTransform.anchoredPosition = new Vector2(0f, 22f);
            bigTitle.color = Palette.Cream;
            titleRect.anchoredPosition = new Vector2(0f, h * 0.5f + 34f + Mathf.Sin(t * 1.4f) * 6f);
            titleRect.localEulerAngles = new Vector3(0, 0, Mathf.Sin(t * 0.9f) * 1.5f);
            startButton.localScale = Vector3.one * (1f + 0.035f * Mathf.Sin(t * 3.2f));
            float keyW2 = startKeyText.text.Length > 1 ? 130f : 70f;
            startKey.sizeDelta = new Vector2(keyW2, startKey.sizeDelta.y);
            float btnTextW = Mathf.Min(startText.preferredWidth, 600f);
            startButton.sizeDelta = new Vector2(64f + keyW2 + 18f + btnTextW, startButton.sizeDelta.y);
            startText.rectTransform.anchoredPosition = new Vector2(30f + keyW2 + 18f, 4f);
            startText.rectTransform.sizeDelta = new Vector2(btnTextW + 10f, 60f);
            float dimA = 0.18f;
            overlayDim.color = Palette.WithAlpha(Palette.Shadow, Mathf.MoveTowards(overlayDim.color.a, dimA, dt));
        }

        static float Elastic(float x)
        {
            if (x <= 0f) return 0f;
            if (x >= 1f) return 1f;
            float k = 1f - x; return 1f - k * k * k * k;   // calm ease-out, no overshoot
        }

        const string Controls = "WASD move  ·  LMB fish  ·  RMB reel in  ·  E talk/read  ·  U tackle tree  ·  N notes  ·  Tab journal  ·  Esc pause";

        static string Summary(GameLoop loop)
        {
            string best = loop.BestCatch != null ? loop.BestCatch.name : "nothing yet";
            return $"{loop.Coins} coins   ·   {loop.FishCount} catches   ·   {loop.Discovered.Count}/{FishTable.All.Length} species\nBest catch: {best}";
        }

        static string WeatherName(WeatherKind w) => w switch
        {
            WeatherKind.Clear => "Clear",
            WeatherKind.Cloudy => "Cloudy",
            WeatherKind.Rain => "Rain",
            WeatherKind.Storm => "Storm",
            _ => "Fog",
        };

        static Sprite WeatherIcon(WeatherKind w) => w switch
        {
            WeatherKind.Clear => UiArt.Sun(),
            WeatherKind.Cloudy => UiArt.Cloud(),
            WeatherKind.Rain => UiArt.Rain(),
            WeatherKind.Storm => UiArt.Storm(),
            _ => UiArt.Fog(),
        };

        void UpdateBook(GameLoop loop, float dt)
        {
            bool open = loop.State == RunState.Journal;
            bookGroup.alpha = Mathf.MoveTowards(bookGroup.alpha, open ? 1f : 0f, dt * 6f);
            bookGroup.gameObject.SetActive(bookGroup.alpha > 0.001f);
            bookCard.localScale = Vector3.one * Mathf.Lerp(0.92f, 1f, Elastic(bookGroup.alpha));
            if (!open) return;
            var clock = WorldClock.I;
            var w = Weather.I;
            string place = currentPlace.Length > 0 ? currentPlace : "the island";
            bookNow.text = $"Now: {place}  ·  {(clock != null ? WorldClock.BandName(clock.Band) : "")}  ·  {(w != null ? WeatherName(w.Current) : "")}";
            bookCount.text = $"{loop.Discovered.Count}/{FishTable.All.Length} found";
            UpdateBookThrills(loop);
            var time = clock != null ? clock.BandMask : TimeMask.Day;
            var wm = w != null ? w.CurrentMask : WeatherMask.Clear;
            for (int i = 0; i < FishTable.All.Length; i++)
            {
                var f = FishTable.All[i];
                bool found = loop.Discovered.Contains(f.name);
                bool biting = (f.times & time) != 0 && (f.weather & wm) != 0;
                bookIcons[i].color = found ? f.color : Palette.WithAlpha(Ink, 0.22f);
                bookNames[i].text = found ? f.name : "???";
                bookNames[i].color = found ? Palette.Cocoa : Palette.WithAlpha(Palette.Cocoa, 0.78f);
                bookHints[i].text = f.Hint;
                loop.CaughtCount.TryGetValue(f.name, out int n);
                string best = loop.BestSize.TryGetValue(f.name, out float bs) ? $"  ·  {bs:0.#}cm" : "";
                bookValues[i].text = found ? (f.junk ? $"x{n}" : $"{f.value}c  x{n}{best}") : "";
                bookCards[i].color = biting ? Color.white : new Color(0.93f, 0.9f, 0.86f);
            }
        }

        // ================================================================== construction

        void Build()
        {
            var canvasGo = new GameObject("HUD Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            if (uiCamera != null && renderThroughCamera)
            {
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = uiCamera;
                canvas.planeDistance = 0.5f;
            }
            else canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            canvasRect = canvasGo.GetComponent<RectTransform>();
            var root = canvasGo.transform;

            BuildCoins(root);
            BuildClock(root);
            BuildJournal(root);
            BuildPrompt(root);
            BuildCharge(root);
            BuildRing(root);
            BuildLevel(root);
            BuildTutorial(root);
            BuildBite(root);
            BuildToast(root);
            BuildBanner(root);
            BuildRequests(root);
            BuildBag(root);
            BuildSpeech(root);
            BuildCrosshair(root);
            BuildBook(root);
            BuildTree(root);
            BuildReader(root);
            BuildOverlay(root);
            BuildThrills(root);
            BuildNight(root);
        }

        void BuildCoins(Transform root)
        {
            coinWidget = Rect(root, "Coins", new Vector2(0, 1), new Vector2(0.2f, 0.6f), new Vector2(36 + 76, -30 - 52), new Vector2(380, 130));
            var panel = Bubble(coinWidget, "Panel", Palette.Cream, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(58, -4), new Vector2(250, 104), 30);
            coinsText = Txt(panel.transform, "Count", titleFont, 62, Palette.Cocoa, TextAnchor.MiddleLeft, new Vector2(0, 0.5f), new Vector2(76, 14), new Vector2(160, 70), 0f);
            Txt(panel.transform, "Label", font, 16, Palette.WithAlpha(Palette.Cocoa, 0.78f), TextAnchor.MiddleLeft, new Vector2(0, 0.5f), new Vector2(78, -26), new Vector2(150, 24), 0f).text = "coins";
            coinIcon = Icon(coinWidget, "CoinIcon", UiArt.Coin(), new Vector2(0, 0.5f), new Vector2(64, 0), new Vector2(128, 128));
        }

        void BuildClock(Transform root)
        {
            var w = Rect(root, "Clock", new Vector2(1, 1), new Vector2(1, 1), new Vector2(-36, -30), new Vector2(470, 130));
            var panel = Bubble(w, "Panel", Palette.Cream, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(0, -4), new Vector2(410, 104), 30);
            clockText = Txt(panel.transform, "Time", titleFont, 50, Palette.Cocoa, TextAnchor.MiddleLeft, new Vector2(0, 0.5f), new Vector2(80, 14), new Vector2(240, 62), 0f);
            clockLabel = Txt(panel.transform, "Label", font, 17, Palette.WithAlpha(Palette.Cocoa, 0.78f), TextAnchor.MiddleLeft, new Vector2(0, 0.5f), new Vector2(82, -26), new Vector2(300, 26), 0f);
            clockLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
            weatherIcon = Icon(panel.transform, "Weather", UiArt.Sun(), new Vector2(1, 0.5f), new Vector2(-52, 12), new Vector2(82, 82));
            weatherImg = weatherIcon.GetComponent<Image>();
            sunIcon = Icon(w, "SunIcon", UiArt.Sun(), new Vector2(0, 0.5f), new Vector2(64, -6), new Vector2(140, 140));
            sunImg = sunIcon.GetComponent<Image>();
        }

        void BuildJournal(Transform root)
        {
            journalRect = Rect(root, "Journal", new Vector2(0, 0), new Vector2(0.5f, 0.5f), new Vector2(36 + 125, 30 + 46), new Vector2(250, 92));
            var panel = Bubble(journalRect, "Panel", Palette.Cream, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(250, 88), 32);
            journalFish = Icon(panel.transform, "Fish", UiArt.Fish(), new Vector2(0, 0.5f), new Vector2(56, 6), new Vector2(96, 96)).GetComponent<Image>();
            journalFish.color = Palette.WaterShallow;
            journalText = Txt(panel.transform, "Count", titleFont, 44, Palette.Cocoa, TextAnchor.MiddleLeft, new Vector2(0, 0.5f), new Vector2(110, 16), new Vector2(120, 56), 0f);
            Txt(panel.transform, "Label", font, 16, Palette.WithAlpha(Palette.Cocoa, 0.78f), TextAnchor.MiddleLeft, new Vector2(0, 0.5f), new Vector2(112, -12), new Vector2(130, 24), 0f).text = "fish  ·  Tab";
        }

        void BuildPrompt(Transform root)
        {
            var bubble = Bubble(root, "Prompt", Palette.Cream, new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), new Vector2(0, 96), new Vector2(700, 90), 36);
            promptRect = bubble.rectTransform;
            promptGroup = bubble.gameObject.AddComponent<CanvasGroup>();
            promptGroup.alpha = 0f;
            promptGroup.blocksRaycasts = false;
            promptKey = KeyCap(promptRect, "Key", new Vector2(0, 0.5f), new Vector2(30, 3), new Vector2(140, 60), out promptKeyText);
            promptText = Txt(promptRect, "Text", titleFont, 36, Palette.Cocoa, TextAnchor.MiddleLeft, new Vector2(0, 0.5f), new Vector2(200, 3), new Vector2(600, 60), 0f);
            promptText.horizontalOverflow = HorizontalWrapMode.Overflow;
        }

        void BuildCharge(Transform root)
        {
            chargeBar = Rect(root, "ChargeBar", new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), new Vector2(0, 215), new Vector2(680, 110)).gameObject;
            var panel = Bubble(chargeBar.transform, "Panel", Palette.Cream, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -12), new Vector2(660, 72), 28);
            TrackBar(panel.transform, "Track", new Vector2(0.5f, 0.5f), new Vector2(0, 5), new Vector2(616, 34), Palette.Good, out chargeFill, out chargeFillImg);
            Txt(chargeBar.transform, "Near", titleFont, 30, Palette.Cream, TextAnchor.MiddleLeft, new Vector2(0, 1), new Vector2(30, -2), new Vector2(200, 40), 4f).text = "near";
            Txt(chargeBar.transform, "Far", titleFont, 30, Palette.Cream, TextAnchor.MiddleRight, new Vector2(1, 1), new Vector2(-30, -2), new Vector2(340, 40), 4f).text = "far = pricier fish!";
        }

        void BuildBite(Transform root)
        {
            var b = Img(root, "Bite", UiArt.Bubble(52, 6, 8, 6), Palette.Lantern, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(120, 134));
            b.type = Image.Type.Sliced;
            bangRect = b.rectTransform;
            Txt(bangRect, "Mark", titleFont, 92, Palette.Cocoa, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, 10), new Vector2(120, 120), 0f).text = "!";
            bangRect.gameObject.SetActive(false);
        }

        void BuildToast(Transform root)
        {
            toastRect = Rect(root, "Toast", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 250), new Vector2(760, 220));
            toastGroup = toastRect.gameObject.AddComponent<CanvasGroup>();
            toastGroup.alpha = 0f;
            toastGroup.blocksRaycasts = false;
            var panel = Bubble(toastRect, "Panel", Palette.Cream, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -10), new Vector2(720, 196), 36);
            var ribbon = Bubble(toastRect, "Ribbon", Palette.Roof, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -16), new Vector2(300, 68), 27);
            Txt(ribbon.transform, "Caught", titleFont, 34, Palette.Cream, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, 6), new Vector2(290, 50), 3.5f).text = "You caught!";
            toastFish = Icon(panel.transform, "Fish", UiArt.Fish(), new Vector2(0, 0.5f), new Vector2(104, 4), new Vector2(156, 156)).GetComponent<Image>();
            toastTitle = Txt(panel.transform, "Name", titleFont, 58, Palette.Roof, TextAnchor.MiddleLeft, new Vector2(0, 0.5f), new Vector2(196, 34), new Vector2(500, 72), 4f);
            Icon(panel.transform, "Coin", UiArt.Coin(), new Vector2(0, 0.5f), new Vector2(224, -18), new Vector2(56, 56));
            toastValue = Txt(panel.transform, "Value", titleFont, 42, Palette.Cocoa, TextAnchor.MiddleLeft, new Vector2(0, 0.5f), new Vector2(258, -14), new Vector2(200, 52), 0f);
            toastFlavor = Txt(panel.transform, "Flavor", font, 19, Palette.WithAlpha(Palette.Cocoa, 0.75f), TextAnchor.MiddleLeft, new Vector2(0, 0), new Vector2(198, 40), new Vector2(500, 44), 0f);
            toastFlavor.resizeTextForBestFit = true;
            toastFlavor.resizeTextMinSize = 12;
            toastFlavor.resizeTextMaxSize = 19;
            toastFlavor.verticalOverflow = VerticalWrapMode.Truncate;
            toastSize = Txt(panel.transform, "Size", titleFont, 34, Palette.WithAlpha(Palette.Cocoa, 0.8f), TextAnchor.MiddleLeft, new Vector2(0, 0.5f), new Vector2(476, -14), new Vector2(260, 52), 0f);
            toastSize.horizontalOverflow = HorizontalWrapMode.Overflow;
            newBadge = Icon(toastRect, "New", UiArt.Burst(), new Vector2(1, 1), new Vector2(-40, -36), new Vector2(128, 128));
            newBadgeText = Txt(newBadge, "Text", titleFont, 34, Palette.Cocoa, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, 4), new Vector2(120, 60), 0f);
            newBadgeText.text = "NEW!";
            newBadgeText.horizontalOverflow = HorizontalWrapMode.Overflow;
        }

        RectTransform bannerOrnL, bannerOrnR, bannerLineL, bannerLineR;

        void BuildBanner(Transform root)
        {
            bannerRect = Rect(root, "Banner", new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -92), new Vector2(1200, 150));
            bannerGroup = bannerRect.gameObject.AddComponent<CanvasGroup>();
            bannerGroup.alpha = 0f;
            bannerGroup.blocksRaycasts = false;
            bannerLineL = Bubble(bannerRect, "LineL", Palette.Cream, new Vector2(0.5f, 0.5f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(110, 12), 4).rectTransform;
            bannerLineR = Bubble(bannerRect, "LineR", Palette.Cream, new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(110, 12), 4).rectTransform;
            bannerOrnL = Icon(bannerRect, "OrnL", UiArt.Diamond(), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(34, 34));
            bannerOrnR = Icon(bannerRect, "OrnR", UiArt.Diamond(), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(34, 34));
            bannerName = Txt(bannerRect, "Name", titleFont, 66, Palette.Cream, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, 18), new Vector2(1000, 84), 6f);
            bannerName.horizontalOverflow = HorizontalWrapMode.Overflow;
            var no = bannerName.GetComponent<ThickOutline>();
            no.shadowOffset = new Vector2(0f, -8f);
            no.shadowAlpha = 0.35f;
            no.steps = 16;
            bannerHint = Txt(bannerRect, "Hint", font, 23, Palette.Cream, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, -36), new Vector2(1100, 36), 3.2f);
            bannerHint.horizontalOverflow = HorizontalWrapMode.Overflow;
        }

        void BuildRequests(Transform root)
        {
            const int n = 3;
            const float w = 440f, rowH = 68f, top = 36f;
            var panel = Rect(root, "Requests", new Vector2(0, 1), new Vector2(0, 1), new Vector2(36, -168), new Vector2(w, top + n * rowH + 40f));
            reqGroup = panel.gameObject.AddComponent<CanvasGroup>();
            reqGroup.blocksRaycasts = false;
            Bubble(panel, "Panel", Palette.Cream, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -22), new Vector2(w, top + n * rowH + 18f), 28);
            var ribbon = Bubble(panel, "Ribbon", Palette.Roof, new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(22, -22), new Vector2(196, 48), 20);
            Txt(ribbon.transform, "Title", titleFont, 27, Palette.Cream, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, 4), new Vector2(196, 40), 3f).text = "Requests";
            reqCards = new RectTransform[n]; reqBg = new Image[n]; reqDot = new Image[n]; reqText = new Text[n]; reqReward = new Text[n];
            reqShown = new Goals.Request[n]; reqPop = new float[n];
            for (int i = 0; i < n; i++)
            {
                float y = -22f - top - rowH * 0.5f - i * rowH;
                var row = Rect(panel, "Row" + i, new Vector2(0, 1), new Vector2(0.5f, 0.5f), new Vector2(w * 0.5f, y), new Vector2(w - 28f, rowH - 8f));
                reqCards[i] = row;
                var hi = Bubble(row, "Highlight", Palette.Good, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(w - 28f, rowH - 8f), 18);
                hi.color = Color.clear;
                reqBg[i] = hi;
                reqDot[i] = Icon(row, "Dot", UiArt.Fish(), new Vector2(0, 0.5f), new Vector2(30, 2), new Vector2(50, 50)).GetComponent<Image>();
                reqText[i] = Txt(row, "Text", font, 19, Palette.Cocoa, TextAnchor.MiddleLeft, new Vector2(0, 0.5f), new Vector2(64, 1), new Vector2(236, 60), 0f);
                reqText[i].rectTransform.pivot = new Vector2(0, 0.5f);
                reqText[i].resizeTextForBestFit = true;
                reqText[i].resizeTextMinSize = 17;
                reqText[i].resizeTextMaxSize = 21;
                reqText[i].lineSpacing = 0.95f;
                reqText[i].verticalOverflow = VerticalWrapMode.Truncate;
                Icon(row, "Coin", UiArt.Coin(), new Vector2(1, 0.5f), new Vector2(-74, 1), new Vector2(36, 36));
                reqReward[i] = Txt(row, "Reward", titleFont, 27, Palette.Cocoa, TextAnchor.MiddleRight, new Vector2(1, 0.5f), new Vector2(-6, 3), new Vector2(56, 40), 0f);
                reqReward[i].rectTransform.pivot = new Vector2(1, 0.5f);
                if (i < n - 1)
                    Img(panel, "Divider" + i, UiArt.Dot(), Palette.WithAlpha(Palette.Cocoa, 0.12f), new Vector2(0, 1), new Vector2(0.5f, 0.5f), new Vector2(w * 0.5f, y - rowH * 0.5f), new Vector2(w - 60f, 3f));
            }
        }

        Image bagTray;
        RectTransform bagRibbon;

        void BuildBag(Transform root)
        {
            const int n = 10;
            const float sz = 96f;
            bagRect = Rect(root, "Bag", new Vector2(1, 0), new Vector2(1, 0), new Vector2(-36, 30), new Vector2(4 * sz + 60, sz + 28));
            bagTray = Bubble(bagRect, "Tray", Palette.Cream, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(100, 100), 28);
            var tr = bagTray.rectTransform; tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one; tr.offsetMin = Vector2.zero; tr.offsetMax = Vector2.zero;
            bagSlots = new Image[n]; bagIcons = new Image[n]; bagCounts = new Text[n]; bagShown = new int[n]; bagPop = new float[n];
            for (int i = 0; i < n; i++)
            {
                var well = Img(bagRect, "Slot" + i, UiArt.Track(22, 3), new Color(0.92f, 0.86f, 0.78f), new Vector2(0, 0), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(sz, sz));
                well.type = Image.Type.Sliced;
                bagSlots[i] = well;
                bagIcons[i] = Icon(well.transform, "Fish", UiArt.Fish(), new Vector2(0.5f, 0.5f), new Vector2(0, 6), new Vector2(70, 70)).GetComponent<Image>();
                bagCounts[i] = Txt(well.transform, "Count", titleFont, 26, Palette.Cocoa, TextAnchor.LowerRight, new Vector2(1, 0), new Vector2(-10, 8), new Vector2(90, 34), 0f);
                bagCounts[i].rectTransform.pivot = new Vector2(1, 0);
            }
            bagRibbon = Bubble(bagRect, "Ribbon", Palette.Roof, new Vector2(1, 1), new Vector2(1, 0.5f), new Vector2(-20, 4), new Vector2(240, 46), 20).rectTransform;
            bagValue = Txt(bagRibbon, "Value", titleFont, 25, Palette.Cream, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, 4), new Vector2(300, 40), 3f);
            bagValue.horizontalOverflow = HorizontalWrapMode.Overflow;
        }

        void UpdateBag(GameLoop loop, bool running, float dt, float t)
        {
            bagRect.gameObject.SetActive(running || loop.State == RunState.Journal);
            var bag = loop.Bag;
            int shown = Mathf.Min(bag.slotCount, bagSlots.Length);
            // one row up to 6 slots, then two rows so the tray stays clear of the centre prompts
            int cols = shown > 6 ? Mathf.CeilToInt(shown / 2f) : shown, rows = shown > 6 ? 2 : 1;
            float sz = shown > 6 ? 74f : shown > 4 ? 84f : 96f, gap = shown > 4 ? 8f : 10f, pad = 16f;
            bagRect.sizeDelta = new Vector2(cols * sz + (cols - 1) * gap + pad * 2f, rows * sz + (rows - 1) * gap + pad * 2f + 8f);
            for (int i = 0; i < bagSlots.Length; i++)
            {
                bool on = i < shown && i < bag.slots.Count;
                bagSlots[i].gameObject.SetActive(on);
                if (!on) continue;
                bagSlots[i].rectTransform.sizeDelta = new Vector2(sz, sz);
                int col = i % cols, row = rows - 1 - i / cols;
                bagSlots[i].rectTransform.anchoredPosition = new Vector2(pad + sz * 0.5f + col * (sz + gap), pad + 8f + sz * 0.5f + row * (sz + gap));
                bagIcons[i].rectTransform.sizeDelta = new Vector2(sz * 0.73f, sz * 0.73f);
                var sl = bag.slots[i];
                int c = sl.Empty ? 0 : sl.count;
                if (c > bagShown[i]) bagPop[i] = 1f;
                bagShown[i] = c;
                bagPop[i] = Mathf.MoveTowards(bagPop[i], 0f, dt * 2.5f);
                bagIcons[i].color = sl.Empty ? Palette.WithAlpha(Ink, 0.12f) : sl.fish.color;
                bagCounts[i].text = sl.Empty ? "" : $"{c}<size=18>/{bag.stackMax}</size>";
                bagCounts[i].color = c >= bag.stackMax ? Palette.Danger : Palette.Cocoa;
                bagSlots[i].color = sl.Empty ? new Color(0.9f, 0.84f, 0.76f) : new Color(1f, 0.97f, 0.92f);
                float pop = bagPop[i];
                bagSlots[i].rectTransform.localScale = Vector3.one * (1f + 0.22f * pop * pop);
                bagIcons[i].rectTransform.localEulerAngles = new Vector3(0, 0, sl.Empty ? 0f : Mathf.Sin(t * 2f + i) * 7f);
            }
            bagValue.text = bag.TotalCount > 0 ? $"Bag  ·  worth {bag.TotalValue}" : "Bag  ·  empty";
        }

        void BuildSpeech(Transform root)
        {
            var bubble = Bubble(root, "Speech", Palette.Cream, new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), new Vector2(0, 230), new Vector2(760, 96), 36);
            speechRect = bubble.rectTransform;
            speechGroup = bubble.gameObject.AddComponent<CanvasGroup>();
            speechGroup.alpha = 0f;
            speechGroup.blocksRaycasts = false;
            var name = Bubble(speechRect, "Name", Palette.WaterDeep, new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(30, 0), new Vector2(190, 46), 18);
            Txt(name.transform, "Text", titleFont, 26, Palette.Cream, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, 4), new Vector2(190, 40), 3f).text = "Barnaby";
            speechText = Txt(speechRect, "Line", font, 24, Palette.Cocoa, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, -2), new Vector2(720, 70), 0f);
        }

        void UpdateSpeech(bool running, float dt)
        {
            var m = Merchant.I;
            string line = running && m != null && m.InRange ? m.Line : "";
            if (!string.IsNullOrEmpty(line) && line != shownSpeech) { speechText.text = line; speechPop = 1f; }
            shownSpeech = line;
            speechPop = Mathf.MoveTowards(speechPop, 0f, dt * 3f);
            speechGroup.alpha = Mathf.MoveTowards(speechGroup.alpha, string.IsNullOrEmpty(line) ? 0f : 1f, dt * 6f);
            speechRect.localScale = Vector3.one * Mathf.LerpUnclamped(1f, 0.85f, speechPop * speechPop);
        }

        void UpdateRequests(bool running, float dt, float t)
        {
            var g = Goals.I;
            reqGroup.alpha = Mathf.MoveTowards(reqGroup.alpha, running && g != null ? 1f : 0f, dt * 5f);
            if (g == null) return;
            for (int i = 0; i < reqCards.Length; i++)
            {
                var r = g.Requests[i];
                if (r == null) continue;
                if (r != reqShown[i]) { reqShown[i] = r; reqPop[i] = 1f; }
                reqPop[i] = Mathf.MoveTowards(reqPop[i], 0f, dt * 2f);
                bool done = r.doneAge >= 0f;
                reqDot[i].sprite = done ? UiArt.Burst() : UiArt.Fish();
                reqDot[i].color = done ? Palette.Lantern : r.tint;
                reqText[i].text = done ? "<b>Done!</b>  Thanks!" : r.text + (r.need > 1 ? $"  <color=#{Hex(Palette.Roof)}>{r.have}/{r.need}</color>" : "");
                reqReward[i].text = $"+{r.reward}";
                reqBg[i].color = done ? Palette.WithAlpha(Color.Lerp(Palette.Cream, Palette.Good, 0.55f + 0.15f * Mathf.Sin(t * 8f)), 1f) : Color.clear;
                float pop = done ? Mathf.Clamp01(1f - r.doneAge / 0.6f) : reqPop[i];
                reqCards[i].localScale = Vector3.one * (1f + 0.18f * pop * pop);
                reqCards[i].localEulerAngles = new Vector3(0, 0, pop * Mathf.Sin(t * 30f) * 4f);
                reqDot[i].rectTransform.localEulerAngles = Vector3.zero;
            }
        }

        void BuildCrosshair(Transform root)
        {
            crossImg = Img(root, "Crosshair", UiArt.Crosshair(), Color.white, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(40, 40));
            crossRect = crossImg.rectTransform;
            crossLabel = Txt(crossRect, "Zone", titleFont, 26, Palette.Cream, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, -44), new Vector2(500, 40), 3.5f);
            crossLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
        }

        void BuildBook(Transform root)
        {
            var go = new GameObject("Journal", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            go.transform.SetParent(root, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            var dim = go.GetComponent<Image>();
            dim.color = Palette.WithAlpha(Palette.Shadow, 0.35f);
            dim.raycastTarget = false;
            bookGroup = go.GetComponent<CanvasGroup>();
            bookGroup.alpha = 0f;
            bookGroup.blocksRaycasts = false;

            const int cols = 3;
            int n = FishTable.All.Length;
            int rows = Mathf.CeilToInt(n / (float)cols);
            const float cw = 520f, ch = 88f, gap = 12f;
            float gridW = cols * cw + (cols - 1) * gap, gridH = rows * ch + (rows - 1) * gap;
            bookCard = Bubble(rt, "Card", Palette.Cream, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -20), new Vector2(gridW + 70f, gridH + 150f), 44).rectTransform;
            var ribbon = Bubble(bookCard, "Ribbon", Palette.Roof, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, 0), new Vector2(420, 86), 33);
            Txt(ribbon.transform, "Title", titleFont, 52, Palette.Cream, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, 6), new Vector2(420, 70), 4.5f).text = "Fish Journal";
            bookNow = Txt(bookCard, "Now", font, 20, Palette.WithAlpha(Palette.Cocoa, 0.75f), TextAnchor.MiddleLeft, new Vector2(0, 1), new Vector2(40, -66), new Vector2(gridW, 30), 0f);
            bookNow.rectTransform.pivot = new Vector2(0, 0.5f);
            bookCount = Txt(bookCard, "Count", titleFont, 30, Palette.Cocoa, TextAnchor.MiddleRight, new Vector2(1, 1), new Vector2(-40, -66), new Vector2(600, 40), 0f);
            bookCount.horizontalOverflow = HorizontalWrapMode.Overflow;
            bookCount.rectTransform.pivot = new Vector2(1, 0.5f);
            bookFoot = Txt(bookCard, "Foot", font, 18, Palette.WithAlpha(Palette.Cocoa, 0.78f), TextAnchor.MiddleCenter, new Vector2(0.5f, 0), new Vector2(0, 30), new Vector2(gridW, 30), 0f);
            bookFoot.text = "White cards can bite right now (time & weather). Tab to close.";

            bookIcons = new Image[n]; bookNames = new Text[n]; bookHints = new Text[n]; bookValues = new Text[n]; bookCards = new Image[n];
            for (int i = 0; i < n; i++)
            {
                int c = i % cols, r = i / cols;
                float x = -gridW * 0.5f + c * (cw + gap) + cw * 0.5f;
                float y = gridH * 0.5f - r * (ch + gap) - ch * 0.5f - 10f;
                var card = Img(bookCard, "Entry" + i, UiArt.Bubble(22, 3, 4, 0, false), Color.white, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x, y), new Vector2(cw, ch));
                card.type = Image.Type.Sliced;
                bookCards[i] = card;
                bookIcons[i] = Icon(card.transform, "Fish", UiArt.Fish(), new Vector2(0, 0.5f), new Vector2(46, 2), new Vector2(72, 72)).GetComponent<Image>();
                bookNames[i] = Txt(card.transform, "Name", titleFont, 28, Palette.Cocoa, TextAnchor.MiddleLeft, new Vector2(0, 0.5f), new Vector2(92, 15), new Vector2(300, 36), 0f);
                bookNames[i].rectTransform.pivot = new Vector2(0, 0.5f);
                bookHints[i] = Txt(card.transform, "Hint", font, 15, Palette.WithAlpha(Palette.Cocoa, 0.78f), TextAnchor.MiddleLeft, new Vector2(0, 0.5f), new Vector2(92, -19), new Vector2(cw - 200, 26), 0f);
                bookHints[i].rectTransform.pivot = new Vector2(0, 0.5f);
                bookHints[i].resizeTextForBestFit = true;
                bookHints[i].resizeTextMinSize = 10;
                bookHints[i].resizeTextMaxSize = 15;
                bookHints[i].horizontalOverflow = HorizontalWrapMode.Wrap;
                bookHints[i].verticalOverflow = VerticalWrapMode.Truncate;
                bookValues[i] = Txt(card.transform, "Value", titleFont, 22, Palette.WithAlpha(Palette.Cocoa, 0.78f), TextAnchor.MiddleRight, new Vector2(1, 0.5f), new Vector2(-22, 16), new Vector2(230, 30), 0f);
                bookValues[i].rectTransform.pivot = new Vector2(1, 0.5f);
            }
            BuildBookStars();
            go.SetActive(false);
        }

        void BuildOverlay(Transform root)
        {
            var overlayGo = new GameObject("Overlay", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            overlayGo.transform.SetParent(root, false);
            var ort = (RectTransform)overlayGo.transform;
            ort.anchorMin = Vector2.zero; ort.anchorMax = Vector2.one; ort.offsetMin = Vector2.zero; ort.offsetMax = Vector2.zero;
            overlayDim = overlayGo.GetComponent<Image>();
            overlayDim.color = Palette.WithAlpha(Palette.Shadow, 0.18f);
            overlayDim.raycastTarget = false;
            overlayGroup = overlayGo.GetComponent<CanvasGroup>();
            overlayGroup.alpha = 1f;

            overlayCard = Bubble(ort, "Card", Palette.Cream, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -50), new Vector2(980, 300), 44).rectTransform;
            bigSub = Txt(overlayCard, "Sub", font, 31, Palette.Cocoa, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, 22), new Vector2(920, 110), 0f);
            bigSub.lineSpacing = 1.15f;
            footText = Txt(overlayCard, "Foot", font, 18, Palette.WithAlpha(Palette.Cocoa, 0.78f), TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), new Vector2(0, 78), new Vector2(940, 34), 0f);

            bigTitle = Txt(overlayCard, "Title", titleFont, 132, Palette.Cream, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1400, 170), 8f);
            titleRect = bigTitle.rectTransform;
            var tOutline = bigTitle.GetComponent<ThickOutline>();
            tOutline.shadowOffset = new Vector2(0f, -10f);
            tOutline.shadowAlpha = 0.35f;
            tOutline.steps = 16;

            startButton = Bubble(overlayCard, "Start", Palette.Raincoat, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0, 0), new Vector2(520, 100), 40).rectTransform;
            startKey = KeyCap(startButton, "Key", new Vector2(0, 0.5f), new Vector2(30, 4), new Vector2(130, 62), out startKeyText);
            startText = Txt(startButton, "Text", titleFont, 44, Palette.Cocoa, TextAnchor.MiddleLeft, new Vector2(0, 0.5f), new Vector2(170, 4), new Vector2(400, 60), 0f);
            startText.horizontalOverflow = HorizontalWrapMode.Overflow;
        }

        // ================================================================== widgets

        RectTransform KeyCap(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size, out Text label)
        {
            var key = Img(parent, name, UiArt.Bubble(14, 4, 7, 0), Color.white, anchor, new Vector2(0, 0.5f), pos, size);
            key.type = Image.Type.Sliced;
            label = Txt(key.transform, "Label", titleFont, 28, Palette.Cocoa, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, size, 0f);
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = new Vector2(0, 6);
            label.rectTransform.offsetMax = Vector2.zero;
            return key.rectTransform;
        }

        Image TrackBar(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size, Color fillColor, out RectTransform fill, out Image fillImg)
        {
            int r = Mathf.RoundToInt(size.y * 0.5f) - 1;
            var track = Img(parent, name, UiArt.Track(r), TrackTint, anchor, new Vector2(anchor.x, 0.5f), pos, size);
            track.type = Image.Type.Sliced;
            int fr = Mathf.Max(4, r - 4);
            fillImg = Img(track.transform, "Fill", UiArt.Bubble(fr, 3, 4, 0), fillColor, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            fillImg.type = Image.Type.Sliced;
            fill = fillImg.rectTransform;
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = new Vector2(0.5f, 1f);
            fill.pivot = new Vector2(0f, 0.5f);
            fill.offsetMin = new Vector2(3, 3);
            fill.offsetMax = new Vector2(-3, -3);
            return track;
        }

        static void SetFill(RectTransform fill, float v)
        {
            v = Mathf.Clamp01(v);
            fill.gameObject.SetActive(v > 0.02f);
            fill.anchorMax = new Vector2(v, 1f);
            // keep a minimum width so the rounded ends never collapse
            var parent = (RectTransform)fill.parent;
            float minW = parent.rect.height - 6f;
            float w = parent.rect.width * v - 6f;
            fill.offsetMax = new Vector2(w < minW ? (minW - w) - 3f : -3f, -3f);
        }

        Image Bubble(Transform parent, string name, Color color, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, int radius)
        {
            var img = Img(parent, name, UiArt.Bubble(radius), color, anchor, pivot, pos, size);
            img.type = Image.Type.Sliced;
            return img;
        }

        RectTransform Icon(Transform parent, string name, Sprite sprite, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var img = Img(parent, name, sprite, Color.white, anchor, new Vector2(0.5f, 0.5f), pos, size);
            img.preserveAspect = true;
            return img.rectTransform;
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

        static Image Img(Transform parent, string name, Sprite sprite, Color color, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var rt = Rect(parent, name, anchor, pivot, pos, size);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        Text Txt(Transform parent, string name, Font f, int size, Color color, TextAnchor align, Vector2 anchor, Vector2 pos, Vector2 box, float outline)
        {
            var rt = Rect(parent, name, anchor, anchor, pos, box);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = f;
            t.fontSize = size;
            t.alignment = align;
            t.color = color;
            t.supportRichText = true;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            if (outline > 0f)
            {
                var o = rt.gameObject.AddComponent<ThickOutline>();
                o.size = outline;
                o.shadowOffset = new Vector2(0f, -outline * 1.1f);
            }
            return t;
        }

        static string Hex(Color c) => ColorUtility.ToHtmlStringRGB(c);
    }
}
