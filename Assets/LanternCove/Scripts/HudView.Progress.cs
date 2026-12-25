using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace LanternCove
{
    /// HUD parts for the goal cards, story reader and tutorial.
    public partial class HudView
    {
        // ---------------------------------------------------------------- the lantern count and the "lantern lit" card
        RectTransform lvlCard;
        CanvasGroup lvlGroup;
        Text lvlTitle, lvlBody;
        float lvlAge = 99f;

        void BuildLevel(Transform root)
        {
            lvlCard = Rect(root, "LevelUp", new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0, 330), new Vector2(860, 310));
            lvlGroup = lvlCard.gameObject.AddComponent<CanvasGroup>();
            lvlGroup.alpha = 0f;
            lvlGroup.blocksRaycasts = false;
            var lp = Bubble(lvlCard, "Panel", Palette.Cream, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 1f), new Vector2(0, 150), new Vector2(760, 150), 36);
            lvlPanel = lp.rectTransform;
            lvlBody = Txt(lp.transform, "Body", font, 24, Palette.Cocoa, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, -12), new Vector2(690, 220), 0f);
            lvlBody.lineSpacing = 1.1f;
            lvlBody.resizeTextForBestFit = true; lvlBody.resizeTextMinSize = 17; lvlBody.resizeTextMaxSize = 25; lvlBody.verticalOverflow = VerticalWrapMode.Truncate;
            var rib = Bubble(lvlCard, "Ribbon", Palette.Lantern, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -14), new Vector2(520, 78), 30);
            lvlTitle = Txt(rib.transform, "Title", titleFont, 42, Palette.Cream, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, 6), new Vector2(500, 64), 4.5f);
            lvlTitle.horizontalOverflow = HorizontalWrapMode.Overflow;
        }

        readonly Queue<(string title, string body)> lvlQueue = new Queue<(string, string)>();
        float lvlHold = 6.4f;
        RectTransform lvlPanel;

        /// A card is up: the other cards make room for it.
        bool CardUp => lvlGroup != null && lvlGroup.alpha > 0.05f;

        void UpdateLevel(bool running, float dt, float t)
        {
            lvlAge += dt;
            if (running && lvlAge > lvlHold + 0.6f && lvlQueue.Count > 0 && toastAge > toastHold) ShowCard(lvlQueue.Dequeue());
            float a = lvlAge < 0.15f ? lvlAge / 0.15f : lvlAge < lvlHold ? 1f : 1f - (lvlAge - lvlHold) / 0.5f;
            lvlGroup.alpha = running ? Mathf.Clamp01(a) : 0f;
            lvlCard.localScale = Vector3.one * Mathf.LerpUnclamped(0.5f, 1f, Elastic(Mathf.Clamp01(lvlAge / 0.7f)));
        }

        void ShowCard((string title, string body) c)
        {
            lvlAge = 0f;
            lvlTitle.text = c.title; lvlBody.text = c.body;
            int lines = c.body.Split('\n').Length + c.body.Length / 75;
            lvlPanel.sizeDelta = new Vector2(760f, 74f + lines * 34f);
            lvlHold = 3f + c.body.Length * 0.035f;       // time to read it
        }


        // ---------------------------------------------------------------- story reader
        CanvasGroup readerGroup;
        RectTransform readerCard;
        Text readerTitle, readerFrom, readerBody, readerFoot;
        string readerShown;

        void BuildReader(Transform root)
        {
            var go = new GameObject("Reader", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            go.transform.SetParent(root, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            var dim = go.GetComponent<Image>();
            dim.color = new Color(0.12f, 0.08f, 0.16f, 0.62f);
            dim.raycastTarget = false;
            readerGroup = go.GetComponent<CanvasGroup>();
            readerGroup.alpha = 0f;
            readerGroup.blocksRaycasts = false;
            readerCard = Bubble(rt, "Paper", new Color(0.99f, 0.95f, 0.85f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -10), new Vector2(1020, 820), 40).rectTransform;
            var rib = Bubble(readerCard, "Ribbon", Palette.WaterDeep, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(560, 80), 30);
            readerTitle = Txt(rib.transform, "Title", titleFont, 40, Palette.Cream, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, 5), new Vector2(900, 60), 4f);
            readerTitle.horizontalOverflow = HorizontalWrapMode.Overflow;
            readerFrom = Txt(readerCard, "From", font, 21, Palette.WithAlpha(Palette.Cocoa, 0.78f), TextAnchor.MiddleCenter, new Vector2(0.5f, 1), new Vector2(0, -74), new Vector2(940, 30), 0f);
            readerFrom.fontStyle = FontStyle.Italic;
            readerBody = Txt(readerCard, "Body", font, 25, Palette.Cocoa, TextAnchor.UpperLeft, new Vector2(0.5f, 1), new Vector2(0, -110), new Vector2(900, 620), 0f);
            readerBody.rectTransform.pivot = new Vector2(0.5f, 1f);
            readerBody.lineSpacing = 1.12f;
            readerBody.resizeTextForBestFit = true;
            readerBody.resizeTextMinSize = 17;
            readerBody.resizeTextMaxSize = 25;
            readerBody.verticalOverflow = VerticalWrapMode.Truncate;
            readerFoot = Txt(readerCard, "Foot", font, 19, Palette.WithAlpha(Palette.Cocoa, 0.78f), TextAnchor.MiddleCenter, new Vector2(0.5f, 0), new Vector2(0, 34), new Vector2(940, 30), 0f);
            go.SetActive(false);
        }

        void UpdateReader(GameLoop loop, float dt)
        {
            bool open = loop.State == RunState.Reading;
            readerGroup.alpha = Mathf.MoveTowards(readerGroup.alpha, open ? 1f : 0f, dt * 5f);
            readerGroup.gameObject.SetActive(readerGroup.alpha > 0.001f);
            if (!readerGroup.gameObject.activeSelf) return;
            var st = Story.I;
            var n = st != null ? st.Reading : null;
            if (n == null) return;
            if (n.id != readerShown) { readerShown = n.id; readerCard.localScale = Vector3.one * 0.94f; }
            readerCard.localScale = Vector3.Lerp(readerCard.localScale, Vector3.one, 1f - Mathf.Exp(-dt * 10f));
            readerTitle.text = n.title;
            readerFrom.text = n.from;
            readerBody.text = n.body;
            readerFoot.text = $"A / D  turn pages   ·   E  close   ·   N  re-read any time        Note {st.ReaderIndex + 1}  ·  {st.FoundCount} of {st.TotalCount} found";
        }

        // ---------------------------------------------------------------- tutorial card
        RectTransform tutRect;
        CanvasGroup tutGroup;
        Text tutTitle, tutText;
        Image tutPanel;
        int tutShownStep = -1;
        float tutPop;

        void BuildTutorial(Transform root)
        {
            tutRect = Rect(root, "Tutorial", new Vector2(1, 1), new Vector2(1, 1), new Vector2(-36, -178), new Vector2(500, 220));
            tutGroup = tutRect.gameObject.AddComponent<CanvasGroup>();
            tutGroup.alpha = 0f;
            tutGroup.blocksRaycasts = false;
            tutPanel = Bubble(tutRect, "Panel", Palette.Cream, new Vector2(1, 1), new Vector2(1, 1), new Vector2(0, -26), new Vector2(500, 190), 30);
            tutText = Txt(tutPanel.transform, "Text", font, 22, Palette.Cocoa, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(32, -42), new Vector2(440, 140), 0f);
            tutText.rectTransform.pivot = new Vector2(0, 1);
            tutText.lineSpacing = 1.08f;
            Txt(tutPanel.transform, "Skip", font, 15, Palette.WithAlpha(Palette.Cocoa, 0.78f), TextAnchor.MiddleRight, new Vector2(1, 0), new Vector2(-24, 22), new Vector2(300, 24), 0f).text = "Backspace: skip tutorial";
            var rib = Bubble(tutRect, "Ribbon", Palette.Raincoat, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -26), new Vector2(350, 52), 20);
            tutTitle = Txt(rib.transform, "Title", titleFont, 26, Palette.Cocoa, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, 4), new Vector2(340, 40), 0f);
        }

        void UpdateTutorial(bool running, float dt, float t)
        {
            var tut = Tutorial.I;
            bool show = running && tut != null && !tut.Done;
            tutGroup.alpha = Mathf.MoveTowards(tutGroup.alpha, show && !CardUp ? 1f : 0f, dt * 5f);
            if (tut == null || tutGroup.alpha <= 0.001f) return;
            if (tut.StepIndex != tutShownStep) { tutShownStep = tut.StepIndex; tutPop = 1f; }
            tutPop = Mathf.MoveTowards(tutPop, 0f, dt * 2f);
            tutTitle.text = $"Tutorial {tut.StepIndex + 1}/{tut.StepCount}  ·  {Tutorial.Titles[tut.StepIndex]}";
            tutText.text = tut.Text;
            float h = Mathf.Max(150f, tutText.preferredHeight + 84f);
            tutPanel.rectTransform.sizeDelta = new Vector2(500, h);
            tutRect.localScale = Vector3.one * (1f + 0.12f * tutPop * tutPop);
            tutRect.localEulerAngles = new Vector3(0, 0, tutPop * Mathf.Sin(t * 30f) * 2f);
        }
    }
}
