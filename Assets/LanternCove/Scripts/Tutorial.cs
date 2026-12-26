using UnityEngine;

namespace LanternCove
{
    /// A short guided first session. Each step watches the real game for the thing it teaches,
    /// so nothing is scripted or faked. Backspace skips it; progress is saved.
    public class Tutorial : MonoBehaviour
    {
        public static Tutorial I { get; private set; }

        public enum Step { Cast, Hook, Ring, Pack, Sell, Lantern, Upgrade, Finish }

        public static readonly string[] Titles = { "Cast", "Hook", "The fight", "Your bag", "Sell", "Your goal", "Build something", "Off you go!" };

        public bool Done { get; private set; }
        public Step Current { get; private set; }
        public int StepIndex => (int)Current;
        public int StepCount => Titles.Length;
        /// Seconds since the current step began (the HUD pops the card on change).
        public float StepAge { get; private set; }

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
            if (Tackle.I != null) Tackle.I.Built += (t, g) => { if (Current == Step.Upgrade) Advance(); };
        }

        public void LoadState(int step, bool done)
        {
            Done = done;
            Current = (Step)Mathf.Clamp(step, 0, Titles.Length - 1);
            StepAge = 0f;
        }

        public string Text
        {
            get
            {
                switch (Current)
                {
                    case Step.Cast: return "Walk down to the <color=#B4442F>dock</color> and aim at the water. <color=#B4442F>Hold left mouse</color> to charge, let go to cast. There is no hurry here.";
                    case Step.Hook: return "A fish swims up. When it <color=#B4442F>stops to look</color>, click once to twitch the float. Then keep still, and click at the <color=#B4442F>big splash and the \"!\"</color>.";
                    case Step.Ring: return "<color=#B4442F>Hold left mouse</color> to reel. When the fish drags you to one side, <color=#B4442F>pull the mouse the other way</color> and keep pulling. When it dives or jumps, <color=#B4442F>let go</color>. If the line turns red, <color=#B4442F>let go</color> for a moment, or it snaps.";
                    case Step.Pack:
                        int n = Fish;
                        return $"Barnaby needs three fish for tonight's supper. Your catch goes into the bag by itself. Every fish has a <color=#B4442F>shape</color>: when there is no room, lay it <color=#B4442F>beside the bag</color> and pack better (<color=#B4442F>B</color>). Catch <color=#B4442F>3 fish</color> ({Mathf.Clamp(n, 0, 3)}/3).";
                    case Step.Sell: return "That makes three! Bring them to <color=#B4442F>Barnaby</color>, the walrus, in the village square. Press <color=#B4442F>E</color> to sell. He leaves you any fish somebody is waiting for.";
                    case Step.Lantern: return "Your goal is on the <color=#B4442F>note</color>, top left. It always says what you are after, and why.";
                    case Step.Upgrade: return "Driftwood, rope, glass and brass build things at any stall: a bigger bag, a better rod. There is no hurry: <color=#B4442F>keep the ones you like</color>.";
                    default: return "That's all there is to it. Your <color=#B4442F>journal</color> (Tab) says where each fish bites. The neighbours like a chat and some need help.";
                }
            }
        }

        /// Fish for the supper: those in the bag and those already sold to Barnaby.
        static int Fish => Chapter.I != null ? Chapter.I.SupperFish : GameLoop.I != null ? GameLoop.I.Bag.TotalCount : 0;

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
                case Step.Pack:
                    if (loop.Bag.Hand != null || Fish < Chapter.SupperNeed) break;
                    if (Chapter.I != null && Chapter.I.SupperBrought) Current = Step.Sell;     // sold one by one: nothing left to bring
                    Advance();
                    break;
                case Step.Sell:
                    if (Chapter.I != null && Chapter.I.SupperBrought) Advance();
                    break;
                case Step.Lantern:
                    if (Tackle.I != null && Tackle.I.HasBoat || Chapter.I != null && Chapter.I.Now >= Chapter.Stage.Heard && StepAge > 2f) Advance();
                    break;
                case Step.Upgrade:
                    // Already built something before this step? Still counts.
                    if (Tackle.I != null && Tackle.I.BuiltCount > 0 && StepAge > 8f) Advance();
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
