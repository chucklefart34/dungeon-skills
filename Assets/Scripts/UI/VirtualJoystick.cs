using DungeonSkills.Input;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DungeonSkills.UI
{
    /// <summary>
    /// Floating thumbstick: touch anywhere in the left part of the screen and the stick
    /// appears under your thumb. Writes its value to <see cref="GameInput.VirtualStick"/>.
    /// </summary>
    public class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        const float Radius = 110f;

        RectTransform _area, _base, _knob;
        Vector2 _restPosition;
        int _pointerId = int.MinValue;

        public static VirtualJoystick Create(Transform parent)
        {
            // Touch area: left 45% of the safe area, pivot bottom-left so local coords are easy.
            var area = UiFactory.MakeRect("JoystickArea", parent, Vector2.zero, new Vector2(0.45f, 0.75f), Vector2.zero, Vector2.zero, Vector2.zero);
            UiFactory.MakeImage(area, "JoystickArea", new Color(1f, 1f, 1f, 0f), null, true);

            var stickBase = UiFactory.MakeRect("Base", area, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f), new Vector2(230f, 230f), new Vector2(Radius * 2f, Radius * 2f));
            UiFactory.MakeImage(stickBase, "Base", new Color(1f, 1f, 1f, 0.18f), UiFactory.Circle);

            var knob = UiFactory.MakeRect("Knob", stickBase, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(100f, 100f));
            UiFactory.MakeImage(knob, "Knob", new Color(1f, 1f, 1f, 0.55f), UiFactory.Circle);

            var js = area.gameObject.AddComponent<VirtualJoystick>();
            js._area = area;
            js._base = stickBase;
            js._knob = knob;
            js._restPosition = stickBase.anchoredPosition;
            return js;
        }

        public void OnPointerDown(PointerEventData e)
        {
            if (_pointerId != int.MinValue) return;
            _pointerId = e.pointerId;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_area, e.position, e.pressEventCamera, out var local))
                _base.anchoredPosition = local;
            UpdateStick(e);
        }

        public void OnDrag(PointerEventData e)
        {
            if (e.pointerId == _pointerId) UpdateStick(e);
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (e.pointerId != _pointerId) return;
            Release();
        }

        void OnDisable() => Release();

        void Release()
        {
            _pointerId = int.MinValue;
            GameInput.VirtualStick = Vector2.zero;
            if (_knob != null) _knob.anchoredPosition = Vector2.zero;
            if (_base != null) _base.anchoredPosition = _restPosition;
        }

        void UpdateStick(PointerEventData e)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_area, e.position, e.pressEventCamera, out var local)) return;
            Vector2 delta = Vector2.ClampMagnitude(local - _base.anchoredPosition, Radius);
            _knob.anchoredPosition = delta;
            Vector2 v = delta / Radius;
            GameInput.VirtualStick = v.magnitude < 0.12f ? Vector2.zero : v;
        }
    }
}
