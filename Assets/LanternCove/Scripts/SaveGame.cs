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
        public const int Version = 3;   // 2: cozy economy. 3: grid bag, workbench, lanterns

        [Serializable]
        public class Data
        {
            public int version = Version;
            public long coins;
            public int fishCount, level = 1, xp;
            public string bestCatch = "";
            public List<string> owned = new List<string>();
            public List<string> discovered = new List<string>();
            public List<string> countNames = new List<string>();
            public List<int> countValues = new List<int>();
            public List<string> bestNames = new List<string>();
            public List<float> bestValues = new List<float>();
            public List<string> bagFish = new List<string>();
            public List<int> bagCounts = new List<int>();
            public List<long> bagValues = new List<long>();
            public List<string> notes = new List<string>();
            public int heardTalk;
            public int tutorialStep;
            public bool tutorialDone;
            public int ending;
            public bool epilogueHeard;
            public int chapter, wish;
            public bool dreamed, compass, library;
            public List<string> tank = new List<string>();
            public List<string> decor = new List<string>();
            public List<string> starNames = new List<string>();
            public List<int> starBits = new List<int>();
            public int gifts, goldenLures, bestStreak;
            public List<string> legends = new List<string>();
            // rods and bait (added with rarities; older saves load with the Twig Rod and no bait)
            public List<string> rods = new List<string>();
            public string rod = "";
            public List<string> baitNames = new List<string>();
            public List<int> baitCounts = new List<int>();
            public string bait = "";
            public List<string> bags = new List<string>();
            public string bag = "";
            public List<string> clues = new List<string>();
            // rodTier and bagTier are the version 2 rod and bag (see Upgrade). ladder and rank are only read from
            // version 1 saves (the simulator version), see Upgrade.
            public bool ladder;
            public int rodTier, bagTier, rank;
            // version 3: what lies where in the bag (place -1 = still in the hand), the workbench, the lanterns
            public List<string> itemFish = new List<string>();
            public List<long> itemCoins = new List<long>();
            public List<int> itemX = new List<int>(), itemY = new List<int>(), itemRot = new List<int>();
            public List<bool> itemGold = new List<bool>();
            public List<int> tiers = new List<int>(), shed = new List<int>(), lanternGiven = new List<int>();
            public int lanterns;
            // the boat's fish box, and the neighbours you have helped (older saves load with none)
            public List<string> boxFish = new List<string>();
            public List<long> boxCoins = new List<long>();
            public List<bool> boxGold = new List<bool>();
            public List<string> helped = new List<string>();
            public int goalShown;
            public string icing = "";      // everything drawn with the icing pen (Icing.cs; older saves: nothing)
            // the islands you have set foot on, where you were, and the boat (older saves: at home, the boat at her berth)
            public List<string> isles = new List<string>();
            public string isle = "";
            public bool boatSaved, boatWrecked, boatAboard;
            public float boatX, boatZ, boatYaw, boatWorn;
        }

        static string Dir => Application.persistentDataPath;
        public static string Path => System.IO.Path.Combine(Dir, "lanterncove_save.json");
#if UNITY_WEBGL && !UNITY_EDITOR
        // In the browser the save lives in PlayerPrefs (IndexedDB), which Unity flushes on Save();
        // plain files under persistentDataPath are not reliably written back on web portals.
        const string WebKey = "lanterncove_save", WebBak = "lanterncove_save_bak";
        public static bool Exists => PlayerPrefs.HasKey(WebKey) || PlayerPrefs.HasKey(WebBak);
        static bool Has(string p) => PlayerPrefs.HasKey(Key(p));
        static string Key(string p) => p.EndsWith(".bak") ? WebBak : WebKey;
        static string ReadText(string p) => PlayerPrefs.GetString(Key(p), "");
        static void WriteSave(string json)
        {
            if (PlayerPrefs.HasKey(WebKey)) PlayerPrefs.SetString(WebBak, PlayerPrefs.GetString(WebKey));
            PlayerPrefs.SetString(WebKey, json);
            PlayerPrefs.Save();
        }
        static void DeleteAll() { PlayerPrefs.DeleteKey(WebKey); PlayerPrefs.DeleteKey(WebBak); PlayerPrefs.Save(); }
#else
        public static bool Exists => File.Exists(Path) || File.Exists(Path + ".bak");
        static bool Has(string p) => File.Exists(p);
        static string ReadText(string p) => File.ReadAllText(p);
        static void WriteSave(string json)
        {
            string tmp = Path + ".tmp";
            File.WriteAllText(tmp, json);
            if (File.Exists(Path)) File.Copy(Path, Path + ".bak", true);
            if (File.Exists(Path)) File.Delete(Path);
            File.Move(tmp, Path);
        }
        static void DeleteAll() { foreach (var p in new[] { Path, Path + ".bak", Path + ".tmp" }) if (File.Exists(p)) File.Delete(p); }
#endif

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

#if UNITY_EDITOR
        /// The switch belongs to one run: a test that forgot to turn saving back on must not cost the next
        /// game its save. Set NextRunOff before pressing Play to start a run that doesn't save.
        public static bool NextRunOff;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void FreshRun() { Enabled = !NextRunOff; NextRunOff = false; Paused = false; }
#endif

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
                void Put(BagItem i, int x, int y)
                {
                    d.itemFish.Add(i.fish.name); d.itemCoins.Add(i.coins); d.itemGold.Add(i.golden);
                    d.itemX.Add(x); d.itemY.Add(y); d.itemRot.Add(i.rot);
                }
                foreach (var i in loop.Bag.items) Put(i, i.x, i.y);
                if (loop.Bag.Hand != null) Put(loop.Bag.Hand, -1, -1);
                foreach (var i in loop.Bag.waiting) Put(i, -1, -1);
                foreach (var i in loop.Bag.side) Put(i, -2, -2);       // laid beside the bag
                foreach (var i in loop.Bag.box) { d.boxFish.Add(i.fish.name); d.boxCoins.Add(i.coins); d.boxGold.Add(i.golden); }
            }
            var p = Progression.I;
            if (p != null) { d.level = p.Level; }
            if (Lanterns.I != null) { d.lanterns = Lanterns.I.Lit; }
            var st = Story.I;
            if (st != null) { d.notes.AddRange(st.Found); d.heardTalk = st.HeardTalk; }
            var tut = Tutorial.I;
            if (tut != null) { d.tutorialStep = tut.StepIndex; d.tutorialDone = tut.Done; }
            var ch = Chapter.I;
            if (ch != null) { d.chapter = (int)ch.Now; d.dreamed = ch.Dreamed; d.wish = ch.Wish; d.compass = ch.HasCompass; d.library = ch.LibraryHeard; }
            if (Thrills.I != null) Thrills.I.Capture(d.starNames, d.starBits, out d.gifts, out d.goldenLures);
            if (Clues.I != null) d.clues.AddRange(Clues.I.Known);
            if (Legends.I != null) d.legends.AddRange(Legends.I.Caught);
            if (Tackle.I != null) Tackle.I.Capture(d);
            d.helped.AddRange(Villager.Helped); d.icing = Icing.Capture();
            if (Goal.I != null) d.goalShown = Goal.I.Shown;
            d.isles.AddRange(Isles.Visited);
            if (PlayerController.I != null) d.isle = Isles.Refuge(PlayerController.I.transform.position).id;
            if (Boat.I != null) Boat.I.Capture(d);
            return d;
        }

        /// A test run (GodMode.cs): nothing is written until the game starts again.
        public static bool Paused;

        public static void Save()
        {
            if (!Enabled || Paused || GameLoop.I == null || GameLoop.I.State == RunState.Ready) return;
            try
            {
                WriteSave(JsonUtility.ToJson(Capture(), true));
            }
            catch (Exception e) { Debug.LogWarning("Lantern Cove: could not save: " + e.Message); }
        }

        /// Loads the save into the live game. Returns false when there is nothing (valid) to load.
        public static bool Load()
        {
            if (!Enabled) return false;
            foreach (var p in new[] { Path, Path + ".bak" })
            {
                if (!Has(p)) continue;
                try
                {
                    var d = JsonUtility.FromJson<Data>(ReadText(p));
                    if (d == null || d.version <= 0) continue;
                    if (d.version > Version) { Debug.LogWarning("Lantern Cove: save is from a newer version; starting fresh."); return false; }
                    if (d.version < Version) Upgrade(d, ReadText(p));
                    Apply(d);
                    return true;
                }
                catch (Exception e) { Debug.LogWarning($"Lantern Cove: save {p} unreadable: {e.Message}"); }
            }
            return false;
        }

        /// Older versions to 3. Fish met, notes, stars, legends and story stay exactly as they were.
        /// The old file is kept beside the new one.
        public static void Upgrade(Data d, string original)
        {
#if !UNITY_WEBGL || UNITY_EDITOR
            string keep = Path + ".v" + d.version;
            if (original != null && !File.Exists(keep)) File.WriteAllText(keep, original);
#endif
            if (d.version < 2)
            {
                // the simulator: big coins, 20 rods and 12 bags
                d.coins = Math.Max(0L, Math.Min(250L, d.coins));
                int found = 0;
                foreach (var n in d.discovered) { var f = FishTable.Find(n); if (f != null && !f.junk) found++; }
                d.rodTier = found >= 25 ? 4 : found >= 18 ? 3 : found >= 12 ? 2 : found >= 6 ? 1 : 0;
                d.bagTier = !d.ladder ? 0 : d.bagTier <= 0 ? 0 : d.bagTier <= 3 ? 1 : d.bagTier <= 6 ? 2 : 3;
                for (int i = 0; i < d.bagFish.Count && i < d.bagValues.Count && i < d.bagCounts.Count; i++)
                {
                    var f = FishTable.Find(d.bagFish[i]);
                    d.bagValues[i] = f != null ? (long)f.Price * d.bagCounts[i] : 0;
                }
            }
            // the rod and the bag you had; the story is as far along as it was, so as many lanterns burn
            d.tiers = new List<int> { d.bagTier, d.rodTier, 0, 0, 0 };
            d.lanterns = d.ending != 0 ? Lanterns.Total : Math.Max(0, Math.Min(Lanterns.Total, Math.Max(d.level, 1) - 1));
            // a few finds, so the first visit to the workbench has something to build
            d.shed = new List<int> { 2, 2, 1, 0 };
            // stacks become single fish; Apply packs them, and Barnaby pays for any with no room
            for (int i = 0; i < d.bagFish.Count && i < d.bagCounts.Count && i < d.bagValues.Count; i++)
                for (int k = 0; k < d.bagCounts[i]; k++)
                {
                    if (FishTable.Find(d.bagFish[i]) == null) continue;
                    d.itemFish.Add(d.bagFish[i]); d.itemCoins.Add(d.bagValues[i] / Math.Max(1, d.bagCounts[i])); d.itemGold.Add(false);
                    d.itemX.Add(99); d.itemY.Add(99); d.itemRot.Add(0);
                }
            d.bagFish.Clear(); d.bagCounts.Clear(); d.bagValues.Clear();
            if (d.tutorialStep >= 6) d.tutorialStep = 7;   // two steps were added before the last one
            d.version = Version;
        }

        static void Apply(Data d)
        {
            var loop = GameLoop.I;
            // there is no bait any more: what was left in the box is paid back
            for (int i = 0; i < d.baitNames.Count && i < d.baitCounts.Count; i++)
                d.coins += Mathf.CeilToInt(Mathf.Max(0, d.baitCounts[i]) * (d.baitNames[i] switch { "worms" => 0.5f, "shrimp" => 1f, "grubs" => 1.8f, "squid" => 2.8f, "star" => 4.5f, _ => 0f }));
            d.baitNames.Clear(); d.baitCounts.Clear();
            Thrills.I?.LoadState(d.starNames, d.starBits, d.gifts, d.goldenLures);
            Clues.I?.LoadState(d.clues);
            Legends.I?.LoadState(d.legends);
            // the little shack by the stall is gone: what was paid for it comes back
            foreach (var o in d.owned) d.coins += o switch { "shack" => 60, "tank" => 90, "chimes" => 130, "arch" => 200, _ => 0 };
            d.owned.Clear();
            Tackle.I?.LoadState(d);
            if (loop != null)
            {
                loop.LoadState(d.coins, d.fishCount, d.bestCatch);
                loop.Discovered.Clear();
                foreach (var n in d.discovered) if (n == "Dune-Ray") loop.Discovered.Add(Chapter.Worm); else if (FishTable.Find(n) != null) loop.Discovered.Add(n);
                loop.CaughtCount.Clear();
                for (int i = 0; i < d.countNames.Count && i < d.countValues.Count; i++) loop.CaughtCount[d.countNames[i]] = d.countValues[i];
                loop.BestSize.Clear();
                for (int i = 0; i < d.bestNames.Count && i < d.bestValues.Count; i++) loop.BestSize[d.bestNames[i]] = d.bestValues[i];
                Tackle.I?.ApplyBag();
                var list = new List<BagItem>(); var hands = new List<BagItem>(); var noRoom = new List<BagItem>(); var side = new List<BagItem>();
                for (int i = 0; i < d.itemFish.Count; i++)
                {
                    var f = FindItem(d.itemFish[i]);
                    if (f == null) continue;
                    if (f.find) { Tackle.I?.Store(new List<FishSpecies> { f }); continue; }      // older saves kept materials in the bag
                    var it = new BagItem { fish = f, coins = d.itemCoins[i], golden = d.itemGold[i], x = d.itemX[i], y = d.itemY[i], rot = d.itemRot[i] & 3 };
                    if (it.x == -2) side.Add(it); else if (it.x < 0) hands.Add(it); else list.Add(it);
                }
                loop.Bag.box.Clear();
                for (int i = 0; i < d.boxFish.Count && i < d.boxCoins.Count && i < d.boxGold.Count; i++)
                {
                    var f = FindItem(d.boxFish[i]);
                    if (f != null) loop.Bag.box.Add(new BagItem { fish = f, coins = d.boxCoins[i], golden = d.boxGold[i] });
                }
                loop.Bag.Load(list, hands, noRoom, side);
                long paid = 0;
                foreach (var it in noRoom) paid += it.coins;
                if (paid > 0) loop.AddBonus(paid);
            }
            Story.I?.LoadState(d.notes, d.heardTalk);
            Villager.Helped.Clear(); Villager.Helped.UnionWith(d.helped); Icing.Restore(d.icing);
            if (Goal.I != null) Goal.I.Shown = d.goalShown;
            Isles.Visited.Clear(); Isles.Visited.Add("cove");
            foreach (var id in d.isles) if (Isles.Named(id) != null) Isles.Visited.Add(id);
            var at = Isles.Named(d.isle);
            if (at != null && at.index > 0 && PlayerController.I != null)
            {
                PlayerController.I.Warp(at.Landing, 0f, 4f);
                PlayerController.I.LookAtPoint(new Vector3(at.World(at.village).x, at.Landing.y + 2f, at.World(at.village).y));
            }
            Boat.I?.LoadState(d);
            Lanterns.I?.LoadState(d.lanterns);
            Tutorial.I?.LoadState(d.tutorialStep, d.tutorialDone);
            Chapter.I?.LoadState(d.chapter, d.dreamed, d.wish, d.compass, d.library);
        }

        static FishSpecies FindItem(string name)
        {
            foreach (var f in Finds.All) if (f.name == name) return f;
            return FishTable.Find(name);
        }

        public static void Delete()
        {
            if (!Enabled) return;   // tests run with saving off: never touch the player's file
            DeleteAll();
        }
    }
}
