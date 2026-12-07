using DungeonSkills.Visual;
using UnityEngine;
using UnityEngine.Rendering;

namespace DungeonSkills.Dungeon
{
    /// <summary>
    /// Turns a <see cref="DungeonLayout"/> into geometry using a modular kit: every room is
    /// the same footprint, so rooms snap together on an 18 m grid with short corridors.
    ///
    /// Camera-friendly walls: the camera looks north-east, so the north and east walls are
    /// full height and the south and west walls are "cut away" to knee height. The player
    /// is never hidden behind a wall, and no per-frame fading is needed.
    /// </summary>
    public static class DungeonBuilder
    {
        public const float CellSize = 18f;
        public const float Half = 7f;          // half the interior size of a room
        public const float WallThickness = 1f;
        public const float DoorHalf = 2f;
        public const float WallHeight = 3.4f;
        public const float CutHeight = 0.6f;

        static readonly Vector3[] Normals = { Vector3.forward, Vector3.right, Vector3.back, Vector3.left };

        public static Vector3 RoomCenter(Vector3 origin, Vector2Int cell) =>
            origin + new Vector3(cell.x * CellSize, 0f, cell.y * CellSize);

        /// <summary>Which room cell a world position is in (rooms only, not corridors).</summary>
        public static bool TryGetCell(Vector3 origin, Vector3 world, out Vector2Int cell)
        {
            Vector3 local = world - origin;
            cell = new Vector2Int(Mathf.RoundToInt(local.x / CellSize), Mathf.RoundToInt(local.z / CellSize));
            Vector3 c = RoomCenter(origin, cell);
            return Mathf.Abs(world.x - c.x) <= Half + 0.5f && Mathf.Abs(world.z - c.z) <= Half + 0.5f;
        }

        static bool IsTall(Vector3 outward) => outward.x > 0.5f || outward.z > 0.5f;

        public static Transform Build(DungeonLayout layout, DungeonDefinition def, Vector3 origin)
        {
            var root = new GameObject("Dungeon_" + def.Id).transform;
            var rng = new System.Random(layout.Seed * 31 + 7);
            foreach (var room in layout.Rooms) BuildRoom(root, room, def, origin, rng);
            foreach (var room in layout.Rooms)
            {
                if (room.Doors[0]) BuildCorridor(root, room, 0, def, origin, rng);
                if (room.Doors[1]) BuildCorridor(root, room, 1, def, origin, rng);
            }
            return root;
        }

        // ------------------------------------------------------------ Rooms

        static void BuildRoom(Transform root, RoomNode room, DungeonDefinition def, Vector3 origin, System.Random rng)
        {
            Vector3 c = RoomCenter(origin, room.Cell);
            var go = new GameObject($"Room_{room.Index}_{room.Type}");
            go.transform.SetParent(root, false);
            go.transform.position = c;

            var b = new MeshBuilder();
            var glow = new MeshBuilder();
            float outer = Half + WallThickness;

            // Floor slab with a scattering of lighter tiles.
            b.Box(new Vector3(0f, -0.5f, 0f), new Vector3(outer * 2f, 1f, outer * 2f), def.WallAlt, def.Floor);
            for (float x = -Half; x < Half - 0.01f; x += 2f)
            for (float z = -Half; z < Half - 0.01f; z += 2f)
            {
                if (rng.NextDouble() > 0.3) continue;
                float i = 0.12f;
                b.Quad(new Vector3(x + i, 0.01f, z + i), new Vector3(x + i, 0.01f, z + 2f - i),
                    new Vector3(x + 2f - i, 0.01f, z + 2f - i), new Vector3(x + 2f - i, 0.01f, z + i), def.FloorAlt, Vector3.down);
            }
            SceneUtil.AddBox(go, new Vector3(0f, -0.5f, 0f), new Vector3(outer * 2f, 1f, outer * 2f));

            for (int d = 0; d < 4; d++) BuildRoomWall(go, b, glow, Normals[d], room.Doors[d], def, rng);

            // Corner pillars (the south-west one is cut down like its walls).
            for (int sx = -1; sx <= 1; sx += 2)
            for (int sz = -1; sz <= 1; sz += 2)
            {
                bool cut = sx < 0 && sz < 0;
                float h = cut ? CutHeight + 0.2f : WallHeight + 0.4f;
                var p = new Vector3(sx * (Half + WallThickness * 0.5f), h * 0.5f, sz * (Half + WallThickness * 0.5f));
                b.Box(p, new Vector3(1.5f, h, 1.5f), def.WallAlt, def.WallTop);
                if (!cut) b.Box(p + Vector3.up * (h * 0.5f - 0.15f), new Vector3(1.7f, 0.3f, 1.7f), def.Beam);
            }

            // Rubble to break up the floor (kept clear of the door lanes).
            int rubble = rng.Next(1, 4);
            for (int i = 0; i < rubble; i++)
            {
                float rx = (float)(rng.NextDouble() * 1.4 + 2.8) * (rng.Next(2) == 0 ? -1f : 1f);
                float rz = (float)(rng.NextDouble() * 1.4 + 2.8) * (rng.Next(2) == 0 ? -1f : 1f);
                var p = new Vector3(rx, 0f, rz);
                float s = 0.5f + (float)rng.NextDouble() * 0.5f;
                b.Blob(p + Vector3.up * 0.3f * s, new Vector3(0.9f, 0.6f, 0.8f) * s, def.Wall, rng.Next(), 0.3f);
                if (rng.NextDouble() < 0.6)
                    CrystalCluster(glow, p + new Vector3(0.3f, 0.2f, 0.2f) * s, def, rng, 0.6f);
                var col = new GameObject("Rubble");
                col.transform.SetParent(go.transform, false);
                col.transform.localPosition = p + Vector3.up * 0.4f;
                col.AddComponent<SphereCollider>().radius = 0.7f * s;
            }

            if (room.Type == RoomType.Crystal || room.Type == RoomType.End)
            {
                float scale = room.Type == RoomType.End ? 1.6f : 1f;
                b.Blob(new Vector3(0f, 0.3f, 0f), new Vector3(1.4f, 0.5f, 1.4f) * scale, def.WallAlt, rng.Next(), 0.25f);
                glow.Crystal(new Vector3(0f, 0.6f * scale, 0f), 0.5f * scale, 2.6f * scale, def.CrystalA, 6);
                for (int i = 0; i < 4; i++)
                {
                    float a = i * 90f + (float)rng.NextDouble() * 40f;
                    glow.SetTransform(Quaternion.Euler(0f, a, 0f) * new Vector3(0.75f * scale, 0.3f, 0f), Quaternion.Euler(0f, a, -30f));
                    glow.Crystal(Vector3.zero, 0.25f * scale, 1.2f * scale, i % 2 == 0 ? def.CrystalB : def.CrystalA, 5);
                }
                glow.ResetTransform();
                var col = new GameObject("CrystalFormation");
                col.transform.SetParent(go.transform, false);
                col.transform.localPosition = Vector3.up;
                var cap = col.AddComponent<CapsuleCollider>();
                cap.radius = 1.2f * scale;
                cap.height = 2f;
                AddLight(go.transform, new Vector3(0f, 2.5f, 0f), def.CrystalLight, 10f * scale, 1.8f);
            }

            SceneUtil.MeshObject("RoomMesh", b.ToMesh("Room"), go.transform, Vector3.zero);
            SceneUtil.MeshObject("RoomGlow", glow.ToMesh("RoomGlow"), go.transform, Vector3.zero, 0f, 1f, LowPolyMaterials.Glow, false);
        }

        static void BuildRoomWall(GameObject room, MeshBuilder b, MeshBuilder glow, Vector3 n, bool door, DungeonDefinition def, System.Random rng)
        {
            bool tall = IsTall(n);
            Vector3 t = new Vector3(n.z, 0f, -n.x);
            Vector3 line = n * (Half + WallThickness * 0.5f);
            var rot = Quaternion.LookRotation(n);
            float extent = Half + WallThickness;

            // Visual segments (2 m each, slightly uneven heights on tall walls).
            int index = 0;
            for (float s = -extent + 1f; s < extent; s += 2f, index++)
            {
                if (door && Mathf.Abs(s) < DoorHalf) continue;
                float h = tall ? WallHeight + (float)(rng.NextDouble() - 0.5) * 0.4f : CutHeight;
                b.SetTransform(line + t * s + Vector3.up * (h * 0.5f), rot);
                b.Box(Vector3.zero, new Vector3(2f, h, WallThickness), index % 2 == 0 ? def.Wall : def.WallAlt, def.WallTop);
            }
            b.ResetTransform();

            if (tall)
            {
                // Mine supports: posts and a long beam along the wall.
                foreach (float s in new[] { -4.5f, 4.5f })
                {
                    b.SetTransform(line - n * 0.7f + t * s + Vector3.up * (WallHeight * 0.5f), rot);
                    b.Box(Vector3.zero, new Vector3(0.35f, WallHeight, 0.35f), def.Beam);
                }
                b.SetTransform(line - n * 0.7f + Vector3.up * (WallHeight - 0.2f), rot);
                b.Box(Vector3.zero, new Vector3(Half * 2f, 0.3f, 0.35f), def.Beam);
                b.ResetTransform();

                // Glowing crystals growing from the wall base.
                int clusters = rng.Next(2, 4);
                for (int i = 0; i < clusters; i++)
                {
                    float s = (float)(rng.NextDouble() * 2 - 1) * (Half - 1f);
                    if (door && Mathf.Abs(s) < DoorHalf + 0.8f) continue;
                    CrystalCluster(glow, line - n * (WallThickness * 0.5f + 0.25f) + t * s, def, rng, 1f);
                }

                // A torch on the north wall.
                if (n.z > 0.5f)
                {
                    float s = door ? 3.3f : 0f;
                    Vector3 p = line - n * 0.75f + t * s + Vector3.up * 2.1f;
                    b.Box(p, new Vector3(0.2f, 0.5f, 0.2f), def.Beam);
                    glow.Prism(p + Vector3.up * 0.25f, 0.16f, 0f, 0.45f, 5, PaletteColor.Ember);
                    AddLight(room.transform, p + Vector3.up * 0.4f - n * 0.6f, def.TorchLight, 11f, 1.6f);
                }
            }
            else
            {
                // A few loose rocks on top of the cut-away wall.
                if (rng.NextDouble() < 0.6)
                {
                    float s = (float)(rng.NextDouble() * 2 - 1) * (Half - 1f);
                    if (!door || Mathf.Abs(s) > DoorHalf + 0.5f)
                        b.Blob(line + t * s + Vector3.up * (CutHeight + 0.15f), new Vector3(0.45f, 0.25f, 0.4f), def.WallAlt, rng.Next(), 0.3f);
                }
            }

            // Door frame.
            if (door)
            {
                float postH = tall ? WallHeight : CutHeight + 0.5f;
                foreach (float s in new[] { -DoorHalf - 0.2f, DoorHalf + 0.2f })
                {
                    b.SetTransform(line + t * s + Vector3.up * (postH * 0.5f), rot);
                    b.Box(Vector3.zero, new Vector3(0.45f, postH, WallThickness + 0.2f), def.Beam);
                }
                b.ResetTransform();
            }

            // Colliders always cover the full height, even for cut-away walls.
            if (door)
            {
                float len = extent - DoorHalf;
                WallCollider(room.transform, line + t * (DoorHalf + len * 0.5f), rot, len);
                WallCollider(room.transform, line - t * (DoorHalf + len * 0.5f), rot, len);
            }
            else WallCollider(room.transform, line, rot, extent * 2f);
        }

        // ------------------------------------------------------------ Corridors

        static void BuildCorridor(Transform root, RoomNode room, int dir, DungeonDefinition def, Vector3 origin, System.Random rng)
        {
            Vector3 n = Normals[dir];
            Vector3 c = RoomCenter(origin, room.Cell) + n * (CellSize * 0.5f);
            var go = new GameObject($"Corridor_{room.Index}_{dir}");
            go.transform.SetParent(root, false);
            go.transform.position = c;

            float len = CellSize - Half * 2f; // 4 m gap between rooms
            Vector3 t = new Vector3(n.z, 0f, -n.x);
            var rot = Quaternion.LookRotation(n);
            var b = new MeshBuilder();
            var glow = new MeshBuilder();

            float width = DoorHalf * 2f + WallThickness * 2f;
            b.SetTransform(new Vector3(0f, -0.5f, 0f), rot);
            b.Box(Vector3.zero, new Vector3(width, 1f, len + 0.2f), def.WallAlt, def.Floor);
            b.ResetTransform();
            var floor = SceneUtil.AddBox(go, new Vector3(0f, -0.5f, 0f), Vector3.one);
            floor.size = dir == 0 ? new Vector3(width, 1f, len + 1f) : new Vector3(len + 1f, 1f, width);

            foreach (float side in new[] { -1f, 1f })
            {
                Vector3 outward = t * side;
                bool tall = IsTall(outward);
                float h = tall ? WallHeight - 0.2f : CutHeight;
                Vector3 p = outward * (DoorHalf + WallThickness * 0.5f);
                b.SetTransform(p + Vector3.up * (h * 0.5f), rot);
                b.Box(Vector3.zero, new Vector3(WallThickness, h, len + 0.4f), def.Wall, def.WallTop);
                b.ResetTransform();
                if (tall)
                {
                    b.Box(p - outward * 0.6f + Vector3.up * (WallHeight * 0.5f), new Vector3(0.35f, WallHeight, 0.35f), def.Beam);
                    if (rng.NextDouble() < 0.7)
                        CrystalCluster(glow, p - outward * (WallThickness * 0.5f + 0.2f) + n * (float)(rng.NextDouble() - 0.5) * 2f, def, rng, 0.8f);
                }
                var wall = new GameObject("CorridorWall");
                wall.transform.SetParent(go.transform, false);
                wall.transform.localPosition = p + Vector3.up * 1.5f;
                wall.transform.localRotation = rot;
                wall.AddComponent<BoxCollider>().size = new Vector3(WallThickness, 3f, len + 0.4f);
            }

            SceneUtil.MeshObject("CorridorMesh", b.ToMesh("Corridor"), go.transform, Vector3.zero);
            if (glow.VertexCount > 0)
                SceneUtil.MeshObject("CorridorGlow", glow.ToMesh("CorridorGlow"), go.transform, Vector3.zero, 0f, 1f, LowPolyMaterials.Glow, false);
        }

        // ------------------------------------------------------------ Helpers

        static void CrystalCluster(MeshBuilder glow, Vector3 basePos, DungeonDefinition def, System.Random rng, float scale)
        {
            int count = rng.Next(2, 4);
            for (int i = 0; i < count; i++)
            {
                float yaw = (float)rng.NextDouble() * 360f;
                float tilt = (float)(rng.NextDouble() * 50 - 25);
                Vector3 offset = Quaternion.Euler(0f, yaw, 0f) * new Vector3(0.18f * i * scale, 0f, 0f);
                glow.SetTransform(basePos + offset, Quaternion.Euler(tilt, yaw, tilt * 0.5f));
                float h = (0.5f + (float)rng.NextDouble() * 0.6f) * scale;
                glow.Crystal(Vector3.up * h * 0.35f, 0.1f * scale + h * 0.08f, h, i == 0 ? def.CrystalA : def.CrystalB, 5);
            }
            glow.ResetTransform();
        }

        static void WallCollider(Transform parent, Vector3 localPos, Quaternion rot, float length)
        {
            var wall = new GameObject("WallCollider");
            wall.transform.SetParent(parent, false);
            wall.transform.localPosition = localPos + Vector3.up * 1.5f;
            wall.transform.localRotation = rot;
            wall.AddComponent<BoxCollider>().size = new Vector3(length, 3f, WallThickness);
        }

        static void AddLight(Transform parent, Vector3 localPos, Color color, float range, float intensity)
        {
            var l = new GameObject("Light").AddComponent<Light>();
            l.transform.SetParent(parent, false);
            l.transform.localPosition = localPos;
            l.type = LightType.Point;
            l.color = color;
            l.range = range;
            l.intensity = intensity;
            l.shadows = LightShadows.None;
            l.renderMode = LightRenderMode.Auto;
        }
    }
}
