using DungeonSkills.Items;
using UnityEngine;

namespace DungeonSkills.Core
{
    /// <summary>Saves shortly after anything in the profile changes, and when the app is paused or closed.</summary>
    public class Autosaver : MonoBehaviour
    {
        PlayerProfile _profile;
        bool _dirty;
        float _dirtySince;

        public static Autosaver Instance { get; private set; }

        public void Init(PlayerProfile profile)
        {
            Instance = this;
            _profile = profile;
            profile.Stash.Changed += MarkDirty;
            profile.RunBag.Changed += MarkDirty;
            profile.Pouch.Changed += MarkDirty;
            profile.Equipment.Changed += MarkDirty;
            profile.CoinsChanged += MarkDirty;
            profile.UpgradesChanged += MarkDirty;
            profile.EquipmentChanged += MarkDirty;
            profile.ProgressChanged += MarkDirty;
            Progression.SkillRewards.XpGained += (skill, xp, levels) => MarkDirty();
        }

        public void MarkDirty()
        {
            if (!_dirty) _dirtySince = Time.unscaledTime;
            _dirty = true;
        }

        public void SaveNow()
        {
            _dirty = false;
            SaveSystem.Save(_profile);
        }

        void Update()
        {
            if (_dirty && Time.unscaledTime - _dirtySince > 1f) SaveNow();
        }

        void OnApplicationPause(bool paused)
        {
            if (paused) SaveNow();
        }

        void OnApplicationQuit() => SaveNow();
    }
}
