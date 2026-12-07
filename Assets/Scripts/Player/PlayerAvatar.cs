using DungeonSkills.Visual;
using UnityEngine;

namespace DungeonSkills.Player
{
    /// <summary>
    /// The player's low-poly body: separate pieces for head, torso, arms and legs so they
    /// can be animated in code (walk swing, idle breathing) without any animation assets.
    /// Equipment will later attach to the hand/back sockets.
    /// </summary>
    public class PlayerAvatar : MonoBehaviour
    {
        Transform _body, _head, _armL, _armR, _legL, _legR;
        float _phase;
        float _speed01;

        public Transform HandSocketR { get; private set; }
        public Transform BackSocket { get; private set; }

        public static PlayerAvatar Create(Transform parent)
        {
            var root = new GameObject("Avatar");
            root.transform.SetParent(parent, false);
            var avatar = root.AddComponent<PlayerAvatar>();
            avatar.Build();
            return avatar;
        }

        void Build()
        {
            _body = new GameObject("Body").transform;
            _body.SetParent(transform, false);

            // Legs pivot at the hips.
            _legL = Limb("LegL", _body, new Vector3(-0.15f, 0.62f, 0f), LegMesh());
            _legR = Limb("LegR", _body, new Vector3(0.15f, 0.62f, 0f), LegMesh());

            var torso = new MeshBuilder();
            torso.Prism(new Vector3(0f, 0.58f, 0f), 0.3f, 0.36f, 0.55f, 4, PaletteColor.ClothBlue, PaletteColor.ClothBlueDark, 45f, true);
            torso.Box(new Vector3(0f, 0.66f, 0f), new Vector3(0.56f, 0.1f, 0.46f), PaletteColor.Leather);
            torso.Box(new Vector3(0f, 0.66f, 0.235f), new Vector3(0.12f, 0.1f, 0.03f), PaletteColor.Gold);
            torso.Box(new Vector3(0f, 1.1f, 0f), new Vector3(0.6f, 0.12f, 0.5f), PaletteColor.ClothBlueDark);
            SceneUtil.MeshObject("Torso", torso.ToMesh("Torso"), _body, Vector3.zero);

            // Head pivots at the neck so it can bob slightly.
            _head = new GameObject("Head").transform;
            _head.SetParent(_body, false);
            _head.localPosition = new Vector3(0f, 1.16f, 0f);
            var head = new MeshBuilder();
            head.Box(new Vector3(0f, 0.25f, 0f), new Vector3(0.46f, 0.44f, 0.42f), PaletteColor.Skin);
            head.Box(new Vector3(0f, 0.5f, -0.03f), new Vector3(0.5f, 0.12f, 0.48f), PaletteColor.Hair);
            head.Box(new Vector3(0f, 0.32f, -0.2f), new Vector3(0.5f, 0.38f, 0.1f), PaletteColor.Hair);
            head.Box(new Vector3(-0.1f, 0.27f, 0.215f), new Vector3(0.06f, 0.09f, 0.02f), PaletteColor.Black);
            head.Box(new Vector3(0.1f, 0.27f, 0.215f), new Vector3(0.06f, 0.09f, 0.02f), PaletteColor.Black);
            SceneUtil.MeshObject("HeadMesh", head.ToMesh("Head"), _head, Vector3.zero);

            // Arms pivot at the shoulders.
            _armL = Limb("ArmL", _body, new Vector3(-0.38f, 1.08f, 0f), ArmMesh());
            _armR = Limb("ArmR", _body, new Vector3(0.38f, 1.08f, 0f), ArmMesh());

            HandSocketR = new GameObject("HandSocketR").transform;
            HandSocketR.SetParent(_armR, false);
            HandSocketR.localPosition = new Vector3(0f, -0.5f, 0.05f);

            // A sword on the back to show the adventurer silhouette.
            BackSocket = new GameObject("BackSocket").transform;
            BackSocket.SetParent(_body, false);
            BackSocket.localPosition = new Vector3(0f, 0.9f, -0.3f);
            BackSocket.localRotation = Quaternion.Euler(0f, 0f, 35f);
            var sword = new MeshBuilder();
            sword.Box(new Vector3(0f, 0.3f, 0f), new Vector3(0.1f, 0.75f, 0.03f), PaletteColor.Metal);
            sword.Prism(new Vector3(0f, 0.675f, 0f), 0.07f, 0f, 0.12f, 4, PaletteColor.Metal, null, 45f);
            sword.Box(new Vector3(0f, -0.1f, 0f), new Vector3(0.3f, 0.06f, 0.06f), PaletteColor.Gold);
            sword.Box(new Vector3(0f, -0.25f, 0f), new Vector3(0.06f, 0.24f, 0.06f), PaletteColor.Leather);
            SceneUtil.MeshObject("Sword", sword.ToMesh("Sword"), BackSocket, Vector3.zero);
        }

        static Mesh ArmMesh()
        {
            var b = new MeshBuilder();
            b.Box(new Vector3(0f, -0.14f, 0f), new Vector3(0.17f, 0.3f, 0.17f), PaletteColor.ClothBlue);
            b.Box(new Vector3(0f, -0.39f, 0f), new Vector3(0.15f, 0.22f, 0.15f), PaletteColor.Skin);
            return b.ToMesh("Arm");
        }

        static Mesh LegMesh()
        {
            var b = new MeshBuilder();
            b.Box(new Vector3(0f, -0.22f, 0f), new Vector3(0.2f, 0.42f, 0.2f), PaletteColor.Leather);
            b.Box(new Vector3(0f, -0.52f, 0.04f), new Vector3(0.22f, 0.2f, 0.3f), PaletteColor.WoodDark);
            return b.ToMesh("Leg");
        }

        static Transform Limb(string name, Transform parent, Vector3 pivot, Mesh mesh)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = pivot;
            SceneUtil.MeshObject(name + "Mesh", mesh, t, Vector3.zero);
            return t;
        }

        /// <summary>Called every frame with the current movement speed (0 = idle, 1 = full run).</summary>
        public void Animate(float speed01, float dt)
        {
            _speed01 = Mathf.Lerp(_speed01, Mathf.Clamp01(speed01), 1f - Mathf.Exp(-12f * dt));
            _phase += dt * Mathf.Lerp(2f, 11f, _speed01);

            float swing = Mathf.Sin(_phase) * 38f * _speed01;
            _legL.localRotation = Quaternion.Euler(swing, 0f, 0f);
            _legR.localRotation = Quaternion.Euler(-swing, 0f, 0f);
            _armL.localRotation = Quaternion.Euler(-swing * 0.8f, 0f, -4f);
            _armR.localRotation = Quaternion.Euler(swing * 0.8f, 0f, 4f);

            float bob = Mathf.Abs(Mathf.Sin(_phase)) * 0.07f * _speed01;
            float breathe = Mathf.Sin(_phase) * 0.015f * (1f - _speed01);
            _body.localPosition = new Vector3(0f, bob + breathe, 0f);
            _body.localRotation = Quaternion.Euler(6f * _speed01, 0f, 0f);
            _head.localRotation = Quaternion.Euler(-4f * _speed01 + breathe * 60f, 0f, 0f);
        }
    }
}
