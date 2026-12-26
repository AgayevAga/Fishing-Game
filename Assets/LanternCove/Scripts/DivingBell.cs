using UnityEngine;

namespace LanternCove
{
    /// Otto's bell: old copper, five round windows, a bench all round (room for five) and a heavy door. The pivot is on the ground under it, the door looks along forward.
    public class DivingBell : MonoBehaviour
    {
        public Transform hatch;
        /// How far the door stands open, 0 to 1. It swings there by itself.
        public float Open = 1f;
        public const float Floor = 0.37f;
        float shown = -1f, speed;

        /// Another one of the bell in Under, on its long chain, with the door shut. Null when Under is not in the scene.
        public static DivingBell Make(Vector3 at)
        {
            if (UnderWreck.I == null || UnderWreck.I.bellModel == null) return null;
            var g = Instantiate(UnderWreck.I.bellModel, at, Quaternion.identity); g.name = "DivingBell"; g.SetActive(true); var b = g.GetComponent<DivingBell>(); b.Open = 0f; b.Snap(); return b;
        }
        /// Where one of five stands inside, in the world: 0 to 4 round the back, looking at the door.
        public Vector3 Seat(int i) { float a = (100f + 40f * i) * Mathf.Deg2Rad; return transform.TransformPoint(new Vector3(Mathf.Sin(a) * 0.78f, Floor, Mathf.Cos(a) * 0.78f)); }
        /// On the ground before the door.
        public Vector3 Door => transform.TransformPoint(new Vector3(0f, 0f, 2.6f));
        public void Snap() { shown = Open; speed = 0f; Turn(); }
        void Turn() { if (hatch != null) hatch.localRotation = Quaternion.Euler(0f, -112f * shown, 0f); }
        void Update()
        {
            if (shown < 0f) { Snap(); return; }
            if (Mathf.Abs(shown - Open) < 0.0005f && Mathf.Abs(speed) < 0.001f) return;
            float dt = Mathf.Min(Time.deltaTime, 0.03f); speed += ((Open - shown) * 26f - speed * 6.5f) * dt; shown += speed * dt;      // heavy: it goes a little too far and comes back
            if (shown < 0f) { shown = 0f; speed *= -0.25f; }
            Turn();
        }
    }
}
