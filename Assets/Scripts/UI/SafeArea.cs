using UnityEngine;

namespace DungeonSkills.UI
{
    /// <summary>Keeps UI inside the iPhone safe area (notch / home indicator).</summary>
    public class SafeArea : MonoBehaviour
    {
        Rect _last;
        RectTransform _rt;

        void Awake()
        {
            _rt = (RectTransform)transform;
            Apply();
        }

        void Update()
        {
            if (Screen.safeArea != _last) Apply();
        }

        void Apply()
        {
            _last = Screen.safeArea;
            if (Screen.width <= 0 || Screen.height <= 0) return;
            Vector2 min = _last.position, max = _last.position + _last.size;
            min.x /= Screen.width; min.y /= Screen.height;
            max.x /= Screen.width; max.y /= Screen.height;
            _rt.anchorMin = min;
            _rt.anchorMax = max;
            _rt.offsetMin = Vector2.zero;
            _rt.offsetMax = Vector2.zero;
        }
    }
}
