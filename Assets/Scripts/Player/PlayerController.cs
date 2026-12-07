using DungeonSkills.CameraRig;
using DungeonSkills.Input;
using UnityEngine;

namespace DungeonSkills.Player
{
    /// <summary>
    /// Free movement relative to the camera, using a CharacterController for collisions.
    /// Kept deliberately simple: movement code only reads <see cref="GameInput"/>, which
    /// makes it easy to drive from a network snapshot later for multiplayer.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        public float MoveSpeed = 6.5f;
        public float Acceleration = 40f;
        public float TurnSpeed = 900f;
        public float Gravity = -30f;

        CharacterController _controller;
        PlayerAvatar _avatar;
        Vector3 _planarVelocity;
        float _verticalVelocity;

        public static PlayerController Create(Vector3 position)
        {
            var go = new GameObject("Player");
            go.transform.position = position;
            var cc = go.AddComponent<CharacterController>();
            cc.height = 1.6f;
            cc.radius = 0.35f;
            cc.center = new Vector3(0f, 0.8f, 0f);
            cc.stepOffset = 0.35f;
            cc.skinWidth = 0.04f;
            var pc = go.AddComponent<PlayerController>();
            pc._avatar = PlayerAvatar.Create(go.transform);
            go.AddComponent<PlayerInteractor>();
            return pc;
        }

        void Awake() => _controller = GetComponent<CharacterController>();

        void Update()
        {
            float dt = Time.deltaTime;
            Vector2 input = GameInput.Move;

            float yaw = IsoCameraRig.Instance != null ? IsoCameraRig.Instance.Yaw : 45f;
            Vector3 wishDir = Quaternion.Euler(0f, yaw, 0f) * new Vector3(input.x, 0f, input.y);
            _planarVelocity = Vector3.MoveTowards(_planarVelocity, wishDir * MoveSpeed, Acceleration * dt);

            if (_controller.isGrounded && _verticalVelocity < 0f) _verticalVelocity = -2f;
            _verticalVelocity += Gravity * dt;

            _controller.Move((_planarVelocity + Vector3.up * _verticalVelocity) * dt);

            if (wishDir.sqrMagnitude > 0.0025f)
            {
                var targetRot = Quaternion.LookRotation(wishDir, Vector3.up);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRot, TurnSpeed * dt);
            }

            if (_avatar != null) _avatar.Animate(_planarVelocity.magnitude / MoveSpeed, dt);

            // Safety net: if we ever fall out of the world, come back to the spawn point.
            if (transform.position.y < -20f) Teleport(new Vector3(0f, 1f, -4f));
        }

        public void Teleport(Vector3 position)
        {
            _controller.enabled = false;
            transform.position = position;
            _controller.enabled = true;
            _planarVelocity = Vector3.zero;
            _verticalVelocity = 0f;
            if (IsoCameraRig.Instance != null) IsoCameraRig.Instance.SnapToTarget();
        }
    }
}
