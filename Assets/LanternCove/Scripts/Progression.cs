using System;
using System.Collections.Generic;
using UnityEngine;

namespace LanternCove
{
    /// How far the story has come. The level is one more than the lanterns you have lit (Lanterns):
    /// it paces Barnaby's talks, the notes and the island's mood, and is never shown as a number.
    /// Also knows which water your rod can fish.
    public class Progression : MonoBehaviour
    {
        public static Progression I { get; private set; }

        public const int MaxLevel = 10;   // all nine lanterns lit

        public int Level { get; private set; } = 1;

        public event Action<int> LeveledUp;

        void Awake() { I = this; }
        void OnDestroy() { if (I == this) I = null; }

        /// Called by Lanterns. quiet: a loaded game, nothing new has happened.
        public void SetLevel(int level, bool quiet = false)
        {
            level = Mathf.Clamp(level, 1, MaxLevel);
            if (level == Level) return;
            Level = level;
            if (!quiet) LeveledUp?.Invoke(Level);
        }

        /// Water opens with your rod (Tackle.RodFor).
        public static bool Open(WaterZone z) => z == WaterZone.None || Tackle.I == null
            || (FishingController.I != null && FishingController.I.GodMode) || Tackle.I.RodTier >= Tackle.RodFor(z);

        /// Every water the player may fish right now.
        public static ZoneMask OpenMask
        {
            get
            {
                ZoneMask m = ZoneMask.None;
                for (int i = 1; i <= Island.Zones; i++) if (Open((WaterZone)i) && (!Island.VillageOnly || (Isles.Of((WaterZone)i) is Isle s && Isles.Been(s)))) m |= Island.MaskOf((WaterZone)i);
                return m;
            }
        }
    }
}
