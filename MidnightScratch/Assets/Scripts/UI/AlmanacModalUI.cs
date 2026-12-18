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

        private static string GetNodeIconKey(string id) => "alm_" + id;

        static readonly string[] Branches = { "Luck", "Automation", "Coin", "Mogul" };
        static readonly Color[] BranchCols = { Pal.Gold1, Pal.Teal1, Pal.Pink1, Pal.Lime0 };

        public void Build(Transform parent, ScratchEngine engine, GameStateData state, AudioManager audio, Action onChanged)
        {
            _engine = engine;
            _state = state;
            _audio = audio;
            _onChanged = onChanged;
            _selectedNode = _engine.Config.almanacNodes[0];

            var dim = UIStyleHelper.CreatePanel("AlmanacModal", parent, Pal.A(Pal.Ink, 0.93f));
            UIStyleHelper.Stretch(dim.rectTransform);
            dim.raycastTarget = true;
            _rootObj = dim.gameObject;

            // The open almanac (300x190 native). Pages: left x10..139, right x151..290, y4..166.
            var book = UIStyleHelper.Pix("Book", dim.transform, "ui_book_open");
            UIStyleHelper.Place(book.rectTransform, 90, 42, 300, 190, Anc.C);
            var bt = book.transform;

            // Stamp tag pinned above the book + close key.
            var tag = UIStyleHelper.Slice("StampsTag", dim.transform, "ui_paper");
            UIStyleHelper.Place(tag.rectTransform, 176, 22, 128, 22, Anc.C);
            var stampIco = UIStyleHelper.Pix("Ico", tag.transform, "ico_stamp");
            UIStyleHelper.PlaceIn(stampIco.rectTransform, 7, 5, 12, 12);
            _stampsHeader = UIStyleHelper.Label(tag.transform, "0 Lucky Stamps", 22, 4, 100, 12, 30, Pal.Ink);

            var closeBtn = UIStyleHelper.Btn("CloseBtn", dim.transform, "", "red", 20, Close);
            UIStyleHelper.Place(closeBtn.GetComponent<RectTransform>(), 374, 34, 22, 20, Anc.C);  // pinned over the book's top-right corner
            var x = UIStyleHelper.Pix("X", closeBtn.transform, "ico_cross");
            x.rectTransform.anchoredPosition = new Vector2(0, 1 * UIStyleHelper.PX);

            // ---- left page: skill map
            UIStyleHelper.Label(bt, "Almanac of Fortune", 20, 6, 112, 13, 40, Pal.Wood0, TextAlignmentOptions.Center);
            for (int col = 0; col < 4; col++)
            {
                float cx = 18 + col * 30;
                UIStyleHelper.Label(bt, Branches[col], cx - 4, 22, 34, 7, 20, BranchCols[col], TextAlignmentOptions.Center);

                var spine = UIStyleHelper.CreatePanel($"Spine_{col}", bt, Pal.Paper2);
                UIStyleHelper.PlaceIn(spine.rectTransform, cx + 12, 40, 2, 100);
                spine.raycastTarget = false;

                int row = 0;
                foreach (var node in _engine.Config.almanacNodes)
                {
                    if (node.branch != Branches[col]) continue;
                    float y = 31 + row * 33;
                    var tile = UIStyleHelper.CreateImage($"Node_{node.id}", bt, "ui_spot", false);
                    tile.type = Image.Type.Sliced;
                    UIStyleHelper.PlaceIn(tile.rectTransform, cx, y, 26, 24);
                    var btn = tile.gameObject.AddComponent<Button>();
                    btn.transition = Selectable.Transition.None;
                    var captured = node;
                    btn.onClick.AddListener(() => {
                        _selectedNode = captured;
                        _audio?.PlaySfx("sfx_spot_pop", 0.65f);
                        Refresh();
                    });

                    var ic = UIStyleHelper.Pix("Icon", tile.transform, GetNodeIconKey(node.id));
                    ic.rectTransform.anchoredPosition = Vector2.zero;

                    var pip = UIStyleHelper.Label(bt, "0/4", cx - 4, y + 24, 34, 8, 30, Pal.Paper3, TextAlignmentOptions.Center);
                    _gridNodes.Add(new GridNodeRefs { def = node, frameImg = tile, iconImg = ic, pipTxt = pip });
                    row++;
                }
            }

            // ---- right page: selected node
            _selTitle = UIStyleHelper.Label(bt, "Good Eye", 164, 6, 122, 13, 40, Pal.Ink, TextAlignmentOptions.Center);
            UIStyleHelper.AutoSize(_selTitle, 30, 40);

            var well = UIStyleHelper.Slice("EmblemWell", bt, "ui_inset_paper");
            UIStyleHelper.PlaceIn(well.rectTransform, 205, 25, 40, 40);
            _selIconImg = UIStyleHelper.Pix("SelIcon", well.transform, "alm_good_eye");
            _selIconImg.rectTransform.sizeDelta *= 2f;
            _selIconImg.rectTransform.anchoredPosition = Vector2.zero;

            _selLevel = UIStyleHelper.Label(bt, "Level 0/4", 164, 68, 122, 9, 30, Pal.Wood1, TextAlignmentOptions.Center);
            _selDesc = UIStyleHelper.Label(bt, "", 166, 79, 118, 44, 30, Pal.Ink2, TextAlignmentOptions.Top);
            _selDesc.textWrappingMode = TextWrappingModes.Normal;
            _selDesc.overflowMode = TextOverflowModes.Ellipsis;
            UIStyleHelper.AutoSize(_selDesc, 20, 30);

            _buyNodeBtn = UIStyleHelper.Btn("BuyNodeBtn", bt, "Buy", "lime", 30, () => TryBuyNode(_selectedNode));
            UIStyleHelper.PlaceIn(_buyNodeBtn.GetComponent<RectTransform>(), 172, 128, 106, 22);
            _buyNodeBtnTxt = _buyNodeBtn.GetComponentInChildren<TextMeshProUGUI>();

            // ---- shift change plate under the book
            var plate = UIStyleHelper.Slice("ShiftPlate", dim.transform, "ui_btn_ink");
            UIStyleHelper.Place(plate.rectTransform, 110, 234, 260, 24, Anc.C);
            _rebirthInfoText = UIStyleHelper.Label(plate.transform, "", 6, 4, 160, 12, 30, Pal.Grey5);
            UIStyleHelper.AutoSize(_rebirthInfoText, 20, 30);
            _rebirthBtn = UIStyleHelper.Btn("ShiftRebirthBtn", plate.transform, "Shift Change", "pink", 30, OnTriggerRebirth);
            UIStyleHelper.PlaceIn(_rebirthBtn.GetComponent<RectTransform>(), 168, 2, 88, 19);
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
            _stampsHeader.text = $"{_state.luckyStamps} Lucky Stamp{(_state.luckyStamps == 1 ? "" : "s")}";

            foreach (var g in _gridNodes)
            {
                int lvl = _state.GetAlmanacLevel(g.def.id);
                bool prereqOk = string.IsNullOrEmpty(g.def.requires) || _state.GetAlmanacLevel(g.def.requires) > 0;
                bool maxed = lvl >= g.def.maxLevel;
                bool isSel = _selectedNode != null && _selectedNode.id == g.def.id;

                g.frameImg.sprite = UIStyleHelper.LoadArt(isSel ? "ui_spot_win" : "ui_spot");
                g.iconImg.color = prereqOk ? Color.white : new Color(1f, 1f, 1f, 0.45f);
                g.pipTxt.text = maxed ? "Max" : (prereqOk ? $"{lvl}/{g.def.maxLevel}" : "");
                g.pipTxt.color = maxed ? Pal.Lime0 : (prereqOk ? Pal.Paper3 : Pal.Red1);
            }

            if (_selectedNode != null)
            {
                int lvl = _state.GetAlmanacLevel(_selectedNode.id);
                bool prereqOk = string.IsNullOrEmpty(_selectedNode.requires) || _state.GetAlmanacLevel(_selectedNode.requires) > 0;
                bool maxed = lvl >= _selectedNode.maxLevel;
                int cost = _selectedNode.baseCost + lvl * _selectedNode.costStep;

                _selTitle.text = _selectedNode.name;
                _selIconImg.sprite = UIStyleHelper.LoadArt(GetNodeIconKey(_selectedNode.id));
                _selLevel.text = $"Level {lvl}/{_selectedNode.maxLevel} - {_selectedNode.branch}";
                _selDesc.text = _selectedNode.desc;

                if (maxed) { _buyNodeBtnTxt.text = "Maxed out"; _buyNodeBtn.interactable = false; }
                else if (!prereqOk) { _buyNodeBtnTxt.text = "Unlock above"; _buyNodeBtn.interactable = false; }
                else
                {
                    _buyNodeBtnTxt.text = $"Buy - {cost} stamp{(cost == 1 ? "" : "s")}";
                    _buyNodeBtn.interactable = _state.luckyStamps >= cost;
                }
            }

            int pend = _engine.GetPendingPrestigeStamps(_state);
            if (pend > 0)
            {
                _rebirthInfoText.text = $"Shift change banks +{pend} stamps";
                _rebirthBtnText.text = $"Cash out +{pend}";
                _rebirthBtn.interactable = true;
            }
            else
            {
                _rebirthInfoText.text = $"Earn {MoneyFmt.Format(_engine.Config.prestigeThreshold)} this shift to cash out";
                _rebirthBtnText.text = "Locked";
                _rebirthBtn.interactable = false;
            }
        }
    }
}
