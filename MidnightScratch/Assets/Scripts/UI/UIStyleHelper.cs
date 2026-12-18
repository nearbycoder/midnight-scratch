using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MidnightScratch
{
    /// <summary>
    /// Custom retro pixel/sticker-craft UI helpers inspired by the reference video's art direction:
    ///   - Dynamic Silkscreen-Bold chunky pixel indie font (with fallback)
    ///   - Symbol ID -> Hand-Illustrated Cartoon Icon sprite mapping
    ///   - Bespoke illustrated prop/frame loaders (clipboard, receipt, register, acrylic rack, pager, almanac)
    /// </summary>
    public static class UIStyleHelper
    {
        public static readonly Color BgDeep = new Color(0.05f, 0.09f, 0.08f, 0.96f);
        public static readonly Color PanelDark = new Color(0.08f, 0.12f, 0.15f, 0.95f);
        public static readonly Color PanelWarm = new Color(0.18f, 0.11f, 0.07f, 0.96f);
        public static readonly Color CreamPaper = new Color(0.95f, 0.92f, 0.83f, 1f);
        public static readonly Color InkDark = new Color(0.11f, 0.08f, 0.14f, 1f);
        public static readonly Color NeonCyan = new Color(0.22f, 0.94f, 0.98f, 1f);
        public static readonly Color NeonPink = new Color(1.00f, 0.28f, 0.72f, 1f);
        public static readonly Color NeonGold = new Color(1.00f, 0.84f, 0.20f, 1f);
        public static readonly Color NeonGreen = new Color(0.36f, 0.98f, 0.50f, 1f);
        public static readonly Color DangerRed = new Color(0.96f, 0.28f, 0.30f, 1f);
        public static readonly Color WoodFrame = new Color(0.42f, 0.24f, 0.12f, 1f);

        private static Sprite _whiteSprite;
        private static Sprite _circleSprite;
        private static TMP_FontAsset _pixelFont;
        private static TMP_FontAsset _pixelFontReg;
        private static readonly Dictionary<string, Sprite> _artCache = new Dictionary<string, Sprite>();

        public static TMP_FontAsset PixelFont
        {
            get
            {
                if (_pixelFont == null)
                {
                    var ttf = Resources.Load<Font>("Fonts/Silkscreen-Bold");
                    if (ttf != null)
                    {
                        _pixelFont = TMP_FontAsset.CreateFontAsset(ttf, 48, 4, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 1024, 1024);
                        if (_pixelFont != null)
                        {
                            _pixelFont.name = "Silkscreen-Bold-Runtime";
                            var reg = Resources.Load<Font>("Fonts/Silkscreen-Regular");
                            if (reg != null)
                            {
                                _pixelFontReg = TMP_FontAsset.CreateFontAsset(reg, 42, 4, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 1024, 1024);
                                if (_pixelFontReg != null)
                                    _pixelFont.fallbackFontAssetTable = new List<TMP_FontAsset> { _pixelFontReg };
                            }
                        }
                    }
                }
                return _pixelFont;
            }
        }

        public static Sprite WhiteSprite
        {
            get
            {
                if (_whiteSprite == null)
                {
                    var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
                    var cols = new Color[16];
                    for (int i = 0; i < 16; i++) cols[i] = Color.white;
                    tex.SetPixels(cols);
                    tex.Apply();
                    _whiteSprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));
                }
                return _whiteSprite;
            }
        }

        public static Sprite CircleSprite
        {
            get
            {
                if (_circleSprite == null)
                {
                    int sz = 64;
                    var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
                    float r = sz * 0.48f;
                    float cx = sz * 0.5f;
                    for (int y = 0; y < sz; y++)
                    {
                        for (int x = 0; x < sz; x++)
                        {
                            float d = Vector2.Distance(new Vector2(x, y), new Vector2(cx, cx));
                            float a = Mathf.Clamp01((r - d) * 0.7f);
                            tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                        }
                    }
                    tex.Apply();
                    _circleSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f));
                }
                return _circleSprite;
            }
        }

        public static Sprite LoadArt(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            if (_artCache.TryGetValue(key, out var cached) && cached != null)
                return cached;

            var sp = Resources.Load<Sprite>($"Art/{key}");
            if (sp == null)
            {
                var tex = Resources.Load<Texture2D>($"Art/{key}");
                if (tex != null)
                    sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
            }
            if (sp != null) _artCache[key] = sp;
            return sp;
        }

        /// <summary>
        /// Maps every scratch card symbol ID across all 12 cards to one of our 16 bespoke cartoon icons!
        /// </summary>
        public static Sprite LoadSymbolSprite(string symbolId)
        {
            string key = symbolId switch
            {
                "penny" or "gold_penny" or "token" or "black_chip" or "chrome_hub" => "sym_penny",
                "clover" or "cow" or "ticket" => "sym_clover",
                "horseshoe" or "tire" or "crowbar" => "sym_horseshoe",
                "coffee" or "golden_mug" or "napkin" or "lantern" => "sym_coffee",
                "pancake" or "corn_dog" or "barn" => "sym_pancake",
                "pie" or "chili_dog" or "duffel" => "sym_pie",
                "jukebox" or "cassette" or "bell" or "blueprint" => "sym_jukebox",
                "nozzle" or "flame" or "horn" or "exhaust" or "starlight_pump" => "sym_nozzle",
                "mystery_meat" or "cactus_alarm" or "twister" or "audit_seal" => "sym_mystery_dog",
                "taquito" => "sym_taquito",
                "golden_glizzy" or "gold_bullion" or "gold_vane" or "syndicate_gold" or "velvet_case" => "sym_golden_glizzy",
                "joystick" => "sym_joystick",
                "wild_star" or "wild_key" or "lightning" or "neon_coyote" => "sym_wild_star",
                "coyote_diamond" or "silver_stash" or "eye_storm" or "bullbar" or "syndicate_stamp" => "sym_diamond",
                "chrome_rig" or "golden_loco" or "platinum_cab" or "highway_shield" => "sym_big_rig",
                "trophy" or "crown_jackpot" => "sym_crown",
                _ => "sym_penny"
            };
            return LoadArt(key);
        }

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

        public static Image CreateImage(string name, Transform parent, string artKey, bool preserveAspect = true, Color? tint = null)
        {
            var rt = CreateRect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            var sp = LoadArt(artKey);
            img.sprite = sp != null ? sp : WhiteSprite;
            img.preserveAspect = preserveAspect;
            img.color = tint ?? Color.white;
            return img;
        }

        public static Image CreatePanel(string name, Transform parent, Color bgColor, Color? outlineColor = null, float outlineSize = 3f)
        {
            var rt = CreateRect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = WhiteSprite;
            img.color = bgColor;
            if (outlineColor.HasValue)
            {
                var ol = rt.gameObject.AddComponent<Outline>();
                ol.effectColor = outlineColor.Value;
                ol.effectDistance = new Vector2(outlineSize, -outlineSize);
            }
            return img;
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
            if (usePixelFont && PixelFont != null)
                tmp.font = PixelFont;
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.color = color ?? Color.white;
            tmp.alignment = align;
            tmp.fontStyle = style;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.raycastTarget = false;
            if (dropShadow)
            {
                var sh = rt.gameObject.AddComponent<Shadow>();
                sh.effectColor = new Color(0.05f, 0.04f, 0.08f, 0.92f);
                sh.effectDistance = new Vector2(2.5f, -2.5f);
            }
            return tmp;
        }

        public static Button CreateButton(
            string name,
            Transform parent,
            string label,
            Color bgColor,
            Color textColor,
            float fontSize = 16f,
            System.Action onClick = null,
            Color? outlineColor = null,
            string spriteKey = null)
        {
            Image img;
            if (!string.IsNullOrEmpty(spriteKey) && LoadArt(spriteKey) != null)
            {
                img = CreateImage(name, parent, spriteKey, false, bgColor);
            }
            else
            {
                img = CreatePanel(name, parent, bgColor, outlineColor ?? InkDark, 3f);
            }

            var sh = img.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0.04f, 0.04f, 0.08f, 0.72f);
            sh.effectDistance = new Vector2(3f, -4f);

            var btn = img.gameObject.AddComponent<Button>();
            var cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.12f, 1.12f, 1.12f, 1f);
            cb.pressedColor = new Color(0.84f, 0.84f, 0.84f, 1f);
            cb.disabledColor = new Color(0.55f, 0.55f, 0.55f, 0.82f);
            btn.colors = cb;

            var txt = CreateText("Label", img.transform, label, fontSize, textColor, TextAlignmentOptions.Center, FontStyles.Normal, usePixelFont: true, dropShadow: true);
            Stretch(txt.rectTransform, 8, 4, 8, 4);

            if (onClick != null)
                btn.onClick.AddListener(() => onClick());
            return btn;
        }

        public static Slider CreateSlider(string name, Transform parent, float min, float max, float val, System.Action<float> onChanged)
        {
            var rt = CreateRect(name, parent);
            rt.sizeDelta = new Vector2(240, 28);

            var bg = CreatePanel("BG", rt, new Color(0.10f, 0.16f, 0.18f, 1f), InkDark, 2f);
            Stretch(bg.rectTransform, 0, 7, 0, 7);

            var fillArea = CreateRect("FillArea", rt);
            Stretch(fillArea, 4, 8, 4, 8);
            var fill = CreatePanel("Fill", fillArea, NeonGreen);
            Stretch(fill.rectTransform);

            var handleArea = CreateRect("HandleArea", rt);
            Stretch(handleArea, 10, 0, 10, 0);
            var handle = CreatePanel("Handle", handleArea, NeonGold, InkDark, 2f);
            handle.rectTransform.sizeDelta = new Vector2(24, 28);

            var slider = rt.gameObject.AddComponent<Slider>();
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.minValue = min;
            slider.maxValue = max;
            slider.value = val;
            if (onChanged != null)
                slider.onValueChanged.AddListener(v => onChanged(v));
            return slider;
        }
    }
}
