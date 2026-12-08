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
        int _heatSeed = Environment.TickCount;
        DungeonDefinition _lastDef;
        readonly System.Collections.Generic.List<(DungeonDefinition def, Image img, Text text)> _dungeonTabs = new System.Collections.Generic.List<(DungeonDefinition, Image, Text)>();
        Text _heatText, _heatLimit, _curseText, _rerollLabel;
        GameObject _rerollButton;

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

            var w = UiFactory.Window(safe, "RunWindow", new Vector2(1600f, 1000f), "", ItemIcons.Ui(UiIcon.Dungeoneering), new Color(0.24f, 0.2f, 0.38f, 1f), Close, out _title);

            Label(w, "FOCUS  -  what fills the dungeon, and which skill gets +50% XP", new Vector2(40f, -92f), new Vector2(1500f, 36f), 26, Color.white);
            for (int i = 0; i < 4; i++)
            {
                var focus = (RunFocus)i;
                var (img, text) = Choice(w, new Vector2(40f + i * 385f, -130f), new Vector2(365f, 180f), () => { _config.Focus = focus; Refresh(); });
                _focusButtons.Add((focus, img, text));
            }

            Label(w, "DIFFICULTY", new Vector2(40f, -322f), new Vector2(1500f, 36f), 26, Color.white);
            for (int i = 0; i < 3; i++)
            {
                var diff = (Difficulty)i;
                var (img, text) = Choice(w, new Vector2(40f + i * 513f, -360f), new Vector2(493f, 170f), () =>
                {
                    if (DifficultyInfo.Get(diff).Unlocked(PlayerProfile.Current)) { _config.Difficulty = diff; Refresh(); }
                });
                _diffButtons.Add((diff, img, text));
            }

            // Dungeon tabs in the header.
            for (int i = 0; i < DungeonLibrary.All.Length; i++)
            {
                var d = DungeonLibrary.All[i];
                float x = -90f - (DungeonLibrary.All.Length - 1 - i) * 310f;
                var tab = UiFactory.Button(w, d.DisplayName, new Vector2(1f, 1f), new Vector2(x, -10f), new Vector2(290f, 56f), Theme.CardLight,
                    () => SelectDungeon(d), out var tabText, null, 24);
                _dungeonTabs.Add((d, tab.GetComponent<Image>(), tabText));
            }

            // Heat: an extra risk dial with random curses.
            Label(w, "HEAT  -  every level adds a random curse, and more loot", new Vector2(40f, -544f), new Vector2(1500f, 36f), 26, new Color(1f, 0.7f, 0.45f));
            var heatCard = UiFactory.Card(w, "Heat", new Vector2(40f, -582f), new Vector2(400f, 210f), new Color(0.2f, 0.1f, 0.08f, 1f));
            UiFactory.Button(heatCard, "-", new Vector2(0f, 0.5f), new Vector2(16f, 20f), new Vector2(80f, 80f), new Color(0.35f, 0.2f, 0.18f), () => ChangeHeat(-1), out _, null, 48);
            UiFactory.Button(heatCard, "+", new Vector2(1f, 0.5f), new Vector2(-16f, 20f), new Vector2(80f, 80f), new Color(0.7f, 0.32f, 0.16f), () => ChangeHeat(1), out _, null, 48);
            _heatText = UiFactory.TextAt(heatCard, "", new Vector2(100f, -26f), new Vector2(200f, 110f), 30, Color.white, TextAnchor.UpperCenter);
            _heatLimit = UiFactory.TextAt(heatCard, "", new Vector2(14f, -150f), new Vector2(372f, 56f), 18, Theme.Muted, TextAnchor.UpperCenter);
            var curseCard = UiFactory.Card(w, "Curses", new Vector2(460f, -582f), new Vector2(1100f, 210f), new Color(0.13f, 0.08f, 0.08f, 1f));
            _curseText = UiFactory.TextAt(curseCard, "", new Vector2(20f, -14f), new Vector2(800f, 186f), 21, Color.white);
            _curseText.verticalOverflow = VerticalWrapMode.Truncate;
            _curseText.resizeTextForBestFit = true;
            _curseText.resizeTextMinSize = 13;
            _curseText.resizeTextMaxSize = 21;
            _rerollButton = UiFactory.Button(curseCard, "Reroll curses", new Vector2(1f, 1f), new Vector2(-16f, -16f), new Vector2(250f, 64f), new Color(0.45f, 0.22f, 0.2f), RerollCurses, out _rerollLabel, null, 22).gameObject;

            _summary = Label(w, "", new Vector2(40f, -808f), new Vector2(880f, 150f), 22, Color.white);
            _summary.supportRichText = true;
            UiFactory.Fit(_summary, 14);

            var enter = Button(w, "Enter", new Vector2(-40f, 30f), new Vector2(420f, 90f), new Color(0.3f, 0.55f, 0.35f), OnEnter, out _enterLabel, new Vector2(1f, 0f));
            _enterImage = enter.GetComponent<Image>();
            Button(w, "Not yet", new Vector2(-480f, 30f), new Vector2(220f, 90f), new Color(0.35f, 0.33f, 0.42f), Close, out _, new Vector2(1f, 0f));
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
            UiFactory.Fit(t, 14);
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
            // Remember the last dungeon picked (if still unlocked).
            _def = _lastDef != null && _lastDef.Unlocked(PlayerProfile.Current) ? _lastDef : def;
            _onEnter = onEnter;
            if (!_config.DifficultyData.Unlocked(PlayerProfile.Current)) _config.Difficulty = Difficulty.Normal;
            if (HeatLevel > HeatState.MaxUnlocked(PlayerProfile.Current)) _config.Heat = null;
            _title.text = _def.DisplayName.ToUpperInvariant() + "  -  RUN SETUP";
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
            if (p.Coins < EffectiveCost(_config)) { DungeonSkills.Core.Sfx.Play(DungeonSkills.Core.SfxId.Error); return; }
            Close();
            _onEnter?.Invoke(new RunConfig { Focus = _config.Focus, Difficulty = _config.Difficulty, Heat = _config.Heat, Dungeon = _def });
            // New curses next time.
            _heatSeed = Guid.NewGuid().GetHashCode();
            if (_config.Heat != null) _config.Heat = HeatState.Roll(_config.Heat.Level, _heatSeed);
        }

        /// <summary>Normal runs (Heat 0) are free when you can't afford them, so you can never get stuck broke.</summary>
        public static int EffectiveCost(RunConfig config)
        {
            int heat = config.Heat != null ? config.Heat.Level : 0;
            int cost = config.DifficultyData.EntryCost + (config.Heat != null ? config.Heat.EntryCost : 0);
            var p = PlayerProfile.Current;
            if (config.Difficulty == Difficulty.Normal && heat == 0 && p != null && p.Coins < cost) return 0;
            return cost;
        }

        void SelectDungeon(DungeonDefinition d)
        {
            var p = PlayerProfile.Current;
            if (!d.Unlocked(p))
            {
                DungeonSkills.Core.Sfx.Play(DungeonSkills.Core.SfxId.Error);
                Hud.Instance?.Toast($"The {d.DisplayName} unlocks at Dungeoneering {d.RequiredDungeoneering}.", 2.5f);
                return;
            }
            _def = _lastDef = d;
            _title.text = _def.DisplayName.ToUpperInvariant() + "  -  RUN SETUP";
            Refresh();
        }

        int HeatLevel => _config.Heat != null ? _config.Heat.Level : 0;

        void ChangeHeat(int delta)
        {
            int max = HeatState.MaxUnlocked(PlayerProfile.Current);
            int next = Mathf.Clamp(HeatLevel + delta, 0, max);
            if (next == HeatLevel)
            {
                DungeonSkills.Core.Sfx.Play(DungeonSkills.Core.SfxId.Error, 0.6f);
                return;
            }
            // Curses build on each other: raising Heat keeps the existing ones and adds one more.
            _config.Heat = next == 0 ? null : HeatState.Roll(next, _heatSeed);
            if (delta > 0) DungeonSkills.Core.Sfx.Play(DungeonSkills.Core.SfxId.Ability, 0.5f, 0.8f + next * 0.06f);
            Refresh();
        }

        int RerollCost => 10 * HeatLevel;

        void RerollCurses()
        {
            if (HeatLevel <= 0) return;
            if (!PlayerProfile.Current.TrySpend(RerollCost)) { DungeonSkills.Core.Sfx.Play(DungeonSkills.Core.SfxId.Error); return; }
            _heatSeed = Guid.NewGuid().GetHashCode();
            _config.Heat = HeatState.Roll(HeatLevel, _heatSeed);
            DungeonSkills.Core.Sfx.Play(DungeonSkills.Core.SfxId.Mine, 0.7f, 1.2f);
            Refresh();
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
            var heat = _config.Heat;
            int heatLevel = HeatLevel, maxHeat = HeatState.MaxUnlocked(p);
            string flame = heatLevel == 0 ? "8a8698" : heatLevel >= 8 ? "ff5a3c" : heatLevel >= 5 ? "ff8a3c" : "ffb35c";
            _heatText.text = $"<size=26><color=#d8c8c0>HEAT</color></size>\n<size=64><b><color=#{flame}>{heatLevel}</color></b></size>";
            _heatLimit.text = $"Max Heat {maxHeat} (raise with Dungeoneering)" + (p.BestHeat > 0 ? $"\nBest cleared: Heat {p.BestHeat}" : "");
            _curseText.text = heat != null ? heat.CurseList() + "\n" + heat.RewardLine() + $"  <color=#ffd36b>+{heat.EntryCost} entry</color>"
                : "<color=#8a8698>No curses. Each Heat level adds one random curse (more enemies, less health, faster enemies...) " +
                  "and boosts loot, rare drops, coins and XP. Heat 1+ drops Cinder gear, Heat 5+ Infernal Embers, Heat 8+ Hellstone.</color>";
            _rerollButton.SetActive(heatLevel > 0);
            _rerollLabel.text = $"Reroll ({RerollCost})";

            int cost = EffectiveCost(_config);
            bool afford = p.Coins >= cost;
            string bagWarning = p.RunBag.IsEmpty ? "" :
                $"  <color=#ff9b8a>Your bag holds {p.RunBag.UsedSlots} stacks; they're at risk too.</color>";
            foreach (var (dd, img, txt) in _dungeonTabs)
            {
                bool unlocked = dd.Unlocked(p);
                img.color = dd == _def ? new Color(0.45f, 0.38f, 0.7f) : unlocked ? Theme.CardLight : Theme.Disabled;
                txt.text = unlocked ? dd.DisplayName : $"{dd.DisplayName} <size=18>(Dung {dd.RequiredDungeoneering})</size>";
            }
            bool apex = DungeonDefinition.IsApex(_def, _config);
            _summary.text = (apex
                    ? "<color=#ff4a4a><b>THE APEX.</b> Enemies get another x4 health and x3 damage. Almost nobody survives.</color> <color=#ffd36b>Every kill drops an Apex Core and a fortune in coins; extracting pays x5.</color>\n"
                    : $"<color=#b9c8ff>{_def.Blurb}</color>\n") +
                $"Clear the <b>{_def.FinalRoomName}</b> to extract with everything. Leaving early keeps half. Knocked out = lose the Run Bag.{bagWarning}\n" +
                $"You have <color=#ffd36b>{p.Coins} coins</color>." +
                (cost == 0 && d.EntryCost > 0 ? "  <color=#9be38a>Short on coins: this Normal run is free.</color>" : "") +
                (afford ? "" : $"  <color=#ff8f80>You need {cost - p.Coins} more.</color>");
            _enterLabel.text = cost == 0 ? "Enter (free)" : $"Enter ({cost} coins)";
            _enterImage.color = afford ? new Color(0.3f, 0.55f, 0.35f) : new Color(0.3f, 0.3f, 0.34f);
        }
    }
}
