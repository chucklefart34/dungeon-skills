using System.Collections.Generic;
using DungeonSkills.CameraRig;
using DungeonSkills.Combat;
using DungeonSkills.Input;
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
        void OnDisable() => Health.AnyDamaged -= OnAnyDamaged;
        void OnDestroy() { if (Instance == this) Instance = null; }

        void Build(Transform canvas)
        {
            _canvasRect = (RectTransform)canvas;

            // World-anchored elements (damage numbers, enemy bars) sit behind everything else.
            _worldLayer = UiFactory.Stretch("WorldLayer", canvas);

            var safe = UiFactory.Stretch("SafeArea", canvas);
            safe.gameObject.AddComponent<SafeArea>();

            var title = UiFactory.MakeRect("Title", safe, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(36f, -24f), new Vector2(900f, 50f));
            UiFactory.Label(title, "TitleText", $"DUNGEON SKILLS  <size=22>v{Application.version}</size>", 32, TextAnchor.UpperLeft, Color.white).supportRichText = true;

            // Health bar.
            var hp = UiFactory.MakeRect("Health", safe, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(36f, -76f), new Vector2(420f, 34f));
            UiFactory.MakeImage(hp, "HealthBg", new Color(0.08f, 0.06f, 0.1f, 0.8f));
            _hpLag = UiFactory.MakeRect("Lag", hp, Vector2.zero, Vector2.one, new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);
            _hpLag.offsetMin = new Vector2(4f, 4f); _hpLag.offsetMax = new Vector2(-4f, -4f);
            UiFactory.MakeImage(_hpLag, "Lag", new Color(1f, 0.85f, 0.5f, 0.9f));
            _hpFill = UiFactory.MakeRect("Fill", hp, Vector2.zero, Vector2.one, new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);
            _hpFill.offsetMin = new Vector2(4f, 4f); _hpFill.offsetMax = new Vector2(-4f, -4f);
            UiFactory.MakeImage(_hpFill, "Fill", new Color(0.86f, 0.25f, 0.27f));
            _hpText = UiFactory.Label(hp, "HealthText", "100 / 100", 22, TextAnchor.MiddleCenter, Color.white);

            var hint = UiFactory.MakeRect("Hint", safe, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(36f, -122f), new Vector2(1400f, 40f));
            _hint = UiFactory.Label(hint, "HintText",
                "WASD: move   Left click / J: attack   Space / Shift: dodge   E: use   Wheel: zoom   F2: touch controls",
                22, TextAnchor.UpperLeft, new Color(1f, 1f, 1f, 0.7f));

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
            _useButton = TouchButton("UseButton", new Vector2(-230f, 430f), 160f, new Color(1f, 0.85f, 0.4f, 0.85f), "USE", GameInput.PressInteract);
            _useLabel = _useButton.GetComponentInChildren<Text>();

            SetTouchControls(Application.isMobilePlatform);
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

        public void Toast(string message, float seconds = 3.5f)
        {
            _toast.text = message;
            _toastTime = seconds;
            _toastGroup.alpha = 1f;
        }
    }
}
