using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MidnightScratch
{
    /// <summary>
    /// Sal's scratch counter, seen from above: a dark green counter mat under a lamp.
    /// Everything is laid out on the 480x270 art-pixel grid (see UIStyleHelper.Place):
    ///   left  — pinned "Upgrades" note, Lucky Coyote bobblehead, tip jar, wooden cash box
    ///   centre— the ticket being scratched, the pinned odds slip, loose tickets, auto-scratcher, magnet
    ///   right — the red ticket-dispenser case with paper binder tabs (Tickets / Tools / Stickers)
    /// Animations are sprite-frame swaps and whole-pixel hops (rotating pixel art smears it).
    /// </summary>
    public class CounterTabletopController : MonoBehaviour
    {
        const float PX = UIStyleHelper.PX;

        public GameObject RootObject { get; private set; }
        public ScratchFoilWidget ActiveCardWidget { get; private set; }

        private RectTransform _root;
        private ScratchEngine _engine;
        private GameStateData _state;
        private SettingsManager _settings;
        private AudioManager _audio;
        private InputRouter _input;
        private DialogueAndJuiceUI _dialogue;
        private Action _onReturnToFloor;
        private Action _onOpenAlmanac;
        private Action _onActOrVictoryEvent;

        // Left
        private Button _bobbleUpgradeBtn, _coinSizeBtn, _coinTierBtn;
        private TextMeshProUGUI _bobbleUpgradeLabel, _coinSizeLabel, _coinTierLabel;
        private TextMeshProUGUI _bobbleUpgradeCost, _coinSizeCost, _coinTierCost;
        private Image _coinTierIcon;
        private Image _bobbleSpriteImg;
        private RectTransform _bobbleSpriteRt;
        private TextMeshProUGUI _coyoteHypeText;
        private RectTransform _tipJarRt;
        private TextMeshProUGUI _tipJarSubLabel;
        private TextMeshProUGUI _cashText;
        private TextMeshProUGUI _stampsText;
        private Button _almanacBtn;
        private TextMeshProUGUI _almanacBtnLabel;

        // Scissors
        private RectTransform _scissorsRt;
        private Image _scissorsImg, _scissorsShadow;
        private float _scissorsSnipTimer;

        // Centre
        private TextMeshProUGUI _paytableHeader;
        private TextMeshProUGUI _paytableRule;
        private TextMeshProUGUI _paytableFooter;
        private RectTransform _paytableRowsParent;
        private readonly List<GameObject> _paytableRowObjs = new List<GameObject>();
        private string _paytableCardId;
        private int _paytableLevel = -1;

        private Button _quickBuyAgainBtn;
        private TextMeshProUGUI _quickBuyAgainLabel;

        private RectTransform _looseCardsLayer;
        private readonly List<GameObject> _looseCardVisuals = new List<GameObject>();

        private GameObject _autoScratcherObj;
        private RectTransform _autoScratcherRt;
        private Image _autoScratcherImg;
        private TextMeshProUGUI _autoQueueText;
        private Image _autoProgressFill;
        private Button _magnetBtn;
        private RectTransform _magnetRt;
        private Vector2 _autoBasePos, _tipBasePos, _bobbleBasePos;

        // Coin cursor
        private RectTransform _coinCursorRt;
        private ScratchShavingsFx _shavings;

        // Coin fountain: winnings fly from the ticket into the cash crate and the cash counts up as they land
        private class CoinFx { public RectTransform rt; public Image img; public Vector2 p0, p1, p2; public float t, delay, dur, flip; public double value; }
        private readonly List<CoinFx> _coins = new List<CoinFx>();
        private double _cashInFlight;
        private RectTransform _crateRt, _cashIcoRt;
        private Vector2 _crateBase;
        private float _crateBumpTimer, _clinkCooldown;
        private int _clinkStep;
        private int _chatterFrame;
        private Image _coinCursorImg;

        // Right: dispenser case
        private GameObject _ticketsListObj, _toolsListObj, _stickersListObj;
        private Image _tabTicketsImg, _tabToolsImg, _tabStickersImg;
        private RectTransform _tabTicketsRt, _tabToolsRt, _tabStickersRt;

        private readonly List<TicketRowRefs> _ticketRows = new List<TicketRowRefs>();
        private readonly List<ToolRowRefs> _toolRows = new List<ToolRowRefs>();
        private readonly List<StickerSlotRefs> _stickerSlots = new List<StickerSlotRefs>();

        private readonly Queue<string> _looseTickets = new Queue<string>();
        private readonly Queue<string> _autoQueue = new Queue<string>();
        private float _autoProgress;
        private float _autoMagnetTimer;
        private float _bobbleWobbleTimer;
        private float _coyoteHypeTimer;
        private float _tipJarBounceTimer;
        private float _frameClock;

        private class TicketRowRefs
        {
            public CardDef card;
            public string style;
            public Button buyBtn;
            public Button stripBtn;
            public Image bgImg;
            public Image thumbImg;
            public Image lockImg;
            public Image xpFill;
            public GameObject xpBar;
            public TextMeshProUGUI nameTxt;
            public TextMeshProUGUI subTxt;
            public TextMeshProUGUI costTxt;
            public TextMeshProUGUI stripTxt;
        }

        private class ToolRowRefs
        {
            public string key;
            public Button btn;
            public TextMeshProUGUI titleTxt;
            public TextMeshProUGUI costTxt;
        }

        private class StickerSlotRefs
        {
            public StickerDef sticker;
            public Image bg;
            public Image icon;
            public TextMeshProUGUI label;
        }

        public void Build(
            Transform parent,
            ScratchEngine engine,
            GameStateData state,
            SettingsManager settings,
            AudioManager audio,
            InputRouter input,
            DialogueAndJuiceUI dialogue,
            Action onReturnToFloor,
            Action onOpenAlmanac,
            Action onActOrVictoryEvent)
        {
            _engine = engine;
            _state = state;
            _settings = settings;
            _audio = audio;
            _input = input;
            _dialogue = dialogue;
            _onReturnToFloor = onReturnToFloor;
            _onOpenAlmanac = onOpenAlmanac;
            _onActOrVictoryEvent = onActOrVictoryEvent;

            _root = UIStyleHelper.CreateRect("CounterTabletop", parent);
            UIStyleHelper.Stretch(_root);
            RootObject = _root.gameObject;

            // Counter mat: native 480x270 art, centred; dark felt fills any extra aspect-ratio margin.
            var fill = UIStyleHelper.CreatePanel("MatFill", _root, Pal.Felt0);
            UIStyleHelper.Stretch(fill.rectTransform);
            var mat = UIStyleHelper.Pix("CounterMat", _root, "bg_counter_mat");
            UIStyleHelper.Place(mat.rectTransform, 0, 0, 480, 270, Anc.C);

            _looseCardsLayer = UIStyleHelper.CreateRect("LooseTickets", _root);
            UIStyleHelper.Place(_looseCardsLayer, 124, 186, 136, 56, Anc.C);

            BuildLeftDeskZone();
            BuildCenterDeskZone();
            BuildRightDispenser();
            // Foil shavings fly over everything on the table (but under the coin and HUD)
            _shavings = new GameObject("ShavingsFx").AddComponent<ScratchShavingsFx>();
            _shavings.Init(_root, _settings, _audio);
            ActiveCardWidget.Shavings = _shavings;

            BuildCoinCursor();

            SwitchTab(0);
            RefreshAllUI();

            if (_state.totalCardsScratched == 0 && _state.cash >= _engine.GetEffectiveCardCost(_state, _engine.GetCardDef("lucky_penny")))
                BuyTickets("lucky_penny", 1, silent: true);
        }

        // ================================================================== LEFT

        private void BuildLeftDeskZone()
        {
            // 1) Pinned paper note: Upgrades
            var note = UIStyleHelper.Slice("UpgradesNote", _root, "ui_paper");
            UIStyleHelper.Place(note.rectTransform, 4, 30, 112, 78, Anc.TL);
            var pin = UIStyleHelper.Pix("Pin", note.transform, "ui_pin_red");
            UIStyleHelper.PlaceIn(pin.rectTransform, 52, -3, 7, 6);
            UIStyleHelper.Label(note.transform, "Upgrades", 6, 3, 100, 12, 30, Pal.Paper3, TextAlignmentOptions.Center);

            _bobbleUpgradeBtn = UpgradeRow(note.transform, 17, "BobbleBtn", "ico_star", out _bobbleUpgradeLabel, out _bobbleUpgradeCost, out _, TryBuyBobble);
            _coinSizeBtn = UpgradeRow(note.transform, 37, "CoinSizeBtn", "ico_coin", out _coinSizeLabel, out _coinSizeCost, out _, TryBuyCoinSize);
            _coinTierBtn = UpgradeRow(note.transform, 57, "CoinTierBtn", "coin_silver", out _coinTierLabel, out _coinTierCost, out _coinTierIcon, TryBuyCoinTier);

            // 2) Scissors on the mat, right of the note (click = buy a strip of the selected ticket)
            _scissorsRt = UIStyleHelper.Prop("DeskScissors", _root, "prop_scissors", out _scissorsImg);
            _scissorsShadow = _scissorsRt.GetChild(0).GetComponent<Image>();
            UIStyleHelper.Place(_scissorsRt, 62, 114, 48, 28, Anc.TL);
            _scissorsImg.raycastTarget = true;
            _scissorsImg.gameObject.AddComponent<Button>().onClick.AddListener(OnScissorsDeskClicked);

            // 3) Lucky Coyote bobblehead + tip jar sitting on the mat (no boxes)
            _bobbleSpriteRt = UIStyleHelper.Prop("BobbleCoyote", _root, "bobble_1", out _bobbleSpriteImg);
            UIStyleHelper.Place(_bobbleSpriteRt, 14, 150, 28, 40, Anc.BL);
            _bobbleBasePos = _bobbleSpriteRt.anchoredPosition;
            _bobbleSpriteImg.raycastTarget = true;
            _bobbleSpriteImg.gameObject.AddComponent<Button>().onClick.AddListener(OnBobbleClicked);
            _coyoteHypeText = UIStyleHelper.Label(_root, "PET ME", 0, 0, 1, 1, 20, Pal.Gold2, TextAlignmentOptions.Center, UIStyleHelper.TxtFx.Outline);
            UIStyleHelper.Place(_coyoteHypeText.rectTransform, 2, 191, 52, 9, Anc.BL);

            _tipJarRt = UIStyleHelper.Prop("TipJar", _root, "prop_tip_jar", out var jarImg);
            UIStyleHelper.Place(_tipJarRt, 70, 160, 24, 30, Anc.BL);
            _tipBasePos = _tipJarRt.anchoredPosition;
            jarImg.raycastTarget = true;
            jarImg.gameObject.AddComponent<Button>().onClick.AddListener(OnTipJarClicked);
            _tipJarSubLabel = UIStyleHelper.Label(_root, "TIP +$4", 0, 0, 1, 1, 20, Pal.Lime2, TextAlignmentOptions.Center, UIStyleHelper.TxtFx.Outline);
            UIStyleHelper.Place(_tipJarSubLabel.rectTransform, 56, 191, 52, 9, Anc.BL);

            // 4) Wooden cash box: money + lucky stamps
            var crate = UIStyleHelper.Slice("CashCrate", _root, "ui_crate");
            UIStyleHelper.Place(crate.rectTransform, 4, 202, 112, 44, Anc.BL);
            _crateRt = crate.rectTransform;
            _crateBase = _crateRt.anchoredPosition;
            var cashIco = UIStyleHelper.Pix("CashIco", crate.transform, "ico_cash");
            _cashIcoRt = cashIco.rectTransform;
            UIStyleHelper.PlaceIn(cashIco.rectTransform, 9, 8, 12, 12);
            _cashText = UIStyleHelper.Label(crate.transform, "$12", 24, 5, 82, 18, 40, Pal.Gold2, TextAlignmentOptions.MidlineLeft, UIStyleHelper.TxtFx.Outline);
            UIStyleHelper.AutoSize(_cashText, 20, 40);
            var stampIco = UIStyleHelper.Pix("StampIco", crate.transform, "ico_stamp");
            UIStyleHelper.PlaceIn(stampIco.rectTransform, 9, 25, 12, 12);
            _stampsText = UIStyleHelper.Label(crate.transform, "0", 24, 24, 82, 14, 30, Pal.Lime2, TextAlignmentOptions.MidlineLeft, UIStyleHelper.TxtFx.Outline);
            UIStyleHelper.AutoSize(_stampsText, 20, 30);

            // 5) Almanac (prestige book)
            _almanacBtn = UIStyleHelper.Btn("AlmanacBtn", _root, "Almanac [B]", "purp", 30, () =>
            {
                _audio?.PlaySfx("sfx_spot_pop", 0.8f);
                _onOpenAlmanac?.Invoke();
            });
            UIStyleHelper.Place(_almanacBtn.GetComponent<RectTransform>(), 4, 248, 112, 18, Anc.BL);
            _almanacBtnLabel = _almanacBtn.GetComponentInChildren<TextMeshProUGUI>();
        }

        /// <summary>One upgrade line on the paper note: paper key with name (left), price (right) and an icon.</summary>
        private Button UpgradeRow(Transform note, float y, string name, string icon, out TextMeshProUGUI label, out TextMeshProUGUI cost, out Image iconImg, Action onClick)
        {
            var btn = UIStyleHelper.Btn(name, note, "", "paper", 20, onClick);
            UIStyleHelper.PlaceIn(btn.GetComponent<RectTransform>(), 4, y, 104, 19);
            var t = btn.transform;
            label = UIStyleHelper.Label(t, "", 4, 2, 60, 12, 30, Pal.Ink, TextAlignmentOptions.MidlineLeft);
            UIStyleHelper.AutoSize(label, 20, 30);
            cost = UIStyleHelper.Label(t, "", 54, 2, 32, 12, 30, Pal.Lime0, TextAlignmentOptions.MidlineRight);
            UIStyleHelper.AutoSize(cost, 20, 30);
            iconImg = UIStyleHelper.Pix("Ico", t, icon);
            bool isCoin = icon.StartsWith("coin_");
            UIStyleHelper.PlaceIn(iconImg.rectTransform, isCoin ? 87 : 89, isCoin ? 0 : 2, isCoin ? 16 : 12, isCoin ? 16 : 12);
            return btn;
        }

        // ================================================================== CENTRE

        private void BuildCenterDeskZone()
        {
            var cardHost = UIStyleHelper.CreateRect("ActiveScratchCard", _root);
            UIStyleHelper.Place(cardHost, 130, 40, 100, 140, Anc.C);
            ActiveCardWidget = cardHost.gameObject.AddComponent<ScratchFoilWidget>();
            ActiveCardWidget.Initialize(_engine, _state, _settings, _audio, _input);
            ActiveCardWidget.OnCardCompleted += HandleManualCardCompleted;
            ActiveCardWidget.StageOrigin = new Vector2Int(130, 40);
            ActiveCardWidget.OnSpotPopped += (pos, txt, col) => _dialogue?.SpawnFloatingText(pos, txt, col, 30f);

            // Odds slip: paper, taped to the mat
            var slip = UIStyleHelper.Slice("OddsSlip", _root, "ui_paper");
            UIStyleHelper.Place(slip.rectTransform, 240, 46, 96, 132, Anc.C);
            var tape = UIStyleHelper.Pix("Tape", slip.transform, "ui_tape");
            UIStyleHelper.PlaceIn(tape.rectTransform, 38, -3, 19, 6);

            _paytableHeader = UIStyleHelper.Label(slip.transform, "Lucky Penny", 5, 5, 86, 14, 30, Pal.Ink, TextAlignmentOptions.Center);
            UIStyleHelper.AutoSize(_paytableHeader, 20, 30);
            _paytableRule = UIStyleHelper.Label(slip.transform, "Match 2 to WIN.", 5, 18, 86, 10, 20, Pal.Paper3, TextAlignmentOptions.Center);

            var well = UIStyleHelper.Slice("OddsWell", slip.transform, "ui_inset_paper");
            UIStyleHelper.PlaceIn(well.rectTransform, 5, 30, 86, 84);
            _paytableRowsParent = UIStyleHelper.CreateRect("Rows", well.transform);
            UIStyleHelper.Inset(_paytableRowsParent, 2, 2, 2, 2);
            var vlg = _paytableRowsParent.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 0;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandHeight = false;
            vlg.childAlignment = TextAnchor.UpperCenter;

            _paytableFooter = UIStyleHelper.Label(slip.transform, "Difficulty: 1", 5, 116, 86, 12, 20, Pal.Paper3, TextAlignmentOptions.Center);

            // Buy button under the card
            _quickBuyAgainBtn = UIStyleHelper.Btn("QuickBuyBtn", _root, "BUY TICKET [R]", "lime", 30, BuySelectedOrPopLoose);
            UIStyleHelper.Place(_quickBuyAgainBtn.GetComponent<RectTransform>(), 124, 246, 136, 20, Anc.C);
            _quickBuyAgainLabel = _quickBuyAgainBtn.GetComponentInChildren<TextMeshProUGUI>();

            // Auto-scratcher machine (unlockable) — click to feed it tickets
            _autoScratcherRt = UIStyleHelper.Prop("AutoScratcher", _root, "prop_auto_scratcher", out _autoScratcherImg);
            UIStyleHelper.Place(_autoScratcherRt, 268, 192, 44, 40, Anc.C);
            _autoBasePos = _autoScratcherRt.anchoredPosition;
            _autoScratcherObj = _autoScratcherRt.gameObject;
            _autoScratcherImg.raycastTarget = true;
            _autoScratcherImg.gameObject.AddComponent<Button>().onClick.AddListener(FeedSelectedIntoAutoScratcher);

            var progBg = UIStyleHelper.Slice("AutoProg", _autoScratcherRt, "ui_inset");
            UIStyleHelper.PlaceIn(progBg.rectTransform, 6, 42, 32, 6);
            _autoProgressFill = UIStyleHelper.Slice("Fill", progBg.transform, "ui_bar_lime");
            _autoProgressFill.rectTransform.anchorMin = Vector2.zero;
            _autoProgressFill.rectTransform.anchorMax = new Vector2(0f, 1f);
            _autoProgressFill.rectTransform.offsetMin = new Vector2(PX, PX);
            _autoProgressFill.rectTransform.offsetMax = new Vector2(0, -PX);
            _autoQueueText = UIStyleHelper.Label(_autoScratcherRt, "0/3", -6, 48, 56, 9, 20, Pal.Teal2, TextAlignmentOptions.Center, UIStyleHelper.TxtFx.Outline);

            // Magnet
            _magnetRt = UIStyleHelper.Prop("Magnet", _root, "prop_magnet", out var magImg);
            UIStyleHelper.Place(_magnetRt, 316, 198, 28, 28, Anc.C);
            magImg.raycastTarget = true;
            _magnetBtn = magImg.gameObject.AddComponent<Button>();
            _magnetBtn.onClick.AddListener(TriggerMagnetVacuum);
            UIStyleHelper.Label(_magnetRt, "[Q]", -4, 29, 36, 9, 20, Pal.Gold2, TextAlignmentOptions.Center, UIStyleHelper.TxtFx.Outline);
        }

        // ================================================================== RIGHT: dispenser case

        private void BuildRightDispenser()
        {
            // binder tabs stick out above the case
            _tabTicketsImg = Tab("TabTickets", 350, "Tickets", 0, out _tabTicketsRt);
            _tabToolsImg = Tab("TabTools", 393, "Tools", 1, out _tabToolsRt);
            _tabStickersImg = Tab("TabStickers", 430, "Stickers", 2, out _tabStickersRt);

            var caseImg = UIStyleHelper.Slice("DispenserCase", _root, "ui_case");
            UIStyleHelper.Place(caseImg.rectTransform, 344, 38, 132, 228, Anc.TR);

            _ticketsListObj = CreateScrollList(caseImg.transform, "TicketsScroll", out RectTransform ticketsContent);
            _toolsListObj = CreateScrollList(caseImg.transform, "ToolsScroll", out RectTransform toolsContent);
            _stickersListObj = CreateScrollList(caseImg.transform, "StickersScroll", out RectTransform stickersContent);

            foreach (var card in _engine.Config.cards)
                _ticketRows.Add(BuildTicketRow(ticketsContent, card));

            AddToolRow(toolsContent, "scissors", "ico_scissors", TryBuyScissors);
            AddToolRow(toolsContent, "auto_unlock", "ico_ticket", TryBuyAutoUnlock);
            AddToolRow(toolsContent, "auto_speed", "ico_arrow_right", TryBuyAutoSpeed);
            AddToolRow(toolsContent, "auto_cap", "ico_ticket", TryBuyAutoCap);
            AddToolRow(toolsContent, "magnet_unlock", "ico_magnet", TryBuyMagnetUnlock);
            AddToolRow(toolsContent, "magnet_lvl", "ico_magnet", TryBuyMagnetUpgrade);
            AddToolRow(toolsContent, "sticker_pack", "ico_star", TryBuyStickerPack);

            foreach (var st in _engine.Config.stickers)
            {
                var slot = UIStyleHelper.Slice($"Sticker_{st.id}", stickersContent, "ui_row_paper");
                slot.gameObject.AddComponent<LayoutElement>().preferredHeight = 26 * PX;
                var ic = UIStyleHelper.Pix("Icon", slot.transform, st.id);
                UIStyleHelper.PlaceIn(ic.rectTransform, 5, 5, 16, 16);
                var lbl = UIStyleHelper.Label(slot.transform, "???", 25, 2, 82, 22, 20, Pal.Ink, TextAlignmentOptions.MidlineLeft);
                lbl.textWrappingMode = TextWrappingModes.Normal;
                lbl.lineSpacing = -14f;
                _stickerSlots.Add(new StickerSlotRefs { sticker = st, bg = slot, icon = ic, label = lbl });
            }
        }

        private Image Tab(string name, float x, string label, int idx, out RectTransform rt)
        {
            float w = idx == 0 ? 42 : (idx == 1 ? 36 : 44);
            var img = UIStyleHelper.Slice(name, _root, "ui_tab_off");
            img.raycastTarget = true;
            rt = img.rectTransform;
            UIStyleHelper.Place(rt, x, 26, w, 15, Anc.TR);
            img.gameObject.AddComponent<Button>().onClick.AddListener(() => { _audio?.PlaySfx("sfx_spot_pop", 0.5f); SwitchTab(idx); });
            var t = UIStyleHelper.CreateText("Lbl", rt, label, 30, Pal.Ink);
            UIStyleHelper.Inset(t.rectTransform, 1, 0, 1, 2);
            UIStyleHelper.AutoSize(t, 20, 30);
            return img;
        }

        private TicketRowRefs BuildTicketRow(Transform content, CardDef card)
        {
            string style = UIStyleHelper.StyleFor(MoneyFmt.ParseHex(card.accentColor, Pal.Lime2));
            var row = UIStyleHelper.Slice($"CardRow_{card.id}", content, "ui_row_" + style);
            row.raycastTarget = true;
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = 34 * PX;
            var buyBtn = row.gameObject.AddComponent<Button>();
            string cid = card.id;
            buyBtn.onClick.AddListener(() => BuyTickets(cid, 1));
            var t = row.transform;

            bool bright = UIStyleHelper.IsBrightStyle(style);
            var fx = bright ? UIStyleHelper.TxtFx.Plain : UIStyleHelper.TxtFx.Shadow;
            var name = UIStyleHelper.Label(t, card.name, 6, 2, 80, 14, 30, bright ? Pal.Ink : Pal.White, TextAlignmentOptions.MidlineLeft, fx);
            UIStyleHelper.AutoSize(name, 20, 30);
            var sub = UIStyleHelper.Label(t, "Lvl. 0", 6, 16, 40, 10, 30, bright ? Pal.Ink1 : Pal.White, TextAlignmentOptions.MidlineLeft, fx);

            var bar = UIStyleHelper.Slice("XpBar", t, "ui_inset");
            UIStyleHelper.PlaceIn(bar.rectTransform, 6, 27, 44, 5);
            var fill = UIStyleHelper.Slice("Fill", bar.transform, "ui_bar_lime");
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = new Vector2(0f, 1f);
            fill.rectTransform.offsetMin = new Vector2(PX, PX);
            fill.rectTransform.offsetMax = new Vector2(0, -PX);

            var cost = UIStyleHelper.Label(t, "$5", 44, 13, 40, 11, 30, Pal.Lime2, TextAlignmentOptions.MidlineRight, UIStyleHelper.TxtFx.Outline);
            UIStyleHelper.AutoSize(cost, 20, 30);

            var thumb = UIStyleHelper.Pix("Thumb", t, "cardmini_" + card.id);
            UIStyleHelper.PlaceIn(thumb.rectTransform, 86, 1, 24, 32);

            var lockImg = UIStyleHelper.Pix("Lock", t, "ico_lock");
            UIStyleHelper.PlaceIn(lockImg.rectTransform, 92, 11, 12, 12);

            var strip = UIStyleHelper.Btn("StripBtn", t, "x2", "pink", 20, () => BuyTickets(cid, _engine.GetStripBatchSize(_state)));
            // bulk-buy tag sits under the price, clear of the ticket thumbnail
            UIStyleHelper.PlaceIn(strip.GetComponent<RectTransform>(), 58, 23, 26, 11);

            return new TicketRowRefs
            {
                card = card, style = style, buyBtn = buyBtn, stripBtn = strip, bgImg = row, thumbImg = thumb, lockImg = lockImg,
                xpFill = fill, xpBar = bar.gameObject, nameTxt = name, subTxt = sub, costTxt = cost,
                stripTxt = strip.GetComponentInChildren<TextMeshProUGUI>()
            };
        }

        private GameObject CreateScrollList(Transform parent, string name, out RectTransform content)
        {
            var srRt = UIStyleHelper.CreateRect(name, parent);
            UIStyleHelper.Inset(srRt, 8, 8, 8, 8);

            var scroll = srRt.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.scrollSensitivity = 40f;
            scroll.movementType = ScrollRect.MovementType.Clamped;

            var vp = UIStyleHelper.CreateRect("Viewport", srRt);
            UIStyleHelper.Stretch(vp);
            vp.gameObject.AddComponent<RectMask2D>();
            scroll.viewport = vp;

            content = UIStyleHelper.CreateRect("Content", vp);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.offsetMin = Vector2.zero;
            content.offsetMax = Vector2.zero;

            var vlg = content.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 2 * PX;
            vlg.padding = new RectOffset(0, 0, (int)(2 * PX), (int)(4 * PX));
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandHeight = false;

            var csf = content.gameObject.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.content = content;
            return srRt.gameObject;
        }

        private void AddToolRow(Transform parent, string key, string icon, Action onClick)
        {
            var row = UIStyleHelper.Slice($"Tool_{key}", parent, "ui_row_paper");
            row.raycastTarget = true;
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = 28 * PX;
            var btn = row.gameObject.AddComponent<Button>();
            btn.onClick.AddListener(() => onClick?.Invoke());
            btn.transition = Selectable.Transition.ColorTint;
            var cb = btn.colors; cb.disabledColor = new Color(0.78f, 0.75f, 0.72f, 1f); btn.colors = cb;

            var ic = UIStyleHelper.Pix("Icon", row.transform, icon);
            UIStyleHelper.PlaceIn(ic.rectTransform, 6, 8, 12, 12);
            var t = UIStyleHelper.Label(row.transform, key, 21, 2, 66, 24, 20, Pal.Ink, TextAlignmentOptions.MidlineLeft);
            t.textWrappingMode = TextWrappingModes.Normal;
            t.lineSpacing = -14f;
            var c = UIStyleHelper.Label(row.transform, "$0", 78, 6, 30, 16, 30, Pal.Lime0, TextAlignmentOptions.MidlineRight);
            UIStyleHelper.AutoSize(c, 20, 30);
            _toolRows.Add(new ToolRowRefs { key = key, btn = btn, titleTxt = t, costTxt = c });
        }

        private void BuildCoinCursor()
        {
            _coinCursorRt = UIStyleHelper.CreateRect("CoinCursor", _root);
            _coinCursorRt.sizeDelta = new Vector2(16 * PX, 16 * PX);
            _coinCursorImg = _coinCursorRt.gameObject.AddComponent<Image>();
            _coinCursorImg.preserveAspect = true;
            _coinCursorImg.raycastTarget = false;
            _coinCursorRt.gameObject.SetActive(false);
        }

        private void SwitchTab(int idx)
        {
            _ticketsListObj.SetActive(idx == 0);
            _toolsListObj.SetActive(idx == 1);
            _stickersListObj.SetActive(idx == 2);
            void Set(Image img, RectTransform rt, bool on)
            {
                img.sprite = UIStyleHelper.LoadArt(on ? "ui_tab_on" : "ui_tab_off");
                rt.SetAsLastSibling();
            }
            Set(_tabTicketsImg, _tabTicketsRt, idx == 0);
            Set(_tabToolsImg, _tabToolsRt, idx == 1);
            Set(_tabStickersImg, _tabStickersRt, idx == 2);
            // the case sits on top of inactive tabs, the active tab overlaps the case rim
            var caseRt = _root.Find("DispenserCase");
            if (caseRt != null)
            {
                caseRt.SetAsLastSibling();
                (idx == 0 ? _tabTicketsRt : idx == 1 ? _tabToolsRt : _tabStickersRt).SetAsLastSibling();
                if (_shavings != null && _shavings.Rect != null) _shavings.Rect.SetAsLastSibling();
                if (_coinCursorRt != null) _coinCursorRt.SetAsLastSibling();
            }
        }

        private void OnScissorsDeskClicked()
        {
            _scissorsSnipTimer = 1f;
            int batch = Math.Max(1, _engine.GetStripBatchSize(_state));
            BuyTickets(_state.selectedCardId, batch);
        }

        public void BuySelectedOrPopLoose()
        {
            if (_looseTickets.Count > 0)
            {
                string nextId = _looseTickets.Dequeue();
                SpawnCardOnTable(nextId);
                RebuildLooseDeskVisuals();
                RefreshAllUI();
                return;
            }
            BuyTickets(_state.selectedCardId, 1);
        }

        public void BuyTickets(string cardId, int count, bool silent = false)
        {
            var card = _engine.GetCardDef(cardId);
            var prog = _state.GetCardProgress(cardId);
            if (!prog.unlocked) return;

            double unitCost = _engine.GetEffectiveCardCost(_state, card);
            int maxAfford = (int)Math.Floor(_state.cash / unitCost);
            int actual = Math.Min(count, maxAfford);
            if (actual <= 0)
            {
                if (!silent)
                {
                    _audio?.PlaySfx("sfx_lose_wah", 0.5f);
                    var barks = _engine.Config.funnyBarks.broke;
                    _dialogue?.ShowBark("sal", $"SAL: \"{barks[UnityEngine.Random.Range(0, barks.Count)]}\"", 4f);
                }
                return;
            }

            _state.cash -= unitCost * actual;
            _state.selectedCardId = cardId;
            if (!silent)
                _audio?.PlaySfx(actual > 1 ? "sfx_scissors" : "sfx_buy_ticket", 0.85f);

            int placed = 0;
            if (ActiveCardWidget.ActiveRoll == null || ActiveCardWidget.IsCompleted)
            {
                SpawnCardOnTable(cardId);
                placed = 1;
            }
            for (int i = placed; i < actual; i++)
                _looseTickets.Enqueue(cardId);

            RebuildLooseDeskVisuals();
            RefreshAllUI();
        }

        /// <summary>Loose tickets lie on the mat as tiny pixel minis (axis-aligned, slightly overlapping piles).</summary>
        private void RebuildLooseDeskVisuals()
        {
            foreach (var g in _looseCardVisuals)
                if (g != null) Destroy(g);
            _looseCardVisuals.Clear();

            int shown = 0;
            var rng = new System.Random(42);
            foreach (var cid in _looseTickets)
            {
                if (shown >= 16) break;
                var root = UIStyleHelper.Prop($"Loose_{shown}", _looseCardsLayer, "cardmini_" + cid, out var art, 1f);
                int col = shown % 6, layer = shown / 6;
                float x = 2 + col * 22 + rng.Next(-2, 3) + layer * 5;
                float y = 6 + rng.Next(0, 12) + layer * 4;
                UIStyleHelper.PlaceIn(root, Mathf.Round(x), Mathf.Round(y), 24, 32);
                art.raycastTarget = true;
                art.gameObject.AddComponent<Button>().onClick.AddListener(BuySelectedOrPopLoose);
                _looseCardVisuals.Add(root.gameObject);
                shown++;
            }
        }

        public void SpawnCardOnTable(string cardId)
        {
            var card = _engine.GetCardDef(cardId);
            var roll = _engine.RollCard(_state, card);
            ActiveCardWidget.LoadCard(roll);
            RefreshPaytable(card);
        }

        private void HandleManualCardCompleted(ScratchCardRoll roll)
        {
            // Apply fun Coyote Hype +15% bonus if player petted the bobblehead recently!
            if (_coyoteHypeTimer > 0f && roll.totalPayout > 0)
                roll.totalPayout = Math.Round(roll.totalPayout * 1.15);

            bool storyEvent = _engine.ApplyCardResult(_state, roll, out bool leveledUp, out bool wonGameNow);

            Vector2 centerPos = ActiveCardWidget.CardRect.position;
            if (roll.totalPayout > 0)
            {
                int coins = roll.isMegaPrize ? 28 : (roll.isBigPrize ? 16 : Mathf.Clamp(3 + Mathf.FloorToInt((float)System.Math.Log10(System.Math.Max(1, roll.totalPayout)) * 0.8f), 4, 9));
                SpawnCoinFountain(ActiveCardWidget.CardRect, roll.totalPayout, coins);
                _dialogue?.SpawnFloatingText(centerPos + new Vector2(0, 120), MoneyFmt.Format(roll.totalPayout, true),
                    roll.isMegaPrize ? UIStyleHelper.NeonGold : UIStyleHelper.NeonGreen, roll.isMegaPrize ? 38f : 28f);

                if (roll.isMegaPrize)
                {
                    _audio?.PlaySfx("sfx_mega_prize", 1f, 0.02f);
                    _input?.TriggerRumble(0.75f, 0.90f, 0.45f);
                    _dialogue?.ShowPrizeBanner("MEGA PRIZE!!", $"{roll.summaryText}  +{MoneyFmt.Format(roll.totalPayout)}", UIStyleHelper.NeonPink, 2.3f, mega: true);
                    var b = _engine.Config.funnyBarks.win_mega;
                    _dialogue?.ShowBark("sal", $"SAL: \"{b[UnityEngine.Random.Range(0, b.Count)]}\"", 4.5f);
                }
                else if (roll.isBigPrize)
                {
                    _audio?.PlaySfx("sfx_big_prize", 0.95f, 0.04f);
                    _input?.TriggerRumble(0.45f, 0.65f, 0.25f);
                    _dialogue?.ShowPrizeBanner("BIG PRIZE!", $"{roll.summaryText}  +{MoneyFmt.Format(roll.totalPayout)}", UIStyleHelper.NeonGold, 1.8f, mega: false);
                    var b = _engine.Config.funnyBarks.win_big;
                    _dialogue?.ShowBark("sal", $"SAL: \"{b[UnityEngine.Random.Range(0, b.Count)]}\"", 4f);
                }
                else
                {
                    _audio?.PlaySfx("sfx_cash_win", 0.85f);
                    if (UnityEngine.Random.value < 0.35f)
                    {
                        var b = _engine.Config.funnyBarks.win_small;
                        _dialogue?.ShowBark("sal", $"SAL: \"{b[UnityEngine.Random.Range(0, b.Count)]}\"", 3.5f);
                    }
                }
            }
            else
            {
                _audio?.PlaySfx("sfx_lose_wah", 0.7f);
                if (UnityEngine.Random.value < 0.45f)
                {
                    var b = _engine.Config.funnyBarks.lose;
                    _dialogue?.ShowBark("sal", $"SAL: \"{b[UnityEngine.Random.Range(0, b.Count)]}\"", 3.5f);
                }
            }

            if (leveledUp)
            {
                _audio?.PlaySfx("sfx_upgrade", 0.95f);
                var prog = _state.GetCardProgress(roll.card.id);
                _dialogue?.SpawnFloatingText(centerPos + new Vector2(0, 195), $"LEVEL UP! LVL {prog.level}", UIStyleHelper.NeonCyan, 24f);
            }

            RefreshAllUI();
            if (storyEvent || wonGameNow) _onActOrVictoryEvent?.Invoke();
        }

        private void FeedSelectedIntoAutoScratcher()
        {
            if (!_state.autoScratcherUnlocked) return;
            int cap = _engine.GetAutoScratcherCapacity(_state);
            if (_autoQueue.Count >= cap) return;

            if (_looseTickets.Count > 0)
            {
                _autoQueue.Enqueue(_looseTickets.Dequeue());
                RebuildLooseDeskVisuals();
                _audio?.PlaySfx("sfx_buy_ticket", 0.65f);
                RefreshAllUI();
                return;
            }

            var card = _engine.GetCardDef(_state.selectedCardId);
            double cost = _engine.GetEffectiveCardCost(_state, card);
            if (_state.cash >= cost)
            {
                _state.cash -= cost;
                _autoQueue.Enqueue(card.id);
                _audio?.PlaySfx("sfx_buy_ticket", 0.65f);
                RefreshAllUI();
            }
        }

        public void TriggerMagnetVacuum()
        {
            if (!_state.magnetUnlocked || !_state.autoScratcherUnlocked) return;
            int cap = _engine.GetAutoScratcherCapacity(_state);
            int pulled = 0;

            while (_looseTickets.Count > 0 && _autoQueue.Count < cap)
            {
                _autoQueue.Enqueue(_looseTickets.Dequeue());
                pulled++;
            }

            if (pulled == 0 && _autoQueue.Count < cap)
            {
                var card = _engine.GetCardDef(_state.selectedCardId);
                double cost = _engine.GetEffectiveCardCost(_state, card);
                int canBuy = Math.Min(cap - _autoQueue.Count, (int)Math.Floor(_state.cash / cost));
                if (canBuy > 0)
                {
                    _state.cash -= cost * canBuy;
                    for (int i = 0; i < canBuy; i++) _autoQueue.Enqueue(card.id);
                    pulled = canBuy;
                }
            }

            if (pulled > 0)
            {
                RebuildLooseDeskVisuals();
                _audio?.PlaySfx("sfx_magnet", 0.85f);
                _dialogue?.SpawnFloatingText(_magnetBtn.transform.position + new Vector3(0, 70, 0), $"VACUUMED +{pulled}!", UIStyleHelper.NeonCyan, 20f);
                RefreshAllUI();
            }
        }

        private void OnBobbleClicked()
        {
            _bobbleWobbleTimer = 1.4f;
            _coyoteHypeTimer = 15f;
            _audio?.PlaySfx("sfx_blip_coyote", 0.9f);
            _dialogue?.SpawnFloatingText(_bobbleSpriteRt.position + new Vector3(0, 90, 0), "+15% COYOTE HYPE!", UIStyleHelper.NeonGold, 18f);
            _dialogue?.SpawnFlyingSprite(_bobbleSpriteRt.position + new Vector3(0, 60, 0), "sym_wild_star", 64f);
            var quotes = _engine.Config.funnyBarks.coyote_quotes;
            _dialogue?.ShowBark("coyote", $"COYOTE: \"{quotes[UnityEngine.Random.Range(0, quotes.Count)]}\"", 4f);
        }

        private void OnTipJarClicked()
        {
            _tipJarBounceTimer = 1f;
            double payout = _engine.GetTipJarPayout(_state);
            _state.cash += payout;
            _state.runEarned += payout;
            _state.lifetimeEarned += payout;
            _state.totalTipJarClicks++;
            _audio?.PlaySfx("sfx_coin_clink", 0.9f, 0.14f);
            _dialogue?.SpawnFloatingText(_tipJarRt.position + new Vector3(0, 80, 0), $"+{MoneyFmt.Format(payout)}", UIStyleHelper.NeonGold, 22f);
            _dialogue?.SpawnFlyingSprite(_tipJarRt.position + new Vector3(0, 50, 0), "coin_copper", 64f);
            RefreshAllUI();
        }

        private void TryBuyBobble()
        {
            if (_state.bobbleLevel >= _engine.Config.bobbleCosts.Count) return;
            double cost = _engine.Config.bobbleCosts[_state.bobbleLevel];
            if (_state.cash < cost) return;
            _state.cash -= cost;
            _state.bobbleLevel++;
            _bobbleWobbleTimer = 1.5f;
            _audio?.PlaySfx("sfx_upgrade", 0.95f);
            _dialogue?.ShowBark("coyote", $"COYOTE LVL {_state.bobbleLevel}! PAYOUTS NOW {_engine.GetGlobalPayoutMultiplier(_state):0.00}X!", 3.5f);
            RefreshAllUI();
        }

        private void TryBuyCoinSize()
        {
            if (_state.coinSizeLevel >= _engine.Config.coinSizeCosts.Count) return;
            double cost = _engine.Config.coinSizeCosts[_state.coinSizeLevel];
            if (_state.cash < cost) return;
            _state.cash -= cost;
            _state.coinSizeLevel++;
            _audio?.PlaySfx("sfx_upgrade", 0.9f);
            RefreshAllUI();
        }

        private void TryBuyCoinTier()
        {
            if (_state.coinTier + 1 >= _engine.Config.coinTiers.Count) return;
            var next = _engine.Config.coinTiers[_state.coinTier + 1];
            if (_state.cash < next.cost) return;
            _state.cash -= next.cost;
            _state.coinTier++;
            _audio?.PlaySfx("sfx_big_prize", 0.9f);
            _dialogue?.ShowBark("sal", $"SAL: \"WHOA! {next.name.ToUpper()}! {next.desc}\"", 4f);
            RefreshAllUI();
        }

        private void TryBuyScissors()
        {
            if (_state.scissorsLevel >= _engine.Config.tools.scissorsCosts.Count) return;
            double cost = _engine.Config.tools.scissorsCosts[_state.scissorsLevel];
            if (_state.cash < cost) return;
            _state.cash -= cost;
            _state.scissorsLevel++;
            _scissorsSnipTimer = 1f;
            _audio?.PlaySfx("sfx_scissors", 1f);
            RefreshAllUI();
        }

        private void TryBuyAutoUnlock()
        {
            if (_state.autoScratcherUnlocked) return;
            double cost = _engine.Config.tools.autoScratcherUnlockCost;
            if (_state.cash < cost) return;
            _state.cash -= cost;
            _state.autoScratcherUnlocked = true;
            _audio?.PlaySfx("sfx_big_prize", 0.9f);
            _dialogue?.ShowBark("sal", "SAL: \"AUTO-SCRATCHER ONLINE! CLICK IT TO FEED TICKETS!\"", 4.5f);
            RefreshAllUI();
        }

        private void TryBuyAutoSpeed()
        {
            if (!_state.autoScratcherUnlocked || _state.autoSpeedLevel >= _engine.Config.tools.autoSpeedCosts.Count) return;
            double cost = _engine.Config.tools.autoSpeedCosts[_state.autoSpeedLevel];
            if (_state.cash < cost) return;
            _state.cash -= cost;
            _state.autoSpeedLevel++;
            _audio?.PlaySfx("sfx_upgrade", 0.9f);
            RefreshAllUI();
        }

        private void TryBuyAutoCap()
        {
            if (!_state.autoScratcherUnlocked || _state.autoCapacityLevel >= _engine.Config.tools.autoCapacityCosts.Count) return;
            double cost = _engine.Config.tools.autoCapacityCosts[_state.autoCapacityLevel];
            if (_state.cash < cost) return;
            _state.cash -= cost;
            _state.autoCapacityLevel++;
            _audio?.PlaySfx("sfx_upgrade", 0.9f);
            RefreshAllUI();
        }

        private void TryBuyMagnetUnlock()
        {
            if (_state.magnetUnlocked || !_state.autoScratcherUnlocked) return;
            double cost = _engine.Config.tools.magnetUnlockCost;
            if (_state.cash < cost) return;
            _state.cash -= cost;
            _state.magnetUnlocked = true;
            _audio?.PlaySfx("sfx_magnet", 1f);
            RefreshAllUI();
        }

        private void TryBuyMagnetUpgrade()
        {
            if (!_state.magnetUnlocked || _state.magnetLevel >= _engine.Config.tools.magnetUpgradeCosts.Count) return;
            double cost = _engine.Config.tools.magnetUpgradeCosts[_state.magnetLevel];
            if (_state.cash < cost) return;
            _state.cash -= cost;
            _state.magnetLevel++;
            _audio?.PlaySfx("sfx_upgrade", 0.9f);
            RefreshAllUI();
        }

        private void TryBuyStickerPack()
        {
            if (_state.ownedStickers.Count >= _engine.Config.stickers.Count) return;
            double cost = _engine.GetStickerPackCost(_state);
            if (_state.cash < cost) return;
            _state.cash -= cost;

            var missing = new List<StickerDef>();
            foreach (var s in _engine.Config.stickers)
                if (!_state.HasSticker(s.id)) missing.Add(s);
            if (missing.Count == 0) return;

            var pulled = missing[UnityEngine.Random.Range(0, missing.Count)];
            _state.ownedStickers.Add(pulled.id);
            _audio?.PlaySfx("sfx_big_prize", 0.95f);
            _dialogue?.ShowPrizeBanner("HOLO STICKER!", $"{pulled.name} +{pulled.bonusValue * 100:0}% {pulled.bonusType.ToUpper()}", UIStyleHelper.NeonCyan, 2.0f);
            RefreshAllUI();
        }

        // ================================================================== REFRESH

        static string RuleText(CardDef card, GameStateData state, ScratchEngine engine) => card.mechanic switch
        {
            "Match2" => "Match 2 to WIN.",
            "Match3" => "Match 3 to WIN.",
            "Match3Wild" => "Match 3. Wilds pay 2x!",
            "AddSubtract" => "Every icon adds up!",
            "PickADoor" => "Crack 1 of 3 safes.",
            "BingoLine" => "Any 3-in-a-row wins.",
            "GrandFinale" => $"Seal {Math.Min(state.crownWins, engine.Config.crownWinsRequired)}/{engine.Config.crownWinsRequired} crowns.",
            _ => "Scratch to win."
        };

        public void RefreshPaytable(CardDef card)
        {
            if (card == null || _paytableHeader == null || _paytableRowsParent == null) return;
            var prog = _state.GetCardProgress(card.id);
            _paytableHeader.text = card.name;
            _paytableRule.text = RuleText(card, _state, _engine);

            double xpNeed = card.xpPerLevel * (1.0 + prog.level * 0.45);
            string xpStr = prog.level >= card.maxLevel ? "MAX" : $"{prog.xp:0}/{xpNeed:0} xp";
            _paytableFooter.text = $"Diff {_engine.GetEffectiveDifficulty(_state, card):0}  ·  Lvl {prog.level}  ·  {xpStr}";

            // rows only rebuild when the card or its level changes (odds depend on level)
            if (_paytableCardId == card.id && _paytableLevel == prog.level && _paytableRowObjs.Count > 0) return;
            _paytableCardId = card.id;
            _paytableLevel = prog.level;

            foreach (var o in _paytableRowObjs)
                if (o != null) Destroy(o);
            _paytableRowObjs.Clear();

            var odds = _engine.GetLiveOddsTable(_state, card);
            float rowH = Mathf.Clamp(80f / Mathf.Max(1, odds.Count), 12f, 18f);
            foreach (var entry in odds)
            {
                var row = UIStyleHelper.CreateRect("PtRow", _paytableRowsParent);
                row.gameObject.AddComponent<LayoutElement>().preferredHeight = rowH * PX;

                var ic = UIStyleHelper.CreateImage("SymIc", row, "", true);
                ic.sprite = UIStyleHelper.LoadSymbolSprite(entry.symbol.id);
                ic.raycastTarget = false;
                UIStyleHelper.PlaceIn(ic.rectTransform, 1, (rowH - 16) * 0.5f, 16, 16);

                Color payCol = entry.symbol.isJackpot ? Pal.Gold1 : (entry.effectivePayout < 0 ? Pal.Red1 : Pal.Ink);
                UIStyleHelper.Label(row, $"{entry.probabilityPercent:0.#}%", 18, 0, 26, rowH, 30, Pal.Ink3, TextAlignmentOptions.MidlineLeft);
                var pay = UIStyleHelper.Label(row, MoneyFmt.Format(entry.effectivePayout, card.mechanic == "AddSubtract"), 40, 0, 40, rowH, 30, payCol, TextAlignmentOptions.MidlineRight);
                UIStyleHelper.AutoSize(pay, 20, 30);
                _paytableRowObjs.Add(row.gameObject);
            }
        }

        static string Lvl(int l) => $"Lvl. {l}";

        public void RefreshAllUI()
        {
            if (_root == null) return;

            _cashText.text = MoneyFmt.Format(System.Math.Max(0, _state.cash - _cashInFlight));
            int pendingStamps = _engine.GetPendingPrestigeStamps(_state);
            _stampsText.text = pendingStamps > 0 ? $"{_state.luckyStamps}  (+{pendingStamps} ready!)" : $"{_state.luckyStamps} stamps";
            _almanacBtnLabel.text = pendingStamps > 0 ? $"Rebirth +{pendingStamps} [B]" : "Almanac [B]";
            UIStyleHelper.SetBtnStyle(_almanacBtn, pendingStamps > 0 ? "gold" : "purp");

            _tipJarSubLabel.text = $"TIP +{MoneyFmt.Format(_engine.GetTipJarPayout(_state))}";

            // Lucky Coyote evolves: plastic -> painted -> gold
            _bobbleSpriteImg.sprite = UIStyleHelper.LoadArt(BobbleKey(false));
            {
                // size the box to the tier's native art (24x34 / 26x36 / 28x40) so pixels stay 1:1, feet on the same line
                var n = UIStyleHelper.NativeSize(BobbleKey(false)) / PX;
                float w = n.x > 0 ? n.x : 28f, h = n.y > 0 ? n.y : 40f;
                UIStyleHelper.Place(_bobbleSpriteRt, 14 + Mathf.Floor((28f - w) / 2f), 150 + (40f - h), w, h, Anc.BL);
                _bobbleBasePos = _bobbleSpriteRt.anchoredPosition;
            }

            void UpRow(Button b, TextMeshProUGUI name, TextMeshProUGUI cost, string label, double? price, string maxLabel)
            {
                if (price.HasValue)
                {
                    name.text = label;
                    cost.text = MoneyFmt.Format(price.Value);
                    bool ok = _state.cash >= price.Value;
                    cost.color = ok ? Pal.Lime0 : Pal.Red1;
                    b.interactable = ok;
                }
                else { name.text = maxLabel; cost.text = "MAX"; cost.color = Pal.Gold1; b.interactable = false; }
            }

            UpRow(_bobbleUpgradeBtn, _bobbleUpgradeLabel, _bobbleUpgradeCost, $"Coyote {Lvl(_state.bobbleLevel)}",
                _state.bobbleLevel < _engine.Config.bobbleCosts.Count ? _engine.Config.bobbleCosts[_state.bobbleLevel] : (double?)null, "Coyote MAX");
            UpRow(_coinSizeBtn, _coinSizeLabel, _coinSizeCost, "Coin Size",
                _state.coinSizeLevel < _engine.Config.coinSizeCosts.Count ? _engine.Config.coinSizeCosts[_state.coinSizeLevel] : (double?)null, "Coin Size MAX");
            if (_state.coinTier + 1 < _engine.Config.coinTiers.Count)
            {
                var next = _engine.Config.coinTiers[_state.coinTier + 1];
                UpRow(_coinTierBtn, _coinTierLabel, _coinTierCost, next.name, next.cost, "");
                _coinTierIcon.sprite = UIStyleHelper.LoadArt(next.spriteKey);
            }
            else UpRow(_coinTierBtn, _coinTierLabel, _coinTierCost, "", null, "Laser Coin!");
            // the paper key keeps its look even when you can't afford it (the red price says so)
            foreach (var b in new[] { _bobbleUpgradeBtn, _coinSizeBtn, _coinTierBtn })
            {
                var ss = b.spriteState; ss.disabledSprite = UIStyleHelper.LoadArt("ui_btn_paper_p"); b.spriteState = ss;
            }

            var curCoin = _engine.Config.coinTiers[Mathf.Clamp(_state.coinTier, 0, _engine.Config.coinTiers.Count - 1)];
            _coinCursorImg.sprite = UIStyleHelper.LoadArt(curCoin.spriteKey);

            var selCard = _engine.GetCardDef(_state.selectedCardId);
            double selCost = _engine.GetEffectiveCardCost(_state, selCard);
            if (_looseTickets.Count > 0)
            {
                _quickBuyAgainLabel.text = $"Next ticket ({_looseTickets.Count}) [R]";
                _quickBuyAgainBtn.interactable = true;
            }
            else
            {
                _quickBuyAgainLabel.text = $"Buy {selCard.name} {MoneyFmt.Format(selCost)} [R]";
                _quickBuyAgainBtn.interactable = _state.cash >= selCost;
            }

            _autoScratcherObj.SetActive(_state.autoScratcherUnlocked);
            _autoQueueText.text = $"{_autoQueue.Count}/{_engine.GetAutoScratcherCapacity(_state)}";
            _magnetRt.gameObject.SetActive(_state.magnetUnlocked);

            int batch = _engine.GetStripBatchSize(_state);
            foreach (var row in _ticketRows)
            {
                var prog = _state.GetCardProgress(row.card.id);
                bool bright = UIStyleHelper.IsBrightStyle(row.style);
                if (!prog.unlocked)
                {
                    row.bgImg.sprite = UIStyleHelper.LoadArt("ui_row_ink");
                    row.nameTxt.text = $"Act {row.card.act} ticket";
                    row.nameTxt.color = Pal.Grey5;
                    UIStyleHelper.SetTextFx(row.nameTxt, UIStyleHelper.TxtFx.Plain);
                    row.subTxt.text = $"Needs {MoneyFmt.Format(row.card.unlockCash)}";
                    row.subTxt.color = Pal.Grey4;
                    UIStyleHelper.SetTextFx(row.subTxt, UIStyleHelper.TxtFx.Plain);
                    row.costTxt.text = "";
                    row.thumbImg.enabled = false;
                    row.lockImg.enabled = true;
                    row.xpBar.SetActive(false);
                    row.buyBtn.interactable = false;
                    row.stripBtn.gameObject.SetActive(false);
                    continue;
                }

                var fx = bright ? UIStyleHelper.TxtFx.Plain : UIStyleHelper.TxtFx.Shadow;
                bool selected = _state.selectedCardId == row.card.id;
                row.bgImg.sprite = UIStyleHelper.LoadArt("ui_row_" + row.style);
                row.bgImg.color = selected ? Color.white : new Color(0.86f, 0.86f, 0.9f, 1f);
                row.nameTxt.text = row.card.name;
                row.nameTxt.color = bright ? Pal.Ink : Pal.White;
                UIStyleHelper.SetTextFx(row.nameTxt, fx);
                row.subTxt.text = Lvl(prog.level);
                row.subTxt.color = bright ? Pal.Ink1 : Pal.White;
                UIStyleHelper.SetTextFx(row.subTxt, fx);
                row.thumbImg.enabled = true;
                row.lockImg.enabled = false;
                row.xpBar.SetActive(true);
                double xpNeed = row.card.xpPerLevel * (1.0 + prog.level * 0.45);
                float xpT = prog.level >= row.card.maxLevel ? 1f : Mathf.Clamp01((float)(prog.xp / Math.Max(1.0, xpNeed)));
                row.xpFill.rectTransform.anchorMax = new Vector2(xpT, 1f);
                row.xpFill.sprite = UIStyleHelper.LoadArt(prog.level >= row.card.maxLevel ? "ui_bar_gold" : "ui_bar_lime");

                double effCost = _engine.GetEffectiveCardCost(_state, row.card);
                row.costTxt.text = MoneyFmt.Format(effCost);
                row.costTxt.color = _state.cash >= effCost ? Pal.Lime2 : Pal.Red2;
                row.buyBtn.interactable = _state.cash >= effCost;

                row.stripBtn.gameObject.SetActive(batch > 1);
                if (batch > 1)
                {
                    row.stripTxt.text = $"x{batch}";
                    row.stripBtn.interactable = _state.cash >= effCost * batch;
                }
            }

            foreach (var tr in _toolRows) UpdateToolRow(tr);

            foreach (var slot in _stickerSlots)
            {
                bool owned = _state.HasSticker(slot.sticker.id);
                slot.bg.sprite = UIStyleHelper.LoadArt(owned ? "ui_row_paper" : "ui_row_ink");
                slot.icon.color = owned ? Color.white : new Color(1f, 1f, 1f, 0.35f);
                slot.label.color = owned ? Pal.Ink : Pal.Grey5;
                slot.label.text = owned
                    ? $"{slot.sticker.name}\n<color=#2f6b26>+{slot.sticker.bonusValue * 100:0}% {slot.sticker.bonusType}</color>"
                    : "???\nBuy packs in Tools";
            }

            if (ActiveCardWidget.ActiveRoll != null)
                RefreshPaytable(ActiveCardWidget.ActiveRoll.card);
        }

        private void UpdateToolRow(ToolRowRefs tr)
        {
            var t = _engine.Config.tools;
            void Set(string title, string sub, double? cost, bool can, string costOverride = null)
            {
                tr.titleTxt.text = string.IsNullOrEmpty(sub) ? title : $"{title}\n<color=#8a7152>{sub}</color>";
                if (costOverride != null) { tr.costTxt.text = costOverride; tr.costTxt.color = Pal.Paper3; tr.btn.interactable = false; return; }
                tr.costTxt.text = MoneyFmt.Format(cost ?? 0);
                tr.btn.interactable = can && _state.cash >= (cost ?? 0);
                tr.costTxt.color = tr.btn.interactable ? Pal.Lime0 : Pal.Red1;
            }
            switch (tr.key)
            {
                case "scissors":
                    if (_state.scissorsLevel < t.scissorsCosts.Count)
                        Set($"Scissors {Lvl(_state.scissorsLevel)}", $"Cut strips of {t.scissorsBatchSizes[_state.scissorsLevel + 1]}", t.scissorsCosts[_state.scissorsLevel], true);
                    else Set("Scissors MAX", "Strips of 12", null, false, "MAX");
                    break;
                case "auto_unlock":
                    if (!_state.autoScratcherUnlocked) Set("Auto-Scratcher", "Scratches for you", t.autoScratcherUnlockCost, true);
                    else Set("Auto-Scratcher", "Humming along", null, false, "OWNED");
                    break;
                case "auto_speed":
                    if (!_state.autoScratcherUnlocked) Set("Scratch Speed", "Needs Auto-Scratcher", null, false, "---");
                    else if (_state.autoSpeedLevel < t.autoSpeedCosts.Count)
                        Set($"Speed {Lvl(_state.autoSpeedLevel)}", $"{_engine.GetAutoScratcherCardsPerSecond(_state):0.00} cards/sec", t.autoSpeedCosts[_state.autoSpeedLevel], true);
                    else Set("Speed MAX", "Unholy fast", null, false, "MAX");
                    break;
                case "auto_cap":
                    if (!_state.autoScratcherUnlocked) Set("Hopper Size", "Needs Auto-Scratcher", null, false, "---");
                    else if (_state.autoCapacityLevel < t.autoCapacityCosts.Count)
                        Set($"Hopper {Lvl(_state.autoCapacityLevel)}", $"Holds {_engine.GetAutoScratcherCapacity(_state)} tickets", t.autoCapacityCosts[_state.autoCapacityLevel], true);
                    else Set("Hopper MAX", "Bottomless", null, false, "MAX");
                    break;
                case "magnet_unlock":
                    if (_state.magnetUnlocked) Set("Ticket Magnet", "Sucks up loose tickets", null, false, "OWNED");
                    else Set("Ticket Magnet", "Feeds the hopper", t.magnetUnlockCost, _state.autoScratcherUnlocked);
                    break;
                case "magnet_lvl":
                    if (!_state.magnetUnlocked) Set("Magnet Power", "Needs Magnet", null, false, "---");
                    else if (_state.magnetLevel < t.magnetUpgradeCosts.Count)
                        Set($"Auto-Magnet {Lvl(_state.magnetLevel)}", "Pulses by itself", t.magnetUpgradeCosts[_state.magnetLevel], true);
                    else Set("Magnet MAX", "Pure attraction", null, false, "MAX");
                    break;
                case "sticker_pack":
                    if (_state.ownedStickers.Count < _engine.Config.stickers.Count)
                        Set("Holo Sticker Pack", $"{_state.ownedStickers.Count}/{_engine.Config.stickers.Count} collected", _engine.GetStickerPackCost(_state), true);
                    else Set("All Stickers!", "Album complete", null, false, "12/12");
                    break;
            }
        }

        string BobbleKey(bool alt)
        {
            int stage = _state.bobbleLevel >= 8 ? 3 : (_state.bobbleLevel >= 4 ? 2 : 1);
            return alt ? $"bobble_{stage}_b" : $"bobble_{stage}";
        }

        // ================================================================== UPDATE

        /// <summary>Throw <paramref name="count"/> coins from a source rect into the cash crate; the crate's cash
        /// display holds the amount back and counts it up coin by coin as they land.</summary>
        private void SpawnCoinFountain(RectTransform from, double amount, int count)
        {
            if (_crateRt == null || from == null || count <= 0) return;
            count = Mathf.Max(1, Mathf.RoundToInt(count * Mathf.Clamp(_settings != null ? _settings.ParticleMultiplier : 1f, 0.5f, 1.5f)));
            _cashInFlight += amount;
            Vector2 src = _root.InverseTransformPoint(from.position);
            Vector2 dst = _root.InverseTransformPoint(_cashIcoRt != null ? _cashIcoRt.position : _crateRt.position);
            double each = amount / count;
            for (int i = 0; i < count; i++)
            {
                bool big = i % 4 == 0;
                string key = big ? "ico_coin" : "fx_coin_bit";
                var img = UIStyleHelper.CreateImage("WinCoin", _root, key, false);
                img.raycastTarget = false;
                img.rectTransform.sizeDelta = UIStyleHelper.NativeSize(key);
                img.gameObject.SetActive(false);
                Vector2 p0 = src + new Vector2(UnityEngine.Random.Range(-30f, 30f), UnityEngine.Random.Range(-40f, 40f)) * PX;
                // arc up and out, then swoop down into the crate
                Vector2 p1 = new Vector2(Mathf.Lerp(p0.x, dst.x, 0.35f) + UnityEngine.Random.Range(-30f, 30f) * PX,
                                         Mathf.Max(p0.y, dst.y) + UnityEngine.Random.Range(40f, 90f) * PX);
                _coins.Add(new CoinFx
                {
                    rt = img.rectTransform, img = img, p0 = p0, p1 = p1, p2 = dst,
                    delay = i * (count > 12 ? 0.035f : 0.06f), dur = UnityEngine.Random.Range(0.5f, 0.7f), value = each
                });
            }
            if (_coinCursorRt != null) _coinCursorRt.SetAsLastSibling();
        }

        private void UpdateCoinFountain(float dt)
        {
            if (_clinkCooldown > 0f) _clinkCooldown -= dt;
            if (_crateBumpTimer > 0f)
            {
                _crateBumpTimer -= dt;
                _crateRt.anchoredPosition = _crateBase + (_crateBumpTimer > 0f ? new Vector2(0, -PX) : Vector2.zero);
            }
            if (_coins.Count == 0) { _clinkStep = 0; return; }
            bool cashChanged = false;
            for (int i = _coins.Count - 1; i >= 0; i--)
            {
                var c = _coins[i];
                if (c.delay > 0f) { c.delay -= dt; if (c.delay > 0f) continue; c.rt.gameObject.SetActive(true); }
                c.t += dt / c.dur;
                float t = Mathf.Clamp01(c.t);
                float e = t * t * (3f - 2f * t) * 0.35f + t * t * 0.65f;   // slow launch, fast dive
                Vector2 a = Vector2.Lerp(c.p0, c.p1, e), b = Vector2.Lerp(c.p1, c.p2, e);
                Vector2 p = Vector2.Lerp(a, b, e);
                c.rt.anchoredPosition = new Vector2(Mathf.Round(p.x / PX) * PX, Mathf.Round(p.y / PX) * PX);
                // spin: flip the sprite every few frames (whole-pixel mirror, never a smeared rotation)
                c.flip += dt;
                if (c.flip > 0.07f) { c.flip = 0f; c.rt.localScale = new Vector3(-c.rt.localScale.x, 1f, 1f); }
                if (t >= 1f)
                {
                    _cashInFlight = System.Math.Max(0, _cashInFlight - c.value);
                    cashChanged = true;
                    Destroy(c.rt.gameObject);
                    _coins.RemoveAt(i);
                    _crateBumpTimer = 0.05f;
                    if (_clinkCooldown <= 0f)
                    {
                        _clinkCooldown = 0.03f;
                        // rising pitch run, like a coin counter
                        _audio?.PlaySfxPitched("sfx_coin_clink", 0.32f, 1f + Mathf.Min(_clinkStep, 14) * 0.035f);
                        _clinkStep++;
                    }
                }
            }
            if (_coins.Count == 0) _cashInFlight = 0;
            if (cashChanged && _cashText != null)
                _cashText.text = MoneyFmt.Format(System.Math.Max(0, _state.cash - _cashInFlight));
        }

        private void Update()
        {
            if (RootObject == null || !RootObject.activeSelf) return;
            if (_dialogue != null && (_dialogue.IsDialogueOpen || _dialogue.IsTitleOpen)) return;

            float dt = Time.unscaledDeltaTime;
            _frameClock += dt;
            UpdateCoinFountain(dt);

            // Bobblehead: head-tilt frame swap (fast while wobbling, lazy idle nod otherwise) + hype timer
            if (_bobbleSpriteRt != null)
            {
                if (_bobbleWobbleTimer > 0f) _bobbleWobbleTimer = Mathf.Max(0f, _bobbleWobbleTimer - dt);
                float rate = _bobbleWobbleTimer > 0f ? 9f : 0.7f;
                bool alt = Mathf.FloorToInt(_frameClock * rate) % 2 == 1 && (_bobbleWobbleTimer > 0f || (_frameClock % 6f) < 1.4f);
                var spr = UIStyleHelper.LoadArt(BobbleKey(alt)) ?? UIStyleHelper.LoadArt(BobbleKey(false));
                if (_bobbleSpriteImg.sprite != spr) _bobbleSpriteImg.sprite = spr;
                _bobbleSpriteRt.anchoredPosition = _bobbleBasePos + (_bobbleWobbleTimer > 0f && alt ? new Vector2(0, PX) : Vector2.zero);

                if (_coyoteHypeTimer > 0f)
                {
                    _coyoteHypeTimer = Mathf.Max(0f, _coyoteHypeTimer - dt);
                    _coyoteHypeText.text = $"HYPE {_coyoteHypeTimer:0}s";
                    _coyoteHypeText.color = Pal.Pink2;
                }
                else
                {
                    _coyoteHypeText.text = "PET ME";
                    _coyoteHypeText.color = Pal.Gold2;
                }
            }

            // Tip jar: two-pixel hop
            if (_tipJarRt != null)
            {
                if (_tipJarBounceTimer > 0f) _tipJarBounceTimer = Mathf.Max(0f, _tipJarBounceTimer - dt * 4f);
                float hop = Mathf.Round(Mathf.Sin(_tipJarBounceTimer * Mathf.PI) * 3f);
                _tipJarRt.anchoredPosition = _tipBasePos + new Vector2(0, hop * PX);
            }

            // Scissors: snip-snip (open/closed frames)
            if (_scissorsRt != null)
            {
                if (_scissorsSnipTimer > 0f) _scissorsSnipTimer = Mathf.Max(0f, _scissorsSnipTimer - dt * 2.5f);
                bool open = _scissorsSnipTimer > 0f && Mathf.FloorToInt(_scissorsSnipTimer * 10f) % 2 == 0;
                var spr = UIStyleHelper.LoadArt(open ? "prop_scissors_open" : "prop_scissors");
                if (spr != null && _scissorsImg.sprite != spr) { _scissorsImg.sprite = spr; _scissorsShadow.sprite = spr; }
            }

            // Coin cursor (gamepad, or while scratching)
            if (_coinCursorRt != null && _input != null)
            {
                bool showCoin = _input.ActiveMode == InputDeviceMode.XboxGamepad || _input.IsScratchHeld;
                _coinCursorRt.gameObject.SetActive(showCoin);
                if (showCoin)
                {
                    _coinCursorRt.position = _input.PointerScreenPos;
                    // coin chatters 1 art px against the stroke while it bites into foil
                    if (ActiveCardWidget != null && ActiveCardWidget.BiteTimer > 0f)
                    {
                        _chatterFrame++;
                        Vector2 d = -ActiveCardWidget.LastStrokeDir;
                        // stage dir is y-down; UI is y-up. Every other frame: back off 1 px against the stroke.
                        Vector2 j = (_chatterFrame & 1) == 0 ? new Vector2(Mathf.Round(d.x), -Mathf.Round(d.y)) : Vector2.zero;
                        _coinCursorRt.anchoredPosition = new Vector2(Mathf.Round(_coinCursorRt.anchoredPosition.x / PX) * PX, Mathf.Round(_coinCursorRt.anchoredPosition.y / PX) * PX) + j * PX;
                    }
                    float k = _state.coinSizeLevel >= 6 ? 2f : (_state.coinSizeLevel >= 3 ? 1.5f : 1f);
                    _coinCursorRt.localScale = new Vector3(k, k, 1f);
                    _coinCursorRt.localRotation = Quaternion.identity;
                }
            }

            if (_input != null)
            {
                if (_input.QuickBuyPressed) BuySelectedOrPopLoose();
                if (_input.MagnetPressed) TriggerMagnetVacuum();
                if (_input.QuickBuySlotNumber >= 1 && _input.QuickBuySlotNumber <= _engine.Config.cards.Count)
                {
                    var c = _engine.Config.cards[_input.QuickBuySlotNumber - 1];
                    if (_state.GetCardProgress(c.id).unlocked) BuyTickets(c.id, 1);
                }
            }

            if (_state.magnetUnlocked && _state.autoScratcherUnlocked && (_state.magnetLevel > 0 || _state.GetAlmanacLevel("auto_magnet") > 0))
            {
                float interval = _state.GetAlmanacLevel("auto_magnet") >= 2 ? 5.5f : Mathf.Max(4.5f, 12f - _state.magnetLevel * 1.1f);
                _autoMagnetTimer += dt;
                if (_autoMagnetTimer >= interval)
                {
                    _autoMagnetTimer = 0f;
                    if (_looseTickets.Count > 0) TriggerMagnetVacuum();
                }
            }

            if (_state.autoScratcherUnlocked && _autoQueue.Count > 0)
            {
                double rate = _engine.GetAutoScratcherCardsPerSecond(_state);
                _autoProgress += (float)(rate * dt);
                _autoProgressFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(_autoProgress), 1f);
                bool f = Mathf.FloorToInt(_frameClock * 12f) % 2 == 0;
                var spr = UIStyleHelper.LoadArt(f ? "prop_auto_scratcher_1" : "prop_auto_scratcher");
                if (spr != null && _autoScratcherImg.sprite != spr) _autoScratcherImg.sprite = spr;
                _autoScratcherRt.anchoredPosition = _autoBasePos + new Vector2(f ? PX : 0, 0);

                if (_autoProgress >= 1f)
                {
                    _autoProgress -= 1f;
                    string cid = _autoQueue.Dequeue();
                    var card = _engine.GetCardDef(cid);
                    var roll = _engine.RollCard(_state, card);
                    bool storyEvent = _engine.ApplyCardResult(_state, roll, out _, out bool wonNow);
                    if (roll.totalPayout > 0)
                    {
                        SpawnCoinFountain(_autoScratcherRt, roll.totalPayout, 3);
                        _dialogue?.SpawnFloatingText(_autoScratcherRt.position + new Vector3(0, 90, 0),
                            $"+{MoneyFmt.Format(roll.totalPayout)}", Pal.Lime2, 30f);
                    }
                    RefreshAllUI();
                    if (storyEvent || wonNow) _onActOrVictoryEvent?.Invoke();
                }
            }
            else if (_autoProgressFill != null)
            {
                _autoProgress = 0f;
                _autoProgressFill.rectTransform.anchorMax = new Vector2(0f, 1f);
                if (_autoScratcherRt != null) _autoScratcherRt.anchoredPosition = _autoBasePos;
                if (_autoScratcherImg != null && _autoScratcherImg.sprite != UIStyleHelper.LoadArt("prop_auto_scratcher"))
                    _autoScratcherImg.sprite = UIStyleHelper.LoadArt("prop_auto_scratcher");
            }
        }
    }
}
