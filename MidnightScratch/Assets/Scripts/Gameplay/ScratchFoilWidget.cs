using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MidnightScratch
{
    /// <summary>
    /// The scratch-off ticket on the counter. The card is a native 100x140 pixel-art illustration; scratch spots are
    /// laid out on whole art pixels inside the card's play window, and the foil is a native-resolution, point-filtered
    /// texture that only covers the spot cells — so scratching erases chunky pixels and the art peeks between spots.
    /// </summary>
    public class ScratchFoilWidget : MonoBehaviour
    {
        public const int CardW = 100, CardH = 140;
        const float PX = UIStyleHelper.PX;

        public ScratchCardRoll ActiveRoll { get; private set; }
        public bool IsCompleted { get; private set; }
        public RectTransform CardRect { get; private set; }

        public event Action<ScratchCardRoll> OnCardCompleted;
        public event Action<Vector2, Color> OnScratchSparkle;
        public event Action<Vector2, string, Color> OnSpotPopped;

        private RectTransform _visual;           // animated (slam/tilt) — shadow + card
        private Image _cardArtImg;
        private Image _holoGlow;
        private RectTransform _playAreaRect;
        private RawImage _foilImage;
        private Texture2D _foilTex;
        private Color32[] _foilPixels;     // displayed foil (base + torn-edge lighting + cast shadows)
        private Color32[] _foilBase;       // pristine foil art; alpha 0 = never foil
        private bool[] _foilMask;          // true = foil still on the card
        private Color32[] _ramp;           // dark, mid, light, glint of the current foil
        private int _dirtyMinX, _dirtyMinY, _dirtyMaxX, _dirtyMaxY;
        private Vector2Int _playOrigin;    // play window top-left inside the card (native px)
        private struct Erased { public int x, y; public Color32 c; }
        private readonly List<Erased> _erased = new List<Erased>(256);
        private float _flakeDebt;
        private float _winBlinkTimer;

        /// <summary>Shared stage-space shavings layer (set by the counter). Card top-left in stage art px.</summary>
        public ScratchShavingsFx Shavings;
        public Vector2Int StageOrigin;
        /// <summary>&gt;0 while the coin is biting into foil; the counter uses it to make the coin chatter.</summary>
        public float BiteTimer { get; private set; }
        public Vector2 LastStrokeDir { get; private set; }
        private int _texW = 80, _texH = 66;
        private bool _foilDirty;

        private RectTransform _resultStrip;
        private TextMeshProUGUI _resultText;
        private RectTransform _holoBadge;

        private readonly List<RectTransform> _spotRects = new List<RectTransform>();
        private readonly List<Image> _spotBgs = new List<Image>();
        private readonly List<RectInt> _spotPx = new List<RectInt>();   // in foil-texture pixels (y up)
        private readonly List<bool> _spotRevealed = new List<bool>();
        private readonly List<float> _spotPunchTimer = new List<float>();

        private Vector2? _lastScratchPx;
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
            CardRect.sizeDelta = new Vector2(CardW * PX, CardH * PX);

            _visual = UIStyleHelper.CreateRect("CardVisual", CardRect);
            UIStyleHelper.Stretch(_visual);

            // Hard offset shadow on the mat (3 art px down-right), exactly one flat tone.
            var shadow = UIStyleHelper.CreateImage("CastShadow", _visual, "cardback", false, Pal.A(Pal.Felt0, 0.6f));
            UIStyleHelper.Stretch(shadow.rectTransform, 3 * PX, -3 * PX, -3 * PX, 3 * PX);
            shadow.raycastTarget = false;

            // Holo glow frame (only on holo rolls): 1 art px coloured rim around the card
            _holoGlow = UIStyleHelper.CreatePanel("HoloRim", _visual, Pal.Pink2);
            UIStyleHelper.Stretch(_holoGlow.rectTransform, -PX, -PX, -PX, -PX);
            _holoGlow.enabled = false;

            _cardArtImg = UIStyleHelper.CreateImage("CardArt", _visual, "cardback", false);
            UIStyleHelper.Stretch(_cardArtImg.rectTransform);
            _cardArtImg.raycastTarget = false;

            _playAreaRect = UIStyleHelper.CreateRect("PlayArea", _visual);

            var foilRt = UIStyleHelper.CreateRect("FoilOverlay", _playAreaRect);
            UIStyleHelper.Stretch(foilRt);
            _foilImage = foilRt.gameObject.AddComponent<RawImage>();
            _foilImage.raycastTarget = false;

            // Result strip (appears once the card is finished): ink plate over the card's bottom small-print.
            var strip = UIStyleHelper.Slice("ResultStrip", _visual, "ui_btn_ink");
            _resultStrip = strip.rectTransform;
            UIStyleHelper.PlaceIn(_resultStrip, 4, CardH - 22, CardW - 8, 18);
            _resultText = UIStyleHelper.CreateText("ResultText", _resultStrip, "", 30, Pal.White);
            UIStyleHelper.Inset(_resultText.rectTransform, 3, 1, 3, 4);
            UIStyleHelper.AutoSize(_resultText, 20, 30);
            UIStyleHelper.SetTextFx(_resultText, UIStyleHelper.TxtFx.Shadow);
            _resultStrip.gameObject.SetActive(false);

            // "HOLO x3" sticker slapped on the corner
            var holo = UIStyleHelper.Slice("HoloBadge", _visual, "ui_btn_pink");
            _holoBadge = holo.rectTransform;
            UIStyleHelper.PlaceIn(_holoBadge, CardW - 34, -6, 40, 14);
            _holoBadge.localRotation = Quaternion.identity;
            var ht = UIStyleHelper.CreateText("HoloTxt", _holoBadge, "HOLO x3", 20, Pal.White);
            UIStyleHelper.Inset(ht.rectTransform, 1, 0, 1, 3);
            UIStyleHelper.SetTextFx(ht, UIStyleHelper.TxtFx.Shadow);
            _holoBadge.gameObject.SetActive(false);
        }

        public void LoadCard(ScratchCardRoll roll)
        {
            _winBlinkTimer = 0f;
            ActiveRoll = roll;
            IsCompleted = false;
            _lastScratchPx = null;
            _slamAnimTimer = 1f;
            _targetTilt = UnityEngine.Random.Range(-2.5f, 2.5f);

            var card = roll.card;
            var sp = UIStyleHelper.LoadArt(card.artKey);
            _cardArtImg.sprite = sp != null ? sp : UIStyleHelper.LoadArt("cardback");

            // Play window from the art manifest (top-left origin, native px)
            RectInt play = UIStyleHelper.GetArtRect(card.artKey, "play") ?? new RectInt(10, 52, 80, 66);
            UIStyleHelper.PlaceIn(_playAreaRect, play.x, play.y, play.width, play.height);
            _texW = Mathf.Max(8, play.width);
            _texH = Mathf.Max(8, play.height);
            _playOrigin = new Vector2Int(play.x, play.y);
            Shavings?.BlowAway(new RectInt(StageOrigin.x, StageOrigin.y, CardW, CardH));

            _holoGlow.enabled = roll.isHoloFoil;
            _holoBadge.gameObject.SetActive(roll.isHoloFoil);

            if (card.mechanic == "PickADoor")
            {
                _resultStrip.gameObject.SetActive(true);
                _resultText.text = "PICK ONE SAFE!";
                _resultText.color = Pal.Gold2;
            }
            else _resultStrip.gameObject.SetActive(false);

            RebuildSpots(roll);
            GenerateFoilTexture(card, roll.isHoloFoil);
            _foilImage.transform.SetAsLastSibling();
        }

        private void RebuildSpots(ScratchCardRoll roll)
        {
            foreach (var r in _spotRects)
                if (r != null) Destroy(r.gameObject);
            _spotRects.Clear();
            _spotBgs.Clear();
            _spotPx.Clear();
            _spotRevealed.Clear();
            _spotPunchTimer.Clear();

            int n = roll.spots.Count;
            int cols = n <= 3 ? n : (n <= 6 ? 3 : (n == 8 ? 4 : 3));
            int rows = Mathf.CeilToInt((float)n / cols);
            int gap = cols >= 4 ? 2 : 3;
            int cellW = (_texW - gap * (cols - 1)) / cols;
            int cellH = (_texH - gap * (rows - 1)) / rows;
            int cell = Mathf.Min(cellW, cellH);           // square cells read best
            if (roll.card.mechanic == "PickADoor") cell = Mathf.Min(cellW, cellH + 6);
            int gridW = cols * cell + (cols - 1) * gap;
            int gridH = rows * cell + (rows - 1) * gap;
            int ox = (_texW - gridW) / 2;
            int oy = (_texH - gridH) / 2;

            bool showValues = roll.card.mechanic == "AddSubtract" || roll.card.mechanic == "PickADoor";
            bool cb = _settings != null && _settings.Data.colorblindTags;

            for (int i = 0; i < n; i++)
            {
                int r = i / cols;
                int c = i % cols;
                int itemsInRow = Mathf.Min(cols, n - r * cols);
                int rowOff = (cols - itemsInRow) * (cell + gap) / 2;
                int x = ox + rowOff + c * (cell + gap);
                int yTop = oy + r * (cell + gap);

                var bg = UIStyleHelper.Slice($"Spot_{i}", _playAreaRect, "ui_spot");
                var rt = bg.rectTransform;
                UIStyleHelper.PlaceIn(rt, x, yTop, cell, cell);

                var sym = roll.spots[i];
                var icon = UIStyleHelper.CreateImage("SymIcon", rt, "", true);
                icon.sprite = UIStyleHelper.LoadSymbolSprite(sym.id);
                icon.raycastTarget = false;
                // icon at native 16x16 (or 2x when the cell is big enough), centred, nudged up if we show a value
                int k = cell >= 36 ? 2 : 1;
                int iconPx = 16 * k;
                int iy = showValues ? Mathf.Max(1, (cell - iconPx - 6) / 2) : (cell - iconPx) / 2;
                UIStyleHelper.PlaceIn(icon.rectTransform, (cell - iconPx) / 2, iy, iconPx, iconPx);

                if (showValues || cb)
                {
                    string val = showValues ? MoneyFmt.Format(sym.basePayout, roll.card.mechanic == "AddSubtract") : "";
                    if (cb) val += sym.isJackpot ? " JP" : (sym.basePayout < 0 ? " -" : "");
                    Color vc = sym.isJackpot ? Pal.Gold2 : (sym.basePayout < 0 ? Pal.Red2 : Pal.White);
                    var lbl = UIStyleHelper.CreateText("Val", rt, val.Trim(), 20, vc);
                    UIStyleHelper.PlaceIn(lbl.rectTransform, -4, cell - 9, cell + 8, 9);
                    lbl.textWrappingMode = TextWrappingModes.NoWrap;
                    UIStyleHelper.AutoSize(lbl, 12, 20);
                    UIStyleHelper.SetTextFx(lbl, UIStyleHelper.TxtFx.Outline);
                }

                _spotRects.Add(rt);
                _spotBgs.Add(bg);
                // texture space has y up
                _spotPx.Add(new RectInt(x, _texH - (yTop + cell), cell, cell));
                _spotRevealed.Add(false);
                _spotPunchTimer.Add(0f);
            }
        }

        // ------------------------------------------------------------------ foil

        static Color32 C32(Color c) => (Color32)c;

        /// <summary>Foil tone ramp (dark, mid, light, glint) picked from the palette to suit the card's foil colour.</summary>
        static Color32[] FoilRamp(string hex)
        {
            Color c = MoneyFmt.ParseHex(hex, Pal.Grey4);
            Color.RGBToHSV(c, out float h, out float s, out float v);
            if (s < 0.25f || v < 0.25f) return new[] { C32(Pal.Ink3), C32(Pal.Grey4), C32(Pal.Grey5), C32(Pal.White) };
            if (h < 0.06f || h > 0.94f) return new[] { C32(Pal.Red1), C32(Pal.Red2), C32(Pal.Red3), C32(Pal.White) };
            if (h < 0.14f) return new[] { C32(Pal.Gold1), C32(Pal.Gold2), C32(Pal.Gold3), C32(Pal.White) };
            if (h < 0.42f) return new[] { C32(Pal.Lime1), C32(Pal.Lime2), C32(Pal.Lime3), C32(Pal.White) };
            if (h < 0.55f) return new[] { C32(Pal.Teal1), C32(Pal.Teal2), C32(Pal.Teal3), C32(Pal.White) };
            if (h < 0.70f) return new[] { C32(Pal.Blue1), C32(Pal.Blue2), C32(Pal.Blue3), C32(Pal.White) };
            if (h < 0.83f) return new[] { C32(Pal.Purp1), C32(Pal.Purp2), C32(Pal.Purp3), C32(Pal.White) };
            return new[] { C32(Pal.Pink1), C32(Pal.Pink2), C32(Pal.Pink3), C32(Pal.White) };
        }

        static readonly Color32[] HoloBands =
        {
            (Color32)Pal.Pink2, (Color32)Pal.Purp2, (Color32)Pal.Blue2, (Color32)Pal.Teal2, (Color32)Pal.Lime2, (Color32)Pal.Gold2
        };

        private void GenerateFoilTexture(CardDef card, bool isHolo)
        {
            if (_foilTex == null || _foilTex.width != _texW || _foilTex.height != _texH)
            {
                if (_foilTex != null) Destroy(_foilTex);
                _foilTex = new Texture2D(_texW, _texH, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                _foilPixels = new Color32[_texW * _texH];
                _foilBase = new Color32[_texW * _texH];
                _foilMask = new bool[_texW * _texH];
                _foilImage.texture = _foilTex;
            }
            for (int i = 0; i < _foilPixels.Length; i++) _foilPixels[i] = new Color32(0, 0, 0, 0);

            var ramp = FoilRamp(card.foilColor);
            _ramp = ramp;
            Color32 ink = (Color32)Pal.Ink;
            foreach (var r in _spotPx)
            {
                for (int y = r.yMin; y < r.yMax; y++)
                    for (int x = r.xMin; x < r.xMax; x++)
                    {
                        int lx = x - r.xMin, ly = y - r.yMin;      // ly: 0 = bottom
                        bool edge = lx == 0 || ly == 0 || lx == r.width - 1 || ly == r.height - 1;
                        bool corner = (lx == 0 || lx == r.width - 1) && (ly == 0 || ly == r.height - 1);
                        Color32 col;
                        if (corner) continue;
                        if (edge) col = ink;
                        else if (isHolo)
                        {
                            int band = ((lx + ly) / 3) % HoloBands.Length;
                            col = HoloBands[band];
                            if (((lx + ly) % 3) == 0) col = ramp[3];
                        }
                        else
                        {
                            col = ramp[1];
                            // top-left rim light, bottom-right shade
                            if (ly == r.height - 2 || lx == 1) col = ramp[2];
                            if (ly == 1 || lx == r.width - 2) col = ramp[0];
                            // diagonal sheen stripes
                            int d = (lx - (r.height - ly)) & 15;
                            if (d == 0 || d == 1) col = ramp[2];
                            // stamped "coin" pattern in the middle: a tiny diamond grid
                            if (((lx + ly) % 6 == 0) && ((lx - ly) % 6 == 0) && lx > 2 && ly > 2 && lx < r.width - 3 && ly < r.height - 3)
                                col = ramp[0];
                            if (lx == 2 && ly == r.height - 3) col = ramp[3];
                        }
                        _foilPixels[y * _texW + x] = col;
                    }
            }
            for (int i = 0; i < _foilPixels.Length; i++)
            {
                _foilBase[i] = _foilPixels[i];
                _foilMask[i] = _foilPixels[i].a > 0;
            }
            _foilTex.SetPixels32(_foilPixels);
            _foilTex.Apply(false);
            _foilDirty = false;
            ResetDirtyBox();
        }

        void ResetDirtyBox() { _dirtyMinX = _dirtyMinY = int.MaxValue; _dirtyMaxX = _dirtyMaxY = int.MinValue; }

        bool IsHole(int x, int y)
        {
            if (x < 0 || y < 0 || x >= _texW || y >= _texH) return false;
            int i = y * _texW + x;
            return _foilBase[i].a > 0 && !_foilMask[i];
        }

        bool IsFoil(int x, int y)
        {
            if (x < 0 || y < 0 || x >= _texW || y >= _texH) return false;
            return _foilMask[y * _texW + x];
        }

        /// <summary>
        /// Re-light the torn foil around fresh scratches (light from the top-left, texture y up):
        /// foil whose hole is above/left catches the light, foil whose hole is below/right is in shade,
        /// and the raised foil casts a 1px shadow onto the card art at the hole's top-left rim.
        /// </summary>
        void RelightDirtyBox()
        {
            if (_dirtyMaxX < _dirtyMinX) return;
            int x0 = Mathf.Max(0, _dirtyMinX - 1), x1 = Mathf.Min(_texW - 1, _dirtyMaxX + 1);
            int y0 = Mathf.Max(0, _dirtyMinY - 1), y1 = Mathf.Min(_texH - 1, _dirtyMaxY + 1);
            Color32 ink = (Color32)Pal.Ink;
            Color32 cast = (Color32)Pal.A(Pal.Ink, 0.42f);
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    int i = y * _texW + x;
                    Color32 b = _foilBase[i];
                    if (b.a == 0) { _foilPixels[i] = b; continue; }
                    if (_foilMask[i])
                    {
                        Color32 col = b;
                        bool isInk = b.r == ink.r && b.g == ink.g && b.b == ink.b;
                        if (!isInk)
                        {
                            bool lit = IsHole(x, y + 1) || IsHole(x - 1, y);
                            bool shade = IsHole(x, y - 1) || IsHole(x + 1, y);
                            if (lit) col = (((x * 5 + y * 3) & 7) == 0) ? _ramp[3] : _ramp[2];
                            else if (shade) col = _ramp[0];
                        }
                        _foilPixels[i] = col;
                    }
                    else
                    {
                        bool shadowed = IsFoil(x, y + 1) || IsFoil(x - 1, y) || IsFoil(x - 1, y + 1);
                        _foilPixels[i] = shadowed ? cast : new Color32(0, 0, 0, 0);
                    }
                }
            ResetDirtyBox();
        }

        Vector2 TexToStage(float tx, float ty) =>
            new Vector2(StageOrigin.x + _playOrigin.x + tx, StageOrigin.y + _playOrigin.y + (_texH - 1 - ty));

        /// <summary>Turn this frame's erased foil pixels into flying shavings and latex dust.</summary>
        void ThrowShavings(Vector2 stageDir, float force)
        {
            if (Shavings == null || _erased.Count == 0) { _erased.Clear(); return; }
            float mult = _settings != null ? _settings.ParticleMultiplier : 1f;
            int n = _erased.Count;
            // fractional accumulator so slow, careful strokes still shed the odd curl
            _flakeDebt += n * 0.075f * mult;
            int flakes = Mathf.Min(Mathf.FloorToInt(_flakeDebt), Mathf.RoundToInt(6 * Mathf.Max(0.5f, mult)));
            _flakeDebt = Mathf.Min(_flakeDebt - flakes, 2f);
            int dust = UnityEngine.Random.value < 0.35f ? 1 : 0;
            Color32 ink = (Color32)Pal.Ink;
            for (int k = 0; k < flakes; k++)
            {
                var e = _erased[UnityEngine.Random.Range(0, n)];
                Color32 face = e.c;
                if (face.r == ink.r && face.g == ink.g && face.b == ink.b) face = _ramp[0];
                Color32 back = UnityEngine.Random.value < 0.7f ? (Color32)Pal.Grey4 : (Color32)Pal.Grey5;   // silver latex underside
                Vector2 p = TexToStage(e.x, e.y);
                Shavings.Emit(p.x, p.y, face, _ramp[3], back, stageDir, force);
            }
            for (int k = 0; k < dust; k++)
            {
                var e = _erased[UnityEngine.Random.Range(0, n)];
                Vector2 p = TexToStage(e.x, e.y);
                Shavings.EmitDust(p.x, p.y, _ramp[0], stageDir);
            }
            _erased.Clear();
        }

        /// <summary>Peel every remaining bit of foil off in one satisfying puff (card finished / scratch-all).</summary>
        void PeelRemainingFoil()
        {
            if (Shavings == null || _foilMask == null) return;
            var cands = new List<Erased>();
            for (int y = 0; y < _texH; y++)
                for (int x = 0; x < _texW; x++)
                {
                    int i = y * _texW + x;
                    if (_foilMask[i] && _foilBase[i].a > 0) cands.Add(new Erased { x = x, y = y, c = _foilBase[i] });
                }
            if (cands.Count == 0) return;
            float mult = _settings != null ? _settings.ParticleMultiplier : 1f;
            int count = Mathf.Clamp(Mathf.RoundToInt(cands.Count * 0.035f * mult), 6, Mathf.RoundToInt(70 * Mathf.Max(0.5f, mult)));
            Vector2 center = TexToStage(_texW * 0.5f, _texH * 0.5f);
            Color32 ink = (Color32)Pal.Ink;
            for (int k = 0; k < count; k++)
            {
                var e = cands[UnityEngine.Random.Range(0, cands.Count)];
                Vector2 p = TexToStage(e.x, e.y);
                Color32 face = e.c;
                if (face.r == ink.r && face.g == ink.g && face.b == ink.b) face = _ramp[0];
                Color32 back = UnityEngine.Random.value < 0.7f ? (Color32)Pal.Grey4 : (Color32)Pal.Grey5;
                Shavings.Emit(p.x, p.y, face, _ramp[3], back, (p - center) + UnityEngine.Random.insideUnitCircle * 6f, 1.5f);
            }
        }

        private void Update()
        {
            if (!_initialized) return;
            float dt = Time.unscaledDeltaTime;

            // Slam-in: quick drop onto the counter
            if (_slamAnimTimer > 0f)
            {
                _slamAnimTimer = Mathf.Max(0f, _slamAnimTimer - dt * 5.2f);
                float t = 1f - _slamAnimTimer;
                // Pixel-art friendly slam: drop in from above on whole art pixels, 1px bounce, never scale/rotate.
                float drop = t < 0.6f ? Mathf.Lerp(18f, 0f, t / 0.6f) : (t < 0.8f ? 1f : 0f);
                _visual.localScale = Vector3.one;
                _visual.localRotation = Quaternion.identity;
                _visual.anchoredPosition = new Vector2(0f, Mathf.Round(drop) * UIStyleHelper.PX);
            }

            if (ActiveRoll != null && ActiveRoll.isHoloFoil && _holoGlow.enabled && (_settings == null || _settings.Data.foilShimmer))
            {
                int idx = Mathf.FloorToInt(Time.unscaledTime * 8f) % HoloBands.Length;
                _holoGlow.color = HoloBands[idx];
            }

            for (int i = 0; i < _spotPunchTimer.Count; i++)
            {
                if (_spotPunchTimer[i] > 0f)
                {
                    _spotPunchTimer[i] = Mathf.Max(0f, _spotPunchTimer[i] - dt * 4.5f);
                    float s = _spotPunchTimer[i] > 0.3f ? 1.25f : 1f;   // pixel-safe punch (4px -> 5px per art pixel)
                    _spotRects[i].localScale = new Vector3(s, s, 1f);
                }
            }

            if (_sparkleCooldown > 0f) _sparkleCooldown -= dt;
            if (BiteTimer > 0f) BiteTimer -= dt;

            // winning cells blink win/plain a few times, then stay lit
            if (_winBlinkTimer > 0f && ActiveRoll != null)
            {
                _winBlinkTimer -= dt;
                bool on = _winBlinkTimer <= 0f || Mathf.FloorToInt(_winBlinkTimer * 10f) % 2 == 0;
                var spr = UIStyleHelper.LoadArt(on ? "ui_spot_win" : "ui_spot");
                foreach (int idx in ActiveRoll.winningSpotIndices)
                    if (idx >= 0 && idx < _spotBgs.Count && _spotBgs[idx].sprite != spr) _spotBgs[idx].sprite = spr;
            }

            if (ActiveRoll != null && !IsCompleted && _input != null && _input.IsScratchHeld)
                TryScratchAtScreenPos(_input.PointerScreenPos);
            else
                _lastScratchPx = null;

            if (_foilDirty)
            {
                RelightDirtyBox();
                _foilTex.SetPixels32(_foilPixels);
                _foilTex.Apply(false);
                _foilDirty = false;
            }
        }

        /// <summary>Screen position of a normalised point (u right, v up) in the scratch window.</summary>
        public Vector2 PlayToScreen(float u, float v)
        {
            var r = _playAreaRect.rect;
            var local = new Vector2(r.xMin + u * r.width, r.yMin + v * r.height);
            return RectTransformUtility.WorldToScreenPoint(null, _playAreaRect.TransformPoint(local));
        }

        public void TryScratchAtScreenPos(Vector2 screenPos)
        {
            if (ActiveRoll == null || IsCompleted || _playAreaRect == null) return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_playAreaRect, screenPos, null, out Vector2 localPt))
                return;

            Rect rect = _playAreaRect.rect;
            float u = (localPt.x - rect.xMin) / rect.width;
            float v = (localPt.y - rect.yMin) / rect.height;
            if (u < -0.06f || u > 1.06f || v < -0.06f || v > 1.06f) { _lastScratchPx = null; return; }

            Vector2 cur = new Vector2(Mathf.Clamp01(u) * (_texW - 1), Mathf.Clamp01(v) * (_texH - 1));
            Vector2 prev = _lastScratchPx ?? cur;
            _lastScratchPx = cur;

            float coinPower = _engine.GetCoinPower(_state);
            float effDiff = _engine.GetEffectiveDifficulty(_state, ActiveRoll.card);
            float sizeMult = _engine.GetCoinRadiusMultiplier(_state);
            float cutRatio = Mathf.Clamp(coinPower / Mathf.Max(1f, effDiff * 0.85f), 0.42f, 1.8f);
            // ~ same physical size as before, now in native art pixels (1 px = 4 UI units)
            float radius = Mathf.Clamp(4.6f * sizeMult * Mathf.Pow(cutRatio, 0.45f), 2.6f, 14f);

            float dist = Vector2.Distance(prev, cur);
            int steps = Mathf.Max(1, Mathf.CeilToInt(dist / Mathf.Max(1f, radius * 0.5f)));
            int erased = 0;
            for (int s = 0; s <= steps; s++)
            {
                Vector2 pt = Vector2.Lerp(prev, cur, (float)s / steps);
                erased += EraseCircle(pt.x, pt.y, radius);
            }

            // Foil doesn't rub away evenly: now and then the coin catches an edge and tears a flap off ahead of it.
            if (erased > 0 && UnityEngine.Random.value < 0.22f)
                erased += TearFlap(cur, cur - prev, radius);

            Vector2 stageDir = new Vector2(cur.x - prev.x, prev.y - cur.y);
            if (Shavings != null)
            {
                Vector2 c = TexToStage(cur.x, cur.y);
                Shavings.Brush(c, radius, stageDir);
            }

            if (erased > 0)
            {
                _foilDirty = true;
                BiteTimer = 0.08f;
                if (stageDir.sqrMagnitude > 0.01f) LastStrokeDir = stageDir.normalized;
                ThrowShavings(stageDir.sqrMagnitude > 0.01f ? stageDir : LastStrokeDir, Mathf.Clamp(0.7f + dist * 0.18f, 0.7f, 2f));
                _audio?.SetScratchActivity(Mathf.Clamp01(0.45f + dist / _texW * 16f));
                _input?.TriggerRumble(0.08f, 0.14f, 0.05f);
                if (_sparkleCooldown <= 0f)
                {
                    _sparkleCooldown = 0.05f;
                    Color flake = ActiveRoll.isHoloFoil ? Pal.Pink2 : (Color)FoilRamp(ActiveRoll.card.foilColor)[1];
                    OnScratchSparkle?.Invoke(screenPos, flake);
                }
                CheckSpotClearance();
            }
        }

        /// <summary>Tear a ragged 3-7 px flap of foil just ahead of the coin (random walk along the stroke).</summary>
        private int TearFlap(Vector2 c, Vector2 dirTex, float r)
        {
            Vector2 d = dirTex.sqrMagnitude > 0.01f ? dirTex.normalized : UnityEngine.Random.insideUnitCircle.normalized;
            float px = c.x + d.x * (r + 0.5f), py = c.y + d.y * (r + 0.5f);
            int len = UnityEngine.Random.Range(3, 8), torn = 0;
            for (int k = 0; k < len; k++)
            {
                int x = Mathf.RoundToInt(px), y = Mathf.RoundToInt(py);
                if (x < 0 || y < 0 || x >= _texW || y >= _texH) break;
                int idx = y * _texW + x;
                if (_foilMask[idx] && _foilBase[idx].a > 0)
                {
                    _foilMask[idx] = false;
                    _foilPixels[idx].a = 0;
                    _erased.Add(new Erased { x = x, y = y, c = _foilBase[idx] });
                    if (x < _dirtyMinX) _dirtyMinX = x; if (x > _dirtyMaxX) _dirtyMaxX = x;
                    if (y < _dirtyMinY) _dirtyMinY = y; if (y > _dirtyMaxY) _dirtyMaxY = y;
                    torn++;
                }
                // wander sideways a little so the tear is jagged
                px += d.x + UnityEngine.Random.Range(-0.8f, 0.8f);
                py += d.y + UnityEngine.Random.Range(-0.8f, 0.8f);
            }
            if (torn >= 3) _flakeDebt += 1f;   // a torn flap always sheds a curl
            return torn;
        }

        /// <summary>Erase a pixel disc; the rim is ragged (hash-based) so scratches look torn, not drawn by a compass.</summary>
        private int EraseCircle(float cx, float cy, float r)
        {
            int minX = Mathf.Max(0, Mathf.FloorToInt(cx - r)), maxX = Mathf.Min(_texW - 1, Mathf.CeilToInt(cx + r));
            int minY = Mathf.Max(0, Mathf.FloorToInt(cy - r)), maxY = Mathf.Min(_texH - 1, Mathf.CeilToInt(cy + r));
            float r2 = r * r;
            int erased = 0;
            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    float dx = x + 0.5f - cx, dy = y + 0.5f - cy;
                    float d2 = dx * dx + dy * dy;
                    if (d2 > r2) continue;
                    if (d2 > r2 * 0.6f && (((x * 7 + y * 13) ^ (x * y)) & 3) == 0) continue;
                    int idx = y * _texW + x;
                    if (_foilMask[idx])
                    {
                        _foilMask[idx] = false;
                        _foilPixels[idx].a = 0;
                        erased++;
                        if (_foilBase[idx].a > 0) _erased.Add(new Erased { x = x, y = y, c = _foilBase[idx] });
                        if (x < _dirtyMinX) _dirtyMinX = x; if (x > _dirtyMaxX) _dirtyMaxX = x;
                        if (y < _dirtyMinY) _dirtyMinY = y; if (y > _dirtyMaxY) _dirtyMaxY = y;
                    }
                }
            }
            return erased;
        }

        private void ClearSpot(RectInt r)
        {
            // the last flaps of foil on a revealed spot flick off as shavings too
            if (Shavings != null)
            {
                float mult = _settings != null ? _settings.ParticleMultiplier : 1f;
                Vector2 c = TexToStage(r.center.x, r.center.y);
                for (int y = r.yMin; y < r.yMax; y++)
                    for (int x = r.xMin; x < r.xMax; x++)
                    {
                        int i = y * _texW + x;
                        if (!_foilMask[i] || _foilBase[i].a == 0) continue;
                        if (UnityEngine.Random.value > 0.08f * mult) continue;
                        Vector2 p = TexToStage(x, y);
                        Color32 back = UnityEngine.Random.value < 0.7f ? (Color32)Pal.Grey4 : (Color32)Pal.Grey5;
                        Color32 face = _foilBase[i];
                        Color32 ink = (Color32)Pal.Ink;
                        if (face.r == ink.r && face.g == ink.g && face.b == ink.b) face = _ramp[0];
                        Shavings.Emit(p.x, p.y, face, _ramp[3], back, (p - c) + LastStrokeDir * 3f, 1.1f);
                    }
            }
            for (int y = r.yMin; y < r.yMax; y++)
                for (int x = r.xMin; x < r.xMax; x++)
                {
                    int i = y * _texW + x;
                    _foilMask[i] = false;
                    _foilPixels[i].a = 0;
                }
            if (r.xMin < _dirtyMinX) _dirtyMinX = r.xMin; if (r.xMax - 1 > _dirtyMaxX) _dirtyMaxX = r.xMax - 1;
            if (r.yMin < _dirtyMinY) _dirtyMinY = r.yMin; if (r.yMax - 1 > _dirtyMaxY) _dirtyMaxY = r.yMax - 1;
            _foilDirty = true;
        }

        private void CheckSpotClearance()
        {
            float threshold = _settings != null ? _settings.Data.autoRevealThreshold : 0.65f;
            int revealedCount = 0;
            int newlyPickedDoor = -1;

            for (int i = 0; i < _spotPx.Count; i++)
            {
                if (_spotRevealed[i]) { revealedCount++; continue; }
                var r = _spotPx[i];
                int total = 0, clear = 0;
                for (int y = r.yMin + 1; y < r.yMax - 1; y++)
                    for (int x = r.xMin + 1; x < r.xMax - 1; x++)
                    {
                        total++;
                        if (!_foilMask[y * _texW + x]) clear++;
                    }

                if (total > 0 && (float)clear / total >= threshold)
                {
                    _spotRevealed[i] = true;
                    _spotPunchTimer[i] = 1f;
                    ClearSpot(r);
                    revealedCount++;

                    _audio?.PlaySfx("sfx_spot_pop", 0.9f, 0.1f);
                    _input?.TriggerRumble(0.22f, 0.35f, 0.08f);

                    var sym = ActiveRoll.spots[i];
                    OnSpotPopped?.Invoke(_spotRects[i].position, sym.isJackpot ? "JACKPOT!" : (sym.basePayout < 0 ? "UH OH" : "POP!"),
                        sym.isJackpot ? Pal.Gold2 : (sym.basePayout < 0 ? Pal.Red2 : Pal.Teal2));

                    if (ActiveRoll.card.mechanic == "PickADoor" && newlyPickedDoor < 0)
                        newlyPickedDoor = i;
                }
            }

            if (ActiveRoll.card.mechanic == "PickADoor" && newlyPickedDoor >= 0)
            {
                double lvlMult = 1.0 + 0.14 * ActiveRoll.cardLevel;
                _engine.EvaluateRoll(_state, ActiveRoll, lvlMult, pickedDoorIndex: newlyPickedDoor);
                for (int i = 0; i < _spotPx.Count; i++)
                {
                    ClearSpot(_spotPx[i]);
                    _spotRevealed[i] = true;
                    if (i != newlyPickedDoor)
                    {
                        _spotBgs[i].color = new Color(1f, 1f, 1f, 0.65f);
                        foreach (var g in _spotRects[i].GetComponentsInChildren<Graphic>())
                            if (g != _spotBgs[i]) g.color = Pal.A(g.color, 0.65f);
                    }
                }
                CompleteCard();
                return;
            }

            if (revealedCount >= _spotPx.Count)
                CompleteCard();
        }

        public void InstantScratchAll()
        {
            if (ActiveRoll == null || IsCompleted) return;
            PeelRemainingFoil();
            for (int i = 0; i < _foilPixels.Length; i++) { _foilPixels[i].a = 0; _foilMask[i] = false; }
            _foilTex.SetPixels32(_foilPixels);
            _foilTex.Apply(false);
            _foilDirty = false;
            for (int i = 0; i < _spotRevealed.Count; i++) { _spotRevealed[i] = true; _spotPunchTimer[i] = 1f; }
            CompleteCard();
        }

        private void CompleteCard()
        {
            if (IsCompleted) return;
            IsCompleted = true;

            PeelRemainingFoil();
            for (int i = 0; i < _foilPixels.Length; i++) { _foilPixels[i].a = 0; _foilMask[i] = false; }
            _foilTex.SetPixels32(_foilPixels);
            _foilTex.Apply(false);

            foreach (int idx in ActiveRoll.winningSpotIndices)
            {
                if (idx >= 0 && idx < _spotBgs.Count)
                {
                    _spotBgs[idx].sprite = UIStyleHelper.LoadArt("ui_spot_win");
                    _spotPunchTimer[idx] = 1f;
                }
            }

            _winBlinkTimer = ActiveRoll.winningSpotIndices.Count > 0 ? 0.9f : 0f;
            _resultStrip.gameObject.SetActive(true);
            if (ActiveRoll.totalPayout > 0)
            {
                _resultText.text = $"WIN +{MoneyFmt.Format(ActiveRoll.totalPayout)}";
                _resultText.color = ActiveRoll.isMegaPrize || ActiveRoll.isBigPrize ? Pal.Gold2 : Pal.Lime2;
            }
            else
            {
                _resultText.text = "NO LUCK. TRY AGAIN!";
                _resultText.color = Pal.Red3;
            }

            OnCardCompleted?.Invoke(ActiveRoll);
        }
    }
}
