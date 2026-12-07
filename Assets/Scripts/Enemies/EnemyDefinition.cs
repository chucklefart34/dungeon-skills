using DungeonSkills.Items;
using DungeonSkills.Visual;
using UnityEngine;

namespace DungeonSkills.Enemies
{
    public enum EnemyBehavior
    {
        /// <summary>Closes in, telegraphs, then lunges.</summary>
        MeleeLunge,
        /// <summary>Keeps its distance and fires telegraphed projectiles.</summary>
        RangedShooter,
        /// <summary>Elite: alternates a ground-slam (telegraphed circle) with a projectile volley. Never staggers.</summary>
        Boss
    }

    /// <summary>
    /// Data for one enemy type. Stored as a ScriptableObject so enemies can become assets
    /// edited in the Inspector later. For now <see cref="EnemyLibrary"/> builds them in code.
    /// New enemy = new definition + a model; the AI is shared.
    /// </summary>
    [CreateAssetMenu(menuName = "Dungeon Skills/Enemy Definition")]
    public class EnemyDefinition : ScriptableObject
    {
        public string Id;
        public string DisplayName;
        public EnemyBehavior Behavior;
        public string ModelId;

        [Header("Stats")]
        public float MaxHealth = 30f;
        public float Damage = 8f;
        public float MoveSpeed = 3f;
        [Range(0f, 1f)] public float KnockbackResist;

        [Header("AI")]
        public float AggroRange = 8f;
        public float AttackRange = 2.2f;
        public float PreferredRange;
        public float WindupTime = 0.5f;
        public float AttackCooldown = 1.5f;
        public float LungeSpeed = 10f;
        public float LungeTime = 0.28f;
        public float ProjectileSpeed = 9f;

        [Header("Body")]
        public float Radius = 0.5f;
        public float Height = 1f;
        public float BarHeight = 1.4f;
        public PaletteColor BurstColor = PaletteColor.Slime;

        public string ProjectileId = "crystal";
        public int VolleyCount = 1;
        public float VolleySpread;
        public float SlamRadius = 3.2f;

        [Header("Rewards")]
        public float Xp = 5f;
        public bool IsBoss;
        public LootTable Loot = new LootTable();
    }
}
