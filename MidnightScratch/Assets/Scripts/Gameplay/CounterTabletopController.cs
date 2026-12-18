using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MidnightScratch
{
    /// <summary>
    /// Hand-crafted retro-sticker tabletop counter (inspired directly by the reference video's art direction!):
    ///   - Zero flat dark boxes around desk props: Scissors, Bobble-Coyote, Tip Jar, Auto-Scratcher,
    ///     Magnet, and scattered loose mini scratch cards sit DIRECTLY on the emerald Route 66 felt desk
    ///     with thick white die-cut sticker outlines and cast shadows!
    ///   - Hand-illustrated Wooden Clipboard (Upgrades), Wooden Cash Register, Torn Masking-Taped Receipt
    ///     Paytable (with REAL cartoon symbol icons!), and Crimson Acrylic Lottery Dispenser with perforated ticket strips!
    /// </summary>
    public class CounterTabletopController : MonoBehaviour
    {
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

        // Left: Wooden Clipboard Upgrades + Desk Mascot & Tip Jar + Wooden Register
        private Button _bobbleUpgradeBtn, _coinSizeBtn, _coinTierBtn;
        private TextMeshProUGUI _bobbleUpgradeLabel, _coinSizeLabel, _coinTierLabel;
        private Image _bobbleSpriteImg;
        private RectTransform _bobbleSpriteRt;
        private TextMeshProUGUI _coyoteHypeText;
        private RectTransform _tipJarRt;
        private TextMeshProUGUI _tipJarSubLabel;
        private TextMeshProUGUI _cashText;
        private TextMeshProUGUI _stampsText;
        private Button _almanacBtn;
        private TextMeshProUGUI _almanacBtnLabel;

        // Desk Scissors Prop
        private RectTransform _scissorsRt;
        private float _scissorsSnipTimer;

        // Center: Active Card, Torn Receipt Paytable (with Cartoon Icons!), Physical Loose Mini-Cards, Auto-Scratcher, Magnet
        private TextMeshProUGUI _paytableHeader;
        private TextMeshProUGUI _paytableFooter;
        private RectTransform _paytableRowsParent;
        private readonly List<GameObject> _paytableRowObjs = new List<GameObject>();

        private Button _quickBuyAgainBtn;
        private TextMeshProUGUI _quickBuyAgainLabel;

        private RectTransform _looseCardsLayer;
        private readonly List<GameObject> _looseCardVisuals = new List<GameObject>();

        private GameObject _autoScratcherObj;
        private RectTransform _autoScratcherRt;
        private TextMeshProUGUI _autoQueueText;
        private Image _autoProgressFill;
        private Button _magnetBtn;
        private RectTransform _magnetRt;

        // Dynamic Sticker-Outlined Blender Coin Cursor
        private RectTransform _coinCursorRt;
        private Image _coinCursorImg;

        // Right Crimson Acrylic Dispenser Tabs
        private GameObject _ticketsListObj, _toolsListObj, _stickersListObj;
        private Image _tabTicketsImg, _tabToolsImg, _tabStickersImg;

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

        private class TicketRowRefs
        {
            public CardDef card;
            public Button buyBtn;
            public Button stripBtn;
            public Image bgImg;
            public Image thumbImg;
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

            // Open Emerald Route 66 Felt Desk (full-bleed edge to edge!)
            var bgImg = UIStyleHelper.CreateImage("FeltBg", _root, "bg_counter_felt", false, Color.white);
            UIStyleHelper.Stretch(bgImg.rectTransform);

            // Physical scattered loose mini tickets layer (sits directly on the emerald felt!)
            _looseCardsLayer = UIStyleHelper.CreateRect("LooseMiniCardsLayer", _root);
            UIStyleHelper.Stretch(_looseCardsLayer);

            BuildLeftDeskZone();
            BuildCenterDeskZone();
            BuildRightAcrylicDispenser();
            BuildCoinCursor();

            SwitchTab(0);
            RefreshAllUI();

            if (_state.totalCardsScratched == 0 && _state.cash >= _engine.GetEffectiveCardCost(_state, _engine.GetCardDef("lucky_penny")))
            {
                BuyTickets("lucky_penny", 1, silent: true);
            }
        }

        private void BuildLeftDeskZone()
        {
            // 1. Hand-Illustrated Wooden Clipboard with Red Thumbtack (Top-Left, exactly like ref!)
            var clip = UIStyleHelper.CreateImage("UpgradesClipboard", _root, "ui_clipboard_upgrades", false, Color.white);
            clip.rectTransform.anchorMin = new Vector2(0.012f, 0.56f);
            clip.rectTransform.anchorMax = new Vector2(0.228f, 0.91f);
            clip.rectTransform.offsetMin = Vector2.zero;
            clip.rectTransform.offsetMax = Vector2.zero;
            clip.rectTransform.localRotation = Quaternion.Euler(0, 0, 1.4f);

            var hdr = UIStyleHelper.CreateText("ClipHdr", clip.transform, "UPGRADES", 15, new Color(0.32f, 0.16f, 0.08f));
            hdr.rectTransform.anchorMin = new Vector2(0.12f, 0.69f);
            hdr.rectTransform.anchorMax = new Vector2(0.88f, 0.79f);
            hdr.rectTransform.offsetMin = Vector2.zero;
            hdr.rectTransform.offsetMax = Vector2.zero;

            var listRt = UIStyleHelper.CreateRect("UpgList", clip.transform);
            listRt.anchorMin = new Vector2(0.11f, 0.10f);
            listRt.anchorMax = new Vector2(0.89f, 0.68f);
            listRt.offsetMin = Vector2.zero;
            listRt.offsetMax = Vector2.zero;
            var vlg = listRt.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 8;
            vlg.childControlHeight = true;
            vlg.childControlWidth = true;
            vlg.childForceExpandHeight = true;

            _bobbleUpgradeBtn = CreateClipboardUpgradeRow(listRt, "BobbleBtn", out _bobbleUpgradeLabel, TryBuyBobble);
            _coinSizeBtn = CreateClipboardUpgradeRow(listRt, "CoinSizeBtn", out _coinSizeLabel, TryBuyCoinSize);
            _coinTierBtn = CreateClipboardUpgradeRow(listRt, "CoinTierBtn", out _coinTierLabel, TryBuyCoinTier);

            // 2. Chunky Pink/Chrome Scissors sitting right on the emerald felt next to the clipboard (exact homage to video!)
            var scImg = UIStyleHelper.CreateImage("DeskScissors", _root, "prop_scissors", true, Color.white);
            _scissorsRt = scImg.rectTransform;
            _scissorsRt.anchorMin = new Vector2(0.232f, 0.70f);
            _scissorsRt.anchorMax = new Vector2(0.335f, 0.825f);
            _scissorsRt.offsetMin = Vector2.zero;
            _scissorsRt.offsetMax = Vector2.zero;
            _scissorsRt.localRotation = Quaternion.Euler(0, 0, -14f);
            var scBtn = scImg.gameObject.AddComponent<Button>();
            scBtn.onClick.AddListener(OnScissorsDeskClicked);

            // 3. FREESTANDING Sticker-Outlined Lucky Bobble-Coyote & Tip Jar DIRECTLY on the green felt (NO BOXES!)
            var bobImg = UIStyleHelper.CreateImage("BobbleCoyoteProp", _root, "bobble_stage1_sticker", true, Color.white);
            _bobbleSpriteImg = bobImg;
            _bobbleSpriteRt = bobImg.rectTransform;
            _bobbleSpriteRt.anchorMin = new Vector2(0.015f, 0.28f);
            _bobbleSpriteRt.anchorMax = new Vector2(0.125f, 0.54f);
            _bobbleSpriteRt.offsetMin = Vector2.zero;
            _bobbleSpriteRt.offsetMax = Vector2.zero;
            var bobBtn = bobImg.gameObject.AddComponent<Button>();
            bobBtn.onClick.AddListener(OnBobbleClicked);

            _coyoteHypeText = UIStyleHelper.CreateText("CoyoteHype", _bobbleSpriteRt, "PET COYOTE!", 10, UIStyleHelper.NeonGold, TextAlignmentOptions.Center, FontStyles.Normal, true, true);
            _coyoteHypeText.rectTransform.anchorMin = new Vector2(-0.15f, -0.14f);
            _coyoteHypeText.rectTransform.anchorMax = new Vector2(1.15f, 0.04f);
            _coyoteHypeText.rectTransform.offsetMin = Vector2.zero;
            _coyoteHypeText.rectTransform.offsetMax = Vector2.zero;

            var jarImg = UIStyleHelper.CreateImage("TipJarProp", _root, "prop_tip_jar_sticker", true, Color.white);
            _tipJarRt = jarImg.rectTransform;
            _tipJarRt.anchorMin = new Vector2(0.125f, 0.29f);
            _tipJarRt.anchorMax = new Vector2(0.228f, 0.53f);
            _tipJarRt.offsetMin = Vector2.zero;
            _tipJarRt.offsetMax = Vector2.zero;
            var jarBtn = jarImg.gameObject.AddComponent<Button>();
            jarBtn.onClick.AddListener(OnTipJarClicked);

            _tipJarSubLabel = UIStyleHelper.CreateText("TipLbl", _tipJarRt, "TIP +$4", 11, UIStyleHelper.NeonGreen, TextAlignmentOptions.Center, FontStyles.Normal, true, true);
            _tipJarSubLabel.rectTransform.anchorMin = new Vector2(-0.12f, -0.14f);
            _tipJarSubLabel.rectTransform.anchorMax = new Vector2(1.12f, 0.05f);
            _tipJarSubLabel.rectTransform.offsetMin = Vector2.zero;
            _tipJarSubLabel.rectTransform.offsetMax = Vector2.zero;

            // 4. Hand-Carved Wooden Cash Register (Bottom-Left, exact charm of video's wooden cash blocks!)
            var regImg = UIStyleHelper.CreateImage("WoodenRegister", _root, "ui_wood_register", false, Color.white);
            regImg.rectTransform.anchorMin = new Vector2(0.012f, 0.13f);
            regImg.rectTransform.anchorMax = new Vector2(0.228f, 0.27f);
            regImg.rectTransform.offsetMin = Vector2.zero;
            regImg.rectTransform.offsetMax = Vector2.zero;

            _cashText = UIStyleHelper.CreateText("CashVal", regImg.transform, "$12", 26, UIStyleHelper.NeonGold, TextAlignmentOptions.Center, FontStyles.Normal, true, true);
            _cashText.enableAutoSizing = true;
            _cashText.fontSizeMin = 15;
            _cashText.fontSizeMax = 28;
            _cashText.rectTransform.anchorMin = new Vector2(0.12f, 0.36f);
            _cashText.rectTransform.anchorMax = new Vector2(0.84f, 0.84f);
            _cashText.rectTransform.offsetMin = Vector2.zero;
            _cashText.rectTransform.offsetMax = Vector2.zero;

            _stampsText = UIStyleHelper.CreateText("StampsVal", regImg.transform, "* 0 STAMPS", 12, UIStyleHelper.NeonGreen, TextAlignmentOptions.Center, FontStyles.Normal, true, true);
            _stampsText.rectTransform.anchorMin = new Vector2(0.12f, 0.12f);
            _stampsText.rectTransform.anchorMax = new Vector2(0.84f, 0.38f);
            _stampsText.rectTransform.offsetMin = Vector2.zero;
            _stampsText.rectTransform.offsetMax = Vector2.zero;

            // 5. Almanac Book & Floor Buttons (wooden planks!)
            _almanacBtn = UIStyleHelper.CreateButton("AlmanacBtn", _root, "ALMANAC BOOK [B]", new Color(0.68f, 0.34f, 0.82f), UIStyleHelper.NeonGold, 13, () => {
                _audio?.PlaySfx("sfx_spot_pop", 0.8f);
                _onOpenAlmanac?.Invoke();
            }, UIStyleHelper.InkDark, "ui_wood_plank");
            var alRt = _almanacBtn.GetComponent<RectTransform>();
            alRt.anchorMin = new Vector2(0.012f, 0.068f);
            alRt.anchorMax = new Vector2(0.228f, 0.125f);
            alRt.offsetMin = Vector2.zero;
            alRt.offsetMax = Vector2.zero;
            _almanacBtnLabel = _almanacBtn.GetComponentInChildren<TextMeshProUGUI>();

            var floorBtn = UIStyleHelper.CreateButton("FloorBtn", _root, "< GAS STATION [TAB]", new Color(0.26f, 0.64f, 0.72f), Color.white, 13, () => {
                _onReturnToFloor?.Invoke();
            }, UIStyleHelper.InkDark, "ui_wood_plank");
            var flRt = floorBtn.GetComponent<RectTransform>();
            flRt.anchorMin = new Vector2(0.012f, 0.01f);
            flRt.anchorMax = new Vector2(0.228f, 0.062f);
            flRt.offsetMin = Vector2.zero;
            flRt.offsetMax = Vector2.zero;
        }

        private Button CreateClipboardUpgradeRow(Transform parent, string name, out TextMeshProUGUI label, Action onClick)
        {
            var btn = UIStyleHelper.CreateButton(name, parent, "...", new Color(0.24f, 0.22f, 0.30f), UIStyleHelper.CreamPaper, 11, onClick, UIStyleHelper.InkDark);
            label = btn.GetComponentInChildren<TextMeshProUGUI>();
            label.alignment = TextAlignmentOptions.MidlineLeft;
            label.enableAutoSizing = true;
            label.fontSizeMin = 9;
            label.fontSizeMax = 12;
            return btn;
        }

        private void BuildCenterDeskZone()
        {
            var center = UIStyleHelper.CreateRect("CenterDesk", _root);
            center.anchorMin = new Vector2(0.235f, 0.015f);
            center.anchorMax = new Vector2(0.735f, 0.86f);
            center.offsetMin = Vector2.zero;
            center.offsetMax = Vector2.zero;

            // Active Tactile Scratch Card (centered left-mid on the green desk)
            var cardHost = UIStyleHelper.CreateRect("ActiveScratchCard", center);
            cardHost.anchorMin = new Vector2(0.32f, 0.55f);
            cardHost.anchorMax = new Vector2(0.32f, 0.55f);
            cardHost.pivot = new Vector2(0.5f, 0.5f);
            cardHost.anchoredPosition = Vector2.zero;

            ActiveCardWidget = cardHost.gameObject.AddComponent<ScratchFoilWidget>();
            ActiveCardWidget.Initialize(_engine, _state, _settings, _audio, _input);
            ActiveCardWidget.OnCardCompleted += HandleManualCardCompleted;
            ActiveCardWidget.OnScratchSparkle += (pos, col) => _dialogue?.SpawnFoilSparkles(pos, col);
            ActiveCardWidget.OnSpotPopped += (pos, txt, col) => _dialogue?.SpawnFloatingText(pos, txt, col, 22f);

            // Masking-Taped Torn Receipt Paytable right beside the active card!
            var pt = UIStyleHelper.CreateImage("PaytableReceipt", center, "ui_paytable_receipt", false, Color.white);
            pt.rectTransform.anchorMin = new Vector2(0.62f, 0.26f);
            pt.rectTransform.anchorMax = new Vector2(0.99f, 0.89f);
            pt.rectTransform.offsetMin = Vector2.zero;
            pt.rectTransform.offsetMax = Vector2.zero;
            pt.rectTransform.localRotation = Quaternion.Euler(0, 0, -1.8f);

            _paytableHeader = UIStyleHelper.CreateText("PtHdr", pt.transform, "LUCKY PENNY", 15, UIStyleHelper.InkDark);
            _paytableHeader.enableAutoSizing = true;
            _paytableHeader.fontSizeMin = 11;
            _paytableHeader.fontSizeMax = 16;
            _paytableHeader.rectTransform.anchorMin = new Vector2(0.08f, 0.77f);
            _paytableHeader.rectTransform.anchorMax = new Vector2(0.92f, 0.92f);
            _paytableHeader.rectTransform.offsetMin = Vector2.zero;
            _paytableHeader.rectTransform.offsetMax = Vector2.zero;

            // Dynamic Rows Container with ACTUAL MINI CARTOON SYMBOL SPRITES!
            _paytableRowsParent = UIStyleHelper.CreateRect("PtRows", pt.transform);
            _paytableRowsParent.anchorMin = new Vector2(0.09f, 0.20f);
            _paytableRowsParent.anchorMax = new Vector2(0.92f, 0.76f);
            _paytableRowsParent.offsetMin = Vector2.zero;
            _paytableRowsParent.offsetMax = Vector2.zero;
            var rVlg = _paytableRowsParent.gameObject.AddComponent<VerticalLayoutGroup>();
            rVlg.spacing = 4;
            rVlg.childControlWidth = true;
            rVlg.childControlHeight = true;
            rVlg.childForceExpandHeight = true;

            _paytableFooter = UIStyleHelper.CreateText("PtFoot", pt.transform, "DIFFICULTY: 1", 11, new Color(0.38f, 0.20f, 0.10f));
            _paytableFooter.rectTransform.anchorMin = new Vector2(0.08f, 0.08f);
            _paytableFooter.rectTransform.anchorMax = new Vector2(0.92f, 0.19f);
            _paytableFooter.rectTransform.offsetMin = Vector2.zero;
            _paytableFooter.rectTransform.offsetMax = Vector2.zero;

            // Chunky Wooden Quick-Buy Button below the active card
            _quickBuyAgainBtn = UIStyleHelper.CreateButton("QuickBuyBtn", center, "BUY NEXT TICKET [R / X]", new Color(0.24f, 0.80f, 0.42f), Color.white, 14, () => {
                BuySelectedOrPopLoose();
            }, UIStyleHelper.InkDark, "ui_wood_plank");
            var qrt = _quickBuyAgainBtn.GetComponent<RectTransform>();
            qrt.anchorMin = new Vector2(0.05f, 0.01f);
            qrt.anchorMax = new Vector2(0.58f, 0.105f);
            qrt.offsetMin = Vector2.zero;
            qrt.offsetMax = Vector2.zero;
            _quickBuyAgainLabel = _quickBuyAgainBtn.GetComponentInChildren<TextMeshProUGUI>();

            // FREESTANDING Sticker-Outlined Auto-Scratcher Machine DIRECTLY on the felt desk!
            var autoImg = UIStyleHelper.CreateImage("AutoScratcherProp", center, "prop_auto_scratcher_sticker", true, Color.white);
            _autoScratcherObj = autoImg.gameObject;
            _autoScratcherRt = autoImg.rectTransform;
            _autoScratcherRt.anchorMin = new Vector2(0.61f, 0.03f);
            _autoScratcherRt.anchorMax = new Vector2(0.83f, 0.25f);
            _autoScratcherRt.offsetMin = Vector2.zero;
            _autoScratcherRt.offsetMax = Vector2.zero;
            var autoBtn = autoImg.gameObject.AddComponent<Button>();
            autoBtn.onClick.AddListener(FeedSelectedIntoAutoScratcher);

            var progBg = UIStyleHelper.CreatePanel("AutoProgBg", _autoScratcherRt, UIStyleHelper.InkDark);
            progBg.rectTransform.anchorMin = new Vector2(0.14f, -0.02f);
            progBg.rectTransform.anchorMax = new Vector2(0.86f, 0.07f);
            progBg.rectTransform.offsetMin = Vector2.zero;
            progBg.rectTransform.offsetMax = Vector2.zero;
            _autoProgressFill = UIStyleHelper.CreatePanel("AutoProgFill", progBg.transform, UIStyleHelper.NeonGreen);
            _autoProgressFill.rectTransform.anchorMin = Vector2.zero;
            _autoProgressFill.rectTransform.anchorMax = new Vector2(0f, 1f);
            _autoProgressFill.rectTransform.offsetMin = Vector2.zero;
            _autoProgressFill.rectTransform.offsetMax = Vector2.zero;

            _autoQueueText = UIStyleHelper.CreateText("AutoQueue", _autoScratcherRt, "0/3", 13, UIStyleHelper.NeonCyan, TextAlignmentOptions.Center, FontStyles.Normal, true, true);
            _autoQueueText.rectTransform.anchorMin = new Vector2(0.15f, 0.28f);
            _autoQueueText.rectTransform.anchorMax = new Vector2(0.75f, 0.50f);
            _autoQueueText.rectTransform.offsetMin = Vector2.zero;
            _autoQueueText.rectTransform.offsetMax = Vector2.zero;

            // FREESTANDING Sticker-Outlined Magnetic Vacuum DIRECTLY on the felt desk!
            var magImg = UIStyleHelper.CreateImage("MagnetProp", center, "prop_magnet_sticker", true, Color.white);
            _magnetRt = magImg.rectTransform;
            _magnetRt.anchorMin = new Vector2(0.83f, 0.03f);
            _magnetRt.anchorMax = new Vector2(0.99f, 0.24f);
            _magnetRt.offsetMin = Vector2.zero;
            _magnetRt.offsetMax = Vector2.zero;
            _magnetBtn = magImg.gameObject.AddComponent<Button>();
            _magnetBtn.onClick.AddListener(TriggerMagnetVacuum);

            var magLbl = UIStyleHelper.CreateText("MagLbl", _magnetRt, "MAGNET [Q]", 10, UIStyleHelper.NeonGold, TextAlignmentOptions.Center, FontStyles.Normal, true, true);
            magLbl.rectTransform.anchorMin = new Vector2(-0.1f, -0.10f);
            magLbl.rectTransform.anchorMax = new Vector2(1.1f, 0.08f);
            magLbl.rectTransform.offsetMin = Vector2.zero;
            magLbl.rectTransform.offsetMax = Vector2.zero;
        }

        private void BuildRightAcrylicDispenser()
        {
            // Hand-Illustrated Crimson & Chrome Lottery Ticket Dispenser Rack!
            var rack = UIStyleHelper.CreateImage("AcrylicDispenser", _root, "ui_acrylic_dispenser", false, Color.white);
            rack.rectTransform.anchorMin = new Vector2(0.742f, 0.01f);
            rack.rectTransform.anchorMax = new Vector2(0.992f, 0.92f);
            rack.rectTransform.offsetMin = Vector2.zero;
            rack.rectTransform.offsetMax = Vector2.zero;

            // Paper Binder Tabs sitting cleanly at top of the rack
            var tabBar = UIStyleHelper.CreateRect("TabBar", rack.transform);
            tabBar.anchorMin = new Vector2(0.06f, 0.875f);
            tabBar.anchorMax = new Vector2(0.94f, 0.935f);
            tabBar.offsetMin = Vector2.zero;
            tabBar.offsetMax = Vector2.zero;
            var hlg = tabBar.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 4;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;

            var b0 = UIStyleHelper.CreateButton("TabTickets", tabBar, "TICKETS", UIStyleHelper.CreamPaper, UIStyleHelper.InkDark, 12, () => SwitchTab(0), UIStyleHelper.InkDark);
            var b1 = UIStyleHelper.CreateButton("TabTools", tabBar, "TOOLS", new Color(0.78f, 0.74f, 0.66f), UIStyleHelper.InkDark, 12, () => SwitchTab(1), UIStyleHelper.InkDark);
            var b2 = UIStyleHelper.CreateButton("TabStickers", tabBar, "STICKERS", new Color(0.78f, 0.74f, 0.66f), UIStyleHelper.InkDark, 11, () => SwitchTab(2), UIStyleHelper.InkDark);
            _tabTicketsImg = b0.GetComponent<Image>();
            _tabToolsImg = b1.GetComponent<Image>();
            _tabStickersImg = b2.GetComponent<Image>();

            _ticketsListObj = CreateScrollList(rack.transform, "TicketsScroll", out RectTransform ticketsContent);
            _toolsListObj = CreateScrollList(rack.transform, "ToolsScroll", out RectTransform toolsContent);
            _stickersListObj = CreateScrollList(rack.transform, "StickersScroll", out RectTransform stickersContent);

            // 12 Perforated Ticket Strips with Miniature Illustrated Card Art Previews!
            for (int i = 0; i < _engine.Config.cards.Count; i++)
            {
                var card = _engine.Config.cards[i];
                var rowBg = UIStyleHelper.CreateImage($"CardRow_{card.id}", ticketsContent, "ui_ticket_strip_bg", false, Color.white);
                var le = rowBg.gameObject.AddComponent<LayoutElement>();
                le.preferredHeight = 76;

                var buyBtn = rowBg.gameObject.AddComponent<Button>();
                string cid = card.id;
                buyBtn.onClick.AddListener(() => BuyTickets(cid, 1));

                // Mini card thumbnail preview on left of ticket strip!
                var thumb = UIStyleHelper.CreateImage("Thumb", rowBg.transform, card.artKey, true, Color.white);
                thumb.rectTransform.anchorMin = new Vector2(0.05f, 0.14f);
                thumb.rectTransform.anchorMax = new Vector2(0.20f, 0.86f);
                thumb.rectTransform.offsetMin = Vector2.zero;
                thumb.rectTransform.offsetMax = Vector2.zero;
                thumb.raycastTarget = false;

                var nameTxt = UIStyleHelper.CreateText("Name", rowBg.transform, card.name, 13, UIStyleHelper.InkDark, TextAlignmentOptions.MidlineLeft);
                nameTxt.enableAutoSizing = true;
                nameTxt.fontSizeMin = 9;
                nameTxt.fontSizeMax = 13;
                nameTxt.rectTransform.anchorMin = new Vector2(0.22f, 0.50f);
                nameTxt.rectTransform.anchorMax = new Vector2(0.73f, 0.90f);
                nameTxt.rectTransform.offsetMin = Vector2.zero;
                nameTxt.rectTransform.offsetMax = Vector2.zero;

                var subTxt = UIStyleHelper.CreateText("Sub", rowBg.transform, $"LVL 0", 10, new Color(0.32f, 0.24f, 0.18f), TextAlignmentOptions.MidlineLeft);
                subTxt.rectTransform.anchorMin = new Vector2(0.22f, 0.12f);
                subTxt.rectTransform.anchorMax = new Vector2(0.72f, 0.50f);
                subTxt.rectTransform.offsetMin = Vector2.zero;
                subTxt.rectTransform.offsetMax = Vector2.zero;

                var costTxt = UIStyleHelper.CreateText("Cost", rowBg.transform, "$5", 14, new Color(0.10f, 0.52f, 0.22f), TextAlignmentOptions.Center, FontStyles.Normal, true, false);
                costTxt.enableAutoSizing = true;
                costTxt.fontSizeMin = 10;
                costTxt.fontSizeMax = 14;
                costTxt.rectTransform.anchorMin = new Vector2(0.74f, 0.48f);
                costTxt.rectTransform.anchorMax = new Vector2(0.95f, 0.90f);
                costTxt.rectTransform.offsetMin = Vector2.zero;
                costTxt.rectTransform.offsetMax = Vector2.zero;

                var stripBtn = UIStyleHelper.CreateButton("StripBtn", rowBg.transform, "x2", UIStyleHelper.NeonPink, Color.white, 11, () => {
                    BuyTickets(cid, _engine.GetStripBatchSize(_state));
                }, UIStyleHelper.InkDark);
                var srt = stripBtn.GetComponent<RectTransform>();
                srt.anchorMin = new Vector2(0.75f, 0.12f);
                srt.anchorMax = new Vector2(0.94f, 0.46f);
                srt.offsetMin = Vector2.zero;
                srt.offsetMax = Vector2.zero;

                _ticketRows.Add(new TicketRowRefs
                {
                    card = card,
                    buyBtn = buyBtn,
                    stripBtn = stripBtn,
                    bgImg = rowBg,
                    thumbImg = thumb,
                    nameTxt = nameTxt,
                    subTxt = subTxt,
                    costTxt = costTxt,
                    stripTxt = stripBtn.GetComponentInChildren<TextMeshProUGUI>()
                });
            }

            AddToolRow(toolsContent, "scissors", "STRIP SCISSORS", TryBuyScissors);
            AddToolRow(toolsContent, "auto_unlock", "AUTO-SCRATCHER", TryBuyAutoUnlock);
            AddToolRow(toolsContent, "auto_speed", "SCRATCH SPEED", TryBuyAutoSpeed);
            AddToolRow(toolsContent, "auto_cap", "HOPPER CAPACITY", TryBuyAutoCap);
            AddToolRow(toolsContent, "magnet_unlock", "MAGNET VACUUM", TryBuyMagnetUnlock);
            AddToolRow(toolsContent, "magnet_lvl", "MAGNET POWER", TryBuyMagnetUpgrade);
            AddToolRow(toolsContent, "sticker_pack", "HOLO STICKER PACK", TryBuyStickerPack);

            for (int i = 0; i < _engine.Config.stickers.Count; i++)
            {
                var st = _engine.Config.stickers[i];
                var slot = UIStyleHelper.CreateImage($"Sticker_{st.id}", stickersContent, "ui_ticket_strip_bg", false, new Color(0.85f, 0.92f, 0.90f));
                slot.gameObject.AddComponent<LayoutElement>().preferredHeight = 64;
                var lbl = UIStyleHelper.CreateText("Lbl", slot.transform, "???", 11, UIStyleHelper.InkDark, TextAlignmentOptions.MidlineLeft);
                UIStyleHelper.Stretch(lbl.rectTransform, 18, 6, 18, 6);
                _stickerSlots.Add(new StickerSlotRefs { sticker = st, bg = slot, label = lbl });
            }
        }

        private GameObject CreateScrollList(Transform parent, string name, out RectTransform content)
        {
            var srRt = UIStyleHelper.CreateRect(name, parent);
            srRt.anchorMin = new Vector2(0.06f, 0.045f);
            srRt.anchorMax = new Vector2(0.94f, 0.865f);
            srRt.offsetMin = Vector2.zero;
            srRt.offsetMax = Vector2.zero;

            var scroll = srRt.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.scrollSensitivity = 32f;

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
            vlg.spacing = 6;
            vlg.padding = new RectOffset(4, 4, 4, 12);
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandHeight = false;

            var csf = content.gameObject.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.content = content;
            return srRt.gameObject;
        }

        private void AddToolRow(Transform parent, string key, string title, Action onClick)
        {
            var rowBg = UIStyleHelper.CreateImage($"Tool_{key}", parent, "ui_ticket_strip_bg", false, Color.white);
            rowBg.gameObject.AddComponent<LayoutElement>().preferredHeight = 72;
            var btn = rowBg.gameObject.AddComponent<Button>();
            btn.onClick.AddListener(() => onClick?.Invoke());

            var t = UIStyleHelper.CreateText("Title", rowBg.transform, title, 12, UIStyleHelper.InkDark, TextAlignmentOptions.MidlineLeft);
            t.enableAutoSizing = true;
            t.fontSizeMin = 9;
            t.fontSizeMax = 12;
            t.rectTransform.anchorMin = new Vector2(0.07f, 0.12f);
            t.rectTransform.anchorMax = new Vector2(0.71f, 0.88f);
            t.rectTransform.offsetMin = Vector2.zero;
            t.rectTransform.offsetMax = Vector2.zero;

            var c = UIStyleHelper.CreateText("Cost", rowBg.transform, "$0", 13, new Color(0.10f, 0.50f, 0.20f), TextAlignmentOptions.Center);
            c.enableAutoSizing = true;
            c.fontSizeMin = 9;
            c.fontSizeMax = 13;
            c.rectTransform.anchorMin = new Vector2(0.74f, 0.14f);
            c.rectTransform.anchorMax = new Vector2(0.95f, 0.86f);
            c.rectTransform.offsetMin = Vector2.zero;
            c.rectTransform.offsetMax = Vector2.zero;

            _toolRows.Add(new ToolRowRefs { key = key, btn = btn, titleTxt = t, costTxt = c });
        }

        private void BuildCoinCursor()
        {
            _coinCursorRt = UIStyleHelper.CreateRect("CoinCursor", _root);
            _coinCursorRt.sizeDelta = new Vector2(62, 62);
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
            _tabTicketsImg.color = idx == 0 ? UIStyleHelper.NeonGreen : new Color(0.84f, 0.80f, 0.72f);
            _tabToolsImg.color = idx == 1 ? UIStyleHelper.NeonCyan : new Color(0.84f, 0.80f, 0.72f);
            _tabStickersImg.color = idx == 2 ? UIStyleHelper.NeonPink : new Color(0.84f, 0.80f, 0.72f);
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

        /// <summary>
        /// Renders actual scattered tilted mini scratch-off cards directly on the emerald felt desk
        /// (exact tactile charm of the reference video's counter piles!)
        /// </summary>
        private void RebuildLooseDeskVisuals()
        {
            foreach (var g in _looseCardVisuals)
                if (g != null) Destroy(g);
            _looseCardVisuals.Clear();

            int shown = 0;
            var rng = new System.Random(42 + _looseTickets.Count);
            foreach (var cid in _looseTickets)
            {
                if (shown >= 14) break;
                var card = _engine.GetCardDef(cid);
                var frame = UIStyleHelper.CreatePanel($"LooseMini_{shown}", _looseCardsLayer, new Color(0.97f, 0.96f, 0.92f), UIStyleHelper.InkDark, 2.5f);
                float x = 0.25f + (float)rng.NextDouble() * 0.44f;
                float y = 0.14f + (float)rng.NextDouble() * 0.24f;
                frame.rectTransform.anchorMin = new Vector2(x, y);
                frame.rectTransform.anchorMax = new Vector2(x, y);
                frame.rectTransform.sizeDelta = new Vector2(64, 86);
                frame.rectTransform.localRotation = Quaternion.Euler(0, 0, (float)(rng.NextDouble() * 44.0 - 22.0));

                var img = UIStyleHelper.CreateImage("Art", frame.transform, card.artKey, false, Color.white);
                UIStyleHelper.Stretch(img.rectTransform, 3, 3, 3, 3);
                img.raycastTarget = false;

                var btn = frame.gameObject.AddComponent<Button>();
                btn.onClick.AddListener(BuySelectedOrPopLoose);

                _looseCardVisuals.Add(frame.gameObject);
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
            _dialogue?.SpawnFlyingSprite(_bobbleSpriteRt.position + new Vector3(0, 60, 0), "sym_wild_star", 52f);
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
            _dialogue?.SpawnFlyingSprite(_tipJarRt.position + new Vector3(0, 50, 0), "sym_penny", 48f);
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

        public void RefreshPaytable(CardDef card)
        {
            if (card == null || _paytableHeader == null || _paytableRowsParent == null) return;
            var prog = _state.GetCardProgress(card.id);
            string rule = card.mechanic switch
            {
                "Match2" => "MATCH 2 TO WIN",
                "Match3" => "MATCH 3 TO WIN",
                "Match3Wild" => "MATCH 3 + 2X WILDS",
                "AddSubtract" => "EACH ICON ADDS/SUBS",
                "PickADoor" => "CRACK 1 OF 3 SAFES",
                "BingoLine" => "3-IN-A-ROW BINGO",
                "GrandFinale" => $"SEAL {Math.Min(_state.crownWins, _engine.Config.crownWinsRequired)}/{_engine.Config.crownWinsRequired}",
                _ => "SCRATCH TO WIN"
            };
            _paytableHeader.text = $"{card.name.ToUpper()}\n<size=72%><color=#5B3A1E>{rule}</color></size>";

            foreach (var o in _paytableRowObjs)
                if (o != null) Destroy(o);
            _paytableRowObjs.Clear();

            var odds = _engine.GetLiveOddsTable(_state, card);
            foreach (var entry in odds)
            {
                var row = UIStyleHelper.CreateRect("PtRow", _paytableRowsParent);
                var hlg = row.gameObject.AddComponent<HorizontalLayoutGroup>();
                hlg.spacing = 6;
                hlg.childAlignment = TextAnchor.MiddleLeft;
                hlg.childControlWidth = true;
                hlg.childControlHeight = true;
                hlg.childForceExpandWidth = false;

                // Mini cartoon symbol icon!
                var ic = UIStyleHelper.CreateImage("SymIc", row, "", true, Color.white);
                ic.sprite = UIStyleHelper.LoadSymbolSprite(entry.symbol.id);
                var icLe = ic.gameObject.AddComponent<LayoutElement>();
                icLe.preferredWidth = 36;
                icLe.preferredHeight = 36;

                Color txtCol = entry.symbol.isJackpot
                    ? new Color(0.72f, 0.36f, 0.02f)
                    : (entry.effectivePayout < 0 ? new Color(0.75f, 0.12f, 0.14f) : UIStyleHelper.InkDark);

                var pct = UIStyleHelper.CreateText("Pct", row, $"{entry.probabilityPercent,4:0.0}%", 13, new Color(0.32f, 0.24f, 0.18f), TextAlignmentOptions.MidlineLeft);
                var pLe = pct.gameObject.AddComponent<LayoutElement>();
                pLe.preferredWidth = 68;

                var pay = UIStyleHelper.CreateText("Pay", row, MoneyFmt.Format(entry.effectivePayout, card.mechanic == "AddSubtract"), 15, txtCol, TextAlignmentOptions.MidlineRight);
                var payLe = pay.gameObject.AddComponent<LayoutElement>();
                payLe.flexibleWidth = 1;

                _paytableRowObjs.Add(row.gameObject);
            }

            double xpNeed = card.xpPerLevel * (1.0 + prog.level * 0.45);
            string xpStr = prog.level >= card.maxLevel ? "MAX!" : $"XP {prog.xp:0}/{xpNeed:0}";
            _paytableFooter.text = $"DIFF: {_engine.GetEffectiveDifficulty(_state, card):0}  |  LVL {prog.level} ({xpStr})";
        }

        public void RefreshAllUI()
        {
            if (_root == null) return;

            _cashText.text = MoneyFmt.Format(_state.cash);
            int pendingStamps = _engine.GetPendingPrestigeStamps(_state);
            _stampsText.text = pendingStamps > 0 ? $"* {_state.luckyStamps} (+{pendingStamps} READY!)" : $"* {_state.luckyStamps} STAMPS";
            _almanacBtnLabel.text = pendingStamps > 0 ? $"REBIRTH READY (+{pendingStamps}) [B]" : $"ALMANAC ({_state.luckyStamps}) [B]";

            _tipJarSubLabel.text = $"TIP +{MoneyFmt.Format(_engine.GetTipJarPayout(_state))}";

            // 3-Stage Sticker-Outlined Blender Bobble-Coyote!
            string bobKey = _state.bobbleLevel >= 8 ? "bobble_stage3_sticker" : (_state.bobbleLevel >= 4 ? "bobble_stage2_sticker" : "bobble_stage1_sticker");
            _bobbleSpriteImg.sprite = UIStyleHelper.LoadArt(bobKey);

            // Clipboard Upgrades
            if (_state.bobbleLevel < _engine.Config.bobbleCosts.Count)
            {
                double c = _engine.Config.bobbleCosts[_state.bobbleLevel];
                _bobbleUpgradeLabel.text = $"COYOTE LV.{_state.bobbleLevel}  {MoneyFmt.Format(c)}";
                _bobbleUpgradeBtn.interactable = _state.cash >= c;
            }
            else { _bobbleUpgradeLabel.text = "COYOTE MAX!"; _bobbleUpgradeBtn.interactable = false; }

            if (_state.coinSizeLevel < _engine.Config.coinSizeCosts.Count)
            {
                double c = _engine.Config.coinSizeCosts[_state.coinSizeLevel];
                _coinSizeLabel.text = $"COIN SIZE LV.{_state.coinSizeLevel}  {MoneyFmt.Format(c)}";
                _coinSizeBtn.interactable = _state.cash >= c;
            }
            else { _coinSizeLabel.text = "COIN SIZE MAX"; _coinSizeBtn.interactable = false; }

            if (_state.coinTier + 1 < _engine.Config.coinTiers.Count)
            {
                var next = _engine.Config.coinTiers[_state.coinTier + 1];
                _coinTierLabel.text = $"{next.name.ToUpper()}  {MoneyFmt.Format(next.cost)}";
                _coinTierBtn.interactable = _state.cash >= next.cost;
            }
            else { _coinTierLabel.text = "LASER COIN MAX!"; _coinTierBtn.interactable = false; }

            // Sticker-Outlined Blender Coin Cursor!
            var curCoin = _engine.Config.coinTiers[Mathf.Clamp(_state.coinTier, 0, _engine.Config.coinTiers.Count - 1)];
            _coinCursorImg.sprite = UIStyleHelper.LoadArt(curCoin.spriteKey + "_sticker") ?? UIStyleHelper.LoadArt(curCoin.spriteKey);

            // Quick Buy Button
            var selCard = _engine.GetCardDef(_state.selectedCardId);
            double selCost = _engine.GetEffectiveCardCost(_state, selCard);
            if (_looseTickets.Count > 0)
            {
                _quickBuyAgainLabel.text = $"GRAB LOOSE TICKET ({_looseTickets.Count}) [R/X]";
                _quickBuyAgainBtn.interactable = true;
            }
            else
            {
                _quickBuyAgainLabel.text = $"BUY {selCard.name.ToUpper()} ({MoneyFmt.Format(selCost)}) [R/X]";
                _quickBuyAgainBtn.interactable = _state.cash >= selCost;
            }

            // Auto-Scratcher & Magnet props
            _autoScratcherObj.SetActive(_state.autoScratcherUnlocked);
            _autoQueueText.text = $"{_autoQueue.Count}/{_engine.GetAutoScratcherCapacity(_state)}";
            _magnetBtn.gameObject.SetActive(_state.magnetUnlocked);

            // Right Acrylic Dispenser 12 Perforated Ticket Rows
            int batch = _engine.GetStripBatchSize(_state);
            foreach (var row in _ticketRows)
            {
                var prog = _state.GetCardProgress(row.card.id);
                if (!prog.unlocked)
                {
                    row.nameTxt.text = $"LOCKED (ACT {row.card.act})";
                    row.nameTxt.color = new Color(0.45f, 0.42f, 0.40f);
                    row.subTxt.text = $"NEED {MoneyFmt.Format(row.card.unlockCash)}";
                    row.costTxt.text = "---";
                    row.costTxt.color = Color.gray;
                    row.thumbImg.color = new Color(0.15f, 0.15f, 0.18f, 0.7f);
                    row.bgImg.color = new Color(0.58f, 0.56f, 0.54f);
                    row.buyBtn.interactable = false;
                    row.stripBtn.gameObject.SetActive(false);
                }
                else
                {
                    double effCost = _engine.GetEffectiveCardCost(_state, row.card);
                    bool selected = _state.selectedCardId == row.card.id;
                    row.nameTxt.text = row.card.name.ToUpper();
                    row.nameTxt.color = UIStyleHelper.InkDark;
                    row.subTxt.text = $"LVL {prog.level} - {row.card.mechanic.ToUpper()}";
                    row.costTxt.text = MoneyFmt.Format(effCost);
                    row.costTxt.color = _state.cash >= effCost ? new Color(0.08f, 0.54f, 0.22f) : new Color(0.75f, 0.14f, 0.16f);
                    row.thumbImg.color = Color.white;
                    row.bgImg.color = selected ? new Color(1.0f, 0.96f, 0.76f) : Color.white;
                    row.buyBtn.interactable = _state.cash >= effCost;

                    row.stripBtn.gameObject.SetActive(batch > 1);
                    if (batch > 1)
                    {
                        row.stripTxt.text = $"x{batch}";
                        row.stripBtn.interactable = _state.cash >= effCost * batch;
                    }
                }
            }

            foreach (var tr in _toolRows) UpdateToolRow(tr);

            foreach (var slot in _stickerSlots)
            {
                bool owned = _state.HasSticker(slot.sticker.id);
                slot.bg.color = owned ? new Color(0.86f, 1.0f, 0.90f) : new Color(0.65f, 0.64f, 0.62f);
                slot.label.text = owned
                    ? $"{slot.sticker.name.ToUpper()} (+{slot.sticker.bonusValue * 100:0}% {slot.sticker.bonusType.ToUpper()})\n<size=80%>{slot.sticker.flavor}</size>"
                    : "??? (BUY STICKER PACK IN TOOLS)";
            }

            if (ActiveCardWidget.ActiveRoll != null)
                RefreshPaytable(ActiveCardWidget.ActiveRoll.card);
        }

        private void UpdateToolRow(ToolRowRefs tr)
        {
            var t = _engine.Config.tools;
            switch (tr.key)
            {
                case "scissors":
                    if (_state.scissorsLevel < t.scissorsCosts.Count)
                    {
                        double c = t.scissorsCosts[_state.scissorsLevel];
                        tr.titleTxt.text = $"SCISSORS LV.{_state.scissorsLevel}\n<size=80%>BUY {t.scissorsBatchSizes[_state.scissorsLevel + 1]}X STRIPS</size>";
                        tr.costTxt.text = MoneyFmt.Format(c); tr.btn.interactable = _state.cash >= c;
                    }
                    else { tr.titleTxt.text = "SCISSORS MAX (x12)"; tr.costTxt.text = "MAX"; tr.btn.interactable = false; }
                    break;
                case "auto_unlock":
                    if (!_state.autoScratcherUnlocked)
                    {
                        tr.titleTxt.text = "AUTO-SCRATCHER\n<size=80%>SCRATCHES QUEUED CARDS</size>";
                        tr.costTxt.text = MoneyFmt.Format(t.autoScratcherUnlockCost); tr.btn.interactable = _state.cash >= t.autoScratcherUnlockCost;
                    }
                    else { tr.titleTxt.text = "AUTO-SCRATCHER"; tr.costTxt.text = "OWNED"; tr.btn.interactable = false; }
                    break;
                case "auto_speed":
                    if (!_state.autoScratcherUnlocked) { tr.titleTxt.text = "SCRATCH SPEED"; tr.costTxt.text = "LOCKED"; tr.btn.interactable = false; }
                    else if (_state.autoSpeedLevel < t.autoSpeedCosts.Count)
                    {
                        double c = t.autoSpeedCosts[_state.autoSpeedLevel];
                        tr.titleTxt.text = $"AUTO SPEED LV.{_state.autoSpeedLevel}\n<size=80%>{_engine.GetAutoScratcherCardsPerSecond(_state):0.00}/SEC</size>";
                        tr.costTxt.text = MoneyFmt.Format(c); tr.btn.interactable = _state.cash >= c;
                    }
                    else { tr.titleTxt.text = "AUTO SPEED MAX"; tr.costTxt.text = "MAX"; tr.btn.interactable = false; }
                    break;
                case "auto_cap":
                    if (!_state.autoScratcherUnlocked) { tr.titleTxt.text = "HOPPER CAP"; tr.costTxt.text = "LOCKED"; tr.btn.interactable = false; }
                    else if (_state.autoCapacityLevel < t.autoCapacityCosts.Count)
                    {
                        double c = t.autoCapacityCosts[_state.autoCapacityLevel];
                        tr.titleTxt.text = $"HOPPER CAP LV.{_state.autoCapacityLevel}\n<size=80%>HOLDS {_engine.GetAutoScratcherCapacity(_state)} CARDS</size>";
                        tr.costTxt.text = MoneyFmt.Format(c); tr.btn.interactable = _state.cash >= c;
                    }
                    else { tr.titleTxt.text = "HOPPER CAP MAX"; tr.costTxt.text = "MAX"; tr.btn.interactable = false; }
                    break;
                case "magnet_unlock":
                    if (_state.magnetUnlocked) { tr.titleTxt.text = "MAGNET VACUUM"; tr.costTxt.text = "OWNED"; tr.btn.interactable = false; }
                    else
                    {
                        tr.titleTxt.text = "MAGNET VACUUM\n<size=80%>PULLS CARDS TO AUTO</size>";
                        tr.costTxt.text = MoneyFmt.Format(t.magnetUnlockCost); tr.btn.interactable = _state.autoScratcherUnlocked && _state.cash >= t.magnetUnlockCost;
                    }
                    break;
                case "magnet_lvl":
                    if (!_state.magnetUnlocked) { tr.titleTxt.text = "MAGNET POWER"; tr.costTxt.text = "LOCKED"; tr.btn.interactable = false; }
                    else if (_state.magnetLevel < t.magnetUpgradeCosts.Count)
                    {
                        double c = t.magnetUpgradeCosts[_state.magnetLevel];
                        tr.titleTxt.text = $"AUTO-MAGNET LV.{_state.magnetLevel}";
                        tr.costTxt.text = MoneyFmt.Format(c); tr.btn.interactable = _state.cash >= c;
                    }
                    else { tr.titleTxt.text = "MAGNET MAX"; tr.costTxt.text = "MAX"; tr.btn.interactable = false; }
                    break;
                case "sticker_pack":
                    if (_state.ownedStickers.Count < _engine.Config.stickers.Count)
                    {
                        double c = _engine.GetStickerPackCost(_state);
                        tr.titleTxt.text = $"STICKER PACK ({_state.ownedStickers.Count}/12)";
                        tr.costTxt.text = MoneyFmt.Format(c); tr.btn.interactable = _state.cash >= c;
                    }
                    else { tr.titleTxt.text = "ALL 12 STICKERS!"; tr.costTxt.text = "12/12"; tr.btn.interactable = false; }
                    break;
            }
        }

        private void Update()
        {
            if (RootObject == null || !RootObject.activeSelf) return;
            if (_dialogue != null && (_dialogue.IsDialogueOpen || _dialogue.IsTitleOpen)) return;

            float dt = Time.unscaledDeltaTime;

            // Playful Bobble-Coyote spring wobble + Hype Timer
            if (_bobbleSpriteRt != null)
            {
                if (_bobbleWobbleTimer > 0f) _bobbleWobbleTimer = Mathf.Max(0f, _bobbleWobbleTimer - dt * 1.2f);
                if (_coyoteHypeTimer > 0f)
                {
                    _coyoteHypeTimer = Mathf.Max(0f, _coyoteHypeTimer - dt);
                    _coyoteHypeText.text = $"HYPE +15% ({_coyoteHypeTimer:0}S)";
                    _coyoteHypeText.color = UIStyleHelper.NeonPink;
                }
                else
                {
                    _coyoteHypeText.text = "PET COYOTE!";
                    _coyoteHypeText.color = UIStyleHelper.NeonGold;
                }
                float amp = 4f + _bobbleWobbleTimer * 20f;
                _bobbleSpriteRt.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(Time.unscaledTime * (2.8f + _bobbleWobbleTimer * 14f)) * amp);
            }

            // Tip jar rattle bounce
            if (_tipJarRt != null && _tipJarBounceTimer > 0f)
            {
                _tipJarBounceTimer = Mathf.Max(0f, _tipJarBounceTimer - dt * 4f);
                float sc = 1f + Mathf.Sin(_tipJarBounceTimer * Mathf.PI) * 0.16f;
                _tipJarRt.localScale = new Vector3(sc, sc, 1f);
            }

            // Scissors snip wiggle
            if (_scissorsRt != null && _scissorsSnipTimer > 0f)
            {
                _scissorsSnipTimer = Mathf.Max(0f, _scissorsSnipTimer - dt * 5f);
                _scissorsRt.localRotation = Quaternion.Euler(0, 0, -14f + Mathf.Sin(_scissorsSnipTimer * Mathf.PI * 3f) * 16f);
            }

            // Dynamic Sticker-Outlined Blender Coin Cursor
            if (_coinCursorRt != null && _input != null)
            {
                bool showCoin = _input.ActiveMode == InputDeviceMode.XboxGamepad || _input.IsScratchHeld;
                _coinCursorRt.gameObject.SetActive(showCoin);
                if (showCoin)
                {
                    _coinCursorRt.position = _input.PointerScreenPos;
                    float tilt = _input.IsScratchHeld ? -26f : 0f;
                    float sc = Mathf.Lerp(0.88f, 1.38f, Mathf.Clamp01(_state.coinSizeLevel / 10f));
                    _coinCursorRt.localRotation = Quaternion.Euler(0, 0, tilt);
                    _coinCursorRt.localScale = new Vector3(sc, sc, 1f);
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
                float jiggle = Mathf.Sin(Time.unscaledTime * 28f) * 2.5f;
                _autoScratcherRt.localRotation = Quaternion.Euler(0, 0, jiggle);

                if (_autoProgress >= 1f)
                {
                    _autoProgress -= 1f;
                    string cid = _autoQueue.Dequeue();
                    var card = _engine.GetCardDef(cid);
                    var roll = _engine.RollCard(_state, card);
                    bool storyEvent = _engine.ApplyCardResult(_state, roll, out _, out bool wonNow);
                    if (roll.totalPayout > 0)
                    {
                        _audio?.PlaySfx("sfx_coin_clink", 0.55f, 0.15f);
                        _dialogue?.SpawnFloatingText(_autoScratcherRt.position + new Vector3(0, 80, 0),
                            $"+{MoneyFmt.Format(roll.totalPayout)}", UIStyleHelper.NeonGreen, 20f);
                    }
                    RefreshAllUI();
                    if (storyEvent || wonNow) _onActOrVictoryEvent?.Invoke();
                }
            }
            else if (_autoProgressFill != null)
            {
                _autoProgress = 0f;
                _autoProgressFill.rectTransform.anchorMax = new Vector2(0f, 1f);
                if (_autoScratcherRt != null) _autoScratcherRt.localRotation = Quaternion.identity;
            }
        }
    }
}
