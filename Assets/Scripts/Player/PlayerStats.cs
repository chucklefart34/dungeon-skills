namespace DungeonSkills.Player
{
    /// <summary>
    /// The player's combat numbers, kept as plain data (no Unity objects) so they can be
    /// saved, shown in UI, modified by gear and skills later, and synced in multiplayer.
    /// </summary>
    [System.Serializable]
    public class PlayerStats
    {
        public float MaxHealth = 100f;
        public float Damage = 12f;
        public float CritChance = 0.12f;
        public float CritMultiplier = 1.75f;
        public float MoveSpeed = 6.5f;
        /// <summary>Flat damage reduction curve: taken = raw * 100 / (100 + Defense).</summary>
        public float Defense = 0f;
        public float MagicFind;
        public float MiningFortune;
        /// <summary>Health regenerated per second after a few seconds without taking damage.</summary>
        public float OutOfCombatRegen = 8f;
        /// <summary>Multiplies swing speed (1.2 = 20% faster attacks).</summary>
        public float AttackSpeed = 1f;
        /// <summary>Basic attack throws eggs instead of swinging (Chicken).</summary>
        public bool Ranged;
        /// <summary>Special effect of the equipped weapon.</summary>
        public Items.WeaponSpecial Special = Items.WeaponSpecial.None;

        public float ReduceIncoming(float raw) => raw * 100f / (100f + System.Math.Max(0f, Defense));
    }
}
