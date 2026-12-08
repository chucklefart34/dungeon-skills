using System;
using DungeonSkills.Items;
using DungeonSkills.Visual;

namespace DungeonSkills.Progression
{
    /// <summary>One kind of pet, hatched from a matching egg item.</summary>
    public class PetDefinition
    {
        public string Id, Name, EggId, Perk;
        public Rarity Rarity;
        public PaletteColor Body, Accent;
        /// <summary>Stats at level 1 and at max level (interpolated in between).</summary>
        public StatBlock Min, Max;
        /// <summary>Model style for the follower: blob, bat, rock, bird, fox, drake, titan.</summary>
        public string Shape;
    }

    /// <summary>
    /// Pets: rare eggs drop from enemies, ores and chests. Hatch them in the Pets menu, equip
    /// one to follow you, and it levels up from a share of all skill XP you earn. Hatching a
    /// duplicate egg feeds the pet you already have instead.
    /// </summary>
    public static class Pets
    {
        public const int MaxLevel = 50;
        /// <summary>Share of skill XP the active pet gets.</summary>
        public const float XpShare = 0.5f;
        public const int DuplicateEggXp = 3000;

        public static readonly PetDefinition[] All =
        {
            new PetDefinition { Id = "slime", Name = "Slimey", EggId = "pet_egg_slime", Rarity = Rarity.Uncommon, Body = PaletteColor.Slime, Accent = PaletteColor.SlimeDark, Shape = "blob",
                Min = new StatBlock { Health = 5, Defense = 2 }, Max = new StatBlock { Health = 80, Defense = 30 }, Perk = "A squishy bodyguard: Health and Defense." },
            new PetDefinition { Id = "bat", Name = "Flapjack", EggId = "pet_egg_bat", Rarity = Rarity.Rare, Body = PaletteColor.ShellDark, Accent = PaletteColor.Hurt, Shape = "bat",
                Min = new StatBlock { Speed = 2, AttackSpeed = 1 }, Max = new StatBlock { Speed = 25, AttackSpeed = 15 }, Perk = "Zippy: Speed and Attack Speed." },
            new PetDefinition { Id = "rock", Name = "Pebble", EggId = "pet_egg_rock", Rarity = Rarity.Rare, Body = PaletteColor.Stone, Accent = PaletteColor.Crystal, Shape = "rock",
                Min = new StatBlock { MiningSpeed = 5, MiningFortune = 2 }, Max = new StatBlock { MiningSpeed = 80, MiningFortune = 40 }, Perk = "A born miner: Mining Speed and Fortune." },
            new PetDefinition { Id = "golden", Name = "Goldie", EggId = "pet_egg_golden", Rarity = Rarity.Epic, Body = PaletteColor.Gold, Accent = PaletteColor.FlowerYellow, Shape = "bird",
                Min = new StatBlock { MagicFind = 1, CritChance = 1 }, Max = new StatBlock { MagicFind = 18, CritChance = 8 }, Perk = "Lucky: Magic Find and Crit Chance." },
            new PetDefinition { Id = "frost", Name = "Frostpaw", EggId = "pet_egg_frost", Rarity = Rarity.Epic, Body = PaletteColor.Snow, Accent = PaletteColor.Frost, Shape = "fox",
                Min = new StatBlock { CritDamage = 5, Speed = 2 }, Max = new StatBlock { CritDamage = 70, Speed = 15 }, Perk = "Icy precision: Crit Damage and Speed." },
            new PetDefinition { Id = "ember", Name = "Cinders", EggId = "pet_egg_ember", Rarity = Rarity.Legendary, Body = PaletteColor.Ember, Accent = PaletteColor.Hurt, Shape = "drake",
                Min = new StatBlock { Strength = 5, CritDamage = 5 }, Max = new StatBlock { Strength = 80, CritDamage = 50 }, Perk = "Pure fury: Strength and Crit Damage." },
            new PetDefinition { Id = "titan", Name = "Tiny Titan", EggId = "pet_egg_titan", Rarity = Rarity.Legendary, Body = PaletteColor.IceDeep, Accent = PaletteColor.Frost, Shape = "titan",
                Min = new StatBlock { Defense = 10, Health = 10, Strength = 5 }, Max = new StatBlock { Defense = 110, Health = 160, Strength = 45 }, Perk = "A walking fortress: Defense, Health and Strength." },
        };

        public static PetDefinition Get(string id)
        {
            foreach (var p in All) if (p.Id == id) return p;
            return null;
        }

        public static PetDefinition ForEgg(string eggId)
        {
            foreach (var p in All) if (p.EggId == eggId) return p;
            return null;
        }

        /// <summary>XP to go from <paramref name="level"/> to the next. Rarer pets level slower.</summary>
        public static int XpToNext(PetDefinition def, int level) =>
            (int)Math.Round((80 + 30 * Math.Pow(level, 1.6)) * (1 + 0.25 * (int)def.Rarity));

        public static int Level(PetDefinition def, int xp, out int into, out int need)
        {
            int level = 1;
            while (level < MaxLevel && xp >= XpToNext(def, level))
            {
                xp -= XpToNext(def, level);
                level++;
            }
            into = xp;
            need = level < MaxLevel ? XpToNext(def, level) : 0;
            return level;
        }

        public static StatBlock Stats(PetDefinition def, int level)
        {
            float t = (level - 1) / (float)(MaxLevel - 1);
            var s = new StatBlock();
            s.Add(def.Min, 1f - t);
            s.Add(def.Max, t);
            return s;
        }
    }

    /// <summary>A pet the player owns.</summary>
    [Serializable]
    public class OwnedPet
    {
        public string Id;
        public int Xp;
        public PetDefinition Def => Pets.Get(Id);
        public int Level => Pets.Level(Def, Xp, out _, out _);
    }
}
