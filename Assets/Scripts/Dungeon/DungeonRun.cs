using System.Collections.Generic;
using DungeonSkills.Enemies;
using DungeonSkills.Mining;
using DungeonSkills.Player;
using DungeonSkills.UI;
using DungeonSkills.Visual;
using UnityEngine;

namespace DungeonSkills.Dungeon
{
    /// <summary>
    /// One trip into a dungeon: owns the generated geometry and enemies, tracks which room
    /// the player is in, discovered rooms and cleared rooms. Destroyed when the player leaves.
    /// (Entry cost, extraction and losing the Run Bag hook in here in milestone 8.)
    /// </summary>
    public class DungeonRun : MonoBehaviour
    {
        public static DungeonRun Current { get; private set; }

        public DungeonDefinition Def { get; private set; }
        public DungeonLayout Layout { get; private set; }
        public Vector3 Origin { get; private set; }
        public Vector3 SpawnPoint { get; private set; }
        public RoomNode CurrentRoom { get; private set; }
        public int EnemiesRemaining { get; private set; }
        public int RoomsDiscovered { get; private set; }
        public int RoomsCleared { get; private set; }
        public bool ExtractionOpen { get; private set; }

        readonly Dictionary<RoomNode, int> _alive = new Dictionary<RoomNode, int>();
        readonly Dictionary<Vector2Int, Transform> _roomRoots = new Dictionary<Vector2Int, Transform>();

        public static DungeonRun Begin(DungeonDefinition def, int seed, Vector3 origin)
        {
            var rng = new System.Random(seed);
            int rooms = rng.Next(def.MinRooms, def.MaxRooms + 1);
            var layout = DungeonLayout.Generate(seed, rooms);
            var root = DungeonBuilder.Build(layout, def, origin);

            var run = root.gameObject.AddComponent<DungeonRun>();
            run.Def = def;
            run.Layout = layout;
            run.Origin = origin;
            run.SpawnPoint = DungeonBuilder.RoomCenter(origin, layout.Start.Cell) + new Vector3(0f, 0.1f, -3f);
            run.RoomsDiscovered = 1;
            run.CurrentRoom = layout.Start;
            foreach (Transform child in root)
            {
                var room = layout.Rooms.Find(r => child.name.StartsWith($"Room_{r.Index}_"));
                if (room != null) run._roomRoots[room.Cell] = child;
            }
            run.BuildExitPortal();
            run.Populate(rng);
            Current = run;
            return run;
        }

        void OnDestroy()
        {
            if (Current == this) Current = null;
        }

        void BuildExitPortal()
        {
            Vector3 c = DungeonBuilder.RoomCenter(Origin, Layout.Start.Cell);
            var parent = _roomRoots.TryGetValue(Layout.Start.Cell, out var t) ? t : transform;
            var pos = c + new Vector3(0f, 0f, 3.5f);
            var arch = SceneUtil.MeshObject("ExitPortal", PropFactory.PortalArch(), parent, Vector3.zero, 180f, 0.8f);
            arch.transform.position = pos;
            SceneUtil.AddBox(arch, new Vector3(-1.55f, 1.8f, 0f), new Vector3(0.9f, 3.6f, 0.9f));
            SceneUtil.AddBox(arch, new Vector3(1.55f, 1.8f, 0f), new Vector3(0.9f, 3.6f, 0.9f));
            var pane = SceneUtil.MeshObject("ExitPane", PropFactory.PortalPane(), parent, Vector3.zero, 180f, 0.8f, LowPolyMaterials.Glow, false);
            pane.transform.position = pos;

            var use = new GameObject("Interact_Exit");
            use.transform.SetParent(pane.transform, false);
            use.transform.localPosition = new Vector3(0f, 0f, 1.4f);
            var it = use.AddComponent<Interactable>();
            it.DisplayName = "Exit Portal (leave early)";
            it.Verb = "Use";
            it.Radius = 2.8f;
            it.OnInteract = () =>
            {
                if (Core.GameRoot.Instance != null) Core.GameRoot.Instance.RequestEarlyExit();
            };
        }

        void Populate(System.Random rng)
        {
            foreach (var room in Layout.Rooms)
            {
                int count;
                switch (room.Type)
                {
                    case RoomType.Start: count = 0; break;
                    case RoomType.Crystal: count = 1 + room.Depth / 3; break;
                    case RoomType.End: count = Mathf.Min(7, 4 + room.Depth / 2); break;
                    default: count = Mathf.Min(6, 2 + room.Depth / 2); break;
                }
                _alive[room] = count;
                EnemiesRemaining += count;

                Vector3 c = DungeonBuilder.RoomCenter(Origin, room.Cell);
                var parent = _roomRoots.TryGetValue(room.Cell, out var t) ? t : transform;
                PlaceResources(room, c, parent, rng);
                if (count == 0) continue;
                bool hasCenterFormation = room.Type == RoomType.Crystal || room.Type == RoomType.End;
                for (int i = 0; i < count; i++)
                {
                    Vector3 p;
                    int guard = 0;
                    do
                    {
                        p = new Vector3((float)(rng.NextDouble() * 2 - 1) * 4.2f, 0.1f, (float)(rng.NextDouble() * 2 - 1) * 4.2f);
                    } while (hasCenterFormation && p.magnitude < 3.2f && guard++ < 20);

                    var def = PickEnemy(rng);
                    var enemy = Enemy.Spawn(def, c + p, parent);
                    enemy.LeashRadius = 6.5f;
                    var r = room;
                    enemy.Killed += _ => OnEnemyKilled(r);
                }
            }
        }

        // Spots around the edge of a room, clear of the door lanes and the centre.
        static readonly Vector3[] EdgeSpots =
        {
            new Vector3(-5.2f, 0f, -5.2f), new Vector3(5.2f, 0f, -5.2f), new Vector3(-5.2f, 0f, 5.2f), new Vector3(5.2f, 0f, 5.2f),
            new Vector3(-5.5f, 0f, -3.6f), new Vector3(5.5f, 0f, -3.6f), new Vector3(-5.5f, 0f, 3.6f), new Vector3(5.5f, 0f, 3.6f),
            new Vector3(-3.6f, 0f, -5.5f), new Vector3(3.6f, 0f, -5.5f), new Vector3(-3.6f, 0f, 5.5f), new Vector3(3.6f, 0f, 5.5f)
        };

        void PlaceResources(RoomNode room, Vector3 c, Transform parent, System.Random rng)
        {
            var spots = new List<Vector3>(EdgeSpots);
            Vector3 Take()
            {
                int i = rng.Next(spots.Count);
                var p = spots[i];
                spots.RemoveAt(i);
                return p;
            }

            int nodes;
            switch (room.Type)
            {
                case RoomType.Start: nodes = 1; break;
                case RoomType.Crystal: nodes = 3; break;
                case RoomType.End: nodes = 3; break;
                default: nodes = rng.Next(1, 4); break;
            }
            for (int i = 0; i < nodes && spots.Count > 0; i++)
            {
                OreNodeDefinition def;
                double roll = rng.NextDouble();
                if (room.Type == RoomType.Start) def = OreNodeDefinition.Copper;
                else if (room.Type == RoomType.Crystal && i < 2) def = OreNodeDefinition.CrystalCluster;
                else if (room.Depth >= OreNodeDefinition.Gold.MinDepth && roll < 0.12) def = OreNodeDefinition.Gold;
                else if (room.Depth >= OreNodeDefinition.Iron.MinDepth && roll < 0.5) def = OreNodeDefinition.Iron;
                else if (roll > 0.85) def = OreNodeDefinition.CrystalCluster;
                else def = OreNodeDefinition.Copper;
                OreNode.Spawn(def, parent, c + Take(), rng.Next(1000));
            }

            bool chest = room.Type == RoomType.End || ((room.Type == RoomType.Combat || room.Type == RoomType.Crystal) && rng.NextDouble() < 0.35);
            if (chest && spots.Count > 0)
            {
                Vector3 p = Take();
                // Face the chest toward the middle of the room.
                float yaw = Mathf.Atan2(-p.x, -p.z) * Mathf.Rad2Deg;
                TreasureChest.Spawn(parent, c + p, yaw, room.Type == RoomType.End);
            }
        }

        /// <summary>The Crystal Heart is cleared: a portal opens that takes you (and all your loot) home.</summary>
        void OpenExtraction()
        {
            if (ExtractionOpen) return;
            ExtractionOpen = true;
            Vector3 c = DungeonBuilder.RoomCenter(Origin, Layout.End.Cell);
            var parent = _roomRoots.TryGetValue(Layout.End.Cell, out var t) ? t : transform;
            var pos = c + new Vector3(0f, 0f, -4.3f);

            var arch = SceneUtil.MeshObject("ExtractionPortal", PropFactory.PortalArch(), parent, Vector3.zero, 0f, 0.8f);
            arch.transform.position = pos;
            SceneUtil.AddBox(arch, new Vector3(-1.55f, 1.8f, 0f), new Vector3(0.9f, 3.6f, 0.9f));
            SceneUtil.AddBox(arch, new Vector3(1.55f, 1.8f, 0f), new Vector3(0.9f, 3.6f, 0.9f));
            var pane = SceneUtil.MeshObject("ExtractionPane", PropFactory.PortalPane(PaletteColor.Gold), parent, Vector3.zero, 0f, 0.8f, LowPolyMaterials.Glow, false);
            pane.transform.position = pos;
            var light = new GameObject("ExtractionLight").AddComponent<Light>();
            light.transform.SetParent(parent, false);
            light.transform.position = pos + new Vector3(0f, 2f, 1.2f);
            light.type = LightType.Point;
            light.color = new Color(1f, 0.8f, 0.4f);
            light.range = 9f;
            light.intensity = 2.5f;
            Combat.Shard.Burst(pos + Vector3.up * 1.5f, PaletteColor.Gold, 16, 6f);

            var use = new GameObject("Interact_Extract");
            use.transform.SetParent(pane.transform, false);
            use.transform.localPosition = new Vector3(0f, 0f, 1.4f);
            var it = use.AddComponent<Interactable>();
            it.DisplayName = "Extraction Portal";
            it.Verb = "Extract through";
            it.Radius = 3f;
            it.OnInteract = () =>
            {
                if (Core.GameRoot.Instance != null) Core.GameRoot.Instance.LeaveDungeon(Core.RunOutcome.Extracted);
            };

            if (Hud.Instance != null)
                Hud.Instance.Toast("The Crystal Heart is cleared!\nThe extraction portal has opened. Step through to keep all your loot.", 4f);
        }

        EnemyDefinition PickEnemy(System.Random rng)
        {
            float total = 0f;
            foreach (var w in Def.EnemyWeights) total += w;
            float roll = (float)rng.NextDouble() * total;
            for (int i = 0; i < Def.Enemies.Length; i++)
            {
                roll -= Def.EnemyWeights[i];
                if (roll <= 0f) return Def.Enemies[i];
            }
            return Def.Enemies[0];
        }

        void OnEnemyKilled(RoomNode room)
        {
            EnemiesRemaining--;
            _alive[room]--;
            if (_alive[room] == 0)
            {
                RoomsCleared++;
                if (Hud.Instance != null) Hud.Instance.PickupFeed("Room cleared!", new Color(0.6f, 1f, 0.7f));
                if (room == Layout.End) OpenExtraction();
            }
        }

        void Update()
        {
            var player = PlayerController.Instance;
            if (player == null) return;
            if (DungeonBuilder.TryGetCell(Origin, player.transform.position, out var cell) &&
                Layout.ByCell.TryGetValue(cell, out var room))
            {
                if (room != CurrentRoom)
                {
                    CurrentRoom = room;
                    if (!room.Discovered)
                    {
                        room.Discovered = true;
                        RoomsDiscovered++;
                        if (room.Type == RoomType.End && Hud.Instance != null)
                            Hud.Instance.Toast("The Crystal Heart\nDefeat every enemy here to open the extraction portal.", 4f);
                    }
                }
            }

            if (Hud.Instance != null)
                Hud.Instance.SetAreaLabel($"{Def.DisplayName.ToUpperInvariant()}   Rooms {RoomsDiscovered}/{Layout.Rooms.Count}   Enemies {EnemiesRemaining}\n" +
                    (ExtractionOpen ? "<color=#ffd36b>Extraction portal OPEN in the Crystal Heart</color>" : "<color=#b8c4dd>Clear the Crystal Heart to open extraction</color>"));
        }
    }
}
