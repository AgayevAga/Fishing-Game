using System;
using UnityEngine;

namespace LanternCove
{
    public enum TimeBand { Dawn, Day, Dusk, Night }

    [Flags]
    public enum TimeMask { None = 0, Dawn = 1, Day = 2, Dusk = 4, Night = 8, Any = 15 }

    /// The island's 24-hour clock. A full day takes dayMinutes of real time.
    public class WorldClock : MonoBehaviour
    {
        public static WorldClock I { get; private set; }

        [Tooltip("Real minutes for one full 24-hour day.")]
        public float dayMinutes = 14f;
        [Range(0f, 24f)] public float startHour = 6.5f;
        /// Clock speed multiplier (god mode: 0 = frozen, 1 = normal, 10, 60...).
        public float speed = 1f;

        public float Hour { get; private set; }
        public int Day { get; private set; } = 1;

        public event Action<TimeBand> BandChanged;
        public event Action<int> NewDay;

        TimeBand band;

        public TimeBand Band => band;
        public TimeMask BandMask => (TimeMask)(1 << (int)band);

        void Awake()
        {
            I = this;
            Hour = startHour;
            band = BandOf(Hour);
        }

        void OnDestroy()
        {
            if (I == this) I = null;
        }

        void Update()
        {
            var loop = GameLoop.I;
            if (loop != null && loop.State != RunState.Running) return;
            Advance(Time.deltaTime * speed * 24f / (dayMinutes * 60f));
        }

        public void Advance(float hours)
        {
            Hour += hours;
            while (Hour >= 24f) { Hour -= 24f; Day++; NewDay?.Invoke(Day); }
            var b = BandOf(Hour);
            if (b != band) { band = b; BandChanged?.Invoke(b); }
        }

        /// Jump straight to an hour (debug and verification).
        public void SetHour(float h)
        {
            Hour = Mathf.Repeat(h, 24f);
            var b = BandOf(Hour);
            if (b != band) { band = b; BandChanged?.Invoke(b); }
        }

        public static TimeBand BandOf(float h)
        {
            if (h >= 5f && h < 8f) return TimeBand.Dawn;
            if (h >= 8f && h < 17.5f) return TimeBand.Day;
            if (h >= 17.5f && h < 20.5f) return TimeBand.Dusk;
            return TimeBand.Night;
        }

        public string ClockText
        {
            get
            {
                int h = Mathf.FloorToInt(Hour);
                int m = Mathf.FloorToInt((Hour - h) * 60f / 10f) * 10;
                int h12 = h % 12 == 0 ? 12 : h % 12;
                return $"{h12}:{m:00} {(h < 12 ? "AM" : "PM")}";
            }
        }

        public static string BandName(TimeBand b) => b switch
        {
            TimeBand.Dawn => "Dawn",
            TimeBand.Day => "Day",
            TimeBand.Dusk => "Dusk",
            _ => "Night",
        };
    }
}
