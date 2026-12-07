using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace DungeonSkills.EditorTools
{
    /// <summary>
    /// Creates the project's generated assets (URP pipeline, base materials, main scene)
    /// and applies player settings. Runs automatically when the editor opens the project,
    /// and is called by the command-line build methods used in CI.
    /// </summary>
    [InitializeOnLoad]
    public static class ProjectSetup
    {
        public const string ScenePath = "Assets/Scenes/Main.unity";
        const string SettingsDir = "Assets/Settings";
        const string PipelinePath = SettingsDir + "/URP-Pipeline.asset";
        const string RendererPath = SettingsDir + "/URP-Renderer.asset";
        const string MaterialPath = "Assets/Resources/LowPoly.mat";
        const string GlowMaterialPath = "Assets/Resources/LowPolyGlow.mat";

        static ProjectSetup()
        {
            if (Application.isBatchMode) return;
            EditorApplication.delayCall += () => EnsureSetup();
        }

        [MenuItem("Dungeon Skills/Run Project Setup")]
        public static void EnsureSetup()
        {
            EnsureFolder("Assets/Settings");
            EnsureFolder("Assets/Resources");
            EnsureFolder("Assets/Scenes");

            // --- Universal Render Pipeline ---
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
            if (pipeline == null)
            {
                var rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(rendererData, RendererPath);
                pipeline = UniversalRenderPipelineAsset.Create(rendererData);
                pipeline.shadowDistance = 45f;
                pipeline.msaaSampleCount = 4;
                pipeline.supportsHDR = false;
                AssetDatabase.CreateAsset(pipeline, PipelinePath);
                Debug.Log("[Setup] Created URP pipeline asset.");
            }
            if (GraphicsSettings.defaultRenderPipeline != pipeline)
                GraphicsSettings.defaultRenderPipeline = pipeline;

            int current = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                if (QualitySettings.renderPipeline != pipeline) QualitySettings.renderPipeline = pipeline;
            }
            QualitySettings.SetQualityLevel(current, false);

            // --- Base materials (palette texture is assigned at runtime) ---
            var shader = Shader.Find("Universal Render Pipeline/Simple Lit");
            if (shader == null) Debug.LogError("[Setup] URP Simple Lit shader not found.");
            else
            {
                EnsureMaterial(MaterialPath, shader, false);
                EnsureMaterial(GlowMaterialPath, shader, true);
            }

            // --- Main scene (empty: the game builds itself from code at runtime) ---
            if (!File.Exists(ScenePath)) CreateMainScene();
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

            ApplyPlayerSettings();
            AssetDatabase.SaveAssets();
        }

        static void CreateMainScene()
        {
            bool allSaved = true, anyDirty = false;
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                var s = SceneManager.GetSceneAt(i);
                if (string.IsNullOrEmpty(s.path)) allSaved = false;
                if (s.isDirty) anyDirty = true;
            }

            if (Application.isBatchMode || (!allSaved && !anyDirty))
            {
                // Nothing to lose: replace the open (untitled) scene.
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                EditorSceneManager.SaveScene(scene, ScenePath);
            }
            else if (allSaved)
            {
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                EditorSceneManager.SaveScene(scene, ScenePath);
                EditorSceneManager.CloseScene(scene, true);
            }
            else
            {
                Debug.LogWarning("[Setup] Save your open scene, then run Dungeon Skills > Run Project Setup to create the main scene.");
                return;
            }
            Debug.Log("[Setup] Created main scene.");
        }

        static void EnsureMaterial(string path, Shader shader, bool glow)
        {
            if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) return;
            var mat = new Material(shader);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0f);
            if (glow)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", Color.white);
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            AssetDatabase.CreateAsset(mat, path);
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            string leaf = Path.GetFileName(path);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, leaf);
        }

        static void ApplyPlayerSettings()
        {
            PlayerSettings.companyName = "chucklefart34";
            PlayerSettings.productName = "Dungeon Skills";
            PlayerSettings.colorSpace = ColorSpace.Linear;

            string build = Environment.GetEnvironmentVariable("BUILD_NUMBER");
            if (string.IsNullOrEmpty(build)) build = "0";
            PlayerSettings.bundleVersion = "0.1." + build;
            PlayerSettings.iOS.buildNumber = build;

            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, "com.chucklefart34.dungeonskills");
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, "com.chucklefart34.dungeonskills");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.iOS, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);

            // Landscape only on mobile.
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.iOS.targetOSVersionString = "15.0";

            // Resizable window on PC.
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1600;
            PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.resizableWindow = true;
        }
    }

    /// <summary>Command-line entry points: -executeMethod DungeonSkills.EditorTools.BuildScript.BuildIOS</summary>
    public static class BuildScript
    {
        public static void BuildIOS() => Build(BuildTarget.iOS, "Builds/iOS");
        public static void BuildWindows() => Build(BuildTarget.StandaloneWindows64, "Builds/Windows/DungeonSkills.exe");

        static void Build(BuildTarget target, string path)
        {
            int exitCode = 1;
            try
            {
                ProjectSetup.EnsureSetup();
                var options = new BuildPlayerOptions
                {
                    scenes = new[] { ProjectSetup.ScenePath },
                    locationPathName = path,
                    target = target,
                    targetGroup = BuildPipeline.GetBuildTargetGroup(target),
                    options = BuildOptions.None
                };
                BuildReport report = BuildPipeline.BuildPlayer(options);
                var summary = report.summary;
                Debug.Log($"[Build] {target}: {summary.result}, {summary.totalErrors} errors, {summary.totalSize / (1024 * 1024)} MB, {summary.totalTime}");
                if (summary.result == BuildResult.Succeeded) exitCode = 0;
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
            EditorApplication.Exit(exitCode);
        }
    }
}
