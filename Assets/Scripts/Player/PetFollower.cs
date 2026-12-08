using DungeonSkills.Progression;
using DungeonSkills.Visual;
using UnityEngine;

namespace DungeonSkills.Player
{
    /// <summary>The active pet: a small low-poly companion that bobs along behind the player.</summary>
    public class PetFollower : MonoBehaviour
    {
        public static PetFollower Instance { get; private set; }

        Transform _target, _model;
        string _petId;
        float _anim;
        Vector3 _velocity;

        /// <summary>Spawns, swaps or removes the follower to match the active pet.</summary>
        public static void Sync(PlayerController player, OwnedPet pet)
        {
            string id = pet?.Def != null ? pet.Id : null;
            if (Instance != null && Instance._petId == id) return;
            if (Instance != null) { Destroy(Instance.gameObject); Instance = null; }
            if (id == null || player == null) return;

            var go = new GameObject("Pet_" + id);
            var f = go.AddComponent<PetFollower>();
            f._target = player.transform;
            f._petId = id;
            go.transform.position = player.transform.position + new Vector3(-1f, 0f, -1f);
            var model = SceneUtil.MeshObject("Model", BuildMesh(pet.Def), go.transform, Vector3.zero, 0f, 1f, null, false);
            f._model = model.transform;
            Instance = f;
        }

        void Update()
        {
            if (_target == null) { Destroy(gameObject); return; }
            _anim += Time.deltaTime;
            // Stay behind and to the side of the player.
            Vector3 back = -_target.forward;
            Vector3 want = _target.position + back * 1.3f + _target.right * 0.9f;
            float dist = Vector3.Distance(transform.position, want);
            if (dist > 25f) transform.position = want;   // teleported (entering a dungeon)
            transform.position = Vector3.SmoothDamp(transform.position, want, ref _velocity, 0.25f);
            Vector3 flat = _velocity;
            flat.y = 0f;
            if (flat.sqrMagnitude > 0.05f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(flat), 10f * Time.deltaTime);
            float bob = flat.sqrMagnitude > 0.2f ? Mathf.Abs(Mathf.Sin(_anim * 12f)) * 0.15f : Mathf.Sin(_anim * 3f) * 0.04f + 0.04f;
            _model.localPosition = new Vector3(0f, bob, 0f);
        }

        static Mesh BuildMesh(PetDefinition def)
        {
            var b = new MeshBuilder();
            var body = def.Body;
            var accent = def.Accent;
            switch (def.Shape)
            {
                case "bat":
                    b.Blob(new Vector3(0f, 0.75f, 0f), new Vector3(0.18f, 0.2f, 0.18f), body, 5, 0.12f);
                    b.DoubleQuad(new Vector3(-0.12f, 0.8f, 0f), new Vector3(-0.5f, 0.9f, 0f), new Vector3(-0.45f, 0.65f, 0f), new Vector3(-0.12f, 0.7f, 0f), body);
                    b.DoubleQuad(new Vector3(0.12f, 0.8f, 0f), new Vector3(0.5f, 0.9f, 0f), new Vector3(0.45f, 0.65f, 0f), new Vector3(0.12f, 0.7f, 0f), body);
                    b.Box(new Vector3(-0.06f, 0.8f, 0.17f), new Vector3(0.05f, 0.04f, 0.02f), accent);
                    b.Box(new Vector3(0.06f, 0.8f, 0.17f), new Vector3(0.05f, 0.04f, 0.02f), accent);
                    break;
                case "rock":
                    b.Blob(new Vector3(0f, 0.25f, 0f), new Vector3(0.3f, 0.25f, 0.28f), body, 7, 0.25f);
                    b.Crystal(new Vector3(0.08f, 0.42f, -0.05f), 0.07f, 0.25f, accent, 5);
                    b.Box(new Vector3(-0.08f, 0.3f, 0.25f), new Vector3(0.05f, 0.06f, 0.02f), PaletteColor.Black);
                    b.Box(new Vector3(0.08f, 0.3f, 0.25f), new Vector3(0.05f, 0.06f, 0.02f), PaletteColor.Black);
                    break;
                case "bird":
                    b.Blob(new Vector3(0f, 0.3f, 0f), new Vector3(0.22f, 0.22f, 0.24f), body, 9, 0.1f);
                    b.Blob(new Vector3(0f, 0.52f, 0.1f), new Vector3(0.15f, 0.15f, 0.15f), body, 10, 0.1f);
                    b.Prism(new Vector3(0f, 0.5f, 0.24f), 0.05f, 0f, 0.1f, 4, PaletteColor.Beak);
                    b.Box(new Vector3(-0.07f, 0.56f, 0.22f), new Vector3(0.04f, 0.04f, 0.02f), PaletteColor.Black);
                    b.Box(new Vector3(0.07f, 0.56f, 0.22f), new Vector3(0.04f, 0.04f, 0.02f), PaletteColor.Black);
                    b.Prism(new Vector3(0f, 0.65f, 0.08f), 0.04f, 0f, 0.1f, 4, accent);
                    break;
                case "fox":
                case "drake":
                {
                    bool drake = def.Shape == "drake";
                    b.Blob(new Vector3(0f, 0.3f, -0.05f), new Vector3(0.18f, 0.17f, 0.3f), body, 11, 0.1f);
                    b.Box(new Vector3(0f, 0.45f, 0.25f), new Vector3(0.2f, 0.18f, 0.18f), body);
                    b.Box(new Vector3(0f, 0.41f, 0.37f), new Vector3(0.1f, 0.08f, 0.1f), accent);
                    b.Prism(new Vector3(-0.07f, 0.54f, 0.22f), 0.04f, 0f, 0.1f, 4, drake ? accent : body);
                    b.Prism(new Vector3(0.07f, 0.54f, 0.22f), 0.04f, 0f, 0.1f, 4, drake ? accent : body);
                    foreach (var p in new[] { new Vector3(-0.1f, 0.1f, 0.15f), new Vector3(0.1f, 0.1f, 0.15f), new Vector3(-0.1f, 0.1f, -0.22f), new Vector3(0.1f, 0.1f, -0.22f) })
                        b.Box(p, new Vector3(0.06f, 0.2f, 0.06f), body);
                    b.SetTransform(new Vector3(0f, 0.38f, -0.35f), Quaternion.Euler(-30f, 0f, 0f));
                    b.Box(new Vector3(0f, 0f, -0.1f), new Vector3(0.08f, 0.08f, 0.24f), accent);
                    b.ResetTransform();
                    if (drake)
                    {
                        b.DoubleQuad(new Vector3(-0.1f, 0.4f, 0f), new Vector3(-0.42f, 0.6f, -0.1f), new Vector3(-0.35f, 0.4f, -0.2f), new Vector3(-0.1f, 0.35f, -0.1f), accent);
                        b.DoubleQuad(new Vector3(0.1f, 0.4f, 0f), new Vector3(0.42f, 0.6f, -0.1f), new Vector3(0.35f, 0.4f, -0.2f), new Vector3(0.1f, 0.35f, -0.1f), accent);
                    }
                    break;
                }
                case "titan":
                    b.Box(new Vector3(-0.1f, 0.12f, 0f), new Vector3(0.12f, 0.24f, 0.14f), accent);
                    b.Box(new Vector3(0.1f, 0.12f, 0f), new Vector3(0.12f, 0.24f, 0.14f), accent);
                    b.Blob(new Vector3(0f, 0.42f, 0f), new Vector3(0.28f, 0.22f, 0.2f), body, 13, 0.15f);
                    b.Box(new Vector3(0f, 0.66f, 0.02f), new Vector3(0.18f, 0.15f, 0.16f), body);
                    b.Box(new Vector3(-0.05f, 0.67f, 0.105f), new Vector3(0.04f, 0.03f, 0.01f), PaletteColor.Frost);
                    b.Box(new Vector3(0.05f, 0.67f, 0.105f), new Vector3(0.04f, 0.03f, 0.01f), PaletteColor.Frost);
                    b.Box(new Vector3(-0.32f, 0.38f, 0f), new Vector3(0.12f, 0.3f, 0.12f), accent);
                    b.Box(new Vector3(0.32f, 0.38f, 0f), new Vector3(0.12f, 0.3f, 0.12f), accent);
                    break;
                default: // blob
                    b.Blob(new Vector3(0f, 0.2f, 0f), new Vector3(0.28f, 0.22f, 0.28f), body, 3, 0.12f);
                    b.Box(new Vector3(-0.08f, 0.25f, 0.26f), new Vector3(0.05f, 0.08f, 0.02f), PaletteColor.Black);
                    b.Box(new Vector3(0.08f, 0.25f, 0.26f), new Vector3(0.05f, 0.08f, 0.02f), PaletteColor.Black);
                    b.Blob(new Vector3(0.1f, 0.34f, 0.08f), new Vector3(0.06f, 0.04f, 0.05f), PaletteColor.White, 4, 0.1f);
                    break;
            }
            return b.ToMesh("Pet_" + def.Id);
        }
    }
}
