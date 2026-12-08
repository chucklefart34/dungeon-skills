using System.Collections.Generic;
using System.Text;
using DungeonSkills.Enemies;
using DungeonSkills.Input;
using DungeonSkills.Items;
using DungeonSkills.Progression;
using UnityEngine;
using UnityEngine.UI;

namespace DungeonSkills.UI
{
    /// <summary>Collections (materials picked up) and Bestiary (kills), with tiers, rewards and drop tables. Key: B.</summary>
    public class CollectionsPanel : MonoBehaviour
    {
        public static CollectionsPanel Instance { get; private set; }
        public bool IsOpen => _root != null && _root.activeSelf;

        GameObject _root;
        RectTransform _list;
        Text _detailTitle, _detailBody, _summary;
        Image _detailIcon;
        Image _tabCollections, _tabBestiary;
        bool _bestiary;
        int _openedFrame;
        readonly List<GameObject> _rows = new List<GameObject>();
        readonly List<(Image bg, object key)> _rowBgs = new List<(Image, object)>();
        object _selected;

        static readonly Color RowColor = new Color(0.12f, 0.11f, 0.16f, 1f);
        static readonly Color RowSelected = new Color(0.22f, 0.24f, 0.38f, 1f);

        public static CollectionsPanel Create(Transform canvas)
        {
            var root = UiFactory.Stretch("CollectionsPanel", canvas);
            var p = root.gameObject.AddComponent<CollectionsPanel>();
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
            var w = UiFactory.Window(safe, "CollectionsWindow", new Vector2(1700f, 960f), "COLLECTIONS & BESTIARY", ItemIcons.Ui(UiIcon.Book),
                new Color(0.2f, 0.26f, 0.42f, 1f), Close, out _);

            _tabCollections = UiFactory.Button(w, "Collections", new Vector2(0f, 1f), new Vector2(26f, -100f), new Vector2(250f, 80f), Theme.CardLight,
                () => SetTab(false), out _, ItemIcons.Ui(UiIcon.Book), 26).GetComponent<Image>();
            _tabBestiary = UiFactory.Button(w, "Bestiary", new Vector2(0f, 1f), new Vector2(26f, -192f), new Vector2(250f, 80f), Theme.CardLight,
                () => SetTab(true), out _, ItemIcons.Ui(UiIcon.Combat), 26).GetComponent<Image>();
            _summary = UiFactory.Fit(UiFactory.TextAt(w, "", new Vector2(26f, -290f), new Vector2(250f, 640f), 20, Theme.Muted), 12);

            var listCard = UiFactory.Card(w, "List", new Vector2(300f, -100f), new Vector2(720f, 836f));
            _list = UiFactory.ScrollList(listCard, new Vector2(10f, 10f));

            var detail = UiFactory.Card(w, "Detail", new Vector2(1040f, -100f), new Vector2(634f, 836f));
            _detailIcon = UiFactory.Icon(detail, null, new Vector2(0f, 1f), new Vector2(80f, -76f), 110f);
            _detailTitle = UiFactory.TextAt(detail, "", new Vector2(150f, -30f), new Vector2(460f, 100f), 32, Color.white);
            _detailBody = UiFactory.TextAt(detail, "", new Vector2(26f, -150f), new Vector2(584f, 670f), 22, Color.white);
            _detailBody.verticalOverflow = VerticalWrapMode.Truncate;
            _detailBody.resizeTextForBestFit = true;
            _detailBody.resizeTextMinSize = 14;
            _detailBody.resizeTextMaxSize = 22;

            _root.SetActive(false);
        }

        public void Toggle() { if (IsOpen) Close(); else Open(); }

        public void Open()
        {
            if (PlayerProfile.Current == null) return;
            _openedFrame = Time.frameCount;
            _root.SetActive(true);
            _root.transform.SetAsLastSibling();
            GameInput.UIBlocking = true;
            SetTab(_bestiary);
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
            if (GameInput.CancelPressed || GameInput.ToggleCollectionsPressed) Close();
        }

        void SetTab(bool bestiary)
        {
            _bestiary = bestiary;
            _tabCollections.color = bestiary ? Theme.CardLight : new Color(0.35f, 0.42f, 0.7f);
            _tabBestiary.color = bestiary ? new Color(0.35f, 0.42f, 0.7f) : Theme.CardLight;
            foreach (var r in _rows) Destroy(r);
            _rows.Clear();
            _rowBgs.Clear();
            _selected = null;
            var p = PlayerProfile.Current;

            if (!bestiary)
            {
                foreach (var item in Collections.Materials)
                {
                    var it = item;
                    int count = p.CollectedCount(it.Id);
                    int tier = Collections.Tier(it, count);
                    var (rt, bg) = UiFactory.ListRow(_list, 96f, RowColor, () => Select(it));
                    _rows.Add(rt.gameObject);
                    _rowBgs.Add((bg, it));
                    var icon = UiFactory.Icon(rt, ItemIcons.Get(it), new Vector2(0f, 0.5f), new Vector2(48f, 0f), 64f);
                    if (count == 0) icon.color = new Color(0f, 0f, 0f, 0.6f);
                    string name = count == 0 ? "<color=#8a8698>???</color>" : $"<color=#{RarityInfo.Hex(it.Rarity)}>{it.DisplayName}</color>";
                    UiFactory.TextAt(rt, $"{name}  <color=#ffd36b>{(tier > 0 ? Collections.Roman(tier) : "")}</color>", new Vector2(96f, -10f), new Vector2(580f, 36f), 26, Color.white);
                    string next = tier >= Collections.Tiers ? "MAXED" : $"{count:N0} / {Collections.Threshold(it, tier + 1):N0}";
                    UiFactory.TextAt(rt, next, new Vector2(96f, -46f), new Vector2(580f, 26f), 19, Theme.Muted);
                    var fill = UiFactory.ProgressBar(rt, new Vector2(96f, -74f), new Vector2(580f, 10f), new Color(0.45f, 0.65f, 1f));
                    fill.anchorMax = new Vector2(Progress(count, tier, t => Collections.Threshold(it, t), Collections.Tiers), 1f);
                }
            }
            else
            {
                foreach (var e in Bestiary.All)
                {
                    var en = e;
                    int kills = p.KillCount(en.Id);
                    int tier = Bestiary.Tier(en, kills);
                    var (rt, bg) = UiFactory.ListRow(_list, 96f, RowColor, () => Select(en));
                    _rows.Add(rt.gameObject);
                    _rowBgs.Add((bg, en));
                    UiFactory.Icon(rt, ItemIcons.Ui(en.IsBoss ? UiIcon.Skills : UiIcon.Combat), new Vector2(0f, 0.5f), new Vector2(48f, 0f), 60f);
                    string name = kills == 0 ? "<color=#8a8698>???</color>" : (en.IsBoss ? $"<color=#ff8a6b>{en.DisplayName}</color> <size=18>ELITE</size>" : en.DisplayName);
                    UiFactory.TextAt(rt, $"{name}  <color=#ffd36b>{(tier > 0 ? Collections.Roman(tier) : "")}</color>", new Vector2(96f, -10f), new Vector2(580f, 36f), 26, Color.white);
                    string next = tier >= Bestiary.Tiers ? $"{kills:N0} kills  MAXED" : $"{kills:N0} / {Bestiary.Threshold(en, tier + 1):N0} kills";
                    UiFactory.TextAt(rt, next, new Vector2(96f, -46f), new Vector2(580f, 26f), 19, Theme.Muted);
                    var fill = UiFactory.ProgressBar(rt, new Vector2(96f, -74f), new Vector2(580f, 10f), new Color(1f, 0.5f, 0.45f));
                    fill.anchorMax = new Vector2(Progress(kills, tier, t => Bestiary.Threshold(en, t), Bestiary.Tiers), 1f);
                }
            }

            var total = bestiary ? Bestiary.TotalStats(p) : Collections.TotalStats(p);
            _summary.text = (bestiary
                    ? "Every bestiary tier: <color=#ff6b5e>+1 Strength</color>, <color=#ff8fa3>+3 Health</color>.\nTier I reveals the enemy's drops.\n\n"
                    : "Pick up materials to raise collections. Each tier gives a stat bonus and coins.\nRare+ Forge recipes need a collection tier.\n\n") +
                "<b>Total bonus</b>\n" + (total.IsEmpty ? "<color=#8a8698>None yet</color>" : StatBlock.Lines(total, null, ""));
            if (_rowBgs.Count > 0) Select(_rowBgs[0].key);
        }

        static float Progress(int count, int tier, System.Func<int, int> threshold, int maxTier)
        {
            if (tier >= maxTier) return 1f;
            int lo = tier == 0 ? 0 : threshold(tier);
            int hi = threshold(tier + 1);
            return Mathf.Clamp01((count - lo) / (float)Mathf.Max(1, hi - lo));
        }

        void Select(object key)
        {
            _selected = key;
            foreach (var (bg, k) in _rowBgs) bg.color = k == key ? RowSelected : RowColor;
            var p = PlayerProfile.Current;
            var sb = new StringBuilder();
            if (key is ItemDefinition item)
            {
                int count = p.CollectedCount(item.Id);
                int tier = Collections.Tier(item, count);
                _detailIcon.sprite = ItemIcons.Get(item);
                _detailIcon.color = count == 0 ? new Color(0f, 0f, 0f, 0.6f) : Color.white;
                _detailTitle.text = count == 0 ? "???" : $"<color=#{RarityInfo.Hex(item.Rarity)}>{item.DisplayName}</color>\n<size=22>Collection {(tier > 0 ? Collections.Roman(tier) : "0")}   {count:N0} collected</size>";
                var (stat, per) = Collections.Reward(item);
                sb.Append($"<color=#a8a0b8>{item.Description}</color>\n\n<b>TIERS</b>\n");
                for (int t = 1; t <= Collections.Tiers; t++)
                {
                    bool done = tier >= t;
                    sb.Append(done ? "<color=#9be38a>✔</color> " : "<color=#5a5566>•</color> ");
                    sb.Append($"<b>{Collections.Roman(t)}</b>  {Collections.Threshold(item, t):N0}   <color=#{StatBlock.Hex(stat)}>+{per:0.#} {StatBlock.Name(stat)}</color>   <color=#ffd36b>+{Collections.CoinReward(item, t)} coins</color>\n");
                }
                var unlocks = new List<string>();
                foreach (var r in Recipes.All)
                {
                    if (r.Materials.Length == 0 || r.Materials[0].ItemId != item.Id) continue;
                    int need = Collections.RequiredTier(r);
                    if (need > 0) unlocks.Add($"{Collections.Roman(need)}: forge {r.Result.DisplayName}");
                }
                if (unlocks.Count > 0) sb.Append("\n<b>RECIPE UNLOCKS</b>\n").Append(string.Join("\n", unlocks));
            }
            else if (key is EnemyDefinition e)
            {
                int kills = p.KillCount(e.Id);
                int tier = Bestiary.Tier(e, kills);
                _detailIcon.sprite = ItemIcons.Ui(e.IsBoss ? UiIcon.Skills : UiIcon.Combat);
                _detailIcon.color = kills == 0 ? new Color(0f, 0f, 0f, 0.6f) : Color.white;
                _detailTitle.text = kills == 0 ? "???" : $"{e.DisplayName}\n<size=22>Bestiary {(tier > 0 ? Collections.Roman(tier) : "0")}   {kills:N0} kills</size>";
                sb.Append($"Health {e.MaxHealth:0}   Damage {e.Damage:0}   XP {e.Xp:0}\n<color=#8a8698>(base values, before difficulty and Heat)</color>\n\n<b>TIERS</b>\n");
                for (int t = 1; t <= Bestiary.Tiers; t++)
                    sb.Append(tier >= t ? "<color=#9be38a>✔</color> " : "<color=#5a5566>•</color> ").Append($"<b>{Collections.Roman(t)}</b>  {Bestiary.Threshold(e, t):N0} kills\n");
                sb.Append("\n<b>DROPS</b>\n");
                if (tier == 0) sb.Append("<color=#8a8698>Reach Bestiary I to reveal this enemy's drops.</color>");
                else
                {
                    if (e.Loot.CoinsMax > 0) sb.Append($"<color=#ffd36b>{e.Loot.CoinsMin}-{e.Loot.CoinsMax} coins</color>\n");
                    foreach (var en in e.Loot.Entries)
                    {
                        var it = ItemDatabase.Get(en.ItemId);
                        if (it == null) continue;
                        string amount = en.Max > 1 ? $" x{en.Min}-{en.Max}" : "";
                        string chance = en.Chance >= 0.995f ? "100%" : en.Chance >= 0.01f ? $"{en.Chance * 100f:0.#}%" : $"{en.Chance * 100f:0.###}%";
                        sb.Append($"<color=#{RarityInfo.Hex(it.Rarity)}>{it.DisplayName}</color>{amount}  <color=#a8a0b8>{chance}</color>\n");
                    }
                }
            }
            _detailBody.text = sb.ToString().Replace("✔", "+");
        }
    }
}
