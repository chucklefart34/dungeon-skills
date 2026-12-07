using System.Collections.Generic;
using DungeonSkills.Visual;
using UnityEngine;

namespace DungeonSkills.Combat
{
    public class HitStopRunner : MonoBehaviour
    {
        public float Until;

        void Update()
        {
            if (Time.timeScale < 1f && Time.unscaledTime >= Until) Time.timeScale = 1f;
        }
    }
}
