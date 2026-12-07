using DungeonSkills.Enemies;
using DungeonSkills.Player;
using DungeonSkills.Visual;
using UnityEngine;

namespace DungeonSkills.World
{
    /// <summary>
    /// A small island east of the hub, reached by a wooden bridge: training dummies plus an
    /// arena of respawning slimes and crystal beetles for practising combat before dungeons.
    /// </summary>
    public static class TrainingGroundsBuilder
    {
        public static readonly Vector3 Center = new Vector3(36f, 0f, 0f);
        public const float Radius = 13f;
        static readonly Vector3 ArenaCenter = new Vector3(37.5f, 0f, 0f);
        const float ArenaRadius = 7.5f;

        public static Transform Build()
        {
            var root = new GameObject("TrainingGrounds").transform;
            var statics = new GameObject("Static").transform;
            statics.SetParent(root, false);
            var rng = new System.Random(4242);

            // --- Island ---
            var b = new MeshBuilder();
            b.Prism(Center + Vector3.down * 2.4f, Radius - 1.5f, Radius, 2.4f, 14, PaletteColor.Dirt, PaletteColor.Grass, 9f);
            b.Prism(Center + Vector3.down * 4.5f, Radius - 3.5f, Radius - 1.5f, 2.1f, 14, PaletteColor.DirtDark, null, 20f);
            b.Prism(ArenaCenter, ArenaRadius, ArenaRadius - 0.2f, 0.05f, 16, PaletteColor.DirtDark, PaletteColor.Dirt, 0f);
            var island = SceneUtil.MeshObject("Island", b.ToMesh("TrainingIsland"), statics, Vector3.zero, 0f, 1f, null, false);
            SceneUtil.AddBox(island, Center + Vector3.down * 0.5f, new Vector3(Radius * 2.2f, 1f, Radius * 2.2f));

            var beach = new MeshBuilder();
            beach.Prism(Center + Vector3.down * 1.6f, Radius + 2.2f, Radius + 1f, 0.75f, 14, PaletteColor.Sand, null, 3f);
            SceneUtil.MeshObject("Beach", beach.ToMesh("TrainingBeach"), statics, Vector3.zero, 0f, 1f, null, false);

            Boundary.Ring(root, Center, Radius - 1.2f, 20, 180f);
            BuildBridge(root, statics);

            // --- Arena fence (decorative; enemies are kept in by their leash) ---
            const int posts = 22;
            for (int i = 0; i < posts; i++)
            {
                float deg = i * 360f / posts;
                if (Mathf.Abs(Mathf.DeltaAngle(deg, 180f)) < 20f) continue; // entrance
                float a = deg * Mathf.Deg2Rad;
                var p = ArenaCenter + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (ArenaRadius + 0.6f);
                SceneUtil.MeshObject("FencePost", FencePostMesh(), statics, p, -deg + 90f);
            }

            // --- Practice dummies near the entrance ---
            TrainingDummy.Create(root, new Vector3(27.5f, 0f, 5f), -110f);
            TrainingDummy.Create(root, new Vector3(30f, 0f, 6.5f), -140f);
            TrainingDummy.Create(root, new Vector3(27.5f, 0f, -5f), -70f);

            var sign = SceneUtil.MeshObject("Signpost", PropFactory.Signpost(), statics, new Vector3(25.8f, 0f, -2.4f), 250f);
            SceneUtil.AddBox(sign, new Vector3(0f, 0.7f, 0f), new Vector3(0.3f, 1.4f, 0.3f));
            var info = new GameObject("Interact_Sign");
            info.transform.SetParent(sign.transform, false);
            var it = info.AddComponent<Interactable>();
            it.DisplayName = "Training Grounds";
            it.Verb = "Read";
            it.Radius = 2.4f;
            it.Message = "TRAINING GROUNDS\nAttack: Left click / J (3-hit combo)   Dodge: Space / Shift\nA red glow means an attack is coming. Dodge through it!";

            foreach (var p in new[] { new Vector3(25.5f, 0f, 2.2f), new Vector3(29.5f, 0f, -2.6f) })
            {
                SceneUtil.MeshObject("Lantern", PropFactory.Lantern(), statics, p);
                SceneUtil.MeshObject("LanternGlow", PropFactory.LanternGlow(), root, p, 0f, 1f, LowPolyMaterials.Glow, false);
            }

            // --- Nature around the rim ---
            for (int i = 0; i < 26; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                float r = Mathf.Lerp(ArenaRadius + 1.8f, Radius - 1.6f, (float)rng.NextDouble());
                var p = Center + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
                if ((p - ArenaCenter).magnitude < ArenaRadius + 1.5f) continue;
                if (p.x < 31f && Mathf.Abs(p.z) < 3.5f) continue;              // entrance path
                if ((p - new Vector3(28.5f, 0f, 5.5f)).magnitude < 2.5f) continue; // dummies
                if ((p - new Vector3(27.5f, 0f, -5f)).magnitude < 2f) continue;
                if (rng.NextDouble() < 0.55)
                {
                    bool pine = rng.NextDouble() < 0.5;
                    var tree = SceneUtil.MeshObject("Tree", pine ? PropFactory.PineTree(rng.Next(3)) : PropFactory.RoundTree(rng.Next(3)),
                        statics, p, (float)rng.NextDouble() * 360f, 0.8f + (float)rng.NextDouble() * 0.4f);
                    var cap = tree.AddComponent<CapsuleCollider>();
                    cap.radius = 0.35f; cap.height = 3f; cap.center = new Vector3(0f, 1.5f, 0f);
                }
                else
                {
                    var rock = SceneUtil.MeshObject("Rock", PropFactory.Rock(rng.Next(4)), statics, p, (float)rng.NextDouble() * 360f, 0.6f + (float)rng.NextDouble() * 0.6f);
                    var sphere = rock.AddComponent<SphereCollider>();
                    sphere.radius = 0.75f; sphere.center = new Vector3(0f, 0.3f, 0f);
                }
            }

            // --- Enemies ---
            var spawner = new GameObject("Spawner").AddComponent<EnemySpawner>();
            spawner.transform.SetParent(root, false);
            spawner.LeashRadius = 8f;
            spawner.NoLoot = true;   // practice only: XP and a coin, no item drops
            spawner.RespawnDelay = 6f;
            spawner.Add(EnemyLibrary.Slime, ArenaCenter + new Vector3(-2.5f, 0.1f, 2.5f));
            spawner.Add(EnemyLibrary.Slime, ArenaCenter + new Vector3(-2f, 0.1f, -3f), 1f);
            spawner.Add(EnemyLibrary.Slime, ArenaCenter + new Vector3(1.5f, 0.1f, 0f), 1.5f);
            spawner.Add(EnemyLibrary.CrystalBeetle, ArenaCenter + new Vector3(4f, 0.1f, 3.5f), 2f);
            spawner.Add(EnemyLibrary.CrystalBeetle, ArenaCenter + new Vector3(4f, 0.1f, -4f), 2.5f);
            spawner.Add(EnemyLibrary.CaveBat, ArenaCenter + new Vector3(0f, 0.1f, 4.5f), 3f);
            spawner.Add(EnemyLibrary.Glowcap, ArenaCenter + new Vector3(5f, 0.1f, 0f), 3.5f);

            StaticBatchingUtility.Combine(statics.gameObject);
            return root;
        }

        static void BuildBridge(Transform root, Transform statics)
        {
            const float x0 = 18.4f, x1 = 24.6f, halfWidth = 1.6f;
            var b = new MeshBuilder();
            int planks = 14;
            float len = (x1 - x0) / planks;
            for (int i = 0; i < planks; i++)
            {
                float x = x0 + (i + 0.5f) * len;
                b.Box(new Vector3(x, -0.06f, 0f), new Vector3(len * 0.9f, 0.14f, halfWidth * 2f), i % 2 == 0 ? PaletteColor.WoodLight : PaletteColor.Wood);
            }
            foreach (float z in new[] { -halfWidth, halfWidth })
            {
                for (int i = 0; i <= 3; i++)
                {
                    float x = Mathf.Lerp(x0 + 0.2f, x1 - 0.2f, i / 3f);
                    b.Box(new Vector3(x, -0.3f, z), new Vector3(0.18f, 1.9f, 0.18f), PaletteColor.WoodDark);
                }
                b.Box(new Vector3((x0 + x1) * 0.5f, 0.55f, z), new Vector3(x1 - x0, 0.1f, 0.1f), PaletteColor.Wood);
            }
            SceneUtil.MeshObject("Bridge", b.ToMesh("Bridge"), statics, Vector3.zero);

            var deck = new GameObject("BridgeDeck");
            deck.transform.SetParent(root, false);
            SceneUtil.AddBox(deck, new Vector3((x0 + x1) * 0.5f, -0.5f, 0f), new Vector3(x1 - x0 + 1f, 1f, halfWidth * 2f + 0.4f));
            float mid = (x0 + x1) * 0.5f;
            Boundary.Wall(root, new Vector3(mid, 1.5f, halfWidth + 0.45f), Quaternion.identity, new Vector3(x1 - x0 + 1.5f, 3f, 0.8f));
            Boundary.Wall(root, new Vector3(mid, 1.5f, -halfWidth - 0.45f), Quaternion.identity, new Vector3(x1 - x0 + 1.5f, 3f, 0.8f));
        }

        static Mesh _fencePost;
        static Mesh FencePostMesh()
        {
            if (_fencePost != null) return _fencePost;
            var b = new MeshBuilder();
            b.Box(new Vector3(0f, 0.45f, 0f), new Vector3(0.16f, 0.9f, 0.16f), PaletteColor.WoodDark);
            b.Box(new Vector3(0f, 0.6f, 0f), new Vector3(2.2f, 0.1f, 0.08f), PaletteColor.Wood);
            b.Box(new Vector3(0f, 0.3f, 0f), new Vector3(2.2f, 0.1f, 0.08f), PaletteColor.Wood);
            _fencePost = b.ToMesh("FencePost");
            return _fencePost;
        }
    }
}
