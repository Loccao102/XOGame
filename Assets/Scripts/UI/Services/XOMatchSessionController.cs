using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using XOPlayable.Ads;
using XOPlayable.Core;
using XOPlayable.Visuals;

namespace XOPlayable.UI
{
    /// <summary>
    /// Coordinates active match lifecycle: board initialization, cell placement via <see cref="PlaceResult"/>,
    /// turn timer progression, Tower blind hazard events, and AI turn execution.
    /// </summary>
    public sealed class XOMatchSessionController
    {
        private readonly MonoBehaviour _host;
        private readonly XOCaroEngine _engine;
        private readonly XOGameStateStore _store;
        private readonly XOAudioManager _audio;
        private readonly XOBattlePresenter _battle;
        private readonly XOBattleEffectsPresenter _effects;
        private readonly XOTacticalSkillsController _skills;
        private readonly XOMatchOutcomeService _outcomes;
        private readonly Func<XOMatchConfig> _getConfig;
        private readonly Action<int, int, XOVariantRule> _updateConfigDimensions;
        private readonly Action _refreshAllHeaderAndLobby;
        private readonly Action _updateLayout;

        private Coroutine _aiCoroutine;

        public XOMatchSessionController(
            MonoBehaviour host,
            XOCaroEngine engine,
            XOGameStateStore store,
            XOAudioManager audio,
            XOBattlePresenter battle,
            XOBattleEffectsPresenter effects,
            XOTacticalSkillsController skills,
            XOMatchOutcomeService outcomes,
            Func<XOMatchConfig> getConfig,
            Action<int, int, XOVariantRule> updateConfigDimensions,
            Action refreshAllHeaderAndLobby,
            Action updateLayout)
        {
            _host = host;
            _engine = engine;
            _store = store;
            _audio = audio;
            _battle = battle;
            _effects = effects;
            _skills = skills;
            _outcomes = outcomes;
            _getConfig = getConfig;
            _updateConfigDimensions = updateConfigDimensions;
            _refreshAllHeaderAndLobby = refreshAllHeaderAndLobby;
            _updateLayout = updateLayout;
        }

        /// <summary>Stops any active AI or delayed modal coroutines cleanly.</summary>
        public void StopActiveRoutines()
        {
            if (_aiCoroutine != null) { _host.StopCoroutine(_aiCoroutine); _aiCoroutine = null; }
            _outcomes?.StopPendingModalCoroutines();
            _store.IsAIThinking = false;
        }

        /// <summary>Initializes a new match across Normal, 2P Local, Puzzle, or Tower modes.</summary>
        public void StartNewMatch(int requestedBoardSize)
        {
            StopActiveRoutines();
            XOMatchConfig cfg = _getConfig();
            _store.ResetMatchFlags(cfg.TurnTimeLimit);

            bool isTower = cfg.IsTowerAny;
            bool isTower2 = cfg.Mode == GameMode.Tower2;
            XORoguelikeRunManager.IsTower2Mode = isTower2;
            XORoguelikeRunManager.IsTowerMatchActive = isTower;

            if (cfg.Mode == GameMode.PuzzleStage)
            {
                int puzzleSize = (requestedBoardSize == 10) ? 10 : 15;
                _engine.Initialize(puzzleSize, 5, spawnSpecialTiles: false, variant: XOVariantRule.ClassicCaro, isTowerClimb: false);
                _store.CurrentPuzzle = XOProgressionSystem.GeneratePuzzleStage(XOProgressionSystem.CurrentPuzzleStage, puzzleSize);
                _engine.LoadPuzzleStage(_store.CurrentPuzzle);
                _store.PuzzleMovesLeft = _store.CurrentPuzzle.maxPlayerMoves;
                _store.ActiveHintCell = _engine.CalculateBestHint(CellPiece.X, out _);
                _updateConfigDimensions(_engine.BoardSize, _engine.WinLength, _engine.VariantRule);
            }
            else if (isTower)
            {
                TowerFloorBlind blind = XORoguelikeRunManager.GetActiveBlind();
                XORoguelikeRunManager.ResetMatchState();
                int floorSeed = XORoguelikeRunManager.GetFloorSeed(blind.floorNumber);
                _engine.Initialize(
                    blind.boardSize,
                    5,
                    spawnSpecialTiles: true,
                    variant: blind.variantRule,
                    specialTilesSeed: floorSeed,
                    floorNumber: blind.floorNumber,
                    isTowerClimb: true,
                    runContext: XORoguelikeRunManager.ActiveRun);
                _engine.IsTower2Combat = isTower2;
                _engine.RequiredWinLines = isTower2 ? 1 : blind.requiredWinLines;
                // Boss Core Weakpoint (Caro x Go) spawns on key Boss floors (F4, F7, F9, F10).
                if (blind.floorNumber == 4 || blind.floorNumber == 7 || blind.floorNumber == 9 || blind.floorNumber == 10)
                    _engine.SpawnBossCore();
                RefreshOracleCompassHint(cfg.Mode);
                _updateConfigDimensions(_engine.BoardSize, _engine.WinLength, _engine.VariantRule);
            }
            else
            {
                bool spawnSpecials = cfg.Variant == XOVariantRule.ChaosMinefield;
                int canonicalWinLen = XOCaroEngine.GetDefaultWinLength(cfg.Variant, requestedBoardSize);
                // Authentic Caro/Gomoku rule: whoever moves first ALWAYS starts as X.
                _engine.Initialize(requestedBoardSize, canonicalWinLen, spawnSpecialTiles: spawnSpecials, variant: cfg.Variant, isTowerClimb: false);
                _updateConfigDimensions(_engine.BoardSize, _engine.WinLength, _engine.VariantRule);
            }

            _effects.ClearTransientEffects();
            _battle.ClosePowersDrawer();
            _battle.HideAimLoupe();
            _battle.SetResetConfirmArmed(false);
            _battle.RebuildBoardCellsIfNeeded(_engine.BoardSize);
            _battle.RefreshAllCells(animateLastMove: false);
            _battle.RefreshPendingConfirmUI(cfg.Mode);
            _refreshAllHeaderAndLobby();
            _battle.RefreshTurnAndScore(cfg.Mode, cfg.TurnTimeLimit);
            _battle.RefreshBottomActionBadges();
            _battle.RefreshBattleRelicBar(cfg.Mode);
            if (_battle.StatusBannerText != null)
            {
                _battle.StatusBannerText.text = GetOpeningStatusPrompt(cfg.Mode, _engine.VariantRule, _engine.WinLength);
            }
            _updateLayout();

            ShowMatchOpeningBubble(cfg.Mode);

            if (cfg.Mode == GameMode.VsAI && _store.GetAIPiece(cfg.Mode) == _engine.CurrentTurn)
            {
                _aiCoroutine = _host.StartCoroutine(AITurnRoutine());
            }
        }

        private string GetOpeningStatusPrompt(GameMode mode, XOVariantRule variant, int winLen)
        {
            if (mode == GameMode.PuzzleStage && _store.CurrentPuzzle != null)
                return $"{_store.CurrentPuzzle.objectiveHint} ({_store.PuzzleMovesLeft} moves left)";
            if (mode == GameMode.VsAI && _store.GetAIPiece(mode) == CellPiece.X)
                return "AI (X) goes first - thinking...";

            string firstMover = (mode == GameMode.TwoPlayerLocal)
                ? (_store.PlayerGoesFirst ? "Player 1 (X)" : "Player 2 (X)")
                : null;

            return variant switch
            {
                XOVariantRule.GravityDrop    => firstMover != null ? $"{firstMover} goes first! Tap any column to drop X." : "Gravity Drop: Tap any column to drop X to the bottom!",
                XOVariantRule.GobbletStack   => "Gobblet Stack: Place X or gobble a smaller enemy O!",
                XOVariantRule.Infinite3x3    => "Infinite 3×3: Max 3 pieces per side - Connect 3 to win!",
                XOVariantRule.StrictCaro     => "Strict Caro: Connect 5 with at least 1 unblocked end!",
                XOVariantRule.ChaosMinefield => "Chaos Board: Claim Gold, Lightning & Portals, watch for Mines!",
                _                            => firstMover != null
                    ? $"{firstMover} moves first! Tap any square to place X (Connect {winLen})."
                    : $"Your move! Tap any square to place X (Connect {winLen})."
            };
        }

        private void ShowMatchOpeningBubble(GameMode mode)
        {
            if (mode == GameMode.VsAI)
            {
                XOBotProfile bot = XOProgressionSystem.GetActiveBot();
                _effects.ShowBotReactionBubble($"{bot.botName}: \"{bot.PickRandom(bot.greetingLines)}\"");
            }
            else if (mode == GameMode.TowerClimb || mode == GameMode.Tower2)
            {
                TowerFloorBlind blind = XORoguelikeRunManager.GetActiveBlind();
                string prefix = mode == GameMode.Tower2 ? $"T2 FLOOR {blind.floorNumber} ({XORoguelikeRunManager.BossMaxHp} HP)" : $"FLOOR {blind.floorNumber}";
                _effects.SpawnBossCutIn(
                    $"{prefix} · {blind.bossName.ToUpper()}",
                    mode == GameMode.Tower2 ? $"{blind.blindName} · Form 5 or Shapes (+/×/2×2) to deal DMG!" : blind.blindName,
                    XOProceduralAssets.IconCrown,
                    blind.mapAccentColor.ToUnityColor());
                _effects.ShowBotReactionBubble($"{blind.bossName}: \"Floor {blind.floorNumber}: {blind.blindName}! Prepare yourself!\"");
                if (XORoguelikeRunManager.DisabledRelicThisMatch.HasValue)
                {
                    CaroRelic disabled = XORoguelikeRunManager.GetRelicData(XORoguelikeRunManager.DisabledRelicThisMatch.Value);
                    if (disabled != null)
                        _effects.SpawnTacticalCalloutBanner("THE ARM CURSE!", $"{disabled.name} is disabled on this floor!", XOProceduralAssets.ColCoral);
                }
                else if (XORoguelikeRunManager.HasRelic(CaroRelicType.BloodPact))
                {
                    _effects.SpawnTacticalCalloutBanner("BLOOD PACT!", "Both sides win at 4-in-a-row · +100% Floor Coins!", XOUIColors.Red600);
                }
            }
            else
            {
                _effects.HideBotChatBubble();
            }
        }

        /// <summary>Returns true when cell taps should stage a preview first before committing.</summary>
        public bool ShouldUseConfirmMode(XOMatchConfig cfg)
        {
            if (_store == null) return false;
            return _store.MoveInputMode switch
            {
                MoveInputMode.OneTap        => false,
                MoveInputMode.AlwaysConfirm => true,
                _                           => _engine.BoardSize >= 15 && (Application.isMobilePlatform || Input.touchSupported || !_battle.IsLandscapeLayout)
            };
        }

        /// <summary>Advances turn countdown during live play and auto-moves/passes on expiration.</summary>
        public void TickTurnTimer(float deltaTime)
        {
            XOMatchConfig cfg = _getConfig();
            if (_engine.State != MatchState.Playing || cfg.TurnTimeLimit <= 0.01f) return;

            _store.TurnTimerRemaining -= deltaTime;
            _battle.UpdateTimerVisual(cfg.TurnTimeLimit);
            if (_store.TurnTimerRemaining > 0f) return;

            _store.TurnTimerRemaining = cfg.TurnTimeLimit;
            CellPiece humanPiece = _store.GetHumanPiece(cfg.Mode);
            if (cfg.IsVsAI && _engine.CurrentTurn == humanPiece && !_store.IsAIThinking)
            {
                if (_store.PendingConfirmCell.IsValid && _engine.CanPlace(_store.PendingConfirmCell.x, _store.PendingConfirmCell.y))
                {
                    CommitHumanMove(_store.PendingConfirmCell.x, _store.PendingConfirmCell.y, cfg);
                }
                else
                {
                    XOCellPos autoPos = _engine.FindFirstOpenCellTopLeft();
                    if (autoPos.IsValid) CommitHumanMove(autoPos.x, autoPos.y, cfg);
                }
            }
            else
            {
                _engine.PassTurn();
                _battle.RefreshTurnAndScore(cfg.Mode, cfg.TurnTimeLimit);
            }
        }

        /// <summary>Processes cell taps for either active skill targeting or standard piece placement.</summary>
        public void OnBoardCellClicked(int row, int col)
        {
            if (Time.unscaledTime - _battle.LastBoardDragEndTime < 0.08f) return;
            XOMatchConfig cfg = _getConfig();
            if (_store.IsAIThinking || _engine.State != MatchState.Playing) return;
            _battle.ClosePowersDrawer();

            if (_skills.TryHandleTargetedCellClick(row, col, cfg.Mode)) return;

            if (_engine.VariantRule == XOVariantRule.GravityDrop)
            {
                int landingRow = _engine.GetGravityLandingRow(col);
                if (landingRow < 0)
                {
                    _battle.StatusBannerText.text = "Column full! Tap another column to drop your piece.";
                    _audio.PlaySfx("click");
                    return;
                }
                row = landingRow;
            }

            if (_engine.IsRockObstacle(row, col) && !_engine.CanPlace(row, col))
            {
                _battle.StatusBannerText.text = "Rock Obstacle! Nobody can place on a rock square.";
                _audio.PlaySfx("click");
                return;
            }

            if (_engine.IsFrozenFor(row, col, _engine.CurrentTurn))
            {
                _battle.StatusBannerText.text = "This square is frozen! Choose another square.";
                _audio.PlaySfx("click");
                return;
            }

            if (!_engine.CanPlace(row, col)) return;
            CellPiece humanPiece = _store.GetHumanPiece(cfg.Mode);
            if (cfg.IsVsAI && _engine.CurrentTurn != humanPiece) return;

            if (ShouldUseConfirmMode(cfg))
            {
                if (_store.PendingConfirmCell.IsValid && _store.PendingConfirmCell.x == row && _store.PendingConfirmCell.y == col)
                {
                    CommitHumanMove(row, col, cfg);
                }
                else
                {
                    _store.PendingConfirmCell = new XOCellPos(row, col);
                    _audio.PlaySfx("click");
                    if (cfg.HapticsEnabled) XOPlayableAdsBridge.Instance?.TriggerHaptic(8);
                    _battle.RefreshAllCells(animateLastMove: false);
                    _battle.RefreshPendingConfirmUI(cfg.Mode);
                    string pieceSym = _engine.CurrentTurn == CellPiece.X ? "X" : "O";
                    _battle.StatusBannerText.text = $"Tap Place {pieceSym} or tap square again to confirm";
                }
                return;
            }

            CommitHumanMove(row, col, cfg);
        }

        /// <summary>Updates target cell preview and floating magnifier loupe while dragging across the board.</summary>
        public void OnBoardDragAim(int row, int col, Vector2 screenPos)
        {
            XOMatchConfig cfg = _getConfig();
            if (_store.IsAIThinking || _engine.State != MatchState.Playing || _store.SkillTargeting != ActiveSkillTargeting.None) return;
            if (!ShouldUseConfirmMode(cfg)) return;

            if (_engine.VariantRule == XOVariantRule.GravityDrop)
            {
                int landingRow = _engine.GetGravityLandingRow(col);
                if (landingRow < 0) return;
                row = landingRow;
            }

            CellPiece humanPiece = _store.GetHumanPiece(cfg.Mode);
            if (cfg.IsVsAI && _engine.CurrentTurn != humanPiece) return;
            if (!_engine.CanPlace(row, col)) return;

            if (!_store.PendingConfirmCell.IsValid || _store.PendingConfirmCell.x != row || _store.PendingConfirmCell.y != col)
            {
                _store.PendingConfirmCell = new XOCellPos(row, col);
                if (cfg.HapticsEnabled) XOPlayableAdsBridge.Instance?.TriggerHaptic(5);
                _battle.RefreshAllCells(animateLastMove: false);
                _battle.RefreshPendingConfirmUI(cfg.Mode);
                string pieceSym = _engine.CurrentTurn == CellPiece.X ? "X" : "O";
                _battle.StatusBannerText.text = $"Tap Place {pieceSym} or tap square again to confirm";
            }

            _battle.ShowAimLoupe(row, col, screenPos, _engine.CurrentTurn);
        }

        /// <summary>Hides the floating magnifier loupe when drag ends while keeping the preview locked.</summary>
        public void OnBoardDragEnd()
        {
            _battle.HideAimLoupe();
        }

        /// <summary>Commits the currently staged preview move when the bottom Confirm CTA is tapped.</summary>
        public void ConfirmPendingMove()
        {
            XOMatchConfig cfg = _getConfig();
            if (_store.IsAIThinking || _engine.State != MatchState.Playing || !_store.PendingConfirmCell.IsValid) return;

            XOCellPos pos = _store.PendingConfirmCell;
            CellPiece humanPiece = _store.GetHumanPiece(cfg.Mode);
            if (cfg.IsVsAI && _engine.CurrentTurn != humanPiece) return;
            if (!_engine.CanPlace(pos.x, pos.y))
            {
                CancelPendingMove(false);
                return;
            }

            CommitHumanMove(pos.x, pos.y, cfg);
        }

        /// <summary>Cancels the staged preview move and restores the primary bottom action dock.</summary>
        public void CancelPendingMove(bool playSound = true)
        {
            if (!_store.PendingConfirmCell.IsValid) return;
            XOMatchConfig cfg = _getConfig();
            _store.PendingConfirmCell = XOCellPos.Invalid;
            _battle.HideAimLoupe();
            if (playSound) _audio.PlaySfx("click");
            _battle.RefreshAllCells(animateLastMove: false);
            _battle.RefreshPendingConfirmUI(cfg.Mode);
            _battle.RefreshTurnAndScore(cfg.Mode, cfg.TurnTimeLimit);
        }

        private void CommitHumanMove(int row, int col, XOMatchConfig cfg)
        {
            CellPiece aiPiece = _store.GetAIPiece(cfg.Mode);
            ExecuteMove(row, col);

            if (cfg.Mode == GameMode.PuzzleStage && _engine.State == MatchState.Playing)
            {
                _store.PuzzleMovesLeft--;
                _battle.RefreshTurnAndScore(cfg.Mode, cfg.TurnTimeLimit);
                if (_store.PuzzleMovesLeft <= 0)
                {
                    _outcomes.HandlePuzzleOutOfMoves();
                    return;
                }
            }
            else if (cfg.IsTowerAny && _engine.State == MatchState.Playing)
            {
                XORoguelikeRunManager.PlayerMovesThisMatch++;
                TowerFloorBlind blind = XORoguelikeRunManager.GetActiveBlind();
                int moveLimit = XORoguelikeRunManager.GetMoveLimit(blind, _store.Coins);
                if (moveLimit > 0 && XORoguelikeRunManager.PlayerMovesThisMatch >= moveLimit)
                {
                    if (XORoguelikeRunManager.TryUseSecondWind())
                    {
                        _audio.PlaySfx("powerup");
                        _effects.SpawnRelicActivationChain(CaroRelicType.SecondWind, row, col, "+10 HANDS!", XOProceduralAssets.ColMint);
                        _effects.SpawnTacticalCalloutBanner("SECOND WIND!", "+10 hands! The relic is spent.", XOProceduralAssets.ColMint);
                        _battle.RefreshBattleRelicBar(cfg.Mode);
                    }
                    else
                    {
                        _audio.PlaySfx("lose");
                        _battle.StatusBannerText.text = $"OUT OF MOVES! Limit of {moveLimit} moves reached!";
                        _outcomes.ScheduleDelayedModal(0.6f, _outcomes.ProcessPlayerDefeatConsequences);
                        return;
                    }
                }
            }

            if (_engine.State == MatchState.Playing && cfg.IsVsAI && _engine.CurrentTurn == aiPiece)
            {
                _aiCoroutine = _host.StartCoroutine(AITurnRoutine());
            }
        }

        private void ExecuteMove(int row, int col)
        {
            XOMatchConfig cfg = _getConfig();
            CellPiece mover = _engine.CurrentTurn;
            CellPiece opp = (mover == CellPiece.X) ? CellPiece.O : CellPiece.X;
            _store.PendingConfirmCell = XOCellPos.Invalid;
            _battle.HideAimLoupe();
            _battle.RefreshPendingConfirmUI(cfg.Mode);
            _store.ActiveHintCell = XOCellPos.Invalid;
            _store.TurnTimerRemaining = cfg.TurnTimeLimit;

            int evalRow = (_engine.VariantRule == XOVariantRule.GravityDrop) ? _engine.GetGravityLandingRow(col) : row;
            long atkBefore = (cfg.Mode == GameMode.Tower2 && evalRow >= 0 && _engine.IsValidCell(evalRow, col))
                ? _engine.EvaluatePoint(evalRow, col, mover) : 0;
            long defBefore = (cfg.Mode == GameMode.Tower2 && evalRow >= 0 && _engine.IsValidCell(evalRow, col))
                ? _engine.EvaluatePoint(evalRow, col, opp) : 0;

            PlaceResult result = _engine.TryPlace(row, col);
            if (!result.Placed) return;

            // Tower 2.0 Combat Resolution (Boss HP + Player 100 HP & Shield + Shape-Capture Combos + Line Clears!)
            Tower2CombatOutcome t2Outcome = null;
            if (cfg.Mode == GameMode.Tower2)
            {
                t2Outcome = (mover == CellPiece.X)
                    ? XOTower2Combat.ResolvePlayerMove(_engine, XORoguelikeRunManager.ActiveRun, result, atkBefore, defBefore)
                    : XOTower2Combat.ResolveBossMove(_engine, XORoguelikeRunManager.ActiveRun, result, XORoguelikeRunManager.CurrentFloor);
            }

            int landR = result.LandingCell.x;
            int landC = result.LandingCell.y;
            if (mover == CellPiece.X) _store.RelicComboCounter = 0;

            bool isGobble = !string.IsNullOrEmpty(result.TacticalCallout) && result.TacticalCallout.StartsWith("GOBBLED");
            _audio.PlaySfx(isGobble ? "gobble" : (mover == CellPiece.X ? "place_x" : "place_o"));
            if (cfg.HapticsEnabled) XOPlayableAdsBridge.Instance?.TriggerHaptic(isGobble ? 35 : 15);

            _effects.SpawnMoveImpactRipple(landR, landC, mover, isBigImpact: isGobble || result.GrantedExtraTurn || result.TriggeredRelic.HasValue || result.BossCoreShattered);
            if (isGobble) _effects.ShakeBoard(0.16f, 6f);

            // Explosive Relic Activation Chain: pop Relic chip -> glowing Energy Beam -> impact shockwave!
            if (mover == CellPiece.X && result.TriggeredRelic.HasValue)
            {
                CaroRelicType rType = result.TriggeredRelic.Value;
                CaroRelic rData = XORoguelikeCatalog.GetRelicData(rType);
                Color accent = rData != null ? rData.GetRarityColor() : XOProceduralAssets.ColSun;
                XOCellPos fxTarget = result.HasSecondaryCell ? result.SecondaryCell : result.LandingCell;
                string badge = rData != null ? rData.name : "RELIC!";
                _effects.SpawnRelicActivationChain(rType, fxTarget.x, fxTarget.y, badge, accent, _store.RelicComboCounter++);

                if (rType == CaroRelicType.PhantomBridge || rType == CaroRelicType.DominoGauntlet || rType == CaroRelicType.SiegeRam)
                {
                    _audio.PlaySfx("shatter_crunch");
                    _effects.SpawnHitStop(0.05f);
                    _effects.ShakeBoard(0.24f, 10f);
                }
            }

            // Boss Core Weakpoint Shattered (Caro x Go surround capture)!
            if (result.BossCoreShattered)
            {
                XOCellPos corePos = result.HasSecondaryCell ? result.SecondaryCell : result.LandingCell;
                _audio.PlaySfx("shatter_crunch");
                _effects.SpawnHitStop(0.065f);
                _effects.SpawnScreenFlash(XOUIColors.Violet600, 0.30f);
                _effects.ShakeBoard(0.38f, 15f);
                _effects.SpawnCellVFXBurst(corePos.x, corePos.y, XOUIColors.Violet600, XOUIColors.Amber400, 30);
                _effects.SpawnCoinShower(corePos.x, corePos.y, 7);
                _effects.SpawnBossCutIn("BOSS CORE SHATTERED!", "Boss STUNNED 1 turn · Gear silenced · +35 Coins!", XOProceduralAssets.IconCrown, XOUIColors.Violet600);
            }

            CellPiece humanPiece = _store.GetHumanPiece(cfg.Mode);
            bool isHumanMover = (cfg.Mode == GameMode.TwoPlayerLocal) ? (mover == CellPiece.X) : (mover == humanPiece);
            if (isHumanMover && result.CalloutBonusCoins > 0)
            {
                _effects.SpawnFloatingCellText(landR, landC, $"+{result.CalloutBonusCoins}c", XOUIColors.Amber500);
                if (!result.BossCoreShattered)
                    _effects.SpawnCoinShower(landR, landC, Mathf.Clamp(result.CalloutBonusCoins / 5, 2, 6));
            }
            else if (isHumanMover && result.GrantedExtraTurn)
            {
                _effects.SpawnFloatingCellText(landR, landC, "+1 TURN!", XOUIColors.Sky500);
                _effects.SpawnBoardEdgePulse(XOUIColors.Sky400);
            }

            DispatchSpecialTileFeedback(result, cfg.Mode);
            if (t2Outcome != null && t2Outcome.HasEvent)
                DispatchTower2CombatFX(landR, landC, mover, t2Outcome);
            HandleTowerPostMoveEvents(landR, landC, mover, cfg.Mode);

            if (result.StrictBlockedFive && _engine.State == MatchState.Playing)
            {
                _effects.SpawnTacticalCalloutBanner("STRICT BLOCK RULE!", "5-in-a-row blocked on both ends does NOT win!", XOProceduralAssets.ColMuted);
            }

            if (_engine.RequiredWinLines > 1 && _engine.State == MatchState.Playing)
            {
                if (mover == CellPiece.X && _engine.CompletedWinLinesX.Count == 1 && !_store.AnnouncedFirstFiveX)
                {
                    _store.AnnouncedFirstFiveX = true;
                    _audio.PlaySfx("reward");
                    _effects.SpawnTacticalCalloutBanner("1ST FIVE LOCKED! (1/2)", "Connect a 2ND distinct 5-in-a-row to claim victory!", XOProceduralAssets.ColSun);
                }
                else if (mover == CellPiece.O && _engine.CompletedWinLinesO.Count == 1 && !_store.AnnouncedFirstFiveO)
                {
                    _store.AnnouncedFirstFiveO = true;
                    _audio.PlaySfx("lose");
                    _effects.SpawnTacticalCalloutBanner("BOSS LOCKED 1ST FIVE! (1/2)", "Boss needs only 1 more line to win!", XOProceduralAssets.ColCoral);
                }
            }

            RefreshOracleCompassHint(cfg.Mode);
            _battle.RefreshAllCells(animateLastMove: true);
            _battle.RefreshBottomActionBadges();
            _battle.RefreshBattleRelicBar(cfg.Mode);

            if (_engine.State != MatchState.Playing)
            {
                _outcomes.HandleMatchEnded(_engine.State);
            }
            else
            {
                _battle.RefreshTurnAndScore(cfg.Mode, cfg.TurnTimeLimit);
                if (result.GrantedExtraTurn && (cfg.Mode == GameMode.TwoPlayerLocal || mover == humanPiece))
                {
                    string pieceSym = mover == CellPiece.X ? "X" : "O";
                    _battle.StatusBannerText.text = result.TriggeredSpecial == SpecialTileType.ExtraTurnLightning
                        ? $"LIGHTNING BONUS TURN! Place one more {pieceSym} immediately!"
                        : $"{result.TacticalCallout ?? "BONUS TURN!"} - Place one more {pieceSym} immediately!";
                }
            }
        }

        private void DispatchSpecialTileFeedback(PlaceResult result, GameMode mode)
        {
            int r = result.LandingCell.x;
            int c = result.LandingCell.y;
            CellPiece mover = result.PlacedPiece;
            bool isHuman = (mode == GameMode.TwoPlayerLocal) ? (mover == CellPiece.X) : (mover == _store.GetHumanPiece(mode));

            switch (result.TriggeredSpecial)
            {
                case SpecialTileType.GoldBonus:
                    _effects.SpawnCellVFXBurst(r, c, XOUIColors.Amber400, Color.white, 16);
                    if (isHuman)
                    {
                        XOProgressionSystem.TotalSpecialTilesClaimed++;
                        int goldGain = XORoguelikeRunManager.HasRelic(CaroRelicType.BountyHunter) ? 40 : 20;
                        _store.Coins += goldGain;
                        _effects.SpawnCoinShower(r, c, 5);
                        _effects.SpawnTacticalCalloutBanner("GOLD TILE CLAIMED!", $"+{goldGain} Bonus Coins!", XOUIColors.Amber600);
                    }
                    else if (mode == GameMode.VsAI)
                    {
                        XOBotProfile bot = XOProgressionSystem.GetActiveBot();
                        _effects.ShowBotReactionBubble($"{bot.botName}: \"Haha! Snagged the Gold Tile before you!\"");
                    }
                    break;

                case SpecialTileType.ExtraTurnLightning:
                    _effects.SpawnLightningBolt(r, c);
                    _effects.SpawnBoardEdgePulse(XOUIColors.Amber400);
                    if (isHuman) XOProgressionSystem.TotalSpecialTilesClaimed++;
                    _effects.SpawnTacticalCalloutBanner(
                        isHuman ? "LIGHTNING BONUS TURN!" : "BOT BONUS TURN!",
                        isHuman ? "You get to place 1 MORE piece right now!" : "Bot claimed a Lightning Tile & goes again!",
                        isHuman ? XOUIColors.Sky500 : XOUIColors.Red500);
                    break;

                case SpecialTileType.HiddenMine:
                    _audio.PlaySfx("bomb");
                    _effects.SpawnHitStop(0.045f);
                    _effects.ShakeBoard(0.32f, 13f);
                    _effects.SpawnScreenFlash(XOUIColors.Red500, 0.22f);
                    _effects.SpawnCellVFXBurst(r, c, XOUIColors.Red500, XOUIColors.Orange500, 24);
                    if (isHuman) XOProgressionSystem.TotalSpecialTilesClaimed++;
                    _effects.SpawnTacticalCalloutBanner("MINE BLAST TRIGGERED!", "Blasted adjacent pieces around the mine!", XOUIColors.Red600);
                    break;

                case SpecialTileType.WarpPortal:
                    _audio.PlaySfx("swap");
                    _effects.SpawnCellVFXBurst(r, c, XOUIColors.Purple500, XOUIColors.Cyan400, 20);
                    if (result.TwinCell.IsValid)
                        _effects.SpawnCellVFXBurst(result.TwinCell.x, result.TwinCell.y, XOUIColors.Purple500, Color.white, 14);
                    if (isHuman) XOProgressionSystem.TotalSpecialTilesClaimed++;
                    _effects.SpawnTacticalCalloutBanner("WARP PORTAL CLONE!", "Spawned a BONUS Twin Piece on the linked Portal!", XOUIColors.Purple600);
                    break;

                default:
                    if (!string.IsNullOrEmpty(result.TacticalCallout) && _engine.State == MatchState.Playing)
                    {
                        DispatchTacticalCallout(result, mover, mode);
                    }
                    break;
            }

            // Ensure relic/tactical bonus coins are still granted even if the player also stepped on a Special Tile.
            if (result.TriggeredSpecial != SpecialTileType.None && isHuman && result.CalloutBonusCoins > 0)
            {
                _store.Coins += result.CalloutBonusCoins;
            }
        }

        private void DispatchTacticalCallout(PlaceResult result, CellPiece mover, GameMode mode)
        {
            bool isHuman = (mode == GameMode.TwoPlayerLocal) ? (mover == CellPiece.X) : (mover == _store.GetHumanPiece(mode));
            if (isHuman)
            {
                XOProgressionSystem.TotalTacticalCallouts++;
                _audio.PlaySfx("callout");
                _store.Coins += result.CalloutBonusCoins;
                string pieceSym = mover == CellPiece.X ? "X" : "O";
                string subText = result.CalloutBonusCoins > 0
                    ? $"+{result.CalloutBonusCoins} Tactical Bonus Coins!"
                    : (result.GrantedExtraTurn ? $"Bonus turn granted! Place 1 more {pieceSym} right now!" : "Relic effect triggered!");
                _effects.SpawnTacticalCalloutBanner(result.TacticalCallout, subText, XOUIColors.Green600);
                if (mode == GameMode.VsAI)
                {
                    XOBotProfile bot = XOProgressionSystem.GetActiveBot();
                    _effects.ShowBotReactionBubble($"{bot.botName}: \"{bot.PickRandom(bot.onPlayerGoodMoveLines)}\"");
                }
                else if (mode == GameMode.TowerClimb)
                {
                    TowerFloorBlind blind = XORoguelikeRunManager.GetActiveBlind();
                    _effects.ShowBotReactionBubble($"{blind.bossName}: \"Impressive move! But can you conquer the floor?\"");
                }
            }
            else if (mode == GameMode.VsAI)
            {
                XOBotProfile bot = XOProgressionSystem.GetActiveBot();
                _effects.ShowBotReactionBubble($"{bot.botName}: \"{bot.PickRandom(bot.onBotThreatLines)}\"");
            }
            else if (mode == GameMode.TowerClimb)
            {
                TowerFloorBlind blind = XORoguelikeRunManager.GetActiveBlind();
                _effects.ShowBotReactionBubble($"{blind.bossName}: \"Feel the power of Floor {blind.floorNumber}!\"");
            }
        }

        private void DispatchTower2CombatFX(int r, int c, CellPiece mover, Tower2CombatOutcome cbt)
        {
            if (mover == CellPiece.X)
            {
                Color accent = cbt.IsShapeCapture
                    ? XOUIColors.Violet600
                    : (cbt.IsFinisher ? XOUIColors.Amber600 : (cbt.IsCritical ? XOProceduralAssets.ColCoral : XOUIColors.Sky500));

                if (cbt.ClearedCells.Count > 0)
                {
                    _audio.PlaySfx(cbt.IsShapeCapture ? "thunder_crack" : "shatter_crunch");
                    _effects.SpawnHitStop(0.055f);
                    _effects.SpawnSequentialLineBurn(cbt.ClearedCells, accent);
                }
                else if (cbt.FinalDamage > 0)
                {
                    _audio.PlaySfx(cbt.IsCritical ? "callout" : "relic_ping_2");
                }

                if (cbt.TriggeredRelic.HasValue)
                {
                    _effects.SpawnRelicActivationChain(cbt.TriggeredRelic.Value, r, c, cbt.StrikeTitle, accent, _store.RelicComboCounter++);
                }

                string dmgHeader = cbt.FinalDamage > 0 ? $"{cbt.StrikeTitle} -{cbt.FinalDamage} HP" : cbt.StrikeTitle;
                _effects.SpawnDamageNumber(r, c, dmgHeader, cbt.FormulaText, accent, cbt.IsCritical || cbt.IsFinisher || cbt.IsShapeCapture);

                if (cbt.IsFinisher || cbt.IsShapeCapture)
                    _effects.SpawnTacticalCalloutBanner(cbt.StrikeTitle, cbt.FormulaText, accent);

                if (cbt.GrantedExtraTurn)
                    _effects.SpawnBoardEdgePulse(XOUIColors.Sky400);
            }
            else
            {
                if (cbt.ClearedCells.Count > 0)
                    _effects.SpawnSequentialLineBurn(cbt.ClearedCells, cbt.TriggeredRedTalisman ? XOProceduralAssets.ColMint : XOUIColors.Red500);

                if (cbt.TriggeredRedTalisman)
                {
                    _audio.PlaySfx("powerup");
                    _effects.SpawnHitStop(0.06f);
                    _effects.SpawnRelicActivationChain(CaroRelicType.RedTalisman, r, c, "COUNTER -100!", XOProceduralAssets.ColMint);
                    _effects.SpawnDamageNumber(r, c, cbt.StrikeTitle, cbt.FormulaText, XOProceduralAssets.ColMint, isCrit: true);
                }
                else
                {
                    _audio.PlaySfx("bomb");
                    _effects.SpawnHitStop(0.055f);
                    _effects.SpawnScreenFlash(XOUIColors.Red500, 0.28f);
                    _effects.ShakeBoard(0.36f, 14f);
                    _effects.SpawnDamageNumber(r, c, cbt.StrikeTitle, cbt.FormulaText, XOUIColors.Red600, isCrit: true);
                    if (cbt.TriggeredLastStand)
                    {
                        _effects.SpawnBossCutIn("LAST STAND · 1 HP!", "Survived the fatal blow! Finish the Boss now!", XOProceduralAssets.IconShield, XOUIColors.Amber500);
                    }
                    else if (cbt.TriggeredCrimsonWard || cbt.TriggeredVampireRevive)
                    {
                        _effects.SpawnTacticalCalloutBanner(cbt.StrikeTitle, cbt.FormulaText, XOProceduralAssets.ColSun);
                    }
                }
            }
        }

        private void HandleTowerPostMoveEvents(int row, int col, CellPiece mover, GameMode mode)
        {
            if (mode != GameMode.TowerClimb && mode != GameMode.Tower2) return;

            if (mover == CellPiece.X && XORoguelikeRunManager.HasRelic(CaroRelicType.ShatterHammer))
            {
                if (_engine.TryExecuteShatterHammer(row, col, out XOCellPos shatteredCell))
                {
                    _audio.PlaySfx("shatter_crunch");
                    _effects.SpawnHitStop(0.05f);
                    _effects.ShakeBoard(0.24f, 10f);
                    _effects.SpawnRelicActivationChain(CaroRelicType.ShatterHammer, shatteredCell.x, shatteredCell.y, "SHATTER!", XOProceduralAssets.ColCoral, _store.RelicComboCounter++);
                    _effects.SpawnTacticalCalloutBanner("RUNE BREAKER!", "Shattered and destroyed adjacent Bot piece!", XOProceduralAssets.ColCoral);
                }
            }

            if (_engine.State != MatchState.Playing) return;
            TowerFloorBlind blind = XORoguelikeRunManager.GetActiveBlind();
            if (blind == null) return;

            if (blind.hasMidMatchShift && !_store.MidMatchShiftTriggered && _engine.MoveHistory.Count >= blind.midMatchShiftTurn)
            {
                _store.MidMatchShiftTriggered = true;
                _effects.ShakeBoard(0.35f, 12f);
                _effects.SpawnBossCutIn(blind.midMatchShiftTitle, blind.midMatchShiftDesc, XOProceduralAssets.IconFlame, XOProceduralAssets.ColCoral);
                ApplyMidMatchBlindEffect(blind);
            }

            if (blind.hasCollapsingPerimeter && _engine.MoveHistory.Count > 0 && (_engine.MoveHistory.Count == 18 || (blind.blindType == BossBlindType.OverlordApex && _engine.MoveHistory.Count % 10 == 0)))
            {
                if (_engine.CollapseNextPerimeterRing(out List<XOCellPos> collapsed))
                {
                    _audio.PlaySfx("shatter_crunch");
                    _effects.ShakeBoard(0.34f, 12f);
                    foreach (XOCellPos cell in collapsed)
                        _effects.SpawnCellVFXBurst(cell.x, cell.y, XOProceduralAssets.ColCoral, XOProceduralAssets.ColSun, 10);
                    _effects.SpawnTacticalCalloutBanner("ARENA COLLAPSED!", "Outer perimeter crumbled into rubble!", XOProceduralAssets.ColCoral);
                }
            }

            if (blind.hasCosmicShift && _engine.MoveHistory.Count == 16)
            {
                if (_engine.ExecuteCosmicShift(out List<XOCellPos> struck))
                {
                    foreach (XOCellPos cell in struck)
                        _effects.SpawnLightningBolt(cell.x, cell.y);
                    _effects.SpawnTacticalCalloutBanner("STORM TEMPEST!", "Second wave of lightning struck!", XOProceduralAssets.ColSky);
                }
            }
        }

        private void ApplyMidMatchBlindEffect(TowerFloorBlind blind)
        {
            BossBlindType effect = blind.midShiftEffect != BossBlindType.None ? blind.midShiftEffect : blind.blindType;
            if (effect == BossBlindType.TheArm) _engine.VariantRule = XOVariantRule.StrictCaro;
            else if (effect == BossBlindType.TwinDragon) _engine.RequiredWinLines = 2;
            else if (effect == BossBlindType.FogOfWar) FreezeRandomStrategicTiles(3, 2);
            else if (effect == BossBlindType.CollapsingArena && _engine.CollapseNextPerimeterRing(out List<XOCellPos> collapsed))
            {
                foreach (XOCellPos c in collapsed) _effects.SpawnCellVFXBurst(c.x, c.y, XOProceduralAssets.ColCoral, XOProceduralAssets.ColSun, 10);
            }
            else if (effect == BossBlindType.StormColosseum && _engine.ExecuteCosmicShift(out List<XOCellPos> struck))
            {
                foreach (XOCellPos c in struck) _effects.SpawnCellVFXBurst(c.x, c.y, XOProceduralAssets.ColSky, Color.white, 14);
            }
        }

        private void FreezeRandomStrategicTiles(int count, int duration)
        {
            List<XOCellPos> candidates = _engine.GetCandidateCells(2);
            int frozen = 0;
            while (candidates.Count > 0 && frozen < count)
            {
                int idx = UnityEngine.Random.Range(0, candidates.Count);
                XOCellPos pos = candidates[idx];
                candidates.RemoveAt(idx);
                if (_engine.FreezeEmptyCell(pos.x, pos.y, duration))
                {
                    _effects.SpawnCellVFXBurst(pos.x, pos.y, XOUIColors.Sky400, Color.white, 12);
                    frozen++;
                }
            }
        }

        /// <summary>Natural randomized human-like pacing for AI moves (quick opening snaps + varied mid-game cadence).</summary>
        private float GetNaturalAIDelaySeconds(bool isFollowUpMove = false)
        {
            if (isFollowUpMove) return UnityEngine.Random.Range(0.28f, 0.56f);
            if (_engine.MoveHistory.Count <= 2) return UnityEngine.Random.Range(0.30f, 0.58f);

            float roll = UnityEngine.Random.value;
            if (roll < 0.30f) return UnityEngine.Random.Range(0.34f, 0.54f);
            if (roll < 0.80f) return UnityEngine.Random.Range(0.56f, 0.94f);
            return UnityEngine.Random.Range(0.96f, 1.38f);
        }

        private IEnumerator AITurnRoutine()
        {
            _store.IsAIThinking = true;
            XOMatchConfig cfg = _getConfig();
            _battle.RefreshTurnAndScore(cfg.Mode, cfg.TurnTimeLimit);

            XOBotProfile activeBot = (cfg.Mode == GameMode.VsAI) ? XOProgressionSystem.GetActiveBot() : null;
            TowerFloorBlind blind = cfg.IsTowerAny ? XORoguelikeRunManager.GetActiveBlind() : null;
            XOBotProfile aiProfile = activeBot ?? (blind != null ? XOBossKit.MakeProfile(blind) : null);
            AIDifficulty aiDiff = (cfg.Mode == GameMode.PuzzleStage)
                ? AIDifficulty.Hard
                : (cfg.IsTowerAny && blind != null) ? blind.difficulty
                : cfg.Difficulty;

            CellPiece aiPiece = _store.GetAIPiece(cfg.Mode);
            while (_engine.State == MatchState.Playing && _engine.CurrentTurn == aiPiece)
            {
                yield return new WaitForSeconds(GetNaturalAIDelaySeconds());

                // Boss Core Shatter Stun: Boss skips its move and hands turn back to X!
                if (cfg.IsTowerAny && _engine.ConsumeBossStunTurn())
                {
                    _effects.SpawnTacticalCalloutBanner("BOSS STUNNED!", "Boss Core shattered - enemy skips turn!", XOUIColors.Violet600);
                    _engine.ForceCurrentTurn(CellPiece.X);
                    break;
                }

                // Classic Caro / Strict Caro stays 100% pure board tactics: bots never cast freeze/magic skills in Classic mode!
                bool isClassicRule = cfg.Variant == XOVariantRule.ClassicCaro || cfg.Variant == XOVariantRule.StrictCaro;
                if (!isClassicRule && aiPiece == CellPiece.O && !_store.BotUsedCounterSkillThisMatch && cfg.Mode == GameMode.VsAI && activeBot != null)
                {
                    if (_engine.TryExecuteBotCounterFreeze(activeBot, out XOCellPos frozenCell))
                    {
                        _store.BotUsedCounterSkillThisMatch = true;
                        _effects.SpawnIcicleSlam(frozenCell.x, frozenCell.y);
                        _battle.RefreshAllCells(animateLastMove: false);
                        _effects.SpawnTacticalCalloutBanner($"{activeBot.botName.ToUpper()} COUNTER!", "Bot FROZE your open square for 3 turns!", XOUIColors.Sky600);
                        _effects.ShowBotReactionBubble($"{activeBot.botName}: \"{activeBot.PickRandom(activeBot.onBotCounterSkillLines)}\"");
                        yield return new WaitForSeconds(0.45f);
                    }
                }

                if (_engine.TryExecuteGuardianAegis(out XOCellPos aegisCell))
                {
                    _audio.PlaySfx("shield");
                    _effects.SpawnRelicActivationChain(CaroRelicType.GuardianAegis, aegisCell.x, aegisCell.y, "AEGIS!", XOProceduralAssets.ColLilac);
                    _battle.RefreshAllCells(animateLastMove: false);
                    _battle.RefreshBattleRelicBar(cfg.Mode);
                    _effects.SpawnTacticalCalloutBanner("GUARDIAN AEGIS!", "Relic auto-froze AI's winning threat for 2 turns!", XOProceduralAssets.ColLilac);
                    yield return new WaitForSeconds(0.45f);
                }

                // Execute 1-turn telegraphed Boss Intent (non-freeze pre-move attacks like FlameBlade / ThornArmor)
                if (cfg.IsTowerAny && blind != null && _engine.PendingBossIntentType != BossIntentType.None
                    && _engine.PendingBossIntentType != BossIntentType.FreezeCell)
                {
                    yield return ResolvePendingBossIntentRoutine(blind);
                }

                XOCellPos aiMove = _engine.CalculateAIMove(aiPiece, aiDiff, aiProfile);
                if (!aiMove.IsValid) break;
                ExecuteMove(aiMove.x, aiMove.y);

                if (cfg.IsTowerAny && blind != null && _engine.State == MatchState.Playing)
                {
                    if (XOBossKit.IsDoubleMoveDue(blind, _engine.MoveHistory.Count))
                    {
                        _effects.SpawnTacticalCalloutBanner("THUNDER HAMMER!", $"{blind.bossName} triggers a lightning DOUBLE MOVE!", XOProceduralAssets.ColSun);
                        yield return new WaitForSeconds(GetNaturalAIDelaySeconds(isFollowUpMove: true));
                        XOCellPos extraMove = _engine.CalculateAIMove(CellPiece.O, aiDiff, aiProfile);
                        if (extraMove.IsValid)
                        {
                            _effects.SpawnLightningBolt(extraMove.x, extraMove.y);
                            _engine.ForceCurrentTurn(CellPiece.O);
                            ExecuteMove(extraMove.x, extraMove.y);
                        }
                    }

                    // Resolve telegraphed FreezeCell AFTER Boss moves so thawed square favors the player!
                    if (_engine.State == MatchState.Playing && _engine.PendingBossIntentType == BossIntentType.FreezeCell)
                    {
                        yield return ResolvePendingBossIntentRoutine(blind);
                    }

                    // Telegraph next Boss Intent 1 turn in advance so the player can read & counter it!
                    if (_engine.State == MatchState.Playing
                        && _engine.PendingBossIntentType == BossIntentType.None
                        && XOBossKit.CanUseSkill(blind, _store.BotSkillUses, _store.BotLastSkillPly, _engine.MoveHistory.Count))
                    {
                        if (_engine.TryPrepareBossIntent(blind.botEquipment))
                        {
                            _audio.PlaySfx("bot_chat");
                            _battle.RefreshAllCells(animateLastMove: false);
                            string intentWarn = _engine.PendingBossIntentType == BossIntentType.FreezeCell
                                ? "Boss aims Frost Staff at the glowing square! Occupy it to counter!"
                                : (_engine.PendingBossIntentType == BossIntentType.FlameBomb
                                    ? "Boss locks Flame Blade onto your X stone! Win before it detonates!"
                                    : "Boss aims Thorn Rock at the marked square! Occupy it to counter!");
                            _effects.ShowBotReactionBubble($"{blind.bossName}: \"{intentWarn}\"");
                        }
                    }
                }
            }

            _store.IsAIThinking = false;
            if (_engine.State == MatchState.Playing)
            {
                RefreshOracleCompassHint(cfg.Mode);
                if (cfg.IsTowerAny && _store.ActiveHintCell.IsValid)
                    _battle.RefreshAllCells(animateLastMove: false);
                _battle.RefreshTurnAndScore(cfg.Mode, cfg.TurnTimeLimit);
            }
        }

        private IEnumerator ResolvePendingBossIntentRoutine(TowerFloorBlind blind)
        {
            if (_engine.TryExecutePendingBossIntent(out BossIntentType execType, out XOCellPos targetCell, out bool countered))
            {
                RecordBossSkillUse();
                if (execType == BossIntentType.FreezeCell)
                {
                    _effects.SpawnIcicleSlam(targetCell.x, targetCell.y);
                    _effects.SpawnTacticalCalloutBanner($"{blind.bossName.ToUpper()} FROST!", "Frost Staff FROZE the marked square!", XOProceduralAssets.ColSky);
                }
                else if (execType == BossIntentType.FlameBomb)
                {
                    _effects.SpawnMeteorStrike(targetCell.x, targetCell.y);
                    _effects.SpawnTacticalCalloutBanner($"{blind.bossName.ToUpper()} METEOR!", "Flame Blade incinerated the marked X stone!", XOProceduralAssets.ColCoral);
                }
                else if (execType == BossIntentType.ThornRock)
                {
                    _audio.PlaySfx("shatter_crunch");
                    _effects.ShakeBoard(0.26f, 10f);
                    _effects.SpawnCellVFXBurst(targetCell.x, targetCell.y, XOUIColors.Amber500, XOProceduralAssets.ColMuted, 22);
                    _effects.SpawnTacticalCalloutBanner($"{blind.bossName.ToUpper()} THORN!", "Thorn Armor dropped a Rock on the marked square!", XOProceduralAssets.ColMuted);
                }
                _battle.RefreshAllCells(animateLastMove: false);
                yield return new WaitForSeconds(0.42f);
            }
            else if (countered)
            {
                RecordBossSkillUse();
                _audio.PlaySfx("shield");
                _effects.SpawnTacticalCalloutBanner("INTENT COUNTERED!", "You blocked the Boss's telegraphed attack!", XOProceduralAssets.ColMint);
                _battle.RefreshAllCells(animateLastMove: false);
                yield return new WaitForSeconds(0.32f);
            }
        }

        private void RefreshOracleCompassHint(GameMode mode)
        {
            if ((mode == GameMode.TowerClimb || mode == GameMode.Tower2)
                && _engine.State == MatchState.Playing
                && _engine.CurrentTurn == CellPiece.X
                && XORoguelikeRunManager.HasRelic(CaroRelicType.BountyHunter))
            {
                _store.ActiveHintCell = _engine.CalculateBestHint(CellPiece.X, out _);
            }
        }

        private IEnumerator TryExecuteBossEquipmentRoutine(TowerFloorBlind blind, bool postMove)
        {
            bool isFreezeKit = blind.botEquipment == BotEquipmentType.FrostStaff || blind.botEquipment == BotEquipmentType.OmniCrown;
            if (isFreezeKit != postMove) yield break;
            if (!XOBossKit.CanUseSkill(blind, _store.BotSkillUses, _store.BotLastSkillPly, _engine.MoveHistory.Count)) yield break;

            if ((blind.botEquipment == BotEquipmentType.FrostStaff || blind.botEquipment == BotEquipmentType.OmniCrown)
                && _engine.TryExecuteBotCounterFreeze(new XOBotProfile { counterSkill = BotCounterSkill.CryoFreeze }, out XOCellPos frozenCell))
            {
                RecordBossSkillUse();
                _audio.PlaySfx("freeze");
                _effects.SpawnCellVFXBurst(frozenCell.x, frozenCell.y, XOProceduralAssets.ColSky, Color.white, 15);
                _battle.RefreshAllCells(animateLastMove: false);
                _effects.SpawnTacticalCalloutBanner($"{blind.bossName.ToUpper()} RELIC!", "Frost Staff FROZE your threat!", XOProceduralAssets.ColSky);
                yield return new WaitForSeconds(0.45f);
            }
            else if (blind.botEquipment == BotEquipmentType.FlameBlade && _engine.TryExecuteBotFlameBlade(out XOCellPos bombedCell))
            {
                RecordBossSkillUse();
                _audio.PlaySfx("bomb");
                _effects.SpawnCellVFXBurst(bombedCell.x, bombedCell.y, XOProceduralAssets.ColCoral, XOProceduralAssets.ColSun, 18);
                _battle.RefreshAllCells(animateLastMove: false);
                _effects.SpawnTacticalCalloutBanner($"{blind.bossName.ToUpper()} RELIC!", "Flame Blade BOMBED your critical piece!", XOProceduralAssets.ColCoral);
                yield return new WaitForSeconds(0.45f);
            }
            else if (blind.botEquipment == BotEquipmentType.ThornArmor && _engine.TryExecuteBotThornArmor(out XOCellPos _))
            {
                RecordBossSkillUse();
                _audio.PlaySfx("shield");
                _battle.RefreshAllCells(animateLastMove: false);
                _effects.SpawnTacticalCalloutBanner($"{blind.bossName.ToUpper()} RELIC!", "Thorn Armor blocked an attack corridor!", XOProceduralAssets.ColMuted);
                yield return new WaitForSeconds(0.45f);
            }
        }

        private void RecordBossSkillUse()
        {
            _store.BotSkillUses++;
            _store.BotLastSkillPly = _engine.MoveHistory.Count;
        }
    }
}
