using System;
using System.Collections.Generic;

namespace DungeonSkills.Items
{
    /// <summary>Independent drop chances: each entry rolls on its own.</summary>
    [Serializable]
    public class LootTable
    {
        [Serializable]
        public struct Entry
        {
            public string ItemId;
            public float Chance;
            public int Min, Max;
        }

        public List<Entry> Entries = new List<Entry>();
        public int CoinsMin, CoinsMax;

        public LootTable Item(string itemId, float chance, int min = 1, int max = 1)
        {
            Entries.Add(new Entry { ItemId = itemId, Chance = chance, Min = min, Max = max });
            return this;
        }

        public LootTable Coins(int min, int max)
        {
            CoinsMin = min;
            CoinsMax = max;
            return this;
        }

        public List<ItemStack> Roll(Random rng, out int coins)
        {
            var result = new List<ItemStack>();
            foreach (var e in Entries)
            {
                if (rng.NextDouble() > e.Chance) continue;
                var item = ItemDatabase.Get(e.ItemId);
                if (item == null) continue;
                int count = rng.Next(e.Min, Math.Max(e.Min, e.Max) + 1);
                if (count > 0) result.Add(new ItemStack(item, count));
            }
            coins = CoinsMax > 0 ? rng.Next(CoinsMin, CoinsMax + 1) : 0;
            return result;
        }
    }
}
