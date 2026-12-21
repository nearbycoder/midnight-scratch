using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MidnightScratch
{
    /// <summary>
    /// Settings: a pinned paper sheet with binder tabs (Graphics / Audio / Controls / Game).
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

        const float SheetW = 400f, SheetH = 236f;
        const float RowH = 18f;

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

            var dim = UIStyleHelper.CreatePanel("SettingsModal", parent, Pal.A(Pal.Ink, 0.93f));
            UIStyleHelper.Stretch(dim.rectTransform);
            dim.raycastTarget = true;
            _rootObj = dim.gameObject;

            // Binder tabs sit on top of a big pinned paper sheet.
            string[] tabNames = { "Graphics", "Audio", "Controls", "Game" };
            _tabBtns = new Image[4];
            _tabPages = new GameObject[4];
            float tx = 46;
            for (int i = 0; i < 4; i++)
            {
                int idx = i;
                var tab = UIStyleHelper.CreateImage($"Tab_{i}", dim.transform, "ui_tab_off", false);
                tab.type = Image.Type.Sliced;
                UIStyleHelper.Place(tab.rectTransform, tx, 12, 66, 18, Anc.C);
                var b = tab.gameObject.AddComponent<Button>();
                b.transition = Selectable.Transition.None;
                b.onClick.AddListener(() => { _audio?.PlaySfx("sfx_spot_pop", 0.6f); SelectTab(idx); });
                var t = UIStyleHelper.CreateText("Lbl", tab.transform, tabNames[i], 40, Pal.Ink, TextAlignmentOptions.Center);
                UIStyleHelper.Inset(t.rectTransform, 2, 1, 2, 3);
                _tabBtns[i] = tab;
                tx += 68;
            }

            var sheet = UIStyleHelper.Slice("Sheet", dim.transform, "ui_paper");
            UIStyleHelper.Place(sheet.rectTransform, 40, 28, SheetW, SheetH, Anc.C);
            var pinL = UIStyleHelper.Pix("PinL", sheet.transform, "ui_pin_red");
            UIStyleHelper.PlaceIn(pinL.rectTransform, 8, 4, pinL.rectTransform.sizeDelta.x / 4, pinL.rectTransform.sizeDelta.y / 4);
            var pinR = UIStyleHelper.Pix("PinR", sheet.transform, "ui_pin_teal");
            UIStyleHelper.PlaceIn(pinR.rectTransform, SheetW - 16, 4, pinR.rectTransform.sizeDelta.x / 4, pinR.rectTransform.sizeDelta.y / 4);

            var closeBtn = UIStyleHelper.Btn("CloseBtn", dim.transform, "Done", "red", 40, Close);
            UIStyleHelper.Place(closeBtn.GetComponent<RectTransform>(), 366, 10, 74, 20, Anc.C);
            _closeLbl = closeBtn.GetComponentInChildren<TextMeshProUGUI>();

            var body = UIStyleHelper.CreateRect("Body", sheet.transform);
            UIStyleHelper.PlaceIn(body, 14, 12, SheetW - 28, SheetH - 22);

            _tabPages[0] = BuildGraphicsPage(body);
            _tabPages[1] = BuildAudioPage(body);
            _tabPages[2] = BuildControlsPage(body);
            _tabPages[3] = BuildGameplayPage(body);

            SelectTab(0);
            RefreshLabels();
            _rootObj.SetActive(false);
        }

        private TextMeshProUGUI _closeLbl;
        private float _y;

        private RectTransform NewPage(Transform parent, string name)
        {
            var rt = UIStyleHelper.CreateRect(name, parent);
            UIStyleHelper.Stretch(rt);
            _y = 0;
            return rt;
        }

        private void RowRule(Transform page)
        {
            var rule = UIStyleHelper.CreatePanel("Rule", page, Pal.Paper1);
            UIStyleHelper.PlaceIn(rule.rectTransform, 0, _y + RowH - 2, SheetW - 28, 1);
            rule.raycastTarget = false;
        }

        private void AddCycleRow(Transform page, string title, out TextMeshProUGUI valLabel, Action onCycle)
        {
            UIStyleHelper.Label(page, title, 2, _y + 1, 220, 13, 40, Pal.Ink);
            var btn = UIStyleHelper.Btn("Cycle", page, "...", "blue", 40, () => {
                onCycle?.Invoke();
                _settings.SaveAndApply();
                _audio?.PlaySfx("sfx_spot_pop", 0.65f);
                RefreshLabels();
            });
            UIStyleHelper.PlaceIn(btn.GetComponent<RectTransform>(), 236, _y, 136, 16);
            valLabel = btn.GetComponentInChildren<TextMeshProUGUI>();
            RowRule(page);
            _y += RowH;
        }

        private void AddSliderRow(Transform page, string title, float min, float max, float initial, out TextMeshProUGUI valLabel, Action<float> onChanged)
        {
            UIStyleHelper.Label(page, title, 2, _y + 1, 220, 13, 40, Pal.Ink);
            var sl = UIStyleHelper.CreateSlider("Slider", page, min, max, initial, x => {
                onChanged?.Invoke(x);
                _settings.SaveAndApply();
                RefreshLabels();
            });
            UIStyleHelper.PlaceIn(sl.GetComponent<RectTransform>(), 236, _y + 2, 100, 12);
            valLabel = UIStyleHelper.Label(page, "", 338, _y + 1, 34, 13, 40, Pal.Wood1, TextAlignmentOptions.MidlineRight);
            RowRule(page);
            _y += RowH;
        }

        private GameObject BuildGraphicsPage(Transform parent)
        {
            var c = NewPage(parent, "GraphicsPage");
            AddCycleRow(c, "Quality preset", out _qualVal, () => _settings.Data.qualityLevel = (_settings.Data.qualityLevel + 1) % 4);
#if UNITY_WEBGL
            // The browser owns resolution and frame pacing, so only offer what works there.
            if (WebBridge.CanFullscreen)
                AddCycleRow(c, "Display mode", out _fsVal, WebBridge.ToggleFullscreen);
#else
            AddCycleRow(c, "Resolution", out _resVal, () => _settings.Data.resolutionIndex = (_settings.Data.resolutionIndex + 1) % SettingsManager.PresetResolutions.Length);
            AddCycleRow(c, "Display mode", out _fsVal, () => _settings.Data.fullscreen = !_settings.Data.fullscreen);
            AddCycleRow(c, "VSync", out _vsyncVal, () => _settings.Data.vsync = !_settings.Data.vsync);
            AddCycleRow(c, "Frame rate cap", out _fpsVal, () => _settings.Data.targetFpsIndex = (_settings.Data.targetFpsIndex + 1) % SettingsManager.FpsOptions.Length);
#endif
            AddCycleRow(c, "Confetti & foil flakes", out _partVal, () => _settings.Data.particleDensity = (_settings.Data.particleDensity + 1) % 4);
            AddCycleRow(c, "Holo foil shimmer", out _shimmerVal, () => _settings.Data.foilShimmer = !_settings.Data.foilShimmer);
            AddSliderRow(c, "Lamp glow", 0f, 1f, _settings.Data.neonGlowIntensity, out _glowVal, v => _settings.Data.neonGlowIntensity = v);
            AddSliderRow(c, "UI scale", 0.85f, 1.15f, _settings.Data.uiScale, out _uiScaleVal, v => _settings.Data.uiScale = v);
            return c.gameObject;
        }

        private GameObject BuildAudioPage(Transform parent)
        {
            var c = NewPage(parent, "AudioPage");
            AddSliderRow(c, "Master volume", 0f, 1f, _settings.Data.masterVolume, out _masterVal, v => _settings.Data.masterVolume = v);
            AddSliderRow(c, "Music", 0f, 1f, _settings.Data.musicVolume, out _musicVal, v => _settings.Data.musicVolume = v);
            AddSliderRow(c, "Scratch & cash sounds", 0f, 1f, _settings.Data.sfxVolume, out _sfxVal, v => _settings.Data.sfxVolume = v);
            AddSliderRow(c, "Dialogue blips", 0f, 1f, _settings.Data.dialogueVolume, out _voiceVal, v => _settings.Data.dialogueVolume = v);
            AddCycleRow(c, "Mute everything", out _muteVal, () => _settings.Data.muteAll = !_settings.Data.muteAll);

            _y += 6;
            var testBtn = UIStyleHelper.Btn("TestAudio", c, "Ring the prize bell", "gold", 40, () => _audio?.PlaySfx("sfx_big_prize", 0.9f));
            UIStyleHelper.PlaceIn(testBtn.GetComponent<RectTransform>(), 236, _y, 136, 20);
            var bell = UIStyleHelper.Pix("Bell", c, "sym_bell");
            UIStyleHelper.PlaceIn(bell.rectTransform, 212, _y + 2, 16, 16);
            return c.gameObject;
        }

        private GameObject BuildControlsPage(Transform parent)
        {
            var c = NewPage(parent, "ControlsPage");

            var badge = UIStyleHelper.Slice("DeviceBadge", c, "ui_btn_ink");
            UIStyleHelper.PlaceIn(badge.rectTransform, 0, 0, SheetW - 28, 16);
            _activeDeviceBadge = UIStyleHelper.Label(badge.transform, "", 6, 2, SheetW - 40, 11, 40, Pal.Lime2, TextAlignmentOptions.Center);

            var pad = UIStyleHelper.Pix("Gamepad", c, "ui_gamepad");
            UIStyleHelper.PlaceIn(pad.rectTransform, 0, 20, 160, 100);

            string g = "#" + ColorUtility.ToHtmlStringRGB(Pal.Gold1);
            string pk = "#" + ColorUtility.ToHtmlStringRGB(Pal.Pink1);
            string tl = "#" + ColorUtility.ToHtmlStringRGB(Pal.Teal1);
            TextMeshProUGUI Legend(string txt, float x, float y, float w, float h)
            {
                var t = UIStyleHelper.Label(c, txt, x, y, w, h, 40, Pal.Ink2, TextAlignmentOptions.TopLeft);
                t.lineSpacing = -14;
                return t;
            }
            Legend($"<color={tl}>Sticks</color> walk, aim\n<color={g}>A / RT</color> scratch\n<color={g}>X</color> buy  <color={g}>Y</color> magnet\n<color={pk}>LB RB</color> switch view\n<color={pk}>View</color> almanac", 4, 122, 176, 52);
            Legend($"<color={g}>Mouse & keyboard</color>\nDrag  scratch the foil\nA / D  walk\nE / Space  interact\nTab  station / counter\nR  buy   Q  magnet\nB  almanac   Esc  menu", 188, 22, 184, 72);
            Legend($"<color={tl}>Touch</color>\nDrag a finger to scratch\nTap props to poke them", 188, 100, 184, 32);

            _y = 178;
            AddSliderRow(c, "Stick cursor speed", 0.5f, 2.0f, _settings.Data.cursorSensitivity, out _sensVal, v => _settings.Data.cursorSensitivity = v);
#if !UNITY_WEBGL  // browsers expose no motor control through the Input System
            AddCycleRow(c, "Rumble", out _rumbleVal, () => _settings.Data.gamepadRumble = !_settings.Data.gamepadRumble);
#endif
            return c.gameObject;
        }

        private GameObject BuildGameplayPage(Transform parent)
        {
            var c = NewPage(parent, "GameplayPage");
            AddSliderRow(c, "Auto-reveal at", 0.50f, 0.85f, _settings.Data.autoRevealThreshold, out _revealVal, v => _settings.Data.autoRevealThreshold = v);
            AddSliderRow(c, "Screen shake", 0f, 1f, _settings.Data.screenShake, out _shakeVal, v => _settings.Data.screenShake = v);
            AddSliderRow(c, "Dialogue speed", 0.5f, 2.0f, _settings.Data.dialogueSpeed, out _dlgSpdVal, v => _settings.Data.dialogueSpeed = v);
            AddCycleRow(c, "High-contrast cash", out _hcVal, () => _settings.Data.highContrastNumbers = !_settings.Data.highContrastNumbers);
            AddCycleRow(c, "Colorblind symbol tags", out _cbVal, () => _settings.Data.colorblindTags = !_settings.Data.colorblindTags);

            _y += 10;
            var save = UIStyleHelper.Btn("SaveBtn", c, "Save now", "lime", 40, () => {
                _onSaveNow?.Invoke();
                _audio?.PlaySfx("sfx_upgrade", 0.85f);
            });
            UIStyleHelper.PlaceIn(save.GetComponent<RectTransform>(), 0, _y, 118, 20);
            var title = UIStyleHelper.Btn("TitleBtn", c, "Title screen", "blue", 40, () => { Close(); _onReturnTitle?.Invoke(); });
            UIStyleHelper.PlaceIn(title.GetComponent<RectTransform>(), 127, _y, 118, 20);
            var reset = UIStyleHelper.Btn("ResetBtn", c, "Reset save", "red", 40, () => { Close(); _onResetProgress?.Invoke(); });
            UIStyleHelper.PlaceIn(reset.GetComponent<RectTransform>(), 254, _y, 118, 20);
            return c.gameObject;
        }

        public void SelectTab(int idx)
        {
            for (int i = 0; i < _tabPages.Length; i++)
            {
                _tabPages[i].SetActive(i == idx);
                _tabBtns[i].sprite = UIStyleHelper.LoadArt(i == idx ? "ui_tab_on" : "ui_tab_off");
            }
            RefreshLabels();
        }

#if UNITY_WEBGL
        private bool _wasFullscreen;
        private void Update()
        {
            // Fullscreen changes land asynchronously (and Esc can end it), so watch for them while open
            if (!IsOpen || WebBridge.IsFullscreen == _wasFullscreen) return;
            _wasFullscreen = !_wasFullscreen;
            RefreshLabels();
        }
#endif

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

            string[] qNames = { "Low", "Medium", "High", "Ultra" };
            string[] pNames = { "A few", "Some", "Lots", "Way too many" };
            int fps = SettingsManager.FpsOptions[Mathf.Clamp(d.targetFpsIndex, 0, SettingsManager.FpsOptions.Length - 1)];
            var res = SettingsManager.PresetResolutions[Mathf.Clamp(d.resolutionIndex, 0, SettingsManager.PresetResolutions.Length - 1)];

            if (_qualVal != null) _qualVal.text = qNames[Mathf.Clamp(d.qualityLevel, 0, 3)];
            if (_resVal != null) _resVal.text = $"{res.x} x {res.y}";
            if (_fsVal != null) _fsVal.text = (WebBridge.IsWeb ? WebBridge.IsFullscreen : d.fullscreen) ? "Fullscreen" : "Windowed";
            if (_vsyncVal != null) _vsyncVal.text = d.vsync ? "On" : "Off";
            if (_fpsVal != null) _fpsVal.text = fps < 0 ? "Unlimited" : $"{fps} fps";
            if (_partVal != null) _partVal.text = pNames[Mathf.Clamp(d.particleDensity, 0, 3)];
            if (_shimmerVal != null) _shimmerVal.text = d.foilShimmer ? "On" : "Off";
            if (_glowVal != null) _glowVal.text = $"{d.neonGlowIntensity * 100:0}%";
            if (_uiScaleVal != null) _uiScaleVal.text = $"{d.uiScale * 100:0}%";

            if (_masterVal != null) _masterVal.text = $"{d.masterVolume * 100:0}%";
            if (_musicVal != null) _musicVal.text = $"{d.musicVolume * 100:0}%";
            if (_sfxVal != null) _sfxVal.text = $"{d.sfxVolume * 100:0}%";
            if (_voiceVal != null) _voiceVal.text = $"{d.dialogueVolume * 100:0}%";
            if (_muteVal != null) _muteVal.text = d.muteAll ? "Muted" : "Off";

            if (_sensVal != null) _sensVal.text = $"{d.cursorSensitivity:0.0}x";
            if (_rumbleVal != null) _rumbleVal.text = d.gamepadRumble ? "On" : "Off";

            if (_revealVal != null) _revealVal.text = $"{d.autoRevealThreshold * 100:0}%";
            if (_shakeVal != null) _shakeVal.text = $"{d.screenShake * 100:0}%";
            if (_dlgSpdVal != null) _dlgSpdVal.text = $"{d.dialogueSpeed:0.0}x";
            if (_hcVal != null) _hcVal.text = d.highContrastNumbers ? "On" : "Off";
            if (_cbVal != null) _cbVal.text = d.colorblindTags ? "On" : "Off";

            if (_activeDeviceBadge != null && _input != null)
            {
                _activeDeviceBadge.text = _input.ActiveMode switch
                {
                    InputDeviceMode.XboxGamepad => "Gamepad connected - plug in, play, swap anytime",
                    InputDeviceMode.Touch => "Touch controls active",
                    _ => "Mouse & keyboard active - grab a gamepad anytime"
                };
            }
            if (_closeLbl != null && _input != null)
                _closeLbl.text = _input.GetPromptLabel("Done", "Done (B)", "Done");
        }
    }
}
