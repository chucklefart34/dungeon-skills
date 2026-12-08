using System.Collections.Generic;
using System.Text;
using DungeonSkills.Core;
using DungeonSkills.Input;
using DungeonSkills.Items;
using DungeonSkills.Player;
using UnityEngine;
using UnityEngine.UI;

namespace DungeonSkills.UI
{
    /// <summary>
    /// The Forge crafting station. Pick a recipe (weapons, armour, charms, tools), pay coins
    /// and materials (Stash first, then your bag), then play the rhythm minigame: your accuracy
    /// sets the item's star rating. The Reforge tab rerolls prefixes on equipped gear.
    /// </summary>
    public class ForgePanel : MonoBehaviour
    {
        public static ForgePanel Instance { get; private set; }
        public bool IsOpen => _root != null && _root.activeSelf;

        enum Tab { Weapons, Armour, Charms, Tools, Reforge }

        class RecipeRow
        {
            public Recipe Recipe;
            public GameObject Go;
            public Image Bg, Icon;
            public Text Name, Sub;
        }

        class ReforgeRow
        {
            public int Index;
            public Image Icon;
            public Text Text, Label;
            public UnityEngine.UI.Button Button;
        }

        GameObject _root, _craftRoot, _reforgeRoot;
        RectTransform _listContent;
        Text _coins;
        readonly List<(Tab tab, Image img)> _tabs = new List<(Tab, Image)>();
        readonly List<RecipeRow> _rows = new List<RecipeRow>();
        readonly List<ReforgeRow> _reforgeRows = new List<ReforgeRow>();
        Tab _tab = Tab.Weapons;
        Recipe _selected;
        int _openedFrame;
        float _refreshTimer;
        bool _rhythmWasOpen;
        static readonly System.Random Rng = new System.Random();

        // Detail card.
        Image _dIcon, _dFrame;
        Text _dName, _dType, _dStats, _dMats, _dButtonLabel, _dNote;
        UnityEngine.UI.Button _dButton;
        RhythmForge _rhythm;

        static readonly Color TabNormal = new Color(0.2f, 0.16f, 0.17f, 1f);
        static readonly Color TabSelected = new Color(0.55f, 0.33f, 0.2f, 1f);
        static readonly Color RowNormal = new Color(0.1f, 0.085f, 0.1f, 1f);
        static readonly Color RowSelected = new Color(0.3f, 0.2f, 0.15f, 1f);

        PlayerProfile Profile => PlayerProfile.Current;

        public static ForgePanel Create(Transform canvas)
        {
            var root = UiFactory.Stretch("ForgePanel", canvas);
            var panel = root.gameObject.AddComponent<ForgePanel>();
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

            var w = UiFactory.Window(safe, "ForgeWindow", new Vector2(1700f, 960f), "FORGE", ItemIcons.Ui(UiIcon.Craft), Theme.Forge, Close, out _);
            var coinRt = UiFactory.MakeRect("Coins", w, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-90f, -12f), new Vector2(360f, 52f));
            UiFactory.Icon(coinRt, ItemIcons.CoinIcon, new Vector2(1f, 0.5f), new Vector2(-22f, 0f), 44f);
            var coinTextRt = UiFactory.Stretch("CoinText", coinRt);
            coinTextRt.offsetMax = new Vector2(-54f, 0f);
            _coins = UiFactory.Label(coinTextRt, "CoinText", "", 32, TextAnchor.MiddleRight, Theme.Gold);

            // Tabs down the left side.
            var tabs = new[] { Tab.Weapons, Tab.Armour, Tab.Charms, Tab.Tools, Tab.Reforge };
            for (int i = 0; i < tabs.Length; i++)
            {
                var tab = tabs[i];
                var icon = tab == Tab.Reforge ? ItemIcons.Ui(UiIcon.Star) : ItemIcons.Ui(Recipes.CategoryIcon((RecipeCategory)(int)tab));
                var b = UiFactory.Button(w, tab.ToString(), new Vector2(0f, 1f), new Vector2(26f, -100f - i * 92f), new Vector2(250f, 80f), TabNormal,
                    () => SetTab(tab), out _, icon, 28);
                _tabs.Add((tab, b.GetComponent<Image>()));
            }
            UiFactory.TextAt(w, "Materials come from your <b>Stash</b> first, then your bag.\n\nYour rhythm on the anvil decides the <color=#ffcf4a>star rating</color> (stats x0.75 to x1.30).",
                new Vector2(26f, -580f), new Vector2(250f, 340f), 21, Theme.Muted);

            // ---------------- Craft tab: recipe list + detail card.
            _craftRoot = UiFactory.Stretch("Craft", w).gameObject;
            var listCard = UiFactory.Card(_craftRoot.transform, "List", new Vector2(300f, -100f), new Vector2(560f, 836f));
            _listContent = ScrollList(listCard, new Vector2(10f, 10f));

            var detail = UiFactory.Card(_craftRoot.transform, "Detail", new Vector2(880f, -100f), new Vector2(790f, 836f));
            var frameRt = UiFactory.MakeRect("IconFrame", detail, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -28f), new Vector2(150f, 150f));
            _dFrame = UiFactory.MakeImage(frameRt, "IconFrame", Color.white);
            var frameInner = UiFactory.Stretch("Inner", frameRt);
            frameInner.offsetMin = new Vector2(5f, 5f);
            frameInner.offsetMax = new Vector2(-5f, -5f);
            UiFactory.MakeImage(frameInner, "IconInner", new Color(0.12f, 0.1f, 0.15f, 1f));
            _dIcon = UiFactory.Icon(frameRt, null, new Vector2(0.5f, 0.5f), Vector2.zero, 120f);
            _dName = UiFactory.TextAt(detail, "", new Vector2(200f, -34f), new Vector2(570f, 50f), 38, Color.white);
            _dType = UiFactory.TextAt(detail, "", new Vector2(200f, -90f), new Vector2(570f, 96f), 22, Theme.Muted);
            FitText(_dType, 14);
            UiFactory.TextAt(detail, "STATS BY QUALITY", new Vector2(28f, -198f), new Vector2(740f, 30f), 22, Theme.Muted);
            _dStats = UiFactory.TextAt(detail, "", new Vector2(28f, -230f), new Vector2(740f, 236f), 24, Color.white);
            FitText(_dStats, 15);
            UiFactory.TextAt(detail, "COST", new Vector2(28f, -472f), new Vector2(740f, 30f), 22, Theme.Muted);
            _dMats = UiFactory.TextAt(detail, "", new Vector2(28f, -504f), new Vector2(740f, 148f), 26, Color.white);
            FitText(_dMats, 16);
            _dNote = UiFactory.TextAt(detail, "", new Vector2(28f, -656f), new Vector2(740f, 54f), 21, Theme.Muted);
            FitText(_dNote, 14);
            _dButton = UiFactory.Button(detail, "Forge", new Vector2(0.5f, 0f), new Vector2(0f, 22f), new Vector2(560f, 92f), Theme.Good, OnForge, out _dButtonLabel,
                ItemIcons.Ui(UiIcon.Craft), 34);

            // ---------------- Reforge tab.
            _reforgeRoot = UiFactory.Stretch("Reforge", w).gameObject;
            var rCard = UiFactory.Card(_reforgeRoot.transform, "ReforgeList", new Vector2(300f, -100f), new Vector2(1370f, 836f));
            UiFactory.TextAt(rCard, "Reroll the random prefix on your equipped gear. Rarer items cost more, but their prefixes give bigger bonuses. Stars are kept.",
                new Vector2(24f, -18f), new Vector2(1320f, 60f), 22, Theme.Muted);
            for (int i = 0; i < PlayerProfile.EquipmentSlots.Length; i++)
            {
                int index = i;
                var rt = UiFactory.Card(rCard, "Row", new Vector2(20f, -80f - i * 94f), new Vector2(1330f, 86f), RowNormal);
                var row = new ReforgeRow { Index = index };
                row.Icon = UiFactory.Icon(rt, null, new Vector2(0f, 0.5f), new Vector2(50f, 0f), 64f);
                row.Text = UiFactory.TextAt(rt, "", new Vector2(100f, -10f), new Vector2(950f, 70f), 22, Color.white);
                row.Button = UiFactory.Button(rt, "Reforge", new Vector2(1f, 0.5f), new Vector2(-14f, 0f), new Vector2(270f, 66f), new Color(0.55f, 0.35f, 0.2f),
                    () => Reforge(index), out row.Label, ItemIcons.CoinIcon, 26);
                _reforgeRows.Add(row);
            }

            _rhythm = RhythmForge.Create(root);
            SetTab(Tab.Weapons);
            _root.SetActive(false);
        }

        /// <summary>Shrinks text to fit its box instead of spilling over other elements.</summary>
        static void FitText(Text t, int minSize)
        {
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = minSize;
            t.resizeTextMaxSize = t.fontSize;
        }

        /// <summary>A vertical scrolling list inside a card. Returns the content rect to add rows to.</summary>
        static RectTransform ScrollList(RectTransform card, Vector2 padding)
        {
            var view = UiFactory.Stretch("Viewport", card);
            view.offsetMin = padding;
            view.offsetMax = -padding;
            view.gameObject.AddComponent<RectMask2D>();
            var hit = view.gameObject.AddComponent<Image>();
            hit.color = new Color(0f, 0f, 0f, 0f);
            var content = UiFactory.MakeRect("Content", view, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 0f));
            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 8f;
            layout.childControlHeight = false;
            layout.childControlWidth = true;
            layout.childForceExpandHeight = false;
            var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = card.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = view;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 40f;
            return content;
        }

        void SetTab(Tab tab)
        {
            _tab = tab;
            foreach (var (t, img) in _tabs) img.color = t == tab ? TabSelected : TabNormal;
            bool reforge = tab == Tab.Reforge;
            _craftRoot.SetActive(!reforge);
            _reforgeRoot.SetActive(reforge);
            if (!reforge) BuildList((RecipeCategory)(int)tab);
            Refresh();
        }

        void BuildList(RecipeCategory cat)
        {
            foreach (var r in _rows) Destroy(r.Go);
            _rows.Clear();
            _selected = null;
            foreach (var recipe in Recipes.In(cat))
            {
                var rec = recipe;
                var item = recipe.Result;
                if (item == null) continue;
                var rt = UiFactory.MakeRect("Recipe", _listContent, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 92f));
                var bg = UiFactory.MakeImage(rt, "RecipeRow", RowNormal, null, true);
                var b = rt.gameObject.AddComponent<UnityEngine.UI.Button>();
                b.targetGraphic = bg;
                b.onClick.AddListener(() => Select(rec));
                var fx = rt.gameObject.AddComponent<ButtonFx>();
                fx.HoverScale = 1.015f;
                var row = new RecipeRow { Recipe = recipe, Go = rt.gameObject, Bg = bg };
                row.Icon = UiFactory.Icon(rt, ItemIcons.Get(item), new Vector2(0f, 0.5f), new Vector2(50f, 0f), 64f);
                row.Name = UiFactory.TextAt(rt, item.DisplayName, new Vector2(96f, -12f), new Vector2(430f, 40f), 28, RarityInfo.UiColor(item.Rarity));
                row.Sub = UiFactory.TextAt(rt, "", new Vector2(96f, -50f), new Vector2(430f, 34f), 20, Theme.Muted);
                _rows.Add(row);
            }
            if (_rows.Count > 0) Select(_rows[0].Recipe, false);
        }

        void Select(Recipe recipe) => Select(recipe, true);

        void Select(Recipe recipe, bool sound)
        {
            _selected = recipe;
            Refresh();
        }

        // ------------------------------------------------------------ Open / close

        public void Open()
        {
            if (Profile == null) return;
            _openedFrame = Time.frameCount;
            _root.SetActive(true);
            _root.transform.SetAsLastSibling();
            GameInput.UIBlocking = true;
            SetTab(_tab);
        }

        public void Close()
        {
            if (_rhythm != null && _rhythm.IsOpen) return;   // finish (or abort) the forging first
            _root.SetActive(false);
            GameInput.UIBlocking = false;
            GameInput.UIClosedFrame = Time.frameCount;
        }

        void Update()
        {
            if (!IsOpen || Time.frameCount == _openedFrame) return;
            bool rhythmOpen = _rhythm.IsOpen;
            if (rhythmOpen || _rhythmWasOpen) { _rhythmWasOpen = rhythmOpen; return; }
            if (GameInput.CancelPressed) { Close(); return; }
            _refreshTimer -= Time.unscaledDeltaTime;
            if (_refreshTimer <= 0f) { _refreshTimer = 0.25f; Refresh(); }
        }

        // ------------------------------------------------------------ Actions

        void OnForge()
        {
            var p = Profile;
            var recipe = _selected;
            if (recipe == null) return;
            if (!Progression.Collections.RecipeUnlocked(recipe, p, out string lockReason))
            {
                Sfx.Play(SfxId.Error);
                Hud.Instance?.Toast(lockReason, 2.5f);
                return;
            }
            if (!p.HasRoomForGear)
            {
                Sfx.Play(SfxId.Error);
                Hud.Instance?.Toast("Your Stash and bag are full!", 2f);
                return;
            }
            if (!p.PayFor(recipe))
            {
                Sfx.Play(SfxId.Error);
                return;
            }
            Sfx.Play(SfxId.Equip);
            _rhythm.Play(recipe, stars => Complete(recipe, stars));
        }

        void Complete(Recipe recipe, int stars)
        {
            var item = recipe.Result;
            var stack = new ItemStack(item, 1, Prefix.Roll(item, Rng), stars);
            Profile.GiveCrafted(stack);
            Profile.NotifyUpgradesChanged();
            Hud.Instance?.PickupFeed($"Forged {stack.NameWithStars}!", RarityInfo.UiColor(item.Rarity), ItemIcons.Get(item));
            if (stars >= 5) Hud.Instance?.Toast($"<color=#ffcf4a>MASTERWORK!</color>  {stack.Name} {StarRating.Text(stars)}", 3f);
            if (PlayerController.Instance != null)
                Combat.Shard.Burst(PlayerController.Instance.transform.position + Vector3.up, stars >= 4 ? Visual.PaletteColor.Gold : Visual.PaletteColor.Ember, 8 + stars * 4, 4f);
            Refresh();
        }

        void Reforge(int index)
        {
            var p = Profile;
            var stack = p.Equipment[index];
            if (stack == null) return;
            int cost = Prefix.ReforgeCost(stack.Item.Rarity);
            if (!p.TrySpend(cost)) { Sfx.Play(SfxId.Error); return; }
            string old = stack.PrefixData != null ? stack.PrefixData.Name : "None";
            string next;
            int guard = 0;
            do next = Prefix.Roll(stack.Item, Rng); while (next == stack.Prefix && guard++ < 10);
            stack.Prefix = next;
            p.Equipment.Set(index, stack);
            p.NotifyEquipmentChanged();
            Sfx.Play(SfxId.Mine, 0.8f, 1.3f);
            Hud.Instance?.PickupFeed($"Reforged: {old} → {stack.PrefixData?.Name}", new Color(1f, 0.75f, 0.4f), ItemIcons.Get(stack.Item));
            if (PlayerController.Instance != null)
                Combat.Shard.Burst(PlayerController.Instance.transform.position + Vector3.up, Visual.PaletteColor.Ember, 10, 4f);
            Refresh();
        }

        // ------------------------------------------------------------ Refresh

        void Refresh()
        {
            var p = Profile;
            if (p == null) return;
            _coins.text = $"{p.Coins:N0}";

            if (_tab == Tab.Reforge)
            {
                RefreshReforge(p);
                return;
            }

            foreach (var row in _rows)
            {
                bool unlocked = Progression.Collections.RecipeUnlocked(row.Recipe, p, out _);
                bool afford = unlocked && p.CanAfford(row.Recipe);
                row.Bg.color = row.Recipe == _selected ? RowSelected : RowNormal;
                var item = row.Recipe.Result;
                row.Sub.text = (!unlocked ? "<color=#b9a8ff>Locked (collection)</color>" : afford ? "<color=#9be38a>Can forge</color>" : "<color=#ff8f80>Missing materials</color>") +
                               $"   <color=#8a8698>{item.Rarity} {item.TypeName.ToLowerInvariant()}</color>";
                row.Icon.color = afford ? Color.white : new Color(1f, 1f, 1f, 0.55f);
            }

            var r = _selected;
            if (r == null) return;
            var it = r.Result;
            _dIcon.sprite = ItemIcons.Get(it);
            _dFrame.color = RarityInfo.UiColor(it.Rarity);
            _dName.text = it.DisplayName;
            _dName.color = RarityInfo.UiColor(it.Rarity);
            string set = !string.IsNullOrEmpty(it.SetId) && ArmorSet.Get(it.SetId) != null ? $"\n<color=#ffd36b>Set: {ArmorSet.Get(it.SetId).BonusText}</color>" : "";
            _dType.text = $"<color=#{RarityInfo.Hex(it.Rarity)}><b>{it.Rarity.ToString().ToUpperInvariant()} {it.TypeName}</b></color>   {it.Description}{set}";
            _dStats.text = StatsByStars(it, p);

            var sb = new StringBuilder();
            sb.Append(p.Coins >= r.Coins ? $"<color=#9be38a>{r.Coins} coins</color>" : $"<color=#ff8f80>{r.Coins} coins</color>  <color=#8a8698>(have {p.Coins})</color>");
            foreach (var m in r.Materials)
            {
                var mi = m.Item;
                if (mi == null) continue;
                int owned = p.Owned(mi);
                sb.Append('\n').Append(owned >= m.Count
                    ? $"<color=#9be38a>•</color> {mi.DisplayName}  <color=#9be38a>{owned}/{m.Count}</color>"
                    : $"<color=#ff8f80>•</color> {mi.DisplayName}  <color=#ff8f80>{owned}/{m.Count}</color>");
            }
            _dMats.text = sb.ToString();

            int owns = 0;
            foreach (var inv in new[] { p.Stash, p.RunBag, p.Pouch, p.Equipment })
                foreach (var s in inv.Stacks) if (s.Item == it) owns++;
            _dNote.text = owns > 0 ? $"You own {owns}. Notes: {14 + (int)it.Rarity * 5} on the anvil." : $"Notes on the anvil: {14 + (int)it.Rarity * 5}. Harder for rarer items.";

            bool recipeUnlocked = Progression.Collections.RecipeUnlocked(r, p, out string why);
            bool can = recipeUnlocked && p.CanAfford(r) && p.HasRoomForGear;
            _dButton.GetComponent<Image>().color = can ? Theme.Good : Theme.Disabled;
            _dButtonLabel.text = !recipeUnlocked ? "Locked" : can ? "Forge" : !p.HasRoomForGear ? "No room" : "Need materials";
            if (!recipeUnlocked) _dNote.text = $"<color=#b9a8ff>{why}</color>";
        }

        /// <summary>Stat lines at 1, 3 and 5 stars, plus a comparison with what's equipped in that slot.</summary>
        static string StatsByStars(ItemDefinition it, PlayerProfile p)
        {
            if (it.Stats == null || it.Stats.IsEmpty) return "<color=#8a8698>No stats.</color>";
            ItemStack equipped = null;
            for (int i = 0; i < PlayerProfile.EquipmentSlots.Length; i++)
                if (PlayerProfile.EquipmentSlots[i] == it.Slot && p.Equipment[i] != null) { equipped = p.Equipment[i]; break; }
            var sb = new StringBuilder();
            foreach (var t in StatBlock.Order)
            {
                float v = it.Stats.Get(t);
                if (v == 0f) continue;
                string pct = StatBlock.IsPercent(t) ? "%" : "";
                float lo = v * StarRating.Multiplier(1), mid = v * StarRating.Multiplier(3), hi = v * StarRating.Multiplier(5);
                sb.Append($"{StatBlock.Name(t)}:  <color=#{StatBlock.Hex(t)}>{lo:0.#}{pct}</color> <color=#5a5566>/</color> <color=#{StatBlock.Hex(t)}><b>{mid:0.#}{pct}</b></color> <color=#5a5566>/</color> <color=#{StatBlock.Hex(t)}>{hi:0.#}{pct}</color>");
                if (equipped != null)
                {
                    float cur = equipped.StarStats.Get(t);
                    float diff = mid - cur;
                    if (Mathf.Abs(diff) >= 0.05f)
                        sb.Append(diff > 0 ? $"   <color=#9be38a>+{diff:0.#}</color>" : $"   <color=#ff8f80>-{-diff:0.#}</color>");
                }
                sb.Append('\n');
            }
            sb.Append($"<size=19><color=#8a8698>1★ / 3★ / 5★{(equipped != null ? $"    (+/- is 3★ vs your {equipped.Name})" : "")}</color></size>");
            return sb.ToString();
        }

        void RefreshReforge(PlayerProfile p)
        {
            foreach (var row in _reforgeRows)
            {
                var stack = p.Equipment[row.Index];
                string slot = PlayerProfile.EquipmentSlotNames[row.Index];
                if (stack == null)
                {
                    row.Icon.enabled = false;
                    row.Text.text = $"<color=#8890a0>{slot}: empty</color>";
                    row.Button.gameObject.SetActive(false);
                    continue;
                }
                row.Icon.enabled = true;
                row.Icon.sprite = ItemIcons.Get(stack.Item);
                var prefix = stack.PrefixData;
                string bonus = prefix != null ? StatBlock.Lines(null, prefix.ScaledFor(stack.Item.Rarity), "").Replace("\n", "   ") : "";
                row.Text.text = $"<color=#8a8698>{slot}:</color> <color=#{RarityInfo.Hex(stack.Item.Rarity)}><b>{stack.Name}</b></color> {StarRating.Text(stack.Stars)}\n" +
                                $"<size=19>{(bonus.Length > 0 ? bonus : "<color=#8a8698>No prefix bonus</color>")}</size>";
                int cost = Prefix.ReforgeCost(stack.Item.Rarity);
                row.Button.gameObject.SetActive(true);
                row.Label.text = $"Reforge {cost}";
                row.Button.GetComponent<Image>().color = p.Coins >= cost ? new Color(0.55f, 0.35f, 0.2f) : Theme.Disabled;
            }
        }
    }
}
