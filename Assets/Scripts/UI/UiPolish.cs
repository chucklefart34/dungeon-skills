using UnityEngine;

namespace DungeonSkills.UI
{
    /// <summary>
    /// Adds hover / press feedback to every button and open animations to every window under
    /// the HUD canvas, including ones built later at runtime.
    /// </summary>
    public class UiPolish : MonoBehaviour
    {
        float _next;

        public static void DecorateAll(Transform root, bool includeInactive)
        {
            foreach (var b in root.GetComponentsInChildren<UnityEngine.UI.Button>(includeInactive))
                if (b.GetComponent<ButtonFx>() == null)
                {
                    var fx = b.gameObject.AddComponent<ButtonFx>();
                    // Inventory slots are dense: smaller hover.
                    if (b.name == "SlotBg") { fx.HoverScale = 1.06f; fx.PressScale = 0.92f; }
                }
            foreach (var img in root.GetComponentsInChildren<UnityEngine.UI.Image>(includeInactive))
                if (img.name.EndsWith("Window") && img.GetComponent<PopIn>() == null) img.gameObject.AddComponent<PopIn>();
        }

        void Update()
        {
            if (Time.unscaledTime < _next) return;
            _next = Time.unscaledTime + 0.3f;
            DecorateAll(transform, false);
        }
    }
}
