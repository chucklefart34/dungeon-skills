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

            // Charms
            R("lucky_clover", RecipeCategory.Charms, 30, M("glowcap_spore", 4), M("slime_gel", 4)),
            R("slime_charm", RecipeCategory.Charms, 30, M("slime_core", 1), M("slime_gel", 6)),
            R("bat_charm", RecipeCategory.Charms, 60, M("bat_wing", 8)),
            R("miners_lamp", RecipeCategory.Charms, 70, M("copper_ore", 6), M("glowcap_spore", 5)),
            R("crystal_lens", RecipeCategory.Charms, 150, M("crystal_shard", 10), M("gold_nugget", 1)),
            R("golem_ring", RecipeCategory.Charms, 160, M("golem_fragment", 4), M("crystal_shard", 4)),
            R("gold_ring", RecipeCategory.Charms, 200, M("gold_nugget", 5)),

            // Tools
            R("old_pickaxe", RecipeCategory.Tools, 5),
            R("copper_pickaxe", RecipeCategory.Tools, 30, M("copper_ore", 6)),
            R("iron_pickaxe", RecipeCategory.Tools, 100, M("iron_ore", 6), M("crystal_shard", 4)),
            R("gilded_pickaxe", RecipeCategory.Tools, 250, M("gold_nugget", 3), M("prismatic_shard", 1), M("golem_fragment", 3)),
            R("voidsteel_pickaxe", RecipeCategory.Tools, 550, M("void_essence", 2), M("gold_nugget", 5)),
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
