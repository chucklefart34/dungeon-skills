using System;
using System.Collections.Generic;
using DungeonSkills.Items;
using UnityEngine;
using UnityEngine.UI;

namespace DungeonSkills.UI
{
    /// <summary>One inventory slot: rarity frame, icon, stack count, selection highlight.</summary>
    public class SlotView
    {
        public RectTransform Root;
        Image _frame, _icon, _select;
        Text _count, _placeholder, _stars;
        ItemStack _stack;

        static readonly Color EmptyFrame = new Color(1f, 1f, 1f, 0.08f);

        public ItemStack Stack => _stack;

        public static SlotView Create(Transform parent, Action onClick)
        {
            var v = new SlotView();
            var go = new GameObject("Slot", typeof(RectTransform));
            v.Root = (RectTransform)go.transform;
            v.Root.SetParent(parent, false);
            var bg = UiFactory.MakeImage(v.Root, "SlotBg", new Color(0.1f, 0.09f, 0.14f, 0.92f), null, true);
            var button = go.AddComponent<Button>();
            button.targetGraphic = bg;
            button.onClick.AddListener(() => onClick());

            var select = UiFactory.Stretch("Select", v.Root);
            select.offsetMin = new Vector2(-5f, -5f);
            select.offsetMax = new Vector2(5f, 5f);
            v._select = UiFactory.MakeImage(select, "Select", new Color(1f, 0.92f, 0.55f, 1f));
            select.SetAsFirstSibling();

            var frame = UiFactory.Stretch("Frame", v.Root);
            frame.offsetMin = new Vector2(4f, 4f);
            frame.offsetMax = new Vector2(-4f, -4f);
            v._frame = UiFactory.MakeImage(frame, "Frame", EmptyFrame);
            var inner = UiFactory.Stretch("Inner", frame);
            inner.offsetMin = new Vector2(4f, 4f);
            inner.offsetMax = new Vector2(-4f, -4f);
            UiFactory.MakeImage(inner, "Inner", new Color(0.14f, 0.13f, 0.19f, 1f));

            var icon = UiFactory.Stretch("Icon", v.Root);
            icon.offsetMin = new Vector2(14f, 14f);
            icon.offsetMax = new Vector2(-14f, -14f);
            v._icon = UiFactory.MakeImage(icon, "Icon", Color.white);
            v._icon.preserveAspect = true;

            var count = UiFactory.Stretch("Count", v.Root);
            count.offsetMin = new Vector2(6f, 4f);
            count.offsetMax = new Vector2(-8f, -4f);
            v._count = UiFactory.Label(count, "CountText", "", 26, TextAnchor.LowerRight, Color.white);
            var stars = UiFactory.MakeRect("Stars", v.Root, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -2f), new Vector2(0f, 24f));
            v._stars = UiFactory.Label(stars, "StarsText", "", 16, TextAnchor.UpperCenter, Color.white);
            v._stars.supportRichText = true;
            var hover = go.AddComponent<SlotHover>();
            hover.Getter = () => v._stack;
            var ph = UiFactory.Stretch("Placeholder", v.Root);
            v._placeholder = UiFactory.Label(ph, "PlaceholderText", "", 18, TextAnchor.MiddleCenter, new Color(1f, 1f, 1f, 0.3f));

            v.Set(null, false);
            return v;
        }

        public void Set(ItemStack stack, bool selected, string placeholder = null)
        {
            bool has = stack != null && stack.Item != null;
            _stack = has ? stack : null;
            _placeholder.text = has ? "" : placeholder ?? "";
            _icon.enabled = has;
            _icon.sprite = has ? ItemIcons.Get(stack.Item) : null;
            _frame.color = has ? RarityInfo.UiColor(stack.Item.Rarity) : EmptyFrame;
            _count.text = has && stack.Count > 1 ? stack.Count.ToString() : "";
            _select.enabled = selected && has;
            _stars.text = has && stack.Stars > 0 ? StarRating.Text(stack.Stars) : "";
        }
    }

    /// <summary>A grid of slots showing one <see cref="Inventory"/>, refreshing when it changes.</summary>
    public class GridView
    {
        public Inventory Inventory { get; private set; }
        public RectTransform Root { get; private set; }
        public int Selected = -1;
        /// <summary>Text shown in empty slots (e.g. "Helmet").</summary>
        public string[] Placeholders;

        readonly List<SlotView> _slots = new List<SlotView>();
        Action<GridView, int> _onClick;

        public static GridView Create(Transform parent, Vector2 anchoredTopLeft, int columns, int count, float cell, float spacing, Action<GridView, int> onClick)
        {
            var g = new GridView { _onClick = onClick };
            int rows = Mathf.CeilToInt(count / (float)columns);
            var size = new Vector2(columns * cell + (columns - 1) * spacing, rows * cell + (rows - 1) * spacing);
            g.Root = UiFactory.MakeRect("Grid", parent, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), anchoredTopLeft, size);
            var layout = g.Root.gameObject.AddComponent<GridLayoutGroup>();
            layout.cellSize = new Vector2(cell, cell);
            layout.spacing = new Vector2(spacing, spacing);
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = columns;
            for (int i = 0; i < count; i++)
            {
                int index = i;
                g._slots.Add(SlotView.Create(g.Root, () => g._onClick?.Invoke(g, index)));
            }
            return g;
        }

        public void Bind(Inventory inventory)
        {
            if (Inventory != null) Inventory.Changed -= Refresh;
            Inventory = inventory;
            if (Inventory != null) Inventory.Changed += Refresh;
            Refresh();
        }

        public void Refresh()
        {
            for (int i = 0; i < _slots.Count; i++)
            {
                var stack = Inventory != null && i < Inventory.Size ? Inventory[i] : null;
                _slots[i].Set(stack, i == Selected, Placeholders != null && i < Placeholders.Length ? Placeholders[i] : null);
            }
        }
    }
}
