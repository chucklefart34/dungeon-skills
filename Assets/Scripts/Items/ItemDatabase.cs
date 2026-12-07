using System.Collections.Generic;
using DungeonSkills.Visual;
using UnityEngine;

namespace DungeonSkills.Items
{
    /// <summary>
    /// Every item in the game, looked up by id (ids are what save files store).
    /// Defined in code for now; can move to ScriptableObject assets later without changing callers.
    /// </summary>
    public static class ItemDatabase
    {
        static Dictionary<string, ItemDefinition> _items;

        public static ItemDefinition SlimeGel => Get("slime_gel");
        public static ItemDefinition SlimeCore => Get("slime_core");
        public static ItemDefinition CrystalShard => Get("crystal_shard");
        public static ItemDefinition PrismaticShard => Get("prismatic_shard");
        public static ItemDefinition CopperOre => Get("copper_ore");
        public static ItemDefinition IronOre => Get("iron_ore");
        public static ItemDefinition GoldNugget => Get("gold_nugget");

        public static IEnumerable<ItemDefinition> All
        {
            get
            {
                EnsureLoaded();
                return _items.Values;
            }
        }

        public static ItemDefinition Get(string id)
        {
            EnsureLoaded();
            return id != null && _items.TryGetValue(id, out var item) ? item : null;
        }

        static void EnsureLoaded()
        {
            if (_items != null) return;
            _items = new Dictionary<string, ItemDefinition>();

            Add("slime_gel", "Slime Gel", Rarity.Common, IconShape.Blob, PaletteColor.Slime, PaletteColor.White, 2,
                "Sticky and surprisingly useful. Used in early potions and crafting.");
            Add("slime_core", "Slime Core", Rarity.Uncommon, IconShape.Orb, PaletteColor.SlimeDark, PaletteColor.Slime, 12,
                "The wobbling heart of a slime. A key ingredient for healing potions.");
            Add("crystal_shard", "Crystal Shard", Rarity.Common, IconShape.Gem, PaletteColor.Crystal, PaletteColor.White, 3,
                "A sharp sliver from a crystal beetle's back. Used to make better tools.");
            Add("prismatic_shard", "Prismatic Shard", Rarity.Rare, IconShape.Gem, PaletteColor.Portal, PaletteColor.Crystal, 40,
                "Shimmers with every colour. Prized by enchanters and smiths.");
            Add("copper_ore", "Copper Ore", Rarity.Common, IconShape.Chunk, PaletteColor.Stone, PaletteColor.Copper, 3,
                "Mined from copper deposits. Smelts into copper bars for your first tools and weapons.");
            Add("iron_ore", "Iron Ore", Rarity.Uncommon, IconShape.Chunk, PaletteColor.StoneDark, PaletteColor.IronOre, 7,
                "Found deeper in the mines. Smelts into iron for sturdier gear.");
            Add("gold_nugget", "Gold Nugget", Rarity.Rare, IconShape.Chunk, PaletteColor.Gold, PaletteColor.FlowerYellow, 30,
                "Pure gold. Merchants pay well, and enchanters have a use for it too.");
            Add("bat_wing", "Bat Wing", Rarity.Common, IconShape.Wing, PaletteColor.ShellDark, PaletteColor.Shell, 2,
                "Thin and leathery. Stitched into light armour.");
            Add("glowcap_spore", "Glowcap Spore", Rarity.Common, IconShape.Spore, PaletteColor.Slime, PaletteColor.Crystal, 3,
                "Faintly glowing dust from a cave mushroom. An alchemy ingredient.");
            Add("golem_fragment", "Golem Fragment", Rarity.Uncommon, IconShape.Chunk, PaletteColor.StoneLight, PaletteColor.Crystal, 10,
                "A chunk of living stone, still humming. Reinforces armour.");
            Add("void_essence", "Void Essence", Rarity.Epic, IconShape.Orb, PaletteColor.ShellDark, PaletteColor.Portal, 120,
                "Only found on Hard difficulty or above. Used to forge voidsteel gear.");
            Add("abyssal_core", "Abyssal Core", Rarity.Legendary, IconShape.Orb, PaletteColor.Black, PaletteColor.Hurt, 400,
                "Only found on Nightmare. Pulses like a heartbeat.");
            Add("gemheart", "Gemheart", Rarity.Epic, IconShape.Gem, PaletteColor.Hurt, PaletteColor.Gold, 150,
                "The core of a Gemheart Golem. Required for the finest forge work.");

            // ---------------- Weapons
            Gear("slime_saber", "Slime Saber", Rarity.Common, EquipSlot.Weapon, "SWORD", null, IconShape.Blade, PaletteColor.Slime, PaletteColor.Slime, 25,
                new StatBlock { Damage = 16, Strength = 5 }, "Still a little sticky.").BladeColor = PaletteColor.Slime;
            Gear("bat_fang", "Bat Fang", Rarity.Uncommon, EquipSlot.Weapon, "DAGGER", null, IconShape.Blade, PaletteColor.ShellDark, PaletteColor.Cream, 45,
                new StatBlock { Damage = 14, AttackSpeed = 25, CritChance = 5 }, "Light and very fast.").BladeColor = PaletteColor.Cream;
            Gear("glowcap_mace", "Glowcap Mace", Rarity.Uncommon, EquipSlot.Weapon, "MACE", null, IconShape.Blade, PaletteColor.Wood, PaletteColor.Slime, 50,
                new StatBlock { Damage = 22, Strength = 12, AttackSpeed = -10 }, "Hits hard, swings slow.").BladeColor = PaletteColor.Slime;
            Gear("crystal_edge", "Crystal Edge", Rarity.Rare, EquipSlot.Weapon, "SWORD", null, IconShape.Blade, PaletteColor.CrystalDeep, PaletteColor.Crystal, 120,
                new StatBlock { Damage = 27, CritChance = 10, CritDamage = 25 }, "Rings when it strikes.").BladeColor = PaletteColor.Crystal;
            Gear("golem_maul", "Golem Maul", Rarity.Rare, EquipSlot.Weapon, "HAMMER", null, IconShape.Blade, PaletteColor.StoneDark, PaletteColor.StoneLight, 130,
                new StatBlock { Damage = 36, Strength = 22, AttackSpeed = -20 }, "A boulder on a stick.").BladeColor = PaletteColor.StoneLight;
            var voidreaver = Gear("voidreaver", "Voidreaver", Rarity.Epic, EquipSlot.Weapon, "SWORD", null, IconShape.Blade, PaletteColor.ShellDark, PaletteColor.Portal, 400,
                new StatBlock { Damage = 44, Strength = 30, CritDamage = 40, MagicFind = 5 }, "Found only on Hard and Nightmare.");
            voidreaver.BladeColor = PaletteColor.Portal;
            voidreaver.BladeScale = 1.2f;
            var blade = Gear("heartsplitter", "Heartsplitter", Rarity.Legendary, EquipSlot.Weapon, "SWORD", null, IconShape.Blade, PaletteColor.Gold, PaletteColor.Crystal, 600,
                new StatBlock { Damage = 52, Strength = 25, CritChance = 20, CritDamage = 50 }, "A rare drop from the Gemheart Golem.");
            blade.Special = WeaponSpecial.Shockwave;
            blade.Ability = "Ability: Crystal Shockwave. Every third swing releases a shockwave around you.";
            blade.BladeColor = PaletteColor.Crystal;
            blade.BladeScale = 1.35f;

            // ---------------- Crafted weapons (Forge)
            Gear("wooden_sword", "Wooden Sword", Rarity.Common, EquipSlot.Weapon, "SWORD", null, IconShape.Blade, PaletteColor.Wood, PaletteColor.WoodLight, 5,
                new StatBlock { Damage = 12 }, "Every adventurer starts somewhere.").BladeColor = PaletteColor.WoodLight;
            Gear("copper_sword", "Copper Sword", Rarity.Common, EquipSlot.Weapon, "SWORD", null, IconShape.Blade, PaletteColor.Leather, PaletteColor.Copper, 30,
                new StatBlock { Damage = 18, Strength = 4 }, "Forged from mine copper.").BladeColor = PaletteColor.Copper;
            Gear("iron_sword", "Iron Sword", Rarity.Uncommon, EquipSlot.Weapon, "SWORD", null, IconShape.Blade, PaletteColor.Leather, PaletteColor.Metal, 80,
                new StatBlock { Damage = 25, Strength = 10, CritChance = 3 }, "Solid and dependable.").BladeColor = PaletteColor.Metal;
            Gear("prismatic_blade", "Prismatic Blade", Rarity.Rare, EquipSlot.Weapon, "SWORD", null, IconShape.Blade, PaletteColor.Gold, PaletteColor.Crystal, 200,
                new StatBlock { Damage = 34, CritChance = 8, CritDamage = 25 }, "Splits light into every colour.").BladeColor = PaletteColor.Crystal;
            var voidsteel = Gear("voidsteel_sword", "Voidsteel Sword", Rarity.Epic, EquipSlot.Weapon, "SWORD", null, IconShape.Blade, PaletteColor.ShellDark, PaletteColor.Portal, 450,
                new StatBlock { Damage = 46, Strength = 22, CritDamage = 35 }, "Cold to the touch, heavy with the void.");
            voidsteel.BladeColor = PaletteColor.Portal;
            voidsteel.BladeScale = 1.15f;

            // ---------------- Pickaxes (tool slot)
            Gear("old_pickaxe", "Old Pickaxe", Rarity.Common, EquipSlot.Tool, "PICKAXE", null, IconShape.Pickaxe, PaletteColor.Wood, PaletteColor.MetalDark, 5,
                new StatBlock { MiningSpeed = 0 }, "Chipped, but it still works.").BladeColor = PaletteColor.MetalDark;
            Gear("copper_pickaxe", "Copper Pickaxe", Rarity.Common, EquipSlot.Tool, "PICKAXE", null, IconShape.Pickaxe, PaletteColor.Wood, PaletteColor.Copper, 25,
                new StatBlock { MiningSpeed = 25 }, "Bites into stone nicely.").BladeColor = PaletteColor.Copper;
            Gear("iron_pickaxe", "Iron Pickaxe", Rarity.Uncommon, EquipSlot.Tool, "PICKAXE", null, IconShape.Pickaxe, PaletteColor.Wood, PaletteColor.Metal, 70,
                new StatBlock { MiningSpeed = 55, MiningFortune = 5 }, "Mines iron like it's butter.").BladeColor = PaletteColor.Metal;
            Gear("gilded_pickaxe", "Gilded Pickaxe", Rarity.Rare, EquipSlot.Tool, "PICKAXE", null, IconShape.Pickaxe, PaletteColor.WoodLight, PaletteColor.Gold, 180,
                new StatBlock { MiningSpeed = 90, MiningFortune = 15, MagicFind = 3 }, "Gold finds gold.").BladeColor = PaletteColor.Gold;
            Gear("voidsteel_pickaxe", "Voidsteel Pickaxe", Rarity.Epic, EquipSlot.Tool, "PICKAXE", null, IconShape.Pickaxe, PaletteColor.ShellDark, PaletteColor.Portal, 400,
                new StatBlock { MiningSpeed = 140, MiningFortune = 30 }, "Stone parts before it.").BladeColor = PaletteColor.Portal;

            // ---------------- Armour sets
            ArmorPiece("slime", "Slime", Rarity.Common, PaletteColor.Slime, 20, new[]
            {
                new StatBlock { Health = 15, Defense = 5 }, new StatBlock { Health = 30, Defense = 10 }, new StatBlock { Health = 10, Defense = 4, Speed = 3 }
            });
            ArmorPiece("miner", "Miner's", Rarity.Uncommon, PaletteColor.Copper, 45, new[]
            {
                new StatBlock { Defense = 8, MiningSpeed = 15 }, new StatBlock { Defense = 15, MiningFortune = 10 }, new StatBlock { Defense = 6, MiningSpeed = 10 }
            });
            ArmorPiece("golem", "Golem", Rarity.Rare, PaletteColor.StoneLight, 110, new[]
            {
                new StatBlock { Health = 25, Defense = 20 }, new StatBlock { Health = 50, Defense = 35 }, new StatBlock { Health = 20, Defense = 15 }
            });
            ArmorPiece("crystal", "Crystal", Rarity.Epic, PaletteColor.Crystal, 260, new[]
            {
                new StatBlock { Defense = 10, CritChance = 6, CritDamage = 15 }, new StatBlock { Defense = 18, CritDamage = 30, Strength = 10 }, new StatBlock { Defense = 8, CritChance = 4, Speed = 8 }
            });

            // ---------------- Accessories
            Gear("lucky_clover", "Lucky Clover", Rarity.Common, EquipSlot.Accessory, "ACCESSORY", null, IconShape.Charm, PaletteColor.Leaf, PaletteColor.LeafLight, 20,
                new StatBlock { MagicFind = 3 }, "Four leaves, as it should be.");
            Gear("slime_charm", "Slime Charm", Rarity.Common, EquipSlot.Accessory, "ACCESSORY", null, IconShape.Charm, PaletteColor.Slime, PaletteColor.White, 20,
                new StatBlock { Health = 12 }, "Wobbles reassuringly.");
            Gear("bat_charm", "Bat Wing Charm", Rarity.Uncommon, EquipSlot.Accessory, "ACCESSORY", null, IconShape.Charm, PaletteColor.ShellDark, PaletteColor.Shell, 40,
                new StatBlock { Speed = 6 }, "Feels like it wants to fly.");
            Gear("miners_lamp", "Miner's Lamp", Rarity.Uncommon, EquipSlot.Accessory, "ACCESSORY", null, IconShape.Charm, PaletteColor.MetalDark, PaletteColor.Ember, 45,
                new StatBlock { MiningSpeed = 15, MiningFortune = 5 }, "Lights up every vein.");
            Gear("crystal_lens", "Crystal Lens", Rarity.Rare, EquipSlot.Accessory, "ACCESSORY", null, IconShape.Ring, PaletteColor.Gold, PaletteColor.Crystal, 90,
                new StatBlock { CritChance = 5, CritDamage = 10 }, "Shows you the weak spots.");
            Gear("golem_ring", "Golem Core Ring", Rarity.Rare, EquipSlot.Accessory, "ACCESSORY", null, IconShape.Ring, PaletteColor.StoneDark, PaletteColor.Crystal, 90,
                new StatBlock { Defense = 15, Health = 15 }, "Heavy, warm, humming.");
            Gear("gold_ring", "Gold Ring", Rarity.Rare, EquipSlot.Accessory, "ACCESSORY", null, IconShape.Ring, PaletteColor.Gold, PaletteColor.FlowerRed, 110,
                new StatBlock { MagicFind = 6 }, "Fortune favours the shiny.");
            Gear("gemheart_amulet", "Gemheart Amulet", Rarity.Epic, EquipSlot.Accessory, "ACCESSORY", null, IconShape.Charm, PaletteColor.Gold, PaletteColor.Hurt, 300,
                new StatBlock { Strength = 15, CritDamage = 20, Health = 20 }, "Dropped by the Gemheart Golem.");
            Gear("void_talisman", "Void Talisman", Rarity.Epic, EquipSlot.Accessory, "ACCESSORY", null, IconShape.Charm, PaletteColor.ShellDark, PaletteColor.Portal, 320,
                new StatBlock { MagicFind = 10, Strength = 10 }, "Found only on Hard and Nightmare.");
        }

        static ItemDefinition Gear(string id, string name, Rarity rarity, EquipSlot slot, string typeName, string setId, IconShape shape,
            PaletteColor color, PaletteColor accent, int value, StatBlock stats, string description)
        {
            var d = Add(id, name, rarity, shape, color, accent, value, description);
            d.Category = ItemCategory.Equipment;
            d.MaxStack = 1;
            d.Slot = slot;
            d.TypeName = typeName;
            d.SetId = setId;
            d.Stats = stats;
            return d;
        }

        static void ArmorPiece(string setId, string prefix, Rarity rarity, PaletteColor color, int value, StatBlock[] stats)
        {
            var set = ArmorSet.Get(setId);
            string bonus = set != null ? $"Full set bonus ({set.Name}): {set.BonusText}" : null;
            var h = Gear(setId + "_helmet", $"{prefix} Helmet", rarity, EquipSlot.Helmet, "HELMET", setId, IconShape.Helmet, color, PaletteColor.MetalDark, value, stats[0], "Part of a set.");
            var c = Gear(setId + "_chest", $"{prefix} Chestplate", rarity, EquipSlot.Chest, "CHESTPLATE", setId, IconShape.Chestplate, color, PaletteColor.MetalDark, value + value / 2, stats[1], "Part of a set.");
            var b = Gear(setId + "_boots", $"{prefix} Boots", rarity, EquipSlot.Boots, "BOOTS", setId, IconShape.Boot, color, PaletteColor.MetalDark, value, stats[2], "Part of a set.");
            h.Ability = c.Ability = b.Ability = bonus;
        }

        static ItemDefinition Add(string id, string name, Rarity rarity, IconShape shape, PaletteColor color, PaletteColor accent, int value, string description)
        {
            var d = ScriptableObject.CreateInstance<ItemDefinition>();
            d.Id = id;
            d.name = name;
            d.DisplayName = name;
            d.Rarity = rarity;
            d.Category = ItemCategory.Material;
            d.Shape = shape;
            d.Color = color;
            d.Accent = accent;
            d.SellValue = value;
            d.Description = description;
            d.MaxStack = 64;
            _items[id] = d;
            return d;
        }
    }
}
