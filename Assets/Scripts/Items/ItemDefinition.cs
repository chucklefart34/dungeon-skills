using DungeonSkills.Visual;
using UnityEngine;

namespace DungeonSkills.Items
{
    public enum Rarity { Common, Uncommon, Rare, Epic, Legendary }

    public enum ItemCategory { Material, Consumable, Equipment, Key, PetEgg }

    /// <summary>Which procedural icon / pickup model to use until real art exists.</summary>
    public enum IconShape { Blob, Gem, Orb, Coin, Chunk, Ingot, Wing, Spore, Blade, Helmet, Chestplate, Boot, Ring, Charm, Pickaxe, Egg }

    public enum WeaponSpecial { None, Shockwave, Lifesteal, Burn, Execute, Frostbite }

    /// <summary>
    /// Static data for one kind of item. Every item should have a clear purpose
    /// (crafting input, consumable, gear...). Items in your bag are <see cref="ItemStack"/>s
    /// that point at a definition.
    /// </summary>
    [CreateAssetMenu(menuName = "Dungeon Skills/Item Definition")]
    public class ItemDefinition : ScriptableObject
    {
        public string Id;
        public string DisplayName;
        [TextArea] public string Description;
        public Rarity Rarity;
        public ItemCategory Category;
        public int MaxStack = 1000;
        public int SellValue = 1;

        [Header("Gear (Category = Equipment)")]
        public EquipSlot Slot = EquipSlot.None;
        public StatBlock Stats = new StatBlock();
        public string SetId;
        public WeaponSpecial Special;
        public PaletteColor BladeColor = PaletteColor.Metal;
        public float BladeScale = 1f;
        /// <summary>Shown in the tooltip footer, e.g. "SWORD", "HELMET", "ACCESSORY".</summary>
        public string TypeName = "MATERIAL";
        /// <summary>Optional extra tooltip line (abilities, set info).</summary>
        public string Ability;

        public bool IsGear => Slot != EquipSlot.None;
        public bool IsWeapon => Slot == EquipSlot.Weapon;
        public bool IsTool => Slot == EquipSlot.Tool;

        [Header("Placeholder visuals")]
        public IconShape Shape;
        public PaletteColor Color = PaletteColor.Stone;
        public PaletteColor Accent = PaletteColor.White;
    }

    public static class RarityInfo
    {
        public static string Hex(Rarity r) => ColorUtility.ToHtmlStringRGB(UiColor(r));

        public static Color UiColor(Rarity r)
        {
            switch (r)
            {
                case Rarity.Uncommon: return new Color(0.45f, 0.92f, 0.42f);
                case Rarity.Rare: return new Color(0.36f, 0.62f, 1f);
                case Rarity.Epic: return new Color(0.76f, 0.46f, 1f);
                case Rarity.Legendary: return new Color(1f, 0.76f, 0.22f);
                default: return new Color(0.86f, 0.86f, 0.86f);
            }
        }

        /// <summary>Palette colour for the glowing loot beam (Common has none).</summary>
        public static PaletteColor BeamColor(Rarity r)
        {
            switch (r)
            {
                case Rarity.Uncommon: return PaletteColor.Slime;
                case Rarity.Rare: return PaletteColor.CrystalDeep;
                case Rarity.Epic: return PaletteColor.Portal;
                case Rarity.Common: return PaletteColor.White;
                default: return PaletteColor.Gold;
            }
        }
    }
}
