using System;
using UnityEngine;

namespace LanternCove
{
    /// What the player is working towards, in plain words, always: the golden fish and the village's
    /// boat (Chapter.cs), then sail to Parrot Isle, build
    /// the icebreaker and reach Snowdrift Isle. After that the sea goes on (more islands will follow).
    /// The HUD shows Title, Foot and the rows on the pinned note, an arrow to Target, and a card
    /// whenever a new part begins.
    public class Goal : MonoBehaviour
    {
        public static Goal I { get; private set; }

        /// The last half whose card has been shown (saved).
        public int Shown { get; set; }
        float wait = 1.6f;

        void Awake() { I = this; }
        void OnDestroy() { if (I == this) I = null; }

        static Tackle G => Tackle.I;
        static Lanterns L => Lanterns.I;

        static Isle To => Isles.Next;
        /// The story of the island you are on comes before sailing on.
        static Chapter Tale => Chapter.I != null && Chapter.I.Now2 != Chapter.Quest.None ? Chapter.I : null;
        /// 1 the boat, then one part for every island still to reach, and last: the sea goes on.
        public int Part => G == null || !G.HasBoat ? 1 : To != null ? 1 + To.index : 1 + Isles.All.Length;
        public bool Over => Part > Isles.All.Length;
        bool HullTooSmall => Part > 1 && To != null && G.Tier(Tackle.Hull) < To.hull;

        public static BenchStep BoatPrice => Tackle.Tracks[Tackle.Hull].steps[1];
        /// The hull step the note asks for now, or null: the first boat, or what it takes to go on.
        public BenchStep Wanted => Part == 1 || Tale != null ? null : HullTooSmall ? G.Next(Tackle.Hull) : null;
        public bool CanBuyBoat => false;   // the first boat is a gift
        bool CanBuild => Wanted != null && G.Check(Tackle.Hull, false) == GearResult.Ok;
        /// A material the boat still needs, or null.
        public FishSpecies Lacking()
        {
            var w = G != null ? Wanted : null;
            if (w == null) return null;
            int at = UnityEngine.Random.Range(0, 4);
            for (int i = 0; i < 4; i++) { int k = (at + i) & 3; if (G.Shed[k] < w.finds[k]) return Finds.All[k]; }
            return null;
        }

        /// Where the boat is going, when you know. For the film as you cast off.
        public string Bound => Part > 1 && To != null && !HullTooSmall ? Chapter.NameOf(To) == "???" ? null : To.name : null;

        public string Count
        {
            get
            {
                if (Part > 1 && Tale != null) return Tale.QuestCount;
                if (Part == 1) return Chapter.I != null ? Chapter.I.Count : "";
                return "";
            }
        }

        public string Title => Part == 1 ? (Chapter.I != null ? Chapter.I.Title : "Goal: meet the village") : Tale != null ? Tale.QuestTitle : To == null ? "The sea goes on" : To.Boatless ? "Goal: have a look round" : HullTooSmall ? "Goal: build " + G.Next(Tackle.Hull).name.Replace("The ", "the ") : "Goal: sail to " + (Chapter.NameOf(To) == "???" ? "the next island" : To.name);

        public string Foot
        {
            get
            {
                var b = Boat.I; var here = Isles.Here;
                if (Part == 1) return Chapter.I != null ? Chapter.I.Foot : "";
                if (b != null && b.Wrecked && !here.Boatless) return $"Your boat is on the bottom. {here.keeper} can raise her.";
                if (Tale != null) return Tale.QuestFoot;
                if (Wanted != null)
                {
                    if (CanBuild) return $"<color=#B4442F>You have it all! See {here.keeper} at the dock.</color>";
                    return GameLoop.I != null && GameLoop.I.Coins >= Wanted.coins ? "Keep fishing: the rest comes up on the line." : $"Catch fish, sell them to {here.seller}.";
                }
                if (To == null) return here.id == "volt" ? "Something sweet is on the wind, from out past the far rock. On clear nights there's a coloured light out there, too. Your blue boat is at the harbour." : "More islands are out there. She'll find them.";
                if (To.Boatless) return $"Somebody on {here.name} might have something to show you.";
                if (b != null && b.Wrecked && !here.Boatless) return $"Your boat is on the bottom. {here.keeper} can raise her.";
                return "It's out there somewhere.";
            }
        }

        /// Where the arrow points, or false when there is nowhere in particular to be.
        public bool Target(out Vector3 at, out string label)
        {
            at = default; label = "";
            if (Part == 1) return Chapter.I != null && Chapter.I.Target(out at, out label);
            var b = Boat.I; var here = Isles.Here;
            if (Wanted != null || (b != null && !b.Aboard && b.Needs(here) == Boat.Service.Raise))
            {
                if (Wanted != null && !CanBuild) return false;
                return KeeperAt(here, out at, out label);
            }
            // people and places on the island you are on. Out at sea nothing points the way
            return Tale != null && (b == null || !b.Aboard) && Tale.QuestTarget(out at, out label);
        }

        static bool KeeperAt(Isle s, out Vector3 at, out string label)
        {
            var v = Villager.Named(s.keeper); at = default; label = s.keeper;
            if (v == null) return false;
            at = v.transform.position + Vector3.up * 2.3f; return true;
        }

        /// You set foot on an island. The first time it counts.
        public void Reach(Isle isle)
        {
            if (Isles.Been(isle)) return;
            Isles.Visited.Add(isle.id);
            L?.Catch(Lanterns.LitAt(isle));
            Portal.HappyTime();
        }

        void Update()
        {
            var loop = GameLoop.I; var pc = PlayerController.I;
            if (loop == null || loop.State != RunState.Running || pc == null) return;
            var here = Isles.Here;
            if (!Isles.Been(here) && (Boat.I == null || !Boat.I.Aboard) && Isles.Away(here, pc.transform.position.x, pc.transform.position.z) < here.radius + 4f) Reach(here);
            if (Part <= Shown) return;
            wait -= Time.deltaTime;
            if (wait > 0f) return;
            wait = 1f;
            Shown = Part;
            SaveGame.Save();
        }
    }
}
