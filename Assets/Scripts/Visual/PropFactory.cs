using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace DungeonSkills.Visual
{
    /// <summary>Helpers for putting meshes into the scene.</summary>
    public static class SceneUtil
    {
        public static GameObject MeshObject(string name, Mesh mesh, Transform parent, Vector3 position,
            float yaw = 0f, float scale = 1f, Material material = null, bool castShadows = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            go.transform.localScale = Vector3.one * scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material != null ? material : LowPolyMaterials.Opaque;
            r.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return go;
        }

        public static BoxCollider AddBox(GameObject go, Vector3 center, Vector3 size)
        {
            var box = go.AddComponent<BoxCollider>();
            box.center = center;
            box.size = size;
            return box;
        }
    }

    /// <summary>
    /// Reusable low-poly props. Meshes are cached by variant so dozens of trees share a
    /// handful of meshes. Swap any of these for a Blender model later without touching
    /// the code that places them.
    /// </summary>
    public static class PropFactory
    {
        static readonly Dictionary<string, Mesh> Cache = new Dictionary<string, Mesh>();

        static Mesh Cached(string key, System.Func<Mesh> build)
        {
            if (!Cache.TryGetValue(key, out var mesh) || mesh == null)
            {
                mesh = build();
                Cache[key] = mesh;
            }
            return mesh;
        }

        public static Mesh RoundTree(int variant) => Cached("tree" + variant, () =>
        {
            var b = new MeshBuilder();
            b.Prism(Vector3.zero, 0.24f, 0.16f, 1.5f, 6, PaletteColor.Wood);
            b.Blob(new Vector3(0f, 2.2f, 0f), new Vector3(1.25f, 1.05f, 1.25f), PaletteColor.Leaf, 100 + variant, 0.22f);
            b.Blob(new Vector3(0.45f, 2.75f, 0.25f), new Vector3(0.7f, 0.6f, 0.7f), PaletteColor.LeafLight, 200 + variant, 0.2f);
            b.Blob(new Vector3(-0.5f, 1.85f, -0.3f), new Vector3(0.65f, 0.55f, 0.65f), PaletteColor.LeafDark, 300 + variant, 0.2f);
            return b.ToMesh("RoundTree");
        });

        public static Mesh PineTree(int variant) => Cached("pine" + variant, () =>
        {
            var b = new MeshBuilder();
            float twist = variant * 17f;
            b.Prism(Vector3.zero, 0.2f, 0.14f, 1.0f, 6, PaletteColor.WoodDark);
            b.Prism(new Vector3(0f, 0.7f, 0f), 1.35f, 0f, 1.5f, 7, PaletteColor.PineDark, null, twist, true);
            b.Prism(new Vector3(0f, 1.5f, 0f), 1.05f, 0f, 1.3f, 7, PaletteColor.Pine, null, twist + 20f, true);
            b.Prism(new Vector3(0f, 2.25f, 0f), 0.7f, 0f, 1.1f, 7, PaletteColor.PineDark, null, twist + 40f, true);
            return b.ToMesh("PineTree");
        });

        public static Mesh Rock(int variant) => Cached("rock" + variant, () =>
        {
            var b = new MeshBuilder();
            b.Blob(new Vector3(0f, 0.35f, 0f), new Vector3(0.9f, 0.6f, 0.75f), PaletteColor.Stone, 400 + variant, 0.3f);
            b.Blob(new Vector3(0.55f, 0.2f, 0.35f), new Vector3(0.4f, 0.3f, 0.4f), PaletteColor.StoneLight, 500 + variant, 0.3f);
            return b.ToMesh("Rock");
        });

        public static Mesh Bush(int variant) => Cached("bush" + variant, () =>
        {
            var b = new MeshBuilder();
            b.Blob(new Vector3(0f, 0.35f, 0f), new Vector3(0.7f, 0.5f, 0.7f), PaletteColor.LeafDark, 600 + variant, 0.25f);
            b.Blob(new Vector3(0.3f, 0.5f, 0.15f), new Vector3(0.4f, 0.35f, 0.4f), PaletteColor.Leaf, 700 + variant, 0.25f);
            return b.ToMesh("Bush");
        });

        public static Mesh Flower(PaletteColor petal) => Cached("flower" + petal, () =>
        {
            var b = new MeshBuilder();
            b.Box(new Vector3(0f, 0.18f, 0f), new Vector3(0.04f, 0.36f, 0.04f), PaletteColor.GrassDark);
            b.Prism(new Vector3(0f, 0.34f, 0f), 0.12f, 0.12f, 0.06f, 5, petal);
            b.Box(new Vector3(0f, 0.41f, 0f), new Vector3(0.06f, 0.03f, 0.06f), PaletteColor.FlowerYellow);
            return b.ToMesh("Flower");
        });

        public static Mesh GrassTuft() => Cached("tuft", () =>
        {
            var b = new MeshBuilder();
            for (int i = 0; i < 3; i++)
            {
                float a = i * 120f * Mathf.Deg2Rad;
                var p = new Vector3(Mathf.Cos(a) * 0.1f, 0f, Mathf.Sin(a) * 0.1f);
                b.Prism(p, 0.07f, 0f, 0.35f + i * 0.06f, 3, i == 1 ? PaletteColor.GrassLight : PaletteColor.GrassDark, null, i * 40f);
            }
            return b.ToMesh("GrassTuft");
        });

        public static Mesh PathStone(int variant) => Cached("pathstone" + variant, () =>
        {
            var b = new MeshBuilder();
            b.Prism(new Vector3(0f, -0.05f, 0f), 0.55f, 0.5f, 0.1f, 6 + variant % 2, PaletteColor.StoneLight, null, variant * 23f);
            return b.ToMesh("PathStone");
        });

        public static Mesh Chest() => Cached("chest", () =>
        {
            var b = new MeshBuilder();
            b.Box(new Vector3(0f, 0.3f, 0f), new Vector3(1.1f, 0.6f, 0.7f), PaletteColor.Wood);
            b.Box(new Vector3(0f, 0.7f, 0f), new Vector3(1.16f, 0.22f, 0.76f), PaletteColor.WoodDark, PaletteColor.Wood);
            foreach (float x in new[] { -0.38f, 0.38f })
                b.Box(new Vector3(x, 0.42f, 0f), new Vector3(0.1f, 0.86f, 0.8f), PaletteColor.Gold);
            b.Box(new Vector3(0f, 0.55f, 0.39f), new Vector3(0.18f, 0.22f, 0.06f), PaletteColor.Gold);
            return b.ToMesh("Chest");
        });

        public static Mesh MerchantStall() => Cached("stall", () =>
        {
            var b = new MeshBuilder();
            foreach (var p in new[] { new Vector3(-1.3f, 0, -0.8f), new Vector3(1.3f, 0, -0.8f), new Vector3(-1.3f, 0, 0.8f), new Vector3(1.3f, 0, 0.8f) })
                b.Box(p + Vector3.up * 1.2f, new Vector3(0.16f, 2.4f, 0.16f), PaletteColor.WoodDark);
            b.Box(new Vector3(0f, 0.5f, 0.75f), new Vector3(2.8f, 1.0f, 0.5f), PaletteColor.Wood, PaletteColor.WoodLight);
            // Striped sloped roof.
            for (int i = 0; i < 6; i++)
            {
                float x = -1.25f + i * 0.5f;
                b.SetTransform(new Vector3(x, 2.55f, 0f), Quaternion.Euler(18f, 0f, 0f));
                b.Box(Vector3.zero, new Vector3(0.5f, 0.08f, 2.1f), i % 2 == 0 ? PaletteColor.ClothRed : PaletteColor.Cream);
            }
            b.ResetTransform();
            // Goods on the counter.
            b.Blob(new Vector3(-0.8f, 1.12f, 0.75f), new Vector3(0.18f, 0.14f, 0.18f), PaletteColor.Ember, 801);
            b.Crystal(new Vector3(0.2f, 1.2f, 0.75f), 0.1f, 0.35f, PaletteColor.Crystal);
            b.Box(new Vector3(0.85f, 1.1f, 0.75f), new Vector3(0.3f, 0.2f, 0.25f), PaletteColor.Leather);
            return b.ToMesh("MerchantStall");
        });

        public static Mesh Forge() => Cached("forge", () =>
        {
            var b = new MeshBuilder();
            b.Box(new Vector3(0f, 0.25f, 0f), new Vector3(0.7f, 0.5f, 0.5f), PaletteColor.StoneDark);
            b.Box(new Vector3(0f, 0.62f, 0f), new Vector3(0.35f, 0.25f, 0.3f), PaletteColor.MetalDark);
            b.Box(new Vector3(0f, 0.85f, 0f), new Vector3(1.0f, 0.22f, 0.38f), PaletteColor.MetalDark, PaletteColor.Metal);
            b.Prism(new Vector3(0.62f, 0.76f, 0f), 0.16f, 0f, 0.3f, 4, PaletteColor.MetalDark, null, 45f);
            // Hammer resting on top.
            b.Box(new Vector3(-0.15f, 1.0f, 0.05f), new Vector3(0.5f, 0.06f, 0.06f), PaletteColor.Wood);
            b.Box(new Vector3(-0.42f, 1.02f, 0.05f), new Vector3(0.1f, 0.14f, 0.16f), PaletteColor.Metal);
            return b.ToMesh("Forge");
        });

        public static Mesh PortalArch() => Cached("portal", () =>
        {
            var b = new MeshBuilder();
            b.Prism(Vector3.zero, 2.6f, 2.4f, 0.3f, 8, PaletteColor.StoneDark, PaletteColor.Stone, 22.5f);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 1.55f;
                b.Box(new Vector3(x, 0.8f, 0f), new Vector3(0.8f, 1.0f, 0.8f), PaletteColor.Stone, PaletteColor.StoneLight);
                b.SetTransform(new Vector3(x, 1.85f, 0f), Quaternion.Euler(0f, 8f * side, 0f));
                b.Box(Vector3.zero, new Vector3(0.7f, 1.1f, 0.7f), PaletteColor.StoneLight);
                b.SetTransform(new Vector3(x, 2.9f, 0f), Quaternion.Euler(0f, -6f * side, 0f));
                b.Box(Vector3.zero, new Vector3(0.75f, 1.0f, 0.75f), PaletteColor.Stone);
                b.ResetTransform();
                b.Blob(new Vector3(x + side * 0.45f, 0.4f, 0.3f), new Vector3(0.3f, 0.3f, 0.3f), PaletteColor.Moss, 900 + side);
            }
            b.Box(new Vector3(0f, 3.65f, 0f), new Vector3(4.2f, 0.55f, 0.95f), PaletteColor.StoneDark, PaletteColor.Stone);
            b.Box(new Vector3(0f, 4.05f, 0f), new Vector3(1.1f, 0.35f, 0.8f), PaletteColor.Stone);
            return b.ToMesh("PortalArch");
        });

        public static Mesh PortalPane() => PortalPane(PaletteColor.Portal);

        public static Mesh PortalPane(PaletteColor color) => Cached("portalpane" + color, () =>
        {
            var b = new MeshBuilder();
            float w = 1.15f, y0 = 0.32f, y1 = 3.35f;
            b.DoubleQuad(new Vector3(-w, y0, 0f), new Vector3(w, y0, 0f), new Vector3(w, y1, 0f), new Vector3(-w, y1, 0f), color);
            return b.ToMesh("PortalPane");
        });

        public static Mesh FloatingCrystal() => Cached("floatcrystal", () =>
        {
            var b = new MeshBuilder();
            b.Crystal(Vector3.zero, 0.32f, 1.0f, PaletteColor.Crystal);
            return b.ToMesh("FloatingCrystal");
        });

        public static Mesh Signpost() => Cached("signpost", () =>
        {
            var b = new MeshBuilder();
            b.Box(new Vector3(0f, 0.7f, 0f), new Vector3(0.14f, 1.4f, 0.14f), PaletteColor.WoodDark);
            b.Box(new Vector3(0f, 1.2f, 0.05f), new Vector3(0.9f, 0.4f, 0.08f), PaletteColor.WoodLight);
            return b.ToMesh("Signpost");
        });

        /// <summary>A chunky arcade cabinet (the screen is a separate glowing mesh).</summary>
        public static Mesh ArcadeMachine() => Cached("arcade", () =>
        {
            var b = new MeshBuilder();
            b.Box(new Vector3(0f, 0.55f, 0f), new Vector3(0.95f, 1.1f, 0.75f), PaletteColor.PortalDeep, PaletteColor.Portal);
            // Control panel sloping forward.
            b.SetTransform(new Vector3(0f, 1.15f, 0.25f), Quaternion.Euler(25f, 0f, 0f));
            b.Box(Vector3.zero, new Vector3(0.95f, 0.12f, 0.45f), PaletteColor.Black);
            b.Box(new Vector3(-0.2f, 0.12f, 0f), new Vector3(0.06f, 0.18f, 0.06f), PaletteColor.MetalDark);
            b.Blob(new Vector3(-0.2f, 0.24f, 0f), Vector3.one * 0.07f, PaletteColor.FlowerRed, 3, 0.05f);
            b.Blob(new Vector3(0.12f, 0.08f, 0.05f), Vector3.one * 0.05f, PaletteColor.FlowerYellow, 4, 0.05f);
            b.Blob(new Vector3(0.26f, 0.08f, -0.03f), Vector3.one * 0.05f, PaletteColor.Crystal, 5, 0.05f);
            b.ResetTransform();
            // Upper cabinet and marquee.
            b.Box(new Vector3(0f, 1.65f, -0.12f), new Vector3(0.95f, 0.9f, 0.5f), PaletteColor.PortalDeep);
            b.Box(new Vector3(0f, 2.2f, -0.05f), new Vector3(1.05f, 0.25f, 0.65f), PaletteColor.Portal);
            return b.ToMesh("Arcade");
        });

        public static Mesh ArcadeScreen() => Cached("arcadescreen", () =>
        {
            var b = new MeshBuilder();
            b.Box(new Vector3(0f, 1.66f, 0.14f), new Vector3(0.75f, 0.6f, 0.04f), PaletteColor.Crystal);
            b.Box(new Vector3(0f, 2.2f, 0.28f), new Vector3(0.85f, 0.14f, 0.02f), PaletteColor.FlowerYellow);
            return b.ToMesh("ArcadeScreen");
        });

        /// <summary>A grassy burrow with a little doorway and a sign: where you switch animals.</summary>
        public static Mesh AnimalDen() => Cached("den", () =>
        {
            var b = new MeshBuilder();
            b.Blob(new Vector3(0f, 0.55f, 0f), new Vector3(1.5f, 0.9f, 1.3f), PaletteColor.GrassDark, 951, 0.12f);
            b.Blob(new Vector3(0.6f, 1.1f, -0.3f), new Vector3(0.6f, 0.4f, 0.6f), PaletteColor.Grass, 952, 0.15f);
            b.Prism(new Vector3(0f, 0f, 1.05f), 0.55f, 0.5f, 0.9f, 8, PaletteColor.WoodDark, PaletteColor.Wood, 22.5f);
            b.Box(new Vector3(0f, 0.42f, 1.42f), new Vector3(0.62f, 0.8f, 0.1f), PaletteColor.Black);
            b.Box(new Vector3(0f, 0.95f, 1.42f), new Vector3(0.9f, 0.14f, 0.16f), PaletteColor.Wood);
            b.Box(new Vector3(-1.2f, 0.55f, 1.2f), new Vector3(0.1f, 1.1f, 0.1f), PaletteColor.WoodDark);
            b.Box(new Vector3(-1.2f, 1.0f, 1.25f), new Vector3(0.7f, 0.32f, 0.06f), PaletteColor.WoodLight);
            b.Blob(new Vector3(1.1f, 0.15f, 1.1f), new Vector3(0.3f, 0.2f, 0.3f), PaletteColor.FlowerYellow, 953, 0.2f);
            return b.ToMesh("AnimalDen");
        });

        public static Mesh Lantern() => Cached("lantern", () =>
        {
            var b = new MeshBuilder();
            b.Box(new Vector3(0f, 0.9f, 0f), new Vector3(0.12f, 1.8f, 0.12f), PaletteColor.WoodDark);
            b.Box(new Vector3(0f, 1.95f, 0f), new Vector3(0.3f, 0.06f, 0.3f), PaletteColor.MetalDark);
            b.Prism(new Vector3(0f, 2.2f, 0f), 0.22f, 0f, 0.2f, 4, PaletteColor.MetalDark, null, 45f);
            return b.ToMesh("Lantern");
        });

        public static Mesh LanternGlow() => Cached("lanternglow", () =>
        {
            var b = new MeshBuilder();
            b.Box(new Vector3(0f, 2.08f, 0f), new Vector3(0.2f, 0.22f, 0.2f), PaletteColor.Ember);
            return b.ToMesh("LanternGlow");
        });
    }
}
