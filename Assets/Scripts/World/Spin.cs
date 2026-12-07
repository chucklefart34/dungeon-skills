using UnityEngine;

namespace DungeonSkills.World
{
    /// <summary>Slow spin + bob, for crystals and pickups.</summary>
    public class Spin : MonoBehaviour
    {
        public float DegreesPerSecond = 45f;
        public float BobHeight = 0.15f;
        public float BobSpeed = 1.6f;
        Vector3 _origin;

        void Start() => _origin = transform.localPosition;

        void Update()
        {
            transform.Rotate(0f, DegreesPerSecond * Time.deltaTime, 0f, Space.World);
            transform.localPosition = _origin + Vector3.up * (Mathf.Sin(Time.time * BobSpeed) * BobHeight);
        }
    }
}
