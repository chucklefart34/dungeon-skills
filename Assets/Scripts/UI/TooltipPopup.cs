using System;
using DungeonSkills.Input;
using DungeonSkills.Items;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DungeonSkills.UI
{
    /// <summary>
    /// PC hover tooltip: a SkyBlock-style item card that follows the mouse when hovering an
    /// inventory slot. Hidden while touch controls are active (tap-to-select is used there).
    /// </summary>
    public class TooltipPopup : MonoBehaviour
    {
        public static TooltipPopup Instance { get; private set; }

        RectTransform _rt, _canvas;
        Text _title, _body;
        Image _icon, _frame;
        CanvasGroup _group;
        object _owner;
        float _alpha;

        public static void Create(Transform canvas)
        {
            var rt = UiFactory.MakeRect("Tooltip", canvas, Vector2.zero, Vector2.zero, new Vector2(0f, 1f), Vector2.zero, new Vector2(560f, 300f));
            var t = rt.gameObject.AddComponent<TooltipPopup>();
            t._rt = rt;
            t._canvas = (RectTransform)canvas;
            t._group = rt.gameObject.AddComponent<CanvasGroup>();
            t._group.blocksRaycasts = false;
            t._group.interactable = false;
            t._group.alpha = 0f;
            t._frame = UiFactory.MakeImage(rt, "TooltipFrame", Color.white);
            var inner = UiFactory.Stretch("Inner", rt);
            inner.offsetMin = new Vector2(4f, 4f);
            inner.offsetMax = new Vector2(-4f, -4f);
            UiFactory.MakeImage(inner, "TooltipInner", new Color(0.07f, 0.055f, 0.1f, 0.97f));
            t._icon = UiFactory.Icon(rt, null, new Vector2(0f, 1f), new Vector2(54f, -52f), 64f);
            var title = UiFactory.MakeRect("Title", rt, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(100f, -14f), new Vector2(-114f, 80f));
            t._title = UiFactory.Label(title, "Title", "", 28, TextAnchor.UpperLeft, Color.white);
            t._title.supportRichText = true;
            var body = UiFactory.MakeRect("Body", rt, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(22f, -100f), new Vector2(-44f, 400f));
            t._body = UiFactory.Label(body, "Body", "", 22, TextAnchor.UpperLeft, Color.white);
            t._body.supportRichText = true;
            Instance = t;
        }

        public void Show(object owner, ItemStack stack)
        {
            if (stack == null || stack.Item == null || GameInput.TouchControlsActive) { Hide(owner); return; }
            _owner = owner;
            var item = stack.Item;
            _icon.sprite = ItemIcons.Get(item);
            _frame.color = RarityInfo.UiColor(item.Rarity);
            string stars = stack.Stars > 0 ? $"\n<size=24>{StarRating.Text(stack.Stars)}</size>  <size=20><color=#a8a0b8>{StarRating.Label(stack.Stars)}</color></size>" : "";
            _title.text = $"<color=#{RarityInfo.Hex(item.Rarity)}>{stack.Name}</color>{stars}";
            _body.text = InventoryPanel.Tooltip(stack) +
                         $"\n\n<color=#{RarityInfo.Hex(item.Rarity)}><b>{item.Rarity.ToString().ToUpperInvariant()} {item.TypeName}</b></color>" +
                         $"\n<color=#ffd36b>Sells for {stack.UnitValue} coins</color>" + (stack.Count > 1 ? $" <color=#8a8698>(x{stack.Count})</color>" : "");
            float h = 116f + _body.preferredHeight + 16f;
            _rt.sizeDelta = new Vector2(560f, Mathf.Max(150f, h));
            _rt.SetAsLastSibling();
        }

        public void Hide(object owner)
        {
            if (owner != null && owner != _owner) return;
            _owner = null;
        }

        void LateUpdate()
        {
            _alpha = Mathf.MoveTowards(_alpha, _owner != null ? 1f : 0f, Time.unscaledDeltaTime * 10f);
            _group.alpha = _alpha;
            if (_alpha <= 0f) return;
            if (!GameInput.TryGetMousePosition(out var mouse)) { _owner = null; return; }
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvas, mouse, null, out var local);
            // Canvas-space position from bottom-left.
            Vector2 size = _canvas.rect.size;
            Vector2 p = local + size * 0.5f + new Vector2(28f, -18f);
            Vector2 tip = _rt.sizeDelta;
            if (p.x + tip.x > size.x - 10f) p.x = p.x - tip.x - 56f;
            if (p.y - tip.y < 10f) p.y = tip.y + 10f;
            _rt.anchoredPosition = p;
        }
    }
}
