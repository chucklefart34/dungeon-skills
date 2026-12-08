using System;
using System.Collections.Generic;
using System.IO;
using DungeonSkills.Items;
using DungeonSkills.Progression;
using UnityEngine;

namespace DungeonSkills.Core
{
    /// <summary>
    /// Saves the player's profile as JSON in the app's private data folder (works the same
    /// on Windows and iOS). Items are stored by id, so renaming or rebalancing items later
    /// doesn't break saves. Writes go to a temp file first so a crash can't corrupt the save.
    /// </summary>
    public static class SaveSystem
    {
        public const int Version = 5;

        [Serializable]
        class SlotData
        {
            public int Slot;
            public string Id;
            public int Count;
            public string Prefix;
            public int Stars;
        }

        [Serializable]
        class CountData
        {
            public string Id;
            public int Count;
        }

        [Serializable]
        class SaveData
        {
            public int Version;
            public int Coins;
            public int RunCoins;
            public bool InRun;
            public int[] Tiers;
            public int[] SkillXp;
            public string EquippedWeapon;
            public string Animal;
            public int BestHeat;
            public List<CountData> Collected = new List<CountData>();
            public List<CountData> Kills = new List<CountData>();
            public List<OwnedPet> Pets = new List<OwnedPet>();
            public string ActivePet;
            public DungeonSkills.Arcade.ArcadeState Arcade;
            public List<SlotData> Stash = new List<SlotData>();
            public List<SlotData> Bag = new List<SlotData>();
            public List<SlotData> Pouch = new List<SlotData>();
            public List<SlotData> Equipment = new List<SlotData>();
        }

        public static string FilePath => Path.Combine(Application.persistentDataPath, "save.json");

        public static void Save(PlayerProfile p)
        {
            if (p == null) return;
            try
            {
                var data = new SaveData
                {
                    Version = Version,
                    Coins = p.Coins,
                    RunCoins = p.RunCoins,
                    InRun = p.InRun,
                    Tiers = null,
                    SkillXp = (int[])p.SkillXp.Clone(),
                    EquippedWeapon = "",
                    Animal = p.Animal,
                    BestHeat = p.BestHeat,
                    Pets = new List<OwnedPet>(p.PetList),
                    ActivePet = p.ActivePetId ?? "",
                    Arcade = p.ArcadeData
                };
                foreach (var kv in p.Collected) data.Collected.Add(new CountData { Id = kv.Key, Count = kv.Value });
                foreach (var kv in p.Kills) data.Kills.Add(new CountData { Id = kv.Key, Count = kv.Value });
                Write(p.Stash, data.Stash);
                Write(p.RunBag, data.Bag);
                Write(p.Pouch, data.Pouch);
                Write(p.Equipment, data.Equipment);

                string json = JsonUtility.ToJson(data, true);
                string tmp = FilePath + ".tmp";
                File.WriteAllText(tmp, json);
                File.Copy(tmp, FilePath, true);
                File.Delete(tmp);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Save] Failed to save: " + e.Message);
            }
        }

        /// <summary>Loads into <paramref name="p"/>. Returns false if there was no save (new player).</summary>
        public static bool Load(PlayerProfile p, out bool interruptedRun)
        {
            interruptedRun = false;
            try
            {
                if (!File.Exists(FilePath)) return false;
                var data = JsonUtility.FromJson<SaveData>(File.ReadAllText(FilePath));
                if (data == null) return false;

                p.LoadCoins(data.Coins, data.RunCoins);
                Read(p.Stash, data.Stash);
                Read(p.RunBag, data.Bag);
                Read(p.Pouch, data.Pouch);
                Read(p.Equipment, data.Equipment);
                p.LoadSkillXp(data.SkillXp);
                p.Animal = data.Animal ?? "";
                p.BestHeat = data.BestHeat;
                if (data.Collected != null) foreach (var c in data.Collected) if (!string.IsNullOrEmpty(c.Id)) p.Collected[c.Id] = c.Count;
                if (data.Kills != null) foreach (var c in data.Kills) if (!string.IsNullOrEmpty(c.Id)) p.Kills[c.Id] = c.Count;
                if (data.Pets != null) foreach (var pet in data.Pets) if (pet != null && Pets.Get(pet.Id) != null) p.PetList.Add(pet);
                p.ActivePetId = string.IsNullOrEmpty(data.ActivePet) ? null : data.ActivePet;
                if (data.Arcade != null) p.ArcadeData = data.Arcade;
                // Saves from before the gear update stored a single equipped weapon id.
                if (!string.IsNullOrEmpty(data.EquippedWeapon) && p.Equipment[0] == null)
                {
                    var old = ItemDatabase.Get(data.EquippedWeapon);
                    if (old != null && old.IsWeapon) p.Equipment.Set(0, new ItemStack(old, 1, "sharp"));
                }
                if (data.Version < 4) MigrateUpgradeTiers(p, data.Tiers);
                if (data.Version < 5)
                    p.PendingNotice = (p.PendingNotice != null ? p.PendingNotice + "\n\n" : "") +
                        "Big update! The skill cap is now 50 and levels take longer, so your levels were recalculated from your XP (no XP was lost). " +
                        "New: the Frozen Depths (Dungeoneering 8), Collections & Bestiary (B), Pets (P) and the Arcade in the hub.";
                interruptedRun = data.InRun;
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Save] Failed to load, starting fresh: " + e.Message);
                return false;
            }
        }

        /// <summary>
        /// Before the crafting update, the Forge had upgrade tracks (sword / pickaxe / armour).
        /// Each tier you'd bought becomes the matching crafted item at 3 stars.
        /// </summary>
        static void MigrateUpgradeTiers(PlayerProfile p, int[] tiers)
        {
            int Tier(int i) => tiers != null && i < tiers.Length ? tiers[i] : 0;
            string[] swords = { null, "copper_sword", "iron_sword", "prismatic_blade", "voidsteel_sword" };
            string[] picks = { "old_pickaxe", "copper_pickaxe", "iron_pickaxe", "gilded_pickaxe", "voidsteel_pickaxe" };
            string[] armour = { null, "slime", "slime", "golem", "golem" };

            void Give(string id, int equipSlot)
            {
                var item = ItemDatabase.Get(id);
                if (item == null) return;
                var stack = new ItemStack(item, 1, Prefix.Roll(item, new System.Random(id.GetHashCode())), 3);
                if (equipSlot >= 0 && p.Equipment[equipSlot] == null) p.Equipment.Set(equipSlot, stack);
                else p.GiveCrafted(stack);
            }

            int sword = Mathf.Clamp(Tier(0), 0, 4);
            if (swords[sword] != null) Give(swords[sword], 0);
            Give(picks[Mathf.Clamp(Tier(1), 0, 4)], PlayerProfile.ToolSlot);
            string set = armour[Mathf.Clamp(Tier(2), 0, 4)];
            if (set != null)
            {
                Give(set + "_helmet", 1);
                Give(set + "_chest", 2);
                Give(set + "_boots", 3);
            }
            p.GiveStarterGear();
            p.PendingNotice = "The Forge is now a crafting station! Your old upgrades were turned into crafted gear (3 stars). " +
                              "Forge new gear and play the rhythm minigame for higher star ratings.";
        }

        public static void Delete()
        {
            if (File.Exists(FilePath)) File.Delete(FilePath);
        }

        static void Write(Inventory inv, List<SlotData> list)
        {
            for (int i = 0; i < inv.Size; i++)
            {
                var s = inv[i];
                if (s != null && s.Item != null) list.Add(new SlotData { Slot = i, Id = s.Item.Id, Count = s.Count, Prefix = s.Prefix ?? "", Stars = s.Stars });
            }
        }

        static void Read(Inventory inv, List<SlotData> list)
        {
            if (list == null) return;
            foreach (var d in list)
            {
                var item = ItemDatabase.Get(d.Id);
                if (item == null || d.Count <= 0) continue;   // item removed from the game: skip it
                string prefix = string.IsNullOrEmpty(d.Prefix) ? null : d.Prefix;
                if (item.IsGear && prefix == null) prefix = "plain";
                inv.Set(d.Slot, new ItemStack(item, Mathf.Min(d.Count, item.MaxStack), prefix, d.Stars));
            }
        }
    }
}
