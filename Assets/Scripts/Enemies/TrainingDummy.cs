using DungeonSkills.Combat;
using DungeonSkills.Visual;
using UnityEngine;

namespace DungeonSkills.Enemies
{
    /// <summary>A straw dummy that never dies: hit it to see your damage numbers and combos.</summary>
    public class TrainingDummy : MonoBehaviour
    {
        Health _health;
        FlashController _flash;
        Transform _pivot;
        float _wobble, _wobbleVel;
        Vector3 _wobbleAxis = Vector3.right;

        public static TrainingDummy Create(Transform parent, Vector3 position, float yaw)
        {
            var go = new GameObject("TrainingDummy");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);

            var dummy = go.AddComponent<TrainingDummy>();
            dummy._pivot = new GameObject("Pivot").transform;
            dummy._pivot.SetParent(go.transform, false);
            SceneUtil.MeshObject("Dummy", DummyMesh(), dummy._pivot, Vector3.zero);

            var col = go.AddComponent<CapsuleCollider>();
            col.radius = 0.4f;
            col.height = 1.8f;
            col.center = new Vector3(0f, 0.9f, 0f);

            dummy._flash = go.AddComponent<FlashController>();
            dummy._health = go.AddComponent<Health>();
            dummy._health.Team = Team.Neutral;
            dummy._health.BarHeight = 2.1f;
            dummy._health.SetMax(100000f);
            dummy._health.Damaged += dummy.OnDamaged;
            return dummy;
        }

        void OnDamaged(DamageInfo info)
        {
            _flash.Flash();
            Vector3 away = transform.position - info.SourcePosition;
            away.y = 0f;
            if (away.sqrMagnitude > 0.0001f) _wobbleAxis = Vector3.Cross(Vector3.up, away.normalized);
            _wobbleVel += info.Knockback * 30f;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            // Damped spring back to upright.
            _wobbleVel += (-_wobble * 120f - _wobbleVel * 8f) * dt;
            _wobble += _wobbleVel * dt;
            _pivot.rotation = Quaternion.AngleAxis(_wobble, _wobbleAxis) * transform.rotation;
            if (Time.time - _health.LastDamageTime > 3f && _health.Current < _health.Max) _health.Revive();
        }

        static Mesh _mesh;
        static Mesh DummyMesh()
        {
            if (_mesh != null) return _mesh;
            var b = new MeshBuilder();
            b.Box(new Vector3(0f, 0.6f, 0f), new Vector3(0.14f, 1.2f, 0.14f), PaletteColor.WoodDark);
            b.Prism(new Vector3(0f, 0f, 0f), 0.4f, 0.34f, 0.12f, 6, PaletteColor.WoodDark, PaletteColor.Wood);
            b.Prism(new Vector3(0f, 0.75f, 0f), 0.3f, 0.34f, 0.65f, 6, PaletteColor.Sand, PaletteColor.Sand, 15f, true);
            b.Box(new Vector3(0f, 1.15f, 0f), new Vector3(1.1f, 0.12f, 0.12f), PaletteColor.Wood);
            b.Blob(new Vector3(0f, 1.6f, 0f), new Vector3(0.26f, 0.28f, 0.26f), PaletteColor.Sand, 31, 0.12f);
            b.Box(new Vector3(0f, 1.62f, 0.25f), new Vector3(0.16f, 0.16f, 0.03f), PaletteColor.FlowerRed);
            b.Box(new Vector3(0f, 1.0f, 0.33f), new Vector3(0.22f, 0.22f, 0.03f), PaletteColor.FlowerRed);
            _mesh = b.ToMesh("Dummy");
            return _mesh;
        }
    }
}
