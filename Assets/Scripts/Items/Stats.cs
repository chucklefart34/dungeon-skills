using System;
using System.Collections.Generic;
using System.Text;

namespace DungeonSkills.Items
{
    public enum StatType
    {
        Damage, Strength, CritChance, CritDamage, Health, Defense, Speed, AttackSpeed, MagicFind, MiningSpeed, MiningFortune
    }

    /// <summary>
    /// A bundle of SkyBlock-style stats. Gear, prefixes, set bonuses, skills and animals all
    /// add StatBlocks together into the player's final stats.
    /// Percent stats (Crit Chance, Crit Damage, Speed, Attack Speed, Magic Find, Mining Speed) are in whole percent.
    /// </summary>
    [Serializable]
    public class StatBlock
    {
        public float Damage, Strength, CritChance, CritDamage, Health, Defense, Speed, AttackSpeed, MagicFind, MiningSpeed, MiningFortune;

        public static readonly StatType[] Order =
        {
            StatType.Damage, StatType.Strength, StatType.CritChance, StatType.CritDamage, StatType.AttackSpeed,
            StatType.Health, StatType.Defense, StatType.Speed, StatType.MagicFind, StatType.MiningSpeed, StatType.MiningFortune
        };

        public float Get(StatType t)
        {
            switch (t)
            {
                case StatType.Damage: return Damage;
                case StatType.Strength: return Strength;
                case StatType.CritChance: return CritChance;
                case StatType.CritDamage: return CritDamage;
                case StatType.Health: return Health;
                case StatType.Defense: return Defense;
                case StatType.Speed: return Speed;
                case StatType.AttackSpeed: return AttackSpeed;
                case StatType.MagicFind: return MagicFind;
                case StatType.MiningSpeed: return MiningSpeed;
                default: return MiningFortune;
            }
        }

        public void Set(StatType t, float v)
        {
            switch (t)
            {
                case StatType.Damage: Damage = v; break;
                case StatType.Strength: Strength = v; break;
                case StatType.CritChance: CritChance = v; break;
                case StatType.CritDamage: CritDamage = v; break;
                case StatType.Health: Health = v; break;
                case StatType.Defense: Defense = v; break;
                case StatType.Speed: Speed = v; break;
                case StatType.AttackSpeed: AttackSpeed = v; break;
                case StatType.MagicFind: MagicFind = v; break;
                case StatType.MiningSpeed: MiningSpeed = v; break;
                default: MiningFortune = v; break;
            }
        }

        public void Add(StatBlock o, float scale = 1f)
        {
            if (o == null) return;
            Damage += o.Damage * scale; Strength += o.Strength * scale; CritChance += o.CritChance * scale; CritDamage += o.CritDamage * scale;
            Health += o.Health * scale; Defense += o.Defense * scale; Speed += o.Speed * scale; AttackSpeed += o.AttackSpeed * scale;
            MagicFind += o.MagicFind * scale; MiningSpeed += o.MiningSpeed * scale; MiningFortune += o.MiningFortune * scale;
        }

        public bool IsEmpty
        {
            get
            {
                foreach (var t in Order) if (Get(t) != 0f) return false;
                return true;
            }
        }

        public static string Name(StatType t)
        {
            switch (t)
            {
                case StatType.CritChance: return "Crit Chance";
                case StatType.CritDamage: return "Crit Damage";
                case StatType.AttackSpeed: return "Attack Speed";
                case StatType.MagicFind: return "Magic Find";
                case StatType.MiningSpeed: return "Mining Speed";
                case StatType.MiningFortune: return "Mining Fortune";
                default: return t.ToString();
            }
        }

        public static bool IsPercent(StatType t) =>
            t == StatType.CritChance || t == StatType.CritDamage || t == StatType.Speed || t == StatType.AttackSpeed || t == StatType.MiningSpeed;

        /// <summary>Hex colour per stat, in the spirit of SkyBlock tooltips.</summary>
        public static string Hex(StatType t)
        {
            switch (t)
            {
                case StatType.Damage: case StatType.Strength: return "ff6b5e";
                case StatType.CritChance: case StatType.CritDamage: return "6fb2ff";
                case StatType.Health: return "ff8fa3";
                case StatType.Defense: return "7ee07e";
                case StatType.Speed: case StatType.AttackSpeed: return "f6f6f6";
                case StatType.MagicFind: return "6fe3ff";
                default: return "ffbf5e";
            }
        }

        /// <summary>Tooltip lines like "Strength: +12 (Fierce +4)".</summary>
        public static string Lines(StatBlock baseStats, StatBlock bonus, string bonusName)
        {
            var sb = new StringBuilder();
            foreach (var t in Order)
            {
                float b = baseStats != null ? baseStats.Get(t) : 0f;
                float x = bonus != null ? bonus.Get(t) : 0f;
                if (b == 0f && x == 0f) continue;
                float total = b + x;
                string pct = IsPercent(t) ? "%" : "";
                sb.Append($"{Name(t)}: <color=#{Hex(t)}>{(total >= 0 ? "+" : "")}{total:0.#}{pct}</color>");
                if (x != 0f) sb.Append($" <color=#9aa3b8>({bonusName} {(x >= 0 ? "+" : "")}{x:0.#}{pct})</color>");
                sb.Append('\n');
            }
            return sb.ToString().TrimEnd('\n');
        }
    }

    public enum EquipSlot { None, Weapon, Helmet, Chest, Boots, Accessory, Tool }

    /// <summary>An armour set: wearing all three pieces gives a bonus.</summary>
    public class ArmorSet
    {
        public string Id, Name, BonusText;
        public StatBlock Bonus;

        public static readonly List<ArmorSet> All = new List<ArmorSet>
        {
            new ArmorSet { Id = "slime", Name = "Slime Armour", BonusText = "Bouncy: +12 Speed, +30 Health", Bonus = new StatBlock { Speed = 12, Health = 30 } },
            new ArmorSet { Id = "miner", Name = "Miner's Outfit", BonusText = "Deep Delver: +25 Mining Fortune, +20% Mining Speed", Bonus = new StatBlock { MiningFortune = 25, MiningSpeed = 20 } },
            new ArmorSet { Id = "golem", Name = "Golem Armour", BonusText = "Stoneskin: +45 Defense", Bonus = new StatBlock { Defense = 45 } },
            new ArmorSet { Id = "crystal", Name = "Crystal Armour", BonusText = "Prismatic: +6% Crit Chance, +30% Crit Damage", Bonus = new StatBlock { CritChance = 6, CritDamage = 30 } },
            new ArmorSet { Id = "bat", Name = "Bat Leather", BonusText = "Nimble: +15 Speed, +5% Crit Chance", Bonus = new StatBlock { Speed = 15, CritChance = 5 } },
            new ArmorSet { Id = "spore", Name = "Glowcap Garb", BonusText = "Fungal Luck: +8 Magic Find, +25 Health", Bonus = new StatBlock { MagicFind = 8, Health = 25 } },
            new ArmorSet { Id = "beetle", Name = "Carapace Armour", BonusText = "Hardened Shell: +30 Defense, +15 Strength", Bonus = new StatBlock { Defense = 30, Strength = 15 } },
            new ArmorSet { Id = "gilded", Name = "Gilded Regalia", BonusText = "Midas: +12 Magic Find, +15% Crit Damage", Bonus = new StatBlock { MagicFind = 12, CritDamage = 15 } },
            new ArmorSet { Id = "ember", Name = "Cinder Armour", BonusText = "Smoldering: +25 Strength, +20% Crit Damage", Bonus = new StatBlock { Strength = 25, CritDamage = 20 } },
            new ArmorSet { Id = "void", Name = "Voidwalker Armour", BonusText = "Void Step: +20 Strength, +40% Crit Damage, +10 Speed", Bonus = new StatBlock { Strength = 20, CritDamage = 40, Speed = 10 } },
            new ArmorSet { Id = "frost", Name = "Frostguard", BonusText = "Permafrost: +40 Defense, +40 Health", Bonus = new StatBlock { Defense = 40, Health = 40 } },
            new ArmorSet { Id = "wolf", Name = "Wolfpelt", BonusText = "Pack Hunter: +20 Speed, +10% Crit Chance, +20 Strength", Bonus = new StatBlock { Speed = 20, CritChance = 10, Strength = 20 } },
            new ArmorSet { Id = "aurora", Name = "Aurora", BonusText = "Northern Lights: +15 Magic Find, +15% Crit Chance, +40% Crit Damage", Bonus = new StatBlock { MagicFind = 15, CritChance = 15, CritDamage = 40 } },
            new ArmorSet { Id = "glacier", Name = "Glacier Titan", BonusText = "Titan's Will: +80 Defense, +120 Health, +30 Strength", Bonus = new StatBlock { Defense = 80, Health = 120, Strength = 30 } },
            new ArmorSet { Id = "infernal", Name = "Infernal Plate", BonusText = "Hellborn: +50 Strength, +60 Health, +10% Crit Chance", Bonus = new StatBlock { Strength = 50, Health = 60, CritChance = 10 } },
        };

        public static ArmorSet Get(string id)
        {
            foreach (var s in All) if (s.Id == id) return s;
            return null;
        }
    }
}
