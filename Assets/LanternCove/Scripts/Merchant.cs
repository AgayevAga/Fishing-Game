using UnityEngine;

namespace LanternCove
{
    /// Barnaby the walrus runs the fish stall: walk up and press E to sell the whole bag.
    /// Bobs while idle, turns to face you when you come close, and hops for joy when you sell.
    public class Merchant : MonoBehaviour
    {
        public static Merchant I { get; private set; }

        public string merchantName = "Barnaby";
        public float talkRadius = 3.8f;
        public Transform body;      // the part that squashes and hops

        public bool InRange { get; private set; }
        public string Line { get; private set; } = "";

        Vector3 bodyRest, bodyScale;
        float hop, idleSeed, lineAge = 99f;
        Quaternion baseRot;

        /// Close enough to the stall to buy upgrades.
        public bool NearStall { get; private set; }
        /// Barnaby is in the middle of a story talk (the HUD shows it a little longer).
        public bool Talking => queue.Count > 0 || talkActive;

        readonly System.Collections.Generic.Queue<string> queue = new System.Collections.Generic.Queue<string>();
        bool talkActive;

        static int Level => Progression.I != null ? Progression.I.Level : 1;

        void Awake()
        {
            I = this;
            if (body == null) body = transform;
            bodyRest = body.localPosition;
            bodyScale = body.localScale;
            baseRot = transform.rotation;
            idleSeed = Random.value * 10f;
        }

        void OnDestroy()
        {
            if (I == this) I = null;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            var player = PlayerController.I;
            var loop = GameLoop.I;
            bool running = loop != null && loop.State == RunState.Running;
            bool was = InRange;
            InRange = false;
            if (player != null)
            {
                Vector3 d = player.transform.position - transform.position;
                d.y = 0f;
                InRange = running && d.magnitude < talkRadius;
                NearStall = d.magnitude < talkRadius * 2.2f;
                // Turn to face the player when they're close, otherwise drift back to the counter.
                Quaternion want = d.magnitude < talkRadius * 2.5f && d.sqrMagnitude > 0.01f ? Quaternion.LookRotation(d.normalized) : baseRot;
                transform.rotation = Quaternion.Slerp(transform.rotation, want, 1f - Mathf.Exp(-4f * dt));
            }
            if (InRange && !was)
            {
                // A story talk the first time you visit after levelling up, otherwise a greeting.
                var st = Story.I;
                int lv = Level;
                var ln = LongNight.I;
                string[] special = ln != null ? ln.StallLines() : null;
                if (special != null) Speak(special);
                else if (st != null && st.HeardTalk < lv && StoryData.BarnabyTalk[lv] != null)
                {
                    queue.Clear();
                    if (st.HeardTalk == 0 && lv > 1) foreach (var l in StoryData.BarnabyTalk[1]) queue.Enqueue(l);
                    st.HeardTalk = lv;
                    foreach (var l in StoryData.BarnabyTalk[lv]) queue.Enqueue(l);
                    Say(queue.Dequeue());
                    talkActive = true;
                    SaveGame.Save();
                }
                else Say(StoryData.Pick(StoryData.Greetings, lv));
                AudioHub.Play(AudioHub.Chime, 0.35f, 0.8f);
                hop = Mathf.Max(hop, 0.4f);
            }
            if (!InRange) { lineAge = 99f; }
            lineAge += dt;
            float hold = 2.2f + Line.Length * 0.045f;
            if (lineAge > hold && queue.Count > 0) Say(queue.Dequeue());
            else if (lineAge > hold && InRange && loop != null) { Line = ""; talkActive = false; }

            if (InRange && Act.Interact && loop != null && NoteProp.Focused == null)
            {
                // On the Long Night (or the evening before it) E talks instead of selling.
                if (LongNight.I == null || !LongNight.I.StallInteract(loop.Bag.TotalCount)) Sell(loop);
            }

            // Idle bob and squash, plus a hop after a sale.
            float t = Time.time + idleSeed;
            hop = Mathf.MoveTowards(hop, 0f, dt * 1.6f);
            float h = Mathf.Sin(hop * Mathf.PI) * 0.35f * hop;
            float squash = 1f + Mathf.Sin(t * 2.4f) * 0.03f - Mathf.Sin(hop * Mathf.PI * 2f) * 0.12f * hop;
            body.localPosition = bodyRest + Vector3.up * (h + Mathf.Sin(t * 2.4f) * 0.02f);
            body.localScale = new Vector3(bodyScale.x / Mathf.Sqrt(squash), bodyScale.y * squash, bodyScale.z / Mathf.Sqrt(squash));
        }

        void Sell(GameLoop loop)
        {
            int n = loop.Bag.TotalCount;
            if (n == 0)
            {
                Say(StoryData.Pick(StoryData.Empty, Level));
                AudioHub.Play(AudioHub.Tick, 0.5f, 0.7f);
                return;
            }
            int coins = loop.SellBag();
            Say($"{StoryData.Pick(StoryData.Thanks, Level)}  (+{coins} coins)");
            AudioHub.Play(AudioHub.Fanfare, 0.7f, 1f);
            FxLibrary.Sparkle(transform.position + Vector3.up * 1.6f, 1.2f + Mathf.Min(2f, coins / 100f));
            PlayerController.Shake(0.12f);
            hop = 1f;
        }

        /// Plays a queue of lines (story beats from other systems).
        public void Speak(params string[] lines)
        {
            queue.Clear();
            foreach (var l in lines) queue.Enqueue(l);
            if (queue.Count > 0) Say(queue.Dequeue());
            talkActive = true;
            hop = Mathf.Max(hop, 0.3f);
        }

        void Say(string line)
        {
            Line = line;
            lineAge = 0f;
        }
    }
}
