using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace LanternCove
{
    /// What a stall (or a page of the gear window) is about. Rods is the workbench page: the basket
    /// stall and the carpenter both open it.
    public enum ZoneKind { Rods, Bags, Bait, Shack, Boat }

    /// A stall on the village square. Nobody stands behind the counter, only a price list and a
    /// honesty box: walk up, press E, take what you need, leave a coin.
    /// The builder places the stalls (CoveSceneBuilder.BuildSquare).
    public class MarketZone : MonoBehaviour
    {
        public ZoneKind kind;
        public float radius = 2.4f;
        public Vector3 standAt = new Vector3(0f, 0f, 2f);   // local: in front of the counter
        public Color color = Color.white;
        public Font font;

        public static readonly List<MarketZone> All = new List<MarketZone>();
        /// The stall you are standing at, or null.
        public static MarketZone Current { get; private set; }
        public static bool InShop => Current != null;
        /// The page a stall asked the shop to open on (HudView reads it once).
        public static ZoneKind? OpenOn;

        public static string Title(ZoneKind k) => k switch
        {
            ZoneKind.Rods => "Workbench",
            ZoneKind.Bags => "Basket Stall",
            ZoneKind.Boat => "Boatyard",
            _ => "Workbench",
        };

        public static string Tab(ZoneKind k) => k switch
        {
            ZoneKind.Boat => "Boat", _ => "Workbench",
        };

        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); if (Current == this) Current = null; }
        void Start() { if (kind != ZoneKind.Boat) BuildSign(); }   // the boatyard has Tilda

        /// A painted board on the front of the counter. It stays put; it doesn't float or spin.
        void BuildSign()
        {
            var go = new GameObject("Sign", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 0.6f, 0.79f);
            go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);   // readable from in front
            go.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            go.GetComponent<CanvasScaler>().dynamicPixelsPerUnit = 3f;
            var rt = (RectTransform)go.transform;
            rt.sizeDelta = new Vector2(440, 150);
            rt.localScale = Vector3.one * 0.0046f;

            var bg = new GameObject("Board", typeof(RectTransform), typeof(Image));
            bg.transform.SetParent(rt, false);
            var img = bg.GetComponent<Image>();
            img.sprite = UiArt.Bubble(30); img.type = Image.Type.Sliced; img.color = Palette.Cream; img.raycastTarget = false;
            var br = (RectTransform)bg.transform;
            br.anchorMin = Vector2.zero; br.anchorMax = Vector2.one; br.offsetMin = Vector2.zero; br.offsetMax = Vector2.zero;
            Label(rt, Title(kind), 58, new Vector2(0, 20), Palette.Cocoa);
            Label(rt, "take one, leave a coin", 28, new Vector2(0, -36), Palette.WithAlpha(Palette.Cocoa, 0.75f));
        }

        void Label(Transform parent, string text, int size, Vector2 pos, Color c)
        {
            var go = new GameObject("Text", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            t.font = font != null ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.fontSize = size; t.text = text; t.color = c;
            t.alignment = TextAnchor.MiddleCenter;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.raycastTarget = false;
            var rt = (RectTransform)go.transform;
            rt.anchoredPosition = pos; rt.sizeDelta = new Vector2(420, 80);
        }

        void Update()
        {
            var player = PlayerController.I;
            bool near = false;
            if (player != null)
            {
                var d = player.transform.position - transform.TransformPoint(standAt);
                near = new Vector2(d.x, d.z).sqrMagnitude < radius * radius && Mathf.Abs(d.y) < 3f;
            }
            if (near) Current = this;
            else if (Current == this) Current = null;
            if (GameLoop.I == null || GameLoop.I.State != RunState.Running || Current != this || (Boat.I != null && Boat.I.Aboard) || !Hand.Use(Hand.Thing.Zone)) return;
            if (kind == ZoneKind.Boat && Boat.I != null)
            {
                // the boat first: raise, mend or fetch her. Then the plans.
                var isle = Isles.At(transform.position); var need = Boat.I.Needs(isle);
                if (need != Boat.Service.None)
                {
                    long price = Boat.I.Price(need); var keeper = Villager.Named(isle.keeper);
                    if (Boat.I.Serve(isle)) keeper?.Tell(need == Boat.Service.Mend ? "There. Good as new. Try not to hit anything." : need == Boat.Service.Fetch ? "Here she is. I tied her up by the dock." : "Up she comes! Bit wet. She'll float.");
                    else { keeper?.Tell($"That's {price} coins, friend. Catch a few fish off the dock, then come back."); AudioHub.Play(AudioHub.Tick, 0.6f, 0.6f); }
                    return;
                }
            }
            Open();
        }

        /// What E does at this boatyard, when the boat needs something.
        public string Offer
        {
            get
            {
                if (kind != ZoneKind.Boat || Boat.I == null) return null;
                var s = Boat.I.Needs(Isles.At(transform.position));
                if (s == Boat.Service.None) return null;
                return (s == Boat.Service.Raise ? "Raise your boat" : s == Boat.Service.Fetch ? "Have your boat brought here" : "Mend the boat") + $"  ·  {Boat.I.Price(s)} coins";
            }
        }

        public void Open()
        {
            var loop = GameLoop.I; var fc = FishingController.I;
            if (loop == null || loop.State != RunState.Running || (fc != null && fc.State != FishState.Idle)) return;
            OpenOn = kind;
            loop.OpenTree();
            AudioHub.Play(AudioHub.Tick, 0.8f, 1.2f);
        }
    }
}
