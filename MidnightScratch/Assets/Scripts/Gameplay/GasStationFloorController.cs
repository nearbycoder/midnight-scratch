using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MidnightScratch
{
    /// <summary>
    /// Walk-in gas station ("Sal's Midnight Fuel &amp; Mart"). Everything lives on a 480x270 native-pixel stage that
    /// matches bg_gas_station, so characters stand exactly where the painting expects them.
    /// </summary>
    public class GasStationFloorController : MonoBehaviour
    {
        public GameObject RootObject { get; private set; }

        // Stage landmarks (native art pixels, see tools/pixel/packs/station.py)
        const float FeetY = 229f;      // floor line (floor starts at y 208)
        const float NpcFeetY = 228f;   // NPCs stand a hair further back
        const float MinX = 22f, MaxX = 350f;   // counter front starts at x 364
        const float WalkSpeed = 84f;   // art px per second

        private RectTransform _stage;
        private Image _tubeOff, _tubeDim;

        // Act renovations painted over the station wall (native px, draw order matters: later glows are baked over earlier pieces).
        private struct Upgrade { public string key; public int x, y, w, h, act; public Upgrade(string k, int x, int y, int w, int h, int a) { key = k; this.x = x; this.y = y; this.w = w; this.h = h; act = a; } }
        private static readonly Upgrade[] Upgrades =
        {
            new Upgrade("upg_a2_string_lights", 0, 40, 480, 9, 2),
            new Upgrade("upg_a2_neon_dogs", 226, 108, 41, 28, 2),
            new Upgrade("upg_a2_stools", 232, 190, 68, 25, 2),
            new Upgrade("upg_a3_backroom", 306, 120, 56, 95, 3),
            new Upgrade("upg_a3_rope", 307, 189, 54, 27, 3),
            new Upgrade("upg_a3_arcade", 0, 151, 25, 64, 3),
            new Upgrade("upg_a4_vault", 306, 120, 56, 96, 4),
            new Upgrade("upg_a4_camera", 294, 39, 16, 10, 4),
            new Upgrade("upg_a4_money_counter", 450, 134, 20, 15, 4),
            new Upgrade("upg_a5_trim", 0, 144, 480, 9, 5),
            new Upgrade("upg_a5_shield66", 312, 44, 39, 39, 5),
            new Upgrade("upg_a5_disco", 232, 52, 16, 18, 5),
            new Upgrade("upg_a5_flecks_0", 4, 52, 435, 71, 5),
            new Upgrade("upg_a6_carpet", 21, 218, 346, 20, 6),
            new Upgrade("upg_a6_chandelier", 432, 36, 41, 25, 6),
            new Upgrade("upg_a6_throne", 411, 132, 33, 50, 6),
            new Upgrade("upg_a6_gild", 306, 120, 56, 88, 6),
        };
        private readonly List<(Image img, int act)> _upgradeImgs = new List<(Image, int)>();
        private Image _flecks;
        private Sprite[] _fleckFrames;
        private float _fleckTimer;
        private float _flickerWait = 3f, _flickerStep;
        private int _flickerLeft;
        private RectTransform _playerRt;
        private Image _playerImg;
        private RectTransform _promptRt;
        private Image _promptKey;
        private TextMeshProUGUI _promptKeyText, _promptText;
        private TextMeshProUGUI _stationBannerText;
        private GameObject _touchControlsGroup;

        private class Npc { public string id; public GameObject go; public Image img; public float phase; }
        private readonly List<Npc> _npcs = new List<Npc>();
        private Npc _sal;

        private float _playerX = 70f;
        private float _animT;
        private bool _facingRight = true;
        private float? _autoTarget;
        private string _autoAction;

        private GameConfigData _config;
        private GameStateData _state;
        private InputRouter _input;
        private AudioManager _audio;
        private DialogueAndJuiceUI _dialogue;
        private Action _onEnterCounter;

        private struct Hotspot
        {
            public string id;
            public float x;
            public float radius;
            public string verb;
            public int minAct;
        }

        private readonly List<Hotspot> _hotspots = new List<Hotspot>
        {
            new Hotspot { id = "doors",    x = 58f,  radius = 24f, verb = "Ring the door chime", minAct = 1 },
            new Hotspot { id = "vinnie",   x = 100f, radius = 12f, verb = "Talk to Vinnie",      minAct = 3 },
            new Hotspot { id = "coolers",  x = 145f, radius = 26f, verb = "Peek in the cooler",  minAct = 1 },
            new Hotspot { id = "grill",    x = 252f, radius = 22f, verb = "Poke the roller grill", minAct = 1 },
            new Hotspot { id = "brenda",   x = 296f, radius = 13f, verb = "Talk to Brenda",      minAct = 2 },
            new Hotspot { id = "sterling", x = 328f, radius = 10f, verb = "Talk to Sterling",    minAct = 4 },
            new Hotspot { id = "counter",  x = 350f, radius = 10f, verb = "Scratch counter",     minAct = 1 },
        };

        public void Build(
            Transform parent,
            GameConfigData config,
            GameStateData state,
            InputRouter input,
            AudioManager audio,
            DialogueAndJuiceUI dialogue,
            Action onEnterCounter)
        {
            _config = config;
            _state = state;
            _input = input;
            _audio = audio;
            _dialogue = dialogue;
            _onEnterCounter = onEnterCounter;

            var root = UIStyleHelper.CreateRect("GasStationFloor", parent);
            UIStyleHelper.Stretch(root);
            RootObject = root.gameObject;

            // Letterbox fill for non-16:9 screens.
            var fill = UIStyleHelper.CreatePanel("Letterbox", root, Pal.Ink);
            UIStyleHelper.Stretch(fill.rectTransform);
            fill.raycastTarget = false;

            _stage = UIStyleHelper.CreateRect("Stage", root);
            UIStyleHelper.Place(_stage, 0, 0, 480, 270, Anc.C);
            var bg = UIStyleHelper.CreateImage("StationBg", _stage, "bg_gas_station", false);
            UIStyleHelper.Stretch(bg.rectTransform);
            bg.raycastTarget = false;

            _upgradeImgs.Clear();
            foreach (var u in Upgrades)
            {
                var img = UIStyleHelper.Pix("Upg_" + u.key, _stage, u.key);
                UIStyleHelper.PlaceIn(img.rectTransform, u.x, u.y, u.w, u.h);
                img.raycastTarget = false;
                img.gameObject.SetActive(false);
                _upgradeImgs.Add((img, u.act));
                if (u.key == "upg_a5_flecks_0") _flecks = img;
            }
            _fleckFrames = new[] { UIStyleHelper.LoadArt("upg_a5_flecks_0"), UIStyleHelper.LoadArt("upg_a5_flecks_1") };

            // The middle pendant tube is on its last legs: a dead-diffuser overlay blinks in short stutters
            _tubeOff = UIStyleHelper.Pix("TubeFlicker", _stage, "fx_tube_off");
            UIStyleHelper.PlaceIn(_tubeOff.rectTransform, 208, 49, 64, 3);
            _tubeOff.raycastTarget = false;
            _tubeOff.enabled = false;
            _tubeDim = UIStyleHelper.CreatePanel("TubeDim", _stage, Pal.A(Pal.Ink, 0.10f));
            UIStyleHelper.PlaceIn(_tubeDim.rectTransform, 150, 40, 180, 168);
            _tubeDim.raycastTarget = false;
            _tubeDim.enabled = false;

            // Click/tap the painting itself: walk there, then interact.
            AddClickZone("ClickDoors", 16, 92, 84, 116, "doors");
            AddClickZone("ClickCoolers", 106, 86, 78, 122, "coolers");
            AddClickZone("ClickGrill", 226, 126, 74, 82, "grill");
            AddClickZone("ClickCounter", 364, 140, 116, 70, "counter");

            // Sal stands behind the counter: clip him at the counter top so his legs disappear behind it.
            var salClip = UIStyleHelper.CreateRect("SalClip", _stage);
            UIStyleHelper.PlaceIn(salClip, 395, 120, 64, 65);           // bottom edge = counter top (y 185)
            salClip.gameObject.AddComponent<RectMask2D>();
            _sal = MakeNpc("sal", salClip, 427f - 395f, 206f - 120f, null);

            _npcs.Add(MakeNpc("vinnie", _stage, 100f, NpcFeetY, "vinnie"));
            _npcs.Add(MakeNpc("brenda", _stage, 300f, NpcFeetY, "brenda"));
            _npcs.Add(MakeNpc("sterling", _stage, 336f, NpcFeetY, "sterling"));

            // Player
            _playerRt = UIStyleHelper.CreateRect("Player", _stage);
            _playerRt.anchorMin = _playerRt.anchorMax = new Vector2(0, 1);
            _playerRt.pivot = new Vector2(0.5f, 0f);
            _playerRt.sizeDelta = UIStyleHelper.NativeSize("player_idle_0");
            var pShadow = UIStyleHelper.CreatePanel("FeetShadow", _playerRt, Pal.A(Pal.Ink, 0.45f));
            UIStyleHelper.PlaceIn(pShadow.rectTransform, 6, 54, 20, 3);
            pShadow.raycastTarget = false;
            _playerImg = UIStyleHelper.CreateImage("Sprite", _playerRt, "player_idle_0", false);
            UIStyleHelper.Stretch(_playerImg.rectTransform);
            _playerImg.raycastTarget = false;

            // Prompt tag floating above the player's head: [key] + verb, on a paper tag.
            _promptRt = UIStyleHelper.CreateRect("Prompt", _stage);
            _promptRt.anchorMin = _promptRt.anchorMax = new Vector2(0, 1);
            _promptRt.pivot = new Vector2(0.5f, 0f);
            var tag = UIStyleHelper.Slice("Tag", _promptRt, "ui_paper");
            UIStyleHelper.Stretch(tag.rectTransform);
            _promptKey = UIStyleHelper.Slice("Key", _promptRt, "ui_btn_ink");
            _promptKeyText = UIStyleHelper.CreateText("KeyTxt", _promptKey.transform, "E", 40, Pal.White, TextAlignmentOptions.Center);
            UIStyleHelper.Inset(_promptKeyText.rectTransform, 1, 0, 1, 2);
            _promptText = UIStyleHelper.CreateText("Verb", _promptRt, "", 40, Pal.Ink, TextAlignmentOptions.MidlineLeft);
            _promptText.textWrappingMode = TextWrappingModes.NoWrap;
            var tail = UIStyleHelper.CreatePanel("Tail", _promptRt, Pal.Paper0);
            tail.rectTransform.anchorMin = tail.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            tail.rectTransform.sizeDelta = new Vector2(4 * UIStyleHelper.PX, 2 * UIStyleHelper.PX);
            tail.rectTransform.anchoredPosition = new Vector2(0, -1 * UIStyleHelper.PX);
            _promptRt.gameObject.SetActive(false);

            // Act / renovation tag under the quest note.
            var ren = UIStyleHelper.Slice("ActTag", root, "ui_btn_ink");
            UIStyleHelper.Place(ren.rectTransform, 4, 30, 150, 14, Anc.TL);
            _stationBannerText = UIStyleHelper.CreateText("RenTxt", ren.transform, "", 40, Pal.Teal2, TextAlignmentOptions.Center);
            UIStyleHelper.Inset(_stationBannerText.rectTransform, 3, 1, 3, 3);
            UIStyleHelper.AutoSize(_stationBannerText, 20, 40);

            BuildTouchControls(root);
            RefreshActVisuals();
            UpdatePlayerVisual(false);
        }

        private Npc MakeNpc(string id, Transform parent, float x, float feetY, string hotspot)
        {
            string key = "npc_" + id;
            var img = UIStyleHelper.CreateImage(id + "NPC", parent, key, false);
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.sizeDelta = UIStyleHelper.NativeSize(key);
            rt.anchoredPosition = new Vector2(Mathf.Round(x) * UIStyleHelper.PX, -feetY * UIStyleHelper.PX);
            if (hotspot != null)
            {
                var btn = img.gameObject.AddComponent<Button>();
                btn.transition = Selectable.Transition.None;
                btn.onClick.AddListener(() => WalkTo(x, hotspot));
            }
            else img.raycastTarget = false;
            return new Npc { id = id, go = img.gameObject, img = img, phase = UnityEngine.Random.value * 2f };
        }

        private void AddClickZone(string name, float x, float y, float w, float h, string hotspot)
        {
            var rt = UIStyleHelper.CreateRect(name, _stage);
            UIStyleHelper.PlaceIn(rt, x, y, w, h);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = new Color(0, 0, 0, 0);
            var btn = rt.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            float target = Mathf.Clamp(x + w * 0.5f, MinX, MaxX);
            btn.onClick.AddListener(() => WalkTo(target, hotspot));
        }

        private void WalkTo(float x, string hotspot)
        {
            if (hotspot == "counter") { _audio?.PlaySfx("sfx_spot_pop", 0.75f); _onEnterCounter?.Invoke(); return; }
            _autoTarget = Mathf.Clamp(x, MinX, MaxX);
            _autoAction = hotspot;
        }

        private void BuildTouchControls(RectTransform root)
        {
            var grp = UIStyleHelper.CreateRect("TouchWalkPad", root);
            UIStyleHelper.Stretch(grp);
            _touchControlsGroup = grp.gameObject;

            AddHoldButton(grp, "WalkLeft", "ico_arrow_left", 6, 238, -1f, Anc.BL);
            AddHoldButton(grp, "WalkRight", "ico_arrow_right", 48, 238, 1f, Anc.BL);

            var act = UIStyleHelper.Btn("TouchInteract", grp, "Use", "gold", 30, () => _input?.QueueTouchInteract());
            UIStyleHelper.Place(act.GetComponent<RectTransform>(), 410, 238, 64, 26, Anc.BR);

            _touchControlsGroup.SetActive(Application.isMobilePlatform);
        }

        private void AddHoldButton(Transform parent, string name, string icon, float x, float y, float axisValue, Anc anc)
        {
            var btn = UIStyleHelper.Btn(name, parent, "", "blue", 20, null);
            var rt = btn.GetComponent<RectTransform>();
            UIStyleHelper.Place(rt, x, y, 38, 26, anc);
            var ico = UIStyleHelper.Pix("Ico", btn.transform, icon);
            ico.rectTransform.anchoredPosition = new Vector2(0, 1 * UIStyleHelper.PX);
            ico.rectTransform.sizeDelta *= 2f;

            var trig = btn.gameObject.AddComponent<EventTrigger>();
            void Add(EventTriggerType t, Action a)
            {
                var e = new EventTrigger.Entry { eventID = t };
                e.callback.AddListener(_ => a());
                trig.triggers.Add(e);
            }
            Add(EventTriggerType.PointerDown, () => { if (_input != null) _input.TouchWalkAxis = axisValue; });
            Add(EventTriggerType.PointerUp, () => { if (_input != null) _input.TouchWalkAxis = 0f; });
            Add(EventTriggerType.PointerExit, () => { if (_input != null && Mathf.Approximately(_input.TouchWalkAxis, axisValue)) _input.TouchWalkAxis = 0f; });
        }

        public void OnEnterFloor()
        {
            RefreshActVisuals();
            _audio?.PlaySfx("sfx_door_chime", 0.75f, 0.02f);
            if (_config?.funnyBarks?.welcome != null && _config.funnyBarks.welcome.Count > 0)
            {
                string line = _config.funnyBarks.welcome[UnityEngine.Random.Range(0, _config.funnyBarks.welcome.Count)];
                _dialogue?.ShowBark("sal", $"SAL: \"{line}\"", 4.5f);
            }
        }

        public void RefreshActVisuals()
        {
            if (_state == null) return;
            foreach (var n in _npcs)
            {
                int need = n.id == "brenda" ? 2 : n.id == "vinnie" ? 3 : 4;
                n.go.SetActive(_state.currentAct >= need);
            }
            foreach (var (img, act) in _upgradeImgs)
                img.gameObject.SetActive(_state.currentAct >= act);

            int idx = Mathf.Clamp(_state.currentAct - 1, 0, _config.storyActs.Count - 1);
            var actDef = _config.storyActs[idx];
            if (_stationBannerText != null)
                _stationBannerText.text = actDef.stationUpgradeName;
        }

        private void AnimateMirrorBall(float dt)
        {
            if (_flecks == null || !_flecks.gameObject.activeSelf || _fleckFrames[1] == null) return;
            _fleckTimer += dt;
            if (_fleckTimer < 0.2f) return;  // ~5 fps, a lazy disco spin
            _fleckTimer = 0f;
            _flecks.sprite = _flecks.sprite == _fleckFrames[0] ? _fleckFrames[1] : _fleckFrames[0];
        }

        private void AnimateTubeFlicker(float dt)
        {
            if (_tubeOff == null) return;
            // Act 1's upgrade is literally "Flickering Neon Fixed": from act 2 the tube behaves
            if (_state != null && _state.currentAct >= 2)
            {
                _tubeOff.enabled = _tubeDim.enabled = false;
                _flickerLeft = 0;
                return;
            }
            if (_flickerLeft > 0)
            {
                _flickerStep -= dt;
                if (_flickerStep <= 0f)
                {
                    _flickerLeft--;
                    bool off = _flickerLeft > 0 && (_flickerLeft % 2 == 1);
                    _tubeOff.enabled = off;
                    _tubeDim.enabled = off;
                    _flickerStep = UnityEngine.Random.Range(0.04f, 0.11f);
                }
                return;
            }
            _flickerWait -= dt;
            if (_flickerWait <= 0f)
            {
                _flickerLeft = UnityEngine.Random.Range(2, 4) * 2 + 1;
                _flickerStep = 0f;
                _flickerWait = UnityEngine.Random.Range(3.5f, 8f);
            }
        }

        private void Update()
        {
            if (RootObject == null || !RootObject.activeSelf) return;
            AnimateNpcs();
            AnimateTubeFlicker(Time.unscaledDeltaTime);
            AnimateMirrorBall(Time.unscaledDeltaTime);
            if (_dialogue != null && (_dialogue.IsDialogueOpen || _dialogue.IsTitleOpen)) return;

            if (_touchControlsGroup != null)
                _touchControlsGroup.SetActive(Application.isMobilePlatform || (_input != null && _input.ActiveMode == InputDeviceMode.Touch));

            float h = _input != null ? _input.MoveHorizontal : 0f;
            if (Mathf.Abs(h) > 0.05f) _autoTarget = null;
            else if (_autoTarget.HasValue)
            {
                float d = _autoTarget.Value - _playerX;
                if (Mathf.Abs(d) < 1.5f)
                {
                    _autoTarget = null;
                    string a = _autoAction; _autoAction = null;
                    if (a != null) TriggerHotspot(a);
                }
                else h = Mathf.Sign(d);
            }

            bool walking = Mathf.Abs(h) > 0.05f;
            if (walking)
            {
                _playerX = Mathf.Clamp(_playerX + h * WalkSpeed * Time.unscaledDeltaTime, MinX, MaxX);
                _facingRight = h > 0f;
            }
            _animT += Time.unscaledDeltaTime;
            UpdatePlayerVisual(walking);

            // Nearest hotspot
            Hotspot? nearest = null;
            float best = 999f;
            foreach (var hs in _hotspots)
            {
                if (_state.currentAct < hs.minAct) continue;
                float d = Mathf.Abs(_playerX - hs.x);
                if (d <= hs.radius && d < best) { best = d; nearest = hs; }
            }

            if (nearest.HasValue && !walking)
            {
                ShowPrompt(_input != null ? _input.GetPromptLabel("E", "A", "Use") : "E", nearest.Value.verb);
                if (_input != null && _input.InteractPressed) TriggerHotspot(nearest.Value.id);
            }
            else if (nearest.HasValue && nearest.Value.id == "counter" && _playerX >= MaxX - 0.5f && h > 0f)
            {
                // Bumping into the counter steps up to it.
                TriggerHotspot("counter");
            }
            else _promptRt.gameObject.SetActive(false);
        }

        private void ShowPrompt(string key, string verb)
        {
            _promptRt.gameObject.SetActive(true);
            _promptKeyText.text = key;
            _promptText.text = verb;
            float keyW = Mathf.Max(10f, Mathf.Ceil(_promptKeyText.GetPreferredValues(key).x / UIStyleHelper.PX) + 6f);
            float textW = Mathf.Ceil(_promptText.GetPreferredValues(verb).x / UIStyleHelper.PX);
            float w = 3 + keyW + 3 + textW + 5;
            _promptRt.sizeDelta = new Vector2(w * UIStyleHelper.PX, 16 * UIStyleHelper.PX);
            UIStyleHelper.PlaceIn(_promptKey.rectTransform, 3, 2, keyW, 12);
            UIStyleHelper.PlaceIn(_promptText.rectTransform, 3 + keyW + 3, 2, textW + 2, 11);
            float px = Mathf.Clamp(Mathf.Round(_playerX), w * 0.5f + 2, 478 - w * 0.5f);
            float bob = Mathf.Repeat(_animT, 1f) < 0.5f ? 0f : 1f;
            _promptRt.anchoredPosition = new Vector2(px * UIStyleHelper.PX, -(FeetY - 60 - bob) * UIStyleHelper.PX);
        }

        private void AnimateNpcs()
        {
            float t = Time.unscaledTime;
            void Tick(Npc n)
            {
                if (n == null || !n.go.activeInHierarchy) return;
                // Two-frame idle: hold the base pose, blink/fidget briefly every couple of seconds.
                bool alt = Mathf.Repeat(t + n.phase, 2.4f) > 2.1f;
                var sp = UIStyleHelper.LoadArt(alt ? $"npc_{n.id}_1" : $"npc_{n.id}");
                if (sp != null && n.img.sprite != sp) n.img.sprite = sp;
            }
            Tick(_sal);
            foreach (var n in _npcs) Tick(n);
        }

        private void UpdatePlayerVisual(bool walking)
        {
            if (_playerRt == null) return;
            string key = walking ? $"player_walk_{(int)(_animT * 8f) % 4}" : $"player_idle_{((int)(_animT * 1.6f)) % 2}";
            var sp = UIStyleHelper.LoadArt(key);
            if (sp != null && _playerImg.sprite != sp) _playerImg.sprite = sp;
            _playerRt.anchoredPosition = new Vector2(Mathf.Round(_playerX) * UIStyleHelper.PX, -FeetY * UIStyleHelper.PX);
            _playerRt.localScale = new Vector3(_facingRight ? 1f : -1f, 1f, 1f);
        }

        private Vector3 StagePoint(float x, float y) =>
            _stage.TransformPoint(new Vector3((x - 240f) * UIStyleHelper.PX, (135f - y) * UIStyleHelper.PX, 0f));

        private void TriggerHotspot(string id)
        {
            _audio?.PlaySfx("sfx_spot_pop", 0.75f);
            _promptRt.gameObject.SetActive(false);
            if (id == "counter")
            {
                _onEnterCounter?.Invoke();
                return;
            }

            if (id == "doors")
            {
                _audio?.PlaySfx("sfx_door_chime", 0.9f, 0.01f);
                _dialogue?.ShowBark("sal", "SAL: \"Quit triggering the door chime. Every ding-dong shaves two days off my sanity!\"", 4.5f);
            }
            else if (id == "coolers")
            {
                var list = _config.funnyBarks.cooler_inspect;
                _dialogue?.SpawnFlyingSprite(StagePoint(145, 150), "sym_coffee", 64f);
                _dialogue?.ShowBark("sal", $"COOLER: \"{list[UnityEngine.Random.Range(0, list.Count)]}\"", 4.5f);
            }
            else if (id == "grill")
            {
                var list = _config.funnyBarks.hotdog_inspect;
                _dialogue?.SpawnFlyingSprite(StagePoint(246, 150), "sym_mystery_meat", 64f);
                _dialogue?.SpawnFloatingText(StagePoint(246, 130), "Tenured since 2003!", Pal.Lime2, 30f);
                _dialogue?.ShowBark("sal", $"ROLLER GRILL: \"{list[UnityEngine.Random.Range(0, list.Count)]}\"", 4.5f);
            }
            else if (id == "brenda")
            {
                _dialogue?.ShowDialogue(new List<DialogueLineDef> {
                    new DialogueLineDef { speaker = "Brenda", portrait = "brenda", text = "Keep leveling up your favorite scratch cards, sugar! Higher Mastery shifts the odds straight toward the big shiny jackpots!" },
                    new DialogueLineDef { speaker = "Brenda", portrait = "brenda", text = "And don't forget the Holo Sticker Packs in the Stickers tab. Those passive multipliers stack forever!" }
                });
            }
            else if (id == "vinnie")
            {
                _dialogue?.ShowDialogue(new List<DialogueLineDef> {
                    new DialogueLineDef { speaker = "Vinnie Two-Coins", portrait = "vinnie", text = "Listen close, kid. Open the Almanac of Fortune once your Shift Earnings pass $2.5 Million." },
                    new DialogueLineDef { speaker = "Vinnie Two-Coins", portrait = "vinnie", text = "Cash in a Shift Change to mint permanent Lucky Stamps. Next shift you'll blow past Acts 1 and 2 in minutes flat!" }
                });
            }
            else if (id == "sterling")
            {
                _dialogue?.ShowDialogue(new List<DialogueLineDef> {
                    new DialogueLineDef { speaker = "Inspector Sterling", portrait = "sterling", text = "I've got my magnifying glass on you! Every Diamond Razor and Laser Coin swipe is being logged by the Audit Bureau!" },
                    new DialogueLineDef { speaker = "Inspector Sterling", portrait = "sterling", text = "...Though between you and me, those Syndicate Black cards are rumored to drop raw Lucky Stamps on a jackpot." }
                });
            }
        }
    }
}
