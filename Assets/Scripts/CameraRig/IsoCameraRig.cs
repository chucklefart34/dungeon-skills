using DungeonSkills.Input;
using DungeonSkills.Visual;
using UnityEngine;

namespace DungeonSkills.CameraRig
{
    /// <summary>
    /// Fixed-angle isometric-style follow camera. A narrow field of view gives the flat
    /// "isometric" look while keeping real perspective depth. Movement input is made
    /// relative to <see cref="Yaw"/> so "up" on the stick is always "up" on screen.
    /// </summary>
    public class IsoCameraRig : MonoBehaviour
    {
        public static IsoCameraRig Instance { get; private set; }

        public Transform Target;
        public float Yaw = 45f;
        public float Pitch = 42f;
        public float FieldOfView = 30f;
        public float MinDistance = 16f;
        public float MaxDistance = 36f;
        public float FollowSmoothTime = 0.12f;

        float _distance = 25f;
        float _targetDistance = 25f;
        Vector3 _focus;
        Vector3 _velocity;
        Camera _camera;
        float _trauma;

        /// <summary>Screen shake. 0.2 = light tap, 0.5 = heavy hit. Stacks up to 1.</summary>
        public void Shake(float amount) => _trauma = Mathf.Clamp01(_trauma + amount);

        public Camera Camera => _camera;

        public static IsoCameraRig Create(Transform target)
        {
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            var cam = go.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Palette.Get(PaletteColor.WaterDeep);
            cam.nearClipPlane = 1f;
            cam.farClipPlane = 160f;
            go.AddComponent<AudioListener>();
            var rig = go.AddComponent<IsoCameraRig>();
            rig._camera = cam;
            rig.Target = target;
            cam.fieldOfView = rig.FieldOfView;
            rig.SnapToTarget();
            return rig;
        }

        void Awake() => Instance = this;
        void OnDestroy() { if (Instance == this) Instance = null; }

        Vector3? _lastTarget;
        Vector3 _lead;

        public void SnapToTarget()
        {
            if (Target == null) return;
            _lastTarget = null;
            _lead = Vector3.zero;
            _focus = Target.position + Vector3.up * 0.8f;
            _velocity = Vector3.zero;
            Apply();
        }

        void LateUpdate()
        {
            float step = GameInput.ZoomStep;
            if (step != 0f) _targetDistance = Mathf.Clamp(_targetDistance - step * 2.5f, MinDistance, MaxDistance);
            _distance = Mathf.Lerp(_distance, _targetDistance, 1f - Mathf.Exp(-10f * Time.deltaTime));

            if (Target != null)
            {
                // Look a little ahead of where the player is moving so you see what's coming.
                Vector3 move = Vector3.zero;
                if (_lastTarget.HasValue && Time.deltaTime > 0f)
                {
                    move = (Target.position - _lastTarget.Value) / Time.deltaTime;
                    move.y = 0f;
                    if (move.magnitude > 30f) move = Vector3.zero;   // teleports
                }
                _lastTarget = Target.position;
                Vector3 wantedLead = Vector3.ClampMagnitude(move * 0.22f, 1.6f);
                _lead = Vector3.Lerp(_lead, wantedLead, 1f - Mathf.Exp(-3f * Time.deltaTime));
                _focus = Vector3.SmoothDamp(_focus, Target.position + Vector3.up * 0.8f + _lead, ref _velocity, FollowSmoothTime);
            }
            Apply();
        }

        void Apply()
        {
            var rot = Quaternion.Euler(Pitch, Yaw, 0f);
            Vector3 shake = Vector3.zero;
            if (_trauma > 0f)
            {
                float s = _trauma * _trauma * 0.6f;
                float t = Time.unscaledTime * 40f;
                shake = rot * new Vector3((Mathf.PerlinNoise(t, 0f) - 0.5f) * s, (Mathf.PerlinNoise(0f, t) - 0.5f) * s, 0f);
                _trauma = Mathf.Max(0f, _trauma - Time.unscaledDeltaTime * 2.2f);
            }
            transform.SetPositionAndRotation(_focus - rot * Vector3.forward * _distance + shake, rot);
            if (_camera != null) _camera.fieldOfView = FieldOfView;
        }
    }
}
