using System;
using System.Collections.Generic;

namespace LanternCove
{
    /// One thing in the bag: a fish or a find, where it lies and how it is turned.
    public class BagItem
    {
        public FishSpecies fish;
        public long coins;
        public bool golden;
        public int x, y, rot;
        public bool[,] Cells => BagShapes.Of(fish, rot);
        public int W => Cells.GetLength(0);
        public int H => Cells.GetLength(1);
    }

    /// The fishing bag, a grid. A new catch goes into the first place that fits; with none, into the
    /// boat's fish box; with no room there either it is laid beside the bag (`side`, two places) and the
    /// packing screen (HudView.Pack) opens. Only when those are taken too it stays in `Hand`. Nothing caught is ever dropped without the player letting go of it.
    public class Inventory
    {
        public readonly List<BagItem> items = new List<BagItem>();
        public bool[,] Space { get; private set; } = BagShapes.Parse("X");
        public int W => Space.GetLength(0);
        public int H => Space.GetLength(1);

        /// What the player is holding right now, or null.
        public BagItem Hand { get; private set; }
        /// It is a new catch that has never been in the bag.
        public bool HandIsNew { get; private set; }
        /// Catches behind the one in the hand, still looking for a place.
        public readonly List<BagItem> waiting = new List<BagItem>();
        /// The fish box on the boat, and how much it takes.
        public readonly List<BagItem> box = new List<BagItem>();
        public int BoxSize;
        /// Laid beside the bag: room to put things down while you pack. They stay there until you move them.
        public readonly List<BagItem> side = new List<BagItem>();
        public const int SideSize = 2;
        /// Something new was just laid there: the packing screen should open.
        public bool AskSide;
        public enum Went { Bag, Box, Side, Hand }
        int homeX, homeY, homeRot;
        bool hasHome;

        public event Action Changed;

        // ------------------------------------------------------------------ space

        /// A bigger bag. Things stay where they lie when they can; anything with no room comes back.
        public List<BagItem> SetSpace(string rows)
        {
            Space = BagShapes.Parse(rows);
            var old = new List<BagItem>(items);
            items.Clear();
            var loose = new List<BagItem>();
            foreach (var i in old) if (Test(i, i.x, i.y, out var hit) && hit == null) items.Add(i); else loose.Add(i);
            loose.RemoveAll(AutoPlace);
            Changed?.Invoke();
            return loose;
        }

        public int Size => BagShapes.Count(Space);
        public int Used { get { int n = 0; foreach (var i in items) n += BagShapes.Count(i.Cells); return n; } }
        public int Free => Size - Used;
        public bool IsFull => Free == 0;

        public BagItem At(int x, int y)
        {
            foreach (var i in items)
            {
                int dx = x - i.x, dy = y - i.y;
                if (dx >= 0 && dy >= 0 && dx < i.W && dy < i.H && i.Cells[dx, dy]) return i;
            }
            return null;
        }

        /// True when the item could lie here: every cell inside the bag, on free cells or on one
        /// single other item (`hit`), which would then be swapped into the hand.
        public bool Test(BagItem it, int x, int y, out BagItem hit)
        {
            hit = null;
            var c = it.Cells;
            for (int i = 0; i < it.W; i++)
                for (int j = 0; j < it.H; j++)
                {
                    if (!c[i, j]) continue;
                    int px = x + i, py = y + j;
                    if (px < 0 || py < 0 || px >= W || py >= H || !Space[px, py]) return false;
                    var o = At(px, py);
                    if (o == null || o == it) continue;
                    if (hit != null && hit != o) return false;
                    hit = o;
                }
            return true;
        }

        // ------------------------------------------------------------------ hands

        /// A new catch. Says where it went.
        public Went Take(BagItem it)
        {
            if (AutoPlace(it)) return Went.Bag;
            if (box.Count < BoxSize && !it.fish.find) { box.Add(it); Changed?.Invoke(); return Went.Box; }
            if (side.Count < SideSize) { side.Add(it); AskSide = true; Changed?.Invoke(); return Went.Side; }
            if (Hand != null) waiting.Add(it); else { Hand = it; HandIsNew = true; hasHome = false; }
            Changed?.Invoke();
            return Went.Hand;
        }

        /// The hand is empty: the next catch without a place comes up.
        void NextHand()
        {
            while (Hand == null && waiting.Count > 0)
            {
                var it = waiting[0]; waiting.RemoveAt(0);
                if (AutoPlace(it)) continue;
                if (side.Count < SideSize) { side.Add(it); continue; }
                Hand = it; HandIsNew = true; hasHome = false;
            }
        }

        /// Moves fish from the bag to the fish box, the biggest first. Returns how many.
        public int FillBox()
        {
            var fish = items.FindAll(i => !i.fish.find);
            fish.Sort((a, b) => BagShapes.Count(b.Cells).CompareTo(BagShapes.Count(a.Cells)));
            int n = 0;
            foreach (var i in fish) { if (box.Count >= BoxSize) break; items.Remove(i); box.Add(i); n++; }
            if (n > 0) Changed?.Invoke();
            return n;
        }

        /// Puts down what is in the hand. An item lying there is picked up instead.
        public bool Place(int x, int y)
        {
            if (Hand == null || !Test(Hand, x, y, out var hit)) return false;
            var it = Hand;
            it.x = x; it.y = y;
            Hand = null; HandIsNew = false; hasHome = false;
            if (hit != null) { items.Remove(hit); Hand = hit; }
            items.Add(it);
            NextHand();
            Changed?.Invoke();
            return true;
        }

        public bool PickAt(int x, int y)
        {
            if (Hand != null) return false;
            var it = At(x, y);
            if (it == null) return false;
            items.Remove(it);
            Hand = it; HandIsNew = false;
            hasHome = true; homeX = it.x; homeY = it.y; homeRot = it.rot;
            Changed?.Invoke();
            return true;
        }

        public void Turn(int quarter) { if (Hand != null) { Hand.rot = (Hand.rot + quarter) & 3; Changed?.Invoke(); } }

        /// A place beside the bag: puts the hand down there (swapping with what lies there), or picks up.
        public bool UseSide(int slot)
        {
            var there = slot < side.Count ? side[slot] : null;
            if (Hand == null && there == null) return false;
            if (Hand != null) { if (there != null) side[slot] = Hand; else side.Add(Hand); }
            else side.RemoveAt(slot);
            Hand = there; HandIsNew = false; hasHome = false;
            NextHand();
            Changed?.Invoke();
            return true;
        }

        /// Back where it was picked up, or else beside the bag. False when there is no room there either.
        public bool PutBack()
        {
            if (Hand == null) return true;
            if (hasHome)
            {
                int was = Hand.rot;
                Hand.rot = homeRot;
                if (Test(Hand, homeX, homeY, out var hit) && hit == null) return Place(homeX, homeY);
                Hand.rot = was;
            }
            if (side.Count >= SideSize) return false;
            side.Add(Hand);
            Hand = null; HandIsNew = false; hasHome = false;
            NextHand();
            Changed?.Invoke();
            return Hand == null;
        }

        /// Lets go of what is in the hand and returns it.
        public BagItem LetGo()
        {
            var it = Hand;
            Hand = null; HandIsNew = false; hasHome = false;
            NextHand();
            if (it != null) Changed?.Invoke();
            return it;
        }

        /// The first free place that fits, trying every turn. Only for saves, tests and bag changes.
        public bool AutoPlace(BagItem it)
        {
            int was = it.rot;
            for (int r = 0; r < 4; r++)
            {
                it.rot = (was + r) & 3;
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                        if (Test(it, x, y, out var hit) && hit == null) { it.x = x; it.y = y; items.Add(it); Changed?.Invoke(); return true; }
            }
            it.rot = was;
            return false;
        }

        public void Load(List<BagItem> list, List<BagItem> hands, List<BagItem> noRoom, List<BagItem> beside = null)
        {
            side.Clear(); AskSide = false;
            if (beside != null) foreach (var i in beside) if (side.Count < SideSize) side.Add(i); else hands.Add(i);
            items.Clear(); waiting.Clear(); Hand = null; HandIsNew = false; hasHome = false;
            foreach (var i in list) if (Test(i, i.x, i.y, out var hit) && hit == null) items.Add(i); else if (!AutoPlace(i)) noRoom.Add(i);
            waiting.AddRange(hands); NextHand();
            Changed?.Invoke();
        }

        // ------------------------------------------------------------------ contents

        /// Fish in the bag (finds don't count).
        public int TotalCount { get { int n = side.Count; foreach (var i in items) if (!i.fish.find) n++; return n; } }
        public int FindCount { get { int n = 0; foreach (var i in items) if (i.fish.find) n++; return n; } }
        public int Count(FishSpecies f) { int n = 0; foreach (var i in items) if (i.fish == f) n++; foreach (var i in box) if (i.fish == f) n++; foreach (var i in side) if (i.fish == f) n++; return n; }

        /// Takes one of a species out of the bag or the fish box, the plainest one first. False if there is none.
        public bool TakeOne(FishSpecies f)
        {
            BagItem pick = null;
            foreach (var i in items) if (i.fish == f && (pick == null || i.coins < pick.coins)) pick = i;
            foreach (var i in box) if (i.fish == f && (pick == null || i.coins < pick.coins)) pick = i;
            foreach (var i in side) if (i.fish == f && (pick == null || i.coins < pick.coins)) pick = i;
            if (pick == null) return false;
            if (!items.Remove(pick) && !box.Remove(pick)) side.Remove(pick);
            NextHand();
            Changed?.Invoke();
            return true;
        }

        /// What selling now would bring. Fish the lantern asks for stay in the bag.
        public long Sellable(out int fish, out int kept) => Sale(null, out fish, out kept);

        public long Sell(out int fish, out int kept)
        {
            var go = new List<BagItem>();
            long coins = Sale(go, out fish, out kept);
            foreach (var i in go) if (!items.Remove(i) && !box.Remove(i)) side.Remove(i);
            if (go.Count > 0) side.RemoveAll(AutoPlace);      // what is left beside it fits in again
            NextHand();
            if (go.Count > 0) Changed?.Invoke();
            return coins;
        }

        long Sale(List<BagItem> go, out int fish, out int kept)
        {
            long coins = 0; fish = kept = 0;
            var left = new Dictionary<FishSpecies, int>();
            var order = new List<BagItem>(items);
            order.AddRange(box);
            order.AddRange(side);
            order.Sort((a, b) => a.coins.CompareTo(b.coins));   // the lantern gets the plain ones
            foreach (var i in order)
            {
                if (i.fish.find) continue;
                if (!left.TryGetValue(i.fish, out int n)) n = Wanted(i.fish);
                if (n > 0) { left[i.fish] = n - 1; kept++; continue; }
                left[i.fish] = 0;
                coins += i.coins; fish++; go?.Add(i);
            }
            return coins;
        }

        /// How many of this fish somebody is waiting for: a lantern, or a neighbour.
        public static int Wanted(FishSpecies f) => Villager.Missing(f);

        /// Takes every find out of the bag (they go to the chest).
        public List<FishSpecies> TakeFinds()
        {
            var l = new List<FishSpecies>();
            foreach (var i in items) if (i.fish.find) l.Add(i.fish);
            if (l.Count > 0) { items.RemoveAll(i => i.fish.find); NextHand(); Changed?.Invoke(); }
            return l;
        }
    }
}
