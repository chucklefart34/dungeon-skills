using DungeonSkills.CameraRig;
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

    public class GameRoot : MonoBehaviour
    {
        public PlayerController Player { get; private set; }

        void Awake()
        {
            DontDestroyOnLoad(gameObject);
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            // Disable any camera/light left in the scene (e.g. Unity's default SampleScene).
            foreach (var cam in FindObjectsByType<Camera>()) cam.gameObject.SetActive(false);
            foreach (var light in FindObjectsByType<Light>()) light.gameObject.SetActive(false);

            PlayerProfile.Current = new PlayerProfile();
            WorldEnvironment.Setup();
            HubBuilder.Build();
            TrainingGroundsBuilder.Build();
            Player = PlayerController.Create(HubBuilder.SpawnPoint);
            IsoCameraRig.Create(Player.transform);
            Hud.Create();
        }
    }
}
