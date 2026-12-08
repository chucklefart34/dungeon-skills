using System.Collections.Generic;
using DungeonSkills.Visual;
using UnityEngine;

namespace DungeonSkills.Enemies
{
    /// <summary>All enemy types and their low-poly models.</summary>
    public static class EnemyLibrary
    {
        static EnemyDefinition _slime, _beetle, _bat, _glowcap, _golem, _boss;
        static EnemyDefinition _frostSlime, _iceBat, _wolf, _sprite, _iceGolem, _titan;

        // ------------------------------------------------------------ Frozen Depths

        public static EnemyDefinition FrostSlime => _frostSlime != null ? _frostSlime : (_frostSlime = Make(d =>
        {
            d.Id = "frost_slime"; d.DisplayName = "Frost Slime"; d.Behavior = EnemyBehavior.MeleeLunge; d.ModelId = "frost_slime";
            d.MaxHealth = 110f; d.Damage = 24f; d.MoveSpeed = 3f; d.AggroRange = 8f; d.AttackRange = 2.7f;
            d.WindupTime = 0.45f; d.AttackCooldown = 1.3f; d.LungeSpeed = 11f; d.LungeTime = 0.3f;
            d.Radius = 0.55f; d.Height = 0.95f; d.BarHeight = 1.3f; d.BurstColor = PaletteColor.Ice;
            d.Loot = new Items.LootTable().Item("frost_shard", 0.8f, 1, 3).Item("slime_core", 0.15f).Coins(4, 9)
                .Item("frost_band", 0.008f).Item("frost_helmet", 0.006f).Item("frost_chest", 0.004f).Item("frost_boots", 0.006f).Item("pet_egg_slime", 0.002f);
            d.Xp = 18f;
        }));

        public static EnemyDefinition IceBat => _iceBat != null ? _iceBat : (_iceBat = Make(d =>
        {
            d.Id = "ice_bat"; d.DisplayName = "Ice Bat"; d.Behavior = EnemyBehavior.MeleeLunge; d.ModelId = "ice_bat";
            d.MaxHealth = 70f; d.Damage = 20f; d.MoveSpeed = 4.6f; d.AggroRange = 10f; d.AttackRange = 3.2f;
            d.WindupTime = 0.35f; d.AttackCooldown = 1.1f; d.LungeSpeed = 13f; d.LungeTime = 0.28f;
            d.Radius = 0.4f; d.Height = 1.5f; d.BarHeight = 1.9f; d.BurstColor = PaletteColor.Snow;
            d.Loot = new Items.LootTable().Item("frost_shard", 0.6f, 1, 2).Item("bat_wing", 0.5f, 1, 2).Coins(3, 7)
                .Item("snowflake_charm", 0.008f).Item("swift_feather", 0.01f).Item("pet_egg_bat", 0.003f);
            d.Xp = 16f;
        }));

        public static EnemyDefinition SnowWolf => _wolf != null ? _wolf : (_wolf = Make(d =>
        {
            d.Id = "snow_wolf"; d.DisplayName = "Snow Wolf"; d.Behavior = EnemyBehavior.MeleeLunge; d.ModelId = "wolf";
            d.MaxHealth = 140f; d.Damage = 30f; d.MoveSpeed = 4.4f; d.KnockbackResist = 0.3f; d.AggroRange = 11f; d.AttackRange = 3.6f;
            d.WindupTime = 0.4f; d.AttackCooldown = 1.2f; d.LungeSpeed = 15f; d.LungeTime = 0.3f;
            d.Radius = 0.55f; d.Height = 1.1f; d.BarHeight = 1.6f; d.BurstColor = PaletteColor.WolfGrey;
            d.Loot = new Items.LootTable().Item("wolf_pelt", 0.6f, 1, 2).Coins(5, 11)
                .Item("wolfclaw", 0.006f).Item("wolf_tooth_necklace", 0.006f).Item("wolf_helmet", 0.006f).Item("wolf_chest", 0.004f).Item("wolf_boots", 0.006f);
            d.Xp = 24f;
        }));

        public static EnemyDefinition FrostSprite => _sprite != null ? _sprite : (_sprite = Make(d =>
        {
            d.Id = "frost_sprite"; d.DisplayName = "Frost Sprite"; d.Behavior = EnemyBehavior.RangedShooter; d.ModelId = "sprite";
            d.MaxHealth = 80f; d.Damage = 26f; d.MoveSpeed = 3.2f; d.AggroRange = 12f; d.AttackRange = 12f; d.PreferredRange = 8f;
            d.WindupTime = 0.6f; d.AttackCooldown = 1.9f; d.ProjectileSpeed = 11f; d.ProjectileId = "ice"; d.VolleyCount = 3; d.VolleySpread = 25f;
            d.Radius = 0.45f; d.Height = 1.4f; d.BarHeight = 1.9f; d.BurstColor = PaletteColor.Frost;
            d.Loot = new Items.LootTable().Item("frost_shard", 0.9f, 2, 3).Item("aurora_crystal", 0.02f).Coins(4, 9)
                .Item("icicle_dagger", 0.01f).Item("aurora_charm", 0.002f).Item("aurora_helmet", 0.002f).Item("aurora_boots", 0.002f);
            d.Xp = 22f;
        }));

        public static EnemyDefinition IceGolem => _iceGolem != null ? _iceGolem : (_iceGolem = Make(d =>
        {
            d.Id = "ice_golem"; d.DisplayName = "Ice Golem"; d.Behavior = EnemyBehavior.MeleeLunge; d.ModelId = "ice_golem";
            d.MaxHealth = 320f; d.Damage = 45f; d.MoveSpeed = 2.1f; d.KnockbackResist = 0.8f; d.AggroRange = 8f; d.AttackRange = 2.6f;
            d.WindupTime = 0.75f; d.AttackCooldown = 1.7f; d.LungeSpeed = 7f; d.LungeTime = 0.35f;
            d.Radius = 0.7f; d.Height = 1.7f; d.BarHeight = 2.2f; d.BurstColor = PaletteColor.Ice;
            d.Loot = new Items.LootTable().Item("glacite_ore", 0.6f, 1, 3).Item("permafrost_core", 0.06f).Item("iron_ore", 0.5f, 2, 3).Coins(10, 20)
                .Item("glacial_greataxe", 0.003f).Item("glacite_pickaxe", 0.003f).Item("frost_chest", 0.01f).Item("pet_egg_rock", 0.004f);
            d.Xp = 45f;
        }));

        /// <summary>Elite of the Frozen Depths.</summary>
        public static EnemyDefinition GlacierTitan => _titan != null ? _titan : (_titan = Make(d =>
        {
            d.Id = "glacier_titan"; d.DisplayName = "Glacier Titan"; d.Behavior = EnemyBehavior.Boss; d.IsBoss = true; d.ModelId = "titan";
            d.MaxHealth = 2600f; d.Damage = 55f; d.MoveSpeed = 2.4f; d.KnockbackResist = 0.95f; d.AggroRange = 13f; d.AttackRange = 13f;
            d.WindupTime = 0.95f; d.AttackCooldown = 1.4f; d.ProjectileSpeed = 10f; d.ProjectileId = "ice"; d.VolleyCount = 7; d.VolleySpread = 90f; d.SlamRadius = 4f;
            d.Radius = 1.25f; d.Height = 3.2f; d.BarHeight = 3.9f; d.BurstColor = PaletteColor.Frost;
            d.Loot = new Items.LootTable()
                .Item("frozen_heart", 1f).Item("titans_maul", 0.12f).Item("frozen_heart_amulet", 0.25f).Item("pet_egg_titan", 0.06f)
                .Item("glacier_helmet", 0.08f).Item("glacier_chest", 0.05f).Item("glacier_boots", 0.08f)
                .Item("aurora_crystal", 1f, 2, 4).Item("permafrost_core", 0.8f, 1, 2).Item("glacite_ore", 1f, 4, 8)
                .Coins(300, 550);
            d.Xp = 800f;
        }));

        public static EnemyDefinition Slime => _slime != null ? _slime : (_slime = Make(d =>
        {
            d.Id = "slime";
            d.DisplayName = "Slime";
            d.Behavior = EnemyBehavior.MeleeLunge;
            d.ModelId = "slime";
            d.MaxHealth = 36f;
            d.Damage = 9f;
            d.MoveSpeed = 2.8f;
            d.AggroRange = 7.5f;
            d.AttackRange = 2.6f;
            d.WindupTime = 0.5f;
            d.AttackCooldown = 1.4f;
            d.LungeSpeed = 10f;
            d.LungeTime = 0.3f;
            d.Radius = 0.5f;
            d.Height = 0.9f;
            d.BarHeight = 1.25f;
            d.BurstColor = PaletteColor.Slime;
            d.Loot = new Items.LootTable().Item("slime_gel", 0.75f, 1, 2).Item("slime_core", 0.1f).Coins(1, 3)
                .Item("slime_saber", 0.015f).Item("gloop_hammer", 0.006f).Item("pet_egg_slime", 0.0015f).Item("slime_charm", 0.01f).Item("slime_helmet", 0.012f).Item("slime_chest", 0.008f).Item("slime_boots", 0.012f);
            d.Xp = 6f;
        }));

        public static EnemyDefinition CrystalBeetle => _beetle != null ? _beetle : (_beetle = Make(d =>
        {
            d.Id = "crystal_beetle";
            d.DisplayName = "Crystal Beetle";
            d.Behavior = EnemyBehavior.RangedShooter;
            d.ModelId = "beetle";
            d.MaxHealth = 26f;
            d.Damage = 11f;
            d.MoveSpeed = 2.6f;
            d.KnockbackResist = 0.3f;
            d.AggroRange = 10f;
            d.AttackRange = 11f;
            d.PreferredRange = 7f;
            d.WindupTime = 0.7f;
            d.AttackCooldown = 2.3f;
            d.ProjectileSpeed = 9f;
            d.Radius = 0.55f;
            d.Height = 1f;
            d.BarHeight = 1.5f;
            d.BurstColor = PaletteColor.Crystal;
            d.Loot = new Items.LootTable().Item("crystal_shard", 0.7f, 1, 2).Item("prismatic_shard", 0.05f).Coins(2, 5)
                .Item("beetle_carapace", 0.3f).Item("beetle_pike", 0.008f).Item("beetle_brooch", 0.008f)
                .Item("beetle_helmet", 0.004f).Item("beetle_chest", 0.003f).Item("beetle_boots", 0.004f)
                .Item("crystal_edge", 0.01f).Item("crystal_lens", 0.006f).Item("crystal_helmet", 0.003f).Item("crystal_chest", 0.002f).Item("crystal_boots", 0.003f);
            d.Xp = 8f;
        }));

        public static EnemyDefinition CaveBat => _bat != null ? _bat : (_bat = Make(d =>
        {
            d.Id = "cave_bat";
            d.DisplayName = "Cave Bat";
            d.Behavior = EnemyBehavior.MeleeLunge;
            d.ModelId = "bat";
            d.MaxHealth = 18f;
            d.Damage = 6f;
            d.MoveSpeed = 4.4f;
            d.AggroRange = 9f;
            d.AttackRange = 3.2f;
            d.WindupTime = 0.35f;
            d.AttackCooldown = 1.1f;
            d.LungeSpeed = 13f;
            d.LungeTime = 0.28f;
            d.Radius = 0.4f;
            d.Height = 1f;
            d.BarHeight = 1.9f;
            d.BurstColor = PaletteColor.ShellDark;
            d.Loot = new Items.LootTable().Item("bat_wing", 0.7f, 1, 2).Coins(1, 2)
                .Item("bat_fang", 0.015f).Item("bat_charm", 0.01f).Item("pet_egg_bat", 0.0015f).Item("swift_feather", 0.006f).Item("nightwing", 0.003f)
                .Item("bat_helmet", 0.006f).Item("bat_chest", 0.004f).Item("bat_boots", 0.006f);
            d.Xp = 5f;
        }));

        public static EnemyDefinition Glowcap => _glowcap != null ? _glowcap : (_glowcap = Make(d =>
        {
            d.Id = "glowcap";
            d.DisplayName = "Glowcap";
            d.Behavior = EnemyBehavior.RangedShooter;
            d.ModelId = "glowcap";
            d.ProjectileId = "spore";
            d.MaxHealth = 30f;
            d.Damage = 9f;
            d.MoveSpeed = 1.4f;
            d.AggroRange = 9f;
            d.AttackRange = 10f;
            d.PreferredRange = 6f;
            d.WindupTime = 0.6f;
            d.AttackCooldown = 2.6f;
            d.ProjectileSpeed = 6.5f;
            d.VolleyCount = 3;
            d.VolleySpread = 30f;
            d.Radius = 0.5f;
            d.Height = 1.1f;
            d.BarHeight = 1.6f;
            d.BurstColor = PaletteColor.Slime;
            d.Loot = new Items.LootTable().Item("glowcap_spore", 0.75f, 1, 3).Coins(1, 4)
                .Item("glowcap_mace", 0.012f).Item("lucky_clover", 0.012f).Item("spore_scepter", 0.006f).Item("spore_pouch", 0.01f)
                .Item("spore_helmet", 0.006f).Item("spore_chest", 0.004f).Item("spore_boots", 0.006f);
            d.Xp = 7f;
        }));

        public static EnemyDefinition StoneGolem => _golem != null ? _golem : (_golem = Make(d =>
        {
            d.Id = "stone_golem";
            d.DisplayName = "Stone Golem";
            d.Behavior = EnemyBehavior.MeleeLunge;
            d.ModelId = "golem";
            d.MaxHealth = 95f;
            d.Damage = 18f;
            d.MoveSpeed = 1.9f;
            d.KnockbackResist = 0.75f;
            d.AggroRange = 7f;
            d.AttackRange = 2.4f;
            d.WindupTime = 0.8f;
            d.AttackCooldown = 1.8f;
            d.LungeSpeed = 6f;
            d.LungeTime = 0.35f;
            d.Radius = 0.65f;
            d.Height = 1.6f;
            d.BarHeight = 2.1f;
            d.BurstColor = PaletteColor.StoneLight;
            d.Loot = new Items.LootTable().Item("golem_fragment", 0.5f, 1, 2).Item("copper_ore", 0.5f, 1, 3).Item("iron_ore", 0.25f, 1, 2).Coins(4, 9)
                .Item("golem_maul", 0.01f).Item("golem_fist", 0.006f).Item("golem_ring", 0.006f).Item("geode_charm", 0.008f).Item("golem_helmet", 0.008f).Item("golem_chest", 0.005f).Item("golem_boots", 0.008f)
                .Item("miner_helmet", 0.01f).Item("miner_boots", 0.01f);
            d.Xp = 15f;
        }));

        /// <summary>The rare elite that can guard the Crystal Heart. Drops the Gemheart, and sometimes Heartsplitter.</summary>
        public static EnemyDefinition GemheartGolem => _boss != null ? _boss : (_boss = Make(d =>
        {
            d.Id = "gemheart_golem";
            d.DisplayName = "Gemheart Golem";
            d.Behavior = EnemyBehavior.Boss;
            d.IsBoss = true;
            d.ModelId = "boss";
            d.MaxHealth = 750f;
            d.Damage = 26f;
            d.MoveSpeed = 2.3f;
            d.KnockbackResist = 0.95f;
            d.AggroRange = 12f;
            d.AttackRange = 12f;
            d.WindupTime = 1.0f;
            d.AttackCooldown = 1.6f;
            d.ProjectileSpeed = 8.5f;
            d.VolleyCount = 5;
            d.VolleySpread = 70f;
            d.SlamRadius = 3.4f;
            d.Radius = 1.15f;
            d.Height = 3f;
            d.BarHeight = 3.6f;
            d.BurstColor = PaletteColor.Hurt;
            d.Loot = new Items.LootTable()
                .Item("gemheart", 1f).Item("heartsplitter", 0.15f).Item("gemheart_amulet", 0.3f).Item("titan_ring", 0.08f).Item("executioner", 0.05f)
                .Item("crystal_helmet", 0.12f).Item("crystal_chest", 0.08f).Item("crystal_boots", 0.12f).Item("golem_chest", 0.2f)
                .Item("gold_nugget", 1f, 2, 4).Item("prismatic_shard", 0.8f, 1, 2).Item("iron_ore", 1f, 3, 6)
                .Coins(80, 150);
            d.Xp = 250f;
        }));

        static EnemyDefinition Make(System.Action<EnemyDefinition> setup)
        {
            var d = ScriptableObject.CreateInstance<EnemyDefinition>();
            setup(d);
            d.name = d.DisplayName;
            return d;
        }

        // ---------------------------------------------------------------- Models

        static readonly Dictionary<string, Mesh> Meshes = new Dictionary<string, Mesh>();

        static Mesh Cached(string key, System.Func<Mesh> build)
        {
            if (!Meshes.TryGetValue(key, out var m) || m == null) Meshes[key] = m = build();
            return m;
        }

        public struct Model
        {
            public Transform Body;      // squash / bob target
            public Transform GlowPart;  // optional glowing part used for telegraphs
            public Transform WingL, WingR;
        }

        public static Model BuildModel(string modelId, Transform parent)
        {
            var body = new GameObject("Body").transform;
            body.SetParent(parent, false);
            var model = new Model { Body = body };

            switch (modelId)
            {
                case "beetle":
                    SceneUtil.MeshObject("Shell", BeetleMesh(), body, Vector3.zero);
                    var crystal = SceneUtil.MeshObject("Crystals", BeetleCrystalMesh(), body, new Vector3(0f, 0.72f, -0.1f), 0f, 1f, LowPolyMaterials.Glow);
                    model.GlowPart = crystal.transform;
                    break;
                case "bat":
                {
                    SceneUtil.MeshObject("BatBody", BatBodyMesh(), body, Vector3.zero);
                    model.WingL = new GameObject("WingL").transform;
                    model.WingL.SetParent(body, false);
                    model.WingL.localPosition = new Vector3(-0.18f, 1.25f, 0f);
                    SceneUtil.MeshObject("Wing", BatWingMesh(-1f), model.WingL, Vector3.zero);
                    model.WingR = new GameObject("WingR").transform;
                    model.WingR.SetParent(body, false);
                    model.WingR.localPosition = new Vector3(0.18f, 1.25f, 0f);
                    SceneUtil.MeshObject("Wing", BatWingMesh(1f), model.WingR, Vector3.zero);
                    break;
                }
                case "glowcap":
                {
                    SceneUtil.MeshObject("Stem", GlowcapStemMesh(), body, Vector3.zero);
                    var cap = SceneUtil.MeshObject("Cap", GlowcapCapMesh(), body, Vector3.zero, 0f, 1f, LowPolyMaterials.Glow);
                    model.GlowPart = cap.transform;
                    break;
                }
                case "golem":
                case "boss":
                {
                    bool boss = modelId == "boss";
                    SceneUtil.MeshObject("Golem", GolemMesh(boss), body, Vector3.zero, 0f, boss ? 1.9f : 1f);
                    var core = SceneUtil.MeshObject("Core", GolemCoreMesh(boss), body, Vector3.zero, 0f, boss ? 1.9f : 1f, LowPolyMaterials.Glow);
                    model.GlowPart = core.transform;
                    break;
                }
                case "frost_slime":
                    SceneUtil.MeshObject("Slime", SlimeMesh(PaletteColor.Ice, PaletteColor.IceDeep, "frostslime"), body, Vector3.zero);
                    break;
                case "ice_bat":
                {
                    SceneUtil.MeshObject("BatBody", BatBodyMesh(PaletteColor.Snow, PaletteColor.Frost, "icebat"), body, Vector3.zero);
                    model.WingL = new GameObject("WingL").transform;
                    model.WingL.SetParent(body, false);
                    model.WingL.localPosition = new Vector3(-0.18f, 1.25f, 0f);
                    SceneUtil.MeshObject("Wing", BatWingMesh(-1f, PaletteColor.Ice), model.WingL, Vector3.zero);
                    model.WingR = new GameObject("WingR").transform;
                    model.WingR.SetParent(body, false);
                    model.WingR.localPosition = new Vector3(0.18f, 1.25f, 0f);
                    SceneUtil.MeshObject("Wing", BatWingMesh(1f, PaletteColor.Ice), model.WingR, Vector3.zero);
                    break;
                }
                case "wolf":
                    SceneUtil.MeshObject("Wolf", WolfMesh(), body, Vector3.zero);
                    break;
                case "sprite":
                {
                    var core = SceneUtil.MeshObject("Sprite", SpriteMesh(), body, Vector3.zero, 0f, 1f, LowPolyMaterials.Glow);
                    model.GlowPart = core.transform;
                    break;
                }
                case "ice_golem":
                case "titan":
                {
                    bool titan = modelId == "titan";
                    SceneUtil.MeshObject("Golem", GolemMesh(titan, true), body, Vector3.zero, 0f, titan ? 2f : 1.05f);
                    var core = SceneUtil.MeshObject("Core", GolemCoreMesh(titan, true), body, Vector3.zero, 0f, titan ? 2f : 1.05f, LowPolyMaterials.Glow);
                    model.GlowPart = core.transform;
                    break;
                }
                default:
                    SceneUtil.MeshObject("Slime", SlimeMesh(), body, Vector3.zero);
                    break;
            }
            return model;
        }

        static Mesh SlimeMesh() => SlimeMesh(PaletteColor.Slime, PaletteColor.SlimeDark, "slime");

        static Mesh SlimeMesh(PaletteColor main, PaletteColor dark, string key) => Cached(key, () =>
        {
            var b = new MeshBuilder();
            b.Blob(new Vector3(0f, 0.42f, 0f), new Vector3(0.62f, 0.44f, 0.62f), main, 11, 0.12f);
            b.Prism(new Vector3(0f, 0f, 0f), 0.55f, 0.62f, 0.12f, 8, dark, dark, 0f, true);
            b.Blob(new Vector3(0.18f, 0.72f, 0.12f), new Vector3(0.14f, 0.08f, 0.12f), PaletteColor.White, 12, 0.1f);
            b.Box(new Vector3(-0.18f, 0.48f, 0.58f), new Vector3(0.1f, 0.16f, 0.04f), PaletteColor.Black);
            b.Box(new Vector3(0.18f, 0.48f, 0.58f), new Vector3(0.1f, 0.16f, 0.04f), PaletteColor.Black);
            return b.ToMesh("Slime");
        });

        static Mesh BeetleMesh() => Cached("beetle", () =>
        {
            var b = new MeshBuilder();
            b.Blob(new Vector3(0f, 0.45f, -0.05f), new Vector3(0.55f, 0.32f, 0.68f), PaletteColor.Shell, 21, 0.12f);
            b.Box(new Vector3(0f, 0.38f, 0.62f), new Vector3(0.42f, 0.28f, 0.3f), PaletteColor.ShellDark);
            b.Box(new Vector3(-0.12f, 0.42f, 0.78f), new Vector3(0.07f, 0.07f, 0.04f), PaletteColor.Ember);
            b.Box(new Vector3(0.12f, 0.42f, 0.78f), new Vector3(0.07f, 0.07f, 0.04f), PaletteColor.Ember);
            foreach (float side in new[] { -1f, 1f })
            {
                b.SetTransform(new Vector3(side * 0.14f, 0.32f, 0.82f), Quaternion.Euler(0f, side * 25f, 0f));
                b.Box(new Vector3(0f, 0f, 0.08f), new Vector3(0.05f, 0.05f, 0.2f), PaletteColor.ShellDark);
                for (int i = 0; i < 3; i++)
                {
                    float z = 0.35f - i * 0.35f;
                    b.SetTransform(new Vector3(side * 0.5f, 0.22f, z), Quaternion.Euler(0f, 0f, side * -35f));
                    b.Box(new Vector3(side * 0.12f, 0f, 0f), new Vector3(0.3f, 0.07f, 0.07f), PaletteColor.ShellDark);
                }
            }
            b.ResetTransform();
            return b.ToMesh("Beetle");
        });

        static Mesh BeetleCrystalMesh() => Cached("beetlecrystal", () =>
        {
            var b = new MeshBuilder();
            b.Crystal(new Vector3(0f, 0.12f, 0f), 0.13f, 0.5f, PaletteColor.Crystal);
            b.SetTransform(new Vector3(0.16f, 0.02f, 0.08f), Quaternion.Euler(0f, 0f, -25f));
            b.Crystal(Vector3.zero, 0.09f, 0.32f, PaletteColor.Crystal);
            b.SetTransform(new Vector3(-0.15f, 0.02f, -0.1f), Quaternion.Euler(10f, 0f, 25f));
            b.Crystal(Vector3.zero, 0.08f, 0.28f, PaletteColor.CrystalDeep);
            b.ResetTransform();
            return b.ToMesh("BeetleCrystals");
        });

        static Mesh BatBodyMesh() => BatBodyMesh(PaletteColor.ShellDark, PaletteColor.Hurt, "batbody");

        static Mesh BatBodyMesh(PaletteColor fur, PaletteColor eyes, string key) => Cached(key, () =>
        {
            var b = new MeshBuilder();
            b.Blob(new Vector3(0f, 1.2f, 0f), new Vector3(0.24f, 0.26f, 0.26f), fur, 41, 0.15f);
            b.Prism(new Vector3(-0.1f, 1.38f, 0.05f), 0.06f, 0f, 0.16f, 4, fur);
            b.Prism(new Vector3(0.1f, 1.38f, 0.05f), 0.06f, 0f, 0.16f, 4, fur);
            b.Box(new Vector3(-0.08f, 1.25f, 0.23f), new Vector3(0.06f, 0.05f, 0.03f), eyes);
            b.Box(new Vector3(0.08f, 1.25f, 0.23f), new Vector3(0.06f, 0.05f, 0.03f), eyes);
            return b.ToMesh("Bat");
        });

        static Mesh BatWingMesh(float side) => BatWingMesh(side, PaletteColor.Shell);

        static Mesh BatWingMesh(float side, PaletteColor color) => Cached("batwing" + side + color, () =>
        {
            var b = new MeshBuilder();
            b.DoubleQuad(Vector3.zero, new Vector3(side * 0.7f, 0.15f, 0.05f), new Vector3(side * 0.6f, -0.2f, -0.05f), new Vector3(side * 0.15f, -0.15f, 0f), color);
            return b.ToMesh("BatWing");
        });

        static Mesh GlowcapStemMesh() => Cached("glowstem", () =>
        {
            var b = new MeshBuilder();
            b.Prism(Vector3.zero, 0.3f, 0.2f, 0.75f, 6, PaletteColor.Cream);
            b.Box(new Vector3(-0.09f, 0.5f, 0.2f), new Vector3(0.06f, 0.1f, 0.04f), PaletteColor.Black);
            b.Box(new Vector3(0.09f, 0.5f, 0.2f), new Vector3(0.06f, 0.1f, 0.04f), PaletteColor.Black);
            return b.ToMesh("GlowcapStem");
        });

        static Mesh GlowcapCapMesh() => Cached("glowcap", () =>
        {
            var b = new MeshBuilder();
            b.Prism(new Vector3(0f, 0.7f, 0f), 0.62f, 0.15f, 0.38f, 8, PaletteColor.Slime, PaletteColor.Slime, 0f, true);
            b.Blob(new Vector3(0.25f, 0.95f, 0.1f), Vector3.one * 0.07f, PaletteColor.Crystal, 61, 0.1f);
            b.Blob(new Vector3(-0.2f, 0.98f, -0.15f), Vector3.one * 0.06f, PaletteColor.Crystal, 62, 0.1f);
            return b.ToMesh("GlowcapCap");
        });

        static Mesh GolemMesh(bool boss, bool ice = false) => Cached((boss ? "bossbody" : "golembody") + (ice ? "ice" : ""), () =>
        {
            var b = new MeshBuilder();
            var stone = ice ? (boss ? PaletteColor.IceDeep : PaletteColor.Ice) : boss ? PaletteColor.StoneDark : PaletteColor.Stone;
            var dark = ice ? (boss ? PaletteColor.WolfGrey : PaletteColor.IceDeep) : boss ? PaletteColor.ShellDark : PaletteColor.StoneDark;
            b.Box(new Vector3(-0.22f, 0.25f, 0f), new Vector3(0.28f, 0.5f, 0.3f), dark);
            b.Box(new Vector3(0.22f, 0.25f, 0f), new Vector3(0.28f, 0.5f, 0.3f), dark);
            b.Blob(new Vector3(0f, 0.95f, 0f), new Vector3(0.6f, 0.5f, 0.45f), stone, boss ? 71 : 72, 0.15f);
            b.Box(new Vector3(0f, 1.5f, 0.05f), new Vector3(0.38f, 0.32f, 0.34f), stone, ice ? PaletteColor.Snow : PaletteColor.Moss);
            var eye = ice ? PaletteColor.Frost : PaletteColor.Ember;
            b.Box(new Vector3(-0.1f, 1.52f, 0.23f), new Vector3(0.08f, 0.06f, 0.02f), eye);
            b.Box(new Vector3(0.1f, 1.52f, 0.23f), new Vector3(0.08f, 0.06f, 0.02f), eye);
            foreach (float side in new[] { -1f, 1f })
            {
                b.Blob(new Vector3(side * 0.68f, 1.1f, 0f), new Vector3(0.26f, 0.22f, 0.24f), dark, boss ? 73 : 74, 0.2f);
                b.Box(new Vector3(side * 0.75f, 0.7f, 0.05f), new Vector3(0.26f, 0.6f, 0.26f), stone);
            }
            return b.ToMesh("Golem");
        });

        static Mesh GolemCoreMesh(bool boss, bool ice = false) => Cached((boss ? "bosscore" : "golemcore") + (ice ? "ice" : ""), () =>
        {
            var b = new MeshBuilder();
            var gem = ice ? PaletteColor.Frost : boss ? PaletteColor.Hurt : PaletteColor.Crystal;
            b.Crystal(new Vector3(0f, 0.95f, 0.38f), 0.12f, 0.35f, gem, 4);
            if (boss)
            {
                foreach (float side in new[] { -1f, 1f })
                {
                    b.SetTransform(new Vector3(side * 0.62f, 1.3f, 0f), Quaternion.Euler(0f, 0f, -side * 25f));
                    b.Crystal(Vector3.zero, 0.1f, 0.5f, ice ? PaletteColor.Ice : PaletteColor.Gold, 5);
                }
                b.SetTransform(new Vector3(0f, 1.25f, -0.35f), Quaternion.Euler(-30f, 0f, 0f));
                b.Crystal(Vector3.zero, 0.12f, 0.6f, ice ? PaletteColor.Frost : PaletteColor.Hurt, 5);
                b.ResetTransform();
            }
            else
            {
                b.SetTransform(new Vector3(0.2f, 1.25f, -0.3f), Quaternion.Euler(-25f, 0f, 15f));
                b.Crystal(Vector3.zero, 0.08f, 0.35f, ice ? PaletteColor.Frost : PaletteColor.Crystal, 5);
                b.ResetTransform();
            }
            return b.ToMesh("GolemCore");
        });

        public static Mesh ProjectileMesh(string id) => id == "spore" ? SporeProjectileMesh() : id == "ice" ? IceProjectileMesh() : ShardProjectileMesh();

        static Mesh IceProjectileMesh() => Cached("iceprojectile", () =>
        {
            var b = new MeshBuilder();
            b.SetTransform(Vector3.zero, Quaternion.Euler(90f, 0f, 0f));
            b.Crystal(Vector3.zero, 0.12f, 0.6f, PaletteColor.Frost, 4);
            b.ResetTransform();
            return b.ToMesh("Icicle");
        });

        static Mesh WolfMesh() => Cached("wolf", () =>
        {
            var b = new MeshBuilder();
            var fur = PaletteColor.Snow;
            var shade = PaletteColor.SnowShade;
            // Body and chest.
            b.Blob(new Vector3(0f, 0.72f, -0.1f), new Vector3(0.34f, 0.3f, 0.62f), fur, 81, 0.12f);
            b.Blob(new Vector3(0f, 0.8f, 0.38f), new Vector3(0.3f, 0.32f, 0.3f), shade, 82, 0.12f);
            // Head, snout and ears.
            b.Box(new Vector3(0f, 1.02f, 0.66f), new Vector3(0.34f, 0.3f, 0.3f), fur);
            b.Box(new Vector3(0f, 0.94f, 0.88f), new Vector3(0.18f, 0.14f, 0.2f), shade);
            b.Box(new Vector3(0f, 0.97f, 0.99f), new Vector3(0.08f, 0.06f, 0.04f), PaletteColor.Black);
            b.Prism(new Vector3(-0.11f, 1.16f, 0.62f), 0.07f, 0f, 0.16f, 4, fur);
            b.Prism(new Vector3(0.11f, 1.16f, 0.62f), 0.07f, 0f, 0.16f, 4, fur);
            b.Box(new Vector3(-0.09f, 1.06f, 0.815f), new Vector3(0.06f, 0.04f, 0.02f), PaletteColor.Frost);
            b.Box(new Vector3(0.09f, 1.06f, 0.815f), new Vector3(0.06f, 0.04f, 0.02f), PaletteColor.Frost);
            // Legs.
            foreach (var p in new[] { new Vector3(-0.18f, 0.25f, 0.35f), new Vector3(0.18f, 0.25f, 0.35f), new Vector3(-0.18f, 0.25f, -0.5f), new Vector3(0.18f, 0.25f, -0.5f) })
                b.Box(p, new Vector3(0.12f, 0.5f, 0.12f), shade);
            // Tail.
            b.SetTransform(new Vector3(0f, 0.85f, -0.7f), Quaternion.Euler(-40f, 0f, 0f));
            b.Box(new Vector3(0f, 0f, -0.15f), new Vector3(0.12f, 0.12f, 0.36f), fur);
            b.ResetTransform();
            return b.ToMesh("Wolf");
        });

        static Mesh SpriteMesh() => Cached("frostsprite", () =>
        {
            var b = new MeshBuilder();
            b.Crystal(new Vector3(0f, 0.75f, 0f), 0.22f, 0.8f, PaletteColor.Frost, 6);
            b.SetTransform(new Vector3(0f, 1.1f, 0f), Quaternion.Euler(180f, 0f, 0f));
            b.Crystal(Vector3.zero, 0.2f, 0.4f, PaletteColor.Ice, 6);
            b.SetTransform(new Vector3(0.32f, 1.05f, 0f), Quaternion.Euler(0f, 0f, -60f));
            b.Crystal(Vector3.zero, 0.07f, 0.35f, PaletteColor.Frost, 4);
            b.SetTransform(new Vector3(-0.32f, 1.05f, 0f), Quaternion.Euler(0f, 0f, 60f));
            b.Crystal(Vector3.zero, 0.07f, 0.35f, PaletteColor.Frost, 4);
            b.ResetTransform();
            return b.ToMesh("FrostSprite");
        });

        static Mesh SporeProjectileMesh() => Cached("sporeprojectile", () =>
        {
            var b = new MeshBuilder();
            b.Blob(Vector3.zero, Vector3.one * 0.2f, PaletteColor.Slime, 63, 0.2f);
            return b.ToMesh("Spore");
        });

        /// <summary>A flat ring on the ground that warns where a slam will land.</summary>
        public static Mesh TelegraphRing() => Cached("telegraph", () =>
        {
            var b = new MeshBuilder();
            const int segs = 24;
            for (int i = 0; i < segs; i++)
            {
                float a0 = i / (float)segs * Mathf.PI * 2f, a1 = (i + 1) / (float)segs * Mathf.PI * 2f;
                var o0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0));
                var o1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
                b.Quad(o0 * 0.9f, o0, o1, o1 * 0.9f, PaletteColor.Hurt, Vector3.down);
            }
            return b.ToMesh("Telegraph");
        });

        public static Mesh ShardProjectileMesh() => Cached("shardprojectile", () =>
        {
            var b = new MeshBuilder();
            b.SetTransform(Vector3.zero, Quaternion.Euler(90f, 0f, 0f));
            b.Crystal(Vector3.zero, 0.14f, 0.55f, PaletteColor.Crystal, 4);
            b.ResetTransform();
            return b.ToMesh("CrystalShard");
        });
    }
}
