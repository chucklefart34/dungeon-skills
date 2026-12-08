using UnityEngine;
using UnityEngine.UI;

namespace DungeonSkills.UI
{
    /// <summary>Small helpers for building uGUI from code (no prefabs needed yet).</summary>
    public static class UiFactory
    {
        static Font _font;
        static Sprite _circle;

        public static Font Font
        {
            get
            {
                // Fredoka SemiBold (SIL Open Font License, see Resources/Fonts/GameFont-OFL.txt):
                // rounded and friendly, readable at small sizes on phones.
                if (_font == null) _font = Resources.Load<Font>("Fonts/GameFont");
                if (_font == null) _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return _font;
            }
        }

        /// <summary>An anti-aliased white circle, generated once.</summary>
        public static Sprite Circle
        {
            get
            {
                if (_circle != null) return _circle;
                const int size = 128;
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Circle" };
                var px = new Color32[size * size];
                float r = size * 0.5f;
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r));
                    byte a = (byte)(Mathf.Clamp01(r - 1f - d) * 255f);
                    px[y * size + x] = new Color32(255, 255, 255, a);
                }
                tex.SetPixels32(px);
                tex.Apply(false, true);
                _circle = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
                return _circle;
            }
        }

        public static RectTransform MakeRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPosition, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPosition;
            rt.sizeDelta = size;
            return rt;
        }

        public static RectTransform Stretch(string name, Transform parent)
        {
            var rt = MakeRect(name, parent, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            return rt;
        }

        public static Text Label(Transform parent, string name, string text, int fontSize, TextAnchor anchor, Color color)
        {
            var rt = Stretch(name, parent);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = Font;
            t.text = text;
            t.fontSize = fontSize;
            t.alignment = anchor;
            t.color = color;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            var shadow = rt.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.6f);
            shadow.effectDistance = new Vector2(2f, -2f);
            return t;
        }

        public static Image MakeImage(Transform parent, string name, Color color, Sprite sprite = null, bool raycast = false)
        {
            var img = parent.gameObject.GetComponent<Image>();
            if (img == null) img = parent.gameObject.AddComponent<Image>();
            img.name = name;
            img.color = color;
            img.raycastTarget = raycast;
            if (sprite == null && WantsRounding(name))
            {
                img.sprite = Rounded;
                img.type = Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = name.EndsWith("Window") ? 1f : name.Contains("Bar") || name == "Fill" || name == "Lag" ? 2.4f : 1.4f;
                if (name.EndsWith("Window")) AddDropShadow(img);
            }
            else img.sprite = sprite;
            return img;
        }

        /// <summary>Full-screen dims, faders and thin lines stay square.</summary>
        static bool WantsRounding(string name) =>
            !(name.Contains("Dim") || name.Contains("Fader") || name == "Link" || name == "Backdrop" || name == "Line" || name == "Divider");

        static Sprite _rounded;

        /// <summary>A white rounded rectangle (9-sliced) used for every panel, card and button.</summary>
        public static Sprite Rounded
        {
            get
            {
                if (_rounded != null) return _rounded;
                const int size = 64, radius = 20;
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "Rounded" };
                var px = new Color32[size * size];
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float cx = Mathf.Clamp(x + 0.5f, radius, size - radius);
                    float cy = Mathf.Clamp(y + 0.5f, radius, size - radius);
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                    byte a = (byte)(Mathf.Clamp01(radius - d + 0.5f) * 255f);
                    px[y * size + x] = new Color32(255, 255, 255, a);
                }
                tex.SetPixels32(px);
                tex.Apply(false, true);
                _rounded = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect,
                    new Vector4(radius + 2, radius + 2, radius + 2, radius + 2));
                return _rounded;
            }
        }

        static Sprite _glow;

        /// <summary>Soft radial blob for drop shadows and glows.</summary>
        public static Sprite SoftGlow
        {
            get
            {
                if (_glow != null) return _glow;
                const int size = 64;
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "SoftGlow" };
                var px = new Color32[size * size];
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    // Rounded-rect distance so it 9-slices into a soft panel shadow.
                    float cx = Mathf.Clamp(x + 0.5f, 28f, size - 28f), cy = Mathf.Clamp(y + 0.5f, 28f, size - 28f);
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                    float a = Mathf.Clamp01(1f - d / 28f);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * a * 255f));
                }
                tex.SetPixels32(px);
                tex.Apply(false, true);
                _glow = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(30, 30, 30, 30));
                return _glow;
            }
        }

        /// <summary>
        /// Gives a window a soft drop shadow. UGUI draws children after their parent, so the
        /// window's own image becomes an invisible raycast target and two first children draw
        /// the shadow and then the visible surface.
        /// </summary>
        public static void AddDropShadow(Image img)
        {
            var rt = img.rectTransform;
            var surface = new GameObject("Surface", typeof(RectTransform));
            var surt = (RectTransform)surface.transform;
            surt.SetParent(rt, false);
            surt.anchorMin = Vector2.zero;
            surt.anchorMax = Vector2.one;
            surt.offsetMin = surt.offsetMax = Vector2.zero;
            surt.SetAsFirstSibling();
            var si = surface.AddComponent<Image>();
            si.sprite = Rounded;
            si.type = Image.Type.Sliced;
            si.color = img.color;
            si.raycastTarget = false;

            var shadow = new GameObject("Shadow", typeof(RectTransform));
            var srt = (RectTransform)shadow.transform;
            srt.SetParent(rt, false);
            srt.anchorMin = Vector2.zero;
            srt.anchorMax = Vector2.one;
            srt.offsetMin = new Vector2(-30f, -44f);
            srt.offsetMax = new Vector2(30f, 18f);
            srt.SetAsFirstSibling();
            var sh = shadow.AddComponent<Image>();
            sh.sprite = SoftGlow;
            sh.type = Image.Type.Sliced;
            sh.color = new Color(0f, 0f, 0f, 0.6f);
            sh.raycastTarget = false;

            img.color = new Color(0f, 0f, 0f, 0f);
        }

        /// <summary>A small square icon image.</summary>
        public static Image Icon(Transform parent, Sprite sprite, Vector2 anchor, Vector2 pos, float size)
        {
            var rt = MakeRect("Icon", parent, anchor, anchor, new Vector2(0.5f, 0.5f), pos, new Vector2(size, size));
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.preserveAspect = true;
            img.raycastTarget = false;
            return img;
        }

        /// <summary>A rounded button with an optional icon left of the label.</summary>
        public static UnityEngine.UI.Button Button(Transform parent, string label, Vector2 anchor, Vector2 pos, Vector2 size, Color color,
            UnityEngine.Events.UnityAction onClick, out Text text, Sprite icon = null, int fontSize = 28)
        {
            var rt = MakeRect(label, parent, anchor, anchor, anchor, pos, size);
            var img = MakeImage(rt, label + "Button", color, null, true);
            var b = rt.gameObject.AddComponent<UnityEngine.UI.Button>();
            b.targetGraphic = img;
            var colors = b.colors;
            colors.highlightedColor = new Color(1.12f, 1.12f, 1.12f, 1f);
            colors.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            colors.disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.7f);
            b.colors = colors;
            if (onClick != null) b.onClick.AddListener(onClick);
            rt.gameObject.AddComponent<ButtonFx>();
            var textRt = Stretch(label + "Text", rt);
            if (icon != null)
            {
                float s = Mathf.Min(size.y - 16f, 48f);
                Icon(rt, icon, new Vector2(0f, 0.5f), new Vector2(12f + s * 0.5f, 0f), s);
                textRt.offsetMin = new Vector2(18f + s, 0f);
                textRt.offsetMax = new Vector2(-10f, 0f);
            }
            text = Label(textRt, label + "Text", label, fontSize, icon != null ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter, Color.white);
            text.supportRichText = true;
            return b;
        }

        /// <summary>A round close button for a window's top-right corner.</summary>
        public static UnityEngine.UI.Button CloseButton(Transform window, UnityEngine.Events.UnityAction onClick)
        {
            var b = Button(window, "", new Vector2(1f, 1f), new Vector2(-14f, -11f), new Vector2(54f, 54f), new Color(0.62f, 0.24f, 0.27f), onClick, out _);
            b.name = "Close";
            var img = b.GetComponent<Image>();
            img.sprite = Circle;
            img.type = Image.Type.Simple;
            var ic = Icon(b.transform, Items.ItemIcons.Ui(Items.UiIcon.Close), new Vector2(0.5f, 0.5f), Vector2.zero, 34f);
            ic.color = Color.white;
            return b;
        }

        /// <summary>
        /// A standard window: rounded panel with shadow, coloured header with icon + title and a
        /// close button. Returns the window rect (content goes below the 76px header).
        /// </summary>
        public static RectTransform Window(Transform parent, string name, Vector2 size, string title, Sprite icon, Color headerColor,
            UnityEngine.Events.UnityAction onClose, out Text titleText)
        {
            var w = MakeRect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size);
            MakeImage(w, name, Theme.Window, null, true);
            w.gameObject.AddComponent<PopIn>();
            var header = MakeRect("Header", w, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 76f));
            MakeImage(header, "Header", headerColor);
            // Square off the header's bottom edge.
            var cover = MakeRect("HeaderBottom", header, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(0f, 22f));
            var coverImg = cover.gameObject.AddComponent<Image>();
            coverImg.color = headerColor;
            coverImg.raycastTarget = false;
            float textLeft = 30f;
            if (icon != null)
            {
                Icon(header, icon, new Vector2(0f, 0.5f), new Vector2(52f, 0f), 50f);
                textLeft = 92f;
            }
            var t = Stretch("Title", header);
            t.offsetMin = new Vector2(textLeft, 0f);
            titleText = Label(t, "TitleText", title, 36, TextAnchor.MiddleLeft, Color.white);
            titleText.supportRichText = true;
            if (onClose != null) CloseButton(w, onClose);
            return w;
        }

        /// <summary>A dark rounded card used to group content inside windows.</summary>
        public static RectTransform Card(Transform parent, string name, Vector2 topLeft, Vector2 size, Color? color = null)
        {
            var rt = MakeRect(name, parent, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), topLeft, size);
            MakeImage(rt, name + "Card", color ?? Theme.Card);
            return rt;
        }

        /// <summary>A vertical scrolling list inside a card. Returns the content rect to add fixed-height rows to.</summary>
        public static RectTransform ScrollList(RectTransform card, Vector2 padding, float spacing = 8f)
        {
            var view = Stretch("Viewport", card);
            view.offsetMin = padding;
            view.offsetMax = -padding;
            view.gameObject.AddComponent<RectMask2D>();
            var hit = view.gameObject.AddComponent<Image>();
            hit.color = new Color(0f, 0f, 0f, 0f);
            var content = MakeRect("Content", view, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, Vector2.zero);
            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = spacing;
            layout.childControlHeight = false;
            layout.childControlWidth = true;
            layout.childForceExpandHeight = false;
            var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = card.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = view;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 40f;
            return content;
        }

        /// <summary>A thin progress bar; returns the fill rect (set anchorMax.x to the fraction).</summary>
        public static RectTransform ProgressBar(Transform parent, Vector2 topLeft, Vector2 size, Color fill)
        {
            var bar = MakeRect("Bar", parent, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), topLeft, size);
            MakeImage(bar, "ProgressBar", new Color(0f, 0f, 0f, 0.5f));
            var f = MakeRect("Fill", bar, Vector2.zero, new Vector2(0f, 1f), new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);
            MakeImage(f, "Fill", fill);
            return f;
        }

        /// <summary>A clickable list row (rounded card with a Button).</summary>
        public static (RectTransform rt, Image bg) ListRow(Transform content, float height, Color color, UnityEngine.Events.UnityAction onClick)
        {
            var rt = MakeRect("Row", content, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, height));
            var bg = MakeImage(rt, "RowBg", color, null, onClick != null);
            if (onClick != null)
            {
                var b = rt.gameObject.AddComponent<UnityEngine.UI.Button>();
                b.targetGraphic = bg;
                b.onClick.AddListener(onClick);
                var fx = rt.gameObject.AddComponent<ButtonFx>();
                fx.HoverScale = 1.012f;
            }
            return (rt, bg);
        }

        /// <summary>Shrinks text to fit its box (down to <paramref name="minSize"/>) instead of spilling over other elements.</summary>
        public static Text Fit(Text t, int minSize)
        {
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = minSize;
            t.resizeTextMaxSize = t.fontSize;
            return t;
        }

        /// <summary>Text anchored to a top-left position.</summary>
        public static Text TextAt(Transform parent, string text, Vector2 topLeft, Vector2 size, int fontSize, Color color, TextAnchor anchor = TextAnchor.UpperLeft)
        {
            var rt = MakeRect("Label", parent, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), topLeft, size);
            var t = Label(rt, "LabelText", text, fontSize, anchor, color);
            t.supportRichText = true;
            return t;
        }
    }

    /// <summary>Shared UI colours.</summary>
    public static class Theme
    {
        public static readonly Color Window = new Color(0.13f, 0.12f, 0.17f, 0.98f);
        public static readonly Color Header = new Color(0.25f, 0.21f, 0.33f, 1f);
        public static readonly Color Card = new Color(0.085f, 0.08f, 0.115f, 1f);
        public static readonly Color CardLight = new Color(0.17f, 0.155f, 0.22f, 1f);
        public static readonly Color Muted = new Color(1f, 1f, 1f, 0.6f);
        public static readonly Color Good = new Color(0.3f, 0.58f, 0.38f);
        public static readonly Color Blue = new Color(0.3f, 0.45f, 0.78f);
        public static readonly Color Danger = new Color(0.62f, 0.25f, 0.27f);
        public static readonly Color Disabled = new Color(0.3f, 0.3f, 0.34f);
        public static readonly Color Gold = new Color(1f, 0.84f, 0.38f);
        public static readonly Color Forge = new Color(0.45f, 0.26f, 0.17f, 1f);
    }
}
