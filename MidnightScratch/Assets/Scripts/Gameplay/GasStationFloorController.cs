using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MidnightScratch
{
    /// <summary>
    /// Playable 2D Walk-In Gas Station interior ("Sal's Midnight Fuel & Mart").
    /// Walk through the sliding glass doors, inspect the soda coolers & 2003 roller grill,
    /// chat with Sal, Brenda, Vinnie Two-Coins, and Inspector Sterling, and step up to the
    /// scratch-off lottery counter!
    /// </summary>
    public class GasStationFloorController : MonoBehaviour
    {
        public GameObject RootObject { get; private set; }

        private RectTransform _floorContainer;
        private RectTransform _playerRt;
        private Image _playerImg;
        private TextMeshProUGUI _promptText;
        private TextMeshProUGUI _stationBannerText;
        private GameObject _touchControlsGroup;

        // NPC visuals that unlock across story acts
        private GameObject _brendaObj;
        private GameObject _vinnieObj;
        private GameObject _sterlingObj;
        private Image _neonOverlayGlow;

        private float _playerX = 0.14f; // Normalized 0.08 .. 0.88 across the floor
        private float _walkBobPhase;
        private bool _facingRight = true;

        private GameConfigData _config;
        private GameStateData _state;
        private InputRouter _input;
        private AudioManager _audio;
        private DialogueAndJuiceUI _dialogue;
        private Action _onEnterCounter;

        private struct Hotspot
        {
            public string id;
            public float xNorm;
            public float radius;
            public string label;
            public int minAct;
        }

        private readonly List<Hotspot> _hotspots = new List<Hotspot>
        {
            new Hotspot { id = "doors",    xNorm = 0.12f, radius = 0.09f, label = "SLIDING GLASS DOORS", minAct = 1 },
            new Hotspot { id = "coolers",  xNorm = 0.30f, radius = 0.09f, label = "MIDNIGHT SODA COOLERS", minAct = 1 },
            new Hotspot { id = "brenda",   xNorm = 0.42f, radius = 0.08f, label = "TALK TO BRENDA", minAct = 2 },
            new Hotspot { id = "grill",    xNorm = 0.54f, radius = 0.09f, label = "2003 ROLLER GRILL", minAct = 1 },
            new Hotspot { id = "vinnie",   xNorm = 0.65f, radius = 0.08f, label = "TALK TO VINNIE TWO-COINS", minAct = 3 },
            new Hotspot { id = "sterling", xNorm = 0.74f, radius = 0.08f, label = "TALK TO INSPECTOR STERLING", minAct = 4 },
            new Hotspot { id = "counter",  xNorm = 0.85f, radius = 0.12f, label = "STEP UP TO SAL'S SCRATCH COUNTER", minAct = 1 },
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

            _floorContainer = UIStyleHelper.CreateRect("GasStationFloor", parent);
            UIStyleHelper.Stretch(_floorContainer);
            RootObject = _floorContainer.gameObject;

            // Illustrated panoramic Gas Station interior
            var bgRt = UIStyleHelper.CreateRect("StationBg", _floorContainer);
            UIStyleHelper.Stretch(bgRt);
            var bgImg = bgRt.gameObject.AddComponent<Image>();
            bgImg.sprite = UIStyleHelper.LoadArt("bg_gas_station");
            bgImg.color = Color.white;

            // Dynamic Neon Ambience Rim Tint (brightens as you renovate Sal's across Acts!)
            var neonRt = UIStyleHelper.CreateRect("NeonTint", _floorContainer);
            UIStyleHelper.Stretch(neonRt);
            _neonOverlayGlow = neonRt.gameObject.AddComponent<Image>();
            _neonOverlayGlow.sprite = UIStyleHelper.WhiteSprite;
            _neonOverlayGlow.color = new Color(0.2f, 0.9f, 1f, 0.03f);
            _neonOverlayGlow.raycastTarget = false;

            // Clickable floor shortcuts so Mouse/Touch players can also tap directly on counter or NPCs!
            AddClickableZone("ClickCooler", 0.23f, 0.36f, () => { _playerX = 0.30f; TriggerHotspot("coolers"); });
            AddClickableZone("ClickGrill", 0.48f, 0.60f, () => { _playerX = 0.54f; TriggerHotspot("grill"); });
            AddClickableZone("ClickCounter", 0.76f, 0.96f, () => { _playerX = 0.85f; _onEnterCounter?.Invoke(); });

            // NPCs standing inside the gas station
            CreateNpcSprite("SalNPC", "char_sal_cutout", 0.89f, 0.22f, 0.48f, null);
            _brendaObj = CreateNpcSprite("BrendaNPC", "char_brenda_cutout", 0.42f, 0.14f, 0.44f, () => TriggerHotspot("brenda"));
            _vinnieObj = CreateNpcSprite("VinnieNPC", "char_vinnie_cutout", 0.65f, 0.14f, 0.44f, () => TriggerHotspot("vinnie"));
            _sterlingObj = CreateNpcSprite("SterlingNPC", "char_sterling_cutout", 0.74f, 0.14f, 0.44f, () => TriggerHotspot("sterling"));

            // Playable Protagonist Character
            _playerRt = UIStyleHelper.CreateRect("PlayerCharacter", _floorContainer);
            _playerRt.sizeDelta = new Vector2(210, 260);
            _playerImg = _playerRt.gameObject.AddComponent<Image>();
            _playerImg.sprite = UIStyleHelper.LoadArt("char_player_cutout");
            _playerImg.preserveAspect = true;
            _playerImg.raycastTarget = false;

            // Floating chunky wooden interaction prompt above floor
            var promptBg = UIStyleHelper.CreateImage("PromptPlank", _floorContainer, "ui_wood_plank", false, Color.white);
            promptBg.rectTransform.anchorMin = new Vector2(0.28f, 0.81f);
            promptBg.rectTransform.anchorMax = new Vector2(0.72f, 0.885f);
            promptBg.rectTransform.offsetMin = Vector2.zero;
            promptBg.rectTransform.offsetMax = Vector2.zero;
            _promptText = UIStyleHelper.CreateText("PromptTxt", promptBg.transform, "WALK RIGHT TO SAL'S COUNTER!", 14, UIStyleHelper.NeonGold, TextAlignmentOptions.Center, FontStyles.Normal, true, true);
            _promptText.enableAutoSizing = true;
            _promptText.fontSizeMin = 10;
            _promptText.fontSizeMax = 15;
            UIStyleHelper.Stretch(_promptText.rectTransform, 14, 4, 14, 4);

            // Station renovation wooden sign top-left
            var renBg = UIStyleHelper.CreateImage("StationRenovationBadge", _floorContainer, "ui_wood_plank", false, new Color(0.85f, 0.92f, 1f));
            renBg.rectTransform.anchorMin = new Vector2(0.015f, 0.81f);
            renBg.rectTransform.anchorMax = new Vector2(0.265f, 0.885f);
            renBg.rectTransform.offsetMin = Vector2.zero;
            renBg.rectTransform.offsetMax = Vector2.zero;
            _stationBannerText = UIStyleHelper.CreateText("RenTxt", renBg.transform, "SAL'S MIDNIGHT FUEL & MART", 12, UIStyleHelper.NeonCyan, TextAlignmentOptions.Center, FontStyles.Normal, true, true);
            _stationBannerText.enableAutoSizing = true;
            _stationBannerText.fontSizeMin = 9;
            _stationBannerText.fontSizeMax = 13;
            UIStyleHelper.Stretch(_stationBannerText.rectTransform, 12, 4, 12, 4);

            // Direct "GO TO SCRATCH COUNTER" chunky wood button top-right
            var goBtn = UIStyleHelper.CreateButton("GoCounterBtn", _floorContainer, "SCRATCH COUNTER >", new Color(0.24f, 0.82f, 0.44f), Color.white, 15, () => {
                _onEnterCounter?.Invoke();
            }, UIStyleHelper.InkDark, "ui_wood_plank");
            var grt = goBtn.GetComponent<RectTransform>();
            grt.anchorMin = new Vector2(0.735f, 0.81f);
            grt.anchorMax = new Vector2(0.985f, 0.885f);
            grt.offsetMin = Vector2.zero;
            grt.offsetMax = Vector2.zero;

            // Mobile / Touch On-Screen D-Pad & Interact Buttons
            BuildTouchControls();
            RefreshActVisuals();
            UpdatePlayerVisual(0f);
        }

        private void AddClickableZone(string name, float xMin, float xMax, Action onClick)
        {
            var rt = UIStyleHelper.CreateRect(name, _floorContainer);
            rt.anchorMin = new Vector2(xMin, 0.16f);
            rt.anchorMax = new Vector2(xMax, 0.76f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var img = rt.gameObject.AddComponent<Image>();
            img.color = new Color(0, 0, 0, 0);
            var btn = rt.gameObject.AddComponent<Button>();
            btn.onClick.AddListener(() => onClick?.Invoke());
        }

        private GameObject CreateNpcSprite(string name, string artKey, float xNorm, float yMin, float yMax, Action onClick)
        {
            var rt = UIStyleHelper.CreateRect(name, _floorContainer);
            rt.anchorMin = new Vector2(xNorm - 0.06f, yMin);
            rt.anchorMax = new Vector2(xNorm + 0.06f, yMax);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = UIStyleHelper.LoadArt(artKey);
            img.preserveAspect = true;
            if (onClick != null)
            {
                var btn = rt.gameObject.AddComponent<Button>();
                btn.onClick.AddListener(() => onClick());
            }
            else img.raycastTarget = false;
            return rt.gameObject;
        }

        private void BuildTouchControls()
        {
            var rt = UIStyleHelper.CreateRect("TouchWalkPad", _floorContainer);
            rt.anchorMin = new Vector2(0.02f, 0.03f);
            rt.anchorMax = new Vector2(0.98f, 0.15f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            _touchControlsGroup = rt.gameObject;

            AddHoldTouchButton(rt, "WalkLeft", "◀ WALK", new Vector2(0f, 0f), new Vector2(0.14f, 1f), -1f);
            AddHoldTouchButton(rt, "WalkRight", "WALK ▶", new Vector2(0.155f, 0f), new Vector2(0.295f, 1f), 1f);

            var actBtn = UIStyleHelper.CreateButton("TouchInteract", rt, "INTERACT", new Color(0.85f, 0.45f, 0.12f, 0.92f), Color.white, 20, () => {
                _input?.QueueTouchInteract();
            }, UIStyleHelper.NeonGold);
            var art = actBtn.GetComponent<RectTransform>();
            art.anchorMin = new Vector2(0.82f, 0f);
            art.anchorMax = new Vector2(1f, 1f);
            art.offsetMin = Vector2.zero;
            art.offsetMax = Vector2.zero;

            _touchControlsGroup.SetActive(Application.isMobilePlatform);
        }

        private void AddHoldTouchButton(Transform parent, string name, string label, Vector2 aMin, Vector2 aMax, float axisValue)
        {
            var img = UIStyleHelper.CreatePanel(name, parent, new Color(0.08f, 0.16f, 0.24f, 0.85f), UIStyleHelper.NeonCyan, 2f);
            img.rectTransform.anchorMin = aMin;
            img.rectTransform.anchorMax = aMax;
            img.rectTransform.offsetMin = Vector2.zero;
            img.rectTransform.offsetMax = Vector2.zero;
            var txt = UIStyleHelper.CreateText("Lbl", img.transform, label, 20, Color.white);
            UIStyleHelper.Stretch(txt.rectTransform);

            var trig = img.gameObject.AddComponent<EventTrigger>();
            var down = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
            down.callback.AddListener(_ => { if (_input != null) _input.TouchWalkAxis = axisValue; });
            var up = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
            up.callback.AddListener(_ => { if (_input != null) _input.TouchWalkAxis = 0f; });
            var exit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
            exit.callback.AddListener(_ => { if (_input != null && Mathf.Approximately(_input.TouchWalkAxis, axisValue)) _input.TouchWalkAxis = 0f; });
            trig.triggers.Add(down);
            trig.triggers.Add(up);
            trig.triggers.Add(exit);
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
            if (_brendaObj != null) _brendaObj.SetActive(_state.currentAct >= 2);
            if (_vinnieObj != null) _vinnieObj.SetActive(_state.currentAct >= 3);
            if (_sterlingObj != null) _sterlingObj.SetActive(_state.currentAct >= 4);

            int idx = Mathf.Clamp(_state.currentAct - 1, 0, _config.storyActs.Count - 1);
            var actDef = _config.storyActs[idx];
            if (_stationBannerText != null)
                _stationBannerText.text = $"ACT {_state.currentAct}: {actDef.stationUpgradeName.ToUpper()}";

            if (_neonOverlayGlow != null)
            {
                Color tint = _state.currentAct switch
                {
                    1 => new Color(0.10f, 0.35f, 0.45f, 0.04f),
                    2 => new Color(0.20f, 0.85f, 0.90f, 0.06f),
                    3 => new Color(0.75f, 0.25f, 0.95f, 0.08f),
                    4 => new Color(0.95f, 0.25f, 0.35f, 0.08f),
                    5 => new Color(1.00f, 0.78f, 0.20f, 0.10f),
                    _ => new Color(1.00f, 0.35f, 0.85f, 0.12f),
                };
                _neonOverlayGlow.color = tint;
            }
        }

        private void Update()
        {
            if (RootObject == null || !RootObject.activeSelf) return;
            if (_dialogue != null && (_dialogue.IsDialogueOpen || _dialogue.IsTitleOpen)) return;

            if (_touchControlsGroup != null)
                _touchControlsGroup.SetActive(Application.isMobilePlatform || (_input != null && _input.ActiveMode == InputDeviceMode.Touch));

            float h = _input != null ? _input.MoveHorizontal : 0f;
            if (Mathf.Abs(h) > 0.05f)
            {
                _playerX = Mathf.Clamp(_playerX + h * 0.28f * Time.unscaledDeltaTime, 0.08f, 0.86f);
                _facingRight = h > 0f;
                _walkBobPhase += Time.unscaledDeltaTime * 11f;
            }
            else
            {
                _walkBobPhase = Mathf.Lerp(_walkBobPhase, 0f, Time.unscaledDeltaTime * 8f);
            }

            UpdatePlayerVisual(Mathf.Abs(h));

            // Find nearest active hotspot
            Hotspot? nearest = null;
            float bestDist = 999f;
            foreach (var hs in _hotspots)
            {
                if (_state.currentAct < hs.minAct) continue;
                float d = Mathf.Abs(_playerX - hs.xNorm);
                if (d <= hs.radius && d < bestDist)
                {
                    bestDist = d;
                    nearest = hs;
                }
            }

            if (nearest.HasValue)
            {
                string keyHint = _input != null ? _input.GetPromptLabel("[E / SPACE]", "[A]", "[TAP INTERACT]") : "[E]";
                _promptText.text = $"{keyHint}  {nearest.Value.label}";
                _promptText.color = nearest.Value.id == "counter" ? UIStyleHelper.NeonGreen : UIStyleHelper.NeonGold;
                if (_input != null && _input.InteractPressed)
                    TriggerHotspot(nearest.Value.id);
            }
            else
            {
                string moveHint = _input != null ? _input.GetPromptLabel("A/D OR ARROWS", "LEFT STICK", "WALK BUTTONS") : "A/D";
                _promptText.text = $"USE {moveHint} TO EXPLORE SAL'S  •  WALK RIGHT FOR SCRATCH COUNTER";
                _promptText.color = UIStyleHelper.CreamPaper;
            }
        }

        private void UpdatePlayerVisual(float moveMag)
        {
            if (_playerRt == null) return;
            float bob = moveMag > 0.05f ? Mathf.Abs(Mathf.Sin(_walkBobPhase)) * 0.025f : Mathf.Sin(Time.unscaledTime * 2.2f) * 0.005f;
            _playerRt.anchorMin = new Vector2(_playerX, 0.13f + bob);
            _playerRt.anchorMax = new Vector2(_playerX, 0.13f + bob);
            _playerRt.pivot = new Vector2(0.5f, 0f);
            _playerRt.anchoredPosition = Vector2.zero;
            _playerRt.localScale = new Vector3(_facingRight ? 1f : -1f, 1f, 1f);
        }

        private void TriggerHotspot(string id)
        {
            _audio?.PlaySfx("sfx_spot_pop", 0.75f);
            if (id == "counter")
            {
                _onEnterCounter?.Invoke();
                return;
            }

            if (id == "doors")
            {
                _audio?.PlaySfx("sfx_door_chime", 0.9f, 0.01f);
                _dialogue?.ShowBark("sal", "SAL: \"Quit triggering the door chime—every ding-dong shaves two days off my sanity!\"", 4.5f);
            }
            else if (id == "coolers")
            {
                var list = _config.funnyBarks.cooler_inspect;
                _dialogue?.SpawnFlyingSprite(new Vector2(Screen.width * 0.34f, Screen.height * 0.55f), "sym_coffee", 78f);
                _dialogue?.ShowBark("sal", $"COOLER: \"{list[UnityEngine.Random.Range(0, list.Count)]}\"", 4.5f);
            }
            else if (id == "grill")
            {
                var list = _config.funnyBarks.hotdog_inspect;
                // FUN INTERACTIVE TOY: Clicking the 2003 roller grill launches a spinning radioactive green hot dog!
                _dialogue?.SpawnFlyingSprite(new Vector2(Screen.width * 0.54f, Screen.height * 0.55f), "sym_mystery_dog", 96f);
                _dialogue?.SpawnFloatingText(new Vector2(Screen.width * 0.54f, Screen.height * 0.64f), "2003 TENURED DOG!", UIStyleHelper.NeonGreen, 22f);
                _dialogue?.ShowBark("sal", $"ROLLER GRILL: \"{list[UnityEngine.Random.Range(0, list.Count)]}\"", 4.5f);
            }
            else if (id == "brenda")
            {
                _dialogue?.ShowDialogue(new List<DialogueLineDef> {
                    new DialogueLineDef { speaker = "Brenda", portrait = "brenda", text = "Keep leveling up your favorite scratch cards, sugar! Higher Mastery shifts the odds straight toward the big shiny jackpots!" },
                    new DialogueLineDef { speaker = "Brenda", portrait = "brenda", text = "And don't forget Holo Sticker Packs in the Tools tab—those passive multipliers stack forever!" }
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
