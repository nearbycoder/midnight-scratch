using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MidnightScratch
{
    /// <summary>
    /// Diegetic "Sal's Pocket Pager" Custom Settings Menu:
    ///   - GRAPHICS FIDELITY (Quality, Resolution, Fullscreen, VSync, FPS Cap, Particles, Neon Glow, Foil Shimmer, UI Scale)
    ///   - AUDIO (Master, Music, SFX, Dialogue Blips, Mute, Live Test Chime)
    ///   - CONTROLS (Live Device Detection + Full Xbox Controller Visual Reference Diagram + Touch/KB Reference + Rumble/Sensitivity)
    ///   - GAMEPLAY & ACCESSIBILITY (Auto-Reveal %, Screen Shake, Dialogue Speed, High-Contrast, Colorblind Tags, Save/Reset/Title)
    /// </summary>
    public class SettingsPagerUI : MonoBehaviour
    {
        public bool IsOpen => _rootObj != null && _rootObj.activeSelf;

        private GameObject _rootObj;
        private SettingsManager _settings;
        private AudioManager _audio;
        private InputRouter _input;
        private Action _onReturnTitle;
        private Action _onResetProgress;
        private Action _onSaveNow;

        private GameObject[] _tabPages;
        private Image[] _tabBtns;
        private TextMeshProUGUI _activeDeviceBadge;

        // Dynamic value labels
        private TextMeshProUGUI _qualVal, _resVal, _fsVal, _vsyncVal, _fpsVal, _partVal, _glowVal, _shimmerVal, _uiScaleVal;
        private TextMeshProUGUI _masterVal, _musicVal, _sfxVal, _voiceVal, _muteVal;
        private TextMeshProUGUI _sensVal, _rumbleVal;
        private TextMeshProUGUI _revealVal, _shakeVal, _dlgSpdVal, _hcVal, _cbVal;

        public void Build(
            Transform parent,
            SettingsManager settings,
            AudioManager audio,
            InputRouter input,
            Action onSaveNow,
            Action onReturnTitle,
            Action onResetProgress)
        {
            _settings = settings;
            _audio = audio;
            _input = input;
            _onSaveNow = onSaveNow;
            _onReturnTitle = onReturnTitle;
            _onResetProgress = onResetProgress;

            var dim = UIStyleHelper.CreatePanel("SettingsPagerModal", parent, new Color(0.01f, 0.03f, 0.04f, 0.86f));
            UIStyleHelper.Stretch(dim.rectTransform);
            _rootObj = dim.gameObject;

            // Hand-Illustrated Sticker-Bombed Translucent Lime-Green Sal's Pocket Pager!
            var pager = UIStyleHelper.CreateImage("PagerShellArt", dim.transform, "ui_pager_device", false, Color.white);
            pager.rectTransform.anchorMin = new Vector2(0.05f, 0.04f);
            pager.rectTransform.anchorMax = new Vector2(0.95f, 0.96f);
            pager.rectTransform.offsetMin = Vector2.zero;
            pager.rectTransform.offsetMax = Vector2.zero;

            // Inner LCD display area aligned cleanly inside the pager's recessed screen!
            var screen = UIStyleHelper.CreatePanel("PagerLCD", pager.transform, new Color(0.05f, 0.11f, 0.13f, 0.95f), UIStyleHelper.InkDark, 2f);
            screen.rectTransform.anchorMin = new Vector2(0.125f, 0.155f);
            screen.rectTransform.anchorMax = new Vector2(0.875f, 0.785f);
            screen.rectTransform.offsetMin = Vector2.zero;
            screen.rectTransform.offsetMax = Vector2.zero;

            // Header
            var hdr = UIStyleHelper.CreateText("Hdr", screen.transform, "SAL'S POCKET PAGER // CONFIG", 20, UIStyleHelper.NeonGreen, TextAlignmentOptions.MidlineLeft, FontStyles.Normal, true, true);
            hdr.rectTransform.anchorMin = new Vector2(0.03f, 0.90f);
            hdr.rectTransform.anchorMax = new Vector2(0.84f, 0.98f);
            hdr.rectTransform.offsetMin = Vector2.zero;
            hdr.rectTransform.offsetMax = Vector2.zero;

            var closeBtn = UIStyleHelper.CreateButton("CloseBtn", screen.transform, "DONE  [ESC / B]", new Color(0.75f, 0.20f, 0.28f), Color.white, 16, Close, UIStyleHelper.NeonGold);
            var crt = closeBtn.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(0.80f, 0.905f);
            crt.anchorMax = new Vector2(0.98f, 0.975f);
            crt.offsetMin = Vector2.zero;
            crt.offsetMax = Vector2.zero;

            // 4 Tab Buttons
            var tabBar = UIStyleHelper.CreateRect("Tabs", screen.transform);
            tabBar.anchorMin = new Vector2(0.03f, 0.81f);
            tabBar.anchorMax = new Vector2(0.97f, 0.885f);
            tabBar.offsetMin = Vector2.zero;
            tabBar.offsetMax = Vector2.zero;
            var hlg = tabBar.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 8;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;

            string[] tabNames = { "GRAPHICS FIDELITY", "AUDIO MIXER", "CONTROLS & XBOX", "GAMEPLAY & SAVE" };
            _tabBtns = new Image[4];
            _tabPages = new GameObject[4];
            for (int i = 0; i < 4; i++)
            {
                int idx = i;
                var b = UIStyleHelper.CreateButton($"Tab_{i}", tabBar, tabNames[i], new Color(0.12f, 0.18f, 0.24f), Color.white, 13, () => SelectTab(idx), UIStyleHelper.InkDark);
                _tabBtns[i] = b.GetComponent<Image>();
            }

            // Tab Content Container
            var bodyArea = UIStyleHelper.CreateRect("TabBody", screen.transform);
            bodyArea.anchorMin = new Vector2(0.03f, 0.03f);
            bodyArea.anchorMax = new Vector2(0.97f, 0.79f);
            bodyArea.offsetMin = Vector2.zero;
            bodyArea.offsetMax = Vector2.zero;

            _tabPages[0] = BuildGraphicsPage(bodyArea);
            _tabPages[1] = BuildAudioPage(bodyArea);
            _tabPages[2] = BuildControlsPage(bodyArea);
            _tabPages[3] = BuildGameplayPage(bodyArea);

            SelectTab(0);
            RefreshLabels();
            _rootObj.SetActive(false);
        }

        private GameObject CreateVerticalPage(Transform parent, string name, out Transform content)
        {
            var rt = UIStyleHelper.CreateRect(name, parent);
            UIStyleHelper.Stretch(rt);
            var vlg = rt.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 10;
            vlg.padding = new RectOffset(8, 8, 8, 8);
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandHeight = false;
            content = rt;
            return rt.gameObject;
        }

        private void AddCycleRow(Transform parent, string title, out TextMeshProUGUI valLabel, Action onCycle)
        {
            var row = UIStyleHelper.CreatePanel($"Row_{title}", parent, new Color(0.10f, 0.14f, 0.20f, 0.94f), UIStyleHelper.NeonCyan * 0.3f, 1f);
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = 52;

            var t = UIStyleHelper.CreateText("T", row.transform, title, 14, UIStyleHelper.CreamPaper, TextAlignmentOptions.MidlineLeft);
            t.rectTransform.anchorMin = new Vector2(0.03f, 0.05f);
            t.rectTransform.anchorMax = new Vector2(0.56f, 0.95f);
            t.rectTransform.offsetMin = Vector2.zero;
            t.rectTransform.offsetMax = Vector2.zero;

            var btn = UIStyleHelper.CreateButton("CycleBtn", row.transform, "...", new Color(0.16f, 0.36f, 0.44f), UIStyleHelper.NeonGold, 13, () => {
                onCycle?.Invoke();
                _settings.SaveAndApply();
                _audio?.PlaySfx("sfx_spot_pop", 0.65f);
                RefreshLabels();
            }, UIStyleHelper.NeonCyan);
            var brt = btn.GetComponent<RectTransform>();
            brt.anchorMin = new Vector2(0.58f, 0.12f);
            brt.anchorMax = new Vector2(0.97f, 0.88f);
            brt.offsetMin = Vector2.zero;
            brt.offsetMax = Vector2.zero;
            valLabel = btn.GetComponentInChildren<TextMeshProUGUI>();
        }

        private void AddSliderRow(Transform parent, string title, float min, float max, float initial, out TextMeshProUGUI valLabel, Action<float> onChanged)
        {
            var row = UIStyleHelper.CreatePanel($"Slider_{title}", parent, new Color(0.10f, 0.14f, 0.20f, 0.94f), UIStyleHelper.NeonCyan * 0.3f, 1f);
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = 52;

            var t = UIStyleHelper.CreateText("T", row.transform, title, 14, UIStyleHelper.CreamPaper, TextAlignmentOptions.MidlineLeft);
            t.rectTransform.anchorMin = new Vector2(0.03f, 0.05f);
            t.rectTransform.anchorMax = new Vector2(0.46f, 0.95f);
            t.rectTransform.offsetMin = Vector2.zero;
            t.rectTransform.offsetMax = Vector2.zero;

            var v = UIStyleHelper.CreateText("Val", row.transform, "", 17, UIStyleHelper.NeonGold, TextAlignmentOptions.MidlineRight);
            v.rectTransform.anchorMin = new Vector2(0.84f, 0.05f);
            v.rectTransform.anchorMax = new Vector2(0.97f, 0.95f);
            v.rectTransform.offsetMin = Vector2.zero;
            v.rectTransform.offsetMax = Vector2.zero;
            valLabel = v;

            var sl = UIStyleHelper.CreateSlider("Sl", row.transform, min, max, initial, x => {
                onChanged?.Invoke(x);
                _settings.SaveAndApply();
                RefreshLabels();
            });
            var srt = sl.GetComponent<RectTransform>();
            srt.anchorMin = new Vector2(0.47f, 0.20f);
            srt.anchorMax = new Vector2(0.83f, 0.80f);
            srt.offsetMin = Vector2.zero;
            srt.offsetMax = Vector2.zero;
        }

        private GameObject BuildGraphicsPage(Transform parent)
        {
            var page = CreateVerticalPage(parent, "GraphicsPage", out Transform c);
            AddCycleRow(c, "Graphics Quality Preset", out _qualVal, () => _settings.Data.qualityLevel = (_settings.Data.qualityLevel + 1) % 4);
            AddCycleRow(c, "Display Resolution (Desktop)", out _resVal, () => _settings.Data.resolutionIndex = (_settings.Data.resolutionIndex + 1) % SettingsManager.PresetResolutions.Length);
            AddCycleRow(c, "Display Mode", out _fsVal, () => _settings.Data.fullscreen = !_settings.Data.fullscreen);
            AddCycleRow(c, "VSync", out _vsyncVal, () => _settings.Data.vsync = !_settings.Data.vsync);
            AddCycleRow(c, "Target Frame Rate", out _fpsVal, () => _settings.Data.targetFpsIndex = (_settings.Data.targetFpsIndex + 1) % SettingsManager.FpsOptions.Length);
            AddCycleRow(c, "Foil & Confetti Particle Density", out _partVal, () => _settings.Data.particleDensity = (_settings.Data.particleDensity + 1) % 4);
            AddCycleRow(c, "Holographic Foil Shimmer", out _shimmerVal, () => _settings.Data.foilShimmer = !_settings.Data.foilShimmer);
            AddSliderRow(c, "Neon Ambience Glow", 0f, 1f, _settings.Data.neonGlowIntensity, out _glowVal, v => _settings.Data.neonGlowIntensity = v);
            AddSliderRow(c, "UI Scale", 0.85f, 1.15f, _settings.Data.uiScale, out _uiScaleVal, v => _settings.Data.uiScale = v);
            return page;
        }

        private GameObject BuildAudioPage(Transform parent)
        {
            var page = CreateVerticalPage(parent, "AudioPage", out Transform c);
            AddSliderRow(c, "Master Volume", 0f, 1f, _settings.Data.masterVolume, out _masterVal, v => _settings.Data.masterVolume = v);
            AddSliderRow(c, "Midnight Soundtrack (Music)", 0f, 1f, _settings.Data.musicVolume, out _musicVal, v => _settings.Data.musicVolume = v);
            AddSliderRow(c, "Foil Scratch & Cash SFX", 0f, 1f, _settings.Data.sfxVolume, out _sfxVal, v => _settings.Data.sfxVolume = v);
            AddSliderRow(c, "Character Dialogue Blips", 0f, 1f, _settings.Data.dialogueVolume, out _voiceVal, v => _settings.Data.dialogueVolume = v);
            AddCycleRow(c, "Mute All Audio", out _muteVal, () => _settings.Data.muteAll = !_settings.Data.muteAll);

            var testBtn = UIStyleHelper.CreateButton("TestAudio", c, "♪ TEST AUDIO (BIG PRIZE CHIME + DOOR DING-DONG)", new Color(0.16f, 0.52f, 0.34f), Color.white, 19, () => {
                _audio?.PlaySfx("sfx_big_prize", 0.9f);
            }, UIStyleHelper.NeonGold);
            testBtn.gameObject.AddComponent<LayoutElement>().preferredHeight = 56;
            return page;
        }

        private GameObject BuildControlsPage(Transform parent)
        {
            var page = UIStyleHelper.CreateRect("ControlsPage", parent);
            UIStyleHelper.Stretch(page);

            // Top Active Input Detection Banner
            var badgeBg = UIStyleHelper.CreatePanel("ActiveDeviceBg", page, new Color(0.09f, 0.18f, 0.22f, 0.96f), UIStyleHelper.NeonGreen, 2f);
            badgeBg.rectTransform.anchorMin = new Vector2(0.01f, 0.87f);
            badgeBg.rectTransform.anchorMax = new Vector2(0.99f, 0.99f);
            badgeBg.rectTransform.offsetMin = Vector2.zero;
            badgeBg.rectTransform.offsetMax = Vector2.zero;
            _activeDeviceBadge = UIStyleHelper.CreateText("DevTxt", badgeBg.transform, "ACTIVE INPUT: KEYBOARD & MOUSE  (HOT-SWAP XBOX GAMEPAD OR TOUCH ANYTIME!)", 17, UIStyleHelper.NeonGreen);
            UIStyleHelper.Stretch(_activeDeviceBadge.rectTransform, 10, 2, 10, 2);

            // Left Half: Xbox Controller Visual Reference Diagram!
            var xboxBox = UIStyleHelper.CreatePanel("XboxDiagramBox", page, new Color(0.06f, 0.08f, 0.12f, 0.98f), UIStyleHelper.NeonCyan, 2f);
            xboxBox.rectTransform.anchorMin = new Vector2(0.01f, 0.22f);
            xboxBox.rectTransform.anchorMax = new Vector2(0.62f, 0.85f);
            xboxBox.rectTransform.offsetMin = Vector2.zero;
            xboxBox.rectTransform.offsetMax = Vector2.zero;

            var xboxArt = UIStyleHelper.CreateRect("XboxArt", xboxBox.transform);
            xboxArt.anchorMin = new Vector2(0.08f, 0.16f);
            xboxArt.anchorMax = new Vector2(0.92f, 0.84f);
            xboxArt.offsetMin = Vector2.zero;
            xboxArt.offsetMax = Vector2.zero;
            var img = xboxArt.gameObject.AddComponent<Image>();
            img.sprite = UIStyleHelper.LoadArt("ui_xbox_controller");
            img.preserveAspect = true;

            var xHdr = UIStyleHelper.CreateText("XHdr", xboxBox.transform, "XBOX CONTROLLER LAYOUT", 18, UIStyleHelper.NeonGold);
            xHdr.rectTransform.anchorMin = new Vector2(0.02f, 0.86f);
            xHdr.rectTransform.anchorMax = new Vector2(0.98f, 0.98f);
            xHdr.rectTransform.offsetMin = Vector2.zero;
            xHdr.rectTransform.offsetMax = Vector2.zero;

            // Clean Xbox Callout Legend inside bottom of diagram box
            var xLeg = UIStyleHelper.CreateText("XLeg", xboxBox.transform,
                "<color=#38E8FA>LS/RS:</color> WALK & AIM  <color=#53FF9A>RT/A:</color> SCRATCH  <color=#FFD133>X:</color> BUY  <color=#FF4FD8>Y:</color> MAGNET\n" +
                "<color=#38E8FA>LB/RB:</color> SWITCH VIEW  <color=#FFD133>VIEW:</color> ALMANAC  <color=#FF4FD8>MENU:</color> PAGER",
                11, Color.white);
            xLeg.rectTransform.anchorMin = new Vector2(0.02f, 0.02f);
            xLeg.rectTransform.anchorMax = new Vector2(0.98f, 0.20f);
            xLeg.rectTransform.offsetMin = Vector2.zero;
            xLeg.rectTransform.offsetMax = Vector2.zero;

            // Right Half: Keyboard/Mouse + Touch Reference
            var kbBox = UIStyleHelper.CreatePanel("KbTouchBox", page, new Color(0.08f, 0.11f, 0.16f, 0.96f), UIStyleHelper.NeonPink * 0.7f, 2f);
            kbBox.rectTransform.anchorMin = new Vector2(0.64f, 0.22f);
            kbBox.rectTransform.anchorMax = new Vector2(0.99f, 0.85f);
            kbBox.rectTransform.offsetMin = Vector2.zero;
            kbBox.rectTransform.offsetMax = Vector2.zero;

            var kbTxt = UIStyleHelper.CreateText("KbTxt", kbBox.transform,
                "<color=#FFD133>MOUSE & KEYBOARD</color>\n" +
                "- DRAG CLICK: SCRATCH FOIL\n" +
                "- A / D: WALK GAS STATION\n" +
                "- E / SPACE: INTERACT\n" +
                "- TAB: FLOOR / COUNTER\n" +
                "- R: BUY CARD  |  Q: MAGNET\n" +
                "- B: ALMANAC  |  ESC: PAGER\n\n" +
                "<color=#38E8FA>TOUCH (ANDROID / iOS)</color>\n" +
                "- DRAG FINGER: SCRATCH FOIL\n" +
                "- TAP PROPS: COYOTE & TIP JAR",
                11, UIStyleHelper.CreamPaper, TextAlignmentOptions.TopLeft, FontStyles.Normal);
            UIStyleHelper.Stretch(kbTxt.rectTransform, 14, 10, 14, 10);

            // Bottom Control Tuning Rows
            var bot = UIStyleHelper.CreateRect("CtrlTuners", page);
            bot.anchorMin = new Vector2(0.01f, 0.01f);
            bot.anchorMax = new Vector2(0.99f, 0.20f);
            bot.offsetMin = Vector2.zero;
            bot.offsetMax = Vector2.zero;
            var vlg = bot.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 6;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandHeight = true;

            AddSliderRow(bot, "Gamepad Stick Cursor Sensitivity", 0.5f, 2.0f, _settings.Data.cursorSensitivity, out _sensVal, v => _settings.Data.cursorSensitivity = v);
            AddCycleRow(bot, "Xbox Gamepad Haptic Rumble", out _rumbleVal, () => _settings.Data.gamepadRumble = !_settings.Data.gamepadRumble);

            return page.gameObject;
        }

        private GameObject BuildGameplayPage(Transform parent)
        {
            var page = CreateVerticalPage(parent, "GameplayPage", out Transform c);
            AddSliderRow(c, "Auto-Reveal Foil Snap Threshold", 0.50f, 0.85f, _settings.Data.autoRevealThreshold, out _revealVal, v => _settings.Data.autoRevealThreshold = v);
            AddSliderRow(c, "Prize Screen Shake Intensity", 0f, 1f, _settings.Data.screenShake, out _shakeVal, v => _settings.Data.screenShake = v);
            AddSliderRow(c, "Dialogue Typewriter Speed", 0.5f, 2.0f, _settings.Data.dialogueSpeed, out _dlgSpdVal, v => _settings.Data.dialogueSpeed = v);
            AddCycleRow(c, "High-Contrast Cash Numbers", out _hcVal, () => _settings.Data.highContrastNumbers = !_settings.Data.highContrastNumbers);
            AddCycleRow(c, "Colorblind Symbol Tags ([JP], [-])", out _cbVal, () => _settings.Data.colorblindTags = !_settings.Data.colorblindTags);

            var actionRow = UIStyleHelper.CreateRect("SaveActions", c);
            actionRow.gameObject.AddComponent<LayoutElement>().preferredHeight = 56;
            var hlg = actionRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 12;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;

            UIStyleHelper.CreateButton("SaveBtn", actionRow, "SAVE GAME NOW", new Color(0.14f, 0.56f, 0.34f), Color.white, 17, () => {
                _onSaveNow?.Invoke();
                _audio?.PlaySfx("sfx_upgrade", 0.85f);
            }, UIStyleHelper.NeonGreen);

            UIStyleHelper.CreateButton("TitleBtn", actionRow, "TITLE SCREEN", new Color(0.20f, 0.32f, 0.48f), Color.white, 17, () => {
                Close();
                _onReturnTitle?.Invoke();
            }, UIStyleHelper.NeonCyan);

            UIStyleHelper.CreateButton("ResetBtn", actionRow, "RESET SAVE PROGRESS", new Color(0.66f, 0.14f, 0.20f), Color.white, 16, () => {
                Close();
                _onResetProgress?.Invoke();
            }, UIStyleHelper.DangerRed);

            return page;
        }

        public void SelectTab(int idx)
        {
            for (int i = 0; i < _tabPages.Length; i++)
            {
                _tabPages[i].SetActive(i == idx);
                _tabBtns[i].color = i == idx ? new Color(0.14f, 0.52f, 0.36f) : new Color(0.12f, 0.16f, 0.22f);
            }
            RefreshLabels();
        }

        public void Open()
        {
            RefreshLabels();
            _rootObj.SetActive(true);
        }

        public void Close()
        {
            _rootObj.SetActive(false);
        }

        public void RefreshLabels()
        {
            if (_settings == null) return;
            var d = _settings.Data;

            string[] qNames = { "LOW (Battery)", "MEDIUM", "HIGH", "ULTRA (Neon Max)" };
            string[] pNames = { "LOW (35%)", "MEDIUM (70%)", "HIGH (100%)", "INSANE (165%)" };
            int fps = SettingsManager.FpsOptions[Mathf.Clamp(d.targetFpsIndex, 0, SettingsManager.FpsOptions.Length - 1)];
            var res = SettingsManager.PresetResolutions[Mathf.Clamp(d.resolutionIndex, 0, SettingsManager.PresetResolutions.Length - 1)];

            if (_qualVal != null) _qualVal.text = qNames[Mathf.Clamp(d.qualityLevel, 0, 3)];
            if (_resVal != null) _resVal.text = $"{res.x} x {res.y}";
            if (_fsVal != null) _fsVal.text = d.fullscreen ? "FULLSCREEN" : "WINDOWED";
            if (_vsyncVal != null) _vsyncVal.text = d.vsync ? "ON" : "OFF";
            if (_fpsVal != null) _fpsVal.text = fps < 0 ? "UNLIMITED" : $"{fps} FPS";
            if (_partVal != null) _partVal.text = pNames[Mathf.Clamp(d.particleDensity, 0, 3)];
            if (_shimmerVal != null) _shimmerVal.text = d.foilShimmer ? "ON (RAINBOW HOLO)" : "OFF";
            if (_glowVal != null) _glowVal.text = $"{d.neonGlowIntensity * 100:0}%";
            if (_uiScaleVal != null) _uiScaleVal.text = $"{d.uiScale * 100:0}%";

            if (_masterVal != null) _masterVal.text = $"{d.masterVolume * 100:0}%";
            if (_musicVal != null) _musicVal.text = $"{d.musicVolume * 100:0}%";
            if (_sfxVal != null) _sfxVal.text = $"{d.sfxVolume * 100:0}%";
            if (_voiceVal != null) _voiceVal.text = $"{d.dialogueVolume * 100:0}%";
            if (_muteVal != null) _muteVal.text = d.muteAll ? "MUTED" : "ACTIVE";

            if (_sensVal != null) _sensVal.text = $"{d.cursorSensitivity:0.0}x";
            if (_rumbleVal != null) _rumbleVal.text = d.gamepadRumble ? "ON" : "OFF";

            if (_revealVal != null) _revealVal.text = $"{d.autoRevealThreshold * 100:0}%";
            if (_shakeVal != null) _shakeVal.text = $"{d.screenShake * 100:0}%";
            if (_dlgSpdVal != null) _dlgSpdVal.text = $"{d.dialogueSpeed:0.0}x";
            if (_hcVal != null) _hcVal.text = d.highContrastNumbers ? "ON" : "OFF";
            if (_cbVal != null) _cbVal.text = d.colorblindTags ? "ON" : "OFF";

            if (_activeDeviceBadge != null && _input != null)
            {
                string dev = _input.ActiveMode switch
                {
                    InputDeviceMode.XboxGamepad => "XBOX GAMEPAD DETECTED",
                    InputDeviceMode.Touch => "TOUCHSCREEN CONTROLS ACTIVE",
                    _ => "MOUSE & KEYBOARD ACTIVE"
                };
                _activeDeviceBadge.text = $"● {dev}  —  SEAMLESS HOT-SWAP SUPPORTED";
            }
        }
    }
}
