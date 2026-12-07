using DungeonSkills.Player;
using DungeonSkills.Visual;
using UnityEngine;
using UnityEngine.Rendering;

namespace DungeonSkills.World
{
    /// <summary>Lighting, ambient colour and fog shared by every area.</summary>
    public static class WorldEnvironment
    {
        public static Light Setup()
        {
            var sunGo = new GameObject("Sun");
            sunGo.transform.rotation = Quaternion.Euler(52f, -35f, 0f);
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.95f, 0.86f);
            sun.intensity = 1.25f;
            sun.shadows = Application.isMobilePlatform ? LightShadows.Hard : LightShadows.Soft;
            sun.shadowStrength = 0.55f;
            RenderSettings.sun = sun;

            Color sky = new Color(0.62f, 0.74f, 0.92f);
            Color equator = new Color(0.55f, 0.58f, 0.6f);
            Color ground = new Color(0.36f, 0.33f, 0.3f);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = sky;
            RenderSettings.ambientEquatorColor = equator;
            RenderSettings.ambientGroundColor = ground;
            var sh = new SphericalHarmonicsL2();
            sh.AddAmbientLight(equator * 0.85f);
            sh.AddDirectionalLight(Vector3.up, sky * 0.35f, 1f);
            sh.AddDirectionalLight(Vector3.down, ground * 0.2f, 1f);
            RenderSettings.ambientProbe = sh;

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = Palette.Get(PaletteColor.WaterDeep);
            RenderSettings.fogStartDistance = 45f;
            RenderSettings.fogEndDistance = 110f;
            return sun;
        }
    }

    /// <summary>
    /// Builds the hub: a small island town square with the dungeon portal, stash, merchant
    /// and forge. Built entirely from reusable low-poly props.
    /// </summary>
    public static class HubBuilder
    {
        public const float IslandRadius = 20f;
        public static readonly Vector3 SpawnPoint = new Vector3(0f, 0.1f, -4f);

        public static Transform Build()
        {
            var root = new GameObject("Hub").transform;
            var statics = new GameObject("Static").transform;
            statics.SetParent(root, false);
            var rng = new System.Random(1337);

            BuildTerrain(statics);
            BuildBoundary(root);

            // --- Landmarks ---
            var portalPos = new Vector3(0f, 0f, 11f);
            var portal = SceneUtil.MeshObject("DungeonPortal", PropFactory.PortalArch(), statics, portalPos, 180f);
            AddCollider(portal, new Vector3(-1.55f, 1.8f, 0f), new Vector3(0.9f, 3.6f, 0.9f));
            AddCollider(portal, new Vector3(1.55f, 1.8f, 0f), new Vector3(0.9f, 3.6f, 0.9f));
            var pane = SceneUtil.MeshObject("PortalPane", PropFactory.PortalPane(), root, portalPos, 180f, 1f, LowPolyMaterials.Glow, false);
            var crystal = SceneUtil.MeshObject("PortalCrystal", PropFactory.FloatingCrystal(), root, portalPos + Vector3.up * 5f, 0f, 1f, LowPolyMaterials.Glow);
            crystal.AddComponent<Spin>();
            var glowLight = new GameObject("PortalLight").AddComponent<Light>();
            glowLight.transform.SetParent(root, false);
            glowLight.transform.localPosition = portalPos + new Vector3(0f, 2f, -1.5f);
            glowLight.type = LightType.Point;
            glowLight.color = Palette.Get(PaletteColor.Portal);
            glowLight.range = 7f;
            glowLight.intensity = 2.2f;
            AddInteractable(pane, "Dungeon Portal", "Enter",
                "The Crystal Mines open in the next update.\nGear up, adventurer!", 3.2f, new Vector3(0f, 0f, 1.2f));

            var stash = SceneUtil.MeshObject("Stash", PropFactory.Chest(), statics, new Vector3(-6.5f, 0f, 2.5f), 120f, 1.15f);
            AddCollider(stash, new Vector3(0f, 0.45f, 0f), new Vector3(1.2f, 0.9f, 0.8f));
            AddInteractable(stash, "Stash", "Open",
                "Your stash is empty.\nLoot you extract from dungeons is stored here.");

            var stall = SceneUtil.MeshObject("Merchant", PropFactory.MerchantStall(), statics, new Vector3(7f, 0f, 2f), -110f);
            AddCollider(stall, new Vector3(0f, 0.5f, 0.75f), new Vector3(2.9f, 1f, 0.6f));
            AddCollider(stall, new Vector3(0f, 1.2f, -0.3f), new Vector3(2.9f, 2.4f, 1.6f));
            AddInteractable(stall, "Merchant", "Talk to",
                "\"Bring me ore and monster parts from the dungeon,\nand I'll pay you in coins!\"", 3.2f, new Vector3(0f, 0f, 1.3f));

            var forge = SceneUtil.MeshObject("Forge", PropFactory.Forge(), statics, new Vector3(-6f, 0f, -6f), 35f, 1.3f);
            AddCollider(forge, new Vector3(0f, 0.5f, 0f), new Vector3(1.1f, 1f, 0.6f));
            AddInteractable(forge, "Forge", "Use",
                "The forge is cold for now.\nCrafting arrives with the progression update.");

            foreach (var p in new[] { new Vector3(-2.6f, 0f, 7f), new Vector3(2.6f, 0f, 7f), new Vector3(-3.5f, 0f, -2f), new Vector3(3.5f, 0f, -2f) })
            {
                var lantern = SceneUtil.MeshObject("Lantern", PropFactory.Lantern(), statics, p);
                AddCollider(lantern, new Vector3(0f, 1f, 0f), new Vector3(0.3f, 2f, 0.3f));
                SceneUtil.MeshObject("LanternGlow", PropFactory.LanternGlow(), root, p, 0f, 1f, LowPolyMaterials.Glow, false);
            }

            var sign = SceneUtil.MeshObject("Signpost", PropFactory.Signpost(), statics, new Vector3(1.6f, 0f, -6.5f), 200f);
            AddCollider(sign, new Vector3(0f, 0.7f, 0f), new Vector3(0.3f, 1.4f, 0.3f));
            AddInteractable(sign, "Signpost", "Read",
                "WELCOME TO THE HUB\nNorth: Dungeon Portal   West: Stash & Forge   East: Merchant", 2.2f);

            // --- Stone path from spawn to the portal ---
            for (int i = 0; i < 9; i++)
            {
                float z = -5f + i * 1.75f;
                float x = (float)(rng.NextDouble() - 0.5) * 0.5f;
                SceneUtil.MeshObject("PathStone", PropFactory.PathStone(i % 4), statics, new Vector3(x - 0.5f, 0.02f, z), (float)rng.NextDouble() * 360f, 1f, null, false);
                SceneUtil.MeshObject("PathStone", PropFactory.PathStone((i + 2) % 4), statics, new Vector3(x + 0.6f, 0.02f, z + 0.8f), (float)rng.NextDouble() * 360f, 0.85f, null, false);
            }

            ScatterNature(statics, rng);

            // Merge all static props into a few big batches (fewer draw calls on mobile).
            StaticBatchingUtility.Combine(statics.gameObject);
            return root;
        }

        static void BuildTerrain(Transform parent)
        {
            var b = new MeshBuilder();
            b.Prism(new Vector3(0f, -2.4f, 0f), IslandRadius - 1.5f, IslandRadius, 2.4f, 16, PaletteColor.Dirt, PaletteColor.Grass, 0f);
            b.Prism(new Vector3(0f, -4.5f, 0f), IslandRadius - 4f, IslandRadius - 1.5f, 2.1f, 16, PaletteColor.DirtDark, null, 11f);
            // Darker grass ring and a lighter plaza in the middle for visual structure.
            b.Prism(new Vector3(0f, 0f, 0f), 6.5f, 6.3f, 0.04f, 12, PaletteColor.GrassLight, null, 15f);
            var island = SceneUtil.MeshObject("Island", b.ToMesh("Island"), parent, Vector3.zero, 0f, 1f, null, false);
            SceneUtil.AddBox(island, new Vector3(0f, -0.5f, 0f), new Vector3(IslandRadius * 2.2f, 1f, IslandRadius * 2.2f));

            var beach = new MeshBuilder();
            beach.Prism(new Vector3(0f, -1.6f, 0f), IslandRadius + 2.5f, IslandRadius + 1.2f, 0.75f, 16, PaletteColor.Sand, null, 7f);
            SceneUtil.MeshObject("Beach", beach.ToMesh("Beach"), parent, Vector3.zero, 0f, 1f, null, false);

            var water = new MeshBuilder();
            float s = 140f;
            water.Quad(new Vector3(-s, 0f, -s), new Vector3(-s, 0f, s), new Vector3(s, 0f, s), new Vector3(s, 0f, -s), PaletteColor.Water, Vector3.down);
            SceneUtil.MeshObject("Water", water.ToMesh("Water"), parent, new Vector3(0f, -1.05f, 0f), 0f, 1f, null, false);
        }

        static void BuildBoundary(Transform parent)
        {
            var walls = new GameObject("Boundary");
            walls.transform.SetParent(parent, false);
            const int segments = 24;
            float r = IslandRadius - 1.2f;
            float segLen = 2f * Mathf.PI * r / segments + 0.5f;
            for (int i = 0; i < segments; i++)
            {
                float a = i / (float)segments * Mathf.PI * 2f;
                var wall = new GameObject("Wall");
                wall.transform.SetParent(walls.transform, false);
                wall.transform.localPosition = new Vector3(Mathf.Cos(a) * (r + 0.5f), 1.5f, Mathf.Sin(a) * (r + 0.5f));
                wall.transform.localRotation = Quaternion.LookRotation(new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)));
                var box = wall.AddComponent<BoxCollider>();
                box.size = new Vector3(segLen, 3f, 1f);
            }
        }

        static void ScatterNature(Transform parent, System.Random rng)
        {
            // Keep-out zones around the landmarks and the path.
            var keepOut = new[]
            {
                new Vector4(0f, 0f, 11f, 4.5f), new Vector4(-6.5f, 0f, 2.5f, 2.5f), new Vector4(7f, 0f, 2f, 3.5f),
                new Vector4(-6f, 0f, -6f, 2.5f), new Vector4(0f, 0f, -4f, 4f), new Vector4(0f, 0f, 3f, 3f)
            };
            bool Blocked(Vector3 p, float pad)
            {
                if (Mathf.Abs(p.x) < 1.8f + pad && p.z > -6f && p.z < 11f) return true;
                foreach (var k in keepOut)
                    if (new Vector2(p.x - k.x, p.z - k.z).magnitude < k.w + pad) return true;
                return false;
            }
            Vector3 RandomPoint(float minR, float maxR)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                float r = Mathf.Lerp(minR, maxR, Mathf.Sqrt((float)rng.NextDouble()));
                return new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
            }

            for (int i = 0; i < 46; i++)
            {
                var p = RandomPoint(9f, IslandRadius - 1.8f);
                if (Blocked(p, 1.2f)) continue;
                bool pine = rng.NextDouble() < 0.45;
                float scale = 0.85f + (float)rng.NextDouble() * 0.5f;
                var mesh = pine ? PropFactory.PineTree(rng.Next(3)) : PropFactory.RoundTree(rng.Next(3));
                var tree = SceneUtil.MeshObject(pine ? "Pine" : "Tree", mesh, parent, p, (float)rng.NextDouble() * 360f, scale);
                var cap = tree.AddComponent<CapsuleCollider>();
                cap.radius = 0.35f;
                cap.height = 3f;
                cap.center = new Vector3(0f, 1.5f, 0f);
            }

            for (int i = 0; i < 18; i++)
            {
                var p = RandomPoint(5f, IslandRadius - 1.2f);
                if (Blocked(p, 0.8f)) continue;
                float scale = 0.6f + (float)rng.NextDouble() * 0.9f;
                var rock = SceneUtil.MeshObject("Rock", PropFactory.Rock(rng.Next(4)), parent, p, (float)rng.NextDouble() * 360f, scale);
                var sphere = rock.AddComponent<SphereCollider>();
                sphere.radius = 0.75f;
                sphere.center = new Vector3(0f, 0.3f, 0f);
            }

            for (int i = 0; i < 22; i++)
            {
                var p = RandomPoint(4f, IslandRadius - 1.5f);
                if (Blocked(p, 0.5f)) continue;
                SceneUtil.MeshObject("Bush", PropFactory.Bush(rng.Next(3)), parent, p, (float)rng.NextDouble() * 360f, 0.7f + (float)rng.NextDouble() * 0.6f);
            }

            var petals = new[] { PaletteColor.FlowerRed, PaletteColor.FlowerYellow, PaletteColor.FlowerPurple, PaletteColor.White };
            for (int i = 0; i < 90; i++)
            {
                var p = RandomPoint(3f, IslandRadius - 1.5f);
                if (Blocked(p, 0.2f)) continue;
                bool tuft = rng.NextDouble() < 0.6;
                var mesh = tuft ? PropFactory.GrassTuft() : PropFactory.Flower(petals[rng.Next(petals.Length)]);
                SceneUtil.MeshObject(tuft ? "Grass" : "Flower", mesh, parent, p, (float)rng.NextDouble() * 360f, 0.8f + (float)rng.NextDouble() * 0.6f, null, false);
            }
        }

        static void AddCollider(GameObject go, Vector3 center, Vector3 size) => SceneUtil.AddBox(go, center, size);

        static void AddInteractable(GameObject host, string name, string verb, string message, float radius = 2.6f, Vector3? offset = null)
        {
            var go = new GameObject("Interact_" + name);
            go.transform.SetParent(host.transform, false);
            go.transform.localPosition = offset ?? Vector3.zero;
            var it = go.AddComponent<Interactable>();
            it.DisplayName = name;
            it.Verb = verb;
            it.Message = message;
            it.Radius = radius;
        }
    }
}
