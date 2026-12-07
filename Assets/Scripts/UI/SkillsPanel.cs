using System.Collections.Generic;
using DungeonSkills.Input;
using DungeonSkills.Items;
using DungeonSkills.Progression;
using UnityEngine;
using UnityEngine.UI;

namespace DungeonSkills.UI
{
    /// <summary>Skill overview (K key / SKILLS button): level, XP bar, current bonuses and next unlock.</summary>
    public class SkillsPanel : MonoBehaviour
    {
        public static SkillsPanel Instance { get; private set; }
        public bool IsOpen => _root != null && _root.activeSelf;

        class Row
        {
            public SkillType Skill;
            public Text Title, Info;
            public RectTransform Fill;
        }

        GameObject _root;
        readonly List<Row> _rows = new List<Row>();
        int _openedFrame;

        public static SkillsPanel Create(Transform canvas)
        {
            var root = UiFactory.Stretch("SkillsPanel", canvas);
            var p = root.gameObject.AddComponent<SkillsPanel>();
            p.Build(root);
            return p;
        }

        void Awake() => Instance = this;
        void OnDestroy() { if (Instance == this) Instance = null; }

        void Build(RectTransform root)
        {
            _root = root.gameObject;
            UiFactory.MakeImage(root, "Dim", new Color(0f, 0f, 0f, 0.55f), null, true);
            var safe = UiFactory.Stretch("Safe", root);
            safe.gameObject.AddComponent<SafeArea>();
            var w = UiFactory.Window(safe, "SkillsWindow", new Vector2(1200f, 920f), "SKILLS", Items.ItemIcons.Ui(Items.UiIcon.Skills),
                new Color(0.26f, 0.21f, 0.4f, 1f), Close, out _);

            for (int i = 0; i < SkillInfo.All.Length; i++)
            {
                var skill = SkillInfo.All[i];
                var rt = UiFactory.Card(w, skill.ToString(), new Vector2(36f, -100f - i * 200f), new Vector2(1128f, 186f));
                var row = new Row { Skill = skill };
                UiFactory.Icon(rt, Items.ItemIcons.Ui(SkillIcon(skill)), new Vector2(0f, 1f), new Vector2(64f, -66f), 92f);
                row.Title = Label(rt, new Vector2(128f, -14f), new Vector2(970f, 44f), 32, SkillInfo.UiColor(skill));
                var bar = UiFactory.MakeRect("Bar", rt, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(128f, -64f), new Vector2(976f, 26f));
                UiFactory.MakeImage(bar, "BarBg", new Color(0.05f, 0.05f, 0.08f, 1f));
                row.Fill = UiFactory.MakeRect("Fill", bar, Vector2.zero, new Vector2(0f, 1f), new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);
                row.Fill.offsetMin = new Vector2(3f, 3f);
                row.Fill.offsetMax = new Vector2(-3f, -3f);
                UiFactory.MakeImage(row.Fill, "Fill", SkillInfo.UiColor(skill));
                row.Info = Label(rt, new Vector2(128f, -98f), new Vector2(976f, 84f), 23, Color.white);
                row.Info.supportRichText = true;
                _rows.Add(row);
            }
            _root.SetActive(false);
        }

        static Items.UiIcon SkillIcon(SkillType s)
        {
            switch (s)
            {
                case SkillType.Combat: return Items.UiIcon.Combat;
                case SkillType.Mining: return Items.UiIcon.Mining;
                case SkillType.Treasure: return Items.UiIcon.Treasure;
                default: return Items.UiIcon.Dungeoneering;
            }
        }

        static Text Label(Transform parent, Vector2 topLeft, Vector2 size, int fontSize, Color color)
        {
            var rt = UiFactory.MakeRect("Label", parent, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), topLeft, size);
            return UiFactory.Label(rt, "LabelText", "", fontSize, TextAnchor.UpperLeft, color);
        }

        public void Toggle()
        {
            if (IsOpen) Close();
            else Open();
        }

        public void Open()
        {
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

        void Update()
        {
            if (!IsOpen || Time.frameCount == _openedFrame) return;
            if (GameInput.CancelPressed || GameInput.ToggleSkillsPressed) Close();
        }

        void Refresh()
        {
            var p = PlayerProfile.Current;
            if (p == null) return;
            foreach (var row in _rows)
            {
                int total = p.SkillXp[(int)row.Skill];
                int level = SkillInfo.LevelFromXp(total, out int into, out int needed);
                float f = needed > 0 ? into / (float)needed : 1f;
                row.Fill.anchorMax = new Vector2(f, 1f);
                row.Title.text = $"{SkillInfo.Name(row.Skill)}  Lv {level}" + (needed > 0 ? $"   <size=22>{into}/{needed} XP</size>" : "   <size=22>MAX</size>");
                row.Title.supportRichText = true;
                row.Info.text = $"{SkillInfo.Perks(row.Skill, level)}\n<color=#a8b0c8>{SkillInfo.HowToTrain(row.Skill)}.  Next: {SkillInfo.NextUnlock(row.Skill, level)}</color>";
            }
        }
    }
}
