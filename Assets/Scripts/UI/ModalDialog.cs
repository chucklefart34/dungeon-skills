using System;
using System.Collections.Generic;
using DungeonSkills.Input;
using UnityEngine;
using UnityEngine.UI;

namespace DungeonSkills.UI
{
    /// <summary>
    /// A simple centred dialog: title, rich-text body and up to three buttons.
    /// Used for dungeon entry, leaving early and run results.
    /// </summary>
    public class ModalDialog : MonoBehaviour
    {
        public static ModalDialog Instance { get; private set; }
        public bool IsOpen => _root != null && _root.activeSelf;

        public struct Choice
        {
            public string Label;
            public Color Color;
            public Action OnChosen;
            public Choice(string label, Color color, Action onChosen) { Label = label; Color = color; OnChosen = onChosen; }
        }

        public static readonly Color Primary = new Color(0.3f, 0.55f, 0.35f);
        public static readonly Color Secondary = new Color(0.35f, 0.33f, 0.42f);
        public static readonly Color Danger = new Color(0.65f, 0.28f, 0.26f);

        GameObject _root;
        RectTransform _window, _buttonRow;
        Text _title, _body;
        readonly List<GameObject> _buttons = new List<GameObject>();
        Action _onCancel;
        int _openedFrame;

        public static ModalDialog Create(Transform canvas)
        {
            var root = UiFactory.Stretch("ModalDialog", canvas);
            var d = root.gameObject.AddComponent<ModalDialog>();
            d._root = root.gameObject;
            UiFactory.MakeImage(root, "Dim", new Color(0f, 0f, 0f, 0.6f), null, true);

            d._window = UiFactory.MakeRect("Window", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1150f, 640f));
            UiFactory.MakeImage(d._window, "Window", new Color(0.16f, 0.14f, 0.2f, 0.98f), null, true);
            var header = UiFactory.MakeRect("Header", d._window, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 84f));
            UiFactory.MakeImage(header, "Header", new Color(0.24f, 0.2f, 0.3f, 1f));
            d._title = UiFactory.Label(header, "Title", "", 40, TextAnchor.MiddleCenter, Color.white);

            var body = UiFactory.MakeRect("Body", d._window, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            body.offsetMin = new Vector2(50f, 130f);
            body.offsetMax = new Vector2(-50f, -110f);
            d._body = UiFactory.Label(body, "BodyText", "", 30, TextAnchor.UpperLeft, Color.white);
            d._body.supportRichText = true;
            d._body.lineSpacing = 1.1f;

            d._buttonRow = UiFactory.MakeRect("Buttons", d._window, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 30f), new Vector2(1050f, 84f));
            var layout = d._buttonRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 30f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = true;
            layout.childControlWidth = false;
            layout.childControlHeight = true;

            d._root.SetActive(false);
            return d;
        }

        void Awake() => Instance = this;
        void OnDestroy() { if (Instance == this) Instance = null; }

        /// <param name="cancel">Action for Escape / E / gamepad B (usually the same as the "No" button). Null = can't cancel.</param>
        public void Show(string title, string body, Action cancel, params Choice[] choices)
        {
            foreach (var b in _buttons) Destroy(b);
            _buttons.Clear();

            _title.text = title;
            _body.text = body;
            _onCancel = cancel;
            foreach (var c in choices)
            {
                var choice = c;
                var rt = UiFactory.MakeRect(c.Label, _buttonRow, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(320f, 84f));
                var img = UiFactory.MakeImage(rt, c.Label, c.Color, null, true);
                var button = rt.gameObject.AddComponent<Button>();
                button.targetGraphic = img;
                button.onClick.AddListener(() => Choose(choice.OnChosen));
                UiFactory.Label(rt, "Label", c.Label, 30, TextAnchor.MiddleCenter, Color.white);
                _buttons.Add(rt.gameObject);
            }

            // Grow the window to fit long bodies (e.g. big loot lists).
            int lines = 0;
            foreach (var line in body.Split('\n'))
            {
                string plain = System.Text.RegularExpressions.Regex.Replace(line, "<.*?>", "");
                lines += Mathf.Max(1, Mathf.CeilToInt(plain.Length / 62f));
            }
            _window.sizeDelta = new Vector2(1150f, Mathf.Clamp(260f + lines * 38f, 420f, 960f));

            _openedFrame = Time.frameCount;
            _root.SetActive(true);
            _root.transform.SetAsLastSibling();
            GameInput.UIBlocking = true;
        }

        void Choose(Action action)
        {
            Close();
            action?.Invoke();
        }

        void Close()
        {
            _root.SetActive(false);
            GameInput.UIBlocking = false;
            GameInput.UIClosedFrame = Time.frameCount;
        }

        void Update()
        {
            if (!IsOpen || Time.frameCount == _openedFrame) return;
            if (_onCancel != null && GameInput.CancelPressed) Choose(_onCancel);
        }

        /// <summary>Formats a stack list as coloured lines, e.g. "3x Copper Ore".</summary>
        public static string ItemLines(IEnumerable<Items.ItemStack> stacks, string empty = "  (nothing)")
        {
            var sb = new System.Text.StringBuilder();
            foreach (var s in stacks)
            {
                string hex = ColorUtility.ToHtmlStringRGB(Items.RarityInfo.UiColor(s.Item.Rarity));
                sb.Append($"  <color=#{hex}>{s.Count}x {s.Item.DisplayName}</color>\n");
            }
            return sb.Length > 0 ? sb.ToString().TrimEnd('\n') : empty;
        }
    }
}
