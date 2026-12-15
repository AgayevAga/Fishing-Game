using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace LanternCove
{
    public enum Ending { None = 0, Fog = 1, Well = 2, Dark = 3 }

    /// Island one's finale. After Barnaby's level-10 talk, the Long Night falls at the next dusk
    /// (or straight away if you tell him you're ready). The fog comes in, the bell tolls, fishing
    /// stops, and at his stall you choose: take Pip's boat, carry your lantern up to the Well, or
    /// stay in with your lantern dark. Each choice plays a short sequence and ends the chapter.
    /// Afterwards the island goes on, a year later, and Barnaby remembers what you did.
    public class LongNight : MonoBehaviour
    {
        public static LongNight I { get; private set; }

        public enum Phase { Waiting, Pending, Night, Choosing, Playing, Card, Done }
        public Phase State { get; private set; } = Phase.Waiting;
        public Ending Chosen { get; private set; }
        public bool EpilogueHeard { get; set; }

        // Read by the HUD.
        public float Fade { get; private set; }
        public string Subtitle { get; private set; } = "";
        public float SubtitleAge { get; private set; }
        public int Choice { get; private set; }
        public string Objective =>
            State == Phase.Pending ? "The Long Night falls at dusk.  Talk to Barnaby when you're ready."
            : State == Phase.Night ? "The Long Night.  Go to Barnaby's stall." : "";

        public static readonly string[] ChoiceTitles = { "Take Pip's boat", "Carry your lantern up", "Stay in. Keep it dark." };
        public static readonly string[] ChoiceBodies =
        {
            "North cove. Row into the fog and don't look back, like Barnaby said.",
            "Walk up to the Well the way the others did. Someone has to.",
            "Sit in the dark until dawn. She comes for the ones who go out.",
        };

        public bool Blocking => State == Phase.Night || State == Phase.Choosing || State == Phase.Playing || State == Phase.Card;

        float choiceCooldown;
        GameObject boat;
        readonly List<GameObject> spawned = new List<GameObject>();

        void Awake() { I = this; }
        void OnDestroy() { if (I == this) I = null; }

        public void LoadState(int ending, bool epilogueHeard)
        {
            Chosen = (Ending)Mathf.Clamp(ending, 0, 3);
            EpilogueHeard = epilogueHeard;
            State = Chosen != Ending.None ? Phase.Done : Phase.Waiting;
        }

        void Update()
        {
            var clock = WorldClock.I;
            int level = Progression.I != null ? Progression.I.Level : 1;
            int heard = Story.I != null ? Story.I.HeardTalk : 0;

            if (State == Phase.Waiting && level >= Progression.MaxLevel && heard >= Progression.MaxLevel)
                State = Phase.Pending;
            if (State == Phase.Pending && clock != null && (clock.Band == TimeBand.Dusk || clock.Band == TimeBand.Night)
                && GameLoop.I != null && GameLoop.I.State == RunState.Running)
                BeginNight();

            if (State == Phase.Choosing)
            {
                choiceCooldown -= Time.unscaledDeltaTime;
                var nav = Act.Nav;
                if (nav.y != 0) { Choice = (Choice - nav.y + 3) % 3; AudioHub.Play(AudioHub.Tick, 0.5f, 1.2f); }
                var k = UnityEngine.InputSystem.Keyboard.current;
                if (k != null)
                {
                    if (k.digit1Key.wasPressedThisFrame) Choice = 0;
                    if (k.digit2Key.wasPressedThisFrame) Choice = 1;
                    if (k.digit3Key.wasPressedThisFrame) Choice = 2;
                }
                if (choiceCooldown <= 0f && (Act.Confirm || Act.Down)) StartCoroutine(PlayEnding((Ending)(Choice + 1)));
                else if (Act.Cancel || Act.Pause) { State = Phase.Night; GameLoop.I?.SetCutscene(false); }
            }
            var fc = FishingController.I;
            if (fc != null && fc.rodPivot != null)
            {
                bool hide = State == Phase.Playing || State == Phase.Card;
                if (fc.rodPivot.gameObject.activeSelf == hide) fc.rodPivot.gameObject.SetActive(!hide);
                if (fc.bobber != null && hide) fc.bobber.gameObject.SetActive(false);
            }
            if (Soundscape.I != null)
                Soundscape.I.Dread = Mathf.MoveTowards(Soundscape.I.Dread, Blocking ? 1f : 0f, Time.unscaledDeltaTime * 0.25f);
        }

        // ---------------------------------------------------------------- stall hooks

        /// Lines Barnaby says when you walk up, or null for his normal talk.
        public string[] StallLines()
        {
            switch (State)
            {
                case Phase.Pending:
                    return new[] { "Not long now. The sea's gone flat. It always goes flat.", "If you're ready, say so. I'd rather not wait for it alone." };
                case Phase.Night:
                    return new[] { "You came. Of course you came. Everyone comes to the stall.", "So. What will it be?" };
                case Phase.Done when !EpilogueHeard:
                    EpilogueHeard = true;
                    SaveGame.Save();
                    return EpilogueLines(Chosen);
            }
            return null;
        }

        /// E at the stall. Returns true when the Long Night used the key (so nothing is sold).
        public bool StallInteract(int bagCount)
        {
            if (State == Phase.Pending && bagCount == 0)
            {
                StartCoroutine(Timelapse());
                return true;
            }
            if (State == Phase.Night)
            {
                State = Phase.Choosing;
                Choice = 0;
                choiceCooldown = 0.4f;
                GameLoop.I?.SetCutscene(true);
                AudioHub.Play(AudioHub.Toll, 0.5f, 1f);
                return true;
            }
            return false;
        }

        IEnumerator Timelapse()
        {
            var clock = WorldClock.I;
            Merchant.I?.Speak("Then we won't wait.", "Watch the sun go. Look at it properly. I'll be right here.");
            if (clock == null) { BeginNight(); yield break; }
            float old = clock.speed;
            clock.speed = 120f;
            while (clock.Band != TimeBand.Dusk && clock.Band != TimeBand.Night) yield return null;
            clock.speed = old;
        }

        void BeginNight()
        {
            if (State != Phase.Pending) return;
            State = Phase.Night;
            var clock = WorldClock.I;
            if (clock != null) { clock.SetHour(21.5f); clock.speed = 0f; }
            Weather.I?.Set(WeatherKind.Fog, true);
            StartCoroutine(Tolls(3));
            Merchant.I?.Speak("There it is. The bell.", "Come to the stall when you've decided. I won't make you. I want you to know that.");
        }

        IEnumerator Tolls(int n)
        {
            for (int i = 0; i < n; i++)
            {
                AudioHub.Play(AudioHub.Toll, 0.9f, 1f);
                PlayerController.Shake(0.1f);
                yield return new WaitForSeconds(4.5f);
            }
        }

        // ---------------------------------------------------------------- endings

        struct Beat
        {
            public Vector3 eye, look;
            public string[] lines;
            public System.Action setup;
        }

        IEnumerator PlayEnding(Ending e)
        {
            State = Phase.Playing;
            Chosen = e;
            GameLoop.I?.SetCutscene(true);
            yield return FadeTo(1f, 1.4f);
            var beats = BeatsFor(e);
            var pc = PlayerController.I;
            foreach (var b in beats)
            {
                b.setup?.Invoke();
                if (pc != null)
                {
                    pc.Flying = true;
                    pc.Warp(b.eye, 0f, 0f);
                    pc.LookAtPoint(b.look);
                }
                yield return FadeTo(0f, 1.6f);
                foreach (var line in b.lines)
                {
                    Subtitle = line;
                    SubtitleAge = 0f;
                    float hold = 2.8f + line.Length * 0.045f;
                    for (float t = 0f; t < hold; t += Time.deltaTime) { SubtitleAge = t; yield return null; }
                }
                Subtitle = "";
                yield return FadeTo(1f, 1.4f);
            }
            // Chapter card over black.
            State = Phase.Card;
            AudioHub.Play(AudioHub.Toll, 0.7f, 0.8f);
            float wait = 0f;
            while (wait < 1.5f || !(Act.Confirm || Act.Down)) { wait += Time.deltaTime; yield return null; }
            // A year passes. The island goes on.
            foreach (var g in spawned) if (g != null) Destroy(g);
            spawned.Clear();
            IslandMood.I?.Restore();
            var clock = WorldClock.I;
            if (clock != null) { clock.speed = 1f; clock.SetHour(7f); }
            Weather.I?.Set(WeatherKind.Clear, true);
            if (pc != null)
            {
                pc.Flying = false;
                pc.Warp(Island.SpawnPoint, 0f, 0f);
                if (Merchant.I != null) pc.LookAtPoint(Merchant.I.transform.position + Vector3.up * 1.2f);
            }
            State = Phase.Done;
            EpilogueHeard = false;
            GameLoop.I?.SetCutscene(false);
            SaveGame.Save();
            yield return FadeTo(0f, 2f);
        }

        IEnumerator FadeTo(float target, float seconds)
        {
            float from = Fade;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                Fade = Mathf.Lerp(from, target, Mathf.SmoothStep(0f, 1f, t / seconds));
                yield return null;
            }
            Fade = target;
        }

        public static string EndingName(Ending e) => e switch
        {
            Ending.Fog => "The Fog",
            Ending.Well => "The Well",
            Ending.Dark => "The Unlit Lantern",
            _ => "",
        };

        public static string EndingCard(Ending e) => e switch
        {
            Ending.Fog => "You got away. Somebody still had to walk up the mountain.",
            Ending.Well => "You kept the pact. The sea will be full all year.",
            Ending.Dark => "You kept your light out. So she came for the lights that were on.",
            _ => "",
        };

        static string[] EpilogueLines(Ending e) => e switch
        {
            Ending.Fog => new[]
            {
                "...You're back. The fog brought you back. It brings everyone back.",
                "It's been a year, friend. Do you know who walked up, the night you left?",
                "Doesn't matter. Someone. Someone always does.",
                "Sell me your fish. The sea's been very generous this year. Very.",
            },
            Ending.Well => new[]
            {
                "Good morning! A new fisher! Welcome to Lantern Cove!",
                "...No. No, I know you. I watched you walk in. I held the lantern.",
                "You're wet. Why are you still wet? It's been a year.",
                "Bring me your fish. Please. Just... keep bringing me fish.",
            },
            Ending.Dark => new[]
            {
                "The Bells' house is empty. All of them. Mother, father, the twins.",
                "Their lanterns were lit. Yours wasn't. She went where the light was.",
                "I don't blame you. I want you to know that. I'm saying it so I'll believe it.",
                "One year to the next Long Night. Fish well, friend. Fish very well.",
            },
            _ => null,
        };

        Beat[] BeatsFor(Ending e)
        {
            var village = new Vector3(Island.Village.x, PropKit.GroundY(Island.Village.x, Island.Village.y), Island.Village.y);
            var mountain = new Vector3(Island.Mountain.x, Island.LakeLevel, Island.Mountain.y);
            switch (e)
            {
                case Ending.Fog:
                {
                    Vector3 cove = NorthShore(out Vector3 seaDir);
                    Vector3 side = Vector3.Cross(Vector3.up, seaDir).normalized;
                    Vector3 boatAt = new Vector3(cove.x, 0f, cove.z) + seaDir * 2f;
                    Vector3 eye = boatAt - seaDir * 2.5f + side * 4f;
                    eye.y = Mathf.Max(PropKit.GroundY(eye.x, eye.z) + 1.4f, 1.6f);
                    return new[]
                    {
                        new Beat
                        {
                            setup = () => SpawnBoat(cove, seaDir),
                            eye = eye, look = boatAt + seaDir * 3f + Vector3.up * 0.3f,
                            lines = new[]
                            {
                                "Pip's boat is small. Your knees touch the oars.",
                                "You don't light the lantern. You don't look back at the mountain.",
                                "Behind you, up on the mountain, the bell rings once more and then stops.",
                            },
                        },
                        new Beat
                        {
                            eye = cove + seaDir * 38f - side * 1.5f + Vector3.up * 1.7f, look = cove + seaDir * 46f + side * 3f,
                            setup = () =>
                            {
                                if (boat != null) boat.transform.position = cove + seaDir * 42f;
                                var mine = boat;
                                SpawnBoat(cove + seaDir * 40f + side * 3.2f - seaDir * 2f, seaDir);   // the other boat, alongside
                                boat = mine;
                            },
                            lines = new[]
                            {
                                "The fog closes in. The lighthouse is ahead of you. It's always ahead of you.",
                                "Something small is rowing beside you, in a boat just like yours. It hums the night tune, slightly out of tune.",
                                "\"Papa said you'd come,\" says Pip. \"Keep rowing. She's under the next one too.\"",
                                "When you look again, the other boat is empty. Your lantern is lit. You never lit it.",
                            },
                        },
                    };
                }
                case Ending.Well:
                {
                    Vector3 c = new Vector3(Island.Mountain.x, Island.LakeLevel, Island.Mountain.y);
                    Vector3 shore = c + new Vector3(0f, 0f, -(Island.LakeRadius + 1.2f));
                    shore.y = PropKit.GroundY(shore.x, shore.z);
                    return new[]
                    {
                        new Beat
                        {
                            setup = () => SpawnVigil(c),
                            eye = shore + new Vector3(0f, 1.7f, -1.5f), look = c + new Vector3(0f, 1.5f, 6f),
                            lines = new[]
                            {
                                "They're all here, all the way round the water, each holding a lantern. Nobody looks at you.",
                                "Barnaby walked beside you all the way up. He didn't say anything. His hand is still on your shoulder.",
                            },
                        },
                        new Beat
                        {
                            eye = c + new Vector3(0f, 2.2f, -Island.LakeRadius * 0.55f), look = c + new Vector3(0f, -4f, 2f),
                            lines = new[]
                            {
                                "The Well is warm. Far down there are lights, dozens of them, like a town at night.",
                                "You step in. It doesn't hurt. That's the worst part.",
                                "A small, wet paw takes your hand. \"Hello,\" says Pip. \"Are you the new one? There's always a new one.\"",
                            },
                        },
                    };
                }
                default:
                {
                    return new[]
                    {
                        new Beat
                        {
                            setup = () => IslandMood.I?.SnuffAll(13f),
                            eye = village + new Vector3(-3f, 1.1f, -14f), look = village + new Vector3(0f, 2f, 10f),
                            lines = new[]
                            {
                                "You sit on the floor with your lantern in your lap. You don't light it.",
                                "Midnight. Something knocks, softly, from under the floorboards.",
                                "Water comes in under the door. It is warm, and it smells of the lake.",
                                "Through the window you can see every lantern in the village. One by one, they go out.",
                            },
                        },
                        new Beat
                        {
                            setup = () => { var c = WorldClock.I; if (c != null) c.SetHour(6.5f); },
                            eye = village + new Vector3(0f, 4f, -10f), look = village + new Vector3(0f, 1f, 12f),
                            lines = new[]
                            {
                                "Morning. Every door in Lantern Cove is open.",
                                "Barnaby is at his stall, setting out two plates, the way he does every morning.",
                                "The nets are full. The sea has never been so full.",
                            },
                        },
                    };
                }
            }
        }

        /// The first beach north of the mountain, and the direction out to sea from it.
        static Vector3 NorthShore(out Vector3 seaDir)
        {
            seaDir = Vector3.forward;
            Vector2 p = Island.Mountain;
            for (float z = Island.Mountain.y + 40f; z < 260f; z += 1.5f)
            {
                var q = new Vector2(Island.Mountain.x - 20f, z);
                if (Island.WaterAt(q.x, q.y, out _) == WaterZone.OpenSea) { p = q - Vector2.up * 4f; break; }
            }
            return new Vector3(p.x, PropKit.GroundY(p.x, p.y), p.y);
        }

        void SpawnBoat(Vector3 at, Vector3 seaDir)
        {
            boat = new GameObject("PipsBoat");
            boat.transform.position = new Vector3(at.x, 0f, at.z) + seaDir * 2f;
            boat.transform.rotation = Quaternion.LookRotation(seaDir);
            var t = boat.transform;
            PropKit.Part(t, PrimitiveType.Sphere, new Vector3(0f, 0.12f, 0f), new Vector3(1.1f, 0.45f, 2.4f), Vector3.zero, Palette.Dock);
            for (int sd = -1; sd <= 1; sd += 2)
                PropKit.Part(t, PrimitiveType.Cube, new Vector3(sd * 0.5f, 0.34f, 0f), new Vector3(0.1f, 0.16f, 1.9f), new Vector3(0f, sd * -4f, 0f), Palette.DockDark);
            PropKit.Part(t, PrimitiveType.Cube, new Vector3(0f, 0.32f, -0.95f), new Vector3(0.9f, 0.14f, 0.1f), Vector3.zero, Palette.DockDark);
            for (int sd = -1; sd <= 1; sd += 2)
                PropKit.Part(t, PrimitiveType.Cylinder, new Vector3(sd * 0.85f, 0.35f, -0.1f), new Vector3(0.05f, 0.7f, 0.05f), new Vector3(0f, 0f, sd * 70f), Palette.Dock);
            PropKit.Part(t, PrimitiveType.Cube, new Vector3(0f, 0.32f, 0f), new Vector3(0.95f, 0.06f, 0.3f), Vector3.zero, Palette.DockDark);
            PropKit.Part(t, PrimitiveType.Cube, new Vector3(0f, 0.3f, 0.75f), new Vector3(0.12f, 0.04f, 0.5f), Vector3.zero, Palette.Roof, false);
            PropKit.HangingLantern(t, new Vector3(0f, 0.85f, 0.9f), 4f).intensity = 0f;
            spawned.Add(boat);
        }

        void SpawnVigil(Vector3 lake)
        {
            // The villagers' lanterns on poles, in a ring around the Well.
            var root = new GameObject("Vigil").transform;
            spawned.Add(root.gameObject);
            for (int i = 0; i < 18; i++)
            {
                float a = i / 18f * Mathf.PI * 2f;
                var pos = lake + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * (Island.LakeRadius + 2f);
                pos.y = PropKit.GroundY(pos.x, pos.z);
                PropKit.Part(root, PrimitiveType.Cylinder, pos + Vector3.up * 0.8f, new Vector3(0.07f, 0.8f, 0.07f), Vector3.zero, Palette.DockDark);
                var l = PropKit.HangingLantern(root, pos + new Vector3(0f, 1.85f, 0f), 5f);
                l.intensity = 1.8f;
            }
        }
    }
}
