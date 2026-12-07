using UnityEngine;

namespace DungeonSkills.World
{
    /// <summary>Invisible walls that keep the player on an island, with optional openings for bridges.</summary>
    public static class Boundary
    {
        /// <param name="gapAngles">World angles in degrees (0 = +X / east, 90 = +Z / north) where a segment is left open.</param>
        public static void Ring(Transform parent, Vector3 center, float radius, int segments, params float[] gapAngles)
        {
            var root = new GameObject("Boundary").transform;
            root.SetParent(parent, false);
            float segLen = 2f * Mathf.PI * radius / segments + 0.5f;
            float step = 360f / segments;
            for (int i = 0; i < segments; i++)
            {
                float deg = i * step;
                bool gap = false;
                foreach (float g in gapAngles)
                    if (Mathf.Abs(Mathf.DeltaAngle(deg, g)) < step * 0.5f) gap = true;
                if (gap) continue;

                float a = deg * Mathf.Deg2Rad;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Wall(root, center + dir * (radius + 0.5f) + Vector3.up * 1.5f, Quaternion.LookRotation(dir), new Vector3(segLen, 3f, 1f));
            }
        }

        public static void Wall(Transform parent, Vector3 position, Quaternion rotation, Vector3 size)
        {
            var wall = new GameObject("Wall");
            wall.transform.SetParent(parent, false);
            wall.transform.SetPositionAndRotation(position, rotation);
            wall.AddComponent<BoxCollider>().size = size;
        }
    }
}
