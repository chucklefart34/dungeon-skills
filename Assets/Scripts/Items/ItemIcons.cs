using System.Collections.Generic;
using DungeonSkills.Visual;
using UnityEngine;

namespace DungeonSkills.Items
{
    /// <summary>
    /// Draws faceted, low-poly-style 2D icons from simple polygons, so every item has a
    /// readable icon in the inventory before real art exists.
    /// </summary>
    public static class ItemIcons
    {
        const int Size = 64;
        static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();
        static readonly Color Outline = new Color(0.09f, 0.07f, 0.11f, 1f);

        struct Poly
        {
            public Vector2[] Points;
            public Color Color;
            public Poly(Vector2[] p, Color c) { Points = p; Color = c; }
        }

        public static Sprite Get(ItemDefinition item)
        {
            if (item == null) return null;
            if (Cache.TryGetValue(item.Id, out var sprite) && sprite != null) return sprite;
            sprite = Render(Shapes(item.Shape, Palette.Get(item.Color), Palette.Get(item.Accent)), item.Id);
            Cache[item.Id] = sprite;
            return sprite;
        }

        static Color Light(Color c, float k = 0.35f) => Color.Lerp(c, Color.white, k);
        static Color Dark(Color c, float k = 0.3f) => Color.Lerp(c, Color.black, k);

        static List<Poly> Shapes(IconShape shape, Color main, Color accent)
        {
            var list = new List<Poly>();
            switch (shape)
            {
                case IconShape.Gem:
                {
                    var outer = new[] { V(0.5f, 0.94f), V(0.74f, 0.68f), V(0.68f, 0.18f), V(0.5f, 0.05f), V(0.32f, 0.18f), V(0.26f, 0.68f) };
                    list.Add(new Poly(outer, main));
                    list.Add(new Poly(new[] { V(0.5f, 0.94f), V(0.5f, 0.05f), V(0.32f, 0.18f), V(0.26f, 0.68f) }, Light(main)));
                    list.Add(new Poly(new[] { V(0.5f, 0.94f), V(0.74f, 0.68f), V(0.5f, 0.6f) }, Light(accent, 0.2f)));
                    list.Add(new Poly(new[] { V(0.5f, 0.05f), V(0.68f, 0.18f), V(0.5f, 0.3f) }, Dark(main)));
                    break;
                }
                case IconShape.Blob:
                {
                    list.Add(new Poly(Ellipse(V(0.5f, 0.4f), 0.36f, 0.28f, 9, 10f), main));
                    list.Add(new Poly(Ellipse(V(0.5f, 0.3f), 0.3f, 0.14f, 8, 0f), Dark(main, 0.2f)));
                    list.Add(new Poly(Ellipse(V(0.38f, 0.52f), 0.09f, 0.06f, 6, 20f), Light(accent, 0.1f)));
                    break;
                }
                case IconShape.Orb:
                {
                    list.Add(new Poly(Ellipse(V(0.5f, 0.5f), 0.38f, 0.38f, 10, 0f), main));
                    list.Add(new Poly(Ellipse(V(0.5f, 0.5f), 0.24f, 0.24f, 8, 22f), accent));
                    list.Add(new Poly(Ellipse(V(0.42f, 0.6f), 0.08f, 0.08f, 6, 0f), Light(accent, 0.6f)));
                    break;
                }
                case IconShape.Coin:
                {
                    list.Add(new Poly(Ellipse(V(0.5f, 0.5f), 0.38f, 0.38f, 10, 0f), main));
                    list.Add(new Poly(Ellipse(V(0.5f, 0.5f), 0.26f, 0.26f, 10, 0f), Dark(main, 0.15f)));
                    list.Add(new Poly(new[] { V(0.46f, 0.36f), V(0.54f, 0.36f), V(0.54f, 0.64f), V(0.46f, 0.64f) }, Light(main)));
                    break;
                }
                case IconShape.Ingot:
                {
                    list.Add(new Poly(new[] { V(0.12f, 0.3f), V(0.88f, 0.3f), V(0.76f, 0.62f), V(0.24f, 0.62f) }, main));
                    list.Add(new Poly(new[] { V(0.24f, 0.62f), V(0.76f, 0.62f), V(0.68f, 0.72f), V(0.32f, 0.72f) }, Light(main)));
                    break;
                }
                case IconShape.Wing:
                {
                    list.Add(new Poly(new[] { V(0.5f, 0.45f), V(0.12f, 0.78f), V(0.18f, 0.5f), V(0.08f, 0.32f), V(0.3f, 0.36f) }, main));
                    list.Add(new Poly(new[] { V(0.5f, 0.45f), V(0.88f, 0.78f), V(0.82f, 0.5f), V(0.92f, 0.32f), V(0.7f, 0.36f) }, Light(main, 0.15f)));
                    list.Add(new Poly(Ellipse(V(0.5f, 0.45f), 0.08f, 0.12f, 6, 0f), accent));
                    break;
                }
                case IconShape.Spore:
                {
                    list.Add(new Poly(new[] { V(0.42f, 0.12f), V(0.58f, 0.12f), V(0.56f, 0.5f), V(0.44f, 0.5f) }, Palette.Get(PaletteColor.Cream)));
                    list.Add(new Poly(Ellipse(V(0.5f, 0.56f), 0.34f, 0.22f, 9, 0f), main));
                    list.Add(new Poly(Ellipse(V(0.38f, 0.62f), 0.06f, 0.05f, 5, 0f), accent));
                    list.Add(new Poly(Ellipse(V(0.6f, 0.66f), 0.05f, 0.04f, 5, 0f), accent));
                    break;
                }
                case IconShape.Blade:
                {
                    list.Add(new Poly(new[] { V(0.24f, 0.2f), V(0.3f, 0.14f), V(0.86f, 0.7f), V(0.9f, 0.9f), V(0.7f, 0.86f) }, accent));
                    list.Add(new Poly(new[] { V(0.27f, 0.17f), V(0.88f, 0.8f), V(0.9f, 0.9f), V(0.7f, 0.86f) }, Light(accent, 0.4f)));
                    list.Add(new Poly(new[] { V(0.14f, 0.3f), V(0.3f, 0.14f), V(0.36f, 0.2f), V(0.2f, 0.36f) }, main));
                    list.Add(new Poly(new[] { V(0.08f, 0.1f), V(0.14f, 0.06f), V(0.26f, 0.2f), V(0.2f, 0.24f) }, Palette.Get(PaletteColor.Leather)));
                    break;
                }
                case IconShape.Helmet:
                {
                    list.Add(new Poly(new[] { V(0.16f, 0.3f), V(0.2f, 0.62f), V(0.36f, 0.82f), V(0.64f, 0.82f), V(0.8f, 0.62f), V(0.84f, 0.3f), V(0.66f, 0.3f), V(0.62f, 0.46f), V(0.38f, 0.46f), V(0.34f, 0.3f) }, main));
                    list.Add(new Poly(new[] { V(0.2f, 0.62f), V(0.36f, 0.82f), V(0.5f, 0.82f), V(0.5f, 0.5f), V(0.3f, 0.5f) }, Light(main, 0.25f)));
                    list.Add(new Poly(new[] { V(0.16f, 0.24f), V(0.34f, 0.24f), V(0.34f, 0.3f), V(0.16f, 0.3f) }, accent));
                    list.Add(new Poly(new[] { V(0.66f, 0.24f), V(0.84f, 0.24f), V(0.84f, 0.3f), V(0.66f, 0.3f) }, accent));
                    break;
                }
                case IconShape.Chestplate:
                {
                    list.Add(new Poly(new[] { V(0.14f, 0.7f), V(0.34f, 0.84f), V(0.42f, 0.74f), V(0.58f, 0.74f), V(0.66f, 0.84f), V(0.86f, 0.7f), V(0.76f, 0.52f), V(0.72f, 0.14f), V(0.28f, 0.14f), V(0.24f, 0.52f) }, main));
                    list.Add(new Poly(new[] { V(0.42f, 0.74f), V(0.5f, 0.6f), V(0.58f, 0.74f) }, Dark(main, 0.35f)));
                    list.Add(new Poly(new[] { V(0.3f, 0.5f), V(0.5f, 0.58f), V(0.5f, 0.2f), V(0.3f, 0.2f) }, Light(main, 0.2f)));
                    list.Add(new Poly(new[] { V(0.28f, 0.14f), V(0.72f, 0.14f), V(0.72f, 0.22f), V(0.28f, 0.22f) }, accent));
                    break;
                }
                case IconShape.Boot:
                {
                    list.Add(new Poly(new[] { V(0.3f, 0.86f), V(0.58f, 0.86f), V(0.58f, 0.4f), V(0.84f, 0.32f), V(0.86f, 0.14f), V(0.28f, 0.14f) }, main));
                    list.Add(new Poly(new[] { V(0.3f, 0.86f), V(0.44f, 0.86f), V(0.44f, 0.3f), V(0.3f, 0.3f) }, Light(main, 0.2f)));
                    list.Add(new Poly(new[] { V(0.28f, 0.14f), V(0.86f, 0.14f), V(0.86f, 0.2f), V(0.28f, 0.2f) }, accent));
                    list.Add(new Poly(new[] { V(0.28f, 0.78f), V(0.6f, 0.78f), V(0.6f, 0.86f), V(0.28f, 0.86f) }, accent));
                    break;
                }
                case IconShape.Ring:
                {
                    list.Add(new Poly(Ellipse(V(0.5f, 0.42f), 0.3f, 0.3f, 12, 0f), main));
                    list.Add(new Poly(Ellipse(V(0.5f, 0.42f), 0.19f, 0.19f, 12, 0f), new Color(0f, 0f, 0f, 0f)));
                    list.Add(new Poly(new[] { V(0.5f, 0.92f), V(0.64f, 0.76f), V(0.5f, 0.62f), V(0.36f, 0.76f) }, accent));
                    list.Add(new Poly(new[] { V(0.5f, 0.92f), V(0.5f, 0.62f), V(0.36f, 0.76f) }, Light(accent, 0.35f)));
                    break;
                }
                case IconShape.Charm:
                {
                    list.Add(new Poly(new[] { V(0.46f, 0.9f), V(0.54f, 0.9f), V(0.54f, 0.72f), V(0.46f, 0.72f) }, Palette.Get(PaletteColor.Leather)));
                    list.Add(new Poly(new[] { V(0.5f, 0.74f), V(0.78f, 0.5f), V(0.5f, 0.12f), V(0.22f, 0.5f) }, main));
                    list.Add(new Poly(new[] { V(0.5f, 0.74f), V(0.5f, 0.12f), V(0.22f, 0.5f) }, Light(main, 0.25f)));
                    list.Add(new Poly(Ellipse(V(0.5f, 0.46f), 0.1f, 0.1f, 6, 0f), accent));
                    break;
                }
                case IconShape.Egg:
                {
                    var egg = new List<Vector2>();
                    for (int i = 0; i < 16; i++)
                    {
                        float a = i / 16f * Mathf.PI * 2f;
                        egg.Add(V(0.5f + Mathf.Cos(a) * 0.3f, 0.48f + Mathf.Sin(a) * (Mathf.Sin(a) > 0f ? 0.4f : 0.34f)));
                    }
                    list.Add(new Poly(egg.ToArray(), main));
                    list.Add(new Poly(Ellipse(V(0.38f, 0.56f), 0.07f, 0.09f, 6, 0f), accent));
                    list.Add(new Poly(Ellipse(V(0.6f, 0.36f), 0.09f, 0.07f, 6, 0f), accent));
                    list.Add(new Poly(Ellipse(V(0.62f, 0.68f), 0.05f, 0.05f, 6, 0f), accent));
                    list.Add(new Poly(Ellipse(V(0.4f, 0.74f), 0.05f, 0.08f, 6, 20f), Light(main, 0.5f)));
                    break;
                }
                case IconShape.Pickaxe:
                {
                    // Handle (diagonal) and a curved head.
                    list.Add(new Poly(new[] { V(0.14f, 0.1f), V(0.22f, 0.06f), V(0.66f, 0.62f), V(0.58f, 0.68f) }, main));
                    list.Add(new Poly(new[] { V(0.14f, 0.1f), V(0.18f, 0.08f), V(0.62f, 0.65f), V(0.58f, 0.68f) }, Light(main, 0.25f)));
                    list.Add(new Poly(new[] { V(0.2f, 0.62f), V(0.36f, 0.8f), V(0.6f, 0.9f), V(0.82f, 0.88f), V(0.92f, 0.78f), V(0.9f, 0.56f), V(0.8f, 0.36f),
                        V(0.74f, 0.52f), V(0.68f, 0.7f), V(0.54f, 0.76f), V(0.36f, 0.72f) }, accent));
                    list.Add(new Poly(new[] { V(0.36f, 0.8f), V(0.6f, 0.9f), V(0.82f, 0.88f), V(0.68f, 0.8f), V(0.52f, 0.8f) }, Light(accent, 0.4f)));
                    break;
                }
                default: // Chunk
                {
                    list.Add(new Poly(new[] { V(0.2f, 0.3f), V(0.42f, 0.14f), V(0.72f, 0.2f), V(0.86f, 0.46f), V(0.7f, 0.78f), V(0.38f, 0.82f), V(0.14f, 0.58f) }, main));
                    list.Add(new Poly(new[] { V(0.38f, 0.82f), V(0.14f, 0.58f), V(0.4f, 0.5f), V(0.55f, 0.66f) }, Light(main, 0.2f)));
                    list.Add(new Poly(Ellipse(V(0.62f, 0.44f), 0.08f, 0.07f, 5, 0f), accent));
                    list.Add(new Poly(Ellipse(V(0.36f, 0.32f), 0.06f, 0.06f, 5, 30f), accent));
                    break;
                }
            }
            return list;
        }

        static Vector2 V(float x, float y) => new Vector2(x, y);

        static Vector2[] Ellipse(Vector2 c, float rx, float ry, int sides, float rotDeg)
        {
            var pts = new Vector2[sides];
            for (int i = 0; i < sides; i++)
            {
                float a = (i / (float)sides * 360f + rotDeg) * Mathf.Deg2Rad;
                pts[i] = c + new Vector2(Mathf.Cos(a) * rx, Mathf.Sin(a) * ry);
            }
            return pts;
        }

        static bool Inside(Vector2 p, Vector2[] poly)
        {
            bool inside = false;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
            {
                if ((poly[i].y > p.y) != (poly[j].y > p.y) &&
                    p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x)
                    inside = !inside;
            }
            return inside;
        }

        static Sprite Render(List<Poly> polys, string name)
        {
            var px = new Color32[Size * Size];
            var mask = new bool[Size * Size];
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                var p = new Vector2((x + 0.5f) / Size, (y + 0.5f) / Size);
                for (int i = polys.Count - 1; i >= 0; i--)
                {
                    if (!Inside(p, polys[i].Points)) continue;
                    if (polys[i].Color.a > 0.01f)
                    {
                        px[y * Size + x] = polys[i].Color;
                        mask[y * Size + x] = true;
                    }
                    break;
                }
            }
            // 2px dark outline around the silhouette.
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                if (mask[y * Size + x]) continue;
                bool near = false;
                for (int dy = -2; dy <= 2 && !near; dy++)
                for (int dx = -2; dx <= 2 && !near; dx++)
                {
                    int nx = x + dx, ny = y + dy;
                    if (nx >= 0 && ny >= 0 && nx < Size && ny < Size && mask[ny * Size + nx]) near = true;
                }
                px[y * Size + x] = near ? (Color32)Outline : new Color32(0, 0, 0, 0);
            }
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "Icon_" + name };
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), 100f);
        }

        // ------------------------------------------------------------ UI icons

        static readonly Dictionary<UiIcon, Sprite> UiCache = new Dictionary<UiIcon, Sprite>();

        /// <summary>Procedural icon for menus, stats and skills, in the same faceted style as item icons.</summary>
        public static Sprite Ui(UiIcon icon)
        {
            if (UiCache.TryGetValue(icon, out var sp) && sp != null) return sp;
            sp = Render(UiShapes(icon), "ui_" + icon);
            UiCache[icon] = sp;
            return sp;
        }

        public static UiIcon ForStat(StatType t)
        {
            switch (t)
            {
                case StatType.Damage: return UiIcon.Damage;
                case StatType.Strength: return UiIcon.Strength;
                case StatType.CritChance: return UiIcon.CritChance;
                case StatType.CritDamage: return UiIcon.CritDamage;
                case StatType.Health: return UiIcon.Health;
                case StatType.Defense: return UiIcon.Defense;
                case StatType.Speed: return UiIcon.Speed;
                case StatType.AttackSpeed: return UiIcon.AttackSpeed;
                case StatType.MagicFind: return UiIcon.MagicFind;
                case StatType.MiningSpeed: return UiIcon.MiningSpeed;
                default: return UiIcon.MiningFortune;
            }
        }

        static Color C(string hex) { ColorUtility.TryParseHtmlString("#" + hex, out var c); return c; }

        static Vector2[] Star(Vector2 c, float outer, float inner, int points = 5, float rot = 90f)
        {
            var pts = new Vector2[points * 2];
            for (int i = 0; i < pts.Length; i++)
            {
                float a = (rot + i * 180f / points) * Mathf.Deg2Rad;
                float r = i % 2 == 0 ? outer : inner;
                pts[i] = c + new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r);
            }
            return pts;
        }

        static Vector2[] Heart(Vector2 c, float size)
        {
            var pts = new List<Vector2>();
            for (int i = 0; i < 24; i++)
            {
                float t = i / 24f * Mathf.PI * 2f;
                float x = 16f * Mathf.Pow(Mathf.Sin(t), 3f);
                float y = 13f * Mathf.Cos(t) - 5f * Mathf.Cos(2f * t) - 2f * Mathf.Cos(3f * t) - Mathf.Cos(4f * t);
                pts.Add(c + new Vector2(x, y) * (size / 17f));
            }
            return pts.ToArray();
        }

        static List<Poly> UiShapes(UiIcon icon)
        {
            var list = new List<Poly>();
            Color red = C("ff6b5e"), blue = C("6fb2ff"), pink = C("ff8fa3"), green = C("7ee07e"), white = C("f2f2f2"),
                cyan = C("6fe3ff"), orange = C("ffbf5e"), gold = C("ffcf4a"), purple = C("b9a8ff"), grey = C("8a8698"), brown = C("9a6a44");
            switch (icon)
            {
                case UiIcon.Damage:
                case UiIcon.Combat:
                    list.AddRange(Shapes(IconShape.Blade, Palette.Get(PaletteColor.Leather), icon == UiIcon.Combat ? C("ff8a6b") : red));
                    break;
                case UiIcon.Strength:
                    // A fist.
                    list.Add(new Poly(new[] { V(0.22f, 0.3f), V(0.22f, 0.7f), V(0.34f, 0.8f), V(0.76f, 0.8f), V(0.84f, 0.66f), V(0.84f, 0.38f), V(0.7f, 0.2f), V(0.36f, 0.2f) }, red));
                    list.Add(new Poly(new[] { V(0.34f, 0.8f), V(0.76f, 0.8f), V(0.8f, 0.72f), V(0.3f, 0.72f) }, Light(red)));
                    list.Add(new Poly(new[] { V(0.44f, 0.72f), V(0.47f, 0.72f), V(0.47f, 0.56f), V(0.44f, 0.56f) }, Dark(red, 0.45f)));
                    list.Add(new Poly(new[] { V(0.58f, 0.72f), V(0.61f, 0.72f), V(0.61f, 0.56f), V(0.58f, 0.56f) }, Dark(red, 0.45f)));
                    list.Add(new Poly(new[] { V(0.14f, 0.38f), V(0.36f, 0.38f), V(0.4f, 0.5f), V(0.18f, 0.56f) }, Light(red, 0.15f)));
                    break;
                case UiIcon.CritChance:
                    list.Add(new Poly(Star(V(0.5f, 0.5f), 0.42f, 0.18f, 4, 90f), blue));
                    list.Add(new Poly(Star(V(0.5f, 0.5f), 0.2f, 0.09f, 4, 45f), Light(blue, 0.6f)));
                    break;
                case UiIcon.CritDamage:
                    list.Add(new Poly(new[] { V(0.56f, 0.94f), V(0.22f, 0.46f), V(0.46f, 0.46f), V(0.36f, 0.06f), V(0.8f, 0.58f), V(0.54f, 0.58f) }, blue));
                    list.Add(new Poly(new[] { V(0.56f, 0.94f), V(0.22f, 0.46f), V(0.46f, 0.46f) }, Light(blue, 0.4f)));
                    break;
                case UiIcon.Health:
                    list.Add(new Poly(Heart(V(0.5f, 0.52f), 0.4f), pink));
                    list.Add(new Poly(Ellipse(V(0.34f, 0.64f), 0.08f, 0.06f, 6, 30f), Light(pink, 0.6f)));
                    break;
                case UiIcon.Defense:
                    list.Add(new Poly(new[] { V(0.5f, 0.92f), V(0.84f, 0.8f), V(0.8f, 0.42f), V(0.5f, 0.08f), V(0.2f, 0.42f), V(0.16f, 0.8f) }, green));
                    list.Add(new Poly(new[] { V(0.5f, 0.92f), V(0.5f, 0.08f), V(0.2f, 0.42f), V(0.16f, 0.8f) }, Light(green, 0.25f)));
                    list.Add(new Poly(new[] { V(0.5f, 0.74f), V(0.66f, 0.66f), V(0.64f, 0.44f), V(0.5f, 0.26f), V(0.36f, 0.44f), V(0.34f, 0.66f) }, Dark(green, 0.2f)));
                    break;
                case UiIcon.Speed:
                    list.AddRange(Shapes(IconShape.Boot, white, cyan));
                    list.Add(new Poly(new[] { V(0.02f, 0.62f), V(0.2f, 0.62f), V(0.2f, 0.66f), V(0.02f, 0.66f) }, white));
                    list.Add(new Poly(new[] { V(0.04f, 0.46f), V(0.24f, 0.46f), V(0.24f, 0.5f), V(0.04f, 0.5f) }, white));
                    break;
                case UiIcon.AttackSpeed:
                    list.Add(new Poly(Ellipse(V(0.5f, 0.5f), 0.4f, 0.4f, 12, 0f), white));
                    list.Add(new Poly(Ellipse(V(0.5f, 0.5f), 0.31f, 0.31f, 12, 0f), Dark(white, 0.65f)));
                    list.Add(new Poly(new[] { V(0.47f, 0.5f), V(0.53f, 0.5f), V(0.53f, 0.78f), V(0.47f, 0.78f) }, white));
                    list.Add(new Poly(new[] { V(0.5f, 0.47f), V(0.72f, 0.42f), V(0.73f, 0.48f), V(0.5f, 0.53f) }, gold));
                    break;
                case UiIcon.MagicFind:
                    // Four-leaf clover.
                    list.Add(new Poly(Ellipse(V(0.5f, 0.7f), 0.15f, 0.17f, 8, 0f), cyan));
                    list.Add(new Poly(Ellipse(V(0.5f, 0.32f), 0.15f, 0.17f, 8, 0f), cyan));
                    list.Add(new Poly(Ellipse(V(0.3f, 0.51f), 0.17f, 0.15f, 8, 0f), Light(cyan, 0.2f)));
                    list.Add(new Poly(Ellipse(V(0.7f, 0.51f), 0.17f, 0.15f, 8, 0f), Light(cyan, 0.2f)));
                    list.Add(new Poly(Ellipse(V(0.5f, 0.51f), 0.08f, 0.08f, 6, 0f), Light(cyan, 0.6f)));
                    break;
                case UiIcon.MiningSpeed:
                case UiIcon.Mining:
                    list.AddRange(Shapes(IconShape.Pickaxe, Palette.Get(PaletteColor.Wood), icon == UiIcon.Mining ? C("9fc2d8") : orange));
                    break;
                case UiIcon.MiningFortune:
                    list.AddRange(Shapes(IconShape.Gem, orange, gold));
                    break;
                case UiIcon.Treasure:
                    list.Add(new Poly(new[] { V(0.12f, 0.16f), V(0.88f, 0.16f), V(0.88f, 0.56f), V(0.12f, 0.56f) }, brown));
                    list.Add(new Poly(new[] { V(0.12f, 0.56f), V(0.88f, 0.56f), V(0.84f, 0.76f), V(0.7f, 0.84f), V(0.3f, 0.84f), V(0.16f, 0.76f) }, Light(brown, 0.2f)));
                    list.Add(new Poly(new[] { V(0.12f, 0.5f), V(0.88f, 0.5f), V(0.88f, 0.58f), V(0.12f, 0.58f) }, gold));
                    list.Add(new Poly(new[] { V(0.43f, 0.4f), V(0.57f, 0.4f), V(0.57f, 0.62f), V(0.43f, 0.62f) }, Light(gold, 0.3f)));
                    break;
                case UiIcon.Dungeoneering:
                    list.Add(new Poly(new[] { V(0.18f, 0.08f), V(0.82f, 0.08f), V(0.82f, 0.6f), V(0.7f, 0.82f), V(0.5f, 0.9f), V(0.3f, 0.82f), V(0.18f, 0.6f) }, grey));
                    list.Add(new Poly(new[] { V(0.3f, 0.08f), V(0.7f, 0.08f), V(0.7f, 0.56f), V(0.62f, 0.7f), V(0.5f, 0.75f), V(0.38f, 0.7f), V(0.3f, 0.56f) }, purple));
                    list.Add(new Poly(Ellipse(V(0.5f, 0.42f), 0.1f, 0.16f, 8, 0f), Light(purple, 0.5f)));
                    break;
                case UiIcon.Bag:
                    list.Add(new Poly(new[] { V(0.2f, 0.1f), V(0.8f, 0.1f), V(0.86f, 0.5f), V(0.72f, 0.72f), V(0.28f, 0.72f), V(0.14f, 0.5f) }, brown));
                    list.Add(new Poly(new[] { V(0.2f, 0.1f), V(0.5f, 0.1f), V(0.5f, 0.72f), V(0.28f, 0.72f), V(0.14f, 0.5f) }, Light(brown, 0.2f)));
                    list.Add(new Poly(new[] { V(0.32f, 0.72f), V(0.68f, 0.72f), V(0.62f, 0.84f), V(0.38f, 0.84f) }, Dark(brown, 0.25f)));
                    list.Add(new Poly(new[] { V(0.3f, 0.78f), V(0.7f, 0.78f), V(0.7f, 0.84f), V(0.3f, 0.84f) }, gold));
                    break;
                case UiIcon.Skills:
                    list.Add(new Poly(Star(V(0.5f, 0.48f), 0.42f, 0.2f), purple));
                    list.Add(new Poly(Star(V(0.5f, 0.48f), 0.22f, 0.1f), Light(purple, 0.5f)));
                    break;
                case UiIcon.Stats:
                    list.Add(new Poly(new[] { V(0.12f, 0.12f), V(0.3f, 0.12f), V(0.3f, 0.44f), V(0.12f, 0.44f) }, green));
                    list.Add(new Poly(new[] { V(0.4f, 0.12f), V(0.58f, 0.12f), V(0.58f, 0.66f), V(0.4f, 0.66f) }, blue));
                    list.Add(new Poly(new[] { V(0.68f, 0.12f), V(0.86f, 0.12f), V(0.86f, 0.88f), V(0.68f, 0.88f) }, red));
                    break;
                case UiIcon.Craft:
                    // Hammer.
                    list.Add(new Poly(new[] { V(0.18f, 0.1f), V(0.26f, 0.06f), V(0.66f, 0.6f), V(0.58f, 0.66f) }, Palette.Get(PaletteColor.Wood)));
                    list.Add(new Poly(new[] { V(0.38f, 0.7f), V(0.66f, 0.92f), V(0.9f, 0.62f), V(0.62f, 0.4f) }, Palette.Get(PaletteColor.Metal)));
                    list.Add(new Poly(new[] { V(0.38f, 0.7f), V(0.66f, 0.92f), V(0.72f, 0.84f), V(0.44f, 0.62f) }, Light(Palette.Get(PaletteColor.Metal), 0.4f)));
                    break;
                case UiIcon.Star:
                    list.Add(new Poly(Star(V(0.5f, 0.48f), 0.44f, 0.2f), gold));
                    list.Add(new Poly(new[] { V(0.5f, 0.92f), V(0.5f, 0.48f), V(0.08f, 0.62f) }, Light(gold, 0.35f)));
                    break;
                case UiIcon.Lock:
                    list.Add(new Poly(Ellipse(V(0.5f, 0.6f), 0.22f, 0.24f, 12, 0f), grey));
                    list.Add(new Poly(Ellipse(V(0.5f, 0.6f), 0.13f, 0.15f, 12, 0f), new Color(0f, 0f, 0f, 0f)));
                    list.Add(new Poly(new[] { V(0.2f, 0.1f), V(0.8f, 0.1f), V(0.8f, 0.56f), V(0.2f, 0.56f) }, gold));
                    list.Add(new Poly(new[] { V(0.46f, 0.22f), V(0.54f, 0.22f), V(0.54f, 0.4f), V(0.46f, 0.4f) }, Dark(gold, 0.5f)));
                    break;
                case UiIcon.Coin:
                    list.AddRange(Shapes(IconShape.Coin, Palette.Get(PaletteColor.Gold), Color.white));
                    break;
                case UiIcon.Close:
                    list.Add(new Poly(new[] { V(0.2f, 0.28f), V(0.28f, 0.2f), V(0.8f, 0.72f), V(0.72f, 0.8f) }, white));
                    list.Add(new Poly(new[] { V(0.72f, 0.2f), V(0.8f, 0.28f), V(0.28f, 0.8f), V(0.2f, 0.72f) }, white));
                    break;
                case UiIcon.Animal:
                    // Paw print.
                    list.Add(new Poly(Ellipse(V(0.5f, 0.34f), 0.22f, 0.18f, 10, 0f), C("ffd1a1")));
                    list.Add(new Poly(Ellipse(V(0.24f, 0.6f), 0.09f, 0.11f, 8, 0f), C("ffd1a1")));
                    list.Add(new Poly(Ellipse(V(0.4f, 0.76f), 0.09f, 0.11f, 8, 0f), C("ffd1a1")));
                    list.Add(new Poly(Ellipse(V(0.6f, 0.76f), 0.09f, 0.11f, 8, 0f), C("ffd1a1")));
                    list.Add(new Poly(Ellipse(V(0.76f, 0.6f), 0.09f, 0.11f, 8, 0f), C("ffd1a1")));
                    break;
                case UiIcon.Book:
                    list.Add(new Poly(new[] { V(0.14f, 0.14f), V(0.5f, 0.2f), V(0.5f, 0.88f), V(0.14f, 0.82f) }, C("6f9bff")));
                    list.Add(new Poly(new[] { V(0.5f, 0.2f), V(0.86f, 0.14f), V(0.86f, 0.82f), V(0.5f, 0.88f) }, C("4f78d9")));
                    list.Add(new Poly(new[] { V(0.2f, 0.62f), V(0.44f, 0.66f), V(0.44f, 0.7f), V(0.2f, 0.66f) }, white));
                    list.Add(new Poly(new[] { V(0.2f, 0.5f), V(0.44f, 0.54f), V(0.44f, 0.58f), V(0.2f, 0.54f) }, white));
                    list.Add(new Poly(new[] { V(0.56f, 0.66f), V(0.8f, 0.62f), V(0.8f, 0.66f), V(0.56f, 0.7f) }, white));
                    list.Add(new Poly(new[] { V(0.48f, 0.18f), V(0.52f, 0.18f), V(0.52f, 0.9f), V(0.48f, 0.9f) }, gold));
                    break;
                case UiIcon.Pet:
                    list.AddRange(Shapes(IconShape.Egg, C("f3ead2"), C("7ee07e")));
                    break;
                case UiIcon.Arcade:
                    list.AddRange(Shapes(IconShape.Gem, C("ff6bd5"), cyan));
                    break;
                case UiIcon.Chip:
                    list.Add(new Poly(Ellipse(V(0.5f, 0.5f), 0.4f, 0.4f, 12, 0f), C("b46bff")));
                    list.Add(new Poly(Ellipse(V(0.5f, 0.5f), 0.28f, 0.28f, 12, 15f), C("e3c6ff")));
                    list.Add(new Poly(Star(V(0.5f, 0.5f), 0.18f, 0.08f), C("b46bff")));
                    break;
                default:
                    list.Add(new Poly(Ellipse(V(0.5f, 0.5f), 0.35f, 0.35f, 10, 0f), white));
                    break;
            }
            return list;
        }

        /// <summary>The gold coin icon used for the coin counter.</summary>
        public static Sprite CoinIcon
        {
            get
            {
                const string key = "__coin";
                if (Cache.TryGetValue(key, out var s) && s != null) return s;
                s = Render(Shapes(IconShape.Coin, Palette.Get(PaletteColor.Gold), Color.white), key);
                Cache[key] = s;
                return s;
            }
        }
    }
}
