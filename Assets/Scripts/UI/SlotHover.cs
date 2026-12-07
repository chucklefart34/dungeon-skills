using System;
using DungeonSkills.Items;
using UnityEngine;
using UnityEngine.EventSystems;

namespace DungeonSkills.UI
{
    /// <summary>Shows the tooltip popup while the pointer is over a slot.</summary>
    public class SlotHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public Func<ItemStack> Getter;
        bool _over;

        public void OnPointerEnter(PointerEventData e)
        {
            _over = true;
            if (TooltipPopup.Instance != null && Getter != null) TooltipPopup.Instance.Show(this, Getter());
        }

        public void OnPointerExit(PointerEventData e)
        {
            _over = false;
            if (TooltipPopup.Instance != null) TooltipPopup.Instance.Hide(this);
        }

        void OnDisable()
        {
            _over = false;
            if (TooltipPopup.Instance != null) TooltipPopup.Instance.Hide(this);
        }

        void Update()
        {
            // Keep the content fresh if the slot changes under the cursor.
            if (_over && TooltipPopup.Instance != null && Getter != null && Time.frameCount % 10 == 0) TooltipPopup.Instance.Show(this, Getter());
        }
    }
}
