using System;
using DungeonSkills.Progression;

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

        /// <summary>The chosen animal's id ("" until the player picks one).</summary>
        public string Animal { get; set; } = "";
        /// <summary>Skill that gets +25% XP from the chosen animal (set by the player controller).</summary>
        public SkillType? FavoredSkill { get; set; }

        // ------------------------------------------------------------ Skills

        public int[] SkillXp { get; } = new int[SkillInfo.All.Length];
        /// <summary>Fired when any skill levels up (skill, new level).</summary>
        public event Action<SkillType, int> SkillLevelUp;

        public int SkillLevel(SkillType s) => SkillInfo.LevelFromXp(SkillXp[(int)s], out _, out _);

        /// <summary>Adds XP. Returns how many levels were gained.</summary>
        public int AddSkillXp(SkillType s, int xp)
        {
            int before = SkillLevel(s);
            SkillXp[(int)s] = Math.Max(0, SkillXp[(int)s] + xp);
            int after = SkillLevel(s);
            if (after > before) SkillLevelUp?.Invoke(s, after);
            return after - before;
        }

        public void LoadSkillXp(int[] xp)
        {
            if (xp == null) return;
            for (int i = 0; i < xp.Length && i < SkillXp.Length; i++) SkillXp[i] = Math.Max(0, xp[i]);
        }

        // ------------------------------------------------------------ Equipment

        /// <summary>Equipped weapon item, or null to use your forged sword. Equipped gear is never lost.</summary>
        public ItemDefinition EquippedWeapon { get; private set; }
        public event Action EquipmentChanged;

        /// <summary>Equips the weapon in a slot; the previously equipped weapon goes into that slot.</summary>
        public bool Equip(Inventory from, int slot)
        {
            var stack = from[slot];
            if (stack == null || !stack.Item.IsWeapon) return false;
            var previous = EquippedWeapon;
            from.RemoveFromSlot(slot, 1);
            if (previous != null) from.Set(slot, new ItemStack(previous, 1));
            EquippedWeapon = stack.Item;
            EquipmentChanged?.Invoke();
            return true;
        }

        /// <summary>Puts the equipped weapon back into the bag (or stash if the bag is full).</summary>
        public bool Unequip()
        {
            if (EquippedWeapon == null) return false;
            var target = RunBag.SpaceFor(EquippedWeapon) > 0 ? RunBag : Stash.SpaceFor(EquippedWeapon) > 0 ? Stash : null;
            if (target == null) return false;
            target.Add(EquippedWeapon, 1);
            EquippedWeapon = null;
            EquipmentChanged?.Invoke();
            return true;
        }

        public void LoadEquipped(ItemDefinition weapon)
        {
            EquippedWeapon = weapon != null && weapon.IsWeapon ? weapon : null;
            EquipmentChanged?.Invoke();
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
