using DungeonSkills.Input;
using DungeonSkills.Items;
using UnityEngine;
using UnityEngine.UI;

namespace DungeonSkills.UI
{
    /// <summary>
    /// Two menus sharing one overlay:
    ///  - Bag (I / Tab / BAG button): inspect items, move them to the Secure Pouch, discard.
    ///  - Stash (at the hub chest): tap an item to move it between your bag and the stash.
    /// </summary>
    public class InventoryPanel : MonoBehaviour
    {
        public static InventoryPanel Instance { get; private set; }
        public bool IsOpen => _root != null && _root.activeSelf;
        public int ClosedFrame { get; private set; } = -1;

        enum Mode { Bag, Stash }

        GameObject _root, _bagWindow, _stashWindow;
        GridView _bagGrid, _pouchGrid, _sBagGrid, _sPouchGrid, _stashGrid;
        Image _detailIcon;
        Text _detailName, _detailInfo, _detailDesc, _moveLabel, _discardLabel, _bagFooter, _stashInfo, _stashFooter;
        GameObject _detailRoot, _moveButton, _discardButton, _emptyDetail, _equipButton;
        Text _equipLabel;
        Mode _mode;
        GridView _selGrid;
        int _selIndex = -1;
        bool _discardArmed;
        int _openedFrame;

        PlayerProfile Profile => PlayerProfile.Current;

        public static InventoryPanel Create(Transform canvas)
        {
            var root = UiFactory.Stretch("InventoryPanel", canvas);
            var panel = root.gameObject.AddComponent<InventoryPanel>();
            panel.Build(root);
            return panel;
        }

        void Awake() => Instance = this;
        void OnDestroy() { if (Instance == this) Instance = null; }

        // ------------------------------------------------------------ Build

        void Build(RectTransform root)
        {
            _root = root.gameObject;
            UiFactory.MakeImage(root, "Dim", new Color(0f, 0f, 0f, 0.55f), null, true);
            var safe = UiFactory.Stretch("Safe", root);
            safe.gameObject.AddComponent<SafeArea>();

            BuildBagWindow(safe);
            BuildStashWindow(safe);
            _root.SetActive(false);
        }

        static RectTransform Window(Transform parent, string name, Vector2 size, string title, out Text titleText)
        {
            var w = UiFactory.MakeRect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size);
            UiFactory.MakeImage(w, name, new Color(0.16f, 0.14f, 0.2f, 0.97f), null, true);
            var header = UiFactory.MakeRect("Header", w, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 70f));
            UiFactory.MakeImage(header, "Header", new Color(0.24f, 0.2f, 0.3f, 1f));
            var t = UiFactory.MakeRect("Title", header, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            t.offsetMin = new Vector2(30f, 0f);
            titleText = UiFactory.Label(t, "TitleText", title, 34, TextAnchor.MiddleLeft, Color.white);
            return w;
        }

        GameObject MakeButton(Transform parent, string label, Vector2 anchoredPos, Vector2 size, Color color, UnityEngine.Events.UnityAction onClick, out Text text, Vector2? anchor = null)
        {
            Vector2 a = anchor ?? new Vector2(0f, 1f);
            var rt = UiFactory.MakeRect(label, parent, a, a, a, anchoredPos, size);
            var img = UiFactory.MakeImage(rt, label, color, null, true);
            var b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            b.onClick.AddListener(onClick);
            text = UiFactory.Label(rt, label + "Text", label, 28, TextAnchor.MiddleCenter, Color.white);
            return rt.gameObject;
        }

        static Text SmallLabel(Transform parent, string text, Vector2 topLeft, Vector2 size, int fontSize, Color color, TextAnchor anchor = TextAnchor.UpperLeft)
        {
            var rt = UiFactory.MakeRect("Label", parent, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), topLeft, size);
            return UiFactory.Label(rt, "LabelText", text, fontSize, anchor, color);
        }

        void BuildBagWindow(Transform parent)
        {
            var w = Window(parent, "BagWindow", new Vector2(1500f, 720f), "RUN BAG", out _);
            _bagWindow = w.gameObject;
            MakeButton(w, "X", new Vector2(-12f, -10f), new Vector2(54f, 50f), new Color(0.55f, 0.2f, 0.22f), Close, out _, new Vector2(1f, 1f));

            var muted = new Color(1f, 1f, 1f, 0.6f);
            SmallLabel(w, "Lost if you're knocked out inside a dungeon. Store loot in the Stash at the hub.", new Vector2(40f, -86f), new Vector2(820f, 40f), 22, muted);
            _bagGrid = GridView.Create(w, new Vector2(40f, -130f), 6, PlayerProfile.BagSize, 120f, 12f, OnBagSlot);

            SmallLabel(w, "SECURE POUCH  -  never lost", new Vector2(40f, -410f), new Vector2(700f, 40f), 26, new Color(1f, 0.85f, 0.45f));
            _pouchGrid = GridView.Create(w, new Vector2(40f, -456f), 2, PlayerProfile.PouchSize, 120f, 12f, OnBagSlot);

            _bagFooter = SmallLabel(w, "", new Vector2(40f, -620f), new Vector2(820f, 90f), 24, Color.white);

            // Details panel on the right.
            var d = UiFactory.MakeRect("Details", w, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(880f, -100f), new Vector2(580f, 580f));
            UiFactory.MakeImage(d, "Details", new Color(0.11f, 0.1f, 0.15f, 1f));
            _detailRoot = new GameObject("DetailContent", typeof(RectTransform));
            var dc = (RectTransform)_detailRoot.transform;
            dc.SetParent(d, false);
            dc.anchorMin = Vector2.zero; dc.anchorMax = Vector2.one; dc.offsetMin = dc.offsetMax = Vector2.zero;

            var iconRt = UiFactory.MakeRect("Icon", dc, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -24f), new Vector2(120f, 120f));
            _detailIcon = UiFactory.MakeImage(iconRt, "Icon", Color.white);
            _detailIcon.preserveAspect = true;
            _detailName = SmallLabel(dc, "", new Vector2(164f, -30f), new Vector2(400f, 50f), 34, Color.white);
            _detailInfo = SmallLabel(dc, "", new Vector2(164f, -80f), new Vector2(400f, 70f), 22, muted);
            _detailDesc = SmallLabel(dc, "", new Vector2(24f, -170f), new Vector2(530f, 220f), 26, Color.white);
            _moveButton = MakeButton(dc, "Move to Pouch", new Vector2(24f, -480f), new Vector2(300f, 76f), new Color(0.3f, 0.45f, 0.75f), OnMovePressed, out _moveLabel);
            _equipButton = MakeButton(d, "Equip", new Vector2(24f, -390f), new Vector2(532f, 76f), new Color(0.55f, 0.42f, 0.18f), OnEquipPressed, out _equipLabel);
            _discardButton = MakeButton(dc, "Discard", new Vector2(340f, -480f), new Vector2(216f, 76f), new Color(0.6f, 0.25f, 0.25f), OnDiscardPressed, out _discardLabel);

            _emptyDetail = SmallLabel(d, "Select an item to see details.", new Vector2(24f, -24f), new Vector2(530f, 60f), 26, muted).transform.parent.gameObject;
        }

        void BuildStashWindow(Transform parent)
        {
            var w = Window(parent, "StashWindow", new Vector2(1620f, 860f), "STASH", out _);
            _stashWindow = w.gameObject;
            MakeButton(w, "X", new Vector2(-12f, -10f), new Vector2(54f, 50f), new Color(0.55f, 0.2f, 0.22f), Close, out _, new Vector2(1f, 1f));

            var muted = new Color(1f, 1f, 1f, 0.6f);
            SmallLabel(w, "RUN BAG", new Vector2(40f, -88f), new Vector2(470f, 40f), 28, Color.white);
            _sBagGrid = GridView.Create(w, new Vector2(40f, -132f), 4, PlayerProfile.BagSize, 110f, 10f, OnStashSlot);
            SmallLabel(w, "SECURE POUCH", new Vector2(40f, -498f), new Vector2(470f, 40f), 26, new Color(1f, 0.85f, 0.45f));
            _sPouchGrid = GridView.Create(w, new Vector2(40f, -540f), 2, PlayerProfile.PouchSize, 110f, 10f, OnStashSlot);
            MakeButton(w, "Deposit All", new Vector2(40f, -672f), new Vector2(470f, 76f), new Color(0.3f, 0.55f, 0.35f), DepositAll, out _);

            SmallLabel(w, "STASH  -  safe forever", new Vector2(600f, -88f), new Vector2(700f, 40f), 28, Color.white);
            _stashGrid = GridView.Create(w, new Vector2(600f, -132f), 8, PlayerProfile.StashSize, 110f, 10f, OnStashSlot);
            _stashInfo = SmallLabel(w, "Tap an item to move it between your bag and the stash.", new Vector2(600f, -740f), new Vector2(960f, 40f), 24, muted);
            _stashFooter = SmallLabel(w, "", new Vector2(600f, -786f), new Vector2(960f, 40f), 24, Color.white);
        }

        // ------------------------------------------------------------ Open / close

        public void OpenBag() => Open(Mode.Bag);
        public void OpenStash() => Open(Mode.Stash);

        public void Toggle()
        {
            if (IsOpen) Close();
            else OpenBag();
        }

        void Open(Mode mode)
        {
            if (Profile == null) return;
            _mode = mode;
            _openedFrame = Time.frameCount;
            _root.SetActive(true);
            _bagWindow.SetActive(mode == Mode.Bag);
            _stashWindow.SetActive(mode == Mode.Stash);
            if (mode == Mode.Bag)
            {
                _bagGrid.Bind(Profile.RunBag);
                _pouchGrid.Bind(Profile.Pouch);
            }
            else
            {
                _sBagGrid.Bind(Profile.RunBag);
                _sPouchGrid.Bind(Profile.Pouch);
                _stashGrid.Bind(Profile.Stash);
            }
            Select(null, -1);
            GameInput.UIBlocking = true;
            Refresh();
        }

        public void Close()
        {
            ClosedFrame = Time.frameCount;
            GameInput.UIClosedFrame = Time.frameCount;
            _root.SetActive(false);
            GameInput.UIBlocking = false;
            foreach (var g in new[] { _bagGrid, _pouchGrid, _sBagGrid, _sPouchGrid, _stashGrid }) g.Bind(null);
        }

        void Update()
        {
            if (!IsOpen || Time.frameCount == _openedFrame) return;
            if (GameInput.CancelPressed || (_mode == Mode.Bag && GameInput.ToggleInventoryPressed)) Close();
            else Refresh();
        }

        // ------------------------------------------------------------ Bag mode

        void OnBagSlot(GridView grid, int index)
        {
            var stack = grid.Inventory?[index];
            Select(stack != null ? grid : null, stack != null ? index : -1);
        }

        void Select(GridView grid, int index)
        {
            if (_selGrid != null && _selGrid != grid) { _selGrid.Selected = -1; _selGrid.Refresh(); }
            _selGrid = grid;
            _selIndex = index;
            _discardArmed = false;
            if (grid != null) { grid.Selected = index; grid.Refresh(); }
        }

        ItemStack SelectedStack => _selGrid != null && _selIndex >= 0 ? _selGrid.Inventory?[_selIndex] : null;

        void OnEquipPressed()
        {
            var stack = SelectedStack;
            if (stack != null && stack.Item.IsWeapon)
            {
                Profile.Equip(_selGrid.Inventory, _selIndex);
                if (Hud.Instance != null) Hud.Instance.PickupFeed($"Equipped {stack.Item.DisplayName}", RarityInfo.UiColor(stack.Item.Rarity));
            }
            else if (stack == null && Profile.EquippedWeapon != null)
            {
                if (!Profile.Unequip() && Hud.Instance != null) Hud.Instance.Toast("No room to unequip your weapon.", 1.8f);
            }
            Select(null, -1);
        }

        void OnMovePressed()
        {
            var stack = SelectedStack;
            if (stack == null) return;
            var target = _selGrid.Inventory == Profile.Pouch ? Profile.RunBag : Profile.Pouch;
            if (!_selGrid.Inventory.TransferTo(_selIndex, target))
                Hud.Instance?.Toast($"No room in your {target.Name}.", 1.8f);
            Select(null, -1);
        }

        void OnDiscardPressed()
        {
            if (SelectedStack == null) return;
            if (!_discardArmed)
            {
                _discardArmed = true;
                return;
            }
            _selGrid.Inventory.RemoveAt(_selIndex);
            Select(null, -1);
        }

        // ------------------------------------------------------------ Stash mode

        void OnStashSlot(GridView grid, int index)
        {
            var inv = grid.Inventory;
            var stack = inv?[index];
            if (stack == null) return;
            var target = inv == Profile.Stash ? Profile.RunBag : Profile.Stash;
            string name = stack.Item.DisplayName;
            int count = stack.Count;
            if (inv.TransferTo(index, target))
                _stashInfo.text = $"Moved {count}x {name} to your {target.Name}.  ({stack.Item.Description})";
            else
                _stashInfo.text = $"Your {target.Name} is full.";
        }

        void DepositAll()
        {
            int before = Profile.RunBag.UsedSlots + Profile.Pouch.UsedSlots;
            Profile.RunBag.TransferAllTo(Profile.Stash);
            Profile.Pouch.TransferAllTo(Profile.Stash);
            int after = Profile.RunBag.UsedSlots + Profile.Pouch.UsedSlots;
            _stashInfo.text = after == 0 ? "Everything is safely stored." : $"Stored {before - after} stacks. The stash is full!";
        }

        // ------------------------------------------------------------ Refresh

        void Refresh()
        {
            var p = Profile;
            if (p == null) return;
            if (_mode == Mode.Bag)
            {
                _bagFooter.text = $"{p.RunBag.UsedSlots}/{p.RunBag.Size} slots used     Bag value: {p.RunBag.TotalValue} coins     Coins: {p.Coins}\n" +
                    $"Weapon: {(p.EquippedWeapon != null ? p.EquippedWeapon.DisplayName + " (equipped gear is never lost)" : "forged sword")}";
                var stack = SelectedStack;
                _detailRoot.SetActive(stack != null);
                _emptyDetail.SetActive(stack == null);
                bool weaponSelected = stack != null && stack.Item.IsWeapon;
                bool canUnequip = stack == null && p.EquippedWeapon != null;
                _equipButton.SetActive(weaponSelected || canUnequip);
                _equipLabel.text = weaponSelected ? $"Equip {stack.Item.DisplayName}" : canUnequip ? $"Unequip {p.EquippedWeapon.DisplayName}" : "";
                if (stack != null)
                {
                    var item = stack.Item;
                    _detailIcon.sprite = ItemIcons.Get(item);
                    _detailName.text = item.DisplayName;
                    _detailName.color = RarityInfo.UiColor(item.Rarity);
                    _detailInfo.text = $"{item.Rarity} {item.Category}\nSells for {item.SellValue} coins each  (x{stack.Count} = {stack.TotalValue})";
                    _detailDesc.text = item.Description;
                    _moveLabel.text = _selGrid.Inventory == p.Pouch ? "Move to Bag" : "Move to Pouch";
                    _discardLabel.text = _discardArmed ? "Confirm?" : "Discard";
                }
            }
            else
            {
                _stashFooter.text = $"Stash: {p.Stash.UsedSlots}/{p.Stash.Size} slots     Stash value: {p.Stash.TotalValue} coins     Coins: {p.Coins}";
            }
        }
    }
}
