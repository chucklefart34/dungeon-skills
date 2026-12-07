using DungeonSkills.Combat;
using DungeonSkills.Visual;
using UnityEngine;

namespace DungeonSkills.Player
{
    /// <summary>The Chicken's giant egg: arcs to the target and explodes.</summary>
    public class EggBombProjectile : MonoBehaviour
    {
        Vector3 _from, _to;
        float _t, _damage;
        const float FlightTime = 0.6f;
        static Mesh _mesh;

        public static void Launch(Vector3 from, Vector3 to, float damage)
        {
            if (_mesh == null)
            {
                var b = new MeshBuilder();
                b.Blob(Vector3.zero, new Vector3(0.28f, 0.36f, 0.28f), PaletteColor.Feather, 77, 0.05f);
                b.Blob(new Vector3(0.08f, 0.12f, 0.14f), Vector3.one * 0.06f, PaletteColor.FlowerRed, 78, 0.1f);
                _mesh = b.ToMesh("EggBomb");
            }
            var go = SceneUtil.MeshObject("EggBomb", _mesh, null, from);
            var e = go.AddComponent<EggBombProjectile>();
            e._from = from;
            e._to = to + Vector3.up * 0.3f;
            e._damage = damage;
        }

        void Update()
        {
            _t += Time.deltaTime / FlightTime;
            float t = Mathf.Clamp01(_t);
            Vector3 p = Vector3.Lerp(_from, _to, t) + Vector3.up * Mathf.Sin(t * Mathf.PI) * 2.5f;
            transform.position = p;
            transform.Rotate(400f * Time.deltaTime, 0f, 200f * Time.deltaTime);
            if (_t < 1f) return;
            Shard.Burst(_to, PaletteColor.Feather, 16, 7f);
            Shard.Burst(_to, PaletteColor.Beak, 10, 6f);
            PlayerAbility.Explode(_to, 3.5f, _damage, 11f);
            Destroy(gameObject);
        }
    }
}
