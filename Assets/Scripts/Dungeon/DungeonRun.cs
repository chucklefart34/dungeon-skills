using System.Collections.Generic;
using DungeonSkills.Combat;
using DungeonSkills.Enemies;
using DungeonSkills.Items;
using DungeonSkills.Progression;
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
        public RunConfig Config { get; private set; }
        public RoomNode VaultRoom { get; private set; }
        public bool HasBoss { get; private set; }
        /// <summary>Frozen Depths + Nightmare + Heat 10.</summary>
        public bool IsApex { get; private set; }
        public bool BossDefeated { get; private set; }

        readonly Dictionary<RoomNode, int> _alive = new Dictionary<RoomNode, int>();
        readonly Dictionary<Vector2Int, Transform> _roomRoots = new Dictionary<Vector2Int, Transform>();

        public static DungeonRun Begin(DungeonDefinition def, RunConfig config, int seed, Vector3 origin)
        {
            var rng = new System.Random(seed);
            int rooms = rng.Next(def.MinRooms, def.MaxRooms + 1);
            var layout = DungeonLayout.Generate(seed, rooms);
            var root = DungeonBuilder.Build(layout, def, origin);

            var run = root.gameObject.AddComponent<DungeonRun>();
            run.Def = def;
            run.Config = config;
            run.ApplyModifiers();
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

        void ApplyModifiers()
        {
            var diff = Config.DifficultyData;
            var profile = PlayerProfile.Current;
            int treasure = profile != null ? profile.SkillLevel(SkillType.Treasure) : 0;
            var animal = PlayerController.Instance != null ? PlayerController.Instance.Animal : null;
            float rare = animal != null ? animal.RareFind : 1f;
            float coin = animal != null ? animal.CoinFind : 1f;
            var heat = Config.Heat ?? new HeatState();
            HeatState.Current = heat;
            IsApex = DungeonDefinition.IsApex(Def, Config);
            Enemy.SpeedMult = heat.EnemySpeedMult;
            LootModifiers.Current = new LootModifiers
            {
                ChanceMult = diff.LootChanceMult * heat.LootMult,
                RareChanceMult = SkillInfo.TreasureMagicFind(treasure) * rare * heat.RareMult,
                CoinMult = diff.CoinMult * SkillInfo.TreasureCoinMult(treasure) * coin * heat.CoinMult * Def.CoinMult,
                DropMult = 0.35f,
                GearDropMult = 0.6f,
                EnemyExtras = LootTable.Merge(LootTable.Merge(diff.EnemyExtras, heat.EnemyExtras), IsApex ? DungeonDefinition.ApexLoot : null),
                ChestExtras = LootTable.Merge(diff.ChestExtras, heat.ChestExtras)
            };
            RunContext.Current = new RunContext { Focus = Config.FocusData.Skill, DifficultyXpMult = diff.XpMult * heat.XpMult * Def.XpMult };
            Health.AnyDamaged += OnAnyDamaged;
        }

        /// <summary>Bloodthirst curse: enemies heal when they hurt you.</summary>
        void OnAnyDamaged(Health target, DamageInfo info)
        {
            var heat = HeatState.Current;
            if (heat == null || !heat.Bloodthirst || target.Team != Team.Player || info.Source == null) return;
            var e = info.Source.GetComponent<Enemy>();
            if (e != null && e.Health != null && !e.Health.IsDead) e.Health.Heal(e.Health.Max * 0.25f);
        }

        void OnDestroy()
        {
            Health.AnyDamaged -= OnAnyDamaged;
            HeatState.Current = null;
            Enemy.SpeedMult = 1f;
            LootModifiers.Current = LootModifiers.None;
            RunContext.Current = null;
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
            var diff = Config.DifficultyData;
            var focus = Config.Focus;

            // Treasure runs get a guarded vault in one of the middle rooms.
            if (focus == RunFocus.Treasure)
            {
                RoomNode best = null;
                foreach (var r in Layout.Rooms)
                    if (r.Type != RoomType.Start && r.Type != RoomType.End && (best == null || r.Depth > best.Depth)) best = r;
                VaultRoom = best;
            }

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
                if (room.Type != RoomType.Start)
                {
                    if (focus == RunFocus.Combat) count += room.Type == RoomType.Combat ? 2 : 1;
                    else if (focus == RunFocus.Mining && room.Type != RoomType.End) count = room.Type == RoomType.Crystal ? 0 : Mathf.Max(1, count - 1);
                    if (room == VaultRoom) count += 2;
                    if (count > 0) count += diff.ExtraEnemies + (Config.Heat != null ? Config.Heat.ExtraEnemies : 0);
                }

                Vector3 c = DungeonBuilder.RoomCenter(Origin, room.Cell);
                var parent = _roomRoots.TryGetValue(room.Cell, out var t) ? t : transform;
                PlaceResources(room, c, parent, rng);

                bool hasCenterFormation = room.Type == RoomType.Crystal || room.Type == RoomType.End;
                for (int i = 0; i < count; i++)
                {
                    Vector3 p;
                    int guard = 0;
                    do
                    {
                        p = new Vector3((float)(rng.NextDouble() * 2 - 1) * 4.2f, 0.1f, (float)(rng.NextDouble() * 2 - 1) * 4.2f);
                    } while (hasCenterFormation && p.magnitude < 3.2f && guard++ < 20);
                    SpawnEnemy(PickEnemy(rng, room.Depth), room, c + p, parent);
                }

                // The rare elite.
                if (room.Type == RoomType.End && rng.NextDouble() < diff.BossChance + (Config.Heat != null ? Config.Heat.EliteChanceBonus : 0f))
                {
                    HasBoss = true;
                    SpawnEnemy(Def.Elite ?? EnemyLibrary.GemheartGolem, room, c + new Vector3(0f, 0.1f, -3.6f), parent);
                }
                if (!_alive.ContainsKey(room)) _alive[room] = 0;
            }
        }

        void SpawnEnemy(EnemyDefinition def, RoomNode room, Vector3 pos, Transform parent)
        {
            var diff = Config.DifficultyData;
            var heat = Config.Heat;
            var enemy = Enemy.Spawn(def, pos, parent,
                diff.HealthMult * Def.EnemyHealthMult * (heat != null ? heat.EnemyHealthMult : 1f) * (IsApex ? DungeonDefinition.ApexHealthMult : 1f),
                diff.DamageMult * Def.EnemyDamageMult * (heat != null ? heat.EnemyDamageMult : 1f) * (IsApex ? DungeonDefinition.ApexDamageMult : 1f));
            enemy.LeashRadius = def.IsBoss ? 8f : 6.5f;
            _alive[room] = (_alive.TryGetValue(room, out var n) ? n : 0) + 1;
            EnemiesRemaining++;
            enemy.Killed += e =>
            {
                if (e.Def.IsBoss) BossDefeated = true;
                OnEnemyKilled(room);
            };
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
            var focus = Config.Focus;
            bool mining = focus == RunFocus.Mining;

            int nodes;
            switch (room.Type)
            {
                case RoomType.Start: nodes = mining ? 2 : 1; break;
                case RoomType.Crystal: nodes = mining ? 4 : 3; break;
                case RoomType.End: nodes = mining ? 4 : 3; break;
                default: nodes = mining ? rng.Next(4, 6) : focus == RunFocus.Combat ? rng.Next(0, 2) : rng.Next(1, 4); break;
            }
            if (room == VaultRoom) nodes = 1;
            var oreCommon = Def.OreCommon ?? OreNodeDefinition.Copper;
            var oreMid = Def.OreMid ?? OreNodeDefinition.Iron;
            var oreRare = Def.OreRare ?? OreNodeDefinition.Gold;
            var oreCluster = Def.OreCluster ?? OreNodeDefinition.CrystalCluster;
            int ironDepth = oreMid.MinDepth - (mining ? 1 : 0);
            int goldDepth = oreRare.MinDepth - (mining ? 1 : 0);
            float goldChance = mining ? 0.22f : 0.12f;

            for (int i = 0; i < nodes && spots.Count > 0; i++)
            {
                OreNodeDefinition def;
                double roll = rng.NextDouble();
                if (room.Type == RoomType.Start) def = oreCommon;
                else if (room.Type == RoomType.Crystal && i < 2) def = oreCluster;
                else if (room.Depth >= goldDepth && roll < goldChance) def = oreRare;
                else if (room.Depth >= ironDepth && roll < 0.55) def = oreMid;
                else if (roll > 0.85) def = oreCluster;
                else def = oreCommon;
                OreNode.Spawn(def, parent, c + Take(), rng.Next(1000));
            }

            int chests = 0;
            bool ornate = room.Type == RoomType.End;
            if (room.Type == RoomType.End) chests = 1;
            else if (room == VaultRoom) chests = 3;
            else if (room.Type == RoomType.Combat || room.Type == RoomType.Crystal)
            {
                float chance = focus == RunFocus.Treasure ? 0.7f : focus == RunFocus.Balanced ? 0.35f : 0.22f;
                if (rng.NextDouble() < chance) chests = 1;
            }
            for (int i = 0; i < chests && spots.Count > 0; i++)
            {
                Vector3 p = Take();
                float yaw = Mathf.Atan2(-p.x, -p.z) * Mathf.Rad2Deg;
                bool isOrnate = ornate || (room == VaultRoom && i == 0) || (focus == RunFocus.Treasure && rng.NextDouble() < 0.12);
                TreasureChest.Spawn(parent, c + p, yaw, isOrnate, isOrnate ? Def.OrnateChest : Def.WoodenChest);
            }
        }

        /// <summary>The final room is cleared: a portal opens that takes you (and all your loot) home.</summary>
        void OpenExtraction()
        {
            if (ExtractionOpen) return;
            ExtractionOpen = true;
            DungeonSkills.Core.Sfx.Play(DungeonSkills.Core.SfxId.Portal, 1f, 1.2f, 0f);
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
                Hud.Instance.Toast($"The {Def.FinalRoomName} is cleared!\nThe extraction portal has opened. Step through to keep all your loot.", 4f);
        }

        EnemyDefinition PickEnemy(System.Random rng, int depth)
        {
            float total = 0f;
            for (int i = 0; i < Def.Enemies.Length; i++)
                if (depth >= Def.EnemyMinDepth[i]) total += Def.EnemyWeights[i];
            float roll = (float)rng.NextDouble() * total;
            for (int i = 0; i < Def.Enemies.Length; i++)
            {
                if (depth < Def.EnemyMinDepth[i]) continue;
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
                            Hud.Instance.Toast(HasBoss
                                ? $"The {Def.FinalRoomName}\n<color=#ff7a6b>An elite guards it: the {(Def.Elite ?? EnemyLibrary.GemheartGolem).DisplayName}!</color> Watch for its red slam circle."
                                : $"The {Def.FinalRoomName}\nDefeat every enemy here to open the extraction portal.", 4.5f);
                        else if (room == VaultRoom && Hud.Instance != null)
                            Hud.Instance.Toast("Treasure Vault!\nThree chests, and the guards to match.", 3f);
                    }
                }
            }

            if (Hud.Instance != null)
                Hud.Instance.SetAreaLabel($"{Def.DisplayName.ToUpperInvariant()}  ({Config.DifficultyData.Name}, {Config.FocusData.Name}{(Config.Heat != null && Config.Heat.Level > 0 ? $", <color=#ff8a5c>Heat {Config.Heat.Level}</color>" : "")})   Rooms {RoomsDiscovered}/{Layout.Rooms.Count}   Enemies {EnemiesRemaining}\n" +
                    (ExtractionOpen ? $"<color=#ffd36b>Extraction portal OPEN in the {Def.FinalRoomName}</color>" : $"<color=#b8c4dd>Clear the {Def.FinalRoomName} to open extraction</color>"));
        }
    }
}
