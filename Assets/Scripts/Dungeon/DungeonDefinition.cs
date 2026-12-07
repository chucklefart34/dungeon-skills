using DungeonSkills.Enemies;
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
                FogColor = new Color(0.06f, 0.06f, 0.11f),
                FogStart = 32f,
                FogEnd = 70f,
                Background = new Color(0.04f, 0.04f, 0.07f)
            },
            Enemies = new[] { EnemyLibrary.Slime, EnemyLibrary.CaveBat, EnemyLibrary.Glowcap, EnemyLibrary.CrystalBeetle, EnemyLibrary.StoneGolem },
            EnemyWeights = new[] { 0.3f, 0.25f, 0.15f, 0.2f, 0.12f },
            EnemyMinDepth = new[] { 0, 0, 1, 1, 2 }
        });
    }
}
