using UnityEngine;

namespace LanternCove
{
    /// The round door of the great lock. It rolls aside like a coin when a film looks out through it, and shuts again.
    public class LockGate : MonoBehaviour
    {
        public Transform door; Vector3 home; float open;
        /// 0 shut, 1 open. Below 0: the door decides for itself.
        public float Open = -1f;
        void Awake() => home = door.localPosition;
        void Update()
        {
            float want = Open; if (want < 0f) { want = 0f; var c = Camera.main; if (c != null && Cutscene.I != null && Cutscene.I.Blocking) { var d = door.position - c.transform.position; if (d.magnitude < 45f && Vector3.Dot(d.normalized, c.transform.forward) > 0.3f) want = 1f; } }
            if (Mathf.Approximately(open, want)) return; open = Mathf.MoveTowards(open, want, Time.deltaTime * 0.8f); float e = open * open * (3f - 2f * open) * 19f; door.localPosition = home + Vector3.right * e; door.localRotation = Quaternion.Euler(0f, 0f, -e / 11f * Mathf.Rad2Deg);
        }
    }
}
