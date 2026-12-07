using System.Collections.Generic;
using DungeonSkills.Visual;
using UnityEngine;

namespace DungeonSkills.Enemies
{
    /// <summary>All enemy types and their low-poly models.</summary>
    public static class EnemyLibrary
    {
        static EnemyDefinition _slime, _beetle, _bat, _glowcap, _golem, _boss;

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
                .Item("slime_saber", 0.015f).Item("gloop_hammer", 0.006f).Item("slime_charm", 0.01f).Item("slime_helmet", 0.012f).Item("slime_chest", 0.008f).Item("slime_boots", 0.012f);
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
                .Item("bat_fang", 0.015f).Item("bat_charm", 0.01f).Item("swift_feather", 0.006f).Item("nightwing", 0.003f)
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
                default:
                    SceneUtil.MeshObject("Slime", SlimeMesh(), body, Vector3.zero);
                    break;
            }
            return model;
        }

        static Mesh SlimeMesh() => Cached("slime", () =>
        {
            var b = new MeshBuilder();
            b.Blob(new Vector3(0f, 0.42f, 0f), new Vector3(0.62f, 0.44f, 0.62f), PaletteColor.Slime, 11, 0.12f);
            b.Prism(new Vector3(0f, 0f, 0f), 0.55f, 0.62f, 0.12f, 8, PaletteColor.SlimeDark, PaletteColor.SlimeDark, 0f, true);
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

        static Mesh BatBodyMesh() => Cached("batbody", () =>
        {
            var b = new MeshBuilder();
            b.Blob(new Vector3(0f, 1.2f, 0f), new Vector3(0.24f, 0.26f, 0.26f), PaletteColor.ShellDark, 41, 0.15f);
            b.Prism(new Vector3(-0.1f, 1.38f, 0.05f), 0.06f, 0f, 0.16f, 4, PaletteColor.ShellDark);
            b.Prism(new Vector3(0.1f, 1.38f, 0.05f), 0.06f, 0f, 0.16f, 4, PaletteColor.ShellDark);
            b.Box(new Vector3(-0.08f, 1.25f, 0.23f), new Vector3(0.06f, 0.05f, 0.03f), PaletteColor.Hurt);
            b.Box(new Vector3(0.08f, 1.25f, 0.23f), new Vector3(0.06f, 0.05f, 0.03f), PaletteColor.Hurt);
            return b.ToMesh("Bat");
        });

        static Mesh BatWingMesh(float side) => Cached("batwing" + side, () =>
        {
            var b = new MeshBuilder();
            b.DoubleQuad(Vector3.zero, new Vector3(side * 0.7f, 0.15f, 0.05f), new Vector3(side * 0.6f, -0.2f, -0.05f), new Vector3(side * 0.15f, -0.15f, 0f), PaletteColor.Shell);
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

        static Mesh GolemMesh(bool boss) => Cached(boss ? "bossbody" : "golembody", () =>
        {
            var b = new MeshBuilder();
            var stone = boss ? PaletteColor.StoneDark : PaletteColor.Stone;
            var dark = boss ? PaletteColor.ShellDark : PaletteColor.StoneDark;
            b.Box(new Vector3(-0.22f, 0.25f, 0f), new Vector3(0.28f, 0.5f, 0.3f), dark);
            b.Box(new Vector3(0.22f, 0.25f, 0f), new Vector3(0.28f, 0.5f, 0.3f), dark);
            b.Blob(new Vector3(0f, 0.95f, 0f), new Vector3(0.6f, 0.5f, 0.45f), stone, boss ? 71 : 72, 0.15f);
            b.Box(new Vector3(0f, 1.5f, 0.05f), new Vector3(0.38f, 0.32f, 0.34f), stone, PaletteColor.Moss);
            b.Box(new Vector3(-0.1f, 1.52f, 0.23f), new Vector3(0.08f, 0.06f, 0.02f), PaletteColor.Ember);
            b.Box(new Vector3(0.1f, 1.52f, 0.23f), new Vector3(0.08f, 0.06f, 0.02f), PaletteColor.Ember);
            foreach (float side in new[] { -1f, 1f })
            {
                b.Blob(new Vector3(side * 0.68f, 1.1f, 0f), new Vector3(0.26f, 0.22f, 0.24f), dark, boss ? 73 : 74, 0.2f);
                b.Box(new Vector3(side * 0.75f, 0.7f, 0.05f), new Vector3(0.26f, 0.6f, 0.26f), stone);
            }
            return b.ToMesh("Golem");
        });

        static Mesh GolemCoreMesh(bool boss) => Cached(boss ? "bosscore" : "golemcore", () =>
        {
            var b = new MeshBuilder();
            var gem = boss ? PaletteColor.Hurt : PaletteColor.Crystal;
            b.Crystal(new Vector3(0f, 0.95f, 0.38f), 0.12f, 0.35f, gem, 4);
            if (boss)
            {
                foreach (float side in new[] { -1f, 1f })
                {
                    b.SetTransform(new Vector3(side * 0.62f, 1.3f, 0f), Quaternion.Euler(0f, 0f, -side * 25f));
                    b.Crystal(Vector3.zero, 0.1f, 0.5f, PaletteColor.Gold, 5);
                }
                b.SetTransform(new Vector3(0f, 1.25f, -0.35f), Quaternion.Euler(-30f, 0f, 0f));
                b.Crystal(Vector3.zero, 0.12f, 0.6f, PaletteColor.Hurt, 5);
                b.ResetTransform();
            }
            else
            {
                b.SetTransform(new Vector3(0.2f, 1.25f, -0.3f), Quaternion.Euler(-25f, 0f, 15f));
                b.Crystal(Vector3.zero, 0.08f, 0.35f, PaletteColor.Crystal, 5);
                b.ResetTransform();
            }
            return b.ToMesh("GolemCore");
        });

        public static Mesh ProjectileMesh(string id) => id == "spore" ? SporeProjectileMesh() : ShardProjectileMesh();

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
