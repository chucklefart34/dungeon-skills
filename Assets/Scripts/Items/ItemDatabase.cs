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
                "Only found on Hard difficulty or above. Powers the strongest forge upgrades.");
            Add("abyssal_core", "Abyssal Core", Rarity.Legendary, IconShape.Orb, PaletteColor.Black, PaletteColor.Hurt, 400,
                "Only found on Nightmare. Pulses like a heartbeat.");
            Add("gemheart", "Gemheart", Rarity.Epic, IconShape.Gem, PaletteColor.Hurt, PaletteColor.Gold, 150,
                "The core of a Gemheart Golem. Required for the finest forge work.");

            var blade = Add("heartsplitter", "Heartsplitter", Rarity.Legendary, IconShape.Blade, PaletteColor.Gold, PaletteColor.Crystal, 600,
                "A rare drop from the Gemheart Golem. 52 damage, +20% crit chance. Every third swing releases a crystal shockwave.");
            blade.Category = ItemCategory.Equipment;
            blade.MaxStack = 1;
            blade.WeaponDamage = 52f;
            blade.WeaponCrit = 0.2f;
            blade.Special = WeaponSpecial.Shockwave;
            blade.BladeColor = PaletteColor.Crystal;
            blade.BladeScale = 1.35f;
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
