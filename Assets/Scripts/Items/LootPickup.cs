using System.Collections.Generic;
using DungeonSkills.Player;
using DungeonSkills.UI;
using DungeonSkills.Visual;
using UnityEngine;

namespace DungeonSkills.Items
{
    /// <summary>
    /// Loot lying in the world. Pops out of enemies/chests, then flies to the player when
    /// they get close and goes into the Run Bag automatically (no button needed on mobile).
    /// Better items get a coloured light beam so they stand out.
    /// </summary>
    public class LootPickup : MonoBehaviour
    {
        const float BaseMagnetRange = 2.6f;
        /// <summary>Set from the player's animal (Pelican pulls loot from much further away).</summary>
        public static float MagnetMultiplier = 1f;
        static float MagnetRange => BaseMagnetRange * MagnetMultiplier;
        const float CollectRange = 0.7f;
        const float Lifetime = 180f;

        public static readonly List<LootPickup> All = new List<LootPickup>();
        static readonly Dictionary<string, Mesh> Meshes = new Dictionary<string, Mesh>();
        static float _lastFullWarning = -10f;

        ItemDefinition _item;
        string _prefix;
        int _count, _coins, _stars;
        Vector3 _velocity;
        float _age, _groundY, _retryTime;
        bool _landed, _magnet;
        Transform _model;

        /// <summary>Spills a loot table's results around a point.</summary>
        public static void Drop(LootTable table, Vector3 position, System.Random rng) => Drop(table, position, rng, 0f, null, 1f);

        /// <param name="fortune">Extra-item chance per stack (Mining).</param>
        /// <param name="extras">Additional table rolled too (difficulty-exclusive drops).</param>
        /// <param name="coinMult">Extra coin multiplier on top of the run's (Treasure Hunting).</param>
        public static void Drop(LootTable table, Vector3 position, System.Random rng, float fortune, LootTable extras, float coinMult)
        {
            var mods = LootModifiers.Current;
            if (table != null)
            {
                var stacks = table.Roll(rng, out int coins, mods, fortune);
                foreach (var s in stacks) SpawnRolled(s, position, rng);
                coins = Mathf.RoundToInt(coins * coinMult);
                if (coins > 0) SpawnCoins(coins, position);
            }
            if (extras != null)
            {
                var extraStacks = extras.Roll(rng, out int extraCoins, mods, 0f);
                foreach (var s in extraStacks) SpawnRolled(s, position, rng);
                if (extraCoins > 0) SpawnCoins(extraCoins, position);
            }
        }

        /// <summary>Spawns a rolled stack: gear gets a random prefix, rare rolls get a RARE DROP! alert.</summary>
        static void SpawnRolled(ItemStack s, Vector3 position, System.Random rng)
        {
            if (s.Item.IsGear)
            {
                for (int i = 0; i < s.Count; i++)
                {
                    var p = SpawnItem(s.Item, 1, position);
                    p._prefix = Prefix.Roll(s.Item, rng);
                    p._stars = StarRating.RollDrop(rng);
                    if (s.WasRare || s.Item.Rarity >= Rarity.Rare || p._stars == StarRating.Max)
                        Announce(new ItemStack(s.Item, 1, p._prefix, p._stars));
                }
                return;
            }
            SpawnItem(s.Item, s.Count, position);
            if (s.WasRare) Announce(s);
        }

        static void Announce(ItemStack s)
        {
            if (Hud.Instance != null) Hud.Instance.RareDrop(s, LootModifiers.PlayerMagicFind);
        }

        public static LootPickup SpawnItem(ItemDefinition item, int count, Vector3 position)
        {
            var p = Create(position, ItemMesh(item), item.Rarity >= Rarity.Uncommon || item.IsGear ? item.Rarity : (Rarity?)null);
            p._item = item;
            p._count = count;
            return p;
        }

        public static LootPickup SpawnCoins(int amount, Vector3 position)
        {
            var p = Create(position, CoinMesh(), null);
            p._coins = amount;
            return p;
        }

        static LootPickup Create(Vector3 position, Mesh mesh, Rarity? beam)
        {
            var go = new GameObject("Loot");
            go.transform.position = position + Vector3.up * 0.6f;
            var p = go.AddComponent<LootPickup>();
            p._model = SceneUtil.MeshObject("Model", mesh, go.transform, Vector3.zero, Random.Range(0f, 360f), 1f, null, true).transform;
            if (beam.HasValue)
                SceneUtil.MeshObject("Beam", BeamMesh(RarityInfo.BeamColor(beam.Value)), go.transform, Vector3.zero, 0f, 1f, LowPolyMaterials.Glow, false);
            Vector2 r = Random.insideUnitCircle.normalized * Random.Range(1.2f, 2.6f);
            p._velocity = new Vector3(r.x, Random.Range(5f, 7f), r.y);
            p._groundY = position.y + 0.25f;
            return p;
        }

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        void Update()
        {
            float dt = Time.deltaTime;
            _age += dt;
            if (_age > Lifetime) { Destroy(gameObject); return; }

            var player = PlayerController.Instance;
            Vector3 target = player != null ? player.transform.position + Vector3.up * 0.7f : transform.position;
            float dist = player != null ? Vector3.Distance(transform.position, target) : float.MaxValue;

            if (!_magnet && _landed && _age > 0.5f && dist < MagnetRange && player != null && !player.IsDead && Time.time >= _retryTime)
            {
                if (CanFit()) _magnet = true;
                else
                {
                    _retryTime = Time.time + 1f;
                    if (Time.time - _lastFullWarning > 4f && Hud.Instance != null)
                    {
                        _lastFullWarning = Time.time;
                        Hud.Instance.Toast("Your Run Bag is full!\nStore items in the Stash, or discard some (I / Tab).", 2.5f);
                    }
                }
            }

            if (_magnet)
            {
                float speed = 6f + _age * 4f;
                transform.position = Vector3.MoveTowards(transform.position, target, speed * dt);
                if (dist < CollectRange) Collect();
                return;
            }

            if (!_landed)
            {
                _velocity += Vector3.down * 22f * dt;
                Vector3 p = transform.position + _velocity * dt;
                if (p.y <= _groundY && _velocity.y < 0f)
                {
                    p.y = _groundY;
                    if (_velocity.y < -3f) _velocity = new Vector3(_velocity.x * 0.4f, -_velocity.y * 0.3f, _velocity.z * 0.4f);
                    else _landed = true;
                }
                transform.position = p;
            }
            _model.localPosition = Vector3.up * (_landed ? Mathf.Sin(_age * 3f) * 0.08f + 0.08f : 0f);
            _model.Rotate(0f, 90f * dt, 0f, Space.World);
        }

        /// <summary>Pulls this loot to the player right away (Pelican's Gulp).</summary>
        public void Attract()
        {
            if (!CanFit()) return;
            _landed = true;
            _age = Mathf.Max(_age, 0.6f);
            _magnet = true;
        }

        bool CanFit()
        {
            if (_coins > 0) return true;
            var profile = PlayerProfile.Current;
            if (profile == null) return false;
            if (_item.IsGear) return profile.RunBag.UsedSlots < profile.RunBag.Size;
            return profile.RunBag.SpaceFor(_item) >= 1;
        }

        void Collect()
        {
            var profile = PlayerProfile.Current;
            if (profile == null) return;
            if (_coins > 0)
            {
                if (profile.InRun) profile.AddRunCoins(_coins);
                else profile.AddCoins(_coins);
                if (Hud.Instance != null) Hud.Instance.PickupFeed($"+{_coins} coins", new Color(1f, 0.82f, 0.3f));
                DungeonSkills.Core.Sfx.Play(DungeonSkills.Core.SfxId.Coin, 0.6f);
                Destroy(gameObject);
                return;
            }
            var incoming = new ItemStack(_item, _count, _prefix, _stars);
            int left = profile.RunBag.AddStack(incoming);
            int got = _count - left;
            if (got > 0) profile.RecordCollect(_item, got);
            if (got > 0) DungeonSkills.Core.Sfx.Play(DungeonSkills.Core.SfxId.Pickup, 0.6f, 1f + Mathf.Min(0.3f, (int)_item.Rarity * 0.06f));
            if (got > 0 && Hud.Instance != null)
                Hud.Instance.PickupFeed($"+{got} {incoming.NameWithStars}", RarityInfo.UiColor(_item.Rarity), ItemIcons.Get(_item));
            if (left <= 0) Destroy(gameObject);
            else
            {
                _count = left;
                _magnet = false;
                _retryTime = Time.time + 1f;
            }
        }

        // ------------------------------------------------------------ Placeholder models

        static Mesh ItemMesh(ItemDefinition item)
        {
            string key = "item_" + item.Id;
            if (Meshes.TryGetValue(key, out var m) && m != null) return m;
            var b = new MeshBuilder();
            switch (item.Shape)
            {
                case IconShape.Gem:
                    b.Crystal(new Vector3(0f, 0.05f, 0f), 0.14f, 0.5f, item.Color);
                    b.SetTransform(new Vector3(0.12f, -0.05f, 0.05f), Quaternion.Euler(0f, 0f, -30f));
                    b.Crystal(Vector3.zero, 0.08f, 0.3f, item.Accent);
                    b.ResetTransform();
                    break;
                case IconShape.Orb:
                    b.Blob(Vector3.zero, Vector3.one * 0.2f, item.Color, 51, 0.1f);
                    b.Blob(new Vector3(0f, 0.04f, 0.1f), Vector3.one * 0.1f, item.Accent, 52, 0.1f);
                    break;
                case IconShape.Wing:
                    b.SetTransform(new Vector3(-0.15f, 0f, 0f), Quaternion.Euler(0f, 0f, 20f));
                    b.Box(Vector3.zero, new Vector3(0.3f, 0.03f, 0.22f), item.Color);
                    b.SetTransform(new Vector3(0.15f, 0f, 0f), Quaternion.Euler(0f, 0f, -20f));
                    b.Box(Vector3.zero, new Vector3(0.3f, 0.03f, 0.22f), item.Color);
                    b.ResetTransform();
                    break;
                case IconShape.Spore:
                    b.Box(new Vector3(0f, -0.08f, 0f), new Vector3(0.08f, 0.16f, 0.08f), PaletteColor.Cream);
                    b.Prism(new Vector3(0f, 0f, 0f), 0.2f, 0.05f, 0.14f, 7, item.Color, item.Accent);
                    break;
                case IconShape.Blade:
                    b.SetTransform(Vector3.zero, Quaternion.Euler(0f, 0f, 90f));
                    b.Box(new Vector3(0f, 0.2f, 0f), new Vector3(0.14f, 0.8f, 0.04f), item.Accent);
                    b.Box(new Vector3(0f, -0.22f, 0f), new Vector3(0.36f, 0.07f, 0.07f), item.Color);
                    b.Box(new Vector3(0f, -0.36f, 0f), new Vector3(0.07f, 0.22f, 0.07f), PaletteColor.Leather);
                    b.ResetTransform();
                    break;
                case IconShape.Helmet:
                    b.Prism(new Vector3(0f, -0.1f, 0f), 0.2f, 0.12f, 0.22f, 7, item.Color, item.Color, 0f, true);
                    b.Box(new Vector3(0f, -0.08f, 0.15f), new Vector3(0.14f, 0.05f, 0.04f), item.Accent);
                    break;
                case IconShape.Chestplate:
                    b.Box(Vector3.zero, new Vector3(0.36f, 0.34f, 0.16f), item.Color, item.Color, true);
                    b.Box(new Vector3(0f, -0.14f, 0f), new Vector3(0.38f, 0.06f, 0.18f), item.Accent);
                    break;
                case IconShape.Boot:
                    b.Box(new Vector3(0f, 0f, 0f), new Vector3(0.12f, 0.26f, 0.14f), item.Color, item.Color, true);
                    b.Box(new Vector3(0f, -0.1f, 0.08f), new Vector3(0.13f, 0.08f, 0.26f), item.Accent, null, true);
                    break;
                case IconShape.Ring:
                case IconShape.Charm:
                    b.SetTransform(Vector3.zero, Quaternion.Euler(90f, 0f, 0f));
                    b.Prism(new Vector3(0f, -0.03f, 0f), 0.15f, 0.15f, 0.06f, 8, item.Color, item.Color, 0f, true);
                    b.ResetTransform();
                    b.Crystal(new Vector3(0f, 0.18f, 0f), 0.06f, 0.16f, item.Accent, 4);
                    break;
                case IconShape.Ingot:
                    b.Box(Vector3.zero, new Vector3(0.4f, 0.14f, 0.2f), item.Color, item.Accent);
                    break;
                case IconShape.Chunk:
                    b.Blob(Vector3.zero, new Vector3(0.24f, 0.18f, 0.2f), item.Color, 53, 0.3f);
                    b.Crystal(new Vector3(0.06f, 0.1f, 0f), 0.06f, 0.18f, item.Accent, 4);
                    break;
                default:
                    b.Blob(Vector3.zero, new Vector3(0.24f, 0.17f, 0.24f), item.Color, 54, 0.12f);
                    b.Blob(new Vector3(0.07f, 0.1f, 0.05f), new Vector3(0.06f, 0.04f, 0.05f), PaletteColor.White, 55, 0.1f);
                    break;
            }
            m = b.ToMesh(key);
            Meshes[key] = m;
            return m;
        }

        static Mesh CoinMesh()
        {
            if (Meshes.TryGetValue("coin", out var m) && m != null) return m;
            var b = new MeshBuilder();
            b.SetTransform(Vector3.zero, Quaternion.Euler(90f, 0f, 0f));
            b.Prism(new Vector3(0f, -0.03f, 0f), 0.16f, 0.16f, 0.06f, 8, PaletteColor.Gold, PaletteColor.FlowerYellow, 0f, true);
            b.ResetTransform();
            m = b.ToMesh("Coin");
            Meshes["coin"] = m;
            return m;
        }

        static Mesh BeamMesh(PaletteColor color)
        {
            string key = "beam_" + color;
            if (Meshes.TryGetValue(key, out var m) && m != null) return m;
            var b = new MeshBuilder();
            b.Prism(new Vector3(0f, -0.2f, 0f), 0.05f, 0.015f, 2.4f, 4, color, null, 45f);
            m = b.ToMesh(key);
            Meshes[key] = m;
            return m;
        }
    }
}
