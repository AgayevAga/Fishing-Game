using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace LanternCove
{
    /// The gear window: the workbench (HudView.Bench), and the boat. A stall on the
    /// square opens its own page; U opens it anywhere to look. Buying needs a stall, Barnaby's included.
    public partial class HudView
    {
        static readonly ZoneKind[] ShopKinds = { ZoneKind.Rods, ZoneKind.Boat };

        CanvasGroup shopGroup;
        RectTransform shopCard;
        Image shopRibbon;
        Text shopTitle, shopCoins, shopMsgText;
        ZoneKind shopKind = ZoneKind.Rods;
        RectTransform[] tabRect; Image[] tabBg; Text[] tabText;
        float buyPop;

        bool shopWasOpen;
        string shopMsg = ""; float shopMsgAge = 99f; Color shopMsgColor;
        static Color ShopColor(ZoneKind k) => k switch
        {
            ZoneKind.Rods => Palette.WaterDeep,
            ZoneKind.Boat => new Color(0.2f, 0.55f, 0.6f),
            ZoneKind.Bags => new Color(0.24f, 0.6f, 0.28f),
            _ => Palette.Roof,
        };

        static readonly Vector2 Top = new Vector2(0.5f, 1f), Mid = new Vector2(0.5f, 0.5f);

        void BuildShop(Transform root)
        {
            var go = new GameObject("TackleShop", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            go.transform.SetParent(root, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            var dim = go.GetComponent<Image>();
            dim.color = Palette.WithAlpha(Palette.Shadow, 0.4f);
            dim.raycastTarget = false;
            shopGroup = go.GetComponent<CanvasGroup>();
            shopGroup.alpha = 0f;
            shopGroup.blocksRaycasts = false;

            shopCard = Bubble(rt, "Card", Palette.Cream, Mid, Mid, new Vector2(0, -16), new Vector2(1240, 730), 44).rectTransform;
            shopRibbon = Bubble(shopCard, "Ribbon", Palette.WaterDeep, Top, Mid, Vector2.zero, new Vector2(460, 86), 33);
            shopTitle = Txt(shopRibbon.transform, "Title", titleFont, 50, Palette.Cream, TextAnchor.MiddleCenter, Mid, new Vector2(0, 6), new Vector2(460, 70), 4.5f);
            shopCoins = Txt(shopCard, "Coins", titleFont, 30, Palette.Cocoa, TextAnchor.MiddleRight, new Vector2(1, 1), new Vector2(-40, -44), new Vector2(360, 40), 0f);
            shopCoins.rectTransform.pivot = new Vector2(1, 0.5f);
            shopCoins.horizontalOverflow = HorizontalWrapMode.Overflow;
            // pages
            int nt = ShopKinds.Length;
            tabRect = new RectTransform[nt]; tabBg = new Image[nt]; tabText = new Text[nt];
            for (int i = 0; i < nt; i++)
            {
                var tb = Bubble(shopCard, "Tab" + i, Color.white, Top, Mid, new Vector2((i - (nt - 1) * 0.5f) * 215, -82), new Vector2(202, 50), 22);
                tabRect[i] = tb.rectTransform; tabBg[i] = tb;
                tabText[i] = Txt(tb.transform, "Text", titleFont, 24, Palette.Cocoa, TextAnchor.MiddleCenter, Mid, new Vector2(0, 2), new Vector2(196, 40), 0f);
                tabText[i].text = $"<size=16>{i + 1}</size>  " + MarketZone.Tab(ShopKinds[i]);
            }

            shopMsgText = Txt(shopCard, "Msg", font, 22, Palette.Cocoa, TextAnchor.MiddleCenter, Top, new Vector2(-235, -660), new Vector2(720, 34), 0f);
            BuildBench();
            go.SetActive(false);
        }

        bool InMarket => Tackle.AtStall;

        void UpdateShop(GameLoop loop, float dt, float t)
        {
            bool open = loop.State == RunState.Tree;
            // each opening, even while the last one fades out, and a stall opened while another page shows
            bool wasHidden = open && (!shopWasOpen || MarketZone.OpenOn != null);
            shopWasOpen = open;
            shopGroup.alpha = Mathf.MoveTowards(shopGroup.alpha, open ? 1f : 0f, dt * 7f);
            shopGroup.gameObject.SetActive(shopGroup.alpha > 0.001f);
            if (!shopGroup.gameObject.activeSelf) return;
            shopCard.localScale = Vector3.one * Mathf.Lerp(0.94f, 1f, Elastic(shopGroup.alpha));
            var gear = Tackle.I;
            if (gear == null) return;
            if (wasHidden)
            {
                // finds you carry go to the chest as you walk up
                if (InMarket && loop.StoreFinds() > 0) ShopSay("Your finds are in the chest.", true);
                var on = MarketZone.OpenOn; MarketZone.OpenOn = null;
                if (on == ZoneKind.Bags) { shopKind = ZoneKind.Rods; BenchPage(false); benchSel = Tackle.Bag; }        // the basket stall
                else if (on == ZoneKind.Shack) { shopKind = ZoneKind.Rods; BenchPage(false); if (benchSel == Tackle.Bag) benchSel = Tackle.RodLine; }   // the carpenter
                else if (on != null) shopKind = on.Value;
                if (shopMsgAge > 0f) shopMsgAge = 99f;
            }
            shopMsgAge += dt;

            // ---- input
            if (open && Time.frameCount > 2)
            {
                var nav = Act.Nav;
                var kb = Keyboard.current;
                if (kb != null)
                    for (int i = 0; i < ShopKinds.Length; i++)
                        if (kb[(Key)((int)Key.Digit1 + i)].wasPressedThisFrame) SwitchShop(ShopKinds[i]);
                if (nav.x != 0)
                {
                    SwitchShop(ShopKinds[(System.Array.IndexOf(ShopKinds, shopKind) + nav.x + ShopKinds.Length) % ShopKinds.Length]);
                }
                var mouse = Mouse.current;
                if (mouse != null)
                {
                    Vector2 mp = mouse.position.ReadValue();
                    bool pressed = mouse.leftButton.wasPressedThisFrame;
                    var cam = renderThroughCamera ? uiCamera : null;
                    bool Over(RectTransform r) => r.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(r, mp, cam);
                    for (int i = 0; i < ShopKinds.Length; i++) if (Over(tabRect[i]) && pressed) SwitchShop(ShopKinds[i]);
                }
            }

            // ---- frame: title, colour, tabs
            var kc = ShopColor(shopKind);
            shopRibbon.color = kc;
            shopTitle.text = MarketZone.Title(shopKind);
            shopCoins.text = $"<size=22>coins</size> {Num.Short(loop.Coins)}";
            for (int i = 0; i < ShopKinds.Length; i++)
            {
                bool sel = ShopKinds[i] == shopKind;
                tabBg[i].color = sel ? ShopColor(ShopKinds[i]) : Color.white;
                tabText[i].color = sel ? Palette.Cream : Palette.Cocoa;
            }
            benchRoot.gameObject.SetActive(true);
            BenchPage(shopKind == ZoneKind.Boat); UpdateBench(loop, open && !wasHidden, dt);
        }

        void SwitchShop(ZoneKind k)
        {
            if (k == shopKind) return;
            shopKind = k; shopMsgAge = 99f;
            AudioHub.Play(AudioHub.Tick, 0.5f, 1.3f);
        }

        void ShopSay(string msg, bool good)
        {
            shopMsg = msg; shopMsgAge = 0f;
            shopMsgColor = good ? new Color(0.2f, 0.55f, 0.18f) : Palette.Danger;
            if (!good) AudioHub.Play(AudioHub.Tick, 0.6f, 0.5f);
        }

        void Bought()
        {
            buyPop = 1f;
            coinPunch = 1f;
            AudioHub.Play(AudioHub.Chime, 0.7f, 1.2f);
        }
    }
}
