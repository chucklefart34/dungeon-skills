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
