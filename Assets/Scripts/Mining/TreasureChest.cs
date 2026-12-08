using System.Collections.Generic;
using DungeonSkills.Combat;
using DungeonSkills.Items;
using DungeonSkills.Player;
using DungeonSkills.Progression;
using DungeonSkills.UI;
using DungeonSkills.Visual;
using UnityEngine;

namespace DungeonSkills.Mining
{
    /// <summary>A chest that bursts open with loot. Ornate chests guard the deepest rooms.</summary>
    public class TreasureChest : MonoBehaviour
    {
        static readonly System.Random Rng = new System.Random();
        static readonly Dictionary<string, Mesh> Meshes = new Dictionary<string, Mesh>();

        public static readonly LootTable WoodenLoot = new LootTable()
            .Item("copper_ore", 0.6f, 2, 4).Item("iron_ore", 0.3f, 1, 2).Item("slime_core", 0.25f)
            .Item("crystal_shard", 0.4f, 1, 3).Item("prismatic_shard", 0.1f).Item("gold_nugget", 0.15f)
            .Item("lucky_clover", 0.06f).Item("miners_lamp", 0.05f).Item("miner_chest", 0.05f).Item("miner_helmet", 0.04f).Item("miner_boots", 0.04f)
            .Item("slime_saber", 0.05f).Item("bat_fang", 0.04f).Item("slime_charm", 0.05f).Item("bat_charm", 0.03f)
            .Item("copper_dagger", 0.04f).Item("copper_band", 0.05f).Item("spore_pouch", 0.04f).Item("geode_charm", 0.03f)
            .Item("bat_helmet", 0.03f).Item("spore_boots", 0.03f).Item("gloop_hammer", 0.02f)
            .Coins(10, 25);

        public static readonly LootTable OrnateLoot = new LootTable()
            .Item("prismatic_shard", 1f, 1, 2).Item("gold_nugget", 1f, 1, 3).Item("iron_ore", 0.8f, 2, 4)
            .Item("slime_core", 0.5f, 1, 2).Item("crystal_shard", 0.6f, 2, 4)
            .Item("crystal_edge", 0.12f).Item("golem_maul", 0.1f).Item("crystal_lens", 0.12f).Item("golem_ring", 0.12f).Item("gold_ring", 0.1f)
            .Item("golem_helmet", 0.08f).Item("golem_boots", 0.08f).Item("crystal_helmet", 0.05f).Item("crystal_boots", 0.05f)
            .Item("crystal_rapier", 0.06f).Item("gilded_cutlass", 0.06f).Item("vampiric_fang", 0.04f).Item("crystal_pickaxe", 0.04f)
            .Item("gilded_helmet", 0.05f).Item("gilded_chest", 0.03f).Item("gilded_boots", 0.05f).Item("beetle_chest", 0.04f)
            .Item("prismatic_prism", 0.05f).Item("vampire_tooth", 0.05f).Item("pet_egg_golden", 0.01f)
            .Coins(40, 80);

        Transform _lid;
        Interactable _use;
        LootTable _loot;
        bool _opened, _ornate;
        float _openTime;

        public static readonly LootTable FrozenLoot = new LootTable()
            .Item("frost_shard", 0.8f, 2, 4).Item("glacite_ore", 0.4f, 1, 3).Item("wolf_pelt", 0.3f, 1, 2).Item("iron_ore", 0.5f, 2, 4)
            .Item("aurora_crystal", 0.06f).Item("frost_band", 0.05f).Item("snowflake_charm", 0.05f).Item("icicle_dagger", 0.04f)
            .Item("frost_helmet", 0.03f).Item("frost_boots", 0.03f).Item("wolf_helmet", 0.03f).Item("wolf_boots", 0.03f)
            .Item("pet_egg_frost", 0.008f)
            .Coins(40, 90);

        public static readonly LootTable FrozenOrnateLoot = new LootTable()
            .Item("aurora_crystal", 1f, 1, 2).Item("glacite_ore", 1f, 2, 4).Item("permafrost_core", 0.4f).Item("frost_shard", 1f, 3, 6)
            .Item("wolfclaw", 0.08f).Item("frostbite_saber", 0.06f).Item("glacial_greataxe", 0.03f).Item("glacite_pickaxe", 0.03f)
            .Item("frost_chest", 0.06f).Item("wolf_chest", 0.06f).Item("aurora_helmet", 0.03f).Item("aurora_boots", 0.03f)
            .Item("wolf_tooth_necklace", 0.06f).Item("aurora_charm", 0.03f)
            .Item("pet_egg_frost", 0.04f)
            .Coins(150, 300);

        public static TreasureChest Spawn(Transform parent, Vector3 worldPos, float yaw, bool ornate, LootTable loot = null)
        {
            var go = new GameObject(ornate ? "OrnateChest" : "Chest");
            go.transform.SetParent(parent, false);
            go.transform.position = worldPos;
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            float scale = ornate ? 1.3f : 1f;
            go.transform.localScale = Vector3.one * scale;

            var chest = go.AddComponent<TreasureChest>();
            chest._ornate = ornate;
            chest._loot = loot ?? (ornate ? OrnateLoot : WoodenLoot);
            SceneUtil.MeshObject("Base", BaseMesh(ornate), go.transform, Vector3.zero);
            chest._lid = new GameObject("LidPivot").transform;
            chest._lid.SetParent(go.transform, false);
            chest._lid.localPosition = new Vector3(0f, 0.6f, -0.35f);   // hinge at the back
            SceneUtil.MeshObject("Lid", LidMesh(ornate), chest._lid, new Vector3(0f, 0f, 0.35f));
            if (ornate)
                SceneUtil.MeshObject("Gems", GemMesh(), chest._lid, new Vector3(0f, 0f, 0.35f), 0f, 1f, LowPolyMaterials.Glow, false);

            var col = go.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.45f, 0f);
            col.size = new Vector3(1.2f, 0.9f, 0.8f);

            chest._use = go.AddComponent<Interactable>();
            chest._use.DisplayName = ornate ? "Ornate Chest" : "Chest";
            chest._use.Verb = "Open";
            chest._use.Radius = 2.2f;
            chest._use.OnInteract = chest.Open;
            return chest;
        }

        void Open()
        {
            if (_opened) return;
            _opened = true;
            _use.enabled = false;
            Vector3 front = transform.position + transform.forward * 0.7f;
            LootPickup.Drop(_loot, front, Rng, 0f, LootModifiers.Current.ChestExtras, 1f);
            SkillRewards.Grant(SkillType.Treasure, _ornate ? 80f : 22f);
            DungeonSkills.Core.Sfx.Play(DungeonSkills.Core.SfxId.Chest, 0.9f, _ornate ? 1.15f : 1f);
            Shard.Burst(front + Vector3.up * 0.6f, PaletteColor.Gold, _ornate ? 12 : 6, 4f, 0.7f);
            if (Hud.Instance != null)
                Hud.Instance.PickupFeed(_ornate ? "Ornate chest opened!" : "Chest opened!", new Color(1f, 0.85f, 0.4f));
        }

        void Update()
        {
            if (!_opened || _openTime >= 1f) return;
            _openTime = Mathf.Min(1f, _openTime + Time.deltaTime / 0.35f);
            float t = 1f - (1f - _openTime) * (1f - _openTime);
            _lid.localRotation = Quaternion.Euler(-110f * t, 0f, 0f);
        }

        // ------------------------------------------------------------ Models (pivot at the base centre, front = +Z)

        static Mesh BaseMesh(bool ornate)
        {
            string key = ornate ? "base_o" : "base_w";
            if (Meshes.TryGetValue(key, out var m) && m != null) return m;
            var b = new MeshBuilder();
            var wood = ornate ? PaletteColor.WoodDark : PaletteColor.Wood;
            var trim = ornate ? PaletteColor.Gold : PaletteColor.MetalDark;
            b.Box(new Vector3(0f, 0.3f, 0f), new Vector3(1.1f, 0.6f, 0.7f), wood, PaletteColor.WoodDark);
            foreach (float x in new[] { -0.38f, 0.38f })
                b.Box(new Vector3(x, 0.3f, 0f), new Vector3(0.1f, 0.62f, 0.74f), trim);
            b.Box(new Vector3(0f, 0.05f, 0f), new Vector3(1.16f, 0.1f, 0.76f), trim);
            b.Box(new Vector3(0f, 0.5f, 0.37f), new Vector3(0.18f, 0.2f, 0.05f), PaletteColor.Gold);
            m = b.ToMesh(key);
            Meshes[key] = m;
            return m;
        }

        static Mesh LidMesh(bool ornate)
        {
            string key = ornate ? "lid_o" : "lid_w";
            if (Meshes.TryGetValue(key, out var m) && m != null) return m;
            var b = new MeshBuilder();
            var wood = ornate ? PaletteColor.Shell : PaletteColor.WoodDark;
            var trim = ornate ? PaletteColor.Gold : PaletteColor.MetalDark;
            b.Box(new Vector3(0f, 0.11f, 0f), new Vector3(1.16f, 0.22f, 0.76f), wood, ornate ? PaletteColor.Shell : PaletteColor.Wood);
            b.Box(new Vector3(0f, 0.26f, 0f), new Vector3(1.0f, 0.1f, 0.6f), wood);
            foreach (float x in new[] { -0.38f, 0.38f })
                b.Box(new Vector3(x, 0.15f, 0f), new Vector3(0.1f, 0.3f, 0.8f), trim);
            m = b.ToMesh(key);
            Meshes[key] = m;
            return m;
        }

        static Mesh GemMesh()
        {
            if (Meshes.TryGetValue("gems", out var m) && m != null) return m;
            var b = new MeshBuilder();
            b.Box(new Vector3(0f, 0.2f, 0.39f), new Vector3(0.14f, 0.14f, 0.04f), PaletteColor.FlowerRed);
            b.Box(new Vector3(0f, 0.33f, 0f), new Vector3(0.12f, 0.06f, 0.12f), PaletteColor.Crystal);
            m = b.ToMesh("Gems");
            Meshes["gems"] = m;
            return m;
        }
    }
}
