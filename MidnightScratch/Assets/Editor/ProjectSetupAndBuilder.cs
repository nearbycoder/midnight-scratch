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
                ti.filterMode = FilterMode.Point;          // crisp pixel art
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.npotScale = TextureImporterNPOTScale.None;
                ti.maxTextureSize = 4096;
                ti.textureCompression = TextureImporterCompression.Uncompressed;
                ti.spritePixelsPerUnit = 25;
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
                if (ti != null && (ti.textureType != TextureImporterType.Sprite || ti.filterMode != FilterMode.Point
                                   || ti.textureCompression != TextureImporterCompression.Uncompressed))
                {
                    ti.textureType = TextureImporterType.Sprite;
                    ti.spriteImportMode = SpriteImportMode.Single;
                    ti.mipmapEnabled = false;
                    ti.alphaIsTransparency = true;
                    ti.filterMode = FilterMode.Point;
                    ti.npotScale = TextureImporterNPOTScale.None;
                    ti.maxTextureSize = 4096;
                    ti.textureCompression = TextureImporterCompression.Uncompressed;
                    ti.spritePixelsPerUnit = 25;
                    ti.SaveAndReimport();
                }
            }

            BuildPixelFontAssets();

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

        /// <summary>
        /// Bakes the Jersey 10 pixel font into a TMP SDF asset plus Outline/Shadow material presets saved as real
        /// assets (TMP's outline/underlay are shader_feature keywords: runtime-only materials get stripped in builds).
        /// </summary>
        public static void BuildPixelFontAssets()
        {
            const string dir = "Assets/Resources/Fonts";
            const string ttfPath = dir + "/Jersey10-Regular.ttf";
            const string assetPath = dir + "/Jersey10 SDF.asset";
            var ttf = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
            if (ttf == null) { Debug.LogError("[MidnightScratch] Missing " + ttfPath); return; }

            AssetDatabase.DeleteAsset(assetPath);
            AssetDatabase.DeleteAsset(dir + "/Jersey10 Outline.mat");
            AssetDatabase.DeleteAsset(dir + "/Jersey10 Shadow.mat");

            var fa = TMPro.TMP_FontAsset.CreateFontAsset(ttf, 80, 8, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 2048, 2048,
                TMPro.AtlasPopulationMode.Dynamic, true);
            fa.name = "Jersey10 SDF";
            AssetDatabase.CreateAsset(fa, assetPath);
            fa.atlasTextures[0].name = "Jersey10 SDF Atlas";
            AssetDatabase.AddObjectToAsset(fa.atlasTextures[0], fa);
            fa.material.name = "Jersey10 SDF Material";
            AssetDatabase.AddObjectToAsset(fa.material, fa);
            string chars = "";
            for (int c = 32; c < 127; c++) chars += (char)c;
            chars += "\u00A9\u00B0\u00B7\u00D7\u2019\u201C\u201D\u2014\u2026\u00A2\u00E9";
            fa.TryAddCharacters(chars, out _);
            EditorUtility.SetDirty(fa);

            Color ink = new Color(0x14 / 255f, 0x0f / 255f, 0x1e / 255f, 1f);

            var outline = new Material(fa.material) { name = "Jersey10 Outline" };
            outline.EnableKeyword("OUTLINE_ON");
            outline.SetFloat("_OutlineWidth", 0.32f);
            outline.SetColor("_OutlineColor", ink);
            outline.SetFloat("_FaceDilate", 0.18f);
            outline.EnableKeyword("UNDERLAY_ON");
            outline.SetColor("_UnderlayColor", ink);
            outline.SetFloat("_UnderlayOffsetX", 0.0f);
            outline.SetFloat("_UnderlayOffsetY", -0.9f);
            outline.SetFloat("_UnderlayDilate", 0.5f);
            outline.SetFloat("_UnderlaySoftness", 0f);
            AssetDatabase.CreateAsset(outline, dir + "/Jersey10 Outline.mat");

            var shadow = new Material(fa.material) { name = "Jersey10 Shadow" };
            shadow.EnableKeyword("UNDERLAY_ON");
            shadow.SetColor("_UnderlayColor", new Color(ink.r, ink.g, ink.b, 0.85f));
            shadow.SetFloat("_UnderlayOffsetX", 0.0f);
            shadow.SetFloat("_UnderlayOffsetY", -0.8f);
            shadow.SetFloat("_UnderlayDilate", 0.1f);
            shadow.SetFloat("_UnderlaySoftness", 0f);
            AssetDatabase.CreateAsset(shadow, dir + "/Jersey10 Shadow.mat");

            AssetDatabase.SaveAssets();
            Debug.Log("[MidnightScratch] Baked Jersey10 SDF font asset + Outline/Shadow materials.");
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
            // GitHub Pages can't send Content-Encoding for prebuilt .gz files, so the loader unpacks them itself.
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.nameFilesAsHashes = true;   // a new deploy never mixes with cached old files
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.template = "PROJECT:MidnightScratch";
            PlayerSettings.stripEngineCode = true;
            bool splash = PlayerSettings.SplashScreen.show;
            PlayerSettings.SplashScreen.show = false;        // the page's loader hands straight over to the title screen
            try { RunBuild(BuildTarget.WebGL, BuildTargetGroup.WebGL, Path.Combine(BuildsRoot, "WebGL")); }
            finally { PlayerSettings.SplashScreen.show = splash; AssetDatabase.SaveAssets(); }
        }
    }
}
