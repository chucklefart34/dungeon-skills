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

        /// <summary>A new table with the entries of both (either may be null). Coins are not merged.</summary>
        public static LootTable Merge(LootTable a, LootTable b)
        {
            if (a == null) return b;
            if (b == null) return a;
            var t = new LootTable();
            t.Entries.AddRange(a.Entries);
            t.Entries.AddRange(b.Entries);
            return t;
        }

        public LootTable Coins(int min, int max)
        {
            CoinsMin = min;
            CoinsMax = max;
            return this;
        }

        public List<ItemStack> Roll(Random rng, out int coins) => Roll(rng, out coins, null, 0f);

        /// <param name="mods">Run-wide modifiers (difficulty, magic find). Null = none.</param>
        /// <param name="fortune">Chance of +1 to each stack (Mining fortune). Above 1 guarantees +1 and rolls again.</param>
        public List<ItemStack> Roll(Random rng, out int coins, LootModifiers mods, float fortune)
        {
            var result = new List<ItemStack>();
            float chanceMult = mods != null ? mods.ChanceMult : 1f;
            float rareMult = (mods != null ? mods.RareChanceMult : 1f) * (1f + LootModifiers.PlayerMagicFind / 100f);
            foreach (var e in Entries)
            {
                float chance = e.Chance;
                if (chance < 1f)
                {
                    chance *= chanceMult;
                    if (e.Chance < 0.2f) chance *= rareMult;
                    chance = Math.Min(chance, 1f);
                }
                if (rng.NextDouble() > chance) continue;
                var item = ItemDatabase.Get(e.ItemId);
                if (item == null) continue;
                int count = rng.Next(e.Min, Math.Max(e.Min, e.Max) + 1);
                float f = fortune;
                while (f > 0f && item.MaxStack > 1)
                {
                    if (rng.NextDouble() < f) count++;
                    f -= 1f;
                }
                if (count > 0) result.Add(new ItemStack(item, count) { WasRare = e.Chance <= 0.05f });
            }
            coins = CoinsMax > 0 ? rng.Next(CoinsMin, CoinsMax + 1) : 0;
            if (mods != null) coins = (int)Math.Round(coins * mods.CoinMult);
            return result;
        }
    }

    /// <summary>
    /// Loot rules for the current area (set by a dungeon run from its difficulty and the
    /// player's skills). Outside dungeons it's <see cref="None"/>.
    /// </summary>
    public class LootModifiers
    {
        public static readonly LootModifiers None = new LootModifiers();
        public static LootModifiers Current = None;

        /// <summary>The player's Magic Find stat (percent). Boosts every rare roll (base chance under 20%).</summary>
        public static float PlayerMagicFind;

        public float ChanceMult = 1f;
        /// <summary>Extra multiplier for rare entries (base chance under 20%).</summary>
        public float RareChanceMult = 1f;
        public float CoinMult = 1f;
        /// <summary>Exclusive drops added to every enemy kill.</summary>
        public LootTable EnemyExtras;
        /// <summary>Exclusive drops added to every chest.</summary>
        public LootTable ChestExtras;
    }
}
