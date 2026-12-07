using System;
using System.Collections.Generic;

namespace DungeonSkills.Items
{
    /// <summary>A stack of one item type in a slot.</summary>
    [Serializable]
    public class ItemStack
    {
        public ItemDefinition Item;
        public int Count;

        public ItemStack(ItemDefinition item, int count)
        {
            Item = item;
            Count = count;
        }

        public int TotalValue => Item != null ? Item.SellValue * Count : 0;
    }

    /// <summary>
    /// A fixed number of slots holding item stacks. Plain C# (no Unity objects) so the same
    /// class serves the Run Bag, Secure Pouch and Stash, and is easy to save or sync.
    /// </summary>
    public class Inventory
    {
        readonly ItemStack[] _slots;

        public string Name { get; }
        public int Size => _slots.Length;
        public event Action Changed;

        public Inventory(string name, int size)
        {
            Name = name;
            _slots = new ItemStack[size];
        }

        public ItemStack this[int index] => _slots[index];

        public int UsedSlots
        {
            get
            {
                int n = 0;
                foreach (var s in _slots) if (s != null) n++;
                return n;
            }
        }

        public bool IsEmpty => UsedSlots == 0;

        public int TotalValue
        {
            get
            {
                int v = 0;
                foreach (var s in _slots) if (s != null) v += s.TotalValue;
                return v;
            }
        }

        /// <summary>How many of this item would fit right now.</summary>
        public int SpaceFor(ItemDefinition item)
        {
            int space = 0;
            foreach (var s in _slots)
            {
                if (s == null) space += item.MaxStack;
                else if (s.Item == item) space += item.MaxStack - s.Count;
            }
            return space;
        }

        /// <summary>Adds as many as fit (filling existing stacks first). Returns how many did NOT fit.</summary>
        public int Add(ItemDefinition item, int count)
        {
            if (item == null || count <= 0) return count;
            int remaining = count;
            for (int i = 0; i < _slots.Length && remaining > 0; i++)
            {
                var s = _slots[i];
                if (s == null || s.Item != item || s.Count >= item.MaxStack) continue;
                int add = Math.Min(remaining, item.MaxStack - s.Count);
                s.Count += add;
                remaining -= add;
            }
            for (int i = 0; i < _slots.Length && remaining > 0; i++)
            {
                if (_slots[i] != null) continue;
                int add = Math.Min(remaining, item.MaxStack);
                _slots[i] = new ItemStack(item, add);
                remaining -= add;
            }
            if (remaining != count) Changed?.Invoke();
            return remaining;
        }

        public ItemStack RemoveAt(int index)
        {
            var s = _slots[index];
            if (s == null) return null;
            _slots[index] = null;
            Changed?.Invoke();
            return s;
        }

        public void Clear()
        {
            Array.Clear(_slots, 0, _slots.Length);
            Changed?.Invoke();
        }

        /// <summary>Moves the stack in <paramref name="index"/> to <paramref name="target"/>. Anything that doesn't fit stays.</summary>
        public bool TransferTo(int index, Inventory target)
        {
            var s = _slots[index];
            if (s == null || target == null || target == this) return false;
            int left = target.Add(s.Item, s.Count);
            if (left == s.Count) return false;
            if (left == 0) _slots[index] = null;
            else s.Count = left;
            Changed?.Invoke();
            return true;
        }

        /// <summary>Moves everything that fits into <paramref name="target"/>. Returns how many stacks moved fully.</summary>
        public int TransferAllTo(Inventory target)
        {
            int moved = 0;
            for (int i = 0; i < _slots.Length; i++)
                if (_slots[i] != null && TransferTo(i, target) && _slots[i] == null) moved++;
            return moved;
        }

        /// <summary>Puts a stack directly into a slot (used when loading a save).</summary>
        public void Set(int index, ItemStack stack)
        {
            if (index < 0 || index >= _slots.Length) return;
            _slots[index] = stack;
            Changed?.Invoke();
        }

        public int Count(ItemDefinition item)
        {
            int n = 0;
            foreach (var s in _slots) if (s != null && s.Item == item) n += s.Count;
            return n;
        }

        /// <summary>Removes up to <paramref name="count"/> of an item. Returns how many were removed.</summary>
        public int Remove(ItemDefinition item, int count)
        {
            int removed = 0;
            for (int i = _slots.Length - 1; i >= 0 && removed < count; i--)
            {
                var s = _slots[i];
                if (s == null || s.Item != item) continue;
                int take = Math.Min(count - removed, s.Count);
                s.Count -= take;
                removed += take;
                if (s.Count <= 0) _slots[i] = null;
            }
            if (removed > 0) Changed?.Invoke();
            return removed;
        }

        /// <summary>Removes the given amount from one slot. Returns how many were removed.</summary>
        public int RemoveFromSlot(int index, int count)
        {
            var s = _slots[index];
            if (s == null) return 0;
            int take = Math.Min(count, s.Count);
            s.Count -= take;
            if (s.Count <= 0) _slots[index] = null;
            Changed?.Invoke();
            return take;
        }

        /// <summary>Removes everything and returns what was removed.</summary>
        public List<ItemStack> TakeAll()
        {
            var taken = new List<ItemStack>();
            for (int i = 0; i < _slots.Length; i++)
            {
                if (_slots[i] == null) continue;
                taken.Add(_slots[i]);
                _slots[i] = null;
            }
            if (taken.Count > 0) Changed?.Invoke();
            return taken;
        }

        /// <summary>Every stack loses half (rounded up; a single item is lost). Returns what was lost.</summary>
        public List<ItemStack> LoseHalf()
        {
            var lost = new List<ItemStack>();
            for (int i = 0; i < _slots.Length; i++)
            {
                var s = _slots[i];
                if (s == null) continue;
                int keep = s.Count / 2;
                lost.Add(new ItemStack(s.Item, s.Count - keep));
                if (keep == 0) _slots[i] = null;
                else s.Count = keep;
            }
            if (lost.Count > 0) Changed?.Invoke();
            return lost;
        }

        public List<ItemStack> Snapshot()
        {
            var list = new List<ItemStack>();
            foreach (var s in _slots) if (s != null) list.Add(new ItemStack(s.Item, s.Count));
            return list;
        }

        public IEnumerable<ItemStack> Stacks
        {
            get
            {
                foreach (var s in _slots) if (s != null) yield return s;
            }
        }
    }
}
