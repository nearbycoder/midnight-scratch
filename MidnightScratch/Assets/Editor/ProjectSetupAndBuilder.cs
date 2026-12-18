using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace MidnightScratch.EditorTools
{
    public class ArtSpritePostprocessor : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            if (assetPath.Contains("Resources/Art/"))
            {
                var ti = (TextureImporter)assetImporter;
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.mipmapEnabled = false;
                ti.alphaIsTransparency = true;
                ti.filterMode = FilterMode.Bilinear;
                ti.maxTextureSize = 2048;
                ti.textureCompression = TextureImporterCompression.Compressed;
            }
        }
    }

    public static class ProjectSetupAndBuilder
    {
        private const string MainScenePath = "Assets/Scenes/MainGame.unity";
        private static readonly string BuildsRoot = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "builds"));

        [MenuItem("Midnight Scratch/1. Setup Project & MainGame Scene")]
        public static void SetupProjectAndScene()
        {
            Debug.Log("[MidnightScratch] Configuring PlayerSettings & Sprite Imports...");

            // Reimport all Resources/Art sprites cleanly
            string[] artGuids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Resources/Art" });
            foreach (string guid in artGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var ti = AssetImporter.GetAtPath(path) as TextureImporter;
                if (ti != null && ti.textureType != TextureImporterType.Sprite)
                {
                    ti.textureType = TextureImporterType.Sprite;
                    ti.spriteImportMode = SpriteImportMode.Single;
                    ti.mipmapEnabled = false;
                    ti.alphaIsTransparency = true;
                    ti.SaveAndReimport();
                }
            }

            // Configure PlayerSettings for all 5+ platforms
            PlayerSettings.companyName = "Route66Indie";
            PlayerSettings.productName = "Midnight Scratch";
            PlayerSettings.bundleVersion = "1.0.0";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, "com.route66indie.midnightscratch");
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.route66indie.midnightscratch");
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, "com.route66indie.midnightscratch");

            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;

            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.Android.bundleVersionCode = 1;
            PlayerSettings.iOS.buildNumber = "1";
            PlayerSettings.iOS.targetOSVersionString = "14.0";
            PlayerSettings.iOS.sdkVersion = iOSSdkVersion.SimulatorSDK;

            // Create MainGame.unity
            Directory.CreateDirectory(Path.Combine(Application.dataPath, "Scenes"));
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.03f, 0.05f, 0.08f, 1f);
            cam.orthographic = true;
            camGo.AddComponent<AudioListener>();

            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();

            var gmGo = new GameObject("GameManager");
            gmGo.AddComponent<GameManager>();

            EditorSceneManager.SaveScene(scene, MainScenePath);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MainScenePath, true)
            };
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[MidnightScratch] Scene saved to {MainScenePath} and registered in Build Settings!");
        }

        private static void RunBuild(BuildTarget target, BuildTargetGroup group, string outputPath, BuildOptions opts = BuildOptions.None)
        {
            if (!File.Exists(Path.Combine(Application.dataPath, "Scenes/MainGame.unity")))
                SetupProjectAndScene();

            Directory.CreateDirectory(Path.GetDirectoryName(outputPath));
            Debug.Log($"[MidnightScratch] === Building {target} -> {outputPath} ===");

            var options = new BuildPlayerOptions
            {
                scenes = new[] { MainScenePath },
                locationPathName = outputPath,
                target = target,
                targetGroup = group,
                options = opts
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
            {
                Debug.LogError($"[MidnightScratch] Build FAILED for {target}: {report.summary.result} (errors={report.summary.totalErrors})");
                if (Application.isBatchMode)
                    EditorApplication.Exit(1);
                return;
            }
            Debug.Log($"[MidnightScratch] Build SUCCEEDED for {target}! Size={report.summary.totalSize:N0} bytes, Time={report.summary.totalTime.TotalSeconds:0.1}s");
        }

        public static void BuildMacOS()
        {
            RunBuild(BuildTarget.StandaloneOSX, BuildTargetGroup.Standalone, Path.Combine(BuildsRoot, "macOS", "MidnightScratch.app"));
        }

        public static void BuildWindows()
        {
            RunBuild(BuildTarget.StandaloneWindows64, BuildTargetGroup.Standalone, Path.Combine(BuildsRoot, "Windows", "MidnightScratch.exe"));
        }

        public static void BuildLinux()
        {
            RunBuild(BuildTarget.StandaloneLinux64, BuildTargetGroup.Standalone, Path.Combine(BuildsRoot, "Linux", "MidnightScratch.x86_64"));
        }

        public static void BuildAndroidApk()
        {
            EditorUserBuildSettings.buildAppBundle = false;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            RunBuild(BuildTarget.Android, BuildTargetGroup.Android, Path.Combine(BuildsRoot, "Android", "MidnightScratch.apk"));
        }

        public static void BuildIOS()
        {
            PlayerSettings.iOS.sdkVersion = iOSSdkVersion.DeviceSDK;
            RunBuild(BuildTarget.iOS, BuildTargetGroup.iOS, Path.Combine(BuildsRoot, "iOS", "MidnightScratch_Xcode"));
        }

        public static void BuildWebGL()
        {
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
            RunBuild(BuildTarget.WebGL, BuildTargetGroup.WebGL, Path.Combine(BuildsRoot, "WebGL"));
        }
    }
}
