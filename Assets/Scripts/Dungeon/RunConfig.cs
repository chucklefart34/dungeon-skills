using DungeonSkills.Items;
using DungeonSkills.Progression;

namespace DungeonSkills.Dungeon
{
    /// <summary>What the player wants out of a run. Changes the dungeon's contents, not just percentages.</summary>
    public enum RunFocus { Balanced, Combat, Mining, Treasure }

    public enum Difficulty { Normal, Hard, Nightmare }

    /// <summary>The choices made on the run setup screen.</summary>
    public class RunConfig
    {
        public RunFocus Focus = RunFocus.Balanced;
        public Difficulty Difficulty = Difficulty.Normal;
        /// <summary>Heat level and its rolled curses (null = Heat 0).</summary>
        public HeatState Heat;
        /// <summary>Which dungeon (chosen on the setup screen).</summary>
        public DungeonDefinition Dungeon;

        public FocusInfo FocusData => FocusInfo.Get(Focus);
        public DifficultyInfo DifficultyData => DifficultyInfo.Get(Difficulty);
    }

    public class FocusInfo
    {
        public RunFocus Focus;
        public string Name;
        public string Description;
        public SkillType? Skill;

        static readonly FocusInfo[] All =
        {
            new FocusInfo { Focus = RunFocus.Balanced, Name = "Balanced", Description = "A bit of everything. The classic run.", Skill = null },
            new FocusInfo { Focus = RunFocus.Combat, Name = "Combat", Description = "Packed with monsters. Few ore deposits.\n+50% Combat XP", Skill = SkillType.Combat },
            new FocusInfo { Focus = RunFocus.Mining, Name = "Mining", Description = "Rich veins in every room, rare ore shows up earlier, fewer monsters.\n+50% Mining XP", Skill = SkillType.Mining },
            new FocusInfo { Focus = RunFocus.Treasure, Name = "Treasure", Description = "Chests in most rooms, plus a guarded treasure vault.\n+50% Treasure Hunting XP", Skill = SkillType.Treasure },
        };

        public static FocusInfo Get(RunFocus f) => All[(int)f];
    }

    public class DifficultyInfo
    {
        public Difficulty Difficulty;
        public string Name;
        public int EntryCost;
        public int RequiredDungeoneering;
        public float HealthMult = 1f, DamageMult = 1f;
        public int ExtraEnemies;
        public float LootChanceMult = 1f, CoinMult = 1f, XpMult = 1f;
        public float BossChance;
        public LootTable EnemyExtras, ChestExtras;
        public string Rewards;

        static readonly DifficultyInfo[] All =
        {
            new DifficultyInfo
            {
                Difficulty = Difficulty.Normal, Name = "Normal", EntryCost = 15, BossChance = 0.1f,
                Rewards = "Standard drops. 10% elite chance."
            },
            new DifficultyInfo
            {
                Difficulty = Difficulty.Hard, Name = "Hard", EntryCost = 40, RequiredDungeoneering = SkillInfo.HardLevel,
                HealthMult = 1.6f, DamageMult = 1.4f, ExtraEnemies = 1, LootChanceMult = 1.3f, CoinMult = 1.8f, XpMult = 1.6f, BossChance = 0.2f,
                EnemyExtras = new LootTable().Item("void_essence", 0.02f).Item("voidreaver", 0.002f).Item("void_talisman", 0.002f),
                ChestExtras = new LootTable().Item("void_essence", 0.15f).Item("voidreaver", 0.02f).Item("void_talisman", 0.02f)
                    .Item("void_helmet", 0.015f).Item("void_boots", 0.015f),
                Rewards = "Tougher enemies. +30% drops, x1.8 coins, x1.6 XP. Void Essence. 20% elite chance."
            },
            new DifficultyInfo
            {
                Difficulty = Difficulty.Nightmare, Name = "Nightmare", EntryCost = 90, RequiredDungeoneering = SkillInfo.NightmareLevel,
                HealthMult = 2.4f, DamageMult = 1.9f, ExtraEnemies = 2, LootChanceMult = 1.7f, CoinMult = 3f, XpMult = 2.4f, BossChance = 0.35f,
                EnemyExtras = new LootTable().Item("void_essence", 0.04f).Item("abyssal_core", 0.006f).Item("voidreaver", 0.004f).Item("void_talisman", 0.004f)
                    .Item("abyssal_reaper", 0.001f).Item("abyssal_eye", 0.001f).Item("void_helmet", 0.002f).Item("void_chest", 0.0015f).Item("void_boots", 0.002f),
                ChestExtras = new LootTable().Item("void_essence", 0.3f).Item("abyssal_core", 0.05f).Item("voidreaver", 0.04f).Item("void_talisman", 0.04f)
                    .Item("abyssal_reaper", 0.01f).Item("abyssal_eye", 0.01f).Item("void_chest", 0.02f),
                Rewards = "Brutal enemies. +70% drops, x3 coins, x2.4 XP. Abyssal Cores. 35% elite chance."
            },
        };

        public static DifficultyInfo Get(Difficulty d) => All[(int)d];

        public bool Unlocked(PlayerProfile p) => p.SkillLevel(SkillType.Dungeoneering) >= RequiredDungeoneering;
    }
}
