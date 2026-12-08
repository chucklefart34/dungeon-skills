using System.Collections.Generic;
using DungeonSkills.Core;
using DungeonSkills.Input;
using DungeonSkills.Items;
using DungeonSkills.Player;
using DungeonSkills.Progression;
using UnityEngine;
using UnityEngine.UI;

namespace DungeonSkills.UI
{
    /// <summary>Pets menu (P): hatch eggs, pick the active pet, see levels and bonuses.</summary>
    public class PetsPanel : MonoBehaviour
    {
        public static PetsPanel Instance { get; private set; }
        public bool IsOpen => _root != null && _root.activeSelf;

        GameObject _root;
        RectTransform _petList, _eggList;
        Text _detailTitle, _detailBody, _equipLabel;
        Image _detailIcon;
        UnityEngine.UI.Button _equipButton;
        readonly List<GameObject> _rows = new List<GameObject>();
        readonly List<(Image bg, string id)> _petRows = new List<(Image, string)>();
        string _selected;
        int _openedFrame;

        static readonly Color RowColor = new Color(0.12f, 0.11f, 0.16f, 1f);
        static readonly Color RowSelected = new Color(0.22f, 0.32f, 0.24f, 1f);

        public static PetsPanel Create(Transform canvas)
        {
            var root = UiFactory.Stretch("PetsPanel", canvas);
            var p = root.gameObject.AddComponent<PetsPanel>();
            p.Build(root);
            return p;
        }

        void Awake() => Instance = this;
        void OnDestroy() { if (Instance == this) Instance = null; }

        void Build(RectTransform root)
        {
            _root = root.gameObject;
            UiFactory.MakeImage(root, "Dim", new Color(0f, 0f, 0f, 0.55f), null, true);
            var safe = UiFactory.Stretch("Safe", root);
            safe.gameObject.AddComponent<SafeArea>();
            var w = UiFactory.Window(safe, "PetsWindow", new Vector2(1700f, 960f), "PETS", ItemIcons.Ui(UiIcon.Pet), new Color(0.22f, 0.36f, 0.26f, 1f), Close, out _);

            UiFactory.TextAt(w, "YOUR PETS", new Vector2(30f, -96f), new Vector2(600f, 30f), 22, Theme.Muted);
            var petCard = UiFactory.Card(w, "Pets", new Vector2(26f, -130f), new Vector2(620f, 806f));
            _petList = UiFactory.ScrollList(petCard, new Vector2(10f, 10f));

            UiFactory.TextAt(w, "EGGS (Stash + bag)", new Vector2(670f, -96f), new Vector2(400f, 30f), 22, Theme.Muted);
            var eggCard = UiFactory.Card(w, "Eggs", new Vector2(666f, -130f), new Vector2(420f, 806f));
            _eggList = UiFactory.ScrollList(eggCard, new Vector2(10f, 10f));

            var detail = UiFactory.Card(w, "Detail", new Vector2(1106f, -100f), new Vector2(568f, 836f));
            _detailIcon = UiFactory.Icon(detail, null, new Vector2(0f, 1f), new Vector2(80f, -80f), 120f);
            _detailTitle = UiFactory.TextAt(detail, "", new Vector2(156f, -30f), new Vector2(400f, 110f), 30, Color.white);
            _detailBody = UiFactory.Fit(UiFactory.TextAt(detail, "", new Vector2(26f, -160f), new Vector2(516f, 520f), 22, Color.white), 14);
            _equipButton = UiFactory.Button(detail, "Equip", new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(440f, 86f), Theme.Good, OnEquip, out _equipLabel,
                ItemIcons.Ui(UiIcon.Pet), 30);

            _root.SetActive(false);
        }

        public void Toggle() { if (IsOpen) Close(); else Open(); }

        public void Open()
        {
            if (PlayerProfile.Current == null) return;
            _openedFrame = Time.frameCount;
            _root.SetActive(true);
            _root.transform.SetAsLastSibling();
            GameInput.UIBlocking = true;
            Rebuild();
        }

        public void Close()
        {
            _root.SetActive(false);
            GameInput.UIBlocking = false;
            GameInput.UIClosedFrame = Time.frameCount;
        }

        void Update()
        {
            if (!IsOpen || Time.frameCount == _openedFrame) return;
            if (GameInput.CancelPressed || GameInput.TogglePetsPressed) Close();
        }

        void Rebuild()
        {
            foreach (var r in _rows) Destroy(r);
            _rows.Clear();
            _petRows.Clear();
            var p = PlayerProfile.Current;

            foreach (var pet in p.PetList)
            {
                var def = pet.Def;
                if (def == null) continue;
                string id = pet.Id;
                var (rt, bg) = UiFactory.ListRow(_petList, 100f, RowColor, () => Select(id));
                _rows.Add(rt.gameObject);
                _petRows.Add((bg, id));
                var icon = UiFactory.Icon(rt, ItemIcons.Get(ItemDatabase.Get(def.EggId)), new Vector2(0f, 0.5f), new Vector2(50f, 0f), 64f);
                int lvl = Pets.Level(def, pet.Xp, out int into, out int need);
                string active = p.ActivePetId == id ? "  <color=#9be38a><b>ACTIVE</b></color>" : "";
                UiFactory.TextAt(rt, $"<color=#{RarityInfo.Hex(def.Rarity)}>{def.Name}</color>  <size=22>Lv {lvl}</size>{active}", new Vector2(100f, -10f), new Vector2(480f, 36f), 27, Color.white);
                UiFactory.TextAt(rt, lvl >= Pets.MaxLevel ? "MAX LEVEL" : $"{into:N0} / {need:N0} XP", new Vector2(100f, -48f), new Vector2(480f, 26f), 19, Theme.Muted);
                var fill = UiFactory.ProgressBar(rt, new Vector2(100f, -78f), new Vector2(480f, 10f), new Color(0.5f, 0.85f, 0.45f));
                fill.anchorMax = new Vector2(lvl >= Pets.MaxLevel ? 1f : into / (float)Mathf.Max(1, need), 1f);
            }
            if (p.PetList.Count == 0)
            {
                var (rt, _) = UiFactory.ListRow(_petList, 160f, RowColor, null);
                _rows.Add(rt.gameObject);
                UiFactory.TextAt(rt, "No pets yet!\nPet eggs are rare drops from enemies, ores, chests, Heat runs and the Arcade. Hatch them here.",
                    new Vector2(20f, -16f), new Vector2(560f, 130f), 22, Theme.Muted);
            }

            // Eggs owned.
            var eggs = new Dictionary<ItemDefinition, int>();
            foreach (var inv in new[] { p.Stash, p.RunBag, p.Pouch })
                foreach (var s in inv.Stacks)
                    if (s.Item.Category == ItemCategory.PetEgg)
                        eggs[s.Item] = (eggs.TryGetValue(s.Item, out var n) ? n : 0) + s.Count;
            foreach (var kv in eggs)
            {
                var egg = kv.Key;
                var def = Pets.ForEgg(egg.Id);
                if (def == null) continue;
                var (rt, _) = UiFactory.ListRow(_eggList, 120f, RowColor, null);
                _rows.Add(rt.gameObject);
                UiFactory.Icon(rt, ItemIcons.Get(egg), new Vector2(0f, 0.5f), new Vector2(50f, 0f), 64f);
                bool dupe = p.FindPet(def.Id) != null;
                UiFactory.TextAt(rt, $"<color=#{RarityInfo.Hex(egg.Rarity)}>{egg.DisplayName}</color> x{kv.Value}\n<size=18><color=#a8a0b8>{(dupe ? "Duplicate: feeds your " + def.Name : "Hatches " + def.Name)}</color></size>",
                    new Vector2(96f, -10f), new Vector2(300f, 64f), 22, Color.white);
                UiFactory.Button(rt, "Hatch", new Vector2(1f, 0f), new Vector2(-12f, 10f), new Vector2(160f, 46f), new Color(0.35f, 0.6f, 0.35f), () => Hatch(egg), out _, null, 22);
            }
            if (eggs.Count == 0)
            {
                var (rt, _) = UiFactory.ListRow(_eggList, 120f, RowColor, null);
                _rows.Add(rt.gameObject);
                UiFactory.TextAt(rt, "No eggs. Keep exploring!", new Vector2(20f, -16f), new Vector2(380f, 90f), 22, Theme.Muted);
            }

            string sel = _selected != null && p.FindPet(_selected) != null ? _selected : p.ActivePetId ?? (p.PetList.Count > 0 ? p.PetList[0].Id : null);
            Select(sel);
        }

        void Hatch(ItemDefinition egg)
        {
            var p = PlayerProfile.Current;
            var pet = p.HatchEgg(egg, out bool dupe);
            if (pet == null) { Sfx.Play(SfxId.Error); return; }
            Sfx.Play(SfxId.Egg, 1f, 0.7f, 0f);
            Sfx.Play(SfxId.RareDrop, 0.9f, 1f, 0f);
            if (PlayerController.Instance != null)
                Combat.Shard.Burst(PlayerController.Instance.transform.position + Vector3.up, pet.Def.Body, 18, 5f);
            Hud.Instance?.Toast(dupe ? $"<color=#9be38a>{pet.Def.Name} gained XP!</color>\n<size=24>Duplicate egg fed to your pet.</size>"
                                     : $"<color=#ffd36b><b>NEW PET!</b></color>\n<color=#{RarityInfo.Hex(pet.Def.Rarity)}>{pet.Def.Name}</color> hatched!", 3f);
            _selected = pet.Id;
            Rebuild();
        }

        void Select(string id)
        {
            _selected = id;
            foreach (var (bg, k) in _petRows) bg.color = k == id ? RowSelected : RowColor;
            var p = PlayerProfile.Current;
            var pet = id != null ? p.FindPet(id) : null;
            if (pet == null || pet.Def == null)
            {
                _detailIcon.enabled = false;
                _detailTitle.text = "";
                _detailBody.text = "<color=#8a8698>Your active pet follows you, gets half of all the skill XP you earn, and gives stats that grow with its level (max 50).</color>";
                _equipButton.gameObject.SetActive(false);
                return;
            }
            var def = pet.Def;
            int lvl = pet.Level;
            _detailIcon.enabled = true;
            _detailIcon.sprite = ItemIcons.Get(ItemDatabase.Get(def.EggId));
            _detailTitle.text = $"<color=#{RarityInfo.Hex(def.Rarity)}>{def.Name}</color>\n<size=22>{def.Rarity} pet   Level {lvl}/{Pets.MaxLevel}</size>";
            _detailBody.text = $"<color=#a8a0b8>{def.Perk}</color>\n\n<b>NOW</b>\n{StatBlock.Lines(Pets.Stats(def, lvl), null, "")}\n\n<b>AT LEVEL {Pets.MaxLevel}</b>\n<color=#a8a0b8>{StatBlock.Lines(def.Max, null, "")}</color>\n\n" +
                               "<size=19><color=#8a8698>The active pet earns 50% of all skill XP you gain.</color></size>";
            bool active = p.ActivePetId == id;
            _equipButton.gameObject.SetActive(true);
            _equipLabel.text = active ? "Unequip" : "Equip";
            _equipButton.GetComponent<Image>().color = active ? Theme.Danger : Theme.Good;
        }

        void OnEquip()
        {
            var p = PlayerProfile.Current;
            if (_selected == null) return;
            p.SetActivePet(p.ActivePetId == _selected ? null : _selected);
            Sfx.Play(SfxId.Equip);
            Rebuild();
        }
    }
}
