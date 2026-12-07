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

        /// <summary>Used by the save system.</summary>
        public void LoadCoins(int coins, int runCoins)
        {
            Coins = Math.Max(0, coins);
            RunCoins = Math.Max(0, runCoins);
            CoinsChanged?.Invoke();
        }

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

        /// <summary>Current tier of each upgrade track (index = <see cref="Upgrades.Tracks"/> order).</summary>
        public int[] UpgradeTiers { get; } = new int[Upgrades.Tracks.Length];
        public event Action UpgradesChanged;

        public int Tier(UpgradeTrack track) => UpgradeTiers[track.Index];

        /// <summary>Owned amount of an item across Stash, Run Bag and Pouch.</summary>
        public int Owned(ItemDefinition item) => Stash.Count(item) + RunBag.Count(item) + Pouch.Count(item);

        /// <summary>Takes items from the Stash first, then the Run Bag, then the Pouch.</summary>
        public bool TakeItems(ItemDefinition item, int count)
        {
            if (Owned(item) < count) return false;
            int left = count;
            left -= Stash.Remove(item, left);
            if (left > 0) left -= RunBag.Remove(item, left);
            if (left > 0) Pouch.Remove(item, left);
            return true;
        }

        public bool CanAfford(UpgradeTier tier)
        {
            if (Coins < tier.Coins) return false;
            foreach (var m in tier.Materials)
                if (Owned(ItemDatabase.Get(m.ItemId)) < m.Count) return false;
            return true;
        }

        public bool TryBuyUpgrade(UpgradeTrack track)
        {
            var next = track.Next(Tier(track));
            if (next == null || !CanAfford(next)) return false;
            foreach (var m in next.Materials) TakeItems(ItemDatabase.Get(m.ItemId), m.Count);
            TrySpend(next.Coins);
            UpgradeTiers[track.Index]++;
            UpgradesChanged?.Invoke();
            return true;
        }

        public void SetTier(UpgradeTrack track, int tier)
        {
            UpgradeTiers[track.Index] = Math.Max(0, Math.Min(tier, track.Tiers.Length - 1));
            UpgradesChanged?.Invoke();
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
