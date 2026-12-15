using UnityEngine;
using UnityEngine.UI;

namespace LanternCove
{
    /// The "one more cast" panel under the clock (streak, fish of the day, stars and the next gift),
    /// a dark chip when a legend is up, and the stars and legend rumours in the journal.
    public partial class HudView
    {
        RectTransform thrillRect, streakRow, legendRect;
        CanvasGroup thrillGroup, legendGroup;
        Text streakText, dailyText, starText, legendText;
        Image dailyIcon, starIcon, streakBar;
        Image[][] bookStars;
        int shownStreak;
        float streakPop, starPop;
        int shownStars = -1;

        static readonly Color LegendInk = new Color(0.12f, 0.1f, 0.17f);

        void BuildThrills(Transform root)
        {
            thrillRect = Rect(root, "Thrills", new Vector2(1, 1), new Vector2(1, 1), new Vector2(-36, -172), new Vector2(410, 178));
            thrillGroup = thrillRect.gameObject.AddComponent<CanvasGroup>();
            thrillGroup.blocksRaycasts = false;
            Bubble(thrillRect, "Panel", Palette.Cream, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(410, 178), 28);

            // Row 1: the streak, with a bar filling to the x2 cap.
            streakRow = Rect(thrillRect, "Streak", new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(24, -36), new Vector2(362, 44));
            Icon(streakRow, "Burst", UiArt.Burst(), new Vector2(0, 0.5f), new Vector2(20, 0), new Vector2(44, 44)).GetComponent<Image>().color = Palette.Roof;
            streakText = Txt(streakRow, "Text", titleFont, 25, Palette.Cocoa, TextAnchor.MiddleLeft, new Vector2(0, 0.5f), new Vector2(52, 3), new Vector2(310, 36), 0f);
            streakText.rectTransform.pivot = new Vector2(0, 0.5f);
            var track = Img(streakRow, "Track", UiArt.Track(6, 2), Color.white, new Vector2(0, 0), new Vector2(0, 0.5f), new Vector2(52, -2), new Vector2(300, 10));
            track.type = Image.Type.Sliced;
            streakBar = Img(track.rectTransform, "Fill", UiArt.Track(6, 2), Palette.Roof, new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(0, 10));
            streakBar.type = Image.Type.Sliced;

            // Row 2: fish of the day.
            var day = Rect(thrillRect, "Daily", new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(24, -88), new Vector2(362, 44));
            dailyIcon = Icon(day, "Fish", UiArt.Fish(), new Vector2(0, 0.5f), new Vector2(20, 0), new Vector2(48, 48)).GetComponent<Image>();
            dailyText = Txt(day, "Text", font, 19, Palette.Cocoa, TextAnchor.MiddleLeft, new Vector2(0, 0.5f), new Vector2(52, 0), new Vector2(310, 44), 0f);
            dailyText.rectTransform.pivot = new Vector2(0, 0.5f);

            // Row 3: stars and the next gift.
            var st = Rect(thrillRect, "Stars", new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(24, -140), new Vector2(362, 44));
            starIcon = Icon(st, "Star", UiArt.Star(), new Vector2(0, 0.5f), new Vector2(20, 0), new Vector2(44, 44)).GetComponent<Image>();
            starText = Txt(st, "Text", font, 19, Palette.Cocoa, TextAnchor.MiddleLeft, new Vector2(0, 0.5f), new Vector2(52, 0), new Vector2(310, 44), 0f);
            starText.rectTransform.pivot = new Vector2(0, 0.5f);

            // The legend chip: dark, under the panel, only while a legend is up.
            legendRect = Rect(root, "Legend", new Vector2(1, 1), new Vector2(1, 1), new Vector2(-36, -362), new Vector2(410, 74));
            legendGroup = legendRect.gameObject.AddComponent<CanvasGroup>();
            legendGroup.blocksRaycasts = false;
            legendGroup.alpha = 0f;
            Bubble(legendRect, "Panel", LegendInk, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(410, 74), 24);
            legendText = Txt(legendRect, "Text", font, 19, Palette.Cream, TextAnchor.MiddleLeft, new Vector2(0, 0.5f), new Vector2(22, 0), new Vector2(370, 66), 0f);
            legendText.rectTransform.pivot = new Vector2(0, 0.5f);
        }

        void UpdateThrills(GameLoop loop, bool running, float dt, float t)
        {
            var th = Thrills.I;
            var fc = FishingController.I;
            bool show = running && th != null && (Tutorial.I == null || Tutorial.I.Done);
            thrillGroup.alpha = Mathf.MoveTowards(thrillGroup.alpha, show ? 1f : 0f, dt * 5f);
            if (th == null) return;

            // Streak
            if (th.Streak != shownStreak) { if (th.Streak > shownStreak) streakPop = 1f; shownStreak = th.Streak; }
            streakPop = Mathf.MoveTowards(streakPop, 0f, dt * 2.5f);
            streakText.text = th.Streak > 0
                ? $"Streak {th.Streak}  <color=#{Hex(Palette.Roof)}>coins ×{th.StreakMult:0.0}</color>"
                : $"<color=#{Hex(Palette.WithAlpha(Palette.Cocoa, 0.6f))}>No streak yet</color>";
            var fill = streakBar.rectTransform;
            fill.sizeDelta = new Vector2(Mathf.Lerp(fill.sizeDelta.x, 300f * Mathf.Min(10, th.Streak) / 10f, dt * 8f), 10f);
            streakBar.enabled = fill.sizeDelta.x > 6f;
            streakRow.localScale = Vector3.one * (1f + 0.12f * Elastic(streakPop) * streakPop);

            // Fish of the day
            var daily = th.Daily;
            if (daily != null)
            {
                bool known = loop.Discovered.Contains(daily.name);
                dailyIcon.color = daily.color;
                string where = daily.Hint.Split('·')[0].Trim();
                if (where.Length > 38) where = where.Substring(0, 36).TrimEnd(' ', ',') + "...";
                dailyText.text = $"Today <b>{(known ? daily.name : "a new fish")}</b> sells ×{Thrills.DailyMult:0}\n<size=15>{where}</size>";
            }
            else dailyText.text = "";

            // Stars
            int total = th.StarTotal;
            if (shownStars >= 0 && total > shownStars) starPop = 1f;
            shownStars = total;
            starPop = Mathf.MoveTowards(starPop, 0f, dt * 2f);
            starIcon.rectTransform.localScale = Vector3.one * (1f + 0.4f * starPop);
            starIcon.rectTransform.localEulerAngles = new Vector3(0, 0, starPop * 30f);
            var g = th.NextGift;
            string lures = th.GoldenLures > 0 ? $"  ·  <color=#{Hex(new Color(0.85f, 0.6f, 0.1f))}>{th.GoldenLures} golden lure{(th.GoldenLures > 1 ? "s" : "")}</color>" : "";
            starText.text = g != null
                ? $"<b>{total}/{Thrills.MaxStars}</b> stars  ·  gift at {g.stars}{lures}\n<size=15>Catch, catch big, catch golden: 3 per fish</size>"
                : $"<b>{total}/{Thrills.MaxStars}</b> stars  ·  all gifts earned{lures}";

            // Legend chip
            var lg = Legends.I;
            bool legendUp = running && lg != null && lg.Active != null;
            legendGroup.alpha = Mathf.MoveTowards(legendGroup.alpha, legendUp ? 0.95f : 0f, dt * 2f);
            if (legendUp)
            {
                var d = lg.Active;
                bool fighting = fc != null && fc.HookedLegend != null;
                legendText.text = fighting
                    ? $"<b>{d.name}</b>  ·  {fc.LegendPhase + 1}/3\n<size=15>Every third of the line it changes how it fights.</size>"
                    : $"<b>{(lg.Caught.Contains(d.id) ? d.name : "Something huge")}</b> circles in {d.place}\n<size=15>Cast onto its shadow.</size>";
                legendRect.localEulerAngles = Vector3.zero;
            }
        }

        // ------------------------------------------------------------------ journal

        void BuildBookStars()
        {
            int n = FishTable.All.Length;
            bookStars = new Image[n][];
            for (int i = 0; i < n; i++)
            {
                bookStars[i] = new Image[3];
                var card = bookCards[i].rectTransform;
                for (int k = 0; k < 3; k++)
                {
                    var s = Img(card, "Star" + k, UiArt.Star(), Color.white, new Vector2(1, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-82 + k * 28, -18), new Vector2(28, 28));
                    bookStars[i][k] = s;
                }
            }
        }

        void UpdateBookThrills(GameLoop loop)
        {
            var th = Thrills.I;
            var lg = Legends.I;
            for (int i = 0; i < FishTable.All.Length; i++)
            {
                var f = FishTable.All[i];
                int bits = th != null ? th.StarsOf(f) : 0;
                for (int k = 0; k < 3; k++)
                {
                    var s = bookStars[i][k];
                    s.enabled = !f.junk;
                    bool on = (bits & (1 << k)) != 0;
                    s.color = on ? (k == 2 ? new Color(1f, 0.85f, 0.35f) : Color.white) : Palette.WithAlpha(new Color(0.35f, 0.3f, 0.3f), 0.25f);
                }
            }
            if (th != null) bookCount.text += $"  ·  {th.StarTotal}/{Thrills.MaxStars} stars";
            if (lg != null)
            {
                var next = lg.Next;
                string rumor = next != null
                    ? (Progression.I != null && Progression.I.Level >= next.level ? $"Rumour: {next.rumor}" : $"Barnaby won't talk about the next one until level {next.level}.")
                    : "You have caught every legend on this island.";
                bookFoot.text = $"<b>Legends {lg.Caught.Count}/{Legends.Count}</b>   {rumor}";
            }
        }
    }
}
