using DungeonSkills.Visual;

namespace DungeonSkills.Items
{
    /// <summary>One step on an upgrade track: what it costs and what it gives.</summary>
    public class UpgradeTier
    {
        public struct Material
        {
            public string ItemId;
            public int Count;
            public Material(string id, int count) { ItemId = id; Count = count; }
        }

        public string Name;
        public int Coins;
        public Material[] Materials = new Material[0];
        /// <summary>The stat this tier sets (damage, swing time or max health, depending on the track).</summary>
        public float Value;
        public PaletteColor Color;
    }

    /// <summary>A line of gear the merchant can improve, tier by tier.</summary>
    public class UpgradeTrack
    {
        public int Index;
        public string Id;
        public string Title;
        public string StatLabel;
        public UpgradeTier[] Tiers;

        public UpgradeTier Current(int tier) => Tiers[tier];
        public UpgradeTier Next(int tier) => tier + 1 < Tiers.Length ? Tiers[tier + 1] : null;

        public string FormatValue(float v) => Id == "pickaxe" ? $"{v:0.00}s per swing" : $"{v:0}";
    }

    /// <summary>
    /// Forge upgrades for your sword, pickaxe and armour, paid with coins plus dungeon
    /// materials. Every ore and monster drop is used somewhere on these tracks; the top tiers
    /// need Hard / Nightmare and elite drops.
    /// </summary>
    public static class Upgrades
    {
        public static readonly UpgradeTrack Sword = new UpgradeTrack
        {
            Index = 0, Id = "sword", Title = "Sword", StatLabel = "Damage",
            Tiers = new[]
            {
                new UpgradeTier { Name = "Rusty Sword", Value = 12f, Color = PaletteColor.StoneLight },
                new UpgradeTier { Name = "Copper Sword", Value = 17f, Coins = 40, Color = PaletteColor.Copper,
                    Materials = new[] { new UpgradeTier.Material("copper_ore", 8) } },
                new UpgradeTier { Name = "Iron Sword", Value = 24f, Coins = 120, Color = PaletteColor.Metal,
                    Materials = new[] { new UpgradeTier.Material("iron_ore", 8), new UpgradeTier.Material("crystal_shard", 3) } },
                new UpgradeTier { Name = "Prismatic Blade", Value = 34f, Coins = 300, Color = PaletteColor.Crystal,
                    Materials = new[] { new UpgradeTier.Material("iron_ore", 6), new UpgradeTier.Material("gold_nugget", 4), new UpgradeTier.Material("prismatic_shard", 2) } },
                new UpgradeTier { Name = "Voidsteel Sword", Value = 46f, Coins = 650, Color = PaletteColor.Portal,
                    Materials = new[] { new UpgradeTier.Material("void_essence", 3), new UpgradeTier.Material("gemheart", 1), new UpgradeTier.Material("iron_ore", 10) } },
            }
        };

        public static readonly UpgradeTrack Pickaxe = new UpgradeTrack
        {
            Index = 1, Id = "pickaxe", Title = "Pickaxe", StatLabel = "Mining speed",
            Tiers = new[]
            {
                new UpgradeTier { Name = "Old Pickaxe", Value = 0.55f, Color = PaletteColor.MetalDark },
                new UpgradeTier { Name = "Copper Pickaxe", Value = 0.45f, Coins = 30, Color = PaletteColor.Copper,
                    Materials = new[] { new UpgradeTier.Material("copper_ore", 6) } },
                new UpgradeTier { Name = "Iron Pickaxe", Value = 0.36f, Coins = 100, Color = PaletteColor.Metal,
                    Materials = new[] { new UpgradeTier.Material("iron_ore", 6), new UpgradeTier.Material("crystal_shard", 4) } },
                new UpgradeTier { Name = "Gilded Pickaxe", Value = 0.28f, Coins = 250, Color = PaletteColor.Gold,
                    Materials = new[] { new UpgradeTier.Material("gold_nugget", 3), new UpgradeTier.Material("prismatic_shard", 1), new UpgradeTier.Material("golem_fragment", 3) } },
                new UpgradeTier { Name = "Voidsteel Pickaxe", Value = 0.21f, Coins = 550, Color = PaletteColor.Portal,
                    Materials = new[] { new UpgradeTier.Material("void_essence", 2), new UpgradeTier.Material("gold_nugget", 5) } },
            }
        };

        public static readonly UpgradeTrack Armor = new UpgradeTrack
        {
            Index = 2, Id = "armor", Title = "Armour", StatLabel = "Max health",
            Tiers = new[]
            {
                new UpgradeTier { Name = "Traveller's Clothes", Value = 100f, Color = PaletteColor.ClothBlue },
                new UpgradeTier { Name = "Slime-Leather Vest", Value = 130f, Coins = 40, Color = PaletteColor.SlimeDark,
                    Materials = new[] { new UpgradeTier.Material("slime_gel", 10), new UpgradeTier.Material("bat_wing", 4) } },
                new UpgradeTier { Name = "Crystal-Studded Vest", Value = 165f, Coins = 120, Color = PaletteColor.CrystalDeep,
                    Materials = new[] { new UpgradeTier.Material("slime_core", 2), new UpgradeTier.Material("crystal_shard", 6), new UpgradeTier.Material("glowcap_spore", 5) } },
                new UpgradeTier { Name = "Iron Plate", Value = 210f, Coins = 260, Color = PaletteColor.MetalDark,
                    Materials = new[] { new UpgradeTier.Material("iron_ore", 10), new UpgradeTier.Material("golem_fragment", 4) } },
                new UpgradeTier { Name = "Abyssal Plate", Value = 290f, Coins = 900, Color = PaletteColor.ShellDark,
                    Materials = new[] { new UpgradeTier.Material("abyssal_core", 1), new UpgradeTier.Material("golem_fragment", 6), new UpgradeTier.Material("void_essence", 2) } },
            }
        };

        public static readonly UpgradeTrack[] Tracks = { Sword, Pickaxe, Armor };

        public static UpgradeTrack ById(string id)
        {
            foreach (var t in Tracks) if (t.Id == id) return t;
            return null;
        }
    }
}
