using System.Collections.Generic;
using DungeonSkills.Dungeon;
using DungeonSkills.Player;
using UnityEngine;
using UnityEngine.UI;

namespace DungeonSkills.UI
{
    /// <summary>
    /// A small map of the rooms you've found. Unexplored rooms next to explored ones show as
    /// faint outlines, so you can see where the unexplored doors lead.
    /// </summary>
    public class DungeonMinimap : MonoBehaviour
    {
        const float CellPx = 30f;
        const float RoomPx = 22f;

        DungeonRun _run;
        RectTransform _content, _playerDot;
        readonly Dictionary<RoomNode, Image> _rooms = new Dictionary<RoomNode, Image>();
        readonly List<(RoomNode a, RoomNode b, Image img)> _links = new List<(RoomNode, RoomNode, Image)>();
        Vector2 _offset;

        static readonly Color Unknown = new Color(1f, 1f, 1f, 0.12f);
        static readonly Color Explored = new Color(0.55f, 0.6f, 0.75f, 0.9f);
        static readonly Color Current = new Color(1f, 0.9f, 0.55f, 1f);
        static readonly Color StartColor = new Color(0.55f, 0.85f, 1f, 0.95f);
        static readonly Color EndColor = new Color(0.85f, 0.5f, 1f, 0.95f);

        public static DungeonMinimap Create(Transform parent, DungeonRun run)
        {
            var layout = run.Layout;
            int minX = int.MaxValue, minY = int.MaxValue, maxX = int.MinValue, maxY = int.MinValue;
            foreach (var r in layout.Rooms)
            {
                minX = Mathf.Min(minX, r.Cell.x); maxX = Mathf.Max(maxX, r.Cell.x);
                minY = Mathf.Min(minY, r.Cell.y); maxY = Mathf.Max(maxY, r.Cell.y);
            }
            var size = new Vector2((maxX - minX + 1) * CellPx + 24f, (maxY - minY + 1) * CellPx + 24f);

            var rt = UiFactory.MakeRect("Minimap", parent, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-36f, -176f), size);
            UiFactory.MakeImage(rt, "MinimapBg", new Color(0.05f, 0.05f, 0.09f, 0.7f));
            var map = rt.gameObject.AddComponent<DungeonMinimap>();
            map._run = run;
            map._content = UiFactory.Stretch("Content", rt);
            map._offset = new Vector2(-minX * CellPx + 12f + CellPx * 0.5f, -minY * CellPx + 12f + CellPx * 0.5f);

            // Links first so rooms draw over them.
            foreach (var r in layout.Rooms)
            {
                for (int d = 0; d < 2; d++)
                {
                    if (!r.Doors[d]) continue;
                    var other = layout.ByCell[r.Cell + DungeonLayout.Dirs[d]];
                    Vector2 a = map.CellPos(r.Cell), b = map.CellPos(other.Cell);
                    var link = UiFactory.MakeRect("Link", map._content, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f), (a + b) * 0.5f,
                        d == 0 ? new Vector2(6f, CellPx) : new Vector2(CellPx, 6f));
                    map._links.Add((r, other, UiFactory.MakeImage(link, "Link", Unknown)));
                }
            }
            foreach (var r in layout.Rooms)
            {
                var room = UiFactory.MakeRect("Room", map._content, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f), map.CellPos(r.Cell), new Vector2(RoomPx, RoomPx));
                map._rooms[r] = UiFactory.MakeImage(room, "Room", Unknown);
            }
            map._playerDot = UiFactory.MakeRect("Player", map._content, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(10f, 10f));
            UiFactory.MakeImage(map._playerDot, "Player", Color.white, UiFactory.Circle);
            return map;
        }

        Vector2 CellPos(Vector2Int cell) => new Vector2(cell.x * CellPx, cell.y * CellPx) + _offset;

        void Update()
        {
            if (_run == null) { Destroy(gameObject); return; }

            foreach (var kv in _rooms)
            {
                var r = kv.Key;
                bool known = r.Discovered;
                bool adjacent = false;
                if (!known) foreach (var n in r.Neighbors) if (n.Discovered) { adjacent = true; break; }
                kv.Value.enabled = known || adjacent;
                if (!known) { kv.Value.color = Unknown; continue; }
                kv.Value.color = r == _run.CurrentRoom ? Current
                    : r.Type == RoomType.Start ? StartColor
                    : r.Type == RoomType.End ? EndColor
                    : Explored;
            }
            foreach (var (a, b, img) in _links)
            {
                img.enabled = a.Discovered || b.Discovered;
                img.color = a.Discovered && b.Discovered ? Explored : Unknown;
            }

            var player = PlayerController.Instance;
            if (player != null)
            {
                Vector3 local = (player.transform.position - _run.Origin) / DungeonBuilder.CellSize;
                _playerDot.anchoredPosition = new Vector2(local.x * CellPx, local.z * CellPx) + _offset;
            }
        }
    }
}
