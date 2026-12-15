using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LanternCove
{
    public enum RunState { Ready, Running, Paused, Journal, Tree, Reading, Cutscene }

    /// The one owner of game state: title → exploring ⇄ paused / journal. Free-roam: no timer, no fail.
    /// Tracks coins and the fish journal; locks the cursor while exploring.
    public class GameLoop : MonoBehaviour
    {
        public static GameLoop I { get; private set; }

        public RunState State { get; private set; } = RunState.Ready;
        public int Coins { get; private set; }
        public int FishCount { get; private set; }
        public int RunStartFrame { get; private set; } = -1;
        public FishSpecies BestCatch { get; private set; }
        public readonly HashSet<string> Discovered = new HashSet<string>();
        public readonly Dictionary<string, int> CaughtCount = new Dictionary<string, int>();
        public readonly Dictionary<string, float> BestSize = new Dictionary<string, float>();
        public readonly Inventory Bag = new Inventory();
        public event Action<int, int> Sold;   // fish count, coins

        public event Action<RunState> StateChanged;
        public event Action<FishSpecies, bool> FishCaught;
        /// Fired after FishCaught with the full details (size, tier, record, where and when).
        public event Action<CatchInfo> Caught;
        public event Action<int> BonusAdded;

        void Awake()
        {
            I = this;
            Time.timeScale = 1f;
            if (GetComponent<Goals>() == null) gameObject.AddComponent<Goals>();
            if (GetComponent<Progression>() == null) gameObject.AddComponent<Progression>();
            if (GetComponent<Story>() == null) gameObject.AddComponent<Story>();
            if (GetComponent<Tutorial>() == null) gameObject.AddComponent<Tutorial>();
            if (GetComponent<LongNight>() == null) gameObject.AddComponent<LongNight>();
            if (GetComponent<IslandMood>() == null) gameObject.AddComponent<IslandMood>();
            if (GetComponent<TrophyTank>() == null) gameObject.AddComponent<TrophyTank>();
            if (GetComponent<Thrills>() == null) gameObject.AddComponent<Thrills>();
            if (GetComponent<Legends>() == null) gameObject.AddComponent<Legends>();
            if (GetComponent<NightEyes>() == null) gameObject.AddComponent<NightEyes>();
        }

        void Start()
        {
            HasSave = SaveGame.Load();
            Progression.I?.ApplyBag();
            Story.I?.SpawnProps();
            if (Progression.I != null) { Progression.I.LeveledUp += _ => SaveGame.Save(); Progression.I.Bought += _ => SaveGame.Save(); }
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
        public bool Spend(int coins)
        {
            if (coins < 0 || Coins < coins) return false;
            Coins -= coins;
            return true;
        }

        public void LoadState(int coins, int fishCount, string best)
        {
            Coins = Mathf.Max(0, coins);
            FishCount = Mathf.Max(0, fishCount);
            BestCatch = FishTable.Find(best ?? "");
        }

        /// For story sequences (the Long Night): freezes the player and hides the HUD.
        public void SetCutscene(bool on) { if (on && State == RunState.Running) Set(RunState.Cutscene); else if (!on && State == RunState.Cutscene) Set(RunState.Running); }

        public void OpenTree() { if (State == RunState.Running && (FishingController.I == null || !FishingController.I.IsFighting)) Set(RunState.Tree); }
        public void OpenReader() { if (State == RunState.Running || State == RunState.Tree) Set(RunState.Reading); }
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
                    if (Act.Pause) SetPaused(true);
                    else if (Act.Journal && (FishingController.I == null || !FishingController.I.IsFighting)) Set(RunState.Journal);
                    else if (Act.Tree) OpenTree();
                    else if (Act.Notes && Story.I != null && Story.I.FoundCount > 0 && (FishingController.I == null || !FishingController.I.IsFighting)) { Story.I.ShowLatest(); }
                    autosave -= Time.unscaledDeltaTime;
                    if (autosave <= 0f) { autosave = 45f; SaveGame.Save(); }
                    break;

                case RunState.Tree:
                    if (Fresh && (Act.Tree || Act.Pause || Act.Journal || Act.Cancel)) Set(RunState.Running);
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

        bool wasRunning, eatClick;
        float runningFor, escAge = 99f;

        /// True when the game is waiting for a click to take the mouse back (shown as a prompt).
        public bool AwaitingClick { get; private set; }

        /// The Editor and browsers release the pointer lock on Esc or lost focus and only let a
        /// game take it back on a click. Desktop builds can re-lock straight away.
        static bool NeedsGesture => Application.isEditor || Application.platform == RuntimePlatform.WebGLPlayer;

        /// Locks the cursor while exploring. After Esc or a lost focus (where the platform freed the
        /// pointer) it waits for one click, which is swallowed so it doesn't also cast the rod.
        void ApplyCursor()
        {
            bool running = State == RunState.Running;
            var mouse = UnityEngine.InputSystem.Mouse.current;
            var kb = UnityEngine.InputSystem.Keyboard.current;
            escAge = kb != null && kb.escapeKey.wasPressedThisFrame ? 0f : escAge + Time.unscaledDeltaTime;
            bool anyButton = mouse != null && (mouse.leftButton.isPressed || mouse.rightButton.isPressed);

            if (running && !wasRunning)
            {
                runningFor = 0f;
                if (NeedsGesture && escAge < 0.3f) AwaitingClick = true;
                if (anyButton) eatClick = true;            // the click that closed a menu isn't a cast
            }
            if (!running) AwaitingClick = false;
            if (running)
            {
                runningFor += Time.unscaledDeltaTime;
                // the lock didn't take (a build can tell; the Editor can't): ask for a click
                if (!AwaitingClick && runningFor > 0.3f && Cursor.lockState != CursorLockMode.Locked) AwaitingClick = true;
            }

            if (running && AwaitingClick)
            {
                if (Cursor.lockState != CursorLockMode.None) Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                if (mouse != null && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame))
                {
                    AwaitingClick = false;
                    eatClick = true;
                    Cursor.lockState = CursorLockMode.Locked;
                    Cursor.visible = false;
                }
            }
            else if (running)
            {
                if (Cursor.lockState != CursorLockMode.Locked) Cursor.lockState = CursorLockMode.Locked;
                if (Cursor.visible) Cursor.visible = false;
            }
            else
            {
                if (Cursor.lockState != CursorLockMode.None) Cursor.lockState = CursorLockMode.None;
                if (!Cursor.visible) Cursor.visible = true;
            }
            if (eatClick && !anyButton && !(mouse != null && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame))) eatClick = false;
            Act.MouseEaten = AwaitingClick || eatClick;
            wasRunning = running;
        }

        void OnApplicationFocus(bool focus)
        {
            if (focus && NeedsGesture && State == RunState.Running) AwaitingClick = true;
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

        /// Records a landed catch and puts it in the bag (junk is tossed). tier < 0 rolls a size here.
        public CatchInfo AddCatch(FishSpecies fish, WaterZone zone = WaterZone.None, bool hotSpot = false, int tier = -1, float sizeCm = 0f, bool golden = false)
        {
            if (fish == null) return null;
            var clock = WorldClock.I;
            var weather = Weather.I;
            var info = new CatchInfo
            {
                fish = fish, zone = zone, hotSpot = hotSpot, golden = golden && !fish.junk,
                band = clock != null ? clock.Band : TimeBand.Day,
                weather = weather != null ? weather.Current : WeatherKind.Clear,
            };
            if (tier < 0) RollSize(fish, hotSpot, out tier, out sizeCm);
            info.tier = tier;
            info.sizeCm = sizeCm;
            info.coins = fish.junk ? 0 : Mathf.RoundToInt(fish.value * (tier == 2 ? 2.5f : tier == 1 ? 1.5f : 1f) * (Thrills.I != null ? Thrills.I.CoinMult(fish, info.golden) : 1f));
            if (!fish.junk)
            {
                bool had = BestSize.TryGetValue(fish.name, out float best);
                info.isRecord = had && sizeCm > best;
                if (!had || sizeCm > best) BestSize[fish.name] = sizeCm;
                info.stored = Bag.Add(fish, info.coins);
            }
            info.isNew = Discovered.Add(fish.name);
            FishCount++;
            CaughtCount[fish.name] = CaughtCount.TryGetValue(fish.name, out var n) ? n + 1 : 1;
            if (BestCatch == null || fish.value > BestCatch.value) BestCatch = fish;
            FishCaught?.Invoke(fish, info.isNew);
            Caught?.Invoke(info);
            return info;
        }

        /// Sells the whole bag. Returns the coins earned.
        public int SellBag()
        {
            int n = Bag.TotalCount;
            if (n == 0) return 0;
            int coins = Bag.SellAll();
            Coins += coins;
            Sold?.Invoke(n, coins);
            return coins;
        }

        /// God mode only: coins without XP.
        public void AddCoinsDebug(int coins) { Coins += Mathf.Max(0, coins); }

        public void AddBonus(int coins)
        {
            if (coins <= 0) return;
            Coins += coins;
            BonusAdded?.Invoke(coins);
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
            StateChanged?.Invoke(s);
        }
    }
}
