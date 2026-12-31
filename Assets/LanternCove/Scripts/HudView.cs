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
        public UiPictures pictures;   // the Blender UI pieces (paper notebook look)
        public Font font;
        [Tooltip("Chunky display font for numbers, titles and prompts.")]
        public Font titleFont;

        static readonly Color Ink = UiArt.Ink;
        static readonly Color TrackTint = new Color(0.93f, 0.85f, 0.76f);

        RectTransform canvasRect;

        // Coins
        RectTransform coinWidget, coinIcon;
        Text coinsText;
        double shownCoins; float coinPunch;

        // Clock + weather
        RectTransform sunIcon, weatherIcon;
        Image sunImg, weatherImg;
        Text clockText;
        RectTransform clockRect;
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
        Image[] reqDot;
        Text[] reqText, reqReward;

        // Bag (inventory)
        RectTransform bagRect;
        Text bagValue;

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
            if (pictures != null) UiPictures.I = pictures;
            if (GetComponent<UiSkinner>() == null) gameObject.AddComponent<UiSkinner>();
            if (GetComponent<MenuScreen>() == null) gameObject.AddComponent<MenuScreen>().Init(font, titleFont);
            Build();
        }

        void Start()
        {
            if (GameLoop.I != null) { GameLoop.I.FishCaught += OnCatch; GameLoop.I.Caught += OnCatchInfo; GameLoop.I.BonusAdded += OnBonus; GameLoop.I.Sold += OnSold; }
            if (FishingController.I != null) { FishingController.I.Notice += OnNotice; FishingController.I.GoodNews += OnGoodNews; }
            if (GameLoop.I != null) { GameLoop.I.PackRefused += OnPackRefused; GameLoop.I.Bag.Changed += OnBagChanged; bagDirty = true; }
        }

        void OnDestroy()
        {
            if (GameLoop.I != null) { GameLoop.I.FishCaught -= OnCatch; GameLoop.I.Caught -= OnCatchInfo; GameLoop.I.BonusAdded -= OnBonus; GameLoop.I.Sold -= OnSold; }
            if (FishingController.I != null) { FishingController.I.Notice -= OnNotice; FishingController.I.GoodNews -= OnGoodNews; }
            if (GameLoop.I != null) { GameLoop.I.PackRefused -= OnPackRefused; GameLoop.I.Bag.Changed -= OnBagChanged; }
        }

        void OnCatch(FishSpecies f, bool isNew)
        {
            toastAge = 0f;
            toastHold = 2.6f;
            coinPunch = 1f;
            if (isNew) journalPunch = 1f;
            toastTitle.text = f.name;
            toastTitle.color = f.junk && !f.find ? Palette.Cream : Palette.Roof;
            toastValue.text = f.value > 0 ? $"+{f.value}" : "+0";
            toastFlavor.text = f.flavor;
            ShowFish(toastFish, f);
            if (!f.junk) { journalFish.enabled = true; ShowFish(journalFish, f); }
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

        Image toastRibbon;
        Text toastCaught;

        void OnCatchInfo(CatchInfo c)
        {
            bool junk = c.fish.junk;
            toastCaught.text = c.fish.find ? "You found!" : junk ? "You caught!" : "You caught!";
            toastRibbon.color = junk ? Palette.WaterDeep : Palette.Dock;
            toastValue.text = c.fish.find ? "kept for building" : c.fish.junk ? "tossed" : $"worth {Num.Short(c.coins)}";
            string tier = CatchInfo.TierName(c.tier);
            toastValue.rectTransform.sizeDelta = new Vector2(c.fish.find ? 440f : 210f, 52f); toastValue.horizontalOverflow = HorizontalWrapMode.Overflow;
            toastSize.text = c.fish.junk || c.fish.find ? "" : $"{c.sizeCm:0.#} cm" + (tier.Length > 0 ? $"  <color=#{Hex(Palette.Roof)}>{tier}</color>" : "");
            bool badge = (c.isNew || c.isRecord) && !c.fish.junk;
            newBadge.gameObject.SetActive(badge);
            newBadgeText.text = c.isNew ? "NEW!" : "RECORD!";
            newBadgeText.fontSize = c.isNew ? 28 : 19;
            if (c.look.Length > 0) toastFlavor.text = $"<color=#B4442F>A {c.look} one.</color> {c.fish.flavor}";
            if (c.golden)
            {
                toastTitle.text = "Golden " + c.fish.name;
                toastTitle.color = new Color(0.9f, 0.62f, 0.1f);
                ShowFish(toastFish, c.fish, true);
            }
        }

        /// The fish's own picture (a photo of its model), or the plain tinted icon when it has none.
        static void ShowFish(Image img, FishSpecies f, bool golden = false)
        {
            var art = FishModels.Art(f);
            img.sprite = art != null ? art : UiArt.Fish();
            img.preserveAspect = true;
            img.color = golden ? (art != null ? new Color(1f, 0.82f, 0.36f) : new Color(1f, 0.8f, 0.28f)) : art != null ? Color.white : f.color;
        }

        /// Only its dark shape, for a fish not met yet.
        static void ShowShape(Image img, FishSpecies f, float alpha)
        {
            var art = FishModels.Art(f);
            img.sprite = art != null ? art : UiArt.Fish();
            img.preserveAspect = true;
            img.color = new Color(0f, 0f, 0f, alpha);
        }

        void OnBonus(long coins)
        {
            coinPunch = 1f;
        }

        void OnSold(int count, long coins)
        {
            coinPunch = 1f;
            bagPunch = 1f;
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
            double step = System.Math.Max(12.0, System.Math.Abs(loop.Coins - shownCoins) * 4.0) * dt;
            shownCoins = System.Math.Abs(loop.Coins - shownCoins) <= step ? loop.Coins : shownCoins + System.Math.Sign(loop.Coins - shownCoins) * step;
            if (loop.Coins == 0) shownCoins = 0;
            coinsText.text = Num.Short(System.Math.Round(shownCoins));
            coinPunch = Mathf.MoveTowards(coinPunch, 0f, dt * 2.2f);
            float cp = Elastic(1f - coinPunch);
            coinIcon.localEulerAngles = new Vector3(0, 0, (1f - cp) * 12f);
            coinWidget.localScale = Vector3.one * (1f + 0.06f * (1f - cp));
            coinIcon.localScale = Vector3.one * (1f + 0.18f * (1f - cp));
            // the jar sits just left of the bag tray, whatever size the tray is
            coinWidget.anchoredPosition = new Vector2(-36f - bagRect.sizeDelta.x - 18f, 30f);
            coinWidget.gameObject.SetActive(running && (FishingController.I == null || FishingController.I.State != FishState.Reeling));   // the open book and the shop card cover this corner

            // ---- clock: time of day, day number, weather
            var clock = WorldClock.I;
            var weather = Weather.I;
            if (clock != null)
            {
                clockText.text = clock.ClockText;
                    bool night = clock.Band == TimeBand.Night;
                sunImg.sprite = night ? UiArt.Moon() : UiArt.Sun();
                sunImg.color = clock.Band == TimeBand.Dusk || clock.Band == TimeBand.Dawn ? new Color(1f, 0.85f, 0.78f) : Color.white;
            }
            sunIcon.localEulerAngles = Vector3.zero;
            if (weather != null && weather.Here != shownWeather)
            {
                shownWeather = weather.Here;
                weatherImg.sprite = WeatherIcon(shownWeather);
                weatherPop = 1f;
            }
            // clear skies need no icon: the sun on the left already says it (no two suns)
            weatherIcon.gameObject.SetActive(weather != null && weather.Here != WeatherKind.Clear);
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
                    bannerHint.text = "";                 // the place only: people tell the rest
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
            bannerGroup.alpha = running && !CardUp ? Mathf.Clamp01(ba) : 0f;
            bannerRect.localScale = Vector3.one * Mathf.LerpUnclamped(0.7f, 1f, Elastic(Mathf.Clamp01(bannerAge / 0.7f)));

            // ---- requests board, bag and merchant
            fighting = fc != null && (fc.State == FishState.Reeling || fc.State == FishState.Landing);
            clockRect.gameObject.SetActive(!fighting);
            UpdateRequests(running, dt, t);
            UpdateBag(loop, running, dt, t);
            UpdateSpeech(running, dt);
            UpdateLevel(running, dt, t);
            UpdateTutorial(running, dt, t);
            UpdateShop(loop, dt, t);
            UpdatePack(loop, dt, t);
            UpdateReader(loop, dt);
            UpdateThrills(loop, running, dt, t);
            UpdateIsles(running, dt, t);
            UpdateCompass(running, dt);
            UpdateBoss(dt, t); UpdateAir(dt, t);
            UpdateNight(loop, dt, t);

            // ---- journal
            journalText.text = $"Journal  <size=19>{loop.Discovered.Count}/{FishTable.All.Length}</size>";
            journalRect.gameObject.SetActive(running && (FishingController.I == null || FishingController.I.State != FishState.Reeling));
            if (loop.State == RunState.Journal || bookGroup.alpha > 0f) UpdateBook(loop, dt);
            learning = Tutorial.I != null && !Tutorial.I.Done;
            foreach (var row in hintRows) if (row.activeSelf != learning) row.SetActive(learning);
            journalPunch = Mathf.MoveTowards(journalPunch, 0f, dt * 2f);
            hintJournal.transform.parent.localScale = Vector3.one * (1f + 0.2f * (1f - Elastic(1f - journalPunch)));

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
                        var mer = Merchant.Here ?? Merchant.I; bool tale = mer == Merchant.I;
                        var noteProp = NoteProp.Focused;
                        if (MapTable.Near != null) { key = "E"; text = "Look at the sea chart"; }
                        else if (noteProp != null)
                        {
                            key = "E";
                            text = (Story.I != null && Story.I.Has(noteProp.note.id) ? "Read again: " : "Read: ") + noteProp.note.title;
                        }
                        else if (Chest.Near != null) { key = "E"; text = Chest.Prompt; }
                        else if (mer != null && mer.InRange)
                        {
                            key = "E";
                            long coins = loop.Bag.Sellable(out int nf, out int kept);
                            text = nf > 0 ? $"Sell {nf} fish for {Num.Short(coins)} coins" : loop.Bag.FindCount > 0 ? "Put your materials away" : $"Chat with {mer.merchantName}";
                        }
                        else if (Boat.I != null && Boat.I.Prompt != null) { key = "E"; text = Boat.I.Prompt; }
                        else if (MarketZone.Current != null && MarketZone.Current.kind == ZoneKind.Boat && !(Boat.I != null && Boat.I.Aboard))
                        {
                            key = "E";
                            string who = Isles.At(MarketZone.Current.transform.position).keeper, offer = MarketZone.Current.Offer;
                            text = offer != null ? offer : Tackle.I != null && Tackle.I.HasBoat ? $"See what {who} can build" : "Talk to Tilda";
                        }
                        else if (Villager.Near != null && Villager.Prompt != null) { key = "E"; text = Villager.Prompt; }
                        else if (BookDoor.Near) { key = "E"; text = BookDoor.Prompt; }
                        else if (EasterEgg.Near != null) { key = "E"; text = EasterEgg.Near.Prompt; }
                        else if (Bin.Near != null) { key = "E"; text = "Throw something away"; }
                        else if (MarketZone.Current != null && !(Boat.I != null && Boat.I.Aboard))
                        {
                            key = "E";
                            text = $"Look at the {MarketZone.Title(MarketZone.Current.kind)}";
                        }
                        else if (learning && fc != null && fc.CanCast && fc.AimZone != WaterZone.None) { key = "LMB"; text = "Hold to charge a cast"; }
                        break;
                    case FishState.Charging: text = fc != null && fc.VoltAim != null ? "Let go to cast!" : fc != null && fc.AimZone == WaterZone.None ? "Aim at water!" : "Let go to cast!"; break;
                    case FishState.Waiting: if (learning) { if (fc.Curious) { key = "LMB"; tc = Palette.Roof; } text = fc.WaitHint; } break;
                    case FishState.Bite: if (learning) { key = "LMB"; text = "Hook it!"; tc = Palette.Roof; } break;   // the "!" says it
                    case FishState.Reeling: break;   // the rod, the line and the fish say it
                }
            }
            if (st == FishState.Reeling) { key = text = ""; if (fc != null && fc.PostPrompt != null) { key = fc.OnDock ? "E" : "LMB"; text = fc.PostPrompt; } }      // nothing is written over a fight, but for a post within reach
            if (key + text != lastPrompt) { lastPrompt = key + text; promptPop = 1f; }
            promptPop = Mathf.MoveTowards(promptPop, 0f, dt * 3f);
            promptText.text = text;
            promptText.color = tc;
            bool hasKey = key.Length > 0;
            promptKey.gameObject.SetActive(hasKey);
            promptKeyText.text = key;
            float textW = Mathf.Min(promptText.preferredWidth, 1250f);
            float keyW = hasKey ? promptKey.sizeDelta.x + 18f : 0f;
            promptRect.sizeDelta = new Vector2(64f + keyW + textW, promptRect.sizeDelta.y);
            // long messages sit higher, clear of the bag, unless the fight or somebody's words are there
            bool lift = noticeAge < 1.8f && promptRect.sizeDelta.x > 620f && st != FishState.Reeling && !Merchant.AnyTalking && Villager.Line.Length == 0;
            // and a wide one always clears the key hints and the coin jar beside it
            bool wide = promptRect.sizeDelta.x > 430f && st != FishState.Reeling;
            promptRect.anchoredPosition = new Vector2(0, lift ? 280f : wide ? 200f : 96f);
            speechRect.anchoredPosition = new Vector2(0, wide && text.Length > 0 ? 316f : 230f);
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

            // ---- crosshair: a small dot that lights up over water
            bool aiming = running && fc != null && (fc.CanCast && (st == FishState.Idle || st == FishState.Charging) || fc.VoltAiming), onThing = aiming && fc.VoltAim != null;
            crossRect.gameObject.SetActive(running && !CardUp && st != FishState.Reeling);
            bool overWater = aiming && !onThing && !fc.VoltAiming && fc.AimZone != WaterZone.None;
            crossImg.color = Color.Lerp(crossImg.color, overWater ? Palette.Lantern : onThing ? new Color(0.8f, 0.64f, 1f) : Palette.WithAlpha(Color.white, aiming ? 0.5f : 0f), 1f - Mathf.Exp(-dt * 14f));
            crossRect.localScale = Vector3.one * (onThing ? 1.25f : overWater ? 1f : 0.7f);
            bool hotAim = overWater && Goals.I != null && Goals.I.IsHot(fc.AimPoint);
            bool lockedAim = overWater && !Progression.Open(fc.AimZone);
            if (lockedAim) crossImg.color = Palette.WithAlpha(Palette.Danger, 0.8f);
            crossLabel.text = !overWater ? "" : lockedAim ? $"{Island.ZoneName(fc.AimZone)}  <color=#{Hex(Palette.Danger)}>needs the {Tackle.Tracks[Tackle.RodLine].steps[Tackle.RodFor(fc.AimZone)].name}</color>"
                : hotAim ? $"<color=#{Hex(Palette.Lantern)}>Hot spot!</color>" : "";

            // ---- the way to the goal
            UpdateGoalArrow(running, st, dt, t);

            // ---- "!" bubble over the bobber
            bool bite = running && fc != null && (st == FishState.Bite && !fc.SilentBite || fc.VoltStruck) && fc.bobber != null && uiCamera != null;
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
            if (loop.State == RunState.Packing) toastAge = Mathf.Max(toastAge, toastHold + 1f);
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
                        ? $"Welcome back, fisher. {Num.Short(loop.Coins)} coins  ·  {loop.Discovered.Count}/{FishTable.All.Length} fish\nBarnaby kept your lantern lit."
                        : $"Barnaby needs a fisher! Fill your journal with <color=#{Hex(Palette.Roof)}>{FishTable.All.Length} fish</color>,\ntake your time... and keep your lantern lit.";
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

        const string Controls = "WASD move and sail  ·  LMB fish  ·  RMB reel in  ·  E talk, board  ·  U gear  ·  N notes  ·  Tab journal  ·  P / Esc pause";

        static string Summary(GameLoop loop)
        {
            string best = loop.BestCatch != null ? loop.BestCatch.name : "nothing yet";
            return $"{Num.Short(loop.Coins)} coins   ·   {loop.FishCount} catches   ·   {loop.Discovered.Count}/{FishTable.All.Length} species\nBest catch: {best}";
        }

        static string WeatherName(WeatherKind w) => w switch
        {
            WeatherKind.Clear => "Clear",
            WeatherKind.Cloudy => "Cloudy",
            WeatherKind.Rain => Weather.Snowy ? "Snowfall" : "Rain",
            WeatherKind.Storm => Weather.Snowy ? "Blizzard" : "Storm",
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
            BuildGoalArrow(root);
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
            BuildShop(root);
            BuildPack(root);
            BuildReader(root);
            BuildOverlay(root);
            BuildThrills(root);
            BuildIsles(root);
            BuildCompass(root);
            BuildBoss(root);
            BuildAir();
            BuildNight(root);
        }

        // Harbor layout (Design/UI.md): coins live in a jar beside the bag tray (bottom right),
        // the clock is one pill (top right), key hints replace the fish counter (bottom left).
        void BuildCoins(Transform root)
        {
            coinWidget = Rect(root, "Coins", new Vector2(1, 0), new Vector2(1, 0), new Vector2(-480, 30), new Vector2(124, 150));
            coinIcon = Icon(coinWidget, "Jar", UiArt.Jar(), new Vector2(0.5f, 1), new Vector2(0, -62), new Vector2(140, 140));
            coinsText = Txt(coinWidget, "Text", titleFont, 38, Palette.Cream, TextAnchor.MiddleCenter, new Vector2(0.5f, 0), new Vector2(0, 4), new Vector2(124, 48), 4f);
            coinsText.horizontalOverflow = HorizontalWrapMode.Overflow;
            coinsText.gameObject.AddComponent<OnWorld>();
        }

        void BuildClock(Transform root)
        {
            var w = Rect(root, "Clock", new Vector2(1, 1), new Vector2(1, 1), new Vector2(-36, -30), new Vector2(282, 72));
            clockRect = w;
            var panel = Bubble(w, "Panel", Palette.Cream, new Vector2(1, 0.5f), new Vector2(1, 0.5f), Vector2.zero, new Vector2(282, 72), 30);
            Pin(w, new Vector2(0.5f, 1f), new Vector2(0, 2));
            w.localEulerAngles = new Vector3(0, 0, 1f);
            sunIcon = Icon(panel.transform, "SunIcon", UiArt.Sun(), new Vector2(0, 0.5f), new Vector2(40, 1), new Vector2(56, 56));
            sunImg = sunIcon.GetComponent<Image>();
            clockText = Txt(panel.transform, "Time", titleFont, 32, Palette.Cocoa, TextAnchor.MiddleLeft, new Vector2(0, 0.5f), new Vector2(74, 3), new Vector2(150, 46), 0f);
            clockText.rectTransform.pivot = new Vector2(0, 0.5f);
            clockText.horizontalOverflow = HorizontalWrapMode.Overflow;
            weatherIcon = Icon(panel.transform, "Weather", UiArt.Cloud(), new Vector2(1, 0.5f), new Vector2(-34, 3), new Vector2(46, 46));
            weatherImg = weatherIcon.GetComponent<Image>();
        }

        Text hintJournal;
        bool learning;                 // the tutorial still runs: name the keys
        readonly System.Collections.Generic.List<GameObject> hintRows = new System.Collections.Generic.List<GameObject>();

        void BuildJournal(Transform root)
        {
            journalRect = Rect(root, "Hints", new Vector2(0, 0), new Vector2(0, 0), new Vector2(36, 30), new Vector2(700, 56));
            float x = 0f;
            KeyHint("LMB", "Cast", 178f, ref x);
            hintJournal = KeyHint("Tab", "Journal", 318f, ref x);
            KeyHint("U", "Gear", 180f, ref x);
            journalText = hintJournal;
            // a little fish in the journal pill, tinted by the latest catch
            journalFish = Icon(hintJournal.transform.parent, "Fish", UiArt.Fish(), new Vector2(1, 0.5f), new Vector2(-30, 2), new Vector2(42, 42)).GetComponent<Image>();
            journalFish.enabled = false;   // shows up with the first catch
        }

        /// A key cap with its name written beside it, straight on the world (no card).
        Text KeyHint(string key, string label, float width, ref float x)
        {
            var row = Rect(journalRect, "Hint" + label, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(x, 0), new Vector2(width, 58));
            x += width + 10f;
            hintRows.Add(row.gameObject);
            float w = key.Length > 1 ? 70f : 58f;
            KeyCap(row, "Key", new Vector2(0, 0.5f), Vector2.zero, new Vector2(w, 58), out var kt);
            kt.fontSize = 23; kt.text = key;
            var t = Txt(row, "Label", titleFont, 29, Palette.Cream, TextAnchor.MiddleLeft, new Vector2(0, 0.5f), new Vector2(w + 12, 2), new Vector2(width - 90, 40), 4f);
            t.rectTransform.pivot = new Vector2(0, 0.5f);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.gameObject.AddComponent<OnWorld>();
            t.text = label;
            return t;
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
            Txt(chargeBar.transform, "Far", titleFont, 30, Palette.Cream, TextAnchor.MiddleRight, new Vector2(1, 1), new Vector2(-30, -2), new Vector2(340, 40), 4f).text = "far";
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
            toastRect = Rect(root, "Toast", new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0, 330), new Vector2(760, 220));   // all messages sit low on the screen
            toastGroup = toastRect.gameObject.AddComponent<CanvasGroup>();
            toastGroup.alpha = 0f;
            toastGroup.blocksRaycasts = false;
            var panel = Bubble(toastRect, "Panel", Palette.Cream, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -10), new Vector2(720, 196), 36);
            toastRect.localEulerAngles = new Vector3(0, 0, -0.6f);
            toastRibbon = Bubble(toastRect, "Ribbon", Palette.WaterDeep, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -16), new Vector2(340, 68), 27);
            toastCaught = Txt(toastRibbon.transform, "Caught", titleFont, 34, Palette.Cream, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, 3), new Vector2(330, 50), 3.5f);
            toastCaught.text = "You caught!";
            toastFish = Icon(panel.transform, "Fish", UiArt.Fish(), new Vector2(0, 0.5f), new Vector2(104, 4), new Vector2(156, 156)).GetComponent<Image>();
            toastTitle = Txt(panel.transform, "Name", titleFont, 58, Palette.Roof, TextAnchor.MiddleLeft, new Vector2(0, 0.5f), new Vector2(196, 40), new Vector2(500, 72), 4f);
            Icon(panel.transform, "Coin", UiArt.Coin(), new Vector2(0, 0.5f), new Vector2(224, -18), new Vector2(56, 56));
            toastValue = Txt(panel.transform, "Value", titleFont, 42, Palette.Cocoa, TextAnchor.MiddleLeft, new Vector2(0, 0.5f), new Vector2(258, -14), new Vector2(200, 52), 0f);
            toastFlavor = Txt(panel.transform, "Flavor", font, 19, Palette.WithAlpha(Palette.Cocoa, 0.75f), TextAnchor.MiddleLeft, new Vector2(0, 0), new Vector2(198, 24), new Vector2(500, 34), 0f);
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
            bannerRect = Rect(root, "Banner", new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0, 520), new Vector2(1200, 150));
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

        // Requests are a pinned "To do" note under the fish count (Design/UI.md).
        
        Text noteTitle, noteFoot, noteCount;
        Image notePanel;
        string noteShown = "";
        float notePop;

        /// The note at the top left: the goal (Goal), and what it still needs. First the boat, then each lantern.
        void BuildRequests(Transform root)
        {
            const int n = 4;
            const float w = 450f, step = 74f, top = 70f;
            var rt = Rect(root, "LanternNote", new Vector2(0, 1), new Vector2(0, 1), new Vector2(36, -34), new Vector2(w, top + n * step + 50f));
            rt.localEulerAngles = new Vector3(0, 0, 0.8f);
            reqGroup = rt.gameObject.AddComponent<CanvasGroup>();
            reqGroup.blocksRaycasts = false;
            notePanel = Bubble(rt, "Note", Palette.Cream, Mid, Mid, Vector2.zero, rt.sizeDelta, 36);
            var pr = notePanel.rectTransform; pr.anchorMin = Vector2.zero; pr.anchorMax = Vector2.one; pr.offsetMin = pr.offsetMax = Vector2.zero;
            var panel = notePanel.transform;
            Pin(rt, new Vector2(0.5f, 1f), new Vector2(0, -2));
            noteTitle = Txt(panel, "Title", titleFont, 28, Palette.Cocoa, TextAnchor.MiddleLeft, new Vector2(0, 1), new Vector2(30, -42), new Vector2(w - 60, 40), 0f);
            noteTitle.rectTransform.pivot = new Vector2(0, 0.5f);
            noteCount = Txt(panel, "Count", titleFont, 24, Palette.WithAlpha(Palette.Cocoa, 0.7f), TextAnchor.MiddleRight, new Vector2(1, 1), new Vector2(-28, -42), new Vector2(90, 40), 0f);
            noteCount.rectTransform.pivot = new Vector2(1, 0.5f);
            noteFoot = Txt(panel, "Foot", font, 18, Palette.WithAlpha(Palette.Cocoa, 0.8f), TextAnchor.MiddleLeft, new Vector2(0, 0), new Vector2(30, 34), new Vector2(w - 56, 26), 0f);
            noteFoot.rectTransform.pivot = new Vector2(0, 0.5f);
            noteFoot.horizontalOverflow = HorizontalWrapMode.Wrap;
            reqCards = new RectTransform[n]; reqDot = new Image[n]; reqText = new Text[n]; reqReward = new Text[n];
            for (int i = 0; i < n; i++)
            {
                float y = -top - (i + 0.5f) * step;
                var row = Rect(panel, "Row" + i, new Vector2(0.5f, 1), Mid, new Vector2(0, y), new Vector2(w - 52f, step - 6f));
                reqCards[i] = row;
                Dashes(row, -1f, w - 60f);
                reqDot[i] = Icon(row, "Fish", UiArt.Bobber(), new Vector2(0, 0.5f), new Vector2(32, -2), new Vector2(62, 62)).GetComponent<Image>();
                reqText[i] = Txt(row, "Text", font, 19, Palette.Cocoa, TextAnchor.MiddleLeft, new Vector2(0, 0.5f), new Vector2(74, -2), new Vector2(w - 190, 62), 0f);
                reqText[i].rectTransform.pivot = new Vector2(0, 0.5f);
                reqText[i].resizeTextForBestFit = true; reqText[i].resizeTextMinSize = 13; reqText[i].resizeTextMaxSize = 20;
                reqText[i].verticalOverflow = VerticalWrapMode.Truncate;
                reqReward[i] = Txt(row, "Count", titleFont, 27, Palette.Cocoa, TextAnchor.MiddleRight, new Vector2(1, 0.5f), new Vector2(-6, -2), new Vector2(64, 40), 0f);
                reqReward[i].rectTransform.pivot = new Vector2(1, 0.5f);
                reqReward[i].horizontalOverflow = HorizontalWrapMode.Overflow;
            }
        }

        /// A dashed pencil line across a note, hung from the top edge.
        void Dashes(Transform parent, float y, float width)
        {
            for (float x = -width * 0.5f + 7f; x < width * 0.5f; x += 21f)
                Img(parent, "Dash", null, new Color(0.6f, 0.48f, 0.32f, 0.55f), new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(x, y), new Vector2(13, 3f));
        }

        Image bagTray;
        RectTransform bagRibbon;

        void BuildSpeech(Transform root)
        {
            var bubble = Bubble(root, "Speech", Palette.Cream, new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), new Vector2(0, 230), new Vector2(760, 96), 36);
            speechRect = bubble.rectTransform;
            speechGroup = bubble.gameObject.AddComponent<CanvasGroup>();
            speechGroup.alpha = 0f;
            speechGroup.blocksRaycasts = false;
            var name = Bubble(speechRect, "Name", Palette.WaterDeep, new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(30, 0), new Vector2(190, 50), 18);
            Txt(name.transform, "Text", titleFont, 26, Palette.Cream, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, 3), new Vector2(190, 46), 3f);
            speechName = name.GetComponentInChildren<Text>(); speechName.text = "Barnaby";
            speechText = Txt(speechRect, "Line", font, 24, Palette.Cocoa, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, -2), new Vector2(700, 100), 0f);
        }

        Text speechName;

        void UpdateSpeech(bool running, float dt)
        {
            var m = Merchant.Here ?? Merchant.I;
            string line = running && m != null && m.InRange ? m.Line : "";
            if (!string.IsNullOrEmpty(line)) speechName.text = m.merchantName;
            else if (running && Villager.Line.Length > 0) { line = Villager.Line; speechName.text = Villager.Speaker; }
            if (!string.IsNullOrEmpty(line) && line != shownSpeech) { speechText.text = line; speechPop = 1f; speechRect.sizeDelta = new Vector2(760, Mathf.Max(96f, speechText.preferredHeight + 44f)); }
            shownSpeech = line;
            float tag = Mathf.Max(170f, speechName.preferredWidth + 64f); ((RectTransform)speechName.transform.parent).sizeDelta = new Vector2(tag, 50f); speechName.rectTransform.sizeDelta = new Vector2(tag, 46f);
            speechPop = Mathf.MoveTowards(speechPop, 0f, dt * 3f);
            speechGroup.alpha = Mathf.MoveTowards(speechGroup.alpha, string.IsNullOrEmpty(line) ? 0f : 1f, dt * 6f);
            speechRect.localScale = Vector3.one * Mathf.LerpUnclamped(1f, 0.85f, speechPop * speechPop);
        }

        void UpdateRequests(bool running, float dt, float t)
        {
            var la = Lanterns.I;
            bool show = running && !fighting && la != null;
            reqGroup.alpha = Mathf.MoveTowards(reqGroup.alpha, show && !CardUp ? 1f : 0f, dt * 5f);
            if (la == null || !show) return;
            var goal = Goal.I;
            if (goal == null) return;
            var plan = goal.Wanted;
            int n = plan != null ? PlanRows(plan) : 0;
            for (int i = n; i < reqCards.Length; i++) reqCards[i].gameObject.SetActive(false);
            if (goal.Title != noteShown) { noteShown = goal.Title; notePop = 1f; }
            notePop = Mathf.MoveTowards(notePop, 0f, dt * 1.6f);
            reqGroup.transform.localScale = Vector3.one * (1f + 0.07f * notePop * notePop);
            noteTitle.text = goal.Title;
            noteCount.text = goal.Count;
            noteFoot.text = goal.Foot;
            NoteLayout(n, dt);
        }

        bool fighting;
        float noteWide = 9f;
        int rewardSize;
        bool noteFull = true;
        string noteState = "";

        /// Small most of the time: the title and a row of pictures with their counts. It opens for a few
        /// seconds, with names and places, when something on it changes.
        void NoteLayout(int n, float dt)
        {
            string now = noteTitle.text;
            for (int i = 0; i < n; i++) now += reqReward[i].text;
            if (now != noteState) { if (noteState.Length > 0 || n > 0) noteWide = 8f; noteState = now; }
            noteWide -= dt;
            bool full = noteWide > 0f || n == 0;
            if (rewardSize == 0) rewardSize = reqReward[0].fontSize;
            float cell = n > 3 ? 150f : 176f, foot = noteFoot.text.Length > 0 ? noteFoot.preferredHeight : 0f;
            float w = full ? 450f : Mathf.Max(330f, n * cell + 40f);
            ((RectTransform)reqGroup.transform).sizeDelta = new Vector2(w, full ? (n > 0 ? 70f + n * 74f : 66f) + foot + 42f : 140f);
            noteFoot.rectTransform.sizeDelta = new Vector2(394f, foot + 4f); noteFoot.rectTransform.anchoredPosition = new Vector2(30f, 27f + foot * 0.5f);
            noteFoot.gameObject.SetActive(full);
            for (int i = 0; i < reqCards.Length; i++)
            {
                reqCards[i].sizeDelta = new Vector2(full ? 398f : cell - 14f, 68f);
                reqCards[i].anchoredPosition = full ? new Vector2(0f, -70f - (i + 0.5f) * 74f) : new Vector2(-w * 0.5f + 22f + (i + 0.5f) * cell, -94f);
                reqText[i].gameObject.SetActive(full);
                reqReward[i].fontSize = !full && n > 3 ? 19 : rewardSize;
                if (full != noteFull) foreach (Transform c in reqCards[i]) if (c.name == "Dash") c.gameObject.SetActive(full);
            }
            noteFull = full;
        }

        /// What the boat keeper asks for the next hull, and how much of it you have. Returns the rows used.
        int PlanRows(BenchStep p)
        {
            int n = 0;
            for (int i = 0; i < 5 && n < reqCards.Length; i++)
            {
                string name; long have, need;
                if (i == 0) { name = "Coins"; have = GameLoop.I.Coins; need = p.coins; }
                else
                {
                    var f = Finds.All[i - 1];
                    name = f.name; need = p.finds[i - 1];
                    if (need <= 0) continue;
                    have = Tackle.I.Shed[i - 1] + GameLoop.I.Bag.Count(f);
                }
                reqCards[n].gameObject.SetActive(true);
                if (i == 0) { reqDot[n].sprite = UiArt.Coin(); reqDot[n].color = Color.white; } else ShowFish(reqDot[n], Finds.All[i - 1]);
                bool done = have >= need;
                reqText[n].text = $"{name}\n<size=16>{(done ? "you have it" : i == 0 ? $"sell fish to {Isles.Here.seller}" : "comes up while you fish")}</size>";
                reqText[n].color = Palette.WithAlpha(Palette.Cocoa, done ? 0.65f : 1f);
                reqReward[n].text = $"{System.Math.Min(have, need)}/{need}";
                reqReward[n].color = done ? Palette.Good : Palette.Cocoa;
                n++;
            }
            return n;
        }

        void BuildCrosshair(Transform root)
        {
            crossImg = Img(root, "Crosshair", UiArt.Dot(), Color.white, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(9, 9));
            crossRect = crossImg.rectTransform;
            crossLabel = Txt(crossRect, "Zone", titleFont, 26, Palette.Cream, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, -44), new Vector2(500, 40), 3.5f);
            crossLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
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
            var cap = UiArt.KeyCap(size.y);
            var key = Img(parent, name, cap ?? UiArt.Bubble(14, 4, 7, 0), cap != null ? Color.white : Ink, anchor, new Vector2(0, 0.5f), pos, size);
            key.type = Image.Type.Sliced;
            label = Txt(key.transform, "Label", titleFont, 28, Palette.Cocoa, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, size, 0f);
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = new Vector2(0, size.y * 0.17f);   // centred on the raised top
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
            Sprite sp = UiArt.Sheet(size, radius);
            if (name == "Ribbon" && UiArt.Ribbon(size.y) is Sprite folded)
            {
                // the tails stick out past the size asked for, so the text area stays the same
                float tail = size.y * UiArt.RibbonTail;
                sp = folded;
                size.x += tail * 2f;
                pos.x += (pivot.x * 2f - 1f) * tail;
            }
            var img = Img(parent, name, sp, color, anchor, pivot, pos, size);
            img.type = Image.Type.Sliced;
            return img;
        }

        /// The round coral pin that holds a note up.
        void Pin(Transform parent, Vector2 anchor, Vector2 pos) => Icon(parent, "Pin", UiArt.Pin(), anchor, pos, new Vector2(38, 38));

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
