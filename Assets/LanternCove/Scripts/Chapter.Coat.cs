using System.Collections;
using UnityEngine;

namespace LanternCove
{
    /// The yellow coat. People who are old enough stop at it for a moment, and nobody says why.
    public partial class Chapter
    {
        /// p's eyes go down to the coat, the coat fills the picture, and p looks you in the face again.
        IEnumerator CoatPause(Cutscene cs, Puppet p, Puppet y, float near = 1.1f, GameObject inTheWay = null)
        {
            if (p == null || y == null) yield break;
            Vector3 Coat() => Vector3.Lerp(y.transform.position, y.Face, 0.52f) + y.Front * 0.2f;
            var was = p.mood; p.Feel(Mood.Calm).Look(Coat()); y.Look(p); Close(cs, p, y.Face, near); yield return cs.Hold(1.1f);
            if (inTheWay != null) inTheWay.SetActive(false); var c = Coat(); var to = Flat(p.Face - c).normalized; cs.Look(c + to * 1.25f + Vector3.up * 0.22f + Vector3.Cross(Vector3.up, to) * 0.3f, c, 34f, to * -0.06f); cs.Focus = c; cs.Blur = 0.6f; cs.Hand = 0.15f; cs.Lit(() => c + Vector3.up * 0.3f, 0.5f); yield return cs.Hold(1.2f);
            if (inTheWay != null) inTheWay.SetActive(true); Close(cs, p, y.Face, near); yield return cs.Hold(0.45f); p.Look(y); yield return cs.Hold(0.6f); p.Feel(was); framed = null;
        }

        /// Halvar has read out the word, and then he sees what you are wearing.
        IEnumerator BookShut(Cutscene cs, Puppet y, Puppet hal, Transform book)
        {
            yield return CoatPause(cs, hal, y, 1f, book != null ? book.gameObject : null); if (book == null || book.childCount < 3) yield break;
            Transform back = book.GetChild(0), l = book.GetChild(1), r = book.GetChild(2); Vector3 b0 = back.localScale;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.13f) { Shut(t); yield return null; }
            Shut(1f); AudioHub.Play(AudioHub.Thud, 0.55f, 1.5f); Cutscene.Sfx("sfx_page", 0.5f, 0.7f, AudioHub.Page); hal.Look(book.position); y.Do(Gest.Gasp, 0.7f); yield return cs.Hold(0.9f);
            void Shut(float k)
            {
                for (int i = 0; i < 2; i++) { float s = i == 0 ? -1f : 1f; var p = i == 0 ? l : r; float a = Mathf.Lerp(8f, 86f, k) * Mathf.Deg2Rad; p.localRotation = Quaternion.Euler(0f, 0f, s * a * Mathf.Rad2Deg); p.localPosition = new Vector3(s * (0.145f * Mathf.Cos(a) + 0.02f * k), 0.145f * Mathf.Sin(a), 0f); }
                back.localScale = Vector3.Lerp(b0, new Vector3(0.14f, 0.29f, 0.42f), k); back.localPosition = Vector3.Lerp(new Vector3(0f, -0.03f, 0f), new Vector3(0f, 0.135f, 0f), k);
            }
        }

        /// The lamp at the end of the dock, the sea behind it. outward: towards the sea.
        static void LampShot(Cutscene cs, Vector3 outward, Vector3 beam)
        { var l = DockLantern.At; cs.Look(l - outward * 2.9f + beam * 0.8f + Vector3.down * 0.35f, l + Vector3.down * 0.05f, 38f, outward * 0.08f); cs.Lit(null); cs.Blur = 0.45f; cs.Hand = 0.2f; }

        /// Awake. Both paws are shut tight, as if they still had hold of a rope. He looks at them, and opens them.
        static IEnumerator ShutPaws(Cutscene cs, Puppet y)
        {
            Paw P(float curl) => new Paw(0.13f, 0.62f, 0.36f, Vector3.Lerp(new Vector3(-0.25f, 1f, -0.1f), new Vector3(-1f, 0.1f, 0f), curl), curl: curl, fingers: new Vector3(-0.15f, 0.05f, 1f));
            y.PoseL = y.PoseR = P(1f); yield return cs.Hold(1.5f);
            Vector3 Mid() => y.transform.TransformPoint(new Vector3(0f, 0.62f * y.size, 0.36f * y.size)); y.Feel(Mood.Worried).Look(Mid()); yield return cs.Hold(0.8f);
            var m = Mid(); cs.Look(m + y.Front * 1.15f + Vector3.up * 0.62f + Vector3.Cross(Vector3.up, y.Front) * 0.35f, m, 34f); cs.Focus = m; cs.Blur = 0.5f; yield return cs.Hold(1f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.9f) { y.PoseL = y.PoseR = P(1f - 0.92f * Mathf.SmoothStep(0f, 1f, t)); yield return null; }
            yield return cs.Hold(1f); y.PoseL = y.PoseR = null; y.Feel(Mood.Sad);
        }
    }
}
