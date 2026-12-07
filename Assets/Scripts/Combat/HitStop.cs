using System.Collections.Generic;
using DungeonSkills.Visual;
using UnityEngine;

namespace DungeonSkills.Combat
{
    /// <summary>Briefly freezes time on impactful hits. Small, but makes hits feel heavy.</summary>
    public static class HitStop
    {
        static HitStopRunner _runner;

        public static void Do(float seconds)
        {
            if (_runner == null)
            {
                var go = new GameObject("HitStop");
                Object.DontDestroyOnLoad(go);
                _runner = go.AddComponent<HitStopRunner>();
            }
            _runner.Until = Mathf.Max(_runner.Until, Time.unscaledTime + seconds);
            Time.timeScale = 0.05f;
        }
    }
}
