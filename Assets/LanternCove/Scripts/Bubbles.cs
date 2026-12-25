using System.Collections.Generic;
using UnityEngine;

namespace LanternCove
{
    /// Bubble Isle: a springy bubble in a ring of coral. Land on it and it throws you up.
    public class BubblePad : MonoBehaviour
    {
        public Transform dome;
        public float power = 13f;
        float squash, v; Vector3 size;

        void Start() { if (dome != null) size = dome.localScale; }

        void Update()
        {
            var pc = PlayerController.I; if (pc == null || dome == null) return;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            var d = pc.transform.position - transform.position; float s = transform.lossyScale.x;
            if (d.x * d.x + d.z * d.z < s * s * 0.95f && d.y > -0.3f && d.y < 0.9f * s && pc.Rising <= 0.1f && !pc.Flying && !pc.Swimming && pc.Carrier == null)
            {
                pc.Launch(power); v = -9f;
                AudioHub.Play(AudioHub.Plop, 0.7f, 0.55f); AudioHub.Play(AudioHub.Whoosh, 0.35f, 1.35f);
                FxLibrary.Sparkle(transform.position + Vector3.up * 0.8f, 1.2f);
            }
            v += (-squash * 160f - v * 7f) * dt; squash = Mathf.Clamp(squash + v * dt, -0.55f, 0.55f);
            float b = squash + Mathf.Sin(Time.time * 2.1f + transform.position.x) * 0.03f;
            dome.localScale = new Vector3(size.x * (1f - b * 0.5f), size.y * (1f + b), size.z * (1f - b * 0.5f));
        }
    }

    /// The old horn on the hill breathes bubbles. The little ones drift over the island and pop on your nose.
    /// The big one waits beside it: walk in, and it carries you over the island and sets you down in the village.
    public class BubbleHorn : MonoBehaviour
    {
        public Transform mouth;
        public Mesh ball; public Material film;
        public Vector3 wait;                 // where the big one hangs, in the world
        public Vector3[] way;                // where it flies

        class Small { public Transform t; public Vector3 v; public float age, life, r, seed; }
        readonly List<Small> all = new List<Small>();
        Transform big; float grown, fly = -1f, wobble;
        const float Size = 2.7f, Seconds = 21f;
        public bool Riding => fly >= 0f;

        Transform Make(string n) { var g = new GameObject(n); g.transform.SetParent(transform.parent, true); g.AddComponent<MeshFilter>().sharedMesh = ball; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = film; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return g.transform; }

        void OnDisable() { Let(); }

        void Update()
        {
            var pc = PlayerController.I; if (pc == null || ball == null) return;
            float dt = Time.deltaTime; var eye = pc.transform.position + Vector3.up * 1.4f;
            if (big == null) big = Make("BigBubble");
            if (all.Count < 34) { var s = new Small { t = Make("Bubble"), seed = Random.value * 50f }; all.Add(s); Blow(s); s.age = Random.value * s.life; s.t.position += s.v * s.age; }
            foreach (var s in all)
            {
                s.age += dt; float k = Mathf.Clamp01(s.age * 1.6f); var w = Weather.I != null ? Weather.I.WindDir : Vector2.right;
                s.t.position += (s.v + new Vector3(w.x, 0f, w.y) * 0.35f + new Vector3(Mathf.Sin(s.age * 0.9f + s.seed), Mathf.Sin(s.age * 1.7f + s.seed) * 0.5f, Mathf.Cos(s.age * 0.8f + s.seed)) * 0.3f) * dt;
                float j = Mathf.Sin(s.age * 5f + s.seed) * 0.05f; s.t.localScale = new Vector3(1f + j, 1f - j, 1f + j) * (s.r * 2f * k);
                bool hit = (s.t.position - eye).sqrMagnitude < (s.r + 0.45f) * (s.r + 0.45f);
                if (hit || s.age > s.life) { if (hit) Pop(s.t.position, s.r * 1.4f, 0.5f); Blow(s); }
            }

            wobble += dt; bool can = Chapter.Done("dive"); if (big.gameObject.activeSelf != can) big.gameObject.SetActive(can); if (!can) { grown = 0f; return; }   // Fizz can't blow a big one yet
            if (fly < 0f)
            {
                grown = Mathf.MoveTowards(grown, 1f, dt / 3.5f); float e = 1f - (1f - grown) * (1f - grown), j = Mathf.Sin(wobble * 2.4f) * 0.035f;
                big.position = wait + Vector3.up * (Mathf.Sin(wobble * 1.1f) * 0.12f); big.localScale = new Vector3(1f + j, 1f - j, 1f + j) * (Size * e);
                if (grown >= 1f && (pc.transform.position + Vector3.up - big.position).magnitude < Size * 0.42f && !pc.Flying && !pc.Swimming && pc.Carrier == null && !(Cutscene.I != null && Cutscene.I.Blocking) && !(FishingController.I != null && FishingController.I.State != FishState.Idle))
                { fly = 0f; pc.Carrier = big; AudioHub.Play(AudioHub.Plop, 0.8f, 0.45f); AudioHub.Play(AudioHub.Chime, 0.4f, 1.1f); }
                return;
            }
            fly += dt / Seconds; float u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(fly)); float jj = Mathf.Sin(wobble * 3f) * 0.04f;
            big.position = At(u) + new Vector3(Mathf.Sin(wobble), Mathf.Sin(wobble * 1.3f) * 0.4f, Mathf.Cos(wobble * 0.8f)) * (0.35f * Mathf.Sin(u * Mathf.PI)); big.localScale = new Vector3(1f + jj, 1f - jj, 1f + jj) * Size;
            if (fly >= 1f || (fly > 0.06f && (Act.Jump || Act.Interact)) || pc.Carrier != big) { Pop(big.position, 2.4f, 1f); Let(); }
        }

        void Let() { var pc = PlayerController.I; if (fly >= 0f && pc != null && pc.Carrier == big) pc.Release(); fly = -1f; grown = 0f; }

        Vector3 At(float u)
        {
            int n = way.Length + 1; float x = u * (n - 1); int i = Mathf.Min((int)x, n - 2); float t = x - i;
            Vector3 P(int k) => k <= 0 ? wait : way[Mathf.Min(k - 1, way.Length - 1)];
            Vector3 a = P(i - 1), b = P(i), c = P(i + 1), d = P(i + 2);
            return 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * (t * t) + (3f * b - a - 3f * c + d) * (t * t * t));
        }

        void Blow(Small s) { s.age = 0f; s.life = Random.Range(16f, 34f); s.r = Random.Range(0.12f, 0.46f); s.t.position = mouth.position + Random.insideUnitSphere * 0.4f; var o = Random.insideUnitCircle.normalized; s.v = new Vector3(o.x * Random.Range(0.4f, 1.5f), Random.Range(-0.05f, 0.35f), o.y * Random.Range(0.4f, 1.5f)); }

        static void Pop(Vector3 p, float k, float loud) { AudioHub.Play(AudioHub.Plop, 0.5f * loud, Random.Range(1.5f, 1.9f) - k * 0.3f); FxLibrary.Sparkle(p, k); }
    }
}
