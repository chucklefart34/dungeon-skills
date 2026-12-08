using UnityEngine;

namespace DungeonSkills.Visual
{
    /// <summary>
    /// Every low-poly model in the game is coloured by pointing its UVs at a cell in one
    /// small palette texture. One material + one texture for (almost) everything keeps
    /// draw calls low on mobile and keeps the art style consistent. Blender models can
    /// later be UV-mapped to the same palette.
    /// </summary>
    public enum PaletteColor
    {
        GrassLight, Grass, GrassDark, Dirt, DirtDark, Sand,
        StoneLight, Stone, StoneDark, WoodLight, Wood, WoodDark,
        LeafLight, Leaf, LeafDark, Pine, PineDark, Water,
        WaterDeep, Skin, Hair, ClothBlue, ClothBlueDark, ClothRed,
        Cream, Leather, Metal, MetalDark, Gold, Crystal,
        CrystalDeep, Portal, PortalDeep, Black, White, FlowerRed,
        FlowerYellow, FlowerPurple, Ember, Moss, Slime,
        SlimeDark, Shell, ShellDark, Hurt, Copper,
        IronOre, FurBrown, FurLight, Pink, ShellGreen, TurtleSkin,
        Beak, Feather, FeatherGrey,
        Ice, IceDeep, Snow, SnowShade, Frost, WolfGrey
    }

    public static class Palette
    {
        const int Cell = 4;
        const int Cols = 16;

        static readonly string[] Hex =
        {
            "#8DAE5A", "#6C9244", "#527636", "#A27A51", "#7A5A3C", "#E3D196",
            "#BDB8AB", "#918D84", "#65615B", "#BE9060", "#8C603B", "#5E3F27",
            "#86AC52", "#5F8E3F", "#426B35", "#317052", "#255541", "#4B8BA3",
            "#2C5C74", "#F1C49C", "#6B3F24", "#3F70C2", "#2B4E8E", "#C2473F",
            "#EFE3C2", "#7A4B2D", "#CBD3DB", "#7E8892", "#EBBB33", "#72E6FF",
            "#3A8FD9", "#A06EFF", "#5C3BD3", "#1D1D24", "#F6F5EF", "#E25B5B",
            "#F3D24C", "#B47BE0", "#FF8A3D", "#6E8F3A", "#7BD860",
            "#3F9E4A", "#4C3B6E", "#2D2446", "#FF5A5A", "#D2783C",
            "#E0CDB4", "#A97B56", "#EEE2CF", "#F2A7B5", "#5E7F3E", "#9DB36A",
            "#F2A23A", "#F3F1EA", "#B9BDC4",
            "#9FD8EE", "#4E8FC2", "#EEF4F8", "#BFD0DE", "#C8F4FF", "#8C96A6"
        };

        static Texture2D _texture;
        static int Rows => (Hex.Length + Cols - 1) / Cols;

        public static Texture2D Texture
        {
            get
            {
                if (_texture == null) Build();
                return _texture;
            }
        }

        public static Vector2 UV(PaletteColor color)
        {
            int i = (int)color;
            int x = i % Cols, y = i / Cols;
            return new Vector2((x * Cell + Cell * 0.5f) / (Cols * Cell), (y * Cell + Cell * 0.5f) / (Rows * Cell));
        }

        public static Color Get(PaletteColor color)
        {
            ColorUtility.TryParseHtmlString(Hex[(int)color], out var c);
            return c;
        }

        static void Build()
        {
            int enumCount = System.Enum.GetValues(typeof(PaletteColor)).Length;
            if (enumCount != Hex.Length)
                Debug.LogError($"Palette mismatch: {enumCount} enum entries vs {Hex.Length} colours.");

            int w = Cols * Cell, h = Rows * Cell;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false, false)
            {
                name = "Palette",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            var colors = new Color32[Hex.Length];
            for (int i = 0; i < Hex.Length; i++)
            {
                ColorUtility.TryParseHtmlString(Hex[i], out var c);
                colors[i] = c;
            }
            var pixels = new Color32[w * h];
            for (int py = 0; py < h; py++)
            for (int px = 0; px < w; px++)
            {
                int idx = (py / Cell) * Cols + px / Cell;
                pixels[py * w + px] = idx < colors.Length ? colors[idx] : new Color32(255, 0, 255, 255);
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            _texture = tex;
        }
    }

    /// <summary>Shared materials. Loaded from Resources (so URP keeps the shader variants in builds).</summary>
    public static class LowPolyMaterials
    {
        static Material _opaque, _glow;

        public static Material Opaque => _opaque != null ? _opaque : (_opaque = Create(false));
        public static Material Glow => _glow != null ? _glow : (_glow = Create(true));

        static Material Create(bool glow)
        {
            var source = Resources.Load<Material>(glow ? "LowPolyGlow" : "LowPoly");
            Material mat;
            if (source != null) mat = new Material(source);
            else
            {
                var shader = Shader.Find("Universal Render Pipeline/Simple Lit");
                if (shader == null) shader = Shader.Find("Standard");
                mat = new Material(shader);
            }
            mat.name = glow ? "LowPolyGlow (runtime)" : "LowPoly (runtime)";
            mat.mainTexture = Palette.Texture;
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", Palette.Texture);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (glow)
            {
                mat.EnableKeyword("_EMISSION");
                if (mat.HasProperty("_EmissionMap")) mat.SetTexture("_EmissionMap", Palette.Texture);
                if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", Color.white * 1.4f);
            }
            return mat;
        }
    }
}
