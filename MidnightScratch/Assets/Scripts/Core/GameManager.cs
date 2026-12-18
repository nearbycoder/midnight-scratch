using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace MidnightScratch
{
    public enum ActiveGameView
    {
        GasStationFloor,
        ScratchCounter
    }

    /// <summary>
    /// Master bootstrap & runtime orchestrator for MIDNIGHT SCRATCH: ROUTE 66 FUEL & FORTUNE.
    /// Builds the complete responsive 1920x1080 Canvas UI, manages Story Acts 1-6,
    /// switches seamlessly between the walkable Gas Station Floor and Tactile Scratch Counter,
    /// handles Auto-Save, and wires Xbox / Touch / Mouse+KB controls + Settings Pager.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public GameConfigData Config { get; private set; }
        public GameStateData State { get; private set; }
        public ScratchEngine Engine { get; private set; }
        public SettingsManager Settings { get; private set; }
        public AudioManager Audio { get; private set; }
        public InputRouter Input { get; private set; }

        public GasStationFloorController FloorController { get; private set; }
        public CounterTabletopController CounterController { get; private set; }
        public AlmanacModalUI AlmanacUI { get; private set; }
        public SettingsPagerUI SettingsUI { get; private set; }
        public DialogueAndJuiceUI DialogueUI { get; private set; }

        public ActiveGameView CurrentView { get; private set; } = ActiveGameView.GasStationFloor;

        private Canvas _canvas;
        private CanvasScaler _scaler;
        private RectTransform _worldShakeLayer;
        private TextMeshProUGUI _actTitleText;
        private TextMeshProUGUI _actObjectiveText;
        private Image _actProgressFill;
        private TextMeshProUGUI _inputPillText;
        private TextMeshProUGUI _toggleViewBtnText;
        private float _autoSaveTimer;

        private void Awake()
        {
            Debug.Log("[MidnightScratch] GameManager.Awake starting!");
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            Application.runInBackground = true;
            Bootstrap();
            Debug.Log("[MidnightScratch] GameManager.Awake completed!");
        }

        public void Bootstrap()
        {
            // 1. Load Master Config JSON
            var ta = Resources.Load<TextAsset>("Data/game_config");
            if (ta == null)
            {
                Debug.LogError("[GameManager] Missing Resources/Data/game_config.json!");
                return;
            }
            Config = JsonUtility.FromJson<GameConfigData>(ta.text);
            State = SaveSystem.LoadOrCreate(Config);
            Engine = new ScratchEngine(Config);

            // 2. Core Services
            Settings = gameObject.AddComponent<SettingsManager>();
            Audio = gameObject.AddComponent<AudioManager>();
            Audio.Init(Settings);
            Input = gameObject.AddComponent<InputRouter>();
            Input.Init(Settings);
            Input.OnDeviceModeChanged += _ => RefreshTopHud();
            Settings.OnSettingsChanged += ApplyUiScale;

            // 3. Ensure Camera & EventSystem (Unity 7 InputSystemUIInputModule)
            EnsureCameraAndEventSystem();

            // 4. Build Responsive Full-Screen Canvas
            BuildRootCanvas();

            // 5. Build All Subsystems
            FloorController = gameObject.AddComponent<GasStationFloorController>();
            CounterController = gameObject.AddComponent<CounterTabletopController>();
            AlmanacUI = gameObject.AddComponent<AlmanacModalUI>();
            SettingsUI = gameObject.AddComponent<SettingsPagerUI>();
            DialogueUI = gameObject.AddComponent<DialogueAndJuiceUI>();

            var overlayLayer = UIStyleHelper.CreateRect("OverlayLayer", _canvas.transform);
            UIStyleHelper.Stretch(overlayLayer);

            DialogueUI.Build(
                overlayLayer,
                _worldShakeLayer,
                Audio,
                Settings,
                Input,
                onNewGame: StartNewGame,
                onContinue: ContinueSavedGame,
                onOpenSettings: () => SettingsUI.Open(),
                onEndlessContinue: () => {
                    SaveSystem.Save(State);
                    RefreshTopHud();
                });

            FloorController.Build(_worldShakeLayer, Config, State, Input, Audio, DialogueUI, () => SetView(ActiveGameView.ScratchCounter));
            CounterController.Build(
                _worldShakeLayer,
                Engine,
                State,
                Settings,
                Audio,
                Input,
                DialogueUI,
                onReturnToFloor: () => SetView(ActiveGameView.GasStationFloor),
                onOpenAlmanac: () => AlmanacUI.Open(),
                onActOrVictoryEvent: HandleStoryProgression);

            // Top persistent Story & Navigation HUD bar (above floor/counter, below modals)
            BuildTopHud(_worldShakeLayer);

            AlmanacUI.Build(overlayLayer, Engine, State, Audio, () => {
                CounterController.RefreshAllUI();
                FloorController.RefreshActVisuals();
                RefreshTopHud();
                SaveSystem.Save(State);
            });

            SettingsUI.Build(
                overlayLayer,
                Settings,
                Audio,
                Input,
                onSaveNow: () => {
                    SaveSystem.Save(State);
                    DialogueUI.ShowBark("sal", "GAME SAVED TO DISK!", 2.5f);
                },
                onReturnTitle: () => {
                    SaveSystem.Save(State);
                    DialogueUI.ShowTitleScreen(SaveSystem.HasSave());
                },
                onResetProgress: () => {
                    SaveSystem.DeleteSave();
                    StartNewGame();
                });

            ApplyUiScale();
            SetView(ActiveGameView.GasStationFloor, silent: true);
            RefreshTopHud();

            // Show Title Screen on startup
            DialogueUI.ShowTitleScreen(SaveSystem.HasSave());

            // Optional automated showcase screenshot capture when launched with --showcase-capture <dir>
            string[] cliArgs = Environment.GetCommandLineArgs();
            Debug.Log("[MidnightScratch] CLI args: " + string.Join(" | ", cliArgs));
            for (int i = 0; i < cliArgs.Length - 1; i++)
            {
                if (cliArgs[i] == "--showcase-capture")
                {
                    Debug.Log("[MidnightScratch] Starting showcase capture to: " + cliArgs[i + 1]);
                    StartCoroutine(RunShowcaseCapture(cliArgs[i + 1]));
                    break;
                }
            }
        }

        private System.Collections.IEnumerator CapturePng(string path)
        {
            yield return null;
            Canvas.ForceUpdateCanvases();

            var cam = Camera.main;
            var prevMode = _canvas.renderMode;
            var prevCam = _canvas.worldCamera;
            var prevRt = cam.targetTexture;

            var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32);
            _canvas.renderMode = RenderMode.ScreenSpaceCamera;
            _canvas.worldCamera = cam;
            _canvas.planeDistance = 5f;
            Canvas.ForceUpdateCanvases();

            cam.targetTexture = rt;
            cam.Render();

            RenderTexture.active = rt;
            var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
            tex.Apply();

            RenderTexture.active = null;
            cam.targetTexture = prevRt;
            _canvas.renderMode = prevMode;
            _canvas.worldCamera = prevCam;
            rt.Release();
            Destroy(rt);

            byte[] png = ImageConversion.EncodeToPNG(tex);
            System.IO.File.WriteAllBytes(path, png);
            Destroy(tex);
            Debug.Log("[MidnightScratch] Captured 1920x1080 screenshot: " + path);
        }

        private System.Collections.IEnumerator RunShowcaseCapture(string outDir)
        {
            System.IO.Directory.CreateDirectory(outDir);
            yield return null;
            yield return null;

            // 1. Title Screen
            yield return CapturePng(System.IO.Path.Combine(outDir, "01_title.png"));

            // 2. Walk-in Gas Station with Sal's Intro Dialogue
            DialogueUI.HideTitleScreen();
            StartNewGame();
            yield return null;
            DialogueUI.AdvanceDialogue();
            yield return null;
            yield return CapturePng(System.IO.Path.Combine(outDir, "02_gas_station_dialogue.png"));

            // 3. Walkable Gas Station Floor (Act 3 with Brenda & Vinnie!)
            for (int k = 0; k < 10 && DialogueUI.IsDialogueOpen; k++) DialogueUI.AdvanceDialogue();
            State.currentAct = 3;
            State.highestActDialogueSeen = 3;
            State.lifetimeEarned = 8500000;
            State.cash = 125000;
            FloorController.RefreshActVisuals();
            RefreshTopHud();
            yield return null;
            yield return CapturePng(System.IO.Path.Combine(outDir, "03_gas_station_floor.png"));

            // 4. Scratch Counter Tabletop (Fresh Act 2 Card)
            State.currentAct = 2;
            State.cash = 4850;
            State.lifetimeEarned = 28500;
            State.bobbleLevel = 2;
            State.coinTier = 1;
            State.autoScratcherUnlocked = true;
            State.magnetUnlocked = true;
            Engine.RefreshUnlocksAndStoryAct(State);
            SetView(ActiveGameView.ScratchCounter, silent: true);
            CounterController.BuyTickets("roller_grill", 4, silent: true);
            CounterController.SpawnCardOnTable("roller_grill");
            CounterController.RefreshAllUI();
            RefreshTopHud();
            yield return null;
            yield return CapturePng(System.IO.Path.Combine(outDir, "04_counter_fresh_card.png"));

            // 5. High-Roller Scratched Card + Explosive Comic BIG PRIZE Splash + Scattered Mini Cards!
            State.currentAct = 4;
            State.cash = 4850000;
            State.lifetimeEarned = 95000000;
            State.runEarned = 18000000;
            State.bobbleLevel = 6;
            State.coinTier = 3;
            State.scissorsLevel = 3;
            State.luckyStamps = 9;
            Engine.RefreshUnlocksAndStoryAct(State);
            CounterController.BuyTickets("neon_arcade", 5, silent: true);
            CounterController.SpawnCardOnTable("neon_arcade");
            CounterController.ActiveCardWidget.InstantScratchAll();
            CounterController.RefreshAllUI();
            RefreshTopHud();
            DialogueUI.ShowPrizeBanner("BIG PRIZE!", "WILD 2X HIGH-SCORE CROWN!  +$482.5K", UIStyleHelper.NeonGold, 3.0f, mega: false);
            yield return null;
            yield return CapturePng(System.IO.Path.Combine(outDir, "05_counter_big_prize.png"));

            // 6. Almanac of Fortune Skill Book
            AlmanacUI.Open();
            yield return null;
            yield return CapturePng(System.IO.Path.Combine(outDir, "06_almanac_skill_book.png"));
            AlmanacUI.Close();

            // 7. Settings Pager with Xbox Controller Diagram
            SettingsUI.Open();
            SettingsUI.SelectTab(2);
            yield return null;
            yield return CapturePng(System.IO.Path.Combine(outDir, "07_settings_xbox_controls.png"));

            SaveSystem.DeleteSave();
            Application.Quit();
        }

        private void EnsureCameraAndEventSystem()
        {
            if (Camera.main == null)
            {
                var camObj = new GameObject("Main Camera");
                camObj.tag = "MainCamera";
                var cam = camObj.AddComponent<Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.03f, 0.05f, 0.08f, 1f);
                cam.orthographic = true;
                camObj.AddComponent<AudioListener>();
            }

            if (EventSystem.current == null)
            {
                var esObj = new GameObject("EventSystem");
                esObj.AddComponent<EventSystem>();
                esObj.AddComponent<InputSystemUIInputModule>();
            }
        }

        private void BuildRootCanvas()
        {
            var cObj = new GameObject("MidnightScratchCanvas");
            _canvas = cObj.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 10;

            _scaler = cObj.AddComponent<CanvasScaler>();
            _scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            _scaler.referenceResolution = new Vector2(1920, 1080);
            _scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            _scaler.matchWidthOrHeight = 0.5f;

            cObj.AddComponent<GraphicRaycaster>();

            _worldShakeLayer = UIStyleHelper.CreateRect("WorldLayer", _canvas.transform);
            UIStyleHelper.Stretch(_worldShakeLayer);
        }

        private void BuildTopHud(Transform parent)
        {
            // Sleek floating wooden highway-sign HUD strip (NO bulky generic black bar!)
            var bar = UIStyleHelper.CreateRect("TopFloatingHud", parent);
            bar.anchorMin = new Vector2(0f, 0.918f);
            bar.anchorMax = new Vector2(1f, 0.994f);
            bar.offsetMin = Vector2.zero;
            bar.offsetMax = Vector2.zero;

            // Left floating wooden Quest Sign
            var questSign = UIStyleHelper.CreateImage("QuestWoodSign", bar, "ui_wood_plank", false, Color.white);
            questSign.rectTransform.anchorMin = new Vector2(0.012f, 0.04f);
            questSign.rectTransform.anchorMax = new Vector2(0.555f, 0.96f);
            questSign.rectTransform.offsetMin = Vector2.zero;
            questSign.rectTransform.offsetMax = Vector2.zero;

            _actTitleText = UIStyleHelper.CreateText("ActTitle", questSign.transform, "ACT I: BROKE ON EXIT 49", 14, UIStyleHelper.NeonGold, TextAlignmentOptions.MidlineLeft, FontStyles.Normal, true, true);
            _actTitleText.enableAutoSizing = true;
            _actTitleText.fontSizeMin = 10;
            _actTitleText.fontSizeMax = 15;
            _actTitleText.rectTransform.anchorMin = new Vector2(0.03f, 0.50f);
            _actTitleText.rectTransform.anchorMax = new Vector2(0.97f, 0.92f);
            _actTitleText.rectTransform.offsetMin = Vector2.zero;
            _actTitleText.rectTransform.offsetMax = Vector2.zero;

            _actObjectiveText = UIStyleHelper.CreateText("ActObj", questSign.transform, "", 11, UIStyleHelper.CreamPaper, TextAlignmentOptions.MidlineLeft, FontStyles.Normal, true, false);
            _actObjectiveText.enableAutoSizing = true;
            _actObjectiveText.fontSizeMin = 8;
            _actObjectiveText.fontSizeMax = 11;
            _actObjectiveText.rectTransform.anchorMin = new Vector2(0.03f, 0.16f);
            _actObjectiveText.rectTransform.anchorMax = new Vector2(0.97f, 0.52f);
            _actObjectiveText.rectTransform.offsetMin = Vector2.zero;
            _actObjectiveText.rectTransform.offsetMax = Vector2.zero;

            var pBg = UIStyleHelper.CreatePanel("ActProgBg", questSign.transform, UIStyleHelper.InkDark);
            pBg.rectTransform.anchorMin = new Vector2(0.03f, 0.07f);
            pBg.rectTransform.anchorMax = new Vector2(0.97f, 0.15f);
            pBg.rectTransform.offsetMin = Vector2.zero;
            pBg.rectTransform.offsetMax = Vector2.zero;

            _actProgressFill = UIStyleHelper.CreatePanel("ActProgFill", pBg.transform, UIStyleHelper.NeonGreen);
            _actProgressFill.rectTransform.anchorMin = Vector2.zero;
            _actProgressFill.rectTransform.anchorMax = new Vector2(0.05f, 1f);
            _actProgressFill.rectTransform.offsetMin = Vector2.zero;
            _actProgressFill.rectTransform.offsetMax = Vector2.zero;

            // Right Compact Floating Controls (Input Badge, Floor/Counter Switch, Pocket Pager Gear)
            var inpBg = UIStyleHelper.CreateImage("InputPill", bar, "ui_wood_plank", false, new Color(0.75f, 0.90f, 1f));
            inpBg.rectTransform.anchorMin = new Vector2(0.565f, 0.08f);
            inpBg.rectTransform.anchorMax = new Vector2(0.695f, 0.92f);
            inpBg.rectTransform.offsetMin = Vector2.zero;
            inpBg.rectTransform.offsetMax = Vector2.zero;
            _inputPillText = UIStyleHelper.CreateText("InpTxt", inpBg.transform, "KB + MOUSE", 11, UIStyleHelper.NeonCyan, TextAlignmentOptions.Center, FontStyles.Normal, true, true);
            UIStyleHelper.Stretch(_inputPillText.rectTransform, 6, 2, 6, 2);

            var toggleBtn = UIStyleHelper.CreateButton("ToggleViewBtn", bar, "COUNTER [TAB]", new Color(0.24f, 0.80f, 0.44f), Color.white, 12, ToggleView, UIStyleHelper.InkDark, "ui_wood_plank");
            var trt = toggleBtn.GetComponent<RectTransform>();
            trt.anchorMin = new Vector2(0.703f, 0.08f);
            trt.anchorMax = new Vector2(0.855f, 0.92f);
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;
            _toggleViewBtnText = toggleBtn.GetComponentInChildren<TextMeshProUGUI>();

            var setBtn = UIStyleHelper.CreateButton("SettingsPagerBtn", bar, "PAGER [ESC]", new Color(0.32f, 0.92f, 0.42f), UIStyleHelper.NeonGold, 12, () => {
                Audio?.PlaySfx("sfx_spot_pop", 0.7f);
                SettingsUI.Open();
            }, UIStyleHelper.InkDark, "ui_wood_plank");
            var srt = setBtn.GetComponent<RectTransform>();
            srt.anchorMin = new Vector2(0.863f, 0.08f);
            srt.anchorMax = new Vector2(0.988f, 0.92f);
            srt.offsetMin = Vector2.zero;
            srt.offsetMax = Vector2.zero;
        }

        private void ApplyUiScale()
        {
            if (_scaler == null || Settings == null) return;
            float inv = 1f / Mathf.Clamp(Settings.Data.uiScale, 0.85f, 1.15f);
            _scaler.referenceResolution = new Vector2(1920f * inv, 1080f * inv);
        }

        public void StartNewGame()
        {
            var fresh = SaveSystem.CreateFresh(Config);
            // Copy into existing State reference so all controllers stay synced
            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(fresh), State);
            SaveSystem.Save(State);
            Audio.UpdateBgmForAct(State.currentAct);
            CounterController.RefreshAllUI();
            FloorController.RefreshActVisuals();
            SetView(ActiveGameView.GasStationFloor);
            RefreshTopHud();
            TriggerActDialogueIfNeeded();
        }

        public void ContinueSavedGame()
        {
            Audio.UpdateBgmForAct(State.currentAct);
            CounterController.RefreshAllUI();
            FloorController.RefreshActVisuals();
            SetView(ActiveGameView.GasStationFloor);
            RefreshTopHud();
            TriggerActDialogueIfNeeded();
        }

        public void ToggleView()
        {
            SetView(CurrentView == ActiveGameView.GasStationFloor ? ActiveGameView.ScratchCounter : ActiveGameView.GasStationFloor);
        }

        public void SetView(ActiveGameView view, bool silent = false)
        {
            CurrentView = view;
            if (FloorController?.RootObject != null) FloorController.RootObject.SetActive(view == ActiveGameView.GasStationFloor);
            if (CounterController?.RootObject != null) CounterController.RootObject.SetActive(view == ActiveGameView.ScratchCounter);

            if (!silent)
            {
                if (view == ActiveGameView.GasStationFloor)
                    FloorController.OnEnterFloor();
                else
                {
                    Audio?.PlaySfx("sfx_buy_ticket", 0.7f);
                    CounterController.RefreshAllUI();
                }
            }
            RefreshTopHud();
        }

        private void HandleStoryProgression()
        {
            Audio.UpdateBgmForAct(State.currentAct);
            FloorController.RefreshActVisuals();
            CounterController.RefreshAllUI();
            RefreshTopHud();
            SaveSystem.Save(State);

            if (State.gameBeaten && State.highestActDialogueSeen < 99)
            {
                State.highestActDialogueSeen = 99;
                Audio?.PlaySfx("sfx_mega_prize", 1f);
                DialogueUI.ShowDialogue(Config.victoryDialogue, () => DialogueUI.ShowVictory(State));
                return;
            }

            TriggerActDialogueIfNeeded();
        }

        private void TriggerActDialogueIfNeeded()
        {
            if (State.currentAct > State.highestActDialogueSeen && State.currentAct <= Config.storyActs.Count)
            {
                State.highestActDialogueSeen = State.currentAct;
                var actDef = Config.storyActs[State.currentAct - 1];
                if (State.currentAct > 1)
                {
                    DialogueUI.ShowPrizeBanner($"ACT {State.currentAct} UNLOCKED!", actDef.stationUpgradeName.ToUpper(), UIStyleHelper.NeonCyan, 2.2f, mega: true);
                }
                DialogueUI.ShowDialogue(actDef.introDialogue);
                SaveSystem.Save(State);
            }
        }

        public void RefreshTopHud()
        {
            if (_actTitleText == null || State == null || Config == null) return;

            int idx = Mathf.Clamp(State.currentAct - 1, 0, Config.storyActs.Count - 1);
            var actDef = Config.storyActs[idx];

            if (State.gameBeaten)
            {
                _actTitleText.text = "★ ENDLESS HIGH-ROLLER MODE — SOVEREIGN OF ROUTE 66 ★";
                _actObjectiveText.text = $"Lifetime: {MoneyFmt.Format(State.lifetimeEarned)}  •  Crown Wins: {State.crownWins}  •  Stickers: {State.ownedStickers.Count}/12";
                _actProgressFill.rectTransform.anchorMax = new Vector2(1f, 1f);
            }
            else
            {
                _actTitleText.text = actDef.title.ToUpper();
                string extra = "";
                float frac = 0f;

                if (State.currentAct < 6)
                {
                    double cashFrac = Math.Min(1.0, State.lifetimeEarned / Math.Max(1.0, actDef.targetLifetimeCash));
                    int curLvl = string.IsNullOrEmpty(actDef.requiredCardId) ? 0 : State.GetCardProgress(actDef.requiredCardId).maxEverLevel;
                    double lvlFrac = actDef.requiredCardLevel > 0 ? Math.Min(1.0, (double)curLvl / actDef.requiredCardLevel) : 1.0;
                    double shFrac = actDef.requiredShifts > 0 ? Math.Min(1.0, (double)State.shiftsCompleted / actDef.requiredShifts) : 1.0;
                    frac = (float)((cashFrac + lvlFrac + shFrac) / 3.0);
                    extra = $"  ({MoneyFmt.Format(State.lifetimeEarned)} / {MoneyFmt.Format(actDef.targetLifetimeCash)})";
                }
                else
                {
                    frac = Mathf.Clamp01((float)State.crownWins / Math.Max(1, Config.crownWinsRequired));
                    extra = $"  ({State.crownWins} / {Config.crownWinsRequired} Seals Broken)";
                }

                _actObjectiveText.text = actDef.objective + extra;
                _actProgressFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(frac), 1f);
            }

            if (_inputPillText != null && Input != null)
            {
                _inputPillText.text = Input.ActiveMode switch
                {
                    InputDeviceMode.XboxGamepad => "XBOX PAD",
                    InputDeviceMode.Touch => "TOUCH MODE",
                    _ => "KB + MOUSE"
                };
            }

            if (_toggleViewBtnText != null && Input != null)
            {
                string key = Input.GetPromptLabel("[TAB]", "[LB/RB]", "");
                _toggleViewBtnText.text = CurrentView == ActiveGameView.GasStationFloor
                    ? $"SCRATCH COUNTER {key}"
                    : $"GAS STATION {key}";
            }
        }

        private void Update()
        {
            if (State == null || Input == null) return;

            if (!DialogueUI.IsTitleOpen)
            {
                State.totalPlaySeconds += Time.unscaledDeltaTime;
                _autoSaveTimer += Time.unscaledDeltaTime;
                if (_autoSaveTimer >= 15f)
                {
                    _autoSaveTimer = 0f;
                    SaveSystem.Save(State);
                }
            }

            // Global Hotkeys (Settings Pager, Almanac Book, Floor <-> Counter toggle)
            if (SettingsUI.IsOpen)
            {
                if (Input.CancelPressed) SettingsUI.Close();
                return;
            }

            if (AlmanacUI.IsOpen)
            {
                if (Input.CancelPressed || Input.AlmanacPressed) AlmanacUI.Close();
                return;
            }

            if (DialogueUI.IsTitleOpen || DialogueUI.IsDialogueOpen) return;

            if (Input.SettingsPressed)
            {
                SettingsUI.Open();
                return;
            }
            if (Input.AlmanacPressed)
            {
                AlmanacUI.Open();
                return;
            }
            if (Input.ToggleViewPressed)
            {
                ToggleView();
            }
        }

        private void OnApplicationQuit()
        {
            if (State != null) SaveSystem.Save(State);
        }
    }
}
