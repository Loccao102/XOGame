using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using XOPlayable.Ads;
using XOPlayable.Core;
using XOPlayable.Visuals;

namespace XOPlayable.UI
{
    /// <summary>
    /// Thin scene coordinator binding <see cref="XOCaroEngine"/>, state persistence, audio,
    /// UI screen presenters, modals, responsive layout, and match flow.
    /// </summary>
    public class XOGameController : MonoBehaviour
    {
        public static XOGameController Instance { get; private set; }

        [Header("Default Match Settings")]
        public int currentBoardSize = 10;
        public int winLength = 5;
        public XOVariantRule currentVariant = XOVariantRule.ClassicCaro;
        public GameMode currentGameMode = GameMode.VsAI;
        public AIDifficulty currentDifficulty = AIDifficulty.Normal;
        public float turnTimeLimit = 30f;

        [Header("Audio, Haptics & Playable Flags")]
        public bool enableAmbientBgm = true;
        public bool enableHaptics = true;
        public bool enableLiveMatchmaking = true;
        public bool showStoreInstallButton = true;
        public bool enableTower2Preview = false;

        /// <summary>Optional resolution override used by automated multi-resolution QA tools.</summary>
        public Vector2Int? DebugScreenSizeOverride { get; set; }

        public ScreenState CurrentScreen { get; private set; } = ScreenState.Lobby;

        private readonly XOCaroEngine _engine = new XOCaroEngine();
        private readonly XOModalState _modalState = new XOModalState();
        private XOGameStateStore _store;
        private XOAudioManager _audio;
        private Font _uiFont;

        private CanvasScaler _canvasScaler;
        private Transform _canvasTransform;
        private Image _backgroundTopImg;
        private Image _backgroundGridImg;
        private Image _backgroundBottomImg;
        private RectTransform _fxOverlayRT;

        private XOLobbyPresenter _lobby;
        private XOBattlePresenter _battle;
        private XOBattleEffectsPresenter _effects;
        private XOResponsiveLayoutService _layout;

        private XOModeSelectModal _modeModal;
        private XOSettingsModal _settingsModal;
        private XORelicLibraryModal _relicLibraryModal;
        private XOTowerModal _towerModal;
        private XORelicInfoPopup _relicInfoPopup;
        private XOCaravanModal _caravanModal;
        private XOThemeShopModal _themeShopModal;
        private XOLeaderboardModal _leaderboardModal;
        private XOLuckyWheelModal _luckyWheelModal;
        private XOGuideModal _guideModal;
        private XOResultModalsPresenter _resultModals;
        private XOTacticalSkillsController _skills;
        private XOMatchOutcomeService _outcomes;
        private XOMatchSessionController _matchSession;
        private XOPlayableAdsBridge _adsBridge;
        private GameObject[] _modalRoots;
        private float _lastBackPressTime = -10f;
        private float _lastResetTapTime = -10f;
        private bool _resetConfirmArmed;
        private float _lastBattleExitTapTime = -10f;
        private bool _returnToResultAfterCaravan;

        // Preserves Normal/Basic mode settings whenever the player enters Tower so Home ALWAYS keeps its green Play button.
        private GameMode _savedNormalMode = GameMode.VsAI;
        private XOVariantRule _savedNormalVariant = XOVariantRule.ClassicCaro;
        private int _savedNormalBoardSize = 10;
        private AIDifficulty _savedNormalDifficulty = AIDifficulty.Normal;

        public int Coins
        {
            get => _store != null ? _store.Coins : 0;
            set { if (_store != null) _store.Coins = value; }
        }

        public int HintStock
        {
            get => _store != null ? _store.HintStock : 0;
            set { if (_store != null) _store.HintStock = value; }
        }

        public int UndoStock
        {
            get => _store != null ? _store.UndoStock : 0;
            set { if (_store != null) _store.UndoStock = value; }
        }

        public int BombStock
        {
            get => _store != null ? _store.BombStock : 0;
            set { if (_store != null) _store.BombStock = value; }
        }

        public int FreezeStock
        {
            get => _store != null ? _store.FreezeStock : 0;
            set { if (_store != null) _store.FreezeStock = value; }
        }

        public int SwapStock
        {
            get => _store != null ? _store.SwapStock : 0;
            set { if (_store != null) _store.SwapStock = value; }
        }

        public bool FreeSpinAvailable
        {
            get => _store != null && _store.FreeSpinAvailable;
            set { if (_store != null) _store.FreeSpinAvailable = value; }
        }

        public bool IsSoundMuted
        {
            get => _audio != null && _audio.IsMuted;
            set { if (_audio != null) { _audio.IsMuted = value; _lobby?.RefreshHeaderSoundIcon(); } }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            XOStorageUnityBootstrap.Configure();

            _uiFont = XOUIBuilder.LoadDefaultFont();
            _store = new XOGameStateStore();
            _store.ShowTower2 = enableTower2Preview;
            _store.OnEconomyChanged += RefreshHeaderAndProgressionUI;
            XOMobileServices.AdsRemoved = _store.RemoveAdsOwned;

            _audio = new XOAudioManager();
            _audio.Initialize(gameObject, enableAmbientBgm);

            EnsureEventSystemAndCamera();
            XOThemePalette initialTheme = _store.ActiveTheme;
            XOProceduralAssets.SetActiveThemeStyle(
                initialTheme.uiStyle,
                initialTheme.xColor.ToUnityColor(),
                initialTheme.xGlowColor.ToUnityColor(),
                initialTheme.oColor.ToUnityColor(),
                initialTheme.oGlowColor.ToUnityColor());

            _canvasTransform = BuildRootCanvasAndBackgrounds();
            BuildPresentersAndModals(_canvasTransform);

            ApplyThemeToAllUI();
            SetScreenState(ScreenState.Lobby);
            XOLoadingSplashOverlay.ShowIfNeeded(_canvasTransform, _uiFont);
        }

        private void Start()
        {
            _adsBridge = XOPlayableAdsBridge.Instance;
            if (_adsBridge == null) _adsBridge = GetComponent<XOPlayableAdsBridge>();
            if (_adsBridge != null)
            {
                _adsBridge.OnAudioResumed += HandleAudioResumed;
                _adsBridge.AdNotice += HandleAdNotice;
            }
        }

        private void OnDestroy()
        {
            if (_store != null)
            {
                _store.OnEconomyChanged -= RefreshHeaderAndProgressionUI;
            }
            if (_adsBridge != null)
            {
                _adsBridge.OnAudioResumed -= HandleAudioResumed;
                _adsBridge.AdNotice -= HandleAdNotice;
            }
        }

        private void HandleAdNotice(string message)
            => _effects?.SpawnTacticalCalloutBanner("Ad not ready", message, XOUIColors.Slate700);

        /// <summary>Banner is disabled when XOAdMobConfig.EnableBannerAds is false, on Puzzle mode, or when Remove Ads is owned.</summary>
        private void RefreshBannerVisibility()
        {
            IXOBannerAndInterstitialProvider provider = XOMobileServices.BannerAndInterstitial;
            if (provider == null) return;
            bool puzzleBattle = CurrentScreen == ScreenState.Battle && currentGameMode == GameMode.PuzzleStage;
            if (!XOAdMobConfig.EnableBannerAds || XOMobileServices.AdsRemoved || puzzleBattle) provider.HideBanner();
            else provider.ShowBanner();
        }

        /// <summary>Runs <paramref name="next"/> after an optional post-match interstitial (Classic modes only).</summary>
        private void RunAfterInterstitial(Action next)
        {
            bool classic = currentGameMode == GameMode.VsAI || currentGameMode == GameMode.TwoPlayerLocal;
            IXOBannerAndInterstitialProvider provider = XOMobileServices.BannerAndInterstitial;
            if (!classic || XOMobileServices.AdsRemoved || provider == null)
            {
                next?.Invoke();
                return;
            }
            provider.TryShowInterstitial("post_match", next);
        }

        private void PlayAgainOrNext()
        {
            bool isTowerAny = currentGameMode == GameMode.TowerClimb || currentGameMode == GameMode.Tower2;
            if (isTowerAny && _engine.State == MatchState.XWon)
                StartNextTowerFloor();
            else if (isTowerAny && !XORoguelikeRunManager.IsRunActive)
            {
                XORoguelikeRunManager.StartNewRun();
                StartTowerMatch(1);
            }
            else
                StartNewMatch(currentBoardSize);
        }

        private void HandleAudioResumed() => _audio?.OnAudioContextResumed(forceRestart: true);

        private void Update()
        {
            if (Input.GetMouseButtonDown(0))
            {
                _audio?.EnsureBgmPlaying();
            }
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                HandleAndroidBackButton();
            }
            _layout?.UpdateLayout(CurrentScreen, DebugScreenSizeOverride ?? Vector2Int.zero, currentBoardSize);
            bool isAdShowing = XOPlayableAdsBridge.Instance != null && XOPlayableAdsBridge.Instance.IsShowingAd;
            if (CurrentScreen == ScreenState.Battle && !_modalState.IsAnyOpen && !isAdShowing)
            {
                _matchSession?.TickTurnTimer(Time.deltaTime);
            }
            if (_resetConfirmArmed && Time.unscaledTime - _lastResetTapTime > 2.5f)
            {
                _resetConfirmArmed = false;
                _battle?.SetResetConfirmArmed(false);
                if (CurrentScreen == ScreenState.Battle && _engine.State == MatchState.Playing)
                {
                    _battle?.RefreshTurnAndScore(currentGameMode, turnTimeLimit);
                }
            }
        }

        private void HandleAndroidBackButton()
        {
            if (XOPlayableAdsBridge.Instance != null && XOPlayableAdsBridge.Instance.IsShowingAd) return;

            if (_modalRoots != null)
            {
                GameObject topActiveModal = null;
                int topSiblingIndex = -1;
                for (int i = 0; i < _modalRoots.Length; i++)
                {
                    GameObject modal = _modalRoots[i];
                    if (modal == null || !modal.activeInHierarchy) continue;
                    int idx = modal.transform.GetSiblingIndex();
                    if (idx >= topSiblingIndex)
                    {
                        topSiblingIndex = idx;
                        topActiveModal = modal;
                    }
                }
                if (topActiveModal != null)
                {
                    PlaySfx("click");
                    topActiveModal.SetActive(false);
                    return;
                }
            }

            if (CurrentScreen == ScreenState.Battle)
            {
                Transform drawer = _battle != null && _battle.RootRT != null ? _battle.RootRT.Find("BattleFrame/PowersDrawer") : null;
                if (drawer != null && drawer.gameObject.activeSelf)
                {
                    PlaySfx("click");
                    _battle.ClosePowersDrawer();
                    return;
                }
                if (_store != null && _store.SkillTargeting != ActiveSkillTargeting.None)
                {
                    PlaySfx("click");
                    _store.SkillTargeting = ActiveSkillTargeting.None;
                    _battle?.RefreshAllCells(animateLastMove: false);
                    _battle?.RefreshTurnAndScore(currentGameMode, turnTimeLimit);
                    return;
                }
                if (_store != null && _store.PendingConfirmCell.IsValid)
                {
                    _matchSession?.CancelPendingMove(true);
                    return;
                }
                RequestReturnToLobbyFromUser();
                return;
            }

            if (Time.unscaledTime - _lastBackPressTime <= 2.0f)
            {
                Application.Quit();
            }
            else
            {
                _lastBackPressTime = Time.unscaledTime;
                _effects?.SpawnTacticalCalloutBanner("Tap Back again to exit", "Gomoku Tower", XOUIColors.Slate700);
            }
        }

        private static void EnsureEventSystemAndCamera()
        {
            if (Camera.main == null)
            {
                GameObject camObj = new GameObject("MainCamera");
                camObj.tag = "MainCamera";
                Camera cam = camObj.AddComponent<Camera>();
                cam.orthographic = true;
                cam.clearFlags = CameraClearFlags.SolidColor;
            }

            if (FindFirstObjectByType<AudioListener>() == null && Camera.main != null)
            {
                Camera.main.gameObject.AddComponent<AudioListener>();
            }

            if (FindFirstObjectByType<EventSystem>() == null)
            {
                GameObject esObj = new GameObject("EventSystem");
                esObj.AddComponent<EventSystem>();
                // Resolve Unity.InputSystem dynamically so XOPlayable.UI compiles even after InputSystem package trimming.
                Type newInputModule = Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
                if (newInputModule != null)
                    esObj.AddComponent(newInputModule);
                else
                    esObj.AddComponent<StandaloneInputModule>();
            }
        }

        private Transform BuildRootCanvasAndBackgrounds()
        {
            GameObject canvasObj = new GameObject("XOCaroCanvas");
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            _canvasScaler = canvasObj.AddComponent<CanvasScaler>();
            _canvasScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            _canvasScaler.referenceResolution = new Vector2(1080f, 1920f);
            _canvasScaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            _canvasScaler.matchWidthOrHeight = 0.5f;
            canvasObj.AddComponent<GraphicRaycaster>();

            GameObject bgBottomObj = XOUIBuilder.CreateUIObject("BackgroundBottom", canvas.transform);
            _backgroundBottomImg = bgBottomObj.AddComponent<Image>();
            _backgroundBottomImg.raycastTarget = false;

            GameObject bgTopObj = XOUIBuilder.CreateUIObject("BackgroundTop", canvas.transform);
            _backgroundTopImg = bgTopObj.AddComponent<Image>();
            _backgroundTopImg.sprite = XOProceduralAssets.VerticalFadeSprite;
            _backgroundTopImg.raycastTarget = false;

            // Faint graph-paper grid: a nod to the board that never competes with the content on top.
            GameObject bgGridObj = XOUIBuilder.CreateUIObject("BackgroundGrid", canvas.transform);
            _backgroundGridImg = bgGridObj.AddComponent<Image>();
            _backgroundGridImg.sprite = XOProceduralAssets.GridTileSprite;
            _backgroundGridImg.type = Image.Type.Tiled;
            _backgroundGridImg.raycastTarget = false;

            return canvas.transform;
        }

        private void BuildPresentersAndModals(Transform canvasTransform)
        {
            GameObject fxObj = XOUIBuilder.CreateUIObject("BattleFXOverlay", canvasTransform);
            _fxOverlayRT = fxObj.GetComponent<RectTransform>();

            _effects = new XOBattleEffectsPresenter(
                this,
                _uiFont,
                _fxOverlayRT,
                (r, c) => _battle?.GetCellView(r, c),
                PlaySfx);

            _lobby = new XOLobbyPresenter(
                _uiFont,
                _store,
                _audio,
                onPlayNow: () =>
                {
                    PlaySfx("click");
                    RestoreNormalModeIfTower();
                    SetScreenState(ScreenState.Battle);
                    StartNewMatch(currentBoardSize);
                },
                onOpenModeSelect: OpenModeSelectModal,
                onOpenTower: OpenTowerModal,
                onOpenShop: () => _themeShopModal.Open(),
                onOpenLeaderboard: () => _leaderboardModal.Open(currentGameMode),
                onOpenLuckyWheel: () => _luckyWheelModal.Open(),
                onChestClicked: () => _skills.OnChestClicked(),
                onFreeCoinsClicked: () => _skills.OnFreeCoinsClicked(),
                onOpenSettings: OpenSettingsModal,
                onOpenTower2: OpenTower2Modal);

            RectTransform headerRT = _lobby.BuildSharedHeader(
                canvasTransform,
                showStoreInstallButton,
                RequestReturnToLobbyFromUser,
                onOpenGuide: () => _guideModal?.Open((currentGameMode == GameMode.TowerClimb || currentGameMode == GameMode.Tower2) ? 1 : 0));
            _lobby.Build(canvasTransform);

            _battle = new XOBattlePresenter(
                _uiFont,
                _store,
                _engine,
                onCellClicked: (r, c) => _matchSession.OnBoardCellClicked(r, c),
                onHomeClicked: RequestReturnToLobbyFromUser,
                onModeQuickClicked: () =>
                {
                    if (currentGameMode == GameMode.TowerClimb || currentGameMode == GameMode.Tower2) OpenRelicLibraryModal();
                    else OpenModeSelectModal();
                },
                onHintClicked: () => _skills.OnHintClicked(),
                onUndoClicked: () => _skills.OnUndoClicked(),
                onBombClicked: () => _skills.OnBombClicked(),
                onFreezeClicked: () => _skills.OnFreezeClicked(),
                onSwapClicked: () => _skills.OnSwapClicked(),
                onResetClicked: HandleResetButtonClicked,
                onSettingsClicked: OpenSettingsModal);

            _battle.Build(canvasTransform);
            _battle.SetMobileConfirmHandlers(
                () => _matchSession.ConfirmPendingMove(),
                () => _matchSession.CancelPendingMove(true),
                (r, c, pos) => _matchSession.OnBoardDragAim(r, c, pos),
                () => _matchSession.OnBoardDragEnd());
            _battle.SetRelicClickHandler((relic, isDisabled) =>
            {
                string status;
                Color statusCol;
                if (isDisabled)
                {
                    status = "Disabled on this floor by The Arm";
                    statusCol = XOProceduralAssets.ColCoral;
                }
                else if (XORoguelikeRunManager.IsRelicUsedThisMatch(relic.type))
                {
                    status = "Already triggered on this floor (resets next floor)";
                    statusCol = XOProceduralAssets.ColMuted;
                }
                else if (relic.type == CaroRelicType.ChronoPocket)
                {
                    int maxUndos = XORoguelikeRunManager.IsMirroredByPrism(CaroRelicType.ChronoPocket) ? 4 : 2;
                    status = $"Active · Free Undos remaining this floor: {XORoguelikeRunManager.FreeUndosRemainingThisMatch}/{maxUndos}";
                    statusCol = XOUIColors.Emerald600;
                }
                else if (relic.type == CaroRelicType.EmberBrand)
                {
                    status = $"Active · Accumulated bonus: +{XORoguelikeRunManager.EmberGrowth} hands";
                    statusCol = XOUIColors.Emerald600;
                }
                else
                {
                    status = "Active on this floor";
                    statusCol = XOUIColors.Emerald600;
                }
                _relicInfoPopup?.Show(relic, status, statusCol);
            });
            _effects.BindBoardVisuals(_battle.BoardOuterFrameRT, _battle.BoardGridContainerRT);
            _effects.BindHudAnchors(_battle.GetRelicChipRT, () => _lobby.CoinChipRT);
            _fxOverlayRT.SetAsLastSibling();

            _modeModal = new XOModeSelectModal(_uiFont, PlaySfx, (mode, variant, size, diff) =>
            {
                currentGameMode = mode;
                currentVariant = variant;
                currentBoardSize = size;
                winLength = XOCaroEngine.GetDefaultWinLength(variant, size);
                currentDifficulty = diff;
                SaveCurrentNormalMode();
                SetScreenState(ScreenState.Battle);
                StartNewMatch(currentBoardSize);
            });
            _modeModal.Build(canvasTransform);

            _settingsModal = new XOSettingsModal(_uiFont, _audio, _store, PlaySfx, (mode, size, diff, playerFirst, changed) =>
            {
                bool sizeChanged = size != currentBoardSize;
                currentGameMode = mode;
                bool isFixedSizeVariant = currentVariant == XOVariantRule.Infinite3x3
                    || currentVariant == XOVariantRule.GravityDrop
                    || currentVariant == XOVariantRule.GobbletStack;
                if (sizeChanged && isFixedSizeVariant)
                    currentVariant = XOVariantRule.ClassicCaro;
                currentBoardSize = size;
                winLength = XOCaroEngine.GetDefaultWinLength(currentVariant, currentBoardSize);
                currentDifficulty = diff;
                SaveCurrentNormalMode();
                _lobby?.RefreshHeaderSoundIcon();
                RefreshHeaderAndProgressionUI();
                _layout?.UpdateLayout(CurrentScreen, DebugScreenSizeOverride ?? Vector2Int.zero, currentBoardSize, force: true);
                if (CurrentScreen == ScreenState.Battle && changed)
                {
                    StartNewMatch(currentBoardSize);
                }
                else if (CurrentScreen == ScreenState.Battle && _store != null && _store.PendingConfirmCell.IsValid)
                {
                    var checkCfg = new XOMatchConfig(currentGameMode, currentVariant, currentBoardSize, winLength, currentDifficulty, turnTimeLimit, enableHaptics && _store.HapticsEnabled);
                    if (!_matchSession.ShouldUseConfirmMode(checkCfg))
                        _matchSession.CancelPendingMove(false);
                }
            });
            _settingsModal.Build(canvasTransform);

            _relicInfoPopup = new XORelicInfoPopup(_uiFont, PlaySfx);
            _relicInfoPopup.Build(canvasTransform);

            _relicLibraryModal = new XORelicLibraryModal(_uiFont, PlaySfx, _relicInfoPopup);
            _relicLibraryModal.Build(canvasTransform);

            _towerModal = new XOTowerModal(_uiFont, PlaySfx, StartTowerMatch, OpenCaravanDraftModal, OpenRelicLibraryModal, _relicInfoPopup, _store);
            _towerModal.Build(canvasTransform);

            _caravanModal = new XOCaravanModal(
                _uiFont,
                _store,
                PlaySfx,
                (title, sub, col) => _effects.SpawnTacticalCalloutBanner(title, sub, col),
                RefreshHeaderAndProgressionUI,
                StartNextTowerFloor,
                _relicInfoPopup,
                HandleCaravanDismissed,
                OpenRelicLibraryModal);
            _caravanModal.Build(canvasTransform);

            _themeShopModal = new XOThemeShopModal(
                _uiFont,
                _store,
                PlaySfx,
                (title, sub, col) => _effects.SpawnTacticalCalloutBanner(title, sub, col),
                ApplyThemeToAllUI,
                () => { RefreshHeaderAndProgressionUI(); RefreshBottomActionBadges(); });
            _themeShopModal.Build(canvasTransform);

            _leaderboardModal = new XOLeaderboardModal(
                _uiFont,
                _store,
                PlaySfx,
                onChallengeBot: botIdx =>
                {
                    XOProgressionSystem.SelectedBotIndex = botIdx;
                    XOBotProfile chosen = XOProgressionSystem.GetActiveBot();
                    currentGameMode = GameMode.VsAI;
                    currentDifficulty = chosen.baseDifficulty;
                    _store.ScoreX = 0;
                    _store.ScoreO = 0;
                    SetScreenState(ScreenState.Battle);
                    StartNewMatch(currentBoardSize);
                },
                () => { RefreshHeaderAndProgressionUI(); RefreshBottomActionBadges(); });
            _leaderboardModal.Build(canvasTransform);

            _luckyWheelModal = new XOLuckyWheelModal(
                this,
                _uiFont,
                _store,
                PlaySfx,
                () => { RefreshHeaderAndProgressionUI(); RefreshBottomActionBadges(); },
                () => enableHaptics && (_store == null || _store.HapticsEnabled));
            _luckyWheelModal.Build(canvasTransform);

            _guideModal = new XOGuideModal(_uiFont, PlaySfx);
            _guideModal.Build(canvasTransform);

            _resultModals = new XOResultModalsPresenter(
                _uiFont,
                _store,
                PlaySfx,
                onConfirmReviveWithAd: () => _skills.OnConfirmReviveWithAd(),
                onDeclineRevive: () => { _store.ScoreO++; _outcomes.ProcessPlayerDefeatConsequences(); },
                onPlayAgainOrNext: () => RunAfterInterstitial(PlayAgainOrNext),
                onReturnToLobby: () => RunAfterInterstitial(ReturnToLobby),
                onOpenCaravanDraft: OpenCaravanShopAfterFloor,
                onEconomyUpdated: RefreshHeaderAndProgressionUI);
            _resultModals.Build(canvasTransform);
            _relicInfoPopup.RootObj.transform.SetAsLastSibling();

            Func<XOMatchConfig> configReader = () => new XOMatchConfig(
                currentGameMode,
                currentVariant,
                currentBoardSize,
                winLength,
                currentDifficulty,
                turnTimeLimit,
                enableHaptics && (_store == null || _store.HapticsEnabled));

            _outcomes = new XOMatchOutcomeService(
                this,
                _engine,
                _store,
                _audio,
                _battle,
                _effects,
                _resultModals,
                configReader,
                RefreshHeaderAndProgressionUI);

            _skills = new XOTacticalSkillsController(
                _engine,
                _store,
                _audio,
                _battle,
                _effects,
                _resultModals,
                configReader,
                RefreshHeaderAndProgressionUI,
                _outcomes.HandleMatchEnded);

            _matchSession = new XOMatchSessionController(
                this,
                _engine,
                _store,
                _audio,
                _battle,
                _effects,
                _skills,
                _outcomes,
                configReader,
                (size, winLen, rule) => { currentBoardSize = size; winLength = winLen; currentVariant = rule; },
                RefreshHeaderAndProgressionUI,
                () => _layout?.UpdateLayout(CurrentScreen, DebugScreenSizeOverride ?? Vector2Int.zero, currentBoardSize, force: true));

            _modalRoots = new[]
            {
                _modeModal.RootObj,
                _settingsModal.RootObj,
                _relicLibraryModal.RootObj,
                _towerModal.RootObj,
                _caravanModal.RootObj,
                _relicInfoPopup.RootObj,
                _themeShopModal.RootObj,
                _leaderboardModal.RootObj,
                _luckyWheelModal.RootObj,
                _guideModal.RootObj,
                _resultModals.ReviveModalRoot,
                _resultModals.ResultModalRoot
            };
            foreach (GameObject modalRoot in _modalRoots)
            {
                modalRoot?.GetComponent<XOModalTracker>()?.Bind(_modalState);
            }

            XOPlayableAdsBridge.Instance?.BuildAdOverlayUI(canvasTransform, _uiFont);
            RectTransform adCardRT = XOPlayableAdsBridge.Instance?.AdCardRT;
            if (adCardRT != null && adCardRT.parent != null)
            {
                XOModalTracker adTracker = adCardRT.parent.gameObject.GetComponent<XOModalTracker>();
                if (adTracker == null) adTracker = adCardRT.parent.gameObject.AddComponent<XOModalTracker>();
                adTracker.SetCard(adCardRT);
                adTracker.Bind(_modalState);
            }

            _layout = new XOResponsiveLayoutService(_canvasScaler, headerRT, _lobby, _battle);
            // Native 1.0x ergonomic targets for BOTH PC Landscape (wide spacious sheets + focused compact dialogs)
            // and Mobile Portrait (full-height sheets + centered floating dialog cards).
            _layout.RegisterModalCards(
                (_modeModal.CardRT, new Vector2(1120f, 960f), new Vector2(1000f, 1780f)),
                (_settingsModal.CardRT, new Vector2(880f, 920f), new Vector2(1000f, 1080f)),
                (_relicLibraryModal.CardRT, new Vector2(1120f, 940f), new Vector2(1000f, 1780f)),
                (_towerModal.CardRT, new Vector2(1060f, 1240f), new Vector2(1000f, 1480f)),
                (_caravanModal.CardRT, new Vector2(1120f, 960f), new Vector2(1000f, 1760f)),
                (_relicInfoPopup.CardRT, new Vector2(820f, 700f), new Vector2(920f, 740f)),
                (_themeShopModal.CardRT, new Vector2(1120f, 940f), new Vector2(1000f, 1520f)),
                (_leaderboardModal.CardRT, new Vector2(1120f, 940f), new Vector2(1000f, 1800f)),
                (_luckyWheelModal.CardRT, new Vector2(980f, 960f), new Vector2(1000f, 1700f)),
                (_guideModal.CardRT, new Vector2(1120f, 940f), new Vector2(1000f, 1780f)),
                (_resultModals.ReviveCardRT, new Vector2(760f, 680f), new Vector2(1000f, 720f)),
                (_resultModals.ResultCardRT, new Vector2(740f, 820f), new Vector2(1000f, 880f)),
                (XOPlayableAdsBridge.Instance?.AdCardRT, new Vector2(680f, 540f), new Vector2(880f, 580f)));
            _resultModals.SetModalResizeCallback(_layout.UpdateModalTargetSize);
            _relicInfoPopup.SetModalResizeCallback(_layout.UpdateModalTargetSize);
        }

        public void SetScreenState(ScreenState state)
        {
            CurrentScreen = state;
            if (_lobby?.RootObj != null) _lobby.RootObj.SetActive(state == ScreenState.Lobby);
            if (_battle?.RootObj != null) _battle.RootObj.SetActive(state == ScreenState.Battle);
            _lobby?.SetBattleMode(state == ScreenState.Battle);
            _battle?.ClosePowersDrawer();
            RefreshHeaderAndProgressionUI();
            _layout?.UpdateLayout(CurrentScreen, DebugScreenSizeOverride ?? Vector2Int.zero, currentBoardSize, force: true);
            RefreshBannerVisibility();
        }

        public void ReturnToLobby()
        {
            PlaySfx("click");
            _returnToResultAfterCaravan = false;
            ClearMatchConfirmationGuards();
            _matchSession?.StopActiveRoutines();
            _effects?.ClearTransientEffects();
            _effects?.HideBotChatBubble();
            RestoreNormalModeIfTower();
            SetScreenState(ScreenState.Lobby);
        }

        private bool IsMidMatchGuardNeeded()
            => CurrentScreen == ScreenState.Battle && _engine.State == MatchState.Playing && _engine.MoveHistory.Count >= 2;

        private void ClearMatchConfirmationGuards()
        {
            _resetConfirmArmed = false;
            _lastResetTapTime = -10f;
            _lastBattleExitTapTime = -10f;
            _battle?.SetResetConfirmArmed(false);
            _battle?.HideAimLoupe();
            if (_store != null) _store.PendingConfirmCell = XOCellPos.Invalid;
            _battle?.RefreshPendingConfirmUI(currentGameMode);
        }

        private void HandleResetButtonClicked()
        {
            _matchSession?.CancelPendingMove(false);
            if (IsMidMatchGuardNeeded() && !(_resetConfirmArmed && Time.unscaledTime - _lastResetTapTime <= 2.5f))
            {
                PlaySfx("click");
                if (enableHaptics && (_store == null || _store.HapticsEnabled)) XOPlayableAdsBridge.Instance?.TriggerHaptic(12);
                _resetConfirmArmed = true;
                _lastResetTapTime = Time.unscaledTime;
                _battle?.SetResetConfirmArmed(true);
                if (_battle != null && _battle.StatusBannerText != null)
                    _battle.StatusBannerText.text = "Tap Reset again to restart this match";
                return;
            }
            _resetConfirmArmed = false;
            _battle?.SetResetConfirmArmed(false);
            PlaySfx("click");
            StartNewMatch(currentBoardSize);
        }

        private void RequestReturnToLobbyFromUser()
        {
            if (IsMidMatchGuardNeeded() && Time.unscaledTime - _lastBattleExitTapTime > 2.5f)
            {
                PlaySfx("click");
                if (enableHaptics && (_store == null || _store.HapticsEnabled)) XOPlayableAdsBridge.Instance?.TriggerHaptic(12);
                _lastBattleExitTapTime = Time.unscaledTime;
                _effects?.SpawnTacticalCalloutBanner("Tap Home again to leave", "Current match progress will be lost", XOUIColors.Amber600);
                if (_battle != null && _battle.StatusBannerText != null)
                    _battle.StatusBannerText.text = "Tap Home/Back again to return to Lobby";
                return;
            }
            _lastBattleExitTapTime = -10f;
            ReturnToLobby();
        }

        private void SaveCurrentNormalMode()
        {
            if (currentGameMode == GameMode.TowerClimb || currentGameMode == GameMode.Tower2) return;
            _savedNormalMode = currentGameMode;
            _savedNormalVariant = currentVariant;
            _savedNormalBoardSize = currentBoardSize;
            _savedNormalDifficulty = currentDifficulty;
        }

        private void RestoreNormalModeIfTower()
        {
            if (currentGameMode != GameMode.TowerClimb && currentGameMode != GameMode.Tower2) return;
            currentGameMode = _savedNormalMode;
            currentVariant = _savedNormalVariant;
            currentBoardSize = _savedNormalBoardSize;
            currentDifficulty = _savedNormalDifficulty;
            winLength = XOCaroEngine.GetDefaultWinLength(currentVariant, currentBoardSize);
        }

        public void OpenModeSelectModal()
        {
            RestoreNormalModeIfTower();
            _modeModal?.Open(currentGameMode, currentVariant, currentBoardSize, currentDifficulty);
        }

        public void OpenSettingsModal()
        {
            RestoreNormalModeIfTower();
            _settingsModal?.Open(currentGameMode, currentBoardSize, currentDifficulty, CurrentScreen == ScreenState.Battle);
        }

        public void OpenRelicLibraryModal() => _relicLibraryModal?.Open();

        public void OpenTowerModal()
        {
            _returnToResultAfterCaravan = false;
            XORoguelikeRunManager.IsTower2Mode = false;
            _towerModal?.Open();
        }

        public void OpenTower2Modal()
        {
            _returnToResultAfterCaravan = false;
            XORoguelikeRunManager.IsTower2Mode = true;
            _towerModal?.Open();
        }

        public void OpenCaravanDraftModal() => _caravanModal?.Open();
        public void OpenCaravanShopAfterFloor() => _caravanModal?.OpenAfterFloor();

        private void HandleCaravanDismissed()
        {
            if (!_returnToResultAfterCaravan) return;
            _returnToResultAfterCaravan = false;
            bool isTowerAny = currentGameMode == GameMode.TowerClimb || currentGameMode == GameMode.Tower2;
            if (CurrentScreen == ScreenState.Battle && isTowerAny && _engine.State != MatchState.Playing)
            {
                _resultModals?.ResultModalRoot?.SetActive(true);
            }
        }

        public void StartTowerMatch(int floorNumber)
        {
            PlaySfx("click");
            _returnToResultAfterCaravan = false;
            SaveCurrentNormalMode();
            if (!XORoguelikeRunManager.IsRunActive) XORoguelikeRunManager.StartNewRun();
            XORoguelikeRunManager.CurrentFloor = Mathf.Clamp(floorNumber, 1, XORoguelikeCatalog.FloorCount);
            TowerFloorBlind blind = XORoguelikeRunManager.GetActiveBlind();

            currentGameMode = XORoguelikeRunManager.IsTower2Mode ? GameMode.Tower2 : GameMode.TowerClimb;
            currentBoardSize = blind.boardSize;
            currentVariant = blind.variantRule;
            currentDifficulty = blind.difficulty;

            SetScreenState(ScreenState.Battle);
            StartNewMatch(currentBoardSize);
        }

        public void StartNextTowerFloor()
        {
            int cur = XORoguelikeRunManager.CurrentFloor;
            if (cur >= XORoguelikeCatalog.FloorCount)
            {
                ReturnToLobby();
                return;
            }
            StartTowerMatch(cur + 1);
        }

        public void StartNewMatch(int boardSize)
        {
            ClearMatchConfirmationGuards();
            _matchSession?.StartNewMatch(boardSize);
        }
        public void PlaySfx(string key) => _audio?.PlaySfx(key);

        public void RefreshHeaderAndProgressionUI()
        {
            _lobby?.Refresh(currentGameMode, currentVariant, currentBoardSize, currentDifficulty);
            _battle?.RefreshTurnAndScore(currentGameMode, turnTimeLimit);
        }

        public void RefreshBottomActionBadges() => _battle?.RefreshBottomActionBadges();
        public void RefreshBattleRelicBarUI() => _battle?.RefreshBattleRelicBar(currentGameMode);
        public void RefreshTowerModalUI() => _towerModal?.Refresh();

        public void ApplyThemeToAllUI()
        {
            XOThemePalette theme = _store.ActiveTheme;
            XOProceduralAssets.SetActiveThemeStyle(
                theme.uiStyle,
                theme.xColor.ToUnityColor(),
                theme.xGlowColor.ToUnityColor(),
                theme.oColor.ToUnityColor(),
                theme.oGlowColor.ToUnityColor());
            XOUIBuilder.RefreshThemeSpritesOnHierarchy(_canvasTransform);

            Color bgTop = theme.backgroundTop.ToUnityColor();
            if (Camera.main != null) Camera.main.backgroundColor = bgTop;
            if (_backgroundTopImg != null) _backgroundTopImg.color = bgTop;
            if (_backgroundBottomImg != null) _backgroundBottomImg.color = theme.backgroundBottom.ToUnityColor();
            if (_backgroundGridImg != null)
            {
                Color grid = theme.secondaryTextColor.ToUnityColor();
                grid.a = theme.uiStyle switch
                {
                    XOUIThemeStyle.CartoonSticker  => 0.085f,
                    XOUIThemeStyle.WoodenToybox    => 0.045f,
                    XOUIThemeStyle.MarshmallowClay => 0.050f,
                    _                              => 0.055f
                };
                _backgroundGridImg.color = grid;
            }

            _lobby?.ApplyTheme(theme);
            _battle?.ApplyTheme(theme);
            RefreshHeaderAndProgressionUI();
            _battle?.RefreshAllCells(animateLastMove: false);
        }
    }
}
