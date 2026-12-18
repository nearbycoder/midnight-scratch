using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MidnightScratch
{
    /// <summary>
    /// Tactile metallic scratch-off card renderer & pixel-mask foil eraser!
    /// Now upgraded with:
    ///   - Thick white die-cut sticker border & chunky dark ink outline + hard cast shadow (video art style!)
    ///   - REAL hand-illustrated cartoon symbol sprites inside every single scratch spot!
    ///   - Juicy slam-in bounce & organic desk tilt (-2.4°..+2.4°) on every dealt card!
    /// </summary>
    public class ScratchFoilWidget : MonoBehaviour
    {
        private const int TexSize = 256;

        public ScratchCardRoll ActiveRoll { get; private set; }
        public bool IsCompleted { get; private set; }
        public RectTransform CardRect { get; private set; }

        public event Action<ScratchCardRoll> OnCardCompleted;
        public event Action<Vector2, Color> OnScratchSparkle;
        public event Action<Vector2, string, Color> OnSpotPopped;

        private Image _cardArtImg;
        private Image _holoBorderImg;
        private TextMeshProUGUI _titleText;
        private TextMeshProUGUI _badgeText;
        private TextMeshProUGUI _resultBannerText;
        private RectTransform _playAreaRect;
        private RawImage _foilImage;
        private Texture2D _foilTex;
        private Color32[] _foilPixels;
        private bool _foilDirty;

        private readonly List<RectTransform> _spotRects = new List<RectTransform>();
        private readonly List<Image> _spotBgs = new List<Image>();
        private readonly List<Rect> _spotUvRects = new List<Rect>();
        private readonly List<bool> _spotRevealed = new List<bool>();
        private readonly List<float> _spotPunchTimer = new List<float>();

        private Vector2? _lastScratchUv;
        private float _sparkleCooldown;
        private float _slamAnimTimer;
        private float _targetTilt;
        private bool _initialized;

        private ScratchEngine _engine;
        private GameStateData _state;
        private SettingsManager _settings;
        private AudioManager _audio;
        private InputRouter _input;

        public void Initialize(ScratchEngine engine, GameStateData state, SettingsManager settings, AudioManager audio, InputRouter input)
        {
            _engine = engine;
            _state = state;
            _settings = settings;
            _audio = audio;
            _input = input;

            if (_initialized) return;
            _initialized = true;

            CardRect = GetComponent<RectTransform>();
            if (CardRect == null) CardRect = gameObject.AddComponent<RectTransform>();
            CardRect.sizeDelta = new Vector2(420, 560);

            // Hard offset desk cast shadow (like the video!)
            var shadow = UIStyleHelper.CreatePanel("CastShadow", CardRect, new Color(0.02f, 0.06f, 0.04f, 0.62f));
            UIStyleHelper.Stretch(shadow.rectTransform, 14, -18, -18, 14);

            // Outer dark comic ink rim
            var outerInk = UIStyleHelper.CreatePanel("OuterInk", CardRect, UIStyleHelper.InkDark);
            UIStyleHelper.Stretch(outerInk.rectTransform, -10, -10, -10, -10);

            // Crisp thick white die-cut sticker border (signature look of the reference video!)
            _holoBorderImg = UIStyleHelper.CreatePanel("StickerBorder", CardRect, new Color(0.97f, 0.96f, 0.92f, 1f));
            UIStyleHelper.Stretch(_holoBorderImg.rectTransform, -6, -6, -6, -6);

            // Main illustrated card front art
            var artRt = UIStyleHelper.CreateRect("CardArt", CardRect);
            UIStyleHelper.Stretch(artRt);
            _cardArtImg = artRt.gameObject.AddComponent<Image>();
            _cardArtImg.preserveAspect = false;

            // Chunky top ribbon banner
            var topBar = UIStyleHelper.CreatePanel("TopTitleBar", CardRect, new Color(0.09f, 0.06f, 0.14f, 0.92f), UIStyleHelper.NeonGold, 3f);
            topBar.rectTransform.anchorMin = new Vector2(0.06f, 0.875f);
            topBar.rectTransform.anchorMax = new Vector2(0.94f, 0.965f);
            topBar.rectTransform.offsetMin = Vector2.zero;
            topBar.rectTransform.offsetMax = Vector2.zero;

            _titleText = UIStyleHelper.CreateText("Title", topBar.transform, "LUCKY PENNY", 20, UIStyleHelper.NeonGold, TextAlignmentOptions.Center, FontStyles.Normal, true, true);
            _titleText.enableAutoSizing = true;
            _titleText.fontSizeMin = 13;
            _titleText.fontSizeMax = 21;
            UIStyleHelper.Stretch(_titleText.rectTransform, 8, 2, 8, 2);

            // Rule & level ribbon pill
            var badgeBg = UIStyleHelper.CreatePanel("BadgePill", CardRect, new Color(0.11f, 0.15f, 0.24f, 0.95f), UIStyleHelper.InkDark, 2.5f);
            badgeBg.rectTransform.anchorMin = new Vector2(0.12f, 0.812f);
            badgeBg.rectTransform.anchorMax = new Vector2(0.88f, 0.868f);
            badgeBg.rectTransform.offsetMin = Vector2.zero;
            badgeBg.rectTransform.offsetMax = Vector2.zero;
            _badgeText = UIStyleHelper.CreateText("BadgeText", badgeBg.transform, "LVL 0 • MATCH 2", 12, Color.white);
            _badgeText.enableAutoSizing = true;
            _badgeText.fontSizeMin = 9;
            _badgeText.fontSizeMax = 13;
            UIStyleHelper.Stretch(_badgeText.rectTransform, 6, 1, 6, 1);

            // Central play zone (aligns directly with our illustrated metallic frame!)
            _playAreaRect = UIStyleHelper.CreateRect("PlayArea", CardRect);
            _playAreaRect.anchorMin = new Vector2(0.135f, 0.105f);
            _playAreaRect.anchorMax = new Vector2(0.865f, 0.625f);
            _playAreaRect.offsetMin = Vector2.zero;
            _playAreaRect.offsetMax = Vector2.zero;

            var playBg = _playAreaRect.gameObject.AddComponent<Image>();
            playBg.sprite = UIStyleHelper.WhiteSprite;
            playBg.color = new Color(0.11f, 0.15f, 0.20f, 0.98f);

            // Foil overlay RawImage (rendered ON TOP of all illustrated symbol spots!)
            var foilRt = UIStyleHelper.CreateRect("FoilOverlay", _playAreaRect);
            UIStyleHelper.Stretch(foilRt);
            _foilImage = foilRt.gameObject.AddComponent<RawImage>();
            _foilTex = new Texture2D(TexSize, TexSize, TextureFormat.RGBA32, false);
            _foilTex.filterMode = FilterMode.Bilinear;
            _foilTex.wrapMode = TextureWrapMode.Clamp;
            _foilPixels = new Color32[TexSize * TexSize];
            _foilImage.texture = _foilTex;

            // Result footer banner
            var resBg = UIStyleHelper.CreatePanel("ResultStrip", CardRect, new Color(0.08f, 0.06f, 0.12f, 0.94f), UIStyleHelper.NeonGreen, 2.5f);
            resBg.rectTransform.anchorMin = new Vector2(0.07f, 0.015f);
            resBg.rectTransform.anchorMax = new Vector2(0.93f, 0.092f);
            resBg.rectTransform.offsetMin = Vector2.zero;
            resBg.rectTransform.offsetMax = Vector2.zero;
            _resultBannerText = UIStyleHelper.CreateText("ResultText", resBg.transform, "RUB FOIL WITH COIN!", 14, UIStyleHelper.CreamPaper, TextAlignmentOptions.Center, FontStyles.Normal, true, true);
            _resultBannerText.enableAutoSizing = true;
            _resultBannerText.fontSizeMin = 10;
            _resultBannerText.fontSizeMax = 15;
            UIStyleHelper.Stretch(_resultBannerText.rectTransform, 6, 2, 6, 2);
        }

        public void LoadCard(ScratchCardRoll roll)
        {
            ActiveRoll = roll;
            IsCompleted = false;
            _lastScratchUv = null;
            _slamAnimTimer = 1f;
            _targetTilt = UnityEngine.Random.Range(-2.2f, 2.2f);

            var card = roll.card;
            Color accent = MoneyFmt.ParseHex(card.accentColor, UIStyleHelper.NeonGold);
            Color foilColor = MoneyFmt.ParseHex(card.foilColor, new Color(0.75f, 0.78f, 0.84f));

            var sp = UIStyleHelper.LoadArt(card.artKey);
            _cardArtImg.sprite = sp != null ? sp : UIStyleHelper.WhiteSprite;
            _cardArtImg.color = sp != null ? Color.white : foilColor;

            _holoBorderImg.color = roll.isHoloFoil ? UIStyleHelper.NeonGold : new Color(0.97f, 0.96f, 0.92f, 1f);
            _titleText.text = card.name.ToUpper();
            _titleText.color = accent;

            string rule = card.mechanic switch
            {
                "Match2" => "MATCH 2 TO WIN",
                "Match3" => "MATCH 3 TO WIN",
                "Match3Wild" => "MATCH 3 + 2X WILDS",
                "AddSubtract" => "ADDS / SUBTRACTS!",
                "PickADoor" => "CRACK 1 VAULT!",
                "BingoLine" => "3-IN-A-ROW BINGO!",
                "GrandFinale" => "MYTHIC FINALE!",
                _ => "SCRATCH TO WIN"
            };
            _badgeText.text = roll.isHoloFoil
                ? $"* 3X HOLO FOIL * {rule}"
                : $"LVL {roll.cardLevel} - {rule}";
            _badgeText.color = roll.isHoloFoil ? UIStyleHelper.NeonGold : Color.white;

            _resultBannerText.text = card.mechanic == "PickADoor"
                ? "PICK ONE VAULT DOOR TO CRACK!"
                : "DRAG COIN TO SCRATCH FOIL!";
            _resultBannerText.color = UIStyleHelper.CreamPaper;

            RebuildSpots(roll);
            GenerateFoilTexture(foilColor, roll.isHoloFoil);
            _foilImage.transform.SetAsLastSibling();
        }

        private void RebuildSpots(ScratchCardRoll roll)
        {
            foreach (var r in _spotRects)
                if (r != null) Destroy(r.gameObject);
            _spotRects.Clear();
            _spotBgs.Clear();
            _spotUvRects.Clear();
            _spotRevealed.Clear();
            _spotPunchTimer.Clear();

            int n = roll.spots.Count;
            int cols = n <= 3 ? n : (n <= 6 ? 3 : (n == 8 ? 4 : 3));
            int rows = Mathf.CeilToInt((float)n / cols);
            float padX = 0.04f;
            float padY = 0.05f;
            float cellW = (1f - padX * (cols + 1)) / cols;
            float cellH = (1f - padY * (rows + 1)) / rows;

            for (int i = 0; i < n; i++)
            {
                int r = i / cols;
                int c = i % cols;
                int itemsInRow = Mathf.Min(cols, n - r * cols);
                float rowOffset = (cols - itemsInRow) * (cellW + padX) * 0.5f;

                float xMin = padX + rowOffset + c * (cellW + padX);
                float yMax = 1f - padY - r * (cellH + padY);
                float yMin = yMax - cellH;

                var spotBg = UIStyleHelper.CreatePanel($"Spot_{i}", _playAreaRect, new Color(0.16f, 0.21f, 0.28f, 1f), UIStyleHelper.InkDark, 2.5f);
                var rt = spotBg.rectTransform;
                rt.anchorMin = new Vector2(xMin, yMin);
                rt.anchorMax = new Vector2(xMin + cellW, yMax);
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;

                var sym = roll.spots[i];
                bool isNeg = sym.basePayout < 0;
                Color symColor = sym.isJackpot
                    ? UIStyleHelper.NeonGold
                    : (isNeg ? UIStyleHelper.DangerRed : (sym.id.Contains("wild") ? UIStyleHelper.NeonPink : UIStyleHelper.CreamPaper));

                // REAL HAND-ILLUSTRATED CARTOON SYMBOL SPRITE!
                var iconRt = UIStyleHelper.CreateRect("SymIcon", rt);
                iconRt.anchorMin = new Vector2(0.10f, 0.26f);
                iconRt.anchorMax = new Vector2(0.90f, 0.94f);
                iconRt.offsetMin = Vector2.zero;
                iconRt.offsetMax = Vector2.zero;
                var iconImg = iconRt.gameObject.AddComponent<Image>();
                iconImg.sprite = UIStyleHelper.LoadSymbolSprite(sym.id);
                iconImg.preserveAspect = true;
                iconImg.raycastTarget = false;

                // Crisp pixel caption / value below the cartoon icon
                string valLine = roll.card.mechanic == "AddSubtract"
                    ? MoneyFmt.Format(sym.basePayout, true)
                    : (roll.card.mechanic == "PickADoor" ? MoneyFmt.Format(sym.basePayout) : sym.name.Split(' ')[0].ToUpper());
                bool cb = _settings != null && _settings.Data.colorblindTags;
                if (cb) valLine += sym.isJackpot ? " [JP]" : (isNeg ? " [-]" : "");

                var lbl = UIStyleHelper.CreateText("SymLabel", rt, valLine, 12f, symColor, TextAlignmentOptions.Center, FontStyles.Normal, true, true);
                lbl.enableAutoSizing = true;
                lbl.fontSizeMin = 8f;
                lbl.fontSizeMax = n >= 8 ? 11f : 13f;
                lbl.rectTransform.anchorMin = new Vector2(0.03f, 0.02f);
                lbl.rectTransform.anchorMax = new Vector2(0.97f, 0.27f);
                lbl.rectTransform.offsetMin = Vector2.zero;
                lbl.rectTransform.offsetMax = Vector2.zero;

                _spotRects.Add(rt);
                _spotBgs.Add(spotBg);
                _spotUvRects.Add(new Rect(xMin, yMin, cellW, cellH));
                _spotRevealed.Add(false);
                _spotPunchTimer.Add(0f);
            }
        }

        private void GenerateFoilTexture(Color baseFoil, bool isHolo)
        {
            for (int y = 0; y < TexSize; y++)
            {
                float fy = (float)y / TexSize;
                for (int x = 0; x < TexSize; x++)
                {
                    float fx = (float)x / TexSize;
                    float stripe = Mathf.Sin((fx + fy) * 44f) * 0.085f + Mathf.Sin((fx - fy * 0.5f) * 90f) * 0.04f;
                    float grain = (((x * 374761393 + y * 668265263) ^ (x * y)) & 255) / 255f * 0.10f - 0.05f;

                    Color c = isHolo
                        ? Color.HSVToRGB((fx * 0.65f + fy * 0.45f) % 1f, 0.55f, 0.94f)
                        : Color.Lerp(new Color(0.76f, 0.80f, 0.86f), baseFoil, 0.34f);

                    c.r = Mathf.Clamp01(c.r + stripe + grain);
                    c.g = Mathf.Clamp01(c.g + stripe + grain);
                    c.b = Mathf.Clamp01(c.b + stripe + grain);
                    c.a = 1f;

                    // Chunky recessed foil tile seams around each scratch spot
                    for (int s = 0; s < _spotUvRects.Count; s++)
                    {
                        var r = _spotUvRects[s];
                        if (fx >= r.xMin && fx <= r.xMax && fy >= r.yMin && fy <= r.yMax)
                        {
                            float edge = Mathf.Min(Mathf.Min(fx - r.xMin, r.xMax - fx), Mathf.Min(fy - r.yMin, r.yMax - fy));
                            if (edge < 0.015f)
                            {
                                c *= 0.62f;
                                c.a = 1f;
                            }
                        }
                    }
                    _foilPixels[y * TexSize + x] = c;
                }
            }
            _foilTex.SetPixels32(_foilPixels);
            _foilTex.Apply(false);
            _foilDirty = false;
        }

        private void Update()
        {
            if (!_initialized) return;

            // Card slam-in juicy bounce + subtle handmade desk tilt!
            if (_slamAnimTimer > 0f)
            {
                _slamAnimTimer = Mathf.Max(0f, _slamAnimTimer - Time.unscaledDeltaTime * 5.2f);
                float t = 1f - _slamAnimTimer;
                float s = t < 0.55f ? Mathf.Lerp(1.18f, 0.95f, t / 0.55f) : Mathf.Lerp(0.95f, 1.0f, (t - 0.55f) / 0.45f);
                CardRect.localScale = new Vector3(s, s, 1f);
                CardRect.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(_targetTilt * 3f, _targetTilt, t));
            }

            // Holo rainbow sticker border shimmer
            if (ActiveRoll != null && ActiveRoll.isHoloFoil && (_settings == null || _settings.Data.foilShimmer))
            {
                _holoBorderImg.color = Color.HSVToRGB((Time.unscaledTime * 0.55f) % 1f, 0.85f, 1f);
            }

            // Spot pop squash-stretch
            for (int i = 0; i < _spotPunchTimer.Count; i++)
            {
                if (_spotPunchTimer[i] > 0f)
                {
                    _spotPunchTimer[i] = Mathf.Max(0f, _spotPunchTimer[i] - Time.unscaledDeltaTime * 4.5f);
                    float s = 1f + Mathf.Sin(_spotPunchTimer[i] * Mathf.PI) * 0.22f;
                    _spotRects[i].localScale = new Vector3(s, s, 1f);
                }
            }

            if (_sparkleCooldown > 0f) _sparkleCooldown -= Time.unscaledDeltaTime;

            if (ActiveRoll != null && !IsCompleted && _input != null && _input.IsScratchHeld)
            {
                TryScratchAtScreenPos(_input.PointerScreenPos);
            }
            else
            {
                _lastScratchUv = null;
            }

            if (_foilDirty)
            {
                _foilTex.SetPixels32(_foilPixels);
                _foilTex.Apply(false);
                _foilDirty = false;
            }
        }

        public void TryScratchAtScreenPos(Vector2 screenPos)
        {
            if (ActiveRoll == null || IsCompleted || _playAreaRect == null) return;

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_playAreaRect, screenPos, null, out Vector2 localPt))
                return;

            Rect rect = _playAreaRect.rect;
            float u = (localPt.x - rect.xMin) / rect.width;
            float v = (localPt.y - rect.yMin) / rect.height;

            if (u < -0.04f || u > 1.04f || v < -0.04f || v > 1.04f)
            {
                _lastScratchUv = null;
                return;
            }

            Vector2 curUv = new Vector2(Mathf.Clamp01(u), Mathf.Clamp01(v));
            Vector2 prevUv = _lastScratchUv ?? curUv;
            _lastScratchUv = curUv;

            float coinPower = _engine.GetCoinPower(_state);
            float effDiff = _engine.GetEffectiveDifficulty(_state, ActiveRoll.card);
            float sizeMult = _engine.GetCoinRadiusMultiplier(_state);
            float cutRatio = Mathf.Clamp(coinPower / Mathf.Max(1f, effDiff * 0.85f), 0.42f, 1.8f);
            int radiusPx = Mathf.Clamp(Mathf.RoundToInt(17f * sizeMult * Mathf.Pow(cutRatio, 0.45f)), 11, 50);

            float dist = Vector2.Distance(prevUv, curUv);
            int steps = Mathf.Max(1, Mathf.CeilToInt(dist * TexSize / Mathf.Max(3f, radiusPx * 0.45f)));
            int erasedCount = 0;

            for (int s = 0; s <= steps; s++)
            {
                Vector2 pt = Vector2.Lerp(prevUv, curUv, steps == 0 ? 1f : (float)s / steps);
                erasedCount += EraseCircle(Mathf.RoundToInt(pt.x * (TexSize - 1)), Mathf.RoundToInt(pt.y * (TexSize - 1)), radiusPx);
            }

            if (erasedCount > 0)
            {
                _foilDirty = true;
                _audio?.SetScratchActivity(Mathf.Clamp01(0.45f + dist * 16f));
                _input?.TriggerRumble(0.08f, 0.14f, 0.05f);

                if (_sparkleCooldown <= 0f)
                {
                    _sparkleCooldown = 0.04f;
                    Color flakeCol = ActiveRoll.isHoloFoil ? UIStyleHelper.NeonGold : MoneyFmt.ParseHex(ActiveRoll.card.foilColor, Color.gray);
                    OnScratchSparkle?.Invoke(screenPos, flakeCol);
                }
                CheckSpotClearance();
            }
        }

        private int EraseCircle(int cx, int cy, int r)
        {
            int r2 = r * r;
            int minX = Mathf.Max(0, cx - r);
            int maxX = Mathf.Min(TexSize - 1, cx + r);
            int minY = Mathf.Max(0, cy - r);
            int maxY = Mathf.Min(TexSize - 1, cy + r);
            int erased = 0;

            for (int y = minY; y <= maxY; y++)
            {
                int dy = y - cy;
                int rowOff = y * TexSize;
                for (int x = minX; x <= maxX; x++)
                {
                    int dx = x - cx;
                    int d2 = dx * dx + dy * dy;
                    if (d2 <= r2)
                    {
                        if (d2 > r2 * 0.78f && (((x * 17 + y * 31) & 3) == 0))
                            continue;
                        int idx = rowOff + x;
                        if (_foilPixels[idx].a > 0)
                        {
                            _foilPixels[idx].a = 0;
                            erased++;
                        }
                    }
                }
            }
            return erased;
        }

        private void ClearSpotRect(Rect uvRect)
        {
            int x0 = Mathf.Clamp(Mathf.FloorToInt(uvRect.xMin * TexSize), 0, TexSize - 1);
            int x1 = Mathf.Clamp(Mathf.CeilToInt(uvRect.xMax * TexSize), 0, TexSize - 1);
            int y0 = Mathf.Clamp(Mathf.FloorToInt(uvRect.yMin * TexSize), 0, TexSize - 1);
            int y1 = Mathf.Clamp(Mathf.CeilToInt(uvRect.yMax * TexSize), 0, TexSize - 1);
            for (int y = y0; y <= y1; y++)
            {
                int rowOff = y * TexSize;
                for (int x = x0; x <= x1; x++)
                    _foilPixels[rowOff + x].a = 0;
            }
            _foilDirty = true;
        }

        private void CheckSpotClearance()
        {
            float threshold = _settings != null ? _settings.Data.autoRevealThreshold : 0.65f;
            int revealedCount = 0;
            int newlyPickedDoor = -1;

            for (int i = 0; i < _spotUvRects.Count; i++)
            {
                if (_spotRevealed[i]) { revealedCount++; continue; }

                Rect r = _spotUvRects[i];
                int x0 = Mathf.Clamp(Mathf.FloorToInt(r.xMin * TexSize), 0, TexSize - 1);
                int x1 = Mathf.Clamp(Mathf.CeilToInt(r.xMax * TexSize), 0, TexSize - 1);
                int y0 = Mathf.Clamp(Mathf.FloorToInt(r.yMin * TexSize), 0, TexSize - 1);
                int y1 = Mathf.Clamp(Mathf.CeilToInt(r.yMax * TexSize), 0, TexSize - 1);

                int total = 0, clear = 0;
                for (int y = y0; y <= y1; y += 2)
                {
                    int rowOff = y * TexSize;
                    for (int x = x0; x <= x1; x += 2)
                    {
                        total++;
                        if (_foilPixels[rowOff + x].a == 0) clear++;
                    }
                }

                if (total > 0 && (float)clear / total >= threshold)
                {
                    _spotRevealed[i] = true;
                    _spotPunchTimer[i] = 1f;
                    ClearSpotRect(r);
                    revealedCount++;

                    _audio?.PlaySfx("sfx_spot_pop", 0.9f, 0.1f);
                    _input?.TriggerRumble(0.22f, 0.35f, 0.08f);

                    Vector2 worldCenter = _spotRects[i].position;
                    var sym = ActiveRoll.spots[i];
                    OnSpotPopped?.Invoke(worldCenter, sym.isJackpot ? "JACKPOT!" : "POP!", sym.isJackpot ? UIStyleHelper.NeonGold : UIStyleHelper.NeonCyan);

                    if (ActiveRoll.card.mechanic == "PickADoor" && newlyPickedDoor < 0)
                        newlyPickedDoor = i;
                }
            }

            if (ActiveRoll.card.mechanic == "PickADoor" && newlyPickedDoor >= 0)
            {
                double lvlMult = 1.0 + 0.14 * ActiveRoll.cardLevel;
                _engine.EvaluateRoll(_state, ActiveRoll, lvlMult, pickedDoorIndex: newlyPickedDoor);
                for (int i = 0; i < _spotUvRects.Count; i++)
                {
                    ClearSpotRect(_spotUvRects[i]);
                    _spotRevealed[i] = true;
                    if (i != newlyPickedDoor)
                        _spotBgs[i].color = new Color(0.08f, 0.09f, 0.12f, 0.55f);
                }
                CompleteCard();
                return;
            }

            if (revealedCount >= _spotUvRects.Count)
                CompleteCard();
        }

        public void InstantScratchAll()
        {
            if (ActiveRoll == null || IsCompleted) return;
            for (int i = 0; i < _foilPixels.Length; i++)
                _foilPixels[i].a = 0;
            _foilTex.SetPixels32(_foilPixels);
            _foilTex.Apply(false);
            _foilDirty = false;
            for (int i = 0; i < _spotRevealed.Count; i++)
            {
                _spotRevealed[i] = true;
                _spotPunchTimer[i] = 1f;
            }
            CompleteCard();
        }

        private void CompleteCard()
        {
            if (IsCompleted) return;
            IsCompleted = true;

            for (int i = 0; i < _foilPixels.Length; i++)
                _foilPixels[i].a = 0;
            _foilTex.SetPixels32(_foilPixels);
            _foilTex.Apply(false);

            foreach (int idx in ActiveRoll.winningSpotIndices)
            {
                if (idx >= 0 && idx < _spotBgs.Count)
                {
                    _spotBgs[idx].color = new Color(0.38f, 0.30f, 0.08f, 1f);
                    var ol = _spotBgs[idx].GetComponent<Outline>();
                    if (ol != null)
                    {
                        ol.effectColor = UIStyleHelper.NeonGold;
                        ol.effectDistance = new Vector2(3.5f, -3.5f);
                    }
                    _spotPunchTimer[idx] = 1f;
                }
            }

            if (ActiveRoll.totalPayout > 0)
            {
                _resultBannerText.text = $"{ActiveRoll.summaryText} +{MoneyFmt.Format(ActiveRoll.totalPayout)}";
                _resultBannerText.color = ActiveRoll.isMegaPrize ? UIStyleHelper.NeonGold : UIStyleHelper.NeonGreen;
            }
            else
            {
                _resultBannerText.text = $"{ActiveRoll.summaryText} - TRY AGAIN!";
                _resultBannerText.color = UIStyleHelper.DangerRed;
            }

            OnCardCompleted?.Invoke(ActiveRoll);
        }
    }
}
