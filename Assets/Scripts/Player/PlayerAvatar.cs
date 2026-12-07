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

        static readonly Quaternion SocketRest = Quaternion.Euler(90f, 0f, 0f);
        static readonly Quaternion SocketExtended = Quaternion.Euler(180f, 0f, 0f);

        // Action overrides (attack / dodge / downed).
        int _attackIndex;
        float _attackTime, _attackDuration;
        float _dodgeTime, _dodgeDuration;
        bool _downed;
        float _downedBlend;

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
            _torsoArmor = SceneUtil.MeshObject("Armour", ArmorMesh(PaletteColor.ClothBlue), _body, Vector3.zero);
            _torsoArmor.SetActive(false);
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

            // The sword is held in the right hand. At rest the blade points forward;
            // during swings it rotates to extend the arm.
            HandSocketR = new GameObject("HandSocketR").transform;
            HandSocketR.SetParent(_armR, false);
            HandSocketR.localPosition = new Vector3(0f, -0.48f, 0.02f);
            HandSocketR.localRotation = SocketRest;
            _sword = SceneUtil.MeshObject("Sword", SwordMesh(PaletteColor.StoneLight), HandSocketR, new Vector3(0f, 0.2f, 0f));

            // Pickaxe, shown while mining.
            var pick = new MeshBuilder();
            pick.Box(new Vector3(0f, 0.2f, 0f), new Vector3(0.07f, 0.8f, 0.07f), PaletteColor.Wood);
            pick.Box(new Vector3(0f, 0.58f, 0f), new Vector3(0.12f, 0.12f, 0.14f), PaletteColor.MetalDark);
            // Two curved-looking spikes pointing left and right (+Y of the prism rotated onto ±X).
            pick.SetTransform(new Vector3(0.05f, 0.58f, 0f), Quaternion.Euler(0f, 0f, -80f));
            pick.Prism(Vector3.zero, 0.06f, 0f, 0.36f, 4, PaletteColor.Metal, null, 45f);
            pick.SetTransform(new Vector3(-0.05f, 0.58f, 0f), Quaternion.Euler(0f, 0f, 80f));
            pick.Prism(Vector3.zero, 0.06f, 0f, 0.3f, 4, PaletteColor.Metal, null, 45f);
            pick.ResetTransform();
            _pickaxe = SceneUtil.MeshObject("Pickaxe", pick.ToMesh("Pickaxe"), HandSocketR, new Vector3(0f, 0.05f, 0f));
            _pickaxe.SetActive(false);
        }

        GameObject _sword, _pickaxe, _torsoArmor;

        static Mesh SwordMesh(PaletteColor blade)
        {
            var sword = new MeshBuilder();
            sword.Box(new Vector3(0f, 0.3f, 0f), new Vector3(0.1f, 0.75f, 0.03f), blade);
            sword.Prism(new Vector3(0f, 0.675f, 0f), 0.07f, 0f, 0.12f, 4, blade, null, 45f);
            sword.Box(new Vector3(0f, -0.1f, 0f), new Vector3(0.3f, 0.06f, 0.06f), PaletteColor.Gold);
            sword.Box(new Vector3(0f, -0.25f, 0f), new Vector3(0.06f, 0.24f, 0.06f), PaletteColor.Leather);
            return sword.ToMesh("Sword");
        }

        /// <summary>A chest plate worn over the tunic once armour is upgraded.</summary>
        static Mesh ArmorMesh(PaletteColor color)
        {
            var b = new MeshBuilder();
            b.Prism(new Vector3(0f, 0.72f, 0f), 0.34f, 0.4f, 0.38f, 4, color, color, 45f, true);
            b.Box(new Vector3(-0.32f, 1.1f, 0f), new Vector3(0.22f, 0.12f, 0.36f), color);
            b.Box(new Vector3(0.32f, 1.1f, 0f), new Vector3(0.22f, 0.12f, 0.36f), color);
            return b.ToMesh("Armour");
        }

        /// <summary>Updates the visible gear: blade colour, and a chest plate for armour tiers above 0.</summary>
        public void SetGear(PaletteColor blade, PaletteColor armor, bool showArmor, float bladeScale = 1f)
        {
            if (_sword != null)
            {
                _sword.GetComponent<MeshFilter>().sharedMesh = SwordMesh(blade);
                _sword.transform.localScale = new Vector3(bladeScale, bladeScale, bladeScale);
            }
            if (_torsoArmor != null)
            {
                _torsoArmor.SetActive(showArmor);
                if (showArmor) _torsoArmor.GetComponent<MeshFilter>().sharedMesh = ArmorMesh(armor);
            }
        }

        /// <summary>Swap between the sword and the pickaxe.</summary>
        public void SetTool(bool pickaxe)
        {
            if (_sword != null) _sword.SetActive(!pickaxe);
            if (_pickaxe != null) _pickaxe.SetActive(pickaxe);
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

        /// <summary>Start a sword swing. index 0/1 = horizontal slashes, 2 = overhead finisher.</summary>
        public void PlayAttack(int index, float duration)
        {
            _attackIndex = index;
            _attackDuration = duration;
            _attackTime = duration;
        }

        public void PlayDodge(float duration)
        {
            _dodgeDuration = duration;
            _dodgeTime = duration;
            _attackTime = 0f;
        }

        public void SetDowned(bool downed) => _downed = downed;

        static float EaseOut(float t) => 1f - (1f - t) * (1f - t);

        /// <summary>Called every frame with the current movement speed (0 = idle, 1 = full run).</summary>
        public void Animate(float speed01, float dt)
        {
            _speed01 = Mathf.Lerp(_speed01, Mathf.Clamp01(speed01), 1f - Mathf.Exp(-12f * dt));
            _phase += dt * Mathf.Lerp(2f, 11f, _speed01);

            // --- Base locomotion pose ---
            float swing = Mathf.Sin(_phase) * 38f * _speed01;
            Quaternion legL = Quaternion.Euler(swing, 0f, 0f);
            Quaternion legR = Quaternion.Euler(-swing, 0f, 0f);
            Quaternion armL = Quaternion.Euler(-swing * 0.8f, 0f, -4f);
            Quaternion armR = Quaternion.Euler(swing * 0.8f - 10f, 0f, 4f);
            float bob = Mathf.Abs(Mathf.Sin(_phase)) * 0.07f * _speed01;
            float breathe = Mathf.Sin(_phase) * 0.015f * (1f - _speed01);
            Vector3 bodyPos = new Vector3(0f, bob + breathe, 0f);
            Quaternion bodyRot = Quaternion.Euler(6f * _speed01, 0f, 0f);
            Quaternion headRot = Quaternion.Euler(-4f * _speed01 + breathe * 60f, 0f, 0f);
            Quaternion socket = SocketRest;

            // --- Sword swing ---
            if (_attackTime > 0f)
            {
                _attackTime -= dt;
                float t = 1f - Mathf.Clamp01(_attackTime / _attackDuration);
                // 0-25% wind up, 25-50% strike, 50-100% recover.
                float strike = t < 0.25f ? 0f : EaseOut(Mathf.Clamp01((t - 0.25f) / 0.25f));
                float weight = t < 0.25f ? t / 0.25f : (t < 0.6f ? 1f : 1f - (t - 0.6f) / 0.4f);
                weight = Mathf.Clamp01(weight);

                Quaternion attackArm, attackBody;
                if (_attackIndex == 2)
                {
                    attackArm = Quaternion.Euler(Mathf.Lerp(-170f, -15f, strike), 0f, 0f);
                    attackBody = Quaternion.Euler(Mathf.Lerp(-8f, 14f, strike), 0f, 0f);
                }
                else
                {
                    float dir = _attackIndex == 0 ? 1f : -1f;
                    attackArm = Quaternion.Euler(-85f, Mathf.Lerp(75f, -85f, strike) * dir, 0f);
                    attackBody = Quaternion.Euler(4f, Mathf.Lerp(25f, -30f, strike) * dir, 0f);
                }
                armR = Quaternion.Slerp(armR, attackArm, weight);
                armL = Quaternion.Slerp(armL, Quaternion.Euler(-35f, 0f, -20f), weight);
                bodyRot = Quaternion.Slerp(bodyRot, attackBody, weight);
                legL = Quaternion.Slerp(legL, Quaternion.Euler(-20f, 0f, 0f), weight * 0.6f);
                legR = Quaternion.Slerp(legR, Quaternion.Euler(15f, 0f, 0f), weight * 0.6f);
                socket = Quaternion.Slerp(SocketRest, SocketExtended, weight);
            }

            // --- Dodge roll: a full forward flip around the hips ---
            if (_dodgeTime > 0f)
            {
                _dodgeTime -= dt;
                float t = 1f - Mathf.Clamp01(_dodgeTime / _dodgeDuration);
                Quaternion roll = Quaternion.Euler(360f * EaseOut(t), 0f, 0f);
                Vector3 pivot = new Vector3(0f, 0.6f, 0f);
                bodyRot = roll;
                bodyPos = pivot + roll * -pivot + Vector3.down * Mathf.Sin(t * Mathf.PI) * 0.2f;
                legL = legR = Quaternion.Euler(-70f, 0f, 0f);
                armL = armR = Quaternion.Euler(-60f, 0f, 0f);
            }

            // --- Knocked out ---
            _downedBlend = Mathf.MoveTowards(_downedBlend, _downed ? 1f : 0f, dt * 4f);
            if (_downedBlend > 0f)
            {
                bodyRot = Quaternion.Slerp(bodyRot, Quaternion.Euler(-85f, 0f, 0f), _downedBlend);
                bodyPos = Vector3.Lerp(bodyPos, new Vector3(0f, 0.25f, -0.4f), _downedBlend);
            }

            _legL.localRotation = legL;
            _legR.localRotation = legR;
            _armL.localRotation = armL;
            _armR.localRotation = armR;
            _body.localPosition = bodyPos;
            _body.localRotation = bodyRot;
            _head.localRotation = headRot;
            HandSocketR.localRotation = socket;
        }
    }
}
