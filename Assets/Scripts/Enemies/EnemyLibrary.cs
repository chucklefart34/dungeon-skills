using System.Collections.Generic;
using DungeonSkills.Visual;
using UnityEngine;

namespace DungeonSkills.Enemies
{
    /// <summary>All enemy types and their low-poly models.</summary>
    public static class EnemyLibrary
    {
        static EnemyDefinition _slime, _beetle;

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
            d.Loot = new Items.LootTable().Item("slime_gel", 0.75f, 1, 2).Item("slime_core", 0.1f).Coins(1, 3);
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
            d.Loot = new Items.LootTable().Item("crystal_shard", 0.7f, 1, 2).Item("prismatic_shard", 0.05f).Coins(2, 5);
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
