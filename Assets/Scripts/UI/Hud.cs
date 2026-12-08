using System.Collections.Generic;
using DungeonSkills.CameraRig;
using DungeonSkills.Combat;
using DungeonSkills.Input;
using DungeonSkills.Items;
using DungeonSkills.Enemies;
using DungeonSkills.Progression;
using DungeonSkills.Player;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DungeonSkills.UI
{
    /// <summary>
    /// On-screen HUD: health bar, interaction prompt, toasts, floating damage numbers,
    /// enemy health bars, and the touch controls (joystick + Attack / Dodge / Use) on mobile.
    /// Press F2 on PC to preview the touch controls.
    /// </summary>
    public class Hud : MonoBehaviour
    {
        public static Hud Instance { get; private set; }

        RectTransform _canvasRect, _worldLayer;
        Text _prompt, _toast, _hint, _hpText;
        RectTransform _hpFill, _hpLag;
        CanvasGroup _toastGroup;
        GameObject _touchRoot, _useButton;
        Text _useLabel;
        float _toastTime, _hpLagValue = 1f;
        bool _touchControls;

        class FloatingNumber
        {
            public Text Text;
            public Vector3 World;
            public float Age, Life;
            public Color Color;
        }

        class EnemyBar
        {
            public RectTransform Root, Fill;
        }

        readonly List<FloatingNumber> _numbers = new List<FloatingNumber>();
        readonly Stack<Text> _numberPool = new Stack<Text>();
        readonly List<EnemyBar> _bars = new List<EnemyBar>();

        Text _coinText, _bagText, _areaLabel, _xpText, _bossName, _abilityText, _plateName;
        RectTransform _heart;
        float _heartKick, _lastHpFraction = 1f;
        Image _abilityDial;
        Text _abilityLabel;
        CanvasGroup _xpGroup;
        RectTransform _xpFill, _bossRoot, _bossFill;
        float _xpTime;
        Image _fader;
        RectTransform _safe;
        float _fadeAlpha, _fadeTarget;
        System.Action _onFadedOut;
        RectTransform _feedRoot;

        class FeedLine
        {
            public Text Text;
            public CanvasGroup Group;
            public RectTransform Root;
            public float Age;
            public Color Color;
        }

        readonly List<FeedLine> _feed = new List<FeedLine>();

        public static Hud Create()
        {
            EnsureEventSystem();

            var canvasGo = new GameObject("HUD");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            var hud = canvasGo.AddComponent<Hud>();
            hud.Build(canvasGo.transform);
            return hud;
        }

        static void EnsureEventSystem()
        {
            if (FindAnyObjectByType<EventSystem>() != null) return;
            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            go.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
            go.AddComponent<StandaloneInputModule>();
#endif
        }

        void Awake() => Instance = this;

        void OnEnable() => Health.AnyDamaged += OnAnyDamaged;
        void OnDisable()
        {
            Health.AnyDamaged -= OnAnyDamaged;
            SkillRewards.XpGained -= OnXpGained;
        }
        void OnDestroy() { if (Instance == this) Instance = null; }

        void Build(Transform canvas)
        {
            _canvasRect = (RectTransform)canvas;

            // World-anchored elements (damage numbers, enemy bars) sit behind everything else.
            _worldLayer = UiFactory.Stretch("WorldLayer", canvas);

            var safe = UiFactory.Stretch("SafeArea", canvas);
            safe.gameObject.AddComponent<SafeArea>();
            _safe = safe;

            var area = UiFactory.MakeRect("AreaLabel", safe, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(1100f, 90f));
            _areaLabel = UiFactory.Label(area, "AreaText", "", 28, TextAnchor.UpperCenter, new Color(0.85f, 0.9f, 1f));

            var version = UiFactory.MakeRect("Version", safe, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(16f, 8f), new Vector2(400f, 30f));
            UiFactory.Label(version, "VersionText", $"Dungeon Skills v{Application.version}", 18, TextAnchor.LowerLeft, new Color(1f, 1f, 1f, 0.35f));

            // Player plate: animal badge + name/level, then the health bar with a heart.
            var plate = UiFactory.MakeRect("PlayerPlate", safe, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -20f), new Vector2(560f, 104f));
            UiFactory.MakeImage(plate, "PlateBg", new Color(0.07f, 0.06f, 0.1f, 0.6f));
            var badge = UiFactory.MakeRect("Badge", plate, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(10f, 0f), new Vector2(84f, 84f));
            UiFactory.MakeImage(badge, "Badge", new Color(0.95f, 0.75f, 0.45f, 1f), UiFactory.Circle);
            var badgeInner = UiFactory.Stretch("Inner", badge);
            badgeInner.offsetMin = new Vector2(5f, 5f);
            badgeInner.offsetMax = new Vector2(-5f, -5f);
            UiFactory.MakeImage(badgeInner, "BadgeInner", new Color(0.16f, 0.13f, 0.2f, 1f), UiFactory.Circle);
            UiFactory.Icon(badge, ItemIcons.Ui(UiIcon.Animal), new Vector2(0.5f, 0.5f), Vector2.zero, 54f);
            var nameRt = UiFactory.MakeRect("Name", plate, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(108f, -8f), new Vector2(440f, 36f));
            _plateName = UiFactory.Label(nameRt, "NameText", "", 26, TextAnchor.MiddleLeft, Color.white);
            _plateName.supportRichText = true;

            // Health bar.
            var hp = UiFactory.MakeRect("Health", plate, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(136f, -50f), new Vector2(410f, 40f));
            UiFactory.MakeImage(hp, "HealthBarBg", new Color(0.04f, 0.03f, 0.06f, 0.9f));
            _hpLag = UiFactory.MakeRect("Lag", hp, Vector2.zero, Vector2.one, new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);
            _hpLag.offsetMin = new Vector2(4f, 4f); _hpLag.offsetMax = new Vector2(-4f, -4f);
            UiFactory.MakeImage(_hpLag, "Lag", new Color(1f, 0.85f, 0.5f, 0.9f));
            _hpFill = UiFactory.MakeRect("Fill", hp, Vector2.zero, Vector2.one, new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);
            _hpFill.offsetMin = new Vector2(4f, 4f); _hpFill.offsetMax = new Vector2(-4f, -4f);
            UiFactory.MakeImage(_hpFill, "Fill", new Color(0.86f, 0.25f, 0.27f));
            _hpText = UiFactory.Label(hp, "HealthText", "100 / 100", 22, TextAnchor.MiddleCenter, Color.white);
            var heart = UiFactory.Icon(hp, ItemIcons.Ui(UiIcon.Health), new Vector2(0f, 0.5f), new Vector2(-4f, 0f), 54f);
            _heart = heart.rectTransform;

            var abil = UiFactory.MakeRect("Ability", safe, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(36f, -130f), new Vector2(700f, 34f));
            _abilityText = UiFactory.Label(abil, "AbilityText", "", 22, TextAnchor.MiddleLeft, new Color(0.85f, 0.75f, 1f));
            _abilityText.supportRichText = true;
            var hint = UiFactory.MakeRect("Hint", safe, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(36f, -166f), new Vector2(1300f, 40f));
            _hint = UiFactory.Label(hint, "HintText",
                "WASD move   Click/J attack   Space dodge   Q ability   E use   I bag   K skills   C stats   B collections   P pets   F2 touch",
                19, TextAnchor.UpperLeft, new Color(1f, 1f, 1f, 0.5f));

            var prompt = UiFactory.MakeRect("Prompt", safe, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 150f), new Vector2(1000f, 60f));
            _prompt = UiFactory.Label(prompt, "PromptText", "", 40, TextAnchor.MiddleCenter, new Color(1f, 0.93f, 0.6f));
            _prompt.supportRichText = true;

            var toast = UiFactory.MakeRect("Toast", safe, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -170f), new Vector2(1250f, 150f));
            _toastGroup = toast.gameObject.AddComponent<CanvasGroup>();
            _toastGroup.alpha = 0f;
            _toastGroup.blocksRaycasts = false;
            var toastBg = UiFactory.Stretch("ToastBackground", toast);
            UiFactory.MakeImage(toastBg, "ToastBackground", new Color(0.08f, 0.07f, 0.12f, 0.72f));
            var toastTextRt = UiFactory.Stretch("ToastText", toast);
            toastTextRt.offsetMin = new Vector2(30f, 10f);
            toastTextRt.offsetMax = new Vector2(-30f, -10f);
            _toast = UiFactory.Label(toastTextRt, "ToastText", "", 32, TextAnchor.MiddleCenter, Color.white);

            // Touch controls.
            _touchRoot = UiFactory.Stretch("TouchControls", safe).gameObject;
            VirtualJoystick.Create(_touchRoot.transform);
            TouchButton("AttackButton", new Vector2(-190f, 190f), 230f, new Color(1f, 0.45f, 0.4f, 0.8f), "ATTACK", GameInput.PressAttack);
            TouchButton("DodgeButton", new Vector2(-430f, 120f), 160f, new Color(0.45f, 0.75f, 1f, 0.8f), "DODGE", GameInput.PressDodge);
            var abilityButton = TouchButton("AbilityButton", new Vector2(-450f, 330f), 150f, new Color(0.75f, 0.55f, 1f, 0.85f), "SKILL", GameInput.PressAbility);
            var dialRt = UiFactory.Stretch("Cooldown", abilityButton.transform);
            _abilityDial = dialRt.gameObject.AddComponent<Image>();
            _abilityDial.sprite = UiFactory.Circle;
            _abilityDial.type = Image.Type.Filled;
            _abilityDial.fillMethod = Image.FillMethod.Radial360;
            _abilityDial.fillOrigin = (int)Image.Origin360.Top;
            _abilityDial.color = new Color(0f, 0f, 0f, 0.6f);
            _abilityDial.raycastTarget = false;
            dialRt.SetAsFirstSibling();
            _abilityLabel = abilityButton.GetComponentInChildren<Text>();
            _useButton = TouchButton("UseButton", new Vector2(-230f, 430f), 160f, new Color(1f, 0.85f, 0.4f, 0.85f), "USE", GameInput.PressInteract);
            _useLabel = _useButton.GetComponentInChildren<Text>();

            // Coins + bag button (top right).
            var coins = UiFactory.MakeRect("Coins", safe, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-36f, -24f), new Vector2(300f, 56f));
            var coinIcon = UiFactory.MakeRect("CoinIcon", coins, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(48f, 48f));
            UiFactory.MakeImage(coinIcon, "CoinIcon", Color.white, ItemIcons.CoinIcon);
            var coinTextRt = UiFactory.Stretch("CoinText", coins);
            coinTextRt.offsetMax = new Vector2(-60f, 0f);
            _coinText = UiFactory.Label(coinTextRt, "CoinText", "0", 36, TextAnchor.MiddleRight, new Color(1f, 0.86f, 0.4f));
            _coinText.supportRichText = true;
            _coinText.horizontalOverflow = HorizontalWrapMode.Overflow;

            // Menu buttons: Bag, Skills, Stats (icon tiles under the coin counter).
            _bagText = MenuTile("Bag", UiIcon.Bag, 0, () => { if (InventoryPanel.Instance != null) InventoryPanel.Instance.Toggle(); });
            MenuTile("Skills", UiIcon.Skills, 1, () => { if (SkillsPanel.Instance != null) SkillsPanel.Instance.Toggle(); });
            MenuTile("Stats", UiIcon.Stats, 2, () => { if (StatsPanel.Instance != null) StatsPanel.Instance.Toggle(); });
            MenuTile("Collect", UiIcon.Book, 3, () => { if (CollectionsPanel.Instance != null) CollectionsPanel.Instance.Toggle(); });
            MenuTile("Pets", UiIcon.Pet, 4, () => { if (PetsPanel.Instance != null) PetsPanel.Instance.Toggle(); });

            // Skill XP "action bar" (bottom centre, above the prompt).
            var xp = UiFactory.MakeRect("SkillXp", safe, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 220f), new Vector2(640f, 56f));
            _xpGroup = xp.gameObject.AddComponent<CanvasGroup>();
            _xpGroup.alpha = 0f;
            _xpGroup.blocksRaycasts = false;
            var xpTextRt = UiFactory.MakeRect("XpText", xp, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 34f));
            _xpText = UiFactory.Label(xpTextRt, "XpText", "", 26, TextAnchor.MiddleCenter, Color.white);
            var xpBar = UiFactory.MakeRect("XpBar", xp, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(0f, 14f));
            UiFactory.MakeImage(xpBar, "XpBarBg", new Color(0.05f, 0.05f, 0.08f, 0.85f));
            _xpFill = UiFactory.MakeRect("Fill", xpBar, Vector2.zero, new Vector2(0f, 1f), new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);
            _xpFill.offsetMin = new Vector2(2f, 2f);
            _xpFill.offsetMax = new Vector2(-2f, -2f);
            UiFactory.MakeImage(_xpFill, "Fill", Color.white);

            // Boss bar (top centre, under the area label).
            _bossRoot = UiFactory.MakeRect("BossBar", safe, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -118f), new Vector2(900f, 64f));
            var bossNameRt = UiFactory.MakeRect("Name", _bossRoot, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 32f));
            _bossName = UiFactory.Label(bossNameRt, "Name", "", 28, TextAnchor.MiddleCenter, new Color(1f, 0.55f, 0.45f));
            var bossBar = UiFactory.MakeRect("Bar", _bossRoot, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(0f, 24f));
            UiFactory.MakeImage(bossBar, "BarBg", new Color(0.06f, 0.03f, 0.05f, 0.9f));
            _bossFill = UiFactory.MakeRect("Fill", bossBar, Vector2.zero, new Vector2(1f, 1f), new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);
            _bossFill.offsetMin = new Vector2(3f, 3f);
            _bossFill.offsetMax = new Vector2(-3f, -3f);
            UiFactory.MakeImage(_bossFill, "Fill", new Color(0.85f, 0.2f, 0.25f));
            _bossRoot.gameObject.SetActive(false);

            SkillRewards.XpGained += OnXpGained;

            // Pickup feed (left side, above the joystick area).
            _feedRoot = UiFactory.MakeRect("PickupFeed", safe, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0f), new Vector2(36f, -40f), new Vector2(600f, 300f));

            SetTouchControls(Application.isMobilePlatform);

            // Menus go last so they draw on top of everything.
            InventoryPanel.Create(canvas);
            ShopPanel.Create(canvas);
            ForgePanel.Create(canvas);
            SkillsPanel.Create(canvas);
            StatsPanel.Create(canvas);
            CollectionsPanel.Create(canvas);
            PetsPanel.Create(canvas);
            ArcadePanel.Create(canvas);
            RunSetupPanel.Create(canvas);
            AnimalSelectPanel.Create(canvas);
            ModalDialog.Create(canvas);

            TooltipPopup.Create(canvas);
            var fader = UiFactory.Stretch("Fader", canvas);
            _fader = UiFactory.MakeImage(fader, "Fader", new Color(0f, 0f, 0f, 0f));
            _fader.raycastTarget = false;

            UiPolish.DecorateAll(canvas, true);
            canvas.gameObject.AddComponent<UiPolish>();
        }

        public void SetAreaLabel(string text) => _areaLabel.text = text;

        /// <summary>A square icon button in the top-right menu row. Returns its caption text.</summary>
        Text MenuTile(string label, UiIcon icon, int index, UnityEngine.Events.UnityAction onClick)
        {
            var rt = UiFactory.MakeRect(label + "Tile", _safe, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-24f - index * 112f, -92f), new Vector2(102f, 102f));
            var img = UiFactory.MakeImage(rt, label + "TileBg", new Color(0.13f, 0.11f, 0.18f, 0.88f), null, true);
            var b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            b.onClick.AddListener(onClick);
            rt.gameObject.AddComponent<ButtonFx>();
            UiFactory.Icon(rt, ItemIcons.Ui(icon), new Vector2(0.5f, 1f), new Vector2(0f, -40f), 58f);
            var cap = UiFactory.MakeRect("Caption", rt, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 4f), new Vector2(0f, 30f));
            var t = UiFactory.Label(cap, "CaptionText", label.ToUpperInvariant(), 20, TextAnchor.MiddleCenter, Color.white);
            t.supportRichText = true;
            return t;
        }

        /// <summary>SkyBlock-style "RARE DROP!" announcement.</summary>
        public void RareDrop(ItemStack stack, float magicFind)
        {
            DungeonSkills.Core.Sfx.Play(DungeonSkills.Core.SfxId.RareDrop, 0.9f, 1f, 0f);
            string mf = magicFind > 0f ? $"  <color=#6fe3ff>(+{magicFind:0}% Magic Find)</color>" : "";
            string head = stack.Item.Rarity >= Rarity.Legendary ? "<color=#ff6b5e>INSANE DROP!</color>"
                : stack.Item.Rarity >= Rarity.Epic ? "<color=#c77dff>CRAZY RARE DROP!</color>"
                : "<color=#ffd36b>RARE DROP!</color>";
            if (stack.Stars == StarRating.Max && stack.Item.Rarity < Rarity.Rare && !stack.WasRare) head = "<color=#ffcf4a>PERFECT DROP!</color>";
            Toast($"{head}  <color=#{RarityInfo.Hex(stack.Item.Rarity)}>{stack.Name}</color> {StarRating.Text(stack.Stars)}{mf}", 3.5f);
            PickupFeed($"RARE DROP! {stack.NameWithStars}", RarityInfo.UiColor(stack.Item.Rarity), ItemIcons.Get(stack.Item));
            var player = PlayerController.Instance;
            if (player != null) Combat.Shard.Burst(player.transform.position + Vector3.up * 1.5f, Visual.PaletteColor.Gold, 10, 4f, 0.7f);
        }

        void OnXpGained(SkillType skill, int xp, int levels)
        {
            var p = PlayerProfile.Current;
            int level = SkillInfo.LevelFromXp(p.SkillXp[(int)skill], out int into, out int needed);
            _xpText.text = needed > 0
                ? $"+{xp} {SkillInfo.Name(skill)} XP    Lv {level}  ({into}/{needed})"
                : $"+{xp} {SkillInfo.Name(skill)} XP    Lv {level} (MAX)";
            _xpText.color = SkillInfo.UiColor(skill);
            _xpFill.anchorMax = new Vector2(needed > 0 ? into / (float)needed : 1f, 1f);
            _xpFill.GetComponent<Image>().color = SkillInfo.UiColor(skill);
            _xpTime = 3f;
            if (levels > 0)
            {
                Toast($"{SkillInfo.Name(skill).ToUpperInvariant()} LEVEL {level}!\n{SkillInfo.Perks(skill, level)}", 3.5f);
                var player = PlayerController.Instance;
                if (player != null) Combat.Shard.Burst(player.transform.position + Vector3.up, Visual.PaletteColor.Gold, 14, 5f);
            }
        }

        void UpdateAbility()
        {
            var player = PlayerController.Instance;
            if (player == null || player.Ability == null) return;
            var a = player.Animal;
            float f = player.Ability.CooldownFraction;
            _abilityDial.fillAmount = f;
            _abilityLabel.text = a.AbilityName.ToUpperInvariant();
            string key = _touchControls ? "" : "[Q] ";
            _abilityText.text = f <= 0f ? $"{key}{a.AbilityName}: ready" : $"{key}{a.AbilityName}: {f * a.AbilityCooldown:0.0}s";
        }

        void UpdateXpBar()
        {
            if (_xpTime <= 0f) return;
            _xpTime -= Time.unscaledDeltaTime;
            _xpGroup.alpha = Mathf.Clamp01(_xpTime / 0.5f);
        }

        void UpdateBossBar()
        {
            var boss = Enemy.ActiveBoss;
            bool show = boss != null && boss.Health != null && !boss.Health.IsDead;
            if (_bossRoot.gameObject.activeSelf != show) _bossRoot.gameObject.SetActive(show);
            if (!show) return;
            _bossName.text = $"ELITE  {boss.Def.DisplayName.ToUpperInvariant()}";
            _bossFill.anchorMax = new Vector2(boss.Health.Fraction, 1f);
        }

        public RectTransform SafeRoot => _safe;

        /// <summary>Fades to black, runs <paramref name="atBlack"/>, then fades back in.</summary>
        public void FadeThrough(System.Action atBlack)
        {
            _onFadedOut = atBlack;
            _fadeTarget = 1f;
            _fader.raycastTarget = true;
        }

        void UpdateFade()
        {
            float dt = Time.unscaledDeltaTime;
            _fadeAlpha = Mathf.MoveTowards(_fadeAlpha, _fadeTarget, dt * 3f);
            _fader.color = new Color(0f, 0f, 0f, _fadeAlpha);
            if (_fadeTarget >= 1f && _fadeAlpha >= 1f)
            {
                var action = _onFadedOut;
                _onFadedOut = null;
                _fadeTarget = 0f;
                action?.Invoke();
            }
            if (_fadeTarget <= 0f && _fadeAlpha <= 0f) _fader.raycastTarget = false;
        }

        /// <summary>Short "+2 Slime Gel" lines (with an icon) that slide in and fade out.</summary>
        public void PickupFeed(string text, Color color) => PickupFeed(text, color, null);

        public void PickupFeed(string text, Color color, Sprite icon)
        {
            var rt = UiFactory.MakeRect("Line", _feedRoot, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(-80f, 0f), new Vector2(620f, 44f));
            var group = rt.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            var bg = UiFactory.Stretch("Bg", rt);
            UiFactory.MakeImage(bg, "FeedBg", new Color(0.06f, 0.05f, 0.09f, 0.55f));
            float textLeft = 14f;
            if (icon != null)
            {
                var ic = UiFactory.MakeRect("Icon", rt, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(6f, 0f), new Vector2(38f, 38f));
                UiFactory.MakeImage(ic, "Icon", Color.white, icon);
                textLeft = 50f;
            }
            var textRt = UiFactory.Stretch("Text", rt);
            textRt.offsetMin = new Vector2(textLeft, 0f);
            textRt.offsetMax = new Vector2(-10f, 0f);
            var t = UiFactory.Label(textRt, "LineText", text, 26, TextAnchor.MiddleLeft, color);
            t.supportRichText = true;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            // Size the pill to the text.
            rt.sizeDelta = new Vector2(Mathf.Min(760f, textLeft + t.preferredWidth + 22f), 44f);
            _feed.Insert(0, new FeedLine { Text = t, Color = color, Group = group, Root = rt });
            if (_feed.Count > 6)
            {
                Destroy(_feed[_feed.Count - 1].Root.gameObject);
                _feed.RemoveAt(_feed.Count - 1);
            }
        }

        void UpdateFeed()
        {
            for (int i = _feed.Count - 1; i >= 0; i--)
            {
                var line = _feed[i];
                line.Age += Time.unscaledDeltaTime;
                var rt = line.Root;
                if (line.Age > 3.8f)
                {
                    Destroy(rt.gameObject);
                    _feed.RemoveAt(i);
                    continue;
                }
                rt.anchoredPosition = Vector2.Lerp(rt.anchoredPosition, new Vector2(0f, i * 50f), 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime));
                line.Group.alpha = line.Age < 0.15f ? line.Age / 0.15f : line.Age > 3.1f ? 1f - (line.Age - 3.1f) / 0.7f : 1f;
            }
        }

        GameObject TouchButton(string name, Vector2 pos, float size, Color color, string label, UnityEngine.Events.UnityAction onPress)
        {
            var rt = UiFactory.MakeRect(name, _touchRoot.transform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0.5f), pos, new Vector2(size, size));
            var img = UiFactory.MakeImage(rt, name, color, UiFactory.Circle, true);
            var trigger = rt.gameObject.AddComponent<PressButton>();
            trigger.Graphic = img;
            trigger.OnPress = onPress;
            UiFactory.Label(rt, name + "Label", label, Mathf.RoundToInt(size * 0.17f), TextAnchor.MiddleCenter, new Color(0.15f, 0.08f, 0.05f));
            return rt.gameObject;
        }

        void SetTouchControls(bool on)
        {
            _touchControls = on;
            GameInput.TouchControlsActive = on;
            _touchRoot.SetActive(on);
            _hint.gameObject.SetActive(!Application.isMobilePlatform);
        }

        void Update()
        {
            if (GameInput.ToggleTouchControlsPressed) SetTouchControls(!_touchControls);
            var panel = InventoryPanel.Instance;
            if (panel != null && !panel.IsOpen && GameInput.UIClosedFrame != Time.frameCount && !GameInput.UIBlocking && GameInput.ToggleInventoryPressed) panel.OpenBag();

            var profile = PlayerProfile.Current;
            if (profile != null)
            {
                _coinText.text = profile.RunCoins > 0 ? $"{profile.Coins} <color=#9fe8ff>+{profile.RunCoins}</color>" : profile.Coins.ToString();
                _bagText.text = $"BAG {profile.RunBag.UsedSlots}/{profile.RunBag.Size}";
                _bagText.color = profile.RunBag.UsedSlots >= profile.RunBag.Size ? new Color(1f, 0.5f, 0.45f) : Color.white;
                var pc = PlayerController.Instance;
                if (pc != null)
                {
                    int total = 0;
                    foreach (var sk in SkillInfo.All) total += profile.SkillLevel(sk);
                    _plateName.text = $"<b>{pc.Animal.Name}</b>  <size=20><color=#b9a8ff>Skill level {total}</color></size>";
                }
            }
            UpdateFeed();
            UpdateFade();
            UpdateXpBar();
            UpdateBossBar();
            UpdateAbility();
            if (!GameInput.UIBlocking && GameInput.UIClosedFrame != Time.frameCount && GameInput.ToggleSkillsPressed && SkillsPanel.Instance != null)
                SkillsPanel.Instance.Open();
            if (!GameInput.UIBlocking && GameInput.UIClosedFrame != Time.frameCount && GameInput.ToggleStatsPressed && StatsPanel.Instance != null)
                StatsPanel.Instance.Open();
            if (!GameInput.UIBlocking && GameInput.UIClosedFrame != Time.frameCount && GameInput.ToggleCollectionsPressed && CollectionsPanel.Instance != null)
                CollectionsPanel.Instance.Open();
            if (!GameInput.UIBlocking && GameInput.UIClosedFrame != Time.frameCount && GameInput.TogglePetsPressed && PetsPanel.Instance != null)
                PetsPanel.Instance.Open();

            if (_toastTime > 0f)
            {
                _toastTime -= Time.unscaledDeltaTime;
                _toastGroup.alpha = Mathf.Clamp01(_toastTime / 0.4f);
            }

            UpdateHealthBar();
        }

        void LateUpdate()
        {
            var rig = IsoCameraRig.Instance;
            Camera cam = rig != null ? rig.Camera : null;
            UpdateNumbers(cam);
            UpdateEnemyBars(cam);
        }

        void UpdateHealthBar()
        {
            var player = PlayerController.Instance;
            if (player == null || player.Health == null) return;
            float f = player.Health.Fraction;
            _hpFill.anchorMax = new Vector2(f, 1f);
            _hpLagValue = f > _hpLagValue ? f : Mathf.MoveTowards(_hpLagValue, f, Time.unscaledDeltaTime * 0.5f);
            _hpLag.anchorMax = new Vector2(_hpLagValue, 1f);
            _hpText.text = $"{Mathf.CeilToInt(player.Health.Current)} / {Mathf.CeilToInt(player.Health.Max)}";
            // Heart beats faster when you're low.
            float rate = f < 0.3f ? 9f : f < 0.6f ? 5f : 3f;
            float beat = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Time.time * rate)), 8f);
            float s = 1f + beat * (f < 0.3f ? 0.22f : 0.1f) + _heartKick;
            _heartKick = Mathf.MoveTowards(_heartKick, 0f, Time.unscaledDeltaTime * 2f);
            _heart.localScale = new Vector3(s, s, 1f);
            if (f < _lastHpFraction - 0.001f) _heartKick = 0.35f;
            _lastHpFraction = f;
        }

        bool WorldToCanvas(Camera cam, Vector3 world, out Vector2 local)
        {
            local = default;
            if (cam == null) return false;
            Vector3 screen = cam.WorldToScreenPoint(world);
            if (screen.z < 0f) return false;
            return RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRect, screen, null, out local);
        }

        // ------------------------------------------------------------ Damage numbers

        void OnAnyDamaged(Health target, DamageInfo info)
        {
            bool playerHurt = target.Team == Team.Player;
            Color color = playerHurt ? new Color(1f, 0.35f, 0.35f) : info.Crit ? new Color(1f, 0.82f, 0.2f) : Color.white;
            string text = info.Crit ? $"{info.Amount:0}!" : $"{info.Amount:0}";
            int size = info.Crit ? 52 : playerHurt ? 40 : 38;

            var t = _numberPool.Count > 0 ? _numberPool.Pop() : null;
            if (t == null)
            {
                var rt = UiFactory.MakeRect("Number", _worldLayer, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(240f, 80f));
                t = UiFactory.Label(rt, "NumberText", "", size, TextAnchor.MiddleCenter, color);
                t.horizontalOverflow = HorizontalWrapMode.Overflow;
            }
            t.transform.parent.gameObject.SetActive(true);
            t.text = text;
            t.fontSize = size;
            t.color = color;
            Vector2 jitter = Random.insideUnitCircle * 0.3f;
            _numbers.Add(new FloatingNumber
            {
                Text = t,
                World = target.transform.position + Vector3.up * target.BarHeight + new Vector3(jitter.x, 0f, jitter.y),
                Life = info.Crit ? 1.0f : 0.8f,
                Color = color
            });
        }

        void UpdateNumbers(Camera cam)
        {
            for (int i = _numbers.Count - 1; i >= 0; i--)
            {
                var n = _numbers[i];
                n.Age += Time.unscaledDeltaTime;
                var rt = (RectTransform)n.Text.transform.parent;
                if (n.Age >= n.Life)
                {
                    rt.gameObject.SetActive(false);
                    _numberPool.Push(n.Text);
                    _numbers.RemoveAt(i);
                    continue;
                }
                float t = n.Age / n.Life;
                Vector3 world = n.World + Vector3.up * (t * 1.2f);
                if (WorldToCanvas(cam, world, out var local)) rt.anchoredPosition = local;
                float pop = t < 0.12f ? Mathf.Lerp(1.5f, 1f, t / 0.12f) : 1f;
                rt.localScale = Vector3.one * pop;
                var c = n.Color;
                c.a = t > 0.6f ? 1f - (t - 0.6f) / 0.4f : 1f;
                n.Text.color = c;
            }
        }

        // ------------------------------------------------------------ Enemy bars

        void UpdateEnemyBars(Camera cam)
        {
            int used = 0;
            foreach (var h in Health.All)
            {
                if (h.Team != Team.Enemy || h.IsDead || h.Fraction >= 0.999f) continue;
                if (!WorldToCanvas(cam, h.transform.position + Vector3.up * h.BarHeight, out var local)) continue;
                if (used >= _bars.Count) _bars.Add(MakeEnemyBar());
                var bar = _bars[used++];
                bar.Root.gameObject.SetActive(true);
                bar.Root.anchoredPosition = local;
                bar.Fill.anchorMax = new Vector2(h.Fraction, 1f);
            }
            for (int i = used; i < _bars.Count; i++)
                if (_bars[i].Root.gameObject.activeSelf) _bars[i].Root.gameObject.SetActive(false);
        }

        EnemyBar MakeEnemyBar()
        {
            var root = UiFactory.MakeRect("EnemyBar", _worldLayer, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(110f, 16f));
            UiFactory.MakeImage(root, "Bg", new Color(0.05f, 0.04f, 0.07f, 0.85f));
            var fill = UiFactory.MakeRect("Fill", root, Vector2.zero, Vector2.one, new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);
            fill.offsetMin = new Vector2(3f, 3f);
            fill.offsetMax = new Vector2(-3f, -3f);
            UiFactory.MakeImage(fill, "Fill", new Color(0.95f, 0.3f, 0.3f));
            return new EnemyBar { Root = root, Fill = fill };
        }

        // ------------------------------------------------------------ Prompts & toasts

        public void SetPrompt(Interactable target)
        {
            if (target == null)
            {
                _prompt.text = "";
                if (_useButton.activeSelf) _useButton.SetActive(false);
                return;
            }
            _prompt.text = _touchControls
                ? target.DisplayName
                : $"<b>[E]</b> {target.Verb} {target.DisplayName}";
            _useLabel.text = target.Verb.ToUpperInvariant();
            if (!_useButton.activeSelf) _useButton.SetActive(true);
        }

        /// <summary>Free text in the prompt slot (e.g. mining progress). Hides the Use button.</summary>
        public void SetPromptText(string text)
        {
            _prompt.text = text;
            if (_useButton.activeSelf) _useButton.SetActive(false);
        }

        public void Toast(string message, float seconds = 3.5f)
        {
            _toast.text = message;
            _toastTime = seconds;
            _toastGroup.alpha = 1f;
        }
    }
}
