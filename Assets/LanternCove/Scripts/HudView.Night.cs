using UnityEngine;
using UnityEngine.UI;

namespace LanternCove
{
    /// The story screens (Cutscene.cs): the choice card, subtitles, a fade to black (orange
    /// and flickering in the fire dream) and a title card.
    public partial class HudView
    {
        Image nightFade;
        Text nightSub, nightObjective;
        RectTransform nightObjRect, nightChoiceCard, nightEndCard;
        CanvasGroup nightChoiceGroup, nightEndGroup, nightSubGroup;
        Image[] choiceBg;
        Text[] choiceTitle, choiceBody;
        Text endTitle, endName, endLine, endFoot, askTitle, askLine;

        static readonly Color NightInk = new Color(0.1f, 0.07f, 0.14f);

        CanvasGroup hudAll;
        RectTransform barTop, barBottom, lidTop, lidBottom;

        /// The upper eyelid: solid above a lens-shaped curve, soft at the edge.
        static Sprite LidSprite()
        {
            const int w = 128, h = 128;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float u = x / (w - 1f) * 2f - 1f, v = y / (h - 1f);
                    float edge = 0.42f * (1f - u * u);
                    float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(edge - 0.02f, edge + 0.14f, v));
                    px[y * w + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            tex.SetPixels32(px); tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 1f));
        }

        void BuildNight(Transform canvasRoot)
        {
            // Everything else fades out during story sequences. The story draws on its own canvas
            // above the HUD, so that fade never touches it.
            hudAll = canvasRoot.gameObject.GetComponent<CanvasGroup>();
            if (hudAll == null) hudAll = canvasRoot.gameObject.AddComponent<CanvasGroup>();
            var mainCanvas = canvasRoot.GetComponent<Canvas>();
            var nightGo = new GameObject("Night Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            nightGo.transform.SetParent(transform, false);
            var nc = nightGo.GetComponent<Canvas>();
            nc.renderMode = RenderMode.ScreenSpaceOverlay;
            nc.sortingOrder = (mainCanvas != null ? mainCanvas.sortingOrder : 0) + 10;
            var ns = nightGo.GetComponent<CanvasScaler>();
            ns.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            ns.referenceResolution = new Vector2(1920, 1080);
            ns.matchWidthOrHeight = 0.5f;
            var layer = (RectTransform)nightGo.transform;
            Transform root = layer;
            // Objective chip under the clock area, top centre.
            nightObjRect = Rect(root, "NightObjective", new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -190), new Vector2(760, 56));
            var chip = Bubble(nightObjRect, "Chip", new Color(0.24f, 0.2f, 0.34f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760, 56), 22);
            nightObjective = Txt(chip.transform, "Text", font, 22, Palette.Cream, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, 4), new Vector2(740, 40), 0f);
            nightObjRect.gameObject.SetActive(false);

            // Full-screen fade.
            var fadeRt = Rect(root, "NightFade", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            fadeRt.anchorMin = Vector2.zero; fadeRt.anchorMax = Vector2.one; fadeRt.offsetMin = Vector2.zero; fadeRt.offsetMax = Vector2.zero;
            nightFade = fadeRt.gameObject.AddComponent<Image>();
            nightFade.color = new Color(NightInk.r, NightInk.g, NightInk.b, 0f);
            nightFade.raycastTarget = false;

            // Letterbox bars: the screen goes wide like a film while a story moment plays.
            barTop = Rect(root, "BarTop", new Vector2(0.5f, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(0, 0));
            barTop.anchorMin = new Vector2(0, 1); barTop.anchorMax = new Vector2(1, 1);
            barBottom = Rect(root, "BarBottom", new Vector2(0.5f, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(0, 0));
            barBottom.anchorMin = new Vector2(0, 0); barBottom.anchorMax = new Vector2(1, 0);
            foreach (var b in new[] { barTop, barBottom }) { var im = b.gameObject.AddComponent<Image>(); im.color = Color.black; im.raycastTarget = false; }

            // Eyelids: they close from above and below, with a soft curved edge.
            lidTop = Img(root, "LidTop", LidSprite(), Color.black, new Vector2(0.5f, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(2600, 0)).rectTransform;
            lidBottom = Img(root, "LidBottom", LidSprite(), Color.black, new Vector2(0.5f, 0), new Vector2(0.5f, 1), Vector2.zero, new Vector2(2600, 0)).rectTransform;
            lidBottom.localScale = new Vector3(1f, -1f, 1f);

            // Subtitles: film style, on the bottom bar. The speaker's name small and gold above the line.
            var subRt = Rect(root, "NightSubtitle", new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 24), new Vector2(1500, 150));
            nightSubGroup = subRt.gameObject.AddComponent<CanvasGroup>();
            nightSub = Txt(subRt, "Text", font, 33, new Color(1f, 0.97f, 0.9f), TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, 0), new Vector2(1440, 140), 0f);
            nightSub.lineSpacing = 1f;
            var sh = nightSub.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(0f, 0f, 0f, 0.85f); sh.effectDistance = new Vector2(2f, -2f);
            nightSubGroup.alpha = 0f;

            // Choice card.
            nightChoiceCard = Rect(root, "NightChoice", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -10), new Vector2(980, 620));
            nightChoiceGroup = nightChoiceCard.gameObject.AddComponent<CanvasGroup>();
            nightChoiceGroup.alpha = 0f;
            Bubble(nightChoiceCard, "Paper", new Color(0.97f, 0.93f, 0.85f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(980, 620), 40);
            var rib = Bubble(nightChoiceCard, "Ribbon", new Color(0.3f, 0.24f, 0.42f), new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -4), new Vector2(480, 84), 32);
            Txt(rib.transform, "Title", titleFont, 44, Palette.Cream, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, 6), new Vector2(480, 64), 4f).text = "";
            askTitle = rib.transform.Find("Title").GetComponent<Text>();
            askLine = Txt(nightChoiceCard, "Ask", font, 23, Palette.WithAlpha(Palette.Cocoa, 0.85f), TextAnchor.MiddleCenter, new Vector2(0.5f, 1), new Vector2(0, -82), new Vector2(880, 40), 0f);
            choiceBg = new Image[3]; choiceTitle = new Text[3]; choiceBody = new Text[3];
            for (int i = 0; i < 3; i++)
            {
                var row = Bubble(nightChoiceCard, "Choice" + i, Color.white, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -180 - i * 128), new Vector2(860, 112), 28);
                choiceBg[i] = row;
                Txt(row.transform, "Num", titleFont, 40, Palette.WithAlpha(Palette.Cocoa, 0.35f), TextAnchor.MiddleCenter, new Vector2(0, 0.5f), new Vector2(48, 4), new Vector2(60, 60), 0f).text = (i + 1).ToString();
                choiceTitle[i] = Txt(row.transform, "Title", titleFont, 32, Palette.Cocoa, TextAnchor.MiddleLeft, new Vector2(0, 0.5f), new Vector2(96, 20), new Vector2(740, 40), 0f);
                choiceTitle[i].rectTransform.pivot = new Vector2(0, 0.5f);
                                choiceBody[i] = Txt(row.transform, "Body", font, 20, Palette.WithAlpha(Palette.Cocoa, 0.85f), TextAnchor.MiddleLeft, new Vector2(0, 0.5f), new Vector2(96, -20), new Vector2(740, 34), 0f);
                choiceBody[i].rectTransform.pivot = new Vector2(0, 0.5f);
                            }
            Txt(nightChoiceCard, "Foot", font, 18, Palette.WithAlpha(Palette.Cocoa, 0.78f), TextAnchor.MiddleCenter, new Vector2(0.5f, 0), new Vector2(0, 30), new Vector2(880, 28), 0f).text =
                "W / S or the number keys to choose   ·   E or Enter to decide";

            // Chapter card (over black).
            nightEndCard = Rect(root, "NightEnd", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1200, 520));
            nightEndGroup = nightEndCard.gameObject.AddComponent<CanvasGroup>();
            nightEndGroup.alpha = 0f;
            endTitle = Txt(nightEndCard, "Island", font, 26, Palette.WithAlpha(Palette.Cream, 0.7f), TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, 170), new Vector2(1100, 40), 0f);
            endName = Txt(nightEndCard, "Name", titleFont, 92, Palette.Lantern, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, 80), new Vector2(1200, 120), 6f);
            endLine = Txt(nightEndCard, "Line", font, 30, Palette.Cream, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, -30), new Vector2(1100, 90), 0f);
            BuildMapView(layer);
            endFoot = Txt(nightEndCard, "Foot", font, 22, Palette.WithAlpha(Palette.Cream, 0.65f), TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, -150), new Vector2(1100, 80), 0f);
        }

        float barH;
        Text skipHint;

        void UpdateNight(GameLoop loop, float dt, float t)
        {
            nightObjRect.gameObject.SetActive(false);
            var cs = Cutscene.I;
            if (cs == null) return;

            // The fade: night ink, or the fire of the dream flickering through it.
            float flick = 0.75f + 0.25f * Mathf.PerlinNoise(t * 3.1f, 0.3f);
            var ember = new Color(0.62f, 0.18f, 0.06f);
            var c = Color.Lerp(cs.FadeTint, ember, cs.Fire * flick);
            nightFade.color = new Color(c.r, c.g, c.b, cs.Fade);
            bool story = loop.State == RunState.Cutscene;
            hudAll.alpha = Mathf.MoveTowards(hudAll.alpha, story ? 0f : 1f, dt * 3f);

            float screenH = ((RectTransform)nightFade.transform.parent).rect.height;
            float bars = cs.Blocking ? 1f : 0f;
            barH = Mathf.MoveTowards(barH, bars * 150f, dt * 300f);
            barTop.sizeDelta = new Vector2(0, barH); barBottom.sizeDelta = new Vector2(0, barH);
            float lid = Mathf.SmoothStep(0f, 1f, cs.Lids);
            float wide = ((RectTransform)nightFade.transform.parent).rect.width * 1.3f + 100f;
            lidTop.sizeDelta = new Vector2(wide, lid * screenH * 1.05f);
            lidBottom.sizeDelta = new Vector2(wide, lid * screenH * 1.05f);

            if (skipHint == null) { skipHint = Txt(nightFade.transform.parent, "SkipHint", font, 20, Palette.WithAlpha(Palette.Cream, 0f), TextAnchor.LowerRight, new Vector2(1f, 0f), Vector2.zero, new Vector2(420f, 30f), 0f); skipHint.rectTransform.pivot = new Vector2(1f, 0f); skipHint.rectTransform.anchoredPosition = new Vector2(-40f, 20f); }
            float hint = cs.State == Cutscene.Phase.Playing && !cs.Skipping ? cs.SkipHeld > 0.12f ? 1f : cs.Age > 1f && cs.Age < 6f ? 0.6f : 0f : 0f;
            skipHint.color = Palette.WithAlpha(Palette.Cream, Mathf.MoveTowards(skipHint.color.a, hint, dt * 3f));
            skipHint.text = cs.SkipHeld > 0.12f ? "Skipping" + new string('.', 1 + (int)(cs.SkipHeld * 3f)) : "Hold E to skip";
            if (cs.Skipping) nightFade.color = Color.black;

            bool sub = cs.State == Cutscene.Phase.Playing && cs.Subtitle.Length > 0;
            nightSubGroup.alpha = Mathf.MoveTowards(nightSubGroup.alpha, sub ? 1f : 0f, dt * 4f);
            if (sub) nightSub.text = cs.Speaker.Length > 0 ? $"<size=24><color=#F2C46B>{cs.Speaker.ToUpper()}</color></size>\n{cs.Subtitle}" : $"<i>{cs.Subtitle}</i>";

            bool choosing = cs.State == Cutscene.Phase.Choosing;
            nightChoiceGroup.alpha = Mathf.MoveTowards(nightChoiceGroup.alpha, choosing ? 1f : 0f, dt * 4f);
            nightChoiceCard.gameObject.SetActive(nightChoiceGroup.alpha > 0.001f);
            if (choosing)
            {
                askTitle.text = cs.AskTitle; askLine.text = cs.AskLine;
                float h = 250f + cs.ChoiceTitles.Length * 128f;
                nightChoiceCard.sizeDelta = new Vector2(980, h);
                ((RectTransform)nightChoiceCard.Find("Paper")).sizeDelta = new Vector2(980, h);
                for (int i = 0; i < 3; i++)
                {
                    bool has = i < cs.ChoiceTitles.Length;
                    choiceBg[i].gameObject.SetActive(has);
                    if (!has) continue;
                    choiceTitle[i].text = cs.ChoiceTitles[i];
                    choiceBody[i].text = i < cs.ChoiceBodies.Length ? cs.ChoiceBodies[i] : "";
                    bool sel = i == cs.Choice;
                    choiceBg[i].color = sel ? Color.Lerp(Palette.Lantern, Color.white, 0.3f + 0.08f * Mathf.Sin(t * 4f)) : new Color(1f, 0.98f, 0.95f);
                    choiceBg[i].rectTransform.localScale = Vector3.one * (sel ? 1.03f : 1f);
                }
            }

            bool card = cs.State == Cutscene.Phase.Card;
            nightEndGroup.alpha = Mathf.MoveTowards(nightEndGroup.alpha, card ? 1f : 0f, dt * (card ? 0.6f : 3f));
            nightEndCard.gameObject.SetActive(nightEndGroup.alpha > 0.001f);
            if (card)
            {
                endTitle.text = cs.CardTop;
                endName.text = cs.CardName;
                endLine.text = cs.CardLine;
                endFoot.text = cs.CardFoot;
            }
        }
    }
}
