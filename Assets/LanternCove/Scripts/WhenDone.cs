using UnityEngine;

namespace LanternCove
{
    /// Shows some things once a part of the story has happened (Chapter.Done) and hides others:
    /// the oasis full of water, the fires of Snowdrift Isle.
    public class WhenDone : MonoBehaviour
    {
        public string key;
        public GameObject[] show = System.Array.Empty<GameObject>(), hide = System.Array.Empty<GameObject>();
        float next;
        /// A scene is showing this one happen: leave it alone until it is done.
        public static string Held;
        static readonly System.Collections.Generic.List<WhenDone> all = new System.Collections.Generic.List<WhenDone>();
        public static WhenDone Of(string key) { foreach (var w in all) if (w.key == key) return w; return null; }
        void Awake() { all.Add(this); }
        void OnDestroy() { all.Remove(this); }

        void Update()
        {
            if (key == Held) return;
            next -= Time.deltaTime;
            if (next > 0f) return;
            next = 0.4f;
            bool done = Chapter.Done(key);
            foreach (var g in show) if (g != null && g.activeSelf != done) g.SetActive(done);
            foreach (var g in hide) if (g != null && g.activeSelf == done) g.SetActive(!done);
        }
    }
}
