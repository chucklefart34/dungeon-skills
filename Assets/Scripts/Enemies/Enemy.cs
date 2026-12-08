using System;
using System.Collections.Generic;
using DungeonSkills.Combat;
using DungeonSkills.Items;
using DungeonSkills.Player;
using DungeonSkills.Progression;
using DungeonSkills.UI;
using DungeonSkills.Visual;
using UnityEngine;
using Random = UnityEngine.Random;

namespace DungeonSkills.Enemies
{
    /// <summary>
    /// Shared enemy AI, driven by an <see cref="EnemyDefinition"/>.
    /// Idle (wander) -> Chase -> Windup (telegraph: red tint) -> Attack -> Recover.
    /// Getting hit during a windup interrupts it, so aggressive play is rewarded.
    /// Enemies stay near their home point and reset if the player leaves.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class Enemy : MonoBehaviour
    {
        public static readonly List<Enemy> All = new List<Enemy>();

        enum State { Idle, Chase, Windup, Attack, Recover, Stagger, Return, Dead }

        static readonly System.Random LootRng = new System.Random();
        static readonly Color WindupTint = new Color(1.8f, 0.7f, 0.6f, 1f);

        public EnemyDefinition Def { get; private set; }
        /// <summary>Training Grounds enemies give XP and a coin, but no item loot.</summary>
        public bool NoLoot;
        /// <summary>Global enemy speed multiplier (Heat curse: Frenzied).</summary>
        public static float SpeedMult = 1f;
        float _spawnAge;
        float _chillUntil;

        /// <summary>Frostbite: slows this enemy by 40% for a while.</summary>
        public void Chill(float seconds)
        {
            bool fresh = Time.time >= _chillUntil;
            _chillUntil = Mathf.Max(_chillUntil, Time.time + seconds);
            if (fresh) Shard.Burst(transform.position + Vector3.up * 0.8f, PaletteColor.Frost, 6, 2.5f, 0.6f);
        }
        static readonly System.Random PracticeRng = new System.Random();

        /// <summary>Training Grounds enemies pay a flat practice reward (not affected by any stats).</summary>
        static int PracticeCoins() => PracticeRng.Next(1000000) == 0 ? 5000000 : 1;
        Transform _visual;
        public Health Health { get; private set; }
        public Vector3 Home { get; set; }
        public float LeashRadius { get; set; } = 12f;

        public event Action<Enemy> Killed;

        /// <summary>The boss the player is currently fighting (for the HUD boss bar).</summary>
        public static Enemy ActiveBoss { get; private set; }
        public bool IsEngaged => _state != State.Idle && _state != State.Return && _state != State.Dead;

        float _damageMult = 1f;
        float _glowBase = 1f;
        bool _bossSlam;
        Transform _telegraph;

        CharacterController _cc;
        FlashController _flash;
        EnemyLibrary.Model _model;
        State _state;
        float _stateTime, _cooldown, _verticalVelocity, _anim, _strafeSign = 1f, _strafeTimer;
        Vector3 _velocity, _knockback, _attackDir, _wanderTarget;
        bool _attackLanded;

        public static Enemy Spawn(EnemyDefinition def, Vector3 position, Transform parent) => Spawn(def, position, parent, 1f, 1f);

        /// <param name="healthMult">Difficulty scaling for health.</param>
        /// <param name="damageMult">Difficulty scaling for damage.</param>
        public static Enemy Spawn(EnemyDefinition def, Vector3 position, Transform parent, float healthMult, float damageMult)
        {
            var go = new GameObject(def.DisplayName);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);

            var cc = go.AddComponent<CharacterController>();
            cc.radius = def.Radius;
            cc.height = Mathf.Max(def.Height, def.Radius * 2f);
            cc.center = new Vector3(0f, cc.height * 0.5f, 0f);
            cc.stepOffset = 0.3f;

            var e = go.AddComponent<Enemy>();
            e.Def = def;
            e.Home = position;
            // The model sits under a pivot so the spawn pop can scale the visuals without
            // scaling the CharacterController (a scaled controller sinks into the floor).
            var pivot = new GameObject("Visual").transform;
            pivot.SetParent(go.transform, false);
            pivot.localScale = Vector3.one * 0.05f;
            e._visual = pivot;
            e._model = EnemyLibrary.BuildModel(def.ModelId, pivot);
            e._flash = go.AddComponent<FlashController>();

            e.Health = go.AddComponent<Health>();
            e.Health.Team = Team.Enemy;
            e.Health.BarHeight = def.BarHeight;
            e.Health.SetMax(def.MaxHealth * healthMult);
            e._damageMult = damageMult;
            if (e._model.GlowPart != null) e._glowBase = e._model.GlowPart.localScale.x;
            if (def.IsBoss)
            {
                var ring = SceneUtil.MeshObject("Telegraph", EnemyLibrary.TelegraphRing(), go.transform, new Vector3(0f, 0.05f, 0f), 0f, 1f, LowPolyMaterials.Glow, false);
                e._telegraph = ring.transform;
                ring.SetActive(false);
            }
            e.Health.Damaged += e.OnDamaged;
            e.Health.Died += e.OnDied;

            e._wanderTarget = position;
            e._cooldown = Random.Range(0.3f, 1f);
            e._anim = Random.Range(0f, 10f);
            return e;
        }

        void Awake() => _cc = GetComponent<CharacterController>();
        void OnEnable() => All.Add(this);
        void OnDisable()
        {
            All.Remove(this);
            if (ActiveBoss == this) ActiveBoss = null;
        }

        void SetState(State s)
        {
            _state = s;
            _stateTime = 0f;
            _flash.SetTint(s == State.Windup ? WindupTint : Color.white);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || Def == null) return;
            _stateTime += dt;
            _cooldown -= dt;
            _anim += dt;

            if (_state == State.Dead)
            {
                float k = 1f - _stateTime / 0.15f;
                transform.localScale = Vector3.one * Mathf.Max(0.01f, k);
                if (k <= 0f) Destroy(gameObject);
                return;
            }

            // Spawn pop: scale in with a little overshoot.
            if (_spawnAge < 0.35f)
            {
                _spawnAge += dt;
                float p = Mathf.Clamp01(_spawnAge / 0.35f);
                float c = 1.7f;
                float ease = 1f + (c + 1f) * Mathf.Pow(p - 1f, 3f) + c * Mathf.Pow(p - 1f, 2f);
                if (_visual != null) _visual.localScale = Vector3.one * Mathf.Max(0.05f, ease);
            }

            if (Def.IsBoss) ActiveBoss = IsEngaged ? this : (ActiveBoss == this ? null : ActiveBoss);

            var player = PlayerController.Instance;
            Vector3 toPlayer = Vector3.zero;
            float dist = float.MaxValue;
            bool playerValid = false;
            if (player != null && !player.IsDead)
            {
                toPlayer = player.transform.position - transform.position;
                toPlayer.y = 0f;
                dist = toPlayer.magnitude;
                Vector3 fromHome = player.transform.position - Home;
                fromHome.y = 0f;
                playerValid = fromHome.magnitude < LeashRadius + 2f;
            }

            Vector3 desired = Vector3.zero;
            switch (_state)
            {
                case State.Idle:
                    if (playerValid && dist < Def.AggroRange) { SetState(State.Chase); break; }
                    desired = Wander();
                    break;

                case State.Chase:
                    if (!playerValid) { SetState(State.Return); break; }
                    desired = Chase(toPlayer, dist);
                    if (_cooldown <= 0f && dist <= Def.AttackRange)
                    {
                        _attackDir = toPlayer.normalized;
                        if (Def.IsBoss) _bossSlam = dist < Def.SlamRadius + 1.2f;
                        SetState(State.Windup);
                    }
                    break;

                case State.Windup:
                {
                    if (dist > 0.1f) _attackDir = Vector3.Slerp(_attackDir, toPlayer.normalized, dt * 6f);
                    Face(_attackDir, dt * 3f);
                    float windup = Def.IsBoss && !_bossSlam ? Def.WindupTime * 0.75f : Def.WindupTime;
                    if (_telegraph != null && _bossSlam)
                    {
                        _telegraph.gameObject.SetActive(true);
                        float k = Mathf.Clamp01(_stateTime / windup);
                        _telegraph.localScale = Vector3.one * (Def.SlamRadius * Mathf.Lerp(0.3f, 1f, k) / transform.localScale.x);
                    }
                    if (_stateTime >= windup) BeginAttack(player);
                    break;
                }

                case State.Attack:
                    if (Def.Behavior == EnemyBehavior.MeleeLunge)
                    {
                        float t = _stateTime / Def.LungeTime;
                        desired = _attackDir * Def.LungeSpeed * Mathf.Lerp(1f, 0.3f, t);
                        if (!_attackLanded && player != null && dist < Def.Radius + 0.75f)
                        {
                            _attackLanded = true;
                            player.Health.TakeDamage(new DamageInfo
                            {
                                Amount = Def.Damage * _damageMult, SourcePosition = transform.position, Knockback = 6f, Source = gameObject
                            });
                        }
                        if (_stateTime >= Def.LungeTime) EndAttack();
                    }
                    else EndAttack();
                    break;

                case State.Recover:
                    if (_stateTime >= (Def.Behavior == EnemyBehavior.MeleeLunge ? 0.6f : Def.IsBoss ? 0.8f : 0.35f))
                        SetState(playerValid ? State.Chase : State.Return);
                    break;

                case State.Stagger:
                    if (_stateTime >= 0.28f) SetState(playerValid ? State.Chase : State.Return);
                    break;

                case State.Return:
                    if (playerValid && dist < Def.AggroRange) { SetState(State.Chase); break; }
                    Vector3 home = Home - transform.position;
                    home.y = 0f;
                    if (home.magnitude < 0.6f)
                    {
                        Health.Revive();
                        SetState(State.Idle);
                        break;
                    }
                    desired = home.normalized * Def.MoveSpeed * 1.3f;
                    Health.Heal(Def.MaxHealth * 0.5f * dt);
                    break;
            }

            float chill = Time.time < _chillUntil ? 0.6f : 1f;
            _velocity = Vector3.MoveTowards(_velocity, desired * SpeedMult * chill, (_state == State.Attack ? 80f : 20f) * dt);
            if (_state != State.Windup && _velocity.sqrMagnitude > 0.05f) Face(_velocity, dt * 8f);

            if (_cc.isGrounded && _verticalVelocity < 0f) _verticalVelocity = -2f;
            _verticalVelocity -= 30f * dt;
            _cc.Move((_velocity + _knockback + Vector3.up * _verticalVelocity) * dt);
            _knockback = Vector3.MoveTowards(_knockback, Vector3.zero, 35f * dt);

            AnimateModel(dt);
        }

        Vector3 Wander()
        {
            Vector3 d = _wanderTarget - transform.position;
            d.y = 0f;
            if (d.magnitude < 0.5f || _stateTime > 4f)
            {
                if (_stateTime > 1.5f)
                {
                    Vector2 r = Random.insideUnitCircle * 3f;
                    _wanderTarget = Home + new Vector3(r.x, 0f, r.y);
                    _stateTime = 0f;
                }
                return Vector3.zero;
            }
            return d.normalized * Def.MoveSpeed * 0.4f;
        }

        Vector3 Chase(Vector3 toPlayer, float dist)
        {
            Vector3 dir = dist > 0.01f ? toPlayer / dist : transform.forward;
            if (Def.Behavior == EnemyBehavior.MeleeLunge)
                return dist > Def.AttackRange * 0.7f ? dir * Def.MoveSpeed : Vector3.zero;

            // Ranged: hold preferred distance and strafe.
            _strafeTimer -= Time.deltaTime;
            if (_strafeTimer <= 0f)
            {
                _strafeTimer = Random.Range(1.2f, 2.5f);
                _strafeSign = Random.value < 0.5f ? -1f : 1f;
            }
            Vector3 strafe = Vector3.Cross(Vector3.up, dir) * _strafeSign * 0.6f;
            if (dist > Def.PreferredRange + 1.5f) return (dir + strafe * 0.3f).normalized * Def.MoveSpeed;
            if (dist < Def.PreferredRange - 1.5f) return (-dir + strafe * 0.3f).normalized * Def.MoveSpeed;
            return strafe * Def.MoveSpeed;
        }

        void BeginAttack(PlayerController player)
        {
            _attackLanded = false;
            if (_telegraph != null) _telegraph.gameObject.SetActive(false);

            if (Def.IsBoss && _bossSlam)
            {
                // Ground slam: hits everything inside the telegraphed circle.
                Shard.Burst(transform.position + Vector3.up * 0.3f, PaletteColor.StoneDark, 20, 8f, 1.3f);
                Shard.Burst(transform.position + Vector3.up * 0.3f, PaletteColor.Hurt, 8, 6f);
                if (CameraRig.IsoCameraRig.Instance != null) CameraRig.IsoCameraRig.Instance.Shake(0.6f);
                if (player != null)
                {
                    Vector3 d = player.transform.position - transform.position;
                    d.y = 0f;
                    if (d.magnitude <= Def.SlamRadius + 0.3f)
                        player.Health.TakeDamage(new DamageInfo { Amount = Def.Damage * _damageMult, SourcePosition = transform.position, Knockback = 12f, Source = gameObject });
                }
            }
            else if (Def.Behavior == EnemyBehavior.RangedShooter || Def.IsBoss)
            {
                Vector3 origin = transform.position + Vector3.up * (Def.IsBoss ? 1.8f : 0.8f) + _attackDir * (Def.Radius + 0.3f);
                Vector3 aim = _attackDir;
                if (player != null)
                {
                    aim = player.transform.position - transform.position;
                    aim.y = 0f;
                }
                int count = Mathf.Max(1, Def.VolleyCount);
                float damage = Def.Damage * _damageMult * (Def.IsBoss ? 0.55f : 1f);
                for (int i = 0; i < count; i++)
                {
                    float angle = count == 1 ? 0f : Mathf.Lerp(-Def.VolleySpread * 0.5f, Def.VolleySpread * 0.5f, i / (float)(count - 1));
                    Vector3 dir = Quaternion.Euler(0f, angle, 0f) * aim;
                    Projectile.Spawn(EnemyLibrary.ProjectileMesh(Def.ProjectileId), origin, dir, Def.ProjectileSpeed, damage, Team.Enemy, gameObject);
                }
                if (!Def.IsBoss) _knockback -= aim.normalized * 2.5f;
            }
            SetState(State.Attack);
        }

        void EndAttack()
        {
            _cooldown = Def.AttackCooldown * Random.Range(0.85f, 1.2f) / SpeedMult;
            SetState(State.Recover);
        }

        void Face(Vector3 dir, float t)
        {
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f) return;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), Mathf.Clamp01(t));
        }

        void AnimateModel(float dt)
        {
            var body = _model.Body;
            if (body == null) return;
            bool moving = _velocity.sqrMagnitude > 0.2f;

            if (Def.ModelId == "slime" || Def.ModelId == "frost_slime")
            {
                // Hop when moving, squish down during windup, stretch during the lunge.
                float hop = moving ? Mathf.Abs(Mathf.Sin(_anim * 9f)) : 0f;
                float sx = 1f, sy = 1f, y = hop * 0.25f;
                if (_state == State.Windup)
                {
                    float w = Mathf.Clamp01(_stateTime / Def.WindupTime);
                    sy = 1f - 0.35f * w; sx = 1f + 0.2f * w; y = 0f;
                }
                else if (_state == State.Attack) { sy = 0.8f; sx = 0.9f; y = 0.3f; }
                else
                {
                    float breathe = Mathf.Sin(_anim * 3f) * 0.04f;
                    sy = 1f + breathe - hop * 0.1f; sx = 1f - breathe * 0.5f + hop * 0.05f;
                }
                body.localScale = new Vector3(sx, sy, sx);
                body.localPosition = new Vector3(0f, y, 0f);
            }
            else if (Def.ModelId == "bat" || Def.ModelId == "ice_bat")
            {
                float flap = Mathf.Sin(_anim * (_state == State.Attack ? 30f : 18f)) * 45f;
                if (_model.WingL != null) _model.WingL.localRotation = Quaternion.Euler(0f, 0f, -flap);
                if (_model.WingR != null) _model.WingR.localRotation = Quaternion.Euler(0f, 0f, flap);
                float hover = Mathf.Sin(_anim * 4f) * 0.15f;
                float dip = _state == State.Windup ? 0.25f * Mathf.Clamp01(_stateTime / Def.WindupTime) : _state == State.Attack ? -0.5f : 0f;
                body.localPosition = new Vector3(0f, hover - dip, 0f);
            }
            else
            {
                bool heavy = Def.ModelId == "golem" || Def.ModelId == "boss" || Def.ModelId == "ice_golem" || Def.ModelId == "titan";

                float step = moving ? Mathf.Sin(_anim * (heavy ? 6f : 22f)) * (heavy ? 0.06f : 0.03f) : 0f;
                body.localPosition = Def.ModelId == "sprite" ? new Vector3(0f, 0.3f + Mathf.Sin(_anim * 3f) * 0.15f, 0f) : new Vector3(0f, Mathf.Abs(step), 0f);
                body.localRotation = Quaternion.Euler(heavy && _state == State.Windup ? -12f * Mathf.Clamp01(_stateTime / Def.WindupTime) : 0f, 0f, step * (heavy ? 25f : 60f));
                if (_model.GlowPart != null)
                {
                    float s = 1f;
                    if (_state == State.Windup) s = 1f + Mathf.Clamp01(_stateTime / Def.WindupTime) * 0.5f + Mathf.Sin(_anim * 40f) * 0.06f;
                    _model.GlowPart.localScale = Vector3.one * (s * _glowBase);
                }
            }
        }

        void OnDamaged(DamageInfo info)
        {
            _flash.Flash();
            Vector3 away = transform.position - info.SourcePosition;
            away.y = 0f;
            if (away.sqrMagnitude > 0.0001f)
                _knockback += away.normalized * info.Knockback * (1f - Def.KnockbackResist);
            if (info.Knockback <= 0f) return;   // damage over time doesn't stagger
            if (Def.IsBoss)
            {
                if (_state == State.Idle) SetState(State.Chase);
                return;   // elites never stagger
            }
            if (_state != State.Attack && _state != State.Dead && !Health.IsDead)
            {
                if (_state == State.Windup) _cooldown = Mathf.Max(_cooldown, 0.6f);
                SetState(State.Stagger);
            }
        }

        void OnDied()
        {
            SetState(State.Dead);
            _cc.enabled = false;
            if (_telegraph != null) _telegraph.gameObject.SetActive(false);
            Shard.Burst(transform.position + Vector3.up * 0.5f, Def.BurstColor, Def.IsBoss ? 30 : 10, Def.IsBoss ? 9f : 5f, Def.IsBoss ? 1.6f : 1f);
            Core.Sfx.Play(Core.SfxId.EnemyDie, Def.IsBoss ? 1f : 0.7f, Def.IsBoss ? 0.6f : 1f);
            var heat = Dungeon.HeatState.Current;
            if (heat != null && heat.Volatile && !Def.IsBoss)
                DelayedBlast.Spawn(transform.position, 2.4f, Def.Damage * _damageMult * 1.2f, 0.8f);
            if (!NoLoot && PlayerProfile.Current != null) PlayerProfile.Current.RecordKill(Def);
            if (NoLoot) LootPickup.SpawnCoins(PracticeCoins(), transform.position);
            else LootPickup.Drop(Def.Loot, transform.position, LootRng, 0f, LootModifiers.Current.EnemyExtras, 1f);
            SkillRewards.Grant(SkillType.Combat, Def.Xp);
            if (Def.IsBoss && Hud.Instance != null)
                Hud.Instance.Toast($"{Def.DisplayName} defeated!", 3f);
            Killed?.Invoke(this);
        }
    }
}
