using UnityEngine;

namespace LanternCove
{
    /// The librarian keeps out of sight until you have fallen asleep over the books (Chapter.LibraryScene).
    public class Shy : MonoBehaviour
    {
        public GameObject who;
        void Awake() { if (who != null) who.SetActive(false); }
        void Update() { var c = Chapter.I; if (who == null || c == null) return; bool on = c.LibraryHeard || c.Woken; if (who.activeSelf != on) who.SetActive(on); }
    }
}
