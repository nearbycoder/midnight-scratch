using System;
using UnityEngine;

namespace MidnightScratch
{
    public enum InputDeviceMode
    {
        KeyboardMouse = 0,
        XboxGamepad = 1,
        Touch = 2
    }

    [Serializable]
    public class GameSettingsData
    {
        // Graphics Fidelity
        public int qualityLevel = 2;          // 0=Low, 1=Medium, 2=High, 3=Ultra
        public int resolutionIndex = 0;       // 0=1920x1080, 1=1600x900, 2=1280x720, 3=2560x1440
        public bool fullscreen = true;
        public bool vsync = true;
        public int targetFpsIndex = 1;        // 0=30, 1=60, 2=120, 3=Unlimited
        public int particleDensity = 2;       // 0=Low, 1=Med, 2=High, 3=Insane
        public float neonGlowIntensity = 0.85f;
        public bool foilShimmer = true;
        public float uiScale = 1.0f;

        // Audio
        public float masterVolume = 0.85f;
        public float musicVolume = 0.65f;
        public float sfxVolume = 0.85f;
        public float dialogueVolume = 0.75f;
        public bool muteAll = false;

        // Controls
        public float cursorSensitivity = 1.0f;
        public bool gamepadRumble = true;
        public bool holdToScratchGamepad = true;

        // Gameplay & Accessibility
        public float autoRevealThreshold = 0.65f; // 0.50 to 0.85
        public float screenShake = 0.85f;         // 0 to 1
        public float dialogueSpeed = 1.0f;        // 0.5 to 2.0
        public bool highContrastNumbers = false;
        public bool colorblindTags = false;
    }

    public class SettingsManager : MonoBehaviour
    {
        private const string PrefsKey = "MidnightScratch_Settings_v1";
        public GameSettingsData Data { get; private set; } = new GameSettingsData();
        public event Action OnSettingsChanged;

        public static readonly Vector2Int[] PresetResolutions = {
            new Vector2Int(1920, 1080),
            new Vector2Int(1600, 900),
            new Vector2Int(1280, 720),
            new Vector2Int(2560, 1440)
        };

        public static readonly int[] FpsOptions = { 30, 60, 120, -1 };

        private void Awake()
        {
            Load();
            ApplyAll();
        }

        public void Load()
        {
            if (PlayerPrefs.HasKey(PrefsKey))
            {
                try
                {
                    var loaded = JsonUtility.FromJson<GameSettingsData>(PlayerPrefs.GetString(PrefsKey));
                    if (loaded != null) Data = loaded;
                }
                catch
                {
                    Data = new GameSettingsData();
                }
            }
        }

        public void SaveAndApply()
        {
            PlayerPrefs.SetString(PrefsKey, JsonUtility.ToJson(Data));
            PlayerPrefs.Save();
            ApplyAll();
            OnSettingsChanged?.Invoke();
        }

        public void ApplyAll()
        {
            // Graphics
            int qCount = QualitySettings.names.Length;
            if (qCount > 0)
                QualitySettings.SetQualityLevel(Mathf.Clamp(Data.qualityLevel, 0, qCount - 1), true);

#if UNITY_WEBGL
            // Let the browser's requestAnimationFrame pace us; a fixed cap falls back to timers and stutters.
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
#else
            QualitySettings.vSyncCount = Data.vsync ? 1 : 0;
            int fpsIdx = Mathf.Clamp(Data.targetFpsIndex, 0, FpsOptions.Length - 1);
            Application.targetFrameRate = FpsOptions[fpsIdx];
#endif

#if UNITY_STANDALONE
            if (!Application.isBatchMode && !IsShowcaseCaptureArg())
            {
                int rIdx = Mathf.Clamp(Data.resolutionIndex, 0, PresetResolutions.Length - 1);
                var res = PresetResolutions[rIdx];
                Screen.SetResolution(res.x, res.y, Data.fullscreen);
            }
#endif
            AudioListener.volume = Data.muteAll ? 0f : Mathf.Clamp01(Data.masterVolume);
        }

        private static bool IsShowcaseCaptureArg()
        {
            foreach (var a in Environment.GetCommandLineArgs())
                if (a == "--showcase-capture") return true;
            return false;
        }

        public float EffectiveMusicVolume => Data.muteAll ? 0f : Data.masterVolume * Data.musicVolume;
        public float EffectiveSfxVolume => Data.muteAll ? 0f : Data.masterVolume * Data.sfxVolume;
        public float EffectiveDialogueVolume => Data.muteAll ? 0f : Data.masterVolume * Data.dialogueVolume;
        public float ParticleMultiplier => Data.particleDensity switch
        {
            0 => 0.35f,
            1 => 0.70f,
            2 => 1.0f,
            _ => 1.65f
        };
    }
}
