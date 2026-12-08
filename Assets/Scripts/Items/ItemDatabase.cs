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
            Add("beetle_carapace", "Beetle Carapace", Rarity.Uncommon, IconShape.Chunk, PaletteColor.CrystalDeep, PaletteColor.Crystal, 9,
                "A tough plate from a crystal beetle's shell. Forged into Carapace armour.");
            Add("cinder_shard", "Cinder Shard", Rarity.Uncommon, IconShape.Gem, PaletteColor.Ember, PaletteColor.FlowerYellow, 15,
                "Still warm. Only drops in Heated dungeons (Heat 1+).");
            Add("infernal_ember", "Infernal Ember", Rarity.Epic, IconShape.Orb, PaletteColor.Hurt, PaletteColor.Ember, 140,
                "A flame that never goes out. Drops at Heat 5 and above.");
            Add("hellstone", "Hellstone", Rarity.Legendary, IconShape.Chunk, PaletteColor.Black, PaletteColor.Ember, 450,
                "Molten rock from the hottest depths. Drops at Heat 8 and above.");
            // ---------------- Frozen Depths materials
            Add("frost_shard", "Frost Shard", Rarity.Common, IconShape.Gem, PaletteColor.Ice, PaletteColor.Frost, 12, "Never melts. Common in the Frozen Depths.");
            Add("wolf_pelt", "Wolf Pelt", Rarity.Uncommon, IconShape.Wing, PaletteColor.WolfGrey, PaletteColor.Snow, 20, "Thick and warm. Dropped by Snow Wolves.");
            Add("glacite_ore", "Glacite Ore", Rarity.Uncommon, IconShape.Chunk, PaletteColor.Ice, PaletteColor.IceDeep, 28, "Blue ore mined in the Frozen Depths (Mining 14).");
            Add("aurora_crystal", "Aurora Crystal", Rarity.Rare, IconShape.Gem, PaletteColor.Portal, PaletteColor.Frost, 90, "Shimmers with every colour of the northern lights (Mining 20).");
            Add("permafrost_core", "Permafrost Core", Rarity.Epic, IconShape.Orb, PaletteColor.IceDeep, PaletteColor.Frost, 220, "The frozen heart of an Ice Golem.");
            Add("frozen_heart", "Frozen Heart", Rarity.Legendary, IconShape.Orb, PaletteColor.Frost, PaletteColor.IceDeep, 900, "Dropped by the Glacier Titan. Powers the best frost gear.");

            Add("apex_core", "Apex Core", Rarity.Legendary, IconShape.Orb, PaletteColor.Black, PaletteColor.Frost, 5000,
                "Proof you killed something at the Apex (Frozen Depths, Nightmare, Heat 10). Every kill there drops one.");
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

            // ---------------- More weapons (crafted)
            Weapon("copper_dagger", "Copper Dagger", Rarity.Common, "DAGGER", PaletteColor.Leather, PaletteColor.Copper, 25, 0.85f,
                new StatBlock { Damage = 13, AttackSpeed = 30, CritChance = 5 }, "Quick little stabber.");
            Weapon("iron_greatsword", "Iron Greatsword", Rarity.Uncommon, "GREATSWORD", PaletteColor.Leather, PaletteColor.Metal, 90, 1.3f,
                new StatBlock { Damage = 32, Strength = 18, AttackSpeed = -15 }, "Two hands, one swing, many problems solved.");
            Weapon("crystal_rapier", "Crystal Rapier", Rarity.Rare, "RAPIER", PaletteColor.Gold, PaletteColor.Crystal, 170, 0.9f,
                new StatBlock { Damage = 26, AttackSpeed = 25, CritChance = 12, CritDamage = 20 }, "Thin, fast and precise.");
            Weapon("gilded_cutlass", "Gilded Cutlass", Rarity.Rare, "SWORD", PaletteColor.Leather, PaletteColor.Gold, 190, 1f,
                new StatBlock { Damage = 30, Strength = 10, MagicFind = 8 }, "A pirate's favourite. Shiny things find you.");
            Weapon("vampiric_fang", "Vampiric Fang", Rarity.Rare, "DAGGER", PaletteColor.ShellDark, PaletteColor.Hurt, 210, 0.9f,
                new StatBlock { Damage = 28, Strength = 12, AttackSpeed = 15 }, "Thirsty.", WeaponSpecial.Lifesteal);
            Weapon("cinderblade", "Cinderblade", Rarity.Epic, "SWORD", PaletteColor.Black, PaletteColor.Ember, 380, 1.1f,
                new StatBlock { Damage = 42, Strength = 20, CritDamage = 25 }, "Forged in Heat. Also drops at Heat 5+.", WeaponSpecial.Burn);
            Weapon("executioner", "Executioner", Rarity.Epic, "AXE", PaletteColor.WoodDark, PaletteColor.MetalDark, 420, 1.3f,
                new StatBlock { Damage = 50, Strength = 30, AttackSpeed = -15 }, "Finishes what others start.", WeaponSpecial.Execute);
            Weapon("infernal_greatsword", "Infernal Greatsword", Rarity.Legendary, "GREATSWORD", PaletteColor.Black, PaletteColor.Hurt, 900, 1.45f,
                new StatBlock { Damage = 64, Strength = 40, CritDamage = 50, AttackSpeed = -10 }, "The hottest thing in the mines.", WeaponSpecial.Burn);

            // ---------------- More weapons (drop only)
            Weapon("gloop_hammer", "Gloop Hammer", Rarity.Uncommon, "HAMMER", PaletteColor.Wood, PaletteColor.Slime, 55, 1.2f,
                new StatBlock { Damage = 24, Strength = 14, AttackSpeed = -15, Health = 15 }, "A rare drop from slimes. Boing.");
            Weapon("beetle_pike", "Beetle Pike", Rarity.Uncommon, "SPEAR", PaletteColor.WoodDark, PaletteColor.CrystalDeep, 60, 1.25f,
                new StatBlock { Damage = 20, CritChance = 8, Strength = 6 }, "A rare drop from crystal beetles.");
            Weapon("spore_scepter", "Spore Scepter", Rarity.Uncommon, "MACE", PaletteColor.Moss, PaletteColor.Slime, 60, 1f,
                new StatBlock { Damage = 18, MagicFind = 4 }, "A rare drop from glowcaps. Its spores smoulder.", WeaponSpecial.Burn);
            Weapon("nightwing", "Nightwing", Rarity.Rare, "DAGGER", PaletteColor.ShellDark, PaletteColor.FeatherGrey, 150, 0.85f,
                new StatBlock { Damage = 24, AttackSpeed = 35, Speed = 8 }, "A very rare drop from cave bats.", WeaponSpecial.Lifesteal);
            Weapon("golem_fist", "Golem Fist", Rarity.Rare, "GAUNTLET", PaletteColor.StoneDark, PaletteColor.StoneLight, 150, 1.1f,
                new StatBlock { Damage = 30, Strength = 15, Defense = 15 }, "A rare drop from stone golems.");
            Weapon("ember_fang", "Ember Fang", Rarity.Rare, "DAGGER", PaletteColor.Black, PaletteColor.Ember, 220, 0.9f,
                new StatBlock { Damage = 32, AttackSpeed = 20, CritChance = 8 }, "Drops only in Heated dungeons.", WeaponSpecial.Burn);
            Weapon("hellfire_edge", "Hellfire Edge", Rarity.Legendary, "SWORD", PaletteColor.Black, PaletteColor.Ember, 1100, 1.3f,
                new StatBlock { Damage = 58, CritChance = 15, CritDamage = 60 }, "Drops only at Heat 8+.", WeaponSpecial.Burn);
            Weapon("abyssal_reaper", "Abyssal Reaper", Rarity.Legendary, "SCYTHE", PaletteColor.Black, PaletteColor.PortalDeep, 1000, 1.4f,
                new StatBlock { Damage = 56, Strength = 35, CritDamage = 45 }, "Drops only on Nightmare.", WeaponSpecial.Execute);

            // ---------------- Frozen Depths weapons
            Weapon("icicle_dagger", "Icicle Dagger", Rarity.Uncommon, "DAGGER", PaletteColor.IceDeep, PaletteColor.Ice, 140, 0.85f,
                new StatBlock { Damage = 34, AttackSpeed = 30, CritChance = 10 }, "Drops from Frost Sprites.", WeaponSpecial.Frostbite);
            Weapon("wolfclaw", "Wolfclaw", Rarity.Rare, "GAUNTLET", PaletteColor.WolfGrey, PaletteColor.Snow, 260, 1.05f,
                new StatBlock { Damage = 44, Strength = 20, Speed = 8 }, "Drops from Snow Wolves.", WeaponSpecial.Lifesteal);
            Weapon("frostbite_saber", "Frostbite Saber", Rarity.Rare, "SWORD", PaletteColor.IceDeep, PaletteColor.Frost, 320, 1.1f,
                new StatBlock { Damage = 50, CritDamage = 30, Strength = 10 }, "Every cut chills to the bone.", WeaponSpecial.Frostbite);
            Weapon("glacial_greataxe", "Glacial Greataxe", Rarity.Epic, "AXE", PaletteColor.WolfGrey, PaletteColor.Ice, 650, 1.35f,
                new StatBlock { Damage = 72, Strength = 45, AttackSpeed = -15 }, "Heavy enough to stop a glacier.", WeaponSpecial.Frostbite);
            Weapon("titans_maul", "Titan's Maul", Rarity.Legendary, "HAMMER", PaletteColor.IceDeep, PaletteColor.Frost, 1600, 1.5f,
                new StatBlock { Damage = 88, Strength = 60, Defense = 30, AttackSpeed = -20 }, "Drops from the Glacier Titan.", WeaponSpecial.Execute);
            Weapon("aurora_blade", "Aurora Blade", Rarity.Legendary, "SWORD", PaletteColor.IceDeep, PaletteColor.Portal, 1800, 1.25f,
                new StatBlock { Damage = 80, CritChance = 20, CritDamage = 80 }, "Forged from the northern lights.", WeaponSpecial.Frostbite);

            Weapon("absolute_zero", "Absolute Zero", Rarity.Legendary, "GREATSWORD", PaletteColor.Black, PaletteColor.Frost, 25000, 1.5f,
                new StatBlock { Damage = 150, Strength = 70, CritChance = 25, CritDamage = 120 }, "Drops only at the Apex. Nothing survives the cold.", WeaponSpecial.Frostbite);

            // ---------------- Pickaxes (tool slot)
            Gear("old_pickaxe", "Old Pickaxe", Rarity.Common, EquipSlot.Tool, "PICKAXE", null, IconShape.Pickaxe, PaletteColor.Wood, PaletteColor.MetalDark, 5,
                new StatBlock { MiningSpeed = 0 }, "Chipped, but it still works.").BladeColor = PaletteColor.MetalDark;
            Gear("copper_pickaxe", "Copper Pickaxe", Rarity.Common, EquipSlot.Tool, "PICKAXE", null, IconShape.Pickaxe, PaletteColor.Wood, PaletteColor.Copper, 25,
                new StatBlock { MiningSpeed = 25 }, "Bites into stone nicely.").BladeColor = PaletteColor.Copper;
            Gear("iron_pickaxe", "Iron Pickaxe", Rarity.Uncommon, EquipSlot.Tool, "PICKAXE", null, IconShape.Pickaxe, PaletteColor.Wood, PaletteColor.Metal, 70,
                new StatBlock { MiningSpeed = 55, MiningFortune = 5 }, "Mines iron like it's butter.").BladeColor = PaletteColor.Metal;
            Gear("gilded_pickaxe", "Gilded Pickaxe", Rarity.Rare, EquipSlot.Tool, "PICKAXE", null, IconShape.Pickaxe, PaletteColor.WoodLight, PaletteColor.Gold, 180,
                new StatBlock { MiningSpeed = 90, MiningFortune = 15, MagicFind = 3 }, "Gold finds gold.").BladeColor = PaletteColor.Gold;
            Gear("crystal_pickaxe", "Crystal Pickaxe", Rarity.Rare, EquipSlot.Tool, "PICKAXE", null, IconShape.Pickaxe, PaletteColor.WoodLight, PaletteColor.Crystal, 150,
                new StatBlock { MiningSpeed = 75, MiningFortune = 20 }, "Rings with every strike.").BladeColor = PaletteColor.Crystal;
            Gear("infernal_pickaxe", "Infernal Pickaxe", Rarity.Legendary, EquipSlot.Tool, "PICKAXE", null, IconShape.Pickaxe, PaletteColor.Black, PaletteColor.Ember, 900,
                new StatBlock { MiningSpeed = 200, MiningFortune = 50, MagicFind = 5 }, "Melts through stone.").BladeColor = PaletteColor.Ember;
            Gear("glacite_pickaxe", "Glacite Pickaxe", Rarity.Epic, EquipSlot.Tool, "PICKAXE", null, IconShape.Pickaxe, PaletteColor.WolfGrey, PaletteColor.Ice, 600,
                new StatBlock { MiningSpeed = 160, MiningFortune = 40 }, "Cold steel for cold stone.").BladeColor = PaletteColor.Ice;
            Gear("aurora_pickaxe", "Aurora Pickaxe", Rarity.Legendary, EquipSlot.Tool, "PICKAXE", null, IconShape.Pickaxe, PaletteColor.IceDeep, PaletteColor.Portal, 1500,
                new StatBlock { MiningSpeed = 240, MiningFortune = 70, MagicFind = 8 }, "Every swing leaves a ribbon of light.").BladeColor = PaletteColor.Portal;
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

            ArmorPiece("bat", "Bat Leather", Rarity.Uncommon, PaletteColor.ShellDark, 50, new[]
            {
                new StatBlock { Defense = 6, Speed = 4, CritChance = 2 }, new StatBlock { Defense = 12, Speed = 5, CritChance = 3 }, new StatBlock { Defense = 5, Speed = 8 }
            });
            ArmorPiece("spore", "Glowcap", Rarity.Uncommon, PaletteColor.Moss, 50, new[]
            {
                new StatBlock { Health = 20, MagicFind = 2 }, new StatBlock { Health = 35, Defense = 6, MagicFind = 3 }, new StatBlock { Health = 15, MagicFind = 2, Speed = 3 }
            });
            ArmorPiece("beetle", "Carapace", Rarity.Rare, PaletteColor.CrystalDeep, 120, new[]
            {
                new StatBlock { Defense = 22, Strength = 5 }, new StatBlock { Defense = 40, Strength = 8, Health = 20 }, new StatBlock { Defense = 18, Strength = 5 }
            });
            ArmorPiece("gilded", "Gilded", Rarity.Rare, PaletteColor.Gold, 150, new[]
            {
                new StatBlock { Defense = 12, MagicFind = 4 }, new StatBlock { Defense = 20, MagicFind = 6, CritDamage = 10 }, new StatBlock { Defense = 10, MagicFind = 4, Speed = 4 }
            });
            ArmorPiece("ember", "Cinder", Rarity.Rare, PaletteColor.Ember, 180, new[]
            {
                new StatBlock { Defense = 15, Strength = 10, CritDamage = 8 }, new StatBlock { Defense = 25, Strength = 15, CritDamage = 12 }, new StatBlock { Defense = 12, Strength = 8, Speed = 5 }
            });
            ArmorPiece("void", "Voidwalker", Rarity.Epic, PaletteColor.Portal, 320, new[]
            {
                new StatBlock { Defense = 22, Strength = 12, CritDamage = 15 }, new StatBlock { Defense = 38, Strength = 18, CritDamage = 25, Health = 30 }, new StatBlock { Defense = 18, Strength = 10, Speed = 8 }
            });
            ArmorPiece("infernal", "Infernal", Rarity.Legendary, PaletteColor.Hurt, 800, new[]
            {
                new StatBlock { Defense = 35, Strength = 20, Health = 30, CritDamage = 20 }, new StatBlock { Defense = 60, Strength = 30, Health = 60, CritDamage = 30 }, new StatBlock { Defense = 30, Strength = 18, Speed = 10, CritDamage = 15 }
            });

            ArmorPiece("frost", "Frostguard", Rarity.Rare, PaletteColor.Ice, 250, new[]
            {
                new StatBlock { Defense = 35, Health = 25 }, new StatBlock { Defense = 60, Health = 45 }, new StatBlock { Defense = 30, Health = 20, Speed = 4 }
            });
            ArmorPiece("wolf", "Wolfpelt", Rarity.Rare, PaletteColor.WolfGrey, 250, new[]
            {
                new StatBlock { Defense = 20, Strength = 12, CritChance = 3 }, new StatBlock { Defense = 35, Strength = 18, CritChance = 4 }, new StatBlock { Defense = 18, Speed = 10, Strength = 8 }
            });
            ArmorPiece("aurora", "Aurora", Rarity.Epic, PaletteColor.Portal, 600, new[]
            {
                new StatBlock { Defense = 35, MagicFind = 5, CritDamage = 20 }, new StatBlock { Defense = 55, MagicFind = 6, CritDamage = 30, CritChance = 5 }, new StatBlock { Defense = 30, MagicFind = 4, Speed = 8 }
            });
            ArmorPiece("glacier", "Glacier Titan", Rarity.Legendary, PaletteColor.Frost, 1400, new[]
            {
                new StatBlock { Defense = 70, Health = 60, Strength = 20 }, new StatBlock { Defense = 110, Health = 110, Strength = 30 }, new StatBlock { Defense = 60, Health = 50, Strength = 18, Speed = 6 }
            });

            // ---------------- Pet eggs (hatch them in the Pets menu)
            Egg("pet_egg_slime", "Slime Egg", Rarity.Uncommon, PaletteColor.Slime, PaletteColor.SlimeDark, "Wobbles. A rare drop from slimes.");
            Egg("pet_egg_bat", "Bat Egg", Rarity.Rare, PaletteColor.ShellDark, PaletteColor.Hurt, "Hangs upside down. A rare drop from bats.");
            Egg("pet_egg_rock", "Rock Egg", Rarity.Rare, PaletteColor.Stone, PaletteColor.Crystal, "Found inside ore. Is it even alive?");
            Egg("pet_egg_golden", "Golden Egg", Rarity.Epic, PaletteColor.Gold, PaletteColor.FlowerYellow, "Rarely found in ornate chests and the Arcade.");
            Egg("pet_egg_frost", "Frost Egg", Rarity.Epic, PaletteColor.Ice, PaletteColor.Frost, "Cold to the touch. Found in the Frozen Depths.");
            Egg("pet_egg_ember", "Ember Egg", Rarity.Legendary, PaletteColor.Ember, PaletteColor.Hurt, "Hatches only in fire. Drops at Heat 5+.");
            Egg("pet_egg_titan", "Titan Egg", Rarity.Legendary, PaletteColor.IceDeep, PaletteColor.Frost, "A rare drop from the Glacier Titan.");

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
            Charm("copper_band", "Copper Band", Rarity.Common, IconShape.Ring, PaletteColor.Copper, PaletteColor.Copper, 20, new StatBlock { Defense = 5, Strength = 2 }, "Simple but sturdy.");
            Charm("spore_pouch", "Spore Pouch", Rarity.Common, IconShape.Charm, PaletteColor.Moss, PaletteColor.Slime, 20, new StatBlock { MagicFind = 2, Health = 8 }, "Smells lucky.");
            Charm("swift_feather", "Swift Feather", Rarity.Uncommon, IconShape.Charm, PaletteColor.Feather, PaletteColor.FeatherGrey, 45, new StatBlock { Speed = 8, AttackSpeed = 5 }, "Light as air.");
            Charm("geode_charm", "Geode Charm", Rarity.Uncommon, IconShape.Charm, PaletteColor.StoneDark, PaletteColor.Crystal, 50, new StatBlock { MiningFortune = 10, MiningSpeed = 5 }, "Crystals hide inside every rock.");
            Charm("beetle_brooch", "Beetle Brooch", Rarity.Uncommon, IconShape.Charm, PaletteColor.CrystalDeep, PaletteColor.Gold, 50, new StatBlock { Defense = 12 }, "A tiny shell, a big wall.");
            Charm("vampire_tooth", "Vampire Tooth", Rarity.Rare, IconShape.Charm, PaletteColor.Cream, PaletteColor.Hurt, 110, new StatBlock { Strength = 8, CritDamage = 10 }, "It bites back.");
            Charm("prismatic_prism", "Prismatic Prism", Rarity.Rare, IconShape.Gem, PaletteColor.Portal, PaletteColor.Crystal, 130, new StatBlock { CritChance = 4, CritDamage = 15 }, "Splits every hit into a rainbow.");
            Charm("titan_ring", "Titan Ring", Rarity.Epic, IconShape.Ring, PaletteColor.StoneDark, PaletteColor.Gold, 300, new StatBlock { Health = 40, Defense = 25, Strength = 10 }, "Forged around a Gemheart.");
            Charm("ember_heart", "Ember Heart", Rarity.Rare, IconShape.Charm, PaletteColor.Hurt, PaletteColor.Ember, 160, new StatBlock { Strength = 12, CritDamage = 12 }, "Drops only in Heated dungeons.");
            Charm("hellfire_sigil", "Hellfire Sigil", Rarity.Legendary, IconShape.Charm, PaletteColor.Black, PaletteColor.Ember, 900, new StatBlock { Strength = 25, CritDamage = 30, CritChance = 5 }, "Drops only at Heat 8+.");
            Charm("frost_band", "Frost Band", Rarity.Uncommon, IconShape.Ring, PaletteColor.Ice, PaletteColor.Frost, 90, new StatBlock { Defense = 15, Health = 15 }, "Cool and calming.");
            Charm("snowflake_charm", "Snowflake Charm", Rarity.Uncommon, IconShape.Charm, PaletteColor.Snow, PaletteColor.Frost, 90, new StatBlock { Speed = 10, MagicFind = 3 }, "No two are the same.");
            Charm("wolf_tooth_necklace", "Wolf Tooth Necklace", Rarity.Rare, IconShape.Charm, PaletteColor.Cream, PaletteColor.WolfGrey, 200, new StatBlock { Strength = 15, CritChance = 4 }, "Proof of the hunt.");
            Charm("aurora_charm", "Aurora Charm", Rarity.Epic, IconShape.Gem, PaletteColor.Portal, PaletteColor.Frost, 450, new StatBlock { MagicFind = 10, CritDamage = 20 }, "Dances with light.");
            Charm("frozen_heart_amulet", "Frozen Heart Amulet", Rarity.Legendary, IconShape.Charm, PaletteColor.Frost, PaletteColor.IceDeep, 1500, new StatBlock { Health = 80, Defense = 40, Strength = 20 }, "Drops from the Glacier Titan.");
            Charm("apex_crown", "Apex Crown", Rarity.Legendary, IconShape.Ring, PaletteColor.Black, PaletteColor.Frost, 25000,
                new StatBlock { Strength = 50, CritDamage = 50, CritChance = 10, MagicFind = 20, Health = 100 }, "Drops only at the Apex. Worn by whoever is still standing.");
            Charm("abyssal_eye", "Abyssal Eye", Rarity.Legendary, IconShape.Ring, PaletteColor.Black, PaletteColor.Portal, 900, new StatBlock { MagicFind = 15, CritChance = 5 }, "Drops only on Nightmare. It's watching.");
        }

        static void Egg(string id, string name, Rarity rarity, PaletteColor color, PaletteColor accent, string description)
        {
            var d = Add(id, name, rarity, IconShape.Egg, color, accent, 50 * (1 + (int)rarity * (int)rarity), description + " Hatch it in the Pets menu (P).");
            d.Category = ItemCategory.PetEgg;
            d.MaxStack = 1000;
        }

        static string SpecialText(WeaponSpecial s)
        {
            switch (s)
            {
                case WeaponSpecial.Lifesteal: return "Ability: Lifesteal. Melee hits heal you for 6% of the damage dealt.";
                case WeaponSpecial.Burn: return "Ability: Burn. Melee hits set enemies on fire (3 ticks of 12% damage).";
                case WeaponSpecial.Execute: return "Ability: Execute. +75% damage to enemies under 30% health.";
                case WeaponSpecial.Frostbite: return "Ability: Frostbite. Melee hits slow enemies by 40% for 2 seconds.";
                default: return null;
            }
        }

        static ItemDefinition Weapon(string id, string name, Rarity rarity, string type, PaletteColor handle, PaletteColor blade, int value, float scale,
            StatBlock stats, string description, WeaponSpecial special = WeaponSpecial.None)
        {
            var d = Gear(id, name, rarity, EquipSlot.Weapon, type, null, IconShape.Blade, handle, blade, value, stats, description);
            d.BladeColor = blade;
            d.BladeScale = scale;
            d.Special = special;
            d.Ability = SpecialText(special);
            return d;
        }

        static void Charm(string id, string name, Rarity rarity, IconShape shape, PaletteColor color, PaletteColor accent, int value, StatBlock stats, string description) =>
            Gear(id, name, rarity, EquipSlot.Accessory, "ACCESSORY", null, shape, color, accent, value, stats, description);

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
            d.MaxStack = 1000;
            _items[id] = d;
            return d;
        }
    }
}
