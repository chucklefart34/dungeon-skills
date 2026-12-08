using System;
using DungeonSkills.Core;
using DungeonSkills.Input;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DungeonSkills.UI
{
    /// <summary>One cell of a scratch-off card: drag or tap over it to scratch the cover away.</summary>
    public class ScratchCell : MonoBehaviour, IPointerDownHandler, IPointerEnterHandler
    {
        public Image Cover;
        public Action OnRevealed;
        public bool Revealed { get; private set; }
        float _scratch;

        public void ResetCell()
        {
            Revealed = false;
            _scratch = 0f;
            Cover.gameObject.SetActive(true);
            Cover.color = new Color(0.72f, 0.72f, 0.78f, 1f);
            Cover.transform.localScale = Vector3.one;
        }

        public void OnPointerDown(PointerEventData e) => Scratch(0.55f);

        public void OnPointerEnter(PointerEventData e)
        {
            if (GameInput.PointerHeld) Scratch(0.55f);
        }

        void Scratch(float amount)
        {
            if (Revealed) return;
            _scratch += amount;
            Sfx.Play(SfxId.Dodge, 0.35f, 1.6f);
            var c = Cover.color;
            c.a = Mathf.Clamp01(1f - _scratch * 0.6f);
            Cover.color = c;
            if (_scratch >= 1f) Reveal();
        }

        public void Reveal()
        {
            if (Revealed) return;
            Revealed = true;
            Cover.gameObject.SetActive(false);
            OnRevealed?.Invoke();
        }
    }
}
