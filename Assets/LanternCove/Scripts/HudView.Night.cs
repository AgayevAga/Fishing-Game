using UnityEngine;
using UnityEngine.UI;

namespace LanternCove
{
    /// The Long Night's screens: an objective chip, the choice card, subtitles over the
    /// ending sequence, a fade to black and the chapter card.
    public partial class HudView
    {
        Image nightFade;
        Text nightSub, nightObjective;
        RectTransform nightObjRect, nightChoiceCard, nightEndCard;
        CanvasGroup nightChoiceGroup, nightEndGroup, nightSubGroup;
        Image[] choiceBg;
        Text[] choiceTitle, choiceBody;
        Text endTitle, endName, endLine, endFoot;

        static readonly Color NightInk = new Color(0.1f, 0.07f, 0.14f);

        CanvasGroup hudAll;

        void BuildNight(Transform canvasRoot)
        {
            // Everything else fades out during story sequences. The Long Night draws on its own canvas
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

            // Subtitles: a soft dark band at the bottom with large cream text.
            var subRt = Rect(root, "NightSubtitle", new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 70), new Vector2(1500, 150));
            nightSubGroup = subRt.gameObject.AddComponent<CanvasGroup>();
            var band = subRt.gameObject.AddComponent<Image>();
            band.sprite = UiArt.Bubble(40, 0, 0, 0, false);
            band.type = Image.Type.Sliced;
            band.color = new Color(NightInk.r, NightInk.g, NightInk.b, 0.55f);
            band.raycastTarget = false;
            nightSub = Txt(subRt, "Text", font, 34, Palette.Cream, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, 2), new Vector2(1420, 130), 0f);
            nightSub.lineSpacing = 1.1f;
            nightSubGroup.alpha = 0f;

            // Choice card.
            nightChoiceCard = Rect(root, "NightChoice", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -10), new Vector2(980, 620));
            nightChoiceGroup = nightChoiceCard.gameObject.AddComponent<CanvasGroup>();
            nightChoiceGroup.alpha = 0f;
            Bubble(nightChoiceCard, "Paper", new Color(0.97f, 0.93f, 0.85f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(980, 620), 40);
            var rib = Bubble(nightChoiceCard, "Ribbon", new Color(0.3f, 0.24f, 0.42f), new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -4), new Vector2(480, 84), 32);
            Txt(rib.transform, "Title", titleFont, 44, Palette.Cream, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, 6), new Vector2(480, 64), 4f).text = "The Long Night";
            Txt(nightChoiceCard, "Ask", font, 23, Palette.WithAlpha(Palette.Cocoa, 0.85f), TextAnchor.MiddleCenter, new Vector2(0.5f, 1), new Vector2(0, -82), new Vector2(880, 40), 0f).text =
                "Barnaby is holding your lantern. He hasn't lit it.";
            choiceBg = new Image[3]; choiceTitle = new Text[3]; choiceBody = new Text[3];
            for (int i = 0; i < 3; i++)
            {
                var row = Bubble(nightChoiceCard, "Choice" + i, Color.white, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -180 - i * 128), new Vector2(860, 112), 28);
                choiceBg[i] = row;
                Txt(row.transform, "Num", titleFont, 40, Palette.WithAlpha(Palette.Cocoa, 0.35f), TextAnchor.MiddleCenter, new Vector2(0, 0.5f), new Vector2(48, 4), new Vector2(60, 60), 0f).text = (i + 1).ToString();
                choiceTitle[i] = Txt(row.transform, "Title", titleFont, 32, Palette.Cocoa, TextAnchor.MiddleLeft, new Vector2(0, 0.5f), new Vector2(96, 20), new Vector2(740, 40), 0f);
                choiceTitle[i].rectTransform.pivot = new Vector2(0, 0.5f);
                choiceTitle[i].text = LongNight.ChoiceTitles[i];
                choiceBody[i] = Txt(row.transform, "Body", font, 20, Palette.WithAlpha(Palette.Cocoa, 0.85f), TextAnchor.MiddleLeft, new Vector2(0, 0.5f), new Vector2(96, -20), new Vector2(740, 34), 0f);
                choiceBody[i].rectTransform.pivot = new Vector2(0, 0.5f);
                choiceBody[i].text = LongNight.ChoiceBodies[i];
            }
            Txt(nightChoiceCard, "Foot", font, 18, Palette.WithAlpha(Palette.Cocoa, 0.78f), TextAnchor.MiddleCenter, new Vector2(0.5f, 0), new Vector2(0, 30), new Vector2(880, 28), 0f).text =
                "W / S or 1-3 to choose   ·   E or Enter to decide   ·   Esc: not yet";

            // Chapter card (over black).
            nightEndCard = Rect(root, "NightEnd", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1200, 520));
            nightEndGroup = nightEndCard.gameObject.AddComponent<CanvasGroup>();
            nightEndGroup.alpha = 0f;
            endTitle = Txt(nightEndCard, "Island", font, 26, Palette.WithAlpha(Palette.Cream, 0.7f), TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, 170), new Vector2(1100, 40), 0f);
            endTitle.text = "LANTERN COVE   ·   ISLAND ONE";
            endName = Txt(nightEndCard, "Name", titleFont, 92, Palette.Lantern, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, 80), new Vector2(1200, 120), 6f);
            endLine = Txt(nightEndCard, "Line", font, 30, Palette.Cream, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, -30), new Vector2(1100, 90), 0f);
            endFoot = Txt(nightEndCard, "Foot", font, 22, Palette.WithAlpha(Palette.Cream, 0.65f), TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, -150), new Vector2(1100, 80), 0f);
        }

        void UpdateNight(GameLoop loop, float dt, float t)
        {
            var ln = LongNight.I;
            if (ln == null) return;
            bool running = loop.State == RunState.Running;
            string obj = ln.Objective;
            nightObjRect.gameObject.SetActive(running && obj.Length > 0);
            if (obj.Length > 0)
            {
                nightObjective.text = obj;
                nightObjRect.localScale = Vector3.one * (1f + 0.02f * Mathf.Sin(t * 2f));
            }

            nightFade.color = new Color(NightInk.r, NightInk.g, NightInk.b, ln.Fade);
            bool story = loop.State == RunState.Cutscene;
            hudAll.alpha = Mathf.MoveTowards(hudAll.alpha, story ? 0f : 1f, dt * 3f);

            bool sub = ln.State == LongNight.Phase.Playing && ln.Subtitle.Length > 0;
            nightSubGroup.alpha = Mathf.MoveTowards(nightSubGroup.alpha, sub ? 1f : 0f, dt * 3f);
            if (sub) nightSub.text = ln.Subtitle;

            bool choosing = ln.State == LongNight.Phase.Choosing;
            nightChoiceGroup.alpha = Mathf.MoveTowards(nightChoiceGroup.alpha, choosing ? 1f : 0f, dt * 4f);
            nightChoiceCard.gameObject.SetActive(nightChoiceGroup.alpha > 0.001f);
            if (choosing)
            {
                for (int i = 0; i < 3; i++)
                {
                    bool sel = i == ln.Choice;
                    choiceBg[i].color = sel ? Color.Lerp(Palette.Lantern, Color.white, 0.3f + 0.08f * Mathf.Sin(t * 4f)) : new Color(1f, 0.98f, 0.95f);
                    choiceBg[i].rectTransform.localScale = Vector3.one * (sel ? 1.03f : 1f);
                }
            }

            bool card = ln.State == LongNight.Phase.Card;
            nightEndGroup.alpha = Mathf.MoveTowards(nightEndGroup.alpha, card ? 1f : 0f, dt * (card ? 0.6f : 3f));
            nightEndCard.gameObject.SetActive(nightEndGroup.alpha > 0.001f);
            if (card)
            {
                endName.text = LongNight.EndingName(ln.Chosen);
                endLine.text = LongNight.EndingCard(ln.Chosen);
                endFoot.text = "Ending " + (int)ln.Chosen + " of 3.   The next island is coming.\nPress E to wake up. A year has passed.";
            }
        }
    }
}
