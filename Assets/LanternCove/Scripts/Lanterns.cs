using UnityEngine;

namespace LanternCove
{
    /// How far you have come, counted in steps between the islands (there used to be a big lantern in the sea
    /// for each; nothing stands out there now). Setting foot on an island takes all the steps on the way to
    /// it. It moves the story's level on and opens more at the workbench.
    public class Lanterns : MonoBehaviour
    {
        public static Lanterns I { get; private set; }

        /// How many steps you have taken once you are on this island.
        public static int LitAt(Isle isle) { int n = 0; for (int i = 1; i <= isle.index; i++) n += Isles.All[i].route.Length; return n; }
        public static int Total => LitAt(Isles.All[Isles.All.Length - 1]) + 1;

        public int Lit { get; private set; }

        void Awake() { I = this; }
        void OnDestroy() { if (I == this) I = null; }

        public void Catch(int upTo)
        {
            upTo = Mathf.Min(upTo, Total);
            if (Lit >= upTo) return;
            Lit = upTo;
            Progression.I?.SetLevel(Lit + 1);
        }

        public void LoadState(int lit)
        {
            // an old game may have lit lanterns on a way it never finished: count the islands instead
            int been = 0; foreach (var s in Isles.All) if (Isles.Been(s)) been = Mathf.Max(been, LitAt(s));
            Lit = Mathf.Clamp(Mathf.Max(lit, been), 0, Total);
            Begin();
        }

        /// After a load or on a new game.
        public void Begin() => Progression.I?.SetLevel(Lit + 1, true);
    }
}
