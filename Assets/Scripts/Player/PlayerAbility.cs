using DungeonSkills.CameraRig;
using DungeonSkills.Combat;
using DungeonSkills.Input;
using DungeonSkills.Items;
using DungeonSkills.UI;
using DungeonSkills.Visual;
using UnityEngine;

namespace DungeonSkills.Player
{
    /// <summary>
    /// Each animal's active ability (Q / gamepad RB / ABILITY button):
    /// Rabbit Pounce, Turtle Shell Up, Pelican Gulp, Chicken Egg Bomb.
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public class PlayerAbility : MonoBehaviour
    {
        PlayerController _p;
        float _cooldown;
        float _pounceTime, _shellTime, _speedTime;
        bool _pounceLanded;

        public AnimalDefinition Animal => _p.Animal;
        public float CooldownFraction => Animal.AbilityCooldown > 0f ? Mathf.Clamp01(_cooldown / Animal.AbilityCooldown) : 0f;
        public bool Ready => _cooldown <= 0f;

        void Awake() => _p = GetComponent<PlayerController>();

        public void ResetCooldown()
        {
            _cooldown = 0f;
            EndShell();
            _p.SpeedBoost = 1f;
            _speedTime = 0f;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            _cooldown -= dt;

            if (_pounceTime > 0f)
            {
                _pounceTime -= dt;
                if (_pounceTime <= 0f && !_pounceLanded) PounceSlam();
            }
            if (_shellTime > 0f)
            {
                _shellTime -= dt;
                if (_shellTime <= 0f) EndShell();
            }
            if (_speedTime > 0f)
            {
                _speedTime -= dt;
                if (_speedTime <= 0f) _p.SpeedBoost = 1f;
            }

            bool pressed = GameInput.ConsumeAbility();
            if (!pressed || _p.IsDead || _p.IsDodging) return;
            if (!Ready)
            {
                if (Hud.Instance != null) Hud.Instance.SetPromptText($"{Animal.AbilityName} ready in {_cooldown:0.0}s");
                return;
            }
            Activate();
        }

        void Activate()
        {
            _cooldown = Animal.AbilityCooldown;
            _p.Combat.CancelAttack();
            if (_p.Mining != null) _p.Mining.Stop();
            Core.Sfx.Play(Core.SfxId.Ability);
            switch (Animal.Ability)
            {
                case AnimalAbility.Pounce: Pounce(); break;
                case AnimalAbility.ShellUp: ShellUp(); break;
                case AnimalAbility.Gulp: Gulp(); break;
                case AnimalAbility.EggBomb: EggBomb(); break;
            }
        }

        // ------------------------------------------------------------ Rabbit

        void Pounce()
        {
            Vector3 target = transform.position + transform.forward * 5f;
            float best = 7f;
            foreach (var h in Health.All)
            {
                if (h.Team != Team.Enemy || h.IsDead) continue;
                float d = Vector3.Distance(h.transform.position, transform.position);
                if (d < best) { best = d; target = h.transform.position; }
            }
            Vector3 dir = target - transform.position;
            dir.y = 0f;
            float dist = Mathf.Clamp(dir.magnitude - 0.8f, 0.5f, 7f);
            dir = dir.sqrMagnitude > 0.01f ? dir.normalized : transform.forward;
            transform.rotation = Quaternion.LookRotation(dir);
            _p.AddImpulse(dir * Mathf.Sqrt(2f * 40f * dist));
            _p.Avatar.PlayDodge(0.32f);
            _p.ExtraInvulnerable = true;
            _pounceTime = 0.32f;
            _pounceLanded = false;
        }

        void PounceSlam()
        {
            _pounceLanded = true;
            _p.ExtraInvulnerable = false;
            Shard.Burst(transform.position + Vector3.up * 0.2f, PaletteColor.FurBrown, 14, 6f);
            Shard.Burst(transform.position + Vector3.up * 0.2f, PaletteColor.Dirt, 10, 5f);
            Explode(transform.position, 2.8f, _p.Stats.Damage * 2f, 10f);
        }

        // ------------------------------------------------------------ Turtle

        void ShellUp()
        {
            _shellTime = 2.5f;
            _p.Rooted = true;
            _p.ExtraInvulnerable = true;
            _p.Health.Heal(_p.Health.Max * 0.2f);
            _p.Avatar.transform.localScale = new Vector3(1.15f, 0.7f, 1.15f);
            Shard.Burst(transform.position + Vector3.up * 0.5f, PaletteColor.ShellGreen, 12, 5f);
            Explode(transform.position, 3f, _p.Stats.Damage * 0.5f, 13f);
            if (Hud.Instance != null) Hud.Instance.PickupFeed("Shell Up! Immune and healing.", new Color(0.6f, 1f, 0.6f));
        }

        void EndShell()
        {
            if (_p == null) return;
            if (_shellTime > 0f || _p.Rooted)
            {
                _shellTime = 0f;
                _p.Rooted = false;
                _p.ExtraInvulnerable = false;
                if (_p.Avatar != null) _p.Avatar.transform.localScale = Vector3.one;
            }
        }

        // ------------------------------------------------------------ Pelican

        void Gulp()
        {
            int count = 0;
            foreach (var loot in LootPickup.All)
            {
                if (loot == null || Vector3.Distance(loot.transform.position, transform.position) > 15f) continue;
                loot.Attract();
                count++;
            }
            _p.SpeedBoost = 1.5f;
            _speedTime = 3f;
            Shard.Burst(transform.position + Vector3.up * 1.2f, PaletteColor.Beak, 10, 4f);
            if (Hud.Instance != null) Hud.Instance.PickupFeed(count > 0 ? $"Gulp! Pulling in {count} pieces of loot." : "Gulp! Speed boost.", new Color(1f, 0.75f, 0.4f));
        }

        // ------------------------------------------------------------ Chicken

        void EggBomb()
        {
            Vector3 aim = _p.Combat.ResolveAim();
            transform.rotation = Quaternion.LookRotation(aim);
            Vector3 target = transform.position + aim * 7f;
            float best = 9f;
            foreach (var h in Health.All)
            {
                if (h.Team != Team.Enemy || h.IsDead) continue;
                Vector3 d = h.transform.position - transform.position;
                d.y = 0f;
                if (d.magnitude < best && Vector3.Angle(aim, d) < 50f) { best = d.magnitude; target = h.transform.position; }
            }
            target.y = transform.position.y;
            _p.Avatar.PlayAttack(2, 0.4f);
            EggBombProjectile.Launch(transform.position + Vector3.up * 1f, target, _p.Stats.Damage * 3f);
        }

        // ------------------------------------------------------------ Shared

        public static void Explode(Vector3 center, float radius, float damage, float knockback)
        {
            Core.Sfx.Play(Core.SfxId.Explosion, Mathf.Clamp01(radius / 3.5f));
            bool any = false;
            foreach (var h in Health.All.ToArray())
            {
                if (h == null || h.Team == Team.Player || h.IsDead) continue;
                Vector3 d = h.transform.position - center;
                d.y = 0f;
                if (d.magnitude > radius) continue;
                if (h.TakeDamage(new DamageInfo { Amount = Mathf.Round(damage), SourcePosition = center, Knockback = knockback })) any = true;
            }
            if (IsoCameraRig.Instance != null) IsoCameraRig.Instance.Shake(any ? 0.45f : 0.25f);
            if (any) HitStop.Do(0.07f);
        }
    }
}
