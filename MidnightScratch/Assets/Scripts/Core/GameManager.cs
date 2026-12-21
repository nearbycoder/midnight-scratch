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
        private TextMeshProUGUI _menuBtnText;
        private float _lastAspect;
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
                    DialogueUI.ShowBark("sal", WebBridge.IsWeb ? "GAME SAVED IN THIS BROWSER!" : "GAME SAVED TO DISK!", 2.5f);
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
                if (cliArgs[i] == "--record-trailer")
                {
                    StartCoroutine(RunTrailerRecording(cliArgs[i + 1]));
                    break;
                }
                if (cliArgs[i] == "--showcase-capture")
                {
                    Debug.Log("[MidnightScratch] Starting showcase capture to: " + cliArgs[i + 1]);
                    StartCoroutine(RunShowcaseCapture(cliArgs[i + 1]));
                    break;
                }
            }
        }

        // ================================================================== trailer recorder
        // Records real gameplay as a 30 fps PNG sequence (fixed timestep via Time.captureFramerate) plus a CSV of
        // every sound the game played, so tools/build_trailer.py can cut it together with sample-accurate audio.

        private RenderTexture _recRt;
        private Texture2D _recTex;
        private string _recDir;
        private int _recFrame;
        private readonly System.Text.StringBuilder _recSegments = new System.Text.StringBuilder();

        private void RecordFrame()
        {
            var cam = Camera.main;
            var prevMode = _canvas.renderMode;
            var prevCam = _canvas.worldCamera;
            var prevRt = cam.targetTexture;
            _canvas.renderMode = RenderMode.ScreenSpaceCamera;
            _canvas.worldCamera = cam;
            _canvas.planeDistance = 5f;
            Canvas.ForceUpdateCanvases();
            cam.targetTexture = _recRt;
            cam.Render();
            RenderTexture.active = _recRt;
            _recTex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
            _recTex.Apply(false);
            RenderTexture.active = null;
            cam.targetTexture = prevRt;
            _canvas.renderMode = prevMode;
            _canvas.worldCamera = prevCam;
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(_recDir, $"f{_recFrame:D5}.png"), ImageConversion.EncodeToPNG(_recTex));
            _recFrame++;
            AudioManager.RecFrame = _recFrame;
        }

        /// <summary>Record <paramref name="seconds"/> of gameplay; <paramref name="step"/> runs before each frame (t in seconds).</summary>
        private System.Collections.IEnumerator RecSegment(string name, float seconds, Action<float> step = null)
        {
            int start = _recFrame;
            int n = Mathf.RoundToInt(seconds * 30f);
            for (int i = 0; i < n; i++)
            {
                step?.Invoke(i / 30f);
                yield return null;
                RecordFrame();
            }
            _recSegments.Append(name).Append(',').Append(start).Append(',').Append(_recFrame).Append('\n');
            Debug.Log($"[Trailer] segment {name}: frames {start}-{_recFrame}");
        }

        /// <summary>Normalised zig-zag scratch path over the whole foil: rows top to bottom, back and forth.</summary>
        private Vector2 _puppetP00, _puppetP11;   // screen corners (u,v)=(0,0) and (1,1) of the foil window

        /// <summary>Cache the foil window's overlay-space screen rect. Call one frame after any capture,
        /// because the canvas transform is stale right after switching back from camera mode.</summary>
        private System.Collections.IEnumerator CachePuppetRect()
        {
            for (int i = 0; i < 8; i++) yield return null;   // let the ticket's slam-in land first
            var w = CounterController.ActiveCardWidget;
            _puppetP00 = w.PlayToScreen(0f, 0f);
            _puppetP11 = w.PlayToScreen(1f, 1f);
        }

        private void PuppetScratchPath(float t01, int rows)
        {
            float r = Mathf.Clamp01(t01) * rows;
            int row = Mathf.Min(rows - 1, Mathf.FloorToInt(r));
            float f = r - row;
            float u = (row % 2 == 0) ? f : 1f - f;
            float v = 1f - (row + 0.5f) / rows + Mathf.Sin(f * Mathf.PI * 6f) * (0.5f / rows);
            u = 0.03f + 0.94f * u;
            v = Mathf.Clamp01(v);
            Input.PuppetPos = new Vector2(Mathf.Lerp(_puppetP00.x, _puppetP11.x, u), Mathf.Lerp(_puppetP00.y, _puppetP11.y, v));
        }

        private void RigNextRoll(string cardId, Func<ScratchCardRoll, bool> want)
        {
            var card = Engine.GetCardDef(cardId);
            for (int seed = 1; seed < 4000; seed++)
            {
                Engine.Reseed(seed);
                if (want(Engine.RollCard(State, card))) { Engine.Reseed(seed); return; }
            }
        }

        private System.Collections.IEnumerator RunTrailerRecording(string outDir)
        {
            _recDir = outDir;
            System.IO.Directory.CreateDirectory(outDir);
            _recRt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32);
            _recTex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            AudioManager.RecLog = new System.Text.StringBuilder();
            Time.captureFramerate = 30;
            yield return null;
            yield return null;

            // 1. title: marquee chase, twinkles, exhaust
            yield return RecSegment("title", 4.5f);

            // 2. walk-in: Sal's intro dialogue types out
            DialogueUI.HideTitleScreen();
            StartNewGame();
            float nextAdv = 2.6f;
            yield return RecSegment("intro", 6f, t =>
            {
                if (t >= nextAdv) { DialogueUI.AdvanceDialogue(); DialogueUI.AdvanceDialogue(); nextAdv += 2.8f; }
            });

            // 3. the shop floor at Act 3: stroll from the doors to the counter
            for (int k = 0; k < 20 && DialogueUI.IsDialogueOpen; k++) DialogueUI.AdvanceDialogue();
            State.currentAct = 3;
            State.highestActDialogueSeen = 3;
            State.lifetimeEarned = 8500000;
            State.cash = 125000;
            FloorController.RefreshActVisuals();
            RefreshTopHud();
            Input.PuppetActive = true;
            yield return RecSegment("walk", 5.5f, t => Input.PuppetMove = t > 0.6f && t < 3.7f ? 1f : 0f);
            Input.PuppetMove = 0f;

            // 4. counter: a fresh Lucky Penny, scratched for real, ending in a win
            State.currentAct = 1;
            State.cash = 60;
            State.coinTier = 0;
            Engine.RefreshUnlocksAndStoryAct(State);
            SetView(ActiveGameView.ScratchCounter, silent: true);
            RigNextRoll("lucky_penny", r => r.totalPayout > 0);
            CounterController.SpawnCardOnTable("lucky_penny");
            CounterController.RefreshAllUI();
            RefreshTopHud();
            yield return CachePuppetRect();
            yield return RecSegment("scratch_penny", 7.5f, t =>
            {
                Input.PuppetHeld = t > 0.7f && t < 5.0f;
                if (Input.PuppetHeld) PuppetScratchPath((t - 0.7f) / 4.2f, 4);
                if (t > 5.1f && !CounterController.ActiveCardWidget.IsCompleted) CounterController.ActiveCardWidget.InstantScratchAll();
            });

            // 5. mid-game: Roller Grill Riches (+/- values), a bigger coin, auto-scratcher humming
            State.currentAct = 2;
            State.cash = 4850;
            State.lifetimeEarned = 28500;
            State.bobbleLevel = 2;
            State.coinTier = 1;
            State.autoScratcherUnlocked = true;
            State.magnetUnlocked = true;
            Engine.RefreshUnlocksAndStoryAct(State);
            CounterController.BuyTickets("roller_grill", 6, silent: true);
            RigNextRoll("roller_grill", r => r.totalPayout > 0);
            CounterController.SpawnCardOnTable("roller_grill");
            CounterController.RefreshAllUI();
            RefreshTopHud();
            yield return CachePuppetRect();
            yield return RecSegment("scratch_grill", 7f, t =>
            {
                Input.PuppetHeld = t > 0.5f && t < 4.6f;
                if (Input.PuppetHeld) PuppetScratchPath((t - 0.5f) / 4.0f, 5);
                if (t > 4.7f && !CounterController.ActiveCardWidget.IsCompleted) CounterController.ActiveCardWidget.InstantScratchAll();
            });

            // 6. late game: Neon Arcade, rigged for a BIG PRIZE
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
            RigNextRoll("neon_arcade", r => r.isBigPrize);
            CounterController.SpawnCardOnTable("neon_arcade");
            CounterController.RefreshAllUI();
            RefreshTopHud();
            yield return CachePuppetRect();
            yield return RecSegment("bigprize", 7f, t =>
            {
                Input.PuppetHeld = t > 0.4f && t < 3.4f;
                if (Input.PuppetHeld) PuppetScratchPath((t - 0.4f) / 2.9f, 5);
                if (t > 3.5f && !CounterController.ActiveCardWidget.IsCompleted) CounterController.ActiveCardWidget.InstantScratchAll();
            });
            Input.PuppetHeld = false;
            Input.PuppetActive = false;

            // 7. the Almanac and the controller page
            AlmanacUI.Open();
            yield return RecSegment("almanac", 3f);
            AlmanacUI.Close();
            SettingsUI.Open();
            SettingsUI.SelectTab(2);
            yield return RecSegment("controls", 2.5f);
            SettingsUI.Close();

            System.IO.File.WriteAllText(System.IO.Path.Combine(outDir, "segments.csv"), _recSegments.ToString());
            System.IO.File.WriteAllText(System.IO.Path.Combine(outDir, "audio.csv"), AudioManager.RecLog.ToString());
            AudioManager.RecLog = null;
            Time.captureFramerate = 0;
            SaveSystem.DeleteSave();
            Application.Quit();
        }

        private System.Collections.IEnumerator CapturePng(string path, bool settle = true)
        {
            // let pop-ins / slams settle so marketing shots show the resting layout
            if (settle) yield return new WaitForSecondsRealtime(0.35f);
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

            // 3x. Station renovation by act (QA sheet; not used for marketing)
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "--capture-acts") >= 0)
            {
                foreach (int act in new[] { 1, 2, 4, 5, 6 })
                {
                    State.currentAct = act;
                    FloorController.RefreshActVisuals();
                    yield return null;
                    yield return CapturePng(System.IO.Path.Combine(outDir, $"03x_act{act}.png"), false);
                }
                State.currentAct = 3;
                FloorController.RefreshActVisuals();
            }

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

            // 4b. Mid-scratch: a scripted coin zig-zags across the foil, shavings in the air
            yield return ScriptedScratch(0.92f, 0.45f, 26);
            yield return CapturePng(System.IO.Path.Combine(outDir, "04b_scratching_a.png"), settle: false);
            yield return ScriptedScratch(0.45f, 0.30f, 6);
            yield return CapturePng(System.IO.Path.Combine(outDir, "04b_scratching_b.png"), settle: false);
            Input.PuppetHeld = false;
            yield return new WaitForSecondsRealtime(0.9f);
            yield return CapturePng(System.IO.Path.Combine(outDir, "04c_scratch_debris.png"), settle: false);
            Input.PuppetActive = false;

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

        /// <summary>
        /// Drive the puppet pointer across the active card's foil in a back-and-forth zig-zag between v0 and v1
        /// (normalised, v up) for the given number of frames, like a player's quick strokes.
        /// </summary>
        private System.Collections.IEnumerator ScriptedScratch(float v0, float v1, int frames)
        {
            var w = CounterController != null ? CounterController.ActiveCardWidget : null;
            if (w == null || Input == null) yield break;
            Input.PuppetActive = true;
            Input.PuppetHeld = true;
            for (int f = 0; f < frames; f++)
            {
                float t = frames > 1 ? (float)f / (frames - 1) : 0f;
                float passes = 4f;
                float ph = t * passes;
                float u = Mathf.PingPong(ph, 1f);
                u = 0.04f + 0.92f * u;
                float v = Mathf.Lerp(v0, v1, t) + Mathf.Sin(ph * Mathf.PI * 2f) * 0.04f;
                Input.PuppetPos = w.PlayToScreen(u, v);
                yield return null;
            }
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
            _scaler.matchWidthOrHeight = 1f;

            cObj.AddComponent<GraphicRaycaster>();

            _worldShakeLayer = UIStyleHelper.CreateRect("WorldLayer", _canvas.transform);
            UIStyleHelper.Stretch(_worldShakeLayer);
        }

        private void BuildTopHud(Transform parent)
        {
            // Quest note: a pinned paper slip, top-left, like the reference's paper panels.
            var root = UIStyleHelper.CreateRect("TopHud", parent);
            UIStyleHelper.Stretch(root);

            var note = UIStyleHelper.Slice("QuestNote", root, "ui_paper");
            UIStyleHelper.Place(note.rectTransform, 4, 2, 220, 26, Anc.TL);
            var pin = UIStyleHelper.Pix("Pin", note.transform, "ui_pin_red");
            pin.rectTransform.anchorMin = pin.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            pin.rectTransform.anchoredPosition = new Vector2(0, -2 * UIStyleHelper.PX);

            _actTitleText = UIStyleHelper.Label(note.transform, "Act I: Broke on Exit 49", 6, 2, 150, 11, 30, Pal.Ink);
            _actTitleText.overflowMode = TextOverflowModes.Ellipsis;
            _inputPillText = UIStyleHelper.Label(note.transform, "KB+Mouse", 150, 2, 64, 11, 20, Pal.Paper3, TextAlignmentOptions.MidlineRight);
            _actObjectiveText = UIStyleHelper.Label(note.transform, "", 6, 12, 208, 7, 20, Pal.Ink2);
            _actObjectiveText.overflowMode = TextOverflowModes.Ellipsis;

            var well = UIStyleHelper.Slice("ActProgBg", note.transform, "ui_inset");
            UIStyleHelper.PlaceIn(well.rectTransform, 6, 20, 208, 4);
            _actProgressFill = UIStyleHelper.Slice("ActProgFill", well.transform, "ui_bar_lime");
            _actProgressFill.rectTransform.anchorMin = Vector2.zero;
            _actProgressFill.rectTransform.anchorMax = new Vector2(0.05f, 1f);
            _actProgressFill.rectTransform.offsetMin = Vector2.zero;
            _actProgressFill.rectTransform.offsetMax = Vector2.zero;

            // Two small keys above the binder (top-right).
            var toggleBtn = UIStyleHelper.Btn("ToggleViewBtn", root, "Station", "teal", 40, ToggleView);
            UIStyleHelper.Place(toggleBtn.GetComponent<RectTransform>(), 344, 3, 76, 18, Anc.TR);
            _toggleViewBtnText = toggleBtn.GetComponentInChildren<TextMeshProUGUI>();

            var setBtn = UIStyleHelper.Btn("SettingsPagerBtn", root, "Menu", "paper", 40, () => {
                Audio?.PlaySfx("sfx_spot_pop", 0.7f);
                SettingsUI.Open();
            });
            UIStyleHelper.Place(setBtn.GetComponent<RectTransform>(), 422, 3, 54, 18, Anc.TR);
            _menuBtnText = setBtn.GetComponentInChildren<TextMeshProUGUI>();
        }

        private void ApplyUiScale()
        {
            if (_scaler == null || Settings == null) return;
            // Keep whole-pixel art crisp: match height on wide screens, width on tall ones.
            float aspect = Screen.height > 0 ? (float)Screen.width / Screen.height : 16f / 9f;
            _scaler.matchWidthOrHeight = aspect >= 16f / 9f ? 1f : 0f;
            float inv = 1f / Mathf.Clamp(Settings.Data.uiScale, 0.85f, 1.15f);
            _scaler.referenceResolution = new Vector2(1920f * inv, 1080f * inv);
            _lastAspect = aspect;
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
                _actTitleText.text = "Endless: King of Route 66";
                _actObjectiveText.text = $"Lifetime {MoneyFmt.Format(State.lifetimeEarned)} - Crowns {State.crownWins} - Stickers {State.ownedStickers.Count}/12";
                _actProgressFill.rectTransform.anchorMax = new Vector2(1f, 1f);
            }
            else
            {
                _actTitleText.text = actDef.title;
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
                    InputDeviceMode.XboxGamepad => "Gamepad",
                    InputDeviceMode.Touch => "Touch",
                    _ => "KB+Mouse"
                };
            }

            if (_toggleViewBtnText != null && Input != null)
            {
                string key = Input.GetPromptLabel("[TAB]", "[LB/RB]", "");
                _toggleViewBtnText.text = CurrentView == ActiveGameView.GasStationFloor
                    ? $"Counter {key}".Trim()
                    : $"Station {key}".Trim();
            }

            if (_menuBtnText != null && Input != null)
            {
                _menuBtnText.text = $"Menu {Input.GetPromptLabel("[Esc]", "[Start]", "")}".Trim();
            }
        }

        private void Update()
        {
            if (State == null || Input == null) return;
            if (Screen.height > 0 && Mathf.Abs((float)Screen.width / Screen.height - _lastAspect) > 0.01f) ApplyUiScale();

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

        /// <summary>Saves mid-run progress; the web page calls this by name when its tab is hidden.</summary>
        public void SaveIfPlaying()
        {
            if (State != null && DialogueUI != null && !DialogueUI.IsTitleOpen) SaveSystem.Save(State);
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) SaveIfPlaying();
        }

        private void OnApplicationQuit()
        {
            if (State != null) SaveSystem.Save(State);
        }
    }
}
