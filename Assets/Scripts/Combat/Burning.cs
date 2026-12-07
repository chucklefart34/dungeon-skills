using DungeonSkills.Visual;
using UnityEngine;

namespace DungeonSkills.Combat
{
    /// <summary>Damage over time from Burn weapons: one tick per second. Reapplying refreshes it.</summary>
    public class Burning : MonoBehaviour
    {
        Health _health;
        float _tickDamage, _timer;
        int _ticks;

        public static void Apply(Health target, float tickDamage, int ticks)
        {
            var b = target.GetComponent<Burning>();
            if (b == null) b = target.gameObject.AddComponent<Burning>();
            b._health = target;
            b._tickDamage = Mathf.Max(b._tickDamage, tickDamage);
            b._ticks = Mathf.Max(b._ticks, ticks);
            if (b._timer <= 0f) b._timer = 1f;
        }

        void Update()
        {
            if (_health == null || _health.IsDead || _ticks <= 0) { Destroy(this); return; }
            _timer -= Time.deltaTime;
            if (_timer > 0f) return;
            _timer = 1f;
            _ticks--;
            Shard.Burst(transform.position + Vector3.up * 0.6f, PaletteColor.Ember, 4, 2.5f, 0.6f);
            _health.TakeDamage(new DamageInfo { Amount = Mathf.Max(1f, Mathf.Round(_tickDamage)), SourcePosition = transform.position, Knockback = 0f, Source = null });
        }
    }
}
