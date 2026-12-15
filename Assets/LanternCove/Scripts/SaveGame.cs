using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace LanternCove
{
    /// One autosave slot as versioned JSON in persistentDataPath. Plain data only (ids, numbers, flags).
    /// Written atomically: temp file → previous save kept as .bak → rename. Loads fall back to .bak.
    public static class SaveGame
    {
        public const int Version = 1;

        [Serializable]
        public class Data
        {
            public int version = Version;
            public int coins, fishCount, level = 1, xp;
            public string bestCatch = "";
            public List<string> owned = new List<string>();
            public List<string> discovered = new List<string>();
            public List<string> countNames = new List<string>();
            public List<int> countValues = new List<int>();
            public List<string> bestNames = new List<string>();
            public List<float> bestValues = new List<float>();
            public List<string> bagFish = new List<string>();
            public List<int> bagCounts = new List<int>();
            public List<int> bagValues = new List<int>();
            public List<string> notes = new List<string>();
            public int heardTalk;
            public int tutorialStep;
            public bool tutorialDone;
            public int ending;
            public bool epilogueHeard;
            public List<string> tank = new List<string>();
            public List<string> decor = new List<string>();
            public List<string> starNames = new List<string>();
            public List<int> starBits = new List<int>();
            public int gifts, goldenLures, bestStreak;
            public List<string> legends = new List<string>();
        }

        static string Dir => Application.persistentDataPath;
        public static string Path => System.IO.Path.Combine(Dir, "lanterncove_save.json");
        public static bool Exists => File.Exists(Path) || File.Exists(Path + ".bak");

        /// Set false in tests to keep the editor's save untouched. In the editor the switch is kept
        /// in SessionState, so it survives script reloads and the exit-save when Play mode stops.
        public static bool Enabled
        {
#if UNITY_EDITOR
            get => !UnityEditor.SessionState.GetBool("lc_saves_off", false);
            set => UnityEditor.SessionState.SetBool("lc_saves_off", !value);
#else
            get => true;
            set { }
#endif
        }

        public static Data Capture()
        {
            var d = new Data();
            var loop = GameLoop.I;
            if (loop != null)
            {
                d.coins = loop.Coins;
                d.fishCount = loop.FishCount;
                d.bestCatch = loop.BestCatch != null ? loop.BestCatch.name : "";
                d.discovered.AddRange(loop.Discovered);
                foreach (var kv in loop.CaughtCount) { d.countNames.Add(kv.Key); d.countValues.Add(kv.Value); }
                foreach (var kv in loop.BestSize) { d.bestNames.Add(kv.Key); d.bestValues.Add(kv.Value); }
                foreach (var s in loop.Bag.slots)
                {
                    d.bagFish.Add(s.Empty ? "" : s.fish.name);
                    d.bagCounts.Add(s.Empty ? 0 : s.count);
                    d.bagValues.Add(s.Empty ? 0 : s.value);
                }
            }
            var p = Progression.I;
            if (p != null) { d.level = p.Level; d.xp = p.Xp; d.owned.AddRange(p.Owned); }
            var st = Story.I;
            if (st != null) { d.notes.AddRange(st.Found); d.heardTalk = st.HeardTalk; }
            var tut = Tutorial.I;
            if (tut != null) { d.tutorialStep = tut.StepIndex; d.tutorialDone = tut.Done; }
            var ln = LongNight.I;
            if (ln != null) { d.ending = (int)ln.Chosen; d.epilogueHeard = ln.EpilogueHeard; }
            var tank = TrophyTank.I;
            if (tank != null) { d.tank.AddRange(tank.Donated); d.decor.AddRange(tank.Decor); }
            if (Thrills.I != null) Thrills.I.Capture(d.starNames, d.starBits, out d.gifts, out d.goldenLures, out d.bestStreak);
            if (Legends.I != null) d.legends.AddRange(Legends.I.Caught);
            return d;
        }

        public static void Save()
        {
            if (!Enabled || GameLoop.I == null || GameLoop.I.State == RunState.Ready) return;
            try
            {
                string json = JsonUtility.ToJson(Capture(), true);
                string tmp = Path + ".tmp";
                File.WriteAllText(tmp, json);
                if (File.Exists(Path)) File.Copy(Path, Path + ".bak", true);
                if (File.Exists(Path)) File.Delete(Path);
                File.Move(tmp, Path);
            }
            catch (Exception e) { Debug.LogWarning("Lantern Cove: could not save: " + e.Message); }
        }

        /// Loads the save into the live game. Returns false when there is nothing (valid) to load.
        public static bool Load()
        {
            if (!Enabled) return false;
            foreach (var p in new[] { Path, Path + ".bak" })
            {
                if (!File.Exists(p)) continue;
                try
                {
                    var d = JsonUtility.FromJson<Data>(File.ReadAllText(p));
                    if (d == null || d.version <= 0) continue;
                    if (d.version > Version) { Debug.LogWarning("Lantern Cove: save is from a newer version; starting fresh."); return false; }
                    Apply(d);
                    return true;
                }
                catch (Exception e) { Debug.LogWarning($"Lantern Cove: save {p} unreadable: {e.Message}"); }
            }
            return false;
        }

        static void Apply(Data d)
        {
            var loop = GameLoop.I;
            Thrills.I?.LoadState(d.starNames, d.starBits, d.gifts, d.goldenLures, d.bestStreak);
            Legends.I?.LoadState(d.legends);
            Progression.I?.LoadState(d.level, d.xp, d.owned);
            if (loop != null)
            {
                loop.LoadState(d.coins, d.fishCount, d.bestCatch);
                loop.Discovered.Clear();
                foreach (var n in d.discovered) if (FishTable.Find(n) != null) loop.Discovered.Add(n);
                loop.CaughtCount.Clear();
                for (int i = 0; i < d.countNames.Count && i < d.countValues.Count; i++) loop.CaughtCount[d.countNames[i]] = d.countValues[i];
                loop.BestSize.Clear();
                for (int i = 0; i < d.bestNames.Count && i < d.bestValues.Count; i++) loop.BestSize[d.bestNames[i]] = d.bestValues[i];
                Progression.I?.ApplyBag();
                var slots = loop.Bag.slots;
                for (int i = 0; i < slots.Count && i < d.bagFish.Count; i++)
                {
                    var f = FishTable.Find(d.bagFish[i]);
                    slots[i].fish = f;
                    slots[i].count = f != null ? d.bagCounts[i] : 0;   // keep fish saved under older, larger stack limits
                    slots[i].value = f != null ? d.bagValues[i] : 0;
                }
            }
            Story.I?.LoadState(d.notes, d.heardTalk);
            Tutorial.I?.LoadState(d.tutorialStep, d.tutorialDone);
            LongNight.I?.LoadState(d.ending, d.epilogueHeard);
            TrophyTank.I?.LoadState(d.tank, d.decor);
        }

        public static void Delete()
        {
            if (!Enabled) return;   // tests run with saving off: never touch the player's file
            foreach (var p in new[] { Path, Path + ".bak", Path + ".tmp" })
                if (File.Exists(p)) File.Delete(p);
        }
    }
}
