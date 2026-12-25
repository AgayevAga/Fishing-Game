using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace LanternCove
{
    /// The workbench page of the gear window: five lines on the left, what the next step gives and
    /// costs on the right. Nothing here is a percentage.
    public partial class HudView
    {
        RectTransform benchRoot, benchBuy;
        RectTransform[] benchRow; Image[] benchBg, benchIcon; Text[] benchName, benchSub, benchSide; Image[][] benchPips;
        Image benchBuyBg, benchPic; Text benchBuyText, benchTag, benchTitle, benchGives, benchDesc;
        BagGrid benchGrid;
        RectTransform[] costRow; Image[] costIcon; Text[] costText;
        Text[] shedText; Image[] shedIcon;
        int benchSel;                 // a track, counted from the page's first
        int benchFirst, benchCount = Tackle.GearTracks;

        /// The same page shows the workbench (bag, rod...) and Tilda's boatyard (boat, sail...).
        void BenchPage(bool boat)
        {
            int first = boat ? Tackle.GearTracks : 0;
            if (first == benchFirst) return;
            benchFirst = first; benchSel = 0;
            benchCount = boat ? Tackle.Tracks.Length - Tackle.GearTracks : Tackle.GearTracks;
        }

        /// A picture at an even size: the empty margin around a slim thing doesn't count.
        static void Show(Image im, Sprite s, float size)
        {
            if (s == null) return;
            im.sprite = s;
            var b = BagGrid.Box(s);
            float k = Mathf.Min(1.7f, 0.96f / Mathf.Max(0.2f, Mathf.Max(b.width, b.height)));
            im.rectTransform.sizeDelta = Vector2.one * size * k;
        }

        static Sprite TrackIcon(int i) => i switch
        {
            Tackle.Bag => UiArt.Bag(), Tackle.RodLine => UiArt.RodIcon(), Tackle.Reel => FishModels.Art(Finds.Brass) ?? UiArt.Coin(),
            Tackle.Line => FishModels.Art(Finds.Rope) ?? UiArt.Star(), Tackle.Float => UiArt.Bobber(),
            Tackle.Hull => UiPictures.Find("IconBoat") ?? UiArt.Star(), Tackle.Sail => UiPictures.Find("IconSail") ?? UiArt.Star(),
            Tackle.Lamp => UiArt.Lantern(), _ => UiPictures.Find("IconFishBox") ?? UiArt.Jar(),
        };

        void BuildBench()
        {
            benchRoot = Rect(shopCard, "Workbench", Mid, Mid, Vector2.zero, Vector2.zero);
            benchRoot.anchorMin = Vector2.zero; benchRoot.anchorMax = Vector2.one; benchRoot.offsetMin = benchRoot.offsetMax = Vector2.zero;
            int n = Tackle.GearTracks;
            benchRow = new RectTransform[n]; benchBg = new Image[n]; benchIcon = new Image[n]; benchName = new Text[n]; benchSub = new Text[n]; benchSide = new Text[n]; benchPips = new Image[n][];
            for (int i = 0; i < n; i++)
            {
                var row = Bubble(benchRoot, "Line" + i, Color.white, Top, Mid, new Vector2(-292, -164 - i * 92), new Vector2(580, 86), 22);
                benchRow[i] = row.rectTransform; benchBg[i] = row;
                benchIcon[i] = Icon(row.transform, "Icon", TrackIcon(i), new Vector2(0, 0.5f), new Vector2(52, 2), new Vector2(66, 66)).GetComponent<Image>();
                benchName[i] = Txt(row.transform, "Name", titleFont, 27, Palette.Cocoa, TextAnchor.MiddleLeft, new Vector2(0, 0.5f), new Vector2(98, 15), new Vector2(300, 36), 0f);
                benchName[i].rectTransform.pivot = new Vector2(0, 0.5f);
                benchSub[i] = Txt(row.transform, "Sub", font, 18, Palette.WithAlpha(Palette.Cocoa, 0.8f), TextAnchor.MiddleLeft, new Vector2(0, 0.5f), new Vector2(98, -17), new Vector2(320, 26), 0f);
                benchSub[i].rectTransform.pivot = new Vector2(0, 0.5f);
                int steps = 4;   // as many stars as the longest line needs
                benchPips[i] = new Image[steps];
                for (int k = 0; k < steps; k++)
                    benchPips[i][k] = Icon(row.transform, "Pip" + k, UiArt.Star(), new Vector2(1, 0.5f), new Vector2(-34 - (steps - 1 - k) * 34, 15), new Vector2(34, 34)).GetComponent<Image>();
                benchSide[i] = Txt(row.transform, "Side", titleFont, 18, Palette.Cocoa, TextAnchor.MiddleRight, new Vector2(1, 0.5f), new Vector2(-22, -18), new Vector2(200, 26), 0f);
                benchSide[i].rectTransform.pivot = new Vector2(1, 0.5f);
            }

            var p = Bubble(benchRoot, "Next", Color.white, Top, Mid, new Vector2(302, -330), new Vector2(580, 420), 30).rectTransform;
            benchTag = Txt(p, "Tag", font, 19, Palette.WithAlpha(Palette.Cocoa, 0.75f), TextAnchor.MiddleLeft, new Vector2(0, 1), new Vector2(34, -32), new Vector2(330, 26), 0f);
            benchTitle = Txt(p, "Title", titleFont, 36, Palette.Cocoa, TextAnchor.MiddleLeft, new Vector2(0, 1), new Vector2(34, -66), new Vector2(330, 46), 0f);
            benchGives = Txt(p, "Gives", titleFont, 23, Palette.Good, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(34, -92), new Vector2(310, 60), 0f);
            benchDesc = Txt(p, "Desc", font, 20, Palette.WithAlpha(Palette.Cocoa, 0.85f), TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(34, -154), new Vector2(310, 80), 0f);
            foreach (var x in new[] { benchTag, benchTitle }) x.rectTransform.pivot = new Vector2(0, 0.5f);
            foreach (var x in new[] { benchGives, benchDesc }) x.rectTransform.pivot = new Vector2(0, 1f);
            benchPic = Icon(p, "Pic", UiArt.RodIcon(), new Vector2(1, 1), new Vector2(-116, -122), new Vector2(170, 170)).GetComponent<Image>();
            benchGrid = new BagGrid(Rect(p, "BagShape", new Vector2(1, 1), Mid, new Vector2(-118, -122), new Vector2(10, 10)));
            costRow = new RectTransform[6]; costIcon = new Image[6]; costText = new Text[6];
            for (int i = 0; i < 6; i++)
            {
                costRow[i] = Rect(p, "Cost" + i, new Vector2(0, 1), new Vector2(0, 0.5f), Vector2.zero, new Vector2(170, 64));
                costIcon[i] = Icon(costRow[i], "Icon", UiArt.Coin(), new Vector2(0, 0.5f), new Vector2(28, 0), new Vector2(52, 52)).GetComponent<Image>();
                costText[i] = Txt(costRow[i], "Text", titleFont, 25, Palette.Cocoa, TextAnchor.MiddleLeft, new Vector2(0, 0.5f), new Vector2(62, 0), new Vector2(120, 40), 0f);
                costText[i].rectTransform.pivot = new Vector2(0, 0.5f);
                costText[i].horizontalOverflow = HorizontalWrapMode.Overflow;
            }
            benchBuyBg = Bubble(benchRoot, "Build", Palette.Good, Top, Mid, new Vector2(302, -604), new Vector2(520, 92), 30);
            benchBuy = benchBuyBg.rectTransform;
            benchBuyText = Txt(benchBuy, "Text", titleFont, 32, Palette.Cream, TextAnchor.MiddleCenter, Mid, new Vector2(0, 3), new Vector2(500, 80), 3f);

            // the chest: what you have put away
            shedText = new Text[4]; shedIcon = new Image[4];
            var lab = Txt(benchRoot, "Shed", titleFont, 22, Palette.Cocoa, TextAnchor.MiddleLeft, Top, new Vector2(-524, -622), new Vector2(120, 34), 0f);
            lab.rectTransform.pivot = new Vector2(0, 0.5f); lab.text = "In the chest";
            for (int i = 0; i < 4; i++)
            {
                shedIcon[i] = Icon(benchRoot, "ShedIcon" + i, FishModels.Art(Finds.All[i]) ?? UiArt.Star(), Top, new Vector2(-346 + i * 98, -622), new Vector2(54, 54)).GetComponent<Image>();
                shedText[i] = Txt(benchRoot, "ShedN" + i, titleFont, 26, Palette.Cocoa, TextAnchor.MiddleLeft, Top, new Vector2(-314 + i * 98, -622), new Vector2(50, 36), 0f);
                shedText[i].rectTransform.pivot = new Vector2(0, 0.5f);
            }
        }

        void UpdateBench(GameLoop loop, bool open, float dt)
        {
            var gear = Tackle.I;
            if (open)
            {
                var nav = Act.Nav;
                if (nav.y != 0) { benchSel = Mathf.Clamp(benchSel - nav.y, 0, benchCount - 1); AudioHub.Play(AudioHub.Tick, 0.4f, 1.3f); }
                bool press = Act.Confirm;
                var mouse = Mouse.current;
                if (mouse != null && mouse.leftButton.wasPressedThisFrame)
                {
                    Vector2 mp = mouse.position.ReadValue();
                    var cam = renderThroughCamera ? uiCamera : null;
                    for (int i = 0; i < benchCount; i++) if (RectTransformUtility.RectangleContainsScreenPoint(benchRow[i], mp, cam) && benchSel != i) { benchSel = i; AudioHub.Play(AudioHub.Tick, 0.4f, 1.3f); }
                    if (RectTransformUtility.RectangleContainsScreenPoint(benchBuy, mp, cam)) press = true;
                }
                if (press) BenchPress(gear);
            }

            for (int i = 0; i < benchRow.Length; i++)
            {
                bool used = i < benchCount;
                benchRow[i].gameObject.SetActive(used);
                if (!used) continue;
                int k0 = benchFirst + i;
                var tr = Tackle.Tracks[k0]; var nx = gear.Next(k0);
                bool sel = i == benchSel;
                Show(benchIcon[i], TrackIcon(k0), 60f);   // pictures arrive after the HUD is built
                benchBg[i].color = sel ? Palette.Lantern : Color.white;
                benchRow[i].localScale = Vector3.one * (sel ? 1.03f : 1f);
                benchName[i].text = gear.Now(k0).name;
                benchSub[i].text = $"{tr.name}. {tr.what}";
                int steps = tr.steps.Length - 1;
                for (int k = 0; k < benchPips[i].Length; k++)
                {
                    int s0 = k - (benchPips[i].Length - steps);   // stars line up at the right
                    benchPips[i][k].enabled = s0 >= 0;
                    benchPips[i][k].color = s0 < gear.Tier(k0) ? Color.white : new Color(0.35f, 0.28f, 0.3f, 0.22f);
                }
                var r = gear.Check(k0, false);
                benchSide[i].text = nx == null ? "finished" : r == GearResult.Ok ? "can build!" : r == GearResult.NeedLanterns ? "further along" : gear.Veiled(k0) ? "???" : r == GearResult.NotHere ? "on " + Isles.All[nx.only].name : r == GearResult.NeedBoat ? "first the boat" : "";
            }

            int s = benchFirst + benchSel;
            var next = gear.Next(s); var show = next ?? gear.Now(s);
            benchTag.text = next != null ? "NEXT" : "FINISHED";
            bool veil = gear.Veiled(s);       // no peeking at what the story still has in store
            benchTitle.text = veil ? "???" : show.name;
            benchGives.text = veil ? "Something for later" : show.gives;
            benchDesc.text = veil ? "Nobody here can make it yet." : show.desc;
            bool isBag = s == Tackle.Bag;
            benchPic.gameObject.SetActive(!isBag);
            benchGrid.root.gameObject.SetActive(isBag);
            if (isBag) { var sp = BagShapes.Parse(show.space); benchGrid.DrawSpace(sp, 196f / sp.GetLength(0), next != null ? BagShapes.Parse(gear.Now(s).space) : null); }
            else { benchPic.sprite = TrackIcon(s); benchPic.color = s == Tackle.RodLine && !veil ? Color.Lerp(Color.white, RodLook.Blank(gear.Tier(s) + (next != null ? 1 : 0)), 0.55f) : Color.white; }

            // the price, as things you can picture
            int c = 0;
            void Cost(Sprite icon, long need, long have)
            {
                costRow[c].gameObject.SetActive(true);
                costRow[c].anchoredPosition = new Vector2(30 + c % 3 * 178, -286 - c / 3 * 70);
                Show(costIcon[c], icon, 52f);
                costText[c].text = have >= need ? $"{need}" : $"{have}/{need}";
                costText[c].color = have >= need ? Palette.Cocoa : Palette.Danger;
                c++;
            }
            bool gift = next != null && gear.Check(s, false) == GearResult.Gift;     // no price on a present
            if (next != null && !gift && !veil)
            {
                Cost(UiArt.Coin(), next.coins, loop.Coins);
                for (int i = 0; i < 4; i++) if (next.finds[i] > 0) Cost(FishModels.Art(Finds.All[i]) ?? UiArt.Star(), next.finds[i], gear.Shed[i]);
            }
            for (int i = c; i < 6; i++) costRow[i].gameObject.SetActive(false);
            for (int i = 0; i < 4; i++) { shedText[i].text = gear.Shed[i].ToString(); Show(shedIcon[i], FishModels.Art(Finds.All[i]), 54f); }

            var res = gear.Check(s);
            bool ok = res == GearResult.Ok;
            buyPop = Mathf.MoveTowards(buyPop, 0f, dt * 2.5f);
            benchBuy.localScale = Vector3.one * ((ok ? 1.02f : 1f) + 0.12f * buyPop * buyPop);
            benchBuyBg.color = ok ? Palette.Good : Color.Lerp(Palette.Cream, Color.white, 0.5f);
            benchBuyText.color = ok ? Palette.Cream : Palette.Cocoa;
            benchBuyText.text = ok ? (s == Tackle.Hull && !gear.HasBoat ? "Buy the boat!" : "Build it") : BenchWhy(res, s);
            string hint = gift ? "Talk to the twins by the dock." : res == GearResult.NeedFinds ? MissingFinds(gear, next) : ok ? "Click the button or press E." : "Everything you build stays yours.";
            shopMsgText.text = shopMsgAge < 2.4f ? $"<color=#{Hex(shopMsgColor)}>{shopMsg}</color>" : hint;
        }

        static string BenchWhy(GearResult r, int track) => r switch
        {
            GearResult.NeedLanterns => "Not before the next island",
            GearResult.NotHere => Tackle.I.Veiled(track) ? "Not yet" : $"Sold on {Isles.All[Tackle.I.Next(track).only].name}",
            GearResult.NeedBoat => "You need a boat first",
            GearResult.Gift => "A gift. It isn't for sale",
            GearResult.NeedFinds => "Something is missing",
            GearResult.NeedCoins => $"{Num.Short(Tackle.I.Next(track).coins - GameLoop.I.Coins)} coins short",
            GearResult.NotAtStall => "Only at a stall or a boatyard",
            _ => "Finished",
        };

        static string MissingFinds(Tackle gear, BenchStep next)
        {
            for (int i = 0; i < 4; i++) if (gear.Shed[i] < next.finds[i]) return $"{Finds.All[i].name} comes up on the line: {Finds.Where(Finds.All[i])}.";
            return "";
        }

        void BenchPress(Tackle gear)
        {
            int tr = benchFirst + benchSel;
            var r = gear.Build(tr);
            if (r == GearResult.Ok) { ShopSay($"{gear.Now(tr).name}: {gear.Now(tr).gives.TrimEnd('!')}!", true); Bought(); }
            else ShopSay(BenchWhy(r, tr) + ".", false);
        }
    }
}
