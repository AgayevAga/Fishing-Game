using System.Collections.Generic;
using UnityEngine;

namespace LanternCove
{
    /// The drifting ice round the snow island. An icebreaker cracks the floes open (they close again
    /// behind you); every other hull is stopped at the edge (Boat.Fence).
    public class IceField : MonoBehaviour
    {
        public Transform[] floes;
        public float[] size;
        class Bit { public Transform t; public Vector3 v; public float age, spin; }
        readonly List<Bit> bits = new List<Bit>();
        float[] back, phase;
        Vector3[] rest;
        bool near = true;

        void Start()
        {
            back = new float[floes.Length]; phase = new float[floes.Length]; rest = new Vector3[floes.Length];
            for (int i = 0; i < floes.Length; i++) { rest[i] = floes[i].position; phase[i] = Random.value * 6.3f; }
        }

        void Update()
        {
            var pc = PlayerController.I;
            if (pc == null) return;
            float dt = Time.deltaTime, time = Time.time;
            Vector3 d = pc.transform.position - transform.position; d.y = 0f;
            bool n = d.magnitude < 260f;
            if (n != near) { near = n; foreach (Transform c in transform) c.gameObject.SetActive(n); for (int i = 0; n && i < floes.Length; i++) floes[i].gameObject.SetActive(back[i] <= 0f); }
            if (!near) return;
            var b = Boat.I; bool sailing = b != null && b.Aboard && !b.Wrecked;
            Vector3 bp = b != null ? b.transform.position : Vector3.zero, bow = b != null ? bp + b.transform.forward * 2.4f : Vector3.zero;
            for (int i = 0; i < floes.Length; i++)
            {
                Vector3 p = rest[i];
                if (back[i] > 0f)
                {
                    back[i] -= dt;
                    if (back[i] > 0f || (sailing && Flat(bp, p) < 45f)) continue;
                    back[i] = 0f; floes[i].gameObject.SetActive(true);
                }
                p.y = Waves.Height(p.x, p.z) * 0.6f + 0.02f;
                floes[i].position = p;
                floes[i].localRotation = Quaternion.Euler(Mathf.Sin(time * 0.7f + phase[i]) * 1.6f, phase[i] * 57f + Mathf.Sin(time * 0.1f + phase[i]) * 8f, Mathf.Cos(time * 0.6f + phase[i]) * 1.6f);
                if (sailing && (Flat(bow, p) < size[i] + 0.7f || Flat(bp, p) < size[i] + 0.8f)) Crack(i, p, b);
            }
            for (int i = bits.Count - 1; i >= 0; i--)
            {
                var k = bits[i]; k.age += dt;
                if (k.age > 5f) { Destroy(k.t.gameObject); bits.RemoveAt(i); continue; }
                k.v = Vector3.Lerp(k.v, Vector3.zero, dt * 0.9f);
                Vector3 q = k.t.position + k.v * dt; q.y = Waves.Height(q.x, q.z) * 0.6f - Mathf.Max(0f, k.age - 2.5f) * 0.4f;
                k.t.position = q; k.t.Rotate(Mathf.Sin(k.age * 5f) * 14f * dt, k.spin * dt, 0f, Space.World);
            }
        }

        static float Flat(Vector3 a, Vector3 b) { float x = a.x - b.x, z = a.z - b.z; return Mathf.Sqrt(x * x + z * z); }

        void Crack(int i, Vector3 p, Boat b)
        {
            back[i] = 70f;
            for (int s = -1; s <= 1; s += 2)
            {
                var t = Instantiate(floes[i].gameObject, p + b.transform.right * (s * size[i] * 0.4f), Quaternion.Euler(0f, Random.value * 360f, 0f), transform).transform;
                t.localScale = floes[i].localScale * 0.58f;
                bits.Add(new Bit { t = t, v = b.transform.right * (s * (1.2f + Mathf.Abs(b.Speed) * 0.25f)) + b.transform.forward * b.Speed * 0.15f, spin = s * 40f });
            }
            floes[i].gameObject.SetActive(false);
            FxLibrary.Splash(p, 0.9f + size[i] * 0.25f);
            AudioHub.Play(AudioHub.Snap, 0.5f, Random.Range(0.6f, 0.85f)); AudioHub.Play(AudioHub.Thud, 0.35f, Random.Range(0.7f, 0.9f));
            PlayerController.Shake(0.16f);
            b.Grind(0.82f);
        }
    }

    /// Small things on an island stop drawing when you are far away from it.
    public class IsleDetail : MonoBehaviour
    {
        public int isle;
        bool on = true; float wait;
        void Update()
        {
            wait -= Time.deltaTime;
            if (wait > 0f || PlayerController.I == null) return;
            wait = 0.5f;
            // near the lens or near your feet: in a film the camera can be far away, and the dock must still hold you
            var s = Isles.All[isle]; var p = PlayerController.I.transform.position; float d = Isles.Away(s, p.x, p.z);
            if (Camera.main != null) { var c = Camera.main.transform.position; d = Mathf.Min(d, Isles.Away(s, c.x, c.z)); }
            float wide = Mathf.Clamp((s.radius - 66f) * 4f, 0f, 90f); float sunk = s.id == "city" ? 1050f : 160f;      // the shark ride goes far out round Fathom, and the whole city has to stay
            bool now = d < (on ? 185f : 170f) + (s.sunk ? sunk : wide);
            if (now == on) return;
            on = now;
            foreach (Transform t in transform) t.gameObject.SetActive(on);
        }
    }
}
