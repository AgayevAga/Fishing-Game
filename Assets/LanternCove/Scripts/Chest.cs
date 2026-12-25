using System.Collections.Generic;
using UnityEngine;

namespace LanternCove
{
    /// The chest your materials live in. There is one on every island and one on your boat, and they all
    /// hold the same things (Tackle.Shed). Look at it and press E: the lid opens and you see what is inside.
    public class Chest : MonoBehaviour
    {
        public Transform lid;                // its pivot is the back hinge
        static readonly List<Chest> all = new List<Chest>();
        /// The chest you are looking at, or null.
        public static Chest Near { get; private set; }
        /// The open one: the HUD shows what is in it.
        public static Chest Opened { get; private set; }
        float open; bool onBoat;

        void OnEnable() { all.Add(this); onBoat = GetComponentInParent<Boat>() != null; }
        void OnDisable() { all.Remove(this); if (Near == this) Near = null; if (Opened == this) Opened = null; }

        public static string Prompt => Near == null ? null : Opened == Near ? "Close the chest" : "Open the chest";

        void Update()
        {
            var cam = Camera.main; var loop = GameLoop.I; var fc = FishingController.I;
            if (cam == null || loop == null) return;
            bool aboard = Boat.I != null && Boat.I.Aboard;
            Vector3 to = transform.position + Vector3.up * 0.35f - cam.transform.position;
            bool near = loop.State == RunState.Running && aboard == onBoat && (fc == null || fc.State == FishState.Idle) && to.magnitude < 3.6f
                && Vector3.Angle(cam.transform.forward, to) < (onBoat ? 13f : 26f) && NoteProp.Focused == null && Merchant.Here == null;
            if (near) Near = this; else if (Near == this) Near = null;
            if (Opened == this && (to.magnitude > 4.2f || loop.State != RunState.Running || (fc != null && fc.State != FishState.Idle))) Close();
            if (near && Hand.Use(Hand.Thing.Chest))
            {
                if (Opened == this) Close();
                else
                {
                    Opened = this;
                    loop.StoreFinds();
                    AudioHub.Play(AudioHub.Thud, 0.3f, 1.5f); AudioHub.Play(AudioHub.Chime, 0.35f, 1.2f);
                    FxLibrary.Sparkle(transform.position + Vector3.up * 0.7f, 0.6f);
                }
            }
            open = Mathf.MoveTowards(open, Opened == this ? 1f : 0f, Time.deltaTime * 3.2f);
            if (lid != null) lid.localRotation = Quaternion.Euler(-105f * Mathf.SmoothStep(0f, 1f, open) - Mathf.Sin(open * Mathf.PI) * 6f, 0f, 0f);
        }

        void Close() { Opened = null; AudioHub.Play(AudioHub.Thud, 0.25f, 1.1f); }
    }

    /// A bin by the dock: E opens your bag with the bin beside it, for fish you don't want.
    public class Bin : MonoBehaviour
    {
        public static Bin Near { get; private set; }
        void OnDisable() { if (Near == this) Near = null; }

        void Update()
        {
            var pc = PlayerController.I; var loop = GameLoop.I; var fc = FishingController.I;
            if (pc == null || loop == null) return;
            Vector3 d = transform.position - pc.transform.position; d.y = 0f;
            bool near = loop.State == RunState.Running && !(Boat.I != null && Boat.I.Aboard) && (fc == null || fc.State == FishState.Idle) && d.magnitude < 2f
                && Vector3.Angle(pc.transform.forward, d) < 45f && Chest.Near == null && NoteProp.Focused == null && Merchant.Here == null && !MarketZone.InShop;
            if (near) Near = this; else if (Near == this) Near = null;
            if (near && Hand.Use(Hand.Thing.Bin)) { loop.OpenBag(); AudioHub.Play(AudioHub.Thud, 0.3f, 1.3f); }
        }
    }
}
