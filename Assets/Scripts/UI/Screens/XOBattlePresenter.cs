using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using XOPlayable.Core;
using XOPlayable.Visuals;

namespace XOPlayable.UI
{
    /// <summary>
    /// Builds and updates the active Battle screen: Player/AI scoreboard, turn timer bar,
    /// roguelike Relic strip, responsive NxN board grid of <see cref="XOCellView"/> tiles,
    /// status callout banner, and 6-button Tactical Action Deck.
    /// </summary>
    public sealed class XOBattlePresenter
    {
        private readonly Font _font;
        private readonly XOGameStateStore _store;
        private readonly XOCaroEngine _engine;

        public GameObject RootObj { get; private set; }
        public RectTransform RootRT { get; private set; }

        public RectTransform BoardOuterFrameRT { get; private set; }
        public RectTransform BoardGridContainerRT { get; private set; }
        public Image BoardOuterFrameImg { get; private set; }
        public Image StatusBannerImg { get; private set; }
        public Text StatusBannerText { get; private set; }

        // Everything lives in a nominal-size frame (1080x1920 portrait, 1920x1080 landscape) placed with top-left
        // pixel coordinates and scaled to fit the viewport, like the lobby.
        private RectTransform _frameRT;
        private Vector2 _frameSize = new Vector2(1080f, 1920f);
        private RectTransform _backBtnRT;
        private RectTransform _resetBtnRT;
        private RectTransform _playerXRT;
        private RectTransform _playerORT;
        private RectTransform _rulesChipRT;
        private RectTransform _settingsBtnRT;
        private GameObject _settingsBtnObj;
        private RectTransform _turnBannerRT;
        private RectTransform _relicBarRT;
        private readonly RectTransform[] _primaryDockRTs = new RectTransform[3];
        private GameObject _powersDrawerObj;
        private RectTransform _powersDrawerRT;
        private Image _powersBtnBg;
        private Image _powersBtnIcon;
        private Text _powersBtnLabel;
        private XOPulseAnim _powersBtnPulse;
        private Text _powersBadgeText;
        private Image _powersBadgeBg;
        private GridLayoutGroup _boardGridLayout;

        private Text _playerXLabelText;
        private Text _playerXScoreText;
        private Text _playerOLabelText;
        private Text _playerOScoreText;
        private GameObject _playerXHpBarObj;
        private Image _playerXHpFillImg;
        private GameObject _playerXShieldPillObj;
        private Text _playerXShieldText;
        private GameObject _bossOHpBarObj;
        private Image _bossOHpFillImg;
        private Image _turnTimerFillImg;
        private GameObject _turnCounterObj;
        private Text _turnCounterText;
        private Image _playerXCardBg;
        private Image _playerOCardBg;
        private Image _playerXIconImg;
        private Image _playerOIconImg;

        private sealed class SkillTileVisual
        {
            public ActiveSkillTargeting targetingMode;
            public string defaultLabel;
            public Color defaultBg;
            public Color defaultTxt;
            public Image bg;
            public Text label;
            public XOPulseAnim iconPulse;
        }

        private Text _hintBadgeText;
        private Image _hintBadgeBg;
        private Text _undoBadgeText;
        private Image _undoBadgeBg;
        private Text _bombBadgeText;
        private Image _bombBadgeBg;
        private Text _freezeBadgeText;
        private Image _freezeBadgeBg;
        private Text _swapBadgeText;
        private Image _swapBadgeBg;
        private readonly List<SkillTileVisual> _targetingSkillVisuals = new List<SkillTileVisual>();
        private Button _modeQuickBtn;
        private Text _modeQuickBtnText;

        private GameObject _relicBarObj;
        private Transform _relicIconsContainer;
        private readonly Dictionary<CaroRelicType, RectTransform> _relicChipRTs = new Dictionary<CaroRelicType, RectTransform>();
        private readonly List<XOCellView> _cellViews = new List<XOCellView>();
        private int _currentGridSize;
        private GameMode _lastMode;
        private bool _lastIsLandscape;

        private Text _settingsBtnText;
        private LayoutElement _settingsBtnIconLE;
        private LayoutElement _settingsBtnTextLE;
        private RectTransform _settingsRowRT;
        private HorizontalLayoutGroup _settingsRowHlg;
        private Image _resetBtnBg;
        private Text _resetBtnText;
        private LayoutElement _resetBtnIconLE;
        private LayoutElement _resetBtnTextLE;
        private RectTransform _resetRowRT;
        private HorizontalLayoutGroup _resetRowHlg;
        private RectTransform _turnCounterRT;
        private readonly RectTransform[] _primaryDockIconRTs = new RectTransform[3];
        private readonly Text[] _primaryDockLabels = new Text[3];
        private readonly RectTransform[] _primaryDockBadgeRTs = new RectTransform[3];
        private readonly List<Text> _skillLabels = new List<Text>();
        private readonly List<RectTransform> _skillIconRTs = new List<RectTransform>();
        private readonly List<Text> _skillBadgeTexts = new List<Text>();
        private readonly List<RectTransform> _skillBadgeRTs = new List<RectTransform>();

        private XOBoardDragAimHandler _dragAimHandler;
        private GameObject _confirmBarObj;
        private RectTransform _confirmBarRT;
        private Image _confirmBtnIcon;
        private Text _confirmBtnText;
        private Text _cancelBtnText;
        private GameObject _aimLoupeObj;
        private RectTransform _aimLoupeRT;
        private Text _loupeCoordText;
        private readonly Image[] _loupeCellBgs = new Image[9];
        private readonly Image[] _loupeCellPieces = new Image[9];
        private Image _loupeCenterRing;

        public bool IsLandscapeLayout => _lastIsLandscape;
        public float LastBoardDragEndTime => _dragAimHandler != null ? _dragAimHandler.LastDragEndTime : -10f;

        public RectTransform GetRelicChipRT(CaroRelicType type)
            => _relicChipRTs.TryGetValue(type, out RectTransform rt) ? rt : null;

        private readonly Action<int, int> _onCellClicked;
        private readonly Action _onHomeClicked;
        private readonly Action _onModeQuickClicked;
        private readonly Action _onSettingsClicked;
        private Action<CaroRelic, bool> _onRelicClicked;
        private Action _onConfirmMoveClicked;
        private Action _onCancelMoveClicked;
        private Action<int, int, Vector2> _onDragAim;
        private Action _onDragAimEnded;

        public void SetRelicClickHandler(Action<CaroRelic, bool> onRelicClicked) => _onRelicClicked = onRelicClicked;

        public void SetMobileConfirmHandlers(
            Action onConfirmMove,
            Action onCancelMove,
            Action<int, int, Vector2> onDragAim,
            Action onDragEnd)
        {
            _onConfirmMoveClicked = onConfirmMove;
            _onCancelMoveClicked = onCancelMove;
            _onDragAim = onDragAim;
            _onDragAimEnded = onDragEnd;
        }
        private readonly Action _onHintClicked;
        private readonly Action _onUndoClicked;
        private readonly Action _onBombClicked;
        private readonly Action _onFreezeClicked;
        private readonly Action _onSwapClicked;
        private readonly Action _onResetClicked;

        public XOBattlePresenter(
            Font font,
            XOGameStateStore store,
            XOCaroEngine engine,
            Action<int, int> onCellClicked,
            Action onHomeClicked,
            Action onModeQuickClicked,
            Action onHintClicked,
            Action onUndoClicked,
            Action onBombClicked,
            Action onFreezeClicked,
            Action onSwapClicked,
            Action onResetClicked,
            Action onSettingsClicked = null)
        {
            _font = font;
            _store = store;
            _engine = engine;
            _onCellClicked = onCellClicked;
            _onHomeClicked = onHomeClicked;
            _onModeQuickClicked = onModeQuickClicked;
            _onSettingsClicked = onSettingsClicked;
            _onHintClicked = onHintClicked;
            _onUndoClicked = onUndoClicked;
            _onBombClicked = onBombClicked;
            _onFreezeClicked = onFreezeClicked;
            _onSwapClicked = onSwapClicked;
            _onResetClicked = onResetClicked;
        }

        /// <summary>Builds the entire Battle screen hierarchy under the canvas.</summary>
        public void Build(Transform canvasTransform)
        {
            RootObj = XOUIBuilder.CreateUIObject("BattleScreenRoot", canvasTransform);
            RootRT = RootObj.GetComponent<RectTransform>();

            GameObject frame = XOUIBuilder.CreateUIObject("BattleFrame", RootRT);
            _frameRT = frame.GetComponent<RectTransform>();
            _frameRT.SetAnchor(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            _frameRT.sizeDelta = _frameSize;

            BuildTopBar();
            BuildTurnBanner();
            BuildRelicBar();
            BuildBoardFrame();
            BuildSkillDockAndDrawer();
        }

        /// <summary>Closes the floating Powers drawer if currently open.</summary>
        public void ClosePowersDrawer()
        {
            if (_powersDrawerObj != null && _powersDrawerObj.activeSelf)
            {
                _powersDrawerObj.SetActive(false);
            }
        }

        private void BuildTopBar()
        {
            Button homeBtn = XOUIBuilder.Create3DButton(_frameRT, _font, "", new Vector2(88f, 80f), Color.white, XOProceduralAssets.ColInk, 18);
            homeBtn.name = "BackButton";
            _backBtnRT = homeBtn.GetComponent<RectTransform>();
            XOUIBuilder.CreateIconImage(_backBtnRT, XOProceduralAssets.IconHome, new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), new Vector2(48f, 48f));
            homeBtn.onClick.AddListener(() => { ClosePowersDrawer(); _onHomeClicked?.Invoke(); });
            homeBtn.gameObject.SetActive(false);

            _modeQuickBtn = XOUIBuilder.Create3DButton(_frameRT, _font, "Mode · Classic 10×10", new Vector2(268f, 80f), XOUIColors.Violet200, XOUIColors.Violet800, 25);
            _modeQuickBtn.name = "RulesChip";
            _rulesChipRT = _modeQuickBtn.GetComponent<RectTransform>();
            _modeQuickBtnText = _modeQuickBtn.GetComponentInChildren<Text>();
            _modeQuickBtnText.alignment = TextAnchor.MiddleCenter;
            _modeQuickBtnText.rectTransform.offsetMin = new Vector2(16f, 6f);
            _modeQuickBtnText.rectTransform.offsetMax = new Vector2(-16f, -2f);
            _modeQuickBtnText.resizeTextForBestFit = true;
            _modeQuickBtnText.resizeTextMinSize = 17;
            _modeQuickBtnText.resizeTextMaxSize = 25;
            _modeQuickBtn.onClick.AddListener(() => { ClosePowersDrawer(); _onModeQuickClicked?.Invoke(); });

            Button settingsBtn = XOUIBuilder.CreateIcon3DButton(_frameRT, _font, XOProceduralAssets.IconSettings, "Settings", new Vector2(335f, 80f), XOUIColors.Sky100, XOUIColors.Sky600, 25, centerContent: true);
            settingsBtn.name = "BattleSettingsButton";
            _settingsBtnObj = settingsBtn.gameObject;
            _settingsBtnRT = settingsBtn.GetComponent<RectTransform>();
            _settingsBtnText = settingsBtn.GetComponentInChildren<Text>();
            if (_settingsBtnText != null)
            {
                _settingsBtnText.resizeTextForBestFit = true;
                _settingsBtnText.resizeTextMinSize = 17;
                _settingsBtnText.resizeTextMaxSize = 25;
                _settingsBtnTextLE = _settingsBtnText.GetComponent<LayoutElement>();
            }
            Transform sRow = settingsBtn.transform.Find("ContentRow");
            if (sRow != null)
            {
                _settingsRowRT = sRow.GetComponent<RectTransform>();
                _settingsRowHlg = sRow.GetComponent<HorizontalLayoutGroup>();
                if (_settingsRowRT != null) { _settingsRowRT.offsetMin = new Vector2(16f, 10f); _settingsRowRT.offsetMax = new Vector2(-16f, -4f); }
                if (_settingsRowHlg != null) _settingsRowHlg.childAlignment = TextAnchor.MiddleCenter;
            }
            Transform sIco = settingsBtn.transform.Find("ContentRow/BtnIcon");
            if (sIco != null) _settingsBtnIconLE = sIco.GetComponent<LayoutElement>();
            settingsBtn.onClick.AddListener(() => { ClosePowersDrawer(); _onSettingsClicked?.Invoke(); });

            Button resetBtn = XOUIBuilder.CreateIcon3DButton(_frameRT, _font, XOProceduralAssets.IconUndo, "Reset", new Vector2(335f, 80f), XOProceduralAssets.ColMint, XOProceduralAssets.ColInk, 26, centerContent: true);
            resetBtn.name = "ResetButton";
            _resetBtnBg = resetBtn.GetComponent<Image>();
            _resetBtnRT = resetBtn.GetComponent<RectTransform>();
            _resetBtnText = resetBtn.GetComponentInChildren<Text>();
            if (_resetBtnText != null) _resetBtnTextLE = _resetBtnText.GetComponent<LayoutElement>();
            Transform rRow = resetBtn.transform.Find("ContentRow");
            if (rRow != null)
            {
                _resetRowRT = rRow.GetComponent<RectTransform>();
                _resetRowHlg = rRow.GetComponent<HorizontalLayoutGroup>();
                if (_resetRowRT != null) { _resetRowRT.offsetMin = new Vector2(16f, 10f); _resetRowRT.offsetMax = new Vector2(-16f, -4f); }
                if (_resetRowHlg != null) _resetRowHlg.childAlignment = TextAnchor.MiddleCenter;
            }
            Transform rIco = resetBtn.transform.Find("ContentRow/BtnIcon");
            if (rIco != null)
            {
                _resetBtnIconLE = rIco.GetComponent<LayoutElement>();
            }
            resetBtn.onClick.AddListener(() => { ClosePowersDrawer(); _onResetClicked?.Invoke(); });

            _playerXCardBg = BuildPlayerCard("PlayerXCard", XOProceduralAssets.XPieceSprite, out _playerXRT, out _playerXIconImg, out _playerXLabelText, out _playerXScoreText, out _playerXHpBarObj, out _playerXHpFillImg, out _playerXShieldPillObj, out _playerXShieldText, isBossCard: false);
            _playerOCardBg = BuildPlayerCard("PlayerOCard", XOProceduralAssets.OPieceSprite, out _playerORT, out _playerOIconImg, out _playerOLabelText, out _playerOScoreText, out _bossOHpBarObj, out _bossOHpFillImg, out _, out _, isBossCard: true);
        }

        private Image BuildPlayerCard(
            string name,
            Sprite icon,
            out RectTransform rt,
            out Image pieceIconImg,
            out Text labelTxt,
            out Text scoreTxt,
            out GameObject hpBarObj,
            out Image hpFillImg,
            out GameObject shieldPillObj,
            out Text shieldTxt,
            bool isBossCard)
        {
            GameObject obj = XOUIBuilder.CreateUIObject(name, _frameRT);
            rt = obj.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(498f, 104f);

            Image bg = obj.AddComponent<Image>();
            bg.sprite = XOProceduralAssets.Button3DSprite;
            bg.type = Image.Type.Sliced;
            bg.color = Color.white;
            bg.raycastTarget = false;

            pieceIconImg = XOUIBuilder.CreateIconImage(
                rt,
                icon,
                new Vector2(0f, 0.5f),
                new Vector2(58f, 3f),
                new Vector2(68f, 68f));

            labelTxt = XOUIBuilder.CreateText(rt, _font, "You (X)", 28, FontStyle.Bold, TextAnchor.MiddleLeft);
            labelTxt.resizeTextForBestFit = true;
            labelTxt.resizeTextMinSize = 16;
            labelTxt.resizeTextMaxSize = 28;
            labelTxt.rectTransform.offsetMin = new Vector2(104f, 18f);
            labelTxt.rectTransform.offsetMax = new Vector2(-104f, -6f);

            scoreTxt = XOUIBuilder.CreateText(rt, _font, "0", 48, FontStyle.Bold, TextAnchor.MiddleRight);
            scoreTxt.resizeTextForBestFit = true;
            scoreTxt.resizeTextMinSize = 26;
            scoreTxt.resizeTextMaxSize = 48;
            scoreTxt.rectTransform.anchorMin = new Vector2(1f, 0f);
            scoreTxt.rectTransform.anchorMax = new Vector2(1f, 1f);
            scoreTxt.rectTransform.offsetMin = new Vector2(-104f, 8f);
            scoreTxt.rectTransform.offsetMax = new Vector2(-20f, -4f);

            // Tower 2.0 embedded HP bar along the bottom inside the card (hidden in Basic / Tower 1.0)
            hpBarObj = XOUIBuilder.CreateUIObject("CombatHpTrack", rt);
            RectTransform hpRT = hpBarObj.GetComponent<RectTransform>();
            hpRT.anchorMin = new Vector2(0f, 0f);
            hpRT.anchorMax = new Vector2(1f, 0f);
            hpRT.pivot = new Vector2(0.5f, 0f);
            hpRT.offsetMin = new Vector2(98f, 10f);
            hpRT.offsetMax = new Vector2(-22f, 22f);
            Image trackImg = hpBarObj.AddComponent<Image>();
            trackImg.sprite = XOProceduralAssets.PillSprite;
            trackImg.color = new Color(0.12f, 0.16f, 0.26f, 0.22f);
            trackImg.raycastTarget = false;

            GameObject fillObj = XOUIBuilder.CreateUIObject("CombatHpFill", hpRT);
            hpFillImg = fillObj.AddComponent<Image>();
            hpFillImg.sprite = XOProceduralAssets.PillSprite;
            hpFillImg.type = Image.Type.Filled;
            hpFillImg.fillMethod = Image.FillMethod.Horizontal;
            hpFillImg.color = isBossCard ? XOProceduralAssets.ColCoral : XOProceduralAssets.ColMint;
            hpFillImg.raycastTarget = false;
            hpBarObj.SetActive(false);

            shieldPillObj = null;
            shieldTxt = null;
            if (!isBossCard)
            {
                shieldPillObj = XOUIBuilder.CreateUIObject("ShieldBadge", rt);
                RectTransform sRT = shieldPillObj.GetComponent<RectTransform>();
                sRT.SetAnchor(new Vector2(1f, 1f), new Vector2(1f, 1f));
                sRT.anchoredPosition = new Vector2(-14f, -8f);
                sRT.sizeDelta = new Vector2(88f, 28f);
                Image sBg = shieldPillObj.AddComponent<Image>();
                sBg.sprite = XOProceduralAssets.PillSprite;
                sBg.type = Image.Type.Sliced;
                sBg.color = XOUIColors.Sky500;
                sBg.raycastTarget = false;
                shieldTxt = XOUIBuilder.CreateText(sRT, _font, "+0", 16, FontStyle.Bold, TextAnchor.MiddleCenter);
                shieldTxt.color = Color.white;
                shieldPillObj.SetActive(false);
            }

            return bg;
        }

        private void BuildTurnBanner()
        {
            // Single unified Turn & Status Banner (eliminates redundant StatusBanner clutter below the board).
            GameObject obj = XOUIBuilder.CreateUIObject("TurnBanner", _frameRT);
            _turnBannerRT = obj.GetComponent<RectTransform>();
            _turnBannerRT.sizeDelta = new Vector2(1020f, 78f);

            StatusBannerImg = obj.AddComponent<Image>();
            StatusBannerImg.sprite = XOProceduralAssets.Pill3DSprite;
            StatusBannerImg.type = Image.Type.Sliced;
            StatusBannerImg.color = _store.ActiveTheme.panelSurfaceColor.ToUnityColor();
            StatusBannerImg.raycastTarget = false;

            // Timer bar sits cleanly inside the bottom edge of the unified banner.
            GameObject timerTrack = XOUIBuilder.CreateUIObject("TimerTrack", _turnBannerRT);
            RectTransform ttRT = timerTrack.GetComponent<RectTransform>();
            ttRT.anchorMin = new Vector2(0f, 0f);
            ttRT.anchorMax = new Vector2(1f, 0f);
            ttRT.pivot = new Vector2(0.5f, 0f);
            ttRT.offsetMin = new Vector2(34f, 10f);
            ttRT.offsetMax = new Vector2(-34f, 20f);
            Image trackImg = timerTrack.AddComponent<Image>();
            trackImg.sprite = XOProceduralAssets.PillSprite;
            trackImg.color = XOProceduralAssets.ColTileEdge;
            trackImg.raycastTarget = false;

            GameObject timerFill = XOUIBuilder.CreateUIObject("TimerFill", ttRT);
            _turnTimerFillImg = timerFill.AddComponent<Image>();
            _turnTimerFillImg.sprite = XOProceduralAssets.PillSprite;
            _turnTimerFillImg.type = Image.Type.Filled;
            _turnTimerFillImg.fillMethod = Image.FillMethod.Horizontal;
            _turnTimerFillImg.color = XOProceduralAssets.ColMint;
            _turnTimerFillImg.raycastTarget = false;

            StatusBannerText = XOUIBuilder.CreateText(_turnBannerRT, _font, "Your turn (X) · Connect 5", 29, FontStyle.Bold, TextAnchor.MiddleCenter);
            StatusBannerText.color = _store.ActiveTheme.primaryTextColor.ToUnityColor();
            StatusBannerText.resizeTextForBestFit = true;
            StatusBannerText.resizeTextMinSize = 18;
            StatusBannerText.resizeTextMaxSize = 29;
            StatusBannerText.rectTransform.offsetMin = new Vector2(26f, 20f);
            StatusBannerText.rectTransform.offsetMax = new Vector2(-26f, -4f);

            // Compact counter pill shown on the right ONLY for Tower hands or Puzzle move limits.
            _turnCounterObj = XOUIBuilder.CreateUIObject("TurnCounterPill", _turnBannerRT);
            RectTransform tcRT = _turnCounterObj.GetComponent<RectTransform>();
            _turnCounterRT = tcRT;
            tcRT.SetAnchor(new Vector2(1f, 0.5f), new Vector2(1f, 0.5f));
            tcRT.anchoredPosition = new Vector2(-20f, 5f);
            tcRT.sizeDelta = new Vector2(162f, 44f);
            Image tcBg = _turnCounterObj.AddComponent<Image>();
            tcBg.sprite = XOProceduralAssets.PillSprite;
            tcBg.type = Image.Type.Sliced;
            tcBg.color = XOUIColors.Amber100;
            tcBg.raycastTarget = false;
            _turnCounterText = XOUIBuilder.CreateText(tcRT, _font, "", 22, FontStyle.Bold, TextAnchor.MiddleCenter);
            _turnCounterText.color = XOUIColors.Amber700;
            _turnCounterText.resizeTextForBestFit = true;
            _turnCounterText.resizeTextMinSize = 16;
            _turnCounterText.resizeTextMaxSize = 22;
            _turnCounterObj.SetActive(false);
        }

        private void BuildRelicBar()
        {
            _relicBarObj = XOUIBuilder.CreateUIObject("BattleRelicBar", _frameRT);
            _relicBarRT = _relicBarObj.GetComponent<RectTransform>();
            _relicBarRT.SetAnchor(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));

            Image bg = _relicBarObj.AddComponent<Image>();
            bg.sprite = XOProceduralAssets.ModalTraySprite;
            bg.type = Image.Type.Sliced;
            bg.color = new Color(0.91f, 0.92f, 0.97f, 0.96f);
            bg.raycastTarget = false;

            HorizontalLayoutGroup hlg = _relicBarObj.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(12, 12, 10, 10);
            hlg.spacing = 12f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;
            hlg.childAlignment = TextAnchor.MiddleCenter;

            _relicIconsContainer = _relicBarObj.transform;
            _relicBarObj.SetActive(false);
        }

        private void BuildBoardFrame()
        {
            GameObject frameObj = XOUIBuilder.CreateUIObject("BoardOuterFrame", _frameRT);
            BoardOuterFrameRT = frameObj.GetComponent<RectTransform>();
            BoardOuterFrameRT.SetAnchor(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            BoardOuterFrameRT.sizeDelta = new Vector2(1000f, 1000f);

            BoardOuterFrameImg = frameObj.AddComponent<Image>();
            BoardOuterFrameImg.sprite = XOProceduralAssets.Button3DSprite;
            BoardOuterFrameImg.type = Image.Type.Sliced;
            BoardOuterFrameImg.color = _store.ActiveTheme.boardFrameColor.ToUnityColor();

            GameObject gridObj = XOUIBuilder.CreateUIObject("BoardGridContainer", BoardOuterFrameRT);
            BoardGridContainerRT = gridObj.GetComponent<RectTransform>();
            BoardGridContainerRT.offsetMin = new Vector2(10f, 14f);
            BoardGridContainerRT.offsetMax = new Vector2(-10f, -10f);

            _boardGridLayout = gridObj.AddComponent<GridLayoutGroup>();
            _boardGridLayout.childAlignment = TextAnchor.MiddleCenter;

            _dragAimHandler = gridObj.AddComponent<XOBoardDragAimHandler>();
            _dragAimHandler.Initialize(
                BoardGridContainerRT,
                _boardGridLayout,
                () => _currentGridSize,
                (r, c, pos) => _onDragAim?.Invoke(r, c, pos),
                () => _onDragAimEnded?.Invoke());
        }

        private void BuildSkillDockAndDrawer()
        {
            _targetingSkillVisuals.Clear();
            _skillLabels.Clear();
            _skillIconRTs.Clear();
            _skillBadgeTexts.Clear();
            _skillBadgeRTs.Clear();

            // Minimalist 3-button primary dock: Hint, Undo, Powers (opens Bomb / Freeze / Swap drawer).
            _primaryDockRTs[0] = BuildSkillTile(
                _frameRT, XOProceduralAssets.IconHint, "Hint", XOProceduralAssets.ColSun, XOProceduralAssets.ColInk,
                () => { ClosePowersDrawer(); _onHintClicked?.Invoke(); },
                hasBadge: true, ActiveSkillTargeting.None, out _hintBadgeText, out _hintBadgeBg, out _, out Image hintIco, out Text hintLbl);
            _primaryDockIconRTs[0] = hintIco != null ? hintIco.rectTransform : null;
            _primaryDockLabels[0] = hintLbl;
            _primaryDockBadgeRTs[0] = _hintBadgeBg != null ? _hintBadgeBg.rectTransform : null;

            _primaryDockRTs[1] = BuildSkillTile(
                _frameRT, XOProceduralAssets.IconUndo, "Undo", XOProceduralAssets.ColSky, Color.white,
                () => { ClosePowersDrawer(); _onUndoClicked?.Invoke(); },
                hasBadge: true, ActiveSkillTargeting.None, out _undoBadgeText, out _undoBadgeBg, out _, out Image undoIco, out Text undoLbl);
            _primaryDockIconRTs[1] = undoIco != null ? undoIco.rectTransform : null;
            _primaryDockLabels[1] = undoLbl;
            _primaryDockBadgeRTs[1] = _undoBadgeBg != null ? _undoBadgeBg.rectTransform : null;

            _primaryDockRTs[2] = BuildSkillTile(
                _frameRT, XOProceduralAssets.IconLightning, "Powers", XOProceduralAssets.ColLilac, Color.white,
                OnPowersToggleClicked,
                hasBadge: true, ActiveSkillTargeting.None, out _powersBadgeText, out _powersBadgeBg, out _powersBtnBg, out _powersBtnIcon, out _powersBtnLabel);
            _primaryDockIconRTs[2] = _powersBtnIcon != null ? _powersBtnIcon.rectTransform : null;
            _primaryDockLabels[2] = _powersBtnLabel;
            _primaryDockBadgeRTs[2] = _powersBadgeBg != null ? _powersBadgeBg.rectTransform : null;

            if (_powersBtnIcon != null)
            {
                _powersBtnPulse = _powersBtnIcon.gameObject.AddComponent<XOPulseAnim>();
                _powersBtnPulse.scaleAmount = 0.14f;
                _powersBtnPulse.tiltDegrees = 10f;
                _powersBtnPulse.speed = 6.5f;
                _powersBtnPulse.enabled = false;
            }

            // Floating 3D Powers drawer (Bomb, Freeze, Swap) - keeps the main play screen calm & spacious!
            _powersDrawerObj = XOUIBuilder.CreateUIObject("PowersDrawer", _frameRT);
            _powersDrawerRT = _powersDrawerObj.GetComponent<RectTransform>();
            _powersDrawerRT.SetAnchor(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            _powersDrawerRT.sizeDelta = new Vector2(1020f, 186f);
            Image drawerBg = _powersDrawerObj.AddComponent<Image>();
            drawerBg.sprite = XOProceduralAssets.Button3DSprite;
            drawerBg.type = Image.Type.Sliced;
            drawerBg.color = XOUIColors.Violet100;
            XOPopOnEnable drawerPop = _powersDrawerObj.AddComponent<XOPopOnEnable>();
            drawerPop.delay = 0f;
            drawerPop.duration = 0.20f;

            HorizontalLayoutGroup hlg = _powersDrawerObj.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(16, 16, 14, 20);
            hlg.spacing = 16f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            BuildSkillTile(
                _powersDrawerRT, XOProceduralAssets.IconBomb, "Bomb", XOProceduralAssets.ColCoral, Color.white,
                () => { ClosePowersDrawer(); _onBombClicked?.Invoke(); },
                hasBadge: true, ActiveSkillTargeting.BombDestroy, out _bombBadgeText, out _bombBadgeBg, out _, out _, out _);

            BuildSkillTile(
                _powersDrawerRT, XOProceduralAssets.IconFreeze, "Freeze", XOUIColors.Sky400, Color.white,
                () => { ClosePowersDrawer(); _onFreezeClicked?.Invoke(); },
                hasBadge: true, ActiveSkillTargeting.FreezeTile, out _freezeBadgeText, out _freezeBadgeBg, out _, out _, out _);

            BuildSkillTile(
                _powersDrawerRT, XOProceduralAssets.IconSwap, "Swap", XOProceduralAssets.ColLilac, Color.white,
                () => { ClosePowersDrawer(); _onSwapClicked?.Invoke(); },
                hasBadge: true, ActiveSkillTargeting.SwapPiece, out _swapBadgeText, out _swapBadgeBg, out _, out _, out _);

            _powersDrawerObj.SetActive(false);

            BuildConfirmMoveBar();
            BuildAimLoupe();
        }

        private void BuildConfirmMoveBar()
        {
            _confirmBarObj = XOUIBuilder.CreateUIObject("ConfirmMoveBar", _frameRT);
            _confirmBarRT = _confirmBarObj.GetComponent<RectTransform>();
            _confirmBarRT.SetAnchor(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            _confirmBarRT.sizeDelta = new Vector2(1052f, 198f);

            HorizontalLayoutGroup hlg = _confirmBarObj.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 18f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = true;

            Button cancelBtn = XOUIBuilder.Create3DButton(_confirmBarRT, _font, "Cancel", new Vector2(340f, 198f), XOUIBuilder.GhostBtnFill, XOProceduralAssets.ColInk, 38);
            cancelBtn.name = "CancelMoveButton";
            LayoutElement cancelLE = cancelBtn.gameObject.AddComponent<LayoutElement>();
            cancelLE.minWidth = 100f;
            cancelLE.preferredWidth = 0f;
            cancelLE.flexibleWidth = 0.34f;
            _cancelBtnText = cancelBtn.GetComponentInChildren<Text>();
            if (_cancelBtnText != null)
            {
                _cancelBtnText.resizeTextForBestFit = true;
                _cancelBtnText.resizeTextMinSize = 24;
                _cancelBtnText.resizeTextMaxSize = 42;
            }
            cancelBtn.onClick.AddListener(() => _onCancelMoveClicked?.Invoke());

            Button confirmBtn = XOUIBuilder.CreateIcon3DButton(_confirmBarRT, _font, XOProceduralAssets.XPieceSprite, "Place X", new Vector2(694f, 198f), XOProceduralAssets.ColMint, XOProceduralAssets.ColInk, 44, centerContent: true);
            confirmBtn.name = "ConfirmMoveButton";
            LayoutElement confirmLE = confirmBtn.gameObject.AddComponent<LayoutElement>();
            confirmLE.minWidth = 200f;
            confirmLE.preferredWidth = 0f;
            confirmLE.flexibleWidth = 0.66f;
            Transform iconTr = confirmBtn.transform.Find("ContentRow/BtnIcon");
            if (iconTr != null) _confirmBtnIcon = iconTr.GetComponent<Image>();
            _confirmBtnText = confirmBtn.GetComponentInChildren<Text>();
            if (_confirmBtnText != null)
            {
                _confirmBtnText.resizeTextForBestFit = true;
                _confirmBtnText.resizeTextMinSize = 28;
                _confirmBtnText.resizeTextMaxSize = 48;
            }
            confirmBtn.onClick.AddListener(() => _onConfirmMoveClicked?.Invoke());

            _confirmBarObj.SetActive(false);
        }

        private void BuildAimLoupe()
        {
            _aimLoupeObj = XOUIBuilder.CreateUIObject("BoardAimLoupe", _frameRT);
            _aimLoupeRT = _aimLoupeObj.GetComponent<RectTransform>();
            _aimLoupeRT.SetAnchor(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            _aimLoupeRT.sizeDelta = new Vector2(186f, 214f);

            Image bg = _aimLoupeObj.AddComponent<Image>();
            bg.sprite = XOProceduralAssets.ModalCardSprite;
            bg.type = Image.Type.Sliced;
            bg.color = Color.white;
            bg.raycastTarget = false;

            _loupeCoordText = XOUIBuilder.CreateText(_aimLoupeRT, _font, "H8", 22, FontStyle.Bold, TextAnchor.MiddleCenter);
            _loupeCoordText.color = XOProceduralAssets.ColInk;
            _loupeCoordText.rectTransform.anchorMin = new Vector2(0f, 1f);
            _loupeCoordText.rectTransform.anchorMax = new Vector2(1f, 1f);
            _loupeCoordText.rectTransform.offsetMin = new Vector2(8f, -38f);
            _loupeCoordText.rectTransform.offsetMax = new Vector2(-8f, -4f);

            GameObject gridObj = XOUIBuilder.CreateUIObject("LoupeGrid", _aimLoupeRT);
            RectTransform gRT = gridObj.GetComponent<RectTransform>();
            gRT.SetAnchor(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f));
            gRT.anchoredPosition = new Vector2(0f, 93f);
            gRT.sizeDelta = new Vector2(160f, 160f);

            GridLayoutGroup glg = gridObj.AddComponent<GridLayoutGroup>();
            glg.cellSize = new Vector2(50f, 50f);
            glg.spacing = new Vector2(3f, 3f);
            glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            glg.constraintCount = 3;
            glg.childAlignment = TextAnchor.MiddleCenter;

            for (int i = 0; i < 9; i++)
            {
                GameObject cell = XOUIBuilder.CreateUIObject("LoupeCell_" + i, gRT);
                Image cBg = cell.AddComponent<Image>();
                cBg.sprite = XOProceduralAssets.SoftCellSprite;
                cBg.type = Image.Type.Sliced;
                cBg.raycastTarget = false;
                _loupeCellBgs[i] = cBg;

                GameObject piece = XOUIBuilder.CreateUIObject("LoupePiece", cell.transform);
                RectTransform pRT = piece.GetComponent<RectTransform>();
                pRT.anchorMin = new Vector2(0.12f, 0.12f);
                pRT.anchorMax = new Vector2(0.88f, 0.88f);
                pRT.offsetMin = Vector2.zero;
                pRT.offsetMax = Vector2.zero;
                Image pImg = piece.AddComponent<Image>();
                pImg.preserveAspect = true;
                pImg.raycastTarget = false;
                pImg.enabled = false;
                _loupeCellPieces[i] = pImg;

                if (i == 4)
                {
                    GameObject ring = XOUIBuilder.CreateUIObject("LoupeCenterRing", cell.transform);
                    RectTransform rRT = ring.GetComponent<RectTransform>();
                    rRT.anchorMin = new Vector2(0.04f, 0.04f);
                    rRT.anchorMax = new Vector2(0.96f, 0.96f);
                    rRT.offsetMin = Vector2.zero;
                    rRT.offsetMax = Vector2.zero;
                    _loupeCenterRing = ring.AddComponent<Image>();
                    _loupeCenterRing.sprite = XOProceduralAssets.HintTargetSprite;
                    _loupeCenterRing.color = XOProceduralAssets.ColMint;
                    _loupeCenterRing.raycastTarget = false;
                }
            }

            _aimLoupeObj.SetActive(false);
        }

        public void SetResetConfirmArmed(bool armed)
        {
            if (_resetBtnBg != null)
                _resetBtnBg.color = armed ? XOUIColors.Amber400 : XOProceduralAssets.ColMint;
            if (_resetBtnText != null)
                _resetBtnText.text = armed ? "Confirm?" : "Reset";
        }

        public void RefreshPendingConfirmUI(GameMode mode)
        {
            if (_confirmBarObj == null) return;
            bool hasPending = _store != null && _store.PendingConfirmCell.IsValid && _engine.State == MatchState.Playing;
            bool showPowers = mode == GameMode.TowerClimb || mode == GameMode.Tower2;

            _confirmBarObj.SetActive(hasPending);
            if (_primaryDockRTs[0] != null) _primaryDockRTs[0].gameObject.SetActive(!hasPending);
            if (_primaryDockRTs[1] != null) _primaryDockRTs[1].gameObject.SetActive(!hasPending);
            if (_primaryDockRTs[2] != null) _primaryDockRTs[2].gameObject.SetActive(!hasPending && showPowers);

            if (hasPending)
            {
                CellPiece mover = _engine.CurrentTurn;
                string skinId = (_store.ActivePieceSkin != null) ? _store.ActivePieceSkin.id : "classic_xo";
                if (_confirmBtnIcon != null)
                    _confirmBtnIcon.sprite = XOProceduralAssets.GetPieceSkinSprite(skinId, mover == CellPiece.X);
                if (_confirmBtnText != null)
                    _confirmBtnText.text = mover == CellPiece.X ? "Place X" : "Place O";
                _confirmBarObj.transform.SetAsLastSibling();
            }
        }

        public void ShowAimLoupe(int row, int col, Vector2 screenPos, CellPiece moverPiece)
        {
            if (_aimLoupeObj == null || _aimLoupeRT == null || _frameRT == null || _store == null) return;

            XOThemePalette theme = _store.ActiveTheme;
            XOPieceSkin skin = _store.ActivePieceSkin;
            string skinId = (skin != null) ? skin.id : "classic_xo";
            int size = _engine.BoardSize;

            if (_loupeCoordText != null)
                _loupeCoordText.text = $"{(char)('A' + Mathf.Clamp(col, 0, 25))}{row + 1}";

            for (int dr = -1; dr <= 1; dr++)
            {
                for (int dc = -1; dc <= 1; dc++)
                {
                    int idx = (dr + 1) * 3 + (dc + 1);
                    int rr = row + dr;
                    int cc = col + dc;
                    Image bg = _loupeCellBgs[idx];
                    Image pImg = _loupeCellPieces[idx];
                    if (bg == null || pImg == null) continue;

                    if (rr < 0 || rr >= size || cc < 0 || cc >= size)
                    {
                        bg.color = XOUIColors.Slate600;
                        pImg.enabled = false;
                        continue;
                    }

                    bool isAlt = ((rr + cc) % 2 == 1);
                    Color cellCol = (isAlt ? theme.cellAlternateColor : theme.cellNormalColor).ToUnityColor();
                    CellPiece piece = _engine.Board[rr, cc];

                    if (dr == 0 && dc == 0)
                    {
                        bg.color = Color.Lerp(cellCol, XOProceduralAssets.ColMint, 0.42f);
                        pImg.enabled = true;
                        pImg.sprite = XOProceduralAssets.GetPieceSkinSprite(skinId, moverPiece == CellPiece.X);
                        pImg.color = new Color(1f, 1f, 1f, 0.72f);
                    }
                    else
                    {
                        if (_engine.FrozenTurns[rr, cc] > 0)
                            bg.color = XOUIColors.Sky600;
                        else if (_engine.IsRockObstacle(rr, cc) && piece == CellPiece.Empty)
                            bg.color = XOUIColors.Slate800;
                        else
                            bg.color = cellCol;

                        if (piece != CellPiece.Empty)
                        {
                            pImg.enabled = true;
                            pImg.sprite = XOProceduralAssets.GetPieceSkinSprite(skinId, piece == CellPiece.X);
                            pImg.color = Color.white;
                        }
                        else
                        {
                            pImg.enabled = false;
                        }
                    }
                }
            }

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_frameRT, screenPos, null, out Vector2 localPt))
            {
                float halfW = _frameSize.x * 0.5f - 102f;
                float halfH = _frameSize.y * 0.5f - 118f;
                float lx = Mathf.Clamp(localPt.x, -halfW, halfW);
                float ly = Mathf.Clamp(localPt.y + 175f, -halfH, halfH);
                _aimLoupeRT.anchoredPosition = new Vector2(lx, ly);
            }

            _aimLoupeObj.SetActive(true);
            _aimLoupeObj.transform.SetAsLastSibling();
        }

        public void HideAimLoupe()
        {
            if (_aimLoupeObj != null && _aimLoupeObj.activeSelf)
                _aimLoupeObj.SetActive(false);
        }

        private void OnPowersToggleClicked()
        {
            if (_store != null && _store.SkillTargeting != ActiveSkillTargeting.None)
            {
                ClosePowersDrawer();
                // Re-clicking the armed skill cleanly cancels targeting.
                switch (_store.SkillTargeting)
                {
                    case ActiveSkillTargeting.BombDestroy: _onBombClicked?.Invoke(); break;
                    case ActiveSkillTargeting.FreezeTile:  _onFreezeClicked?.Invoke(); break;
                    case ActiveSkillTargeting.SwapPiece:   _onSwapClicked?.Invoke(); break;
                }
                return;
            }

            if (_powersDrawerObj == null) return;
            bool nextOpen = !_powersDrawerObj.activeSelf;
            _powersDrawerObj.SetActive(nextOpen);
            if (nextOpen) _powersDrawerObj.transform.SetAsLastSibling();
        }

        private RectTransform BuildSkillTile(
            RectTransform parent,
            Sprite icon,
            string label,
            Color bgCol,
            Color txtCol,
            Action onClick,
            bool hasBadge,
            ActiveSkillTargeting targetingMode,
            out Text badgeText,
            out Image badgeBg,
            out Image tileBg,
            out Image tileIcon,
            out Text tileLabel)
        {
            badgeText = null;
            badgeBg = null;

            Button btn = XOUIBuilder.Create3DButton(parent, _font, label, new Vector2(320f, 176f), bgCol, txtCol, 31);
            btn.name = "Skill_" + label;
            RectTransform rt = btn.GetComponent<RectTransform>();
            btn.onClick.AddListener(() => onClick?.Invoke());
            tileBg = btn.GetComponent<Image>();

            Image ico = XOUIBuilder.CreateIconImage(rt, icon, new Vector2(0.5f, 0.64f), Vector2.zero, new Vector2(76f, 76f));
            ico.name = "SkillIcon";
            tileIcon = ico;
            _skillIconRTs.Add(ico.rectTransform);

            Text lbl = btn.GetComponentInChildren<Text>();
            lbl.resizeTextForBestFit = true;
            lbl.resizeTextMinSize = 20;
            lbl.resizeTextMaxSize = 31;
            lbl.rectTransform.anchorMin = new Vector2(0f, 0f);
            lbl.rectTransform.anchorMax = new Vector2(1f, 0.34f);
            lbl.rectTransform.offsetMin = new Vector2(8f, 12f);
            lbl.rectTransform.offsetMax = new Vector2(-8f, 0f);
            tileLabel = lbl;
            _skillLabels.Add(lbl);

            if (targetingMode != ActiveSkillTargeting.None)
            {
                XOPulseAnim pulse = ico.gameObject.AddComponent<XOPulseAnim>();
                pulse.scaleAmount = 0.14f;
                pulse.tiltDegrees = 10f;
                pulse.speed = 6.5f;
                pulse.enabled = false;
                _targetingSkillVisuals.Add(new SkillTileVisual
                {
                    targetingMode = targetingMode,
                    defaultLabel = label,
                    defaultBg = bgCol,
                    defaultTxt = txtCol,
                    bg = tileBg,
                    label = lbl,
                    iconPulse = pulse
                });
            }

            if (hasBadge)
            {
                GameObject badgeObj = XOUIBuilder.CreateUIObject("StockBadge", rt);
                RectTransform bRT = badgeObj.GetComponent<RectTransform>();
                bRT.SetAnchor(new Vector2(1f, 1f), new Vector2(1f, 1f));
                bRT.anchoredPosition = new Vector2(-16f, -16f);
                bRT.sizeDelta = new Vector2(58f, 40f);

                Image bBg = badgeObj.AddComponent<Image>();
                bBg.sprite = XOProceduralAssets.PillSprite;
                bBg.type = Image.Type.Sliced;
                bBg.color = XOProceduralAssets.ColInk;
                bBg.raycastTarget = false;

                Text bTxt = XOUIBuilder.CreateText(bRT, _font, "1", 23, FontStyle.Bold, TextAnchor.MiddleCenter);
                bTxt.color = Color.white;
                bTxt.resizeTextForBestFit = true;
                bTxt.resizeTextMinSize = 16;
                bTxt.resizeTextMaxSize = 23;
                badgeText = bTxt;
                badgeBg = bBg;
                _skillBadgeTexts.Add(bTxt);
                _skillBadgeRTs.Add(bRT);
            }

            return rt;
        }

        /// <summary>Rebuilds board cell GameObjects only when grid dimensions change.</summary>
        public void RebuildBoardCellsIfNeeded(int size)
        {
            _currentGridSize = size;
            int targetCount = size * size;
            if (_cellViews.Count != targetCount)
            {
                foreach (var cv in _cellViews)
                {
                    if (cv != null) UnityEngine.Object.Destroy(cv.gameObject);
                }
                _cellViews.Clear();

                for (int r = 0; r < size; r++)
                {
                    for (int c = 0; c < size; c++)
                    {
                        GameObject cellObj = new GameObject($"Cell_{r}_{c}", typeof(RectTransform), typeof(Image), typeof(Button), typeof(XOCellView));
                        cellObj.transform.SetParent(BoardGridContainerRT, false);

                        Image cellImg = cellObj.GetComponent<Image>();
                        cellImg.sprite = XOProceduralAssets.SoftCellSprite;
                        cellImg.type = Image.Type.Sliced;

                        XOCellView view = cellObj.GetComponent<XOCellView>();
                        view.Initialize(r, c, _font, (row, col) => _onCellClicked?.Invoke(row, col));
                        _cellViews.Add(view);
                    }
                }
            }

            ResizeBoardGridCells(size);
        }

        /// <summary>Computes cell square sizes dynamically from <see cref="BoardOuterFrameRT"/>.</summary>
        public void ResizeBoardGridCells(int size)
        {
            if (_boardGridLayout == null || BoardOuterFrameRT == null) return;
            int s = Mathf.Max(1, size);
            float boardPixelSpan = Mathf.Min(BoardOuterFrameRT.sizeDelta.x - 20f, BoardOuterFrameRT.sizeDelta.y - 24f);
            float spacing = (s <= 6) ? 6f : (s <= 10) ? 4f : 2.5f;
            float totalSpacing = spacing * (s - 1);
            float cellSize = Mathf.Floor((boardPixelSpan - totalSpacing) / s);

            _boardGridLayout.spacing = new Vector2(spacing, spacing);
            _boardGridLayout.cellSize = new Vector2(cellSize, cellSize);
            _boardGridLayout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            _boardGridLayout.constraintCount = s;
        }

        /// <summary>Returns the cell view at (row, col) if in range.</summary>
        public XOCellView GetCellView(int row, int col)
        {
            int idx = row * _currentGridSize + col;
            if (idx < 0 || idx >= _cellViews.Count) return null;
            return _cellViews[idx];
        }

        /// <summary>Updates every board tile visual from the engine state.</summary>
        public void RefreshAllCells(bool animateLastMove)
        {
            int size = _engine.BoardSize;
            MoveRecord? lastMove = _engine.GetLastMove();
            XOCellPos hint = _store.ActiveHintCell;
            XOCellPos pending = _store != null ? _store.PendingConfirmCell : XOCellPos.Invalid;
            ActiveSkillTargeting targeting = _store.SkillTargeting;
            XOThemePalette theme = _store.ActiveTheme;
            XOPieceSkin skin = _store.ActivePieceSkin;

            CellPiece targetOpponent = (_engine.CurrentTurn == CellPiece.O) ? CellPiece.X : CellPiece.O;

            for (int r = 0; r < size; r++)
            {
                for (int c = 0; c < size; c++)
                {
                    XOCellView view = GetCellView(r, c);
                    if (view == null) continue;

                    CellPiece piece = _engine.Board[r, c];
                    bool isLast = lastMove.HasValue && lastMove.Value.row == r && lastMove.Value.col == c;
                    bool isWin = _engine.WinningCells.Contains(new XOCellPos(r, c));
                    bool isHint = hint.IsValid && hint.x == r && hint.y == c;
                    bool isAboutToVanish = _engine.IsPieceAboutToVanish(r, c);
                    bool isBombTarget = targeting == ActiveSkillTargeting.BombDestroy && piece == targetOpponent;
                    bool isSwapTarget = targeting == ActiveSkillTargeting.SwapPiece && piece == targetOpponent;
                    bool isBossCore = _engine.IsBossCoreCell(r, c);
                    bool isPending = pending.IsValid && pending.x == r && pending.y == c;
                    bool isCrosshair = pending.IsValid && !isPending && (pending.x == r || pending.y == c);
                    BossIntentType intentHere = (_engine.PendingBossIntentCell.IsValid
                        && _engine.PendingBossIntentCell.x == r
                        && _engine.PendingBossIntentCell.y == c)
                        ? _engine.PendingBossIntentType
                        : BossIntentType.None;

                    view.SetState(
                        piece,
                        _engine.SpecialTiles[r, c],
                        _engine.FrozenTurns[r, c],
                        theme,
                        skin,
                        isLast,
                        isWin,
                        isHint,
                        isBombTarget,
                        isSwapTarget,
                        isAboutToVanish,
                        (_engine.VariantRule == XOVariantRule.GobbletStack) ? _engine.PieceSizes[r, c] : 0,
                        animateLastMove && isLast,
                        isBossCore,
                        intentHere,
                        isPending,
                        isCrosshair,
                        _engine.CurrentTurn);
                }
            }

            // Tower 2.0 Axis 4: Subtle golden/amber shape-completion ring ONLY during Player X's turn.
            if (_engine.IsTower2Combat && _engine.State == MatchState.Playing && _engine.CurrentTurn == CellPiece.X && !_store.IsAIThinking)
            {
                List<XOCellPos> shapeHints = XOTower2Combat.GetShapeCompletionHints(_engine, t => XORoguelikeRunManager.HasRelic(t));
                for (int i = 0; i < shapeHints.Count; i++)
                {
                    XOCellView hintView = GetCellView(shapeHints[i].x, shapeHints[i].y);
                    if (hintView != null) hintView.SetShapeHint(true);
                }
            }

            RefreshSkillTargetingVisuals();
        }

        /// <summary>Refreshes player/AI turn labels, scores/HP bars, mode pill, and timer fill bar.</summary>
        public void RefreshTurnAndScore(GameMode mode, float turnTimeLimit)
        {
            _lastMode = mode;
            bool isTowerAny = mode == GameMode.TowerClimb || mode == GameMode.Tower2;
            bool isTower2 = mode == GameMode.Tower2;
            CellPiece leftPiece = _store.GetLeftCardPiece(mode);
            CellPiece rightPiece = _store.GetRightCardPiece(mode);
            string leftSym = leftPiece == CellPiece.X ? "X" : "O";
            string rightSym = rightPiece == CellPiece.X ? "X" : "O";

            if (_playerXIconImg != null)
                _playerXIconImg.sprite = leftPiece == CellPiece.X ? XOProceduralAssets.XPieceSprite : XOProceduralAssets.OPieceSprite;
            if (_playerOIconImg != null)
                _playerOIconImg.sprite = rightPiece == CellPiece.X ? XOProceduralAssets.XPieceSprite : XOProceduralAssets.OPieceSprite;

            XOThemePalette theme = _store.ActiveTheme;
            if (_playerXScoreText != null)
                _playerXScoreText.color = (leftPiece == CellPiece.X ? theme.xColor : theme.oColor).ToUnityColor();
            if (_playerOScoreText != null)
                _playerOScoreText.color = (rightPiece == CellPiece.X ? theme.xColor : theme.oColor).ToUnityColor();

            float labelBottom = isTower2 ? 22f : 8f;
            if (_playerXLabelText != null)
            {
                _playerXLabelText.rectTransform.offsetMin = new Vector2(104f, labelBottom);
                _playerXLabelText.rectTransform.offsetMax = new Vector2(-104f, -6f);
                _playerXLabelText.text = isTower2
                    ? $"You · {XORoguelikeRunManager.PlayerHp}/{XORoguelikeRunManager.PlayerMaxHp} HP"
                    : (mode == GameMode.TwoPlayerLocal ? $"Player 1 ({leftSym})" : $"You ({leftSym})");
            }
            if (_playerXScoreText != null)
            {
                _playerXScoreText.rectTransform.offsetMin = new Vector2(-104f, labelBottom);
                _playerXScoreText.rectTransform.offsetMax = new Vector2(-20f, -4f);
            }

            if (_playerOLabelText != null)
            {
                _playerOLabelText.rectTransform.offsetMin = new Vector2(104f, labelBottom);
                _playerOLabelText.rectTransform.offsetMax = new Vector2(-104f, -6f);
                if (mode == GameMode.VsAI)
                {
                    XOBotProfile bot = XOProgressionSystem.GetActiveBot();
                    _playerOLabelText.text = $"{bot.botName} ({rightSym}) · {bot.eloRating}";
                }
                else if (isTower2)
                {
                    TowerFloorBlind blind = XORoguelikeRunManager.GetActiveBlind();
                    _playerOLabelText.text = $"{blind.bossName} · {XORoguelikeRunManager.BossHp}/{XORoguelikeRunManager.BossMaxHp} HP";
                }
                else if (mode == GameMode.TowerClimb)
                {
                    TowerFloorBlind blind = XORoguelikeRunManager.GetActiveBlind();
                    BossOmen omen = XORoguelikeRunManager.GetActiveOmen();
                    _playerOLabelText.text = omen == BossOmen.None
                        ? $"{blind.bossName} · {blind.bossElo}"
                        : $"{blind.bossName} · {blind.bossElo} · {XOBossOmens.Name(omen)}";
                }
                else if (mode == GameMode.PuzzleStage)
                {
                    _playerOLabelText.text = $"Puzzle #{XOProgressionSystem.CurrentPuzzleStage}";
                }
                else
                {
                    _playerOLabelText.text = $"Player 2 ({rightSym})";
                }
            }
            if (_playerOScoreText != null)
            {
                _playerOScoreText.rectTransform.offsetMin = new Vector2(-104f, labelBottom);
                _playerOScoreText.rectTransform.offsetMax = new Vector2(-20f, -4f);
            }

            RefreshScoresOnly();

            if (_playerXHpBarObj != null) _playerXHpBarObj.SetActive(isTower2);
            if (_bossOHpBarObj != null) _bossOHpBarObj.SetActive(isTower2);
            if (_playerXShieldPillObj != null)
            {
                bool showShield = isTower2 && XORoguelikeRunManager.PlayerShield > 0;
                _playerXShieldPillObj.SetActive(showShield);
                if (showShield && _playerXShieldText != null)
                    _playerXShieldText.text = $"SH {XORoguelikeRunManager.PlayerShield}";
            }
            if (isTower2)
            {
                if (_playerXHpFillImg != null)
                {
                    float pRatio = Mathf.Clamp01(XORoguelikeRunManager.PlayerHp / (float)Mathf.Max(1, XORoguelikeRunManager.PlayerMaxHp));
                    _playerXHpFillImg.fillAmount = pRatio;
                    _playerXHpFillImg.color = pRatio <= 0.25f ? XOProceduralAssets.ColCoral : XOProceduralAssets.ColMint;
                }
                if (_bossOHpFillImg != null)
                {
                    float bRatio = Mathf.Clamp01(XORoguelikeRunManager.BossHp / (float)Mathf.Max(1, XORoguelikeRunManager.BossMaxHp));
                    _bossOHpFillImg.fillAmount = bRatio;
                    _bossOHpFillImg.color = bRatio <= 0.30f ? XOUIColors.Amber500 : XOProceduralAssets.ColCoral;
                }
            }

            bool isLeftTurn = _engine.CurrentTurn == leftPiece;
            Color leftActiveBg = leftPiece == CellPiece.X ? XOUIColors.Sky200 : XOUIColors.Rose200;
            Color rightActiveBg = rightPiece == CellPiece.X ? XOUIColors.Sky200 : XOUIColors.Rose200;
            if (_playerXCardBg != null) _playerXCardBg.color = isLeftTurn ? leftActiveBg : XOUIColors.Slate50;
            if (_playerOCardBg != null) _playerOCardBg.color = !isLeftTurn ? rightActiveBg : XOUIColors.Slate50;
            if (_playerXRT != null) _playerXRT.localScale = Vector3.one;
            if (_playerORT != null) _playerORT.localScale = Vector3.one;

            UpdateTimerVisual(turnTimeLimit);

            if (_modeQuickBtnText != null)
            {
                _modeQuickBtnText.text = isTower2
                    ? $"T2 Relics · F{XORoguelikeRunManager.CurrentFloor}/{XORoguelikeCatalog.FloorCount}"
                    : (mode == GameMode.TowerClimb
                        ? $"Relics · F{XORoguelikeRunManager.CurrentFloor}/{XORoguelikeCatalog.FloorCount}"
                        : FormatBattleModeChip(mode, _engine.VariantRule, _engine.BoardSize));
            }

            // Basic Mode has Settings button + NO Mode chip + NO Powers; Tower has Relics chip + Powers + NO Settings.
            bool showPowers = isTowerAny;
            bool hasPendingConfirm = _store != null && _store.PendingConfirmCell.IsValid && _engine.State == MatchState.Playing;
            if (_rulesChipRT != null) _rulesChipRT.gameObject.SetActive(isTowerAny);
            if (_settingsBtnObj != null) _settingsBtnObj.SetActive(!showPowers);
            if (_primaryDockRTs[0] != null) _primaryDockRTs[0].gameObject.SetActive(!hasPendingConfirm);
            if (_primaryDockRTs[1] != null) _primaryDockRTs[1].gameObject.SetActive(!hasPendingConfirm);
            if (_primaryDockRTs[2] != null) _primaryDockRTs[2].gameObject.SetActive(!hasPendingConfirm && showPowers);
            if (_confirmBarObj != null && _confirmBarObj.activeSelf != hasPendingConfirm) RefreshPendingConfirmUI(mode);
            if (!showPowers) ClosePowersDrawer();

            // Right counter pill only appears in Tower (hands left) or Puzzle (moves left).
            bool showCounter = false;
            if (_turnCounterObj != null && _turnCounterText != null)
            {
                if (mode == GameMode.PuzzleStage && _store.CurrentPuzzle != null)
                {
                    showCounter = true;
                    _turnCounterText.text = $"{_store.PuzzleMovesLeft} moves";
                }
                else if (isTowerAny)
                {
                    showCounter = true;
                    TowerFloorBlind blind = XORoguelikeRunManager.GetActiveBlind();
                    int handsLeft = Mathf.Max(0, XORoguelikeRunManager.GetMoveLimit(blind, _store.Coins) - XORoguelikeRunManager.PlayerMovesThisMatch);
                    _turnCounterText.text = $"{handsLeft} hands";
                }
                _turnCounterObj.SetActive(showCounter);
            }

            if (StatusBannerText != null)
            {
                StatusBannerText.alignment = showCounter ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter;
                StatusBannerText.rectTransform.offsetMin = new Vector2(showCounter ? 30f : 24f, 20f);
                StatusBannerText.rectTransform.offsetMax = new Vector2(showCounter ? (_lastIsLandscape ? -206f : -232f) : -24f, -4f);

                // Keep active Bomb/Freeze/Swap, Hint, or Confirm Move prompts visible until cleared.
                bool preservePrompt = _store.SkillTargeting != ActiveSkillTargeting.None
                    || _store.ActiveHintCell.IsValid
                    || _store.PendingConfirmCell.IsValid;
                if (!preservePrompt)
                {
                    string activeSym = _engine.CurrentTurn == CellPiece.X ? "X" : "O";
                    string turnOwner;
                    if (_store.IsAIThinking)
                    {
                        turnOwner = $"AI ({activeSym}) is thinking...";
                    }
                    else if (mode == GameMode.TwoPlayerLocal)
                    {
                        turnOwner = isLeftTurn ? $"Player 1 turn ({leftSym})" : $"Player 2 turn ({rightSym})";
                    }
                    else
                    {
                        turnOwner = isLeftTurn ? $"Your turn ({leftSym})" : $"Opponent turn ({rightSym})";
                    }

                    if (mode == GameMode.PuzzleStage && _store.CurrentPuzzle != null)
                    {
                        StatusBannerText.text = $"{_store.CurrentPuzzle.title}";
                    }
                    else if (isTower2)
                    {
                        TowerFloorBlind blind = XORoguelikeRunManager.GetActiveBlind();
                        StatusBannerText.text = $"T2 Floor {blind.floorNumber} · {turnOwner} · Drain Boss HP!";
                    }
                    else if (mode == GameMode.TowerClimb)
                    {
                        TowerFloorBlind blind = XORoguelikeRunManager.GetActiveBlind();
                        StatusBannerText.text = $"Floor {blind.floorNumber} · {turnOwner}";
                    }
                    else
                    {
                        StatusBannerText.text = $"{turnOwner} · Connect {_engine.WinLength}";
                    }
                }
            }
        }

        public void RefreshScoresOnly()
        {
            if (_lastMode == GameMode.Tower2)
            {
                if (_playerXScoreText != null) _playerXScoreText.text = XORoguelikeRunManager.PlayerHp.ToString();
                if (_playerOScoreText != null) _playerOScoreText.text = XORoguelikeRunManager.BossHp.ToString();
                return;
            }
            if (_playerXScoreText != null) _playerXScoreText.text = _store.ScoreX.ToString();
            if (_playerOScoreText != null) _playerOScoreText.text = _store.ScoreO.ToString();
        }

        public void UpdateTimerVisual(float turnTimeLimit)
        {
            if (_turnTimerFillImg == null) return;
            float ratio = (turnTimeLimit > 0.01f) ? Mathf.Clamp01(_store.TurnTimerRemaining / turnTimeLimit) : 1f;
            _turnTimerFillImg.fillAmount = ratio;
            _turnTimerFillImg.color = (ratio < 0.28f) ? XOProceduralAssets.ColCoral : XOProceduralAssets.ColMint;
        }

        /// <summary>Updates tactical stock count badges on Hint/Undo/Powers &amp; drawer buttons plus active targeting highlights.</summary>
        public void RefreshBottomActionBadges()
        {
            bool isPuzzle = _lastMode == GameMode.PuzzleStage;
            int undoTotal = _store.UndoStock + (XORoguelikeRunManager.IsTowerMatchActive ? XORoguelikeRunManager.FreeUndosRemainingThisMatch : 0);
            int powersTotal = _store.BombStock + _store.FreezeStock + _store.SwapStock;
            SetBadge(_hintBadgeText, _hintBadgeBg, _store.HintStock, isPuzzle, freeWhenEmptyInPuzzle: true);
            SetBadge(_undoBadgeText, _undoBadgeBg, undoTotal, isPuzzle, freeWhenEmptyInPuzzle: true);
            SetBadge(_powersBadgeText, _powersBadgeBg, powersTotal, isPuzzle, freeWhenEmptyInPuzzle: false);
            SetBadge(_bombBadgeText, _bombBadgeBg, _store.BombStock, isPuzzle, freeWhenEmptyInPuzzle: false);
            SetBadge(_freezeBadgeText, _freezeBadgeBg, _store.FreezeStock, isPuzzle, freeWhenEmptyInPuzzle: false);
            SetBadge(_swapBadgeText, _swapBadgeBg, _store.SwapStock, isPuzzle, freeWhenEmptyInPuzzle: false);
            RefreshSkillTargetingVisuals();
        }

        /// <summary>Highlights whichever targeting skill (Bomb/Freeze/Swap) is currently armed on both the drawer and primary Powers button.</summary>
        public void RefreshSkillTargetingVisuals()
        {
            ActiveSkillTargeting current = _store != null ? _store.SkillTargeting : ActiveSkillTargeting.None;
            for (int i = 0; i < _targetingSkillVisuals.Count; i++)
            {
                SkillTileVisual s = _targetingSkillVisuals[i];
                bool armed = current == s.targetingMode;
                if (s.bg != null) s.bg.color = armed ? XOUIColors.Amber400 : s.defaultBg;
                if (s.label != null)
                {
                    s.label.text = armed ? "Cancel" : s.defaultLabel;
                    s.label.color = armed ? XOProceduralAssets.ColInk : s.defaultTxt;
                }
                if (s.iconPulse != null) s.iconPulse.enabled = armed;
            }

            // Mirror armed targeting state onto the primary "Powers" button for instant 1-tap awareness & cancel.
            bool anyArmed = current != ActiveSkillTargeting.None;
            if (_powersBtnBg != null) _powersBtnBg.color = anyArmed ? XOUIColors.Amber400 : XOProceduralAssets.ColLilac;
            if (_powersBtnLabel != null)
            {
                _powersBtnLabel.text = anyArmed ? "Cancel" : "Powers";
                _powersBtnLabel.color = anyArmed ? XOProceduralAssets.ColInk : Color.white;
            }
            if (_powersBtnIcon != null)
            {
                _powersBtnIcon.sprite = current switch
                {
                    ActiveSkillTargeting.BombDestroy => XOProceduralAssets.IconBomb,
                    ActiveSkillTargeting.FreezeTile  => XOProceduralAssets.IconFreeze,
                    ActiveSkillTargeting.SwapPiece   => XOProceduralAssets.IconSwap,
                    _                                => XOProceduralAssets.IconLightning
                };
            }
            if (_powersBtnPulse != null) _powersBtnPulse.enabled = anyArmed;
        }

        private static void SetBadge(Text badgeText, Image badgeBg, int stock, bool isPuzzle = false, bool freeWhenEmptyInPuzzle = false)
        {
            bool hasStock = stock > 0;
            if (hasStock)
            {
                if (badgeText != null) { badgeText.text = stock.ToString(); badgeText.color = Color.white; }
                if (badgeBg != null) badgeBg.color = XOProceduralAssets.ColInk;
            }
            else if (isPuzzle)
            {
                if (badgeText != null)
                {
                    badgeText.text = freeWhenEmptyInPuzzle ? "FREE" : "0";
                    badgeText.color = freeWhenEmptyInPuzzle ? XOProceduralAssets.ColInk : Color.white;
                }
                if (badgeBg != null) badgeBg.color = freeWhenEmptyInPuzzle ? XOProceduralAssets.ColMint : XOUIColors.Slate600;
            }
            else
            {
                if (badgeText != null) { badgeText.text = "AD"; badgeText.color = XOProceduralAssets.ColInk; }
                if (badgeBg != null) badgeBg.color = XOUIColors.Amber400;
            }
        }

        /// <summary>Rebuilds equipped Roguelike Relic collectible cards shown in the Battle Relic Deck.</summary>
        public void RefreshBattleRelicBar(GameMode mode)
        {
            if (_relicBarObj == null || _relicIconsContainer == null) return;
            _relicChipRTs.Clear();
            bool isTowerAny = mode == GameMode.TowerClimb || mode == GameMode.Tower2;
            bool show = isTowerAny && XORoguelikeRunManager.EquippedRelics.Count > 0;
            _relicBarObj.SetActive(show);
            if (!show) return;

            for (int i = _relicIconsContainer.childCount - 1; i >= 0; i--)
            {
                Transform child = _relicIconsContainer.GetChild(i);
                child.SetParent(null, false);
                UnityEngine.Object.Destroy(child.gameObject);
            }

            var equipped = XORoguelikeRunManager.EquippedRelics;
            for (int slot = 0; slot < XORoguelikeRunManager.MaxRelicSlots; slot++)
            {
                if (slot >= equipped.Count)
                {
                    GameObject emptySlot = XOUIBuilder.CreateUIObject($"RelicSlotEmpty_{slot}", _relicIconsContainer);
                    Image emptyBg = emptySlot.AddComponent<Image>();
                    emptyBg.sprite = XOProceduralAssets.ModalTraySprite;
                    emptyBg.type = Image.Type.Sliced;
                    emptyBg.color = new Color(0.85f, 0.87f, 0.93f, 0.72f);
                    emptyBg.raycastTarget = false;

                    Text emptyTxt = XOUIBuilder.CreateText(emptySlot.GetComponent<RectTransform>(), _font, $"Slot {slot + 1}", _lastIsLandscape ? 18 : 26, FontStyle.Bold, TextAnchor.MiddleCenter);
                    emptyTxt.color = new Color(XOProceduralAssets.ColMuted.r, XOProceduralAssets.ColMuted.g, XOProceduralAssets.ColMuted.b, 0.70f);
                    continue;
                }

                CaroRelicType relicType = equipped[slot];
                CaroRelic relic = XORoguelikeRunManager.GetRelicData(relicType);
                if (relic == null) continue;

                bool isDisabled = XORoguelikeRunManager.DisabledRelicThisMatch.HasValue
                    && XORoguelikeRunManager.DisabledRelicThisMatch.Value == relicType;
                bool isUsedThisMatch = !isDisabled && XORoguelikeRunManager.IsRelicUsedThisMatch(relicType);
                bool isDimmed = isDisabled || isUsedThisMatch;
                Color rarityCol = relic.GetRarityColor();

                GameObject cardObj = XOUIBuilder.CreateUIObject("RelicChip_" + relic.id, _relicIconsContainer);
                RectTransform cRT = cardObj.GetComponent<RectTransform>();
                _relicChipRTs[relicType] = cRT;

                // Clean modern rounded collectible card (never squishes into an oval pill).
                Image bg = cardObj.AddComponent<Image>();
                bg.sprite = XOProceduralAssets.ModalSoftCardSprite;
                bg.type = Image.Type.Sliced;
                bg.color = isDisabled
                    ? Color.Lerp(XOProceduralAssets.ColCoral, Color.white, 0.86f)
                    : (isUsedThisMatch
                        ? XOUIColors.Slate100
                        : Color.Lerp(rarityCol, Color.white, 0.86f));

                Button btn = cardObj.AddComponent<Button>();
                btn.targetGraphic = bg;
                cardObj.AddComponent<XOButtonFeedback>();
                CaroRelic capturedRelic = relic;
                bool capturedDisabled = isDisabled;
                btn.onClick.AddListener(() => _onRelicClicked?.Invoke(capturedRelic, capturedDisabled));

                // Top-left slot order / combo badge (#1, #1*, x2)
                bool isOverclocked = slot == 0 && XORoguelikeRunManager.HasRelic(CaroRelicType.OverclockCoil);
                bool isMirrored = XORoguelikeRunManager.IsMirroredByPrism(relicType);
                string slotBadge = (!isDimmed && isMirrored) ? "x2" : ((!isDimmed && isOverclocked) ? "#1*" : $"#{slot + 1}");
                Color slotPillBg = (!isDimmed && (isMirrored || isOverclocked)) ? XOUIColors.Violet600 : new Color(0.86f, 0.89f, 0.95f, 0.92f);
                Color slotPillTxt = (!isDimmed && (isMirrored || isOverclocked)) ? Color.white : XOUIColors.Slate700;
                CreateCornerMiniPill(cRT, "SlotBadge", slotBadge, slotPillBg, slotPillTxt, topLeft: true);

                // Top-right status / counter badge (OFF, USED, +3, 2/2, 3/4)
                string statusBadge = GetBattleRelicStatusBadge(relic, isDisabled, isUsedThisMatch, out Color statusBg, out Color statusTxt);
                if (!string.IsNullOrEmpty(statusBadge))
                    CreateCornerMiniPill(cRT, "StatusBadge", statusBadge, statusBg, statusTxt, topLeft: false);

                // Centered vibrant circular Rarity Medallion cradling the Relic icon
                GameObject medallion = XOUIBuilder.CreateUIObject("IconMedallion", cRT);
                RectTransform mRT = medallion.GetComponent<RectTransform>();
                mRT.SetAnchor(new Vector2(0.5f, 0.59f), new Vector2(0.5f, 0.59f));
                mRT.anchoredPosition = Vector2.zero;
                mRT.sizeDelta = new Vector2(56f, 56f);
                Image mImg = medallion.AddComponent<Image>();
                mImg.sprite = XOProceduralAssets.CircleSprite;
                mImg.color = isDimmed
                    ? XOUIColors.Slate200
                    : Color.Lerp(rarityCol, Color.white, 0.24f);
                mImg.raycastTarget = false;

                Image iconImg = XOUIBuilder.CreateIconImage(mRT, relic.GetIcon(), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(38f, 38f));
                if (isDimmed) iconImg.color = new Color(1f, 1f, 1f, isDisabled ? 0.45f : 0.60f);

                // Crisp, readable Relic Name in the dedicated bottom band
                int relicNameSize = _lastIsLandscape ? 20 : 28;
                Text nameTxt = XOUIBuilder.CreateText(cRT, _font, relic.name, relicNameSize, FontStyle.Bold, TextAnchor.MiddleCenter);
                nameTxt.color = isDimmed ? XOProceduralAssets.ColMuted : XOProceduralAssets.ColInk;
                nameTxt.resizeTextForBestFit = true;
                nameTxt.resizeTextMinSize = _lastIsLandscape ? 13 : 18;
                nameTxt.resizeTextMaxSize = relicNameSize;
                nameTxt.horizontalOverflow = HorizontalWrapMode.Wrap;
                nameTxt.verticalOverflow = VerticalWrapMode.Truncate;
                nameTxt.rectTransform.anchorMin = new Vector2(0f, 0f);
                nameTxt.rectTransform.anchorMax = new Vector2(1f, 0.34f);
                nameTxt.rectTransform.offsetMin = new Vector2(6f, 4f);
                nameTxt.rectTransform.offsetMax = new Vector2(-6f, 0f);
            }
        }

        private void CreateCornerMiniPill(RectTransform parent, string name, string label, Color bgCol, Color txtCol, bool topLeft)
        {
            GameObject pill = XOUIBuilder.CreateUIObject(name, parent);
            RectTransform pRT = pill.GetComponent<RectTransform>();
            Vector2 corner = topLeft ? new Vector2(0f, 1f) : new Vector2(1f, 1f);
            pRT.SetAnchor(corner, corner);
            pRT.anchoredPosition = topLeft ? new Vector2(6f, -6f) : new Vector2(-6f, -6f);
            float w = _lastIsLandscape
                ? Mathf.Clamp(22f + label.Length * 10f, 36f, 68f)
                : Mathf.Clamp(28f + label.Length * 14f, 48f, 88f);
            float h = _lastIsLandscape ? 24f : 32f;
            pRT.sizeDelta = new Vector2(w, h);

            Image pBg = pill.AddComponent<Image>();
            pBg.sprite = XOProceduralAssets.PillSprite;
            pBg.type = Image.Type.Sliced;
            pBg.color = bgCol;
            pBg.raycastTarget = false;

            int pillFont = _lastIsLandscape ? 14 : 20;
            Text pTxt = XOUIBuilder.CreateText(pRT, _font, label, pillFont, FontStyle.Bold, TextAnchor.MiddleCenter);
            pTxt.color = txtCol;
            pTxt.resizeTextForBestFit = true;
            pTxt.resizeTextMinSize = _lastIsLandscape ? 10 : 14;
            pTxt.resizeTextMaxSize = pillFont;
            pTxt.raycastTarget = false;
        }

        private string GetBattleRelicStatusBadge(CaroRelic relic, bool isDisabled, bool isUsedThisMatch, out Color bgCol, out Color txtCol)
        {
            bgCol = XOUIColors.Slate200;
            txtCol = XOUIColors.Slate700;
            if (isDisabled)
            {
                bgCol = XOProceduralAssets.ColCoral;
                txtCol = Color.white;
                return "OFF";
            }
            if (relic.type == CaroRelicType.ChronoPocket)
            {
                int rem = XORoguelikeRunManager.FreeUndosRemainingThisMatch;
                int maxUndos = XORoguelikeRunManager.IsMirroredByPrism(CaroRelicType.ChronoPocket) ? 4 : 2;
                bgCol = rem > 0 ? XOUIColors.Sky500 : XOUIColors.Slate600;
                txtCol = Color.white;
                return $"{rem}/{maxUndos}";
            }
            if (isUsedThisMatch)
            {
                bgCol = XOUIColors.Slate600;
                txtCol = Color.white;
                return "USED";
            }
            if (relic.type == CaroRelicType.EmberBrand)
            {
                bgCol = XOUIColors.Amber500;
                txtCol = Color.white;
                return $"+{XORoguelikeRunManager.EmberGrowth}";
            }
            if (relic.type == CaroRelicType.AlchemistStone)
            {
                bgCol = XOUIColors.Amber500;
                txtCol = Color.white;
                return $"{_engine.GetPlayerMadeMovesCount() % 4}/4";
            }
            return null;
        }

        public void ApplyTheme(XOThemePalette theme)
        {
            if (BoardOuterFrameImg != null) BoardOuterFrameImg.color = theme.boardFrameColor.ToUnityColor();
            if (StatusBannerImg != null) StatusBannerImg.color = theme.panelSurfaceColor.ToUnityColor();
            if (StatusBannerText != null) StatusBannerText.color = theme.primaryTextColor.ToUnityColor();
            // Player X and Player O cards always use white/light-pastel backgrounds, so keep dark ink text for contrast.
            if (_playerXLabelText != null) _playerXLabelText.color = XOProceduralAssets.ColInk;
            if (_playerOLabelText != null) _playerOLabelText.color = XOProceduralAssets.ColInk;
            CellPiece leftPiece = _store.GetLeftCardPiece(_lastMode);
            CellPiece rightPiece = _store.GetRightCardPiece(_lastMode);
            if (_playerXScoreText != null) _playerXScoreText.color = (leftPiece == CellPiece.X ? theme.xColor : theme.oColor).ToUnityColor();
            if (_playerOScoreText != null) _playerOScoreText.color = (rightPiece == CellPiece.X ? theme.xColor : theme.oColor).ToUnityColor();
        }

        /// <summary>Scales the nominal battle frame to the viewport and places the minimalist big-scale HUD, board, and 3-button dock.</summary>
        public void ApplyResponsiveLayout(float refW, float refH, bool isLandscape, int boardSize, float safeLeft = 0f, float safeRight = 0f, float safeTop = 0f, float safeBottom = 0f)
        {
            if (RootObj == null || _frameRT == null) return;

            bool hasRelics = _relicBarObj != null && _relicBarObj.activeSelf;

            if (!isLandscape)
            {
                // Full-viewport mobile-first portrait Battle layout:
                // - Giant edge-to-edge 1056x1056 board occupies ~45% of modern phone screen height (2341px -> 45.1%!)
                // - Big readable top controls, Player X/O scorecards, Turn Banner, and chunky bottom 3-button thumb dock!
                const float headerReserve = 118f;
                float availW = Mathf.Max(320f, refW - safeLeft - safeRight);
                float availH = Mathf.Max(320f, refH - safeTop - safeBottom - headerReserve);

                float portraitH = Mathf.Clamp(availH, 1620f, 2180f);
                _frameSize = new Vector2(1080f, portraitH);
                _frameRT.sizeDelta = _frameSize;

                float k = Mathf.Min(1.0f, Mathf.Min(availW / _frameSize.x, availH / _frameSize.y));
                _frameRT.localScale = new Vector3(k, k, 1f);

                float extraOuterH = Mathf.Max(0f, availH - portraitH * k);
                float topGap = Mathf.Min(extraOuterH * 0.35f, 44f);
                float centerY = refH * 0.5f - (safeTop + headerReserve + topGap) - (portraitH * k * 0.5f);
                _frameRT.anchoredPosition = new Vector2((safeLeft - safeRight) * 0.5f, centerY);

                float tallT = Mathf.Clamp01((portraitH - 1620f) / 520f);
                float row1H = Mathf.Lerp(88f, 106f, tallT);
                float scoreH = Mathf.Lerp(108f, 132f, tallT);
                float bannerH = Mathf.Lerp(88f, 108f, tallT);
                float hudGap = Mathf.Lerp(10f, 16f, tallT);

                // Row 1: Big crisp match controls (Basic Settings / Tower Relics, Reset; Home lives in SharedHeaderBar).
                float y = Mathf.Lerp(6f, 16f, tallT);
                bool isTowerAny = _lastMode == GameMode.TowerClimb || _lastMode == GameMode.Tower2;
                bool showBasicSettings = !isTowerAny;
                if (_backBtnRT != null) _backBtnRT.gameObject.SetActive(false);
                if (_rulesChipRT != null) _rulesChipRT.gameObject.SetActive(isTowerAny);
                if (_settingsBtnObj != null) _settingsBtnObj.SetActive(showBasicSettings);
                if (showBasicSettings)
                {
                    Place(_settingsBtnRT, 14f, y, 518f, row1H);
                    Place(_resetBtnRT, 548f, y, 518f, row1H);
                }
                else
                {
                    Place(_rulesChipRT, 14f, y, 518f, row1H);
                    Place(_resetBtnRT, 548f, y, 518f, row1H);
                }
                y += row1H + hudGap;

                // Row 2: BIG side-by-side Player X / O Scorecards.
                Place(_playerXRT, 14f, y, 518f, scoreH);
                Place(_playerORT, 548f, y, 518f, scoreH);
                y += scoreH + hudGap;

                // Row 3: Unified Turn & Status Banner with embedded timer.
                Place(_turnBannerRT, 14f, y, 1052f, bannerH);
                y += bannerH + Mathf.Lerp(12f, 24f, tallT);

                // Bottom thumb dock: 2 clean 50/50 tiles (Hint, Undo) in Basic Mode; 3 tiles (+ Powers) in Tower 1.0 / 2.0.
                bool showPowers = isTowerAny;
                bool hasPendingConfirm = _confirmBarObj != null && _confirmBarObj.activeSelf;
                if (_primaryDockRTs[0] != null) _primaryDockRTs[0].gameObject.SetActive(!hasPendingConfirm);
                if (_primaryDockRTs[1] != null) _primaryDockRTs[1].gameObject.SetActive(!hasPendingConfirm);
                if (_primaryDockRTs[2] != null) _primaryDockRTs[2].gameObject.SetActive(!hasPendingConfirm && showPowers);
                int dockCount = showPowers ? 3 : 2;
                const float gap = 18f;
                float dockH = Mathf.Lerp(178f, 218f, tallT);
                float dockY = portraitH - dockH - Mathf.Lerp(18f, 36f, tallT);
                float tileW = (1052f - (dockCount - 1) * gap) / dockCount;
                for (int i = 0; i < dockCount; i++)
                {
                    Place(_primaryDockRTs[i], 14f + (tileW + gap) * i, dockY, tileW, dockH);
                }
                Place(_confirmBarRT, 14f, dockY, 1052f, dockH);

                // GIANT edge-to-edge board centered cleanly between HUD/Relic Deck and thumb dock
                float relicBarH = Mathf.Lerp(134f, 152f, tallT);
                float relicH = hasRelics ? relicBarH : 0f;
                Place(_relicBarRT, 14f, y, 1052f, relicBarH);
                float boardZoneTop = y + (hasRelics ? relicH + 12f : 0f);
                float boardZoneBottom = dockY - Mathf.Lerp(24f, 60f, tallT);
                float maxBoardSpan = Mathf.Min(1056f, Mathf.Max(680f, boardZoneBottom - boardZoneTop));
                float boardSizePx = hasRelics ? Mathf.Min(1016f, maxBoardSpan) : maxBoardSpan;
                float boardY = boardZoneTop + Mathf.Max(0f, (boardZoneBottom - boardZoneTop - boardSizePx) * 0.45f);
                Place(BoardOuterFrameRT, (1080f - boardSizePx) * 0.5f, boardY, boardSizePx, boardSizePx);

                // Floating 3D Powers drawer pops right above the dock under the player's thumb.
                Place(_powersDrawerRT, 14f, dockY - 216f, 1052f, 198f);
            }
            else
            {
                _frameSize = new Vector2(1920f, 1080f);
                _frameRT.sizeDelta = _frameSize;
                float availW = Mathf.Max(320f, refW - safeLeft - safeRight);
                float availH = Mathf.Max(320f, refH - safeTop - safeBottom);
                float k = Mathf.Min(1f, Mathf.Min(availW / _frameSize.x, availH / _frameSize.y));
                _frameRT.localScale = new Vector3(k, k, 1f);
                _frameRT.anchoredPosition = new Vector2((safeLeft - safeRight) * 0.5f, (safeBottom - safeTop) * 0.5f);

                Place(BoardOuterFrameRT, 90f, 122f, 900f, 900f);

                const float x0 = 1040f, w = 790f;
                bool isTowerAny = _lastMode == GameMode.TowerClimb || _lastMode == GameMode.Tower2;
                bool showBasicSettings = !isTowerAny;
                if (_backBtnRT != null) _backBtnRT.gameObject.SetActive(false);
                if (_rulesChipRT != null) _rulesChipRT.gameObject.SetActive(isTowerAny);
                if (_settingsBtnObj != null) _settingsBtnObj.SetActive(showBasicSettings);
                if (showBasicSettings)
                {
                    Place(_settingsBtnRT, x0, 122f, 385f, 78f);
                    Place(_resetBtnRT, x0 + 405f, 122f, 385f, 78f);
                }
                else
                {
                    Place(_rulesChipRT, x0, 122f, 385f, 78f);
                    Place(_resetBtnRT, x0 + 405f, 122f, 385f, 78f);
                }

                float cardW = (w - 20f) * 0.5f;
                Place(_playerXRT, x0, 214f, cardW, 100f);
                Place(_playerORT, x0 + cardW + 20f, 214f, cardW, 100f);

                Place(_turnBannerRT, x0, 328f, w, 78f);
                // Spacious collectible Relic Deck (4 crisp cards, zero squishing!)
                Place(_relicBarRT, x0, 422f, w, 166f);

                bool showPowers = isTowerAny;
                bool hasPendingConfirm = _confirmBarObj != null && _confirmBarObj.activeSelf;
                if (_primaryDockRTs[0] != null) _primaryDockRTs[0].gameObject.SetActive(!hasPendingConfirm);
                if (_primaryDockRTs[1] != null) _primaryDockRTs[1].gameObject.SetActive(!hasPendingConfirm);
                if (_primaryDockRTs[2] != null) _primaryDockRTs[2].gameObject.SetActive(!hasPendingConfirm && showPowers);
                int dockCount = showPowers ? 3 : 2;
                float dockY = hasRelics ? 606f : 444f;
                const float gap = 20f, dockH = 184f;
                float tileW = (w - (dockCount - 1) * gap) / dockCount;
                for (int i = 0; i < dockCount; i++)
                {
                    Place(_primaryDockRTs[i], x0 + (tileW + gap) * i, dockY, tileW, dockH);
                }
                Place(_confirmBarRT, x0, dockY, w, dockH);

                // On Desktop, Powers drawer opens cleanly below the 3 primary tiles without covering HUD.
                Place(_powersDrawerRT, x0, dockY + dockH + 18f, w, 180f);
            }

            int activeDockCount = (_lastMode == GameMode.TowerClimb || _lastMode == GameMode.Tower2) ? 3 : 2;
            ApplyPrimaryDockAlignment(activeDockCount, isLandscape);
            ApplyResponsiveTypography(isLandscape, activeDockCount == 2);
            _lastIsLandscape = isLandscape;
            ResizeBoardGridCells(boardSize);
        }

        private void ApplyPrimaryDockAlignment(int dockCount, bool isLandscape)
        {
            for (int i = 0; i < 3; i++)
            {
                if (_primaryDockIconRTs[i] != null)
                {
                    _primaryDockIconRTs[i].SetAnchor(new Vector2(0.5f, 0.64f), new Vector2(0.5f, 0.5f));
                    _primaryDockIconRTs[i].anchoredPosition = Vector2.zero;
                }
                if (_primaryDockLabels[i] != null)
                {
                    _primaryDockLabels[i].alignment = TextAnchor.MiddleCenter;
                    _primaryDockLabels[i].rectTransform.anchorMin = new Vector2(0f, 0f);
                    _primaryDockLabels[i].rectTransform.anchorMax = new Vector2(1f, 0.36f);
                    _primaryDockLabels[i].rectTransform.offsetMin = new Vector2(8f, 12f);
                    _primaryDockLabels[i].rectTransform.offsetMax = new Vector2(-8f, 0f);
                }
                if (_primaryDockBadgeRTs[i] != null)
                {
                    _primaryDockBadgeRTs[i].SetAnchor(new Vector2(1f, 1f), new Vector2(1f, 1f));
                    _primaryDockBadgeRTs[i].anchoredPosition = new Vector2(-16f, -16f);
                }
            }
        }

        private void ApplyResponsiveTypography(bool isLandscape, bool twoButtonDock)
        {
            int row1Font = isLandscape ? 26 : 46;
            int row1Min = isLandscape ? 17 : 28;
            SetResponsiveTextSize(_settingsBtnText, row1Font, row1Min);
            SetResponsiveTextSize(_resetBtnText, row1Font, row1Min);
            SetResponsiveTextSize(_modeQuickBtnText, row1Font, row1Min);

            float row1Icon = isLandscape ? 42f : 54f;
            float row1TextH = isLandscape ? 56f : 76f;
            SetSquareLayoutElement(_settingsBtnIconLE, row1Icon);
            SetSquareLayoutElement(_resetBtnIconLE, row1Icon);
            if (_settingsBtnTextLE != null) _settingsBtnTextLE.preferredHeight = row1TextH;
            if (_resetBtnTextLE != null) _resetBtnTextLE.preferredHeight = row1TextH;

            int cardLblSize = isLandscape ? 28 : 44;
            int cardLblMin = isLandscape ? 16 : 26;
            SetResponsiveTextSize(_playerXLabelText, cardLblSize, cardLblMin);
            SetResponsiveTextSize(_playerOLabelText, cardLblSize, cardLblMin);

            int scoreSize = isLandscape ? 48 : 64;
            int scoreMin = isLandscape ? 26 : 38;
            SetResponsiveTextSize(_playerXScoreText, scoreSize, scoreMin);
            SetResponsiveTextSize(_playerOScoreText, scoreSize, scoreMin);

            SetResponsiveTextSize(StatusBannerText, isLandscape ? 29 : 42, isLandscape ? 18 : 26);
            SetResponsiveTextSize(_turnCounterText, isLandscape ? 22 : 34, isLandscape ? 16 : 22);
            if (_turnCounterRT != null)
            {
                _turnCounterRT.sizeDelta = isLandscape ? new Vector2(162f, 44f) : new Vector2(204f, 54f);
                _turnCounterRT.anchoredPosition = new Vector2(isLandscape ? -20f : -14f, 6f);
            }

            int dockLabelSize = isLandscape ? 31 : 50;
            int dockLabelMin = isLandscape ? 20 : 32;
            for (int i = 0; i < _skillLabels.Count; i++)
                SetResponsiveTextSize(_skillLabels[i], dockLabelSize, dockLabelMin);

            Vector2 defaultIconSize = isLandscape ? new Vector2(76f, 76f) : new Vector2(88f, 88f);
            for (int i = 0; i < _skillIconRTs.Count; i++)
                if (_skillIconRTs[i] != null) _skillIconRTs[i].sizeDelta = defaultIconSize;

            int badgeSize = isLandscape ? 23 : 36;
            int badgeMin = isLandscape ? 16 : 22;
            for (int i = 0; i < _skillBadgeTexts.Count; i++)
                SetResponsiveTextSize(_skillBadgeTexts[i], badgeSize, badgeMin);

            Vector2 badgeRectSize = isLandscape ? new Vector2(58f, 40f) : new Vector2(82f, 54f);
            for (int i = 0; i < _skillBadgeRTs.Count; i++)
                if (_skillBadgeRTs[i] != null) _skillBadgeRTs[i].sizeDelta = badgeRectSize;

            SetResponsiveTextSize(_confirmBtnText, isLandscape ? 32 : 48, isLandscape ? 22 : 30);
            SetResponsiveTextSize(_cancelBtnText, isLandscape ? 28 : 42, isLandscape ? 20 : 26);
        }

        private static void SetSquareLayoutElement(LayoutElement le, float size)
        {
            if (le == null) return;
            le.minWidth = size;
            le.preferredWidth = size;
            le.minHeight = size;
            le.preferredHeight = size;
        }

        private static void SetResponsiveTextSize(Text txt, int size, int minSize)
        {
            if (txt == null) return;
            txt.fontSize = size;
            txt.resizeTextForBestFit = true;
            txt.resizeTextMinSize = minSize;
            txt.resizeTextMaxSize = size;
        }

        private static string FormatBattleModeChip(GameMode mode, XOVariantRule variant, int boardSize)
        {
            if (mode == GameMode.PuzzleStage) return $"Puzzle #{XOProgressionSystem.CurrentPuzzleStage} · Modes";
            string vLabel = variant switch
            {
                XOVariantRule.Infinite3x3    => "Infinite 3×3",
                XOVariantRule.GravityDrop    => "Gravity 8×8",
                XOVariantRule.StrictCaro     => $"Strict {boardSize}×{boardSize}",
                XOVariantRule.ChaosMinefield => $"Chaos {boardSize}×{boardSize}",
                XOVariantRule.GobbletStack   => "Gobblet 4×4",
                _                            => $"Classic {boardSize}×{boardSize}"
            };
            return $"Mode · {vLabel}";
        }

        /// <summary>Positions a centre-anchored rect inside the frame from top-left pixel coordinates (x, y, width, height).</summary>
        private void Place(RectTransform rt, float x, float y, float w, float h)
        {
            if (rt == null) return;
            rt.SetAnchor(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            rt.sizeDelta = new Vector2(w, h);
            rt.anchoredPosition = new Vector2(x + w * 0.5f - _frameSize.x * 0.5f, _frameSize.y * 0.5f - (y + h * 0.5f));
        }
    }
}
