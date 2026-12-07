using System.Collections.Generic;
using DungeonSkills.Input;
using DungeonSkills.Items;
using DungeonSkills.Player;
using UnityEngine;
using UnityEngine.UI;

namespace DungeonSkills.UI
{
    /// <summary>
    /// The merchant: sell anything from your bag, pouch or stash for coins.
    /// (Gear upgrades are at the Forge.)
    /// </summary>
    public class ShopPanel : MonoBehaviour
    {
        public static ShopPanel Instance { get; private set; }
        public bool IsOpen => _root != null && _root.activeSelf;

        GameObject _root;
        GridView _bag, _pouch, _stash;
        GridView _selGrid;
        int _selIndex = -1;
        Text _sellInfo, _sellOneLabel, _sellAllLabel, _coins;
        GameObject _sellOne, _sellAll;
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

            var w = UiFactory.MakeRect("ShopWindow", safe, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(880f, 920f));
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

            _root.SetActive(false);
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
        }
    }
}
