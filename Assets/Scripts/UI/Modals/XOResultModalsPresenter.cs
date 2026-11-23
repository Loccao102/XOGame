using System;
using UnityEngine;
using UnityEngine.UI;
using XOPlayable.Ads;
using XOPlayable.Core;
using XOPlayable.Visuals;

namespace XOPlayable.UI
{
    /// <summary>
    /// Modern Floating-Crest post-match dialogs: Second-Chance Revive and Match Result
    /// (Victory, Defeat, Draw, Tower Floor Clear, Puzzle Clear/Retry).
    /// Clean warm-ivory floating surface, structured pastel reward chips, centered icon+text primary CTA,
    /// subtle ghost dismiss action, and dynamic compact sizing for both Mobile and PC.
    /// </summary>
    public sealed class XOResultModalsPresenter
    {
        private readonly Font _font;
        private readonly XOGameStateStore _store;
        private readonly Action<string> _playSfx;
        private readonly Action _onConfirmReviveWithAd;
        private readonly Action _onDeclineRevive;
        private readonly Action _onPlayAgainOrNext;
        private readonly Action _onReturnToLobby;
        private readonly Action _onOpenCaravanDraft;
        private readonly Action _onEconomyUpdated;
        private Action<RectTransform, Vector2, Vector2> _onResizeModalCard;

        public GameObject ReviveModalRoot { get; private set; }
        public RectTransform ReviveCardRT { get; private set; }
        public GameObject ResultModalRoot { get; private set; }
        public RectTransform ResultCardRT { get; private set; }

        private Text _reviveTitleText;
        private Text _reviveDescText;
        private Text _reviveActionBtnText;

        private Image _resultHeaderCapImg;
        private Image _resultCrestDiscImg;
        private Image _resultHeroIconImg;
        private Text _resultTitleText;
        private RectTransform _resultChipsRowRT;
        private Text _resultCoinChipText;
        private Text _resultSubText;

        private Button _resultPlayAgainBtn;
        private Text _resultPlayAgainBtnText;
        private Button _doubleRewardAdBtn;
        private Text _doubleRewardAdBtnText;
        private Button _shieldAdBtn;
        private Text _shieldAdBtnText;
        private Button _resultThirdActionBtn;
        private Text _resultThirdActionBtnText;
        private Button _resultLobbyBtn;

        public XOResultModalsPresenter(
            Font font,
            XOGameStateStore store,
            Action<string> playSfx,
            Action onConfirmReviveWithAd,
            Action onDeclineRevive,
            Action onPlayAgainOrNext,
            Action onReturnToLobby,
            Action onOpenCaravanDraft,
            Action onEconomyUpdated)
        {
            _font = font;
            _store = store;
            _playSfx = playSfx;
            _onConfirmReviveWithAd = onConfirmReviveWithAd;
            _onDeclineRevive = onDeclineRevive;
            _onPlayAgainOrNext = onPlayAgainOrNext;
            _onReturnToLobby = onReturnToLobby;
            _onOpenCaravanDraft = onOpenCaravanDraft;
            _onEconomyUpdated = onEconomyUpdated;
        }

        /// <summary>Binds a callback so ResultModal dynamically compacts its card height for 2, 3, or 4 actions on both PC and Mobile.</summary>
        public void SetModalResizeCallback(Action<RectTransform, Vector2, Vector2> onResizeModalCard)
        {
            _onResizeModalCard = onResizeModalCard;
        }

        /// <summary>Builds both Revive and Result modal hierarchies.</summary>
        public void Build(Transform canvasTransform)
        {
            BuildReviveModal(canvasTransform);
            BuildResultModal(canvasTransform);
        }

        private void BuildReviveModal(Transform canvasTransform)
        {
            ReviveModalRoot = XOUIBuilder.CreateModalBackdrop("ReviveModal", canvasTransform, out RectTransform rt);
            ReviveCardRT = rt;
            rt.sizeDelta = new Vector2(880f, 610f);

            _reviveTitleText = XOUIBuilder.CreateHeroDialogHeader(
                rt, _font, XOProceduralAssets.IconShield, "Second Chance", XOUIColors.Amber500,
                out _, out _, out _);

            // Clean airy explanation directly on the warm-ivory floating surface (zero bulky gray box)
            _reviveDescText = XOUIBuilder.CreateText(rt, _font, "", 30, FontStyle.Bold, TextAnchor.MiddleCenter);
            _reviveDescText.color = XOUIColors.Slate700;
            _reviveDescText.lineSpacing = 1.28f;
            _reviveDescText.resizeTextForBestFit = true;
            _reviveDescText.resizeTextMinSize = 21;
            _reviveDescText.resizeTextMaxSize = 30;
            _reviveDescText.rectTransform.anchorMin = new Vector2(0f, 1f);
            _reviveDescText.rectTransform.anchorMax = new Vector2(1f, 1f);
            _reviveDescText.rectTransform.pivot = new Vector2(0.5f, 1f);
            _reviveDescText.rectTransform.offsetMin = new Vector2(40f, -296f);
            _reviveDescText.rectTransform.offsetMax = new Vector2(-40f, -162f);

            // Structured pastel benefit chips row
            GameObject perksRow = XOUIBuilder.CreateUIObject("RevivePerksRow", rt);
            RectTransform prRT = perksRow.GetComponent<RectTransform>();
            prRT.anchorMin = new Vector2(0f, 1f);
            prRT.anchorMax = new Vector2(1f, 1f);
            prRT.pivot = new Vector2(0.5f, 1f);
            prRT.offsetMin = new Vector2(36f, -368f);
            prRT.offsetMax = new Vector2(-36f, -310f);
            HorizontalLayoutGroup prHlg = perksRow.AddComponent<HorizontalLayoutGroup>();
            prHlg.childAlignment = TextAnchor.MiddleCenter;
            prHlg.spacing = 14f;
            prHlg.childControlWidth = true;
            prHlg.childControlHeight = true;
            prHlg.childForceExpandWidth = false;
            prHlg.childForceExpandHeight = false;

            XOUIBuilder.CreateInfoChip(prRT, _font, XOProceduralAssets.IconUndo, "Undo Last Move", XOUIColors.Sky50, XOUIColors.Sky600, 56f, 24);
            XOUIBuilder.CreateInfoChip(prRT, _font, XOProceduralAssets.IconHint, "Highlight Block", XOUIColors.Amber100, XOUIColors.Amber700, 56f, 24);

            // Primary centered-icon CTA + refined soft Ghost dismiss
            Button reviveBtn = XOUIBuilder.CreateModernIconButton(rt, _font, XOProceduralAssets.IconVideoAd, "Watch Ad · Revive & Block", new Vector2(816f, 94f), XOProceduralAssets.ColSun, XOProceduralAssets.ColInk, 32);
            _reviveActionBtnText = reviveBtn.GetComponentInChildren<Text>();
            XOUIBuilder.AttachButtonIconPulse(reviveBtn, 6f);
            StretchBottomButton(reviveBtn.GetComponent<RectTransform>(), 112f, 94f);
            reviveBtn.onClick.AddListener(() => _onConfirmReviveWithAd?.Invoke());

            Button declineBtn = XOUIBuilder.CreateModernGhostButton(rt, _font, "No thanks", new Vector2(816f, 72f), 28);
            StretchBottomButton(declineBtn.GetComponent<RectTransform>(), 26f, 72f);
            declineBtn.onClick.AddListener(() =>
            {
                ReviveModalRoot.SetActive(false);
                _onDeclineRevive?.Invoke();
            });

            ReviveModalRoot.SetActive(false);
        }

        private void BuildResultModal(Transform canvasTransform)
        {
            ResultModalRoot = XOUIBuilder.CreateModalBackdrop("ResultModal", canvasTransform, out RectTransform rt);
            ResultCardRT = rt;
            rt.sizeDelta = new Vector2(880f, 770f);

            _resultTitleText = XOUIBuilder.CreateHeroDialogHeader(
                rt, _font, XOProceduralAssets.IconTrophy, "Victory!", XOUIColors.Emerald600,
                out _resultHeaderCapImg, out _resultCrestDiscImg, out _resultHeroIconImg);

            // Structured pastel reward/outcome chips row right below the curved header cap
            GameObject chipsRow = XOUIBuilder.CreateUIObject("ResultChipsRow", rt);
            _resultChipsRowRT = chipsRow.GetComponent<RectTransform>();
            _resultChipsRowRT.anchorMin = new Vector2(0f, 1f);
            _resultChipsRowRT.anchorMax = new Vector2(1f, 1f);
            _resultChipsRowRT.pivot = new Vector2(0.5f, 1f);
            _resultChipsRowRT.offsetMin = new Vector2(32f, -228f);
            _resultChipsRowRT.offsetMax = new Vector2(-32f, -166f);
            HorizontalLayoutGroup chipHlg = chipsRow.AddComponent<HorizontalLayoutGroup>();
            chipHlg.childAlignment = TextAnchor.MiddleCenter;
            chipHlg.spacing = 14f;
            chipHlg.childControlWidth = true;
            chipHlg.childControlHeight = true;
            chipHlg.childForceExpandWidth = false;
            chipHlg.childForceExpandHeight = false;

            // Crisp airy summary note directly on warm ivory (sits cleanly between chips and button stack)
            _resultSubText = XOUIBuilder.CreateText(rt, _font, "", 29, FontStyle.Bold, TextAnchor.MiddleCenter);
            _resultSubText.color = XOUIColors.Slate700;
            _resultSubText.lineSpacing = 1.24f;
            _resultSubText.resizeTextForBestFit = true;
            _resultSubText.resizeTextMinSize = 21;
            _resultSubText.resizeTextMaxSize = 29;
            _resultSubText.rectTransform.offsetMin = new Vector2(40f, 400f);
            _resultSubText.rectTransform.offsetMax = new Vector2(-40f, -242f);

            // Full-width centered-icon action stack (dynamically positioned bottom-up in ShowMatchResult)
            _resultPlayAgainBtn = XOUIBuilder.CreateModernIconButton(rt, _font, XOProceduralAssets.IconNewGame, "Play Again", new Vector2(816f, 94f), XOProceduralAssets.ColMint, XOProceduralAssets.ColInk, 34);
            _resultPlayAgainBtnText = _resultPlayAgainBtn.GetComponentInChildren<Text>();
            XOUIBuilder.AttachButtonIconPulse(_resultPlayAgainBtn, 6f);
            _resultPlayAgainBtn.onClick.AddListener(() =>
            {
                _playSfx?.Invoke("click");
                ResultModalRoot.SetActive(false);
                if (_playAgainOpensShop) _onOpenCaravanDraft?.Invoke();
                else _onPlayAgainOrNext?.Invoke();
            });

            _doubleRewardAdBtn = XOUIBuilder.CreateModernIconButton(rt, _font, XOProceduralAssets.IconVideoAd, "Watch Ad · 2× Coins", new Vector2(816f, 80f), XOUIColors.Amber500, Color.white, 29);
            _doubleRewardAdBtnText = _doubleRewardAdBtn.GetComponentInChildren<Text>();
            _doubleRewardAdBtn.onClick.AddListener(OnWatchAdDoubleReward);

            _shieldAdBtn = XOUIBuilder.CreateModernIconButton(rt, _font, XOProceduralAssets.IconShield, "Watch Ad · Rank Shield (+1 Star)", new Vector2(816f, 80f), XOUIColors.Violet500, Color.white, 28);
            _shieldAdBtnText = _shieldAdBtn.GetComponentInChildren<Text>();
            _shieldAdBtn.onClick.AddListener(OnWatchAdShield);

            _resultThirdActionBtn = XOUIBuilder.CreateModernIconButton(rt, _font, XOProceduralAssets.IconRelic, "Visit Relic Caravan", new Vector2(816f, 80f), XOProceduralAssets.ColSky, Color.white, 28);
            _resultThirdActionBtnText = _resultThirdActionBtn.GetComponentInChildren<Text>();
            _resultThirdActionBtn.onClick.AddListener(() =>
            {
                _playSfx?.Invoke("click");
                ResultModalRoot.SetActive(false);
                _onOpenCaravanDraft?.Invoke();
            });
            _resultThirdActionBtn.gameObject.SetActive(false);

            _resultLobbyBtn = XOUIBuilder.CreateModernGhostButton(rt, _font, "Back to Lobby", new Vector2(816f, 72f), 28);
            _resultLobbyBtn.onClick.AddListener(() =>
            {
                _playSfx?.Invoke("click");
                ResultModalRoot.SetActive(false);
                _onReturnToLobby?.Invoke();
            });

            LayoutResultStackAndResize();
            ResultModalRoot.SetActive(false);
        }

        private static void StretchBottomButton(RectTransform btnRT, float bottomY, float height)
        {
            if (btnRT == null) return;
            btnRT.anchorMin = new Vector2(0f, 0f);
            btnRT.anchorMax = new Vector2(1f, 0f);
            btnRT.pivot = new Vector2(0.5f, 0f);
            btnRT.offsetMin = new Vector2(32f, bottomY);
            btnRT.offsetMax = new Vector2(-32f, bottomY + height);
        }

        private void ClearResultChips()
        {
            _resultCoinChipText = null;
            if (_resultChipsRowRT == null) return;
            for (int i = _resultChipsRowRT.childCount - 1; i >= 0; i--)
            {
                Transform ch = _resultChipsRowRT.GetChild(i);
                ch.SetParent(null, false);
                UnityEngine.Object.Destroy(ch.gameObject);
            }
        }

        private Text AddResultChip(Sprite icon, string label, Color bgColor, Color textColor)
        {
            if (_resultChipsRowRT == null) return null;
            GameObject chip = XOUIBuilder.CreateInfoChip(_resultChipsRowRT, _font, icon, label, bgColor, textColor, 60f, 26);
            return chip.GetComponentInChildren<Text>();
        }

        private void LayoutResultStackAndResize()
        {
            float y = 26f;
            const float gap = 12f;

            if (_resultLobbyBtn != null && _resultLobbyBtn.gameObject.activeSelf)
            {
                StretchBottomButton(_resultLobbyBtn.GetComponent<RectTransform>(), y, 72f);
                y += 72f + gap;
            }
            if (_resultThirdActionBtn != null && _resultThirdActionBtn.gameObject.activeSelf)
            {
                StretchBottomButton(_resultThirdActionBtn.GetComponent<RectTransform>(), y, 80f);
                y += 80f + gap;
            }
            if (_shieldAdBtn != null && _shieldAdBtn.gameObject.activeSelf)
            {
                StretchBottomButton(_shieldAdBtn.GetComponent<RectTransform>(), y, 80f);
                y += 80f + gap;
            }
            if (_doubleRewardAdBtn != null && _doubleRewardAdBtn.gameObject.activeSelf)
            {
                StretchBottomButton(_doubleRewardAdBtn.GetComponent<RectTransform>(), y, 80f);
                y += 80f + gap;
            }
            if (_resultPlayAgainBtn != null && _resultPlayAgainBtn.gameObject.activeSelf)
            {
                StretchBottomButton(_resultPlayAgainBtn.GetComponent<RectTransform>(), y, 94f);
                y += 94f + 16f;
            }

            if (_resultSubText != null)
            {
                _resultSubText.rectTransform.offsetMin = new Vector2(40f, y);
                _resultSubText.rectTransform.offsetMax = new Vector2(-40f, -242f);
            }

            // Snug airy body band (~145px on mobile, ~125px on PC) so every 2-, 3-, or 4-button outcome stays razor balanced!
            float portraitH = Mathf.Clamp(y + 145f + 242f, 590f, 790f);
            float landscapeH = Mathf.Clamp(y + 125f + 232f, 560f, 750f);
            if (_onResizeModalCard != null)
            {
                _onResizeModalCard.Invoke(ResultCardRT, new Vector2(700f, landscapeH), new Vector2(880f, portraitH));
            }
            else if (ResultCardRT != null)
            {
                ResultCardRT.sizeDelta = new Vector2(880f, portraitH);
            }
        }

        public void ShowRevivePrompt(string title, string desc, string btnLabel)
        {
            if (_reviveTitleText != null) _reviveTitleText.text = title;
            if (_reviveDescText != null) _reviveDescText.text = desc;
            if (_reviveActionBtnText != null) _reviveActionBtnText.text = btnLabel;
            ReviveModalRoot.transform.SetAsLastSibling();
            ReviveModalRoot.SetActive(true);
        }

        private bool _playAgainOpensShop;

        /// <summary>Configures and opens the end-of-match Result Modal based on outcome and GameMode.</summary>
        public void ShowMatchResult(
            MatchState state,
            GameMode mode,
            int boardSize,
            XOPuzzleStage currentPuzzle,
            string extraNotes,
            bool? isHumanVictoryOverride = null,
            string customTitle = null)
        {
            _store.ClaimedDoubleReward = false;
            _playAgainOpensShop = false;
            ClearResultChips();

            bool isDraw = state == MatchState.Draw && !isHumanVictoryOverride.HasValue;
            bool isVictory = !isDraw && (isHumanVictoryOverride ?? (state == MatchState.XWon));

            if (isDraw) ConfigureDrawView(mode);
            else if (isVictory) ConfigureVictoryView(mode, boardSize, currentPuzzle, extraNotes, customTitle);
            else ConfigureDefeatView(mode, extraNotes, customTitle);

            Color bannerCol = isDraw ? XOUIColors.Sky500
                : (isVictory ? XOUIColors.Emerald600 : XOProceduralAssets.ColCoral);
            if (_resultHeaderCapImg != null) _resultHeaderCapImg.color = bannerCol;
            if (_resultCrestDiscImg != null) _resultCrestDiscImg.color = Color.Lerp(bannerCol, Color.white, 0.80f);
            if (_resultTitleText != null) _resultTitleText.color = Color.white;

            _onEconomyUpdated?.Invoke();

            bool isPuzzleMode = mode == GameMode.PuzzleStage;
            _doubleRewardAdBtn.gameObject.SetActive(!isPuzzleMode);
            if (!isPuzzleMode)
            {
                _doubleRewardAdBtn.interactable = true;
                _doubleRewardAdBtn.GetComponent<Image>().color = XOUIColors.Amber500;
                _doubleRewardAdBtnText.text = $"Watch Ad · 2× Coins (+{_store.LastMatchRewardCoins})";
            }

            LayoutResultStackAndResize();

            ResultModalRoot.transform.SetAsLastSibling();
            ResultModalRoot.SetActive(true);
        }

        private void ConfigureVictoryView(GameMode mode, int boardSize, XOPuzzleStage currentPuzzle, string extraNotes, string customTitle = null)
        {
            bool isTowerAny = mode == GameMode.TowerClimb || mode == GameMode.Tower2;
            bool hadFortuneScroll = isTowerAny && XORoguelikeRunManager.EquippedRelics.Contains(CaroRelicType.FortuneScroll);
            _store.LastMatchRewardCoins = (mode == GameMode.PuzzleStage)
                ? (currentPuzzle != null ? currentPuzzle.rewardCoins : 40)
                : isTowerAny
                ? XORoguelikeRunManager.GetFloorReward(XORoguelikeRunManager.GetActiveBlind())
                : ((boardSize == 15) ? 20 : 15);

            _store.Coins += _store.LastMatchRewardCoins;
            if (_resultHeroIconImg != null) _resultHeroIconImg.sprite = XOProceduralAssets.IconTrophy;
            _shieldAdBtn.gameObject.SetActive(false);

            _resultCoinChipText = AddResultChip(XOProceduralAssets.IconCoin, $"+{_store.LastMatchRewardCoins} Coins", XOUIColors.Amber100, XOUIColors.Amber700);

            if (isTowerAny)
            {
                TowerFloorBlind blind = XORoguelikeRunManager.GetActiveBlind();
                XOProgressionSystem.MarkTowerFloorCleared(blind.floorNumber);
                XORoguelikeRunManager.RunTotalCoinsEarned += _store.LastMatchRewardCoins;
                if (blind.floorNumber == 10) XOThemeDatabase.UnlockPieceSkin("king_dragon");

                if (mode == GameMode.Tower2)
                {
                    AddResultChip(XOProceduralAssets.IconCrown, $"Rank {XORoguelikeRunManager.LastFloorGrade}", XOUIColors.Violet100, XOUIColors.Violet800);
                    AddResultChip(XOProceduralAssets.IconHeart, $"HP {XORoguelikeRunManager.PlayerHp}/{XORoguelikeRunManager.PlayerMaxHp}", XOUIColors.Emerald100, XOUIColors.Emerald800);
                }
                else
                {
                    AddResultChip(XOProceduralAssets.IconCrown, $"Floor {blind.floorNumber} Clear", XOUIColors.Violet100, XOUIColors.Violet800);
                }

                string scrollLine = hadFortuneScroll ? " (3× Fortune Scroll!)" : "";
                string bonusLine = !string.IsNullOrEmpty(extraNotes) ? $"\n{extraNotes}" : "";
                _resultTitleText.text = mode == GameMode.Tower2
                    ? $"T2 Floor {blind.floorNumber} K.O.!"
                    : $"Floor {blind.floorNumber} Cleared!";
                _resultSubText.text = $"Defeated {blind.bossName}{scrollLine}{bonusLine}\nVisit the Relic Shop before the next floor.";
                _playAgainOpensShop = blind.floorNumber < XORoguelikeCatalog.FloorCount;
                _resultPlayAgainBtnText.text = _playAgainOpensShop ? "Open Relic Shop" : "Back to Lobby";
                _resultPlayAgainBtn.GetComponent<Image>().color = XOProceduralAssets.ColMint;
                _resultThirdActionBtn.gameObject.SetActive(false);
            }
            else if (mode == GameMode.PuzzleStage)
            {
                AddResultChip(XOProceduralAssets.IconTrophy, "Stage Cleared", XOUIColors.Emerald100, XOUIColors.Emerald800);
                _resultTitleText.text = "Puzzle Cleared!";
                _resultSubText.text = string.IsNullOrWhiteSpace(extraNotes) ? "Clean tactical finish!" : extraNotes;
                _resultPlayAgainBtnText.text = "Next Puzzle";
                _resultPlayAgainBtn.GetComponent<Image>().color = XOProceduralAssets.ColMint;
                _resultThirdActionBtn.gameObject.SetActive(false);
            }
            else
            {
                if (mode == GameMode.TwoPlayerLocal)
                    AddResultChip(XOProceduralAssets.IconTrophy, "2P Local Match", XOUIColors.Emerald100, XOUIColors.Emerald800);
                else
                    AddResultChip(XOProceduralAssets.IconFlame, $"{XOProgressionSystem.WinStreak} Win Streak", XOUIColors.Emerald100, XOUIColors.Emerald800);
                _resultTitleText.text = !string.IsNullOrEmpty(customTitle) ? customTitle : "Victory!";
                _resultSubText.text = string.IsNullOrWhiteSpace(extraNotes)
                    ? "Brilliant win! Ready for the next round?"
                    : extraNotes;
                _resultPlayAgainBtnText.text = "Play Again";
                _resultPlayAgainBtn.GetComponent<Image>().color = XOProceduralAssets.ColMint;
                _resultThirdActionBtn.gameObject.SetActive(false);
            }
        }

        private void ConfigureDefeatView(GameMode mode, string extraNotes, string customTitle = null)
        {
            if (_resultHeroIconImg != null) _resultHeroIconImg.sprite = XOProceduralAssets.IconSwords;
            _resultThirdActionBtn.gameObject.SetActive(false);

            if (mode == GameMode.PuzzleStage)
            {
                _store.LastMatchRewardCoins = 0;
                bool outOfMoves = _store.PuzzleMovesLeft <= 0;
                _resultTitleText.text = outOfMoves ? "Out of Moves" : "Try Again";
                AddResultChip(XOProceduralAssets.IconHint, "100% Free Retry", XOUIColors.Amber100, XOUIColors.Amber700);
                _resultSubText.text = string.IsNullOrWhiteSpace(extraNotes)
                    ? "Try a different opening sequence - puzzles are always free to retry!"
                    : extraNotes;
                _resultPlayAgainBtnText.text = "Retry Puzzle";
                _resultPlayAgainBtn.GetComponent<Image>().color = XOProceduralAssets.ColMint;
                _shieldAdBtn.gameObject.SetActive(false);
                return;
            }

            _store.LastMatchRewardCoins = 15;
            _store.Coins += _store.LastMatchRewardCoins;
            _resultCoinChipText = AddResultChip(XOProceduralAssets.IconCoin, $"+{_store.LastMatchRewardCoins} Coins", XOUIColors.Amber100, XOUIColors.Amber700);

            if (mode == GameMode.TowerClimb || mode == GameMode.Tower2)
            {
                string vitalTxt = mode == GameMode.Tower2
                    ? $"HP {XORoguelikeRunManager.PlayerHp}/{XORoguelikeRunManager.PlayerMaxHp}"
                    : $"Hearts {XORoguelikeRunManager.Lives}/{XORoguelikeRunManager.MaxLives}";
                AddResultChip(XOProceduralAssets.IconHeart, vitalTxt, XOUIColors.Rose100, XOUIColors.Rose600);
                _resultTitleText.text = XORoguelikeRunManager.IsRunActive ? "Defeated by Boss" : (mode == GameMode.Tower2 ? "Tower 2.0 Run Ended" : "Run Ended");
                _resultSubText.text = extraNotes;
                _resultPlayAgainBtnText.text = XORoguelikeRunManager.IsRunActive ? "Rematch Floor" : "Start New Run";
                _resultPlayAgainBtn.GetComponent<Image>().color = XOProceduralAssets.ColCoral;
                _shieldAdBtn.gameObject.SetActive(false);
            }
            else
            {
                if (mode != GameMode.TwoPlayerLocal)
                {
                    AddResultChip(XOProceduralAssets.IconShield, "-1 Rank Star", XOUIColors.Rose100, XOUIColors.Rose600);
                }
                _resultTitleText.text = !string.IsNullOrEmpty(customTitle)
                    ? customTitle
                    : ((mode == GameMode.TwoPlayerLocal) ? "Player O Wins!" : "Defeat");
                _resultSubText.text = string.IsNullOrWhiteSpace(extraNotes)
                    ? "Consolation coins earned. Ready for a rematch?"
                    : extraNotes;
                _resultPlayAgainBtnText.text = "Play Again";
                _resultPlayAgainBtn.GetComponent<Image>().color = XOProceduralAssets.ColMint;

                bool showShield = mode != GameMode.TwoPlayerLocal;
                _shieldAdBtn.gameObject.SetActive(showShield);
                if (showShield)
                {
                    _shieldAdBtn.interactable = true;
                    _shieldAdBtn.GetComponent<Image>().color = XOUIColors.Violet500;
                    _shieldAdBtnText.text = (_store.LostStreakToRestore > 0)
                        ? $"Watch Ad · Restore {_store.LostStreakToRestore} Streak"
                        : "Watch Ad · Rank Shield (+1 Star)";
                }
            }
        }

        private void ConfigureDrawView(GameMode mode)
        {
            _store.LastMatchRewardCoins = 25;
            _store.Coins += _store.LastMatchRewardCoins;
            if (_resultHeroIconImg != null) _resultHeroIconImg.sprite = XOProceduralAssets.IconShield;
            _resultTitleText.text = "Draw!";
            _resultCoinChipText = AddResultChip(XOProceduralAssets.IconCoin, $"+{_store.LastMatchRewardCoins} Coins", XOUIColors.Amber100, XOUIColors.Amber700);
            AddResultChip(XOProceduralAssets.IconShield, "Stalemate", XOUIColors.Sky50, XOUIColors.Sky600);
            _resultSubText.text = (mode == GameMode.TowerClimb)
                ? $"Draw against {XORoguelikeRunManager.GetActiveBlind().bossName}! No heart lost - replay this floor to advance."
                : "Hard-fought stalemate! Rematch to settle the score.";
            _shieldAdBtn.gameObject.SetActive(false);
            _resultThirdActionBtn.gameObject.SetActive(false);
            _resultPlayAgainBtnText.text = (mode == GameMode.TowerClimb)
                ? $"Rematch vs {XORoguelikeRunManager.GetActiveBlind().bossName}"
                : (mode == GameMode.PuzzleStage ? "Retry Puzzle" : "Rematch");
            _resultPlayAgainBtn.GetComponent<Image>().color = XOProceduralAssets.ColMint;
        }

        private void OnWatchAdShield()
        {
            _playSfx?.Invoke("click");
            XOPlayableAdsBridge.Instance.ShowRewardedAd(
                "Activate Rank Shield: Restore Win Streak & Rank Star!",
                onRewarded: () =>
                {
                    _playSfx?.Invoke("reward");
                    XOProgressionSystem.TotalStars += 1;
                    if (_store.LostStreakToRestore > 0)
                    {
                        XOProgressionSystem.WinStreak = _store.LostStreakToRestore;
                    }
                    _onEconomyUpdated?.Invoke();
                    _shieldAdBtn.interactable = false;
                    _shieldAdBtn.GetComponent<Image>().color = XOUIColors.Slate600;
                    _shieldAdBtnText.text = "Rank Star Restored!";
                });
        }

        private void OnWatchAdDoubleReward()
        {
            if (_store.ClaimedDoubleReward) return;
            _playSfx?.Invoke("click");

            XOPlayableAdsBridge.Instance.ShowRewardedAd(
                $"Double Match Reward (+{_store.LastMatchRewardCoins} Coins)",
                onRewarded: () =>
                {
                    _store.ClaimedDoubleReward = true;
                    _store.Coins += _store.LastMatchRewardCoins;
                    _playSfx?.Invoke("reward");
                    _onEconomyUpdated?.Invoke();

                    if (_resultCoinChipText != null)
                        _resultCoinChipText.text = $"+{_store.LastMatchRewardCoins * 2} Coins (2×!)";

                    _doubleRewardAdBtn.interactable = false;
                    _doubleRewardAdBtn.GetComponent<Image>().color = XOUIColors.Slate600;
                    _doubleRewardAdBtnText.text = "2× Reward Claimed!";
                });
        }
    }
}
