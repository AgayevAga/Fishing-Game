using System.Collections.Generic;
using UnityEngine;

namespace LanternCove
{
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
