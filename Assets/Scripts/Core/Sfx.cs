using System;
using System.Collections.Generic;
using UnityEngine;

namespace DungeonSkills.Core
{
    public enum SfxId
    {
        Click, Open, Close, Swing, Hit, Crit, Hurt, EnemyDie, Pickup, Coin, RareDrop, LevelUp,
        Mine, MineBreak, Chest, Dodge, Ability, Portal, Extract, NoteHit, NoteMiss, CraftDone, Equip, Error, Egg, Explosion
    }

    /// <summary>
    /// Simple synthesized sound effects (no audio files): short tones, noise bursts and
    /// sweeps generated once at startup. Played through a small pool of 2D audio sources.
    /// </summary>
    public class Sfx : MonoBehaviour
    {
        const int Rate = 44100;
        static Sfx _instance;
        static readonly Dictionary<SfxId, AudioClip> Clips = new Dictionary<SfxId, AudioClip>();
        static readonly Dictionary<SfxId, float> LastPlayed = new Dictionary<SfxId, float>();

        public static float Volume = 0.7f;
        readonly List<AudioSource> _sources = new List<AudioSource>();
        int _next;

        public static void Init()
        {
            if (_instance != null) return;
            var go = new GameObject("Sfx");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<Sfx>();
            for (int i = 0; i < 10; i++)
            {
                var s = go.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.spatialBlend = 0f;
                _instance._sources.Add(s);
            }
            BuildClips();
        }

        /// <param name="pitch">Base pitch; a little random variation is added so repeats don't sound robotic.</param>
        public static void Play(SfxId id, float volume = 1f, float pitch = 1f, float variation = 0.06f)
        {
            if (_instance == null || !Clips.TryGetValue(id, out var clip)) return;
            // Don't stack the exact same sound many times in one instant.
            if (LastPlayed.TryGetValue(id, out var t) && Time.unscaledTime - t < 0.03f) return;
            LastPlayed[id] = Time.unscaledTime;
            var src = _instance._sources[_instance._next];
            _instance._next = (_instance._next + 1) % _instance._sources.Count;
            src.pitch = pitch * (1f + UnityEngine.Random.Range(-variation, variation));
            src.volume = Mathf.Clamp01(volume * Volume);
            src.clip = clip;
            src.Play();
        }

        // ------------------------------------------------------------ Synthesis

        static float Env(float t, float attack, float length) =>
            t < attack ? t / attack : Mathf.Exp(-5f * (t - attack) / Mathf.Max(0.001f, length - attack));

        static AudioClip Make(string name, float seconds, Func<float, float> f)
        {
            int n = Mathf.CeilToInt(seconds * Rate);
            var data = new float[n];
            for (int i = 0; i < n; i++) data[i] = Mathf.Clamp(f(i / (float)Rate), -1f, 1f);
            // Short fade at the end to avoid clicks.
            int fade = Mathf.Min(200, n);
            for (int i = 0; i < fade; i++) data[n - 1 - i] *= i / (float)fade;
            var clip = AudioClip.Create(name, n, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static readonly System.Random Noise = new System.Random(1234);
        static float N() => (float)(Noise.NextDouble() * 2 - 1);
        static float Sin(float hz, float t) => Mathf.Sin(2f * Mathf.PI * hz * t);
        static float Sq(float hz, float t) => Sin(hz, t) >= 0f ? 1f : -1f;

        /// <summary>Phase-accumulating sweep so pitch glides don't warble.</summary>
        static Func<float, float> Sweep(float from, float to, float seconds, Func<float, float> wave)
        {
            float phase = 0f, last = 0f;
            return t =>
            {
                float hz = Mathf.Lerp(from, to, Mathf.Clamp01(t / seconds));
                phase += hz * (t - last);
                last = t;
                return wave(phase);
            };
        }

        static float Metal(float baseHz, float t) =>
            (Sin(baseHz, t) + 0.6f * Sin(baseHz * 2.76f, t) + 0.4f * Sin(baseHz * 5.4f, t) + 0.25f * Sin(baseHz * 8.93f, t)) / 2.25f;

        static float Notes(float t, float[] freqs, float step, float decay)
        {
            int i = Mathf.Min(freqs.Length - 1, (int)(t / step));
            float lt = t - i * step;
            return Sin(freqs[i], lt) * Mathf.Exp(-decay * lt) * 0.8f + Sin(freqs[i] * 2f, lt) * Mathf.Exp(-decay * 2f * lt) * 0.2f;
        }

        static void BuildClips()
        {
            Func<float, float> sq = p => (p % 1f) < 0.5f ? 1f : -1f;
            Func<float, float> sine = p => Mathf.Sin(2f * Mathf.PI * p);

            Clips[SfxId.Click] = Make("Click", 0.05f, t => Sq(1400f, t) * Env(t, 0.002f, 0.05f) * 0.25f);
            var openSweep = Sweep(420f, 900f, 0.12f, sine);
            Clips[SfxId.Open] = Make("Open", 0.14f, t => openSweep(t) * Env(t, 0.01f, 0.14f) * 0.45f);
            var closeSweep = Sweep(800f, 380f, 0.12f, sine);
            Clips[SfxId.Close] = Make("Close", 0.14f, t => closeSweep(t) * Env(t, 0.01f, 0.14f) * 0.4f);
            Clips[SfxId.Swing] = Make("Swing", 0.16f, t => N() * Mathf.Sin(Mathf.PI * t / 0.16f) * 0.35f);
            var hitSweep = Sweep(170f, 55f, 0.12f, sine);
            Clips[SfxId.Hit] = Make("Hit", 0.14f, t => (hitSweep(t) * 0.8f + N() * Env(t, 0.001f, 0.04f) * 0.5f) * Env(t, 0.002f, 0.14f) * 0.8f);
            var critSweep = Sweep(200f, 60f, 0.14f, sine);
            Clips[SfxId.Crit] = Make("Crit", 0.25f, t => (critSweep(t) * 0.7f + N() * Env(t, 0.001f, 0.05f) * 0.5f + Sin(1760f, t) * Env(t, 0.005f, 0.25f) * 0.35f) * 0.8f);
            var hurtSweep = Sweep(220f, 90f, 0.2f, sq);
            Clips[SfxId.Hurt] = Make("Hurt", 0.22f, t => hurtSweep(t) * Env(t, 0.003f, 0.22f) * 0.3f);
            var dieSweep = Sweep(600f, 120f, 0.3f, sine);
            Clips[SfxId.EnemyDie] = Make("EnemyDie", 0.32f, t => (dieSweep(t) * 0.6f + N() * Env(t, 0.001f, 0.08f) * 0.6f) * Env(t, 0.003f, 0.32f) * 0.6f);
            Clips[SfxId.Pickup] = Make("Pickup", 0.14f, t => Sin(t < 0.06f ? 660f : 990f, t) * Env(t, 0.003f, 0.14f) * 0.4f);
            Clips[SfxId.Coin] = Make("Coin", 0.22f, t => (Sin(t < 0.07f ? 1320f : 1760f, t) * 0.7f + Sin(3520f, t) * 0.15f) * Env(t, 0.002f, 0.22f) * 0.4f);
            Clips[SfxId.RareDrop] = Make("RareDrop", 0.75f, t => Notes(t, new[] { 523f, 659f, 784f, 1047f, 1319f }, 0.11f, 7f) * 0.55f);
            Clips[SfxId.LevelUp] = Make("LevelUp", 1.0f, t => Notes(t, new[] { 392f, 523f, 659f, 784f, 1047f, 1047f }, 0.13f, 5f) * 0.55f);
            Clips[SfxId.Mine] = Make("Mine", 0.25f, t => (Metal(620f, t) * 0.8f + N() * Env(t, 0.001f, 0.03f) * 0.4f) * Env(t, 0.001f, 0.25f) * 0.55f);
            Clips[SfxId.MineBreak] = Make("MineBreak", 0.35f, t => (N() * 0.7f + Metal(300f, t) * 0.4f) * Env(t, 0.002f, 0.35f) * 0.6f);
            var creak = Sweep(140f, 260f, 0.25f, p => (p % 1f) * 2f - 1f);
            Clips[SfxId.Chest] = Make("Chest", 0.5f, t => (t < 0.25f ? creak(t) * 0.25f : 0f) + (t > 0.2f ? Notes(t - 0.2f, new[] { 784f, 1175f }, 0.1f, 6f) * 0.5f : 0f));
            Clips[SfxId.Dodge] = Make("Dodge", 0.2f, t => N() * Mathf.Sin(Mathf.PI * t / 0.2f) * 0.22f);
            var abil = Sweep(300f, 1200f, 0.3f, sine);
            Clips[SfxId.Ability] = Make("Ability", 0.35f, t => (abil(t) * 0.5f + Sin(2400f, t) * 0.1f * Mathf.Sin(t * 60f)) * Env(t, 0.01f, 0.35f) * 0.55f);
            var portal = Sweep(80f, 320f, 0.9f, sine);
            Clips[SfxId.Portal] = Make("Portal", 0.9f, t => portal(t) * (0.6f + 0.4f * Mathf.Sin(t * 30f)) * Env(t, 0.1f, 0.9f) * 0.5f);
            Clips[SfxId.Extract] = Make("Extract", 1.1f, t => Notes(t, new[] { 523f, 784f, 1047f, 1568f }, 0.16f, 3.5f) * 0.55f);
            Clips[SfxId.NoteHit] = Make("NoteHit", 0.3f, t => Metal(880f, t) * Env(t, 0.001f, 0.3f) * 0.5f);
            Clips[SfxId.NoteMiss] = Make("NoteMiss", 0.15f, t => (Sin(110f, t) * 0.6f + N() * 0.3f) * Env(t, 0.002f, 0.15f) * 0.4f);
            Clips[SfxId.CraftDone] = Make("CraftDone", 0.9f, t => (Notes(t, new[] { 659f, 880f, 1319f }, 0.12f, 4f) * 0.5f + Metal(440f, t) * Env(t, 0.001f, 0.6f) * 0.3f));
            Clips[SfxId.Equip] = Make("Equip", 0.18f, t => (Metal(1200f, t) * 0.5f + N() * Env(t, 0.001f, 0.02f) * 0.3f) * Env(t, 0.001f, 0.18f) * 0.45f);
            Clips[SfxId.Error] = Make("Error", 0.2f, t => Sq(t < 0.09f ? 220f : 165f, t) * Env(t, 0.003f, 0.2f) * 0.2f);
            Clips[SfxId.Egg] = Make("Egg", 0.1f, t => Sin(t < 0.04f ? 500f : 750f, t) * Env(t, 0.002f, 0.1f) * 0.3f);
            var boom = Sweep(120f, 40f, 0.5f, sine);
            Clips[SfxId.Explosion] = Make("Explosion", 0.55f, t => (N() * 0.8f + boom(t) * 0.6f) * Env(t, 0.003f, 0.55f) * 0.7f);
        }
    }
}
