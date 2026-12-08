using DungeonSkills.CameraRig;
using DungeonSkills.Combat;
using DungeonSkills.Input;
using DungeonSkills.Items;
using DungeonSkills.Mining;
using DungeonSkills.UI;
using DungeonSkills.Visual;
using UnityEngine;

namespace DungeonSkills.Player
{
    /// <summary>
    /// Movement, dodge roll, getting hit, and knock-out/respawn. Movement code only reads
    /// <see cref="GameInput"/>, which keeps it easy to drive from a network snapshot later.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        public static PlayerController Instance { get; private set; }

        public float Acceleration = 45f;
        public float TurnSpeed = 900f;
        public float Gravity = -30f;

        const float DodgeDuration = 0.34f;
        const float DodgeSpeed = 14f;
        const float DodgeCooldown = 0.7f;
        const float DodgeIFrames = 0.3f;
        const float HurtIFrames = 0.6f;
        const float RespawnDelay = 2.5f;

        public PlayerStats Stats { get; } = new PlayerStats();
        public Health Health { get; private set; }
        public PlayerAvatar Avatar { get; private set; }
        public PlayerCombat Combat { get; private set; }
        public PlayerMining Mining { get; private set; }

        /// <summary>Set by combat to slow movement while swinging.</summary>
        public float MoveMultiplier { get; set; } = 1f;
        /// <summary>When true, movement input doesn't turn the character (attacks keep their aim).</summary>
        public bool LockFacing { get; set; }

        public bool IsDodging => _dodgeTime > 0f;
        public bool IsDead { get; private set; }
        public Vector3 RespawnPoint { get; set; }
        public Vector2 LastMoveInput { get; private set; }

        /// <summary>
        /// Called when the player gets back up after being knocked out. If set, it decides
        /// where the player goes (e.g. leaving a dungeon); otherwise they return to <see cref="RespawnPoint"/>.
        /// </summary>
        public System.Action OnRespawn;

        CharacterController _controller;
        FlashController _flash;
        Vector3 _planarVelocity, _impulse, _dodgeDir;
        float _verticalVelocity, _dodgeTime, _dodgeCooldown, _hurtTime, _respawnTimer;

        public AnimalDefinition Animal { get; private set; } = AnimalLibrary.Rabbit;
        public PlayerAbility Ability { get; private set; }

        public static PlayerController Create(Vector3 position)
        {
            var go = new GameObject("Player");
            go.transform.position = position;
            var cc = go.AddComponent<CharacterController>();
            cc.height = 1.6f;
            cc.radius = 0.35f;
            cc.center = new Vector3(0f, 0.8f, 0f);
            cc.stepOffset = 0.35f;
            cc.skinWidth = 0.04f;

            var pc = go.AddComponent<PlayerController>();
            pc.RespawnPoint = position;
            pc.Avatar = PlayerAvatar.Create(go.transform, pc.Animal);
            pc._flash = go.AddComponent<FlashController>();

            pc.Health = go.AddComponent<Health>();
            pc.Health.Team = Team.Player;
            pc.Health.BarHeight = 1.9f;
            pc.Health.SetMax(pc.Stats.MaxHealth);
            pc.Health.Damaged += pc.OnDamaged;
            pc.Health.Died += pc.OnDied;

            pc.Combat = go.AddComponent<PlayerCombat>();
            pc.Mining = go.AddComponent<PlayerMining>();
            go.AddComponent<PlayerInteractor>();
            pc.Ability = go.AddComponent<PlayerAbility>();
            return pc;
        }

        /// <summary>
        /// Recalculates stats and visible gear from equipped gear (with stars and prefixes) and
        /// skill levels. Called whenever any of those change.
        /// </summary>
        public void ApplyUpgrades(PlayerProfile profile)
        {
            if (profile == null) return;
            var gear = profile.GearStats(out var set);
            gear.Add(profile.BonusStats());   // collections, bestiary and the active pet
            if (PetFollower.Instance != null || profile.ActivePet != null) PetFollower.Sync(this, profile.ActivePet);
            var weapon = profile.EquippedWeapon;
            var tool = profile.EquippedTool;
            int combat = profile.SkillLevel(Progression.SkillType.Combat);
            int mining = profile.SkillLevel(Progression.SkillType.Mining);
            var animal = Animal;
            GearStats = gear;
            ActiveSet = set;

            // SkyBlock-style damage: weapon damage scaled by Strength, then crits. Fists deal 10.
            float weaponDamage = weapon != null ? gear.Damage : BaseFistDamage + gear.Damage;
            Stats.Damage = weaponDamage * (1f + gear.Strength / 100f) * Progression.SkillInfo.CombatDamageMult(combat) * animal.Damage;
            Stats.CritChance = Mathf.Clamp01((BaseCritChance + gear.CritChance) / 100f + Progression.SkillInfo.CombatCritBonus(combat));
            Stats.CritMultiplier = 1f + (BaseCritDamage + gear.CritDamage) / 100f;
            Stats.Special = weapon != null ? weapon.Item.Special : WeaponSpecial.None;
            Stats.MoveSpeed = BaseMoveSpeed * animal.MoveSpeed * Mathf.Max(0.5f, 1f + gear.Speed / 100f);
            Stats.AttackSpeed = animal.AttackSpeed * Mathf.Max(0.4f, 1f + gear.AttackSpeed / 100f);
            Stats.Ranged = animal.RangedAttack;
            Stats.Defense = gear.Defense;
            Stats.MagicFind = gear.MagicFind;
            Stats.MiningFortune = gear.MiningFortune;
            Health.DamageTakenMult = animal.DamageTaken * Stats.ReduceIncoming(1f);
            Items.LootPickup.MagnetMultiplier = animal.LootMagnet;
            Items.LootModifiers.PlayerMagicFind = gear.MagicFind;
            profile.FavoredSkill = animal.FavoredSkill;

            // Heat curses (only inside a dungeon run).
            var heat = Dungeon.HeatState.Current;
            if (heat != null)
            {
                Stats.Damage *= heat.PlayerDamageMult;
                Stats.MoveSpeed *= heat.PlayerSpeedMult;
            }
            Stats.OutOfCombatRegen = heat != null && heat.NoRegen ? 0f : 8f;

            float fraction = Health.Max > 0f ? Health.Current / Health.Max : 1f;
            Stats.MaxHealth = Mathf.Round((BaseHealth + gear.Health) * animal.MaxHealth * (heat != null ? heat.PlayerHealthMult : 1f));
            Health.SetMax(Stats.MaxHealth, true);
            if (!IsDead) Health.SetFraction(fraction);
            if (Mining != null)
                Mining.SwingTime = MiningSwingTime(tool != null, gear.MiningSpeed, mining, animal);
            Avatar.SetGear(weapon != null ? weapon.Item.BladeColor : PaletteColor.Skin, PaletteColor.ClothBlue, false, weapon != null ? weapon.Item.BladeScale : 0.001f);
            Avatar.SetPickaxe(tool != null ? tool.Item.BladeColor : PaletteColor.StoneLight);
        }

        public const float BaseHealth = 100f;
        public const float BaseFistDamage = 10f;
        public const float BaseCritChance = 12f;
        public const float BaseCritDamage = 50f;
        public const float BaseMoveSpeed = 6.5f;
        public const float BaseSwingTime = 0.6f;
        public const float BareHandMiningPenalty = 1.6f;

        /// <summary>Seconds per pickaxe swing: 0.6s / (1 + Mining Speed%), sped up by Mining level and the animal.</summary>
        public static float MiningSwingTime(bool hasPickaxe, float miningSpeed, int miningLevel, AnimalDefinition animal)
        {
            float t = BaseSwingTime / Mathf.Max(0.3f, 1f + miningSpeed / 100f);
            t *= Progression.SkillInfo.MiningSpeedMult(miningLevel) / animal.MiningSpeed;
            if (!hasPickaxe) t *= BareHandMiningPenalty;
            return t;
        }

        /// <summary>Stats from worn gear (for the UI).</summary>
        public StatBlock GearStats { get; private set; } = new StatBlock();
        public ArmorSet ActiveSet { get; private set; }

        /// <summary>Switches to a different animal: new body, new stats, new ability.</summary>
        public void SetAnimal(AnimalDefinition animal, PlayerProfile profile)
        {
            if (animal == null) return;
            Animal = animal;
            if (profile != null) profile.Animal = animal.Id;
            if (Avatar != null) Destroy(Avatar.gameObject);
            Avatar = PlayerAvatar.Create(transform, animal);
            _flash.Refresh();
            ApplyUpgrades(profile);
            if (Ability != null) Ability.ResetCooldown();
        }

        /// <summary>Lets abilities freeze the player in place (e.g. Shell Up).</summary>
        public bool Rooted { get; set; }
        public bool ExtraInvulnerable { get; set; }
        /// <summary>Temporary movement speed multiplier (e.g. Pelican's Gulp).</summary>
        public float SpeedBoost { get; set; } = 1f;

        void Awake()
        {
            Instance = this;
            _controller = GetComponent<CharacterController>();
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        /// <summary>A short push (attack lunge, knockback).</summary>
        public void AddImpulse(Vector3 velocity) => _impulse += new Vector3(velocity.x, 0f, velocity.z);

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            if (IsDead)
            {
                _respawnTimer -= dt;
                ApplyMotion(Vector3.zero, dt);
                Avatar.Animate(0f, dt);
                if (_respawnTimer <= 0f) Respawn();
                return;
            }

            Vector2 input = GameInput.Move;
            LastMoveInput = input;
            float yaw = IsoCameraRig.Instance != null ? IsoCameraRig.Instance.Yaw : 45f;
            Vector3 wishDir = Quaternion.Euler(0f, yaw, 0f) * new Vector3(input.x, 0f, input.y);

            _dodgeCooldown -= dt;
            _hurtTime -= dt;
            if (GameInput.ConsumeDodge() && _dodgeCooldown <= 0f && !IsDodging && !Rooted) StartDodge(wishDir);

            if (IsDodging)
            {
                _dodgeTime -= dt;
                float t = 1f - _dodgeTime / DodgeDuration;
                _planarVelocity = _dodgeDir * DodgeSpeed * Mathf.Lerp(1f, 0.45f, t);
                if (_dodgeTime <= 0f) _planarVelocity = _dodgeDir * Stats.MoveSpeed * 0.6f;
            }
            else
            {
                _planarVelocity = Vector3.MoveTowards(_planarVelocity, Rooted ? Vector3.zero : wishDir * Stats.MoveSpeed * MoveMultiplier * SpeedBoost, Acceleration * dt);
                if (!LockFacing && wishDir.sqrMagnitude > 0.0025f)
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(wishDir), TurnSpeed * dt);
            }

            ApplyMotion(_planarVelocity, dt);

            bool dodgeInvuln = IsDodging && (DodgeDuration - _dodgeTime) < DodgeIFrames;
            Health.Invulnerable = dodgeInvuln || _hurtTime > 0f || ExtraInvulnerable;

            if (Time.time - Health.LastDamageTime > 5f) Health.Heal(Stats.OutOfCombatRegen * dt);

            Avatar.Animate(IsDodging ? 0f : _planarVelocity.magnitude / Stats.MoveSpeed, dt);

            // Safety net: if we ever fall out of the world, come back to the respawn point.
            if (transform.position.y < -20f) Teleport(RespawnPoint);
        }

        void ApplyMotion(Vector3 planar, float dt)
        {
            if (_controller.isGrounded && _verticalVelocity < 0f) _verticalVelocity = -2f;
            _verticalVelocity += Gravity * dt;
            _controller.Move((planar + _impulse + Vector3.up * _verticalVelocity) * dt);
            _impulse = Vector3.MoveTowards(_impulse, Vector3.zero, 40f * dt);
        }

        void StartDodge(Vector3 wishDir)
        {
            _dodgeDir = wishDir.sqrMagnitude > 0.01f ? wishDir.normalized : transform.forward;
            _dodgeTime = DodgeDuration;
            _dodgeCooldown = DodgeCooldown * Animal.DodgeCooldown * (Dungeon.HeatState.Current != null ? Dungeon.HeatState.Current.DodgeCooldownMult : 1f);
            transform.rotation = Quaternion.LookRotation(_dodgeDir);
            Avatar.PlayDodge(DodgeDuration);
            Core.Sfx.Play(Core.SfxId.Dodge);
            Combat.CancelAttack();
        }

        void OnDamaged(DamageInfo info)
        {
            _hurtTime = HurtIFrames;
            _flash.Flash(0.12f);
            Vector3 away = transform.position - info.SourcePosition;
            away.y = 0f;
            if (away.sqrMagnitude > 0.0001f) AddImpulse(away.normalized * info.Knockback * 1.5f);
            if (IsoCameraRig.Instance != null) IsoCameraRig.Instance.Shake(0.45f);
            HitStop.Do(0.04f);
            Core.Sfx.Play(Core.SfxId.Hurt);
        }

        void OnDied()
        {
            IsDead = true;
            _respawnTimer = RespawnDelay;
            Avatar.SetDowned(true);
            Combat.CancelAttack();
            _planarVelocity = Vector3.zero;
            if (Hud.Instance != null) Hud.Instance.Toast("You were knocked out!\nReturning to the hub...", RespawnDelay);
            Shard.Burst(transform.position + Vector3.up * 0.8f, PaletteColor.ClothBlue, 6, 4f);
        }

        void Respawn()
        {
            IsDead = false;
            Avatar.SetDowned(false);
            Health.Revive();
            _hurtTime = 1.5f;
            if (OnRespawn != null) OnRespawn();
            else Teleport(RespawnPoint);
        }

        public void Teleport(Vector3 position)
        {
            _controller.enabled = false;
            transform.position = position;
            _controller.enabled = true;
            _planarVelocity = Vector3.zero;
            _impulse = Vector3.zero;
            _verticalVelocity = 0f;
            if (IsoCameraRig.Instance != null) IsoCameraRig.Instance.SnapToTarget();
        }
    }
}
