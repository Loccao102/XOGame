using NUnit.Framework;
using XOPlayable.Core;

namespace XOPlayable.Tests
{
    /// <summary>
    /// Verifies the authentic Caro/Gomoku First-Move = X rule:
    /// whoever moves first always plays X (including AI when AI moves first) and second mover plays O.
    /// </summary>
    public class FirstMoveRuleTests
    {
        private static XOCaroEngine NewClassic(int size = 10, int win = 5)
        {
            var e = new XOCaroEngine(size, win);
            e.Initialize(size, win, spawnSpecialTiles: false, variant: XOVariantRule.ClassicCaro);
            return e;
        }

        [Test]
        public void FirstMove_EngineAlwaysStartsWithX_AIFirstPlacesX_ThenHumanPlacesO()
        {
            var e = NewClassic();
            Assert.AreEqual(CellPiece.X, e.CurrentTurn, "New match must always start with X.");

            // AI moves first as X
            XOCellPos aiOpening = e.CalculateAIMove(CellPiece.X, AIDifficulty.Normal);
            Assert.IsTrue(aiOpening.IsValid, "AI opening move as X must be valid.");
            PlaceResult aiRes = e.TryPlace(aiOpening.x, aiOpening.y);
            Assert.IsTrue(aiRes.Placed);
            Assert.AreEqual(CellPiece.X, aiRes.PlacedPiece);
            Assert.AreEqual(CellPiece.X, e.Board[aiOpening.x, aiOpening.y]);
            Assert.AreEqual(CellPiece.O, e.CurrentTurn, "Turn must pass to human (O) after AI opening X.");

            // Human responds as O using hint for O
            XOCellPos humanHint = e.CalculateBestHint(CellPiece.O, out _);
            Assert.IsTrue(humanHint.IsValid, "Hint for human playing O must be valid.");
            PlaceResult humanRes = e.TryPlace(humanHint.x, humanHint.y);
            Assert.IsTrue(humanRes.Placed);
            Assert.AreEqual(CellPiece.O, humanRes.PlacedPiece);
            Assert.AreEqual(CellPiece.O, e.Board[humanHint.x, humanHint.y]);
            Assert.AreEqual(CellPiece.X, e.CurrentTurn, "Turn must return to AI (X) after human O.");
        }

        [Test]
        public void FirstMove_AIAsX_Wins_ReviveFromAILoss_RevertsXAndHandsTurnToHumanO()
        {
            var e = NewClassic();

            // Build 4-in-a-row for AI (X) on row 4, human (O) plays row 8
            for (int c = 0; c < 4; c++)
            {
                Assert.IsTrue(e.PlacePiece(4, c)); // AI X
                Assert.IsTrue(e.PlacePiece(8, c)); // Human O
            }

            // AI (X) connects 5 at (4, 4)
            Assert.IsTrue(e.PlacePiece(4, 4));
            Assert.AreEqual(MatchState.XWon, e.State);
            Assert.AreEqual(5, e.WinningCells.Count);

            // Second-chance revive with aiPiece = CellPiece.X
            bool revived = e.ReviveFromAILoss(out XOCellPos blockSq, CellPiece.X);
            Assert.IsTrue(revived, "ReviveFromAILoss must succeed when AI won as X.");
            Assert.AreEqual(MatchState.Playing, e.State);
            Assert.AreEqual(CellPiece.O, e.CurrentTurn, "After reviving AI (X) win, turn must belong to Human (O).");
            Assert.AreEqual(new XOCellPos(4, 4), blockSq, "Critical block square must match AI's winning X move.");
            Assert.AreEqual(CellPiece.Empty, e.Board[4, 4]);
            Assert.AreEqual(0, e.WinningCells.Count);

            // Human (O) can immediately block at blockSq
            Assert.IsTrue(e.PlacePiece(blockSq.x, blockSq.y));
            Assert.AreEqual(CellPiece.O, e.Board[4, 4]);
            Assert.AreEqual(MatchState.Playing, e.State);
        }

        [Test]
        public void FirstMove_AIAsO_Wins_ReviveFromAILoss_BackwardCompatibleDefault()
        {
            var e = NewClassic();

            // Human (X) on row 1, AI (O) on row 6
            for (int c = 0; c < 4; c++)
            {
                Assert.IsTrue(e.PlacePiece(1, c)); // Human X
                Assert.IsTrue(e.PlacePiece(6, c)); // AI O
            }
            Assert.IsTrue(e.PlacePiece(2, 0)); // Human X misses block
            Assert.IsTrue(e.PlacePiece(6, 4)); // AI O wins
            Assert.AreEqual(MatchState.OWon, e.State);

            // Default parameter aiPiece = CellPiece.O
            bool revived = e.ReviveFromAILoss(out XOCellPos blockSq);
            Assert.IsTrue(revived);
            Assert.AreEqual(MatchState.Playing, e.State);
            Assert.AreEqual(CellPiece.X, e.CurrentTurn);
            Assert.AreEqual(new XOCellPos(6, 4), blockSq);
            Assert.AreEqual(CellPiece.Empty, e.Board[6, 4]);
        }

        [Test]
        public void FirstMove_AIAsX_UndoBeforeHumanMoves_DoesNotEraseOpeningX()
        {
            var e = NewClassic();

            // AI places opening X at center (5, 5)
            Assert.IsTrue(e.PlacePiece(5, 5));
            Assert.AreEqual(CellPiece.O, e.CurrentTurn);
            Assert.AreEqual(1, e.MoveHistory.Count);

            // Human (O) has not made any move yet -> Undo must be rejected and opening X preserved
            Assert.IsFalse(e.HasUndoablePlayerMove(GameMode.VsAI, CellPiece.O));
            Assert.IsFalse(e.UndoMove(GameMode.VsAI, CellPiece.O));
            Assert.AreEqual(1, e.MoveHistory.Count);
            Assert.AreEqual(CellPiece.X, e.Board[5, 5], "AI opening X must remain intact.");
            Assert.AreEqual(CellPiece.O, e.CurrentTurn);
        }

        [Test]
        public void FirstMove_AIAsX_UndoAfterExchange_RevertsToHumanOTurnPreservingOpeningX()
        {
            var e = NewClassic();

            // Move 1: AI (X) at (5, 5)
            Assert.IsTrue(e.PlacePiece(5, 5));
            // Move 2: Human (O) at (5, 6)
            Assert.IsTrue(e.PlacePiece(5, 6));
            // Move 3: AI (X) at (4, 5)
            Assert.IsTrue(e.PlacePiece(4, 5));

            Assert.AreEqual(CellPiece.O, e.CurrentTurn);
            Assert.IsTrue(e.HasUndoablePlayerMove(GameMode.VsAI, CellPiece.O));

            // Undo reverts AI's 2nd X (4,5) and Human's O (5,6), keeping AI's opening X (5,5)
            Assert.IsTrue(e.UndoMove(GameMode.VsAI, CellPiece.O));
            Assert.AreEqual(1, e.MoveHistory.Count);
            Assert.AreEqual(CellPiece.X, e.Board[5, 5], "AI opening X must be preserved.");
            Assert.AreEqual(CellPiece.Empty, e.Board[5, 6], "Human O move must be undone.");
            Assert.AreEqual(CellPiece.Empty, e.Board[4, 5], "AI follow-up X move must be undone.");
            Assert.AreEqual(CellPiece.O, e.CurrentTurn, "Turn must return cleanly to Human (O).");
            Assert.IsFalse(e.HasUndoablePlayerMove(GameMode.VsAI, CellPiece.O));
        }

        [Test]
        public void FirstMove_HumanAsO_SkillsTargetAIX_AndHumanWinsAsO()
        {
            var e = NewClassic();

            // AI (X) places at (3,3), Human (O) places (7,0..3)
            Assert.IsTrue(e.PlacePiece(3, 3)); // AI X
            Assert.IsTrue(e.PlacePiece(7, 0)); // Human O
            Assert.IsTrue(e.PlacePiece(3, 4)); // AI X
            Assert.IsTrue(e.PlacePiece(7, 1)); // Human O
            Assert.IsTrue(e.PlacePiece(3, 5)); // AI X
            Assert.IsTrue(e.PlacePiece(7, 2)); // Human O
            Assert.IsTrue(e.PlacePiece(7, 4)); // AI X sits on row 7

            // Human (O) bombs AI's X at (3,3)
            Assert.IsTrue(e.BombDestroyPiece(3, 3, CellPiece.X));
            Assert.AreEqual(CellPiece.Empty, e.Board[3, 3]);

            // Human (O) swaps AI's X at (7,4) into Human's O
            Assert.IsTrue(e.SwapOpponentPiece(7, 4, CellPiece.X, CellPiece.O));
            Assert.AreEqual(CellPiece.O, e.Board[7, 4]);

            // Human (O) connects 5 at (7,3) -> OWon
            Assert.IsTrue(e.PlacePiece(7, 3));
            Assert.AreEqual(MatchState.OWon, e.State);
            Assert.AreEqual(5, e.WinningCells.Count);
        }

        [Test]
        public void FirstMove_GetPlayerMadeMovesCount_CountsHumanOMovesAccurately()
        {
            var e = NewClassic();

            Assert.IsTrue(e.PlacePiece(5, 5)); // AI X #1
            Assert.IsTrue(e.PlacePiece(5, 6)); // Human O #1
            Assert.IsTrue(e.PlacePiece(4, 5)); // AI X #2
            Assert.IsTrue(e.PlacePiece(4, 6)); // Human O #2
            Assert.IsTrue(e.PlacePiece(3, 5)); // AI X #3

            Assert.AreEqual(3, e.GetPlayerMadeMovesCount(CellPiece.X));
            Assert.AreEqual(2, e.GetPlayerMadeMovesCount(CellPiece.O));
            Assert.AreEqual(3, e.GetPlayerMadeMovesCount(), "Default parameter must remain CellPiece.X.");
        }

        [Test]
        public void SwitchingFromFourOrThreeInRowVariant_BackToClassic15x15_RestoresWinLengthFive()
        {
            Assert.AreEqual(4, XOCaroEngine.GetDefaultWinLength(XOVariantRule.GravityDrop, 8));
            Assert.AreEqual(4, XOCaroEngine.GetDefaultWinLength(XOVariantRule.GobbletStack, 4));
            Assert.AreEqual(3, XOCaroEngine.GetDefaultWinLength(XOVariantRule.Infinite3x3, 3));
            Assert.AreEqual(5, XOCaroEngine.GetDefaultWinLength(XOVariantRule.ClassicCaro, 15));
            Assert.AreEqual(5, XOCaroEngine.GetDefaultWinLength(XOVariantRule.ClassicCaro, 10));
            Assert.AreEqual(5, XOCaroEngine.GetDefaultWinLength(XOVariantRule.StrictCaro, 15));

            var e = new XOCaroEngine(8, 4);
            e.Initialize(8, XOCaroEngine.GetDefaultWinLength(XOVariantRule.GravityDrop, 8), false, XOVariantRule.GravityDrop);
            Assert.AreEqual(4, e.WinLength);

            e.Initialize(3, XOCaroEngine.GetDefaultWinLength(XOVariantRule.Infinite3x3, 3), false, XOVariantRule.Infinite3x3);
            Assert.AreEqual(3, e.WinLength);

            e.Initialize(15, XOCaroEngine.GetDefaultWinLength(XOVariantRule.ClassicCaro, 15), false, XOVariantRule.ClassicCaro);
            Assert.AreEqual(15, e.BoardSize);
            Assert.AreEqual(5, e.WinLength, "Returning to Classic 15x15 must strictly require 5 in a row.");

            for (int c = 0; c < 4; c++)
            {
                Assert.IsTrue(e.PlacePiece(7, c)); // X
                Assert.AreEqual(MatchState.Playing, e.State, "4 in a row in Classic 15x15 must NOT end the match.");
                Assert.IsTrue(e.PlacePiece(10, c)); // O
            }

            Assert.IsTrue(e.PlacePiece(7, 4)); // 5th X
            Assert.AreEqual(MatchState.XWon, e.State, "5th piece in a row in Classic 15x15 must win.");
        }

        [Test]
        public void AutoPlay_FindFirstOpenCellTopLeft_ScansRowMajorSkippingBlockedCells()
        {
            var e = NewClassic(); // 10x10 Classic Caro
            Assert.IsTrue(e.PlacePiece(0, 0));
            Assert.IsTrue(e.PlacePiece(0, 1));
            e.SpecialTiles[0, 2] = SpecialTileType.RockObstacle;
            Assert.IsTrue(e.FreezeEmptyCell(0, 3, 12));

            XOCellPos first = e.FindFirstOpenCellTopLeft();
            Assert.AreEqual(new XOCellPos(0, 4), first, "Must skip occupied (0,0),(0,1), rock (0,2), and frozen (0,3).");

            for (int c = 4; c < 10; c++)
            {
                if (e.State == MatchState.Playing && e.CanPlace(0, c))
                    Assert.IsTrue(e.PlacePiece(0, c));
            }

            if (e.State == MatchState.Playing)
            {
                XOCellPos nextRow = e.FindFirstOpenCellTopLeft();
                Assert.AreEqual(new XOCellPos(1, 0), nextRow, "After row 0 is full, top-left scan must wrap to (1,0).");
            }
        }

        [Test]
        public void AI_DifficultyLadder_HardOutperformsNormalAndNormalOutperformsEasy()
        {
            static int SimulateSeries(AIDifficulty aDiff, AIDifficulty bDiff, int games)
            {
                int aScore = 0; // +2 per win, +1 per draw
                for (int g = 0; g < games; g++)
                {
                    var eng = new XOCaroEngine(10, 5);
                    eng.Initialize(10, 5, false, XOVariantRule.ClassicCaro, specialTilesSeed: 1000 + g * 17);
                    bool aIsX = (g % 2 == 0);
                    int safety = 0;
                    while (eng.State == MatchState.Playing && safety++ < 100)
                    {
                        bool aTurn = (eng.CurrentTurn == CellPiece.X) == aIsX;
                        XOCellPos m = eng.CalculateAIMove(eng.CurrentTurn, aTurn ? aDiff : bDiff);
                        Assert.IsTrue(eng.PlacePiece(m.x, m.y), $"Illegal AI move {m}");
                    }

                    if (eng.State == MatchState.Draw)
                    {
                        aScore += 1;
                    }
                    else if ((eng.State == MatchState.XWon && aIsX) || (eng.State == MatchState.OWon && !aIsX))
                    {
                        aScore += 2;
                    }
                }
                return aScore;
            }

            // 1. Normal vs Easy (20 games -> max 40 pts; >20 means Normal strictly beats Easy)
            int normalVsEasy = SimulateSeries(AIDifficulty.Normal, AIDifficulty.Easy, 20);
            Assert.IsTrue(normalVsEasy > 22, $"Normal must clearly outperform Easy (score={normalVsEasy}/40).");

            // 2. Hard vs Easy (20 games -> Hard must dominate Easy with near-perfect score)
            int hardVsEasy = SimulateSeries(AIDifficulty.Hard, AIDifficulty.Easy, 20);
            Assert.IsTrue(hardVsEasy >= 36, $"Hard must dominate Easy (score={hardVsEasy}/40).");

            // 3. Hard vs Normal (20 games -> Hard must strictly outperform Normal)
            int hardVsNormal = SimulateSeries(AIDifficulty.Hard, AIDifficulty.Normal, 20);
            Assert.IsTrue(hardVsNormal > 22, $"Hard must clearly outperform Normal (score={hardVsNormal}/40).");

            // 4. Hard blocks an open-3 threat cleanly
            var eThreat = NewClassic();
            Assert.IsTrue(eThreat.PlacePiece(5, 4)); // X
            Assert.IsTrue(eThreat.PlacePiece(4, 4)); // O
            Assert.IsTrue(eThreat.PlacePiece(5, 5)); // X
            Assert.IsTrue(eThreat.PlacePiece(4, 3)); // O
            Assert.IsTrue(eThreat.PlacePiece(5, 6)); // X creates open-3 at (5,4..6)
            XOCellPos hardBlock = eThreat.CalculateAIMove(CellPiece.O, AIDifficulty.Hard);
            Assert.IsTrue(hardBlock == new XOCellPos(5, 3) || hardBlock == new XOCellPos(5, 7),
                $"Hard AI must block open-3 threat at (5,3) or (5,7), got {hardBlock}.");
        }
    }
}
