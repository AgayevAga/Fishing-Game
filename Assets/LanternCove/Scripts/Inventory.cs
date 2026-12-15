using System;
using System.Collections.Generic;

namespace LanternCove
{
    /// The fishing bag: a few slots, each holding a stack of one species. Sizes are plain fields so
    /// upgrades (more slots, bigger stacks) can simply raise them later.
    public class Inventory
    {
        public class Slot
        {
            public FishSpecies fish;
            public int count;
            public int value;          // total coins the stack sells for (sizes included)
            public bool Empty => fish == null || count <= 0;
        }

        public int slotCount = 5;
        public int stackMax = 8;
        public readonly List<Slot> slots = new List<Slot>();

        public event Action Changed;
        public void NotifyChanged() => Changed?.Invoke();

        public Inventory()
        {
            Resize();
        }

        /// Call after raising slotCount (upgrades).
        public void Resize()
        {
            while (slots.Count < slotCount) slots.Add(new Slot());
        }

        public bool CanTake(FishSpecies f)
        {
            foreach (var s in slots) if (!s.Empty && s.fish == f && s.count < stackMax) return true;
            foreach (var s in slots) if (s.Empty) return true;
            return false;
        }

        /// True when nothing more can go in at all (every slot is a full stack).
        public bool IsFull
        {
            get
            {
                foreach (var s in slots) if (s.Empty || s.count < stackMax) return false;
                return true;
            }
        }

        public bool Add(FishSpecies f, int coins)
        {
            Slot target = null;
            foreach (var s in slots) if (!s.Empty && s.fish == f && s.count < stackMax) { target = s; break; }
            if (target == null) foreach (var s in slots) if (s.Empty) { target = s; target.fish = f; target.count = 0; target.value = 0; break; }
            if (target == null) return false;
            target.count++;
            target.value += coins;
            Changed?.Invoke();
            return true;
        }

        public int TotalCount { get { int n = 0; foreach (var s in slots) if (!s.Empty) n += s.count; return n; } }
        public int TotalValue { get { int n = 0; foreach (var s in slots) if (!s.Empty) n += s.value; return n; } }

        /// Takes one fish of a species out of the bag (for the trophy tank). False if there is none.
        public bool TakeOne(FishSpecies f)
        {
            foreach (var s in slots)
            {
                if (s.Empty || s.fish != f) continue;
                int each = s.count > 0 ? s.value / s.count : 0;
                s.count--;
                s.value -= each;
                if (s.count <= 0) { s.fish = null; s.count = 0; s.value = 0; }
                Changed?.Invoke();
                return true;
            }
            return false;
        }

        /// Empties the bag and returns what it was worth.
        public int SellAll()
        {
            int total = TotalValue;
            foreach (var s in slots) { s.fish = null; s.count = 0; s.value = 0; }
            Changed?.Invoke();
            return total;
        }
    }
}
