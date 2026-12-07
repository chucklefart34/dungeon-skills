using System.Collections.Generic;
using DungeonSkills.Input;
using DungeonSkills.Items;
using DungeonSkills.Player;
using UnityEngine;
using UnityEngine.UI;

namespace DungeonSkills.UI
{
    /// <summary>
    /// The merchant: sell anything from your bag, pouch or stash, and buy permanent
    /// upgrades to your sword, pickaxe and armour with coins plus materials.
    /// </summary>
    public class ShopPanel : MonoBehaviour
    {
        public static ShopPanel Instance { get; private set; }
        public bool IsOpen => _root != null && _root.activeSelf;

        class Card
        {
            public UpgradeTrack Track;
            public Text Title, Stat, Cost;
            public GameObject Button;
            public Text ButtonLabel;
        }

        GameObject _root;
        GridView _bag, _pouch, _stash;
        GridView _selGrid;
        int _selIndex = -1;
        Text _sellInfo, _sellOneLabel, _sellAllLabel, _coins;
        GameObject _sellOne, _sellAll;
        readonly List<Card> _cards = new List<Card>();
        int _openedFrame;

        PlayerProfile Profile => PlayerProfile.Current;

        public static ShopPanel Create(Transform canvas)
        {
            var root = UiFactory.Stretch("ShopPanel", canvas);
            var panel = root.gameObject.AddComponent<ShopPanel>();
            panel.Build(root);
            return panel;
        }

        void Awake() => Instance = this;
        void OnDestroy() { if (Instance == this) Instance = null; }

        void Build(RectTransform root)
        {
            _root = root.gameObject;
            UiFactory.MakeImage(root, "Dim", new Color(0f, 0f, 0f, 0.55f), null, true);
            var safe = UiFactory.Stretch("Safe", root);
            safe.gameObject.AddComponent<SafeArea>();

            var w = UiFactory.MakeRect("ShopWindow", safe, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1760f, 920f));
            UiFactory.MakeImage(w, "ShopWindow", new Color(0.16f, 0.14f, 0.2f, 0.97f), null, true);
            var header = UiFactory.MakeRect("Header", w, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 70f));
            UiFactory.MakeImage(header, "Header", new Color(0.24f, 0.2f, 0.3f, 1f));
            var titleRt = UiFactory.Stretch("Title", header);
            titleRt.offsetMin = new Vector2(30f, 0f);
            UiFactory.Label(titleRt, "TitleText", "MERCHANT", 34, TextAnchor.MiddleLeft, Color.white);
            var coinRt = UiFactory.Stretch("Coins", header);
            coinRt.offsetMax = new Vector2(-100f, 0f);
            _coins = UiFactory.Label(coinRt, "CoinsText", "", 30, TextAnchor.MiddleRight, new Color(1f, 0.86f, 0.4f));
            Button(w, "X", new Vector2(-12f, -10f), new Vector2(54f, 50f), new Color(0.55f, 0.2f, 0.22f), Close, out _, new Vector2(1f, 1f));

            var muted = new Color(1f, 1f, 1f, 0.6f);
            // --- Sell side ---
            Label(w, "SELL  -  tap an item", new Vector2(36f, -84f), new Vector2(800f, 40f), 28, Color.white);
            Label(w, "Run Bag", new Vector2(36f, -128f), new Vector2(400f, 30f), 22, muted);
            _bag = GridView.Create(w, new Vector2(36f, -160f), 6, PlayerProfile.BagSize, 76f, 6f, OnSlot);
            Label(w, "Pouch", new Vector2(560f, -128f), new Vector2(200f, 30f), 22, muted);
            _pouch = GridView.Create(w, new Vector2(560f, -160f), 2, PlayerProfile.PouchSize, 76f, 6f, OnSlot);
            Label(w, "Stash", new Vector2(36f, -338f), new Vector2(400f, 30f), 22, muted);
            _stash = GridView.Create(w, new Vector2(36f, -370f), 8, PlayerProfile.StashSize, 76f, 6f, OnSlot);

            _sellInfo = Label(w, "Select an item to sell.", new Vector2(36f, -790f), new Vector2(780f, 36f), 24, Color.white);
            _sellOne = Button(w, "Sell 1", new Vector2(36f, -834f), new Vector2(240f, 70f), new Color(0.55f, 0.45f, 0.2f), SellOne, out _sellOneLabel);
            _sellAll = Button(w, "Sell all", new Vector2(296f, -834f), new Vector2(480f, 70f), new Color(0.65f, 0.5f, 0.2f), SellStack, out _sellAllLabel);

            // --- Upgrade side ---
            Label(w, "UPGRADES  -  permanent", new Vector2(860f, -84f), new Vector2(860f, 40f), 28, Color.white);
            Label(w, "Materials are taken from your Stash first, then your bag.", new Vector2(860f, -122f), new Vector2(860f, 30f), 22, muted);
            for (int i = 0; i < Upgrades.Tracks.Length; i++)
                _cards.Add(BuildCard(w, Upgrades.Tracks[i], new Vector2(860f, -164f - i * 240f)));

            _root.SetActive(false);
        }

        Card BuildCard(Transform parent, UpgradeTrack track, Vector2 topLeft)
        {
            var c = new Card { Track = track };
            var rt = UiFactory.MakeRect(track.Title, parent, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), topLeft, new Vector2(864f, 220f));
            UiFactory.MakeImage(rt, track.Title, new Color(0.11f, 0.1f, 0.15f, 1f));
            c.Title = Label(rt, "", new Vector2(24f, -16f), new Vector2(560f, 44f), 32, Color.white);
            c.Stat = Label(rt, "", new Vector2(24f, -64f), new Vector2(560f, 36f), 24, new Color(0.75f, 0.9f, 1f));
            c.Cost = Label(rt, "", new Vector2(24f, -104f), new Vector2(580f, 110f), 22, Color.white);
            c.Cost.supportRichText = true;
            c.Button = Button(rt, "Buy", new Vector2(-24f, -70f), new Vector2(220f, 80f), new Color(0.3f, 0.55f, 0.35f), () => Buy(track), out c.ButtonLabel, new Vector2(1f, 1f));
            return c;
        }

        static Text Label(Transform parent, string text, Vector2 topLeft, Vector2 size, int fontSize, Color color)
        {
            var rt = UiFactory.MakeRect("Label", parent, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), topLeft, size);
            return UiFactory.Label(rt, "LabelText", text, fontSize, TextAnchor.UpperLeft, color);
        }

        GameObject Button(Transform parent, string label, Vector2 pos, Vector2 size, Color color, UnityEngine.Events.UnityAction onClick, out Text text, Vector2? anchor = null)
        {
            Vector2 a = anchor ?? new Vector2(0f, 1f);
            var rt = UiFactory.MakeRect(label, parent, a, a, a, pos, size);
            var img = UiFactory.MakeImage(rt, label, color, null, true);
            var b = rt.gameObject.AddComponent<UnityEngine.UI.Button>();
            b.targetGraphic = img;
            b.onClick.AddListener(onClick);
            text = UiFactory.Label(rt, label + "Text", label, 28, TextAnchor.MiddleCenter, Color.white);
            return rt.gameObject;
        }

        // ------------------------------------------------------------ Open / close

        public void Open()
        {
            if (Profile == null) return;
            _openedFrame = Time.frameCount;
            _root.SetActive(true);
            _root.transform.SetAsLastSibling();
            _bag.Bind(Profile.RunBag);
            _pouch.Bind(Profile.Pouch);
            _stash.Bind(Profile.Stash);
            Select(null, -1);
            GameInput.UIBlocking = true;
            Refresh();
        }

        public void Close()
        {
            _root.SetActive(false);
            GameInput.UIBlocking = false;
            GameInput.UIClosedFrame = Time.frameCount;
            _bag.Bind(null); _pouch.Bind(null); _stash.Bind(null);
        }

        void Update()
        {
            if (!IsOpen || Time.frameCount == _openedFrame) return;
            if (GameInput.CancelPressed) Close();
            else Refresh();
        }

        // ------------------------------------------------------------ Selling

        void OnSlot(GridView grid, int index) => Select(grid.Inventory?[index] != null ? grid : null, index);

        void Select(GridView grid, int index)
        {
            if (_selGrid != null && _selGrid != grid) { _selGrid.Selected = -1; _selGrid.Refresh(); }
            _selGrid = grid;
            _selIndex = grid != null ? index : -1;
            if (grid != null) { grid.Selected = index; grid.Refresh(); }
        }

        ItemStack Selected => _selGrid != null && _selIndex >= 0 ? _selGrid.Inventory?[_selIndex] : null;

        void SellOne() => Sell(1);
        void SellStack() => Sell(int.MaxValue);

        void Sell(int count)
        {
            var s = Selected;
            if (s == null) return;
            var item = s.Item;
            int sold = _selGrid.Inventory.RemoveFromSlot(_selIndex, count);
            Profile.AddCoins(sold * item.SellValue);
            if (Hud.Instance != null) Hud.Instance.PickupFeed($"Sold {sold}x {item.DisplayName}  +{sold * item.SellValue} coins", new Color(1f, 0.82f, 0.3f));
            if (Selected == null) Select(null, -1);
        }

        // ------------------------------------------------------------ Upgrades

        void Buy(UpgradeTrack track)
        {
            if (!Profile.TryBuyUpgrade(track)) return;
            var tier = track.Current(Profile.Tier(track));
            if (PlayerController.Instance != null) PlayerController.Instance.ApplyUpgrades(Profile);
            if (Hud.Instance != null) Hud.Instance.PickupFeed($"Upgraded to {tier.Name}!", new Color(0.6f, 1f, 0.7f));
        }

        void Refresh()
        {
            var p = Profile;
            _coins.text = $"{p.Coins} coins";

            var s = Selected;
            _sellOne.SetActive(s != null);
            _sellAll.SetActive(s != null);
            if (s != null)
            {
                _sellInfo.text = $"{s.Item.DisplayName}  -  {s.Item.SellValue} coins each";
                _sellInfo.color = RarityInfo.UiColor(s.Item.Rarity);
                _sellOneLabel.text = $"Sell 1  (+{s.Item.SellValue})";
                _sellAllLabel.text = $"Sell all {s.Count}  (+{s.TotalValue})";
            }
            else
            {
                _sellInfo.text = "Select an item to sell.";
                _sellInfo.color = Color.white;
            }

            foreach (var c in _cards)
            {
                int tier = p.Tier(c.Track);
                var cur = c.Track.Current(tier);
                var next = c.Track.Next(tier);
                c.Title.text = $"{c.Track.Title}: {cur.Name}";
                if (next == null)
                {
                    c.Stat.text = $"{c.Track.StatLabel}: {c.Track.FormatValue(cur.Value)}  (max tier)";
                    c.Cost.text = "Fully upgraded. New tiers come with crafting in Phase 2.";
                    c.Button.SetActive(false);
                    continue;
                }
                c.Stat.text = $"{c.Track.StatLabel}: {c.Track.FormatValue(cur.Value)}  ->  {c.Track.FormatValue(next.Value)}   ({next.Name})";
                var sb = new System.Text.StringBuilder();
                sb.Append(p.Coins >= next.Coins ? $"<color=#9be89b>{next.Coins} coins</color>" : $"<color=#ff8f80>{next.Coins} coins</color>");
                foreach (var m in next.Materials)
                {
                    var item = ItemDatabase.Get(m.ItemId);
                    int owned = p.Owned(item);
                    string col = owned >= m.Count ? "9be89b" : "ff8f80";
                    sb.Append($"   <color=#{col}>{item.DisplayName} {owned}/{m.Count}</color>");
                }
                c.Cost.text = sb.ToString();
                c.Button.SetActive(true);
                bool afford = p.CanAfford(next);
                c.Button.GetComponent<Image>().color = afford ? new Color(0.3f, 0.55f, 0.35f) : new Color(0.3f, 0.3f, 0.34f);
                c.ButtonLabel.text = afford ? "Upgrade" : "Need more";
            }
        }
    }
}
