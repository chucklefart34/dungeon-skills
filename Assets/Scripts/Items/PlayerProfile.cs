using System;

namespace DungeonSkills.Items
{
    /// <summary>
    /// Everything the player owns. The <see cref="Stash"/> and coins are permanent.
    /// The <see cref="RunBag"/> is what you're carrying: in a dungeon it is lost if you are
    /// knocked out before extracting. The <see cref="Pouch"/> is never lost.
    /// Plain C# so it can be saved to disk (milestone 10) and synced later.
    /// </summary>
    public class PlayerProfile
    {
        public static PlayerProfile Current { get; set; }

        public const int StashSize = 40;
        public const int BagSize = 12;
        public const int PouchSize = 2;

        public Inventory Stash { get; } = new Inventory("Stash", StashSize);
        public Inventory RunBag { get; } = new Inventory("Run Bag", BagSize);
        public Inventory Pouch { get; } = new Inventory("Secure Pouch", PouchSize);

        public const int StartingCoins = 50;

        /// <summary>True while inside a dungeon: coins found go to <see cref="RunCoins"/>.</summary>
        public bool InRun { get; set; }

        public int Coins { get; private set; } = StartingCoins;
        /// <summary>Coins picked up during the current dungeon run. Only yours once you extract.</summary>
        public int RunCoins { get; private set; }
        public event Action CoinsChanged;

        public void AddRunCoins(int amount)
        {
            RunCoins = Math.Max(0, RunCoins + amount);
            CoinsChanged?.Invoke();
        }

        /// <summary>Moves a fraction of the run coins into your wallet and clears the rest. Returns coins banked.</summary>
        public int BankRunCoins(float fraction)
        {
            int banked = (int)Math.Floor(RunCoins * fraction);
            RunCoins = 0;
            AddCoins(banked);
            CoinsChanged?.Invoke();
            return banked;
        }

        public void AddCoins(int amount)
        {
            if (amount == 0) return;
            Coins = Math.Max(0, Coins + amount);
            CoinsChanged?.Invoke();
        }

        public bool TrySpend(int amount)
        {
            if (amount < 0 || Coins < amount) return false;
            Coins -= amount;
            CoinsChanged?.Invoke();
            return true;
        }
    }
}
