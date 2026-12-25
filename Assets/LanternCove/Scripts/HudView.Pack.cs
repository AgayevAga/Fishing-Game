using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace LanternCove
{
    /// Draws a bag as a paper grid: the cells, and each catch lying across its own.
    public class BagGrid
    {
        public readonly RectTransform root;
        public float cell;
        readonly List<Image> cells = new List<Image>(), tiles = new List<Image>(), arts = new List<Image>(), marks = new List<Image>(), held = new List<Image>();
        readonly RectTransform cellLayer, tileLayer, artLayer, markLayer, heldLayer;
        static readonly Dictionary<Sprite, Rect> boxes = new Dictionary<Sprite, Rect>();

        public BagGrid(RectTransform root)
        {
            this.root = root;
            RectTransform Layer(string n)
            {
                var rt = (RectTransform)new GameObject(n, typeof(RectTransform)).transform;
                rt.SetParent(root, false); rt.sizeDelta = Vector2.zero;
                return rt;
            }
            cellLayer = Layer("Cells"); tileLayer = Layer("Tiles"); artLayer = Layer("Catches"); markLayer = Layer("Marks"); heldLayer = Layer("Held");
        }

        static Image New(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var i = go.GetComponent<Image>();
            i.raycastTarget = false;
            return i;
        }

        static Image Get(List<Image> pool, RectTransform layer, int i, string name)
        {
            while (pool.Count <= i) pool.Add(New(layer, name));
            pool[i].gameObject.SetActive(true);
            return pool[i];
        }

        static void Rest(List<Image> pool, int from) { for (int i = from; i < pool.Count; i++) pool[i].gameObject.SetActive(false); }

        /// Middle of a cell, from the centre of the grid.
        public Vector2 Pos(float x, float y, int w, int h) => new Vector2((x + 0.5f - w * 0.5f) * cell, (h * 0.5f - y - 0.5f) * cell);

        static Color Tint(BagItem i) => i.fish.find ? new Color(0.93f, 0.8f, 0.6f) : Color.Lerp(i.fish.color, new Color(0.93f, 0.9f, 0.84f), 0.62f);

        /// Only the shape of a bag, for the workbench.
        public void DrawSpace(bool[,] space, float size, bool[,] before = null)
        {
            cell = size;
            int w = space.GetLength(0), h = space.GetLength(1), n = 0;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    if (!space[x, y]) continue;
                    bool had = before == null || (x < before.GetLength(0) && y < before.GetLength(1) && before[x, y]);
                    Cell(n++, Pos(x, y, w, h), had ? Color.white : new Color(0.72f, 0.92f, 0.6f));
                }
            Rest(cells, n); Rest(tiles, 0); Rest(arts, 0); Rest(marks, 0); Rest(held, 0);
        }

        Image Cell(int i, Vector2 at, Color c)
        {
            var im = Get(cells, cellLayer, i, "Cell");
            if (im.sprite == null) { im.sprite = UiArt.Slot(false) ?? UiArt.Dot(); im.type = Image.Type.Sliced; }
            im.pixelsPerUnitMultiplier = cell < 50f ? 2.6f : 1.5f;
            im.rectTransform.anchoredPosition = at;
            im.rectTransform.sizeDelta = new Vector2(cell - 1f, cell - 1f);
            im.color = c;
            return im;
        }

        /// The whole bag. `hand` is drawn over it at hx, hy (in cells), green where it fits.
        public void Draw(Inventory bag, float size, BagItem hand = null, Vector2 at = default, bool free = false, bool fits = false, BagItem hover = null, float t = 0f)
        {
            cell = size;
            int n = 0, k = 0, a = 0, m = 0, h = 0;
            for (int y = 0; y < bag.H; y++)
                for (int x = 0; x < bag.W; x++)
                    if (bag.Space[x, y]) Cell(n++, Pos(x, y, bag.W, bag.H), Color.white);
            foreach (var it in bag.items)
            {
                var mid = Pos(it.x + (it.W - 1) * 0.5f, it.y + (it.H - 1) * 0.5f, bag.W, bag.H);
                Tile(tiles, tileLayer, ref k, it, mid, it == hover ? Color.Lerp(Tint(it), Color.white, 0.45f) : Tint(it));
                Art(Get(arts, artLayer, a++, "Catch"), it, mid);
                if (Inventory.Wanted(it.fish) > 0)
                {
                    var mk = Get(marks, markLayer, m++, "Wanted");
                    mk.sprite = UiArt.Lantern(); mk.preserveAspect = true;
                    mk.rectTransform.sizeDelta = Vector2.one * Mathf.Max(18f, cell * 0.42f);
                    var p = First(it);
                    mk.rectTransform.anchoredPosition = Pos(it.x + p.x, it.y + p.y, bag.W, bag.H) + new Vector2(-cell * 0.28f, cell * 0.28f);
                }
            }
            if (hand != null)
            {
                var p = Pos(at.x + (hand.W - 1) * 0.5f, at.y + (hand.H - 1) * 0.5f, bag.W, bag.H);
                // where it would land, then the thing itself
                var c = free ? Tint(hand) : fits ? new Color(0.62f, 0.9f, 0.5f) : new Color(1f, 0.55f, 0.5f);
                Tile(held, heldLayer, ref h, hand, p, c);
                Art(Get(held, heldLayer, h++, "Part"), hand, p);
            }
            Rest(cells, n); Rest(tiles, k); Rest(arts, a); Rest(marks, m); Rest(held, h);
        }

        /// One catch alone, as big as fits in a box: for the places beside the bag.
        public void DrawOne(BagItem it, float box, float most, bool hover)
        {
            int k = 0, a = 0;
            if (it != null)
            {
                cell = Mathf.Min(most, box / Mathf.Max(it.W, it.H));
                Tile(tiles, tileLayer, ref k, it, Vector2.zero, hover ? Color.Lerp(Tint(it), Color.white, 0.45f) : Tint(it));
                Art(Get(arts, artLayer, a++, "Catch"), it, Vector2.zero);
            }
            Rest(tiles, k); Rest(arts, a);
        }

        static readonly Color Edge = new Color(0.2f, 0.14f, 0.2f);

        /// The shape itself, in one piece with a dark edge, so you see at a glance which squares it takes.
        void Tile(List<Image> pool, RectTransform layer, ref int k, BagItem it, Vector2 mid, Color c)
        {
            var q = it.Cells; int w = it.W, h = it.H;
            float e = Mathf.Max(2f, cell * 0.055f), half = cell * 0.5f;
            bool On(int x, int y) => x >= 0 && y >= 0 && x < w && y < h && q[x, y];
            for (int pass = 0; pass < 2; pass++)
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        if (!q[x, y]) continue;
                        var o = mid + new Vector2((x - (w - 1) * 0.5f) * cell, ((h - 1) * 0.5f - y) * cell);
                        if (pass == 0) { Box(pool, layer, ref k, o - Vector2.one * half, o + Vector2.one * half, Edge); continue; }
                        bool l = On(x - 1, y), r = On(x + 1, y), u = On(x, y - 1), d = On(x, y + 1);
                        Box(pool, layer, ref k, o + new Vector2(l ? -half : e - half, d ? -half : e - half), o + new Vector2(r ? half : half - e, u ? half : half - e), c);
                        // the inner corners keep their edge
                        for (int i = 0; i < 4; i++)
                        {
                            int sx = i % 2 == 0 ? -1 : 1, sy = i < 2 ? -1 : 1;
                            if (!(sx < 0 ? l : r) || !(sy < 0 ? u : d) || On(x + sx, y + sy)) continue;
                            var z = o + new Vector2(sx * (half - e * 0.5f), -sy * (half - e * 0.5f));
                            Box(pool, layer, ref k, z - Vector2.one * e * 0.5f, z + Vector2.one * e * 0.5f, Edge);
                        }
                    }
        }

        static void Box(List<Image> pool, RectTransform layer, ref int k, Vector2 lo, Vector2 hi, Color c)
        {
            var im = Get(pool, layer, k++, "Part");
            im.sprite = null; im.color = c;
            im.rectTransform.localRotation = Quaternion.identity;
            im.rectTransform.anchoredPosition = (lo + hi) * 0.5f;
            im.rectTransform.sizeDelta = hi - lo;
        }

        static Vector2Int First(BagItem it)
        {
            for (int y = 0; y < it.H; y++) for (int x = 0; x < it.W; x++) if (it.Cells[x, y]) return new Vector2Int(x, y);
            return Vector2Int.zero;
        }

        void Art(Image im, BagItem it, Vector2 at)
        {
            var art = FishModels.Art(it.fish);
            im.sprite = art != null ? art : UiArt.Fish();
            im.color = it.golden ? new Color(1f, 0.82f, 0.36f) : art != null ? Color.white : it.fish.color;
            Fit(im, it.fish, it.rot, cell, at);
        }

        /// Sizes a fish picture so the fish itself (not its empty margin) fills its cells and stays inside
        /// them. It may be stretched a little for that: BagShapes was measured with these same numbers.
        public static void Fit(Image im, FishSpecies f, int rot, float cell, Vector2 at)
        {
            var b = Box(im.sprite);
            var flat = BagShapes.Of(f, 0);
            float sx = flat.GetLength(0) * cell / b.width, sy = flat.GetLength(1) * cell / b.height, s = Mathf.Min(sx, sy) * 1.32f;
            var size = new Vector2(Mathf.Min(sx, s), Mathf.Min(sy, s)) * 0.97f;
            var rt = im.rectTransform;
            rt.sizeDelta = size;
            float a = -90f * rot;
            rt.localEulerAngles = new Vector3(0, 0, a);
            rt.anchoredPosition = at - (Vector2)(Quaternion.Euler(0, 0, a) * Vector2.Scale(b.center - new Vector2(0.5f, 0.5f), size));
        }

        /// Where the fish is inside its square picture (0..1), read from the sprite's tight outline.
        public static Rect Box(Sprite s)
        {
            if (boxes.TryGetValue(s, out var r)) return r;
            var v = s.vertices; Vector2 lo = Vector2.one * 1e9f, hi = -lo;
            foreach (var p in v) { lo = Vector2.Min(lo, p); hi = Vector2.Max(hi, p); }
            var size = s.rect.size / s.pixelsPerUnit; var piv = s.pivot / s.pixelsPerUnit;
            lo = (lo + piv) / size; hi = (hi + piv) / size;
            r = Rect.MinMaxRect(Mathf.Max(0f, lo.x), Mathf.Max(0f, lo.y), Mathf.Min(1f, hi.x), Mathf.Min(1f, hi.y));
            return boxes[s] = r;
        }
    }

    /// The packing screen: the open bag, and the catch in your hand. Time stands still here.
    public partial class HudView
    {
        CanvasGroup packGroup;
        RectTransform packCard, packArea;
        BagGrid packGrid, miniGrid;
        readonly BagGrid[] sideGrid = new BagGrid[Inventory.SideSize];
        readonly RectTransform[] sideBox = new RectTransform[Inventory.SideSize];
        readonly Image[] sideImg = new Image[Inventory.SideSize], matIcon = new Image[4];
        readonly Text[] matText = new Text[4];
        int packSlot = -1;                    // the place beside the bag under the pointer
        Text packTitle, packRoom, packName, packWorth, packInfo, packMsg;
        Text[] packKeys;
        Vector2Int packAt;
        bool packMouse, packAuto, packWasOpen, packHeld;
        float packDone, packMsgAge = 99f, packShake;
        string packSay = "";
        bool packSure;
        static HudView view;

        RectTransform binBox; Image binImg, binArt; bool overBin; float binPop;
        const float GridX = -72f, GridY = 12f, SideX = -506f;

        void BuildPack(Transform root)
        {
            view = this;
            var go = new GameObject("Packing", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            go.transform.SetParent(root, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            go.GetComponent<Image>().color = Palette.WithAlpha(Palette.Shadow, 0.4f);
            go.GetComponent<Image>().raycastTarget = false;
            packGroup = go.GetComponent<CanvasGroup>();
            packGroup.alpha = 0f; packGroup.blocksRaycasts = false;

            packCard = Bubble(rt, "Card", Palette.Cream, Mid, Mid, new Vector2(0, -16), new Vector2(1260, 760), 44).rectTransform;
            var rib = Bubble(packCard, "Ribbon", Palette.WaterDeep, Top, Mid, Vector2.zero, new Vector2(460, 86), 33);
            packTitle = Txt(rib.transform, "Title", titleFont, 46, Palette.Cream, TextAnchor.MiddleCenter, Mid, new Vector2(0, 6), new Vector2(460, 70), 4.5f);
            packRoom = Txt(packCard, "Room", titleFont, 26, Palette.Cocoa, TextAnchor.MiddleCenter, Top, new Vector2(GridX, -84), new Vector2(640, 36), 0f);
            packArea = Rect(packCard, "Grid", Mid, Mid, new Vector2(GridX, GridY), new Vector2(10, 10));
            var lay = Txt(packCard, "SideTitle", titleFont, 24, Palette.Cocoa, TextAnchor.MiddleCenter, Top, new Vector2(SideX, -84), new Vector2(200, 36), 0f);
            lay.text = "Set aside";
            for (int i = 0; i < Inventory.SideSize; i++)
            {
                sideImg[i] = Bubble(packCard, "Aside" + i, Color.white, Mid, Mid, new Vector2(SideX, 170f - i * 190f), new Vector2(188, 178), 26);
                sideBox[i] = sideImg[i].rectTransform;
                sideGrid[i] = new BagGrid(Rect(sideBox[i], "Grid", Mid, Mid, Vector2.zero, new Vector2(10, 10)));
            }
            // what you have for building: it lives on a shelf, not in the bag
            var mt = Txt(packCard, "Materials", titleFont, 22, Palette.Cocoa, TextAnchor.MiddleLeft, Mid, new Vector2(GridX - 225, -286), new Vector2(190, 36), 0f);
            mt.text = "Materials";
            for (int i = 0; i < 4; i++)
            {
                matIcon[i] = Icon(packCard, "Mat" + i, FishModels.Art(Finds.All[i]) ?? UiArt.Star(), Mid, new Vector2(GridX - 110 + i * 112, -286), new Vector2(50, 50)).GetComponent<Image>();
                matText[i] = Txt(packCard, "MatN" + i, titleFont, 25, Palette.Cocoa, TextAnchor.MiddleLeft, Mid, new Vector2(GridX - 50 + i * 112, -286), new Vector2(56, 36), 0f);
            }
            binImg = Bubble(packCard, "Bin", Color.white, Mid, Mid, new Vector2(SideX, -268), new Vector2(188, 96), 26);
            binBox = binImg.rectTransform;
            binArt = Icon(binBox, "Art", UiPictures.Find("IconBin") ?? UiArt.Bobber(), Mid, new Vector2(-44, 2), new Vector2(82, 82)).GetComponent<Image>();
            Txt(binBox, "Text", titleFont, 26, Palette.Cocoa, TextAnchor.MiddleLeft, Mid, new Vector2(52, 1), new Vector2(80, 36), 0f).text = "Bin";
            packGrid = new BagGrid(Rect(packCard, "Things", Mid, Mid, new Vector2(GridX, GridY), new Vector2(10, 10)));

            var side = Bubble(packCard, "Side", Color.white, Mid, Mid, new Vector2(425, -6), new Vector2(350, 620), 30).rectTransform;
            packName = Txt(side, "Name", titleFont, 34, Palette.Cocoa, TextAnchor.MiddleCenter, Top, new Vector2(0, -50), new Vector2(310, 46), 0f);
            packName.resizeTextForBestFit = true; packName.resizeTextMinSize = 20; packName.resizeTextMaxSize = 34;
            packWorth = Txt(side, "Worth", titleFont, 24, Palette.Cocoa, TextAnchor.MiddleCenter, Top, new Vector2(0, -92), new Vector2(310, 34), 0f);
            packInfo = Txt(side, "Info", font, 24, Palette.Cocoa, TextAnchor.UpperCenter, Top, new Vector2(0, -122), new Vector2(300, 150), 0f);
            string[,] keys = { { "LMB", "Put down" }, { "R", "Turn" }, { "X", "Let it go" }, { "B", "Close" } };
            packKeys = new Text[4];
            for (int i = 0; i < 4; i++)
            {
                float y = -330 - i * 72;
                float w = keys[i, 0].Length > 1 ? 78f : 62f;
                var cap = KeyCap(side, "Key" + i, new Vector2(0, 1), new Vector2(38, y), new Vector2(w, 60), out var kt);
                cap.pivot = new Vector2(0, 0.5f); kt.text = keys[i, 0]; kt.fontSize = 24;
                packKeys[i] = Txt(side, "Act" + i, titleFont, 27, Palette.Cocoa, TextAnchor.MiddleLeft, new Vector2(0, 1), new Vector2(134, y + 2), new Vector2(200, 40), 0f);
                packKeys[i].rectTransform.pivot = new Vector2(0, 0.5f);
                packKeys[i].text = keys[i, 1];
            }
            packMsg = Txt(packCard, "Msg", font, 23, Palette.Cocoa, TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), new Vector2(-160, 36), new Vector2(820, 36), 0f);
            go.SetActive(false);
        }

        void PackSay(string s, bool bad)
        {
            packSay = s; packMsgAge = 0f;
            if (bad) { packShake = 1f; AudioHub.Play(AudioHub.Tick, 0.6f, 0.5f); }
        }

        void UpdatePack(GameLoop loop, float dt, float t)
        {
            bool open = loop.State == RunState.Packing;
            packGroup.alpha = Mathf.MoveTowards(packGroup.alpha, open ? 1f : 0f, dt * 8f);
            packGroup.gameObject.SetActive(packGroup.alpha > 0.001f);
            if (!packGroup.gameObject.activeSelf) { packWasOpen = false; return; }
            var bag = loop.Bag;
            if (open && !packWasOpen)
            {
                packAuto = bag.Hand != null || bag.AskSide; bag.AskSide = false; packSlot = -1; packDone = -1f; packMouse = false; packMsgAge = 99f; packSure = false; packHeld = true;
                packAt = new Vector2Int((bag.W - (bag.Hand != null ? bag.Hand.W : 1)) / 2, (bag.H - (bag.Hand != null ? bag.Hand.H : 1)) / 2);
            }
            packWasOpen = open;
            packCard.localScale = Vector3.one * Mathf.Lerp(0.94f, 1f, Elastic(packGroup.alpha));
            float cell = Mathf.Floor(Mathf.Min(112f, 620f / bag.W, 480f / bag.H));
            packMsgAge += dt;
            packShake = Mathf.MoveTowards(packShake, 0f, dt * 3f);
            packGrid.root.anchoredPosition = new Vector2(GridX + Mathf.Sin(t * 50f) * 8f * packShake, GridY);

            Vector2 mouseCell = default; bool overBag = false;
            var mouse = Mouse.current;
            if (open && mouse != null)
            {
                if (mouse.delta.ReadValue().sqrMagnitude > 0.1f) packMouse = true;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(packArea, mouse.position.ReadValue(), renderThroughCamera ? uiCamera : null, out var l);
                mouseCell = new Vector2(l.x / cell + bag.W * 0.5f, bag.H * 0.5f - l.y / cell);
                if (packMouse)
                {
                    packSlot = -1; overBin = RectTransformUtility.RectangleContainsScreenPoint(binBox, mouse.position.ReadValue(), renderThroughCamera ? uiCamera : null);
                    for (int i = 0; i < sideBox.Length; i++) if (RectTransformUtility.RectangleContainsScreenPoint(sideBox[i], mouse.position.ReadValue(), renderThroughCamera ? uiCamera : null)) packSlot = i;
                }
                overBag = mouseCell.x > -0.5f && mouseCell.y > -0.5f && mouseCell.x < bag.W + 0.5f && mouseCell.y < bag.H + 0.5f;
            }
            if (open) PackInput(loop, bag, dt, mouse, mouseCell);

            // where the hand is: following the mouse, or stepping from cell to cell
            var hand = bag.Hand;
            Vector2 at = packAt; bool away = false;
            if (packMouse && hand != null)
            {
                at = new Vector2(mouseCell.x - hand.W * 0.5f, mouseCell.y - hand.H * 0.5f);
                packAt = new Vector2Int(Mathf.RoundToInt(at.x), Mathf.RoundToInt(at.y));
                away = !overBag;
            }
            else if (packMouse) packAt = new Vector2Int(Mathf.FloorToInt(mouseCell.x), Mathf.FloorToInt(mouseCell.y));
            bool fits = hand != null && bag.Test(hand, packAt.x, packAt.y, out _);
            var hover = hand == null && packSlot < 0 ? bag.At(packAt.x, packAt.y) : hand == null && packSlot < bag.side.Count ? bag.side[packSlot] : null;
            if (hand != null && !packMouse) at = packAt;
            if (hand != null && !packMouse && packSlot >= 0)      // held over a place beside the bag
            {
                at = new Vector2((SideX - GridX) / cell + bag.W * 0.5f - hand.W * 0.5f, bag.H * 0.5f - (sideBox[packSlot].anchoredPosition.y - GridY) / cell - hand.H * 0.5f);
                away = true;
            }
            for (int i = 0; i < sideBox.Length; i++)
            {
                var lies = i < bag.side.Count ? bag.side[i] : null;
                sideGrid[i].DrawOne(lies, 168f, 84f, lies != null && lies == hover);
                sideImg[i].color = i == packSlot && (hand != null || lies != null) ? new Color(0.82f, 0.95f, 0.72f) : Color.white;
            }
            binPop = Mathf.MoveTowards(binPop, 0f, dt * 3f);
            binImg.color = overBin && hand != null ? new Color(1f, 0.8f, 0.74f) : Color.white;
            binBox.localScale = Vector3.one * (1f + 0.1f * binPop * binPop + (overBin && hand != null ? 0.04f : 0f));
            for (int i = 0; i < 4; i++)
            {
                int have = Tackle.I != null ? Tackle.I.Shed[i] : 0;
                ShowFish(matIcon[i], Finds.All[i]);
                matText[i].text = have.ToString();
                matText[i].color = Palette.WithAlpha(Palette.Cocoa, have > 0 ? 1f : 0.45f);
            }
            packGrid.Draw(bag, cell, hand, at, away, fits, hover, t);

            // words
            packTitle.text = Tackle.I != null ? Tackle.I.Now(Tackle.Bag).name : "Your bag";
            packRoom.text = $"{bag.Free} of {bag.Size} squares free" + (bag.TotalCount > 0 ? $"  ·  {bag.TotalCount} fish" : "") + (bag.BoxSize > 0 ? $"  ·  fish box {bag.box.Count}/{bag.BoxSize}" : "");
            var it = hand ?? hover;
            packName.text = it == null ? (bag.items.Count == 0 ? "Empty bag" : "Your catch") : (it.golden ? "Golden " : "") + it.fish.name;
            packName.color = Palette.Cocoa;
            bool asked = it != null && Villager.Missing(it.fish) > 0;
            packWorth.text = it == null ? "" : it.fish.find ? "for building" : $"worth {Num.Short(it.coins)}";
            packInfo.text = it == null ? (bag.items.Count == 0 ? "Everything you catch goes in here." : "Pick something up to move it.") :
                asked ? "<color=#B4442F>One of your neighbours asked for this.</color>" : it.fish.flavor;
            packKeys[0].text = hand != null ? "Put down" : "Pick up";
            foreach (int k in new[] { 1, 2 }) packKeys[k].color = Palette.WithAlpha(Palette.Cocoa, hand != null ? 1f : 0.4f);
            packMsg.text = packMsgAge < 2.6f ? $"{packSay}" : hand != null ? "Put it down, swap it with another, or set it aside." : bag.side.Count > 0 ? "Fish you set aside are safe there. Make room when you like." : "";
            if (packSure && packMsgAge > 2.6f) packSure = false;

            if (packDone >= 0f && open) { packDone -= dt; if (packDone < 0f && bag.Hand == null) loop.CloseBag(); }
        }

        void PackInput(GameLoop loop, Inventory bag, float dt, Mouse mouse, Vector2 mouseCell)
        {
            var nav = Act.Nav;
            if (nav != Vector2Int.zero)
            {
                packMouse = false;
                AudioHub.Play(AudioHub.Tick, 0.25f, 1.5f);
                if (packSlot >= 0)
                {
                    if (nav.x > 0) packSlot = -1; else packSlot = Mathf.Clamp(packSlot - nav.y, 0, Inventory.SideSize - 1);
                    return;
                }
                if (nav.x < 0 && packAt.x <= 0) { packSlot = packAt.y > bag.H / 2 ? 1 : 0; return; }
                int w = bag.Hand != null ? bag.Hand.W : 1, h = bag.Hand != null ? bag.Hand.H : 1;
                packAt = new Vector2Int(Mathf.Clamp(packAt.x + nav.x, 0, Mathf.Max(0, bag.W - w)), Mathf.Clamp(packAt.y - nav.y, 0, Mathf.Max(0, bag.H - h)));
            }
            float wheel = mouse != null ? mouse.scroll.ReadValue().y : 0f;
            int turn = Act.Turn || (mouse != null && mouse.rightButton.wasPressedThisFrame) || wheel < -0.01f ? 1 : wheel > 0.01f ? 3 : 0;
            if (turn != 0 && bag.Hand != null)
            {
                bag.Turn(turn);
                if (!packMouse) packAt = new Vector2Int(Mathf.Clamp(packAt.x, 0, Mathf.Max(0, bag.W - bag.Hand.W)), Mathf.Clamp(packAt.y, 0, Mathf.Max(0, bag.H - bag.Hand.H)));
                AudioHub.Play(AudioHub.Tick, 0.5f, 1.2f);
            }
            bool tip = mouse != null && mouse.leftButton.wasPressedThisFrame && !packHeld && packMouse && overBin;
            if (tip && bag.Hand == null) { PackSay("Pick up a fish, then click the bin.", false); return; }
            if ((Act.LetGo || tip) && bag.Hand != null)
            {
                var f = bag.Hand.fish;
                bool dear = !f.find && (bag.Hand.golden || Inventory.Wanted(f) > 0);
                if (dear && !packSure) { packSure = true; PackSay((tip ? $"Really bin the {f.name}? Click again." : $"Really let the {f.name} go? Press X again."), false); return; }
                packSure = false;
                bag.LetGo();
                binPop = tip ? 1f : 0f;
                if (tip) { AudioHub.Play(AudioHub.Thud, 0.5f, 1.2f); AudioHub.Play(AudioHub.Plop, 0.5f, 0.7f); } else
                AudioHub.Play(AudioHub.Splash, 0.6f, 1.2f);
                PackSay(f.find ? $"You leave the {f.name.ToLower()} on the shore." : tip ? $"The {f.name} goes in the bin." : $"The {f.name} swims off.", false);
                if (packAuto) packDone = 0.7f;
                return;
            }
            // the click that closed the last card must be let go first
            bool down = mouse != null && mouse.leftButton.isPressed;
            bool click = mouse != null && mouse.leftButton.wasPressedThisFrame && !packHeld;
            if (!down) packHeld = false;
            if (click) packMouse = true;
            if (!click && !Act.Confirm) return;
            if (packSlot >= 0)
            {
                bool had = bag.Hand != null;
                if (!bag.UseSide(packSlot)) return;
                AudioHub.Play(AudioHub.Plop, had ? 0.8f : 0.5f, had ? 0.9f : 1.3f); packDone = -1f;
                return;
            }
            if (packMouse && click)
            {
                var hd = bag.Hand;
                packAt = hd != null ? new Vector2Int(Mathf.RoundToInt(mouseCell.x - hd.W * 0.5f), Mathf.RoundToInt(mouseCell.y - hd.H * 0.5f))
                                    : new Vector2Int(Mathf.FloorToInt(mouseCell.x), Mathf.FloorToInt(mouseCell.y));
            }
            if (bag.Hand == null)
            {
                if (bag.PickAt(packAt.x, packAt.y))
                {
                    if (!packMouse) packAt = new Vector2Int(Mathf.Clamp(packAt.x, 0, Mathf.Max(0, bag.W - bag.Hand.W)), Mathf.Clamp(packAt.y, 0, Mathf.Max(0, bag.H - bag.Hand.H)));
                    AudioHub.Play(AudioHub.Plop, 0.5f, 1.3f); packDone = -1f; packAuto = false;
                }
                return;
            }
            if (bag.Place(packAt.x, packAt.y))
            {
                AudioHub.Play(AudioHub.Plop, 0.8f, 0.9f);
                if (bag.Hand != null)
                {
                    if (!packMouse) packAt = new Vector2Int(Mathf.Clamp(packAt.x, 0, Mathf.Max(0, bag.W - bag.Hand.W)), Mathf.Clamp(packAt.y, 0, Mathf.Max(0, bag.H - bag.Hand.H)));
                    PackSay("Swapped. Now find a place for this one.", false);
                }
                else if (packAuto && bag.side.Count == 0) packDone = 0.45f;   // all packed: back to the water by itself
            }
            else PackSay(bag.Free < BagShapes.Count(bag.Hand.Cells) ? "The bag is too full. Let something go, or swap." : "It doesn't fit there.", true);
        }

        // ------------------------------------------------------------------ the little bag on the HUD

        void BuildBag(Transform root)
        {
            bagRect = Rect(root, "Bag", new Vector2(1, 0), new Vector2(1, 0), new Vector2(-36, 30), new Vector2(230, 200));
            bagTray = Bubble(bagRect, "Tray", Palette.Cream, Mid, Mid, Vector2.zero, new Vector2(100, 100), 28);
            var tr = bagTray.rectTransform; tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one; tr.offsetMin = Vector2.zero; tr.offsetMax = Vector2.zero;
            miniGrid = new BagGrid(Rect(bagRect, "Grid", Mid, Mid, new Vector2(0, 2), new Vector2(10, 10)));
            bagOpenGroup = bagTray.gameObject.AddComponent<CanvasGroup>();
            miniGroup = miniGrid.root.gameObject.AddComponent<CanvasGroup>();
            bagRibbon = Bubble(bagRect, "Label", Palette.Cream, new Vector2(1, 1), new Vector2(1, 0.5f), new Vector2(-14, 18), new Vector2(236, 48), 20).rectTransform;
            var cap = KeyCap(bagRibbon, "Key", new Vector2(0, 0.5f), new Vector2(-8, 2), new Vector2(52, 52), out var kt);
            cap.pivot = new Vector2(0, 0.5f); kt.text = "B"; kt.fontSize = 22;
            bagValue = Txt(bagRibbon, "Value", titleFont, 23, Palette.Cocoa, TextAnchor.MiddleCenter, Mid, new Vector2(20, 2), new Vector2(190, 40), 0f);
            bagValue.horizontalOverflow = HorizontalWrapMode.Overflow;
        }

        void OnBagChanged() { bagDirty = true; }
        void OnPackRefused() { PackSay("No room left beside the bag. Find a place for it, or let it go with X.", true); }

        bool bagDirty = true;
        int bagUsed;
        float bagPunch, bagShow, bagOpen;
        Vector2 bagFull = new Vector2(250f, 200f);
        CanvasGroup bagOpenGroup, miniGroup;

        void UpdateBag(GameLoop loop, bool running, float dt, float t)
        {
            bagRect.gameObject.SetActive(running && !fighting);
            var bag = loop.Bag;
            bagPunch = Mathf.MoveTowards(bagPunch, 0f, dt * 2.2f);
            bagRect.localScale = Vector3.one * (1f + 0.08f * bagPunch * bagPunch);
            // only the little label, until something goes in or out: then the bag shows itself for a while
            bagShow -= dt;
            bagOpen = Mathf.MoveTowards(bagOpen, bagShow > 0f ? 1f : 0f, dt * 4f);
            float k = Mathf.SmoothStep(0f, 1f, bagOpen);
            bagRect.sizeDelta = new Vector2(Mathf.Lerp(236f, bagFull.x, k), Mathf.Lerp(6f, bagFull.y, k));
            bagOpenGroup.alpha = k; miniGroup.alpha = Mathf.Clamp01(k * 3f - 2f);
            if (!running || !bagDirty) return;
            bagDirty = false;
            float cell = bag.W <= 5 ? 36f : bag.W <= 7 ? 32f : 28f;
            bagFull = new Vector2(Mathf.Max(250f, bag.W * cell + 44f), bag.H * cell + 52f);
            miniGrid.Draw(bag, cell);
            if (bag.Used != bagUsed) { bagPunch = 1f; bagUsed = bag.Used; bagShow = 6f; }
            bagValue.text = (bag.IsFull ? "Bag full" : $"{bag.Free} free") + (bag.box.Count + bag.side.Count > 0 ? $" +{bag.box.Count + bag.side.Count}" : "");
        }
    }
}
