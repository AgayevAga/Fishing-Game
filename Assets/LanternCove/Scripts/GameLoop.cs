using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LanternCove
{
    public enum RunState { Ready, Running, Paused, Journal, Tree, Reading, Cutscene, Packing, Tool }

    /// The one owner of game state: title → exploring ⇄ paused / journal. Free-roam: no timer, no fail.
    /// Tracks coins and the fish journal; locks the cursor while exploring.
    public class GameLoop : MonoBehaviour
    {
        public static GameLoop I { get; private set; }

        public RunState State { get; private set; } = RunState.Ready;
        public long Coins { get; private set; }
        public int FishCount { get; private set; }
        public int RunStartFrame { get; private set; } = -1;
        public FishSpecies BestCatch { get; private set; }
        public readonly HashSet<string> Discovered = new HashSet<string>();
        public readonly Dictionary<string, int> CaughtCount = new Dictionary<string, int>();
        public readonly Dictionary<string, float> BestSize = new Dictionary<string, float>();
        public readonly Inventory Bag = new Inventory();
        public event Action<int, long> Sold;   // fish count, coins

        public event Action<RunState> StateChanged;
        public event Action<FishSpecies, bool> FishCaught;
        /// Fired after FishCaught with the full details (size, tier, record, where and when).
        public event Action<CatchInfo> Caught;
        public event Action<long> BonusAdded;

        void Awake()
        {
            I = this;
            Time.timeScale = 1f;
            Portal.Init();
            if (GetComponent<Goals>() == null) gameObject.AddComponent<Goals>();
            if (GetComponent<Progression>() == null) gameObject.AddComponent<Progression>();
            if (GetComponent<Tackle>() == null) gameObject.AddComponent<Tackle>();
            if (GetComponent<Goal>() == null) gameObject.AddComponent<Goal>();
            if (GetComponent<Lanterns>() == null) gameObject.AddComponent<Lanterns>();
            if (GetComponent<Clues>() == null) gameObject.AddComponent<Clues>();
            if (GetComponent<Story>() == null) gameObject.AddComponent<Story>();
            if (GetComponent<Tutorial>() == null) gameObject.AddComponent<Tutorial>();
            if (GetComponent<Cutscene>() == null) gameObject.AddComponent<Cutscene>();
            if (GetComponent<Chapter>() == null) gameObject.AddComponent<Chapter>();
            if (GetComponent<Thrills>() == null) gameObject.AddComponent<Thrills>();
            if (GetComponent<Legends>() == null) gameObject.AddComponent<Legends>();
        }

        void Start()
        {
            Tackle.I?.ApplyBag();
            // these outlive the scene: a new game must not inherit the last one's story
            Villager.Helped.Clear(); WhenDone.Held = null; DayCycle.Dreaming = false; DayCycle.SandStorm = 0f;
            Isles.Visited.Clear(); Isles.Visited.Add("cove");
            HasSave = SaveGame.Load();
            if (!HasSave) Lanterns.I?.Begin();
            Story.I?.SpawnProps();
            if (Tackle.I != null)
            {
                Tackle.I.Built += (track, step) =>
                {
                    SaveGame.Save();
                    AudioHub.Play(AudioHub.Chime, 0.9f, 0.9f);
                    AudioHub.Play(AudioHub.Fanfare, 0.4f, 1.1f);
                    if (step.talk != null && Merchant.I != null) Merchant.I.Later = step.talk;
                    Portal.HappyTime();
                };
            }
            Sold += (_, __) => SaveGame.Save();
        }

        void OnApplicationQuit()
        {
            if (State != RunState.Ready) SaveGame.Save();
        }

        public bool HasSave { get; private set; }
        float autosave = 45f;
        int stateFrame;

        /// Spends coins if there are enough.
        public bool Spend(long coins)
        {
            if (coins < 0 || Coins < coins) return false;
            Coins -= coins;
            return true;
        }

        public void LoadState(long coins, int fishCount, string best)
        {
            Coins = Math.Max(0L, coins);
            FishCount = Mathf.Max(0, fishCount);
            BestCatch = FishTable.Find(best ?? "");
        }

        /// For story sequences (Cutscene.cs): freezes the player and hides the HUD.
        public void SetCutscene(bool on) { if (on && State == RunState.Running) Set(RunState.Cutscene); else if (!on && State == RunState.Cutscene && !BoatScene.On && !(Cutscene.I != null && Cutscene.I.Blocking)) Set(RunState.Running); }

        /// The test menu (GodMode.cs): frees the cursor and holds the player still.
        public void SetTool(bool on) { if (on && State == RunState.Running) Set(RunState.Tool); else if (!on && State == RunState.Tool) { RunStartFrame = Time.frameCount; Set(RunState.Running); } }

        public void OpenTree() { if (State == RunState.Running && (FishingController.I == null || !FishingController.I.IsFighting)) Set(RunState.Tree); }
        public void OpenReader() { if (State == RunState.Running || State == RunState.Tree) Set(RunState.Reading); }
        /// The bag, to look through or repack.
        public void OpenBag()
        {
            if (State == RunState.Running && (FishingController.I == null || !FishingController.I.IsFighting)) Set(RunState.Packing);
        }

        /// False (with a word to the player) while a new catch still has no place.
        public bool CloseBag()
        {
            if (State != RunState.Packing) return false;
            if (!Bag.PutBack()) { PackRefused?.Invoke(); return false; }
            Set(RunState.Running);
            SaveGame.Save();
            return true;
        }
        public event Action PackRefused;

        float handWait;
        /// A catch found no place: a moment after it is shown, the bag opens to make room.
        void PackCatch()
        {
            var fc = FishingController.I;
            if ((Bag.Hand == null && !Bag.AskSide) || (fc != null && fc.State != FishState.Idle)) { handWait = 0f; return; }
            handWait += Time.unscaledDeltaTime;
            if (handWait > 1.1f) { handWait = 0f; Set(RunState.Packing); }
        }

        bool Fresh => Time.frameCount > stateFrame + 1;

        void OnDestroy()
        {
            if (I == this) I = null;
        }

        void Update()
        {
            switch (State)
            {
                case RunState.Ready:
                    if (Act.Start && MenuScreen.I == null) StartRun();
                    break;

                case RunState.Running:
                    if (Act.Pause) { if (Fresh) SetPaused(true); }
                    else if (Act.Journal && (FishingController.I == null || !FishingController.I.IsFighting)) Set(RunState.Journal);
                    else if (Act.Tree) OpenTree();
                    else if (Act.Bag) OpenBag();
                    else if (Story.Pages && Act.Notes && Story.I != null && Story.I.FoundCount > 0 && (FishingController.I == null || !FishingController.I.IsFighting)) { Story.I.ShowLatest(); }
                    else PackCatch();
                    autosave -= Time.unscaledDeltaTime;
                    if (autosave <= 0f) { autosave = 45f; SaveGame.Save(); }
                    break;

                case RunState.Tool:
                    if (Fresh && Act.Pause) SetTool(false);
                    break;

                case RunState.Tree:
                    if (Fresh && (Act.Tree || Act.Pause || Act.Journal || Act.Cancel)) Set(RunState.Running);
                    break;

                case RunState.Packing:
                    if (Fresh && (Act.Bag || Act.Pause || Act.Back)) CloseBag();
                    break;

                case RunState.Reading:
                    if (Fresh && (Act.Interact || Act.Pause || Act.Cancel || Act.Notes || Act.Down)) Set(RunState.Running);
                    break;

                case RunState.Paused:
                    if (MenuScreen.I != null) { if (Act.Pause && !MenuScreen.I.TookEscape) SetPaused(false); }
                    else if (Act.Pause || Act.Start) SetPaused(false);
                    else if (Act.Restart) Restart();
                    else if (Act.NewGame) NewGame();
                    break;

                case RunState.Journal:
                    if (Act.Journal || Act.Pause || Act.Cancel) Set(RunState.Running);
                    break;
            }
            ApplyCursor();
        }

        bool wasRunning, eatClick, hadLock;
        int grab;                             // steps left to take the cursor back, 0 = done
        bool lostFocus;

        /// Hides and locks the cursor while exploring. Play never waits for a click: where the
        /// platform only hands the lock back on a click (browsers, the Editor), you already look
        /// around and walk, and the next click you make anyway takes the lock along.
        void ApplyCursor()
        {
            bool running = State == RunState.Running;
            var mouse = UnityEngine.InputSystem.Mouse.current;
            bool anyButton = mouse != null && (mouse.leftButton.isPressed || mouse.rightButton.isPressed);
            bool pressed = mouse != null && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame);

            if (running && !wasRunning)
            {
                hadLock = false; grab = 3; wasRunning = true;      // now, not at the end: the steps below return early
                if (anyButton) eatClick = true;            // the click that closed a menu isn't a cast
            }
            if (running)
            {
                bool locked = Cursor.lockState == CursorLockMode.Locked;
                // in a browser Esc takes the lock and the key press itself never arrives: that is a pause
                if (hadLock && !locked && Application.platform == RuntimePlatform.WebGLPlayer) { hadLock = false; wasRunning = running; SetPaused(true); return; }
                if (pressed && lostFocus) grab = 3;                             // back from another window
                else if (pressed && !locked) Cursor.lockState = CursorLockMode.None;   // ask again, now with a click behind it. Never while it holds: that lets the cursor slip out
                // Take it back by ourselves, once Esc is up again. The order matters: on Linux (XWayland) the
                // desktop only holds a cursor that is already hidden, so free, then hide, then lock.
                var kb = UnityEngine.InputSystem.Keyboard.current;
                if (grab > 0 && (kb == null || !kb.escapeKey.isPressed))
                {
                    lostFocus = false;
                    if (grab == 3) { AllowCursor(); Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
                    else if (grab == 2) Cursor.visible = false;
                    grab--;
                    if (grab > 0) return;
                }
                if (Cursor.lockState != CursorLockMode.Locked) Cursor.lockState = CursorLockMode.Locked;
                hadLock |= locked;
                if (Cursor.visible) Cursor.visible = false;
            }
            else
            {
                if (Cursor.lockState != CursorLockMode.None) Cursor.lockState = CursorLockMode.None;
                if (!Cursor.visible) Cursor.visible = true;
            }
            if (eatClick && !anyButton && !(mouse != null && (mouse.leftButton.wasReleasedThisFrame || mouse.rightButton.wasReleasedThisFrame))) eatClick = false;
            Act.MouseEaten = eatClick;
            wasRunning = running;
        }

        /// From Play, Esc or lost focus until a click in the Game view, the Editor refuses to lock AND to
        /// hide the cursor. This stands in for that click, and has to allow both (as GameView does).
        static void AllowCursor()
        {
#if UNITY_EDITOR
            var t = typeof(UnityEditor.Unsupported);
            var why = t.GetNestedType("DisallowCursorLockReasons", (System.Reflection.BindingFlags)60);
            var m = t.GetMethod("SetAllowCursorLock", (System.Reflection.BindingFlags)60);
            if (why != null && m != null) m.Invoke(null, new[] { (object)true, Enum.Parse(why, "Other") });
            t.GetMethod("SetAllowCursorHide", (System.Reflection.BindingFlags)60)?.Invoke(null, new object[] { true });
#endif
        }

        void OnApplicationFocus(bool focus)
        {
            if (!focus) lostFocus = true;
            // a browser tab can be closed at any moment after it loses focus: save now
            if (!focus && State != RunState.Ready) SaveGame.Save();
        }

        public void StartRun()
        {
            if (State != RunState.Ready) return;
            RunStartFrame = Time.frameCount;
            Set(RunState.Running);
        }

        public void SetPaused(bool paused)
        {
            if (paused && State == RunState.Running) Set(RunState.Paused);
            else if (!paused && State == RunState.Paused) { RunStartFrame = Time.frameCount; Set(RunState.Running); }
        }

        public void OpenJournal(bool open)
        {
            if (open && State == RunState.Running) Set(RunState.Journal);
            else if (!open && State == RunState.Journal) Set(RunState.Running);
        }

        /// Rolls a catch's size: mostly normal, sometimes big, rarely huge. Hot spots nudge it up.
        public static void RollSize(FishSpecies fish, bool hotSpot, out int tier, out float cm, float bigBonus = 0f)
        {
            if (fish == null || fish.junk) { tier = 0; cm = 0f; return; }
            float r = UnityEngine.Random.value;
            if (hotSpot) r = Mathf.Max(r, UnityEngine.Random.value);
            float p2 = 0.06f * (1f + bigBonus), p1 = 0.19f * (1f + bigBonus);
            tier = r > 1f - p2 ? 2 : r > 1f - p2 - p1 ? 1 : 0;
            float k = tier == 2 ? UnityEngine.Random.Range(1.45f, 1.75f) : tier == 1 ? UnityEngine.Random.Range(1.2f, 1.45f) : UnityEngine.Random.Range(0.75f, 1.2f);
            cm = Mathf.Round((10f + fish.size * 55f) * k * 10f) / 10f;
        }

        /// Records a landed catch and puts it in the player's hand, ready to pack (the boot is tossed).
        /// tier < 0 rolls a size here.
        public CatchInfo AddCatch(FishSpecies fish, WaterZone zone = WaterZone.None, bool hotSpot = false, int tier = -1, float sizeCm = 0f, bool golden = false, string look = "")
        {
            if (fish == null) return null;
            var clock = WorldClock.I;
            var weather = Weather.I;
            var info = new CatchInfo
            {
                fish = fish, zone = zone, hotSpot = hotSpot, golden = golden && !fish.junk, look = look,
                band = clock != null ? clock.Band : TimeBand.Day,
                weather = weather != null ? weather.Here : WeatherKind.Clear,
            };
            if (tier < 0) RollSize(fish, hotSpot, out tier, out sizeCm);
            info.tier = tier;
            info.sizeCm = sizeCm;
            info.coins = fish.junk ? 0 : (long)Math.Round(fish.Price * (tier == 2 ? 1.5f : tier == 1 ? 1.25f : 1f) * (Thrills.I != null ? Thrills.I.CoinMult(fish, info.golden) : 1f));
            if (!fish.junk)
            {
                bool had = BestSize.TryGetValue(fish.name, out float best);
                info.isRecord = had && sizeCm > best;
                if (!had || sizeCm > best) BestSize[fish.name] = sizeCm;
            }
            if (fish.find) { Tackle.I?.Store(new List<FishSpecies> { fish }); info.stored = true; }     // materials never take room in the bag
            else if (!fish.junk) { info.went = Bag.Take(new BagItem { fish = fish, coins = info.coins, golden = info.golden }); info.stored = true; }
            if (fish.find)
            {
                FishCaught?.Invoke(fish, false);
                Caught?.Invoke(info);
                return info;
            }
            info.isNew = Discovered.Add(fish.name);
            if (info.golden) Portal.HappyTime();
            FishCount++;
            CaughtCount[fish.name] = CaughtCount.TryGetValue(fish.name, out var n) ? n + 1 : 1;
            if (BestCatch == null || fish.value > BestCatch.value) BestCatch = fish;
            FishCaught?.Invoke(fish, info.isNew);
            Caught?.Invoke(info);
            return info;
        }

        /// A fish the story keeps: into the journal, not into the bag.
        public void Record(FishSpecies f)
        {
            Discovered.Add(f.name); FishCount++;
            CaughtCount[f.name] = CaughtCount.TryGetValue(f.name, out var n) ? n + 1 : 1;
            RollSize(f, false, out _, out float cm);
            if (!BestSize.TryGetValue(f.name, out float best) || cm > best) BestSize[f.name] = cm;
        }

        /// Sells the fish in the bag, except the ones somebody asked for, and puts finds in the chest.
        /// Returns the coins earned.
        public long SellBag(out int fish, out int kept, out int finds)
        {
            finds = StoreFinds();
            long coins = Bag.Sell(out fish, out kept);
            Coins += coins;
            if (fish > 0) Sold?.Invoke(fish, coins); else if (finds > 0) SaveGame.Save();
            return coins;
        }

        /// Finds in the bag go to the chest.
        public int StoreFinds() => Tackle.I != null ? Tackle.I.Store(Bag.TakeFinds()) : 0;

        /// God mode only: coins without XP.
        public void AddCoinsDebug(long coins) { Coins += Math.Max(0L, coins); }

        /// A present: coins from a request, a chest or a gift. Returns what was added.
        public long AddBonus(long coins)
        {
            if (coins <= 0) return 0;
            Coins += coins;
            BonusAdded?.Invoke(coins);
            return coins;
        }


        /// Erases the save and starts over from the title.
        public void NewGame()
        {
            SaveGame.Delete();
            HasSave = false;
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void Restart()
        {
            Time.timeScale = 1f;
            if (State != RunState.Ready && SaveGame.Exists) SaveGame.Save();
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        void Set(RunState s)
        {
            State = s;
            stateFrame = Time.frameCount;
            Time.timeScale = s == RunState.Running || s == RunState.Ready || s == RunState.Cutscene ? 1f : 0f;
            if (s == RunState.Running) RunStartFrame = Time.frameCount;
            Portal.Gameplay(s == RunState.Running || s == RunState.Packing);   // every menu, shop, journal or pause is a break
            StateChanged?.Invoke(s);
        }
    }
}
