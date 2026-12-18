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
            public bool pixelSnap;
            public bool flip;
            public Vector2 pos;
            public bool posInit;
        }
        private readonly List<FloatingFx> _activeFx = new List<FloatingFx>();

        private RectTransform _shakeTarget;
        private float _shakeTimer;
        private float _shakeIntensity;
        private Vector2 _shakeOrigin;

        private GameObject _titlePanel;
        private RectTransform _titleLogoRt;
        private Button _continueBtn;

        private Image _starburstImg;
        private Image _ribbonImg;
        private TextMeshProUGUI _bannerWhat;
        private string _burstKey = "ui_starburst";
        private bool _burstFrameB;
        private Vector2 _titleLogoBase;
        private float _burstFlipTimer;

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
            // Teal speech strip across the top-left, fully covering the quest note while it's up (it's brief),
            // with the speaker's head framed in a little window on the left.
            var root = UIStyleHelper.CreateRect("Bark", _root);
            UIStyleHelper.Place(root, 4, 2, 336, 30, Anc.TL);
            _barkRoot = root;

            var backing = UIStyleHelper.CreatePanel("Backing", root, Pal.Ink);
            UIStyleHelper.PlaceIn(backing.rectTransform, 2, 1, 334, 28);
            backing.raycastTarget = false;
            var frame = UIStyleHelper.Slice("PortraitFrame", root, "ui_paper");
            UIStyleHelper.PlaceIn(frame.rectTransform, 0, 0, 34, 30);
            var window = UIStyleHelper.CreateRect("Window", frame.transform);
            UIStyleHelper.PlaceIn(window, 3, 3, 28, 24);
            window.gameObject.AddComponent<RectMask2D>();
            _barkPortrait = UIStyleHelper.CreateImage("Portrait", window, "portrait_sal", true);
            UIStyleHelper.PlaceIn(_barkPortrait.rectTransform, -10, -6, 48, 48);
            _barkPortrait.raycastTarget = false;

            var box = UIStyleHelper.Slice("Box", root, "ui_speech");
            UIStyleHelper.PlaceIn(box.rectTransform, 38, 0, 298, 30);
            var tail = UIStyleHelper.Pix("Tail", root, "ui_speech_tail");
            UIStyleHelper.PlaceIn(tail.rectTransform, 33, 12, 6, 5);

            _barkText = UIStyleHelper.CreateText("BarkText", box.transform, "", 40, Pal.White, TextAlignmentOptions.MidlineLeft);
            UIStyleHelper.Inset(_barkText.rectTransform, 6, 3, 6, 4);
            UIStyleHelper.AutoSize(_barkText, 20, 40);
            UIStyleHelper.SetTextFx(_barkText, UIStyleHelper.TxtFx.Shadow);

            _barkRoot.gameObject.SetActive(false);
        }

        private void BuildPrizeSplash()
        {
            _bannerRoot = UIStyleHelper.CreateRect("PrizeSplashRoot", _root);
            UIStyleHelper.Place(_bannerRoot, 90, 30, 300, 210, Anc.C);

            var sbImg = UIStyleHelper.Pix("Starburst", _bannerRoot, "ui_starburst");
            _starburstRt = sbImg.rectTransform;
            UIStyleHelper.PlaceIn(_starburstRt, 50, 0, 200, 200);
            _starburstImg = sbImg;

            _prizeArtImg = UIStyleHelper.Pix("PrizeText", _bannerRoot, "ui_big_prize_text");
            UIStyleHelper.PlaceIn(_prizeArtImg.rectTransform, 50, 60, 200, 80);

            _bannerCustomTitle = UIStyleHelper.CreateText("CustomTitle", _bannerRoot, "", 60, Pal.Gold2, TextAlignmentOptions.Center);
            UIStyleHelper.PlaceIn(_bannerCustomTitle.rectTransform, 0, 70, 300, 40);
            _bannerCustomTitle.textWrappingMode = TextWrappingModes.NoWrap;
            UIStyleHelper.AutoSize(_bannerCustomTitle, 30, 60);
            UIStyleHelper.SetTextFx(_bannerCustomTitle, UIStyleHelper.TxtFx.Outline);

            var plate = UIStyleHelper.Pix("SubRibbon", _bannerRoot, "ui_prize_ribbon");
            UIStyleHelper.PlaceIn(plate.rectTransform, 18, 150, 264, 34);
            _ribbonImg = plate;
            _bannerSub = UIStyleHelper.CreateText("BannerSub", plate.transform, "+$12,500", 75, Pal.Gold3);
            UIStyleHelper.Inset(_bannerSub.rectTransform, 24, 0, 24, 6);
            _bannerSub.textWrappingMode = TextWrappingModes.NoWrap;
            UIStyleHelper.AutoSize(_bannerSub, 37, 75);
            // what won, in small print under the ribbon
            _bannerWhat = UIStyleHelper.CreateText("BannerWhat", _bannerRoot, "", 37, Pal.White, TextAlignmentOptions.Center);
            UIStyleHelper.PlaceIn(_bannerWhat.rectTransform, 0, 184, 300, 14);
            _bannerWhat.textWrappingMode = TextWrappingModes.NoWrap;
            UIStyleHelper.AutoSize(_bannerWhat, 18, 37);
            UIStyleHelper.SetTextFx(_bannerWhat, UIStyleHelper.TxtFx.Outline);
            _bannerSub.textWrappingMode = TextWrappingModes.NoWrap;
            UIStyleHelper.SetTextFx(_bannerSub, UIStyleHelper.TxtFx.Shadow);

            _bannerRoot.gameObject.SetActive(false);
        }

        private void BuildDialogueBox()
        {
            var dim = UIStyleHelper.CreatePanel("DialogueDim", _root, Pal.A(Pal.Ink, 0.45f));
            UIStyleHelper.Stretch(dim.rectTransform);
            _dialoguePanel = dim.gameObject;
            dim.gameObject.AddComponent<Button>().onClick.AddListener(AdvanceDialogue);

            var box = UIStyleHelper.Slice("DialogueBox", dim.transform, "ui_speech");
            UIStyleHelper.Place(box.rectTransform, 28, 194, 424, 70, Anc.BC);

            // Portrait on a little paper polaroid
            var frame = UIStyleHelper.Slice("PortraitFrame", box.transform, "ui_paper");
            UIStyleHelper.PlaceIn(frame.rectTransform, -6, -14, 60, 60);
            _portraitImg = UIStyleHelper.CreateImage("Portrait", frame.transform, "portrait_sal", true);
            UIStyleHelper.PlaceIn(_portraitImg.rectTransform, 6, 5, 48, 48);
            _portraitImg.raycastTarget = false;

            _speakerText = UIStyleHelper.Label(box.transform, "Sal", 62, 4, 200, 14, 40, Pal.Gold2, TextAlignmentOptions.MidlineLeft, UIStyleHelper.TxtFx.Shadow);

            _bodyText = UIStyleHelper.CreateText("Body", box.transform, "", 30, Pal.White, TextAlignmentOptions.TopLeft);
            UIStyleHelper.PlaceIn(_bodyText.rectTransform, 62, 19, 352, 40);
            _bodyText.lineSpacing = -10f;
            UIStyleHelper.AutoSize(_bodyText, 20, 30);
            UIStyleHelper.SetTextFx(_bodyText, UIStyleHelper.TxtFx.Shadow);

            _continueHintText = UIStyleHelper.Label(box.transform, "[SPACE] >", 250, 57, 168, 10, 20, Pal.Teal2, TextAlignmentOptions.MidlineRight, UIStyleHelper.TxtFx.Shadow);

            _dialoguePanel.SetActive(false);
        }

        private Image _titleTwinkle, _titleBulbs, _farCarHead, _farCarTail;
        private RectTransform _titleArtRt;
        private float _titleClock, _twinkleClock, _farCarX, _puffClock;
        private int _bulbPhase;
        private class Puff { public RectTransform rt; public Image img; public float x, y, age; }
        private readonly List<Puff> _puffs = new List<Puff>();

        /// <summary>Title screen ambience. Everything steps on whole art pixels and swaps hand-drawn frames.</summary>
        private void AnimateTitle(float dt)
        {
            if (_titleArtRt == null) return;
            _titleClock += dt;
            // marquee chase: 3-phase, ~6 steps a second
            int phase = Mathf.FloorToInt(_titleClock * 6f) % 3;
            if (phase != _bulbPhase) { _bulbPhase = phase; _titleBulbs.sprite = UIStyleHelper.LoadArt("fx_title_bulbs_" + phase); }
            // twinkles: show a random frame briefly, then nothing for a beat
            _twinkleClock -= dt;
            if (_twinkleClock <= 0f)
            {
                bool show = !_titleTwinkle.enabled;
                _titleTwinkle.enabled = show;
                if (show) _titleTwinkle.sprite = UIStyleHelper.LoadArt("fx_title_twinkle_" + UnityEngine.Random.Range(0, 4));
                _twinkleClock = show ? UnityEngine.Random.Range(0.12f, 0.22f) : UnityEngine.Random.Range(0.25f, 0.7f);
            }
            // far highway: a car's headlights crawl along the mesa line, hidden behind cactus/pillars/store
            _farCarX += dt * 16f;
            if (_farCarX > 330f) _farCarX = -UnityEngine.Random.Range(40f, 160f);
            int cx = Mathf.RoundToInt(_farCarX);
            bool hidden = cx < 36 || (cx >= 50 && cx <= 60) || (cx >= 266 && cx <= 277) || cx > 316;
            _farCarHead.enabled = _farCarTail.enabled = !hidden;
            UIStyleHelper.PlaceIn(_farCarHead.rectTransform, cx + 1, 161, 2, 1);
            UIStyleHelper.PlaceIn(_farCarTail.rectTransform, cx, 161, 1, 1);
            // exhaust: a puff every ~0.4s from under the popped hood, rising and drifting right
            _puffClock -= dt;
            if (_puffClock <= 0f && _puffs.Count < 12)
            {
                _puffClock = UnityEngine.Random.Range(0.32f, 0.5f);
                var img = UIStyleHelper.Pix("Puff", _titleArtRt, "fx_puff_0");
                img.raycastTarget = false;
                _puffs.Add(new Puff { rt = img.rectTransform, img = img, x = 212 + UnityEngine.Random.Range(-1f, 1f), y = 190 });
            }
            for (int i = _puffs.Count - 1; i >= 0; i--)
            {
                var p = _puffs[i];
                p.age += dt;
                p.x += dt * (9f + p.age * 5f);
                p.y -= dt * (15f - p.age * 2.5f);
                string key = p.age < 0.4f ? "fx_puff_0" : p.age < 0.9f ? "fx_puff_1" : p.age < 1.5f ? "fx_puff_2" :
                             p.age < 2.2f ? "fx_puff_3" : p.age < 2.6f ? "fx_puff_fade_0" : "fx_puff_fade_1";
                if (p.age > 3.0f) { Destroy(p.rt.gameObject); _puffs.RemoveAt(i); continue; }
                var spr = UIStyleHelper.LoadArt(key);
                if (p.img.sprite != spr) p.img.sprite = spr;
                var n = UIStyleHelper.NativeSize(key) / UIStyleHelper.PX;
                UIStyleHelper.PlaceIn(p.rt, Mathf.Round(p.x - n.x / 2f), Mathf.Round(p.y - n.y / 2f), n.x, n.y);
            }
        }

        private void BuildTitleScreen(Action onNewGame, Action onContinue, Action onOpenSettings)
        {
            var bg = UIStyleHelper.CreatePanel("TitleScreen", _root, Pal.Ink);
            UIStyleHelper.Stretch(bg.rectTransform);
            bg.raycastTarget = true;
            _titlePanel = bg.gameObject;

            var art = UIStyleHelper.Pix("TitleArt", bg.transform, "bg_title");
            UIStyleHelper.Place(art.rectTransform, 0, 0, 480, 270, Anc.C);

            // living night: twinkling stars, a chasing marquee, a distant car on the far highway, exhaust puffs
            _titleTwinkle = UIStyleHelper.Pix("Twinkle", art.transform, "fx_title_twinkle_0");
            UIStyleHelper.Stretch(_titleTwinkle.rectTransform);
            _titleBulbs = UIStyleHelper.Pix("Bulbs", art.transform, "fx_title_bulbs_0");
            UIStyleHelper.Stretch(_titleBulbs.rectTransform);
            _farCarHead = UIStyleHelper.CreatePanel("FarCarHead", art.transform, Pal.White);
            _farCarTail = UIStyleHelper.CreatePanel("FarCarGlow", art.transform, Pal.Gold3);
            foreach (var g in new Graphic[] { _titleTwinkle, _titleBulbs, _farCarHead, _farCarTail }) g.raycastTarget = false;
            _titleArtRt = art.rectTransform;
            _farCarX = -40f;

            var logo = UIStyleHelper.Pix("Logo", bg.transform, "ui_title_logo");
            _titleLogoRt = logo.rectTransform;
            UIStyleHelper.Place(_titleLogoRt, 120, 16, 240, 96, Anc.C);
            _titleLogoBase = _titleLogoRt.anchoredPosition;

            // Buttons sit on the road strip at the bottom of the painting, clear of the car and the store.
            var stack = UIStyleHelper.CreateRect("Buttons", bg.transform);
            UIStyleHelper.Place(stack, 60, 238, 360, 22, Anc.C);
            var hlg = stack.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 10 * UIStyleHelper.PX;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlHeight = true;
            hlg.childControlWidth = true;
            hlg.childForceExpandHeight = true;
            hlg.childForceExpandWidth = false;

            Button Add(string name, string label, string style, Action a)
            {
                var b = UIStyleHelper.Btn(name, stack, label, style, 40, a);
                b.gameObject.AddComponent<LayoutElement>().preferredWidth = 108 * UIStyleHelper.PX;
                return b;
            }
            _continueBtn = Add("ContinueBtn", "Continue Shift", "lime", () => { _titlePanel.SetActive(false); onContinue?.Invoke(); });
            Add("NewGameBtn", "New Game", "pink", () => { _titlePanel.SetActive(false); onNewGame?.Invoke(); });
            Add("SettingsBtn", "Settings", "paper", () => onOpenSettings?.Invoke());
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
            var dim = UIStyleHelper.CreatePanel("VictoryPanel", _root, Pal.A(Pal.Ink, 0.9f));
            UIStyleHelper.Stretch(dim.rectTransform);
            dim.raycastTarget = true;
            _victoryPanel = dim.gameObject;

            var book = UIStyleHelper.Pix("VictoryBook", dim.transform, "ui_book_open");
            UIStyleHelper.Place(book.rectTransform, 90, 40, 300, 190, Anc.C);

            var head = UIStyleHelper.Label(book.transform, "King of Route 66", 20, 14, 260, 20, 50, Pal.Red1, TextAlignmentOptions.Center);
            head.textWrappingMode = TextWrappingModes.NoWrap;
            _victoryStatsText = UIStyleHelper.CreateText("VicStats", book.transform, "", 30, Pal.Ink, TextAlignmentOptions.Top);
            UIStyleHelper.PlaceIn(_victoryStatsText.rectTransform, 24, 40, 252, 110);
            UIStyleHelper.AutoSize(_victoryStatsText, 20, 30);

            var btn = UIStyleHelper.Btn("EndlessBtn", book.transform, "Keep Scratching (Endless)", "lime", 30, () =>
            {
                _victoryPanel.SetActive(false);
                onEndlessContinue?.Invoke();
            });
            UIStyleHelper.PlaceIn(btn.GetComponent<RectTransform>(), 70, 156, 160, 20);

            _victoryPanel.SetActive(false);
        }

        public void ShowVictory(GameStateData state)
        {
            if (_victoryPanel == null) return;
            TimeSpan ts = TimeSpan.FromSeconds(state.totalPlaySeconds);
            _victoryStatsText.text =
                "From $12 at Exit 49 to the King of Route 66.\n\n" +
                $"Lifetime fortune: {MoneyFmt.Format(state.lifetimeEarned)}\n" +
                $"Tickets scratched: {state.totalCardsScratched:N0}   Jackpots: {state.totalJackpots:N0}\n" +
                $"Biggest pull: {MoneyFmt.Format(state.biggestSingleWin)}\n" +
                $"Shift rebirths: {state.shiftsCompleted}   Stickers: {state.ownedStickers.Count}/12\n" +
                $"Play time: {(int)ts.TotalHours}h {ts.Minutes:00}m";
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
            _bodyText.text = "";
            _visibleChars = 0;
            _typeTimer = 0f;

            _speakerText.text = _currentLine.speaker == "Player" ? "You" : _currentLine.speaker;
            _portraitImg.sprite = PortraitFor(_currentLine.portrait, _currentLine.text);
        }

        /// <summary>Portrait sprite for a speaker; Sal gets happy/worried variants based on what he's saying.</summary>
        public static Sprite PortraitFor(string who, string line = null)
        {
            who = string.IsNullOrEmpty(who) ? "sal" : who.ToLowerInvariant();
            string key = "portrait_" + who;
            if (who == "sal" && !string.IsNullOrEmpty(line))
            {
                string l = line.ToLowerInvariant();
                if (l.Contains("!") && (l.Contains("win") || l.Contains("whoa") || l.Contains("jackpot") || l.Contains("prize") || l.Contains("money")))
                    key = "portrait_sal_happy";
                else if (l.Contains("broke") || l.Contains("audit") || l.Contains("uh") || l.Contains("sorry") || l.Contains("ouch"))
                    key = "portrait_sal_worried";
            }
            return UIStyleHelper.LoadArt(key) ?? UIStyleHelper.LoadArt("portrait_sal") ?? UIStyleHelper.WhiteSprite;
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
            _barkPortrait.sprite = PortraitFor(speakerPortrait, text);
            // barks arrive as  SAL: "line"  — the portrait already says who's talking
            int q = text.IndexOf(": \"", StringComparison.Ordinal);
            if (q > 0 && q < 14 && text.EndsWith("\"")) text = text.Substring(q + 3, text.Length - q - 4);
            _barkText.text = text;
            _barkRoot.gameObject.SetActive(true);
            _barkTimer = duration;
        }

        public void ShowPrizeBanner(string title, string subtitle, Color borderColor, float duration = 1.9f, bool mega = false)
        {
            if (_bannerRoot == null) return;
            bool isBig = title.Contains("BIG PRIZE");
            bool isMega = mega || title.Contains("MEGA PRIZE");

            bool isJackpot = title.Contains("JACKPOT");
            _burstKey = isMega ? "ui_starburst_mega" : "ui_starburst";
            _burstFrameB = false;
            _starburstImg.sprite = UIStyleHelper.LoadArt(_burstKey);
            if (_ribbonImg != null) _ribbonImg.sprite = UIStyleHelper.LoadArt(isMega ? "ui_prize_ribbon_mega" : "ui_prize_ribbon");
            if (isBig || isMega || isJackpot)
            {
                string key = isMega ? "ui_mega_prize_text" : (isJackpot ? "ui_jackpot_text" : "ui_big_prize_text");
                _prizeArtImg.enabled = true;
                _prizeArtImg.sprite = UIStyleHelper.LoadArt(key);
                var sz = UIStyleHelper.NativeSize(key);
                _prizeArtImg.rectTransform.sizeDelta = sz;
                _prizeArtImg.rectTransform.anchoredPosition = new Vector2(150 * UIStyleHelper.PX, -100 * UIStyleHelper.PX);
                _bannerCustomTitle.text = "";
                _starburstImg.enabled = true;
            }
            else
            {
                _prizeArtImg.enabled = false;
                _bannerCustomTitle.text = title;
                _bannerCustomTitle.color = borderColor;
                _starburstImg.enabled = true;
            }

            // "WHAT WON  +$AMOUNT" -> amount on the ribbon, description underneath
            string amount = subtitle, what = "";
            int plus = subtitle.LastIndexOf('+');
            if (plus > 0 && plus < subtitle.Length - 1)
            {
                amount = subtitle.Substring(plus).Trim();
                what = subtitle.Substring(0, plus).Trim();
            }
            _bannerSub.text = amount;
            if (_bannerWhat != null) _bannerWhat.text = what;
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

        public void SpawnFloatingText(Vector2 screenPos, string text, Color color, float fontSize = 30f)
        {
            if (_fxLayer == null) return;
            var tmp = UIStyleHelper.CreateText("FloatTxt", _fxLayer, text, fontSize, color, TextAlignmentOptions.Center);
            UIStyleHelper.SetTextFx(tmp, UIStyleHelper.TxtFx.Outline);
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.rectTransform.sizeDelta = new Vector2(480, 80);
            tmp.rectTransform.position = screenPos;

            _activeFx.Add(new FloatingFx
            {
                rt = tmp.rectTransform,
                txt = tmp,
                vel = new Vector2(UnityEngine.Random.Range(-24f, 24f), 120f),
                life = 1.2f,
                maxLife = 1.2f,
                gravity = false,
                pixelSnap = true
            });
        }

        public void SpawnFlyingSprite(Vector2 screenPos, string artKey, float size = 64f, Vector2? customVel = null)
        {
            if (_fxLayer == null) return;
            var img = UIStyleHelper.CreateImage("FlyProp", _fxLayer, artKey, true);
            img.raycastTarget = false;
            var nat = UIStyleHelper.NativeSize(artKey);
            img.rectTransform.sizeDelta = nat.x > 0 ? nat : new Vector2(size, size);
            img.rectTransform.position = screenPos;

            _activeFx.Add(new FloatingFx
            {
                rt = img.rectTransform,
                img = img,
                vel = customVel ?? new Vector2(UnityEngine.Random.Range(-220f, 220f), UnityEngine.Random.Range(300f, 460f)),
                life = 1.3f,
                maxLife = 1.3f,
                gravity = true,
                pixelSnap = true
            });
        }

        public void SpawnFoilSparkles(Vector2 screenPos, Color color)
        {
            if (_fxLayer == null) return;
            int count = Mathf.Max(1, Mathf.RoundToInt(4 * (_settings != null ? _settings.ParticleMultiplier : 1f)));
            for (int i = 0; i < count; i++)
            {
                var img = UIStyleHelper.CreateImage("Flake", _fxLayer, "fx_foil_flake_" + UnityEngine.Random.Range(0, 3), true, color);
                img.raycastTarget = false;
                img.rectTransform.sizeDelta = new Vector2(16, 16);
                img.rectTransform.position = screenPos + UnityEngine.Random.insideUnitCircle * 16f;
                _activeFx.Add(new FloatingFx
                {
                    rt = img.rectTransform,
                    img = img,
                    vel = new Vector2(UnityEngine.Random.Range(-170f, 170f), UnityEngine.Random.Range(60f, 220f)),
                    life = 0.5f,
                    maxLife = 0.5f,
                    gravity = true,
                    pixelSnap = true
                });
            }
        }

        public void SpawnConfettiBurst(Vector2 screenPos, int baseCount)
        {
            if (_fxLayer == null) return;
            int count = Mathf.Clamp(Mathf.RoundToInt(baseCount * (_settings != null ? _settings.ParticleMultiplier : 1f)), 6, 90);
            for (int i = 0; i < count; i++)
            {
                string key = i % 7 == 0 ? "fx_spark" : (i % 5 == 0 ? "fx_coin_bit" : "fx_confetti_" + (i % 4));
                var img = UIStyleHelper.CreateImage("Confetti", _fxLayer, key, true);
                img.raycastTarget = false;
                img.rectTransform.sizeDelta = UIStyleHelper.NativeSize(key);
                img.rectTransform.position = screenPos;

                float ang = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                float spd = UnityEngine.Random.Range(180f, 600f);
                _activeFx.Add(new FloatingFx
                {
                    rt = img.rectTransform,
                    img = img,
                    vel = new Vector2(Mathf.Cos(ang) * spd, Mathf.Sin(ang) * spd + 200f),
                    life = UnityEngine.Random.Range(0.9f, 1.5f),
                    maxLife = 1.5f,
                    gravity = true,
                    pixelSnap = true,
                    flip = key.StartsWith("fx_confetti")
                });
            }
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;

            // Gentle fun neon marquee bob on title screen logo
            if (IsTitleOpen) AnimateTitle(dt);
            if (IsTitleOpen && _titleLogoRt != null)
            {
                // lazy one-pixel float, like a sign on a spring
                float bob = Mathf.Round(Mathf.Sin(Time.unscaledTime * 2.2f) * 1.4f);
                _titleLogoRt.anchoredPosition = _titleLogoBase + new Vector2(0, bob * UIStyleHelper.PX);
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
                // Pixel-safe pop: discrete scales where one art pixel stays a whole number of screen pixels
                // at 1080p (4px -> 2px -> 5px -> 4px). No smooth tweening, which would smear the lettering.
                float elapsed = _bannerDuration - _bannerTimer;
                float scale = elapsed < 0.05f ? 0.5f : (elapsed < 0.13f ? 1.25f : 1f);
                _bannerRoot.localScale = new Vector3(scale, scale, 1f);
                // flicker: swap between two hand-drawn burst frames (spikes offset half a step) — no smeary rotation
                _burstFlipTimer += dt;
                if (_starburstImg != null && _burstFlipTimer > 0.08f)
                {
                    _burstFlipTimer = 0f;
                    _burstFrameB = !_burstFrameB;
                    _starburstImg.sprite = UIStyleHelper.LoadArt(_burstKey + (_burstFrameB ? "_b" : ""));
                }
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
                    Vector2 o = UnityEngine.Random.insideUnitCircle * _shakeIntensity;
                    float p = UIStyleHelper.PX;
                    _shakeTarget.anchoredPosition = _shakeOrigin + new Vector2(Mathf.Round(o.x / p) * p, Mathf.Round(o.y / p) * p);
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
                if (!fx.posInit) { fx.pos = fx.rt.position; fx.posInit = true; }
                fx.pos += fx.vel * dt;
                // snap to the art-pixel grid in screen space so particles never land between pixels
                float step = UIStyleHelper.PX * (_root != null ? _root.lossyScale.x : 1f);
                fx.rt.position = fx.pixelSnap && step > 0.5f
                    ? new Vector3(Mathf.Round(fx.pos.x / step) * step, Mathf.Round(fx.pos.y / step) * step, 0f)
                    : (Vector3)fx.pos;
                // pixel fade: blink out during the last 30% instead of alpha-blending
                bool visible = fx.life > fx.maxLife * 0.3f || Mathf.FloorToInt(fx.life * 20f) % 2 == 0;
                if (fx.txt != null) fx.txt.enabled = visible;
                if (fx.img != null)
                {
                    fx.img.enabled = visible;
                    if (fx.flip && Mathf.FloorToInt(fx.life * 12f) % 2 == 0)
                        fx.rt.localScale = new Vector3(-fx.rt.localScale.x, fx.rt.localScale.y, 1f);
                }
            }
        }
    }
}
