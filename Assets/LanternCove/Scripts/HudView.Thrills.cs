using UnityEngine;
using UnityEngine.UI;

namespace LanternCove
{
    /// A dark chip under the clock when a legend is up. (The fish Barnaby fancies is marked in the journal.)
    public partial class HudView
    {
        RectTransform legendRect;
        CanvasGroup legendGroup;
        Text legendText;

        static readonly Color LegendInk = new Color(0.12f, 0.1f, 0.17f);

        void BuildThrills(Transform root)
        {
            // The legend chip: under the clock, only while a legend is up.
            legendRect = Rect(root, "Legend", new Vector2(1, 1), new Vector2(1, 1), new Vector2(-36, -122), new Vector2(430, 74));
            legendGroup = legendRect.gameObject.AddComponent<CanvasGroup>();
            legendGroup.blocksRaycasts = false;
            legendGroup.alpha = 0f;
            Bubble(legendRect, "Panel", LegendInk, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(430, 74), 24);
            legendText = Txt(legendRect, "Text", font, 19, Palette.Cream, TextAnchor.MiddleLeft, new Vector2(0, 0.5f), new Vector2(22, 0), new Vector2(390, 66), 0f);
            legendText.rectTransform.pivot = new Vector2(0, 0.5f);
        }

        void UpdateThrills(GameLoop loop, bool running, float dt, float t)
        {
            var th = Thrills.I;
            var fc = FishingController.I;
            if (th == null) return;

            // Legend chip
            var lg = Legends.I;
            bool legendUp = false && running && lg != null && lg.Active != null && !fighting;   // the shadow on the water says it (2026-12-23)
            legendGroup.alpha = Mathf.MoveTowards(legendGroup.alpha, legendUp ? 0.95f : 0f, dt * 2f);
            if (legendUp)
            {
                var d = lg.Active;
                legendText.text = $"{(lg.Caught.Contains(d.id) ? d.name : "Something huge")} circles in {d.place}\n<size=15>Cast onto its shadow.</size>";
                legendRect.localEulerAngles = Vector3.zero;
            }
        }
    }
}
