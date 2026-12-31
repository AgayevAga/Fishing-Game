using UnityEngine;

namespace LanternCove
{
    /// Whoever buys fish on an island: Barnaby the walrus at Lantern Cove (he also tells the story), Mango
    /// the toucan on Parrot Isle, Olga the polar bear on Snowdrift Isle.
    /// Barnaby runs the first fish stall: walk up and press E to sell what is in the bag.
    /// Bobs while idle, turns to face you when you come close, and hops for joy when you sell.
    public class Merchant : MonoBehaviour
    {
        /// Barnaby: the story is his.
        public static Merchant I { get; private set; }
        static readonly System.Collections.Generic.List<Merchant> all = new System.Collections.Generic.List<Merchant>();
        /// The one you are standing with, or null.
        public static Merchant Here { get { foreach (var m in all) if (m.InRange) return m; return null; } }
        public static bool AnyNear { get { foreach (var m in all) if (m.NearStall) return true; return false; } }
        public static bool AnyTalking { get { foreach (var m in all) if (m.Talking && m.InRange && m.isActiveAndEnabled) return true; return false; } }

        /// The other islands' shopkeepers are moved by this (they have arms and legs); null for Barnaby.
        public Villager body2;
        bool Barnaby => body2 == null;

        public string merchantName = "Barnaby";
        public float talkRadius = 3.8f;
        public Transform body;      // the part that squashes and hops

        public bool InRange { get; private set; }
        /// A scene has the body (Puppet).
        public bool Acting { get; set; }
        public string Line { get; private set; } = "";

        public Transform head;      // turns to look at you
        public GameObject blink;    // closed eyelids, shown for a moment

        Quaternion headRest = Quaternion.identity;
        float blinkIn = 2f, glanceIn = 3f, glance;
        Vector3 bodyRest, bodyScale;
        float hop, idleSeed, lineAge = 99f;
        Quaternion baseRot;

        /// Close enough to the stall to buy upgrades.
        public bool NearStall { get; private set; }
        /// Barnaby is in the middle of a story talk (the HUD shows it a little longer).
        public bool Talking => queue.Count > 0 || talkActive;

        readonly System.Collections.Generic.Queue<string> queue = new System.Collections.Generic.Queue<string>();
        bool talkActive;
        /// Whatever was still to be said is dropped. Someone who "talks" for ever would hold up every story scene.
        void Hush() { if (!Talking) return; queue.Clear(); talkActive = false; Line = ""; }

        static int Level => Progression.I != null ? Progression.I.Level : 1;

        void Awake()
        {
            all.Add(this);
            if (Barnaby) I = this;
            if (body == null) body = transform;
            bodyRest = body.localPosition;
            bodyScale = body.localScale;
            baseRot = transform.rotation;
            if (head != null) headRest = head.localRotation;
            if (blink != null) blink.SetActive(false);
            idleSeed = Random.value * 10f;
            if (Barnaby) PawsDown.On(body);
        }

        void OnDestroy()
        {
            all.Remove(this);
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
                if (Barnaby && !Acting)
                {
                Quaternion want = d.magnitude < talkRadius * 2.5f && d.sqrMagnitude > 0.01f ? Quaternion.LookRotation(d.normalized) : baseRot;
                if (head != null) want = Quaternion.RotateTowards(baseRot, want, 16f);   // he leans your way; his head does the rest
                transform.rotation = Quaternion.Slerp(transform.rotation, want, 1f - Mathf.Exp(-4f * dt));
                LookAround(player, d, dt);
                }
            }
            if (InRange && !was)
            {
                // A story talk the first time you visit after levelling up, otherwise a greeting.
                var st = Story.I;
                int lv = Level;
                if (!Barnaby) Say(Own(0));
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
                else if (Later != null) { var l = Later; Later = null; Speak(l); }
                else Say(StoryData.Pick(StoryData.Greetings, lv));
                AudioHub.Play(AudioHub.Chime, 0.35f, 0.8f);
                hop = Mathf.Max(hop, 0.4f);
            }
            if (!InRange) { if (lineAge < 90f) Speech.Stop(this); lineAge = 99f; Hush(); }     // you walked off: that was that
            lineAge += dt;
            float hold = Mathf.Max(2.2f + Line.Length * 0.045f, Speech.Length(merchantName, Line) + 0.5f);
            if (lineAge > hold && queue.Count > 0) Say(queue.Dequeue());
            else if (lineAge > hold && InRange && loop != null) { Line = ""; talkActive = false; }

            if (InRange && Hand.Use(Hand.Thing.Shop) && loop != null && NoteProp.Focused == null)
            {
                Sell(loop);
            }

            if (!Barnaby) { body2.Chatting = InRange && Line.Length > 0; return; }
            if (Acting) return;
            // Idle bob and squash, plus a hop after a sale.
            float t = Time.time + idleSeed;
            hop = Mathf.MoveTowards(hop, 0f, dt * 1.6f);
            float h = Mathf.Sin(hop * Mathf.PI) * 0.35f * hop;
            float squash = 1f + Mathf.Sin(t * 2.4f) * 0.03f - Mathf.Sin(hop * Mathf.PI * 2f) * 0.12f * hop;
            body.localPosition = bodyRest + Vector3.up * (h + Mathf.Sin(t * 2.4f) * 0.02f);
            body.localScale = new Vector3(bodyScale.x / Mathf.Sqrt(squash), bodyScale.y * squash, bodyScale.z / Mathf.Sqrt(squash));
        }

        /// His head follows you when you're near and wanders over the square when you're not. He blinks.
        void LookAround(PlayerController player, Vector3 flat, float dt)
        {
            if (head == null) return;
            Quaternion look = headRest;
            if (flat.magnitude < talkRadius * 2.5f && flat.sqrMagnitude > 0.01f)
            {
                Vector3 to = transform.InverseTransformDirection(player.transform.position + Vector3.up * 1.6f - head.position);
                float yaw = Mathf.Clamp(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, -48f, 48f);
                float pitch = Mathf.Clamp(-Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg, -14f, 14f);
                look = headRest * Quaternion.Euler(pitch, yaw, 0f);
            }
            else
            {
                glanceIn -= dt;
                if (glanceIn <= 0f) { glanceIn = Random.Range(2.5f, 6f); glance = Random.Range(-28f, 28f); }
                look = headRest * Quaternion.Euler(3f, glance, 0f);
            }
            head.localRotation = Quaternion.Slerp(head.localRotation, look, 1f - Mathf.Exp(-5f * dt));
            if (blink == null) return;
            blinkIn -= dt;
            if (blinkIn <= -0.13f) { blink.SetActive(false); blinkIn = Random.value < 0.2f ? 0.12f : Random.Range(2.2f, 5.5f); }
            else if (blinkIn <= 0f && !blink.activeSelf) blink.SetActive(true);
        }

        /// Something he wants to say about what you built, the next time you walk up.
        public string[] Later;

        void Sell(GameLoop loop)
        {
            long coins = loop.SellBag(out int n, out int kept, out int finds);
            if (n == 0 && finds + kept > 0)
            {
                Say(finds > 0 ? "That goes in your chest. The workbench is right over there." : "Somebody's waiting for those, aren't they? You keep them.");
                AudioHub.Play(AudioHub.Plop, 0.7f, 0.9f);
                return;
            }
            if (n == 0)
            {
                Say(Barnaby ? StoryData.Pick(StoryData.Empty, Level) : Own(2));
                AudioHub.Play(AudioHub.Tick, 0.5f, 0.7f);
                return;
            }
            string thanks = $"{(Barnaby ? StoryData.Pick(StoryData.Thanks, Level) : Own(1))}  (+{Num.Short(coins)} coins)" + (kept > 0 ? "  I left you the ones somebody asked for." : "");
            string clue = Clues.I != null ? Clues.I.FromBarnaby() : null;
            if (Talking) { queue.Enqueue(thanks); if (clue != null) queue.Enqueue(clue); }   // never cut a story talk short
            else if (clue != null) Speak(thanks, "Psst. " + clue);
            else Say(thanks);
            AudioHub.Play(AudioHub.Coin, 0.8f, 1f);
            AudioHub.Play(AudioHub.Chime, 0.5f, 1.1f);
            FxLibrary.Sparkle(transform.position + Vector3.up * 1.6f, 1.2f + Mathf.Min(2f, coins / 60f));
            PlayerController.Shake(0.12f);
            hop = 1f;
            body2?.Cheer();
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

        // hello, thanks, empty bag
        static readonly System.Collections.Generic.Dictionary<string, string[][]> words = new System.Collections.Generic.Dictionary<string, string[][]>
        {
            ["Mango"] = new[]
            {
                new[] { "Fish! Fish fish fish! You have fish?", "Mango pays best on the island. Mango is the only one who pays.", "Put it on the leaf! Careful, that leaf bites." },
                new[] { "Ooh. Shiny. Deal.", "Pleasure! Come back with a bigger one!", "Mango is rich in fish! Mango is poor in coins!" },
                new[] { "Empty hands, empty beak. Go, go!", "No fish? Then we can shout together. AAAH! Good, yes?" },
            },
            ["Olga"] = new[]
            {
                new[] { "Come in, come in. Well. Outside. But closer.", "Fish keeps forever here. So do I.", "You came through the ice for this? Good. Sit. Sell." },
                new[] { "Mm. A proper fish. Proper coins.", "That will feed the little ones for a week.", "Good and cold. Just how it should be." },
                new[] { "Nothing? Then have some tea first.", "The ice gives to those who wait. Mostly it gives colds." },
            },
            ["Pearl"] = new[]
            {
                new[] { "Hello hello! Careful, the counter is slippery. So am I.", "Fish! And dry paws! We don't see either much.", "Pop it down here. Gently! That was my best bubble." },
                new[] { "Ooh, squeaky clean. The fish, I mean.", "Lovely. Here are your coins. I washed them.", "That one's going right in the window." },
                new[] { "Nothing yet? Have a bubble. They're free.", "Empty bag! Then you can bounce higher." },
            },
            ["Marina"] = new[]
            {
                new[] { "Sit anywhere. Not there, that's wet. That's also wet.", "Shop's open. It doesn't have a door, so it's always open.", "What have you got? No, let me guess. ...Fish." },
                new[] { "That's a good one. Look at it. It knows, too.", "Fair's fair. Count it if you like, I won't be hurt.", "I'll put that by the window. The one with the whale in it." },
                new[] { "Nothing today? Then you're only here for the tea. Good.", "Empty bag. Best kind of visitor, really. No paperwork." },
            },
            ["Coral"] = new[]
            {
                new[] { "Come in, darling! Mind the spines. Mine, not yours.", "Fish on the left, silk on the right. Never the other way round.", "You've been outside. You've got that look. And that smell." },
                new[] { "Oh, that's a colour. I'll have that made into something.", "Fair price. I'm famous for it. I'm famous for several things.", "Lovely. Don't tell the hat it's a fish." },
                new[] { "Nothing in the bag? Then try on a hat. It costs nothing to look better.", "Empty paws. Well, they're nice paws." },
            },
            ["Amber"] = new[]
            {
                new[] { "Don't touch the counter. ...You touched the counter.", "A bear! Tama said plank. I had money on plank.", "Come in out of the bang, sweetheart. What have you got?" },
                new[] { "It's still crackling. That's how you know it's fresh.", "Done. Take the coins one at a time, they snap.", "A pleasure. My tail's only like this from the weather." },
                new[] { "Nothing? Then stand there and be dry for a minute.", "Empty bag. The sea's full, though. Can you hear it fizz?" },
            },
            ["Zahra"] = new[]
            {
                new[] { "Welcome, welcome! Shade is free. Fish is not.", "You brought fish to a desert? I like you already.", "Sun, sand and fish. What more do you want?" },
                new[] { "A fair price for a fair fish.", "The whole isle eats tonight!", "Look at the shine on this one!" },
                new[] { "Nothing? Then sit in the shade a while.", "Empty bag, light feet. Try the shore." },
            },
        };
        string Own(int kind) => kind == 0 && UnderFolk.After(merchantName) is string[] now ? now[Random.Range(0, now.Length)] : words.TryGetValue(merchantName, out var w) ? w[kind][Random.Range(0, w[kind].Length)] : "...";

        void Say(string line)
        {
            Line = line;
            lineAge = 0f;
            Speech.Say(merchantName, line, 2f + line.Length * 0.045f, transform, null, this);
        }
    }
}
