using DungeonSkills.Core;
using UnityEngine;
using UnityEngine.EventSystems;

namespace DungeonSkills.UI
{
    /// <summary>Hover / press scale animation and a click sound for any button.</summary>
    public class ButtonFx : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler
    {
        public float HoverScale = 1.04f;
        public float PressScale = 0.94f;
        public bool Sound = true;

        bool _hover, _down;
        float _scale = 1f;
        UnityEngine.UI.Selectable _selectable;

        void Awake() => _selectable = GetComponent<UnityEngine.UI.Selectable>();

        void OnDisable()
        {
            _hover = _down = false;
            _scale = 1f;
            transform.localScale = Vector3.one;
        }

        bool Interactable => _selectable == null || _selectable.IsInteractable();

        public void OnPointerEnter(PointerEventData e) => _hover = true;
        public void OnPointerExit(PointerEventData e) { _hover = false; _down = false; }
        public void OnPointerDown(PointerEventData e) => _down = true;
        public void OnPointerUp(PointerEventData e) => _down = false;

        public void OnPointerClick(PointerEventData e)
        {
            if (Sound && Interactable) Sfx.Play(SfxId.Click, 0.8f);
            _scale = PressScale * 0.97f;   // little extra squish on click
        }

        void Update()
        {
            float target = !Interactable ? 1f : _down ? PressScale : _hover ? HoverScale : 1f;
            _scale = Mathf.Lerp(_scale, target, 1f - Mathf.Exp(-22f * Time.unscaledDeltaTime));
            transform.localScale = new Vector3(_scale, _scale, 1f);
        }
    }
}
