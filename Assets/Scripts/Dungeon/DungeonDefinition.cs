using DungeonSkills.Enemies;
using DungeonSkills.Items;
using DungeonSkills.Mining;
using DungeonSkills.Visual;
using DungeonSkills.World;
using UnityEngine;

namespace DungeonSkills.Dungeon
{
    /// <summary>
    /// One dungeon type: size, look, lighting and who lives there. New dungeons (Ancient
    /// Ruins, Frozen Caverns...) are new definitions that reuse the same room kit with
    /// different colours, props and enemies.
    /// </summary>
    public class DungeonDefinition
    {
        public string Id;
        public string DisplayName;
        public int MinRooms = 7, MaxRooms = 9;

        // Room kit colours.
        public PaletteColor Floor = PaletteColor.StoneDark;
        public PaletteColor FloorAlt = PaletteColor.Stone;
        public PaletteColor Wall = PaletteColor.Stone;
        public PaletteColor WallAlt = PaletteColor.StoneDark;
        public PaletteColor WallTop = PaletteColor.StoneLight;
        public PaletteColor Beam = PaletteColor.WoodDark;
        public PaletteColor CrystalA = PaletteColor.Crystal;
        public PaletteColor CrystalB = PaletteColor.CrystalDeep;
        public Color TorchLight = new Color(1f, 0.62f, 0.3f);
        public Color CrystalLight = new Color(0.4f, 0.85f, 1f);

        public EnvironmentSettings Environment;

        // Enemies.
        public EnemyDefinition[] Enemies;
        public float[] EnemyWeights;
        /// <summary>Room depth at which each enemy starts appearing.</summary>
        public int[] EnemyMinDepth;
        /// <summary>The elite that can guard the final room.</summary>
        public EnemyDefinition Elite;
        /// <summary>Tier scaling on top of difficulty and Heat.</summary>
        public float EnemyHealthMult = 1f, EnemyDamageMult = 1f, CoinMult = 1f, XpMult = 1f;

        // Ores: common, deeper, rare and the glowing cluster.
        public OreNodeDefinition OreCommon, OreMid, OreRare, OreCluster;
        public LootTable WoodenChest, OrnateChest;

        public int RequiredDungeoneering;
        public string Blurb;
        public string FinalRoomName = "Crystal Heart";
        public PaletteColor PortalColor = PaletteColor.Portal;

        /// <summary>
        /// The Apex: Frozen Depths on Nightmare at Heat 10. Enemies get another x4 health and x3
        /// damage on top of everything else, but every kill drops an Apex Core and a pile of coins.
        /// </summary>
        public static bool IsApex(DungeonDefinition def, RunConfig config) =>
            def != null && def.Id == "frozen_depths" && config != null && config.Difficulty == Difficulty.Nightmare &&
            config.Heat != null && config.Heat.Level >= HeatState.MaxHeat;

        public const float ApexHealthMult = 4f, ApexDamageMult = 3f, ApexExtractMult = 5f;

        public static LootTable ApexLoot => new LootTable()
            .Item("apex_core", 1f).Item("aurora_crystal", 1f, 3, 6).Item("frozen_heart", 0.25f)
            .Item("absolute_zero", 0.02f).Item("apex_crown", 0.02f).Item("pet_egg_titan", 0.03f)
            .Coins(2500, 5000);

        public bool Unlocked(PlayerProfile p) => p != null && p.SkillLevel(Progression.SkillType.Dungeoneering) >= RequiredDungeoneering;
    }

    public static class DungeonLibrary
    {
        static DungeonDefinition _crystalMines;

        public static DungeonDefinition CrystalMines => _crystalMines ?? (_crystalMines = new DungeonDefinition
        {
            Id = "crystal_mines",
            DisplayName = "Crystal Mines",
            MinRooms = 7,
            MaxRooms = 9,
            Environment = new EnvironmentSettings
            {
                SunColor = new Color(0.55f, 0.65f, 1f),
                SunIntensity = 0.45f,
                SunEuler = new Vector3(65f, -20f, 0f),
                ShadowStrength = 0.6f,
                AmbientSky = new Color(0.32f, 0.36f, 0.55f),
                AmbientEquator = new Color(0.3f, 0.3f, 0.42f),
                AmbientGround = new Color(0.16f, 0.14f, 0.2f),
                FogColor = new Color(0.07f, 0.08f, 0.13f),
                FogStart = 20f,
                FogEnd = 52f,
                Background = new Color(0.04f, 0.04f, 0.07f)
            },
            Enemies = new[] { EnemyLibrary.Slime, EnemyLibrary.CaveBat, EnemyLibrary.Glowcap, EnemyLibrary.CrystalBeetle, EnemyLibrary.StoneGolem },
            EnemyWeights = new[] { 0.3f, 0.25f, 0.15f, 0.2f, 0.12f },
            EnemyMinDepth = new[] { 0, 0, 1, 1, 2 },
            Elite = EnemyLibrary.GemheartGolem,
            OreCommon = OreNodeDefinition.Copper,
            OreMid = OreNodeDefinition.Iron,
            OreRare = OreNodeDefinition.Gold,
            OreCluster = OreNodeDefinition.CrystalCluster,
            WoodenChest = TreasureChest.WoodenLoot,
            OrnateChest = TreasureChest.OrnateLoot,
            Blurb = "Slimes, bats and golems in glowing crystal caves. Copper, iron and gold."
        });

        static DungeonDefinition _frozen;

        /// <summary>Second dungeon: icy caverns, much tougher enemies, Glacite and Aurora ores.</summary>
        public static DungeonDefinition FrozenDepths => _frozen ?? (_frozen = new DungeonDefinition
        {
            Id = "frozen_depths",
            DisplayName = "Frozen Depths",
            MinRooms = 8,
            MaxRooms = 11,
            Floor = PaletteColor.SnowShade,
            FloorAlt = PaletteColor.Snow,
            Wall = PaletteColor.Ice,
            WallAlt = PaletteColor.IceDeep,
            WallTop = PaletteColor.Snow,
            Beam = PaletteColor.WolfGrey,
            CrystalA = PaletteColor.Frost,
            CrystalB = PaletteColor.Ice,
            TorchLight = new Color(0.55f, 0.8f, 1f),
            CrystalLight = new Color(0.6f, 0.95f, 1f),
            Environment = new EnvironmentSettings
            {
                SunColor = new Color(0.75f, 0.88f, 1f),
                SunIntensity = 0.6f,
                SunEuler = new Vector3(60f, 30f, 0f),
                ShadowStrength = 0.55f,
                AmbientSky = new Color(0.5f, 0.6f, 0.75f),
                AmbientEquator = new Color(0.4f, 0.48f, 0.6f),
                AmbientGround = new Color(0.22f, 0.26f, 0.34f),
                FogColor = new Color(0.62f, 0.72f, 0.84f),
                FogStart = 16f,
                FogEnd = 46f,
                Background = new Color(0.5f, 0.6f, 0.72f)
            },
            Enemies = new[] { EnemyLibrary.FrostSlime, EnemyLibrary.IceBat, EnemyLibrary.SnowWolf, EnemyLibrary.FrostSprite, EnemyLibrary.IceGolem },
            EnemyWeights = new[] { 0.25f, 0.2f, 0.25f, 0.18f, 0.14f },
            EnemyMinDepth = new[] { 0, 0, 1, 1, 2 },
            Elite = EnemyLibrary.GlacierTitan,
            EnemyHealthMult = 3.5f,
            EnemyDamageMult = 2.5f,
            CoinMult = 3f,
            XpMult = 3f,
            OreCommon = OreNodeDefinition.Iron,
            OreMid = OreNodeDefinition.Glacite,
            OreRare = OreNodeDefinition.Aurora,
            OreCluster = OreNodeDefinition.IceCluster,
            WoodenChest = TreasureChest.FrozenLoot,
            OrnateChest = TreasureChest.FrozenOrnateLoot,
            RequiredDungeoneering = Progression.SkillInfo.FrozenDepthsLevel,
            FinalRoomName = "Frozen Throne",
            PortalColor = PaletteColor.Frost,
            Blurb = "Exceptionally hard: enemies have x3.5 health and x2.5 damage. x3 coins and XP. Glacite and Aurora ores."
        });

        public static readonly DungeonDefinition[] All = { CrystalMines, FrozenDepths };
    }
}
