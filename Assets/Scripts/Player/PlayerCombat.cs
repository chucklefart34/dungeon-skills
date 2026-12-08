using System.Collections.Generic;
using System.Linq;
using DungeonSkills.CameraRig;
using DungeonSkills.Combat;
using DungeonSkills.Input;
using DungeonSkills.Visual;
using UnityEngine;

namespace DungeonSkills.Player
{
    /// <summary>
    /// Sword combat: a 3-hit combo (slash, back-slash, overhead finisher) with an arc hit
    /// check, input buffering, a small forward lunge, hit-stop and a slash effect.
    /// Aims at the mouse on PC; auto-targets the nearest enemy on touch / gamepad.
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public class PlayerCombat : MonoBehaviour
    {
        public const float AttackDuration = 0.38f;
        public const float FinisherDuration = 0.5f;
        const float HitMoment = 0.4f;      // fraction of the swing when damage lands
        const float Range = 2.4f;
        const float ArcDegrees = 140f;
        const float ComboWindow = 0.45f;
        const float BufferTime = 0.25f;
        const float AutoAimRange = 5.5f;

        PlayerController _player;
        GameObject _slash;
        float _slashTime;
        readonly HashSet<Health> _hitThisSwing = new HashSet<Health>();

        int _comboIndex, _currentIndex;
        float _attackTime, _attackDuration, _comboTimer, _buffer;
        bool _hitApplied;
        Vector3 _aim;

        public bool IsAttacking => _attackTime > 0f;

        void Awake()
        {
            _player = GetComponent<PlayerController>();
            _slash = SceneUtil.MeshObject("Slash", SlashMesh(), null, Vector3.zero, 0f, 1f, LowPolyMaterials.Glow, false);
            _slash.SetActive(false);
        }

        void OnDestroy()
        {
            if (_slash != null) Destroy(_slash);
        }

        public void CancelAttack()
        {
            _attackTime = 0f;
            _buffer = 0f;
            _player.MoveMultiplier = 1f;
            _player.LockFacing = false;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (GameInput.ConsumeAttack()) _buffer = BufferTime;
            else _buffer -= dt;

            if (_slashTime > 0f)
            {
                _slashTime -= Time.unscaledDeltaTime;
                if (_slashTime <= 0f) _slash.SetActive(false);
            }

            if (_player.IsDead || _player.IsDodging) return;

            if (_attackTime > 0f)
            {
                _attackTime -= dt;
                float t = 1f - _attackTime / _attackDuration;
                if (!_hitApplied && t >= HitMoment)
                {
                    _hitApplied = true;
                    ApplyHit();
                }
                if (_attackTime <= 0f)
                {
                    _comboTimer = ComboWindow;
                    _player.MoveMultiplier = 1f;
                    _player.LockFacing = false;
                }
            }
            else
            {
                _comboTimer -= dt;
                if (_comboTimer <= 0f) _comboIndex = 0;
            }

            // Allow chaining into the next swing during the last part of the current one.
            bool canChain = _attackTime <= _attackDuration * 0.3f;
            if (_buffer > 0f && canChain) StartAttack();
        }

        void StartAttack()
        {
            _buffer = 0f;
            _currentIndex = _comboIndex;
            _comboIndex = (_comboIndex + 1) % 3;
            _attackDuration = (_currentIndex == 2 ? FinisherDuration : AttackDuration) / Mathf.Max(0.5f, _player.Stats.AttackSpeed);
            _attackTime = _attackDuration;
            _hitApplied = false;

            _aim = ResolveAim();
            transform.rotation = Quaternion.LookRotation(_aim);
            _player.LockFacing = true;
            _player.MoveMultiplier = 0.25f;
            if (!_player.Stats.Ranged) _player.AddImpulse(_aim * (_currentIndex == 2 ? 5f : 3f));
            _player.Avatar.PlayAttack(_currentIndex, _attackDuration);
            if (!_player.Stats.Ranged) Core.Sfx.Play(Core.SfxId.Swing, 0.7f, _currentIndex == 2 ? 0.8f : 1f);
        }

        /// <summary>Where the player is aiming: mouse on PC, otherwise the nearest enemy or movement direction.</summary>
        public Vector3 ResolveAim()
        {
            // PC: aim at the mouse cursor on the ground.
            var rig = IsoCameraRig.Instance;
            if (rig != null && rig.Camera != null && GameInput.TryGetMousePosition(out var mouse))
            {
                Ray ray = rig.Camera.ScreenPointToRay(mouse);
                var plane = new Plane(Vector3.up, transform.position + Vector3.up * 0.8f);
                if (plane.Raycast(ray, out float enter))
                {
                    Vector3 d = ray.GetPoint(enter) - transform.position;
                    d.y = 0f;
                    if (d.sqrMagnitude > 0.04f) return d.normalized;
                }
            }

            // Touch / gamepad: nearest living enemy in range, favouring the way you're moving or facing.
            Vector3 preferred = transform.forward;
            Vector2 move = _player.LastMoveInput;
            if (move.sqrMagnitude > 0.04f && rig != null)
                preferred = Quaternion.Euler(0f, rig.Yaw, 0f) * new Vector3(move.x, 0f, move.y).normalized;

            Health best = null;
            float bestScore = float.MaxValue;
            foreach (var h in Health.All)
            {
                if (h.Team != Team.Enemy || h.IsDead) continue;
                Vector3 d = h.transform.position - transform.position;
                d.y = 0f;
                float dist = d.magnitude;
                if (dist > (_player.Stats.Ranged ? AutoAimRange * 2f : AutoAimRange)) continue;
                float angle = Vector3.Angle(preferred, d);
                float score = dist + angle * 0.03f;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = h;
                }
            }
            if (best != null)
            {
                Vector3 d = best.transform.position - transform.position;
                d.y = 0f;
                if (d.sqrMagnitude > 0.01f) return d.normalized;
            }
            return preferred;
        }

        void ApplyHit()
        {
            if (_player.Stats.Ranged)
            {
                ThrowEggs();
                return;
            }
            ShowSlash();
            _hitThisSwing.Clear();
            Vector3 origin = transform.position + Vector3.up * 0.8f;
            var cols = Physics.OverlapSphere(origin, Range, ~0, QueryTriggerInteraction.Ignore);
            bool anyHit = false, anyCrit = false;
            var stats = _player.Stats;
            float multiplier = _currentIndex == 2 ? 1.6f : 1f;

            foreach (var col in cols)
            {
                var h = col.GetComponentInParent<Health>();
                if (h == null || h.Team == Team.Player || h.IsDead || !_hitThisSwing.Add(h)) continue;
                Vector3 d = h.transform.position - transform.position;
                d.y = 0f;
                if (d.magnitude > 0.9f && Vector3.Angle(_aim, d) > ArcDegrees * 0.5f) continue;

                bool crit = Random.value < stats.CritChance;
                float dmg = stats.Damage * multiplier * (crit ? stats.CritMultiplier : 1f) * Random.Range(0.9f, 1.1f);
                // Execute: +75% damage to enemies under 30% health.
                if (stats.Special == Items.WeaponSpecial.Execute && h.Fraction < 0.3f) dmg *= 1.75f;
                bool landed = h.TakeDamage(new DamageInfo
                {
                    Amount = Mathf.Round(dmg),
                    Crit = crit,
                    SourcePosition = transform.position,
                    Knockback = _currentIndex == 2 ? 9f : 5f,
                    Source = gameObject
                });
                if (landed)
                {
                    anyHit = true;
                    anyCrit |= crit;
                    ApplyOnHitSpecial(h, dmg);
                }
            }

            if (_currentIndex == 2 && stats.Special == Items.WeaponSpecial.Shockwave)
            {
                // Heartsplitter: the finisher releases a crystal shockwave around you.
                Shard.Burst(transform.position + Vector3.up * 0.3f, PaletteColor.Crystal, 22, 9f, 1.2f);
                foreach (var h in Health.All.ToArray())
                {
                    if (h == null || h.Team == Team.Player || h.IsDead) continue;
                    Vector3 d = h.transform.position - transform.position;
                    d.y = 0f;
                    if (d.magnitude > 4.5f) continue;
                    if (h.TakeDamage(new DamageInfo { Amount = Mathf.Round(stats.Damage * 0.8f), SourcePosition = transform.position, Knockback = 11f, Source = gameObject }))
                        anyHit = true;
                }
                if (IsoCameraRig.Instance != null) IsoCameraRig.Instance.Shake(0.5f);
            }

            if (anyHit)
            {
                HitStop.Do(anyCrit || _currentIndex == 2 ? 0.08f : 0.045f);
                Core.Sfx.Play(anyCrit ? Core.SfxId.Crit : Core.SfxId.Hit, 0.9f, _currentIndex == 2 ? 0.85f : 1f);
                if (IsoCameraRig.Instance != null) IsoCameraRig.Instance.Shake(_currentIndex == 2 ? 0.35f : 0.18f);
            }
        }

        /// <summary>Weapon on-hit effects (Lifesteal, Burn).</summary>
        void ApplyOnHitSpecial(Health target, float dealt)
        {
            var stats = _player.Stats;
            switch (stats.Special)
            {
                case Items.WeaponSpecial.Lifesteal:
                    _player.Health.Heal(dealt * 0.06f);
                    break;
                case Items.WeaponSpecial.Frostbite:
                    var enemy = target != null ? target.GetComponent<Enemies.Enemy>() : null;
                    if (enemy != null) enemy.Chill(2f);
                    break;
                case Items.WeaponSpecial.Burn:
                    if (target != null && !target.IsDead) Burning.Apply(target, stats.Damage * 0.12f, 3);
                    break;
            }
        }

        static Mesh _eggMesh;

        /// <summary>Chicken: throws eggs instead of swinging. The third throw is a spread of three.</summary>
        void ThrowEggs()
        {
            if (_eggMesh == null)
            {
                var b = new MeshBuilder();
                b.Blob(Vector3.zero, new Vector3(0.13f, 0.17f, 0.13f), PaletteColor.Feather, 91, 0.05f);
                _eggMesh = b.ToMesh("Egg");
            }
            var stats = _player.Stats;
            int count = _currentIndex == 2 ? 3 : 1;
            Core.Sfx.Play(Core.SfxId.Egg, 0.7f, _currentIndex == 2 ? 0.85f : 1f);
            for (int i = 0; i < count; i++)
            {
                float angle = count == 1 ? 0f : (i - 1) * 14f;
                Vector3 dir = Quaternion.Euler(0f, angle, 0f) * _aim;
                bool crit = Random.value < stats.CritChance;
                float dmg = stats.Damage * (crit ? stats.CritMultiplier : 1f) * Random.Range(0.9f, 1.1f);
                Projectile.Spawn(_eggMesh, transform.position + Vector3.up * 0.8f + dir * 0.5f, dir, 17f, Mathf.Round(dmg),
                    Team.Player, gameObject, crit, false, PaletteColor.Feather);
            }
        }

        void ShowSlash()
        {
            _slash.transform.position = transform.position + Vector3.up * (_currentIndex == 2 ? 0.5f : 0.9f);
            var rot = Quaternion.LookRotation(_aim);
            if (_currentIndex == 1) rot *= Quaternion.Euler(0f, 0f, 180f);
            if (_currentIndex == 2) rot *= Quaternion.Euler(0f, 0f, 90f);
            _slash.transform.rotation = rot;
            _slash.transform.localScale = Vector3.one * (_currentIndex == 2 ? 1.15f : 1f);
            _slash.SetActive(true);
            _slashTime = 0.09f;
        }

        /// <summary>A flat crescent in the XZ plane facing +Z, used as the swing flash.</summary>
        static Mesh SlashMesh()
        {
            var b = new MeshBuilder();
            const int segs = 10;
            float half = ArcDegrees * 0.5f;
            for (int i = 0; i < segs; i++)
            {
                float a0 = Mathf.Lerp(-half, half, i / (float)segs) * Mathf.Deg2Rad;
                float a1 = Mathf.Lerp(-half, half, (i + 1) / (float)segs) * Mathf.Deg2Rad;
                // Thicker in the middle of the arc, tapering at the ends.
                float w0 = Mathf.Sin(i / (float)segs * Mathf.PI) * 0.55f + 0.05f;
                float w1 = Mathf.Sin((i + 1) / (float)segs * Mathf.PI) * 0.55f + 0.05f;
                float outer = Range;
                Vector3 o0 = new Vector3(Mathf.Sin(a0), 0f, Mathf.Cos(a0));
                Vector3 o1 = new Vector3(Mathf.Sin(a1), 0f, Mathf.Cos(a1));
                b.DoubleQuad(o0 * (outer - w0), o0 * outer, o1 * outer, o1 * (outer - w1), PaletteColor.White);
            }
            return b.ToMesh("Slash");
        }
    }
}
