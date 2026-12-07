using System;
using DungeonSkills.Items;
using UnityEngine;

namespace DungeonSkills.Progression
{
    public enum SkillType { Combat, Mining, Treasure, Dungeoneering }

    /// <summary>
    /// Skill rules: XP curve, what each level gives, and what it unlocks. Every level gives a
    /// small permanent bonus, and some levels unlock content (ores, difficulties).
    /// </summary>
    public static class SkillInfo
    {
        public const int MaxLevel = 25;
        public static readonly SkillType[] All = { SkillType.Combat, SkillType.Mining, SkillType.Treasure, SkillType.Dungeoneering };

        // Unlocks.
        public const int IronLevel = 2;
        public const int GoldLevel = 5;
        public const int HardLevel = 3;
        public const int NightmareLevel = 6;

        public static string Name(SkillType s) => s == SkillType.Treasure ? "Treasure Hunting" : s.ToString();

        public static Color UiColor(SkillType s)
        {
            switch (s)
            {
                case SkillType.Combat: return new Color(1f, 0.45f, 0.4f);
                case SkillType.Mining: return new Color(0.85f, 0.6f, 0.35f);
                case SkillType.Treasure: return new Color(1f, 0.82f, 0.3f);
                default: return new Color(0.65f, 0.55f, 1f);
            }
        }

        /// <summary>XP needed to go from <paramref name="level"/> to the next level.</summary>
        public static int XpToNext(int level) => Mathf.RoundToInt(50f + 40f * Mathf.Pow(level, 1.5f));

        public static int LevelFromXp(int totalXp, out int intoLevel, out int needed)
        {
            int level = 0;
            int xp = totalXp;
            while (level < MaxLevel && xp >= XpToNext(level))
            {
                xp -= XpToNext(level);
                level++;
            }
            intoLevel = xp;
            needed = level < MaxLevel ? XpToNext(level) : 0;
            return level;
        }

        // ------------------------------------------------------------ Bonuses

        public static float CombatDamageMult(int l) => 1f + 0.03f * l;
        public static float CombatCritBonus(int l) => 0.005f * l;
        public static float MiningSpeedMult(int l) => Mathf.Max(0.6f, 1f - 0.02f * l);
        public static float MiningFortune(int l) => 0.06f * l;
        public static float TreasureCoinMult(int l) => 1f + 0.06f * l;
        public static float TreasureMagicFind(int l) => 1f + 0.04f * l;
        public static float DungeoneeringXpMult(int l) => 1f + 0.02f * l;
        public static float DungeoneeringExtractBonus(int l) => 1f + 0.03f * l;

        public static string Perks(SkillType s, int l)
        {
            switch (s)
            {
                case SkillType.Combat:
                    return $"+{(CombatDamageMult(l) - 1f) * 100f:0}% damage, +{CombatCritBonus(l) * 100f:0.#}% crit chance";
                case SkillType.Mining:
                    return $"{(1f - MiningSpeedMult(l)) * 100f:0}% faster mining, {MiningFortune(l) * 100f:0}% chance for extra ore";
                case SkillType.Treasure:
                    return $"+{(TreasureCoinMult(l) - 1f) * 100f:0}% coins, +{(TreasureMagicFind(l) - 1f) * 100f:0}% rare drop chance";
                default:
                    return $"+{(DungeoneeringXpMult(l) - 1f) * 100f:0}% XP in all skills, +{(DungeoneeringExtractBonus(l) - 1f) * 100f:0}% extraction coins";
            }
        }

        public static string NextUnlock(SkillType s, int l)
        {
            switch (s)
            {
                case SkillType.Mining:
                    if (l < IronLevel) return $"Level {IronLevel}: mine Iron Deposits";
                    if (l < GoldLevel) return $"Level {GoldLevel}: mine Gold Veins";
                    return "All ores unlocked";
                case SkillType.Dungeoneering:
                    if (l < HardLevel) return $"Level {HardLevel}: Hard difficulty";
                    if (l < NightmareLevel) return $"Level {NightmareLevel}: Nightmare difficulty";
                    return "All difficulties unlocked";
                case SkillType.Combat:
                    return "Every level: more damage and crit";
                default:
                    return "Every level: more coins and rare drops";
            }
        }

        public static string HowToTrain(SkillType s)
        {
            switch (s)
            {
                case SkillType.Combat: return "Defeat enemies";
                case SkillType.Mining: return "Break ore deposits";
                case SkillType.Treasure: return "Open chests";
                default: return "Clear rooms and extract from dungeons";
            }
        }
    }

    /// <summary>XP multipliers for the current area, set by a dungeon run (focus + difficulty).</summary>
    public class RunContext
    {
        public static RunContext Current;

        public SkillType? Focus;
        public float FocusXpMult = 1.5f;
        public float DifficultyXpMult = 1f;
    }

    /// <summary>Hands out skill XP, applying focus, difficulty and Dungeoneering bonuses.</summary>
    public static class SkillRewards
    {
        /// <summary>Fired with (skill, xp gained, levels gained).</summary>
        public static event Action<SkillType, int, int> XpGained;

        public static void Grant(SkillType skill, float baseXp)
        {
            var profile = PlayerProfile.Current;
            if (profile == null || baseXp <= 0f) return;
            float mult = SkillInfo.DungeoneeringXpMult(profile.SkillLevel(SkillType.Dungeoneering));
            var ctx = RunContext.Current;
            if (ctx != null)
            {
                mult *= ctx.DifficultyXpMult;
                if (ctx.Focus == skill) mult *= ctx.FocusXpMult;
            }
            if (profile.FavoredSkill == skill) mult *= 1.25f;
            int xp = Mathf.Max(1, Mathf.RoundToInt(baseXp * mult));
            int levels = profile.AddSkillXp(skill, xp);
            XpGained?.Invoke(skill, xp, levels);
        }
    }
}
