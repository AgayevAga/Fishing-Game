using UnityEngine;
using UnityEngine.UI;

namespace LanternCove
{
    /// What the islands add to the HUD: how the hull holds (only while she is hurt) and the open chest.
    public partial class HudView
    {
        RectTransform hullRect, hullFill;
        Image hullFillImg;
        CanvasGroup hullGroup, chestGroup;
        RectTransform chestRect;
        readonly Image[] chestIcon = new Image[4];
        readonly Text[] chestText = new Text[4];

        void BuildIsles(Transform root)
        {
            hullRect = Rect(root, "Hull", new Vector2(1, 1), new Vector2(1, 1), new Vector2(-36, -112), new Vector2(282, 48));
            hullGroup = hullRect.gameObject.AddComponent<CanvasGroup>(); hullGroup.alpha = 0f; hullGroup.blocksRaycasts = false;
            var pill = Bubble(hullRect, "Panel", Palette.Cream, Mid, Mid, Vector2.zero, new Vector2(282, 48), 22);
            Icon(pill.transform, "Boat", UiArt.Bobber(), new Vector2(0, 0.5f), new Vector2(30, 1), new Vector2(40, 40));
            hullText = Txt(pill.transform, "Text", titleFont, 20, Palette.Cocoa, TextAnchor.MiddleLeft, new Vector2(0, 0.5f), new Vector2(54, 2), new Vector2(70, 30), 0f);
            hullText.rectTransform.pivot = new Vector2(0, 0.5f); hullText.text = "Boat";
            TrackBar(pill.transform, "Bar", new Vector2(1, 0.5f), new Vector2(-16, 0), new Vector2(150, 20), Palette.Good, out hullFill, out hullFillImg);

            chestRect = Rect(root, "Chest", Mid, Mid, new Vector2(0, -150), new Vector2(620, 170));
            chestGroup = chestRect.gameObject.AddComponent<CanvasGroup>(); chestGroup.alpha = 0f; chestGroup.blocksRaycasts = false;
            Bubble(chestRect, "Panel", Palette.Cream, Mid, Mid, Vector2.zero, new Vector2(620, 150), 34);
            var rib = Bubble(chestRect, "Ribbon", Palette.WaterDeep, new Vector2(0.5f, 1), Mid, new Vector2(0, -8), new Vector2(300, 56), 24);
            Txt(rib.transform, "Title", titleFont, 30, Palette.Cream, TextAnchor.MiddleCenter, Mid, new Vector2(0, 4), new Vector2(300, 46), 3.5f).text = "Your chest";
            for (int i = 0; i < 4; i++)
            {
                chestIcon[i] = Icon(chestRect, "Icon" + i, UiArt.Star(), Mid, new Vector2(-240 + i * 146, -8), new Vector2(82, 82)).GetComponent<Image>();
                chestText[i] = Txt(chestRect, "N" + i, titleFont, 34, Palette.Cocoa, TextAnchor.MiddleLeft, Mid, new Vector2(-192 + i * 146, -8), new Vector2(70, 46), 0f);
                chestText[i].rectTransform.pivot = new Vector2(0, 0.5f);
            }
        }
        Text hullText;

        void UpdateIsles(bool running, float dt, float t)
        {
            var b = Boat.I;
            bool hurt = running && !fighting && b != null && b.Aboard && b.Health < 0.97f;
            hullGroup.alpha = Mathf.MoveTowards(hullGroup.alpha, hurt ? 1f : 0f, dt * 4f);
            if (hurt)
            {
                SetFill(hullFill, b.Health);
                hullFillImg.color = b.Health > 0.55f ? Palette.Good : b.Health > 0.28f ? Palette.Lantern : Palette.Danger;
                float p = Mathf.Clamp01(1f - b.HealthAge * 1.6f);
                hullRect.localScale = Vector3.one * (1f + 0.12f * p); hullRect.localEulerAngles = new Vector3(0, 0, Mathf.Sin(t * 42f) * 4f * p);
            }
            bool open = running && Chest.Opened != null;
            chestGroup.alpha = Mathf.MoveTowards(chestGroup.alpha, open ? 1f : 0f, dt * 7f);
            chestRect.localScale = Vector3.one * Mathf.Lerp(0.85f, 1f, Elastic(chestGroup.alpha));
            if (!open || Tackle.I == null) return;
            for (int i = 0; i < 4; i++) { ShowFish(chestIcon[i], Finds.All[i]); chestText[i].text = Tackle.I.Shed[i].ToString(); }
        }
    }
}
