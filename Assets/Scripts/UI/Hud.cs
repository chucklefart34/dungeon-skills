using DungeonSkills.Input;
using DungeonSkills.Player;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DungeonSkills.UI
{
    /// <summary>
    /// On-screen HUD: build label, interaction prompt, toast messages, and the touch
    /// controls (joystick + Use button) on mobile. Press F2 on PC to preview touch controls.
    /// </summary>
    public class Hud : MonoBehaviour
    {
        public static Hud Instance { get; private set; }

        Text _prompt, _toast, _hint;
        CanvasGroup _toastGroup;
        GameObject _touchRoot, _useButton;
        Text _useLabel;
        float _toastTime;
        bool _touchControls;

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
        void OnDestroy() { if (Instance == this) Instance = null; }

        void Build(Transform canvas)
        {
            var safe = UiFactory.Stretch("SafeArea", canvas);
            safe.gameObject.AddComponent<SafeArea>();

            var title = UiFactory.MakeRect("Title", safe, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(36f, -28f), new Vector2(900f, 60f));
            UiFactory.Label(title, "TitleText", $"DUNGEON SKILLS  <size=26>v{Application.version}</size>", 38, TextAnchor.UpperLeft, Color.white).supportRichText = true;

            var hint = UiFactory.MakeRect("Hint", safe, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(36f, -78f), new Vector2(1100f, 40f));
            _hint = UiFactory.Label(hint, "HintText", "WASD / arrows: move   E: use   Mouse wheel: zoom   F2: touch controls", 24, TextAnchor.UpperLeft, new Color(1f, 1f, 1f, 0.75f));

            var prompt = UiFactory.MakeRect("Prompt", safe, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 150f), new Vector2(1000f, 60f));
            _prompt = UiFactory.Label(prompt, "PromptText", "", 40, TextAnchor.MiddleCenter, new Color(1f, 0.93f, 0.6f));
            _prompt.supportRichText = true;

            var toast = UiFactory.MakeRect("Toast", safe, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -170f), new Vector2(1200f, 140f));
            _toastGroup = toast.gameObject.AddComponent<CanvasGroup>();
            _toastGroup.alpha = 0f;
            var toastBg = UiFactory.Stretch("ToastBackground", toast);
            UiFactory.MakeImage(toastBg, "ToastBackground", new Color(0.08f, 0.07f, 0.12f, 0.72f));
            var toastTextRt = UiFactory.Stretch("ToastText", toast);
            toastTextRt.offsetMin = new Vector2(30f, 10f);
            toastTextRt.offsetMax = new Vector2(-30f, -10f);
            _toast = UiFactory.Label(toastTextRt, "ToastText", "", 34, TextAnchor.MiddleCenter, Color.white);

            // Touch controls.
            _touchRoot = UiFactory.Stretch("TouchControls", safe).gameObject;
            VirtualJoystick.Create(_touchRoot.transform);

            var use = UiFactory.MakeRect("UseButton", _touchRoot.transform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0.5f), new Vector2(-200f, 210f), new Vector2(200f, 200f));
            var useImage = UiFactory.MakeImage(use, "UseButton", new Color(1f, 0.85f, 0.4f, 0.75f), UiFactory.Circle, true);
            var button = use.gameObject.AddComponent<Button>();
            button.targetGraphic = useImage;
            button.onClick.AddListener(GameInput.PressInteract);
            _useLabel = UiFactory.Label(use, "UseLabel", "USE", 40, TextAnchor.MiddleCenter, new Color(0.2f, 0.12f, 0.05f));
            _useButton = use.gameObject;

            SetTouchControls(Application.isMobilePlatform);
        }

        void SetTouchControls(bool on)
        {
            _touchControls = on;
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
        }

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
