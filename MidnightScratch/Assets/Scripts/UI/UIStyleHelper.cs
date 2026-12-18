using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MidnightScratch
{
    /// <summary>Midnight Scratch palette (mirrors tools/pixel/pixlib.py — keep in sync).</summary>
    public static class Pal
    {
        static Color H(string hex) { ColorUtility.TryParseHtmlString("#" + hex, out var c); return c; }
        public static readonly Color Ink = H("140f1e"), Ink1 = H("2a2238"), Ink2 = H("463a56"), Ink3 = H("6c5f7d");
        public static readonly Color Grey4 = H("9d93a8"), Grey5 = H("cfc6d2"), White = H("fbf7ef");
        public static readonly Color Paper0 = H("f3e9d2"), Paper1 = H("e2cfa6"), Paper2 = H("bfa47a"), Paper3 = H("8a7152");
        public static readonly Color Wood0 = H("4a2618"), Wood1 = H("7e4528"), Wood2 = H("b8703a"), Wood3 = H("e3a35f");
        public static readonly Color Felt0 = H("0b1d16"), Felt1 = H("12301f"), Felt2 = H("1a422c"), Felt3 = H("25583b");
        public static readonly Color Lime0 = H("2f6b26"), Lime1 = H("5aae35"), Lime2 = H("9fe05a"), Lime3 = H("dbff9a");
        public static readonly Color Gold0 = H("7c4010"), Gold1 = H("c97c1c"), Gold2 = H("ffc23a"), Gold3 = H("fff0a0");
        public static readonly Color Orng1 = H("e0642a"), Orng2 = H("ff9d4d");
        public static readonly Color Red0 = H("5e1424"), Red1 = H("b52a3a"), Red2 = H("f2554d"), Red3 = H("ff9a8a");
        public static readonly Color Pink0 = H("6a1650"), Pink1 = H("c92f86"), Pink2 = H("ff69b8"), Pink3 = H("ffb3dc");
        public static readonly Color Purp0 = H("2e1a55"), Purp1 = H("5b36a3"), Purp2 = H("9a6cf0"), Purp3 = H("cdb2ff");
        public static readonly Color Blue0 = H("16224f"), Blue1 = H("2c48a8"), Blue2 = H("4f80ee"), Blue3 = H("9fd0ff");
        public static readonly Color Teal0 = H("0e4a52"), Teal1 = H("1f9a94"), Teal2 = H("55e0cc"), Teal3 = H("c2fff0");

        public static Color A(Color c, float a) { c.a = a; return c; }
    }

    /// <summary>Anchor reference inside the 480x270 native frame.</summary>
    public enum Anc { TL, TC, TR, ML, C, MR, BL, BC, BR }

    /// <summary>
    /// Pixel-art UI toolkit. Every sprite is a native-resolution pixel-art PNG rendered with point filtering at
    /// exactly 4 UI units per art pixel (1920x1080 reference canvas = 480x270 art pixels).
    /// </summary>
    public static class UIStyleHelper
    {
        public const float PX = 4f;          // UI units per art pixel
        public const float NativeW = 480f, NativeH = 270f;

        // Legacy colour names, remapped onto the palette so older call sites stay on-style.
        public static Color BgDeep => Pal.A(Pal.Ink, 0.96f);
        public static Color PanelDark => Pal.Ink1;
        public static Color PanelWarm => Pal.Wood1;
        public static Color CreamPaper => Pal.Paper0;
        public static Color InkDark => Pal.Ink;
        public static Color NeonCyan => Pal.Teal2;
        public static Color NeonPink => Pal.Pink2;
        public static Color NeonGold => Pal.Gold2;
        public static Color NeonGreen => Pal.Lime2;
        public static Color DangerRed => Pal.Red2;
        public static Color WoodFrame => Pal.Wood1;

        private static Sprite _whiteSprite;
        private static Sprite _circleSprite;
        private static TMP_FontAsset _font;
        private static Material _matOutline, _matShadow;
        private static readonly Dictionary<string, Sprite> _artCache = new Dictionary<string, Sprite>();
        private static Dictionary<string, ArtEntry> _manifest;

        [Serializable] private class ArtEntry { public string key; public int[] size; public int[] border; public int[] play; public int[] screen; }
        [Serializable] private class ArtManifest { public List<ArtEntry> entries = new List<ArtEntry>(); }

        // ------------------------------------------------------------------ fonts

        public static TMP_FontAsset PixelFont
        {
            get
            {
                if (_font != null) return _font;
                _font = Resources.Load<TMP_FontAsset>("Fonts/Jersey10 SDF");
                if (_font == null)
                {
                    var ttf = Resources.Load<Font>("Fonts/Jersey10-Regular");
                    if (ttf != null)
                    {
                        _font = TMP_FontAsset.CreateFontAsset(ttf, 80, 8, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 2048, 2048);
                        if (_font != null) _font.name = "Jersey10-Runtime";
                    }
                }
                _matOutline = Resources.Load<Material>("Fonts/Jersey10 Outline");
                _matShadow = Resources.Load<Material>("Fonts/Jersey10 Shadow");
                return _font;
            }
        }

        /// <summary>Text style: Plain (ink on paper), Outline (light text on dark/felt), Shadow (chunky drop shadow).</summary>
        public enum TxtFx { Plain, Outline, Shadow }

        public static void SetTextFx(TextMeshProUGUI t, TxtFx fx)
        {
            if (t == null || PixelFont == null) return;
            if (fx == TxtFx.Outline && _matOutline != null) t.fontSharedMaterial = _matOutline;
            else if (fx == TxtFx.Shadow && _matShadow != null) t.fontSharedMaterial = _matShadow;
            else t.fontSharedMaterial = PixelFont.material;
        }

        // ------------------------------------------------------------------ sprites

        private static void EnsureManifest()
        {
            if (_manifest != null) return;
            _manifest = new Dictionary<string, ArtEntry>();
            var ta = Resources.Load<TextAsset>("Data/art_manifest_unity");
            if (ta == null) return;
            var m = JsonUtility.FromJson<ArtManifest>(ta.text);
            if (m?.entries == null) return;
            foreach (var e in m.entries) if (!string.IsNullOrEmpty(e.key)) _manifest[e.key] = e;
        }

        /// <summary>Play-window rect (x, y-from-top, w, h in native px) of a card, or null.</summary>
        public static RectInt? GetArtRect(string key, string which)
        {
            EnsureManifest();
            if (!_manifest.TryGetValue(key, out var e)) return null;
            int[] r = which == "screen" ? e.screen : e.play;
            if (r == null || r.Length < 4) return null;
            return new RectInt(r[0], r[1], r[2], r[3]);
        }

        public static bool HasArt(string key) => LoadArt(key) != null;

        /// <summary>Loads a native pixel-art sprite: point filtered, 25 px/unit (=4 UI units per art pixel), 9-slice border from manifest.</summary>
        public static Sprite LoadArt(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            if (_artCache.TryGetValue(key, out var cached) && cached != null) return cached;
            var tex = Resources.Load<Texture2D>($"Art/{key}");
            if (tex == null) return null;
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            EnsureManifest();
            Vector4 border = Vector4.zero;
            if (_manifest.TryGetValue(key, out var e) && e.border != null && e.border.Length == 4)
                border = new Vector4(e.border[0], e.border[1], e.border[2], e.border[3]);
            var sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 25f, 0, SpriteMeshType.FullRect, border);
            sp.name = key;
            _artCache[key] = sp;
            return sp;
        }

        public static Vector2 NativeSize(string key)
        {
            var sp = LoadArt(key);
            return sp == null ? new Vector2(64, 64) : new Vector2(sp.rect.width * PX, sp.rect.height * PX);
        }

        /// <summary>Each scratch symbol has its own icon (sym_<id>); falls back to a lucky penny.</summary>
        public static Sprite LoadSymbolSprite(string symbolId)
        {
            return LoadArt("sym_" + symbolId) ?? LoadArt("sym_penny") ?? WhiteSprite;
        }

        public static Sprite WhiteSprite
        {
            get
            {
                if (_whiteSprite == null)
                {
                    var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
                    var cols = new Color[16];
                    for (int i = 0; i < 16; i++) cols[i] = Color.white;
                    tex.SetPixels(cols);
                    tex.Apply();
                    _whiteSprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));
                }
                return _whiteSprite;
            }
        }

        /// <summary>Hard-edged pixel circle (no AA).</summary>
        public static Sprite CircleSprite
        {
            get
            {
                if (_circleSprite == null)
                {
                    int sz = 16;
                    var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
                    for (int y = 0; y < sz; y++)
                        for (int x = 0; x < sz; x++)
                        {
                            float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(sz * 0.5f, sz * 0.5f));
                            tex.SetPixel(x, y, new Color(1, 1, 1, d <= sz * 0.5f ? 1 : 0));
                        }
                    tex.Apply();
                    _circleSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 25f);
                }
                return _circleSprite;
            }
        }

        // ------------------------------------------------------------------ layout

        public static RectTransform CreateRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go.GetComponent<RectTransform>();
        }

        public static void Stretch(RectTransform rt, float left = 0, float bottom = 0, float right = 0, float top = 0)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }

        /// <summary>Stretch with insets given in ART pixels.</summary>
        public static void Inset(RectTransform rt, float l, float t, float r, float b) => Stretch(rt, l * PX, b * PX, r * PX, t * PX);

        public static void Anchors(RectTransform rt, float xMin, float yMin, float xMax, float yMax)
        {
            rt.anchorMin = new Vector2(xMin, yMin);
            rt.anchorMax = new Vector2(xMax, yMax);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        static Vector2 AncPoint(Anc a) => a switch
        {
            Anc.TL => new Vector2(0, 1), Anc.TC => new Vector2(0.5f, 1), Anc.TR => new Vector2(1, 1),
            Anc.ML => new Vector2(0, 0.5f), Anc.C => new Vector2(0.5f, 0.5f), Anc.MR => new Vector2(1, 0.5f),
            Anc.BL => new Vector2(0, 0), Anc.BC => new Vector2(0.5f, 0), _ => new Vector2(1, 0),
        };

        /// <summary>
        /// Place a rect using NATIVE art-pixel coordinates of the 480x270 design frame (x,y = top-left, y down).
        /// The rect is anchored to the given screen anchor so layouts stay glued to edges on other aspect ratios.
        /// </summary>
        public static RectTransform Place(RectTransform rt, float x, float y, float w, float h, Anc a = Anc.TL)
        {
            Vector2 ap = AncPoint(a);
            rt.anchorMin = rt.anchorMax = ap;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(w * PX, h * PX);
            float cx = x + w * 0.5f - ap.x * NativeW;
            float cy = -(y + h * 0.5f) + (1f - ap.y) * NativeH;   // native y runs down from the top edge
            rt.anchoredPosition = new Vector2(cx * PX, cy * PX);
            return rt;
        }

        /// <summary>Place inside a parent using art-pixel coordinates relative to the parent's top-left.</summary>
        public static RectTransform PlaceIn(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(w * PX, h * PX);
            rt.anchoredPosition = new Vector2((x + w * 0.5f) * PX, -(y + h * 0.5f) * PX);
            return rt;
        }

        // ------------------------------------------------------------------ images & panels

        public static Image CreateImage(string name, Transform parent, string artKey, bool preserveAspect = true, Color? tint = null)
        {
            var rt = CreateRect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            var sp = LoadArt(artKey);
            img.sprite = sp != null ? sp : WhiteSprite;
            img.preserveAspect = preserveAspect;
            img.color = tint ?? Color.white;
            if (sp != null && sp.border != Vector4.zero) { img.type = Image.Type.Sliced; img.preserveAspect = false; }
            return img;
        }

        /// <summary>A native-size pixel sprite (sizeDelta = texture size x 4).</summary>
        public static Image Pix(string name, Transform parent, string artKey)
        {
            var img = CreateImage(name, parent, artKey, true);
            img.rectTransform.sizeDelta = NativeSize(artKey);
            img.raycastTarget = false;
            return img;
        }

        /// <summary>A 9-sliced pixel panel (ui_paper, ui_case, ui_inset, ...).</summary>
        public static Image Slice(string name, Transform parent, string artKey, Color? tint = null)
        {
            var img = CreateImage(name, parent, artKey, false, tint);
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 1f;
            img.raycastTarget = false;
            return img;
        }

        /// <summary>
        /// Sprite prop sitting on the counter with a hard offset shadow (like the reference). Returns the ROOT
        /// (animate this) — the art image is root.GetChild(1).
        /// </summary>
        public static RectTransform Prop(string name, Transform parent, string artKey, out Image art, float shadowPx = 2f)
        {
            var root = CreateRect(name, parent);
            root.sizeDelta = NativeSize(artKey);
            var sh = CreateImage("Shadow", root, artKey, true, Pal.A(Pal.Felt0, 0.55f));
            Stretch(sh.rectTransform, shadowPx * PX, -shadowPx * PX, -shadowPx * PX, shadowPx * PX);
            sh.raycastTarget = false;
            art = CreateImage("Art", root, artKey, true);
            Stretch(art.rectTransform);
            return root;
        }

        /// <summary>Flat colour block (progress fills, dims). Outline (if any) is snapped to one art pixel.</summary>
        public static Image CreatePanel(string name, Transform parent, Color bgColor, Color? outlineColor = null, float outlineSize = 3f)
        {
            var rt = CreateRect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = WhiteSprite;
            img.color = bgColor;
            if (outlineColor.HasValue)
            {
                // Legacy boxes become proper pixel panels: inset well for dark colours, paper for light ones.
                float lum = bgColor.r * 0.3f + bgColor.g * 0.59f + bgColor.b * 0.11f;
                img.sprite = LoadArt(lum > 0.55f ? "ui_paper" : "ui_inset") ?? WhiteSprite;
                img.type = Image.Type.Sliced;
                img.color = lum > 0.55f ? Color.white : new Color(1, 1, 1, Mathf.Max(0.85f, bgColor.a));
            }
            return img;
        }

        // ------------------------------------------------------------------ text

        /// <summary>
        /// Pixel text. Jersey 10 is drawn on a 10-unit grid: sizes 20/30/40/50 give perfectly square 2x..5x pixels.
        /// Legacy sizes (9..28) are mapped onto that grid automatically.
        /// </summary>
        /// <summary>
        /// Jersey 10 is drawn on a 75-unit grid (1400 upm) => one font pixel = em/18.667. Snap every size to a whole
        /// number of screen pixels per font pixel at the 1080p reference so glyph edges land on the pixel grid:
        /// 18.67 (1px), 37.33 (2px = half an art pixel), 56 (3px), 74.67 (4px = one art pixel).
        /// </summary>
        public const float FontPx = 1400f / 75f;
        public static float SnapFont(float s)
        {
            if (s <= 24f) return FontPx;
            if (s <= 46f) return FontPx * 2f;
            if (s <= 66f) return FontPx * 3f;
            return FontPx * Mathf.Max(4f, Mathf.Round(s / FontPx));
        }

        public static TextMeshProUGUI CreateText(
            string name,
            Transform parent,
            string text,
            float fontSize = 20f,
            Color? color = null,
            TextAlignmentOptions align = TextAlignmentOptions.Center,
            FontStyles style = FontStyles.Normal,
            bool usePixelFont = true,
            bool dropShadow = false)
        {
            var rt = CreateRect(name, parent);
            var tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
            if (PixelFont != null) tmp.font = PixelFont;
            tmp.text = text;
            tmp.fontSize = SnapFont(fontSize);
            tmp.color = color ?? Pal.White;
            tmp.alignment = align;
            tmp.fontStyle = style & ~FontStyles.Bold;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.lineSpacing = -8f;
            tmp.raycastTarget = false;
            tmp.extraPadding = true;
            if (dropShadow) SetTextFx(tmp, TxtFx.Outline);
            return tmp;
        }

        /// <summary>Text placed in art-pixel coords relative to the parent's top-left.</summary>
        public static TextMeshProUGUI Label(Transform parent, string text, float x, float y, float w, float h, float size, Color color,
            TextAlignmentOptions align = TextAlignmentOptions.MidlineLeft, TxtFx fx = TxtFx.Plain)
        {
            var t = CreateText("Txt", parent, text, size, color, align);
            PlaceIn(t.rectTransform, x, y, w, h);
            SetTextFx(t, fx);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Overflow;
            return t;
        }

        /// <summary>Shrink-to-fit that only ever picks pixel-grid font sizes (see SnapFont).</summary>
        public static void AutoSize(TextMeshProUGUI t, float min, float max)
        {
            t.enableAutoSizing = false;
            var fit = t.GetComponent<PixelTextFit>() ?? t.gameObject.AddComponent<PixelTextFit>();
            fit.min = SnapFont(min);
            fit.max = SnapFont(max);
            t.fontSize = fit.max;
        }

        // ------------------------------------------------------------------ buttons

        static readonly (string style, Color col)[] _styleCols =
        {
            ("lime", Pal.Lime2), ("pink", Pal.Pink1), ("blue", Pal.Blue1), ("gold", Pal.Gold2), ("red", Pal.Red1),
            ("purp", Pal.Purp1), ("teal", Pal.Teal2), ("orng", Pal.Orng2), ("paper", Pal.Paper1), ("ink", Pal.Ink1), ("wood", Pal.Wood1)
        };

        /// <summary>Nearest button style for a legacy colour.</summary>
        public static string StyleFor(Color c)
        {
            Color.RGBToHSV(c, out float h, out float s, out float v);
            if (v < 0.30f) return "ink";
            if (s < 0.22f) return v > 0.7f ? "paper" : "ink";
            string best = "lime"; float bd = 9f;
            foreach (var (style, col) in _styleCols)
            {
                if (style == "paper" || style == "ink") continue;
                Color.RGBToHSV(col, out float h2, out float s2, out float v2);
                float dh = Mathf.Abs(h - h2); dh = Mathf.Min(dh, 1f - dh);
                float d = dh * 4f + Mathf.Abs(v - v2) * 0.8f;
                if (d < bd) { bd = d; best = style; }
            }
            return best;
        }

        public static bool IsBrightStyle(string style) => style == "lime" || style == "gold" || style == "teal" || style == "paper" || style == "orng";

        /// <summary>Chunky pixel key button. style = lime/pink/blue/gold/red/purp/teal/orng/paper/ink/wood.</summary>
        public static Button Btn(string name, Transform parent, string label, string style, float fontSize = 30f, Action onClick = null)
        {
            var img = CreateImage(name, parent, "ui_btn_" + style, false);
            img.type = Image.Type.Sliced;
            img.raycastTarget = true;

            var btn = img.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.SpriteSwap;
            var ss = btn.spriteState;
            ss.pressedSprite = LoadArt("ui_btn_" + style + "_p");
            ss.highlightedSprite = LoadArt("ui_btn_" + style + "_h");
            ss.selectedSprite = null;
            ss.disabledSprite = LoadArt("ui_btn_ink");
            btn.spriteState = ss;
            btn.targetGraphic = img;

            bool bright = IsBrightStyle(style);
            var txt = CreateText("Label", img.transform, label, fontSize, bright ? Pal.Ink : Pal.White, TextAlignmentOptions.Center);
            txt.textWrappingMode = TextWrappingModes.NoWrap;
            AutoSize(txt, FontPx, fontSize);
            Stretch(txt.rectTransform, 3 * PX, 4 * PX, 3 * PX, 1 * PX);  // sits on the key face (lip at bottom)
            if (!bright) SetTextFx(txt, TxtFx.Shadow);
            img.gameObject.AddComponent<ButtonPixelPress>().Init(txt.rectTransform, bright ? Pal.Ink : Pal.White);

            if (onClick != null) btn.onClick.AddListener(() => onClick());
            return btn;
        }

        /// <summary>Legacy signature — maps colours onto the pixel button styles (text colour is decided by the style).</summary>
        public static Button CreateButton(
            string name,
            Transform parent,
            string label,
            Color bgColor,
            Color textColor,
            float fontSize = 16f,
            Action onClick = null,
            Color? outlineColor = null,
            string spriteKey = null)
        {
            return Btn(name, parent, label, StyleFor(bgColor), SnapFont(fontSize), onClick);
        }

        public static void SetBtnStyle(Button b, string style)
        {
            if (b == null) return;
            var img = b.targetGraphic as Image;
            if (img != null) img.sprite = LoadArt("ui_btn_" + style);
            var ss = b.spriteState; ss.pressedSprite = LoadArt("ui_btn_" + style + "_p"); ss.highlightedSprite = LoadArt("ui_btn_" + style + "_h"); b.spriteState = ss;
            var press = b.GetComponent<ButtonPixelPress>();
            if (press != null) press.SetTextColor(IsBrightStyle(style) ? Pal.Ink : Pal.White);
        }

        /// <summary>Pixel slider: inset track + lime fill + a coin for a handle. Native size 120x12 (resize freely in x).</summary>
        public static Slider CreateSlider(string name, Transform parent, float min, float max, float val, Action<float> onChanged)
        {
            var rt = CreateRect(name, parent);
            rt.sizeDelta = new Vector2(120 * PX, 12 * PX);

            var bg = Slice("BG", rt, "ui_inset");
            Stretch(bg.rectTransform, 0, 3 * PX, 0, 3 * PX);
            bg.raycastTarget = true;

            var fillArea = CreateRect("FillArea", rt);
            Stretch(fillArea, 2 * PX, 4 * PX, 6 * PX, 4 * PX);
            var fill = Slice("Fill", fillArea, "ui_bar_lime");
            Stretch(fill.rectTransform);

            var handleArea = CreateRect("HandleArea", rt);
            Stretch(handleArea, 6 * PX, 0, 6 * PX, 0);
            var handle = CreateImage("Handle", handleArea, "ico_coin", false);
            handle.rectTransform.sizeDelta = new Vector2(12 * PX, 0);

            var slider = rt.gameObject.AddComponent<Slider>();
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.minValue = min;
            slider.maxValue = max;
            slider.value = val;
            if (onChanged != null) slider.onValueChanged.AddListener(v => onChanged(v));
            return slider;
        }
    }

    /// <summary>Moves a button's label down one art pixel while pressed and dims it when disabled.</summary>
    public class ButtonPixelPress : MonoBehaviour, UnityEngine.EventSystems.IPointerDownHandler, UnityEngine.EventSystems.IPointerUpHandler, UnityEngine.EventSystems.IPointerExitHandler
    {
        RectTransform _label;
        TextMeshProUGUI _txt;
        Button _btn;
        Color _col;
        Vector2 _base;
        bool _down;

        public void Init(RectTransform label, Color textCol)
        {
            _label = label;
            _txt = label.GetComponent<TextMeshProUGUI>();
            _btn = GetComponent<Button>();
            _col = textCol;
            _base = label.anchoredPosition;
        }

        public void SetTextColor(Color c) { _col = c; }

        public void OnPointerDown(UnityEngine.EventSystems.PointerEventData e) { if (_btn == null || _btn.interactable) _down = true; }
        public void OnPointerUp(UnityEngine.EventSystems.PointerEventData e) { _down = false; }
        public void OnPointerExit(UnityEngine.EventSystems.PointerEventData e) { _down = false; }

        void LateUpdate()
        {
            if (_label == null) return;
            _label.anchoredPosition = _base + (_down ? new Vector2(0, -3 * UIStyleHelper.PX) : Vector2.zero);
            if (_txt != null)
            {
                bool on = _btn == null || _btn.interactable;
                // keep caller-assigned rich colours; only dim when disabled
                var c = on ? _col : Pal.Grey4;
                if (_txt.color != c) _txt.color = c;
            }
        }
    }

    /// <summary>Picks the largest pixel-grid font tier whose text fits the rect (checked when text/rect change).</summary>
    [DisallowMultipleComponent]
    public class PixelTextFit : MonoBehaviour
    {
        public float min = UIStyleHelper.FontPx, max = UIStyleHelper.FontPx * 2f;
        TextMeshProUGUI _t;
        string _last;
        Vector2 _lastSize;
        int _settle = 3;   // re-fit for a few frames after enable/text change (dynamic atlas + layout settle)

        void OnEnable() { _settle = 3; }

        void LateUpdate()
        {
            if (_t == null) _t = GetComponent<TextMeshProUGUI>();
            if (_t == null) return;
            var size = _t.rectTransform.rect.size;
            if (_settle > 0) _settle--;
            else if (_t.text == _last && size == _lastSize) return;
            if (_t.text != _last) _settle = Mathf.Max(_settle, 2);
            _last = _t.text; _lastSize = size;
            bool wrap = _t.textWrappingMode != TextWrappingModes.NoWrap;
            for (float f = max; f >= min - 0.01f; f -= UIStyleHelper.FontPx)
            {
                _t.fontSize = f;
                var pref = _t.GetPreferredValues(_t.text, wrap ? size.x : 0f, 0f);
                if ((wrap || pref.x <= size.x + 1f) && pref.y <= size.y + f * 0.35f) return;
            }
            _t.fontSize = min;
        }
    }
}
