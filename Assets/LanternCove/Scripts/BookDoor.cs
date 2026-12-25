using UnityEngine;

namespace LanternCove
{
    /// The open door of the old library. Nobody lives here: E, and you read (Chapter.LibraryScene).
    public class BookDoor : MonoBehaviour
    {
        public static BookDoor I { get; private set; }
        public float reach = 5.5f;
        public static bool Near { get; private set; }
        public const string Prompt = "Read the old books";

        void OnEnable() { I = this; }
        void OnDisable() { if (I == this) { I = null; Near = false; } }

        void Update()
        {
            var pc = PlayerController.I; var loop = GameLoop.I; var fc = FishingController.I; var c = Chapter.I;
            Near = pc != null && c != null && loop != null && loop.State == RunState.Running && !c.LibraryHeard && c.Now >= Chapter.Stage.Boat && (Boat.I == null || !Boat.I.Aboard)
                && (fc == null || fc.State == FishState.Idle) && (pc.transform.position - transform.position).magnitude < reach && !(Cutscene.I != null && Cutscene.I.Blocking);
            if (Near && Hand.Use(Hand.Thing.Books)) c.ReadBooks();
        }
    }
}
