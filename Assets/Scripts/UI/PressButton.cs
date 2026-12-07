using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DungeonSkills.UI
{
    /// <summary>A touch button that fires on press-down (snappier than Button's on-release click).</summary>
    public class PressButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        public Graphic Graphic;
        public UnityEngine.Events.UnityAction OnPress;

        public void OnPointerDown(PointerEventData e)
        {
            OnPress?.Invoke();
            if (Graphic != null) transform.localScale = Vector3.one * 0.92f;
        }

        public void OnPointerUp(PointerEventData e) => transform.localScale = Vector3.one;
    }
}
