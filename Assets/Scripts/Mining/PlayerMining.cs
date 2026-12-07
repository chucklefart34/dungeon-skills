using DungeonSkills.Combat;
using DungeonSkills.Input;
using DungeonSkills.Player;
using UnityEngine;

namespace DungeonSkills.Mining
{
    /// <summary>
    /// Mining: one press of Use starts swinging the pickaxe at a deposit until it breaks.
    /// Moving, attacking, dodging or getting hit stops mining, so it's a real choice in a
    /// room full of enemies.
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public class PlayerMining : MonoBehaviour
    {
        /// <summary>Seconds per pickaxe swing. The Mining skill will reduce this.</summary>
        public float SwingTime = 0.55f;

        PlayerController _player;
        OreNode _node;
        float _timer;
        bool _impactDone;

        public bool IsMining => _node != null;
        public OreNode Target => _node;

        void Awake() => _player = GetComponent<PlayerController>();

        void Start()
        {
            if (_player.Health != null) _player.Health.Damaged += _ => Stop();
        }

        public void Begin(OreNode node)
        {
            if (node == null || node.Broken || _player.IsDead || _player.IsDodging) return;
            if (_player.Combat != null && _player.Combat.IsAttacking) return;
            _node = node;
            _player.Avatar.SetTool(true);
            StartSwing();
        }

        void StartSwing()
        {
            _timer = SwingTime;
            _impactDone = false;
            Vector3 d = _node.transform.position - transform.position;
            d.y = 0f;
            if (d.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(d);
            _player.LockFacing = true;
            _player.MoveMultiplier = 0f;
            _player.Avatar.PlayAttack(2, SwingTime);
        }

        public void Stop()
        {
            if (_node == null && !_player.LockFacing) return;
            _node = null;
            _player.Avatar.SetTool(false);
            bool attacking = _player.Combat != null && _player.Combat.IsAttacking;
            if (!attacking)
            {
                _player.LockFacing = false;
                _player.MoveMultiplier = 1f;
            }
        }

        void Update()
        {
            if (_node == null) return;

            bool cancel = _player.IsDead || _player.IsDodging
                || (_player.Combat != null && _player.Combat.IsAttacking)
                || GameInput.Move.sqrMagnitude > 0.1f
                || Vector3.Distance(transform.position, _node.transform.position) > 3.2f;
            if (cancel) { Stop(); return; }

            _timer -= Time.deltaTime;
            if (!_impactDone && _timer <= SwingTime * 0.5f)
            {
                _impactDone = true;
                if (_node.Hit())
                {
                    _node = null;
                    return;
                }
            }
            if (_timer <= 0f) StartSwing();
        }

        void LateUpdate()
        {
            // Finish the last swing animation before putting the pickaxe away.
            if (_node == null && _timer > 0f)
            {
                _timer -= Time.deltaTime;
                if (_timer <= 0f) Stop();
            }
        }
    }
}
