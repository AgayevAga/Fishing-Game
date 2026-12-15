using UnityEngine;

namespace LanternCove
{
    /// A short guided first session. Each step watches the real game for the thing it teaches,
    /// so nothing is scripted or faked. Backspace skips it; progress is saved.
    public class Tutorial : MonoBehaviour
    {
        public static Tutorial I { get; private set; }

        public enum Step { Cast, Hook, Ring, MoreFish, Sell, Upgrade, Finish }

        public static readonly string[] Titles = { "Cast", "Hook", "Reel Ring", "Fill the bag", "Sell", "Upgrade", "Off you go!" };

        public bool Done { get; private set; }
        public Step Current { get; private set; }
        public int StepIndex => (int)Current;
        public int StepCount => Titles.Length;
        /// Seconds since the current step began (the HUD pops the card on change).
        public float StepAge { get; private set; }

        int fishAtStepStart;
        bool hooked;

        void Awake() { I = this; }
        void OnDestroy() { if (I == this) I = null; }

        void Start()
        {
            var fc = FishingController.I;
            if (fc != null) fc.HookedFish += () => hooked = true;
            var loop = GameLoop.I;
            if (loop != null)
            {
                loop.Caught += c => { if (Current == Step.Ring) Advance(); };
                loop.Sold += (n, c) => { if (Current == Step.Sell) Advance(); };
            }
            if (Progression.I != null) Progression.I.Bought += u => { if (Current == Step.Upgrade) Advance(); };
        }

        public void LoadState(int step, bool done)
        {
            Done = done;
            Current = (Step)Mathf.Clamp(step, 0, Titles.Length - 1);
            StepAge = 0f;
            fishAtStepStart = GameLoop.I != null ? GameLoop.I.FishCount : 0;
        }

        public string Text
        {
            get
            {
                switch (Current)
                {
                    case Step.Cast: return "Aim at the water and <b>hold left mouse</b> to charge. Let go to cast. Farther casts reach pricier fish.";
                    case Step.Hook: return "A fish shadow swims up and nibbles. Wait for the <b>big splash and the \"!\"</b>, then click to hook it. Nibbles don't count.";
                    case Step.Ring: return "<b>Reel Ring:</b> click while the spinning marker is inside the <color=#3E9E2E><b>green</b></color> zone. <color=#C98A00><b>Gold</b></color> = perfect. Avoid <color=#E0404F><b>red</b></color>. Misses strain the line!";
                    case Step.MoreFish:
                        int n = GameLoop.I != null ? GameLoop.I.FishCount - fishAtStepStart : 0;
                        return $"Nice! Catch <b>2 more fish</b> ({Mathf.Clamp(n, 0, 2)}/2). They go in your bag (bottom right).";
                    case Step.Sell: return "Take your catch to <b>Barnaby's fish stall</b> in the village and press <b>E</b> to sell.";
                    case Step.Upgrade: return "Press <b>U</b> for the Tackle Tree. Buy your first upgrade while you're at the stall.";
                    default: return "You're set! Level up to open new waters and upgrades. Requests (top left) pay extra. Glinting notes around the island... are worth reading.";
                }
            }
        }

        void Update()
        {
            var loop = GameLoop.I;
            if (Done || loop == null || loop.State == RunState.Ready) return;
            StepAge += Time.unscaledDeltaTime;
            if (loop.State == RunState.Running && Act.SkipTutorial) { Finish(); return; }

            var fc = FishingController.I;
            switch (Current)
            {
                case Step.Cast:
                    if (fc != null && (fc.State == FishState.Waiting || fc.State == FishState.Bite)) Advance();
                    break;
                case Step.Hook:
                    if (hooked) Advance();
                    break;
                case Step.MoreFish:
                    if (loop.FishCount - fishAtStepStart >= 2) Advance();
                    break;
                case Step.Upgrade:
                    // Already rich enough to have bought something before this step? Still counts.
                    if (Progression.I != null && Progression.I.Owned.Count > 0) Advance();
                    break;
                case Step.Finish:
                    if (StepAge > 14f) Finish();
                    break;
            }
        }

        void Advance()
        {
            if (Done) return;
            if (Current == Step.Finish) { Finish(); return; }
            Current++;
            StepAge = 0f;
            hooked = false;
            fishAtStepStart = GameLoop.I != null ? GameLoop.I.FishCount : 0;
            AudioHub.Play(AudioHub.Chime, 0.4f, 1.3f);
            SaveGame.Save();
        }

        public void Finish()
        {
            Done = true;
            SaveGame.Save();
        }
    }
}
