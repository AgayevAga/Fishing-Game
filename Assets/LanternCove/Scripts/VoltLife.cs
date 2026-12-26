using UnityEngine;

namespace LanternCove
{
    /// The small life of Thunder Isle: sparks that hop from post to post along the rails, the spark that lives in the gap of
    /// the gates, beetles with a lamp behind, the third step (it is live), and only the nearest lamps really lit.
    public class VoltLife : MonoBehaviour
    {
        public Vector3[] posts;                  // glass posts in the order a spark runs along them
        public Vector3[] gaps;                   // pairs: the two horns of each gate
        public Light[] lamps; public int lit = 7;
        public Transform[] beetles;
        public Vector3 step; public Vector3 stepAcross;       // the middle of the live step, and half of its width to one side
        public float stepDeep = 0.36f;

        struct Hop { public int at, way; public float t; }
        readonly Hop[] hops = new Hop[4]; Vector3[] homes; float[] seeds; float nextGap, lampWait, sting;

        void Start()
        {
            homes = new Vector3[beetles != null ? beetles.Length : 0]; seeds = new float[homes.Length];
            for (int i = 0; i < homes.Length; i++) { homes[i] = beetles[i].position; seeds[i] = Random.value * 50f; }
            for (int i = 0; i < hops.Length; i++) hops[i] = new Hop { at = -1, t = Random.value * 2f };
        }

        void Update()
        {
            var pc = PlayerController.I; if (pc == null || VoltSky.Here < 0.2f) return;
            float dt = Time.deltaTime, now = Time.time; var me = pc.transform.position;

            lampWait -= dt;
            if (lampWait <= 0f && lamps != null) { lampWait = 0.35f; Nearest(Camera.main != null ? Camera.main.transform.position : me); }

            // the spark in the gate
            nextGap -= dt;
            if (nextGap <= 0f && gaps != null)
            {
                nextGap = Random.Range(0.35f, 1.5f) * (1f - 0.6f * VoltSky.Charge);
                for (int i = 0; i + 1 < gaps.Length; i += 2) if ((gaps[i] - me).sqrMagnitude < 45f * 45f) VoltSky.Arc(gaps[i], gaps[i + 1], 0.05f, 0.16f);
            }

            // sparks out for a run along the rails
            if (posts != null && posts.Length > 2) for (int i = 0; i < hops.Length; i++) Run(ref hops[i], me, dt);

            for (int i = 0; i < homes.Length; i++)
            {
                float s = seeds[i], t = now * 0.55f + s; var p = homes[i] + new Vector3(Mathf.Sin(t) * 1.5f + Mathf.Sin(t * 2.7f) * 0.35f, Mathf.Sin(t * 1.9f) * 0.45f, Mathf.Cos(t * 0.8f) * 1.4f);
                var v = p - beetles[i].position; beetles[i].position = p; if (v.sqrMagnitude > 1e-7f) beetles[i].rotation = Quaternion.Slerp(beetles[i].rotation, Quaternion.LookRotation(v) * Quaternion.Euler(-22f + Mathf.Sin(now * 31f + s) * 3f, 0f, Mathf.Sin(t * 1.3f) * 14f), dt * 6f);
            }

            // the third step
            sting -= dt; var d = me - step; var across = stepAcross.normalized; float side = Vector3.Dot(d, across), along = Mathf.Sqrt(Mathf.Max(0f, d.x * d.x + d.z * d.z - side * side));
            if (sting <= 0f && Mathf.Abs(side) < stepAcross.magnitude && along < stepDeep && d.y > -0.35f && d.y < 0.4f && pc.Rising <= 0.1f)
            {
                sting = 0.9f; var foot = new Vector3(me.x, step.y, me.z);
                for (int i = 0; i < 3; i++) { float a = Random.value * 6.28f; VoltSky.Arc(foot + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.9f, foot + Vector3.up * Random.Range(0.4f, 0.9f), 0.022f, 0.2f); }
                VoltSky.Sparks(foot, 10, 3.5f); pc.Launch(4.6f); PlayerController.Shake(0.1f); Cutscene.Sfx("sfx_spark", 0.6f, Random.Range(0.95f, 1.1f), AudioHub.Snap);
            }
        }

        void Run(ref Hop h, Vector3 me, float dt)
        {
            h.t -= dt;
            if (h.at < 0)
            {
                if (h.t > 0f) return;
                int q = Random.Range(0, posts.Length); h.t = 0.25f; if ((posts[q] - me).sqrMagnitude > 26f * 26f) return;
                h.at = q; h.way = Random.value < 0.5f ? 1 : -1; h.t = 0f;
            }
            if (h.t > 0f) return;
            int next = h.at + h.way;
            if (next < 0 || next >= posts.Length || (posts[next] - posts[h.at]).sqrMagnitude > 16f || Random.value < 0.06f) { VoltSky.Sparks(posts[h.at], 4, 2.2f); h.at = -1; h.t = Random.Range(0.8f, 4f); return; }
            VoltSky.Arc(posts[h.at] + Vector3.up * 0.04f, posts[next] + Vector3.up * 0.04f, 0.018f, 0.13f); h.at = next; h.t = Random.Range(0.12f, 0.2f);
        }

        /// Only a handful of real lights at a time: the ones closest to the lens. The rest still glow by themselves.
        void Nearest(Vector3 eye)
        {
            foreach (var l in lamps)
            {
                if (l == null) continue; float d = (l.transform.position - eye).sqrMagnitude; int closer = 0;
                foreach (var o in lamps) if (o != null && o != l && (o.transform.position - eye).sqrMagnitude < d && ++closer >= lit) break;
                bool on = closer < lit && d < 60f * 60f; if (l.enabled != on) l.enabled = on;
            }
        }
    }
}
