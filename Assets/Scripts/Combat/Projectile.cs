using System.Collections.Generic;
using DungeonSkills.Visual;
using UnityEngine;

namespace DungeonSkills.Combat
{
    /// <summary>A simple straight-flying projectile that damages the opposite team.</summary>
    public class Projectile : MonoBehaviour
    {
        Vector3 _velocity;
        float _life = 3f;
        float _damage;
        Team _team;
        GameObject _owner;
        const float Radius = 0.3f;

        bool _crit;
        PaletteColor _burst = PaletteColor.Crystal;

        public static Projectile Spawn(Mesh mesh, Vector3 position, Vector3 direction, float speed, float damage, Team team, GameObject owner)
            => Spawn(mesh, position, direction, speed, damage, team, owner, false, true, PaletteColor.Crystal);

        public static Projectile Spawn(Mesh mesh, Vector3 position, Vector3 direction, float speed, float damage, Team team, GameObject owner,
            bool crit, bool glow, PaletteColor burst)
        {
            direction.y = 0f;
            direction.Normalize();
            var go = SceneUtil.MeshObject("Projectile", mesh, null, position, 0f, 1f, glow ? LowPolyMaterials.Glow : null, !glow);
            go.transform.rotation = Quaternion.LookRotation(direction);
            var p = go.AddComponent<Projectile>();
            p._velocity = direction * speed;
            p._damage = damage;
            p._team = team;
            p._owner = owner;
            p._crit = crit;
            p._burst = burst;
            return p;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            Vector3 step = _velocity * dt;
            if (Physics.SphereCast(transform.position, Radius, _velocity.normalized, out var hit, step.magnitude, ~0, QueryTriggerInteraction.Ignore))
            {
                bool isOwner = _owner != null && hit.collider.transform.IsChildOf(_owner.transform);
                if (!isOwner)
                {
                    var health = hit.collider.GetComponentInParent<Health>();
                    if (health == null || !health.Invulnerable)
                    {
                        if (health != null && health.Team != _team)
                        {
                            health.TakeDamage(new DamageInfo
                            {
                                Amount = _damage, Crit = _crit, SourcePosition = transform.position - _velocity.normalized,
                                Knockback = 5f, Source = gameObject
                            });
                        }
                        Shard.Burst(hit.point, _burst, 5, 3f, 0.6f);
                        Destroy(gameObject);
                        return;
                    }
                }
            }
            transform.position += step;
            transform.Rotate(0f, 0f, 540f * dt, Space.Self);
            _life -= dt;
            if (_life <= 0f) Destroy(gameObject);
        }
    }
}
