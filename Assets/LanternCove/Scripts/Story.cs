using System;
using System.Collections.Generic;
using UnityEngine;

namespace LanternCove
{
    /// Story state: which notes the player has found, the reader page, bottles drifting in the
    /// water and the glowing note props in the world. The story is optional and never blocks play.
    public class Story : MonoBehaviour
    {
        public static Story I { get; private set; }

        public readonly List<string> Found = new List<string>();   // in the order found
        public int FoundCount => Found.Count;
        public int TotalCount => StoryData.Notes.Length;
        /// Highest level whose Barnaby talk has been heard.
        public int HeardTalk { get; set; }
        public int ReaderIndex { get; private set; }
        public StoryNote Reading => ReaderIndex >= 0 && ReaderIndex < Found.Count ? Get(Found[ReaderIndex]) : null;

        public event Action<StoryNote> NoteFound;

        readonly Dictionary<string, NoteProp> props = new Dictionary<string, NoteProp>();
        int castsSinceBottle;

        void Awake() { I = this; }
        void OnDestroy() { if (I == this) I = null; }

        void Start()
        {
            if (Progression.I != null) Progression.I.LeveledUp += _ => SpawnProps();
        }

        void Update()
        {
            var loop = GameLoop.I;
            if (loop == null || loop.State != RunState.Reading || Found.Count == 0) return;
            int dx = Act.Nav.x;
            if (dx != 0)
            {
                ReaderIndex = (ReaderIndex + dx + Found.Count) % Found.Count;
                AudioHub.Play(AudioHub.Tick, 0.4f, 1.2f);
            }
        }

        public static StoryNote Get(string id)
        {
            foreach (var n in StoryData.Notes) if (n.id == id) return n;
            return null;
        }

        public bool Has(string id) => Found.Contains(id);

        public void LoadState(IEnumerable<string> found, int heard)
        {
            Found.Clear();
            if (found != null) foreach (var f in found) if (Get(f) != null && !Found.Contains(f)) Found.Add(f);
            HeardTalk = heard;
        }

        /// Marks a note found (first time: XP, autosave) and opens it in the reader.
        public void Discover(StoryNote note, bool open)
        {
            if (note == null) return;
            if (!Found.Contains(note.id))
            {
                Found.Add(note.id);
                NoteFound?.Invoke(note);
                AudioHub.Play(AudioHub.Chime, 0.5f, 0.7f);
                SaveGame.Save();
            }
            if (open) Show(note.id);
        }

        public void Show(string id)
        {
            int i = Found.IndexOf(id);
            if (i < 0) return;
            ReaderIndex = i;
            GameLoop.I?.OpenReader();
        }

        public void ShowLatest()
        {
            if (Found.Count == 0) return;
            Show(Found[Found.Count - 1]);
        }

        /// Called when a line lands in water: maybe a bottle drifts by instead of a fish.
        /// The odds rise with every cast in that water (a pity timer), so a bottle never hides for long.
        public bool RollBottle(WaterZone zone, out StoryNote note)
        {
            note = null;
            int level = Progression.I != null ? Progression.I.Level : 1;
            foreach (var n in StoryData.Notes)
                if (n.kind == NoteKind.Bottle && n.zone == zone && n.level <= level && !Found.Contains(n.id)) { note = n; break; }
            if (note == null) return false;
            float chance = 0.08f + 0.06f * castsSinceBottle;
            castsSinceBottle++;
            if (UnityEngine.Random.value >= chance) { note = null; return false; }
            castsSinceBottle = 0;
            return true;
        }

        /// Hints for the level-up card: where new notes turned up at this level.
        public static List<string> HintsFor(int level)
        {
            var l = new List<string>();
            foreach (var n in StoryData.Notes)
            {
                if (n.level != level) continue;
                if (n.kind == NoteKind.Bottle) l.Add($"A bottle drifts somewhere in {Island.ZoneName(n.zone)}...");
                else l.Add($"Something new glints near {Island.PlaceAt(new Vector3(n.anchor.x, Island.Height(n.anchor.x, n.anchor.y), n.anchor.y), out _)}...");
            }
            return l;
        }

        // ---------------------------------------------------------------- world props

        /// The story is told by people and scenes, not by pages lying about (user, 2026-12-21). Hidden, not deleted.
        public const bool Pages = false;

        public void SpawnProps()
        {
            if (!Pages) return;
            int level = Progression.I != null ? Progression.I.Level : 1;
            foreach (var n in StoryData.Notes)
            {
                if (n.kind != NoteKind.World || n.level > level || props.ContainsKey(n.id)) continue;
                Vector2 anchor = n.anchor;
                // The stall notes belong right by Barnaby's stall, wherever the builder put it.
                var stall = Merchant.I != null ? Merchant.I.transform.parent : null;
                if (stall != null && n.id == "notice") { var w = stall.TransformPoint(new Vector3(3.4f, 0f, 1.2f)); anchor = new Vector2(w.x, w.z); }
                if (stall != null && n.id == "chart") { var w = stall.TransformPoint(new Vector3(-1.2f, 0f, -2.4f)); anchor = new Vector2(w.x, w.z); }
                if (!FindSpot(anchor, out var pos)) continue;
                var go = new GameObject("Note_" + n.id);
                go.transform.position = pos;
                var p = go.AddComponent<NoteProp>();
                p.note = n;
                props[n.id] = p;
            }
        }

        /// A dry, gentle, uncluttered spot near the anchor (spiral search).
        static bool FindSpot(Vector2 anchor, out Vector3 pos)
        {
            for (int i = 0; i < 160; i++)
            {
                float a = i * 2.4f, r = 0.6f * Mathf.Sqrt(i) * 2.2f;
                float x = anchor.x + Mathf.Cos(a) * r, z = anchor.y + Mathf.Sin(a) * r;
                if (Island.WaterAt(x, z, out _) != WaterZone.None) continue;
                float h = Island.Height(x, z);
                if (h < 0.4f || Island.SlopeNormalY(x, z) < 0.86f) continue;
                var p = new Vector3(x, h, z);
                if (Physics.CheckSphere(p + Vector3.up * 1.1f, 0.9f, ~0, QueryTriggerInteraction.Ignore)) continue;
                pos = p;
                return true;
            }
            pos = new Vector3(anchor.x, Island.Height(anchor.x, anchor.y), anchor.y);
            return true;
        }
    }
}
