using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace LanternCove
{
    /// The Fish Journal as a collection (Design/UI.md, step 4): a grid of fish cards with big
    /// pictures and stars, a dark silhouette for fish not caught yet, and a detail panel for the
    /// selected fish (mouse hover or WASD/arrows). A small "now" chip marks fish that can bite
    /// at this time and weather.
    public partial class HudView
    {
        const int BookCols = 7;
        const float BookCellW = 161f, BookCellH = 140f, BookGap = 10f;

        CanvasGroup bookGroup;
        RectTransform bookCard;
        Text bookNow, bookCount;
        Image[] bookCards, bookIcons;
        Text[] bookNames;
        GameObject[] bookNowChips;
        Image[][] bookStars;
        int bookSel;

        // detail panel
        Image detFish;
        Text detName, detFlavor, detWhere, detBest, detSells, detStars;
        GameObject detDaily;
        Text detKind;

        /// Island by island, as they are in the table.
        FishSpecies BookFish(int i) => FishTable.All[i];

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

            // an open notebook: fish on the left page, the chosen one on the right, brass rings between
            bookCard = Rect(rt, "Card", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -20), new Vector2(1760, 880));
            var left = Bubble(bookCard, "PageL", Palette.Cream, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-236, 0), new Vector2(1288, 880), 44).transform;
            var page = Bubble(bookCard, "PageR", Palette.Cream, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(643, 0), new Vector2(474, 880), 44);
            for (int k = 0; k < 11; k++)
                Img(bookCard, "Ring" + k, UiArt.Track(8, 3), new Color(0.95f, 0.74f, 0.32f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(407, 330 - k * 68), new Vector2(58, 20)).type = Image.Type.Sliced;
            var ribbon = Bubble(bookCard, "Ribbon", Palette.WaterDeep, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(420, 84), 33);
            Txt(ribbon.transform, "Title", titleFont, 50, Palette.Cream, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, 6), new Vector2(420, 70), 4f).text = "Fish Journal";
            bookNow = Txt(left, "Now", font, 20, Palette.WithAlpha(Palette.Cocoa, 0.75f), TextAnchor.MiddleLeft, new Vector2(0, 1), new Vector2(56, -74), new Vector2(560, 30), 0f);
            bookNow.rectTransform.pivot = new Vector2(0, 0.5f);
            bookCount = Txt(left, "Count", titleFont, 25, Palette.Cocoa, TextAnchor.MiddleRight, new Vector2(1, 1), new Vector2(-46, -74), new Vector2(560, 40), 0f);
            bookCount.horizontalOverflow = HorizontalWrapMode.Overflow;
            bookCount.rectTransform.pivot = new Vector2(1, 0.5f);
            int n = FishTable.All.Length;
            bookCards = new Image[n]; bookIcons = new Image[n]; bookNames = new Text[n]; bookNowChips = new GameObject[n]; bookStars = new Image[n][];
            const float x0 = -831f, y0 = 336f;
            for (int i = 0; i < n; i++)
            {
                int c = i % BookCols, r = i / BookCols;
                var pos = new Vector2(x0 + c * (BookCellW + BookGap) + BookCellW * 0.5f, y0 - r * (BookCellH + BookGap) - BookCellH * 0.5f);
                var card = Bubble(bookCard, "Entry" + i, Palette.Cream, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, new Vector2(BookCellW, BookCellH), 22);
                if (UiArt.Slot(true) is Sprite square) card.sprite = square;
                bookCards[i] = card;
                bookIcons[i] = Icon(card.transform, "Fish", UiArt.Fish(), new Vector2(0.5f, 0.5f), new Vector2(0, 21), new Vector2(98, 98)).GetComponent<Image>();
                bookNames[i] = Txt(card.transform, "Name", titleFont, 21, Palette.Cocoa, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, -31), new Vector2(BookCellW - 22, 26), 0f);
                bookNames[i].resizeTextForBestFit = true;
                bookNames[i].resizeTextMinSize = 14;
                bookNames[i].resizeTextMaxSize = 19;
                bookNames[i].verticalOverflow = VerticalWrapMode.Truncate;   // shrink to one line instead of covering the fish
                bookStars[i] = new Image[2];
                for (int k = 0; k < 2; k++)
                    bookStars[i][k] = Img(card.transform, "Star" + k, UiArt.Star(), Color.white, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-13 + k * 26, -53), new Vector2(21, 21));
                var chip = Bubble(card.transform, "Now", Palette.WaterDeep, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-6, -6), new Vector2(54, 26), 12);
                Txt(chip.transform, "Text", titleFont, 16, Palette.Cream, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, 2), new Vector2(58, 24), 0f).text = "here";
                bookNowChips[i] = chip.gameObject;
            }

            // The right page: the fish framed like a photo, then what you know about it.
            var det = Rect(page.transform, "Detail", new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -44), new Vector2(404, 800));
            var box = Bubble(det, "Box", Palette.Cream, new Vector2(0.5f, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(404, 236), 24);
            if (UiArt.Slot(true) is Sprite frame) box.sprite = frame;
            detFish = Icon(box.transform, "Fish", UiArt.Fish(), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(212, 212)).GetComponent<Image>();
            detKind = Txt(det, "Kind", titleFont, 23, Palette.Cocoa, TextAnchor.MiddleLeft, new Vector2(0, 1), new Vector2(4, -262), new Vector2(220, 30), 2.5f);
            detKind.rectTransform.pivot = new Vector2(0, 0.5f);
            detKind.horizontalOverflow = HorizontalWrapMode.Overflow;
            var daily = Bubble(det, "Daily", Palette.Roof, new Vector2(1, 1), new Vector2(1, 0.5f), new Vector2(0, -262), new Vector2(124, 36), 16);
            Txt(daily.transform, "Text", titleFont, 18, Palette.Cream, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, 2), new Vector2(124, 30), 2f).text = "wanted";
            detDaily = daily.gameObject;
            detName = Txt(det, "Name", titleFont, 42, Palette.Cocoa, TextAnchor.MiddleLeft, new Vector2(0, 1), new Vector2(4, -300), new Vector2(396, 50), 0f);
            detName.rectTransform.pivot = new Vector2(0, 0.5f);
            detName.resizeTextForBestFit = true;
            detName.resizeTextMinSize = 24;
            detName.resizeTextMaxSize = 42;
            detFlavor = Txt(det, "Flavor", font, 21, Palette.WithAlpha(Palette.Cocoa, 0.85f), TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(4, -328), new Vector2(396, 92), 0f);
            detFlavor.rectTransform.pivot = new Vector2(0, 1);
            detFlavor.lineSpacing = 1.05f;
            detWhere = Stat(det, "Where", UiArt.Bobber(), new Vector2(0, -462), 336f);
            detSells = Stat(det, "Fights", UiArt.Bobber(), new Vector2(0, -534), 336f);
            detStars = Stat(det, "Stars", UiArt.Star(), new Vector2(0, -606), 160f);
            detBest = Stat(det, "Biggest", null, new Vector2(226, -606), 170f);
            var how = Txt(det, "How", font, 16, Palette.WithAlpha(Palette.Cocoa, 0.78f), TextAnchor.MiddleLeft, new Vector2(0, 1), new Vector2(4, -672), new Vector2(400, 40), 0f);
            how.rectTransform.pivot = new Vector2(0, 0.5f);
            how.text = "Stars: catch it  ·  catch a big one";
            go.SetActive(false);
        }

        /// A picture with a small muted label and a value beside it, straight on the page.
        Text Stat(RectTransform parent, string label, Sprite icon, Vector2 at, float width)
        {
            float x = at.x;
            if (icon != null) { Icon(parent, label + "Icon", icon, new Vector2(0, 1), new Vector2(x + 26, at.y), new Vector2(54, 54)); x += 64f; }
            var l = Txt(parent, label + "Label", font, 17, Palette.WithAlpha(Palette.Cocoa, 0.72f), TextAnchor.MiddleLeft, new Vector2(0, 1), new Vector2(x, at.y + 18), new Vector2(width, 22), 0f);
            l.rectTransform.pivot = new Vector2(0, 0.5f);
            l.text = label;
            var v = Txt(parent, label, titleFont, 23, Palette.Cocoa, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(x, at.y + 7), new Vector2(width, 46), 0f);
            v.rectTransform.pivot = new Vector2(0, 1);
            v.resizeTextForBestFit = true;
            v.resizeTextMinSize = 15;
            v.resizeTextMaxSize = 23;
            v.lineSpacing = 0.9f;
            v.verticalOverflow = VerticalWrapMode.Truncate;
            return v;
        }

        void UpdateBook(GameLoop loop, float dt)
        {
            bool open = loop.State == RunState.Journal;
            bookGroup.alpha = Mathf.MoveTowards(bookGroup.alpha, open ? 1f : 0f, dt * 6f);
            bookGroup.gameObject.SetActive(bookGroup.alpha > 0.001f);
            bookCard.localScale = Vector3.one * Mathf.Lerp(0.92f, 1f, Elastic(bookGroup.alpha));
            if (!open) return;

            int n = FishTable.All.Length;
            // selection: WASD / arrows, or the card under a moving mouse
            var nav = Act.Nav;
            if (nav.x != 0) bookSel = Mathf.Clamp(bookSel + nav.x, 0, n - 1);
            if (nav.y != 0) bookSel = Mathf.Clamp(bookSel - nav.y * BookCols, 0, n - 1);
            var mouse = Mouse.current;
            if (mouse != null && mouse.delta.ReadValue().sqrMagnitude > 0.1f)
            {
                Vector2 mp = mouse.position.ReadValue();
                for (int i = 0; i < n; i++)
                    if (RectTransformUtility.RectangleContainsScreenPoint(bookCards[i].rectTransform, mp, renderThroughCamera ? uiCamera : null)) { bookSel = i; break; }
            }

            var clock = WorldClock.I;
            var w = Weather.I;
            var th = Thrills.I;
            string place = currentPlace.Length > 0 ? currentPlace : "the island";
            bookNow.text = $"Now: {place}  ·  {(clock != null ? WorldClock.BandName(clock.Band) : "")}  ·  {(w != null ? WeatherName(w.Here) : "")}";
            int known0 = 0; foreach (var f in FishTable.All) if (loop.Discovered.Contains(f.name)) known0++;
            bookCount.text = $"{known0}/{n} found" + (th != null ? $"  ·  {th.StarTotal}/{Thrills.MaxStars} stars" : "");
            var here = Island.MaskOf(Isles.Here.water);
            for (int i = 0; i < n; i++)
            {
                var f = BookFish(i);
                bool found = loop.Discovered.Contains(f.name);
                bool clue = Clues.I != null && Clues.I.Open(f);
                // "here": you know something about it, and it lives round the island you are on
                bool biting = (found || clue) && !f.junk && !f.quest && (f.zones & here) != 0;
                if (found) ShowFish(bookIcons[i], f); else ShowShape(bookIcons[i], f, clue ? 0.55f : 0.3f);
                bookNames[i].text = found ? f.name : clue ? "a clue" : "???";
                bookNowChips[i].SetActive(biting);
                bookCards[i].color = i == bookSel ? Palette.Lantern : Palette.Cream;
                bookCards[i].rectTransform.localScale = Vector3.one * (i == bookSel ? 1.05f : 1f);
                int bits = th != null ? th.StarsOf(f) : 0;
                for (int k = 0; k < 2; k++)
                {
                    var s = bookStars[i][k];
                    s.enabled = !f.junk;
                    bool on = (bits & (1 << k)) != 0;
                    s.color = on ? Color.white : Palette.WithAlpha(Ink, 0.18f);
                }
            }

            // detail panel for the selected fish
            var sf = BookFish(Mathf.Clamp(bookSel, 0, n - 1));
            bool known = loop.Discovered.Contains(sf.name);
            if (known) ShowFish(detFish, sf); else ShowShape(detFish, sf, 0.3f);
            detName.text = known ? sf.name : "Not caught yet";
            bool clued = !known && Clues.I != null && Clues.I.Has(sf), told = known || clued;
            detKind.text = sf.junk ? "Not a fish" : "";
            detKind.color = Palette.WithAlpha(Ink, 0.5f);
            detFlavor.text = known ? sf.flavor : clued ? Clues.Text(sf) : "No clue yet. Barnaby hears things, and a fish that gets away always leaves a hint.";
            detDaily.SetActive(th != null && th.Daily == sf);
            detWhere.text = told ? FishSpecies.ZonesText(sf.zones) : "?";
            loop.CaughtCount.TryGetValue(sf.name, out int count);
            detBest.text = known && loop.BestSize.TryGetValue(sf.name, out float bs) ? $"{bs:0.#} cm" : "—";
            detSells.text = sf.junk ? "nothing" : told ? FishTable.StyleName(sf.style) is { Length: > 0 } sn ? sn : "Steady" : "?";
            int sb = th != null ? th.StarsOf(sf) : 0;
            int sc = (sb & 1) + ((sb >> 1) & 1);
            detStars.text = sf.junk ? $"caught ×{count}" : $"{sc} / 2  ·  ×{count}";
        }
    }
}
