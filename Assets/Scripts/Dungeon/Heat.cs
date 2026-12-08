using System;
using System.Collections.Generic;
using System.Text;
using DungeonSkills.Items;
using DungeonSkills.Progression;

namespace DungeonSkills.Dungeon
{
    public enum CurseId
    {
        Swarming, Brutal, Thickskinned, Fragile, Weakened,
        Frenzied, Sluggish, Clumsy, NoRegen, EliteSurge, Volatile, Darkness, Bloodthirst
    }

    /// <summary>One random debuff added by Heat.</summary>
    public class HeatCurse
    {
        public CurseId Id;
        public string Name, Description;
        /// <summary>Stackable curses can be rolled more than once (each stack adds the effect again).</summary>
        public bool Stackable;

        public static readonly HeatCurse[] All =
        {
            new HeatCurse { Id = CurseId.Swarming, Name = "Swarming", Description = "+1 enemy in every room", Stackable = true },
            new HeatCurse { Id = CurseId.Brutal, Name = "Brutal", Description = "Enemies deal +20% damage", Stackable = true },
            new HeatCurse { Id = CurseId.Thickskinned, Name = "Thick-skinned", Description = "Enemies have +25% health", Stackable = true },
            new HeatCurse { Id = CurseId.Fragile, Name = "Fragile", Description = "You have -15% max health", Stackable = true },
            new HeatCurse { Id = CurseId.Weakened, Name = "Weakened", Description = "You deal -10% damage", Stackable = true },
            new HeatCurse { Id = CurseId.Frenzied, Name = "Frenzied", Description = "Enemies move and attack 25% faster" },
            new HeatCurse { Id = CurseId.Sluggish, Name = "Sluggish", Description = "You move 12% slower" },
            new HeatCurse { Id = CurseId.Clumsy, Name = "Clumsy", Description = "Dodge cooldown +60%" },
            new HeatCurse { Id = CurseId.NoRegen, Name = "Withering", Description = "No health regeneration" },
            new HeatCurse { Id = CurseId.EliteSurge, Name = "Elite Surge", Description = "+30% chance the elite appears" },
            new HeatCurse { Id = CurseId.Volatile, Name = "Volatile", Description = "Enemies explode shortly after dying" },
            new HeatCurse { Id = CurseId.Darkness, Name = "Darkness", Description = "Thick fog: you can't see far" },
            new HeatCurse { Id = CurseId.Bloodthirst, Name = "Bloodthirst", Description = "Enemies heal 25% when they hit you" },
        };

        public static HeatCurse Get(CurseId id) => All[(int)id];
    }

    /// <summary>
    /// Heat: an optional extra risk dial on top of difficulty (Hades-style). Every Heat level adds
    /// one random curse and raises loot, rare chance, coins and XP. Heat 1+ adds Cinder drops,
    /// Heat 5+ Infernal Embers and Heat 8+ Hellstone with the best gear in the game.
    /// </summary>
    public class HeatState
    {
        public const int MaxHeat = 10;
        public static HeatState Current;

        public int Level;
        public readonly List<CurseId> Curses = new List<CurseId>();

        int Stacks(CurseId id)
        {
            int n = 0;
            foreach (var c in Curses) if (c == id) n++;
            return n;
        }

        public bool Has(CurseId id) => Curses.Contains(id);

        // Debuffs.
        public int ExtraEnemies => Stacks(CurseId.Swarming);
        public float EnemyDamageMult => 1f + 0.2f * Stacks(CurseId.Brutal);
        public float EnemyHealthMult => 1f + 0.25f * Stacks(CurseId.Thickskinned);
        public float EnemySpeedMult => Has(CurseId.Frenzied) ? 1.25f : 1f;
        public float PlayerHealthMult => (float)Math.Pow(0.85, Stacks(CurseId.Fragile));
        public float PlayerDamageMult => (float)Math.Pow(0.9, Stacks(CurseId.Weakened));
        public float PlayerSpeedMult => Has(CurseId.Sluggish) ? 0.88f : 1f;
        public float DodgeCooldownMult => Has(CurseId.Clumsy) ? 1.6f : 1f;
        public bool NoRegen => Has(CurseId.NoRegen);
        public float EliteChanceBonus => Has(CurseId.EliteSurge) ? 0.3f : 0f;
        public bool Volatile => Has(CurseId.Volatile);
        public bool Darkness => Has(CurseId.Darkness);
        public bool Bloodthirst => Has(CurseId.Bloodthirst);

        // Rewards.
        public float LootMult => 1f + 0.12f * Level;
        public float RareMult => 1f + 0.15f * Level;
        public float CoinMult => 1f + 0.15f * Level;
        public float XpMult => 1f + 0.1f * Level;
        public int EntryCost => 8 * Level;

        /// <summary>Highest Heat you can pick: 1, plus one every 4 Dungeoneering levels (max 10 at level 36).</summary>
        public static int MaxUnlocked(PlayerProfile p) => MaxUnlockedForLevel(p != null ? p.SkillLevel(SkillType.Dungeoneering) : 0);

        public static int MaxUnlockedForLevel(int dungeoneering) => Math.Min(MaxHeat, 1 + dungeoneering / 4);

        /// <summary>Rolls <paramref name="level"/> random curses (non-stackable ones at most once).</summary>
        public static HeatState Roll(int level, int seed)
        {
            var s = new HeatState { Level = Math.Max(0, Math.Min(MaxHeat, level)) };
            var rng = new Random(seed);
            for (int i = 0; i < s.Level; i++)
            {
                for (int guard = 0; guard < 50; guard++)
                {
                    var c = HeatCurse.All[rng.Next(HeatCurse.All.Length)];
                    if (!c.Stackable && s.Has(c.Id)) continue;
                    if (c.Stackable && s.Stacks(c.Id) >= 3) continue;
                    s.Curses.Add(c.Id);
                    break;
                }
            }
            return s;
        }

        /// <summary>Heat-exclusive drops added to every enemy.</summary>
        public LootTable EnemyExtras
        {
            get
            {
                if (Level <= 0) return null;
                var t = new LootTable().Item("cinder_shard", Math.Min(0.6f, 0.08f + 0.04f * Level))
                    .Item("ember_fang", 0.002f * Level).Item("ember_heart", 0.0015f * Level)
                    .Item("ember_helmet", 0.0015f * Level).Item("ember_chest", 0.001f * Level).Item("ember_boots", 0.0015f * Level);
                if (Level >= 5) t.Item("infernal_ember", 0.02f + 0.01f * (Level - 5)).Item("cinderblade", 0.003f).Item("pet_egg_ember", 0.0008f);
                if (Level >= 8) t.Item("hellstone", 0.008f * (Level - 7)).Item("hellfire_edge", 0.0015f).Item("hellfire_sigil", 0.0015f);
                return t;
            }
        }

        /// <summary>Heat-exclusive drops added to every chest.</summary>
        public LootTable ChestExtras
        {
            get
            {
                if (Level <= 0) return null;
                var t = new LootTable().Item("cinder_shard", 1f, 1, 1 + Level / 2)
                    .Item("ember_fang", 0.01f * Level).Item("ember_heart", 0.01f * Level).Item("ember_chest", 0.008f * Level);
                if (Level >= 5) t.Item("infernal_ember", 0.3f, 1, 2).Item("pet_egg_ember", 0.01f).Item("cinderblade", 0.03f).Item("infernal_helmet", 0.02f).Item("infernal_boots", 0.02f);
                if (Level >= 8) t.Item("hellstone", 0.15f).Item("hellfire_edge", 0.015f).Item("hellfire_sigil", 0.015f).Item("infernal_chest", 0.02f);
                return t;
            }
        }

        public string CurseList()
        {
            if (Curses.Count == 0) return "<color=#8a8698>No curses. Raise the Heat for more loot.</color>";
            var counts = new Dictionary<CurseId, int>();
            var order = new List<CurseId>();
            foreach (var c in Curses)
            {
                if (!counts.ContainsKey(c)) { counts[c] = 0; order.Add(c); }
                counts[c]++;
            }
            var sb = new StringBuilder();
            foreach (var id in order)
            {
                var c = HeatCurse.Get(id);
                string stacks = counts[id] > 1 ? $" x{counts[id]}" : "";
                sb.Append($"<color=#ff8a5c><b>{c.Name}{stacks}</b></color>  <color=#d8c8c0>{c.Description}</color>\n");
            }
            return sb.ToString().TrimEnd('\n');
        }

        /// <summary>Short one-line list of curse names (for toasts).</summary>
        public string CurseNames()
        {
            var counts = new Dictionary<CurseId, int>();
            var order = new List<CurseId>();
            foreach (var c in Curses)
            {
                if (!counts.ContainsKey(c)) { counts[c] = 0; order.Add(c); }
                counts[c]++;
            }
            var parts = new List<string>();
            foreach (var id in order) parts.Add(HeatCurse.Get(id).Name + (counts[id] > 1 ? $" x{counts[id]}" : ""));
            return string.Join("  •  ", parts);
        }

        public string RewardLine()
        {
            if (Level <= 0) return "";
            string drops = Level >= 8 ? "Cinder, Infernal & <color=#ff5a3c>Hellstone</color> drops" : Level >= 5 ? "Cinder & Infernal drops" : "Cinder drops";
            return $"<color=#ffb35c>Heat {Level}:</color> loot x{LootMult:0.00}, rare x{RareMult:0.00}, coins x{CoinMult:0.00}, XP x{XpMult:0.00}, {drops}";
        }
    }
}
