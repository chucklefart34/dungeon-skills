using System.Collections.Generic;
using DungeonSkills.Visual;
using UnityEngine;

namespace DungeonSkills.Combat
{
    /// <summary>White hit-flash and coloured tints (attack telegraphs) via property blocks.</summary>
    public class FlashController : MonoBehaviour
    {
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly Color FlashColor = new Color(4f, 4f, 4f, 1f);

        Renderer[] _renderers;
        MaterialPropertyBlock _block;
        float _flashTime;
        Color _tint = Color.white;
        bool _dirty;

        void Awake()
        {
            _block = new MaterialPropertyBlock();
            Refresh();
        }

        public void Refresh() => _renderers = GetComponentsInChildren<Renderer>(true);
        public void Flash(float seconds = 0.09f) => _flashTime = seconds;
        public void SetTint(Color tint) => _tint = tint;

        void LateUpdate()
        {
            Color c = _flashTime > 0f ? FlashColor : _tint;
            if (_flashTime > 0f) _flashTime -= Time.unscaledDeltaTime;
            bool neutral = c == Color.white;
            if (neutral && !_dirty) return;
            foreach (var r in _renderers)
            {
                if (r == null) continue;
                if (neutral) r.SetPropertyBlock(null);
                else
                {
                    r.GetPropertyBlock(_block);
                    _block.SetColor(BaseColor, c);
                    r.SetPropertyBlock(_block);
                }
            }
            _dirty = !neutral;
        }
    }
}
