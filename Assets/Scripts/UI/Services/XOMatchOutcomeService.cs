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
    /// Processes Win/Loss/Draw outcomes, Phoenix Sigil intercepts, Second-Chance prompts,
    /// progression updates (Stars, Streak, Quests, Bot Bounties), and delayed Result modal display.
    /// </summary>
    public sealed class XOMatchOutcomeService
    {
        private readonly MonoBehaviour _host;
        private readonly XOCaroEngine _engine;
        private readonly XOGameStateStore _store;
        private readonly XOAudioManager _audio;
        private readonly XOBattlePresenter _battle;
        private readonly XOBattleEffectsPresenter _effects;
        private readonly XOResultModalsPresenter _resultModals;
        private readonly Func<XOMatchConfig> _getConfig;
        private readonly Action _refreshAllHeaderAndLobby;

        private Coroutine _modalDelayCoroutine;

        public XOMatchOutcomeService(
            MonoBehaviour host,
            XOCaroEngine engine,
            XOGameStateStore store,
            XOAudioManager audio,
            XOBattlePresenter battle,
            XOBattleEffectsPresenter effects,
            XOResultModalsPresenter resultModals,
            Func<XOMatchConfig> getConfig,
            Action refreshAllHeaderAndLobby)
        {
            _host = host;
            _engine = engine;
            _store = store;
            _audio = audio;
            _battle = battle;
            _effects = effects;
            _resultModals = resultModals;
            _getConfig = getConfig;
            _refreshAllHeaderAndLobby = refreshAllHeaderAndLobby;
        }

        public void StopPendingModalCoroutines()
        {
            if (_modalDelayCoroutine != null)
            {
                _host.StopCoroutine(_modalDelayCoroutine);
                _modalDelayCoroutine = null;
            }
        }

        public void HandlePuzzleOutOfMoves()
        {
            _audio.PlaySfx("lose");
            _store.IsOutOfMovesPuzzleRevive = false;
            _battle.StatusBannerText.text = "Out of moves! Tap Retry puzzle to try again.";
            ScheduleDelayedModal(0.45f, ProcessPlayerDefeatConsequences);
        }

        public void HandleMatchEnded(MatchState endState)
        {
            XOMatchConfig cfg = _getConfig();
            _effects.DrawWinStrikeLineIfApplicable(_engine);

            if (cfg.Mode == GameMode.TwoPlayerLocal && (endState == MatchState.XWon || endState == MatchState.OWon))
            {
                CellPiece winPiece = (endState == MatchState.XWon) ? CellPiece.X : CellPiece.O;
                bool player1Won = winPiece == _store.GetLeftCardPiece(GameMode.TwoPlayerLocal);
                string pieceSym = winPiece == CellPiece.X ? "X" : "O";
                string winnerLabel = player1Won ? $"Player 1 ({pieceSym})" : $"Player 2 ({pieceSym})";
                if (player1Won) _store.ScoreX++;
                else _store.ScoreO++;

                _audio.PlaySfx("win");
                if (cfg.HapticsEnabled) XOPlayableAdsBridge.Instance?.TriggerHaptic(50);
                _effects.SpawnVictoryConfettiBurst();
                _battle.StatusBannerText.text = $"AWESOME! {winnerLabel} connected {_engine.WinLength} in a row!";
                string customTitle = $"{winnerLabel} Wins!";
                ScheduleDelayedModal(0.65f, () => _resultModals.ShowMatchResult(
                    endState,
                    cfg.Mode,
                    _engine.BoardSize,
                    _store.CurrentPuzzle,
                    $"{winnerLabel} connected {_engine.WinLength} in a row! Ready for a rematch?",
                    isHumanVictoryOverride: true,
                    customTitle: customTitle));
                _battle.RefreshScoresOnly();
                return;
            }

            CellPiece humanPiece = _store.GetHumanPiece(cfg.Mode);
            bool humanWon = (endState == MatchState.XWon && humanPiece == CellPiece.X)
                || (endState == MatchState.OWon && humanPiece == CellPiece.O);
            bool aiWon = (endState == MatchState.XWon && humanPiece == CellPiece.O)
                || (endState == MatchState.OWon && humanPiece == CellPiece.X);

            if (humanWon)
            {
                _store.ScoreX++;
                _audio.PlaySfx("win");
                if (cfg.HapticsEnabled) XOPlayableAdsBridge.Instance?.TriggerHaptic(50);
                _effects.SpawnVictoryConfettiBurst();
                string humanSym = humanPiece == CellPiece.X ? "X" : "O";
                _battle.StatusBannerText.text = $"AWESOME! You ({humanSym}) connected {_engine.WinLength} in a row!";
                ScheduleDelayedModal(0.65f, ProcessPlayerVictoryConsequences);
            }
            else if (aiWon)
            {
                HandleOpponentWin(cfg);
            }
            else if (endState == MatchState.Draw && cfg.IsTowerAny)
            {
                // Tower has no draws: a stalled board means the blind wins.
                _store.ScoreO++;
                _audio.PlaySfx("lose");
                _battle.StatusBannerText.text = "NO WINNER - THE BLIND TAKES THE FLOOR!";
                ScheduleDelayedModal(0.65f, ProcessPlayerDefeatConsequences);
            }
            else if (endState == MatchState.Draw)
            {
                _audio.PlaySfx("undo");
                _battle.StatusBannerText.text = "DRAW GAME! Well played by both sides!";
                ScheduleDelayedModal(0.55f, () => _resultModals.ShowMatchResult(MatchState.Draw, cfg.Mode, _engine.BoardSize, _store.CurrentPuzzle, ""));
            }

            _battle.RefreshScoresOnly();
        }

        private void HandleOpponentWin(XOMatchConfig cfg)
        {
            if (cfg.HapticsEnabled) XOPlayableAdsBridge.Instance?.TriggerHaptic(40);

            if (cfg.Mode == GameMode.TowerClimb && XORoguelikeRunManager.HasRelic(CaroRelicType.VampireFang) && !XORoguelikeRunManager.PhoenixSigilTriggeredThisMatch)
            {
                XORoguelikeRunManager.PhoenixSigilTriggeredThisMatch = true;
                if (_engine.IncinerateLastWinningPiece(out XOCellPos burntTile, freezeTurns: 2))
                {
                    _audio.PlaySfx("powerup");
                    if (cfg.HapticsEnabled) XOPlayableAdsBridge.Instance?.TriggerHaptic(75);
                    _effects.SpawnHitStop(0.06f);
                    _effects.SpawnScreenFlash(XOProceduralAssets.ColSun, 0.30f);
                    _effects.ShakeBoard(0.32f, 12f);
                    _effects.SpawnRelicActivationChain(CaroRelicType.VampireFang, burntTile.x, burntTile.y, "PHOENIX!", XOProceduralAssets.ColSun);
                    _effects.SpawnTacticalCalloutBanner("PHOENIX SIGIL!", "Holy flames incinerated the Bot's winning piece! Run saved!", XOProceduralAssets.ColSun);
                    if (XORoguelikeRunManager.HasRelic(CaroRelicType.BountyHunter))
                        _store.ActiveHintCell = _engine.CalculateBestHint(CellPiece.X, out _);
                    _battle.RefreshAllCells(animateLastMove: false);
                    _battle.RefreshTurnAndScore(cfg.Mode, cfg.TurnTimeLimit);
                    _battle.RefreshBattleRelicBar(cfg.Mode);
                    return;
                }
            }

            if (cfg.Mode == GameMode.TowerClimb && _engine.TryExecuteRedTalisman(out List<XOCellPos> erasedLine))
            {
                _audio.PlaySfx("powerup");
                if (cfg.HapticsEnabled) XOPlayableAdsBridge.Instance?.TriggerHaptic(90);
                _effects.SpawnHitStop(0.06f);
                if (erasedLine.Count > 0)
                    _effects.SpawnRelicActivationChain(CaroRelicType.RedTalisman, erasedLine[0].x, erasedLine[0].y, "TALISMAN!", XOProceduralAssets.ColCoral);
                _effects.SpawnSequentialLineBurn(erasedLine, XOProceduralAssets.ColCoral);
                _effects.SpawnTacticalCalloutBanner("RED TALISMAN!", "The talisman burned the Boss's winning line and crumbled to ash!", XOProceduralAssets.ColCoral);
                _battle.RefreshAllCells(animateLastMove: false);
                _battle.RefreshTurnAndScore(cfg.Mode, cfg.TurnTimeLimit);
                _battle.RefreshBattleRelicBar(cfg.Mode);
                return;
            }

            if (!cfg.IsTowerAny && cfg.Mode != GameMode.PuzzleStage && cfg.IsVsAI && !_store.ReviveUsedThisMatch)
            {
                _audio.PlaySfx("lose");
                _store.IsOutOfMovesPuzzleRevive = false;
                string aiSym = _store.GetAIPiece(cfg.Mode) == CellPiece.X ? "X" : "O";
                _battle.StatusBannerText.text = $"AI ({aiSym}) connected {_engine.WinLength}! Use Second Chance to block it now!";
                ScheduleDelayedModal(0.6f, () => _resultModals.ShowRevivePrompt(
                    "Second Chance",
                    $"AI ({aiSym}) connected {_engine.WinLength} in a row!\nWatch a quick bonus break to undo its winning move and reveal the exact block square.",
                    "Watch Ad · Revive & Block"));
            }
            else
            {
                _store.ScoreO++;
                _audio.PlaySfx(cfg.Mode == GameMode.TwoPlayerLocal ? "win" : "lose");
                ScheduleDelayedModal(0.65f, ProcessPlayerDefeatConsequences);
            }
        }

        private void ProcessPlayerVictoryConsequences()
        {
            XOMatchConfig cfg = _getConfig();
            XOProgressionSystem.TotalMatchesWon++;
            XOProgressionSystem.WinStreak++;
            int streak = XOProgressionSystem.WinStreak;
            int starsEarned = (streak >= 3) ? 2 : 1;
            XOProgressionSystem.TotalStars += starsEarned;
            XOProgressionSystem.ChestProgress = Mathf.Min(3, XOProgressionSystem.ChestProgress + 1);

            string extraNotes = $"+{starsEarned} Rank Star{(starsEarned > 1 ? "s" : "")} · Win Streak {streak}";

            if (cfg.Mode == GameMode.VsAI)
            {
                XOBotProfile bot = XOProgressionSystem.GetActiveBot();
                if (XOProgressionSystem.MarkBotConquered(XOProgressionSystem.SelectedBotIndex))
                {
                    _store.Coins += 80;
                    extraNotes += $"\nFirst-Time Victory vs {bot.botName}: +80 Bounty Coins! ({XOProgressionSystem.GetConqueredBotsCount()}/6 Rivals)";
                }
            }
            else if (cfg.IsTowerAny)
            {
                if (cfg.Mode == GameMode.Tower2)
                {
                    TowerFloorBlind blind = XORoguelikeRunManager.GetActiveBlind();
                    string grade = XOTower2Combat.EvaluateFloorGrade(XORoguelikeRunManager.ActiveRun, blind);
                    XORoguelikeRunManager.LastFloorGrade = grade;
                    if (grade == "S")
                    {
                        int sBonus = Mathf.Max(15, blind.coinReward / 2);
                        _store.Coins += sBonus;
                        XORoguelikeRunManager.FreeRerollsAvailable++;
                        extraNotes += $"\nS-RANK CLEAR! +{sBonus} Bonus Coins & +1 Free Shop Reroll!";
                    }
                    else if (grade == "A")
                    {
                        int aBonus = Mathf.Max(8, blind.coinReward / 5);
                        _store.Coins += aBonus;
                        extraNotes += $"\nA-RANK CLEAR! +{aBonus} Bonus Coins!";
                    }
                }
                if (XORoguelikeRunManager.HasRelic(CaroRelicType.CrownOfOmni))
                {
                    _store.Coins += 30;
                    XORoguelikeRunManager.RunTotalCoinsEarned += 30;
                    extraNotes += "\nOverlord Crown: +30 Bonus Coins!";
                }
            }
            else if (cfg.Mode == GameMode.PuzzleStage)
            {
                int clearedStage = XOProgressionSystem.CurrentPuzzleStage;
                XOProgressionSystem.CurrentPuzzleStage++;
                extraNotes += $"\nStage #{clearedStage} Cleared! Unlocked Stage #{XOProgressionSystem.CurrentPuzzleStage}!";
            }

            bool isDiag = _engine.IsWinningLineDiagonal();
            bool isHardOrPuzzle = cfg.Mode == GameMode.PuzzleStage || cfg.Difficulty == AIDifficulty.Hard;
            CellPiece humanPiece = _store.GetHumanPiece(cfg.Mode);
            if (XOProgressionSystem.CheckAndAdvanceMission(_engine.GetPlayerMadeMovesCount(humanPiece), isDiag, _store.UsedPowerUpThisMatch, streak, isHardOrPuzzle, out XOMissionData doneMission))
            {
                _store.Coins += doneMission.rewardCoins;
                extraNotes += $"\nQuest Complete '{doneMission.description}': +{doneMission.rewardCoins} Coins!";
            }

            _resultModals.ShowMatchResult(_engine.State, cfg.Mode, _engine.BoardSize, _store.CurrentPuzzle, extraNotes, isHumanVictoryOverride: true);
            _battle.RefreshBattleRelicBar(cfg.Mode);
            _refreshAllHeaderAndLobby();
            XOPlayableAdsBridge.Instance?.ReportPlayableScore(XOProgressionSystem.TotalStars * 100 + _store.Coins);
        }

        public void ProcessPlayerDefeatConsequences()
        {
            XOMatchConfig cfg = _getConfig();
            if (cfg.IsTowerAny)
            {
                TowerFloorBlind blind = XORoguelikeRunManager.GetActiveBlind();
                bool runOver = XORoguelikeRunManager.LoseHeart();
                bool wardSaved = XORoguelikeRunManager.ConsumeHeartWardNotice();
                _battle.RefreshBattleRelicBar(cfg.Mode);
                string towerNote = cfg.Mode == GameMode.Tower2
                    ? $"Fallen on Tower 2.0 Floor {blind.floorNumber} vs {blind.bossName} (Boss left: {XORoguelikeRunManager.BossHp}/{XORoguelikeRunManager.BossMaxHp} HP).\nTotal Run Coins: +{XORoguelikeRunManager.RunTotalCoinsEarned} · Start a new run with Cross Sigil (+)!"
                    : (wardSaved
                        ? $"Crimson Ward shattered! No heart lost ({XORoguelikeRunManager.Lives}/{XORoguelikeRunManager.MaxLives} left).\nTap Rematch to fight {blind.bossName} again."
                        : runOver
                        ? $"Defeated on Floor {blind.floorNumber} by {blind.bossName} (Seed {XORoguelikeRunManager.FormattedSeed}).\nTotal Run Coins: +{XORoguelikeRunManager.RunTotalCoinsEarned} · Relics & floors reset on new run."
                        : $"Lost 1 heart ({XORoguelikeRunManager.Lives}/{XORoguelikeRunManager.MaxLives} left).\nTap Rematch to fight {blind.bossName} again.");
                _resultModals.ShowMatchResult(MatchState.OWon, cfg.Mode, _engine.BoardSize, _store.CurrentPuzzle, towerNote);
                return;
            }

            if (cfg.Mode == GameMode.PuzzleStage)
            {
                string puzzleTitle = _store.CurrentPuzzle != null ? _store.CurrentPuzzle.title : $"Puzzle #{XOProgressionSystem.CurrentPuzzleStage}";
                string puzzleNote = (_store.PuzzleMovesLeft <= 0)
                    ? $"You ran out of moves on {puzzleTitle}.\nTry a different opening sequence!"
                    : $"Opponent stopped your line on {puzzleTitle}.\nTap Retry puzzle to try again!";
                _resultModals.ShowMatchResult(MatchState.OWon, cfg.Mode, _engine.BoardSize, _store.CurrentPuzzle, puzzleNote);
                return;
            }

            _store.LostStreakToRestore = XOProgressionSystem.WinStreak;
            if (XOProgressionSystem.TotalStars > 0) XOProgressionSystem.TotalStars--;
            XOProgressionSystem.WinStreak = 0;

            _refreshAllHeaderAndLobby();
            string note = (_store.LostStreakToRestore > 0)
                ? $"Your {_store.LostStreakToRestore}-win streak ended.\nUse Rank Shield below to restore your streak & star!"
                : "Use Rank Shield below to protect your rank star!";

            _resultModals.ShowMatchResult(_engine.State, cfg.Mode, _engine.BoardSize, _store.CurrentPuzzle, note, isHumanVictoryOverride: false);
        }

        public void ScheduleDelayedModal(float delay, Action action)
        {
            StopPendingModalCoroutines();
            _modalDelayCoroutine = _host.StartCoroutine(ShowModalAfterDelayRoutine(delay, action));
        }

        private static IEnumerator ShowModalAfterDelayRoutine(float delay, Action action)
        {
            yield return new WaitForSeconds(delay);
            action?.Invoke();
        }
    }
}

