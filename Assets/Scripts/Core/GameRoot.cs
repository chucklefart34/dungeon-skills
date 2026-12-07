using DungeonSkills.CameraRig;
using DungeonSkills.Dungeon;
using DungeonSkills.Items;
using DungeonSkills.Player;
using DungeonSkills.UI;
using DungeonSkills.World;
using UnityEngine;

namespace DungeonSkills.Core
{
    /// <summary>
    /// Entry point. The game builds itself from code when any scene loads, so the project
    /// needs no hand-made scene files yet (and the CI build machine can build it headless).
    /// </summary>
    public static class Bootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Init()
        {
            if (Object.FindAnyObjectByType<GameRoot>() != null) return;
            new GameObject("GameRoot").AddComponent<GameRoot>();
        }
    }

    /// <summary>
    /// Owns the top-level game flow: builds the hub, and moves the player between the hub
    /// and dungeon runs (with a fade, lighting change and HUD changes).
    /// </summary>
    public class GameRoot : MonoBehaviour
    {
        public static GameRoot Instance { get; private set; }

        /// <summary>Dungeons are built far away from the hub so the two never overlap.</summary>
        static readonly Vector3 DungeonOrigin = new Vector3(0f, 0f, 1000f);
        static readonly Vector3 HubReturnPoint = new Vector3(0f, 0.1f, 8f);

        public PlayerController Player { get; private set; }
        public bool InDungeon => _run != null;

        Transform _hubRoot, _trainingRoot;
        DungeonRun _run;
        DungeonMinimap _minimap;
        bool _transitioning;

        void Awake()
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            // Disable any camera/light left in the scene (e.g. Unity's default SampleScene).
            foreach (var cam in FindObjectsByType<Camera>()) cam.gameObject.SetActive(false);
            foreach (var light in FindObjectsByType<Light>()) light.gameObject.SetActive(false);

            PlayerProfile.Current = new PlayerProfile();
            WorldEnvironment.Setup();
            _hubRoot = HubBuilder.Build();
            _trainingRoot = TrainingGroundsBuilder.Build();
            Player = PlayerController.Create(HubBuilder.SpawnPoint);
            IsoCameraRig.Create(Player.transform);
            Hud.Create();
        }

        public void EnterDungeon(DungeonDefinition def)
        {
            if (_run != null || _transitioning || Hud.Instance == null) return;
            _transitioning = true;
            Hud.Instance.Toast($"Entering the {def.DisplayName}...", 1.5f);
            Hud.Instance.FadeThrough(() =>
            {
                _hubRoot.gameObject.SetActive(false);
                _trainingRoot.gameObject.SetActive(false);
                ClearLoot();

                _run = DungeonRun.Begin(def, Random.Range(1, int.MaxValue), DungeonOrigin);
                WorldEnvironment.Apply(def.Environment);
                Player.Health.Revive();
                Player.Teleport(_run.SpawnPoint);
                Player.OnRespawn = () => LeaveDungeon("You were carried out of the mines.");
                _minimap = DungeonMinimap.Create(Hud.Instance.SafeRoot, _run);
                _transitioning = false;
            });
        }

        public void LeaveDungeon(string message)
        {
            if (_run == null || _transitioning || Hud.Instance == null) return;
            _transitioning = true;
            Hud.Instance.FadeThrough(() =>
            {
                ClearLoot();
                if (_minimap != null) Destroy(_minimap.gameObject);
                Destroy(_run.gameObject);
                _run = null;

                _hubRoot.gameObject.SetActive(true);
                _trainingRoot.gameObject.SetActive(true);
                WorldEnvironment.Apply(EnvironmentSettings.Overworld);
                Player.OnRespawn = null;
                Player.Health.Revive();
                Player.Teleport(HubReturnPoint);
                Hud.Instance.SetAreaLabel("");
                if (!string.IsNullOrEmpty(message)) Hud.Instance.Toast(message, 3f);
                _transitioning = false;
            });
        }

        static void ClearLoot()
        {
            // Loot left on the ground doesn't follow you between areas.
            for (int i = LootPickup.All.Count - 1; i >= 0; i--)
                if (LootPickup.All[i] != null) Destroy(LootPickup.All[i].gameObject);
        }
    }
}
