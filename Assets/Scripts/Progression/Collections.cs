using System;
using System.Collections.Generic;
using DungeonSkills.Enemies;
using DungeonSkills.Items;

namespace DungeonSkills.Progression
{
    /// <summary>
    /// SkyBlock-style collections: every material you pick up counts towards its collection.
    /// Each of the 5 tiers gives a permanent stat bonus and coins, and Rare+ Forge recipes
    /// need a collection tier of their main material before they can be forged.
    /// </summary>
    public static class Collections
    {
        public const int Tiers = 5;

        static readonly int[][] Thresholds =
        {
            new[] { 50, 250, 1000, 5000, 20000 },   // Common
            new[] { 25, 120, 500, 2500, 10000 },    // Uncommon
            new[] { 10, 50, 200, 1000, 4000 },      // Rare
            new[] { 3, 15, 60, 250, 1000 },         // Epic
            new[] { 1, 5, 20, 80, 300 },            // Legendary
        };

        /// <summary>Stat bonus per tier for each material (anything not listed gives Health).</summary>
        static readonly Dictionary<string, (StatType stat, float perTier)> Rewards = new Dictionary<string, (StatType, float)>
        {
            { "copper_ore", (StatType.MiningSpeed, 2f) },
            { "iron_ore", (StatType.Defense, 2f) },
            { "gold_nugget", (StatType.MagicFind, 0.6f) },
            { "crystal_shard", (StatType.CritDamage, 2f) },
            { "prismatic_shard", (StatType.CritChance, 0.4f) },
            { "slime_gel", (StatType.Health, 4f) },
            { "slime_core", (StatType.Health, 6f) },
            { "bat_wing", (StatType.Speed, 1f) },
            { "glowcap_spore", (StatType.MagicFind, 0.4f) },
            { "golem_fragment", (StatType.Defense, 3f) },
            { "beetle_carapace", (StatType.Defense, 2f) },
            { "void_essence", (StatType.Strength, 2f) },
            { "abyssal_core", (StatType.CritDamage, 4f) },
            { "gemheart", (StatType.Strength, 3f) },
            { "cinder_shard", (StatType.Strength, 1.5f) },
            { "infernal_ember", (StatType.CritDamage, 3f) },
            { "hellstone", (StatType.Strength, 4f) },
            { "frost_shard", (StatType.Defense, 2f) },
            { "wolf_pelt", (StatType.Speed, 1f) },
            { "glacite_ore", (StatType.MiningFortune, 3f) },
            { "aurora_crystal", (StatType.MagicFind, 1f) },
            { "permafrost_core", (StatType.Health, 10f) },
            { "frozen_heart", (StatType.Strength, 4f) },
            { "apex_core", (StatType.Strength, 8f) },
        };

        public static IEnumerable<ItemDefinition> Materials
        {
            get
            {
                foreach (var item in ItemDatabase.All)
                    if (item.Category == ItemCategory.Material) yield return item;
            }
        }

        public static int Threshold(ItemDefinition item, int tier) => Thresholds[Math.Min(4, (int)item.Rarity)][tier - 1];

        public static int Tier(ItemDefinition item, int collected)
        {
            int t = 0;
            while (t < Tiers && collected >= Threshold(item, t + 1)) t++;
            return t;
        }

        public static (StatType stat, float perTier) Reward(ItemDefinition item) =>
            Rewards.TryGetValue(item.Id, out var r) ? r : (StatType.Health, 3f);

        public static int CoinReward(ItemDefinition item, int tier) => 20 * tier * tier * (1 + (int)item.Rarity);

        /// <summary>Total stat bonus from every collection tier the player has reached.</summary>
        public static StatBlock TotalStats(PlayerProfile p)
        {
            var s = new StatBlock();
            foreach (var kv in p.Collected)
            {
                var item = ItemDatabase.Get(kv.Key);
                if (item == null || item.Category != ItemCategory.Material) continue;
                int tier = Tier(item, kv.Value);
                if (tier == 0) continue;
                var (stat, per) = Reward(item);
                s.Set(stat, s.Get(stat) + per * tier);
            }
            return s;
        }

        /// <summary>The collection tier a recipe needs: Rare 1, Epic and Legendary 2 (of its first material).</summary>
        public static int RequiredTier(Recipe r)
        {
            var result = r.Result;
            if (result == null || r.Materials.Length == 0) return 0;
            if (result.Rarity >= Rarity.Epic) return 2;
            if (result.Rarity >= Rarity.Rare) return 1;
            return 0;
        }

        public static bool RecipeUnlocked(Recipe r, PlayerProfile p, out string reason)
        {
            reason = null;
            int need = RequiredTier(r);
            if (need == 0) return true;
            var mat = r.Materials[0].Item;
            if (mat == null) return true;
            int have = Tier(mat, p.CollectedCount(mat.Id));
            if (have >= need) return true;
            reason = $"Needs {mat.DisplayName} collection {Roman(need)} ({p.CollectedCount(mat.Id)}/{Threshold(mat, need)})";
            return false;
        }

        public static string Roman(int n)
        {
            switch (n)
            {
                case 1: return "I";
                case 2: return "II";
                case 3: return "III";
                case 4: return "IV";
                case 5: return "V";
                default: return "0";
            }
        }
    }

    /// <summary>
    /// Bestiary: kill counts per enemy. Each tier gives +1 Strength and +3 Health, and reaching
    /// tier I reveals that enemy's drop table with exact chances.
    /// </summary>
    public static class Bestiary
    {
        public const int Tiers = 5;
        static readonly int[] Normal = { 10, 50, 200, 1000, 5000 };
        static readonly int[] Elite = { 1, 5, 20, 60, 150 };

        public static readonly EnemyDefinition[] All =
        {
            EnemyLibrary.Slime, EnemyLibrary.CaveBat, EnemyLibrary.Glowcap, EnemyLibrary.CrystalBeetle, EnemyLibrary.StoneGolem, EnemyLibrary.GemheartGolem,
            EnemyLibrary.FrostSlime, EnemyLibrary.IceBat, EnemyLibrary.SnowWolf, EnemyLibrary.FrostSprite, EnemyLibrary.IceGolem, EnemyLibrary.GlacierTitan
        };

        public static int Threshold(EnemyDefinition e, int tier) => (e.IsBoss ? Elite : Normal)[tier - 1];

        public static int Tier(EnemyDefinition e, int kills)
        {
            int t = 0;
            while (t < Tiers && kills >= Threshold(e, t + 1)) t++;
            return t;
        }

        public static StatBlock TotalStats(PlayerProfile p)
        {
            int tiers = 0;
            foreach (var e in All) tiers += Tier(e, p.KillCount(e.Id));
            return new StatBlock { Strength = tiers, Health = tiers * 3 };
        }
    }
}
