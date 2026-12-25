using UnityEngine;
using UnityEngine.UI;

namespace LanternCove
{
    /// The arrow that points to the goal (Goal). The fight itself has no HUD: the rod, the line and the fish show it.
    public partial class HudView
    {
        // ---------------------------------------------------------------- the goal arrow

        RectTransform goalRect, goalTurn;
        Text goalText;
        CanvasGroup goalGroup;

        void BuildGoalArrow(Transform root)
        {
            goalRect = Rect(root, "GoalArrow", Mid, Mid, Vector2.zero, new Vector2(60, 60));
            goalGroup = goalRect.gameObject.AddComponent<CanvasGroup>();
            goalGroup.alpha = 0f; goalGroup.blocksRaycasts = false;
            goalTurn = Img(goalRect, "Arrow", UiArt.Arrow(), Palette.Lantern, Mid, Mid, Vector2.zero, new Vector2(62, 62)).rectTransform;
            goalText = Txt(goalRect, "Text", titleFont, 23, Palette.Cream, TextAnchor.MiddleCenter, Mid, new Vector2(0, 46), new Vector2(400, 32), 3.5f);
            goalText.horizontalOverflow = HorizontalWrapMode.Overflow;
            goalText.gameObject.AddComponent<OnWorld>();
        }

        void UpdateGoalArrow(bool running, FishState st, float dt, float t)
        {
            Vector3 at = default; string label = "";
            bool show = running && uiCamera != null && (st == FishState.Idle || st == FishState.Waiting) && Goal.I != null && Goal.I.Target(out at, out label) && !CardUp && toastGroup.alpha < 0.05f;
            float d = show ? Vector3.Distance(uiCamera.transform.position, at) : 0f;
            show &= d > 5f;
            goalGroup.alpha = Mathf.MoveTowards(goalGroup.alpha, show ? 1f : 0f, dt * 4f);
            if (!show) return;
            Vector3 v = uiCamera.WorldToViewportPoint(at);
            var size = canvasRect.rect.size;
            Vector2 p = new Vector2((v.x - 0.5f) * size.x, (v.y - 0.5f) * size.y);
            if (v.z < 0f) { p = -p; p.y = -size.y; }
            // kept clear of the cards at the top and the bag and prompts at the bottom
            Vector2 lim = new Vector2(size.x * 0.5f - 560f, size.y * 0.5f - 210f);
            bool inside = v.z > 0f && Mathf.Abs(p.x) < lim.x && Mathf.Abs(p.y) < lim.y;
            if (!inside)
            {
                float k = Mathf.Min(lim.x / Mathf.Max(1f, Mathf.Abs(p.x)), lim.y / Mathf.Max(1f, Mathf.Abs(p.y)));
                p *= k;
            }
            goalRect.anchoredPosition = p + (inside ? Vector2.up * (30f + Mathf.Sin(t * 3f) * 6f) : Vector2.zero);
            float turn = inside ? -90f : Mathf.Atan2(p.y, p.x) * Mathf.Rad2Deg;
            goalTurn.localEulerAngles = new Vector3(0, 0, turn);
            goalText.text = $"{label}  <size=19>{Mathf.RoundToInt(d)} m</size>";
        }
    }
}
