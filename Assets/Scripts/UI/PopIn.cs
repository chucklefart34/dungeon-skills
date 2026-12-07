using DungeonSkills.Core;
using UnityEngine;

namespace DungeonSkills.UI
{
    /// <summary>Scales and fades a window in when it opens (and plays the open sound).</summary>
    [RequireComponent(typeof(RectTransform))]
    public class PopIn : MonoBehaviour
    {
        public float Duration = 0.22f;
        public bool Sound = true;
        float _t;
        CanvasGroup _group;

        void Awake()
        {
            _group = GetComponent<CanvasGroup>();
            if (_group == null) _group = gameObject.AddComponent<CanvasGroup>();
        }

        void OnEnable()
        {
            _t = 0f;
            Apply(0f);
            if (Sound && Time.unscaledTime > 1f) Sfx.Play(SfxId.Open, 0.55f);
        }

        void OnDisable()
        {
            if (Sound && Time.unscaledTime > 1f && gameObject.scene.isLoaded) Sfx.Play(SfxId.Close, 0.45f);
        }

        void Update()
        {
            if (_t >= Duration) return;
            _t += Time.unscaledDeltaTime;
            Apply(Mathf.Clamp01(_t / Duration));
        }

        void Apply(float p)
        {
            // Ease-out-back for a little bounce.
            const float c = 1.6f;
            float e = 1f + (c + 1f) * Mathf.Pow(p - 1f, 3f) + c * Mathf.Pow(p - 1f, 2f);
            float s = Mathf.LerpUnclamped(0.88f, 1f, e);
            transform.localScale = new Vector3(s, s, 1f);
            if (_group != null) _group.alpha = Mathf.Clamp01(p * 1.6f);
        }
    }
}
