using UnityEngine;
using UnityEngine.UI;

namespace LanternCove
{
    /// What you see over the picture while you ride (SharkRide): the air bar, one key and one word, somebody's voice, the picture closing in,
    /// and the fades. It has its own canvas; the rest of the HUD is put away meanwhile and comes back for the pause menu.
    public partial class HudView
    {
        const float AirWidth = 380f;
        Canvas airCanvas; CanvasGroup airGroup, airHint, airSay; RectTransform airFill, airRect, airKey, airHintRect; Image airBar, airDark, airKnock, airVeil; Text airKeyText, airWord, airWho, airLine; float airShown = 1f, airPop, airWas = 1f; bool airHid; string airWasKey = "";

        void BuildAir()
        {
            var go = new GameObject("Air Canvas", typeof(Canvas), typeof(CanvasScaler)); go.transform.SetParent(transform, false); airCanvas = go.GetComponent<Canvas>(); var main = canvasRect.GetComponent<Canvas>(); airCanvas.renderMode = main.renderMode; airCanvas.worldCamera = main.worldCamera; airCanvas.planeDistance = main.planeDistance; airCanvas.sortingOrder = main.sortingOrder - 1;
            var sc = go.GetComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = 0.5f; var root = go.transform;
            Image Full(string n, Sprite s, Color c) { var i = Img(root, n, s, c, Vector2.zero, Mid, Vector2.zero, Vector2.zero); var r = i.rectTransform; r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = Vector2.one * -40f; r.offsetMax = Vector2.one * 40f; return i; }
            airDark = Full("Dark", UiArt.Vignette(), Color.clear); airKnock = Full("Knock", UiArt.Vignette(), Color.clear); airVeil = Full("Veil", null, Color.clear);
            airRect = Rect(root, "Air", new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -30), new Vector2(500, 70)); airGroup = airRect.gameObject.AddComponent<CanvasGroup>(); airGroup.alpha = 0f; Bubble(airRect, "Panel", Palette.Cream, Mid, Mid, Vector2.zero, new Vector2(500, 70), 30);
            // three bubbles, the smallest on top: air
            foreach (var b in new[] { new Vector3(-208, -5, 34), new Vector3(-186, 13, 20), new Vector3(-216, 20, 13) }) { Img(airRect, "Rim", UiArt.Dot(), Palette.Cocoa, Mid, Mid, new Vector2(b.x, b.y), Vector2.one * (b.z + 7f)); Img(airRect, "Air", UiArt.Dot(), new Color(0.6f, 0.88f, 0.96f), Mid, Mid, new Vector2(b.x, b.y), Vector2.one * b.z); }
            var track = Img(airRect, "Track", UiArt.Track(18), TrackTint, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(92, 0), new Vector2(AirWidth, 38)); track.type = Image.Type.Sliced; airBar = Img(track.transform, "Fill", UiArt.Bubble(11, 3, 4, 0), Color.white, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(4, 0), new Vector2(28, 30)); airBar.type = Image.Type.Sliced; airFill = airBar.rectTransform;
            airHintRect = Rect(root, "Hint", new Vector2(0.5f, 0), Mid, new Vector2(0, 300), new Vector2(560, 80)); airHint = airHintRect.gameObject.AddComponent<CanvasGroup>(); airHint.alpha = 0f; airKey = KeyCap(airHintRect, "Key", new Vector2(0.5f, 0.5f), new Vector2(-170, 0), new Vector2(150, 62), out airKeyText); airWord = Txt(airHintRect, "Word", titleFont, 36, Palette.Cream, TextAnchor.MiddleLeft, Mid, new Vector2(120, 2), new Vector2(380, 56), 4f); airWord.horizontalOverflow = HorizontalWrapMode.Overflow;
            var say = Rect(root, "Say", new Vector2(0.5f, 0), Mid, new Vector2(0, 190), new Vector2(820, 92)); airSay = say.gameObject.AddComponent<CanvasGroup>(); airSay.alpha = 0f; Bubble(say, "Panel", Palette.Cream, Mid, Mid, Vector2.zero, new Vector2(820, 92), 30);
            airWho = Txt(say, "Who", titleFont, 20, Palette.Roof, TextAnchor.MiddleCenter, new Vector2(0.5f, 1), new Vector2(0, -8), new Vector2(780, 28), 0f); airLine = Txt(say, "Text", titleFont, 27, Palette.Cocoa, TextAnchor.MiddleCenter, Mid, new Vector2(0, -8), new Vector2(790, 44), 0f); airCanvas.enabled = false;
        }

        void UpdateAir(float dt, float t)
        {
            bool on = SharkRide.On, busy = on || SharkRide.Veil > 0.001f; bool going = GameLoop.I != null && (GameLoop.I.State == RunState.Running || GameLoop.I.State == RunState.Cutscene);
            if (!on && going) SharkRide.Veil = Mathf.MoveTowards(SharkRide.Veil, 0f, dt / 0.8f);
            bool hide = on && going; if (hide != airHid) { airHid = hide; canvasRect.GetComponent<Canvas>().enabled = !hide; } if (airCanvas.enabled != busy) airCanvas.enabled = busy; if (!busy) return;
            airVeil.color = new Color(SharkRide.VeilColor.r, SharkRide.VeilColor.g, SharkRide.VeilColor.b, SharkRide.Veil); float beat = SharkRide.Dark > 0.4f ? 0.05f * Mathf.Sin(t * 7f) : 0f, dark = on ? Mathf.Clamp01(SharkRide.Dark + beat) : 0f; airDark.color = new Color(0.01f, 0.015f, 0.05f, dark); airDark.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.6f, 1f, dark); airKnock.color = new Color(0.95f, 0.98f, 1f, SharkRide.Knocked * 0.4f);
            airGroup.alpha = Mathf.MoveTowards(airGroup.alpha, on && SharkRide.ShowAir ? 1f : 0f, dt * 3f); float a = SharkRide.Air; if (a > airWas + 0.15f) airPop = 1f; airWas = a; airPop = Mathf.MoveTowards(airPop, 0f, dt * 1.6f); airShown = Mathf.Lerp(airShown, a, 1f - Mathf.Exp(-9f * dt)); airFill.sizeDelta = new Vector2(Mathf.Max(28f, (AirWidth - 8f) * airShown), 30f); airBar.enabled = airShown > 0.01f;
            bool low = a < 0.28f; airBar.color = low ? Color.Lerp(Palette.Danger, Palette.Lantern, 0.5f + 0.5f * Mathf.Sin(t * 10f)) : new Color(0.42f, 0.8f, 0.94f); airRect.localScale = Vector3.one * (1f + 0.12f * Mathf.Sin(airPop * Mathf.PI) + (low ? 0.02f * Mathf.Sin(t * 10f) : 0f));
            string key = on ? SharkRide.HintKey : ""; airHint.alpha = Mathf.MoveTowards(airHint.alpha, key.Length > 0 ? 1f : 0f, dt * 6f); if (key.Length > 0) { if (key != airWasKey) { airKeyText.text = key; airWord.text = SharkRide.HintWord; float wide = key.Length > 5 ? 200f : key.Length > 1 ? 130f : 72f; airKey.sizeDelta = new Vector2(wide, 62f); airWord.rectTransform.anchoredPosition = new Vector2(120f + Mathf.Max(0f, wide - 80f), 2f); } airHintRect.localScale = Vector3.one * (1f + 0.04f * Mathf.Sin(t * 6f)); } airWasKey = key;
            var fc = FishingController.I; bool said = on && fc != null && Time.time - fc.ShoutAt < 4f; airSay.alpha = Mathf.MoveTowards(airSay.alpha, said ? 1f : 0f, dt * 5f); if (said) { airWho.text = fc.Caller; airLine.text = fc.Shout; }
        }
    }
}
