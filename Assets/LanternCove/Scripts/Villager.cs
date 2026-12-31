using System.Collections.Generic;
using UnityEngine;

namespace LanternCove
{
    /// Somebody who lives here. They stroll, play or work, wave when you come near, stop to talk (E),
    /// and some ask a small favour once. The model is loose parts with pivots at the joints
    /// (ArtSource/folk.py), moved here by hand: no Animator. What they say darkens with the story.
    public class Villager : MonoBehaviour
    {
        public enum Habit { Stroll, Play, Work, Fish, Stand }

        public string who = "Fen";
        public Habit habit;
        public Vector3[] path = System.Array.Empty<Vector3>();
        public float walkSpeed = 1.15f, height = 1.5f;
        public Transform rig, head, armL, armR, legL, legR, tail;
        public GameObject blink;

        public static readonly List<Villager> All = new List<Villager>();
        /// Who you would talk to with E, and what the HUD says about it.
        public static Villager Near { get; private set; }
        public static string Prompt { get; private set; }
        /// The line being spoken now, for the HUD's speech bubble.
        public static string Line { get; private set; } = "";
        public static string Speaker { get; private set; } = "";
        static float lineLeft;
        static Villager speaking;
        static readonly Queue<string> queue = new Queue<string>();
        public static Villager Named(string n) { foreach (var v in All) if (v.who == n) return v; return null; }
        /// A shopkeeper is talking (Merchant does the words).
        public bool Chatting { get; set; }
        public void Cheer() { hop = 1f; waveT = 0f; }
        public void Wave() { waveT = 0f; }
        public void Startle() { startle = 1f; perk = 1f; sHead.v.x -= 160f; }
        public void Tell(string line) => Say(line);
        bool seller, keeper;

        // ---- a place in a scene (Chapter.Stage.cs)
        bool posted, party; Vector3 postLook, backAt; float backYaw; Habit backHabit;
        /// Stand here and look there, until Home.
        public void Post(Vector3 at, Vector3 look, bool happy = false)
        {
            goBack = false;
            if (!posted) { posted = true; backAt = transform.position; backYaw = transform.eulerAngles.y; backHabit = habit; habit = Habit.Stand; }
            party = happy; postLook = look; speed = 0f;
            var d = look - at; d.y = 0f;
            transform.SetPositionAndRotation(at, d.sqrMagnitude > 0.01f ? Quaternion.LookRotation(d) : transform.rotation);
        }
        public void Home()
        {
            if (!posted) return;
            party = false;
            if (Watched(transform.position) || Watched(backAt)) { goBack = true; return; }      // not while you are looking
            goBack = posted = false; habit = backHabit;
            transform.SetPositionAndRotation(backAt, Quaternion.Euler(0f, backYaw, 0f));
        }
        bool goBack;
        /// A scene is over: stay where it left you, and be back at your own place once nobody is looking.
        public void StayThen(Vector3 at, float yaw)
        {
            if (posted) { goBack = false; return; }
            posted = goBack = true; party = false; backAt = at; backYaw = yaw; backHabit = habit; habit = Habit.Stand; speed = 0f;
            postLook = transform.position + transform.forward * 4f;
        }
        /// Could you see somebody appear or vanish here? No, if the screen is black, or it is behind you or far off.
        public static bool Watched(Vector3 feet)
        {
            if (Cutscene.I != null && Cutscene.I.Fade > 0.97f) return false;
            var cam = Camera.main; if (cam == null || !Application.isPlaying) return false;
            float d = Vector3.Distance(cam.transform.position, feet); if (d > 90f) return false; if (d < 1.2f) return true;
            foreach (float h in new[] { 0.1f, 0.8f, 1.6f })
            {
                var p = cam.WorldToViewportPoint(feet + Vector3.up * h);
                if (p.z > 0f && p.x > -0.08f && p.x < 1.08f && p.y > -0.08f && p.y < 1.08f) return true;
            }
            return false;
        }
        public bool Posted => posted;
        /// A shopkeeper who is only visiting: talks like anybody else.
        public bool Guest { get; private set; }
        /// Moves house: from now on this is their own place.
        public void Settle(Vector3 at, float yaw, Vector3[] way, bool guest)
        {
            posted = goBack = party = false; Guest = guest; path = way ?? System.Array.Empty<Vector3>(); speed = 0f; this.at = 0; habit = path.Length > 1 ? Habit.Stroll : Habit.Stand;
            transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f)); home = at; homeYaw = yaw; settled = true;
        }
        bool settled;
        /// A scene has the body (Puppet).
        public bool Acting { get; set; }
        bool InScene => Cutscene.I != null && Cutscene.I.Blocking && Cutscene.I.Speaker == who;

        /// "Fen": favour done. "ask:Fen": favour asked. Saved.
        public static readonly HashSet<string> Helped = new HashSet<string>();

        class Favour { public string fish, ask, thanks; public int need; public long coins; public int[] finds; }

        static readonly Dictionary<string, Favour> Favours = new Dictionary<string, Favour>
        {
            ["Fen"] = new Favour { fish = "Sea Bream", need = 2, coins = 15, finds = new[] { 2, 0, 0, 0 },
                ask = "My beans want feeding. Two Sea Bream would do it. I've driftwood to spare, if you're building something.",
                thanks = "Oh, they're fat ones! Here: two good bits of driftwood, and something for your pocket." },
            ["Marlow"] = new Favour { fish = "Coral Clownfin", need = 1, coins = 15, finds = new[] { 0, 2, 0, 0 },
                ask = "A letter came that only says \"one Coral Clownfin, please\". No name on it. They bite off the dock. I'll see it gets there.",
                thanks = "I'll put it where the letter said. Don't ask where. Here, parcel rope. Two good lengths." },
            ["Juniper"] = new Favour { fish = "Sunny Minnow", need = 3, coins = 20, finds = new[] { 0, 0, 1, 0 },
                ask = "Minnow pie on Sundays! I'm three Sunny Minnows short. They love the dock.",
                thanks = "Perfect. Take this sea glass, I use it to weigh flour. You can have a slice too. Tomorrow." },
            ["Nettie"] = new Favour { fish = "Pebble Perch", need = 1, coins = 5, finds = new[] { 1, 1, 0, 0 },
                ask = "Nib says you can't catch a Pebble Perch. I say you can. Show us!",
                thanks = "HA! Told you, Nib! We found this wood and this rope. They're yours. A bet's a bet." },
            ["Lulu"] = new Favour { fish = "Banana Guppy", need = 3, coins = 30, finds = new[] { 0, 2, 0, 0 },
                ask = "I'm having a party and the guests are guppies. Banana ones. Three of them. They know about the party, don't worry.",
                thanks = "They came! Everybody came! Take this vine rope, it's the good kind. It only hisses a little." },
            ["Sol"] = new Favour { fish = "Mud Loach", need = 2, coins = 35, finds = new[] { 0, 0, 0, 2 },
                ask = "I started... to catch... two Mud Loaches. That was in spring. You could... finish it for me.",
                thanks = "So... fast. Here. I found this brass... a while ago. A long while." },
            ["Yuki"] = new Favour { fish = "Snowball Smelt", need = 3, coins = 60, finds = new[] { 0, 0, 2, 1 },
                ask = "Pim and Pom want a snowball fight, and there's a kind that throws itself. Three Snowball Smelts, please!",
                thanks = "Oh, this is going to be cold. Here, ice glass and a brass buckle. Duck!" },
            ["Blip"] = new Favour { fish = "Fizz Minnow", need = 3, coins = 80, finds = new[] { 0, 1, 2, 0 },
                ask = "I'm going to build a bubble and live in it. I need three Fizz Minnows. For the walls.",
                thanks = "Best. Walls. EVER. You can visit. You have to knock, but not hard. Here, these aren't bubbles, so I don't need them." },
            ["Suds"] = new Favour { fish = "Soda Swordtail", need = 1, coins = 110, finds = new[] { 0, 0, 2, 2 },
                ask = "There's a stain on the jetty I've been at since spring. A Soda Swordtail would shift it. Just the one.",
                thanks = "Look at that! ...That was holding the jetty together, wasn't it. Never mind. Here, take something for your trouble." },
            ["Finn"] = new Favour { fish = "Button Sprat", need = 3, coins = 90, finds = new[] { 0, 0, 2, 2 },
                ask = "My coat's come undone, and I can't be captain with it open. Three Button Sprats would do it. They like holding on.",
                thanks = "Look, look, they're doing it! Permission to come aboard! Here, this was in the hold. It's treasure. It's a bit wet." },
            ["Otto"] = new Favour { fish = "Slipper Sole", need = 2, coins = 100, finds = new[] { 2, 2, 0, 2 },
                ask = "My feet are cold. All of them. I'm not asking for eight. Two Slipper Soles, and I'll take turns.",
                thanks = "Oh, that's lovely. That's... yes. Number five has been cold since March. Take this, it's only lying about." },
            ["Dorsa"] = new Favour { fish = "Teapot Snapper", need = 1, coins = 120, finds = new[] { 0, 1, 0, 2 },
                ask = "My kettle's cracked. There's a fish that pours. Teapot Snapper. One. Don't let it drip on the way.",
                thanks = "Hm. Good spout. Here. And sit down, you're making the place look busy." },
            ["Bosun"] = new Favour { fish = "Keyhole Angel", need = 2, coins = 120, finds = new[] { 0, 0, 1, 2 },
                ask = "There's a cupboard in the lock house I've not opened in nine years. Two Keyhole Angels would do it. They try every lock. They can't help it.",
                thanks = "It was my other hat! Nine years! Take these, they were under it." },
            ["Tank"] = new Favour { fish = "Pillow Puffer", need = 1, coins = 110, finds = new[] { 1, 1, 1, 0 },
                ask = "I don't sleep well. It's the dark. And the light. A Pillow Puffer would help. They're very calm. We're not related.",
                thanks = "He's so CALM. Look at him. I'm going to stand next to him all day. Here, I lifted these." },
            ["Sepia"] = new Favour { fish = "Moonlight Coelacanth", need = 1, coins = 200, finds = new[] { 0, 0, 2, 2 },
                ask = "I need a guest nobody else has had. A Moonlight Coelacanth, dear. Terribly old family. Say it's for the terrace.",
                thanks = "Everybody will be FURIOUS. Oh, thank you. Take these. They clash with me." },
            ["Quill"] = new Favour { fish = "Keyhole Angel", need = 1, coins = 100, finds = new[] { 0, 2, 0, 1 },
                ask = "I need a story nobody's had yet. A Keyhole Angel! They see everything, and they've no manners at all. Just the one!",
                thanks = "\"Fish tells all!\" You'll read it tomorrow. Well. The day after." },
            ["Ori"] = new Favour { fish = "Moonlight Coelacanth", need = 1, coins = 200, finds = new[] { 0, 1, 1, 2 },
                ask = "There's a fish that glows with nothing plugged in. NOTHING! A Moonlight Coelacanth! I have to ask it how. Can you bring me one?",
                thanks = "It just... does it. It isn't even trying! Here, take these, I need both hands to think." },
            ["Pip"] = new Favour { fish = "Pillow Puffer", need = 2, coins = 100, finds = new[] { 1, 1, 0, 0 },
                ask = "Dot and me are having a pillow fight, and we haven't got pillows. Two Pillow Puffers! They LIKE it. I asked one.",
                thanks = "Mine's bigger! No, mine's... Dot, that's not FAIR, yours is hitting me by itself!" },
            ["Dot"] = new Favour { fish = "Teapot Snapper", need = 1, coins = 100, finds = new[] { 0, 0, 2, 0 },
                ask = "I'm having a tea party. I've got eight cups, because I've got eight arms. I haven't got a pot. A Teapot Snapper would do.",
                thanks = "He poured it himself. He's very polite. You can have the cup with the fish on it. They've all got the fish on it." },
            ["Wick"] = new Favour { fish = "Lantern Eel", need = 2, coins = 130, finds = new[] { 0, 1, 0, 2 },
                ask = "There's a dark corner by the bridge, and I've no lamp left for it. Two Lantern Eels in a bowl would do. They like company.",
                thanks = "Look at them, they're chatting already. Here. I'd only have dropped these." },
            ["Rook"] = new Favour { fish = "Starlight Jelly", need = 1, coins = 130, finds = new[] { 2, 1, 0, 0 },
                ask = "On nights with no lightning I can't see my own feet. They're a long way down. A Starlight Jelly by the step would help.",
                thanks = "There they are. Both of them. Good. Here, off the beach. The best of this week's planks." },
            ["Sable"] = new Favour { fish = "Thunder Pike", need = 1, coins = 130, finds = new[] { 0, 0, 2, 1 },
                ask = "My watch is half a second out, and I can't live like this. A Thunder Pike ticks. Would you bring me one? I'll set it by the fish.",
                thanks = "...Three. ...Four. Oh, that's lovely. That's EXACTLY four. Here." },
            ["Tama"] = new Favour { fish = "Storm Marlin", need = 1, coins = 160, finds = new[] { 1, 1, 1, 1 },
                ask = "A Storm Marlin's been struck a HUNDRED times. If I hold one, it nearly counts. Can you get me one? A big one?",
                thanks = "WHOOM! Did you see my TAIL? Rook! ROOK! I've been NEARLY struck!" },
            ["Halvar"] = new Favour { fish = "Crystal Trout", need = 1, coins = 70, finds = new[] { 1, 1, 1, 1 },
                ask = "I own four books about the Crystal Trout and I have never met one. Would you bring me one? I should like to check the pictures.",
                thanks = "Four books, and all four have the spots wrong. Splendid. Take these, they were in the way of my shelves." },
        };

        // two sets: [0] before the golden fish's wish (the village is poor), [1] after it
        static readonly Dictionary<string, string[][]> Talk = new Dictionary<string, string[][]>
        {
            ["Tilda"] = new[]
            {
                new[] { "I draw boats on the back of my hand. It's cheaper than wood.", "Wood doesn't lie. People do. Wood just creaks.", "Mind the wet paint. It's all wet paint." },
                new[] { "She handles well, doesn't she? Built her with my own paws. Well, and everyone else's.", "I check every plank twice. Habit.", "Any luck with your word? No? Words are like screws. They turn up when you've stopped looking." },
            },
            ["Fen"] = new[]
            {
                new[] { "Slow is a speed too, you know.", "The beans are thin this year. So am I.", "That's a fine rod. Looks tired. So am I." },
                new[] { "Koi like the sun, frogs like the rain. I like both.", "Listen to that. Nobody's stomach is talking.", "When you ask Sol something, sit down first. Bring a sandwich. Bring two." },
            },
            ["Marlow"] = new[]
            {
                new[] { "Post! None for you today. Tomorrow, maybe.", "The mailboat's late. It can't afford the trip either.", "Letters are free to read. That's about all that's free round here." },
                new[] { "Post! Still none for you. Who would write to you, eh? Ha.", "The mailboat came back! Everyone's sending thank-you notes.", "Still no post for Besbu. I looked in the odd drawer, too." },
            },
            ["Juniper"] = new[]
            {
                new[] { "Look at you, there's nothing on you. There's nothing on any of us.", "I bake for nine, but there's only flour for three.", "Have you met the twins? Lock your pockets." },
                new[] { "My oven hasn't been this full in years!", "Eat something. Go on, there's plenty now.", "Have you met the twins? They've had four slices each." },
            },
            ["Nettie"] = new[]
            {
                new[] { "Tag! You're it! No? You're slow.", "Nib can hold his breath for a WHOLE minute.", "We're twins. I'm the older one. By a minute. It counts." },
                new[] { "You caught it! You really caught the golden fish!", "Nib wanted you to wish for a pony. I didn't. Much.", "When you come back, bring us a shell from far away." },
            },
            ["Mango"] = new[] { new[] { "Fish?" } },
            ["Olga"] = new[] { new[] { "Tea?" } },
            ["Bram"] = new[]
            {
                new[] { "Boat good. Boat strong. Bram make it stronger.", "Bram fix with one hand. Other hand has banana.", "Bram build big things. Bring Bram wood, rope, brass." },
            },
            ["Lulu"] = new[]
            {
                new[] { "Rain! Rain's the best. Everything comes up to look.", "Please don't sail on past here. Stay! We have rain AND bananas.", "My uncle sailed off once. He came back on a door. He never talks about the hat." },
            },
            ["Sol"] = new[]
            {
                new[] { "Good... morning.", "No hurry. Never... any hurry.", "Three odd ones live out here. I've been meaning... to introduce myself." },
            },
            ["Kiki"] = new[]
            {
                new[] { "Catch me! Too slow!", "Mango owes me nine bananas. I ate eight already.", "I can see your whole island from up the palm!" },
            },
            ["Sigrid"] = new[]
            {
                new[] { "You came through the ice. Ha! I like you.", "She needs tar, rope and respect. I have tar and rope.", "The sea here has moods. So do I." },
            },
            ["Yuki"] = new[]
            {
                new[] { "Your ears must be freezing! Oh. You have a hood. Clever.", "Pim and Pom won't let me put my scarf on them.", "At night the sky goes green. Fish come up to see." },
            },
            ["Halvar"] = new[]
            {
                new[] { "Hoo. A visitor. I shall have to find a second chair.", "I write down every word I hear. I am on page four hundred.", "The best words come from the old library. I went there once. I sneezed for a week." },
            },
            ["Zahra"] = new[]
            {
                new[] { "Sun, sand and fish. What more do you want?", "It goes round and round under the pit at night. My pots walk along the shelf.", "You're not going to put a line down there. ...You are. Take the heavy one off the workbench, then." },
            },
            ["Tarik"] = new[]
            {
                new[] { "Welcome to Dune Isle! Mind the sand, it gets everywhere.", "You came through the storms? In that? Brave. Or silly.", "My brother's line is still on the workbench. Heavy as a promise, he said. He makes very nice pots now." },
            },
            ["Morrow"] = new[] { new[] { "Shh. Oh, it's only you. Shh anyway.", "If you borrow one, bring it back dry. DRY.", "I heard you snoring from the attic. I thought it was the sea.", "Six islands. Or seven. Did I say seven?" } },
            ["Marina"] = new[] { new[] { "Fish first or tea first? There's no wrong answer. It's tea." } },
            ["Otto"] = new[]
            {
                new[] { "Don't lean on the sky, it's just been cleaned.", "Eight arms, and I still can't find my keys.", "You get used to the drip. I've named it." },
            },
            ["Finn"] = new[]
            {
                new[] { "Is it true the sky up there is just... AIR?", "I touched a cloud once. It was a jellyfish.", "I'm going up one day. To see a bird. And then straight back down.", "The ship was here before me. I'm the captain, though. I asked." },
            },
            ["Pearl"] = new[] { new[] { "Everything here is a little bit soap. Mind your step." } },
            ["Suds"] = new[]
            {
                new[] { "I washed your deck. It was asking for it.", "Mind the third plank. It's got opinions.", "Jump on the round ones by the path. Everybody does it once. I did it once. I'm not doing it again." },
            },
            ["Blip"] = new[]
            {
                new[] { "I bounced so high I saw YESTERDAY!", "Pop! That one was on your nose!", "If you hold your breath you go higher. That's science." },
            },
            ["Fizz"] = new[]
            {
                new[] { "Broken? Who told you it was broken?", "Hush. She's breathing in. There. A good one.", "Marina says the cup's fine. She says it's BETTER. She's always been a liar." },
            },
            ["Pim"] = new[] { new[] { "Pom started it!", "We can slide ALL the way down!", "Do you want to see my tooth? It's loose!" } },
            ["Pom"] = new[] { new[] { "Pim started it!", "I'm the fastest. On my tummy.", "Your boat has a BEAK!" } },
            ["Nib"] = new[]
            {
                new[] { "...hi.", "Nettie cheats.", "I found a shell that sounds like the sea." },
                new[] { "...thank you. For supper.", "Nettie cheats. Still.", "The golden fish winked at me. I think." },
            },
        };

        // ------------------------------------------------------------------ favours

        Favour Wish => Favours.TryGetValue(who == "Madam Sepia" ? "Sepia" : who, out var f) && !Helped.Contains(who) ? f : null;
        bool Asked => Helped.Contains("ask:" + who);

        /// How many of this fish somebody has asked you for.
        public static int Missing(FishSpecies f)
        {
            if (f == null) return 0;
            int n = 0;
            foreach (var kv in Favours) if (kv.Value.fish == f.name && (Helped.Contains("ask:" + kv.Key) && !Helped.Contains(kv.Key) || kv.Key == "Sepia" && Helped.Contains("ask:Madam Sepia") && !Helped.Contains("Madam Sepia"))) n += kv.Value.need;
            if (f.name == Chapter.Fire && Chapter.Done("snowask") && !Chapter.Done("snow")) n += Chapter.FireNeed;
            n += Chapter.UnderMissing(f);
            return n;
        }

        // ------------------------------------------------------------------ life

        int at; float clock;
        float pause, phase, speed, seed, nod, waveT = 99f, waveRest, blinkIn = 2f, glance, glanceIn, hop, idleTurn, beat, talkT, stuck;
        Vector3 headRest; Paws paws; Idle idle, lastIdle; float idleT, idleIn = 1.5f, figureFor, figureAt; int figure;
        Vector3 home; float homeYaw;

        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); if (Near == this) Near = null; if (speaking == this) { speaking = null; Line = ""; queue.Clear(); Speech.Stop(queue); } }

        Vector3 legHomeL, legHomeR;

        void Start()
        {
            seed = Random.value * 10f; pause = Random.Range(0.5f, 3f); idleIn = Random.Range(2f, 14f);
            if (!settled) { home = transform.position; homeYaw = transform.eulerAngles.y; } legHomeL = legL.localPosition; legHomeR = legR.localPosition;
            if (blink != null) blink.SetActive(false);
            foreach (var s in Isles.All) { seller |= s.seller == who; keeper |= s.keeper == who && !s.Boatless && s.id != "volt"; }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            var pc = PlayerController.I; var loop = GameLoop.I;
            if (pc == null || loop == null || dt <= 0f) return;
            Vector3 to = pc.transform.position - transform.position; to.y = 0f;
            float d = to.magnitude;
            bool aboard = Boat.I != null && Boat.I.Aboard;
            bool mind = d < (habit == Habit.Play ? 2.6f : 3.4f) && !aboard && loop.State != RunState.Ready;
            if (speaking == this) mind = d < 6f;

            waveRest -= dt;
            if (d < 7f && d > 2.2f && waveRest <= 0f && !aboard && loop.State == RunState.Running) { waveRest = 90f; waveT = 0f; }

            if (!Acting) { Walk(mind, to, dt); Animate(mind, to, d, dt); }
            if (pc != null) Chat(loop, d, aboard, dt);
        }

        void Walk(bool mind, Vector3 toPlayer, float dt)
        {
            if (goBack) Home();
            if (posted)
            {
                if (mind && !party) postLook = PlayerController.I.transform.position;
                var look = postLook - transform.position; look.y = 0f;
                if (look.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(look), 1f - Mathf.Exp(-6f * dt));
                if (party && hop <= 0f && Random.value < dt * 1.3f) hop = 1f;
                speed = 0f; return;
            }
            float want = 0f, face = transform.eulerAngles.y;
            if (mind && habit != Habit.Fish) face = Quaternion.LookRotation(toPlayer.sqrMagnitude > 0.01f ? toPlayer : transform.forward).eulerAngles.y;
            else if (path.Length > 1 && (habit == Habit.Stroll || habit == Habit.Play))
            {
                pause -= dt;
                if (pause <= 0f)
                {
                    Vector3 go = path[at] - transform.position; go.y = 0f;
                    if (go.magnitude < 0.35f || stuck > 1.2f)
                    {
                        stuck = 0f;
                        at = (at + 1) % path.Length;
                        if (habit == Habit.Stroll) pause = Random.value < 0.6f ? Random.Range(2f, 7f) : 0f;
                        else if (Random.value < 0.25f) { pause = Random.Range(0.6f, 1.8f); hop = 1f; }
                    }
                    else { want = walkSpeed; face = Quaternion.LookRotation(go).eulerAngles.y; }
                }
            }
            else face = homeYaw;
            float yaw = Mathf.LerpAngle(transform.eulerAngles.y, face, 1f - Mathf.Exp(-(habit == Habit.Play ? 8f : 5f) * dt));
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            if (want > 0f && Mathf.Abs(Mathf.DeltaAngle(yaw, face)) > 60f) want *= 0.3f;
            // something in the way: wait a moment, then go on to the next place
            if (want > 0f && Physics.SphereCast(transform.position + Vector3.up * 0.6f, 0.22f, transform.forward, out var hit, 0.7f, ~0, QueryTriggerInteraction.Ignore)
                && !hit.collider.transform.IsChildOf(transform) && hit.normal.y < 0.6f) { want = 0f; stuck += dt; }
            speed = Mathf.MoveTowards(speed, want, dt * 4f * Mathf.Max(1f, walkSpeed));
            Vector3 p = transform.position + transform.forward * (speed * dt);
            if (path.Length > 1 && habit != Habit.Work && habit != Habit.Fish)
            {
                float y = Island.Height(p.x, p.z);
                p.y = Mathf.Lerp(p.y, y, 1f - Mathf.Exp(-14f * dt));
            }
            transform.position = p;
        }

        Manner manner; Gest hello; Idle last2, last3; bool mirror, helloL, minded; float seenIn, near = 99f, startle, perk, longIdle = 1f, behind, turned; readonly Paws.Spring sRig = new Paws.Spring(), sHead = new Paws.Spring(), sTail = new Paws.Spring(), sBody = new Paws.Spring();

        void Animate(bool mind, Vector3 toPlayer, float d, float dt)
        {
            // far away three frames make one: nobody can tell from there
            if (d > 32f && !InScene && Application.isPlaying) { behind += dt; if ((Time.frameCount + who.Length) % 3 != 0) return; dt = Mathf.Min(behind, 0.12f); } behind = 0f;
            manner ??= Manner.Of(who); float t = (clock += dt) + seed;
            float stride = Mathf.Clamp01(speed / Mathf.Max(0.5f, walkSpeed)), dash = Mathf.InverseLerp(1.7f, 2.6f, speed);
            phase += dt * speed * (speed > 2f ? 4.2f : 5.2f) / Mathf.Max(0.5f, height);

            // ---- you come, you go, you rush past: they notice
            float closing = dt > 0f ? (near - d) / dt : 0f; near = d; seenIn -= dt;
            if (mind && !minded && d < 5f) { perk = 1f; blinkIn = Mathf.Min(blinkIn, 0.05f); if (seenIn < 0f) { seenIn = 14f; sRig.v.x -= 40f * manner.bounce; } }
            minded = mind; if (d < 2.4f && closing > 5.5f && startle <= 0f) { startle = 1f; perk = 1f; sHead.v.x -= 160f; blinkIn = 0f; }
            startle = Mathf.MoveTowards(startle, 0f, dt * 0.85f); perk = Mathf.MoveTowards(perk, 0f, dt * 1.6f);

            hop = Mathf.MoveTowards(hop, 0f, dt * 1.9f);
            if (habit == Habit.Play && mind && hop <= 0f && Random.value < dt * 0.35f) hop = 1f;
            float air = Mathf.Sin((1f - hop) * Mathf.PI) * (hop > 0f ? 0.3f : 0f), breathe = Mathf.Sin(t * 1.9f * manner.breath) * 0.012f * (1f - stride), squash = 1f + breathe + (hop > 0f ? Mathf.Sin((1f - hop) * Mathf.PI * 2f - 0.6f) * 0.09f : 0f) + Mathf.Sin(perk * Mathf.PI) * 0.03f;

            // ---- standing, stepping, talking with the hands
            talkT = Chatting || InScene || speaking == this && Line.Length > 0 ? Mathf.Min(1f, talkT + dt * 4f) : Mathf.Max(0f, talkT - dt * 3f);
            var mood = mind || party ? Mood.Happy : Mood.Calm; var bd = new Poses.Body(); Poses.Mood(mood, t, ref bd); bool busy = habit == Habit.Work && !mind || habit == Habit.Fish; Poses.Stand(manner, t, seed, (1f - stride) * (busy ? 0.4f : 1f), ref bd); Poses.Step(manner, habit == Habit.Play ? Mood.Happy : mood, phase, stride * (1f - dash), dash * stride, ref bd);
            // the small ones run with their arms out, some of the time
            if (habit == Habit.Play && dash > 0.3f && Mathf.Repeat(t * 0.13f, 1f) < 0.45f) { var fly = bd; Poses.Habit(Idle.Plane, 0.5f, t, ref fly); bd.l = Paw.Mix(bd.l, fly.l, stride); bd.r = Paw.Mix(bd.r, fly.r, stride); bd.side += Mathf.Sin(t * 2.2f) * 0.05f; }
            if (talkT > 0f) { if ((figureFor -= dt) <= 0f) { figureFor = Random.Range(1.1f, 2.3f); figure += Random.Range(1, 5); figureAt = t; } Poses.Talk(Mood.Calm, figure, Mathf.SmoothStep(0f, 1f, talkT), Mathf.Repeat(t - figureAt, 0.7f), t, ref bd); }

            // ---- nobody stands about like a post: habits of their own and small ones, either paw, never one of the last three
            if (idle == Idle.None) { if (speed < 0.05f && talkT <= 0f && habit != Habit.Fish && (habit != Habit.Work || mind) && waveT > 2f && (idleIn -= dt * manner.tempo) <= 0f && d < 45f) { idle = Poses.Next(who, lastIdle, last2, last3, mind); last3 = last2; last2 = lastIdle; lastIdle = idle; idleT = 0f; mirror = Random.value < 0.4f; longIdle = Random.Range(0.85f, 1.25f) / Mathf.Lerp(1f, manner.tempo, 0.5f); } }
            else
            {
                idleT += dt * (speed > 0.15f || talkT > 0f || waveT < 1.9f || startle > 0.5f ? 4f : 1f) / (Poses.Long(idle) * longIdle); if (mirror) Poses.Flip(ref bd); Poses.Habit(idle, Mathf.Clamp01(idleT), t, ref bd); if (mirror) Poses.Flip(ref bd); if (idleT >= 1f) { idle = Idle.None; idleIn = Random.Range(7f, 18f); }
            }
            if (habit == Habit.Work && !mind && speed < 0.1f)
            {
                beat += dt * 1.25f;
                float k = Mathf.Repeat(beat, 1f);
                float lift = k < 0.62f ? Mathf.SmoothStep(0f, 1f, k / 0.62f) : k < 0.74f ? 1f - (k - 0.62f) / 0.12f : 0f;   // slow up, quick down
                bd.r = new Paw(0.46f - 0.24f * (1f - lift), 0.56f + 0.6f * lift, 0.42f - 0.3f * lift, elbow: new Vector3(0.9f, -0.6f, -0.3f), curl: 0.95f); bd.l = new Paw(0.12f, 0.5f, 0.42f, new Vector3(-0.3f, -1f, 0f), curl: 0.45f);
                if (k < dt * 1.3f + 0.75f && k >= 0.74f && d < 16f && nod <= 0f) { nod = 0.3f; AudioHub.Play(AudioHub.Tick, 0.28f * (1f - d / 16f), 0.6f); }
                float blow = k >= 0.74f ? Mathf.Exp(-(k - 0.74f) * 16f) : 0f; bd.lean += 10f - 13f * lift + 4f * blow; bd.turn += 8f * lift; bd.side -= 0.012f * lift; bd.squash += 0.025f * lift - 0.045f * blow; bd.chin += 6f - 8f * lift + 5f * blow;      // the whole back goes with the hammer
            }
            if (habit == Habit.Fish)
            {
                float up = Mathf.Sin(t * 0.8f) * 0.015f; bd.r = new Paw(0.16f, 0.66f + up, 0.42f, curl: 0.95f); bd.l = new Paw(0.1f, 0.58f + up, 0.36f, curl: 0.95f);
            }
            if (waveT == 0f) { helloL = Random.value < 0.35f; hello = manner.hello == Gest.Wave || Random.value < 0.35f ? Gest.Wave : manner.hello; }
            waveT += dt;
            if (waveT < 1.9f)
            {
                float k = Mathf.Clamp01(waveT / 0.25f) * Mathf.Clamp01((1.9f - waveT) / 0.3f); k = Mathf.SmoothStep(0f, 1f, k); if (helloL) Poses.Flip(ref bd);
                Poses.Gesture(hello, waveT / 1.9f, k, t, Vector3.zero, ref bd); if (hello == Gest.Bow) { bd.lean += 20f * k; bd.chin += 6f * k; } else if (hello == Gest.Nod) bd.chin += Mathf.Sin(waveT * 7f) * 11f * k; else if (hello == Gest.ArmsUp) bd.bob += Mathf.Abs(Mathf.Sin(waveT * 8f)) * 0.05f * k; else { bd.tilt += 7f * k; bd.chin -= 3f * k; } if (helloL) Poses.Flip(ref bd);
            }
            if (startle > 0f) { float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(startle * 1.8f)) * Mathf.Clamp01((1f - startle) / 0.12f); Poses.Gesture(Gest.Gasp, 0.4f, k * 0.85f, t, Vector3.zero, ref bd); bd.lean -= 11f * k; bd.bob += Mathf.Sin(Mathf.Clamp01((1f - startle) / 0.3f) * Mathf.PI) * 0.07f; bd.legR += 12f * k; }

            // ---- all of it on springs: a start, a little too far, and back
            float hz = Mathf.Lerp(2.4f, 5f, stride) * Mathf.Lerp(1f, manner.tempo, 0.5f); squash += bd.squash;
            Paws.To(sRig, new Vector3(bd.lean, bd.turn, -bd.side * 70f), hz, 0.62f, dt); Paws.To(sBody, new Vector3(bd.side, bd.bob, squash), Mathf.Lerp(5f, 9f, stride), 0.55f, dt); float q = Mathf.Clamp(sBody.a.z < 0.5f ? squash : sBody.a.z, 0.78f, 1.22f), wide = 1f / Mathf.Sqrt(q); if (sBody.a.z < 0.5f) sBody.a.z = squash;
            rig.localPosition = new Vector3(sBody.a.x * height * 0.67f, sBody.a.y * height * 0.67f + air, 0f); rig.localScale = new Vector3(wide, q, wide); rig.localRotation = Quaternion.Euler(sRig.a);
            legL.localRotation = Quaternion.Euler(-bd.legL, 0f, -bd.apart); legR.localRotation = Quaternion.Euler(-bd.legR, 0f, bd.apart); legL.localPosition = legHomeL + Vector3.up * (bd.liftL * height * 0.67f); legR.localPosition = legHomeR + Vector3.up * (bd.liftR * height * 0.67f);
            paws ??= new Paws(armL, armR, head); paws.Care = d > 16f ? 2 : 4; paws.Pose(bd.l, bd.r, 3f * Mathf.Lerp(1f, manner.tempo, 0.4f), 0.9f, dt);
            {
                float yaw = transform.eulerAngles.y + sRig.a.y, spin = Mathf.Clamp(Mathf.DeltaAngle(turned, yaw) / dt, -400f, 400f); turned = yaw; Paws.To(sTail, new Vector3(Mathf.Sin(phase * 2f - 1.2f) * 9f * stride - (mind ? 8f : 0f), Mathf.Sin(t * (mind ? 7f : 2.2f) * manner.tempo) * (mind ? 18f : 9f) - spin * 0.09f, Mathf.Sin(phase - 0.9f) * 7f * stride), 2.2f, 0.38f, dt); tail.localRotation = Quaternion.Euler(sTail.a);
            }

            // ---- the head finds you, or wanders; it stays level while the body sways, and nods along with the words
            nod = Mathf.MoveTowards(nod, 0f, dt);
            Vector3 look;
            if (d < 7f && toPlayer.sqrMagnitude > 0.01f && Application.isPlaying)
            {
                Vector3 l = transform.InverseTransformDirection(PlayerController.I.transform.position + Vector3.up * 1.6f - head.position);
                look = new Vector3(Mathf.Clamp(-Mathf.Atan2(l.y, new Vector2(l.x, l.z).magnitude) * Mathf.Rad2Deg, -24f, 14f), Mathf.Clamp(Mathf.Atan2(l.x, l.z) * Mathf.Rad2Deg, -62f, 62f), 0f);
            }
            else
            {
                glanceIn -= dt;
                if (glanceIn <= 0f) { glanceIn = Random.Range(1.4f, 5f) / manner.tempo; float was = glance; glance = Random.Range(-38f, 38f) * (1f - stride * 0.6f); if (Mathf.Abs(glance - was) > 22f && blinkIn > 0.1f) blinkIn = 0.04f; }
                look = new Vector3(busy && habit == Habit.Work ? 14f : 2f, glance, 0f);
            }
            float sure = idle != Idle.None ? Mathf.Clamp01(Mathf.Sin(Mathf.Clamp01(idleT) * Mathf.PI) * 2f) : 0f; look.y *= 1f - 0.65f * sure * (mind ? 0f : 1f);
            look += new Vector3(talkT * Mathf.Sin(t * 6.3f) * 4f + bd.chin - bd.lean * 0.45f, bd.yaw * (mind ? 0.25f : 1f) - bd.turn * 0.8f, talkT * Mathf.Sin(t * 2.7f) * 5f + bd.tilt + bd.side * 55f);
            Paws.To(sHead, look, Mathf.Lerp(1.9f, 2.6f, stride) * Mathf.Lerp(1f, manner.tempo, 0.5f), 0.68f, dt); head.localRotation = Quaternion.Euler(sHead.a);

            blinkIn -= dt;
            if (blink == null) return;
            if (blinkIn <= -0.12f) { blink.SetActive(false); blinkIn = Random.value < 0.2f ? 0.12f : Random.Range(2f, 5f); }
            else if (blinkIn <= 0f && !blink.activeSelf) blink.SetActive(true);
            if (bd.shut && blinkIn > 0f) blinkIn = 0f; else if (bd.shut) blinkIn = Mathf.Max(blinkIn, -0.05f);
        }

        // ------------------------------------------------------------------ talking

        void Chat(GameLoop loop, float d, bool aboard, float dt)
        {
            if (speaking == this)
            {
                lineLeft -= dt;
                if (d > 6.5f) { speaking = null; Line = ""; queue.Clear(); Speech.Stop(queue); }
                else if (lineLeft <= 0f) { if (queue.Count > 0) Next(); else { speaking = null; Line = ""; } }
            }
            if (seller && !Guest) return;
            var fc = FishingController.I;
            bool can = loop.State == RunState.Running && !aboard && d < 3.5f && (fc == null || fc.State == FishState.Idle) && NoteProp.Focused == null
                && !VoltGuard.Playing && Merchant.Here == null && Chest.Near == null && (Boat.I == null || Boat.I.Prompt == null);
            if (keeper)
            {
                // the boatyard: E opens it (MarketZone); a word as you walk up
                if (can && !greeted) { greeted = true; Say(KeeperLine()); }
                if (d > 7f) greeted = false;
                return;
            }
            if (MarketZone.InShop)
            {
                // in front of a stall E is for the stall, unless you look straight at somebody
                var eye = PlayerController.I.transform; Vector3 v = transform.position - eye.position; v.y = 0f;
                can &= Vector3.Angle(eye.forward, v) < 22f;
            }
            if (can && (Near == null || Near == this || (Near.transform.position - PlayerController.I.transform.position).sqrMagnitude > d * d)) Near = this;
            else if (!can && Near == this) { Near = null; Prompt = null; }
            if (Near != this) return;
            var w = Wish;
            var f = w != null ? FishTable.Find(w.fish) : null;
            bool give = w != null && Asked && loop.Bag.Count(f) >= w.need;
            Prompt = give ? $"Give {who} {(w.need > 1 ? w.need + " " : "a ")}{w.fish}" : Chapter.I?.GiveLabel(who) ?? $"Talk to {who}";
            if (!Hand.Use(Hand.Thing.Folk)) return;
            if (speaking == this && queue.Count > 0) { Next(); return; }          // E while they talk: the next line, not the first one again
            hop = Mathf.Max(hop, habit == Habit.Play ? 1f : 0f);
            if (give)
            {
                for (int i = 0; i < w.need; i++) loop.Bag.TakeOne(f);
                Helped.Add(who);
                for (int i = 0; i < 4; i++) for (int k = 0; k < w.finds[i]; k++) Tackle.I?.Store(new List<FishSpecies> { Finds.All[i] });
                loop.AddBonus(w.coins);
                hop = 1f; waveT = 0f;
                FxLibrary.Sparkle(transform.position + Vector3.up * height, 1.6f);
                AudioHub.Play(AudioHub.Coin, 0.8f); AudioHub.Play(AudioHub.Chime, 0.6f, 1.1f);
                Say(w.thanks);
                fc?.Notify($"{who} gave you {Present(w)}.", true);
                SaveGame.Save();
            }
            else if (Chapter.I != null && Chapter.I.Talk(who) is string[] tale) Say(tale);
            else if (w != null && !Asked) { Helped.Add("ask:" + who); Say(w.ask); SaveGame.Save(); }
            else if (w != null) Say($"Still hoping for {(w.need > 1 ? w.need + " " : "a ")}{w.fish}.", Pick());
            else Say(Pick());
            AudioHub.Play(AudioHub.Chime, 0.25f, 0.9f + height * 0.2f + (habit == Habit.Play ? 0.5f : 0f));
        }

        bool greeted;
        int said = -1;

        static string Present(Favour w)
        {
            var l = new List<string> { $"{w.coins} coins" };
            for (int i = 0; i < 4; i++) if (w.finds[i] > 0) l.Add($"{w.finds[i]} {Finds.All[i].name.ToLower()}");
            return string.Join(", ", l);
        }

        string KeeperLine()
        {
            var g = Tackle.I; var b = Boat.I; var here = Isles.At(transform.position);
            var need = b != null ? b.Needs(here) : Boat.Service.None;
            if (need == Boat.Service.Raise) return who == "Bram" ? $"Boat on bottom? Bram pull. {b.Price(need)} coins." : $"Lost her, did you? I can raise her. {b.Price(need)} coins, and she's tied up here again.";
            if (need == Boat.Service.Fetch) return who == "Bram" ? $"No boat here. Bram fetch. {b.Price(need)} coins." : $"Where did you leave her? I'll have her brought here for {b.Price(need)} coins.";
            if (need == Boat.Service.Mend) return who == "Bram" ? $"Boat has ouch. {b.Price(need)} coins, no ouch." : $"She's taken some knocks. {b.Price(need)} coins and I'll patch her up.";
            if (g != null && !g.HasBoat)
                return Chapter.I != null && Chapter.I.Now >= Chapter.Stage.Wished ? "Not long now. Come down to the dock in a little while."
                    : "A boat? I'd build you one tomorrow. Nobody here can pay for the wood, though.";
            for (int i = Tackle.Hull; i <= Tackle.Box; i++) if (g != null && g.Check(i, false) == GearResult.Ok) return $"I could fit the {g.Next(i).name.Replace("The ", "")} today, if you like.";
            return Pick();
        }

        /// What they say once their part of the story is over.
        static string[] After(string who)
        {
            int hull = Tackle.I != null ? Tackle.I.Tier(Tackle.Hull) : 0;
            switch (who)
            {
                case "Bram": return hull >= 3 ? new[] { "Iron nose good! Ice go crunch. Bram not crying. Bram has iron in eye.", "Bram fix with one hand. Other hand has banana.", "Boat good. Boat strong. You good. You strong." } : null;
                case "Lulu": return Chapter.Done("dune") ? new[] { "You came BACK! With your hat ON!", "Rain! Rain's the best. Everything comes up to look.", "Did you see my uncle's hat out there?" } : null;
                case "Sol": return Chapter.Done("lulu") ? new[] { "Three out of three... I was almost surprised.", "The silent one says hello. Well... it looked hello.", "Sit. The tide comes to you." } : null;
                case "Sigrid": return hull >= 4 ? new[] { "How does she hold in the big ones? Bow INTO it, mind.", "The fires are still going. So are we.", "She needs tar, rope and respect. I have tar and rope." } : null;
                case "Yuki": return Chapter.Done("snow") ? new[] { "I took one mitten off! ONE! It's that warm!", "Pim and Pom fell asleep by the fire. In a heap.", "At night the sky goes green. Fish come up to see." } : null;
                case "Zahra": case "Tarik": return Chapter.Done("dune") ? new[] { "Listen. Water. I could listen to it all day.", "The worm sleeps deep now. It snores. The pots rattle.", "Drink first, then talk. There is enough for everybody now." } : null;
            }
            return null;
        }

        /// The next line of today's mood, never the same twice in a row.
        string Pick()
        {
            if (UnderFolk.Lines(who) is string[] lines) { said = (said + 1) % lines.Length; return lines[said]; }
            if (!Talk.TryGetValue(who, out var all)) return "...";
            var set = all[Mathf.Min(all.Length - 1, Chapter.I != null && Chapter.I.Now >= Chapter.Stage.Wished ? 1 : 0)];
            if (After(who) is string[] now) set = now;
            said = (said + 1) % set.Length;
            return set[said];
        }

        void Say(params string[] lines)
        {
            queue.Clear();
            foreach (var l in lines) queue.Enqueue(l);
            speaking = this; Speaker = who;
            Next();
        }

        static void Next()
        {
            Line = queue.Dequeue();
            lineLeft = Mathf.Max(2f + Line.Length * 0.05f, Speech.Length(Speaker, Line) + 0.6f);
            Speech.Say(Speaker, Line, lineLeft - 0.2f, speaking != null ? speaking.transform : null, null, queue);
        }
    }
}
