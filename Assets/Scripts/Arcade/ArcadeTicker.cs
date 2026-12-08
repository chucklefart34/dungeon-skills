using System;
using DungeonSkills.Items;
using DungeonSkills.UI;
using UnityEngine;

namespace DungeonSkills.Arcade
{
    /// <summary>Runs the Arcade's idle production all the time, and pays offline earnings on launch / resume.</summary>
    public class ArcadeTicker : MonoBehaviour
    {
        float _stamp;
        int _saves;

        static long Now => DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        void Start() => PayOffline();

        void OnApplicationPause(bool paused)
        {
            var a = PlayerProfile.Current?.ArcadeData;
            if (a == null) return;
            if (paused) a.LastSeenUnix = Now;
            else PayOffline();
        }

        void PayOffline()
        {
            var a = PlayerProfile.Current?.ArcadeData;
            if (a == null) return;
            double gain = a.CollectOffline(Now);
            if (gain >= 1 && Hud.Instance != null)
                Hud.Instance.PickupFeed($"Arcade: +{ArcadeState.Format(gain)} chips while you were away", new Color(0.55f, 0.9f, 1f));
        }

        void Update()
        {
            var a = PlayerProfile.Current?.ArcadeData;
            if (a == null) return;
            a.Earn(a.PerSecond * Time.unscaledDeltaTime);
            _stamp += Time.unscaledDeltaTime;
            if (_stamp >= 1f)
            {
                _stamp = 0f;
                a.LastSeenUnix = Now;
                if (++_saves % 30 == 0) Core.Autosaver.Instance?.MarkDirty();
            }
        }
    }
}
