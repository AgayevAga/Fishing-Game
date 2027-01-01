using System;
using UnityEngine;

namespace LanternCove
{
    /// Dulcie's turning cake. Sits on the part that turns, next to its IcingHost; y is up. Hold still over it and it draws a ring by itself; move and you get waves.
    public class TurnCake : MonoBehaviour
    {
        /// Degrees a second; one round is about seven seconds. 0: something else turns it (CakeStage).
        public float speed = 52f;
        /// So much up and down still counts as a clean ring (metres). It only decides what she says: both are fine.
        public float clean = 0.09f;
        /// Once round without stopping. true: a clean ring, false: waves.
        public event Action<bool> Ringed;
        float round, low, high, inner, outer, off, now, was; bool on;

        void Update()
        {
            float dt = Time.deltaTime; now = Mathf.MoveTowards(now, speed, dt * 40f); if (speed != 0f) transform.Rotate(0f, now * dt, 0f, Space.Self); float yaw = transform.localEulerAngles.y, went = Mathf.Abs(Mathf.DeltaAngle(was, yaw)); was = yaw; var fc = FishingController.I; if (fc == null) return;
            bool here = fc.IcingPouring && fc.IcingOver(out var s) && s.host != null && s.host.transform == transform; if (!here) { off += dt; if (off > 0.25f) on = false; return; } off = 0f; fc.IcingOver(out s);
            var l = transform.InverseTransformPoint(s.p); float r = new Vector2(l.x, l.z).magnitude; if (!on) { on = true; round = 0f; low = high = l.y; inner = outer = r; }
            round += went; low = Mathf.Min(low, l.y); high = Mathf.Max(high, l.y); inner = Mathf.Min(inner, r); outer = Mathf.Max(outer, r);
            if (round < 345f) return; bool ring = Mathf.Max(high - low, outer - inner) * transform.lossyScale.x < clean; on = false; if (ring) { AudioHub.Play(AudioHub.Chime, 0.5f, 1.2f); FxLibrary.Sparkle(s.p, 0.8f); } Ringed?.Invoke(ring);
        }
    }
}
