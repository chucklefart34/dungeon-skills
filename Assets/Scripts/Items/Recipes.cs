using System.Collections.Generic;

namespace DungeonSkills.Items
{
    public enum RecipeCategory { Weapons, Armour, Charms, Tools }

    /// <summary>
    /// A Forge recipe: coins plus materials for one piece of gear. The result's star rating
    /// comes from the rhythm minigame played while forging it.
    /// </summary>
    public class Recipe
    {
        public struct Material
        {
            public string ItemId;
            public int Count;
            public Material(string id, int count) { ItemId = id; Count = count; }
            public ItemDefinition Item => ItemDatabase.Get(ItemId);
        }

        public string ResultId;
        public RecipeCategory Category;
        public int Coins;
        public Material[] Materials;

        public ItemDefinition Result => ItemDatabase.Get(ResultId);
    }

    public static class Recipes
    {
        static Recipe R(string id, RecipeCategory cat, int coins, params Recipe.Material[] mats) =>
            new Recipe { ResultId = id, Category = cat, Coins = coins, Materials = mats };

        static Recipe.Material M(string id, int count) => new Recipe.Material(id, count);

        public static readonly List<Recipe> All = new List<Recipe>
        {
            // Weapons
            R("wooden_sword", RecipeCategory.Weapons, 5),
            R("copper_sword", RecipeCategory.Weapons, 40, M("copper_ore", 8)),
            R("iron_sword", RecipeCategory.Weapons, 120, M("iron_ore", 8), M("crystal_shard", 3)),
            R("prismatic_blade", RecipeCategory.Weapons, 300, M("iron_ore", 6), M("gold_nugget", 4), M("prismatic_shard", 2)),
            R("voidsteel_sword", RecipeCategory.Weapons, 650, M("void_essence", 3), M("gemheart", 1), M("iron_ore", 10)),
            R("copper_dagger", RecipeCategory.Weapons, 35, M("copper_ore", 6), M("bat_wing", 2)),
            R("iron_greatsword", RecipeCategory.Weapons, 160, M("iron_ore", 12), M("golem_fragment", 2)),
            R("crystal_rapier", RecipeCategory.Weapons, 260, M("crystal_shard", 14), M("prismatic_shard", 1), M("iron_ore", 4)),
            R("gilded_cutlass", RecipeCategory.Weapons, 280, M("gold_nugget", 6), M("iron_ore", 6)),
            R("vampiric_fang", RecipeCategory.Weapons, 300, M("bat_wing", 20), M("slime_core", 3), M("prismatic_shard", 1)),
            R("cinderblade", RecipeCategory.Weapons, 600, M("cinder_shard", 12), M("iron_ore", 10), M("infernal_ember", 2)),
            R("executioner", RecipeCategory.Weapons, 700, M("golem_fragment", 8), M("gemheart", 1), M("void_essence", 2)),
            R("frostbite_saber", RecipeCategory.Weapons, 500, M("frost_shard", 25), M("glacite_ore", 8)),
            R("glacial_greataxe", RecipeCategory.Weapons, 1100, M("glacite_ore", 20), M("permafrost_core", 2), M("wolf_pelt", 10)),
            R("aurora_blade", RecipeCategory.Weapons, 2600, M("aurora_crystal", 12), M("frozen_heart", 1), M("permafrost_core", 3)),
            R("infernal_greatsword", RecipeCategory.Weapons, 1500, M("hellstone", 3), M("infernal_ember", 6), M("abyssal_core", 1)),

            // Armour (sets: wear all three for the bonus)
            R("slime_helmet", RecipeCategory.Armour, 25, M("slime_gel", 6), M("bat_wing", 2)),
            R("slime_chest", RecipeCategory.Armour, 35, M("slime_gel", 10), M("bat_wing", 3)),
            R("slime_boots", RecipeCategory.Armour, 25, M("slime_gel", 6), M("bat_wing", 2)),
            R("miner_helmet", RecipeCategory.Armour, 60, M("copper_ore", 8), M("glowcap_spore", 3)),
            R("miner_chest", RecipeCategory.Armour, 80, M("copper_ore", 12), M("iron_ore", 3)),
            R("miner_boots", RecipeCategory.Armour, 60, M("copper_ore", 8), M("bat_wing", 3)),
            R("golem_helmet", RecipeCategory.Armour, 160, M("golem_fragment", 3), M("iron_ore", 6)),
            R("golem_chest", RecipeCategory.Armour, 220, M("golem_fragment", 5), M("iron_ore", 10)),
            R("golem_boots", RecipeCategory.Armour, 160, M("golem_fragment", 3), M("iron_ore", 6)),
            R("crystal_helmet", RecipeCategory.Armour, 380, M("prismatic_shard", 2), M("crystal_shard", 12), M("gold_nugget", 2)),
            R("crystal_chest", RecipeCategory.Armour, 520, M("prismatic_shard", 3), M("crystal_shard", 18), M("void_essence", 1)),
            R("crystal_boots", RecipeCategory.Armour, 380, M("prismatic_shard", 2), M("crystal_shard", 12), M("gold_nugget", 2)),
            R("bat_helmet", RecipeCategory.Armour, 50, M("bat_wing", 8), M("slime_gel", 4)),
            R("bat_chest", RecipeCategory.Armour, 70, M("bat_wing", 12), M("slime_gel", 6)),
            R("bat_boots", RecipeCategory.Armour, 50, M("bat_wing", 8), M("copper_ore", 3)),
            R("spore_helmet", RecipeCategory.Armour, 50, M("glowcap_spore", 8), M("slime_core", 1)),
            R("spore_chest", RecipeCategory.Armour, 70, M("glowcap_spore", 12), M("slime_core", 1)),
            R("spore_boots", RecipeCategory.Armour, 50, M("glowcap_spore", 8), M("bat_wing", 2)),
            R("beetle_helmet", RecipeCategory.Armour, 140, M("beetle_carapace", 4), M("crystal_shard", 6)),
            R("beetle_chest", RecipeCategory.Armour, 200, M("beetle_carapace", 7), M("iron_ore", 6)),
            R("beetle_boots", RecipeCategory.Armour, 140, M("beetle_carapace", 4), M("crystal_shard", 6)),
            R("gilded_helmet", RecipeCategory.Armour, 200, M("gold_nugget", 4), M("iron_ore", 4)),
            R("gilded_chest", RecipeCategory.Armour, 280, M("gold_nugget", 6), M("iron_ore", 6), M("prismatic_shard", 1)),
            R("gilded_boots", RecipeCategory.Armour, 200, M("gold_nugget", 4), M("iron_ore", 4)),
            R("ember_helmet", RecipeCategory.Armour, 240, M("cinder_shard", 6), M("iron_ore", 6)),
            R("ember_chest", RecipeCategory.Armour, 320, M("cinder_shard", 10), M("iron_ore", 8)),
            R("ember_boots", RecipeCategory.Armour, 240, M("cinder_shard", 6), M("iron_ore", 6)),
            R("void_helmet", RecipeCategory.Armour, 480, M("void_essence", 2), M("prismatic_shard", 2), M("iron_ore", 8)),
            R("void_chest", RecipeCategory.Armour, 650, M("void_essence", 4), M("prismatic_shard", 3), M("golem_fragment", 4)),
            R("void_boots", RecipeCategory.Armour, 480, M("void_essence", 2), M("prismatic_shard", 2), M("bat_wing", 8)),
            R("frost_helmet", RecipeCategory.Armour, 350, M("frost_shard", 20), M("glacite_ore", 4)),
            R("frost_chest", RecipeCategory.Armour, 480, M("frost_shard", 30), M("glacite_ore", 6)),
            R("frost_boots", RecipeCategory.Armour, 350, M("frost_shard", 20), M("glacite_ore", 4)),
            R("wolf_helmet", RecipeCategory.Armour, 350, M("wolf_pelt", 10), M("frost_shard", 8)),
            R("wolf_chest", RecipeCategory.Armour, 480, M("wolf_pelt", 16), M("frost_shard", 10)),
            R("wolf_boots", RecipeCategory.Armour, 350, M("wolf_pelt", 10), M("frost_shard", 8)),
            R("aurora_helmet", RecipeCategory.Armour, 900, M("aurora_crystal", 5), M("glacite_ore", 10)),
            R("aurora_chest", RecipeCategory.Armour, 1300, M("aurora_crystal", 8), M("permafrost_core", 1), M("glacite_ore", 14)),
            R("aurora_boots", RecipeCategory.Armour, 900, M("aurora_crystal", 5), M("glacite_ore", 10)),
            R("glacier_helmet", RecipeCategory.Armour, 2200, M("frozen_heart", 1), M("permafrost_core", 3), M("aurora_crystal", 4)),
            R("glacier_chest", RecipeCategory.Armour, 3000, M("frozen_heart", 2), M("permafrost_core", 4), M("aurora_crystal", 6)),
            R("glacier_boots", RecipeCategory.Armour, 2200, M("frozen_heart", 1), M("permafrost_core", 3), M("aurora_crystal", 4)),
            R("infernal_helmet", RecipeCategory.Armour, 1100, M("hellstone", 2), M("infernal_ember", 3), M("cinder_shard", 10)),
            R("infernal_chest", RecipeCategory.Armour, 1500, M("hellstone", 3), M("infernal_ember", 5), M("abyssal_core", 1)),
            R("infernal_boots", RecipeCategory.Armour, 1100, M("hellstone", 2), M("infernal_ember", 3), M("cinder_shard", 10)),

            // Charms
            R("lucky_clover", RecipeCategory.Charms, 30, M("glowcap_spore", 4), M("slime_gel", 4)),
            R("slime_charm", RecipeCategory.Charms, 30, M("slime_core", 1), M("slime_gel", 6)),
            R("bat_charm", RecipeCategory.Charms, 60, M("bat_wing", 8)),
            R("miners_lamp", RecipeCategory.Charms, 70, M("copper_ore", 6), M("glowcap_spore", 5)),
            R("crystal_lens", RecipeCategory.Charms, 150, M("crystal_shard", 10), M("gold_nugget", 1)),
            R("golem_ring", RecipeCategory.Charms, 160, M("golem_fragment", 4), M("crystal_shard", 4)),
            R("gold_ring", RecipeCategory.Charms, 200, M("gold_nugget", 5)),
            R("copper_band", RecipeCategory.Charms, 25, M("copper_ore", 5)),
            R("spore_pouch", RecipeCategory.Charms, 25, M("glowcap_spore", 5), M("bat_wing", 1)),
            R("swift_feather", RecipeCategory.Charms, 70, M("bat_wing", 10), M("slime_core", 1)),
            R("geode_charm", RecipeCategory.Charms, 80, M("crystal_shard", 6), M("iron_ore", 4)),
            R("beetle_brooch", RecipeCategory.Charms, 80, M("beetle_carapace", 3), M("gold_nugget", 1)),
            R("vampire_tooth", RecipeCategory.Charms, 160, M("bat_wing", 12), M("slime_core", 2)),
            R("prismatic_prism", RecipeCategory.Charms, 220, M("prismatic_shard", 3), M("crystal_shard", 8)),
            R("frost_band", RecipeCategory.Charms, 200, M("frost_shard", 15), M("glacite_ore", 2)),
            R("snowflake_charm", RecipeCategory.Charms, 200, M("frost_shard", 15), M("wolf_pelt", 2)),
            R("wolf_tooth_necklace", RecipeCategory.Charms, 400, M("wolf_pelt", 12), M("gold_nugget", 3)),
            R("aurora_charm", RecipeCategory.Charms, 900, M("aurora_crystal", 6), M("prismatic_shard", 3)),
            R("titan_ring", RecipeCategory.Charms, 500, M("gemheart", 1), M("golem_fragment", 6), M("gold_nugget", 3)),

            // Tools
            R("old_pickaxe", RecipeCategory.Tools, 5),
            R("copper_pickaxe", RecipeCategory.Tools, 30, M("copper_ore", 6)),
            R("iron_pickaxe", RecipeCategory.Tools, 100, M("iron_ore", 6), M("crystal_shard", 4)),
            R("gilded_pickaxe", RecipeCategory.Tools, 250, M("gold_nugget", 3), M("prismatic_shard", 1), M("golem_fragment", 3)),
            R("crystal_pickaxe", RecipeCategory.Tools, 200, M("crystal_shard", 12), M("prismatic_shard", 1), M("iron_ore", 4)),
            R("voidsteel_pickaxe", RecipeCategory.Tools, 550, M("void_essence", 2), M("gold_nugget", 5)),
            R("glacite_pickaxe", RecipeCategory.Tools, 900, M("glacite_ore", 16), M("permafrost_core", 1)),
            R("aurora_pickaxe", RecipeCategory.Tools, 2400, M("aurora_crystal", 10), M("frozen_heart", 1), M("glacite_ore", 10)),
            R("infernal_pickaxe", RecipeCategory.Tools, 1300, M("hellstone", 2), M("infernal_ember", 4), M("gold_nugget", 6)),
        };

        public static IEnumerable<Recipe> In(RecipeCategory cat)
        {
            foreach (var r in All) if (r.Category == cat) yield return r;
        }

        public static Recipe For(string itemId)
        {
            foreach (var r in All) if (r.ResultId == itemId) return r;
            return null;
        }

        public static string CategoryName(RecipeCategory c) => c == RecipeCategory.Armour ? "Armour" : c.ToString();

        public static UiIcon CategoryIcon(RecipeCategory c)
        {
            switch (c)
            {
                case RecipeCategory.Weapons: return UiIcon.Damage;
                case RecipeCategory.Armour: return UiIcon.Defense;
                case RecipeCategory.Charms: return UiIcon.MagicFind;
                default: return UiIcon.Mining;
            }
        }
    }
}
