using System;
using System.Collections.Generic;
using DungeonSkills.Dungeon;
using DungeonSkills.Input;
using DungeonSkills.Items;
using DungeonSkills.Progression;
using UnityEngine;
using UnityEngine.UI;

namespace DungeonSkills.UI
{
    /// <summary>
    /// Run setup before entering a dungeon: pick a focus (what the dungeon is full of, and
    /// which skill gets bonus XP) and a difficulty (stronger enemies, better rewards).
    /// </summary>
    public class RunSetupPanel : MonoBehaviour
    {
        public static RunSetupPanel Instance { get; private set; }
        public bool IsOpen => _root != null && _root.activeSelf;

        GameObject _root;
        Text _title, _summary, _enterLabel;
        Image _enterImage;
        readonly List<(RunFocus focus, Image img, Text text)> _focusButtons = new List<(RunFocus, Image, Text)>();
        readonly List<(Difficulty diff, Image img, Text text)> _diffButtons = new List<(Difficulty, Image, Text)>();
        DungeonDefinition _def;
        Action<RunConfig> _onEnter;
        readonly RunConfig _config = new RunConfig();
        int _openedFrame;

        static readonly Color Selected = new Color(0.35f, 0.5f, 0.85f);
        static readonly Color Normal = new Color(0.2f, 0.19f, 0.27f);
        static readonly Color Locked = new Color(0.14f, 0.13f, 0.16f);

        public static RunSetupPanel Create(Transform canvas)
        {
            var root = UiFactory.Stretch("RunSetupPanel", canvas);
            var p = root.gameObject.AddComponent<RunSetupPanel>();
            p.Build(root);
            return p;
        }

        void Awake() => Instance = this;
        void OnDestroy() { if (Instance == this) Instance = null; }

        void Build(RectTransform root)
        {
            _root = root.gameObject;
            UiFactory.MakeImage(root, "Dim", new Color(0f, 0f, 0f, 0.6f), null, true);
            var safe = UiFactory.Stretch("Safe", root);
            safe.gameObject.AddComponent<SafeArea>();

            var w = UiFactory.MakeRect("Window", safe, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1560f, 960f));
            UiFactory.MakeImage(w, "Window", new Color(0.14f, 0.13f, 0.19f, 0.98f), null, true);
            var header = UiFactory.MakeRect("Header", w, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 76f));
            UiFactory.MakeImage(header, "Header", new Color(0.22f, 0.2f, 0.32f, 1f));
            _title = UiFactory.Label(header, "Title", "", 38, TextAnchor.MiddleCenter, Color.white);

            Label(w, "FOCUS  -  what fills the dungeon, and which skill gets +50% XP", new Vector2(40f, -96f), new Vector2(1480f, 40f), 28, Color.white);
            for (int i = 0; i < 4; i++)
            {
                var focus = (RunFocus)i;
                var (img, text) = Choice(w, new Vector2(40f + i * 375f, -142f), new Vector2(355f, 230f), () => { _config.Focus = focus; Refresh(); });
                _focusButtons.Add((focus, img, text));
            }

            Label(w, "DIFFICULTY", new Vector2(40f, -396f), new Vector2(1480f, 40f), 28, Color.white);
            for (int i = 0; i < 3; i++)
            {
                var diff = (Difficulty)i;
                var (img, text) = Choice(w, new Vector2(40f + i * 500f, -442f), new Vector2(480f, 220f), () =>
                {
                    if (DifficultyInfo.Get(diff).Unlocked(PlayerProfile.Current)) { _config.Difficulty = diff; Refresh(); }
                });
                _diffButtons.Add((diff, img, text));
            }

            _summary = Label(w, "", new Vector2(40f, -684f), new Vector2(1480f, 150f), 25, Color.white);
            _summary.supportRichText = true;

            var enter = Button(w, "Enter", new Vector2(-40f, 30f), new Vector2(420f, 90f), new Color(0.3f, 0.55f, 0.35f), OnEnter, out _enterLabel, new Vector2(1f, 0f));
            _enterImage = enter.GetComponent<Image>();
            Button(w, "Not yet", new Vector2(-480f, 30f), new Vector2(260f, 90f), new Color(0.35f, 0.33f, 0.42f), Close, out _, new Vector2(1f, 0f));
            _root.SetActive(false);
        }

        (Image, Text) Choice(Transform parent, Vector2 topLeft, Vector2 size, UnityEngine.Events.UnityAction onClick)
        {
            var rt = UiFactory.MakeRect("Choice", parent, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), topLeft, size);
            var img = UiFactory.MakeImage(rt, "Choice", Normal, null, true);
            var b = rt.gameObject.AddComponent<UnityEngine.UI.Button>();
            b.targetGraphic = img;
            b.onClick.AddListener(onClick);
            var textRt = UiFactory.Stretch("Text", rt);
            textRt.offsetMin = new Vector2(18f, 12f);
            textRt.offsetMax = new Vector2(-18f, -12f);
            var t = UiFactory.Label(textRt, "Text", "", 24, TextAnchor.UpperLeft, Color.white);
            t.supportRichText = true;
            return (img, t);
        }

        static Text Label(Transform parent, string text, Vector2 topLeft, Vector2 size, int fontSize, Color color)
        {
            var rt = UiFactory.MakeRect("Label", parent, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), topLeft, size);
            return UiFactory.Label(rt, "LabelText", text, fontSize, TextAnchor.UpperLeft, color);
        }

        static GameObject Button(Transform parent, string label, Vector2 pos, Vector2 size, Color color, UnityEngine.Events.UnityAction onClick, out Text text, Vector2 anchor)
        {
            var rt = UiFactory.MakeRect(label, parent, anchor, anchor, anchor, pos, size);
            var img = UiFactory.MakeImage(rt, label, color, null, true);
            var b = rt.gameObject.AddComponent<UnityEngine.UI.Button>();
            b.targetGraphic = img;
            b.onClick.AddListener(onClick);
            text = UiFactory.Label(rt, label + "Text", label, 30, TextAnchor.MiddleCenter, Color.white);
            return rt.gameObject;
        }

        public void Open(DungeonDefinition def, Action<RunConfig> onEnter)
        {
            _def = def;
            _onEnter = onEnter;
            if (!_config.DifficultyData.Unlocked(PlayerProfile.Current)) _config.Difficulty = Difficulty.Normal;
            _title.text = def.DisplayName.ToUpperInvariant() + "  -  RUN SETUP";
            _openedFrame = Time.frameCount;
            _root.SetActive(true);
            _root.transform.SetAsLastSibling();
            GameInput.UIBlocking = true;
            Refresh();
        }

        public void Close()
        {
            _root.SetActive(false);
            GameInput.UIBlocking = false;
            GameInput.UIClosedFrame = Time.frameCount;
        }

        void OnEnter()
        {
            var p = PlayerProfile.Current;
            if (p.Coins < _config.DifficultyData.EntryCost) return;
            Close();
            _onEnter?.Invoke(new RunConfig { Focus = _config.Focus, Difficulty = _config.Difficulty });
        }

        void Update()
        {
            if (!IsOpen || Time.frameCount == _openedFrame) return;
            if (GameInput.CancelPressed) Close();
        }

        void Refresh()
        {
            var p = PlayerProfile.Current;
            foreach (var (focus, img, text) in _focusButtons)
            {
                var info = FocusInfo.Get(focus);
                bool sel = focus == _config.Focus;
                img.color = sel ? Selected : Normal;
                string skillLine = info.Skill.HasValue
                    ? $"\n<color=#c8c8d8>{SkillInfo.Name(info.Skill.Value)} Lv {p.SkillLevel(info.Skill.Value)}</color>"
                    : "";
                text.text = $"<size=32><b>{info.Name}</b></size>\n{info.Description}{skillLine}";
            }

            int dung = p.SkillLevel(SkillType.Dungeoneering);
            foreach (var (diff, img, text) in _diffButtons)
            {
                var info = DifficultyInfo.Get(diff);
                bool unlocked = info.Unlocked(p);
                img.color = !unlocked ? Locked : diff == _config.Difficulty ? Selected : Normal;
                string head = $"<size=32><b>{info.Name}</b></size>   <color=#ffd36b>{info.EntryCost} coins</color>";
                text.text = unlocked
                    ? $"{head}\n{info.Rewards}"
                    : $"{head}\n<color=#ff8f80>Locked: needs Dungeoneering {info.RequiredDungeoneering} (you're {dung})</color>\n{info.Rewards}";
            }

            var d = _config.DifficultyData;
            bool afford = p.Coins >= d.EntryCost;
            string bagWarning = p.RunBag.IsEmpty ? "" :
                $"  <color=#ff9b8a>Your bag already holds {p.RunBag.UsedSlots} stacks; they're at risk too.</color>";
            _summary.text =
                $"Clear the <b>Crystal Heart</b> to open extraction and keep everything. Leaving early keeps half. Getting knocked out loses your Run Bag (the Secure Pouch is safe).{bagWarning}\n" +
                $"You have <color=#ffd36b>{p.Coins} coins</color>." +
                (afford ? "" : $"  <color=#ff8f80>You need {d.EntryCost - p.Coins} more. Earn some in the Training Grounds or sell loot to the Merchant.</color>");
            _enterLabel.text = $"Enter ({d.EntryCost} coins)";
            _enterImage.color = afford ? new Color(0.3f, 0.55f, 0.35f) : new Color(0.3f, 0.3f, 0.34f);
        }
    }
}
