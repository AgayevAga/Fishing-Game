using UnityEngine;
using UnityEngine.UI;

namespace LanternCove
{
    /// Barnaby's compass (a strip at the top: N E S W, nothing more, once you have it, Chapter.HasCompass) and the sea chart you see when you look at the map table in the village.
    public partial class HudView
    {
        RectTransform compassRect;
        CanvasGroup compassGroup;
        readonly Text[] compassMarks = new Text[8];
        static readonly string[] MarkNames = { "N", "NE", "E", "SE", "S", "SW", "W", "NW" };
        const float CompassWidth = 560f, CompassSpan = 180f;

        RectTransform windArrow; readonly System.Collections.Generic.List<Text> chartNames = new System.Collections.Generic.List<Text>(); Text windText; Image windImg; GameObject windBox;
        RectTransform chartRect, chartYou;
        CanvasGroup chartGroup;

        void BuildCompass(Transform root)
        {
            compassRect = Rect(root, "Compass", new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -26), new Vector2(CompassWidth, 46));
            compassGroup = compassRect.gameObject.AddComponent<CanvasGroup>();
            compassGroup.alpha = 0f; compassGroup.blocksRaycasts = false;
            var strip = Bubble(compassRect, "Strip", Palette.WithAlpha(Palette.Cream, 0.92f), Mid, Mid, Vector2.zero, new Vector2(CompassWidth, 46), 22);
            strip.gameObject.AddComponent<RectMask2D>();
            for (int i = 0; i < 8; i++)
            {
                bool main = i % 2 == 0;
                compassMarks[i] = Txt(strip.transform, MarkNames[i], titleFont, main ? 28 : 19, i == 0 ? Palette.Roof : Palette.WithAlpha(Palette.Cocoa, main ? 1f : 0.6f),
                    TextAnchor.MiddleCenter, Mid, new Vector2(0, 2), new Vector2(60, 40), 0f);
                compassMarks[i].text = MarkNames[i];
            }
            Img(compassRect, "Tick", UiArt.Diamond(), Palette.Cocoa, new Vector2(0.5f, 0), Mid, new Vector2(0, -4), new Vector2(14, 14));
            // the wind, at sea: which way it blows, seen from where you look
            windBox = Bubble(compassRect, "Wind", Palette.WithAlpha(Palette.Cream, 0.92f), Mid, Mid, new Vector2(CompassWidth * 0.5f + 112f, 0), new Vector2(204, 46), 22).gameObject;
            windText = Txt(windBox.transform, "Text", titleFont, 19, Palette.Cocoa, TextAnchor.MiddleLeft, new Vector2(0, 0.5f), new Vector2(16, 2), new Vector2(140, 30), 0f);
            windImg = Img(windBox.transform, "Arrow", UiArt.Arrow(), Palette.Good, Mid, Mid, new Vector2(78, 0), new Vector2(36, 36)); windArrow = windImg.rectTransform;
        }

        /// The sea chart close up, when you look at the map table (MapTable.cs). On the story canvas.
        void BuildMapView(Transform layer)
        {
            chartRect = Rect(layer, "Chart", Mid, Mid, new Vector2(0, 10), new Vector2(1380, 908));
            chartGroup = chartRect.gameObject.AddComponent<CanvasGroup>();
            chartGroup.alpha = 0f; chartGroup.blocksRaycasts = false;
            var dim = Rect(chartRect, "Dim", Mid, Mid, Vector2.zero, new Vector2(4000, 3000)).gameObject.AddComponent<Image>();
            dim.color = new Color(0f, 0f, 0f, 0.55f); dim.raycastTarget = false;
            Bubble(chartRect, "Frame", new Color(0.45f, 0.3f, 0.2f), Mid, Mid, Vector2.zero, new Vector2(1380, 908), 30);
            var img = Rect(chartRect, "Paper", Mid, Mid, Vector2.zero, new Vector2(1340, 868)).gameObject.AddComponent<RawImage>();
            img.raycastTarget = false;
            img.texture = MapArt.Chart;
            var paper = img.rectTransform;
            foreach (var (name, uv) in MapArt.Labels())
            {
                var t = Txt(paper, name, titleFont, name == "Stormy waters" ? 30 : 34, new Color(0.3f, 0.2f, 0.15f), TextAnchor.MiddleCenter, new Vector2(0, 0), new Vector2(uv.x * 1340f, uv.y * 868f), new Vector2(400, 44), 0f);
                t.horizontalOverflow = HorizontalWrapMode.Overflow;
                t.text = name; t.color = new Color(0.3f, 0.2f, 0.15f);
                if (name == "Stormy waters") t.color = new Color(0.25f, 0.24f, 0.32f);
                chartNames.Add(t);
            }
            chartYou = Img(paper, "You", UiArt.Arrow(), Palette.Roof, new Vector2(0, 0), Mid, Vector2.zero, new Vector2(40, 40)).rectTransform;
            Txt(chartRect, "Foot", font, 22, Palette.Cream, TextAnchor.MiddleCenter, new Vector2(0.5f, 0), new Vector2(0, -34), new Vector2(900, 34), 3f).text = "E or Esc: put the map down";
        }

        void UpdateCompass(bool running, float dt)
        {
            var ch = Chapter.I; var pc = PlayerController.I;
            Transform eye = uiCamera != null ? uiCamera.transform : pc != null ? pc.transform : null;
            bool calm = running && !fighting && !CardUp && eye != null;

            // ---- compass
            bool hasCompass = calm && ch != null && ch.HasCompass;
            compassGroup.alpha = Mathf.MoveTowards(compassGroup.alpha, hasCompass ? 1f : 0f, dt * 4f);
            if (compassGroup.alpha > 0.001f && eye != null)
            {
                float yaw = eye.eulerAngles.y;
                for (int i = 0; i < 8; i++)
                {
                    float d = Mathf.DeltaAngle(yaw, i * 45f);
                    // the letters fade before the paper ends, so none is ever cut in half
                    float edge = Mathf.InverseLerp(CompassWidth * 0.5f - 24f, CompassWidth * 0.5f - 64f, Mathf.Abs(d) / CompassSpan * CompassWidth);
                    var ink = compassMarks[i].color; ink.a = (i % 2 == 0 ? 1f : 0.6f) * edge; compassMarks[i].color = ink; compassMarks[i].enabled = edge > 0.02f;
                    compassMarks[i].rectTransform.anchoredPosition = new Vector2(d / CompassSpan * CompassWidth, 2f);
                }
                var boat = Boat.I; var w = Weather.I;
                bool blow = boat != null && boat.Aboard && w != null;
                windBox.SetActive(blow);
                if (blow)
                {
                    float to = Mathf.Atan2(w.WindDir.x, w.WindDir.y) * Mathf.Rad2Deg;
                    windArrow.localEulerAngles = new Vector3(0, 0, 90f - Mathf.DeltaAngle(yaw, to));
                    windImg.color = boat.Tail > 0.3f ? Palette.Good : boat.Tail < -0.3f ? Palette.Danger : Palette.Cocoa;
                    windText.text = boat.Tail > 0.3f ? "wind helps" : boat.Tail < -0.3f ? "against you" : "side wind";
                }
            }

            // ---- the sea chart from the map table
            bool chart = MapTable.Open;
            chartGroup.alpha = Mathf.MoveTowards(chartGroup.alpha, chart ? 1f : 0f, dt * 5f);
            chartRect.gameObject.SetActive(chartGroup.alpha > 0.001f);
            if (chart && pc != null && eye != null)
            {
                foreach (var t in chartNames) t.enabled = MapArt.Knows(t.text);
                var uv = MapArt.ToUv(pc.transform.position);
                chartYou.anchoredPosition = new Vector2(uv.x * 1340f, uv.y * 868f);
                chartYou.localEulerAngles = new Vector3(0, 0, 90f - eye.eulerAngles.y);
                chartRect.localScale = Vector3.one * Mathf.Lerp(0.92f, 1f, chartGroup.alpha) * Mathf.Min(1f, ((RectTransform)chartRect.parent).rect.height / 1010f);
            }
        }
    }
}
