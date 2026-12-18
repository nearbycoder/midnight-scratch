using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MidnightScratch
{
    /// <summary>
    /// Open Leather-Bound "Almanac of Fortune" Skill Tree inspired directly by the reference video's
    /// iconic two-page pixel book!
    ///   - Left Parchment Page: Visual 4x4 Interactive Skill Map Grid with connecting branch lines & icons
    ///   - Right Parchment Page: Big Zoomed Selected Skill Emblem, Name, Level (0/4), Description,
    ///     Chunky Green Buy Button, and Bottom Shift Change Rebirth Seal!
    /// </summary>
    public class AlmanacModalUI : MonoBehaviour
    {
        public bool IsOpen => _rootObj != null && _rootObj.activeSelf;

        private GameObject _rootObj;
        private ScratchEngine _engine;
        private GameStateData _state;
        private AudioManager _audio;
        private Action _onChanged;

        private TextMeshProUGUI _stampsHeader;
        private AlmanacNodeDef _selectedNode;

        // Right page inspector
        private Image _selIconImg;
        private TextMeshProUGUI _selTitle;
        private TextMeshProUGUI _selLevel;
        private TextMeshProUGUI _selDesc;
        private Button _buyNodeBtn;
        private TextMeshProUGUI _buyNodeBtnTxt;

        // Shift Change bar
        private TextMeshProUGUI _rebirthInfoText;
        private Button _rebirthBtn;
        private TextMeshProUGUI _rebirthBtnText;

        private readonly List<GridNodeRefs> _gridNodes = new List<GridNodeRefs>();

        private class GridNodeRefs
        {
            public AlmanacNodeDef def;
            public Image frameImg;
            public Image iconImg;
            public TextMeshProUGUI pipTxt;
        }

        private static string GetNodeIconKey(string id) => id switch
        {
            "good_eye" => "sym_clover",
            "no_dud" => "sym_penny",
            "jackpot_magnet" => "sym_diamond",
            "golden_foil" => "sym_crown",
            "night_crew" => "prop_auto_scratcher_sticker",
            "turbo_rollers" => "sym_nozzle",
            "jumbo_hopper" => "sym_big_rig",
            "auto_magnet" => "prop_magnet_sticker",
            "heirloom_coin" => "coin_silver_sticker",
            "wide_swipe" => "coin_gold_sticker",
            "laser_edge" => "coin_laser_sticker",
            "strip_master" => "prop_scissors",
            "sal_discount" => "sym_coffee",
            "fast_mastery" => "sym_jukebox",
            "bobble_blessing" => "bobble_stage3_sticker",
            "syndicate_override" => "sym_wild_star",
            _ => "sym_clover"
        };

        public void Build(Transform parent, ScratchEngine engine, GameStateData state, AudioManager audio, Action onChanged)
        {
            _engine = engine;
            _state = state;
            _audio = audio;
            _onChanged = onChanged;
            _selectedNode = _engine.Config.almanacNodes[0];

            var dim = UIStyleHelper.CreatePanel("AlmanacModal", parent, new Color(0.02f, 0.04f, 0.03f, 0.78f));
            UIStyleHelper.Stretch(dim.rectTransform);
            _rootObj = dim.gameObject;

            // Open Illustrated Leather Book!
            var book = UIStyleHelper.CreateImage("AlmanacBookArt", dim.transform, "ui_almanac_book", true, Color.white);
            book.rectTransform.anchorMin = new Vector2(0.07f, 0.06f);
            book.rectTransform.anchorMax = new Vector2(0.93f, 0.94f);
            book.rectTransform.offsetMin = Vector2.zero;
            book.rectTransform.offsetMax = Vector2.zero;

            // Top Floating Stamps Pill & Close X
            var stampsBar = UIStyleHelper.CreateImage("StampsPlank", book.transform, "ui_wood_plank", false, Color.white);
            stampsBar.rectTransform.anchorMin = new Vector2(0.28f, 0.93f);
            stampsBar.rectTransform.anchorMax = new Vector2(0.72f, 1.03f);
            stampsBar.rectTransform.offsetMin = Vector2.zero;
            stampsBar.rectTransform.offsetMax = Vector2.zero;
            _stampsHeader = UIStyleHelper.CreateText("StampsHdr", stampsBar.transform, "0 LUCKY STAMPS", 17, UIStyleHelper.NeonGold, TextAlignmentOptions.Center, FontStyles.Normal, true, true);
            UIStyleHelper.Stretch(_stampsHeader.rectTransform, 8, 4, 8, 4);

            var closeBtn = UIStyleHelper.CreateButton("CloseBtn", book.transform, "X", UIStyleHelper.DangerRed, Color.white, 20, Close, UIStyleHelper.InkDark);
            var crt = closeBtn.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(0.90f, 0.90f);
            crt.anchorMax = new Vector2(0.97f, 0.99f);
            crt.offsetMin = Vector2.zero;
            crt.offsetMax = Vector2.zero;

            // === LEFT PARCHMENT PAGE: 4x4 Interactive Skill Grid Map! ===
            var leftPage = UIStyleHelper.CreateRect("LeftPage", book.transform);
            leftPage.anchorMin = new Vector2(0.08f, 0.14f);
            leftPage.anchorMax = new Vector2(0.47f, 0.87f);
            leftPage.offsetMin = Vector2.zero;
            leftPage.offsetMax = Vector2.zero;

            var lpHdr = UIStyleHelper.CreateText("LPHdr", leftPage, "ALMANAC SKILL MAP", 18, new Color(0.32f, 0.18f, 0.10f), TextAlignmentOptions.Center);
            lpHdr.rectTransform.anchorMin = new Vector2(0f, 0.91f);
            lpHdr.rectTransform.anchorMax = new Vector2(1f, 1f);
            lpHdr.rectTransform.offsetMin = Vector2.zero;
            lpHdr.rectTransform.offsetMax = Vector2.zero;

            string[] branches = { "Luck", "Automation", "Coin", "Mogul" };
            Color[] bColors = {
                new Color(0.85f, 0.62f, 0.10f),
                new Color(0.12f, 0.58f, 0.68f),
                new Color(0.76f, 0.22f, 0.52f),
                new Color(0.18f, 0.58f, 0.30f)
            };

            for (int col = 0; col < 4; col++)
            {
                float x0 = 0.02f + col * 0.245f;
                float x1 = x0 + 0.225f;

                var bLbl = UIStyleHelper.CreateText($"B_{col}", leftPage, branches[col].ToUpper(), 10, bColors[col]);
                bLbl.rectTransform.anchorMin = new Vector2(x0, 0.83f);
                bLbl.rectTransform.anchorMax = new Vector2(x1, 0.90f);
                bLbl.rectTransform.offsetMin = Vector2.zero;
                bLbl.rectTransform.offsetMax = Vector2.zero;

                // Vertical branch connector spine line
                var line = UIStyleHelper.CreatePanel($"Spine_{col}", leftPage, new Color(0.35f, 0.26f, 0.18f, 0.55f));
                line.rectTransform.anchorMin = new Vector2((x0 + x1) * 0.5f - 0.008f, 0.10f);
                line.rectTransform.anchorMax = new Vector2((x0 + x1) * 0.5f + 0.008f, 0.78f);
                line.rectTransform.offsetMin = Vector2.zero;
                line.rectTransform.offsetMax = Vector2.zero;

                int row = 0;
                foreach (var node in _engine.Config.almanacNodes)
                {
                    if (node.branch != branches[col]) continue;
                    float y1 = 0.82f - row * 0.205f;
                    float y0 = y1 - 0.175f;

                    var tile = UIStyleHelper.CreatePanel($"GridNode_{node.id}", leftPage, new Color(0.86f, 0.80f, 0.68f), UIStyleHelper.InkDark, 3f);
                    tile.rectTransform.anchorMin = new Vector2(x0 + 0.015f, y0);
                    tile.rectTransform.anchorMax = new Vector2(x1 - 0.015f, y1);
                    tile.rectTransform.offsetMin = Vector2.zero;
                    tile.rectTransform.offsetMax = Vector2.zero;

                    var btn = tile.gameObject.AddComponent<Button>();
                    var captured = node;
                    btn.onClick.AddListener(() => {
                        _selectedNode = captured;
                        _audio?.PlaySfx("sfx_spot_pop", 0.65f);
                        Refresh();
                    });

                    var ic = UIStyleHelper.CreateImage("Icon", tile.transform, GetNodeIconKey(node.id), true, Color.white);
                    ic.rectTransform.anchorMin = new Vector2(0.14f, 0.26f);
                    ic.rectTransform.anchorMax = new Vector2(0.86f, 0.92f);
                    ic.rectTransform.offsetMin = Vector2.zero;
                    ic.rectTransform.offsetMax = Vector2.zero;
                    ic.raycastTarget = false;

                    var pip = UIStyleHelper.CreateText("Pip", tile.transform, "0/4", 10, UIStyleHelper.InkDark);
                    pip.rectTransform.anchorMin = new Vector2(0.05f, 0.02f);
                    pip.rectTransform.anchorMax = new Vector2(0.95f, 0.28f);
                    pip.rectTransform.offsetMin = Vector2.zero;
                    pip.rectTransform.offsetMax = Vector2.zero;

                    _gridNodes.Add(new GridNodeRefs { def = node, frameImg = tile, iconImg = ic, pipTxt = pip });
                    row++;
                }
            }

            // === RIGHT PARCHMENT PAGE: Zoomed Selected Node & Big Green Buy Button! ===
            var rightPage = UIStyleHelper.CreateRect("RightPage", book.transform);
            rightPage.anchorMin = new Vector2(0.53f, 0.14f);
            rightPage.anchorMax = new Vector2(0.92f, 0.87f);
            rightPage.offsetMin = Vector2.zero;
            rightPage.offsetMax = Vector2.zero;

            _selTitle = UIStyleHelper.CreateText("SelTitle", rightPage, "GOOD EYE", 26, new Color(0.24f, 0.14f, 0.08f));
            _selTitle.rectTransform.anchorMin = new Vector2(0.04f, 0.84f);
            _selTitle.rectTransform.anchorMax = new Vector2(0.96f, 0.98f);
            _selTitle.rectTransform.offsetMin = Vector2.zero;
            _selTitle.rectTransform.offsetMax = Vector2.zero;

            var emblemBox = UIStyleHelper.CreatePanel("EmblemFrame", rightPage, new Color(0.16f, 0.20f, 0.26f), UIStyleHelper.InkDark, 4f);
            emblemBox.rectTransform.anchorMin = new Vector2(0.32f, 0.54f);
            emblemBox.rectTransform.anchorMax = new Vector2(0.68f, 0.82f);
            emblemBox.rectTransform.offsetMin = Vector2.zero;
            emblemBox.rectTransform.offsetMax = Vector2.zero;

            _selIconImg = UIStyleHelper.CreateImage("SelIcon", emblemBox.transform, "sym_clover", true, Color.white);
            UIStyleHelper.Stretch(_selIconImg.rectTransform, 14, 14, 14, 14);

            _selLevel = UIStyleHelper.CreateText("SelLevel", rightPage, "LEVEL 0 / 4", 16, new Color(0.58f, 0.24f, 0.10f));
            _selLevel.rectTransform.anchorMin = new Vector2(0.05f, 0.44f);
            _selLevel.rectTransform.anchorMax = new Vector2(0.95f, 0.53f);
            _selLevel.rectTransform.offsetMin = Vector2.zero;
            _selLevel.rectTransform.offsetMax = Vector2.zero;

            _selDesc = UIStyleHelper.CreateText("SelDesc", rightPage, "", 15, new Color(0.22f, 0.16f, 0.12f));
            _selDesc.rectTransform.anchorMin = new Vector2(0.05f, 0.26f);
            _selDesc.rectTransform.anchorMax = new Vector2(0.95f, 0.44f);
            _selDesc.rectTransform.offsetMin = Vector2.zero;
            _selDesc.rectTransform.offsetMax = Vector2.zero;

            // Chunky Bright Green Buy Button (exact vibe of video #421 / #639!)
            _buyNodeBtn = UIStyleHelper.CreateButton("BuyNodeBtn", rightPage, "BUY (1 STAMP)", new Color(0.24f, 0.78f, 0.34f), Color.white, 19, () => TryBuyNode(_selectedNode), UIStyleHelper.InkDark);
            var bRt = _buyNodeBtn.GetComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0.14f, 0.12f);
            bRt.anchorMax = new Vector2(0.86f, 0.25f);
            bRt.offsetMin = Vector2.zero;
            bRt.offsetMax = Vector2.zero;
            _buyNodeBtnTxt = _buyNodeBtn.GetComponentInChildren<TextMeshProUGUI>();

            // Bottom Shift Change Seal Button on Right Page
            _rebirthInfoText = UIStyleHelper.CreateText("RebirthInfo", rightPage, "", 10, new Color(0.35f, 0.20f, 0.12f));
            _rebirthInfoText.rectTransform.anchorMin = new Vector2(0.02f, -0.02f);
            _rebirthInfoText.rectTransform.anchorMax = new Vector2(0.56f, 0.10f);
            _rebirthInfoText.rectTransform.offsetMin = Vector2.zero;
            _rebirthInfoText.rectTransform.offsetMax = Vector2.zero;

            _rebirthBtn = UIStyleHelper.CreateButton("ShiftRebirthBtn", rightPage, "REBIRTH", new Color(0.76f, 0.18f, 0.56f), UIStyleHelper.NeonGold, 13, OnTriggerRebirth, UIStyleHelper.InkDark);
            var rrt = _rebirthBtn.GetComponent<RectTransform>();
            rrt.anchorMin = new Vector2(0.58f, -0.01f);
            rrt.anchorMax = new Vector2(0.98f, 0.10f);
            rrt.offsetMin = Vector2.zero;
            rrt.offsetMax = Vector2.zero;
            _rebirthBtnText = _rebirthBtn.GetComponentInChildren<TextMeshProUGUI>();

            _rootObj.SetActive(false);
        }

        public void Open()
        {
            Refresh();
            _rootObj.SetActive(true);
        }

        public void Close()
        {
            _rootObj.SetActive(false);
        }

        private void TryBuyNode(AlmanacNodeDef node)
        {
            if (node == null) return;
            int cur = _state.GetAlmanacLevel(node.id);
            if (cur >= node.maxLevel) return;
            if (!string.IsNullOrEmpty(node.requires) && _state.GetAlmanacLevel(node.requires) == 0) return;

            int cost = node.baseCost + cur * node.costStep;
            if (_state.luckyStamps < cost) return;

            _state.luckyStamps -= cost;
            _state.SetAlmanacLevel(node.id, cur + 1);
            _audio?.PlaySfx("sfx_upgrade", 1f);
            Refresh();
            _onChanged?.Invoke();
        }

        private void OnTriggerRebirth()
        {
            if (!_engine.PerformShiftRebirth(_state)) return;
            _audio?.PlaySfx("sfx_prestige", 1f);
            Refresh();
            _onChanged?.Invoke();
        }

        public void Refresh()
        {
            if (_rootObj == null) return;
            _stampsHeader.text = $"* {_state.luckyStamps} LUCKY STAMPS  (SHIFTS: {_state.shiftsCompleted}) *";

            foreach (var g in _gridNodes)
            {
                int lvl = _state.GetAlmanacLevel(g.def.id);
                bool prereqOk = string.IsNullOrEmpty(g.def.requires) || _state.GetAlmanacLevel(g.def.requires) > 0;
                bool maxed = lvl >= g.def.maxLevel;
                bool isSel = _selectedNode != null && _selectedNode.id == g.def.id;

                g.pipTxt.text = maxed ? "MAX" : (prereqOk ? $"{lvl}/{g.def.maxLevel}" : "LOCK");
                g.iconImg.color = prereqOk ? Color.white : new Color(0.25f, 0.25f, 0.28f, 0.7f);
                g.frameImg.color = isSel
                    ? UIStyleHelper.NeonGold
                    : (maxed ? new Color(0.45f, 0.88f, 0.52f) : (prereqOk ? new Color(0.95f, 0.92f, 0.82f) : new Color(0.68f, 0.64f, 0.58f)));
            }

            if (_selectedNode != null)
            {
                int lvl = _state.GetAlmanacLevel(_selectedNode.id);
                bool prereqOk = string.IsNullOrEmpty(_selectedNode.requires) || _state.GetAlmanacLevel(_selectedNode.requires) > 0;
                bool maxed = lvl >= _selectedNode.maxLevel;
                int cost = _selectedNode.baseCost + lvl * _selectedNode.costStep;

                _selTitle.text = _selectedNode.name.ToUpper();
                _selIconImg.sprite = UIStyleHelper.LoadArt(GetNodeIconKey(_selectedNode.id));
                _selLevel.text = $"LEVEL {lvl} / {_selectedNode.maxLevel}  ({(_selectedNode.branch).ToUpper()})";
                _selDesc.text = _selectedNode.desc;

                if (maxed)
                {
                    _buyNodeBtnTxt.text = "MAXED OUT!";
                    _buyNodeBtn.interactable = false;
                }
                else if (!prereqOk)
                {
                    _buyNodeBtnTxt.text = "UNLOCK NODE ABOVE";
                    _buyNodeBtn.interactable = false;
                }
                else
                {
                    _buyNodeBtnTxt.text = $"BUY  ({cost} STAMPS)";
                    _buyNodeBtn.interactable = _state.luckyStamps >= cost;
                }
            }

            int pend = _engine.GetPendingPrestigeStamps(_state);
            if (pend > 0)
            {
                _rebirthInfoText.text = $"SHIFT CHANGE: BANK +{pend} STAMPS!";
                _rebirthBtnText.text = $"REBIRTH (+{pend})";
                _rebirthBtn.interactable = true;
            }
            else
            {
                _rebirthInfoText.text = $"NEED {MoneyFmt.Format(_engine.Config.prestigeThreshold)} IN SHIFT TO REBIRTH";
                _rebirthBtnText.text = "LOCKED";
                _rebirthBtn.interactable = false;
            }
        }
    }
}
