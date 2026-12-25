using UnityEngine;
using UnityEngine.UI;

namespace LanternCove
{
    /// The bar at the top while you fight the Dune Worm: how tired it is. Three parts for its three stages;
    /// when it is full the worm is worn out, and only then can you catch it.
    public partial class HudView
    {
        const float BossWidth = 520f;
        RectTransform bossRect, bossFill;
        CanvasGroup bossGroup;
        Image bossBar, bossIcon;
        Text bossText;
        float bossShown;

        void BuildBoss(Transform root)
        {
            bossRect = Rect(root, "Boss", new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -26), new Vector2(720, 104));
            bossGroup = bossRect.gameObject.AddComponent<CanvasGroup>(); bossGroup.alpha = 0f; bossGroup.blocksRaycasts = false;
            Bubble(bossRect, "Panel", Palette.Cream, Mid, Mid, Vector2.zero, new Vector2(720, 104), 30);
            bossIcon = Icon(bossRect, "Worm", UiArt.Fish(), new Vector2(0, 0.5f), new Vector2(68, 2), new Vector2(104, 104)).GetComponent<Image>();
            bossText = Txt(bossRect, "Name", titleFont, 27, Palette.Cocoa, TextAnchor.MiddleLeft, new Vector2(0, 1), new Vector2(136, -28), new Vector2(BossWidth, 36), 0f);
            bossText.rectTransform.pivot = new Vector2(0, 0.5f);
            var track = Img(bossRect, "Track", UiArt.Track(18), TrackTint, new Vector2(0, 0), new Vector2(0, 0.5f), new Vector2(136, 36), new Vector2(BossWidth, 38)); track.type = Image.Type.Sliced;
            bossBar = Img(track.transform, "Fill", UiArt.Bubble(11, 3, 4, 0), Palette.Lantern, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(4, 0), new Vector2(28, 30)); bossBar.type = Image.Type.Sliced;
            bossFill = bossBar.rectTransform;
            for (int i = 1; i < 3; i++) Img(track.transform, "Notch" + i, null, Palette.Cream, new Vector2(i / 3f, 0.5f), Mid, Vector2.zero, new Vector2(5, 26));

            // Tarik's shouts, low on the screen like everything people say
            shoutRect = Rect(root, "Shout", new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), new Vector2(0, 190), new Vector2(820, 92));
            shoutGroup = shoutRect.gameObject.AddComponent<CanvasGroup>(); shoutGroup.alpha = 0f; shoutGroup.blocksRaycasts = false;
            Bubble(shoutRect, "Panel", Palette.Cream, Mid, Mid, Vector2.zero, new Vector2(820, 92), 30);
            shoutWho = Txt(shoutRect, "Who", titleFont, 20, Palette.Roof, TextAnchor.MiddleCenter, new Vector2(0.5f, 1), new Vector2(0, -8), new Vector2(780, 28), 0f);
            shoutText = Txt(shoutRect, "Text", titleFont, 27, Palette.Cocoa, TextAnchor.MiddleCenter, Mid, new Vector2(0, -8), new Vector2(790, 44), 0f);
        }
        RectTransform shoutRect; CanvasGroup shoutGroup; Text shoutText, shoutWho;

        void UpdateBoss(float dt, float t)
        {
            var fc = FishingController.I; bool on = fc != null && fc.BossFight;
            float said = fc != null ? Time.time - fc.ShoutAt : 99f; bool shout = said < 4f;
            shoutGroup.alpha = Mathf.MoveTowards(shoutGroup.alpha, shout ? 1f : 0f, dt * 5f);
            if (shout) { shoutText.text = fc.Shout; shoutWho.text = fc.Caller; shoutRect.localScale = Vector3.one * Mathf.LerpUnclamped(0.6f, 1f, Elastic(Mathf.Clamp01(said / 0.6f))); }
            bossGroup.alpha = Mathf.MoveTowards(bossGroup.alpha, on ? 1f : 0f, dt * 4f);
            if (bossGroup.alpha <= 0.001f) { bossShown = 0f; return; }
            if (!on) return;
            var art = FishModels.Art(FishTable.Find(fc.BossName)); if (art != null) bossIcon.sprite = art;
            bossShown = Mathf.Lerp(bossShown, fc.BossTired, 1f - Mathf.Exp(-6f * dt));
            bossFill.sizeDelta = new Vector2(Mathf.Max(28f, (BossWidth - 8f) * bossShown), 30f);
            bool worn = fc.Tired;
            bossBar.color = worn ? Color.Lerp(Palette.Good, Color.white, 0.25f + 0.25f * Mathf.Sin(t * 9f)) : Palette.Lantern;
            bossText.text = fc.BossName == Chapter.WhaleFish ? worn ? "Out of puff! Bring her in!" : "Tire her out" : worn ? "Worn out! Reel it in!" : "Tire it out";
            bossRect.localScale = Vector3.one * (worn ? 1f + 0.025f * Mathf.Sin(t * 9f) : 1f);
        }
    }
}
