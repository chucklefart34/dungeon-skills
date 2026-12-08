using System.Collections.Generic;
using DungeonSkills.CameraRig;
using DungeonSkills.Combat;
using DungeonSkills.Items;
using DungeonSkills.Player;
using DungeonSkills.Progression;
using DungeonSkills.UI;
using DungeonSkills.Visual;
using UnityEngine;

namespace DungeonSkills.Mining
{
    /// <summary>One kind of minable deposit. Later, the Mining skill will make these faster and luckier.</summary>
    public class OreNodeDefinition
    {
        public string Id;
        public string DisplayName;
        public int Hits = 3;
        public int MinDepth;
        /// <summary>Mining level needed to break this node.</summary>
        public int RequiredLevel;
        public float Xp = 8f;
        public PaletteColor Rock = PaletteColor.Stone;
        public PaletteColor Ore = PaletteColor.Copper;
        public bool Crystal;   // glowing crystal node instead of rock + ore chunks
        public LootTable Loot;

        public static readonly OreNodeDefinition Copper = new OreNodeDefinition
        {
            Id = "copper", DisplayName = "Copper Deposit", Hits = 3, Ore = PaletteColor.Copper, Xp = 8f,
            Loot = new LootTable().Item("copper_ore", 1f, 2, 3).Item("gold_nugget", 0.04f)
        };

        public static readonly OreNodeDefinition Iron = new OreNodeDefinition
        {
            Id = "iron", DisplayName = "Iron Deposit", Hits = 4, MinDepth = 2, RequiredLevel = SkillInfo.IronLevel, Xp = 16f, Rock = PaletteColor.StoneDark, Ore = PaletteColor.IronOre,
            Loot = new LootTable().Item("iron_ore", 1f, 2, 3).Item("copper_ore", 0.4f, 1, 2).Item("gold_nugget", 0.06f).Item("miners_lamp", 0.015f)
        };

        public static readonly OreNodeDefinition Gold = new OreNodeDefinition
        {
            Id = "gold", DisplayName = "Gold Vein", Hits = 5, MinDepth = 3, RequiredLevel = SkillInfo.GoldLevel, Xp = 35f, Rock = PaletteColor.StoneDark, Ore = PaletteColor.Gold,
            Loot = new LootTable().Item("gold_nugget", 1f, 1, 2).Item("iron_ore", 0.5f, 1, 2).Item("gold_ring", 0.03f)
        };

        public static readonly OreNodeDefinition Glacite = new OreNodeDefinition
        {
            Id = "glacite", DisplayName = "Glacite Deposit", Hits = 6, MinDepth = 1, RequiredLevel = SkillInfo.GlaciteLevel, Xp = 60f, Rock = PaletteColor.WolfGrey, Ore = PaletteColor.Ice,
            Loot = new LootTable().Item("glacite_ore", 1f, 2, 3).Item("frost_shard", 0.5f, 1, 2).Item("geode_charm", 0.01f).Item("pet_egg_rock", 0.003f)
        };

        public static readonly OreNodeDefinition Aurora = new OreNodeDefinition
        {
            Id = "aurora", DisplayName = "Aurora Vein", Hits = 8, MinDepth = 3, RequiredLevel = SkillInfo.AuroraLevel, Xp = 120f, Rock = PaletteColor.IceDeep, Ore = PaletteColor.Portal,
            Loot = new LootTable().Item("aurora_crystal", 1f, 1, 2).Item("glacite_ore", 0.6f, 1, 2).Item("permafrost_core", 0.05f).Item("pet_egg_rock", 0.006f)
        };

        public static readonly OreNodeDefinition IceCluster = new OreNodeDefinition
        {
            Id = "ice", DisplayName = "Ice Cluster", Hits = 4, Crystal = true, Xp = 30f, Ore = PaletteColor.Frost,
            Loot = new LootTable().Item("frost_shard", 1f, 2, 4).Item("aurora_crystal", 0.05f)
        };

        public static readonly OreNodeDefinition CrystalCluster = new OreNodeDefinition
        {
            Id = "crystal", DisplayName = "Crystal Cluster", Hits = 3, Crystal = true, Xp = 10f, Ore = PaletteColor.Crystal,
            Loot = new LootTable().Item("crystal_shard", 1f, 2, 3).Item("prismatic_shard", 0.08f).Item("pet_egg_rock", 0.002f)
        };
    }

    /// <summary>
    /// A minable rock in the world. Walk up and press Use: the player swings a pickaxe until
    /// it breaks, then the ore spills out as loot.
    /// </summary>
    public class OreNode : MonoBehaviour
    {
        static readonly System.Random Rng = new System.Random();
        static readonly Dictionary<string, Mesh> Meshes = new Dictionary<string, Mesh>();

        public OreNodeDefinition Def { get; private set; }
        public bool Broken { get; private set; }
        public int HitsTaken => Def.Hits - _hitsLeft;

        int _hitsLeft;
        Transform _visual;
        float _shake;

        public static OreNode Spawn(OreNodeDefinition def, Transform parent, Vector3 worldPos, int variant)
        {
            var go = new GameObject(def.DisplayName);
            go.transform.SetParent(parent, false);
            go.transform.position = worldPos;
            go.transform.rotation = Quaternion.Euler(0f, variant * 73f % 360f, 0f);

            var node = go.AddComponent<OreNode>();
            node.Def = def;
            node._hitsLeft = def.Hits;
            node._visual = new GameObject("Visual").transform;
            node._visual.SetParent(go.transform, false);
            SceneUtil.MeshObject("Rock", RockMesh(def, variant % 3), node._visual, Vector3.zero);
            SceneUtil.MeshObject("Ore", OreMesh(def, variant % 3), node._visual, Vector3.zero, 0f, 1f, def.Crystal ? LowPolyMaterials.Glow : null, !def.Crystal);
            go.AddComponent<FlashController>();

            var col = go.AddComponent<CapsuleCollider>();
            col.radius = 0.75f;
            col.height = 1.6f;
            col.center = new Vector3(0f, 0.6f, 0f);

            var use = go.AddComponent<Interactable>();
            use.DisplayName = def.RequiredLevel > 0 ? $"{def.DisplayName} (Mining {def.RequiredLevel})" : def.DisplayName;
            use.Verb = "Mine";
            use.Radius = 2.3f;
            use.OnInteract = () =>
            {
                var player = PlayerController.Instance;
                var profile = PlayerProfile.Current;
                if (profile != null && profile.SkillLevel(SkillType.Mining) < def.RequiredLevel)
                {
                    DungeonSkills.Core.Sfx.Play(DungeonSkills.Core.SfxId.Error, 0.6f);
                    if (Hud.Instance != null)
                        Hud.Instance.Toast($"You need Mining level {def.RequiredLevel} to mine this.\nBreak copper and crystal deposits to level up.", 2.5f);
                    return;
                }
                if (player != null && player.Mining != null) player.Mining.Begin(node);
            };
            return node;
        }

        /// <summary>One pickaxe strike. Returns true when the node breaks.</summary>
        public bool Hit()
        {
            if (Broken) return true;
            _hitsLeft--;
            _shake = 0.25f;
            GetComponent<FlashController>().Flash(0.06f);
            Shard.Burst(transform.position + Vector3.up * 0.7f, Def.Crystal ? Def.Ore : Def.Rock, 4, 3f, 0.6f);
            if (IsoCameraRig.Instance != null) IsoCameraRig.Instance.Shake(0.12f);
            HitStop.Do(0.03f);
            DungeonSkills.Core.Sfx.Play(DungeonSkills.Core.SfxId.Mine, 0.7f, Def.Crystal ? 1.3f : 1f);
            if (_hitsLeft > 0) return false;
            DungeonSkills.Core.Sfx.Play(DungeonSkills.Core.SfxId.MineBreak, 0.8f);

            Broken = true;
            Shard.Burst(transform.position + Vector3.up * 0.6f, Def.Ore, 10, 5f);
            Shard.Burst(transform.position + Vector3.up * 0.4f, Def.Rock, 8, 4f);
            var profile = PlayerProfile.Current;
            float fortune = profile != null ? SkillInfo.MiningFortune(profile.SkillLevel(SkillType.Mining)) : 0f;
            if (PlayerController.Instance != null) fortune += PlayerController.Instance.Stats.MiningFortune / 100f;
            LootPickup.Drop(Def.Loot, transform.position, Rng, fortune, null, 1f);
            SkillRewards.Grant(SkillType.Mining, Def.Xp);
            Destroy(gameObject);
            return true;
        }

        void Update()
        {
            if (_shake <= 0f) return;
            _shake -= Time.deltaTime;
            float k = Mathf.Max(0f, _shake) * 4f;
            _visual.localPosition = new Vector3(Mathf.Sin(Time.time * 70f) * 0.06f * k, 0f, Mathf.Cos(Time.time * 55f) * 0.04f * k);
            _visual.localScale = Vector3.one * (1f + 0.08f * k);
        }

        // ------------------------------------------------------------ Models

        static Mesh RockMesh(OreNodeDefinition def, int variant)
        {
            string key = "rock_" + def.Id + variant;
            if (Meshes.TryGetValue(key, out var m) && m != null) return m;
            var b = new MeshBuilder();
            if (def.Crystal)
            {
                b.Blob(new Vector3(0f, 0.2f, 0f), new Vector3(0.85f, 0.35f, 0.8f), PaletteColor.StoneDark, 700 + variant, 0.25f);
            }
            else
            {
                b.Blob(new Vector3(0f, 0.55f, 0f), new Vector3(0.85f, 0.65f, 0.8f), def.Rock, 710 + variant, 0.28f);
                b.Blob(new Vector3(0.45f, 0.25f, 0.35f), new Vector3(0.4f, 0.3f, 0.38f), def.Rock, 720 + variant, 0.3f);
            }
            m = b.ToMesh(key);
            Meshes[key] = m;
            return m;
        }

        static Mesh OreMesh(OreNodeDefinition def, int variant)
        {
            string key = "ore_" + def.Id + variant;
            if (Meshes.TryGetValue(key, out var m) && m != null) return m;
            var b = new MeshBuilder();
            var rng = new System.Random(800 + variant);
            if (def.Crystal)
            {
                for (int i = 0; i < 5; i++)
                {
                    float yaw = i * 72f + (float)rng.NextDouble() * 30f;
                    float tilt = i == 0 ? 0f : 25f + (float)rng.NextDouble() * 15f;
                    float h = i == 0 ? 1.6f : 0.8f + (float)rng.NextDouble() * 0.5f;
                    b.SetTransform(new Vector3(0f, 0.3f, 0f), Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(tilt, 0f, 0f));
                    b.Crystal(new Vector3(0f, h * 0.35f, 0f), 0.14f + h * 0.08f, h, i % 2 == 0 ? def.Ore : PaletteColor.CrystalDeep, 5);
                }
                b.ResetTransform();
            }
            else
            {
                for (int i = 0; i < 6; i++)
                {
                    float yaw = (float)rng.NextDouble() * 360f;
                    float y = 0.35f + (float)rng.NextDouble() * 0.6f;
                    var dir = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
                    var p = dir * (0.62f + (float)rng.NextDouble() * 0.12f) + Vector3.up * y;
                    b.Blob(p, Vector3.one * (0.13f + (float)rng.NextDouble() * 0.08f), def.Ore, rng.Next(), 0.25f);
                }
            }
            m = b.ToMesh(key);
            Meshes[key] = m;
            return m;
        }
    }
}
