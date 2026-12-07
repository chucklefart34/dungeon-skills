using DungeonSkills.Progression;

namespace DungeonSkills.Player
{
    public enum AnimalAbility { Pounce, ShellUp, Gulp, EggBomb }

    /// <summary>
    /// A playable animal. Each one leans hard into one playstyle (and one skill) so the
    /// choice is easy to read: how you like to play decides which animal fits.
    /// </summary>
    public class AnimalDefinition
    {
        public string Id;
        public string Name;
        public string Playstyle;
        public string Description;
        public string AbilityName;
        public string AbilityDescription;
        public AnimalAbility Ability;
        public float AbilityCooldown;
        public SkillType FavoredSkill;

        // Stat multipliers.
        public float MoveSpeed = 1f;
        public float Damage = 1f;
        public float MaxHealth = 1f;
        public float DamageTaken = 1f;
        public float AttackSpeed = 1f;
        public float DodgeCooldown = 1f;
        public float MiningSpeed = 1f;
        public float LootMagnet = 1f;
        public float RareFind = 1f;
        public float CoinFind = 1f;
        /// <summary>Throws eggs instead of swinging a sword.</summary>
        public bool RangedAttack;

        public const float FavoredXpBonus = 1.25f;
    }

    public static class AnimalLibrary
    {
        public static readonly AnimalDefinition Rabbit = new AnimalDefinition
        {
            Id = "rabbit", Name = "Rabbit", Playstyle = "Brawler  -  Combat",
            Description = "Fast and hard-hitting up close, but fragile. For players who want to fight everything.",
            AbilityName = "Pounce", Ability = AnimalAbility.Pounce, AbilityCooldown = 6f,
            AbilityDescription = "Leap onto the nearest enemy and slam the ground for double damage around you.",
            FavoredSkill = SkillType.Combat,
            MoveSpeed = 1.2f, Damage = 1.15f, MaxHealth = 0.9f, AttackSpeed = 1.2f, DodgeCooldown = 0.65f
        };

        public static readonly AnimalDefinition Turtle = new AnimalDefinition
        {
            Id = "turtle", Name = "Turtle", Playstyle = "Tank Miner  -  Mining",
            Description = "Slow, but very hard to take down, and mines quickly. Great for deep, dangerous Mining runs.",
            AbilityName = "Shell Up", Ability = AnimalAbility.ShellUp, AbilityCooldown = 12f,
            AbilityDescription = "Hide in your shell for 2.5 s: immune to damage, heal 20% and knock nearby enemies away.",
            FavoredSkill = SkillType.Mining,
            MoveSpeed = 0.82f, MaxHealth = 1.6f, DamageTaken = 0.75f, MiningSpeed = 1.35f, AttackSpeed = 0.9f
        };

        public static readonly AnimalDefinition Pelican = new AnimalDefinition
        {
            Id = "pelican", Name = "Pelican", Playstyle = "Treasure Hunter  -  Treasure",
            Description = "Scoops up loot from far away and finds more rare drops and coins. Built for Treasure runs.",
            AbilityName = "Gulp", Ability = AnimalAbility.Gulp, AbilityCooldown = 14f,
            AbilityDescription = "Swallow every piece of loot within 15 m, then dash with a burst of speed.",
            FavoredSkill = SkillType.Treasure,
            Damage = 0.9f, LootMagnet = 3f, RareFind = 1.35f, CoinFind = 1.3f
        };

        public static readonly AnimalDefinition Chicken = new AnimalDefinition
        {
            Id = "chicken", Name = "Chicken", Playstyle = "Ranged Skirmisher  -  Dungeoneering",
            Description = "Throws eggs from a distance and flutters out of trouble. Low health: keep moving and clear rooms fast.",
            AbilityName = "Egg Bomb", Ability = AnimalAbility.EggBomb, AbilityCooldown = 7f,
            AbilityDescription = "Lob a giant egg that explodes for triple damage in a wide area.",
            FavoredSkill = SkillType.Dungeoneering,
            MoveSpeed = 1.1f, Damage = 0.85f, MaxHealth = 0.8f, DodgeCooldown = 0.6f, RangedAttack = true
        };

        public static readonly AnimalDefinition[] All = { Rabbit, Turtle, Pelican, Chicken };

        public static AnimalDefinition Get(string id)
        {
            foreach (var a in All) if (a.Id == id) return a;
            return null;
        }
    }
}
