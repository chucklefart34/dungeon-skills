using System.Collections.Generic;
using DungeonSkills.Input;
using DungeonSkills.Items;
using DungeonSkills.Player;
using UnityEngine;
using UnityEngine.UI;

namespace DungeonSkills.UI
{
    /// <summary>
    /// The Forge: permanent upgrades for your sword, pickaxe and armour, paid with coins plus
    /// materials (taken from the Stash first, then your bag). Also shows your equipped weapon.
    /// </summary>
    public class ForgePanel : MonoBehaviour
    {
        public static ForgePanel Instance { get; private set; }
        public bool IsOpen => _root != null && _root.activeSelf;

        class Card
        {
            public UpgradeTrack Track;
            public Text Title, Stat, Cost;
            public GameObject Button;
            public Text ButtonLabel;
        }

        GameObject _root;
        Text _coins, _weapon;
        readonly List<Card> _cards = new List<Card>();
        int _openedFrame;

        PlayerProfile Profile => PlayerProfile.Current;

        public static ForgePanel Create(Transform canvas)
        {
            var root = UiFactory.Stretch("ForgePanel", canvas);
            var panel = root.gameObject.AddComponent<ForgePanel>();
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

            var w = UiFactory.MakeRect("ForgeWindow", safe, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1100f, 960f));
            UiFactory.MakeImage(w, "ForgeWindow", new Color(0.18f, 0.13f, 0.12f, 0.97f), null, true);
            var header = UiFactory.MakeRect("Header", w, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 70f));
            UiFactory.MakeImage(header, "Header", new Color(0.32f, 0.2f, 0.16f, 1f));
            var titleRt = UiFactory.Stretch("Title", header);
            titleRt.offsetMin = new Vector2(30f, 0f);
            UiFactory.Label(titleRt, "TitleText", "FORGE", 34, TextAnchor.MiddleLeft, Color.white);
            var coinRt = UiFactory.Stretch("Coins", header);
            coinRt.offsetMax = new Vector2(-100f, 0f);
            _coins = UiFactory.Label(coinRt, "CoinsText", "", 30, TextAnchor.MiddleRight, new Color(1f, 0.86f, 0.4f));
            MakeButton(w, "X", new Vector2(-12f, -10f), new Vector2(54f, 50f), new Color(0.55f, 0.2f, 0.22f), Close, out _, new Vector2(1f, 1f));

            var muted = new Color(1f, 1f, 1f, 0.6f);
            Label(w, "Permanent upgrades. Materials come from your Stash first, then your bag.", new Vector2(36f, -86f), new Vector2(1030f, 30f), 22, muted);
            _weapon = Label(w, "", new Vector2(36f, -122f), new Vector2(1030f, 60f), 24, new Color(1f, 0.85f, 0.5f));
            _weapon.supportRichText = true;
            for (int i = 0; i < Upgrades.Tracks.Length; i++)
                _cards.Add(BuildCard(w, Upgrades.Tracks[i], new Vector2(36f, -196f - i * 250f)));
            _root.SetActive(false);
        }

        Card BuildCard(Transform parent, UpgradeTrack track, Vector2 topLeft)
        {
            var c = new Card { Track = track };
            var rt = UiFactory.MakeRect(track.Title, parent, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), topLeft, new Vector2(1028f, 230f));
            UiFactory.MakeImage(rt, track.Title, new Color(0.11f, 0.09f, 0.1f, 1f));
            c.Title = Label(rt, "", new Vector2(24f, -16f), new Vector2(700f, 44f), 32, Color.white);
            c.Stat = Label(rt, "", new Vector2(24f, -66f), new Vector2(740f, 36f), 24, new Color(0.75f, 0.9f, 1f));
            c.Cost = Label(rt, "", new Vector2(24f, -110f), new Vector2(740f, 110f), 22, Color.white);
            c.Cost.supportRichText = true;
            c.Button = MakeButton(rt, "Upgrade", new Vector2(-24f, -75f), new Vector2(220f, 84f), new Color(0.3f, 0.55f, 0.35f), () => Buy(track), out c.ButtonLabel, new Vector2(1f, 1f));
            return c;
        }

        static Text Label(Transform parent, string text, Vector2 topLeft, Vector2 size, int fontSize, Color color)
        {
            var rt = UiFactory.MakeRect("Label", parent, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), topLeft, size);
            return UiFactory.Label(rt, "LabelText", text, fontSize, TextAnchor.UpperLeft, color);
        }

        static GameObject MakeButton(Transform parent, string label, Vector2 pos, Vector2 size, Color color, UnityEngine.Events.UnityAction onClick, out Text text, Vector2? anchor = null)
        {
            Vector2 a = anchor ?? new Vector2(0f, 1f);
            var rt = UiFactory.MakeRect(label, parent, a, a, a, pos, size);
            var img = UiFactory.MakeImage(rt, label, color, null, true);
            var b = rt.gameObject.AddComponent<UnityEngine.UI.Button>();
            b.targetGraphic = img;
            b.onClick.AddListener(onClick);
            text = UiFactory.Label(rt, label + "Text", label, 28, TextAnchor.MiddleCenter, Color.white);
            return rt.gameObject;
        }

        public void Open()
        {
            if (Profile == null) return;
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
            if (GameInput.CancelPressed) Close();
            else Refresh();
        }

        void Buy(UpgradeTrack track)
        {
            if (!Profile.TryBuyUpgrade(track)) return;
            var tier = track.Current(Profile.Tier(track));
            if (Hud.Instance != null) Hud.Instance.PickupFeed($"Forged: {tier.Name}!", new Color(0.6f, 1f, 0.7f));
            if (PlayerController.Instance != null)
                Combat.Shard.Burst(PlayerController.Instance.transform.position + Vector3.up, Visual.PaletteColor.Ember, 12, 4f);
        }

        void Refresh()
        {
            var p = Profile;
            _coins.text = $"{p.Coins} coins";
            var weapon = p.EquippedWeapon;
            _weapon.text = weapon != null
                ? $"Equipped weapon: <b>{weapon.DisplayName}</b> ({weapon.WeaponDamage:0} dmg). It replaces your forged sword until you unequip it in your bag."
                : "Equipped weapon: your forged sword.";

            foreach (var c in _cards)
            {
                int tier = p.Tier(c.Track);
                var cur = c.Track.Current(tier);
                var next = c.Track.Next(tier);
                c.Title.text = $"{c.Track.Title}: {cur.Name}   <size=22>(tier {tier}/{c.Track.Tiers.Length - 1})</size>";
                c.Title.supportRichText = true;
                if (next == null)
                {
                    c.Stat.text = $"{c.Track.StatLabel}: {c.Track.FormatValue(cur.Value)}  (max tier)";
                    c.Cost.text = "Fully forged.";
                    c.Button.SetActive(false);
                    continue;
                }
                c.Stat.text = $"{c.Track.StatLabel}: {c.Track.FormatValue(cur.Value)}  ->  {c.Track.FormatValue(next.Value)}   ({next.Name})";
                var sb = new System.Text.StringBuilder();
                sb.Append(p.Coins >= next.Coins ? $"<color=#9be89b>{next.Coins} coins</color>" : $"<color=#ff8f80>{next.Coins} coins</color>");
                foreach (var m in next.Materials)
                {
                    var item = ItemDatabase.Get(m.ItemId);
                    int owned = p.Owned(item);
                    string col = owned >= m.Count ? "9be89b" : "ff8f80";
                    sb.Append($"   <color=#{col}>{item.DisplayName} {owned}/{m.Count}</color>");
                }
                c.Cost.text = sb.ToString();
                c.Button.SetActive(true);
                bool afford = p.CanAfford(next);
                c.Button.GetComponent<Image>().color = afford ? new Color(0.3f, 0.55f, 0.35f) : new Color(0.3f, 0.3f, 0.34f);
                c.ButtonLabel.text = afford ? "Forge" : "Need more";
            }
        }
    }
}
