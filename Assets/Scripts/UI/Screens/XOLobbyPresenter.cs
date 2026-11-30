using System;
using UnityEngine;
using UnityEngine.UI;
using XOPlayable.Ads;
using XOPlayable.Core;
using XOPlayable.Visuals;

namespace XOPlayable.UI
{
    /// <summary>
    /// Builds and refreshes the Lobby screen (Top Header Bar, Rank &amp; Quest Hero Card,
    /// Tower of Champions banner, Quick-Access Hub buttons, and Play Now CTA).
    /// </summary>
    public sealed class XOLobbyPresenter
    {
        private readonly Font _font;
        private readonly XOGameStateStore _store;
        private readonly XOAudioManager _audio;

        public GameObject RootObj { get; private set; }
        public RectTransform RootRT { get; private set; }

        public Image HeaderCardImg { get; private set; }
        public Image QuestCardImg { get; private set; }
        public Text MissionText { get; private set; }
        public RectTransform CoinChipRT { get; private set; }

        private RectTransform _sharedHeaderRT;
        private Text _coinsText;
        private XOScalePopper _coinIconPopper;
        private XOScalePopper _coinTextPopper;
        private int _lastDisplayedCoins = -1;
        private Text _rankTitleText;
        private Image _rankBadgeImg;
        private GameObject _streakChipObj;
        private RectTransform _streakChipRT;
        private Text _streakBadgeText;
        private GameObject _chestChipObj;
        private RectTransform _chestChipRT;
        private GameObject _homeBtnObj;
        private RectTransform _homeBtnRT;
        private Text _chestBadgeText;
        private Image _chestFillImg;
        private XOPulseAnim _chestIconPulse;
        private Button _soundBtn;
        private RectTransform _soundBtnRT;
        private Image _soundIconImg;
        private RectTransform _guideBtnRT;
        private Text _guideBtnText;
        private Button _installBtn;
        private RectTransform _installBtnRT;

        // Lobby body. Everything lives in a nominal-size frame (1080x1920 portrait, 1920x1080 landscape)
        // that is positioned with top-left pixel coordinates and scaled to fit the viewport.
        private RectTransform _frameRT;
        private XOLobbyBoardDemo _demo;
        private RectTransform _demoRT;
        private RectTransform _wordmarkRT;
        private Text _wordmarkText;
        private Image _wordmarkXImg;
        private Image _wordmarkOImg;
        private RectTransform _rankChipRT;
        private RectTransform _playCtaRT;
        private RectTransform _towerCtaRT;
        private RectTransform _towerIconRT;
        private XOPulseAnim _towerIconPulse;
        private RectTransform _towerFloorBadgeRT;
        private RectTransform _tower2CtaRT;
        private RectTransform _modePillRT;
        private RectTransform _settingsPillRT;
        private RectTransform _missionRT;
        private readonly RectTransform[] _tileRTs = new RectTransform[3];
        private readonly RectTransform[] _tileIconRTs = new RectTransform[3];
        private readonly Text[] _tileLabels = new Text[3];
        private RectTransform _playTagRT;
        private Text _playModeTagText;
        private Text _towerCtaTitleText;
        private Text _towerCtaSubText;
        private Text _towerFloorBadgeText;
        private Text _tower2CtaSubText;
        private Text _tower2FloorBadgeText;
        private Image _spinDotImg;
        private XOPulseAnim _spinDotPulse;
        private Image _missionRewardPillImg;
        private RectTransform _missionRewardPillRT;
        private Text _missionLabelText;
        private Text _missionRewardText;
        private RectTransform _mygBadgeRT;
        private Image _mygBadgeBgImg;
        private Text _mygByText;
        private Image _mygLogoImg;
        private Text _playCtaBtnText;
        private Text _playCtaSubText;
        private Button _modePillBtn;
        private Vector2 _frameSize = new Vector2(1080f, 1920f);
        private bool _lastIsLandscape;
        private bool IsTower2Visible => _store != null && _store.ShowTower2;

        private readonly Action _onPlayNow;
        private readonly Action _onOpenModeSelect;
        private readonly Action _onOpenSettings;
        private readonly Action _onOpenTower;
        private readonly Action _onOpenTower2;
        private readonly Action _onOpenShop;
        private readonly Action _onOpenLeaderboard;
        private readonly Action _onOpenLuckyWheel;
        private readonly Action _onChestClicked;
        private readonly Action _onFreeCoinsClicked;

        public XOLobbyPresenter(
            Font font,
            XOGameStateStore store,
            XOAudioManager audio,
            Action onPlayNow,
            Action onOpenModeSelect,
            Action onOpenTower,
            Action onOpenShop,
            Action onOpenLeaderboard,
            Action onOpenLuckyWheel,
            Action onChestClicked,
            Action onFreeCoinsClicked,
            Action onOpenSettings = null,
            Action onOpenTower2 = null)
        {
            _font = font;
            _store = store;
            _audio = audio;
            _onPlayNow = onPlayNow;
            _onOpenModeSelect = onOpenModeSelect;
            _onOpenSettings = onOpenSettings;
            _onOpenTower = onOpenTower;
            _onOpenTower2 = onOpenTower2;
            _onOpenShop = onOpenShop;
            _onOpenLeaderboard = onOpenLeaderboard;
            _onOpenLuckyWheel = onOpenLuckyWheel;
            _onChestClicked = onChestClicked;
            _onFreeCoinsClicked = onFreeCoinsClicked;
        }

        /// <summary>Creates the shared top header: big readable chips; hides non-essential Streak &amp; Chest during Battle.</summary>
        public RectTransform BuildSharedHeader(Transform canvasTransform, bool showStoreInstallButton, Action onHomeClicked, Action onOpenGuide = null)
        {
            GameObject headerObj = XOUIBuilder.CreateUIObject("SharedHeaderBar", canvasTransform);
            _sharedHeaderRT = headerObj.GetComponent<RectTransform>();
            _sharedHeaderRT.SetAnchor(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f));
            _sharedHeaderRT.sizeDelta = new Vector2(1080f, 104f);

            // Kept as an invisible graphic so existing theme code and raycast blocking behave as before.
            HeaderCardImg = headerObj.AddComponent<Image>();
            HeaderCardImg.color = new Color(1f, 1f, 1f, 0f);
            HeaderCardImg.raycastTarget = false;

            const float inset = 22f;

            // Left: BIG mobile-scale coins chip & lobby-only win streak chip.
            Button coinsBtn = XOUIBuilder.CreateIcon3DButton(_sharedHeaderRT, _font, XOProceduralAssets.IconCoin, "150", new Vector2(258f, 90f), XOUIColors.Yellow100, XOProceduralAssets.ColInk, 38);
            coinsBtn.name = "CoinChip";
            RectTransform cRT = coinsBtn.GetComponent<RectTransform>();
            CoinChipRT = cRT;
            cRT.SetAnchor(new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f));
            cRT.anchoredPosition = new Vector2(inset + 129f, 0f);
            _coinsText = coinsBtn.GetComponentInChildren<Text>();
            _coinsText.resizeTextForBestFit = true;
            _coinsText.resizeTextMinSize = 22;
            _coinsText.resizeTextMaxSize = 38;
            _coinsText.rectTransform.offsetMax = new Vector2(-68f, -2f);
            _coinTextPopper = _coinsText.gameObject.AddComponent<XOScalePopper>();
            Transform coinIco = coinsBtn.transform.Find("BtnIcon");
            if (coinIco != null) _coinIconPopper = coinIco.gameObject.AddComponent<XOScalePopper>();
            coinsBtn.onClick.AddListener(() => _onFreeCoinsClicked?.Invoke());

            GameObject plus = XOUIBuilder.CreateUIObject("PlusDot", cRT);
            RectTransform plusRT = plus.GetComponent<RectTransform>();
            plusRT.SetAnchor(new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f));
            plusRT.anchoredPosition = new Vector2(-36f, 3f);
            plusRT.sizeDelta = new Vector2(50f, 50f);
            Image plusImg = plus.AddComponent<Image>();
            plusImg.sprite = XOProceduralAssets.CircleSprite;
            plusImg.color = XOProceduralAssets.ColMint;
            plusImg.raycastTarget = false;
            Text plusTxt = XOUIBuilder.CreateText(plusRT, _font, "+", 38, FontStyle.Bold, TextAnchor.MiddleCenter);
            plusTxt.color = XOProceduralAssets.ColInk;

            GameObject streakObj = XOUIBuilder.CreateUIObject("StreakChip", _sharedHeaderRT);
            _streakChipObj = streakObj;
            RectTransform stRT = streakObj.GetComponent<RectTransform>();
            _streakChipRT = stRT;
            stRT.SetAnchor(new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f));
            stRT.anchoredPosition = new Vector2(inset + 258f + 12f + 102f, 0f);
            stRT.sizeDelta = new Vector2(204f, 90f);
            Image stBg = streakObj.AddComponent<Image>();
            stBg.sprite = XOProceduralAssets.Button3DSprite;
            stBg.type = Image.Type.Sliced;
            stBg.color = XOUIColors.Amber100;
            stBg.raycastTarget = false;
            XOUIBuilder.CreateIconImage(stRT, XOProceduralAssets.IconFlame, new Vector2(0f, 0.5f), new Vector2(40f, 3f), new Vector2(46f, 46f));
            _streakBadgeText = XOUIBuilder.CreateText(stRT, _font, "0 streak", 29, FontStyle.Bold, TextAnchor.MiddleCenter);
            _streakBadgeText.resizeTextForBestFit = true;
            _streakBadgeText.resizeTextMinSize = 18;
            _streakBadgeText.resizeTextMaxSize = 29;
            _streakBadgeText.rectTransform.offsetMin = new Vector2(66f, 4f);
            _streakBadgeText.rectTransform.offsetMax = new Vector2(-10f, -2f);
            _streakBadgeText.color = XOUIColors.Amber700;

            // Right: install (optional), sound, guide, lobby-only chest / battle-only home.
            float right = inset;
            if (showStoreInstallButton)
            {
                _installBtn = XOUIBuilder.Create3DButton(_sharedHeaderRT, _font, "GET", new Vector2(104f, 90f), XOProceduralAssets.ColMint, XOProceduralAssets.ColInk, 30);
                RectTransform instRT = _installBtn.GetComponent<RectTransform>();
                _installBtnRT = instRT;
                instRT.SetAnchor(new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f));
                instRT.anchoredPosition = new Vector2(-(right + 52f), 0f);
                _installBtn.onClick.AddListener(() => XOPlayableAdsBridge.Instance?.TriggerInstallCTA());
                right += 104f + 10f;
            }

            _soundBtn = XOUIBuilder.Create3DButton(_sharedHeaderRT, _font, "", new Vector2(88f, 90f), Color.white, XOProceduralAssets.ColInk, 18);
            _soundBtn.name = "SoundButton";
            RectTransform sndRT = _soundBtn.GetComponent<RectTransform>();
            _soundBtnRT = sndRT;
            sndRT.SetAnchor(new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f));
            sndRT.anchoredPosition = new Vector2(-(right + 44f), 0f);
            _soundIconImg = XOUIBuilder.CreateIconImage(sndRT, XOProceduralAssets.IconSoundOn, new Vector2(0.5f, 0.5f), new Vector2(0f, 3f), new Vector2(52f, 52f));
            _soundBtn.onClick.AddListener(() =>
            {
                _audio.ToggleMute();
                RefreshHeaderSoundIcon();
            });
            right += 88f + 10f;

            Button guideBtn = XOUIBuilder.Create3DButton(_sharedHeaderRT, _font, "?", new Vector2(88f, 90f), XOUIColors.Sky100, XOUIColors.Sky600, 42);
            guideBtn.name = "GuideButton";
            RectTransform gdRT = guideBtn.GetComponent<RectTransform>();
            _guideBtnRT = gdRT;
            _guideBtnText = guideBtn.GetComponentInChildren<Text>();
            gdRT.SetAnchor(new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f));
            gdRT.anchoredPosition = new Vector2(-(right + 44f), 0f);
            guideBtn.onClick.AddListener(() => onOpenGuide?.Invoke());
            right += 88f + 10f;

            Button homeBtn = XOUIBuilder.Create3DButton(_sharedHeaderRT, _font, "", new Vector2(88f, 90f), Color.white, XOProceduralAssets.ColInk, 18);
            homeBtn.name = "HomeButton";
            _homeBtnObj = homeBtn.gameObject;
            RectTransform hmRT = homeBtn.GetComponent<RectTransform>();
            _homeBtnRT = hmRT;
            hmRT.SetAnchor(new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f));
            hmRT.anchoredPosition = new Vector2(-(right + 44f), 0f);
            XOUIBuilder.CreateIconImage(hmRT, XOProceduralAssets.IconHome, new Vector2(0.5f, 0.5f), new Vector2(0f, 3f), new Vector2(52f, 52f));
            homeBtn.onClick.AddListener(() => onHomeClicked?.Invoke());
            _homeBtnObj.SetActive(false);

            Button chestBtn = XOUIBuilder.CreateIcon3DButton(_sharedHeaderRT, _font, XOProceduralAssets.IconChest, "0/3", new Vector2(182f, 90f), XOUIColors.Violet200, XOUIColors.Violet800, 34);
            chestBtn.name = "ChestChip";
            _chestChipObj = chestBtn.gameObject;
            RectTransform chRT = chestBtn.GetComponent<RectTransform>();
            _chestChipRT = chRT;
            chRT.SetAnchor(new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f));
            chRT.anchoredPosition = new Vector2(-(right + 91f), 0f);
            _chestBadgeText = chestBtn.GetComponentInChildren<Text>();
            _chestBadgeText.resizeTextForBestFit = true;
            _chestBadgeText.resizeTextMinSize = 20;
            _chestBadgeText.resizeTextMaxSize = 34;
            _chestFillImg = chestBtn.GetComponent<Image>();
            Transform chestIco = chestBtn.transform.Find("BtnIcon");
            if (chestIco != null)
            {
                _chestIconPulse = chestIco.gameObject.AddComponent<XOPulseAnim>();
                _chestIconPulse.scaleAmount = 0.14f;
                _chestIconPulse.tiltDegrees = 10f;
                _chestIconPulse.speed = 5.0f;
                _chestIconPulse.enabled = false;
            }
            chestBtn.onClick.AddListener(() => _onChestClicked?.Invoke());

            return _sharedHeaderRT;
        }

        /// <summary>Aligns the shared header flush left/right with content below and scales mobile portrait typography.</summary>
        public void ApplyHeaderLayout(float sideInset, bool isLandscape)
        {
            float coinW = isLandscape ? 258f : 286f;
            float coinH = isLandscape ? 90f : 94f;
            if (CoinChipRT != null)
            {
                CoinChipRT.sizeDelta = new Vector2(coinW, coinH);
                CoinChipRT.anchoredPosition = new Vector2(sideInset + coinW * 0.5f, 0f);
            }
            if (_streakChipRT != null)
            {
                _streakChipRT.sizeDelta = new Vector2(isLandscape ? 204f : 220f, coinH);
                _streakChipRT.anchoredPosition = new Vector2(sideInset + coinW + 12f + (isLandscape ? 102f : 110f), 0f);
            }

            float right = sideInset;
            if (_installBtnRT != null && _installBtn != null && _installBtn.gameObject.activeSelf)
            {
                _installBtnRT.anchoredPosition = new Vector2(-(right + 52f), 0f);
                right += 104f + 10f;
            }
            if (_soundBtnRT != null)
            {
                _soundBtnRT.anchoredPosition = new Vector2(-(right + 44f), 0f);
                right += 88f + 10f;
            }
            if (_guideBtnRT != null)
            {
                _guideBtnRT.anchoredPosition = new Vector2(-(right + 44f), 0f);
                right += 88f + 10f;
            }
            if (_homeBtnRT != null) _homeBtnRT.anchoredPosition = new Vector2(-(right + 44f), 0f);
            if (_chestChipRT != null)
            {
                float chestW = isLandscape ? 182f : 200f;
                float chestH = isLandscape ? 90f : 94f;
                _chestChipRT.sizeDelta = new Vector2(chestW, chestH);
                _chestChipRT.anchoredPosition = new Vector2(-(right + chestW * 0.5f), 0f);
            }

            if (_coinsText != null)
            {
                _coinsText.fontSize = isLandscape ? 38 : 48;
                _coinsText.resizeTextMinSize = isLandscape ? 22 : 28;
                _coinsText.resizeTextMaxSize = isLandscape ? 38 : 48;
            }
            if (_guideBtnText != null) _guideBtnText.fontSize = isLandscape ? 42 : 52;
            if (_streakBadgeText != null)
            {
                _streakBadgeText.fontSize = isLandscape ? 29 : 38;
                _streakBadgeText.resizeTextMinSize = isLandscape ? 18 : 24;
                _streakBadgeText.resizeTextMaxSize = isLandscape ? 29 : 38;
            }
            if (_chestBadgeText != null)
            {
                _chestBadgeText.fontSize = isLandscape ? 34 : 42;
                _chestBadgeText.resizeTextMinSize = isLandscape ? 20 : 26;
                _chestBadgeText.resizeTextMaxSize = isLandscape ? 34 : 42;
            }
        }

        /// <summary>Declutters the top header during Battle by hiding Lobby-only Streak and Chest chips and showing Battle Home.</summary>
        public void SetBattleMode(bool isBattle)
        {
            if (_streakChipObj != null) _streakChipObj.SetActive(!isBattle);
            if (_chestChipObj != null) _chestChipObj.SetActive(!isBattle);
            if (_homeBtnObj != null) _homeBtnObj.SetActive(isBattle);
        }

        /// <summary>Builds the full minimalist Lobby screen hierarchy.</summary>
        public void Build(Transform canvasTransform)
        {
            RootObj = XOUIBuilder.CreateUIObject("LobbyScreenRoot", canvasTransform);
            RootRT = RootObj.GetComponent<RectTransform>();

            GameObject frame = XOUIBuilder.CreateUIObject("LobbyFrame", RootRT);
            _frameRT = frame.GetComponent<RectTransform>();
            _frameRT.SetAnchor(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            _frameRT.sizeDelta = _frameSize;

            BuildHero();
            BuildPlayCta();
            BuildTowerCta();
            BuildPills();
            BuildMissionStrip();
            BuildTiles();
            BuildBrandFooter();

            ApplyTheme(_store.ActiveTheme);
        }

        private void BuildHero()
        {
            GameObject demoObj = XOUIBuilder.CreateUIObject("HeroBoardDemo", _frameRT);
            _demoRT = demoObj.GetComponent<RectTransform>();
            _demoRT.SetAnchor(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            _demoRT.sizeDelta = new Vector2(600f, 600f);
            _demo = demoObj.AddComponent<XOLobbyBoardDemo>();
            _demo.Build(_demoRT, 600f);

            GameObject wm = XOUIBuilder.CreateUIObject("Wordmark", _frameRT);
            _wordmarkRT = wm.GetComponent<RectTransform>();
            _wordmarkRT.SetAnchor(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            _wordmarkRT.sizeDelta = new Vector2(620f, 108f);
            _wordmarkXImg = XOUIBuilder.CreateIconImage(_wordmarkRT, XOProceduralAssets.XPieceSprite, new Vector2(0.5f, 0.5f), new Vector2(-270f, 0f), new Vector2(68f, 68f));
            XOPulseAnim xSway = _wordmarkXImg.gameObject.AddComponent<XOPulseAnim>();
            xSway.scaleAmount = 0.06f;
            xSway.tiltDegrees = 8f;
            xSway.speed = 2.4f;
            _wordmarkOImg = XOUIBuilder.CreateIconImage(_wordmarkRT, XOProceduralAssets.OPieceSprite, new Vector2(0.5f, 0.5f), new Vector2(270f, 0f), new Vector2(68f, 68f));
            XOPulseAnim oSway = _wordmarkOImg.gameObject.AddComponent<XOPulseAnim>();
            oSway.scaleAmount = 0.06f;
            oSway.tiltDegrees = -8f;
            oSway.speed = 2.4f;
            _wordmarkText = XOUIBuilder.CreateText(_wordmarkRT, _font, "Gomoku Tower", 78, FontStyle.Bold, TextAnchor.MiddleCenter);
            _wordmarkText.resizeTextForBestFit = true;
            _wordmarkText.resizeTextMinSize = 44;
            _wordmarkText.resizeTextMaxSize = 76;
            Shadow wmOutline = _wordmarkText.gameObject.AddComponent<Shadow>();
            wmOutline.effectColor = new Color(1f, 1f, 1f, 0.65f);
            wmOutline.effectDistance = new Vector2(0f, -2f);
            _wordmarkText.rectTransform.offsetMin = new Vector2(106f, 0f);
            _wordmarkText.rectTransform.offsetMax = new Vector2(-106f, 0f);

            GameObject chip = XOUIBuilder.CreateUIObject("RankChip", _frameRT);
            _rankChipRT = chip.GetComponent<RectTransform>();
            _rankChipRT.SetAnchor(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            _rankChipRT.sizeDelta = new Vector2(560f, 68f);
            _rankBadgeImg = chip.AddComponent<Image>();
            _rankBadgeImg.sprite = XOProceduralAssets.Pill3DSprite;
            _rankBadgeImg.type = Image.Type.Sliced;
            _rankBadgeImg.raycastTarget = false;
            XOUIBuilder.CreateIconImage(_rankChipRT, XOProceduralAssets.IconTrophy, new Vector2(0f, 0.5f), new Vector2(42f, 2f), new Vector2(46f, 46f));
            _rankTitleText = XOUIBuilder.CreateText(_rankChipRT, _font, "Bronze Novice · 660 ELO", 31, FontStyle.Bold, TextAnchor.MiddleCenter);
            _rankTitleText.resizeTextForBestFit = true;
            _rankTitleText.resizeTextMinSize = 22;
            _rankTitleText.resizeTextMaxSize = 31;
            _rankTitleText.rectTransform.offsetMin = new Vector2(74f, 2f);
            _rankTitleText.rectTransform.offsetMax = new Vector2(-22f, -2f);
        }

        private void BuildPlayCta()
        {
            Button playBtn = XOUIBuilder.Create3DButton(_frameRT, _font, "Play", new Vector2(1024f, 180f), XOProceduralAssets.ColMint, XOProceduralAssets.ColInk, 64);
            playBtn.name = "PlayButton";
            _playCtaRT = playBtn.GetComponent<RectTransform>();
            _playCtaRT.SetAnchor(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            playBtn.onClick.AddListener(() => _onPlayNow?.Invoke());

            Image playStar = XOUIBuilder.CreateIconImage(_playCtaRT, XOProceduralAssets.IconNewGame, new Vector2(0f, 0.5f), new Vector2(74f, 5f), new Vector2(92f, 92f));
            XOPulseAnim playPulse = playStar.gameObject.AddComponent<XOPulseAnim>();
            playPulse.scaleAmount = 0.08f;
            playPulse.tiltDegrees = 6f;
            playPulse.speed = 3.5f;

            _playCtaBtnText = playBtn.GetComponentInChildren<Text>();
            _playCtaBtnText.alignment = TextAnchor.MiddleLeft;
            _playCtaBtnText.resizeTextForBestFit = true;
            _playCtaBtnText.resizeTextMinSize = 42;
            _playCtaBtnText.resizeTextMaxSize = 64;
            _playCtaBtnText.rectTransform.anchorMin = new Vector2(0f, 0.44f);
            _playCtaBtnText.rectTransform.anchorMax = new Vector2(1f, 1f);
            _playCtaBtnText.rectTransform.offsetMin = new Vector2(156f, 2f);
            _playCtaBtnText.rectTransform.offsetMax = new Vector2(-190f, -12f);

            _playCtaSubText = XOUIBuilder.CreateText(_playCtaRT, _font, "", 30, FontStyle.Bold, TextAnchor.MiddleLeft);
            _playCtaSubText.name = "PlaySubtitle";
            _playCtaSubText.color = XOUIColors.Slate700;
            _playCtaSubText.resizeTextForBestFit = true;
            _playCtaSubText.resizeTextMinSize = 22;
            _playCtaSubText.resizeTextMaxSize = 30;
            _playCtaSubText.rectTransform.anchorMin = new Vector2(0f, 0f);
            _playCtaSubText.rectTransform.anchorMax = new Vector2(1f, 0.44f);
            _playCtaSubText.rectTransform.offsetMin = new Vector2(156f, 18f);
            _playCtaSubText.rectTransform.offsetMax = new Vector2(-190f, -2f);

            GameObject tagPill = XOUIBuilder.CreateUIObject("PlayModeTag", _playCtaRT);
            RectTransform tagRT = tagPill.GetComponent<RectTransform>();
            _playTagRT = tagRT;
            tagRT.SetAnchor(new Vector2(1f, 0.5f), new Vector2(1f, 0.5f));
            tagRT.anchoredPosition = new Vector2(-22f, 5f);
            tagRT.sizeDelta = new Vector2(154f, 64f);
            Image tagBg = tagPill.AddComponent<Image>();
            tagBg.sprite = XOProceduralAssets.PillSprite;
            tagBg.type = Image.Type.Sliced;
            tagBg.color = XOUIColors.Emerald800;
            tagBg.raycastTarget = true;
            Button tagBtn = tagPill.AddComponent<Button>();
            tagBtn.targetGraphic = tagBg;
            tagPill.AddComponent<XOButtonFeedback>();
            tagBtn.onClick.AddListener(() => _onOpenSettings?.Invoke());
            _playModeTagText = XOUIBuilder.CreateText(tagRT, _font, "10×10", 29, FontStyle.Bold, TextAnchor.MiddleCenter);
            _playModeTagText.resizeTextForBestFit = true;
            _playModeTagText.resizeTextMinSize = 20;
            _playModeTagText.resizeTextMaxSize = 29;
            _playModeTagText.color = Color.white;
        }

        private void BuildTowerCta()
        {
            // Left / Primary card: Tower (or Tower 1.0 when Tower 2.0 toggle is enabled in Settings)
            Button towerBtn = XOUIBuilder.Create3DButton(_frameRT, _font, "Tower", new Vector2(440f, 180f), XOProceduralAssets.ColLilac, Color.white, 44);
            towerBtn.name = "TowerHeroButton";
            _towerCtaRT = towerBtn.GetComponent<RectTransform>();
            _towerCtaRT.SetAnchor(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            towerBtn.onClick.AddListener(() => _onOpenTower?.Invoke());

            Image towerCrown = XOUIBuilder.CreateIconImage(_towerCtaRT, XOProceduralAssets.IconCrown, new Vector2(0f, 0.5f), new Vector2(84f, 5f), new Vector2(96f, 96f));
            _towerIconRT = towerCrown.rectTransform;
            _towerIconPulse = towerCrown.gameObject.AddComponent<XOPulseAnim>();
            _towerIconPulse.scaleAmount = 0.07f;
            _towerIconPulse.tiltDegrees = 5f;
            _towerIconPulse.speed = 3.2f;

            _towerCtaTitleText = towerBtn.GetComponentInChildren<Text>();
            _towerCtaTitleText.alignment = TextAnchor.MiddleLeft;
            _towerCtaTitleText.resizeTextForBestFit = true;
            _towerCtaTitleText.resizeTextMinSize = 40;
            _towerCtaTitleText.resizeTextMaxSize = 60;
            _towerCtaTitleText.rectTransform.anchorMin = new Vector2(0f, 0.44f);
            _towerCtaTitleText.rectTransform.anchorMax = new Vector2(1f, 1f);
            _towerCtaTitleText.rectTransform.offsetMin = new Vector2(156f, 2f);
            _towerCtaTitleText.rectTransform.offsetMax = new Vector2(-190f, -12f);
            Shadow towerOutline = _towerCtaTitleText.gameObject.AddComponent<Shadow>();
            towerOutline.effectColor = new Color(0.22f, 0.12f, 0.45f, 0.48f);
            towerOutline.effectDistance = new Vector2(0f, -2f);

            _towerCtaSubText = XOUIBuilder.CreateText(_towerCtaRT, _font, "Classic · 10 Floors", 30, FontStyle.Bold, TextAnchor.MiddleLeft);
            _towerCtaSubText.name = "TowerSubtitle";
            _towerCtaSubText.color = new Color(0.96f, 0.94f, 1f, 0.95f);
            _towerCtaSubText.resizeTextForBestFit = true;
            _towerCtaSubText.resizeTextMinSize = 22;
            _towerCtaSubText.resizeTextMaxSize = 30;
            _towerCtaSubText.rectTransform.anchorMin = new Vector2(0f, 0f);
            _towerCtaSubText.rectTransform.anchorMax = new Vector2(1f, 0.44f);
            _towerCtaSubText.rectTransform.offsetMin = new Vector2(156f, 18f);
            _towerCtaSubText.rectTransform.offsetMax = new Vector2(-190f, -2f);

            GameObject floorBadge = XOUIBuilder.CreateUIObject("TowerFloorBadge", _towerCtaRT);
            RectTransform fbRT = floorBadge.GetComponent<RectTransform>();
            _towerFloorBadgeRT = fbRT;
            fbRT.SetAnchor(new Vector2(1f, 0.5f), new Vector2(1f, 0.5f));
            fbRT.anchoredPosition = new Vector2(-22f, 5f);
            fbRT.sizeDelta = new Vector2(154f, 64f);
            Image fbImg = floorBadge.AddComponent<Image>();
            fbImg.sprite = XOProceduralAssets.PillSprite;
            fbImg.type = Image.Type.Sliced;
            fbImg.color = XOUIColors.Violet800;
            fbImg.raycastTarget = false;
            _towerFloorBadgeText = XOUIBuilder.CreateText(fbRT, _font, "F1/10", 29, FontStyle.Bold, TextAnchor.MiddleCenter);
            _towerFloorBadgeText.resizeTextForBestFit = true;
            _towerFloorBadgeText.resizeTextMinSize = 20;
            _towerFloorBadgeText.resizeTextMaxSize = 29;
            _towerFloorBadgeText.color = XOUIColors.Yellow100;

            // Right card: NEW Tower 2.0 (Boss HP + Shape-Capture Relics!)
            Button t2Btn = XOUIBuilder.Create3DButton(_frameRT, _font, "Tower 2.0", new Vector2(564f, 180f), XOProceduralAssets.ColCoral, Color.white, 48);
            t2Btn.name = "Tower2HeroButton";
            _tower2CtaRT = t2Btn.GetComponent<RectTransform>();
            _tower2CtaRT.SetAnchor(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            t2Btn.onClick.AddListener(() => _onOpenTower2?.Invoke());

            Image flameIco = XOUIBuilder.CreateIconImage(_tower2CtaRT, XOProceduralAssets.IconFlame, new Vector2(0f, 0.5f), new Vector2(60f, 4f), new Vector2(82f, 82f));
            XOPulseAnim flamePulse = flameIco.gameObject.AddComponent<XOPulseAnim>();
            flamePulse.scaleAmount = 0.09f;
            flamePulse.tiltDegrees = 7f;
            flamePulse.speed = 3.6f;

            Text t2Title = t2Btn.GetComponentInChildren<Text>();
            t2Title.alignment = TextAnchor.MiddleLeft;
            t2Title.resizeTextForBestFit = true;
            t2Title.resizeTextMinSize = 30;
            t2Title.resizeTextMaxSize = 48;
            t2Title.rectTransform.anchorMin = new Vector2(0f, 0.44f);
            t2Title.rectTransform.anchorMax = new Vector2(1f, 1f);
            t2Title.rectTransform.offsetMin = new Vector2(114f, 2f);
            t2Title.rectTransform.offsetMax = new Vector2(-108f, -12f);
            Shadow t2Out = t2Title.gameObject.AddComponent<Shadow>();
            t2Out.effectColor = new Color(0.45f, 0.08f, 0.14f, 0.48f);
            t2Out.effectDistance = new Vector2(0f, -2f);

            _tower2CtaSubText = XOUIBuilder.CreateText(_tower2CtaRT, _font, "Boss HP · +/×/2×2 Combos", 25, FontStyle.Bold, TextAnchor.MiddleLeft);
            _tower2CtaSubText.color = new Color(1f, 0.96f, 0.88f, 0.96f);
            _tower2CtaSubText.resizeTextForBestFit = true;
            _tower2CtaSubText.resizeTextMinSize = 18;
            _tower2CtaSubText.resizeTextMaxSize = 25;
            _tower2CtaSubText.rectTransform.anchorMin = new Vector2(0f, 0f);
            _tower2CtaSubText.rectTransform.anchorMax = new Vector2(1f, 0.44f);
            _tower2CtaSubText.rectTransform.offsetMin = new Vector2(114f, 18f);
            _tower2CtaSubText.rectTransform.offsetMax = new Vector2(-118f, -2f);

            // Top-right "NEW" sparkle badge on Tower 2.0
            GameObject newPill = XOUIBuilder.CreateUIObject("Tower2NewPill", _tower2CtaRT);
            RectTransform npRT = newPill.GetComponent<RectTransform>();
            npRT.SetAnchor(new Vector2(1f, 1f), new Vector2(1f, 1f));
            npRT.anchoredPosition = new Vector2(-14f, -14f);
            npRT.sizeDelta = new Vector2(86f, 38f);
            Image npImg = newPill.AddComponent<Image>();
            npImg.sprite = XOProceduralAssets.PillSprite;
            npImg.type = Image.Type.Sliced;
            npImg.color = XOProceduralAssets.ColSun;
            npImg.raycastTarget = false;
            Text npTxt = XOUIBuilder.CreateText(npRT, _font, "NEW", 20, FontStyle.Bold, TextAnchor.MiddleCenter);
            npTxt.color = XOProceduralAssets.ColInk;

            // Bottom-right floor/HP badge on Tower 2.0
            GameObject t2Badge = XOUIBuilder.CreateUIObject("Tower2FloorBadge", _tower2CtaRT);
            RectTransform t2bRT = t2Badge.GetComponent<RectTransform>();
            t2bRT.SetAnchor(new Vector2(1f, 0f), new Vector2(1f, 0f));
            t2bRT.anchoredPosition = new Vector2(-14f, 18f);
            t2bRT.sizeDelta = new Vector2(102f, 44f);
            Image t2bImg = t2Badge.AddComponent<Image>();
            t2bImg.sprite = XOProceduralAssets.PillSprite;
            t2bImg.type = Image.Type.Sliced;
            t2bImg.color = new Color(0.50f, 0.08f, 0.16f, 0.92f);
            t2bImg.raycastTarget = false;
            _tower2FloorBadgeText = XOUIBuilder.CreateText(t2bRT, _font, "F1/10", 21, FontStyle.Bold, TextAnchor.MiddleCenter);
            _tower2FloorBadgeText.resizeTextForBestFit = true;
            _tower2FloorBadgeText.resizeTextMinSize = 14;
            _tower2FloorBadgeText.resizeTextMaxSize = 21;
            _tower2FloorBadgeText.color = XOUIColors.Yellow100;

            ApplyTowerCtaCardMetrics(!IsTower2Visible);
        }

        private void ApplyTowerCtaCardMetrics(bool fullWidth)
        {
            if (fullWidth)
            {
                bool isPortrait = !_lastIsLandscape;
                if (_towerIconRT != null)
                {
                    _towerIconRT.SetAnchor(new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f));
                    _towerIconRT.anchoredPosition = new Vector2(74f, 5f);
                    _towerIconRT.sizeDelta = new Vector2(92f, 92f);
                }
                if (_towerCtaTitleText != null)
                {
                    _towerCtaTitleText.rectTransform.anchorMin = new Vector2(0f, 0.44f);
                    _towerCtaTitleText.rectTransform.anchorMax = new Vector2(1f, 1f);
                    _towerCtaTitleText.rectTransform.offsetMin = new Vector2(142f, 2f);
                    _towerCtaTitleText.rectTransform.offsetMax = isPortrait ? new Vector2(-214f, -8f) : new Vector2(-196f, -12f);
                    _towerCtaTitleText.fontSize = isPortrait ? 80 : 60;
                    _towerCtaTitleText.resizeTextMinSize = isPortrait ? 52 : 40;
                    _towerCtaTitleText.resizeTextMaxSize = isPortrait ? 80 : 60;
                }
                if (_towerCtaSubText != null)
                {
                    _towerCtaSubText.rectTransform.anchorMin = new Vector2(0f, 0f);
                    _towerCtaSubText.rectTransform.anchorMax = new Vector2(1f, 0.44f);
                    _towerCtaSubText.rectTransform.offsetMin = isPortrait ? new Vector2(142f, 16f) : new Vector2(142f, 18f);
                    _towerCtaSubText.rectTransform.offsetMax = isPortrait ? new Vector2(-214f, -2f) : new Vector2(-196f, -2f);
                    _towerCtaSubText.fontSize = isPortrait ? 40 : 30;
                    _towerCtaSubText.resizeTextMinSize = isPortrait ? 26 : 22;
                    _towerCtaSubText.resizeTextMaxSize = isPortrait ? 40 : 30;
                }
                if (_towerFloorBadgeRT != null)
                {
                    _towerFloorBadgeRT.SetAnchor(new Vector2(1f, 0.5f), new Vector2(1f, 0.5f));
                    _towerFloorBadgeRT.anchoredPosition = new Vector2(-22f, 5f);
                    _towerFloorBadgeRT.sizeDelta = isPortrait ? new Vector2(182f, 74f) : new Vector2(158f, 64f);
                }
                if (_towerFloorBadgeText != null)
                {
                    _towerFloorBadgeText.fontSize = isPortrait ? 42 : 29;
                    _towerFloorBadgeText.resizeTextMinSize = isPortrait ? 26 : 20;
                    _towerFloorBadgeText.resizeTextMaxSize = isPortrait ? 42 : 29;
                }
            }
            else
            {
                if (_towerIconRT != null)
                {
                    _towerIconRT.SetAnchor(new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f));
                    _towerIconRT.anchoredPosition = new Vector2(56f, 4f);
                    _towerIconRT.sizeDelta = new Vector2(72f, 72f);
                }
                if (_towerCtaTitleText != null)
                {
                    _towerCtaTitleText.rectTransform.anchorMin = new Vector2(0f, 0.44f);
                    _towerCtaTitleText.rectTransform.anchorMax = new Vector2(1f, 1f);
                    _towerCtaTitleText.rectTransform.offsetMin = new Vector2(104f, 2f);
                    _towerCtaTitleText.rectTransform.offsetMax = new Vector2(-18f, -12f);
                    _towerCtaTitleText.resizeTextMinSize = 28;
                    _towerCtaTitleText.resizeTextMaxSize = 44;
                }
                if (_towerCtaSubText != null)
                {
                    _towerCtaSubText.rectTransform.anchorMin = new Vector2(0f, 0f);
                    _towerCtaSubText.rectTransform.anchorMax = new Vector2(1f, 0.44f);
                    _towerCtaSubText.rectTransform.offsetMin = new Vector2(104f, 18f);
                    _towerCtaSubText.rectTransform.offsetMax = new Vector2(-106f, -2f);
                    _towerCtaSubText.resizeTextMinSize = 17;
                    _towerCtaSubText.resizeTextMaxSize = 24;
                }
                if (_towerFloorBadgeRT != null)
                {
                    _towerFloorBadgeRT.SetAnchor(new Vector2(1f, 0f), new Vector2(1f, 0f));
                    _towerFloorBadgeRT.anchoredPosition = new Vector2(-14f, 18f);
                    _towerFloorBadgeRT.sizeDelta = new Vector2(88f, 44f);
                }
                if (_towerFloorBadgeText != null)
                {
                    _towerFloorBadgeText.resizeTextMinSize = 14;
                    _towerFloorBadgeText.resizeTextMaxSize = 21;
                }
            }
        }

        private void BuildPills()
        {
            _modePillBtn = XOUIBuilder.CreateIcon3DButton(_frameRT, _font, XOProceduralAssets.IconNewGame, "Modes · Puzzles", new Vector2(634f, 96f), XOUIColors.Sky100, XOUIColors.Sky600, 32);
            _modePillBtn.name = "ChangeRulesButton";
            _modePillRT = _modePillBtn.GetComponent<RectTransform>();
            Text mTxt = _modePillBtn.GetComponentInChildren<Text>();
            if (mTxt != null) { mTxt.resizeTextForBestFit = true; mTxt.resizeTextMinSize = 21; mTxt.resizeTextMaxSize = 32; }
            _modePillBtn.onClick.AddListener(() => _onOpenModeSelect?.Invoke());
            _modePillRT.gameObject.SetActive(false);

            Button settingsBtn = XOUIBuilder.CreateIcon3DButton(_frameRT, _font, XOProceduralAssets.IconSwap, "Settings", new Vector2(372f, 96f), XOUIColors.Violet100, XOUIColors.Violet800, 32);
            settingsBtn.name = "LobbySettingsButton";
            _settingsPillRT = settingsBtn.GetComponent<RectTransform>();
            Text sTxt = settingsBtn.GetComponentInChildren<Text>();
            if (sTxt != null) { sTxt.resizeTextForBestFit = true; sTxt.resizeTextMinSize = 21; sTxt.resizeTextMaxSize = 32; }
            settingsBtn.onClick.AddListener(() => _onOpenSettings?.Invoke());
            _settingsPillRT.gameObject.SetActive(false);
        }

        private void BuildMissionStrip()
        {
            GameObject obj = XOUIBuilder.CreateUIObject("MissionStrip", _frameRT);
            _missionRT = obj.GetComponent<RectTransform>();
            _missionRT.SetAnchor(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            _missionRT.sizeDelta = new Vector2(1024f, 110f);

            QuestCardImg = obj.AddComponent<Image>();
            QuestCardImg.sprite = XOProceduralAssets.Button3DSprite;
            QuestCardImg.type = Image.Type.Sliced;
            QuestCardImg.raycastTarget = false;

            GameObject badge = XOUIBuilder.CreateUIObject("MissionIconTile", _missionRT);
            RectTransform bRT = badge.GetComponent<RectTransform>();
            bRT.SetAnchor(new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f));
            bRT.anchoredPosition = new Vector2(74f, 4f);
            bRT.sizeDelta = new Vector2(80f, 80f);
            Image bImg = badge.AddComponent<Image>();
            bImg.sprite = XOProceduralAssets.Button3DSprite;
            bImg.type = Image.Type.Sliced;
            bImg.color = XOProceduralAssets.ColSun;
            bImg.raycastTarget = false;
            XOUIBuilder.CreateIconImage(bRT, XOProceduralAssets.IconHint, new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), new Vector2(52f, 52f));

            _missionLabelText = XOUIBuilder.CreateText(_missionRT, _font, "Daily mission", 25, FontStyle.Bold, TextAnchor.MiddleLeft);
            _missionLabelText.color = XOUIColors.Amber600;
            _missionLabelText.resizeTextForBestFit = true;
            _missionLabelText.resizeTextMinSize = 18;
            _missionLabelText.resizeTextMaxSize = 25;
            _missionLabelText.rectTransform.anchorMin = new Vector2(0f, 0.52f);
            _missionLabelText.rectTransform.anchorMax = new Vector2(1f, 1f);
            _missionLabelText.rectTransform.offsetMin = new Vector2(114f, 2f);
            _missionLabelText.rectTransform.offsetMax = new Vector2(-196f, -10f);

            MissionText = XOUIBuilder.CreateText(_missionRT, _font, "Win a match within 15 moves", 30, FontStyle.Bold, TextAnchor.MiddleLeft);
            MissionText.resizeTextForBestFit = true;
            MissionText.resizeTextMinSize = 20;
            MissionText.resizeTextMaxSize = 30;
            MissionText.rectTransform.anchorMin = new Vector2(0f, 0f);
            MissionText.rectTransform.anchorMax = new Vector2(1f, 0.52f);
            MissionText.rectTransform.offsetMin = new Vector2(114f, 12f);
            MissionText.rectTransform.offsetMax = new Vector2(-196f, -2f);

            GameObject rewPill = XOUIBuilder.CreateUIObject("MissionRewardPill", _missionRT);
            RectTransform rpRT = rewPill.GetComponent<RectTransform>();
            _missionRewardPillRT = rpRT;
            rpRT.SetAnchor(new Vector2(1f, 0.5f), new Vector2(1f, 0.5f));
            rpRT.anchoredPosition = new Vector2(-22f, 4f);
            rpRT.sizeDelta = new Vector2(158f, 64f);
            _missionRewardPillImg = rewPill.AddComponent<Image>();
            _missionRewardPillImg.sprite = XOProceduralAssets.PillSprite;
            _missionRewardPillImg.type = Image.Type.Sliced;
            _missionRewardPillImg.color = XOUIColors.Amber100;
            _missionRewardPillImg.raycastTarget = false;

            _missionRewardText = XOUIBuilder.CreateText(rpRT, _font, "+25", 34, FontStyle.Bold, TextAnchor.MiddleRight);
            _missionRewardText.color = XOUIColors.Amber700;
            _missionRewardText.rectTransform.offsetMin = new Vector2(8f, 0f);
            _missionRewardText.rectTransform.offsetMax = new Vector2(-58f, 0f);
            XOUIBuilder.CreateIconImage(rpRT, XOProceduralAssets.IconCoin, new Vector2(1f, 0.5f), new Vector2(-32f, 0f), new Vector2(44f, 44f));
        }

        private void BuildTiles()
        {
            // 3 wide, chunky bottom hub tiles (Tower Mode is promoted right under Play).
            _tileRTs[0] = BuildTile("Shop", XOProceduralAssets.IconSkinShop, XOProceduralAssets.ColSky, Color.white, _onOpenShop, out _tileIconRTs[0], out _tileLabels[0]);
            _tileRTs[1] = BuildTile("Rivals", XOProceduralAssets.IconLeaderboard, XOProceduralAssets.ColPeach, XOProceduralAssets.ColInk, _onOpenLeaderboard, out _tileIconRTs[1], out _tileLabels[1]);
            _tileRTs[2] = BuildTile("Spin", XOProceduralAssets.IconLuckyWheel, XOProceduralAssets.ColSun, XOProceduralAssets.ColInk, _onOpenLuckyWheel, out _tileIconRTs[2], out _tileLabels[2]);

            GameObject dot = XOUIBuilder.CreateUIObject("SpinReadyDot", _tileRTs[2]);
            RectTransform dotRT = dot.GetComponent<RectTransform>();
            dotRT.SetAnchor(new Vector2(1f, 1f), new Vector2(1f, 1f));
            dotRT.anchoredPosition = new Vector2(-20f, -20f);
            dotRT.sizeDelta = new Vector2(36f, 36f);
            _spinDotImg = dot.AddComponent<Image>();
            _spinDotImg.sprite = XOProceduralAssets.CircleSprite;
            _spinDotImg.color = XOProceduralAssets.ColCoral;
            _spinDotImg.raycastTarget = false;
            _spinDotPulse = dot.AddComponent<XOPulseAnim>();
            _spinDotPulse.scaleAmount = 0.22f;
            _spinDotPulse.tiltDegrees = 0f;
            _spinDotPulse.speed = 5.2f;
        }

        private RectTransform BuildTile(string label, Sprite icon, Color bg, Color textColor, Action onClick, out RectTransform iconRT, out Text labelTxt)
        {
            Button btn = XOUIBuilder.Create3DButton(_frameRT, _font, label, new Vector2(326f, 274f), bg, textColor, 42);
            btn.name = "Tile_" + label;
            btn.onClick.AddListener(() => onClick?.Invoke());
            RectTransform rt = btn.GetComponent<RectTransform>();

            Image ico = XOUIBuilder.CreateIconImage(rt, icon, new Vector2(0.5f, 0.65f), Vector2.zero, new Vector2(132f, 132f));
            ico.name = "TileIcon";
            iconRT = ico.rectTransform;

            Text txt = btn.GetComponentInChildren<Text>();
            txt.resizeTextForBestFit = true;
            txt.resizeTextMinSize = 30;
            txt.resizeTextMaxSize = 42;
            txt.rectTransform.anchorMin = new Vector2(0f, 0f);
            txt.rectTransform.anchorMax = new Vector2(1f, 0.34f);
            txt.rectTransform.offsetMin = new Vector2(8f, 14f);
            txt.rectTransform.offsetMax = new Vector2(-8f, 0f);
            labelTxt = txt;
            return rt;
        }

        private void BuildBrandFooter()
        {
            GameObject badgeObj = XOUIBuilder.CreateUIObject("MyGBrandBadge", _frameRT);
            _mygBadgeRT = badgeObj.GetComponent<RectTransform>();
            _mygBadgeRT.SetAnchor(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            _mygBadgeRT.sizeDelta = new Vector2(248f, 50f);

            _mygBadgeBgImg = badgeObj.AddComponent<Image>();
            _mygBadgeBgImg.sprite = XOProceduralAssets.PillSprite;
            _mygBadgeBgImg.type = Image.Type.Sliced;
            _mygBadgeBgImg.color = new Color(1f, 1f, 1f, 0.88f);
            _mygBadgeBgImg.raycastTarget = false;

            _mygByText = XOUIBuilder.CreateText(_mygBadgeRT, _font, "by", 20, FontStyle.Normal, TextAnchor.MiddleRight);
            _mygByText.color = XOProceduralAssets.ColMuted;
            _mygByText.resizeTextForBestFit = true;
            _mygByText.resizeTextMinSize = 14;
            _mygByText.resizeTextMaxSize = 20;
            _mygByText.rectTransform.anchorMin = new Vector2(0f, 0f);
            _mygByText.rectTransform.anchorMax = new Vector2(0.24f, 1f);
            _mygByText.rectTransform.offsetMin = new Vector2(6f, 2f);
            _mygByText.rectTransform.offsetMax = new Vector2(-2f, -2f);

            GameObject logoObj = XOUIBuilder.CreateUIObject("MyGLogoImage", _mygBadgeRT);
            RectTransform lRT = logoObj.GetComponent<RectTransform>();
            lRT.anchorMin = new Vector2(0.26f, 0.14f);
            lRT.anchorMax = new Vector2(0.93f, 0.86f);
            lRT.offsetMin = Vector2.zero;
            lRT.offsetMax = Vector2.zero;
            _mygLogoImg = logoObj.AddComponent<Image>();
            _mygLogoImg.sprite = XOProceduralAssets.LogoMyG;
            _mygLogoImg.preserveAspect = true;
            _mygLogoImg.raycastTarget = false;

            if (_mygLogoImg.sprite == null)
            {
                badgeObj.SetActive(false);
            }
        }

        /// <summary>Updates header stats, rank chip, coins, sound icon, mission strip, Play subtitle and tower line.</summary>
        public void Refresh(GameMode mode, XOVariantRule variant, int boardSize, AIDifficulty difficulty)
        {
            RankInfo rank = XOProgressionSystem.GetCurrentRank(out int _, out int _);
            if (_rankTitleText != null) _rankTitleText.text = $"{rank.title} · {XOProgressionSystem.PlayerELO} ELO";
            if (_rankBadgeImg != null) _rankBadgeImg.color = Color.Lerp(rank.badgeColor.ToUnityColor(), Color.white, 0.65f);
            if (_streakBadgeText != null) _streakBadgeText.text = $"{XOProgressionSystem.WinStreak} streak";
            if (_coinsText != null)
            {
                bool gainedCoins = _lastDisplayedCoins >= 0 && _store.Coins > _lastDisplayedCoins;
                _coinsText.text = _store.Coins.ToString();
                _lastDisplayedCoins = _store.Coins;
                if (gainedCoins)
                {
                    _coinIconPopper?.TriggerPop(1.36f, 0.30f);
                    _coinTextPopper?.TriggerPop(1.22f, 0.28f);
                }
            }

            int chest = XOProgressionSystem.ChestProgress;
            bool chestReady = chest >= 3;
            if (_chestBadgeText != null) _chestBadgeText.text = chestReady ? "Open!" : $"{chest}/3";
            if (_chestFillImg != null) _chestFillImg.color = chestReady ? XOProceduralAssets.ColSun : XOUIColors.Violet200;
            if (_chestIconPulse != null) _chestIconPulse.enabled = chestReady;

            bool spinReady = _store.FreeSpinAvailable || XOProgressionSystem.CanClaimDailyLoginGift();
            if (_spinDotImg != null) _spinDotImg.enabled = spinReady;
            if (_spinDotPulse != null) _spinDotPulse.enabled = spinReady;

            RefreshHeaderSoundIcon();

            XOMissionData mission = XOProgressionSystem.GetActiveMission();
            if (MissionText != null && mission != null)
            {
                MissionText.text = mission.description;
                if (_missionRewardText != null) _missionRewardText.text = $"+{mission.rewardCoins}";
            }

            if (_playCtaSubText != null)
            {
                string ruleLabel = FormatVariantName(variant, boardSize);
                string firstLabel = (_store == null || _store.PlayerGoesFirst) ? "You 1st" : "AI 1st";
                GameMode normalDisplayMode = (mode == GameMode.TowerClimb || mode == GameMode.Tower2) ? GameMode.VsAI : mode;
                switch (normalDisplayMode)
                {
                    case GameMode.VsAI:
                        _playCtaSubText.text = $"{ruleLabel} · {difficulty} AI · {firstLabel}";
                        break;
                    case GameMode.PuzzleStage:
                        int pSize = (boardSize == 10) ? 10 : 15;
                        _playCtaSubText.text = $"Puzzle #{XOProgressionSystem.CurrentPuzzleStage} ({pSize}×{pSize}) · Win in a few moves";
                        break;
                    default:
                        string pFirst = (_store == null || _store.PlayerGoesFirst) ? "P1 1st" : "P2 1st";
                        _playCtaSubText.text = $"{ruleLabel} · 2 Players · {pFirst}";
                        break;
                }
            }

            if (_playModeTagText != null)
            {
                GameMode normalTagMode = (mode == GameMode.TowerClimb || mode == GameMode.Tower2) ? GameMode.VsAI : mode;
                _playModeTagText.text = normalTagMode switch
                {
                    GameMode.PuzzleStage    => $"Puzzle #{XOProgressionSystem.CurrentPuzzleStage}",
                    GameMode.TwoPlayerLocal => $"2P · {boardSize}×{boardSize}",
                    _                       => $"{boardSize}×{boardSize}"
                };
            }

            bool showT2 = IsTower2Visible;
            if (_tower2CtaRT != null) _tower2CtaRT.gameObject.SetActive(showT2);
            ApplyTowerCtaCardMetrics(!showT2);

            XORoguelikeRunState t1 = XORoguelikeRunManager.DefaultRun;
            if (_towerCtaTitleText != null)
            {
                _towerCtaTitleText.text = showT2 ? "Tower 1.0" : "Tower";
            }
            if (_towerCtaSubText != null)
            {
                if (showT2)
                {
                    _towerCtaSubText.text = t1.IsRunActive
                        ? $"Classic · vs {t1.GetActiveBlind().bossName}"
                        : "Classic · 10 Boss Floors";
                }
                else
                {
                    _towerCtaSubText.text = t1.IsRunActive
                        ? $"Floor {t1.CurrentFloor}/{XORoguelikeCatalog.FloorCount} · vs {t1.GetActiveBlind().bossName}"
                        : "10 Boss Floors · Relics & Shop";
                }
            }
            if (_towerFloorBadgeText != null)
            {
                _towerFloorBadgeText.text = t1.IsRunActive
                    ? $"F{t1.CurrentFloor}/{XORoguelikeCatalog.FloorCount}"
                    : $"{XOProgressionSystem.HighestTowerFloorCleared}/{XORoguelikeCatalog.FloorCount}";
            }

            if (showT2)
            {
                XORoguelikeRunState t2 = XORoguelikeRunManager.Tower2Run;
                if (_tower2CtaSubText != null)
                {
                    _tower2CtaSubText.text = t2.IsRunActive
                        ? $"HP {t2.PlayerHp}/{t2.PlayerMaxHp} · Boss HP & Shapes"
                        : "Boss HP · +/×/2×2 Combos";
                }
                if (_tower2FloorBadgeText != null)
                {
                    _tower2FloorBadgeText.text = t2.IsRunActive
                        ? $"F{t2.CurrentFloor}/{XORoguelikeCatalog.FloorCount}"
                        : "100 HP";
                }
            }

            // Home green Play button ALWAYS stays Play for Basic Mode (never overwritten by Tower Mode!).
            if (_playCtaBtnText != null)
            {
                _playCtaBtnText.text = "Play";
            }
        }

        public void RefreshHeaderSoundIcon()
        {
            if (_soundIconImg == null) return;
            _soundIconImg.sprite = _audio.IsMuted ? XOProceduralAssets.IconSoundOff : XOProceduralAssets.IconSoundOn;
        }

        /// <summary>Applies the active theme to the lobby surfaces, text and demo board.</summary>
        public void ApplyTheme(XOThemePalette theme)
        {
            Color primary = theme.primaryTextColor.ToUnityColor();
            Color panelCol = theme.panelSurfaceColor.ToUnityColor();
            bool isDarkTheme = (panelCol.r * 0.299f + panelCol.g * 0.587f + panelCol.b * 0.114f) < 0.45f;

            if (QuestCardImg != null) QuestCardImg.color = panelCol;
            if (MissionText != null) MissionText.color = primary;
            if (_missionLabelText != null) _missionLabelText.color = isDarkTheme ? theme.goldAdColor.ToUnityColor() : XOUIColors.Amber600;
            if (_missionRewardPillImg != null) _missionRewardPillImg.color = isDarkTheme ? Color.Lerp(panelCol, Color.white, 0.14f) : XOUIColors.Amber100;
            if (_missionRewardText != null) _missionRewardText.color = isDarkTheme ? theme.goldAdColor.ToUnityColor() : XOUIColors.Amber700;
            if (_wordmarkText != null)
            {
                _wordmarkText.color = primary;
                Outline wmOutline = _wordmarkText.GetComponent<Outline>();
                if (wmOutline != null)
                {
                    wmOutline.effectColor = isDarkTheme
                        ? new Color(0.04f, 0.06f, 0.14f, 0.85f)
                        : new Color(1f, 1f, 1f, 0.72f);
                }
            }
            // RankChip always uses a light pastel pill background, so keep dark ink text for high contrast on all themes.
            if (_rankTitleText != null) _rankTitleText.color = XOProceduralAssets.ColInk;
            string pieceSkinId = _store.ActivePieceSkin != null ? _store.ActivePieceSkin.id : null;
            if (_wordmarkXImg != null) _wordmarkXImg.sprite = XOProceduralAssets.GetPieceSkinSprite(pieceSkinId, true);
            if (_wordmarkOImg != null) _wordmarkOImg.sprite = XOProceduralAssets.GetPieceSkinSprite(pieceSkinId, false);
            if (_mygBadgeBgImg != null)
            {
                _mygBadgeBgImg.color = isDarkTheme
                    ? new Color(1f, 1f, 1f, 0.94f)
                    : new Color(1f, 1f, 1f, 0.88f);
            }
            if (_mygByText != null) _mygByText.color = XOProceduralAssets.ColMuted;
            if (_demo != null) _demo.ApplyTheme(theme, pieceSkinId);
        }

        /// <summary>
        /// True full-viewport responsive layout for every mobile ratio (16:9 SE through 21:9 ultra-tall) and landscape desktop:
        /// distributes vertical breathing room naturally and anchors the 3-tile dock to the bottom safe area with zero dead void.
        /// </summary>
        public void ApplyResponsiveLayout(float refW, float refH, bool isLandscape, float safeLeft = 0f, float safeRight = 0f, float safeTop = 0f, float safeBottom = 0f)
        {
            if (RootObj == null || _frameRT == null) return;

            if (!isLandscape)
            {
                // True mobile-first full-height portrait layout:
                // - Hero Board prominently fills 33%-36% of total screen height (e.g. 820x820 on iPhone 16, 620x620 on iPhone SE)
                // - Balanced big hero CTAs (Play + Tower Mode), clear Rules & Mission bars, and 3 giant bottom dock tiles
                // - Zero awkward empty dead zones on tall 20:9/21:9 phones, zero clipping on compact 16:9 phones!
                const float headerReserve = 122f;
                float availW = Mathf.Max(320f, refW - safeLeft - safeRight);
                float availH = Mathf.Max(320f, refH - safeTop - safeBottom - headerReserve);

                float portraitH = Mathf.Clamp(availH, 1580f, 2240f);
                _frameSize = new Vector2(1080f, portraitH);
                _frameRT.sizeDelta = _frameSize;

                float k = Mathf.Min(1.0f, Mathf.Min(availW / _frameSize.x, availH / _frameSize.y));
                _frameRT.localScale = new Vector3(k, k, 1f);

                float topOffset = safeTop + headerReserve + Mathf.Max(0f, (availH - portraitH * k) * 0.5f);
                float centerY = refH * 0.5f - topOffset - (portraitH * k * 0.5f);
                _frameRT.anchoredPosition = new Vector2((safeLeft - safeRight) * 0.5f, centerY);

                float tallT = Mathf.Clamp01((portraitH - 1580f) / 620f);

                // 1. GRAND CENTERED HERO BOARD (~33% - 36% of full mobile screen height!)
                float demoSize = Mathf.Lerp(570f, 830f, tallT);
                float y = Mathf.Lerp(8f, 20f, tallT);
                Place(_demoRT, (1080f - demoSize) * 0.5f, y, demoSize, demoSize);
                _demoRT.localScale = Vector3.one * (demoSize / 600f);
                _demoRT.sizeDelta = new Vector2(600f, 600f);
                y += demoSize + Mathf.Lerp(8f, 18f, tallT);

                // 2. Bold Wordmark & Rank Medal Pill
                float wmH = Mathf.Lerp(82f, 102f, tallT);
                _wordmarkRT.localScale = Vector3.one * Mathf.Lerp(1.00f, 1.16f, tallT);
                Place(_wordmarkRT, 170f, y, 740f, wmH);
                y += wmH + Mathf.Lerp(6f, 12f, tallT);

                float rankH = Mathf.Lerp(66f, 78f, tallT);
                float rankW = Mathf.Lerp(580f, 660f, tallT);
                Place(_rankChipRT, (1080f - rankW) * 0.5f, y, rankW, rankH);
                y += rankH;

                // 3. Bottom-anchored 3 BIG Hub Tiles (Shop, Rivals, Spin) aligned edge-to-edge (14..1066) + subtle myG studio badge
                float dockH = Mathf.Lerp(222f, 278f, tallT);
                float dockY = portraitH - dockH - Mathf.Lerp(72f, 88f, tallT);
                const float tileGap = 22f;
                float tileW = (1052f - 2f * tileGap) / 3f;
                for (int i = 0; i < _tileRTs.Length; i++)
                    Place(_tileRTs[i], 14f + (tileW + tileGap) * i, dockY, tileW, dockH);
                if (_mygBadgeRT != null && _mygLogoImg != null && _mygLogoImg.sprite != null)
                {
                    const float badgeW = 264f;
                    const float badgeH = 54f;
                    Place(_mygBadgeRT, (1080f - badgeW) * 0.5f, portraitH - badgeH - Mathf.Lerp(10f, 20f, tallT), badgeW, badgeH);
                }

                if (_modePillRT != null) _modePillRT.gameObject.SetActive(false);
                if (_settingsPillRT != null) _settingsPillRT.gameObject.SetActive(false);

                // 4. Middle Action Stack (Play + Tower Mode + Daily Mission) distributed cleanly
                float playH = Mathf.Lerp(158f, 198f, tallT);
                float towerH = playH;
                float missionH = Mathf.Lerp(114f, 136f, tallT);
                float rowGap = Mathf.Lerp(14f, 26f, tallT);
                float stackH = playH + towerH + missionH + rowGap * 2f;

                float midTop = y + Mathf.Lerp(14f, 24f, tallT);
                float midBottom = dockY - Mathf.Lerp(14f, 24f, tallT);
                float sy = midTop + Mathf.Max(0f, (midBottom - midTop - stackH) * 0.5f);

                Place(_playCtaRT, 14f, sy, 1052f, playH);
                sy += playH + rowGap;
                bool showT2Portrait = IsTower2Visible;
                if (_tower2CtaRT != null) _tower2CtaRT.gameObject.SetActive(showT2Portrait);
                if (showT2Portrait)
                {
                    Place(_towerCtaRT, 14f, sy, 458f, towerH);
                    Place(_tower2CtaRT, 490f, sy, 576f, towerH);
                }
                else
                {
                    Place(_towerCtaRT, 14f, sy, 1052f, towerH);
                }
                sy += towerH + rowGap;
                Place(_missionRT, 14f, sy, 1052f, missionH);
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

                if (_modePillRT != null) _modePillRT.gameObject.SetActive(false);
                if (_settingsPillRT != null) _settingsPillRT.gameObject.SetActive(false);

                Place(_demoRT, 130f, 134f, 680f, 680f);
                _demoRT.localScale = Vector3.one * (680f / 600f);
                _demoRT.sizeDelta = new Vector2(600f, 600f);
                _wordmarkRT.localScale = Vector3.one * 0.86f;
                Place(_wordmarkRT, 130f, 834f, 680f, 96f);
                Place(_rankChipRT, 240f, 944f, 460f, 58f);

                const float x0 = 940f, w = 850f;
                Place(_playCtaRT, x0, 140f, w, 166f);
                bool showT2Land = IsTower2Visible;
                if (_tower2CtaRT != null) _tower2CtaRT.gameObject.SetActive(showT2Land);
                if (showT2Land)
                {
                    Place(_towerCtaRT, x0, 328f, 362f, 166f);
                    Place(_tower2CtaRT, x0 + 380f, 328f, 470f, 166f);
                }
                else
                {
                    Place(_towerCtaRT, x0, 328f, w, 166f);
                }
                Place(_missionRT, x0, 516f, w, 112f);
                float tileW = (w - 2f * 20f) / 3f;
                for (int i = 0; i < _tileRTs.Length; i++) Place(_tileRTs[i], x0 + (tileW + 20f) * i, 656f, tileW, 282f);
                if (_mygBadgeRT != null && _mygLogoImg != null && _mygLogoImg.sprite != null)
                {
                    const float badgeW = 228f;
                    const float badgeH = 48f;
                    Place(_mygBadgeRT, x0 + (w - badgeW) * 0.5f, 956f, badgeW, badgeH);
                }
            }

            _lastIsLandscape = isLandscape;
            ApplyTowerCtaCardMetrics(!IsTower2Visible);
            ApplyLobbyTypography(isLandscape);
        }

        private void ApplyLobbyTypography(bool isLandscape)
        {
            bool isPortrait = !isLandscape;
            if (_wordmarkText != null)
            {
                _wordmarkText.fontSize = isPortrait ? 84 : 76;
                _wordmarkText.resizeTextMinSize = isPortrait ? 48 : 44;
                _wordmarkText.resizeTextMaxSize = isPortrait ? 84 : 76;
            }
            if (_rankTitleText != null)
            {
                _rankTitleText.fontSize = isPortrait ? 42 : 31;
                _rankTitleText.resizeTextMinSize = isPortrait ? 28 : 22;
                _rankTitleText.resizeTextMaxSize = isPortrait ? 42 : 31;
            }
            if (_playCtaBtnText != null)
            {
                _playCtaBtnText.fontSize = isPortrait ? 82 : 64;
                _playCtaBtnText.resizeTextMinSize = isPortrait ? 54 : 42;
                _playCtaBtnText.resizeTextMaxSize = isPortrait ? 82 : 64;
                _playCtaBtnText.rectTransform.offsetMin = new Vector2(142f, 2f);
                _playCtaBtnText.rectTransform.offsetMax = isPortrait ? new Vector2(-214f, -8f) : new Vector2(-196f, -12f);
            }
            if (_playCtaSubText != null)
            {
                _playCtaSubText.fontSize = isPortrait ? 40 : 30;
                _playCtaSubText.resizeTextMinSize = isPortrait ? 26 : 22;
                _playCtaSubText.resizeTextMaxSize = isPortrait ? 40 : 30;
                _playCtaSubText.rectTransform.offsetMin = isPortrait ? new Vector2(142f, 16f) : new Vector2(142f, 18f);
                _playCtaSubText.rectTransform.offsetMax = isPortrait ? new Vector2(-214f, -2f) : new Vector2(-196f, -2f);
            }
            if (_playTagRT != null)
            {
                _playTagRT.sizeDelta = isPortrait ? new Vector2(182f, 74f) : new Vector2(158f, 64f);
            }
            if (_playModeTagText != null)
            {
                _playModeTagText.fontSize = isPortrait ? 42 : 29;
                _playModeTagText.resizeTextMinSize = isPortrait ? 26 : 20;
                _playModeTagText.resizeTextMaxSize = isPortrait ? 42 : 29;
            }
            if (_missionLabelText != null)
            {
                _missionLabelText.fontSize = isPortrait ? 34 : 25;
                _missionLabelText.resizeTextMinSize = isPortrait ? 22 : 18;
                _missionLabelText.resizeTextMaxSize = isPortrait ? 34 : 25;
                _missionLabelText.rectTransform.offsetMin = isPortrait ? new Vector2(142f, 0f) : new Vector2(142f, 2f);
                _missionLabelText.rectTransform.offsetMax = isPortrait ? new Vector2(-214f, -8f) : new Vector2(-196f, -10f);
            }
            if (MissionText != null)
            {
                MissionText.fontSize = isPortrait ? 38 : 30;
                MissionText.resizeTextMinSize = isPortrait ? 24 : 20;
                MissionText.resizeTextMaxSize = isPortrait ? 38 : 30;
                MissionText.rectTransform.offsetMin = new Vector2(142f, 12f);
                MissionText.rectTransform.offsetMax = isPortrait ? new Vector2(-214f, 0f) : new Vector2(-196f, -2f);
            }
            if (_missionRewardPillRT != null)
            {
                _missionRewardPillRT.sizeDelta = isPortrait ? new Vector2(182f, 74f) : new Vector2(158f, 64f);
            }
            if (_missionRewardText != null)
            {
                _missionRewardText.resizeTextForBestFit = true;
                _missionRewardText.fontSize = isPortrait ? 44 : 34;
                _missionRewardText.resizeTextMinSize = isPortrait ? 28 : 22;
                _missionRewardText.resizeTextMaxSize = isPortrait ? 44 : 34;
            }
            for (int i = 0; i < _tileLabels.Length; i++)
            {
                if (_tileLabels[i] != null)
                {
                    _tileLabels[i].fontSize = isPortrait ? 56 : 42;
                    _tileLabels[i].resizeTextMinSize = isPortrait ? 36 : 30;
                    _tileLabels[i].resizeTextMaxSize = isPortrait ? 56 : 42;
                    _tileLabels[i].rectTransform.anchorMax = new Vector2(1f, isPortrait ? 0.38f : 0.34f);
                }
                if (_tileIconRTs[i] != null)
                {
                    _tileIconRTs[i].SetAnchor(new Vector2(0.5f, isPortrait ? 0.68f : 0.65f), new Vector2(0.5f, 0.5f));
                }
            }
            if (_mygByText != null)
            {
                _mygByText.fontSize = isPortrait ? 24 : 20;
                _mygByText.resizeTextMinSize = isPortrait ? 16 : 14;
                _mygByText.resizeTextMaxSize = isPortrait ? 24 : 20;
            }
        }

        /// <summary>Positions a centre-anchored rect inside the frame from top-left pixel coordinates (x, y, width, height).</summary>
        private void Place(RectTransform rt, float x, float y, float w, float h)
        {
            if (rt == null) return;
            rt.SetAnchor(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            rt.anchoredPosition = new Vector2(x + w * 0.5f - _frameSize.x * 0.5f, _frameSize.y * 0.5f - (y + h * 0.5f));
            if (rt.GetComponent<Button>() != null || rt == _missionRT || rt == _rankChipRT || rt == _mygBadgeRT)
                rt.sizeDelta = new Vector2(w, h);
        }

        private static string FormatVariantName(XOVariantRule variant, int boardSize)
        {
            return variant switch
            {
                XOVariantRule.Infinite3x3 => "Infinite 3×3",
                XOVariantRule.GravityDrop => "Gravity Drop 8×8",
                XOVariantRule.StrictCaro => $"Strict Caro {boardSize}×{boardSize}",
                XOVariantRule.ChaosMinefield => $"Chaos Minefield {boardSize}×{boardSize}",
                XOVariantRule.GobbletStack => "Gobblet 4×4",
                _ => $"Classic Caro {boardSize}×{boardSize}"
            };
        }
    }
}
