using DungeonSkills.Visual;
using UnityEngine;
using UnityEngine.Rendering;

namespace DungeonSkills.World
{
    /// <summary>The lighting mood of an area: sun, ambient light, fog and background colour.</summary>
    public struct EnvironmentSettings
    {
        public Color SunColor;
        public float SunIntensity;
        public Vector3 SunEuler;
        public float ShadowStrength;
        public Color AmbientSky, AmbientEquator, AmbientGround;
        public Color FogColor;
        public float FogStart, FogEnd;
        public Color Background;

        /// <summary>Hub and overworld: warm late-afternoon light with a soft golden haze.</summary>
        public static EnvironmentSettings Overworld => new EnvironmentSettings
        {
            SunColor = new Color(1f, 0.84f, 0.64f),
            SunIntensity = 1.2f,
            SunEuler = new Vector3(34f, -62f, 0f),
            ShadowStrength = 0.6f,
            AmbientSky = new Color(0.68f, 0.66f, 0.74f),
            AmbientEquator = new Color(0.62f, 0.56f, 0.52f),
            AmbientGround = new Color(0.32f, 0.3f, 0.26f),
            FogColor = new Color(0.76f, 0.69f, 0.62f),
            FogStart = 27f,
            FogEnd = 78f,
            Background = new Color(0.76f, 0.69f, 0.62f)
        };
    }

    /// <summary>Applies <see cref="EnvironmentSettings"/> when moving between the hub and dungeons.</summary>
    public static class WorldEnvironment
    {
        static Light _sun;

        public static Light Setup()
        {
            var sunGo = new GameObject("Sun");
            _sun = sunGo.AddComponent<Light>();
            _sun.type = LightType.Directional;
            _sun.shadows = Application.isMobilePlatform ? LightShadows.Hard : LightShadows.Soft;
            RenderSettings.sun = _sun;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            Apply(EnvironmentSettings.Overworld);
            return _sun;
        }

        public static void Apply(EnvironmentSettings s)
        {
            if (_sun != null)
            {
                _sun.transform.rotation = Quaternion.Euler(s.SunEuler);
                _sun.color = s.SunColor;
                _sun.intensity = s.SunIntensity;
                _sun.shadowStrength = s.ShadowStrength;
            }

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = s.AmbientSky;
            RenderSettings.ambientEquatorColor = s.AmbientEquator;
            RenderSettings.ambientGroundColor = s.AmbientGround;
            var sh = new SphericalHarmonicsL2();
            sh.AddAmbientLight(s.AmbientEquator * 0.85f);
            sh.AddDirectionalLight(Vector3.up, s.AmbientSky * 0.35f, 1f);
            sh.AddDirectionalLight(Vector3.down, s.AmbientGround * 0.2f, 1f);
            RenderSettings.ambientProbe = sh;

            RenderSettings.fogColor = s.FogColor;
            RenderSettings.fogStartDistance = s.FogStart;
            RenderSettings.fogEndDistance = s.FogEnd;

            var cam = Camera.main;
            if (cam != null) cam.backgroundColor = s.Background;
        }
    }
}
