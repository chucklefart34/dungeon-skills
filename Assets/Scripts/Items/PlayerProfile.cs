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

        /// <summary>A one-time message to show after loading (e.g. what a save migration changed).</summary>
        public string PendingNotice;

        /// <summary>Highest Heat level extracted from.</summary>
        public int BestHeat;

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
            if (after > before) { DungeonSkills.Core.Sfx.Play(DungeonSkills.Core.SfxId.LevelUp, 0.8f, 1f, 0f); SkillLevelUp?.Invoke(s, after); }
            return after - before;
        }

        public void LoadSkillXp(int[] xp)
        {
            if (xp == null) return;
            for (int i = 0; i < xp.Length && i < SkillXp.Length; i++) SkillXp[i] = Math.Max(0, xp[i]);
        }

        // ------------------------------------------------------------ Equipment

        /// <summary>
        /// Worn gear: 0 weapon, 1 helmet, 2 chestplate, 3 boots, 4-6 accessories, 7 pickaxe.
        /// Equipped gear is never lost when you're knocked out.
        /// </summary>
        public Inventory Equipment { get; } = new Inventory("Equipment", 8);
        public static readonly EquipSlot[] EquipmentSlots =
            { EquipSlot.Weapon, EquipSlot.Helmet, EquipSlot.Chest, EquipSlot.Boots, EquipSlot.Accessory, EquipSlot.Accessory, EquipSlot.Accessory, EquipSlot.Tool };
        public static readonly string[] EquipmentSlotNames = { "Weapon", "Helmet", "Chest", "Boots", "Charm", "Charm", "Charm", "Pickaxe" };
        public const int ToolSlot = 7;

        /// <summary>New characters start with a Wooden Sword and an Old Pickaxe.</summary>
        public void GiveStarterGear()
        {
            if (Equipment[0] == null) Equipment.Set(0, new ItemStack(ItemDatabase.Get("wooden_sword"), 1, "sharp", 3));
            if (Equipment[ToolSlot] == null) Equipment.Set(ToolSlot, new ItemStack(ItemDatabase.Get("old_pickaxe"), 1, "steady", 3));
            EquipmentChanged?.Invoke();
        }
        public event Action EquipmentChanged;

        public ItemStack EquippedWeapon => Equipment[0];
        public ItemStack EquippedTool => Equipment[ToolSlot];

        /// <summary>Equips the gear in a slot; whatever was worn there goes back into that slot.</summary>
        public bool Equip(Inventory from, int index)
        {
            var stack = from[index];
            if (stack == null || !stack.Item.IsGear || from == Equipment) return false;
            int target = -1;
            for (int i = 0; i < EquipmentSlots.Length; i++)
            {
                if (EquipmentSlots[i] != stack.Item.Slot) continue;
                if (target < 0) target = i;
                if (Equipment[i] == null) { target = i; break; }
            }
            if (target < 0) return false;
            var previous = Equipment[target];
            from.RemoveAt(index);
            Equipment.Set(target, stack);
            if (previous != null) from.Set(index, previous);
            EquipmentChanged?.Invoke();
            return true;
        }

        /// <summary>Moves worn gear back to the bag (or the stash if the bag is full).</summary>
        public bool Unequip(int equipIndex)
        {
            if (Equipment[equipIndex] == null) return false;
            bool ok = Equipment.TransferTo(equipIndex, RunBag) || Equipment.TransferTo(equipIndex, Stash);
            if (ok) EquipmentChanged?.Invoke();
            return ok;
        }

        /// <summary>Total stats from worn gear, prefixes and completed armour sets.</summary>
        public StatBlock GearStats(out ArmorSet activeSet)
        {
            var total = new StatBlock();
            var seenAccessories = new System.Collections.Generic.HashSet<string>();
            for (int i = 0; i < Equipment.Size; i++)
            {
                var s = Equipment[i];
                if (s == null) continue;
                if (s.Item.Slot == EquipSlot.Accessory && !seenAccessories.Add(s.Item.Id)) continue;  // duplicates don't stack
                total.Add(s.TotalStats);
            }
            activeSet = null;
            var h = Equipment[1]; var c = Equipment[2]; var b = Equipment[3];
            if (h != null && c != null && b != null && !string.IsNullOrEmpty(h.Item.SetId) &&
                h.Item.SetId == c.Item.SetId && c.Item.SetId == b.Item.SetId)
            {
                activeSet = ArmorSet.Get(h.Item.SetId);
                if (activeSet != null) total.Add(activeSet.Bonus);
            }
            return total;
        }

        public void NotifyEquipmentChanged() => EquipmentChanged?.Invoke();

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

        public bool CanAfford(Recipe recipe)
        {
            if (recipe == null || Coins < recipe.Coins) return false;
            foreach (var m in recipe.Materials)
                if (Owned(m.Item) < m.Count) return false;
            return true;
        }

        /// <summary>Where crafted gear goes: the Stash, or the Run Bag if the Stash is full.</summary>
        public bool HasRoomForGear => Stash.UsedSlots < Stash.Size || RunBag.UsedSlots < RunBag.Size;

        /// <summary>Takes the coins and materials for a recipe. The item itself is given once forging finishes.</summary>
        public bool PayFor(Recipe recipe)
        {
            if (!CanAfford(recipe) || !HasRoomForGear) return false;
            foreach (var m in recipe.Materials) TakeItems(m.Item, m.Count);
            TrySpend(recipe.Coins);
            return true;
        }

        /// <summary>Gives a crafted item (Stash first, then the Run Bag).</summary>
        public void GiveCrafted(ItemStack stack)
        {
            if (Stash.AddStack(stack) == 0) return;
            if (RunBag.AddStack(stack) == 0) return;
            Pouch.AddStack(stack);
        }

        /// <summary>Raised when crafting or migration changes things the player should re-evaluate.</summary>
        public event Action UpgradesChanged;
        public void NotifyUpgradesChanged() => UpgradesChanged?.Invoke();

        public bool TrySpend(int amount)
        {
            if (amount < 0 || Coins < amount) return false;
            Coins -= amount;
            CoinsChanged?.Invoke();
            return true;
        }
    }
}
