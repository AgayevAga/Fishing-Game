using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace LanternCove
{
    /// The little films: getting into the boat, stepping ashore, seeing an island for the first time,
    /// and losing the boat. You are played by the bear in the yellow raincoat. Any key skips.
    [DefaultExecutionOrder(500)]
    public class BoatScene : MonoBehaviour
    {
        public static BoatScene I { get; private set; }
        public static bool On { get; private set; }

        // filled by the scene builder
        public Transform fisher, rig, head, armL, armR, legL, legR;
        public Font titleFont, font;

        Camera cam;
        Vector3 eye, aim; float fov = 52f;
        Transform overlay; RectTransform barT, barB; Text title, sub; Image black; CanvasGroup words;
        float age, barK, wordK; bool wordsOn, skip;

        void Awake() { I = this; On = false; if (fisher != null) fisher.gameObject.SetActive(false); }
        void OnDestroy() { if (I == this) { I = null; On = false; } }

        // ------------------------------------------------------------------ the films

        public void Board(Vector3 from, string boat) { if (Begin()) StartCoroutine(BoardFilm(from, boat)); }
        public void Leave(Vector3 to, Isle isle, bool first, bool arrived) { if (Begin()) StartCoroutine(LeaveFilm(to, isle, first, arrived)); }
        public void Wreck(System.Action washUp, Isle isle) { if (Begin()) StartCoroutine(WreckFilm(washUp, isle)); else washUp(); }

        bool Begin()
        {
            var loop = GameLoop.I;
            if (On || fisher == null || loop == null || loop.State != RunState.Running) return false;
            if (cam == null) cam = Camera.main;
            if (cam == null) return false;
            loop.SetCutscene(true);
            if (overlay == null) BuildOverlay();
            Cutscene.I?.Lend(Cutscene.Tone.Warm); Cutscene.I?.Lit(() => fisher.position + Vector3.up * 1.2f, 0.6f);
            On = true; age = 0f; skip = false; wordsOn = false;
            overlay.gameObject.SetActive(true);
            fisher.gameObject.SetActive(true);
            return true;
        }

        void End()
        {
            On = false;
            Cutscene.I?.GiveBack();
            fisher.gameObject.SetActive(false);
            GameLoop.I?.SetCutscene(false);
        }

        IEnumerator BoardFilm(Vector3 from, string boat)
        {
            var b = Boat.I;
            Vector3 seat() => b.Perch;
            Frame(from, seat(), out var e0, out var e1);
            Words(boat, Goal.I != null && Goal.I.Bound != null ? "Bound for " + Goal.I.Bound : "Casting off");
            bool landed = false;
            const float long_ = 4.6f;
            for (float t = 0f; t < long_ && !skip; t += Time.deltaTime)
            {
                float k = Mathf.Clamp01((t - 0.35f) / 0.65f);
                Vector3 to = seat();
                fisher.position = Vector3.Lerp(from, to, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 1.1f;
                Face(k < 1f ? to - from : b.transform.forward, k < 1f ? 20f : 6f);
                if (k <= 0f) Stand(Mathf.SmoothStep(0f, 1f, t / 0.35f)); else if (k < 1f) Jump(k); else Sit(t - 1f);
                b.Film = t > 1.7f && Clear(b, 3.4f) ? 0.55f : 0f;          // settle down, take hold, and off she goes
                if (k >= 1f && !landed) { landed = true; b.Rock(7f); AudioHub.Play(AudioHub.Thud, 0.45f, 1.2f); AudioHub.Play(AudioHub.Plop, 0.6f, 0.8f); FxLibrary.Ripple(b.transform.position, 2.4f); }
                Shot(Arc(e0, e1, t / 2.8f, (from + to) * 0.5f), Vector3.Lerp((from + to) * 0.5f, to, Soft(t / 1.6f)) + Vector3.up * 0.95f, Mathf.Lerp(50f, 42f, Soft(t / 2.5f)));
                yield return null;
            }
            b.Film = 0f;
            yield return Cut();
            End();
            yield return Back();
        }

        /// Open water in front of her bow?
        static bool Clear(Boat b, float far)
        {
            var o = b.transform.position + Vector3.up * 0.5f; var f = b.transform.forward;
            foreach (var h in Physics.SphereCastAll(o, 0.8f, f, far, ~0, QueryTriggerInteraction.Ignore)) if (!h.collider.transform.IsChildOf(b.transform) && !(h.collider is CharacterController)) return false;
            var e = o + f * far; return Island.WaterAt(e.x, e.z, out _) != WaterZone.None && Island.Height(e.x, e.z) < -0.8f;
        }

        IEnumerator LeaveFilm(Vector3 to, Isle isle, bool first, bool arrived)
        {
            var b = Boat.I;
            if (first)
            {
                // the island, the first time you ever see it
                // you first: you look up, and only then do we see what you see
                Cutscene.Sfx("cue_island", 0.75f, 1f, AudioHub.Fanfare);
                Cutscene.I?.Lend(isle.id == "snow" ? Cutscene.Tone.Cold : isle.id == "sand" ? Cutscene.Tone.Desert : isle.id == "library" ? Cutscene.Tone.Dusty : Cutscene.Tone.Gold);
                var y = Puppet.Of("You");
                if (y != null)
                {
                    var land = isle.Centre3 + Vector3.up * 7f; y.Pinned = true; y.Sitting = true; y.At(b.Perch, land, false); y.Feel(Mood.Calm).Look(land); y.Do(Gest.Gasp, 1.7f);
                    var f = y.Face; var to_ = land - f; to_.y = 0f; to_.Normalize(); var side = Vector3.Cross(Vector3.up, to_); if (Blocked(f + to_ * 2.6f + side * 1.2f, f) && !Blocked(f + to_ * 2.6f - side * 1.2f, f)) side = -side;
                    for (float t = 0f; t < 1.68f && !skip; t += Time.deltaTime) { y.At(b.Perch, land, false); Shot(f + to_ * Mathf.Lerp(2.9f, 2.5f, t / 1.68f) + side * 1.2f + Vector3.up * 0.1f, y.Face + Vector3.up * 0.05f, 32f); if (t > 0.5f) y.Feel(Mood.Excited); yield return null; }
                    y.Release(); yield return null;
                }
                Words(isle.name, ""); Cutscene.I?.Lit(null);
                fisher.gameObject.SetActive(false);
                Vector3 o = new Vector3(isle.outward.x, 0f, isle.outward.y), r = new Vector3(-o.z, 0f, o.x), c = isle.Centre3;
                Vector3 a = c + o * (isle.radius + 62f) + r * 34f + Vector3.up * 13f, z = c + o * (isle.radius + 24f) + r * 4f + Vector3.up * 25f;
                for (float t = 0f; t < 5.2f && !skip; t += Time.deltaTime)
                {
                    Shot(Arc(a, z, t / 5.2f, c), c + Vector3.up * 5f - o * 4f, Mathf.Lerp(50f, 56f, Soft(t / 5.2f)));
                    yield return null;
                }
                fisher.gameObject.SetActive(true);
                if (!skip) yield return Cut();
            }
            else if (arrived) Words(isle.name, "");
            Vector3 from = b.Perch;
            Frame(to, from, out var e0, out var e1);
            bool landed = false;
            black.color = new Color(0.07f, 0.05f, 0.1f, 0f);
            for (float t = 0f; t < 2.3f && !skip; t += Time.deltaTime)
            {
                float k = Mathf.Clamp01((t - 0.3f) / 0.65f);
                if (k <= 0f) from = b.Perch;
                fisher.position = Vector3.Lerp(from, to, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 1.1f;
                if (k < 1f) Face(to - from, 20f); else Face(eye - to, 5f);
                if (k <= 0f) Sit(1f); else if (k < 1f) Jump(k); else Wave(t - 0.95f);
                if (k >= 1f && !landed) { landed = true; b.Rock(-5f); AudioHub.Play(AudioHub.StepWood, 0.5f, 0.9f); }
                Shot(Arc(e1, e0, t / 2.3f, (from + to) * 0.5f), Vector3.Lerp(from, to, Soft(t / 1.5f)) + Vector3.up * 1.05f, Mathf.Lerp(48f, 40f, Soft(t / 2.3f)));
                yield return null;
            }
            yield return Cut();
            End();
            yield return Back();
        }

        /// The current takes a swimmer under. You wake up on the sand.
        public void Under(Isle isle) { if (Begin()) StartCoroutine(UnderFilm(isle)); else PlayerController.I.Warp(isle.Landing, 0f, 8f); }

        IEnumerator UnderFilm(Isle isle)
        {
            var pc = PlayerController.I; Vector3 p = pc.transform.position, side = Quaternion.Euler(0f, pc.Yaw + 70f, 0f) * Vector3.forward;
            AudioHub.Play(AudioHub.Splash, 0.6f, 0.6f); Cutscene.I?.Lend(Cutscene.Tone.Cold);
            for (float t = 0f; t < 2.4f && !skip; t += Time.deltaTime)
            {
                float down = Mathf.SmoothStep(0f, 1f, (t - 1.1f) / 1.2f), sea = Waves.Height(p.x, p.z);
                fisher.position = new Vector3(p.x, sea - 0.72f + Mathf.Sin(t * 7f) * 0.08f - down * 1.5f, p.z); Face(side, 6f); Splash(t);
                Shot(new Vector3(p.x, sea + 0.75f, p.z) + side * 3.4f, new Vector3(p.x, sea + 0.25f, p.z), 40f); yield return null;
            }
            yield return Cut(0.5f);
            pc.Warp(isle.Landing, 0f, 8f); pc.LookAtPoint(new Vector3(isle.centre.x, 4f, isle.centre.y)); SaveGame.Save();
            yield return new WaitForSecondsRealtime(0.6f);
            End();
            yield return Back(1.2f);
        }

        IEnumerator WreckFilm(System.Action washUp, Isle isle)
        {
            var b = Boat.I;
            Vector3 p = b.transform.position, side = b.transform.right, fwd = b.transform.forward;
            Cutscene.I?.Lend(Cutscene.Tone.Sad); PlayerController.Shake(0.9f);
            AudioHub.Play(AudioHub.Snap, 1f, 0.6f); AudioHub.Play(AudioHub.Thud, 1f, 0.6f); AudioHub.Play(AudioHub.Splash, 1f, 0.7f);
            var bits = new GameObject("Wreckage").transform;
            var v = new Vector3[14];
            for (int i = 0; i < v.Length; i++)
            {
                var g = PropKit.Part(bits, PrimitiveType.Cube, p + fwd * Random.Range(-2f, 2f) + Vector3.up * 0.6f, new Vector3(Random.Range(0.2f, 0.34f), 0.08f, Random.Range(0.7f, 1.7f)), new Vector3(0f, Random.value * 360f, 0f), Random.value < 0.3f ? Palette.Roof : Palette.Dock);
                v[i] = side * Random.Range(-3.2f, 3.2f) + fwd * Random.Range(-2.4f, 2.4f) + Vector3.up * Random.Range(2.4f, 5.4f);
            }
            for (int i = 0; i < 4; i++) FxLibrary.Splash(p + fwd * (i * 1.4f - 2f), 1.8f);
            for (float t = 0f; t < 5.2f && !skip; t += Time.deltaTime)
            {
                float dt = Time.deltaTime;
                b.Sink(Mathf.Clamp01(t / 4.8f));
                for (int i = 0; i < v.Length; i++)
                {
                    var tr = bits.GetChild(i);
                    if (tr.position.y > 0.05f || v[i].y > 0f) { v[i].y -= 9f * dt; tr.position += v[i] * dt; tr.Rotate(v[i].z * 60f * dt, 0f, v[i].x * 60f * dt); }
                    else tr.position = new Vector3(tr.position.x, Waves.Height(tr.position.x, tr.position.z) + 0.04f, tr.position.z);
                }
                float up = Mathf.Clamp01(t / 0.9f);
                var flat = p + side * (1.2f + up * 1.9f); float swell = Waves.Height(flat.x, flat.z); flat.y = Mathf.Lerp(p.y, swell - 0.72f + Mathf.Sin(t * 5f) * 0.06f, up) + Mathf.Sin(up * Mathf.PI) * 1.8f; fisher.position = flat;
                Face(t > 1.4f && t < 3.3f ? side + fwd * 0.5f : -side, 6f); Splash(t);
                // the blow, then you in the water, then the last of her going down (from the side with nothing in the way)
                if (t - dt <= 1.7f && t > 1.7f || t - dt <= 3.3f && t > 3.3f) { var q = p + side * 1.4f + Vector3.up * 0.9f; if (Blocked(q + side * 4f - fwd * 3f, q)) fwd = -fwd; }
                if (t < 1.7f) Shot(p + side * (7f + t) + fwd * 4f + Vector3.up * (1.6f + t * 0.5f), p + side * 1f + Vector3.up * 0.7f, 52f);
                else if (t < 3.3f) { var f = fisher.position + Vector3.up * 1.15f; Shot(f + side * 2.6f + fwd * (1.5f - (t - 1.7f) * 0.3f) + Vector3.up * 0.35f, f - Vector3.up * 0.1f, 36f); }
                else { var m = new Vector3(p.x, swell, p.z); Shot(m + side * 6f - fwd * (3.6f + (t - 3.3f) * 0.4f) + Vector3.up * 1.5f, m + side * 1.4f + Vector3.up * 0.6f, 46f); }
                if (t > 0.6f && Random.value < dt * 3f) FxLibrary.Splash(p + fwd * Random.Range(-2f, 2f), 0.9f);
                yield return null;
            }
            yield return Cut(0.5f);
            Destroy(bits.gameObject);
            washUp();
            b.Sink(0f);
            // on the sand, dripping wet, looking at where she went down
            yield return null; yield return null;
            var y = Puppet.Of("You"); var here = PlayerController.I.transform.position; var sea = p - here; sea.y = 0f; sea.Normalize();
            if (y != null)
            {
                skip = false; age = 0f; y.Sitting = true; y.At(here, here + sea * 5f); y.Feel(Mood.Sad).Look(here + sea * 30f); y.Do(Gest.Shiver, 1.6f); Cutscene.Sfx("cue_sad_sting", 0.8f);
                var r = Vector3.Cross(Vector3.up, sea); if (Blocked(y.Face + sea * 3f + r * 1.8f, y.Face)) r = -r; Words(isle.name, "");
                for (float t = 0f; t < 4f && !skip; t += Time.deltaTime)
                {
                    if (t > 1.8f && t - Time.deltaTime <= 1.8f) y.Do(Gest.Sigh, 1.8f);
                    black.color = new Color(0.07f, 0.05f, 0.1f, 1f - Mathf.Clamp01(t / 0.6f));
                    Shot(y.Face + sea * (3.1f + t * 0.12f) + r * 1.8f - Vector3.up * 0.15f, y.Face - Vector3.up * 0.15f, 34f); yield return null;
                }
                yield return Cut(0.4f); y.Release();
            }
            End();
            yield return Back(1f);
        }

        // ------------------------------------------------------------------ the actor

        void Face(Vector3 d, float rate)
        {
            d.y = 0f;
            if (d.sqrMagnitude < 0.01f) return;
            fisher.rotation = Quaternion.Slerp(fisher.rotation, Quaternion.LookRotation(d), age < 0.05f ? 1f : 1f - Mathf.Exp(-rate * Time.deltaTime));
        }

        Paws paws;
        void Pose(float crouch, float arms, float legs, float wave = 0f)
        {
            float sq = 1f - crouch * 0.18f; armL.localScale = armR.localScale = Vector3.one; rig.localRotation = Quaternion.identity;
            rig.localPosition = Vector3.zero; rig.localScale = new Vector3(1f / Mathf.Sqrt(sq), sq, 1f / Mathf.Sqrt(sq));
            float e = 1f - Mathf.Exp(-18f * Time.deltaTime);
            paws ??= new Paws(armL, armR, head); var bd = new Poses.Body { l = Paw.Turned(new Vector3(0f, 0f, -arms), -1f), r = Paw.Turned(new Vector3(0f, 0f, arms), 1f) };
            if (wave > 0f) Poses.Gesture(Gest.Wave, .5f, 1f, age, Vector3.zero, ref bd); paws.Pose(bd.l, bd.r, 3.4f, .6f, Time.deltaTime);
            legL.localRotation = Quaternion.Slerp(legL.localRotation, Quaternion.Euler(-legs, 0f, -4f), e);
            legR.localRotation = Quaternion.Slerp(legR.localRotation, Quaternion.Euler(-legs, 0f, 4f), e);
            head.localRotation = Quaternion.Slerp(head.localRotation, Quaternion.Euler(Mathf.Sin(age * 3f) * 3f, Mathf.Sin(age * 1.3f) * 8f, wave * 0.05f), e);
        }

        void Stand(float crouch) => Pose(crouch, 6f, 0f);
        void Jump(float k) => Pose(-0.5f * Mathf.Sin(k * Mathf.PI), 120f * Mathf.Sin(k * Mathf.PI) + 10f, 40f * Mathf.Sin(k * Mathf.PI * 2f));
        void Sit(float t) { Pose(Mathf.Max(0f, 1f - t * 4f), 12f, 68f); rig.localPosition = Vector3.down * 0.16f; if (t > 0.3f) { paws?.Rest(); BoatCrew.Pose(rig, head, armL, armR, legL, legR, Time.deltaTime); } }
        void Wave(float t) => Pose(Mathf.Max(0f, 1f - t * 4f), 8f, 0f, t > 0.15f ? 128f + Mathf.Sin(t * 13f) * 22f : 0f);
        void Splash(float t) => Pose(0f, 80f + Mathf.Sin(t * 12f) * 45f, Mathf.Sin(t * 9f) * 30f);

        // ------------------------------------------------------------------ the camera

        static float Soft(float t) { t = Mathf.Clamp01(t); return t * t * t * (t * (6f * t - 15f) + 10f); }
        /// From one place to another round what it looks at, slow in and slow out.
        static Vector3 Arc(Vector3 a, Vector3 b, float t, Vector3 round) => round + Vector3.Slerp(a - round, b - round, Soft(t));
        void Shot(Vector3 from, Vector3 at, float f) { from.y = Mathf.Max(from.y, Island.Height(from.x, from.z) + 0.5f, Waves.Height(from.x, from.z) + 0.5f); eye = from; aim = at; fov = f; Cutscene.I?.Drive(eye, aim, fov); }

        /// A place to watch from with nothing in the way, beside the jump, preferring the sea side.
        void Frame(Vector3 land, Vector3 boat, out Vector3 a, out Vector3 b)
        {
            Vector3 d = boat - land; d.y = 0f; d = d.sqrMagnitude > 0.01f ? d.normalized : Vector3.forward;
            Vector3 mid = (land + boat) * 0.5f + Vector3.up; float best = -99f; Vector3 pick = d;
            for (int i = 0; i < 16; i++)
            {
                Vector3 o = Quaternion.Euler(0f, i * 22.5f, 0f) * d, at = mid + o * 7f + Vector3.up * 1.9f;
                float s = Vector3.Dot(o, d) * 0.6f + 1f - Mathf.Abs(Vector3.Dot(o, d) - 0.35f);
                if (Island.Height(at.x, at.z) > at.y - 0.8f) s -= 6f;
                if (Blocked(at, land + Vector3.up * 1.1f)) s -= 3f;
                if (Blocked(at, boat + Vector3.up * 1.2f)) s -= 3f;
                if (s > best) { best = s; pick = o; }
            }
            Vector3 turn = Quaternion.Euler(0f, 16f, 0f) * pick;
            a = mid + pick * 7.6f + Vector3.up * 2.2f; b = mid + turn * 6.2f + Vector3.up * 1.4f;
        }

        static bool Blocked(Vector3 a, Vector3 b) => Physics.Linecast(a, b, out var hit, ~0, QueryTriggerInteraction.Ignore) && !(hit.collider is CharacterController) && (Boat.I == null || !hit.collider.transform.IsChildOf(Boat.I.transform));

        void LateUpdate()
        {
            if (overlay == null || !overlay.gameObject.activeSelf) return;
            float dt = Time.deltaTime; age += dt;
            if (On && age > 0.35f && (Act.Confirm || Act.Down || Act.Interact || Act.Pause || Act.Jump)) skip = true;
            barK = Mathf.MoveTowards(barK, On ? 1f : 0f, dt * 4f);
            wordK = Mathf.MoveTowards(wordK, On && wordsOn ? 1f : 0f, dt * 3f);
            barT.sizeDelta = barB.sizeDelta = new Vector2(0f, 118f * Mathf.SmoothStep(0f, 1f, barK));
            words.alpha = wordK;
            if (!On) { if (barK <= 0f && black.color.a <= 0f) overlay.gameObject.SetActive(false); return; }
            if (cam == null || Cutscene.I != null && Cutscene.I.Filming) return;
            cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(aim - eye));
            cam.fieldOfView = fov;
        }

        IEnumerator Cut(float time = 0.16f)
        {
            for (float t = 0f; t < time; t += Time.unscaledDeltaTime) { black.color = new Color(0.07f, 0.05f, 0.1f, t / time); yield return null; }
            black.color = new Color(0.07f, 0.05f, 0.1f, 1f);
            yield return null;
        }

        IEnumerator Back(float time = 0.3f)
        {
            for (float t = 0f; t < time; t += Time.unscaledDeltaTime) { black.color = new Color(0.07f, 0.05f, 0.1f, 1f - t / time); yield return null; }
            black.color = new Color(0.07f, 0.05f, 0.1f, 0f);
        }

        void Words(string a, string b) { title.text = a; sub.text = b; wordsOn = true; }

        void BuildOverlay()
        {
            var go = new GameObject("BoatScene Canvas", typeof(Canvas), typeof(CanvasScaler));
            go.transform.SetParent(transform, false); overlay = go.transform;
            var c = go.GetComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = 40;
            var s = go.GetComponent<CanvasScaler>(); s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; s.referenceResolution = new Vector2(1920, 1080); s.matchWidthOrHeight = 0.5f;
            RectTransform Box(string n, Vector2 min, Vector2 max, Vector2 piv, Color col)
            {
                var g = new GameObject(n, typeof(RectTransform), typeof(Image)); g.transform.SetParent(overlay, false);
                var r = (RectTransform)g.transform; r.anchorMin = min; r.anchorMax = max; r.pivot = piv; r.offsetMin = r.offsetMax = Vector2.zero;
                var im = g.GetComponent<Image>(); im.color = col; im.raycastTarget = false; return r;
            }
            var ink = new Color(0.07f, 0.05f, 0.1f, 1f);
            barT = Box("Top", new Vector2(0, 1), Vector2.one, new Vector2(0.5f, 1f), ink);
            barB = Box("Bottom", Vector2.zero, new Vector2(1, 0), new Vector2(0.5f, 0f), ink);
            black = Box("Black", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Color(0.07f, 0.05f, 0.1f, 0f)).GetComponent<Image>();
            var w = new GameObject("Words", typeof(RectTransform), typeof(CanvasGroup)); w.transform.SetParent(overlay, false);
            words = w.GetComponent<CanvasGroup>(); words.alpha = 0f;
            var wr = (RectTransform)w.transform; wr.anchorMin = wr.anchorMax = wr.pivot = Vector2.zero; wr.anchoredPosition = new Vector2(96f, 150f);
            Text T(string n, Font f, int size, float y, Color col)
            {
                var g = new GameObject(n, typeof(RectTransform), typeof(Text)); g.transform.SetParent(wr, false);
                var t = g.GetComponent<Text>(); t.font = f != null ? f : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); t.fontSize = size; t.color = col; t.raycastTarget = false;
                t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow; t.alignment = TextAnchor.LowerLeft;
                var r = (RectTransform)g.transform; r.anchorMin = r.anchorMax = r.pivot = Vector2.zero; r.anchoredPosition = new Vector2(0f, y); r.sizeDelta = new Vector2(1200f, size * 1.3f);
                var o = g.AddComponent<ThickOutline>(); o.size = size > 50 ? 5f : 3f;
                return t;
            }
            title = T("Title", titleFont, 78, 34f, Palette.Cream); sub = T("Sub", font, 30, 0f, Palette.Lantern);
        }
    }
}
