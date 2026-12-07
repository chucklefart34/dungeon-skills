using System.Collections.Generic;
using UnityEngine;

namespace DungeonSkills.Dungeon
{
    public enum RoomType { Start, Combat, Crystal, End }

    /// <summary>One room on the dungeon grid.</summary>
    public class RoomNode
    {
        public int Index;
        public Vector2Int Cell;
        public RoomType Type;
        public int Depth;
        /// <summary>Doors in order North, East, South, West.</summary>
        public readonly bool[] Doors = new bool[4];
        public readonly List<RoomNode> Neighbors = new List<RoomNode>();
        public bool Discovered;
    }

    /// <summary>
    /// Generates a room graph on a grid from a seed: grows outward from the start room,
    /// adds an occasional loop, then makes the deepest room the end room.
    /// Same seed = same dungeon (useful for testing, and for multiplayer later).
    /// </summary>
    public class DungeonLayout
    {
        public static readonly Vector2Int[] Dirs = { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left };

        public readonly List<RoomNode> Rooms = new List<RoomNode>();
        public readonly Dictionary<Vector2Int, RoomNode> ByCell = new Dictionary<Vector2Int, RoomNode>();
        public RoomNode Start, End;
        public int Seed;

        public static DungeonLayout Generate(int seed, int roomCount)
        {
            var rng = new System.Random(seed);
            var layout = new DungeonLayout { Seed = seed };
            layout.Start = layout.AddRoom(Vector2Int.zero);

            int attempts = 0;
            while (layout.Rooms.Count < roomCount && attempts++ < 1000)
            {
                // Favour growing from recent rooms for longer, branchier paths.
                int pick = rng.NextDouble() < 0.6
                    ? Mathf.Max(0, layout.Rooms.Count - 1 - rng.Next(3))
                    : rng.Next(layout.Rooms.Count);
                var from = layout.Rooms[pick];
                int d = rng.Next(4);
                var cell = from.Cell + Dirs[d];
                if (layout.ByCell.ContainsKey(cell)) continue;

                // Avoid tight clumps: skip cells that already touch 2+ rooms most of the time.
                int touching = 0;
                foreach (var dir in Dirs) if (layout.ByCell.ContainsKey(cell + dir)) touching++;
                if (touching >= 2 && rng.NextDouble() < 0.75) continue;

                var room = layout.AddRoom(cell);
                Connect(from, room, d);
            }

            // A couple of loops so it isn't a pure tree.
            int loops = 0;
            foreach (var room in layout.Rooms)
            {
                if (loops >= 2) break;
                for (int d = 0; d < 4; d++)
                {
                    if (room.Doors[d] || !layout.ByCell.TryGetValue(room.Cell + Dirs[d], out var other)) continue;
                    if (room == layout.Start || other == layout.Start || rng.NextDouble() > 0.25) continue;
                    Connect(room, other, d);
                    loops++;
                    break;
                }
            }

            layout.ComputeDepths();
            layout.End = layout.Start;
            foreach (var r in layout.Rooms)
                if (r.Depth > layout.End.Depth) layout.End = r;

            foreach (var r in layout.Rooms)
            {
                if (r == layout.Start) r.Type = RoomType.Start;
                else if (r == layout.End) r.Type = RoomType.End;
                else r.Type = rng.NextDouble() < 0.3 ? RoomType.Crystal : RoomType.Combat;
            }
            layout.Start.Discovered = true;
            return layout;
        }

        RoomNode AddRoom(Vector2Int cell)
        {
            var r = new RoomNode { Cell = cell, Index = Rooms.Count };
            Rooms.Add(r);
            ByCell[cell] = r;
            return r;
        }

        static void Connect(RoomNode a, RoomNode b, int dirFromA)
        {
            a.Doors[dirFromA] = true;
            b.Doors[(dirFromA + 2) % 4] = true;
            a.Neighbors.Add(b);
            b.Neighbors.Add(a);
        }

        void ComputeDepths()
        {
            foreach (var r in Rooms) r.Depth = -1;
            var queue = new Queue<RoomNode>();
            Start.Depth = 0;
            queue.Enqueue(Start);
            while (queue.Count > 0)
            {
                var r = queue.Dequeue();
                foreach (var n in r.Neighbors)
                {
                    if (n.Depth >= 0) continue;
                    n.Depth = r.Depth + 1;
                    queue.Enqueue(n);
                }
            }
        }
    }
}
