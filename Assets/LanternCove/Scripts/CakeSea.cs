using System;
using System.Collections;
using UnityEngine;

namespace LanternCove
{
    /// The day the sea gets up: it rises, the hill cracks three times and you sew it shut, then one hole right at the top. Nothing can be lost: if you are slow
    /// the crack is wider and the stitch longer. Like VoltGuard: Play(done) goes on at the last Stage, Staged tells the story when to shout.
    ///   Stage 0 the sea begins · 1 2 3 the cracks · 4 the cast at the top · 5 the long sigh
    public class CakeSea : MonoBehaviour
    {
        /// What moves. CakeLink.cs fills it from CakeStage and CakePlaces; without it everything is grey boxes.
        public class Set { public Action<float> Rise = _ => { }; public Action<int, float> Crack = (_, _) => { }; public Action Pop = () => { }; public Func<Vector3> Top; public Func<int, Vector3> Pot; public Action Gone; public Action<float> RiseAt; public Action<int, float> CrackAt; }
        public static Func<Set> Real;

        public static CakeSea I { get; private set; } public static bool On => I != null;
        public static int Stage; public static event Action<int> Staged;
        /// A stitch holds: which crack, and how many it has now. / You have done nothing for a while: somebody may help with a word.
        public static event Action<int, int> Stitch; public static event Action<int> Waiting;
        /// How high the sea stands, 0..1.
        public static float High { get; private set; }

        static readonly float[] Rises = { 0f, 0.28f, 0.5f, 0.78f, 1f }; static readonly int[] Needs = { 1, 2, 3 }; static readonly float[] Slowly = { 26f, 38f, 46f };      // seconds until a crack is all open
        static readonly float[] Starts = { 0.62f, 0.55f, 0.5f };
        Set set; Action done; bool grey, hit; IcingPot pot; RodTargets.Target top; readonly float[] open = new float[4]; float rumble;

        public static void Play(Action finished) { if (I != null) Destroy(I.gameObject); I = new GameObject("CakeSea").AddComponent<CakeSea>(); I.done = finished; I.StartCoroutine(I.Run()); }
        public static void Stop() { if (I != null) Destroy(I.gameObject); }
        void OnDestroy() { if (I == this) I = null; Icing.Endless = false; if (top != null) RodTargets.Remove(top.id); if (grey) set?.Gone?.Invoke(); }

        IEnumerator Run()
        {
            set = Real?.Invoke(); if (set == null) { set = CakeSeaTest.Build(); grey = true; } Icing.On = true; yield return null; yield return null;      // the cracks have to say who they are
            int from = Mathf.Clamp(Stage, 0, 5); for (int i = 1; i < Mathf.Min(from, 4) && !grey; i++) if (!Icing.IsMended(i)) { from = i; break; }      // a stitch that isn't in the save is sewn again
            High = Rises[Mathf.Min(from, 4)]; (set.RiseAt ?? set.Rise)(High); for (int i = 1; i <= 3; i++) (set.CrackAt ?? set.Crack)(i, open[i] = i < from ? IcingFeel.PullsShut * 0.8f : 0f); Icing.Endless = true;
            for (int st = from; st <= 5; st++)
            {
                Stage = st; Staged?.Invoke(st);
                if (st == 0) { AudioHub.Play(AudioHub.Thud, 0.6f, 0.4f); yield return Up(Rises[1], 12f); }
                else if (st <= 3) yield return Sew(st);
                else if (st == 4) yield return Cast();
                else yield return Sigh();
            }
            Stage = 0; var d = done; done = null; Destroy(gameObject); d?.Invoke();
        }

        void Open(int i, float k) { open[i] = k; set.Crack(i, k); }
        void SetHigh(float k) { High = k; set.Rise(k); }
        /// A stomach that size is never quite still.
        void Update()
        {
            if (Stage > 4 || set == null) return; rumble -= Time.deltaTime; if (rumble > 0f) return; rumble = UnityEngine.Random.Range(5f, 9f); AudioHub.Play(AudioHub.Thud, 0.35f, UnityEngine.Random.Range(0.3f, 0.45f)); PlayerController.Shake(0.05f);
        }
        IEnumerator Up(float to, float seconds) { float from = High; for (float t = 0f; t < seconds; t += Time.deltaTime) { float k = t / seconds; SetHigh(Mathf.Lerp(from, to, k * k * (3f - 2f * k))); yield return null; } SetHigh(to); }

        IEnumerator Sew(int i)
        {
            var c = Icing.Crack(i); if (c == null) { Debug.LogWarning("Lantern Cove: crack " + i + " is not there (an IcingCrack with this number)"); yield break; }
            c.need = Needs[i - 1]; c.hardAfter = IcingFeel.StitchHard; var at = set.Pot(i); if (pot != null) Destroy(pot.gameObject); pot = IcingPot.Make(transform, at, 2, "sea" + i);
            // it springs open, and then it goes on opening slowly
            AudioHub.Play(AudioHub.Snap, 0.9f, 0.5f); AudioHub.Play(AudioHub.Thud, 1f, 0.5f); PlayerController.Shake(0.4f); FxLibrary.Ripple(c.transform.position, 2f);
            for (float t = 0f; t < 0.7f; t += Time.deltaTime) { float k = 1f - Mathf.Pow(1f - t / 0.7f, 3f); Open(i, Starts[i - 1] * k); yield return null; }
            int had = c.Stitches; float idle = 0f, creak = 2f, from = High, slow = 0f;
            while (!c.Bridged)
            {
                float dt = Time.deltaTime; slow += dt; Open(i, Mathf.Min(1.3f, open[i] + dt * (1f - Starts[i - 1]) / Slowly[i - 1] * Mathf.Pow(IcingFeel.StitchHolds, c.Stitches))); SetHigh(Mathf.MoveTowards(High, Rises[i + 1], dt * (Rises[i + 1] - from) / 60f));
                if ((creak -= dt) < 0f) { creak = UnityEngine.Random.Range(3f, 5.5f); AudioHub.Play(AudioHub.Tick, 0.4f, 0.35f); PlayerController.Shake(0.06f); }
                if (c.Stitches != had) { had = c.Stitches; idle = 0f; Stitch?.Invoke(i, had); AudioHub.Play(AudioHub.Thud, 0.4f, 0.9f); }
                var fc = FishingController.I; idle = fc != null && fc.IcingPouring ? 0f : idle + dt; if (idle > 18f) { idle = 0f; Waiting?.Invoke(i); } yield return null;
            }
            if (c.Stitches != had) Stitch?.Invoke(i, c.Stitches);
            // all of them: the icing pulls the hill together
            float a = open[i], b = a * IcingFeel.PullsShut; for (float t = 0f; t < 1.4f; t += Time.deltaTime) { float k = t / 1.4f; k = 1f - Mathf.Pow(1f - k, 2f) * Mathf.Cos(k * 7f); Open(i, Mathf.LerpUnclamped(a, b, k)); yield return null; } Open(i, b); AudioHub.Play(AudioHub.Thud, 0.7f, 0.7f); PlayerController.Shake(0.15f);
            yield return Up(Rises[i + 1], i == 3 ? 7f : 4f);
        }

        /// One good hole, right at the top.
        IEnumerator Cast()
        {
            if (pot != null) Destroy(pot.gameObject); var fc = FishingController.I; if (fc != null && fc.State == FishState.Icing) fc.ResetLine(); bool pulled = false; hit = false;
            top = RodTargets.Add("cake:top", set.Top, 9f); top.far = 500f; top.Hooked = () => { hit = true; AudioHub.Play(AudioHub.Plop, 0.8f, 0.5f); }; top.Pulled = _ => pulled = true; top.LetGo = () => { if (hit) pulled = true; };
            for (float idle = 0f; !hit; idle += Time.deltaTime) { SetHigh(1f + 0.012f * Mathf.Sin(Time.time * 1.3f)); if (idle > 16f) { idle = 0f; Waiting?.Invoke(4); } yield return null; }
            for (float t = 0f; t < 2.2f && !pulled; t += Time.deltaTime) yield return null;      // hook in: pull, or it comes out by itself
        }

        /// Pfffff: seven seconds, and the sea sits down.
        IEnumerator Sigh()
        {
            if (top != null) { RodTargets.Remove(top.id); top = null; } var fc = FishingController.I; if (fc != null && fc.State == FishState.Volt) fc.ResetLine();
            var at = set.Top(); AudioHub.Play(AudioHub.Snap, 0.7f, 0.7f); yield return Wait_(0.45f); set.Pop(); float from = Mathf.Max(High, 0.02f), puff = 0f, w = 0f; PlayerController.Shake(0.35f); const float Long = 7f;
            for (float t = 0f; t < Long; t += Time.deltaTime)
            {
                float k = t / Long; SetHigh(from * Mathf.Pow(1f - k, 1.4f)); if ((puff -= Time.deltaTime) < 0f) { puff = 0.11f + 0.12f * k; w += 1f; AudioHub.Play(AudioHub.Whoosh, Mathf.Lerp(0.6f, 0.15f, k), Mathf.Lerp(1.2f, 0.45f, k) + 0.08f * Mathf.Sin(w * 2.3f)); var p = set.Top(); FxLibrary.Splash(p, 1.4f * (1f - k)); }
                for (int i = 1; i <= 3; i++) if (open[i] > 0.12f) Open(i, Mathf.MoveTowards(open[i], 0.12f, Time.deltaTime * 0.12f)); PlayerController.Shake(Time.deltaTime * 0.3f * (1f - k)); yield return null;
            }
            // one more, when everybody thought it was over
            SetHigh(0f); yield return Wait_(1.1f); AudioHub.Play(AudioHub.Whoosh, 0.35f, 1.7f); yield return Wait_(1.6f);
        }
        static IEnumerator Wait_(float s) { for (float t = 0f; t < s; t += Time.deltaTime) yield return null; }
    }
}
