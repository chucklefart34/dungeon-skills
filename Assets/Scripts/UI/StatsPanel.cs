using System.Collections.Generic;
using System.Text;
using DungeonSkills.Dungeon;
using DungeonSkills.Input;
using DungeonSkills.Items;
using DungeonSkills.Player;
using DungeonSkills.Progression;
using UnityEngine;
using UnityEngine.UI;

namespace DungeonSkills.UI
{
    /// <summary>
    /// Full character sheet (C / STATS button): every stat with an icon and where it comes from
    /// (base, gear, prefixes, set, skills, animal), derived numbers (DPS, damage reduction,
    /// effective health, swing times, loot range), skills, animal, worn gear and run modifiers.
    /// </summary>
    public class StatsPanel : MonoBehaviour
    {
        public static StatsPanel Instance { get; private set; }
        public bool IsOpen => _root != null && _root.activeSelf;

        class Row
        {
            public StatType Stat;
            public Text Value, Breakdown;
        }

        GameObject _root;
        readonly List<Row> _rows = new List<Row>();
        Text _right;
        RectTransform _rightContent;
        int _openedFrame;
        float _refresh;

        public static StatsPanel Create(Transform canvas)
        {
            var root = UiFactory.Stretch("StatsPanel", canvas);
            var panel = root.gameObject.AddComponent<StatsPanel>();
            panel.Build(root);
            return panel;
        }

        void Awake() => Instance = this;
        void OnDestroy() { if (Instance == this) Instance = null; }

        void Build(RectTransform root)
        {
            _root = root.gameObject;
            UiFactory.MakeImage(root, "Dim", new Color(0f, 0f, 0f, 0.55f), null, true);
            var safe = UiFactory.Stretch("Safe", root);
            safe.gameObject.AddComponent<SafeArea>();
            var w = UiFactory.Window(safe, "StatsWindow", new Vector2(1720f, 960f), "CHARACTER STATS", ItemIcons.Ui(UiIcon.Stats),
                new Color(0.2f, 0.27f, 0.36f, 1f), Close, out _);

            var left = UiFactory.Card(w, "StatList", new Vector2(26f, -100f), new Vector2(860f, 836f));
            float y = -14f;
            foreach (var t in StatBlock.Order)
            {
                var rowRt = UiFactory.Card(left, "StatRow", new Vector2(12f, y), new Vector2(836f, 68f), new Color(0.12f, 0.11f, 0.16f, 1f));
                UiFactory.Icon(rowRt, ItemIcons.Ui(ItemIcons.ForStat(t)), new Vector2(0f, 0.5f), new Vector2(38f, 0f), 46f);
                UiFactory.TextAt(rowRt, $"<color=#{StatBlock.Hex(t)}>{StatBlock.Name(t)}</color>", new Vector2(74f, -6f), new Vector2(300f, 34f), 26, Color.white);
                var row = new Row { Stat = t };
                row.Value = UiFactory.TextAt(rowRt, "", new Vector2(560f, -8f), new Vector2(262f, 50f), 34, Color.white, TextAnchor.UpperRight);
                row.Breakdown = UiFactory.Fit(UiFactory.TextAt(rowRt, "", new Vector2(74f, -36f), new Vector2(750f, 30f), 18, Theme.Muted), 11);
                _rows.Add(row);
                y -= 74f;
            }

            // Right column: everything else, scrollable.
            var right = UiFactory.Card(w, "Details", new Vector2(906f, -100f), new Vector2(788f, 836f));
            var view = UiFactory.Stretch("Viewport", right);
            view.offsetMin = new Vector2(20f, 14f);
            view.offsetMax = new Vector2(-20f, -14f);
            view.gameObject.AddComponent<RectMask2D>();
            var hit = view.gameObject.AddComponent<Image>();
            hit.color = new Color(0f, 0f, 0f, 0f);
            _rightContent = UiFactory.MakeRect("Content", view, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 100f));
            _right = UiFactory.Label(_rightContent, "DetailsText", "", 23, TextAnchor.UpperLeft, Color.white);
            _right.supportRichText = true;
            var vlg = _rightContent.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.childControlHeight = true;
            vlg.childControlWidth = true;
            vlg.childForceExpandHeight = false;
            var fitter = _rightContent.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = right.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = view;
            scroll.content = _rightContent;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 40f;

            _root.SetActive(false);
        }

        public void Toggle()
        {
            if (IsOpen) Close();
            else Open();
        }

        public void Open()
        {
            if (PlayerProfile.Current == null) return;
            _openedFrame = Time.frameCount;
            _root.SetActive(true);
            _root.transform.SetAsLastSibling();
            GameInput.UIBlocking = true;
            Refresh();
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
            if (GameInput.CancelPressed || GameInput.ToggleStatsPressed) { Close(); return; }
            _refresh -= Time.unscaledDeltaTime;
            if (_refresh <= 0f) { _refresh = 0.5f; Refresh(); }
        }

        // ------------------------------------------------------------ Numbers

        static string F(float v) => v.ToString("0.#");
        static string Signed(float v, string suffix = "") => (v >= 0 ? "+" : "") + F(v) + suffix;
        static string Mult(float v) => "x" + v.ToString("0.00");

        void Refresh()
        {
            var p = PlayerProfile.Current;
            var pc = PlayerController.Instance;
            if (p == null || pc == null) return;
            var st = pc.Stats;
            var animal = pc.Animal;
            int combat = p.SkillLevel(SkillType.Combat), mining = p.SkillLevel(SkillType.Mining);
            int treasure = p.SkillLevel(SkillType.Treasure), dung = p.SkillLevel(SkillType.Dungeoneering);

            // Split gear stats into base (with stars), prefixes and set bonus.
            var gearBase = new StatBlock();
            var prefixes = new StatBlock();
            var seen = new HashSet<string>();
            for (int i = 0; i < p.Equipment.Size; i++)
            {
                var s = p.Equipment[i];
                if (s == null) continue;
                if (s.Item.Slot == EquipSlot.Accessory && !seen.Add(s.Item.Id)) continue;
                gearBase.Add(s.StarStats);
                var pre = s.PrefixData;
                if (pre != null) prefixes.Add(pre.ScaledFor(s.Item.Rarity));
            }
            var set = pc.ActiveSet;
            var setStats = set != null ? set.Bonus : new StatBlock();
            var gear = pc.GearStats;
            var bonus = p.BonusStats();

            string Parts(StatType t, string suffix = "")
            {
                var sb = new StringBuilder();
                float b = gearBase.Get(t), x = prefixes.Get(t), z = setStats.Get(t);
                if (b != 0f) sb.Append($"Gear {Signed(b, suffix)}   ");
                if (x != 0f) sb.Append($"Prefixes {Signed(x, suffix)}   ");
                if (z != 0f) sb.Append($"Set {Signed(z, suffix)}   ");
                float q = bonus.Get(t);
                if (q != 0f) sb.Append($"Collections/Bestiary/Pet {Signed(q, suffix)}   ");
                return sb.ToString();
            }

            bool hasWeapon = p.EquippedWeapon != null;
            float strMult = 1f + gear.Strength / 100f;
            foreach (var row in _rows)
            {
                switch (row.Stat)
                {
                    case StatType.Damage:
                        row.Value.text = $"{st.Damage:0}";
                        row.Breakdown.text = (hasWeapon ? $"Weapon {F(gear.Damage)}" : $"Fists {F(PlayerController.BaseFistDamage)}{(gear.Damage != 0 ? $" + gear {F(gear.Damage)}" : "")}") +
                                             $"  x Strength {Mult(strMult)}  x Combat {Mult(SkillInfo.CombatDamageMult(combat))}  x {animal.Name} {Mult(animal.Damage)}";
                        break;
                    case StatType.Strength:
                        row.Value.text = F(gear.Strength);
                        row.Breakdown.text = Parts(StatType.Strength) + $"(each point = +1% damage, now {Mult(strMult)})";
                        break;
                    case StatType.CritChance:
                        row.Value.text = $"{st.CritChance * 100f:0.#}%";
                        row.Breakdown.text = $"Base {F(PlayerController.BaseCritChance)}%   " + Parts(StatType.CritChance, "%") + $"Combat {Signed(SkillInfo.CombatCritBonus(combat) * 100f, "%")}";
                        break;
                    case StatType.CritDamage:
                        row.Value.text = $"+{(st.CritMultiplier - 1f) * 100f:0}%";
                        row.Breakdown.text = $"Base {F(PlayerController.BaseCritDamage)}%   " + Parts(StatType.CritDamage, "%") + $"(crits hit for {st.Damage * st.CritMultiplier:0})";
                        break;
                    case StatType.AttackSpeed:
                        row.Value.text = $"{Signed((st.AttackSpeed - 1f) * 100f, "%")}";
                        row.Breakdown.text = Parts(StatType.AttackSpeed, "%") + $"{animal.Name} {Mult(animal.AttackSpeed)}   ({1f / (PlayerCombat.AttackDuration / Mathf.Max(0.5f, st.AttackSpeed)):0.0} swings/s)";
                        break;
                    case StatType.Health:
                        row.Value.text = $"{pc.Health.Max:0}";
                        row.Breakdown.text = $"Base {F(PlayerController.BaseHealth)}   " + Parts(StatType.Health) + $"x {animal.Name} {Mult(animal.MaxHealth)}   Regen {st.OutOfCombatRegen:0}/s out of combat";
                        break;
                    case StatType.Defense:
                        row.Value.text = F(gear.Defense);
                        row.Breakdown.text = Parts(StatType.Defense) + $"(blocks {(1f - 100f / (100f + Mathf.Max(0f, gear.Defense))) * 100f:0}% of damage)";
                        break;
                    case StatType.Speed:
                        row.Value.text = $"{st.MoveSpeed:0.0} m/s";
                        row.Breakdown.text = $"Base {PlayerController.BaseMoveSpeed} m/s   " + Parts(StatType.Speed, "%") + $"x {animal.Name} {Mult(animal.MoveSpeed)}";
                        break;
                    case StatType.MagicFind:
                        row.Value.text = F(gear.MagicFind);
                        row.Breakdown.text = Parts(StatType.MagicFind) + $"Treasure {Mult(SkillInfo.TreasureMagicFind(treasure))}   {animal.Name} {Mult(animal.RareFind)} (rare drops)";
                        break;
                    case StatType.MiningSpeed:
                        row.Value.text = $"{Signed(gear.MiningSpeed, "%")}";
                        row.Breakdown.text = Parts(StatType.MiningSpeed, "%") + $"Mining {Mult(1f / SkillInfo.MiningSpeedMult(mining))}   {animal.Name} {Mult(animal.MiningSpeed)}   ({pc.Mining.SwingTime:0.00}s per swing)";
                        break;
                    default:
                        float skillFortune = SkillInfo.MiningFortune(mining) * 100f;
                        row.Value.text = F(gear.MiningFortune + skillFortune);
                        row.Breakdown.text = Parts(StatType.MiningFortune) + $"Mining skill {Signed(skillFortune)}   (each 100 = one extra ore per node)";
                        break;
                }
            }

            _right.text = Details(p, pc, combat, mining, treasure, dung);
        }

        static string Header(string text) => $"<size=26><color=#ffd36b><b>{text}</b></color></size>\n";

        static string Details(PlayerProfile p, PlayerController pc, int combat, int mining, int treasure, int dung)
        {
            var st = pc.Stats;
            var a = pc.Animal;
            var sb = new StringBuilder();

            // Combat numbers.
            float swing = PlayerCombat.AttackDuration / Mathf.Max(0.5f, st.AttackSpeed);
            float avgHit = st.Damage * (1f + st.CritChance * (st.CritMultiplier - 1f));
            // A full 3-hit combo: 1 + 1 + 1.6 damage over two swings and a finisher.
            float comboTime = swing * 2f + PlayerCombat.FinisherDuration / Mathf.Max(0.5f, st.AttackSpeed);
            float dps = avgHit * 3.6f / comboTime;
            float reduction = 1f - pc.Health.DamageTakenMult;
            sb.Append(Header("COMBAT"));
            sb.Append($"Average hit (with crits): <b>{avgHit:0}</b>\n");
            sb.Append($"Crit hit: <b>{st.Damage * st.CritMultiplier:0}</b>    Combo finisher: <b>{st.Damage * 1.6f:0}</b>\n");
            sb.Append($"Estimated DPS: <b><color=#ff6b5e>{dps:0}</color></b>  <color=#8a8698>(full combo, single target)</color>\n");
            sb.Append($"Attack: <b>{(st.Ranged ? "Ranged eggs" : "Melee sword")}</b>    Swing time {swing:0.00}s\n");
            if (st.Special == WeaponSpecial.Shockwave) sb.Append("<color=#ffd36b>Weapon ability: Crystal Shockwave on every finisher</color>\n");
            sb.Append($"Damage taken: <b>{pc.Health.DamageTakenMult * 100f:0}%</b>  (reduced {reduction * 100f:0}%)\n");
            sb.Append($"Effective health: <b><color=#ff8fa3>{pc.Health.Max / Mathf.Max(0.05f, pc.Health.DamageTakenMult):0}</color></b>\n");
            sb.Append($"Dodge cooldown: {0.7f * a.DodgeCooldown:0.00}s    Ability cooldown: {a.AbilityCooldown:0}s\n\n");

            sb.Append(Header("LOOT & MINING"));
            sb.Append($"Loot pickup range: <b>{2.6f * a.LootMagnet:0.0} m</b>\n");
            sb.Append($"Rare drop chance: <b>{Mult((1f + st.MagicFind / 100f) * SkillInfo.TreasureMagicFind(treasure) * a.RareFind)}</b>  <color=#8a8698>(Magic Find x Treasure x animal)</color>\n");
            sb.Append($"Coins found in dungeons: <b>{Mult(SkillInfo.TreasureCoinMult(treasure) * a.CoinFind)}</b>\n");
            sb.Append($"Extraction coin bonus: <b>{Mult(SkillInfo.DungeoneeringExtractBonus(dung))}</b>\n");
            sb.Append($"Mining swing: <b>{pc.Mining.SwingTime:0.00}s</b>{(p.EquippedTool == null ? "  <color=#ff8f80>(no pickaxe: 60% slower!)</color>" : "")}\n");
            sb.Append($"Extra ore chance: <b>{SkillInfo.MiningFortune(mining) * 100f + st.MiningFortune:0}%</b>\n");
            sb.Append($"Dropped gear stars: <color=#8a8698>1★ 40%  2★ 30%  3★ 18%  4★ 9%  5★ 3%</color>\n\n");

            sb.Append(Header("ANIMAL"));
            sb.Append($"<b>{a.Name}</b>  <color=#8a8698>{a.Playstyle}</color>\n");
            sb.Append($"Ability: <b>{a.AbilityName}</b>  {a.AbilityDescription}\n");
            sb.Append($"Favoured skill: {SkillInfo.Name(a.FavoredSkill)} (+25% XP)\n");
            sb.Append($"<color=#8a8698>Speed {Mult(a.MoveSpeed)}  Damage {Mult(a.Damage)}  Health {Mult(a.MaxHealth)}  Damage taken {Mult(a.DamageTaken)}  " +
                      $"Attack speed {Mult(a.AttackSpeed)}  Mining {Mult(a.MiningSpeed)}  Loot range {Mult(a.LootMagnet)}  Rare {Mult(a.RareFind)}  Coins {Mult(a.CoinFind)}</color>\n\n");

            sb.Append(Header("SKILLS"));
            foreach (var s in SkillInfo.All)
            {
                int xp = p.SkillXp[(int)s];
                int lvl = SkillInfo.LevelFromXp(xp, out int into, out int need);
                string hex = ColorUtility.ToHtmlStringRGB(SkillInfo.UiColor(s));
                sb.Append($"<color=#{hex}><b>{SkillInfo.Name(s)} {lvl}</b></color>  <color=#8a8698>{into}/{need} XP</color>\n");
                sb.Append($"   {SkillInfo.Perks(s, lvl)}\n");
            }
            sb.Append('\n');

            sb.Append(Header("COLLECTIONS, BESTIARY & PET"));
            var coll = Collections.TotalStats(p);
            var best = Bestiary.TotalStats(p);
            sb.Append("Collections: ").Append(coll.IsEmpty ? "<color=#8a8698>none yet</color>" : StatBlock.Lines(coll, null, "").Replace("\n", "   ")).Append('\n');
            sb.Append("Bestiary: ").Append(best.IsEmpty ? "<color=#8a8698>none yet</color>" : StatBlock.Lines(best, null, "").Replace("\n", "   ")).Append('\n');
            var pet = p.ActivePet;
            sb.Append(pet != null && pet.Def != null
                ? $"Pet: <b>{pet.Def.Name}</b> Lv {pet.Level}   {StatBlock.Lines(Pets.Stats(pet.Def, pet.Level), null, "").Replace("\n", "   ")}\n\n"
                : "Pet: <color=#8a8698>none equipped (P)</color>\n\n");

            sb.Append(Header("EQUIPPED"));
            for (int i = 0; i < p.Equipment.Size; i++)
            {
                var s = p.Equipment[i];
                string slot = PlayerProfile.EquipmentSlotNames[i];
                sb.Append(s == null
                    ? $"<color=#8a8698>{slot}: empty</color>\n"
                    : $"<color=#8a8698>{slot}:</color> <color=#{RarityInfo.Hex(s.Item.Rarity)}>{s.Name}</color> {StarRating.Text(s.Stars)}\n");
            }
            var set = pc.ActiveSet;
            sb.Append(set != null ? $"<color=#ffd36b>Set bonus: {set.Name}  ({set.BonusText})</color>\n\n" : "<color=#8a8698>No full armour set (wear a matching helmet, chestplate and boots).</color>\n\n");

            sb.Append(Header("CURRENT AREA"));
            var run = DungeonRun.Current;
            if (run == null) sb.Append("Hub (safe). Training Grounds enemies give XP and 1 coin each, but no items.\n");
            else
            {
                var d = run.Config.DifficultyData;
                var f = run.Config.FocusData;
                var mods = LootModifiers.Current;
                sb.Append($"<b>{d.Name}</b> run, focus: <b>{f.Name}</b>\n");
                sb.Append($"Enemy health {Mult(d.HealthMult)}   Enemy damage {Mult(d.DamageMult)}\n");
                sb.Append($"Loot chance {Mult(mods.ChanceMult)}   Rare chance {Mult(mods.RareChanceMult)}   Coins {Mult(mods.CoinMult)}   XP {Mult(d.XpMult)}\n");
                sb.Append($"Rooms cleared: {run.RoomsCleared}    Run coins: {p.RunCoins}\n");
                var heat = run.Config.Heat;
                if (heat != null && heat.Level > 0) sb.Append($"\n<color=#ff8a5c><b>HEAT {heat.Level}</b></color>\n{heat.CurseList()}\n");
            }
            return sb.ToString();
        }
    }
}
