using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using XOPlayable.Core;
using XOPlayable.Visuals;

namespace XOPlayable.UI
{
    /// <summary>
    /// Streamlined Game Modes &amp; Puzzles modal with 2 clean tabs (zero duplication with Match Settings):
    /// - Tab 0 (Modes):   6 distinct rule variants (Classic Caro, Strict Caro, Infinite 3x3 Bolt,
    ///                    Gravity Drop 8x8, Chaos Minefield &amp; Portals, Gobblet Stack 4x4).
    ///                    Uses active Match Settings board size (10x10 or 15x15) for Classic/Strict
    ///                    and active opponent mode (Vs AI or 2 Players) from Match Settings.
    /// - Tab 1 (Puzzles): 6 Ad-Free tactical puzzle stages + 10x10 / 15x15 puzzle board size toggle.
    /// Includes a pinned bottom "How to Play" card explaining whichever mode or stage is selected.
    /// </summary>
    public sealed class XOModeSelectModal
    {
        private enum RulesCategoryTab
        {
            Modes = 0,
            Puzzles = 1
        }

        private sealed class RuleCardRefs
        {
            public Button btn;
            public Image bg;
            public Text titleTxt;
            public Text descTxt;
            public Image tagBg;
            public Text tagTxt;
            public string fixedTag;
            public string settingsTagSuffix;
            public string title;
            public string shortDescTemplate;
            public string fullGuideTemplate;
            public Sprite icon;
            public Color accent;
            public XOVariantRule variant;
            public int fixedSize;
            public bool usesSettingsBoardSize;
        }

        private sealed class PuzzleCardRefs
        {
            public Button btn;
            public Image bg;
            public Text titleTxt;
            public int stage;
            public string title;
            public string hint;
            public int maxMoves;
            public int rewardCoins;
            public Color accent;
        }

        private readonly Font _font;
        private readonly Action<string> _playSfx;
        private readonly Action<GameMode, XOVariantRule, int, AIDifficulty> _onApplySelection;

        public GameObject RootObj { get; private set; }
        public RectTransform CardRT { get; private set; }

        private readonly List<(Button btn, Image img, Text txt, RulesCategoryTab tab)> _categoryTabBtns = new List<(Button, Image, Text, RulesCategoryTab)>();
        private readonly List<(Button btn, Image img, Text txt, int size)> _puzzleSizeBtns = new List<(Button, Image, Text, int)>();
        private readonly List<RuleCardRefs> _modeCards = new List<RuleCardRefs>();
        private readonly List<PuzzleCardRefs> _puzzleStageCards = new List<PuzzleCardRefs>();

        private GameObject _puzzleSizeRowObj;
        private GameObject _modesScrollObj;
        private GameObject _puzzlesScrollObj;
        private Text _startBtnText;

        // Live bottom explanation card ("How to Play")
        private Image _detailCardBg;
        private Image _detailIconTileBg;
        private Image _detailIconImg;
        private Text _detailTitleText;
        private Text _detailBodyText;
        private XOScalePopper _detailPopper;

        private RulesCategoryTab _activeTab = RulesCategoryTab.Modes;
        private GameMode _selectedOpponentMode = GameMode.VsAI; // Remembered from Match Settings (VsAI or TwoPlayerLocal)
        private XOVariantRule _selectedVariant = XOVariantRule.ClassicCaro;
        private int _settingsBoardSize = 10; // Active 10x10 or 15x15 from Match Settings
        private AIDifficulty _pendingDifficulty = AIDifficulty.Normal;
        private int _pendingPuzzleStage = 1;
        private int _pendingPuzzleBoardSize = 10;

        public XOModeSelectModal(
            Font font,
            Action<string> playSfx,
            Action<GameMode, XOVariantRule, int, AIDifficulty> onApplySelection)
        {
            _font = font;
            _playSfx = playSfx;
            _onApplySelection = onApplySelection;
        }

        /// <summary>Builds the streamlined 2-tab (Modes / Puzzles) selection modal UI.</summary>
        public void Build(Transform canvasTransform)
        {
            RootObj = XOUIBuilder.CreateModalBackdrop("ModeSelectModal", canvasTransform, out RectTransform rt, () => { _playSfx?.Invoke("click"); RootObj.SetActive(false); });
            CardRT = rt;
            rt.sizeDelta = new Vector2(960f, 1340f);

            XOUIBuilder.CreateModalHeader(rt, _font, XOProceduralAssets.IconNewGame, "Game Modes & Puzzles", 36, () => { _playSfx?.Invoke("click"); RootObj.SetActive(false); }, XOUIColors.Emerald600);

            BuildCategoryTabsRow(rt);
            BuildPuzzleSizeToggleRow(rt);
            BuildModesList(rt);
            BuildPuzzlesList(rt);
            BuildHowToPlayDetailPanel(rt);

            Button startBtn = XOUIBuilder.CreateModernIconButton(rt, _font, XOProceduralAssets.IconNewGame, "Start Match", new Vector2(948f, 98f), XOProceduralAssets.ColMint, XOProceduralAssets.ColInk, 36);
            _startBtnText = startBtn.GetComponentInChildren<Text>();
            XOUIBuilder.AttachButtonIconPulse(startBtn, 6f);
            RectTransform sRT = startBtn.GetComponent<RectTransform>();
            sRT.anchorMin = new Vector2(0f, 0f);
            sRT.anchorMax = new Vector2(1f, 0f);
            sRT.pivot = new Vector2(0.5f, 0f);
            sRT.offsetMin = new Vector2(24f, 22f);
            sRT.offsetMax = new Vector2(-24f, 120f);
            startBtn.onClick.AddListener(OnStartClicked);

            RootObj.SetActive(false);
        }

        private void BuildCategoryTabsRow(RectTransform cardRT)
        {
            GameObject tray = XOUIBuilder.CreateUIObject("CategoryTabsTray", cardRT);
            RectTransform trayRT = tray.GetComponent<RectTransform>();
            trayRT.anchorMin = new Vector2(0f, 1f);
            trayRT.anchorMax = new Vector2(1f, 1f);
            trayRT.pivot = new Vector2(0.5f, 1f);
            trayRT.offsetMin = new Vector2(24f, -206f);
            trayRT.offsetMax = new Vector2(-24f, -118f);
            Image trayImg = tray.AddComponent<Image>();
            trayImg.sprite = XOProceduralAssets.ModalTraySprite;
            trayImg.type = Image.Type.Sliced;
            trayImg.color = XOUIBuilder.ModalTrayMist;
            trayImg.raycastTarget = false;

            HorizontalLayoutGroup hlg = tray.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(6, 6, 6, 6);
            hlg.spacing = 8f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            AddCategoryTab(trayRT, "Modes", RulesCategoryTab.Modes);
            AddCategoryTab(trayRT, "Puzzles", RulesCategoryTab.Puzzles);
        }

        private void AddCategoryTab(RectTransform parent, string label, RulesCategoryTab tab)
        {
            Button btn = XOUIBuilder.Create3DButton(parent, _font, label, new Vector2(440f, 76f), Color.white, XOProceduralAssets.ColInk, 33);
            btn.GetComponent<Image>().sprite = XOProceduralAssets.ModalSoftCardSprite;
            btn.onClick.AddListener(() =>
            {
                bool changed = _activeTab != tab;
                _playSfx?.Invoke("click");
                _activeTab = tab;
                RefreshUI(popDetail: true);
                if (changed && RootObj != null && RootObj.activeInHierarchy)
                    RootObj.GetComponent<XOModalTracker>()?.ReplayListCascade();
            });
            _categoryTabBtns.Add((btn, btn.GetComponent<Image>(), btn.GetComponentInChildren<Text>(), tab));
        }

        private void BuildPuzzleSizeToggleRow(RectTransform cardRT)
        {
            _puzzleSizeRowObj = XOUIBuilder.CreateUIObject("PuzzleSizeToggleTray", cardRT);
            RectTransform pzRT = _puzzleSizeRowObj.GetComponent<RectTransform>();
            pzRT.anchorMin = new Vector2(0.5f, 1f);
            pzRT.anchorMax = new Vector2(0.5f, 1f);
            pzRT.pivot = new Vector2(0.5f, 1f);
            pzRT.anchoredPosition = new Vector2(0f, -216f);
            pzRT.sizeDelta = new Vector2(660f, 72f);
            Image pzBg = _puzzleSizeRowObj.AddComponent<Image>();
            pzBg.sprite = XOProceduralAssets.ModalTraySprite;
            pzBg.type = Image.Type.Sliced;
            pzBg.color = XOUIBuilder.ModalTrayMist;
            pzBg.raycastTarget = false;

            HorizontalLayoutGroup phlg = _puzzleSizeRowObj.AddComponent<HorizontalLayoutGroup>();
            phlg.padding = new RectOffset(6, 6, 6, 6);
            phlg.spacing = 8f;
            phlg.childControlWidth = true;
            phlg.childControlHeight = true;
            phlg.childForceExpandWidth = true;
            phlg.childForceExpandHeight = true;

            AddPuzzleSizeBtn(pzRT, "Compact 10×10", 10);
            AddPuzzleSizeBtn(pzRT, "Standard 15×15", 15);
        }

        private void AddPuzzleSizeBtn(RectTransform parent, string label, int size)
        {
            Button btn = XOUIBuilder.Create3DButton(parent, _font, label, new Vector2(320f, 60f), Color.white, XOProceduralAssets.ColInk, 28);
            btn.GetComponent<Image>().sprite = XOProceduralAssets.ModalSoftCardSprite;
            btn.onClick.AddListener(() =>
            {
                _playSfx?.Invoke("click");
                _pendingPuzzleBoardSize = size;
                RefreshUI(popDetail: true);
            });
            _puzzleSizeBtns.Add((btn, btn.GetComponent<Image>(), btn.GetComponentInChildren<Text>(), size));
        }

        private void BuildModesList(RectTransform cardRT)
        {
            XOUIBuilder.CreateModalScrollView("ModesScroll", cardRT, out RectTransform listRT, out _modesScrollObj);
            // Reclaim vertical space cleanly right below the 2 primary tabs (no duplicate opponent toggle row).
            ConfigureListScrollRect(_modesScrollObj, listRT, topOffset: -218f);

            AddRuleCard(
                listRT,
                XOProceduralAssets.IconSwords, XOProceduralAssets.ColMint,
                "Classic Caro",
                "Pure competitive 5-in-a-row Gomoku on a {SIZE} board",
                "Goal: Connect 5 pieces horizontally, vertically, or diagonally on your {SIZE} grid (change 10×10 / 15×15 in Match Settings).",
                fixedTag: null,
                settingsTagSuffix: "5-in-row",
                variant: XOVariantRule.ClassicCaro,
                fixedSize: 10,
                usesSettingsBoardSize: true);

            AddRuleCard(
                listRT,
                XOProceduralAssets.IconShield, XOProceduralAssets.ColCoral,
                "Strict Caro",
                "5-in-a-row blocked on BOTH ends does NOT win ({SIZE})",
                "Goal: Connect 5 with at least ONE open end on your {SIZE} grid! An exact 5 trapped by opponent pieces on both sides does not win (Vietnamese Caro rule).",
                fixedTag: null,
                settingsTagSuffix: "Open 5",
                variant: XOVariantRule.StrictCaro,
                fixedSize: 10,
                usesSettingsBoardSize: true);

            AddRuleCard(
                listRT,
                XOProceduralAssets.IconSwap, XOUIColors.Amber400,
                "Infinite 3×3 Bolt",
                "Max 3 pieces per player · oldest piece vanishes!",
                "Goal: Align 3 in a row. Only 3 pieces per player can stay on the board: placing a 4th removes your oldest piece (marked FADE) - zero draws!",
                fixedTag: "Max 3",
                settingsTagSuffix: null,
                variant: XOVariantRule.Infinite3x3,
                fixedSize: 3,
                usesSettingsBoardSize: false);

            AddRuleCard(
                listRT,
                XOProceduralAssets.IconNewGame, XOUIColors.Violet500,
                "Gravity Drop 8×8",
                "Pieces drop to the bottom-most empty row · Connect 4",
                "Goal: Connect 4 in a row. Tap any column and your piece falls to the lowest open row - build vertical & diagonal traps!",
                fixedTag: "Connect 4",
                settingsTagSuffix: null,
                variant: XOVariantRule.GravityDrop,
                fixedSize: 8,
                usesSettingsBoardSize: false);

            AddRuleCard(
                listRT,
                XOProceduralAssets.IconBomb, XOUIColors.Orange500,
                "Chaos Minefield & Portals",
                "Hidden Mines, Warp Portals, Gold & Lightning tiles",
                "Goal: Connect 5 amid wild board tiles! Mines blast neighbors, Warp Portals clone a twin piece, Lightning grants +1 extra turn, Gold pays +20c.",
                fixedTag: "Chaos 5",
                settingsTagSuffix: null,
                variant: XOVariantRule.ChaosMinefield,
                fixedSize: 10,
                usesSettingsBoardSize: false);

            AddRuleCard(
                listRT,
                XOProceduralAssets.IconCrown, XOUIColors.Purple500,
                "Gobblet Stack 4×4",
                "Eat smaller enemy pieces (Lv.1 -> Lv.3) · Connect 4",
                "Goal: Connect 4 on a 4×4 board. Place on empty squares OR gobble a smaller enemy piece (3 Gobbles per match, upgrading up to Lv.3)!",
                fixedTag: "Stack 4",
                settingsTagSuffix: null,
                variant: XOVariantRule.GobbletStack,
                fixedSize: 4,
                usesSettingsBoardSize: false);
        }

        private void BuildPuzzlesList(RectTransform cardRT)
        {
            XOUIBuilder.CreateModalScrollView("PuzzlesScroll", cardRT, out RectTransform listRT, out _puzzlesScrollObj);
            ConfigureListScrollRect(_puzzlesScrollObj, listRT, topOffset: -300f);

            for (int st = 1; st <= 6; st++)
            {
                XOPuzzleStage preview = XOPuzzleCatalog.GenerateStage(st, 15);
                AddPuzzleStageCard(listRT, st, preview);
            }
        }

        private static void ConfigureListScrollRect(GameObject scrollObj, RectTransform listRT, float topOffset)
        {
            RectTransform sRT = scrollObj.GetComponent<RectTransform>();
            sRT.offsetMin = new Vector2(22f, 322f);
            sRT.offsetMax = new Vector2(-22f, topOffset);

            VerticalLayoutGroup vlg = listRT.GetComponent<VerticalLayoutGroup>();
            if (vlg != null)
            {
                vlg.spacing = 14f;
                vlg.padding = new RectOffset(6, 6, 6, 12);
            }
        }

        private void AddRuleCard(
            RectTransform parent,
            Sprite icon,
            Color badgeColor,
            string title,
            string shortDescTemplate,
            string fullGuideTemplate,
            string fixedTag,
            string settingsTagSuffix,
            XOVariantRule variant,
            int fixedSize,
            bool usesSettingsBoardSize)
        {
            Button btn = XOUIBuilder.Create3DButton(parent, _font, "", new Vector2(920f, 186f), Color.white, XOProceduralAssets.ColInk, 26);
            btn.GetComponent<Image>().sprite = XOProceduralAssets.ModalSoftCardSprite;
            LayoutElement le = btn.gameObject.AddComponent<LayoutElement>();
            le.minHeight = 186f;
            le.preferredHeight = 186f;

            RectTransform rt = btn.GetComponent<RectTransform>();

            GameObject badge = XOUIBuilder.CreateUIObject("RuleBadge", rt);
            RectTransform bRT = badge.GetComponent<RectTransform>();
            bRT.SetAnchor(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f));
            bRT.anchoredPosition = new Vector2(20f, 4f);
            bRT.sizeDelta = new Vector2(106f, 106f);
            Image bImg = badge.AddComponent<Image>();
            bImg.sprite = XOProceduralAssets.Button3DSprite;
            bImg.type = Image.Type.Sliced;
            bImg.color = Color.Lerp(badgeColor, Color.white, 0.22f);
            bImg.raycastTarget = false;
            XOUIBuilder.CreateIconImage(bRT, icon, new Vector2(0.5f, 0.5f), new Vector2(0f, 3f), new Vector2(70f, 70f));

            // Height = 186px. Title: -14..-76 (62px), Desc: -84..-170 (86px) -> 8px guaranteed gap!
            Text tTitle = XOUIBuilder.CreateText(rt, _font, title, 38, FontStyle.Bold, TextAnchor.MiddleLeft);
            tTitle.resizeTextForBestFit = true;
            tTitle.resizeTextMinSize = 24;
            tTitle.resizeTextMaxSize = 38;
            tTitle.rectTransform.offsetMin = new Vector2(144f, 110f);
            tTitle.rectTransform.offsetMax = new Vector2(-224f, -14f);

            Text tDesc = XOUIBuilder.CreateText(rt, _font, shortDescTemplate, 30, FontStyle.Normal, TextAnchor.UpperLeft);
            tDesc.color = XOUIColors.Slate700;
            tDesc.resizeTextForBestFit = true;
            tDesc.resizeTextMinSize = 21;
            tDesc.resizeTextMaxSize = 30;
            tDesc.rectTransform.offsetMin = new Vector2(144f, 16f);
            tDesc.rectTransform.offsetMax = new Vector2(-224f, -84f);

            GameObject tagObj = XOUIBuilder.CreateUIObject("RuleTag", rt);
            RectTransform tagRT = tagObj.GetComponent<RectTransform>();
            tagRT.SetAnchor(new Vector2(1f, 0.5f), new Vector2(1f, 0.5f));
            tagRT.anchoredPosition = new Vector2(-18f, 4f);
            tagRT.sizeDelta = new Vector2(194f, 64f);
            Image tagImg = tagObj.AddComponent<Image>();
            tagImg.sprite = XOProceduralAssets.PillSprite;
            tagImg.type = Image.Type.Sliced;
            tagImg.color = XOUIColors.Slate100;
            tagImg.raycastTarget = false;
            Text tagTxt = XOUIBuilder.CreateText(tagRT, _font, fixedTag ?? settingsTagSuffix, 25, FontStyle.Bold, TextAnchor.MiddleCenter);
            tagTxt.resizeTextForBestFit = true;
            tagTxt.resizeTextMinSize = 17;
            tagTxt.resizeTextMaxSize = 25;
            tagTxt.color = XOUIColors.Slate700;
            tagTxt.rectTransform.offsetMin = new Vector2(8f, 4f);
            tagTxt.rectTransform.offsetMax = new Vector2(-8f, -4f);

            btn.onClick.AddListener(() =>
            {
                _playSfx?.Invoke("click");
                _selectedVariant = variant;
                RefreshUI(popDetail: true);
            });

            _modeCards.Add(new RuleCardRefs
            {
                btn = btn,
                bg = btn.GetComponent<Image>(),
                titleTxt = tTitle,
                descTxt = tDesc,
                tagBg = tagImg,
                tagTxt = tagTxt,
                fixedTag = fixedTag,
                settingsTagSuffix = settingsTagSuffix,
                title = title,
                shortDescTemplate = shortDescTemplate,
                fullGuideTemplate = fullGuideTemplate,
                icon = icon,
                accent = badgeColor,
                variant = variant,
                fixedSize = fixedSize,
                usesSettingsBoardSize = usesSettingsBoardSize
            });
        }

        private static readonly Color[] PuzzleStagePalette =
        {
            XOUIColors.Sky400,
            XOProceduralAssets.ColMint,
            XOUIColors.Amber400,
            XOUIColors.Orange500,
            XOUIColors.Violet500,
            XOUIColors.Rose400
        };

        private void AddPuzzleStageCard(RectTransform parent, int stageNum, XOPuzzleStage stageData)
        {
            Button btn = XOUIBuilder.Create3DButton(parent, _font, "", new Vector2(920f, 182f), Color.white, XOProceduralAssets.ColInk, 26);
            btn.GetComponent<Image>().sprite = XOProceduralAssets.ModalSoftCardSprite;
            LayoutElement le = btn.gameObject.AddComponent<LayoutElement>();
            le.minHeight = 182f;
            le.preferredHeight = 182f;

            RectTransform rt = btn.GetComponent<RectTransform>();
            Color accent = PuzzleStagePalette[(stageNum - 1) % PuzzleStagePalette.Length];

            GameObject numBadge = XOUIBuilder.CreateUIObject("StageBadge", rt);
            RectTransform nRT = numBadge.GetComponent<RectTransform>();
            nRT.SetAnchor(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f));
            nRT.anchoredPosition = new Vector2(20f, 4f);
            nRT.sizeDelta = new Vector2(98f, 98f);
            Image nImg = numBadge.AddComponent<Image>();
            nImg.sprite = XOProceduralAssets.Button3DSprite;
            nImg.type = Image.Type.Sliced;
            nImg.color = accent;
            nImg.raycastTarget = false;

            Text nTxt = XOUIBuilder.CreateText(nRT, _font, $"#{stageNum}", 38, FontStyle.Bold, TextAnchor.MiddleCenter);
            nTxt.color = Color.white;
            Shadow nOutline = nTxt.gameObject.AddComponent<Shadow>();
            nOutline.effectColor = new Color(0.08f, 0.12f, 0.24f, 0.45f);
            nOutline.effectDistance = new Vector2(0f, -2f);

            // Height = 182px. Title: -14..-76 (62px), Desc: -84..-166 (82px) -> 8px guaranteed gap!
            Text tTitle = XOUIBuilder.CreateText(rt, _font, stageData.title, 36, FontStyle.Bold, TextAnchor.MiddleLeft);
            tTitle.resizeTextForBestFit = true;
            tTitle.resizeTextMinSize = 25;
            tTitle.resizeTextMaxSize = 36;
            tTitle.rectTransform.offsetMin = new Vector2(138f, 106f);
            tTitle.rectTransform.offsetMax = new Vector2(-232f, -14f);

            Text tDesc = XOUIBuilder.CreateText(rt, _font, stageData.objectiveHint, 29, FontStyle.Normal, TextAnchor.UpperLeft);
            tDesc.color = XOUIColors.Slate700;
            tDesc.resizeTextForBestFit = true;
            tDesc.resizeTextMinSize = 21;
            tDesc.resizeTextMaxSize = 29;
            tDesc.rectTransform.offsetMin = new Vector2(138f, 16f);
            tDesc.rectTransform.offsetMax = new Vector2(-232f, -84f);

            GameObject rewPill = XOUIBuilder.CreateUIObject("RewardPill", rt);
            RectTransform rpRT = rewPill.GetComponent<RectTransform>();
            rpRT.SetAnchor(new Vector2(1f, 0.5f), new Vector2(1f, 0.5f));
            rpRT.anchoredPosition = new Vector2(-18f, 4f);
            rpRT.sizeDelta = new Vector2(204f, 92f);
            Image rpImg = rewPill.AddComponent<Image>();
            rpImg.sprite = XOProceduralAssets.PillSprite;
            rpImg.type = Image.Type.Sliced;
            rpImg.color = XOUIColors.Amber100;
            rpImg.raycastTarget = false;

            Text tBadge = XOUIBuilder.CreateText(rpRT, _font, $"{stageData.maxPlayerMoves} moves\n+{stageData.rewardCoins}c", 28, FontStyle.Bold, TextAnchor.MiddleCenter);
            tBadge.color = XOUIColors.Amber700;
            tBadge.resizeTextForBestFit = true;
            tBadge.resizeTextMinSize = 18;
            tBadge.resizeTextMaxSize = 28;
            tBadge.rectTransform.offsetMin = new Vector2(8f, 6f);
            tBadge.rectTransform.offsetMax = new Vector2(-8f, -6f);

            int capturedStage = stageNum;
            btn.onClick.AddListener(() =>
            {
                _playSfx?.Invoke("click");
                _pendingPuzzleStage = capturedStage;
                RefreshUI(popDetail: true);
            });

            _puzzleStageCards.Add(new PuzzleCardRefs
            {
                btn = btn,
                bg = btn.GetComponent<Image>(),
                titleTxt = tTitle,
                stage = stageNum,
                title = stageData.title,
                hint = stageData.objectiveHint,
                maxMoves = stageData.maxPlayerMoves,
                rewardCoins = stageData.rewardCoins,
                accent = accent
            });
        }

        private void BuildHowToPlayDetailPanel(RectTransform cardRT)
        {
            GameObject box = XOUIBuilder.CreateUIObject("RuleHowToPlayCard", cardRT);
            RectTransform rt = box.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.offsetMin = new Vector2(24f, 128f);
            rt.offsetMax = new Vector2(-24f, 312f);

            _detailCardBg = box.AddComponent<Image>();
            _detailCardBg.sprite = XOProceduralAssets.ModalSoftCardSprite;
            _detailCardBg.type = Image.Type.Sliced;
            _detailCardBg.color = XOUIColors.Sky50;
            _detailCardBg.raycastTarget = false;
            _detailPopper = box.AddComponent<XOScalePopper>();

            GameObject iconTile = XOUIBuilder.CreateUIObject("DetailIconTile", rt);
            RectTransform itRT = iconTile.GetComponent<RectTransform>();
            itRT.SetAnchor(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f));
            itRT.anchoredPosition = new Vector2(20f, 2f);
            itRT.sizeDelta = new Vector2(92f, 92f);
            _detailIconTileBg = iconTile.AddComponent<Image>();
            _detailIconTileBg.sprite = XOProceduralAssets.Button3DSprite;
            _detailIconTileBg.type = Image.Type.Sliced;
            _detailIconTileBg.color = XOProceduralAssets.ColSky;
            _detailIconTileBg.raycastTarget = false;
            _detailIconImg = XOUIBuilder.CreateIconImage(itRT, XOProceduralAssets.IconHint, new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), new Vector2(60f, 60f));

            // Height = 184px. Title: -10..-66 (56px), Body: -68..-172 (104px) -> zero overlap!
            _detailTitleText = XOUIBuilder.CreateText(rt, _font, "How to Play · Classic Caro", 32, FontStyle.Bold, TextAnchor.MiddleLeft);
            _detailTitleText.color = XOProceduralAssets.ColInk;
            _detailTitleText.resizeTextForBestFit = true;
            _detailTitleText.resizeTextMinSize = 22;
            _detailTitleText.resizeTextMaxSize = 32;
            _detailTitleText.rectTransform.offsetMin = new Vector2(130f, 118f);
            _detailTitleText.rectTransform.offsetMax = new Vector2(-22f, -10f);

            _detailBodyText = XOUIBuilder.CreateText(rt, _font, "", 28, FontStyle.Normal, TextAnchor.UpperLeft);
            _detailBodyText.color = XOUIColors.Slate800;
            _detailBodyText.resizeTextForBestFit = true;
            _detailBodyText.resizeTextMinSize = 20;
            _detailBodyText.resizeTextMaxSize = 28;
            _detailBodyText.rectTransform.offsetMin = new Vector2(130f, 12f);
            _detailBodyText.rectTransform.offsetMax = new Vector2(-22f, -68f);
        }

        private int GetEffectiveBoardSize(RuleCardRefs card)
            => card.usesSettingsBoardSize ? _settingsBoardSize : card.fixedSize;

        private string FormatCardBadge(RuleCardRefs card)
            => card.usesSettingsBoardSize
                ? $"{_settingsBoardSize}×{_settingsBoardSize} · {card.settingsTagSuffix}"
                : card.fixedTag;

        private void OnStartClicked()
        {
            _playSfx?.Invoke("click");
            RootObj.SetActive(false);

            if (_activeTab == RulesCategoryTab.Puzzles)
            {
                XOProgressionSystem.CurrentPuzzleStage = _pendingPuzzleStage;
                _onApplySelection?.Invoke(GameMode.PuzzleStage, XOVariantRule.ClassicCaro, _pendingPuzzleBoardSize, _pendingDifficulty);
                return;
            }

            RuleCardRefs selected = FindSelectedRuleCard();
            int targetSize = selected != null ? GetEffectiveBoardSize(selected) : _settingsBoardSize;
            _onApplySelection?.Invoke(_selectedOpponentMode, _selectedVariant, targetSize, _pendingDifficulty);
        }

        public void Open(GameMode mode, XOVariantRule variant, int boardSize, AIDifficulty difficulty)
        {
            _playSfx?.Invoke("click");
            _pendingDifficulty = difficulty;
            _pendingPuzzleStage = Mathf.Clamp(((XOProgressionSystem.CurrentPuzzleStage - 1) % 6) + 1, 1, 6);

            // Preserve active Settings board size (10x10 or 15x15) even when switching away from fixed-size variants (3x3, 4x4, 8x8).
            if (boardSize == 10 || boardSize == 15)
            {
                _settingsBoardSize = boardSize;
            }
            _pendingPuzzleBoardSize = _settingsBoardSize;

            // Remember Vs AI or 2 Players from Match Settings (default Vs AI when entering from Puzzle/Tower).
            _selectedOpponentMode = (mode == GameMode.TwoPlayerLocal) ? GameMode.TwoPlayerLocal : GameMode.VsAI;

            if (mode == GameMode.PuzzleStage)
            {
                _activeTab = RulesCategoryTab.Puzzles;
            }
            else
            {
                _activeTab = RulesCategoryTab.Modes;
                _selectedVariant = variant;
            }

            RefreshUI(popDetail: false);
            RootObj.transform.SetAsLastSibling();
            RootObj.SetActive(true);
        }

        private RuleCardRefs FindSelectedRuleCard()
        {
            for (int i = 0; i < _modeCards.Count; i++)
            {
                if (_modeCards[i].variant == _selectedVariant) return _modeCards[i];
            }
            return _modeCards.Count > 0 ? _modeCards[0] : null;
        }

        private void RefreshUI(bool popDetail)
        {
            bool isPuzzle = _activeTab == RulesCategoryTab.Puzzles;

            if (_puzzleSizeRowObj != null) _puzzleSizeRowObj.SetActive(isPuzzle);
            if (_modesScrollObj != null) _modesScrollObj.SetActive(!isPuzzle);
            if (_puzzlesScrollObj != null) _puzzlesScrollObj.SetActive(isPuzzle);

            foreach (var t in _categoryTabBtns)
            {
                bool active = t.tab == _activeTab;
                t.img.color = active ? XOProceduralAssets.ColSky : Color.white;
                if (t.txt != null) t.txt.color = active ? Color.white : XOProceduralAssets.ColInk;
            }

            foreach (var ps in _puzzleSizeBtns)
            {
                bool active = ps.size == _pendingPuzzleBoardSize;
                ps.img.color = active ? XOProceduralAssets.ColLilac : Color.white;
                if (ps.txt != null) ps.txt.color = active ? Color.white : XOProceduralAssets.ColInk;
            }

            string sizeLabel = $"{_settingsBoardSize}×{_settingsBoardSize}";
            RuleCardRefs selectedRule = null;
            for (int i = 0; i < _modeCards.Count; i++)
            {
                RuleCardRefs c = _modeCards[i];
                bool active = c.variant == _selectedVariant;
                if (active) selectedRule = c;
                c.bg.color = active ? XOUIColors.Emerald50 : Color.white;
                if (c.titleTxt != null) c.titleTxt.color = active ? XOUIColors.Emerald700 : XOProceduralAssets.ColInk;
                if (c.descTxt != null) c.descTxt.text = c.shortDescTemplate.Replace("{SIZE}", sizeLabel);
                if (c.tagBg != null) c.tagBg.color = active ? XOProceduralAssets.ColMint : XOUIColors.Slate100;
                if (c.tagTxt != null)
                {
                    c.tagTxt.text = active ? "Selected" : FormatCardBadge(c);
                    c.tagTxt.color = active ? XOProceduralAssets.ColInk : XOUIColors.Slate700;
                }
            }
            if (selectedRule == null && _modeCards.Count > 0) selectedRule = _modeCards[0];

            PuzzleCardRefs selectedPuzzle = null;
            foreach (PuzzleCardRefs st in _puzzleStageCards)
            {
                bool active = st.stage == _pendingPuzzleStage;
                if (active) selectedPuzzle = st;
                st.bg.color = active ? XOUIColors.Emerald50 : Color.white;
                if (st.titleTxt != null) st.titleTxt.color = active ? XOUIColors.Emerald700 : XOProceduralAssets.ColInk;
            }

            if (_startBtnText != null)
            {
                _startBtnText.text = isPuzzle ? $"Start Puzzle #{_pendingPuzzleStage}" : "Start Match";
            }

            UpdateHowToPlayPanel(isPuzzle ? null : selectedRule, isPuzzle ? selectedPuzzle : null, popDetail);
        }

        private void UpdateHowToPlayPanel(RuleCardRefs ruleCard, PuzzleCardRefs puzzleCard, bool popDetail)
        {
            if (_detailTitleText == null || _detailBodyText == null) return;

            if (puzzleCard != null)
            {
                if (_detailCardBg != null) _detailCardBg.color = XOUIColors.Amber50;
                if (_detailIconTileBg != null) _detailIconTileBg.color = puzzleCard.accent;
                if (_detailIconImg != null) _detailIconImg.sprite = XOProceduralAssets.IconHint;
                _detailTitleText.text = $"How to Play · {puzzleCard.title} ({_pendingPuzzleBoardSize}×{_pendingPuzzleBoardSize})";
                _detailBodyText.text = $"Win in {puzzleCard.maxMoves} moves vs Hard AI (+{puzzleCard.rewardCoins}c). Tip: {puzzleCard.hint}. 100% Ad-Free · Free Hint & Retry!";
            }
            else if (ruleCard != null)
            {
                if (_detailCardBg != null) _detailCardBg.color = Color.Lerp(ruleCard.accent, Color.white, 0.86f);
                if (_detailIconTileBg != null) _detailIconTileBg.color = Color.Lerp(ruleCard.accent, Color.white, 0.20f);
                if (_detailIconImg != null) _detailIconImg.sprite = ruleCard.icon;
                string oppLabel = (_selectedOpponentMode == GameMode.TwoPlayerLocal) ? "2 Players" : "Vs AI";
                string sizeLabel = $"{_settingsBoardSize}×{_settingsBoardSize}";
                string titleWithSize = ruleCard.usesSettingsBoardSize ? $"{ruleCard.title} {sizeLabel}" : ruleCard.title;
                _detailTitleText.text = $"How to Play · {titleWithSize} · {oppLabel}";
                _detailBodyText.text = ruleCard.fullGuideTemplate.Replace("{SIZE}", sizeLabel);
            }

            if (popDetail && RootObj != null && RootObj.activeInHierarchy)
            {
                _detailPopper?.TriggerPop(1.045f, 0.22f);
            }
        }
    }
}
