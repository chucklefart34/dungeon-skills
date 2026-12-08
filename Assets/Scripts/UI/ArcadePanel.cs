using System.Collections.Generic;
using DungeonSkills.Arcade;
using DungeonSkills.Core;
using DungeonSkills.Input;
using DungeonSkills.Items;
using UnityEngine;
using UnityEngine.UI;

namespace DungeonSkills.UI
{
    /// <summary>
    /// The hub Arcade: a Cookie Clicker-style Gem Clicker, scratch-off cards, and the exchange
    /// that turns chips into coins (at a low rate) plus Rebirth for permanent Prestige Shards.
    /// </summary>
    public class ArcadePanel : MonoBehaviour
    {
        public static ArcadePanel Instance { get; private set; }
        public bool IsOpen => _root != null && _root.activeSelf;

        enum Tab { Clicker, Scratch, Exchange }

        class UpgradeRow
        {
            public int Index;
            public Text Title, Cost;
            public Image Button;
        }

        class CardTier
        {
            public string Name;
            public double Cost;
            public Color Color;
            public bool CanEgg;
        }

        static readonly CardTier[] Cards =
        {
            new CardTier { Name = "Bronze", Cost = 250, Color = new Color(0.72f, 0.45f, 0.25f) },
            new CardTier { Name = "Silver", Cost = 10000, Color = new Color(0.62f, 0.66f, 0.74f) },
            new CardTier { Name = "Gold", Cost = 400000, Color = new Color(0.9f, 0.72f, 0.2f), CanEgg = true },
        };

        // Symbols: 0 coin x2, 1 gem x3, 2 clover x5, 3 star x20, 4 chest x100, 5 golden egg.
        static readonly UiIcon[] SymbolIcons = { UiIcon.Coin, UiIcon.Arcade, UiIcon.MagicFind, UiIcon.Star, UiIcon.Treasure, UiIcon.Pet };
        static readonly double[] SymbolMult = { 2, 3, 5, 20, 100, 0 };
        static readonly string[] SymbolNames = { "Coins", "Gems", "Clovers", "Stars", "Chests", "Golden Egg" };

        GameObject _root, _clickerRoot, _scratchRoot, _exchangeRoot;
        readonly List<(Tab tab, Image img)> _tabs = new List<(Tab, Image)>();
        Text _chips, _rate, _clickInfo, _scratchResult, _exchangeInfo, _rebirthInfo;
        RectTransform _gem, _floatRoot;
        readonly List<UpgradeRow> _upgrades = new List<UpgradeRow>();
        readonly List<(Text t, float age)> _floaters = new List<(Text, float)>();
        float _gemSquish;
        Tab _tab;
        int _openedFrame;
        float _refresh;

        // Scratch state.
        readonly ScratchCell[] _cells = new ScratchCell[9];
        readonly Image[] _cellIcons = new Image[9];
        readonly int[] _grid = new int[9];
        int _winSymbol = -1, _cardTier = -1;
        bool _cardActive, _cardPaid;
        static readonly System.Random Rng = new System.Random();

        ArcadeState A => PlayerProfile.Current.ArcadeData;

        public static ArcadePanel Create(Transform canvas)
        {
            var root = UiFactory.Stretch("ArcadePanel", canvas);
            var p = root.gameObject.AddComponent<ArcadePanel>();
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
            var w = UiFactory.Window(safe, "ArcadeWindow", new Vector2(1700f, 960f), "ARCADE", ItemIcons.Ui(UiIcon.Arcade), new Color(0.42f, 0.2f, 0.42f, 1f), Close, out _);

            // Chip counter in the header.
            var chipRt = UiFactory.MakeRect("Chips", w, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-90f, -8f), new Vector2(520f, 60f));
            UiFactory.Icon(chipRt, ItemIcons.Ui(UiIcon.Chip), new Vector2(1f, 0.5f), new Vector2(-24f, 0f), 46f);
            var chipText = UiFactory.Stretch("ChipText", chipRt);
            chipText.offsetMax = new Vector2(-56f, 0f);
            _chips = UiFactory.Label(chipText, "ChipText", "", 34, TextAnchor.MiddleRight, new Color(0.85f, 0.7f, 1f));
            _chips.supportRichText = true;

            var tabs = new[] { (Tab.Clicker, "Gem Clicker", UiIcon.Arcade), (Tab.Scratch, "Scratch-offs", UiIcon.Star), (Tab.Exchange, "Exchange", UiIcon.Coin) };
            for (int i = 0; i < tabs.Length; i++)
            {
                var (tab, label, icon) = tabs[i];
                var b = UiFactory.Button(w, label, new Vector2(0f, 1f), new Vector2(26f, -100f - i * 92f), new Vector2(260f, 80f), Theme.CardLight, () => SetTab(tab), out _, ItemIcons.Ui(icon), 26);
                _tabs.Add((tab, b.GetComponent<Image>()));
            }
            _rate = UiFactory.Fit(UiFactory.TextAt(w, "", new Vector2(26f, -400f), new Vector2(260f, 520f), 20, Theme.Muted), 12);

            BuildClicker(w);
            BuildScratch(w);
            BuildExchange(w);
            SetTab(Tab.Clicker);
            _root.SetActive(false);
        }

        // ------------------------------------------------------------ Clicker

        void BuildClicker(RectTransform w)
        {
            _clickerRoot = UiFactory.Stretch("Clicker", w).gameObject;
            var area = UiFactory.Card(_clickerRoot.transform, "GemArea", new Vector2(310f, -100f), new Vector2(620f, 836f), new Color(0.1f, 0.06f, 0.12f, 1f));
            var gem = UiFactory.MakeRect("Gem", area, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 40f), new Vector2(380f, 380f));
            var glow = UiFactory.MakeRect("Glow", gem, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(520f, 520f));
            var glowImg = glow.gameObject.AddComponent<Image>();
            glowImg.sprite = UiFactory.SoftGlow;
            glowImg.type = Image.Type.Sliced;
            glowImg.color = new Color(1f, 0.4f, 0.85f, 0.35f);
            glowImg.raycastTarget = false;
            var img = gem.gameObject.AddComponent<Image>();
            img.sprite = ItemIcons.Ui(UiIcon.Arcade);
            img.preserveAspect = true;
            var press = gem.gameObject.AddComponent<PressButton>();
            press.OnPress = ClickGem;
            _gem = gem;
            _floatRoot = UiFactory.Stretch("Floats", area);
            _clickInfo = UiFactory.TextAt(area, "", new Vector2(0f, -720f), new Vector2(620f, 100f), 26, Color.white, TextAnchor.UpperCenter);

            var listCard = UiFactory.Card(_clickerRoot.transform, "Upgrades", new Vector2(950f, -100f), new Vector2(724f, 836f));
            var list = UiFactory.ScrollList(listCard, new Vector2(10f, 10f));
            for (int i = 0; i < ArcadeState.Upgrades.Length; i++)
            {
                int index = i;
                var (rt, bg) = UiFactory.ListRow(list, 84f, new Color(0.13f, 0.1f, 0.16f, 1f), () => Buy(index));
                var row = new UpgradeRow { Index = i, Button = bg };
                row.Title = UiFactory.TextAt(rt, "", new Vector2(20f, -10f), new Vector2(470f, 66f), 23, Color.white);
                row.Cost = UiFactory.TextAt(rt, "", new Vector2(480f, -24f), new Vector2(200f, 40f), 24, new Color(0.85f, 0.7f, 1f), TextAnchor.UpperRight);
                _upgrades.Add(row);
            }
        }

        void ClickGem()
        {
            if (!IsOpen) return;
            double gain = A.ClickPower;
            A.Earn(gain);
            _gemSquish = 1f;
            Sfx.Play(SfxId.Mine, 0.45f, 1.4f + Random.Range(0f, 0.3f));
            // Floating "+N".
            var rt = UiFactory.MakeRect("Float", _floatRoot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(Random.Range(-140f, 140f), Random.Range(40f, 160f)), new Vector2(300f, 60f));
            var t = UiFactory.Label(rt, "FloatText", "+" + ArcadeState.Format(gain), 36, TextAnchor.MiddleCenter, new Color(0.95f, 0.8f, 1f));
            _floaters.Add((t, 0f));
        }

        void Buy(int i)
        {
            if (A.Buy(i))
            {
                Sfx.Play(SfxId.Coin, 0.7f, 1.2f);
                RefreshNow();
            }
            else Sfx.Play(SfxId.Error, 0.6f);
        }

        // ------------------------------------------------------------ Scratch-offs

        void BuildScratch(RectTransform w)
        {
            _scratchRoot = UiFactory.Stretch("Scratch", w).gameObject;
            var buy = UiFactory.Card(_scratchRoot.transform, "Cards", new Vector2(310f, -100f), new Vector2(520f, 836f));
            UiFactory.TextAt(buy, "BUY A CARD", new Vector2(20f, -18f), new Vector2(480f, 30f), 22, Theme.Muted);
            for (int i = 0; i < Cards.Length; i++)
            {
                int tier = i;
                var c = Cards[i];
                string top = c.CanEgg ? "3 eggs = Golden Egg!" : $"Top prize x100";
                UiFactory.Button(buy, $"{c.Name}  <size=22>{ArcadeState.Format(c.Cost)} chips</size>\n<size=18>{top}</size>", new Vector2(0.5f, 1f), new Vector2(0f, -60f - i * 130f),
                    new Vector2(480f, 116f), c.Color * 0.8f, () => BuyCard(tier), out _, ItemIcons.Ui(UiIcon.Star), 30);
            }
            UiFactory.TextAt(buy, "Match <b>three</b> of a symbol to win:\nCoins x2   Gems x3   Clovers x5\nStars x20   Chests x100\n\nDrag or tap over the silver to scratch.",
                new Vector2(20f, -470f), new Vector2(480f, 260f), 22, Theme.Muted);

            var card = UiFactory.Card(_scratchRoot.transform, "Card", new Vector2(850f, -100f), new Vector2(824f, 836f), new Color(0.16f, 0.13f, 0.08f, 1f));
            const float cell = 190f, gap = 16f;
            for (int i = 0; i < 9; i++)
            {
                int x = i % 3, y = i / 3;
                var rt = UiFactory.MakeRect("Cell", card, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2((x - 1) * (cell + gap), -60f - y * (cell + gap)), new Vector2(cell, cell));
                UiFactory.MakeImage(rt, "CellBg", new Color(0.97f, 0.93f, 0.82f, 1f), null, true);
                _cellIcons[i] = UiFactory.Icon(rt, null, new Vector2(0.5f, 0.5f), Vector2.zero, 130f);
                var cover = UiFactory.Stretch("Cover", rt);
                var coverImg = UiFactory.MakeImage(cover, "Cover", new Color(0.72f, 0.72f, 0.78f, 1f));
                UiFactory.Icon(cover, ItemIcons.Ui(UiIcon.Star), new Vector2(0.5f, 0.5f), Vector2.zero, 60f).color = new Color(1f, 1f, 1f, 0.35f);
                var sc = rt.gameObject.AddComponent<ScratchCell>();
                sc.Cover = coverImg;
                sc.OnRevealed = OnCellRevealed;
                _cells[i] = sc;
            }
            _scratchResult = UiFactory.TextAt(card, "", new Vector2(20f, -680f), new Vector2(784f, 60f), 30, Color.white, TextAnchor.UpperCenter);
            UiFactory.Button(card, "Reveal all", new Vector2(0.5f, 0f), new Vector2(0f, 24f), new Vector2(320f, 70f), Theme.CardLight, RevealAll, out _, null, 26);
            foreach (var c in _cells) c.Reveal();
            for (int i = 0; i < 9; i++) _cellIcons[i].enabled = false;
        }

        void BuyCard(int tier)
        {
            if (_cardActive) { Hud.Instance?.Toast("Finish scratching your current card first!", 1.5f); return; }
            var c = Cards[tier];
            if (!A.Spend(c.Cost)) { Sfx.Play(SfxId.Error); return; }
            Sfx.Play(SfxId.Open, 0.8f, 1.2f);
            _cardTier = tier;
            _cardActive = true;
            _cardPaid = false;
            GenerateCard(c);
            for (int i = 0; i < 9; i++)
            {
                _cells[i].ResetCell();
                _cellIcons[i].enabled = true;
                _cellIcons[i].sprite = ItemIcons.Ui(SymbolIcons[_grid[i]]);
            }
            _scratchResult.text = $"<color=#a8a0b8>{c.Name} card: scratch all nine squares.</color>";
            A.CardsScratched++;
        }

        /// <summary>Decide the prize first, then lay out a grid where only the winning symbol appears three times.</summary>
        void GenerateCard(CardTier card)
        {
            double r = Rng.NextDouble();
            // Chances: x2 18%, x3 7%, x5 3%, x20 1%, x100 0.2%, egg 0.4% (gold only).
            _winSymbol = -1;
            if (card.CanEgg && r < 0.004) _winSymbol = 5;
            else
            {
                r = Rng.NextDouble();
                if (r < 0.002) _winSymbol = 4;
                else if (r < 0.012) _winSymbol = 3;
                else if (r < 0.042) _winSymbol = 2;
                else if (r < 0.112) _winSymbol = 1;
                else if (r < 0.292) _winSymbol = 0;
            }
            var counts = new int[SymbolIcons.Length];
            var cells = new List<int>();
            if (_winSymbol >= 0) { for (int i = 0; i < 3; i++) cells.Add(_winSymbol); counts[_winSymbol] = 3; }
            int symbols = card.CanEgg ? SymbolIcons.Length : SymbolIcons.Length - 1;
            while (cells.Count < 9)
            {
                int s = Rng.Next(symbols);
                if (s == _winSymbol || counts[s] >= 2) continue;
                counts[s]++;
                cells.Add(s);
            }
            // Shuffle.
            for (int i = cells.Count - 1; i > 0; i--)
            {
                int j = Rng.Next(i + 1);
                (cells[i], cells[j]) = (cells[j], cells[i]);
            }
            for (int i = 0; i < 9; i++) _grid[i] = cells[i];
        }

        void OnCellRevealed()
        {
            if (!_cardActive || _cardPaid) return;
            foreach (var c in _cells) if (!c.Revealed) return;
            _cardPaid = true;
            _cardActive = false;
            var card = Cards[_cardTier];
            if (_winSymbol < 0)
            {
                _scratchResult.text = "<color=#a8a0b8>No match this time.</color>";
                Sfx.Play(SfxId.NoteMiss, 0.6f);
                return;
            }
            if (_winSymbol == 5)
            {
                var egg = ItemDatabase.Get("pet_egg_golden");
                PlayerProfile.Current.GiveCrafted(new ItemStack(egg, 1));
                _scratchResult.text = "<color=#ffd36b><b>JACKPOT! A Golden Egg!</b></color> Hatch it in the Pets menu.";
                Sfx.Play(SfxId.RareDrop, 1f, 1f, 0f);
                return;
            }
            double win = card.Cost * SymbolMult[_winSymbol];
            A.Earn(win);
            if (win > A.BestScratchWin) A.BestScratchWin = win;
            _scratchResult.text = $"<color=#9be38a><b>Three {SymbolNames[_winSymbol]}! +{ArcadeState.Format(win)} chips</b></color>";
            Sfx.Play(_winSymbol >= 3 ? SfxId.RareDrop : SfxId.Coin, 1f, 1f, 0f);
        }

        void RevealAll()
        {
            if (!_cardActive) return;
            foreach (var c in _cells) c.Reveal();
        }

        // ------------------------------------------------------------ Exchange & rebirth

        void BuildExchange(RectTransform w)
        {
            _exchangeRoot = UiFactory.Stretch("Exchange", w).gameObject;
            var ex = UiFactory.Card(_exchangeRoot.transform, "Exchange", new Vector2(310f, -100f), new Vector2(660f, 836f));
            UiFactory.TextAt(ex, "CHIPS → COINS", new Vector2(24f, -20f), new Vector2(600f, 40f), 30, Theme.Gold);
            _exchangeInfo = UiFactory.TextAt(ex, "", new Vector2(24f, -70f), new Vector2(612f, 240f), 23, Color.white);
            float[] fractions = { 0.1f, 0.5f, 1f };
            string[] labels = { "Exchange 10%", "Exchange 50%", "Exchange all" };
            for (int i = 0; i < 3; i++)
            {
                float f = fractions[i];
                UiFactory.Button(ex, labels[i], new Vector2(0.5f, 1f), new Vector2(0f, -330f - i * 100f), new Vector2(480f, 84f), new Color(0.55f, 0.45f, 0.2f),
                    () => Exchange(f), out _, ItemIcons.CoinIcon, 28);
            }

            var rb = UiFactory.Card(_exchangeRoot.transform, "Rebirth", new Vector2(990f, -100f), new Vector2(684f, 836f));
            UiFactory.TextAt(rb, "REBIRTH", new Vector2(24f, -20f), new Vector2(600f, 40f), 30, new Color(0.85f, 0.7f, 1f));
            _rebirthInfo = UiFactory.TextAt(rb, "", new Vector2(24f, -70f), new Vector2(636f, 400f), 23, Color.white);
            UiFactory.Button(rb, "Rebirth", new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(480f, 90f), new Color(0.5f, 0.3f, 0.65f), AskRebirth, out _, ItemIcons.Ui(UiIcon.Chip), 30);
        }

        void Exchange(float fraction)
        {
            int coins = A.ExchangeToCoins(A.Chips * fraction);
            if (coins <= 0)
            {
                Sfx.Play(SfxId.Error);
                Hud.Instance?.Toast($"You need at least {ArcadeState.Format(ArcadeState.ChipsPerCoin)} chips for 1 coin.", 2f);
                return;
            }
            PlayerProfile.Current.AddCoins(coins);
            Sfx.Play(SfxId.Coin, 1f, 1f, 0f);
            Hud.Instance?.PickupFeed($"+{coins:N0} coins from the Arcade", Theme.Gold, ItemIcons.CoinIcon);
            RefreshNow();
        }

        void AskRebirth()
        {
            int gain = A.ShardsOnRebirth;
            if (gain <= 0)
            {
                Sfx.Play(SfxId.Error);
                Hud.Instance?.Toast($"Earn {ArcadeState.Format(ArcadeState.RebirthMinimum)} chips this life to rebirth.", 2f);
                return;
            }
            if (ModalDialog.Instance == null) return;
            ModalDialog.Instance.Show("REBIRTH?",
                $"Reset your chips and Gem Clicker upgrades for <color=#d6b8ff><b>{gain} Prestige Shards</b></color> (+{gain * 10}% production forever).\n\nCoins, items and everything outside the Arcade are kept.",
                () => { },
                new ModalDialog.Choice("Rebirth", ModalDialog.Primary, () =>
                {
                    A.Rebirth();
                    Sfx.Play(SfxId.LevelUp, 1f, 1f, 0f);
                    RefreshNow();
                }),
                new ModalDialog.Choice("Not yet", ModalDialog.Secondary, () => { }));
        }

        // ------------------------------------------------------------ Open / close / refresh

        public void Open()
        {
            if (PlayerProfile.Current == null) return;
            _openedFrame = Time.frameCount;
            _root.SetActive(true);
            _root.transform.SetAsLastSibling();
            GameInput.UIBlocking = true;
            SetTab(_tab);
        }

        public void Close()
        {
            _root.SetActive(false);
            GameInput.UIBlocking = false;
            GameInput.UIClosedFrame = Time.frameCount;
            Core.Autosaver.Instance?.MarkDirty();
        }

        void SetTab(Tab tab)
        {
            _tab = tab;
            foreach (var (t, img) in _tabs) img.color = t == tab ? new Color(0.55f, 0.3f, 0.55f) : Theme.CardLight;
            _clickerRoot.SetActive(tab == Tab.Clicker);
            _scratchRoot.SetActive(tab == Tab.Scratch);
            _exchangeRoot.SetActive(tab == Tab.Exchange);
            RefreshNow();
        }

        void Update()
        {
            if (!IsOpen) return;
            if (Time.frameCount != _openedFrame && GameInput.CancelPressed && (ModalDialog.Instance == null || !ModalDialog.Instance.IsOpen)) { Close(); return; }
            float dt = Time.unscaledDeltaTime;

            _gemSquish = Mathf.MoveTowards(_gemSquish, 0f, dt * 6f);
            float s = 1f - _gemSquish * 0.08f + Mathf.Sin(Time.unscaledTime * 2f) * 0.015f;
            _gem.localScale = new Vector3(s, s, 1f);
            _gem.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.unscaledTime * 1.3f) * 3f);

            for (int i = _floaters.Count - 1; i >= 0; i--)
            {
                var (t, age) = _floaters[i];
                age += dt;
                if (age > 0.9f || t == null)
                {
                    if (t != null) Destroy(t.transform.parent.gameObject);
                    _floaters.RemoveAt(i);
                    continue;
                }
                var rt = (RectTransform)t.transform.parent;
                rt.anchoredPosition += new Vector2(0f, 160f * dt);
                var c = t.color;
                c.a = 1f - age / 0.9f;
                t.color = c;
                _floaters[i] = (t, age);
            }

            _refresh -= dt;
            if (_refresh <= 0f) RefreshNow();
        }

        void RefreshNow()
        {
            _refresh = 0.2f;
            var a = A;
            _chips.text = $"{ArcadeState.Format(a.Chips)} <size=24>chips</size>";
            _rate.text = $"<b>{ArcadeState.Format(a.PerSecond)}</b> chips/s\n<b>{ArcadeState.Format(a.ClickPower)}</b> per click\n\n" +
                         $"Prestige Shards: <color=#d6b8ff><b>{a.Shards}</b></color> (+{a.Shards * 10}%)\nRebirths: {a.Rebirths}\n" +
                         $"Total earned: {ArcadeState.Format(a.TotalEarned)}\nCards scratched: {a.CardsScratched}\n\n" +
                         "<size=18>Producers keep working while the Arcade is closed, and at half speed (up to 8 h) while the game is closed.</size>";

            if (_tab == Tab.Clicker)
            {
                _clickInfo.text = "<color=#a8a0b8>Click the gem!</color>";
                foreach (var row in _upgrades)
                {
                    var u = ArcadeState.Upgrades[row.Index];
                    int lvl = a.Level(row.Index);
                    bool maxed = lvl >= u.MaxLevel;
                    double cost = a.Cost(row.Index);
                    bool afford = !maxed && a.Chips >= cost;
                    row.Title.text = $"<b>{u.Name}</b>  <color=#a8a0b8>Lv {lvl}</color>\n<size=19><color=#c8bcd8>{u.Description}</color></size>";
                    row.Cost.text = maxed ? "MAX" : ArcadeState.Format(cost);
                    row.Cost.color = afford ? new Color(0.6f, 1f, 0.6f) : new Color(1f, 0.55f, 0.5f);
                    row.Button.color = afford ? new Color(0.2f, 0.16f, 0.26f, 1f) : new Color(0.11f, 0.09f, 0.13f, 1f);
                }
            }
            else if (_tab == Tab.Exchange)
            {
                double coinsAll = System.Math.Floor(a.Chips / ArcadeState.ChipsPerCoin);
                _exchangeInfo.text = $"Rate: <b>{ArcadeState.Format(ArcadeState.ChipsPerCoin)} chips = 1 coin</b>\n\n" +
                                     $"You have {ArcadeState.Format(a.Chips)} chips, worth <color=#ffd36b><b>{coinsAll:N0} coins</b></color>.\n\n" +
                                     "<size=20><color=#a8a0b8>Or keep your chips here and spend them on upgrades and scratch cards.</color></size>";
                int gain = a.ShardsOnRebirth;
                _rebirthInfo.text = $"Reset chips and upgrades for permanent <color=#d6b8ff>Prestige Shards</color>. Each shard gives <b>+10%</b> to all chip production.\n\n" +
                                    $"Earned this life: {ArcadeState.Format(a.EarnedThisLife)}\n" +
                                    (gain > 0 ? $"Rebirth now for <color=#d6b8ff><b>{gain} shards</b></color>." : $"<color=#a8a0b8>Needs {ArcadeState.Format(ArcadeState.RebirthMinimum)} chips earned this life.</color>");
            }
        }
    }
}
