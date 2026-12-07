using System;
using System.Collections.Generic;
using UnityEngine;

namespace DungeonSkills.Combat
{
    public enum Team { Player, Enemy, Neutral }

    /// <summary>Everything a hit needs to carry. Later: damage type, element, status effects.</summary>
    public struct DamageInfo
    {
        public float Amount;
        public bool Crit;
        public Vector3 SourcePosition;
        public float Knockback;
        public GameObject Source;
    }

    /// <summary>
    /// Hit points for anything that can be damaged: player, enemies, dummies, breakable
    /// objects. Other systems react through events instead of being called directly.
    /// </summary>
    public class Health : MonoBehaviour
    {
        public static readonly List<Health> All = new List<Health>();

        /// <summary>Fired for every successful hit on any Health (used for damage numbers).</summary>
        public static event Action<Health, DamageInfo> AnyDamaged;

        public Team Team = Team.Neutral;
        public float Max = 100f;
        /// <summary>Height above the pivot where health bars and damage numbers appear.</summary>
        public float BarHeight = 1.6f;
        public bool Invulnerable;
        /// <summary>Multiplies all incoming damage (e.g. Turtle 0.75).</summary>
        public float DamageTakenMult = 1f;

        public float Current { get; private set; }
        public float LastDamageTime { get; private set; } = -999f;
        public bool IsDead => Current <= 0f;
        public float Fraction => Max > 0f ? Current / Max : 0f;

        public event Action<DamageInfo> Damaged;
        public event Action Died;

        void Awake() => Current = Max;
        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        public void SetMax(float max, bool refill = true)
        {
            Max = Mathf.Max(1f, max);
            Current = refill ? Max : Mathf.Min(Current, Max);
        }

        public bool TakeDamage(DamageInfo info)
        {
            if (IsDead || Invulnerable || info.Amount <= 0f) return false;
            info.Amount = Mathf.Max(1f, Mathf.Round(info.Amount * DamageTakenMult));
            Current = Mathf.Max(0f, Current - info.Amount);
            LastDamageTime = Time.time;
            Damaged?.Invoke(info);
            AnyDamaged?.Invoke(this, info);
            if (Current <= 0f) Died?.Invoke();
            return true;
        }

        public void Heal(float amount)
        {
            if (IsDead || amount <= 0f) return;
            Current = Mathf.Min(Max, Current + amount);
        }

        public void Revive() => Current = Max;

        /// <summary>Sets health to a fraction of max without counting as damage (e.g. after max health changes).</summary>
        public void SetFraction(float fraction)
        {
            if (IsDead) return;
            Current = Mathf.Clamp(Max * fraction, 1f, Max);
        }
    }
}
