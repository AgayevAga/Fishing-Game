using System;
using UnityEngine;

namespace LanternCove
{
    /// The cake with one bite missing hangs from your line and slowly turns, while Dulcie walks round it. Swing the mouse to turn it.
    /// The bite is on the cake's own z side. If she sees it, Seen is called (somebody shouts "Look! A cloud!") and it turns away by itself; nothing is lost.
    ///   CakeHang.Play(cake, () => her eyes, 14f, () => the talk goes on)
    public class CakeHang : MonoBehaviour
    {
        public static event Action Seen;
        static CakeHang me; Transform cake; Func<Vector3> eyes; Action done; float left, stare, calm = 2.5f;

        public static void Play(Transform cake, Func<Vector3> eyes, float seconds, Action done)
        {
            if (me != null) Destroy(me.gameObject); me = new GameObject("CakeHang").AddComponent<CakeHang>(); me.cake = cake; me.eyes = eyes; me.left = seconds; me.done = done; FishingController.I?.IcingHang(cake);
        }
        public static void Stop() { if (me != null) Destroy(me.gameObject); }
        void OnDestroy() { if (me != this) return; me = null; FishingController.I?.IcingUnhang(); }

        void Update()
        {
            var fc = FishingController.I; if (fc == null || cake == null) { End(); return; } if (!fc.IcingHanging) fc.IcingHang(cake);      // the line was reset by something else
            float dt = Time.deltaTime; left -= dt; calm -= dt; var to = Vector3.ProjectOnPlane(eyes() - cake.position, Vector3.up); bool sees = calm <= 0f && to.sqrMagnitude > 0.01f && Vector3.Angle(Vector3.ProjectOnPlane(cake.forward, Vector3.up), to) < 48f;
            stare = sees ? stare + dt : 0f; if (stare > 0.45f) { stare = 0f; calm = 4f; fc.IcingTwist(Vector3.SignedAngle(to, cake.forward, Vector3.up) >= 0f ? 260f : -260f); AudioHub.Play(AudioHub.Whoosh, 0.3f, 1.3f); Seen?.Invoke(); }
            if (left <= 0f && calm < 2.5f) End();
        }
        void End() { var d = done; done = null; Destroy(gameObject); d?.Invoke(); }
    }
}
