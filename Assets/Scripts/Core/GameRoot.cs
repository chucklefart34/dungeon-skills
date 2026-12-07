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

            var profile = new PlayerProfile();
            PlayerProfile.Current = profile;
            bool hadSave = SaveSystem.Load(profile, out bool interruptedRun);
            _autosaver = gameObject.AddComponent<Autosaver>();
            _autosaver.Init(profile);
            WorldEnvironment.Setup();
            _hubRoot = HubBuilder.Build();
            _trainingRoot = TrainingGroundsBuilder.Build();
            Player = PlayerController.Create(HubBuilder.SpawnPoint);
            IsoCameraRig.Create(Player.transform);
            Player.ApplyUpgrades(profile);
            Hud.Create();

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
            else if (!hadSave)
            {
                Hud.Instance.Toast("Welcome, adventurer!\nTrain on the island to the east, then enter the Crystal Mines through the portal.", 6f);
            }
        }

        /// <summary>Shows the entry screen (cost and rules) for a dungeon.</summary>
        public void RequestEnterDungeon(DungeonDefinition def)
        {
            if (_run != null || _transitioning || ModalDialog.Instance == null) return;
            var profile = PlayerProfile.Current;
            int cost = def.EntryCost;
            bool canAfford = profile.Coins >= cost;
            string bagWarning = profile.RunBag.IsEmpty
                ? ""
                : $"\n<color=#ff9b8a>Your Run Bag already holds {profile.RunBag.UsedSlots} stacks. They'll be at risk too. Store them in the Stash first?</color>";
            string body =
                $"Entry cost: <color=#ffd36b>{cost} coins</color>   (you have {profile.Coins})\n\n" +
                "- Defeat everything in the <b>Crystal Heart</b> (deepest room) to open the <b>extraction portal</b> and keep all your loot.\n" +
                "- Leave early through the start portal and you keep only <b>half</b> of each stack and half your coins.\n" +
                "- Get knocked out and you lose your whole <b>Run Bag</b> and the coins you found. Your <b>Secure Pouch</b> is always safe." +
                bagWarning;

            if (canAfford)
            {
                ModalDialog.Instance.Show(def.DisplayName.ToUpperInvariant(), body, () => { },
                    new ModalDialog.Choice($"Enter ({cost} coins)", ModalDialog.Primary, () =>
                    {
                        if (PlayerProfile.Current.TrySpend(cost)) EnterDungeon(def);
                    }),
                    new ModalDialog.Choice("Not yet", ModalDialog.Secondary, () => { }));
            }
            else
            {
                ModalDialog.Instance.Show(def.DisplayName.ToUpperInvariant(),
                    body + $"\n\n<color=#ff9b8a>You need {cost - profile.Coins} more coins. Defeat enemies in the Training Grounds to earn some.</color>",
                    () => { }, new ModalDialog.Choice("OK", ModalDialog.Secondary, () => { }));
            }
        }

        void EnterDungeon(DungeonDefinition def)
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
                PlayerProfile.Current.InRun = true;
                _autosaver.MarkDirty();
                WorldEnvironment.Apply(def.Environment);
                Player.Health.Revive();
                Player.Teleport(_run.SpawnPoint);
                Player.OnRespawn = () => LeaveDungeon(RunOutcome.KnockedOut);
                _minimap = DungeonMinimap.Create(Hud.Instance.SafeRoot, _run);
                _transitioning = false;
            });
        }

        public void RequestEarlyExit()
        {
            if (_run == null || ModalDialog.Instance == null) return;
            var bag = PlayerProfile.Current.RunBag;
            ModalDialog.Instance.Show("LEAVE EARLY?",
                "The extraction portal opens when the <b>Crystal Heart</b> is cleared.\n" +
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
            string title, body;
            switch (outcome)
            {
                case RunOutcome.Extracted:
                {
                    var kept = profile.RunBag.Snapshot();
                    int coins = profile.BankRunCoins(1f);
                    title = "EXTRACTED!";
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
            profile.InRun = false;
            _autosaver.MarkDirty();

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
