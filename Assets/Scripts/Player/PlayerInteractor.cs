using System.Collections.Generic;
using DungeonSkills.Input;
using DungeonSkills.UI;
using UnityEngine;

namespace DungeonSkills.Player
{
    /// <summary>Finds the closest interactable in range, shows the prompt, and triggers it.</summary>
    public class PlayerInteractor : MonoBehaviour
    {
        public Interactable Current { get; private set; }

        void Update()
        {
            Interactable best = null;
            float bestDist = float.MaxValue;
            Vector3 p = transform.position;
            foreach (var it in Interactable.All)
            {
                Vector3 d = it.transform.position - p;
                d.y = 0f;
                float dist = d.magnitude;
                if (dist <= it.Radius && dist < bestDist)
                {
                    best = it;
                    bestDist = dist;
                }
            }
            Current = best;
            if (Hud.Instance != null) Hud.Instance.SetPrompt(best);

            bool pressed = GameInput.ConsumeInteract();
            var panel = InventoryPanel.Instance;
            if (panel != null && panel.ClosedFrame == Time.frameCount) pressed = false;
            if (pressed && best != null) best.Interact(this);
        }
    }
}
