using System;
using System.Collections.Generic;
using System.IO;
using DungeonSkills.Items;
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
        public const int Version = 3;

        [Serializable]
        class SlotData
        {
            public int Slot;
            public string Id;
            public int Count;
            public string Prefix;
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
                    Tiers = (int[])p.UpgradeTiers.Clone(),
                    SkillXp = (int[])p.SkillXp.Clone(),
                    EquippedWeapon = "",
                    Animal = p.Animal
                };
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
                if (data.Tiers != null)
                    for (int i = 0; i < data.Tiers.Length && i < Upgrades.Tracks.Length; i++)
                        p.SetTier(Upgrades.Tracks[i], data.Tiers[i]);
                p.LoadSkillXp(data.SkillXp);
                p.Animal = data.Animal ?? "";
                // Saves from before the gear update stored a single equipped weapon id.
                if (!string.IsNullOrEmpty(data.EquippedWeapon) && p.Equipment[0] == null)
                {
                    var old = ItemDatabase.Get(data.EquippedWeapon);
                    if (old != null && old.IsWeapon) p.Equipment.Set(0, new ItemStack(old, 1, "sharp"));
                }
                interruptedRun = data.InRun;
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Save] Failed to load, starting fresh: " + e.Message);
                return false;
            }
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
                if (s != null && s.Item != null) list.Add(new SlotData { Slot = i, Id = s.Item.Id, Count = s.Count, Prefix = s.Prefix ?? "" });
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
                inv.Set(d.Slot, new ItemStack(item, Mathf.Min(d.Count, item.MaxStack), prefix));
            }
        }
    }
}
