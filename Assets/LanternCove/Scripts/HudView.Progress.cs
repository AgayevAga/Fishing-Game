using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace LanternCove
{
    /// HUD parts for the Reel Ring, angler level, Tackle Tree, story reader and tutorial.
    public partial class HudView
    {
        static readonly Color CatchGreen = new Color(0.36f, 0.78f, 0.3f);

        // ---------------------------------------------------------------- Reel Ring
        GameObject ringRoot;
        RectTransform ringRect, markerPivot, ringFish, ringFeedback;
        Image ringCatch, ringPerfect, ringCatch2, ringPerfect2, ringProgress, ringFishImg, ringTrack;
        readonly List<Image> ringDangers = new List<Image>();
        Image[] knots;
        Text ringFeedbackText, ringName;
        float ringPop;

        void BuildRing(Transform root)
        {
            ringRoot = Rect(root, "ReelRing", new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), new Vector2(0, 440), new Vector2(320, 320)).gameObject;
            ringRect = (RectTransform)ringRoot.transform;
            ringTrack = Img(ringRect, "Track", UiArt.RingTrack(), TrackTint, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(320, 320));
            for (int i = 0; i < 2; i++)
            {
                var d = Arc("Danger" + i, Palette.Danger);
                ringDangers.Add(d);
            }
            ringCatch = Arc("Catch", CatchGreen);
            ringPerfect = Arc("Perfect", Palette.Lantern);
            ringCatch2 = Arc("Catch2", CatchGreen);
            ringPerfect2 = Arc("Perfect2", Palette.Lantern);
            // Centre: a disc that fills up (blue) as the fish comes in, with the fish on top.
            Img(ringRect, "Disc", UiArt.Disc(), Palette.Cream, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(170, 170));
            ringProgress = Img(ringRect, "Progress", UiArt.Dot(), Palette.WaterShallow, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(140, 140));
            ringProgress.type = Image.Type.Filled;
            ringProgress.fillMethod = Image.FillMethod.Vertical;
            ringProgress.fillOrigin = 0;
            ringFish = Icon(ringRect, "Fish", UiArt.Fish(), new Vector2(0.5f, 0.5f), new Vector2(0, 4), new Vector2(110, 110));
            ringFishImg = ringFish.GetComponent<Image>();
            // Marker: a pivot at the centre turned to the ring angle, with the needle at the radius.
            markerPivot = Rect(ringRect, "MarkerPivot", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(10, 10));
            Bubble(markerPivot, "Needle", Palette.Cream, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 133), new Vector2(26, 66), 12);
            // Line strain knots and the fish's name under the ring.
            var ribbon = Bubble(ringRect, "Ribbon", Palette.Roof, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0, -10), new Vector2(300, 52), 20);
            ringName = Txt(ribbon.transform, "Name", titleFont, 26, Palette.Cream, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, 4), new Vector2(420, 40), 3f);
            ringName.horizontalOverflow = HorizontalWrapMode.Overflow;
            var knotRow = Bubble(ringRect, "Knots", Palette.Cream, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0, -64), new Vector2(260, 48), 20);
            Txt(knotRow.transform, "Label", titleFont, 22, Palette.Cocoa, TextAnchor.MiddleLeft, new Vector2(0, 0.5f), new Vector2(18, 3), new Vector2(80, 30), 0f).text = "Line";
            knots = new Image[5];
            for (int i = 0; i < knots.Length; i++)
                knots[i] = Img(knotRow.transform, "Knot" + i, UiArt.Dot(), Palette.Good, new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(100 + i * 32, 2), new Vector2(26, 26));
            ringFeedbackText = Txt(ringRect, "Feedback", titleFont, 52, Palette.Cream, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0, 34), new Vector2(400, 70), 4.5f);
            ringFeedback = ringFeedbackText.rectTransform;
            ringRoot.SetActive(false);
        }

        Image Arc(string name, Color c)
        {
            var img = Img(ringRect, name, UiArt.RingBand(), c, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(320, 320));
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Radial360;
            img.fillOrigin = (int)Image.Origin360.Top;
            img.fillClockwise = true;
            return img;
        }

        static void SetArc(Image img, float centre, float width)
        {
            img.fillAmount = Mathf.Clamp01(width / 360f);
            img.rectTransform.localEulerAngles = new Vector3(0, 0, -(centre - width * 0.5f));
        }

        void UpdateRing(FishingController fc, bool show, float dt, float t)
        {
            ringRoot.SetActive(show);
            if (!show) return;
            SetArc(ringCatch, fc.CatchCenter, fc.CatchWidth);
            SetArc(ringPerfect, fc.CatchCenter, fc.PerfectWidth);
            bool twin = fc.CatchCenter2 >= 0f;
            ringCatch2.gameObject.SetActive(twin);
            ringPerfect2.gameObject.SetActive(twin);
            if (twin) { SetArc(ringCatch2, fc.CatchCenter2, fc.CatchWidth); SetArc(ringPerfect2, fc.CatchCenter2, fc.PerfectWidth); }
            // Deep-glow fish darken the whole ring; their zone only shows in the flash.
            bool dark = fc.Style == FightStyle.Lure;
            ringTrack.color = dark ? Color.Lerp(new Color(0.25f, 0.2f, 0.32f), TrackTint, fc.ZoneVisible * 0.6f) : TrackTint;
            for (int i = 0; i < ringDangers.Count; i++)
            {
                bool on = i < fc.Dangers.Count;
                ringDangers[i].gameObject.SetActive(on);
                if (on) SetArc(ringDangers[i], fc.Dangers[i].x, fc.Dangers[i].y);
            }
            markerPivot.localEulerAngles = new Vector3(0, 0, -fc.RingAngle);
            float glow = fc.LastTugAge < 0.3f ? 1f - fc.LastTugAge / 0.3f : 0f;
            var cc = Color.Lerp(CatchGreen, Color.white, fc.LastTug >= FishingController.Tug.Good ? glow * 0.6f : 0f);
            float vis = Mathf.Max(fc.ZoneVisible, glow);
            ringCatch.color = Palette.WithAlpha(cc, vis);
            ringPerfect.color = Palette.WithAlpha(Palette.Lantern, vis);
            ringCatch2.color = ringCatch.color;
            ringPerfect2.color = ringPerfect.color;
            ringProgress.fillAmount = fc.Progress;
            if (fc.Hooked != null)
            {
                ringFishImg.color = fc.HookedGolden ? Color.Lerp(fc.Hooked.color, Palette.Lantern, 0.6f + 0.2f * Mathf.Sin(t * 6f)) : fc.Hooked.color;
                string tier = CatchInfo.TierName(fc.HookTier);
                string style = FishTable.StyleName(fc.Style);
                string head = fc.HookedLegend != null ? $"LEGEND · {fc.HookedLegend.name}"
                    : fc.Hooked == Thrills.Chest ? "Something heavy..."
                    : fc.HookedGolden ? (tier.Length > 0 ? $"{tier.TrimEnd('!')} GOLDEN fish!" : "GOLDEN fish!")
                    : tier.Length > 0 ? $"{tier.TrimEnd('!')} fish!" : "Fish on!";
                ringName.text = fc.Hooked == FishTable.Bottle ? "Something glassy..." : style.Length > 0 ? $"{head}  ·  {style}" : head;
                ((RectTransform)ringName.transform.parent).sizeDelta = new Vector2(Mathf.Max(300f, ringName.preferredWidth + 60f), 52f);
            }
            ringFish.localScale = new Vector3(fc.RingDir < 0 ? -1f : 1f, 1f, 1f) * (1f + 0.15f * glow);
            ringFish.localEulerAngles = new Vector3(0, 0, Mathf.Sin(t * 16f) * 10f);
            for (int i = 0; i < knots.Length; i++)
            {
                bool on = i < fc.StrainMax;
                knots[i].gameObject.SetActive(on);
                bool used = i < fc.Strain;
                knots[i].color = used ? Palette.Danger : Palette.Good;
                knots[i].rectTransform.localScale = Vector3.one * (used && fc.LastTugAge < 0.4f && i == fc.Strain - 1 ? 1.5f : 1f);
            }
            ((RectTransform)knots[0].transform.parent).sizeDelta = new Vector2(120 + fc.StrainMax * 32, 48);

            // Feedback word: pops on each tug, then floats up and fades.
            if (fc.LastTugAge < 0.02f) ringPop = 1f;
            ringPop = Mathf.MoveTowards(ringPop, 0f, dt * 1.6f);
            switch (fc.LastTug)
            {
                case FishingController.Tug.Perfect: ringFeedbackText.text = "Perfect!"; ringFeedbackText.color = Palette.Lantern; break;
                case FishingController.Tug.Good: ringFeedbackText.text = "Good!"; ringFeedbackText.color = Palette.Good; break;
                case FishingController.Tug.Danger: ringFeedbackText.text = "Thrash! -2"; ringFeedbackText.color = Palette.Danger; break;
                default: ringFeedbackText.text = "Miss!"; ringFeedbackText.color = Palette.Danger; break;
            }
            ringFeedbackText.gameObject.SetActive(fc.LastTugAge < 1f);
            ringFeedback.anchoredPosition = new Vector2(0, 34 + (1f - ringPop) * 30f);
            ringFeedback.localScale = Vector3.one * (1f + 0.4f * ringPop * ringPop);
            var cg = ringFeedbackText.color; cg.a = Mathf.Clamp01(1f - fc.LastTugAge); ringFeedbackText.color = cg;
            ringRect.localScale = Vector3.one * (1f + 0.04f * glow);
            ringRect.anchoredPosition = new Vector2(fc.LastTug <= FishingController.Tug.Miss && fc.LastTugAge < 0.25f ? Random.Range(-5f, 5f) : 0f, 440);
        }

        // ---------------------------------------------------------------- level badge, XP and level-up card
        RectTransform levelRect, xpFloat;
        Text levelNum, levelLabel, xpText, xpFloatText;
        RectTransform xpFill;
        float xpFloatAge = 99f, levelPunch;
        int xpFloatAmount;

        RectTransform lvlCard;
        CanvasGroup lvlGroup;
        Text lvlTitle, lvlBody;
        readonly Queue<int> lvlQueue = new Queue<int>();
        float lvlAge = 99f;

        void BuildLevel(Transform root)
        {
            levelRect = Rect(root, "Level", new Vector2(0, 0), new Vector2(0, 0), new Vector2(36 + 250 + 22, 32), new Vector2(330, 92));
            var panel = Bubble(levelRect, "Panel", Palette.Cream, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(40, 0), new Vector2(290, 84), 30);
            levelLabel = Txt(panel.transform, "Label", titleFont, 26, Palette.Cocoa, TextAnchor.MiddleLeft, new Vector2(0, 0.5f), new Vector2(54, 16), new Vector2(220, 34), 0f);
            levelLabel.rectTransform.pivot = new Vector2(0, 0.5f);
            var track = TrackBar(panel.transform, "Xp", new Vector2(0, 0.5f), new Vector2(54, -16), new Vector2(214, 22), Palette.Lantern, out xpFill, out _);
            xpText = Txt(track.transform, "Text", font, 14, Palette.Cocoa, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, 1), new Vector2(214, 22), 0f);
            var badge = Img(levelRect, "Badge", UiArt.Burst(), Color.white, new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(44, 2), new Vector2(96, 96));
            levelNum = Txt(badge.transform, "Num", titleFont, 44, Palette.Cocoa, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, 4), new Vector2(90, 60), 0f);
            xpFloatText = Txt(levelRect, "XpFloat", titleFont, 30, Palette.Lantern, TextAnchor.MiddleLeft, new Vector2(0, 1), new Vector2(150, 20), new Vector2(200, 40), 3.5f);
            xpFloat = xpFloatText.rectTransform;
            xpFloatText.horizontalOverflow = HorizontalWrapMode.Overflow;

            lvlCard = Rect(root, "LevelUp", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 150), new Vector2(820, 260));
            lvlGroup = lvlCard.gameObject.AddComponent<CanvasGroup>();
            lvlGroup.alpha = 0f;
            lvlGroup.blocksRaycasts = false;
            var lp = Bubble(lvlCard, "Panel", Palette.Cream, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -16), new Vector2(780, 220), 36);
            lvlBody = Txt(lp.transform, "Body", font, 24, Palette.Cocoa, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, -12), new Vector2(720, 170), 0f);
            lvlBody.lineSpacing = 1.1f;
            var rib = Bubble(lvlCard, "Ribbon", Palette.Lantern, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -14), new Vector2(360, 78), 30);
            lvlTitle = Txt(rib.transform, "Title", titleFont, 50, Palette.Cream, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, 6), new Vector2(500, 64), 4.5f);
            lvlTitle.horizontalOverflow = HorizontalWrapMode.Overflow;
        }

        void OnLevelUp(int level)
        {
            lvlQueue.Enqueue(level);
            levelPunch = 1f;
        }

        void OnXp(int amount)
        {
            xpFloatAmount = xpFloatAge < 1.2f ? xpFloatAmount + amount : amount;
            xpFloatAge = 0f;
        }

        void UpdateLevel(bool running, float dt, float t)
        {
            var p = Progression.I;
            levelRect.gameObject.SetActive(p != null && (running || GameLoop.I.State == RunState.Journal || GameLoop.I.State == RunState.Tree));
            if (p == null) return;
            levelNum.text = p.Level.ToString();
            levelLabel.text = p.Level >= Progression.MaxLevel ? "Level " + p.Level + "  (max)" : "Level " + p.Level;
            SetFill(xpFill, p.Level >= Progression.MaxLevel ? 1f : p.Xp / (float)Mathf.Max(1, p.XpToNext));
            xpText.text = p.Level >= Progression.MaxLevel ? "island mastered" : $"{p.Xp} / {p.XpToNext} xp";
            levelPunch = Mathf.MoveTowards(levelPunch, 0f, dt * 1.5f);
            levelNum.transform.parent.localScale = Vector3.one * (1f + 0.4f * (1f - Elastic(1f - levelPunch)));
            levelNum.transform.parent.localEulerAngles = Vector3.zero;

            xpFloatAge += dt;
            xpFloatText.gameObject.SetActive(xpFloatAge < 1.4f && running);
            xpFloatText.text = $"+{xpFloatAmount} xp";
            xpFloat.anchoredPosition = new Vector2(150, 20 + xpFloatAge * 30f);
            var c = xpFloatText.color; c.a = Mathf.Clamp01(1.4f - xpFloatAge); xpFloatText.color = c;

            // Level-up card waits for the catch toast to clear.
            // ...and never covers a bite or a fight: it waits, and a showing card steps aside.
            var fs = FishingController.I != null ? FishingController.I.State : FishState.Idle;
            bool busy = fs == FishState.Bite || fs == FishState.Reeling;
            if (!busy && lvlAge > 6f && lvlQueue.Count > 0 && toastAge > 2.8f) ShowLevelCard(lvlQueue.Dequeue());
            if (busy && lvlAge < 5.4f) lvlAge = 5.4f;
            lvlAge += dt;
            float a = lvlAge < 0.15f ? lvlAge / 0.15f : lvlAge < 5.4f ? 1f : 1f - (lvlAge - 5.4f) / 0.5f;
            lvlGroup.alpha = running ? Mathf.Clamp01(a) : 0f;
            lvlCard.localScale = Vector3.one * Mathf.LerpUnclamped(0.5f, 1f, Elastic(Mathf.Clamp01(lvlAge / 0.7f)));
        }

        void ShowLevelCard(int level)
        {
            lvlAge = 0f;
            lvlTitle.text = $"Level {level}!";
            var lines = new List<string>();
            for (int i = 1; i <= 7; i++)
            {
                var z = (WaterZone)i;
                if (Progression.ZoneLevel(z) == level) lines.Add($"<b>New water:</b> {Island.ZoneName(z)}");
            }
            var ups = Progression.UnlockedAt(level);
            if (ups.Count > 0)
            {
                var names = new List<string>();
                foreach (var u in ups) names.Add(u.name);
                lines.Add($"<b>Tackle Tree:</b> {string.Join(", ", names)}");
            }
            foreach (var h in Story.HintsFor(level)) lines.Add($"<i>{h}</i>");
            if (level >= Progression.MaxLevel) lines.Add("<i>You are the best fisher on the island.</i>");
            lvlBody.text = string.Join("\n", lines);
            AudioHub.Play(AudioHub.Fanfare, 0.8f, 1.1f);
        }

        // ---------------------------------------------------------------- Tackle Tree
        CanvasGroup treeGroup;
        RectTransform treeCard;
        Text treeHeader, infoName, infoDesc, infoStatus, infoCost;
        RectTransform[,] nodeRects;
        Image[,] nodeBg;
        Text[,] nodeName, nodeSub;
        Image[,] nodeCoin;
        Image[] branchHead;
        int selCol, selRow;
        string buyMsg = "";
        float buyMsgAge = 99f;
        Color buyMsgColor;
        float[,] nodePop;

        const int TreeRows = 4, TreeCols = 6;
        // One rich, curated colour per branch (bag, rod, line, reel, bait).
        static readonly Color[] BranchCol =
        {
            new Color(0.95f, 0.55f, 0.40f), new Color(0.93f, 0.70f, 0.27f), new Color(0.40f, 0.76f, 0.58f),
            new Color(0.38f, 0.62f, 0.90f), new Color(0.71f, 0.52f, 0.86f), new Color(0.86f, 0.47f, 0.62f),
        };

        void BuildTree(Transform root)
        {
            var go = new GameObject("TackleTree", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            go.transform.SetParent(root, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            var dim = go.GetComponent<Image>();
            dim.color = Palette.WithAlpha(Palette.Shadow, 0.45f);
            dim.raycastTarget = false;
            treeGroup = go.GetComponent<CanvasGroup>();
            treeGroup.alpha = 0f;
            treeGroup.blocksRaycasts = false;

            treeCard = Bubble(rt, "Card", Palette.Cream, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -16), new Vector2(1600, 930), 44).rectTransform;
            var ribbon = Bubble(treeCard, "Ribbon", Palette.Roof, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(440, 86), 33);
            Txt(ribbon.transform, "Title", titleFont, 52, Palette.Cream, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, 6), new Vector2(440, 70), 4.5f).text = "Tackle Tree";
            treeHeader = Txt(treeCard, "Header", font, 22, Palette.WithAlpha(Palette.Cocoa, 0.85f), TextAnchor.MiddleCenter, new Vector2(0.5f, 1), new Vector2(0, -72), new Vector2(1500, 34), 0f);

            float[] xs = { -650f, -390f, -130f, 130f, 390f, 650f };
            const float headY = 252f, nodeW = 238f, nodeH = 96f;
            float[] ys = { 132f, 22f, -88f, -198f };
            // Root and the bar that feeds the five branches.
            Img(treeCard, "Bar", UiArt.Track(6, 0), Palette.WithAlpha(Palette.Cocoa, 0.35f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 322), new Vector2(1310, 10)).type = Image.Type.Sliced;
            var rootNode = Bubble(treeCard, "Root", Palette.Lantern, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 338), new Vector2(300, 52), 24);
            Txt(rootNode.transform, "Text", titleFont, 28, Palette.Cocoa, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, 4), new Vector2(300, 40), 0f).text = "Angler's Kit";

            nodeRects = new RectTransform[TreeCols, TreeRows]; nodeBg = new Image[TreeCols, TreeRows];
            nodeName = new Text[TreeCols, TreeRows]; nodeSub = new Text[TreeCols, TreeRows]; nodeCoin = new Image[TreeCols, TreeRows];
            nodePop = new float[TreeCols, TreeRows];
            branchHead = new Image[TreeCols];
            for (int c = 0; c < TreeCols; c++)
            {
                var chain = Upgrades.Branch(c);
                float bottom = ys[chain.Count - 1];
                // Vertical connector from the bar down through the chain.
                Img(treeCard, "Line" + c, UiArt.Track(6, 0), Palette.WithAlpha(Palette.Cocoa, 0.35f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 1f), new Vector2(xs[c], 322), new Vector2(10, 322 - bottom)).type = Image.Type.Sliced;
                var head = Bubble(treeCard, "Head" + c, BranchCol[c], new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(xs[c], headY), new Vector2(nodeW, 80), 26);
                branchHead[c] = head;
                Txt(head.transform, "Name", titleFont, 32, Palette.Cream, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, 14), new Vector2(nodeW, 40), 3.5f).text = Upgrades.BranchNames[c];
                Txt(head.transform, "Blurb", font, 16, Palette.Cream, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, -18), new Vector2(nodeW - 16, 24), 0f).text = Upgrades.BranchBlurb[c];
                for (int r = 0; r < TreeRows; r++)
                {
                    if (r >= chain.Count) continue;
                    var n = Bubble(treeCard, $"Node{c}_{r}", Color.white, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(xs[c], ys[r]), new Vector2(nodeW, nodeH), 26);
                    nodeBg[c, r] = n;
                    nodeRects[c, r] = n.rectTransform;
                    nodeName[c, r] = Txt(n.transform, "Name", titleFont, 27, Palette.Cocoa, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, 18), new Vector2(nodeW - 10, 36), 3f);
                    nodeSub[c, r] = Txt(n.transform, "Sub", titleFont, 23, Palette.Cocoa, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(12, -20), new Vector2(nodeW - 40, 32), 2.5f);
                    nodeCoin[c, r] = Icon(n.transform, "Coin", UiArt.Coin(), new Vector2(0.5f, 0.5f), new Vector2(-62, -18), new Vector2(32, 32)).GetComponent<Image>();
                }
            }
            // Info panel at the bottom.
            var info = Bubble(treeCard, "Info", Color.white, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 36), new Vector2(1500, 140), 30);
            infoName = Txt(info.transform, "Name", titleFont, 36, Palette.Roof, TextAnchor.MiddleLeft, new Vector2(0, 1), new Vector2(40, -32), new Vector2(700, 46), 0f);
            infoName.rectTransform.pivot = new Vector2(0, 0.5f);
            infoDesc = Txt(info.transform, "Desc", font, 24, Palette.Cocoa, TextAnchor.MiddleLeft, new Vector2(0, 1), new Vector2(40, -74), new Vector2(1000, 36), 0f);
            infoDesc.rectTransform.pivot = new Vector2(0, 0.5f);
            infoStatus = Txt(info.transform, "Status", font, 20, Palette.WithAlpha(Palette.Cocoa, 0.78f), TextAnchor.MiddleLeft, new Vector2(0, 1), new Vector2(40, -110), new Vector2(1100, 30), 0f);
            infoStatus.rectTransform.pivot = new Vector2(0, 0.5f);
            infoCost = Txt(info.transform, "Cost", titleFont, 34, Palette.Cocoa, TextAnchor.MiddleRight, new Vector2(1, 0.5f), new Vector2(-40, 10), new Vector2(420, 50), 0f);
            infoCost.rectTransform.pivot = new Vector2(1, 0.5f);
            infoCost.horizontalOverflow = HorizontalWrapMode.Overflow;
            Txt(treeCard, "Foot", font, 18, Palette.WithAlpha(Palette.Cocoa, 0.78f), TextAnchor.MiddleCenter, new Vector2(0.5f, 0), new Vector2(0, 14), new Vector2(1500, 26), 0f).text =
                "Mouse or WASD to choose  ·  Click / E to buy (at Barnaby's stall)  ·  U or Esc to close";
            go.SetActive(false);
        }

        void UpdateTree(GameLoop loop, float dt, float t)
        {
            bool open = loop.State == RunState.Tree;
            treeGroup.alpha = Mathf.MoveTowards(treeGroup.alpha, open ? 1f : 0f, dt * 7f);
            treeGroup.gameObject.SetActive(treeGroup.alpha > 0.001f);
            if (!treeGroup.gameObject.activeSelf) return;
            treeCard.localScale = Vector3.one * Mathf.Lerp(0.94f, 1f, Elastic(treeGroup.alpha));
            var p = Progression.I;
            if (p == null) return;

            // Selection: mouse hover, or keys.
            if (open)
            {
                var nav = Act.Nav;
                if (nav.x != 0) selCol = (selCol + nav.x + TreeCols) % TreeCols;
                if (nav.y != 0) selRow = Mathf.Clamp(selRow - nav.y, 0, TreeRows - 1);
                bool click = false;
                var mouse = Mouse.current;
                if (mouse != null)
                {
                    Vector2 mp = mouse.position.ReadValue();
                    for (int c = 0; c < TreeCols; c++)
                    for (int r = 0; r < TreeRows; r++)
                        if (nodeRects[c, r] != null && RectTransformUtility.RectangleContainsScreenPoint(nodeRects[c, r], mp, renderThroughCamera ? uiCamera : null))
                        {
                            if (mouse.delta.ReadValue().sqrMagnitude > 0.1f || mouse.leftButton.wasPressedThisFrame) { selCol = c; selRow = r; }
                            if (mouse.leftButton.wasPressedThisFrame) click = true;
                        }
                }
                var chainSel = Upgrades.Branch(selCol);
                selRow = Mathf.Min(selRow, chainSel.Count - 1);
                if ((click || Act.Confirm) && Time.frameCount > 2) TryBuy(chainSel[selRow]);
            }

            bool atStall = Merchant.I != null && Merchant.I.NearStall;
            treeHeader.text = $"Level {p.Level}   ·   {loop.Coins} coins   ·   " + (atStall ? $"<color=#{Hex(Palette.Good)}><b>At Barnaby's stall: you can buy</b></color>" : "Visit Barnaby's stall to buy");

            for (int c = 0; c < TreeCols; c++)
            {
                var chain = Upgrades.Branch(c);
                for (int r = 0; r < chain.Count; r++)
                {
                    var u = chain[r];
                    var res = p.Check(u, false);
                    bool owned = res == BuyResult.Owned, sel = c == selCol && r == selRow;
                    Color bc = BranchCol[c];
                    bool locked = res == BuyResult.NeedLevel || res == BuyResult.NeedPrevious;
                    Color bg = owned ? bc
                        : res == BuyResult.Ok ? Color.Lerp(Palette.Lantern, Color.white, 0.35f + 0.1f * Mathf.Sin(t * 4f + c))
                        : res == BuyResult.NeedCoins ? new Color(1f, 0.98f, 0.95f)
                        : Color.Lerp(new Color(0.8f, 0.74f, 0.72f), bc, 0.12f);
                    nodeBg[c, r].color = bg;
                    nodeName[c, r].text = u.name;
                    nodeName[c, r].color = owned ? Palette.Cream : locked ? Palette.WithAlpha(Palette.Cocoa, 0.6f) : Palette.Cocoa;
                    var no = nodeName[c, r].GetComponent<ThickOutline>(); if (no != null) no.enabled = owned;
                    bool showCoin = !owned && res != BuyResult.NeedLevel;
                    nodeCoin[c, r].gameObject.SetActive(showCoin);
                    nodeSub[c, r].text = owned ? "OWNED" : res == BuyResult.NeedLevel ? $"Level {u.level}" : u.cost.ToString();
                    nodeSub[c, r].color = owned ? Palette.Cream : res == BuyResult.NeedCoins ? Palette.Danger : locked ? Palette.WithAlpha(Palette.Cocoa, 0.6f) : Palette.Cocoa;
                    var so = nodeSub[c, r].GetComponent<ThickOutline>(); if (so != null) so.enabled = owned;
                    nodePop[c, r] = Mathf.MoveTowards(nodePop[c, r], 0f, dt * 2.5f);
                    float pop = nodePop[c, r];
                    nodeRects[c, r].localScale = Vector3.one * ((sel ? 1.08f + 0.015f * Mathf.Sin(t * 6f) : 1f) + 0.25f * pop * pop);
                }
                branchHead[c].rectTransform.localScale = Vector3.one * (c == selCol ? 1.05f : 1f);
            }

            var su = Upgrades.Branch(selCol)[selRow];
            var sr = p.Check(su, true);
            infoName.text = su.name;
            infoDesc.text = su.desc;
            string status = sr switch
            {
                BuyResult.Owned => "You own this.",
                BuyResult.NeedPrevious => $"Buy {Upgrades.Find(su.Requires).name} first.",
                BuyResult.NeedLevel => $"Needs angler Level {su.level}. You are Level {p.Level}.",
                BuyResult.NeedCoins => $"Needs {su.cost - loop.Coins} more coins.",
                BuyResult.NotAtStall => "Visit Barnaby's fish stall to buy it.",
                _ => "Click or press E to buy!",
            };
            buyMsgAge += dt;
            infoStatus.text = buyMsgAge < 2.2f ? $"<color=#{Hex(buyMsgColor)}><b>{buyMsg}</b></color>" : status;
            infoCost.text = sr == BuyResult.Owned ? "Owned" : $"{su.cost} coins";
            infoCost.color = sr == BuyResult.NeedCoins ? Palette.Danger : Palette.Cocoa;
        }

        void TryBuy(UpgradeDef u)
        {
            var r = Progression.I.Buy(u, true);
            buyMsgAge = 0f;
            if (r == BuyResult.Ok)
            {
                buyMsg = $"Bought {u.name}!";
                buyMsgColor = new Color(0.2f, 0.55f, 0.18f);
                nodePop[selCol, selRow] = 1f;
                coinPunch = 1f;
                AudioHub.Play(AudioHub.Fanfare, 0.7f, 1.2f);
            }
            else
            {
                buyMsg = r switch
                {
                    BuyResult.Owned => "Already yours.",
                    BuyResult.NeedPrevious => $"Buy {Upgrades.Find(u.Requires).name} first.",
                    BuyResult.NeedLevel => $"Reach Level {u.level} first.",
                    BuyResult.NeedCoins => "Not enough coins.",
                    _ => "Barnaby sells these at his stall in the village.",
                };
                buyMsgColor = Palette.Danger;
                AudioHub.Play(AudioHub.Tick, 0.6f, 0.5f);
            }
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
            tutText = Txt(tutPanel.transform, "Text", font, 22, Palette.Cocoa, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(26, -38), new Vector2(450, 140), 0f);
            tutText.rectTransform.pivot = new Vector2(0, 1);
            tutText.lineSpacing = 1.08f;
            Txt(tutPanel.transform, "Skip", font, 15, Palette.WithAlpha(Palette.Cocoa, 0.78f), TextAnchor.MiddleRight, new Vector2(1, 0), new Vector2(-24, 22), new Vector2(300, 24), 0f).text = "Backspace: skip tutorial";
            var rib = Bubble(tutRect, "Ribbon", Palette.Raincoat, new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(18, -26), new Vector2(300, 52), 20);
            tutTitle = Txt(rib.transform, "Title", titleFont, 26, Palette.Cocoa, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, 4), new Vector2(300, 40), 0f);
        }

        void UpdateTutorial(bool running, float dt, float t)
        {
            var tut = Tutorial.I;
            bool show = running && tut != null && !tut.Done;
            tutGroup.alpha = Mathf.MoveTowards(tutGroup.alpha, show ? 1f : 0f, dt * 5f);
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
