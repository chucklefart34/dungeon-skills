using System.Collections.Generic;
using UnityEngine;

namespace DungeonSkills.Enemies
{
    /// <summary>Keeps a set of enemies alive at fixed points, respawning them after they die.</summary>
    public class EnemySpawner : MonoBehaviour
    {
        class Slot
        {
            public EnemyDefinition Def;
            public Vector3 Position;
            public Enemy Current;
            public float Timer;
        }

        public float RespawnDelay = 6f;
        public float LeashRadius = 10f;
        public bool NoLoot;
        readonly List<Slot> _slots = new List<Slot>();

        public void Add(EnemyDefinition def, Vector3 position, float initialDelay = 0.5f)
        {
            _slots.Add(new Slot { Def = def, Position = position, Timer = initialDelay });
        }

        void Update()
        {
            foreach (var slot in _slots)
            {
                if (slot.Current != null) continue;
                slot.Timer -= Time.deltaTime;
                if (slot.Timer > 0f) continue;
                slot.Current = Enemy.Spawn(slot.Def, slot.Position, transform);
                slot.Current.LeashRadius = LeashRadius;
                slot.Current.NoLoot = NoLoot;
                var s = slot;
                slot.Current.Killed += _ =>
                {
                    s.Current = null;
                    s.Timer = RespawnDelay;
                };
            }
        }
    }
}
