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

    public enum RunOutcome { Extracted, LeftEarly, KnockedOut }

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
        Autosaver _autosaver;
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

            Sfx.Init();
            var profile = new PlayerProfile();
            PlayerProfile.Current = profile;
            bool hadSave = SaveSystem.Load(profile, out bool interruptedRun);
            if (!hadSave) profile.GiveStarterGear();
            _autosaver = gameObject.AddComponent<Autosaver>();
            _autosaver.Init(profile);
            WorldEnvironment.Setup();
            _hubRoot = HubBuilder.Build();
            _trainingRoot = TrainingGroundsBuilder.Build();
            Player = PlayerController.Create(HubBuilder.SpawnPoint);
            IsoCameraRig.Create(Player.transform);
            WorldEnvironment.Apply(EnvironmentSettings.Overworld);
            var savedAnimal = AnimalLibrary.Get(profile.Animal);
            Player.SetAnimal(savedAnimal ?? AnimalLibrary.Rabbit, profile);
            if (savedAnimal == null) profile.Animal = "";
            profile.UpgradesChanged += () => Player.ApplyUpgrades(profile);
            profile.EquipmentChanged += () => Player.ApplyUpgrades(profile);
            profile.SkillLevelUp += (skill, level) => Player.ApplyUpgrades(profile);
            profile.ProgressChanged += () => Player.ApplyUpgrades(profile);
            profile.Milestone += (title, detail) =>
            {
                Sfx.Play(SfxId.LevelUp, 0.7f, 1.15f, 0f);
                if (Hud.Instance != null) Hud.Instance.Toast($"<color=#ffd36b><b>{title}</b></color>\n<size=24>{detail}</size>", 3.5f);
            };
            Hud.Create();
            // Arcade idle income while you were away, then keep it ticking.
            gameObject.AddComponent<DungeonSkills.Arcade.ArcadeTicker>();

            if (interruptedRun)
            {
                // The game was closed mid-run: treat it like leaving early.
                var lost = profile.RunBag.LoseHalf();
                int coins = profile.BankRunCoins(0.5f);
                profile.InRun = false;
                _autosaver.SaveNow();
                ModalDialog.Instance.Show("RUN INTERRUPTED",
                    "The game closed while you were in a dungeon, so it counts as leaving early.\n" +
                    $"You kept half of each stack and <color=#ffd36b>{coins} coins</color>.\nLost:\n" + ModalDialog.ItemLines(lost),
                    () => { }, new ModalDialog.Choice("OK", ModalDialog.Primary, () => { }));
            }
            if (!string.IsNullOrEmpty(profile.PendingNotice) && ModalDialog.Instance != null)
            {
                string notice = profile.PendingNotice;
                profile.PendingNotice = null;
                _autosaver.MarkDirty();
                ModalDialog.Instance.Show("GAME UPDATED", notice, () => { }, new ModalDialog.Choice("Nice!", ModalDialog.Primary, () => { }));
            }
            if (savedAnimal == null)
            {
                AnimalSelectPanel.Instance.Open(true, animal =>
                {
                    ChooseAnimal(animal);
                    Hud.Instance.Toast($"Welcome, {animal.Name}!\nTrain on the island to the east, then enter the Crystal Mines through the portal.", 6f);
                });
            }
        }

        public void ChooseAnimal(AnimalDefinition animal)
        {
            Player.SetAnimal(animal, PlayerProfile.Current);
            _autosaver.MarkDirty();
            Combat.Shard.Burst(Player.transform.position + Vector3.up, Visual.PaletteColor.Gold, 16, 5f);
        }

        public void OpenAnimalDen()
        {
            if (_run != null || AnimalSelectPanel.Instance == null) return;
            AnimalSelectPanel.Instance.Open(false, animal =>
            {
                if (animal == Player.Animal) return;
                ChooseAnimal(animal);
                Hud.Instance.PickupFeed($"You are now a {animal.Name}!", new Color(1f, 0.85f, 0.4f));
            });
        }

        /// <summary>Opens the run setup screen (focus, difficulty, cost, rules) for a dungeon.</summary>
        public void RequestEnterDungeon(DungeonDefinition def)
        {
            if (_run != null || _transitioning || RunSetupPanel.Instance == null) return;
            RunSetupPanel.Instance.Open(def, config =>
            {
                int cost = RunSetupPanel.EffectiveCost(config);
                if (cost <= 0 || PlayerProfile.Current.TrySpend(cost)) EnterDungeon(config.Dungeon ?? def, config);
                else Sfx.Play(SfxId.Error);
            });
        }

        void EnterDungeon(DungeonDefinition def, RunConfig config)
        {
            if (_run != null || _transitioning || Hud.Instance == null) return;
            _transitioning = true;
            Hud.Instance.Toast($"Entering the {def.DisplayName}...", 1.5f);
            Sfx.Play(SfxId.Portal);
            Hud.Instance.FadeThrough(() =>
            {
                _hubRoot.gameObject.SetActive(false);
                _trainingRoot.gameObject.SetActive(false);
                ClearLoot();

                _run = DungeonRun.Begin(def, config, Random.Range(1, int.MaxValue), DungeonOrigin);
                PlayerProfile.Current.InRun = true;
                _autosaver.MarkDirty();
                WorldEnvironment.Apply(def.Environment);
                if (config.Heat != null && config.Heat.Darkness)
                {
                    RenderSettings.fogStartDistance *= 0.45f;
                    RenderSettings.fogEndDistance *= 0.5f;
                }
                Player.ApplyUpgrades(PlayerProfile.Current);
                Player.Health.Revive();
                Player.Teleport(_run.SpawnPoint);
                Player.OnRespawn = () => LeaveDungeon(RunOutcome.KnockedOut);
                _minimap = DungeonMinimap.Create(Hud.Instance.SafeRoot, _run);
                if (_run.IsApex)
                    Hud.Instance.Toast("<color=#ff4a4a><b>THE APEX</b></color>\n<size=26>Every kill is worth a fortune. Good luck.</size>", 5f);
                else if (config.Heat != null && config.Heat.Level > 0)
                    Hud.Instance.Toast($"<color=#ff8a5c><b>HEAT {config.Heat.Level}</b></color>\n<size=26>{config.Heat.CurseNames()}</size>\n<size=22>Press C to see every curse.</size>", 5f);
                _transitioning = false;
            });
        }

        public void RequestEarlyExit()
        {
            if (_run == null || ModalDialog.Instance == null) return;
            var bag = PlayerProfile.Current.RunBag;
            ModalDialog.Instance.Show("LEAVE EARLY?",
                $"The extraction portal opens when the <b>{_run.Def.FinalRoomName}</b> is cleared.\n" +
                "Leave now and every stack in your Run Bag is <color=#ff9b8a>cut in half</color> (single items are lost), along with half the coins you found.\n\n" +
                $"Currently carrying {bag.UsedSlots} stacks worth {bag.TotalValue} coins, plus {PlayerProfile.Current.RunCoins} coins.",
                () => { },
                new ModalDialog.Choice("Leave early", ModalDialog.Danger, () => LeaveDungeon(RunOutcome.LeftEarly)),
                new ModalDialog.Choice("Keep exploring", ModalDialog.Secondary, () => { }));
        }

        /// <summary>Ends the run: applies the outcome's rules, returns to the hub, and shows a summary.</summary>
        public void LeaveDungeon(RunOutcome outcome)
        {
            if (_run == null || _transitioning || Hud.Instance == null) return;
            _transitioning = true;

            var profile = PlayerProfile.Current;

            // Dungeoneering XP for the run (granted before the run ends so difficulty bonuses apply).
            float outcomeMult = outcome == RunOutcome.Extracted ? 1f : outcome == RunOutcome.LeftEarly ? 0.5f : 0.25f;
            float dungXp = (30f + 12f * _run.RoomsCleared + (_run.BossDefeated ? 80f : 0f)) * outcomeMult;
            int heatLevel = _run.Config.Heat != null ? _run.Config.Heat.Level : 0;
            int dungLevelBefore = profile.SkillLevel(Progression.SkillType.Dungeoneering);
            int xpBefore = profile.SkillXp[(int)Progression.SkillType.Dungeoneering];
            Progression.SkillRewards.Grant(Progression.SkillType.Dungeoneering, dungXp);
            int xpGained = profile.SkillXp[(int)Progression.SkillType.Dungeoneering] - xpBefore;
            string xpLine = $"\n\n<color=#b9a8ff>+{xpGained} Dungeoneering XP</color>";
            float extractBonus = Progression.SkillInfo.DungeoneeringExtractBonus(dungLevelBefore) * (_run.IsApex ? DungeonDefinition.ApexExtractMult : 1f);

            string title, body;
            switch (outcome)
            {
                case RunOutcome.Extracted:
                {
                    var kept = profile.RunBag.Snapshot();
                    int coins = profile.BankRunCoins(extractBonus);
                    title = _run.IsApex ? "YOU SURVIVED THE APEX!" : "EXTRACTED!";
                    body = "You made it out with everything:\n" + ModalDialog.ItemLines(kept) +
                           $"\n  <color=#ffd36b>+{coins} coins</color>\n\nStore your loot in the <b>Stash</b> so it's safe on your next run.";
                    break;
                }
                case RunOutcome.LeftEarly:
                {
                    var lost = profile.RunBag.LoseHalf();
                    var kept = profile.RunBag.Snapshot();
                    int found = profile.RunCoins;
                    int coins = profile.BankRunCoins(0.5f);
                    title = "LEFT EARLY";
                    xpLine += "";
                    body = "Kept:\n" + ModalDialog.ItemLines(kept) + $"\n  <color=#ffd36b>+{coins} coins</color>" +
                           "\nLost:\n" + ModalDialog.ItemLines(lost) + $"\n  <color=#ff9b8a>{found - coins} coins</color>";
                    break;
                }
                default:
                {
                    var lost = profile.RunBag.TakeAll();
                    int found = profile.RunCoins;
                    profile.BankRunCoins(0f);
                    var pouch = profile.Pouch.Snapshot();
                    title = "KNOCKED OUT";
                    body = "You were carried out of the mines and lost your Run Bag:\n" + ModalDialog.ItemLines(lost) +
                           $"\n  <color=#ff9b8a>{found} coins</color>" +
                           "\nYour Secure Pouch kept:\n" + ModalDialog.ItemLines(pouch);
                    break;
                }
            }
            if (heatLevel > 0) xpLine += $"\n<color=#ffb35c>Heat {heatLevel} bonuses applied.</color>";
            body += xpLine;
            if (outcome == RunOutcome.Extracted && heatLevel > profile.BestHeat) { profile.BestHeat = heatLevel; body += $"\n<color=#ff8a5c><b>New best: Heat {heatLevel} cleared!</b></color>"; }
            profile.InRun = false;
            _autosaver.MarkDirty();

            Sfx.Play(outcome == RunOutcome.Extracted ? SfxId.Extract : SfxId.Portal, 0.9f, outcome == RunOutcome.KnockedOut ? 0.7f : 1f, 0f);
            Hud.Instance.FadeThrough(() =>
            {
                ClearLoot();
                if (_minimap != null) Destroy(_minimap.gameObject);
                Destroy(_run.gameObject);
                _run = null;
                HeatState.Current = null;
                Enemies.Enemy.SpeedMult = 1f;
                Player.ApplyUpgrades(profile);

                _hubRoot.gameObject.SetActive(true);
                _trainingRoot.gameObject.SetActive(true);
                WorldEnvironment.Apply(EnvironmentSettings.Overworld);
                Player.OnRespawn = null;
                Player.Health.Revive();
                Player.Teleport(HubReturnPoint);
                Hud.Instance.SetAreaLabel("");
                _transitioning = false;
                if (ModalDialog.Instance != null)
                    ModalDialog.Instance.Show(title, body, () => { }, new ModalDialog.Choice("Continue", ModalDialog.Primary, () => { }));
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
