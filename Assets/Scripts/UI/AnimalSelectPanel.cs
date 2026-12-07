using System;
using System.Collections.Generic;
using DungeonSkills.Input;
using DungeonSkills.Items;
using DungeonSkills.Player;
using DungeonSkills.Progression;
using UnityEngine;
using UnityEngine.UI;

namespace DungeonSkills.UI
{
    /// <summary>
    /// Choose your animal. Each card spells out the playstyle, the stat trade-offs and the
    /// ability, so the choice is about how you like to play.
    /// </summary>
    public class AnimalSelectPanel : MonoBehaviour
    {
        public static AnimalSelectPanel Instance { get; private set; }
        public bool IsOpen => _root != null && _root.activeSelf;

        GameObject _root;
        Text _title;
        readonly List<(AnimalDefinition animal, Image bg, Text button)> _cards = new List<(AnimalDefinition, Image, Text)>();
        Action<AnimalDefinition> _onChosen;
        bool _canCancel;
        int _openedFrame;

        static readonly Color[] CardColors =
        {
            new Color(0.32f, 0.22f, 0.18f), new Color(0.2f, 0.3f, 0.18f), new Color(0.2f, 0.26f, 0.34f), new Color(0.34f, 0.3f, 0.2f)
        };

        public static AnimalSelectPanel Create(Transform canvas)
        {
            var root = UiFactory.Stretch("AnimalSelectPanel", canvas);
            var p = root.gameObject.AddComponent<AnimalSelectPanel>();
            p.Build(root);
            return p;
        }

        void Awake() => Instance = this;
        void OnDestroy() { if (Instance == this) Instance = null; }

        void Build(RectTransform root)
        {
            _root = root.gameObject;
            UiFactory.MakeImage(root, "Dim", new Color(0.02f, 0.02f, 0.04f, 0.8f), null, true);
            var safe = UiFactory.Stretch("Safe", root);
            safe.gameObject.AddComponent<SafeArea>();

            var titleRt = UiFactory.MakeRect("Title", safe, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(1600f, 120f));
            _title = UiFactory.Label(titleRt, "Title", "", 46, TextAnchor.UpperCenter, Color.white);
            _title.supportRichText = true;

            var all = AnimalLibrary.All;
            float width = 420f, gap = 24f;
            float total = all.Length * width + (all.Length - 1) * gap;
            for (int i = 0; i < all.Length; i++)
            {
                var animal = all[i];
                var card = UiFactory.MakeRect(animal.Name, safe, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(-total * 0.5f + i * (width + gap), -40f), new Vector2(width, 800f));
                var bg = UiFactory.MakeImage(card, animal.Name, CardColors[i % CardColors.Length], null, true);

                var textRt = UiFactory.Stretch("Text", card);
                textRt.offsetMin = new Vector2(22f, 120f);
                textRt.offsetMax = new Vector2(-22f, -22f);
                var text = UiFactory.Label(textRt, "Text", CardText(animal), 23, TextAnchor.UpperLeft, Color.white);
                text.supportRichText = true;

                var btn = UiFactory.MakeRect("Choose", card, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 24f), new Vector2(width - 44f, 80f));
                var btnImg = UiFactory.MakeImage(btn, "Choose", new Color(0.3f, 0.55f, 0.35f), null, true);
                var b = btn.gameObject.AddComponent<Button>();
                b.targetGraphic = btnImg;
                var a = animal;
                b.onClick.AddListener(() => Choose(a));
                var label = UiFactory.Label(btn, "Label", $"Play as {animal.Name}", 30, TextAnchor.MiddleCenter, Color.white);
                _cards.Add((animal, bg, label));
            }
            _root.SetActive(false);
        }

        static string Stat(string name, float mult)
        {
            if (Mathf.Approximately(mult, 1f)) return null;
            int pct = Mathf.RoundToInt((mult - 1f) * 100f);
            bool good = name == "Damage taken" ? pct < 0 : pct > 0;
            if (name == "Dodge cooldown") good = pct < 0;
            string col = good ? "9be89b" : "ff8f80";
            return $"<color=#{col}>{name} {(pct > 0 ? "+" : "")}{pct}%</color>";
        }

        static string CardText(AnimalDefinition a)
        {
            var lines = new List<string>
            {
                Stat("Move speed", a.MoveSpeed), Stat("Damage", a.Damage), Stat("Max health", a.MaxHealth),
                Stat("Damage taken", a.DamageTaken), Stat("Attack speed", a.AttackSpeed), Stat("Dodge cooldown", a.DodgeCooldown),
                Stat("Mining speed", a.MiningSpeed), Stat("Loot pickup range", a.LootMagnet), Stat("Rare drops", a.RareFind), Stat("Coins", a.CoinFind)
            };
            lines.RemoveAll(l => l == null);
            if (a.RangedAttack) lines.Add("<color=#ffd36b>Ranged: throws eggs instead of a sword</color>");
            return $"<size=44><b>{a.Name}</b></size>\n<color=#ffd36b>{a.Playstyle}</color>\n\n{a.Description}\n\n" +
                   string.Join("\n", lines) +
                   $"\n<color=#b9a8ff>+25% {SkillInfo.Name(a.FavoredSkill)} XP</color>\n\n" +
                   $"<b>Ability: {a.AbilityName}</b>  <color=#c8c8d8>({a.AbilityCooldown:0}s)</color>\n{a.AbilityDescription}";
        }

        /// <param name="firstTime">First launch: no cancelling, the player must pick.</param>
        public void Open(bool firstTime, Action<AnimalDefinition> onChosen)
        {
            _onChosen = onChosen;
            _canCancel = !firstTime;
            _title.text = firstTime
                ? "CHOOSE YOUR ANIMAL\n<size=26>Pick the one that fits how you like to play. You can switch at the Animal Den in the hub.</size>"
                : "ANIMAL DEN\n<size=26>Switch animals any time you're in the hub. Skills, gear and items stay with you.</size>";
            var current = PlayerController.Instance != null ? PlayerController.Instance.Animal : null;
            foreach (var (animal, bg, button) in _cards)
                button.text = !firstTime && animal == current ? "Current" : $"Play as {animal.Name}";
            _openedFrame = Time.frameCount;
            _root.SetActive(true);
            _root.transform.SetAsLastSibling();
            GameInput.UIBlocking = true;
        }

        void Choose(AnimalDefinition animal)
        {
            Close();
            _onChosen?.Invoke(animal);
        }

        void Close()
        {
            _root.SetActive(false);
            GameInput.UIBlocking = false;
            GameInput.UIClosedFrame = Time.frameCount;
        }

        void Update()
        {
            if (!IsOpen || !_canCancel || Time.frameCount == _openedFrame) return;
            if (GameInput.CancelPressed) Close();
        }
    }
}
