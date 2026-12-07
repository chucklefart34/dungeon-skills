using System.Collections.Generic;
using DungeonSkills.Visual;
using UnityEngine;

namespace DungeonSkills.Combat
{
    /// <summary>Little cubes that burst out when something dies or breaks.</summary>
    public class Shard : MonoBehaviour
    {
        static readonly Dictionary<PaletteColor, Mesh> Meshes = new Dictionary<PaletteColor, Mesh>();

        Vector3 _velocity, _spin;
        float _life, _maxLife, _floorY, _baseScale;

        public static void Burst(Vector3 position, PaletteColor color, int count = 8, float force = 5f, float size = 1f)
        {
            if (!Meshes.TryGetValue(color, out var mesh) || mesh == null)
            {
                var b = new MeshBuilder();
                b.Box(Vector3.zero, Vector3.one * 0.18f, color, null, true);
                mesh = b.ToMesh("Shard");
                Meshes[color] = mesh;
            }
            for (int i = 0; i < count; i++)
            {
                var go = SceneUtil.MeshObject("Shard", mesh, null, position, Random.Range(0f, 360f), size * Random.Range(0.7f, 1.3f), null, false);
                var s = go.AddComponent<Shard>();
                Vector2 r = Random.insideUnitCircle.normalized;
                s._velocity = new Vector3(r.x, 0f, r.y) * force * Random.Range(0.4f, 1f) + Vector3.up * force * Random.Range(0.6f, 1.2f);
                s._spin = Random.insideUnitSphere * 720f;
                s._maxLife = s._life = Random.Range(0.5f, 0.8f);
                s._floorY = position.y - 0.6f;
                s._baseScale = go.transform.localScale.x;
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            _velocity += Vector3.down * 25f * dt;
            Vector3 p = transform.position + _velocity * dt;
            if (p.y < _floorY && _velocity.y < 0f)
            {
                p.y = _floorY;
                _velocity = new Vector3(_velocity.x * 0.5f, -_velocity.y * 0.35f, _velocity.z * 0.5f);
            }
            transform.position = p;
            transform.Rotate(_spin * dt, Space.Self);
            _life -= dt;
            float k = Mathf.Clamp01(_life / (_maxLife * 0.5f));
            transform.localScale = Vector3.one * (_baseScale * Mathf.Max(k, 0.01f));
            if (_life <= 0f) Destroy(gameObject);
        }
    }
}
