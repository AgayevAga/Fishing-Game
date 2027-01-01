using UnityEngine;

namespace LanternCove
{
    /// What jumps out of the cake sea pulls strings of dough up with it, and they snap back.
    public class DoughStrings : MonoBehaviour
    {
        Transform what; readonly LineRenderer[] lines = new LineRenderer[4]; readonly Vector3[] foot = new Vector3[4]; readonly float[] back = new float[4], longest = new float[4]; Vector3 tip; float age; bool gone;

        public static void Pull(Transform what, Vector3 from)
        {
            var fc = FishingController.I; if (what == null || fc == null || fc.fishMaterial == null) return; var s = new GameObject("DoughStrings").AddComponent<DoughStrings>(); s.what = what; s.tip = what.position;
            for (int i = 0; i < 4; i++)
            {
                float a = i * 1.7f + Random.value; s.foot[i] = from + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * Random.Range(0.12f, 0.4f); s.longest[i] = Random.Range(1f, 2.3f); s.back[i] = -1f; var g = new GameObject("String"); g.transform.SetParent(s.transform, false); var l = s.lines[i] = g.AddComponent<LineRenderer>();
                l.sharedMaterial = s.mat != null ? s.mat : s.mat = Dough(fc.fishMaterial); l.positionCount = 9; l.numCapVertices = 3; l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; l.enabled = false;
            }
        }
        Material mat; static Material Dough(Material from) { var m = new Material(from); m.SetColor("_BaseColor", FishingController.SkinColour); return m; }
        void OnDestroy() { if (mat != null) Destroy(mat); }

        void LateUpdate()
        {
            float dt = Time.deltaTime; age += dt; if (what != null && !gone) tip = what.position; else gone = true; bool any = false;
            for (int i = 0; i < 4; i++)
            {
                float d = (tip - foot[i]).magnitude; if (back[i] < 0f && (d > longest[i] || gone || age > 1.4f)) { back[i] = 0f; if (i < 2) AudioHub.Play(AudioHub.Plop, 0.2f, 1.8f); } if (back[i] >= 0f) back[i] += dt * 5f; bool show = back[i] < 1f; lines[i].enabled = show; if (!show) continue; any = true;
                var end = back[i] < 0f ? tip : Vector3.Lerp(foot[i] + (tip - foot[i]).normalized * longest[i], foot[i], back[i] * back[i]); float w = Mathf.Lerp(0.16f, 0.035f, Mathf.Clamp01((end - foot[i]).magnitude / longest[i]));
                for (int k = 0; k < 9; k++) { float u = k / 8f; lines[i].SetPosition(k, Vector3.Lerp(foot[i], end, u) + Vector3.down * (0.25f * u * (1f - u))); } lines[i].widthCurve = new AnimationCurve(new Keyframe(0f, 0.2f), new Keyframe(0.5f, w), new Keyframe(1f, back[i] < 0f ? 0.1f : w * 1.6f));
            }
            if (!any) Destroy(gameObject);
        }
    }
}
