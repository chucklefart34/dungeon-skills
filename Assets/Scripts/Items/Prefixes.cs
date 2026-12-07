using System.Collections.Generic;

namespace DungeonSkills.Items
{
    public enum PrefixGroup { Weapon, Armor, Accessory, Tool }

    /// <summary>
    /// Terraria-style random prefixes rolled when gear drops (and rerolled by reforging at the
    /// Forge). Like SkyBlock reforges, the bonus grows with the item's rarity, so a "Godly"
    /// legendary is a real jackpot and a "Broken" one stings.
    /// </summary>
    public class Prefix
    {
        public string Id, Name;
        public PrefixGroup Group;
        public int Weight;
        public StatBlock Stats;
        /// <summary>Good / neutral / bad, for colouring the name.</summary>
        public int Quality;

        static readonly float[] RarityScale = { 1f, 1.3f, 1.7f, 2.2f, 3f };

        public StatBlock ScaledFor(Rarity r)
        {
            var s = new StatBlock();
            s.Add(Stats, RarityScale[(int)r]);
            return s;
        }

        static Prefix P(string id, string name, PrefixGroup g, int weight, int quality, StatBlock stats) =>
            new Prefix { Id = id, Name = name, Group = g, Weight = weight, Quality = quality, Stats = stats };

        public static readonly List<Prefix> All = new List<Prefix>
        {
            // Weapons
            P("broken", "Broken", PrefixGroup.Weapon, 8, -1, new StatBlock { Strength = -6, CritChance = -2 }),
            P("dull", "Dull", PrefixGroup.Weapon, 10, -1, new StatBlock { Strength = -3 }),
            P("sharp", "Sharp", PrefixGroup.Weapon, 12, 0, new StatBlock { Strength = 3, CritChance = 2 }),
            P("keen", "Keen", PrefixGroup.Weapon, 10, 0, new StatBlock { CritChance = 4 }),
            P("heavy", "Heavy", PrefixGroup.Weapon, 8, 0, new StatBlock { Strength = 9, AttackSpeed = -8 }),
            P("quick", "Quick", PrefixGroup.Weapon, 10, 0, new StatBlock { AttackSpeed = 10 }),
            P("fierce", "Fierce", PrefixGroup.Weapon, 6, 1, new StatBlock { Strength = 6, CritDamage = 10 }),
            P("deadly", "Deadly", PrefixGroup.Weapon, 4, 1, new StatBlock { CritChance = 4, CritDamage = 15 }),
            P("legendary", "Legendary", PrefixGroup.Weapon, 2, 2, new StatBlock { Strength = 10, CritChance = 5, CritDamage = 20, AttackSpeed = 5 }),
            P("godly", "Godly", PrefixGroup.Weapon, 1, 2, new StatBlock { Strength = 15, CritChance = 3, CritDamage = 30 }),
            // Armour
            P("shoddy", "Shoddy", PrefixGroup.Armor, 8, -1, new StatBlock { Defense = -3, Health = -5 }),
            P("sturdy", "Sturdy", PrefixGroup.Armor, 12, 0, new StatBlock { Defense = 6 }),
            P("hearty", "Hearty", PrefixGroup.Armor, 12, 0, new StatBlock { Health = 10 }),
            P("swift", "Swift", PrefixGroup.Armor, 8, 0, new StatBlock { Speed = 3 }),
            P("lucky", "Lucky", PrefixGroup.Armor, 6, 1, new StatBlock { MagicFind = 2 }),
            P("fierce_a", "Fierce", PrefixGroup.Armor, 6, 1, new StatBlock { Strength = 4, CritDamage = 6 }),
            P("pure", "Pure", PrefixGroup.Armor, 3, 2, new StatBlock { Defense = 4, Health = 6, Strength = 3, CritChance = 1, Speed = 1 }),
            P("ancient", "Ancient", PrefixGroup.Armor, 2, 2, new StatBlock { Strength = 6, CritDamage = 10, Defense = 5, Health = 8 }),
            // Accessories
            P("plain", "Plain", PrefixGroup.Accessory, 10, 0, new StatBlock()),
            P("lucky_c", "Lucky", PrefixGroup.Accessory, 8, 1, new StatBlock { MagicFind = 2 }),
            P("hasty", "Hasty", PrefixGroup.Accessory, 8, 0, new StatBlock { Speed = 2 }),
            P("warding", "Warding", PrefixGroup.Accessory, 8, 0, new StatBlock { Defense = 3, Health = 4 }),
            P("menacing", "Menacing", PrefixGroup.Accessory, 5, 1, new StatBlock { Strength = 3, CritChance = 1 }),
            P("arcane", "Arcane", PrefixGroup.Accessory, 2, 2, new StatBlock { Strength = 4, CritDamage = 6, MagicFind = 2 }),
            // Tools
            P("rusty", "Rusty", PrefixGroup.Tool, 8, -1, new StatBlock { MiningSpeed = -8 }),
            P("steady", "Steady", PrefixGroup.Tool, 12, 0, new StatBlock { MiningSpeed = 5 }),
            P("efficient", "Efficient", PrefixGroup.Tool, 10, 0, new StatBlock { MiningSpeed = 12 }),
            P("delving", "Delving", PrefixGroup.Tool, 10, 0, new StatBlock { MiningFortune = 6 }),
            P("prospecting", "Prospecting", PrefixGroup.Tool, 5, 1, new StatBlock { MiningFortune = 10, MiningSpeed = 6 }),
            P("fortunate", "Fortunate", PrefixGroup.Tool, 2, 2, new StatBlock { MiningFortune = 15, MiningSpeed = 10, MagicFind = 2 }),
        };

        public static Prefix Get(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            foreach (var p in All) if (p.Id == id) return p;
            return null;
        }

        public static PrefixGroup GroupFor(EquipSlot slot) =>
            slot == EquipSlot.Weapon ? PrefixGroup.Weapon : slot == EquipSlot.Accessory ? PrefixGroup.Accessory
            : slot == EquipSlot.Tool ? PrefixGroup.Tool : PrefixGroup.Armor;

        /// <summary>Rolls a random prefix for a gear item (null for non-gear).</summary>
        public static string Roll(ItemDefinition item, System.Random rng)
        {
            if (item == null || item.Slot == EquipSlot.None) return null;
            var group = GroupFor(item.Slot);
            int total = 0;
            foreach (var p in All) if (p.Group == group) total += p.Weight;
            int roll = rng.Next(total);
            foreach (var p in All)
            {
                if (p.Group != group) continue;
                roll -= p.Weight;
                if (roll < 0) return p.Id;
            }
            return null;
        }

        /// <summary>Reforge cost by rarity.</summary>
        public static int ReforgeCost(Rarity r)
        {
            switch (r)
            {
                case Rarity.Uncommon: return 120;
                case Rarity.Rare: return 260;
                case Rarity.Epic: return 600;
                case Rarity.Legendary: return 1500;
                default: return 50;
            }
        }
    }
}
