using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MidnightScratch
{
    /// <summary>
    /// Custom Indie-Craft Overlays & Juice:
    ///   - Hand-lettered Neon "MIDNIGHT SCRATCH" Marquee Title Screen
    ///   - Spinning Comic-Book Neon Starburst + 3D-Extruded Pixel "BIG PRIZE!" / "MEGA PRIZE!!" Splashes
    ///   - Chunky Emerald Retro Speech Bubbles (just like the reference video!)
    ///   - Expressive Portrait Dialogue Box + Typewriter Blips + Confetti & Foil Shavings
    /// </summary>
    public class DialogueAndJuiceUI : MonoBehaviour
    {
        public bool IsDialogueOpen => _dialoguePanel != null && _dialoguePanel.activeSelf;
        public bool IsTitleOpen => _titlePanel != null && _titlePanel.activeSelf;

        private RectTransform _root;
        private AudioManager _audio;
        private SettingsManager _settings;
        private InputRouter _input;

        // Dialogue Box
        private GameObject _dialoguePanel;
        private Image _portraitImg;
        private TextMeshProUGUI _speakerText;
        private TextMeshProUGUI _bodyText;
        private TextMeshProUGUI _continueHintText;
        private readonly Queue<DialogueLineDef> _queue = new Queue<DialogueLineDef>();
        private DialogueLineDef _currentLine;
        private float _typeTimer;
        private int _visibleChars;
        private Action _onDialogueFinished;

        // Explosive Comic Starburst + 3D Pixel BIG PRIZE / MEGA PRIZE Banner!
        private RectTransform _bannerRoot;
        private RectTransform _starburstRt;
        private Image _prizeArtImg;
        private TextMeshProUGUI _bannerCustomTitle;
        private TextMeshProUGUI _bannerSub;
        private float _bannerTimer;
        private float _bannerDuration;

        // Chunky Emerald Speech Bubble Toast (video art style!)
        private RectTransform _barkRoot;
        private Image _barkPortrait;
        private TextMeshProUGUI _barkText;
        private float _barkTimer;

        // Floating Text & Sparkle / Flying Toy Particles
        private RectTransform _fxLayer;
        private class FloatingFx
        {
            public RectTransform rt;
            public TextMeshProUGUI txt;
            public Image img;
            public Vector2 vel;
            public float rotSpeed;
            public float life;
            public float maxLife;
            public bool gravity;
        }
        private readonly List<FloatingFx> _activeFx = new List<FloatingFx>();

        private RectTransform _shakeTarget;
        private float _shakeTimer;
        private float _shakeIntensity;
        private Vector2 _shakeOrigin;

        private GameObject _titlePanel;
        private RectTransform _titleLogoRt;
        private Button _continueBtn;

        private GameObject _victoryPanel;
        private TextMeshProUGUI _victoryStatsText;

        public void Build(
            RectTransform overlayRoot,
            RectTransform shakeTarget,
            AudioManager audio,
            SettingsManager settings,
            InputRouter input,
            Action onNewGame,
            Action onContinue,
            Action onOpenSettings,
            Action onEndlessContinue)
        {
            _root = overlayRoot;
            _shakeTarget = shakeTarget;
            if (_shakeTarget != null) _shakeOrigin = _shakeTarget.anchoredPosition;
            _audio = audio;
            _settings = settings;
            _input = input;

            _fxLayer = UIStyleHelper.CreateRect("FxLayer", _root);
            UIStyleHelper.Stretch(_fxLayer);

            BuildBarkBubble();
            BuildPrizeSplash();
            BuildDialogueBox();
            BuildVictoryPanel(onEndlessContinue);
            BuildTitleScreen(onNewGame, onContinue, onOpenSettings);
        }

        private void BuildBarkBubble()
        {
            var bg = UIStyleHelper.CreateImage("BarkBubble", _root, "ui_speech_bubble", false, Color.white);
            _barkRoot = bg.rectTransform;
            _barkRoot.anchorMin = new Vector2(0.22f, 0.835f);
            _barkRoot.anchorMax = new Vector2(0.73f, 0.925f);
            _barkRoot.offsetMin = Vector2.zero;
            _barkRoot.offsetMax = Vector2.zero;

            var pRt = UIStyleHelper.CreateRect("Portrait", _barkRoot);
            pRt.anchorMin = new Vector2(0.055f, 0.14f);
            pRt.anchorMax = new Vector2(0.145f, 0.86f);
            pRt.offsetMin = Vector2.zero;
            pRt.offsetMax = Vector2.zero;
            _barkPortrait = pRt.gameObject.AddComponent<Image>();
            _barkPortrait.preserveAspect = true;

            _barkText = UIStyleHelper.CreateText("BarkText", _barkRoot, "", 14, UIStyleHelper.CreamPaper, TextAlignmentOptions.MidlineLeft, FontStyles.Normal, true, true);
            _barkText.enableAutoSizing = true;
            _barkText.fontSizeMin = 11;
            _barkText.fontSizeMax = 16;
            _barkText.rectTransform.anchorMin = new Vector2(0.16f, 0.14f);
            _barkText.rectTransform.anchorMax = new Vector2(0.95f, 0.86f);
            _barkText.rectTransform.offsetMin = Vector2.zero;
            _barkText.rectTransform.offsetMax = Vector2.zero;

            _barkRoot.gameObject.SetActive(false);
        }

        private void BuildPrizeSplash()
        {
            _bannerRoot = UIStyleHelper.CreateRect("PrizeSplashRoot", _root);
            _bannerRoot.anchorMin = new Vector2(0.15f, 0.22f);
            _bannerRoot.anchorMax = new Vector2(0.85f, 0.82f);
            _bannerRoot.offsetMin = Vector2.zero;
            _bannerRoot.offsetMax = Vector2.zero;

            // Spinning jagged neon comic starburst behind text!
            var sbImg = UIStyleHelper.CreateImage("ComicStarburst", _bannerRoot, "ui_starburst_win", true, Color.white);
            _starburstRt = sbImg.rectTransform;
            UIStyleHelper.Stretch(_starburstRt);
            sbImg.raycastTarget = false;

            // 3D-extruded pixel BIG PRIZE / MEGA PRIZE graphic!
            _prizeArtImg = UIStyleHelper.CreateImage("Prize3DText", _bannerRoot, "ui_big_prize_text", true, Color.white);
            _prizeArtImg.rectTransform.anchorMin = new Vector2(0.08f, 0.30f);
            _prizeArtImg.rectTransform.anchorMax = new Vector2(0.92f, 0.86f);
            _prizeArtImg.rectTransform.offsetMin = Vector2.zero;
            _prizeArtImg.rectTransform.offsetMax = Vector2.zero;
            _prizeArtImg.raycastTarget = false;

            // Custom title fallback for Act Unlocks / Holo Stickers
            _bannerCustomTitle = UIStyleHelper.CreateText("CustomBannerTitle", _bannerRoot, "", 48, UIStyleHelper.NeonGold, TextAlignmentOptions.Center, FontStyles.Normal, true, true);
            _bannerCustomTitle.rectTransform.anchorMin = new Vector2(0.08f, 0.42f);
            _bannerCustomTitle.rectTransform.anchorMax = new Vector2(0.92f, 0.78f);
            _bannerCustomTitle.rectTransform.offsetMin = Vector2.zero;
            _bannerCustomTitle.rectTransform.offsetMax = Vector2.zero;
            var ol = _bannerCustomTitle.gameObject.AddComponent<Outline>();
            ol.effectColor = UIStyleHelper.InkDark;
            ol.effectDistance = new Vector2(4, -4);

            // Subtitle ribbon pill
            var subPill = UIStyleHelper.CreatePanel("SubPill", _bannerRoot, new Color(0.08f, 0.05f, 0.14f, 0.94f), UIStyleHelper.NeonGold, 3f);
            subPill.rectTransform.anchorMin = new Vector2(0.18f, 0.14f);
            subPill.rectTransform.anchorMax = new Vector2(0.82f, 0.29f);
            subPill.rectTransform.offsetMin = Vector2.zero;
            subPill.rectTransform.offsetMax = Vector2.zero;

            _bannerSub = UIStyleHelper.CreateText("BannerSub", subPill.transform, "+$12,500", 24, Color.white, TextAlignmentOptions.Center, FontStyles.Normal, true, true);
            _bannerSub.enableAutoSizing = true;
            _bannerSub.fontSizeMin = 14;
            _bannerSub.fontSizeMax = 26;
            UIStyleHelper.Stretch(_bannerSub.rectTransform, 10, 4, 10, 4);

            _bannerRoot.gameObject.SetActive(false);
        }

        private void BuildDialogueBox()
        {
            var dim = UIStyleHelper.CreatePanel("DialogueDim", _root, new Color(0f, 0f, 0f, 0.38f));
            UIStyleHelper.Stretch(dim.rectTransform);
            _dialoguePanel = dim.gameObject;

            var btn = dim.gameObject.AddComponent<Button>();
            btn.onClick.AddListener(AdvanceDialogue);

            // Chunky emerald pixel-craft dialogue box (like the video's iconic green speech box!)
            var outer = UIStyleHelper.CreatePanel("DlgOuter", dim.transform, UIStyleHelper.InkDark);
            outer.rectTransform.anchorMin = new Vector2(0.09f, 0.035f);
            outer.rectTransform.anchorMax = new Vector2(0.91f, 0.305f);
            outer.rectTransform.offsetMin = Vector2.zero;
            outer.rectTransform.offsetMax = Vector2.zero;

            var box = UIStyleHelper.CreatePanel("DialogueBox", outer.transform, new Color(0.07f, 0.36f, 0.25f, 0.98f), UIStyleHelper.NeonGreen, 3.5f);
            UIStyleHelper.Stretch(box.rectTransform, 6, 6, 6, 6);

            // Portrait with chunky white die-cut sticker frame!
            var pFrame = UIStyleHelper.CreatePanel("PortraitSticker", box.transform, new Color(0.97f, 0.96f, 0.92f), UIStyleHelper.InkDark, 4f);
            pFrame.rectTransform.anchorMin = new Vector2(0.02f, 0.10f);
            pFrame.rectTransform.anchorMax = new Vector2(0.18f, 0.92f);
            pFrame.rectTransform.offsetMin = Vector2.zero;
            pFrame.rectTransform.offsetMax = Vector2.zero;
            pFrame.rectTransform.localRotation = Quaternion.Euler(0, 0, -2.5f);

            var pRt = UIStyleHelper.CreateRect("PortraitImg", pFrame.transform);
            UIStyleHelper.Stretch(pRt, 5, 5, 5, 5);
            _portraitImg = pRt.gameObject.AddComponent<Image>();
            _portraitImg.preserveAspect = true;

            _speakerText = UIStyleHelper.CreateText("Speaker", box.transform, "SAL", 22, UIStyleHelper.NeonGold, TextAlignmentOptions.MidlineLeft, FontStyles.Normal, true, true);
            _speakerText.rectTransform.anchorMin = new Vector2(0.20f, 0.72f);
            _speakerText.rectTransform.anchorMax = new Vector2(0.96f, 0.94f);
            _speakerText.rectTransform.offsetMin = Vector2.zero;
            _speakerText.rectTransform.offsetMax = Vector2.zero;

            _bodyText = UIStyleHelper.CreateText("Body", box.transform, "", 19, UIStyleHelper.CreamPaper, TextAlignmentOptions.TopLeft, FontStyles.Normal, true, true);
            _bodyText.enableAutoSizing = true;
            _bodyText.fontSizeMin = 14;
            _bodyText.fontSizeMax = 21;
            _bodyText.rectTransform.anchorMin = new Vector2(0.20f, 0.18f);
            _bodyText.rectTransform.anchorMax = new Vector2(0.96f, 0.71f);
            _bodyText.rectTransform.offsetMin = Vector2.zero;
            _bodyText.rectTransform.offsetMax = Vector2.zero;

            _continueHintText = UIStyleHelper.CreateText("Hint", box.transform, "[SPACE / CLICK / A] CONTINUE >", 13, UIStyleHelper.NeonGold, TextAlignmentOptions.MidlineRight, FontStyles.Normal, true, true);
            _continueHintText.rectTransform.anchorMin = new Vector2(0.50f, 0.04f);
            _continueHintText.rectTransform.anchorMax = new Vector2(0.96f, 0.18f);
            _continueHintText.rectTransform.offsetMin = Vector2.zero;
            _continueHintText.rectTransform.offsetMax = Vector2.zero;

            _dialoguePanel.SetActive(false);
        }

        private void BuildTitleScreen(Action onNewGame, Action onContinue, Action onOpenSettings)
        {
            var bg = UIStyleHelper.CreatePanel("TitleScreen", _root, new Color(0.03f, 0.05f, 0.08f, 1f));
            UIStyleHelper.Stretch(bg.rectTransform);
            _titlePanel = bg.gameObject;

            var artImg = UIStyleHelper.CreateImage("TitleBgArt", bg.transform, "bg_gas_station", false, new Color(0.70f, 0.74f, 0.80f, 0.72f));
            UIStyleHelper.Stretch(artImg.rectTransform);

            // Warm dark radial vignette scrim
            var scrim = UIStyleHelper.CreatePanel("Scrim", bg.transform, new Color(0.02f, 0.05f, 0.06f, 0.42f));
            UIStyleHelper.Stretch(scrim.rectTransform);

            // HAND-LETTERED NEON "MIDNIGHT SCRATCH" ROUTE 66 MARQUEE LOGO!
            var logoImg = UIStyleHelper.CreateImage("HandLetteredLogo", bg.transform, "ui_title_logo", true, Color.white);
            _titleLogoRt = logoImg.rectTransform;
            _titleLogoRt.anchorMin = new Vector2(0.16f, 0.45f);
            _titleLogoRt.anchorMax = new Vector2(0.84f, 0.97f);
            _titleLogoRt.offsetMin = Vector2.zero;
            _titleLogoRt.offsetMax = Vector2.zero;

            // Chunky wooden/ticket menu buttons stack
            var stack = UIStyleHelper.CreateRect("Buttons", bg.transform);
            stack.anchorMin = new Vector2(0.32f, 0.11f);
            stack.anchorMax = new Vector2(0.68f, 0.43f);
            stack.offsetMin = Vector2.zero;
            stack.offsetMax = Vector2.zero;
            var vlg = stack.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 12;
            vlg.childControlHeight = true;
            vlg.childControlWidth = true;
            vlg.childForceExpandHeight = true;

            _continueBtn = UIStyleHelper.CreateButton("ContinueBtn", stack, "CONTINUE NIGHT SHIFT", new Color(0.18f, 0.74f, 0.42f), Color.white, 20, () => {
                _titlePanel.SetActive(false);
                onContinue?.Invoke();
            }, UIStyleHelper.InkDark, "ui_wood_plank");

            UIStyleHelper.CreateButton("NewGameBtn", stack, "WALK INTO SAL'S (NEW GAME)", new Color(0.95f, 0.42f, 0.65f), Color.white, 19, () => {
                _titlePanel.SetActive(false);
                onNewGame?.Invoke();
            }, UIStyleHelper.InkDark, "ui_wood_plank");

            UIStyleHelper.CreateButton("SettingsBtn", stack, "SAL'S POCKET PAGER (SETTINGS)", new Color(0.28f, 0.78f, 0.46f), UIStyleHelper.NeonGold, 16, () => {
                onOpenSettings?.Invoke();
            }, UIStyleHelper.InkDark, "ui_wood_plank");

            var footer = UIStyleHelper.CreateText("Footer", bg.transform, "MOUSE & KEYBOARD  •  XBOX GAMEPAD  •  TOUCH  |  ROUTE 66 FUEL & FORTUNE", 13, UIStyleHelper.CreamPaper, TextAlignmentOptions.Center, FontStyles.Normal, true, true);
            footer.rectTransform.anchorMin = new Vector2(0.05f, 0.02f);
            footer.rectTransform.anchorMax = new Vector2(0.95f, 0.08f);
            footer.rectTransform.offsetMin = Vector2.zero;
            footer.rectTransform.offsetMax = Vector2.zero;
        }

        public void ShowTitleScreen(bool hasSave)
        {
            if (_titlePanel == null) return;
            _titlePanel.SetActive(true);
            if (_continueBtn != null)
                _continueBtn.gameObject.SetActive(hasSave);
        }

        public void HideTitleScreen()
        {
            if (_titlePanel != null) _titlePanel.SetActive(false);
        }

        private void BuildVictoryPanel(Action onEndlessContinue)
        {
            var dim = UIStyleHelper.CreatePanel("VictoryPanel", _root, new Color(0.02f, 0.02f, 0.05f, 0.90f));
            UIStyleHelper.Stretch(dim.rectTransform);
            _victoryPanel = dim.gameObject;

            var card = UIStyleHelper.CreateImage("VictoryBook", dim.transform, "ui_almanac_book", true, Color.white);
            card.rectTransform.anchorMin = new Vector2(0.12f, 0.08f);
            card.rectTransform.anchorMax = new Vector2(0.88f, 0.92f);
            card.rectTransform.offsetMin = Vector2.zero;
            card.rectTransform.offsetMax = Vector2.zero;

            var head = UIStyleHelper.CreateText("VicTitle", card.transform, "* SOVEREIGN OF ROUTE 66 *", 32, new Color(0.55f, 0.12f, 0.22f), TextAlignmentOptions.Center, FontStyles.Normal, true, false);
            head.rectTransform.anchorMin = new Vector2(0.10f, 0.76f);
            head.rectTransform.anchorMax = new Vector2(0.90f, 0.89f);
            head.rectTransform.offsetMin = Vector2.zero;
            head.rectTransform.offsetMax = Vector2.zero;

            _victoryStatsText = UIStyleHelper.CreateText("VicStats", card.transform, "", 16, UIStyleHelper.InkDark, TextAlignmentOptions.Center, FontStyles.Normal, true, false);
            _victoryStatsText.rectTransform.anchorMin = new Vector2(0.12f, 0.25f);
            _victoryStatsText.rectTransform.anchorMax = new Vector2(0.88f, 0.74f);
            _victoryStatsText.rectTransform.offsetMin = Vector2.zero;
            _victoryStatsText.rectTransform.offsetMax = Vector2.zero;

            var btn = UIStyleHelper.CreateButton("EndlessBtn", card.transform, "ENTER ENDLESS HIGH-ROLLER MODE!", new Color(0.18f, 0.74f, 0.42f), Color.white, 18, () => {
                _victoryPanel.SetActive(false);
                onEndlessContinue?.Invoke();
            }, UIStyleHelper.InkDark, "ui_wood_plank");
            var brt = btn.GetComponent<RectTransform>();
            brt.anchorMin = new Vector2(0.22f, 0.11f);
            brt.anchorMax = new Vector2(0.78f, 0.22f);
            brt.offsetMin = Vector2.zero;
            brt.offsetMax = Vector2.zero;

            _victoryPanel.SetActive(false);
        }

        public void ShowVictory(GameStateData state)
        {
            if (_victoryPanel == null) return;
            TimeSpan ts = TimeSpan.FromSeconds(state.totalPlaySeconds);
            _victoryStatsText.text =
                "FROM $12 AT EXIT 49 TO THE SOVEREIGN OF ROUTE 66!\n\n" +
                $"LIFETIME FORTUNE: {MoneyFmt.Format(state.lifetimeEarned)}\n" +
                $"CARDS SCRATCHED: {state.totalCardsScratched:N0}  |  JACKPOTS: {state.totalJackpots:N0}\n" +
                $"BIGGEST PULL: {MoneyFmt.Format(state.biggestSingleWin)}\n" +
                $"SHIFT REBIRTHS: {state.shiftsCompleted}  |  HOLO STICKERS: {state.ownedStickers.Count}/12\n" +
                $"PLAY TIME: {ts.Hours:00}H {ts.Minutes:00}M {ts.Seconds:00}S";
            _victoryPanel.SetActive(true);
            SpawnConfettiBurst(new Vector2(Screen.width * 0.5f, Screen.height * 0.6f), 65);
        }

        public void ShowDialogue(List<DialogueLineDef> lines, Action onDone = null)
        {
            if (lines == null || lines.Count == 0) { onDone?.Invoke(); return; }
            _queue.Clear();
            foreach (var l in lines) _queue.Enqueue(l);
            _onDialogueFinished = onDone;
            _dialoguePanel.SetActive(true);
            NextLine();
        }

        private void NextLine()
        {
            if (_queue.Count == 0)
            {
                _dialoguePanel.SetActive(false);
                _currentLine = null;
                var cb = _onDialogueFinished;
                _onDialogueFinished = null;
                cb?.Invoke();
                return;
            }
            _currentLine = _queue.Dequeue();
            _speakerText.text = _currentLine.speaker.ToUpper();
            _bodyText.text = "";
            _visibleChars = 0;
            _typeTimer = 0f;

            string artKey = _currentLine.portrait switch
            {
                "sal" => "char_sal",
                "player" => "char_player",
                "brenda" => "char_brenda",
                "vinnie" => "char_vinnie",
                "sterling" => "char_sterling",
                "coyote" => "bobble_stage2_sticker",
                _ => "char_sal"
            };
            var sp = UIStyleHelper.LoadArt(artKey);
            _portraitImg.sprite = sp != null ? sp : UIStyleHelper.WhiteSprite;
        }

        public void AdvanceDialogue()
        {
            if (!IsDialogueOpen || _currentLine == null) return;
            if (_visibleChars < _currentLine.text.Length)
            {
                _visibleChars = _currentLine.text.Length;
                _bodyText.text = _currentLine.text;
            }
            else NextLine();
        }

        public void ShowBark(string speakerPortrait, string text, float duration = 4.2f)
        {
            if (_barkRoot == null) return;
            string key = speakerPortrait switch
            {
                "coyote" => "bobble_stage2_sticker",
                "brenda" => "char_brenda",
                "vinnie" => "char_vinnie",
                "sterling" => "char_sterling",
                _ => "char_sal"
            };
            _barkPortrait.sprite = UIStyleHelper.LoadArt(key);
            _barkText.text = text;
            _barkRoot.gameObject.SetActive(true);
            _barkTimer = duration;
        }

        public void ShowPrizeBanner(string title, string subtitle, Color borderColor, float duration = 1.9f, bool mega = false)
        {
            if (_bannerRoot == null) return;
            bool isBig = title.Contains("BIG PRIZE");
            bool isMega = mega || title.Contains("MEGA PRIZE");

            if (isBig || isMega)
            {
                _prizeArtImg.enabled = true;
                _prizeArtImg.sprite = UIStyleHelper.LoadArt(isMega ? "ui_mega_prize_text" : "ui_big_prize_text");
                _bannerCustomTitle.text = "";
            }
            else
            {
                _prizeArtImg.enabled = false;
                _bannerCustomTitle.text = title;
                _bannerCustomTitle.color = borderColor;
            }

            _bannerSub.text = subtitle;
            _bannerDuration = duration;
            _bannerTimer = duration;
            _bannerRoot.gameObject.SetActive(true);

            TriggerScreenShake(isMega ? 20f : 10f, isMega ? 0.55f : 0.30f);
            SpawnConfettiBurst(new Vector2(Screen.width * 0.5f, Screen.height * 0.52f), isMega ? 55 : 28);
        }

        public void TriggerScreenShake(float intensity, float duration)
        {
            float scale = _settings != null ? _settings.Data.screenShake : 1f;
            if (scale <= 0.01f) return;
            _shakeIntensity = Mathf.Max(_shakeIntensity, intensity * scale);
            _shakeTimer = Mathf.Max(_shakeTimer, duration);
        }

        public void SpawnFloatingText(Vector2 screenPos, string text, Color color, float fontSize = 24f)
        {
            if (_fxLayer == null) return;
            var tmp = UIStyleHelper.CreateText("FloatTxt", _fxLayer, text, fontSize, color, TextAlignmentOptions.Center, FontStyles.Normal, true, true);
            var ol = tmp.gameObject.AddComponent<Outline>();
            ol.effectColor = UIStyleHelper.InkDark;
            ol.effectDistance = new Vector2(2.5f, -2.5f);
            tmp.rectTransform.sizeDelta = new Vector2(360, 56);
            tmp.rectTransform.position = screenPos;

            _activeFx.Add(new FloatingFx
            {
                rt = tmp.rectTransform,
                txt = tmp,
                vel = new Vector2(UnityEngine.Random.Range(-32f, 32f), 105f),
                life = 1.2f,
                maxLife = 1.2f,
                gravity = false
            });
        }

        public void SpawnFlyingSprite(Vector2 screenPos, string artKey, float size = 86f, Vector2? customVel = null)
        {
            if (_fxLayer == null) return;
            var img = UIStyleHelper.CreateImage("FlyProp", _fxLayer, artKey, true, Color.white);
            img.raycastTarget = false;
            img.rectTransform.sizeDelta = new Vector2(size, size);
            img.rectTransform.position = screenPos;

            _activeFx.Add(new FloatingFx
            {
                rt = img.rectTransform,
                img = img,
                vel = customVel ?? new Vector2(UnityEngine.Random.Range(-220f, 220f), UnityEngine.Random.Range(280f, 440f)),
                rotSpeed = UnityEngine.Random.Range(-480f, 480f),
                life = 1.35f,
                maxLife = 1.35f,
                gravity = true
            });
        }

        public void SpawnFoilSparkles(Vector2 screenPos, Color color)
        {
            if (_fxLayer == null) return;
            int count = Mathf.Max(1, Mathf.RoundToInt(5 * (_settings != null ? _settings.ParticleMultiplier : 1f)));
            for (int i = 0; i < count; i++)
            {
                var rt = UIStyleHelper.CreateRect("Flake", _fxLayer);
                rt.sizeDelta = new Vector2(UnityEngine.Random.Range(7f, 14f), UnityEngine.Random.Range(4f, 8f));
                rt.position = screenPos + UnityEngine.Random.insideUnitCircle * 14f;
                var img = rt.gameObject.AddComponent<Image>();
                img.sprite = UIStyleHelper.WhiteSprite;
                img.color = Color.Lerp(color, Color.white, UnityEngine.Random.Range(0.25f, 0.8f));
                img.raycastTarget = false;

                _activeFx.Add(new FloatingFx
                {
                    rt = rt,
                    img = img,
                    vel = new Vector2(UnityEngine.Random.Range(-155f, 155f), UnityEngine.Random.Range(55f, 210f)),
                    rotSpeed = UnityEngine.Random.Range(-520f, 520f),
                    life = 0.48f,
                    maxLife = 0.48f,
                    gravity = true
                });
            }
        }

        public void SpawnConfettiBurst(Vector2 screenPos, int baseCount)
        {
            if (_fxLayer == null) return;
            int count = Mathf.Clamp(Mathf.RoundToInt(baseCount * (_settings != null ? _settings.ParticleMultiplier : 1f)), 6, 90);
            Color[] palette = { UIStyleHelper.NeonGold, UIStyleHelper.NeonCyan, UIStyleHelper.NeonPink, UIStyleHelper.NeonGreen, Color.white };
            for (int i = 0; i < count; i++)
            {
                var rt = UIStyleHelper.CreateRect("Confetti", _fxLayer);
                rt.sizeDelta = new Vector2(UnityEngine.Random.Range(10f, 18f), UnityEngine.Random.Range(10f, 18f));
                rt.position = screenPos;
                var img = rt.gameObject.AddComponent<Image>();
                img.sprite = UIStyleHelper.WhiteSprite;
                img.color = palette[i % palette.Length];
                img.raycastTarget = false;

                float ang = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                float spd = UnityEngine.Random.Range(160f, 560f);
                _activeFx.Add(new FloatingFx
                {
                    rt = rt,
                    img = img,
                    vel = new Vector2(Mathf.Cos(ang) * spd, Mathf.Sin(ang) * spd + 190f),
                    rotSpeed = UnityEngine.Random.Range(-360f, 360f),
                    life = UnityEngine.Random.Range(0.85f, 1.45f),
                    maxLife = 1.45f,
                    gravity = true
                });
            }
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;

            // Gentle fun neon marquee bob on title screen logo
            if (IsTitleOpen && _titleLogoRt != null)
            {
                float s = 1f + Mathf.Sin(Time.unscaledTime * 2.2f) * 0.025f;
                _titleLogoRt.localScale = new Vector3(s, s, 1f);
                _titleLogoRt.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(Time.unscaledTime * 1.4f) * 1.4f);
            }

            if (IsDialogueOpen && _currentLine != null)
            {
                if (_visibleChars < _currentLine.text.Length)
                {
                    float speed = 54f * (_settings != null ? _settings.Data.dialogueSpeed : 1f);
                    _typeTimer += dt * speed;
                    int next = Mathf.Min(_currentLine.text.Length, Mathf.FloorToInt(_typeTimer));
                    if (next > _visibleChars)
                    {
                        _visibleChars = next;
                        _bodyText.text = _currentLine.text.Substring(0, _visibleChars);
                        if (_visibleChars % 3 == 0)
                            _audio?.PlayVoiceBlip(_currentLine.portrait);
                    }
                }
                if (_input != null)
                {
                    _continueHintText.text = _input.GetPromptLabel("[SPACE / CLICK] CONTINUE >", "[A] CONTINUE >", "[TAP] CONTINUE >");
                    if (_input.AdvanceDialoguePressed)
                        AdvanceDialogue();
                }
            }

            if (_barkTimer > 0f)
            {
                _barkTimer -= dt;
                if (_barkTimer <= 0f && _barkRoot != null)
                    _barkRoot.gameObject.SetActive(false);
            }

            if (_bannerTimer > 0f)
            {
                _bannerTimer -= dt;
                float t = 1f - (_bannerTimer / Mathf.Max(0.01f, _bannerDuration));
                float scale = t < 0.14f ? Mathf.Lerp(0.35f, 1.12f, t / 0.14f) : (t < 0.26f ? Mathf.Lerp(1.12f, 1.0f, (t - 0.14f) / 0.12f) : 1f);
                _bannerRoot.localScale = new Vector3(scale, scale, 1f);
                if (_starburstRt != null)
                    _starburstRt.Rotate(0, 0, 26f * dt);
                if (_bannerTimer <= 0f)
                    _bannerRoot.gameObject.SetActive(false);
            }

            if (_shakeTarget != null && _shakeTimer > 0f)
            {
                _shakeTimer -= dt;
                if (_shakeTimer <= 0f)
                {
                    _shakeTarget.anchoredPosition = _shakeOrigin;
                    _shakeIntensity = 0f;
                }
                else
                {
                    _shakeTarget.anchoredPosition = _shakeOrigin + UnityEngine.Random.insideUnitCircle * _shakeIntensity;
                }
            }

            for (int i = _activeFx.Count - 1; i >= 0; i--)
            {
                var fx = _activeFx[i];
                fx.life -= dt;
                if (fx.life <= 0f)
                {
                    if (fx.rt != null) Destroy(fx.rt.gameObject);
                    _activeFx.RemoveAt(i);
                    continue;
                }
                if (fx.gravity) fx.vel.y -= 680f * dt;
                fx.rt.position += (Vector3)(fx.vel * dt);
                float a = Mathf.Clamp01(fx.life / (fx.maxLife * 0.40f));
                if (fx.txt != null)
                {
                    var c = fx.txt.color; c.a = a; fx.txt.color = c;
                }
                if (fx.img != null)
                {
                    var c = fx.img.color; c.a = a; fx.img.color = c;
                    fx.rt.Rotate(0, 0, fx.rotSpeed * dt);
                }
            }
        }
    }
}
