using UnityEngine;

namespace LanternCove
{
    /// Something far too big for a fishing line: the Dune Worm (SandWorm) and the Bubble Whale (Whale).
    /// FishingController.Worm.cs runs the fight for both and only talks to this.
    public abstract class Beast : MonoBehaviour
    {
        public int Stage { get; set; }
        /// How far down it dives (0..1), and is it worn out?
        public float Depth { get; set; }
        public bool Weary { get; set; }
        /// The player's eyes follow it (scenes).
        public bool Watched { get; set; }
        /// Water gushes out of it.
        public bool Spout { get; set; }
        public abstract bool Airborne { get; }
        public abstract Vector3 Head { get; }
        /// Where the line ends.
        public abstract Vector3 Mouth { get; }
        /// Pushes a point that is inside its body out to the skin: the line lies on it and never goes through.
        public virtual Vector3 Clear(Vector3 p, float room) => p;
        public abstract void SwimTo(Vector3 p);
        /// The moment before a leap: it gets itself ready where you can only half see it.
        public virtual void Gather(Vector3 land) { }
        public abstract void Leap(float seconds, float height, Vector3 land);
        public abstract void Rise(Vector3 at, float seconds);
        public abstract void Beach(Vector3 at);
        public abstract void Sink();
    }
}
