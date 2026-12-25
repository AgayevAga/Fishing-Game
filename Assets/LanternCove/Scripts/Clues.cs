using System.Collections.Generic;
using UnityEngine;

namespace LanternCove
{
    /// Clues: how you find new fish without grinding for luck. A clue says where, and when a
    /// fish you haven't caught bites. Barnaby shares one a day when you sell to him, and a
    /// fish that slips off the line leaves one behind. Follow a clue and that fish bites often.
    public class Clues : MonoBehaviour
    {
        public static Clues I { get; private set; }

        // chance per bite that a clued fish is the one that comes
        public const float Comes = 0.35f;

        public readonly HashSet<string> Known = new HashSet<string>();
        int barnabyDay = -1;

        void Awake() { I = this; }
        void OnDestroy() { if (I == this) I = null; }

        static bool Caught(FishSpecies f) => GameLoop.I != null && GameLoop.I.Discovered.Contains(f.name);
        public bool Has(FishSpecies f) => f != null && Known.Contains(f.name);
        /// A clue you can still follow: a fish you haven't met, or one the lantern asks for.
        public bool Open(FishSpecies f) => (Has(f) && !Caught(f));

        /// False when it was no news (junk, already caught, or already known).
        public bool Learn(FishSpecies f)
        {
            if (f == null || f.junk || f.quest || FishTable.Find(f.name) == null || Caught(f)) return false;
            return Known.Add(f.name);
        }

        public static string Where(FishSpecies f)
        {
            if (f.zones == ZoneMask.Any) return "in any water";
            // name only a couple of places: a clue, not a table
            var names = new List<string>();
            for (int i = 1; i <= Island.Zones && names.Count < 2; i++)
            {
                var z = (WaterZone)i;
                if ((f.zones & Island.MaskOf(z)) != 0 && Progression.Open(z)) names.Add(Island.ZoneName(z));
            }
            return names.Count == 0 ? "somewhere you can't fish yet" : "in " + string.Join(" or ", names);
        }

        public static string When(FishSpecies f)
        {
            string t = f.times switch
            {
                TimeMask.Any => "",
                TimeMask.Day => " in full daylight",
                TimeMask.Dawn | TimeMask.Day => " in the morning",
                TimeMask.Dawn | TimeMask.Day | TimeMask.Dusk => " while the sun is up",
                _ => " at " + FishSpecies.TimesText(f.times).ToLower().Replace("/", " or "),
            };
            string w = f.weather == WeatherMask.Any ? "" : ", when the sky is " + FishSpecies.WeatherText(f.weather, f.Snowy).ToLower()
                .Replace("snowfall", "full of snow").Replace("blizzard", "a blizzard").Replace("rain", "rainy").Replace("storm", "stormy").Replace("fog", "foggy").Replace("/", " or ");
            return t + w;
        }

        static string Shape(FishSpecies f) => f.size >= 0.75f ? "Something big" : f.size >= 0.5f ? "Something" : "Something small";

        public static string Text(FishSpecies f) => $"{Shape(f)} bites {Where(f)}{When(f)}.";

        /// One new clue per in-game day: the plainest fish round here you haven't met.
        public string FromBarnaby()
        {
            int day = WorldClock.I != null ? WorldClock.I.Day : 1;
            if (day == barnabyDay) return null;
            FishSpecies pick = null;
            foreach (var f in FishTable.All)
            {
                if (f.junk || f.quest || Caught(f) || Has(f) || (f.zones & Progression.OpenMask) == 0) continue;
                if (Island.VillageOnly && (f.zones & Island.MaskOf(Isles.Here.water)) == 0) continue;      // about the island you are on
                if (pick == null || f.value < pick.value) pick = f;
            }
            if (pick == null || !Learn(pick)) return null;
            barnabyDay = day;
            return Text(pick);
        }

        /// The clued fish that answers this cast, or null.
        public FishSpecies Roll(WaterZone zone, TimeMask time, WeatherMask weather)
        {
            var open = new List<FishSpecies>();
            foreach (var f in FishTable.All) if (Open(f) && f.CanBite(zone, time, weather)) open.Add(f);
            return open.Count > 0 && Random.value < Comes ? open[Random.Range(0, open.Count)] : null;
        }

        public void LoadState(List<string> known)
        {
            Known.Clear();
            if (known != null) foreach (var n in known) if (FishTable.Find(n) != null) Known.Add(n);
        }
    }
}
