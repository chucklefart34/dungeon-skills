using DungeonSkills.CameraRig;
using DungeonSkills.Core;
using DungeonSkills.Enemies;
using DungeonSkills.Player;
using DungeonSkills.Visual;
using UnityEngine;

namespace DungeonSkills.Combat
{
    /// <summary>A telegraphed explosion that hurts the player after a short delay (Heat curse: Volatile).</summary>
    public class DelayedBlast : MonoBehaviour
    {
        float _radius, _damage, _delay, _t;
        Transform _ring;

        public static void Spawn(Vector3 position, float radius, float damage, float delay)
        {
            var go = new GameObject("VolatileBlast");
            go.transform.position = position + Vector3.up * 0.05f;
            var b = go.AddComponent<DelayedBlast>();
            b._radius = radius;
            b._damage = damage;
            b._delay = delay;
            var ring = SceneUtil.MeshObject("Ring", EnemyLibrary.TelegraphRing(), go.transform, Vector3.zero, 0f, 1f, LowPolyMaterials.Glow, false);
            b._ring = ring.transform;
            b._ring.localScale = Vector3.one * 0.2f;
        }

        void Update()
        {
            _t += Time.deltaTime;
            float k = Mathf.Clamp01(_t / _delay);
            _ring.localScale = Vector3.one * Mathf.Lerp(0.2f, _radius, k);
            if (_t < _delay) return;

            Sfx.Play(SfxId.Explosion, 0.7f, 1.2f);
            Shard.Burst(transform.position + Vector3.up * 0.4f, PaletteColor.Ember, 14, 6f);
            if (IsoCameraRig.Instance != null) IsoCameraRig.Instance.Shake(0.25f);
            var player = PlayerController.Instance;
            if (player != null && !player.IsDead)
            {
                Vector3 d = player.transform.position - transform.position;
                d.y = 0f;
                if (d.magnitude <= _radius)
                    player.Health.TakeDamage(new DamageInfo { Amount = _damage, SourcePosition = transform.position, Knockback = 10f, Source = gameObject });
            }
            Destroy(gameObject);
        }
    }
}
