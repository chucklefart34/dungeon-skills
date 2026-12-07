using System;
using System.Collections.Generic;
using DungeonSkills.Combat;
using DungeonSkills.Items;
using DungeonSkills.Player;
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
        public Health Health { get; private set; }
        public Vector3 Home { get; set; }
        public float LeashRadius { get; set; } = 12f;

        public event Action<Enemy> Killed;

        CharacterController _cc;
        FlashController _flash;
        EnemyLibrary.Model _model;
        State _state;
        float _stateTime, _cooldown, _verticalVelocity, _anim, _strafeSign = 1f, _strafeTimer;
        Vector3 _velocity, _knockback, _attackDir, _wanderTarget;
        bool _attackLanded;

        public static Enemy Spawn(EnemyDefinition def, Vector3 position, Transform parent)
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
            e._model = EnemyLibrary.BuildModel(def.ModelId, go.transform);
            e._flash = go.AddComponent<FlashController>();

            e.Health = go.AddComponent<Health>();
            e.Health.Team = Team.Enemy;
            e.Health.BarHeight = def.BarHeight;
            e.Health.SetMax(def.MaxHealth);
            e.Health.Damaged += e.OnDamaged;
            e.Health.Died += e.OnDied;

            e._wanderTarget = position;
            e._cooldown = Random.Range(0.3f, 1f);
            e._anim = Random.Range(0f, 10f);
            return e;
        }

        void Awake() => _cc = GetComponent<CharacterController>();
        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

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
                        SetState(State.Windup);
                    }
                    break;

                case State.Windup:
                    if (dist > 0.1f) _attackDir = Vector3.Slerp(_attackDir, toPlayer.normalized, dt * 6f);
                    Face(_attackDir, dt * 3f);
                    if (_stateTime >= Def.WindupTime) BeginAttack(player);
                    break;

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
                                Amount = Def.Damage, SourcePosition = transform.position, Knockback = 6f, Source = gameObject
                            });
                        }
                        if (_stateTime >= Def.LungeTime) EndAttack();
                    }
                    else EndAttack();
                    break;

                case State.Recover:
                    if (_stateTime >= (Def.Behavior == EnemyBehavior.MeleeLunge ? 0.6f : 0.35f))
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

            _velocity = Vector3.MoveTowards(_velocity, desired, (_state == State.Attack ? 80f : 20f) * dt);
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
            if (Def.Behavior == EnemyBehavior.RangedShooter)
            {
                Vector3 origin = transform.position + Vector3.up * 0.8f + _attackDir * 0.7f;
                Vector3 aim = _attackDir;
                if (player != null)
                {
                    aim = player.transform.position - transform.position;
                    aim.y = 0f;
                }
                Projectile.Spawn(EnemyLibrary.ShardProjectileMesh(), origin, aim, Def.ProjectileSpeed, Def.Damage, Team.Enemy, gameObject);
                _knockback -= aim.normalized * 2.5f;
            }
            SetState(State.Attack);
        }

        void EndAttack()
        {
            _cooldown = Def.AttackCooldown * Random.Range(0.85f, 1.2f);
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

            if (Def.ModelId == "slime")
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
            else
            {
                float skitter = moving ? Mathf.Sin(_anim * 22f) * 0.03f : 0f;
                body.localPosition = new Vector3(0f, Mathf.Abs(skitter), 0f);
                body.localRotation = Quaternion.Euler(0f, 0f, skitter * 60f);
                if (_model.GlowPart != null)
                {
                    float s = 1f;
                    if (_state == State.Windup) s = 1f + Mathf.Clamp01(_stateTime / Def.WindupTime) * 0.6f + Mathf.Sin(_anim * 40f) * 0.08f;
                    _model.GlowPart.localScale = Vector3.one * s;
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
            Shard.Burst(transform.position + Vector3.up * 0.5f, Def.BurstColor, 10, 5f);
            LootPickup.Drop(Def.Loot, transform.position, LootRng);
            Killed?.Invoke(this);
        }
    }
}
