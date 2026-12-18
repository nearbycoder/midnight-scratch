using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MidnightScratch
{
    /// <summary>
    /// Foil shavings that peel off under the coin. Everything is simulated and drawn on the 480x270 art-pixel
    /// grid of the counter stage. Each flake has a height (z) above the table. It is drawn lifted by z with a
    /// one-tone shadow on the table, tumbles by swapping its shape and its shiny/latex face, bounces, skids and
    /// settles. Settled debris stays on the card and felt until the coin brushes it or a new ticket blows it away.
    /// </summary>
    public class ScratchShavingsFx : MonoBehaviour
    {
        public const int W = 480, H = 270;

        struct Flake
        {
            public float x, y, z;          // stage art px (y down), height above table
            public float vx, vy, vz;
            public byte shape, rot;
            public Color32 face, back, hi;
            public float tumble, tumbleT;  // seconds per tumble step, accumulator
            public bool showBack, settled, dust;
            public float age, settledAge;
        }

        // Shapes are pixel offsets. They rotate in 90 degree steps while tumbling.
        static readonly Vector2Int[][] Shapes =
        {
            new[] { new Vector2Int(0, 0) },
            new[] { new Vector2Int(0, 0), new Vector2Int(1, 0) },
            new[] { new Vector2Int(0, 0), new Vector2Int(1, 1) },
            new[] { new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(1, 1) },          // curl
            new[] { new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(2, 0) },          // strip
            new[] { new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(2, 1) },          // bent strip
            new[] { new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(0, 1), new Vector2Int(1, 1) }, // chunk
            new[] { new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(2, 0), new Vector2Int(2, 1), new Vector2Int(3, 1) }, // long curl
            new[] { new Vector2Int(0, 1), new Vector2Int(1, 0), new Vector2Int(2, 0), new Vector2Int(3, 1) },  // arched curl
        };

        const int MaxFlakes = 520;
        const float Gravity = 520f;

        readonly List<Flake> _flakes = new List<Flake>(MaxFlakes);
        Texture2D _tex;
        Color32[] _buf;
        RawImage _img;
        bool _dirty;
        float _glintClock;
        SettingsManager _settings;
        AudioManager _audio;
        float _tickCooldown;

        public int Count => _flakes.Count;

        public void Init(RectTransform parent, SettingsManager settings, AudioManager audio)
        {
            _settings = settings;
            _audio = audio;
            var rt = UIStyleHelper.CreateRect("ScratchShavings", parent);
            UIStyleHelper.Place(rt, 0, 0, W, H, Anc.C);
            _img = rt.gameObject.AddComponent<RawImage>();
            _img.raycastTarget = false;
            _tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            _buf = new Color32[W * H];
            _tex.SetPixels32(_buf);
            _tex.Apply(false);
            _img.texture = _tex;
            transform.SetParent(rt, false);
        }

        public RectTransform Rect => _img != null ? _img.rectTransform : null;

        float Mult => _settings != null ? _settings.ParticleMultiplier : 1f;
        bool Reduced => _settings != null && _settings.Data.screenShake <= 0.01f;   // "no shake" players get calmer flakes

        /// <summary>Throw off one flake from a foil pixel at stage px (x,y), pushed along the stroke dir (stage space, y down).</summary>
        public void Emit(float x, float y, Color32 face, Color32 hi, Color32 back, Vector2 dir, float force)
        {
            if (_flakes.Count >= MaxFlakes) RecycleOldestSettled();
            if (_flakes.Count >= MaxFlakes) return;
            float spread = Random.Range(-0.9f, 0.9f);
            Vector2 d = dir.sqrMagnitude > 0.0001f ? dir.normalized : Random.insideUnitCircle.normalized;
            Vector2 side = new Vector2(-d.y, d.x);
            float sp = Random.Range(10f, 42f) * force;
            Vector2 v = d * sp + side * spread * sp * 0.8f + Random.insideUnitCircle * 14f;
            if (Reduced) v *= 0.4f;
            // mostly curls and strips; the odd crumb
            float r = Random.value;
            int shape = r < 0.08f ? 0 : (r < 0.2f ? Random.Range(1, 3) : Random.Range(3, Shapes.Length));
            _flakes.Add(new Flake
            {
                x = x, y = y, z = 0.5f,
                vx = v.x, vy = v.y,
                vz = Reduced ? Random.Range(15f, 30f) : Random.Range(28f, 75f) * Mathf.Lerp(0.8f, 1.25f, force * 0.5f),
                shape = (byte)shape,
                rot = (byte)Random.Range(0, 4),
                face = face, hi = hi, back = back,
                tumble = Random.Range(0.04f, 0.1f),
                showBack = Random.value < 0.3f,
            });
            _dirty = true;
        }

        /// <summary>Fine latex dust: single pixels that hop and fade.</summary>
        public void EmitDust(float x, float y, Color32 col, Vector2 dir)
        {
            if (_flakes.Count >= MaxFlakes) return;
            Vector2 v = dir.normalized * Random.Range(6f, 26f) + Random.insideUnitCircle * 10f;
            _flakes.Add(new Flake
            {
                x = x, y = y, z = 0.5f, vx = v.x, vy = v.y, vz = Random.Range(15f, 40f),
                shape = 0, face = col, hi = col, back = col, tumble = 1f, dust = true,
            });
            _dirty = true;
        }

        /// <summary>The coin brushes settled debris out of its way.</summary>
        public void Brush(Vector2 c, float r, Vector2 dir)
        {
            float rr = (r + 1.5f) * (r + 1.5f);
            Vector2 d = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector2.zero;
            for (int i = 0; i < _flakes.Count; i++)
            {
                var f = _flakes[i];
                if (!f.settled) continue;
                float dx = f.x - c.x, dy = f.y - c.y;
                if (dx * dx + dy * dy > rr) continue;
                Vector2 away = new Vector2(dx, dy);
                away = away.sqrMagnitude > 0.01f ? away.normalized : Random.insideUnitCircle.normalized;
                Vector2 v = away * Random.Range(30f, 60f) + d * Random.Range(25f, 55f);
                f.vx = v.x; f.vy = v.y; f.vz = Random.Range(20f, 55f); f.z = 0.5f;
                f.settled = false; f.settledAge = 0f;
                _flakes[i] = f;
                _dirty = true;
            }
        }

        /// <summary>A new ticket slams down: debris resting inside rect (stage px) blows outward.</summary>
        public void BlowAway(RectInt rect)
        {
            Vector2 c = rect.center;
            for (int i = 0; i < _flakes.Count; i++)
            {
                var f = _flakes[i];
                if (f.x < rect.xMin - 2 || f.x > rect.xMax + 2 || f.y < rect.yMin - 2 || f.y > rect.yMax + 2) continue;
                Vector2 away = new Vector2(f.x - c.x, f.y - c.y);
                away = away.sqrMagnitude > 0.01f ? away.normalized : Random.insideUnitCircle.normalized;
                Vector2 v = away * Random.Range(90f, 190f);
                f.vx = v.x; f.vy = v.y; f.vz = Random.Range(40f, 110f); f.z = Mathf.Max(f.z, 0.5f);
                f.settled = false; f.settledAge = 0f;
                _flakes[i] = f;
                _dirty = true;
            }
        }

        public void ClearAll()
        {
            _flakes.Clear();
            _dirty = true;
        }

        void RecycleOldestSettled()
        {
            int best = -1; float bestAge = -1f;
            for (int i = 0; i < _flakes.Count; i++)
                if (_flakes[i].settled && _flakes[i].settledAge > bestAge) { bestAge = _flakes[i].settledAge; best = i; }
            if (best >= 0) _flakes.RemoveAt(best);
        }

        void Update()
        {
            if (_tex == null) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 1f / 30f);
            if (_tickCooldown > 0f) _tickCooldown -= dt;

            bool anyMoving = false;
            for (int i = _flakes.Count - 1; i >= 0; i--)
            {
                var f = _flakes[i];
                f.age += dt;
                if (f.settled)
                {
                    f.settledAge += dt;
                    // settled debris on the felt slowly gets cleared so the table never silts up
                    if (f.dust && f.settledAge > 0.6f) { _flakes.RemoveAt(i); _dirty = true; continue; }
                    _flakes[i] = f;
                    continue;
                }

                anyMoving = true;
                f.vz -= Gravity * dt;
                f.z += f.vz * dt;
                f.x += f.vx * dt;
                f.y += f.vy * dt;

                if (f.z > 0.01f)
                {
                    // air drag; tumbling flakes flutter a little (lateral wobble)
                    float drag = f.dust ? 3f : 1.6f;
                    f.vx *= Mathf.Exp(-drag * dt);
                    f.vy *= Mathf.Exp(-drag * dt);
                    f.tumbleT += dt;
                    if (f.tumbleT >= f.tumble)
                    {
                        f.tumbleT -= f.tumble;
                        f.rot = (byte)((f.rot + 1) & 3);
                        f.showBack = !f.showBack && Random.value < 0.45f;
                    }
                }
                else
                {
                    f.z = 0f;
                    if (f.vz < -38f && !f.dust)
                    {
                        // bounce: lose most of the energy, kick sideways a touch
                        f.vz = -f.vz * 0.32f;
                        f.vx = f.vx * 0.55f + Random.Range(-8f, 8f);
                        f.vy = f.vy * 0.55f + Random.Range(-8f, 8f);
                        if (_tickCooldown <= 0f && f.shape >= 3)
                        {
                            _tickCooldown = 0.045f;
                            _audio?.PlaySfx("sfx_foil_tick", 0.16f, 0.35f);
                        }
                    }
                    else
                    {
                        f.vz = 0f;
                        // skid on the felt
                        f.vx *= Mathf.Exp(-11f * dt);
                        f.vy *= Mathf.Exp(-11f * dt);
                        if (Mathf.Abs(f.vx) < 2.5f && Mathf.Abs(f.vy) < 2.5f)
                        {
                            f.vx = f.vy = 0f;
                            f.settled = true;
                            f.showBack = Random.value < 0.2f;
                            f.settledAge = 0f;
                            f.x = Mathf.Round(f.x); f.y = Mathf.Round(f.y);
                        }
                    }
                }

                if (f.x < -4 || f.x > W + 4 || f.y < -4 || f.y > H + 4) { _flakes.RemoveAt(i); _dirty = true; continue; }
                _flakes[i] = f;
                _dirty = true;
            }

            // A settled shiny flake occasionally catches the lamp light: 1-frame glints
            _glintClock += dt;
            if (_glintClock > 0.09f)
            {
                _glintClock = 0f;
                if (_flakes.Count > 0) _dirty = true;
            }

            if (_dirty) Redraw();
            _dirty = anyMoving;
        }

        static readonly Color32 Clear = new Color32(0, 0, 0, 0);

        void Redraw()
        {
            System.Array.Clear(_buf, 0, _buf.Length);
            Color32 shadow = Pal.A(Pal.Ink, 0.5f);
            Color32 restShadow = Pal.A(Pal.Ink, 0.28f);
            Color32 glint = Pal.White;
            int glintSeed = Mathf.FloorToInt(Time.unscaledTime * 11f);

            // pass 1: shadows on the table
            for (int i = 0; i < _flakes.Count; i++)
            {
                var f = _flakes[i];
                if (f.dust) continue;
                int sx = Mathf.RoundToInt(f.x), sy = Mathf.RoundToInt(f.y);
                var shp = Shapes[f.shape];
                if (f.settled)
                {
                    if (shp.Length < 3) continue;
                    foreach (var o in shp) { var p = Rot(o, f.rot); Put(sx + p.x + 1, sy + p.y + 1, restShadow, true); }
                }
                else
                {
                    // the higher it flies, the further the shadow falls down-right (light from top-left)
                    int off = 1 + Mathf.FloorToInt(f.z * 0.18f);
                    foreach (var o in shp) { var p = Rot(o, f.rot); Put(sx + p.x + off, sy + p.y + off, shadow, true); }
                }
            }

            // pass 2: flakes, airborne ones lifted by z
            for (int i = 0; i < _flakes.Count; i++)
            {
                var f = _flakes[i];
                int sx = Mathf.RoundToInt(f.x), sy = Mathf.RoundToInt(f.y - f.z);
                if (f.dust)
                {
                    float a = f.settled ? Mathf.Clamp01(1f - f.settledAge / 0.6f) : 1f;
                    if (a > 0.5f) Put(sx, sy, f.face, false);
                    continue;
                }
                var shp = Shapes[f.shape];
                Color32 col = f.showBack ? f.back : f.face;
                for (int k = 0; k < shp.Length; k++)
                {
                    var p = Rot(shp[k], f.rot);
                    Color32 c = col;
                    // the shiny face shows a highlight pixel at its top-left end
                    if (!f.showBack && k == 0 && shp.Length > 1) c = f.hi;
                    Put(sx + p.x, sy + p.y, c, false);
                }
                // rare 1-frame glint on resting shiny flakes
                if (f.settled && !f.showBack && ((i * 131 + glintSeed * 17) % 97) == 0)
                    Put(sx, sy, glint, false);
            }

            _tex.SetPixels32(_buf);
            _tex.Apply(false);
        }

        static Vector2Int Rot(Vector2Int o, int r)
        {
            switch (r & 3)
            {
                case 1: return new Vector2Int(-o.y, o.x);
                case 2: return new Vector2Int(-o.x, -o.y);
                case 3: return new Vector2Int(o.y, -o.x);
                default: return o;
            }
        }

        void Put(int x, int y, Color32 c, bool onlyIfEmpty)
        {
            if (x < 0 || y < 0 || x >= W || y >= H) return;
            int idx = (H - 1 - y) * W + x;               // texture rows run bottom-up
            if (onlyIfEmpty && _buf[idx].a != 0) return;
            _buf[idx] = c;
        }
    }
}
