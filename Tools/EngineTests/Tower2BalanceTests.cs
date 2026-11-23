using System;
using System.Collections.Generic;
using NUnit.Framework;
using XOPlayable.Core;

namespace XOPlayable.Tests
{
    public class Tower2BalanceTests
    {
        private static (XOCaroEngine engine, XORoguelikeRunState run) CreateT2(
            int floor,
            int seed,
            XOVariantRule variant = XOVariantRule.ClassicCaro,
            bool spawnSpecialTiles = false,
            params CaroRelicType[] relics)
        {
            var run = new XORoguelikeRunState(new XOMemoryStorage(), $"T2Bal_{floor}_{seed}_", isTower2: true);
            run.StartNewRun(seed);
            run.EquippedRelics.Clear();
            foreach (CaroRelicType r in relics)
                run.EquipRelic(r);
            run.CurrentFloor = floor;
            run.ResetMatchState();

            var engine = new XOCaroEngine(15, 5);
            engine.Initialize(15, 5, spawnSpecialTiles: spawnSpecialTiles, variant: variant, specialTilesSeed: seed, floorNumber: floor, isTowerClimb: true, runContext: run);
            engine.IsTower2Combat = true;
            engine.RequiredWinLines = 1;
            return (engine, run);
        }

        private static void PlaceForced(XOCaroEngine e, CellPiece piece, int r, int c)
        {
            e.ForceCurrentTurn(piece);
            Assert.IsTrue(e.PlacePiece(r, c), $"Failed to place {piece} at ({r},{c})");
        }

        private static XOBotProfile FloorBossProfile(int floor)
            => XOBossKit.MakeProfile(XORoguelikeCatalog.GetFloorBlind(floor));

        // ==================== 1. DEDICATED TOWER 2.0 AI TESTS ====================

        [Test]
        public void Tower2AI_BlocksCrossSigilThreat_OnHighFloor()
        {
            var (e, _) = CreateT2(8, 101, XOVariantRule.ClassicCaro, false, CaroRelicType.CrossSigil);
            // 4 of 5 '+' cross cells around (7,7); missing center (7,7)
            PlaceForced(e, CellPiece.X, 6, 7);
            PlaceForced(e, CellPiece.X, 8, 7);
            PlaceForced(e, CellPiece.X, 7, 6);
            PlaceForced(e, CellPiece.X, 7, 8);
            PlaceForced(e, CellPiece.O, 2, 2);

            e.ForceCurrentTurn(CellPiece.O);
            XOCellPos move = e.CalculateAIMove(CellPiece.O, AIDifficulty.Boss, FloorBossProfile(8));
            Assert.AreEqual(new XOCellPos(7, 7), move, $"Expected Boss O to block CrossSigil at (7,7), got ({move.x},{move.y})");
        }

        [Test]
        public void Tower2AI_BlocksXBladeThreat_OnHighFloor()
        {
            var (e, _) = CreateT2(9, 102, XOVariantRule.ClassicCaro, false, CaroRelicType.XBladeCrest);
            // 4 of 5 diagonal 'x' cells around (7,7); missing (8,8)
            PlaceForced(e, CellPiece.X, 7, 7);
            PlaceForced(e, CellPiece.X, 6, 6);
            PlaceForced(e, CellPiece.X, 6, 8);
            PlaceForced(e, CellPiece.X, 8, 6);
            PlaceForced(e, CellPiece.O, 1, 1);

            e.ForceCurrentTurn(CellPiece.O);
            XOCellPos move = e.CalculateAIMove(CellPiece.O, AIDifficulty.Boss, FloorBossProfile(9));
            Assert.AreEqual(new XOCellPos(8, 8), move, $"Expected Boss O to block XBladeCrest at (8,8), got ({move.x},{move.y})");
        }

        [Test]
        public void Tower2AI_BlocksBastionSquareThreat_OnHighFloor()
        {
            var (e, _) = CreateT2(10, 103, XOVariantRule.ClassicCaro, false, CaroRelicType.BastionSquare);
            // 3 of 4 2x2 square cells at (5,5)-(6,6); missing (6,6)
            PlaceForced(e, CellPiece.X, 5, 5);
            PlaceForced(e, CellPiece.X, 5, 6);
            PlaceForced(e, CellPiece.X, 6, 5);
            PlaceForced(e, CellPiece.O, 12, 12);

            e.ForceCurrentTurn(CellPiece.O);
            XOCellPos move = e.CalculateAIMove(CellPiece.O, AIDifficulty.Boss, FloorBossProfile(10));
            Assert.AreEqual(new XOCellPos(6, 6), move, $"Expected Boss O to block BastionSquare at (6,6), got ({move.x},{move.y})");
        }

        [Test]
        public void Tower2AI_BlocksEncircleRingThreat_OnHighFloor()
        {
            var (e, _) = CreateT2(8, 104, XOVariantRule.ClassicCaro, false, CaroRelicType.EncircleRing);
            // Non-Core Boss O at (7,7) surrounded on 3 orthogonal sides by X; missing (7,8)
            PlaceForced(e, CellPiece.O, 7, 7);
            PlaceForced(e, CellPiece.X, 6, 7);
            PlaceForced(e, CellPiece.X, 8, 7);
            PlaceForced(e, CellPiece.X, 7, 6);

            e.ForceCurrentTurn(CellPiece.O);
            XOCellPos move = e.CalculateAIMove(CellPiece.O, AIDifficulty.Boss, FloorBossProfile(8));
            Assert.AreEqual(new XOCellPos(7, 8), move, $"Expected Boss O to block EncircleRing at (7,8), got ({move.x},{move.y})");
        }

        [Test]
        public void Tower2AI_ScalesShapeReactionAccuracy_AcrossFloors()
        {
            int lowBlocks = 0;
            int highBlocks = 0;
            const int trials = 40;

            for (int s = 1; s <= trials; s++)
            {
                // Use an outer-arm XBladeCrest threat (4/5 diagonal X missing corner (8,8)) alongside a competing Boss O open-2
                // so baseline Caro heuristic prefers building on row 2 while Tower 2.0 AI selectively blocks the Shape threat by floor!
                var (eLow, _) = CreateT2(1, 500 + s, XOVariantRule.ClassicCaro, false, CaroRelicType.XBladeCrest);
                eLow.SetRandomSeed(500 + s);
                PlaceForced(eLow, CellPiece.X, 7, 7);
                PlaceForced(eLow, CellPiece.X, 6, 6);
                PlaceForced(eLow, CellPiece.X, 6, 8);
                PlaceForced(eLow, CellPiece.X, 8, 6);
                PlaceForced(eLow, CellPiece.O, 2, 5);
                PlaceForced(eLow, CellPiece.O, 2, 6);
                PlaceForced(eLow, CellPiece.O, 2, 7);
                eLow.ForceCurrentTurn(CellPiece.O);
                if (eLow.CalculateAIMove(CellPiece.O, AIDifficulty.Easy, FloorBossProfile(1)) == new XOCellPos(8, 8))
                    lowBlocks++;

                var (eHigh, _) = CreateT2(8, 500 + s, XOVariantRule.ClassicCaro, false, CaroRelicType.XBladeCrest);
                eHigh.SetRandomSeed(500 + s);
                PlaceForced(eHigh, CellPiece.X, 7, 7);
                PlaceForced(eHigh, CellPiece.X, 6, 6);
                PlaceForced(eHigh, CellPiece.X, 6, 8);
                PlaceForced(eHigh, CellPiece.X, 8, 6);
                PlaceForced(eHigh, CellPiece.O, 2, 5);
                PlaceForced(eHigh, CellPiece.O, 2, 6);
                PlaceForced(eHigh, CellPiece.O, 2, 7);
                eHigh.ForceCurrentTurn(CellPiece.O);
                if (eHigh.CalculateAIMove(CellPiece.O, AIDifficulty.Boss, FloorBossProfile(8)) == new XOCellPos(8, 8))
                    highBlocks++;
            }

            Assert.IsTrue(lowBlocks >= 8 && lowBlocks <= 30, $"Expected F1 partial shape blocking (~35-50%), got {lowBlocks}/{trials}");
            Assert.AreEqual(trials, highBlocks, $"Expected F8 100% shape blocking, got {highBlocks}/{trials}");
        }

        [Test]
        public void Tower2AI_DefendsBossCore_WhenSurroundedOnTwoSides()
        {
            var (e, _) = CreateT2(7, 201, XOVariantRule.ClassicCaro, false, CaroRelicType.CrossSigil);
            Assert.IsTrue(e.SpawnBossCore(7, 7));

            // X surrounds North (6,7) and South (8,7) of Boss Core (7,7); East (7,8) and West (7,6) are open
            PlaceForced(e, CellPiece.X, 6, 7);
            PlaceForced(e, CellPiece.X, 8, 7);
            PlaceForced(e, CellPiece.O, 2, 2);

            e.ForceCurrentTurn(CellPiece.O);
            XOCellPos move = e.CalculateAIMove(CellPiece.O, AIDifficulty.Boss, FloorBossProfile(7));
            bool defendedCore = move == new XOCellPos(7, 6) || move == new XOCellPos(7, 8);
            Assert.IsTrue(defendedCore, $"Expected Boss O to defend Boss Core at (7,6) or (7,8), got ({move.x},{move.y})");
        }

        [Test]
        public void Tower2AI_PrioritizesImmediateLethalFive_OverShapeAndCoreDefense()
        {
            var (e, run) = CreateT2(10, 202, XOVariantRule.ClassicCaro, false, CaroRelicType.CrossSigil);
            Assert.IsTrue(e.SpawnBossCore(7, 7));
            run.BossHp = run.BossMaxHp * 25 / 100; // Low Boss HP

            // X threatens Boss Core shatter AND CrossSigil simultaneously
            PlaceForced(e, CellPiece.X, 6, 7);
            PlaceForced(e, CellPiece.X, 8, 7);
            PlaceForced(e, CellPiece.X, 3, 2);
            PlaceForced(e, CellPiece.X, 3, 4);
            PlaceForced(e, CellPiece.X, 2, 3);
            PlaceForced(e, CellPiece.X, 4, 3);

            // Boss O has immediate 5-in-a-row on row 12: (12,3)..(12,6)
            PlaceForced(e, CellPiece.O, 12, 3);
            PlaceForced(e, CellPiece.O, 12, 4);
            PlaceForced(e, CellPiece.O, 12, 5);
            PlaceForced(e, CellPiece.O, 12, 6);

            e.ForceCurrentTurn(CellPiece.O);
            XOCellPos move = e.CalculateAIMove(CellPiece.O, AIDifficulty.Boss, FloorBossProfile(10));
            bool tookFive = move.x == 12 && (move.y == 2 || move.y == 7);
            Assert.IsTrue(tookFive, $"Expected Boss O to take immediate 5-in-a-row on row 12, got ({move.x},{move.y})");
        }

        [Test]
        public void Tower2AI_AggressiveMode_PushesOpenFour_WhenPlayerInLethalRange()
        {
            var (e, run) = CreateT2(8, 203, XOVariantRule.ClassicCaro, false, CaroRelicType.BastionSquare);
            // Put Player X within lethal Boss strike damage (F8 strike = 42)
            run.PlayerHp = 30;
            run.PlayerShield = 0;

            // X threatens a passive BastionSquare (2x2) at (2,2)-(3,3) missing (3,3)
            PlaceForced(e, CellPiece.X, 2, 2);
            PlaceForced(e, CellPiece.X, 2, 3);
            PlaceForced(e, CellPiece.X, 3, 2);

            // Boss O has an open-3 on row 10: (10,5), (10,6), (10,7) -> placing (10,4) or (10,8) creates an unstoppable open-4!
            PlaceForced(e, CellPiece.O, 10, 5);
            PlaceForced(e, CellPiece.O, 10, 6);
            PlaceForced(e, CellPiece.O, 10, 7);

            e.ForceCurrentTurn(CellPiece.O);
            XOCellPos move = e.CalculateAIMove(CellPiece.O, AIDifficulty.Boss, FloorBossProfile(8));
            bool pushedOpenFour = move.x == 10 && (move.y == 4 || move.y == 8);
            Assert.IsTrue(pushedOpenFour, $"Expected aggressive Boss O to build open-4 on row 10, got ({move.x},{move.y})");
        }

        // ==================== 2. AXIS 1: CROSS SIGIL EXTRA-TURN CAP ====================

        [Test]
        public void CrossSigil_EnforcesExtraTurnCap_StillDealsFullDamageAndClears()
        {
            var (e, run) = CreateT2(10, 301, XOVariantRule.ClassicCaro, false, CaroRelicType.CrossSigil);
            Assert.AreEqual(2, run.EffectiveExtraTurnCap(true));

            int[] centers = { 3, 7, 11 };
            for (int i = 0; i < 3; i++)
            {
                int cr = centers[i];
                int cc = 7;
                PlaceForced(e, CellPiece.X, cr - 1, cc);
                PlaceForced(e, CellPiece.X, cr + 1, cc);
                PlaceForced(e, CellPiece.X, cr, cc - 1);
                PlaceForced(e, CellPiece.X, cr, cc + 1);

                e.ForceCurrentTurn(CellPiece.X);
                int hpBefore = run.BossHp;
                PlaceResult pr = e.TryPlace(cr, cc);
                Tower2CombatOutcome cbt = XOTower2Combat.ResolvePlayerMove(e, run, pr, 0, 0);

                Assert.AreEqual(CaroRelicType.CrossSigil, cbt.TriggeredRelic);
                Assert.AreEqual(90, cbt.FinalDamage, $"Cross #{i + 1} should still deal full 90 DMG");
                Assert.AreEqual(hpBefore - 90, run.BossHp);
                Assert.AreEqual(CellPiece.Empty, e.Board[cr, cc], $"Cross #{i + 1} stones must clear");

                if (i < 2)
                {
                    Assert.IsTrue(cbt.GrantedExtraTurn, $"Cross #{i + 1} should grant +1 Extra Turn");
                    Assert.AreEqual(CellPiece.X, e.CurrentTurn);
                    Assert.IsTrue(cbt.FormulaText.Contains("+1 TURN"), cbt.FormulaText);
                }
                else
                {
                    Assert.IsFalse(cbt.GrantedExtraTurn, "3rd Cross must hit TURN CAP");
                    Assert.AreEqual(CellPiece.O, e.CurrentTurn, "Turn passes to Boss O once capped");
                    Assert.IsTrue(cbt.FormulaText.Contains("TURN CAP"), $"Expected TURN CAP in '{cbt.FormulaText}'");
                }
            }

            Assert.AreEqual(2, run.RelicExtraTurnsThisMatch);
        }

        // ==================== 3. AXIS 2: ADDITIVE +MULT & 3.5x CAP ====================

        [Test]
        public void AdditiveBonusMult_StacksAdditively_AndClampsAt3_5x()
        {
            // Build: Slot #0 CrossSigil (Atk), Slot #1 WarDrum (Atk), Slot #2 GlassCannon (Atk), Slot #3 BloodPact (Econ)
            // Attack relics count = 3 -> WarDrum (+0.60) + GlassCannon (+0.60) + BloodPact (+0.50) = +1.70 -> mult = 2.70x
            // (Old exponential stacking would have yielded 1.6 * 1.6 * 1.5 = 3.84x!)
            var (e, run) = CreateT2(
                10, 401, XOVariantRule.ClassicCaro, false,
                CaroRelicType.CrossSigil, CaroRelicType.WarDrum, CaroRelicType.GlassCannon, CaroRelicType.BloodPact);

            PlaceForced(e, CellPiece.X, 6, 7);
            PlaceForced(e, CellPiece.X, 8, 7);
            PlaceForced(e, CellPiece.X, 7, 6);
            PlaceForced(e, CellPiece.X, 7, 8);

            e.ForceCurrentTurn(CellPiece.X);
            PlaceResult pr = e.TryPlace(7, 7);
            Tower2CombatOutcome cbt = XOTower2Combat.ResolvePlayerMove(e, run, pr, 0, 0);

            Assert.AreEqual(90, cbt.BaseDamage);
            Assert.IsTrue(Math.Abs(cbt.Multiplier - 2.70f) < 0.001f, $"Expected additive 2.70x, got {cbt.Multiplier:0.###}x");
            Assert.AreEqual((int)Math.Round(90 * 2.70f), cbt.FinalDamage);

            // Now test ceiling clamp at 3.5x with synthetic RelicQuery granting ALL multiplier relics simultaneously!
            // DiagonalPrism (+0.40) + WarDrum (all atk relics >= 10 -> +2.0+) + GlassCannon (+0.60) + BloodPact (+0.50) + OverclockCoil (+0.35) >> +2.50 -> clamped to 3.50x!
            var (eCap, runCap) = CreateT2(10, 402, XOVariantRule.ClassicCaro, false, CaroRelicType.DiagonalPrism);
            eCap.RelicQuery = t => t == CaroRelicType.DiagonalPrism
                || t == CaroRelicType.WarDrum
                || t == CaroRelicType.GlassCannon
                || t == CaroRelicType.BloodPact
                || t == CaroRelicType.OverclockCoil
                || t == CaroRelicType.CrossSigil
                || t == CaroRelicType.XBladeCrest
                || t == CaroRelicType.TwinThreat
                || t == CaroRelicType.Counterstrike
                || t == CaroRelicType.OpeningGambit
                || t == CaroRelicType.EmberBrand
                || t == CaroRelicType.Hourglass;

            // Diagonal 5-in-a-row for X at (2,2),(3,3),(5,5),(6,6), completing the center gap at (4,4)
            // so DiagonalPrism does not trigger prematurely on move 4!
            PlaceForced(eCap, CellPiece.X, 2, 2);
            PlaceForced(eCap, CellPiece.X, 3, 3);
            PlaceForced(eCap, CellPiece.X, 5, 5);
            PlaceForced(eCap, CellPiece.X, 6, 6);
            eCap.ForceCurrentTurn(CellPiece.X);
            PlaceResult diagPr = eCap.TryPlace(4, 4);
            Tower2CombatOutcome capCbt = XOTower2Combat.ResolvePlayerMove(eCap, runCap, diagPr, 0, 0);

            Assert.IsTrue(capCbt.IsFinisher, "Expected diagonal 5-in-a-row Finisher");
            Assert.IsTrue(Math.Abs(capCbt.Multiplier - 3.5f) < 0.001f, $"Expected clamped 3.50x ceiling, got {capCbt.Multiplier:0.###}x");
            Assert.AreEqual((int)Math.Round(160 * 3.5f), capCbt.FinalDamage);
        }

        // ==================== 4. AXIS 4: SHAPE COMPLETION HINTS ====================

        [Test]
        public void GetShapeCompletionHints_DetectsAllFourShapes_AndRespectsLegality()
        {
            // Use Floor 3 (not Floor 5 TheArm, which disables 1 random relic!)
            var (e, _) = CreateT2(
                3, 501, XOVariantRule.ClassicCaro, false,
                CaroRelicType.CrossSigil, CaroRelicType.XBladeCrest, CaroRelicType.BastionSquare, CaroRelicType.EncircleRing);

            // 1) '+' missing (2,2)
            PlaceForced(e, CellPiece.X, 1, 2);
            PlaceForced(e, CellPiece.X, 3, 2);
            PlaceForced(e, CellPiece.X, 2, 1);
            PlaceForced(e, CellPiece.X, 2, 3);

            // 2) 'x' missing (2,10)
            PlaceForced(e, CellPiece.X, 1, 9);
            PlaceForced(e, CellPiece.X, 1, 11);
            PlaceForced(e, CellPiece.X, 3, 9);
            PlaceForced(e, CellPiece.X, 3, 11);

            // 3) '2x2' missing (11,3)
            PlaceForced(e, CellPiece.X, 10, 2);
            PlaceForced(e, CellPiece.X, 10, 3);
            PlaceForced(e, CellPiece.X, 11, 2);

            // 4) Go Encircle around non-Core O at (11,11) missing (11,12)
            PlaceForced(e, CellPiece.O, 11, 11);
            PlaceForced(e, CellPiece.X, 10, 11);
            PlaceForced(e, CellPiece.X, 12, 11);
            PlaceForced(e, CellPiece.X, 11, 10);

            // 5) Boss Core at (7,7) surrounded on 3 sides must NOT trigger EncircleRing hint (Core is immune!)
            Assert.IsTrue(e.SpawnBossCore(7, 7));
            PlaceForced(e, CellPiece.X, 6, 7);
            PlaceForced(e, CellPiece.X, 8, 7);

            // Freeze (2,10) for X to confirm legality filtering excludes frozen cells
            List<XOCellPos> allHints = XOTower2Combat.GetShapeCompletionHints(e, t => e.HasRelicInternal(t));
            Assert.IsTrue(allHints.Contains(new XOCellPos(2, 2)), "Missing CrossSigil hint (2,2)");
            Assert.IsTrue(allHints.Contains(new XOCellPos(2, 10)), "Missing XBladeCrest hint (2,10)");
            Assert.IsTrue(allHints.Contains(new XOCellPos(11, 3)), "Missing BastionSquare hint (11,3)");
            Assert.IsTrue(allHints.Contains(new XOCellPos(11, 12)), "Missing EncircleRing hint (11,12)");

            // Frozen cell must be excluded
            Assert.IsTrue(e.FreezeCellFor(2, 10, 2, CellPiece.X));
            List<XOCellPos> filtered = XOTower2Combat.GetShapeCompletionHints(e, t => e.HasRelicInternal(t));
            Assert.IsFalse(filtered.Contains(new XOCellPos(2, 10)), "Frozen cell must not be hinted");

            // Unequipped shapes must return empty
            List<XOCellPos> none = XOTower2Combat.GetShapeCompletionHints(e, _ => false);
            Assert.AreEqual(0, none.Count);
        }

        // ==================== 5. AXIS 3: 10-FLOOR AI-VS-AI BALANCE SIMULATION ====================

        private static CaroRelicType[] GetSimulatedLoadoutForFloor(int floor)
        {
            if (floor <= 2)
                return new[] { CaroRelicType.CrossSigil };
            if (floor <= 4)
                return new[] { CaroRelicType.CrossSigil, CaroRelicType.BastionSquare };
            if (floor <= 6)
                return new[] { CaroRelicType.CrossSigil, CaroRelicType.XBladeCrest, CaroRelicType.WarDrum };
            if (floor <= 8)
                return new[] { CaroRelicType.CrossSigil, CaroRelicType.XBladeCrest, CaroRelicType.BastionSquare, CaroRelicType.WarDrum };
            return new[] { CaroRelicType.CrossSigil, CaroRelicType.XBladeCrest, CaroRelicType.WarDrum, CaroRelicType.OverclockCoil };
        }

        private static XOCellPos ChooseSimulatedPlayerMove(XOCaroEngine engine, XORoguelikeRunState run)
        {
            List<XOCellPos> cands = engine.GetCandidateCells(2);
            if (cands.Count == 0)
            {
                int mid = engine.BoardSize / 2;
                if (XOTower2Combat.IsLegalNextMoveFor(engine, mid, mid, CellPiece.X))
                    return new XOCellPos(mid, mid);
                for (int r = 0; r < engine.BoardSize; r++)
                    for (int c = 0; c < engine.BoardSize; c++)
                        if (XOTower2Combat.IsLegalNextMoveFor(engine, r, c, CellPiece.X))
                            return new XOCellPos(r, c);
                return XOCellPos.Invalid;
            }

            // 1. Immediate Finisher (5-in-a-row)
            for (int i = 0; i < cands.Count; i++)
                if (XOTower2Combat.IsLegalNextMoveFor(engine, cands[i].x, cands[i].y, CellPiece.X)
                    && engine.WouldWinImmediatelyInternal(cands[i].x, cands[i].y, CellPiece.X))
                    return cands[i];

            // 2. Block Boss immediate 5-in-a-row
            for (int i = 0; i < cands.Count; i++)
                if (XOTower2Combat.IsLegalNextMoveFor(engine, cands[i].x, cands[i].y, CellPiece.X)
                    && engine.WouldWinImmediatelyInternal(cands[i].x, cands[i].y, CellPiece.O))
                    return cands[i];

            // 3. Complete any equipped Shape Relic (1-move capture!)
            List<XOCellPos> shapeHints = XOTower2Combat.GetShapeCompletionHints(engine, t => engine.HasRelicInternal(t));
            if (shapeHints.Count > 0)
            {
                XOCellPos bestShape = shapeHints[0];
                int bestWeight = 0;
                for (int i = 0; i < shapeHints.Count; i++)
                {
                    XOCellPos p = shapeHints[i];
                    int w = 0;
                    if (engine.HasRelicInternal(CaroRelicType.CrossSigil) && XOTower2Combat.WouldCompleteShapeAt(engine, p.x, p.y, CaroRelicType.CrossSigil)) w += 120;
                    if (engine.HasRelicInternal(CaroRelicType.XBladeCrest) && XOTower2Combat.WouldCompleteShapeAt(engine, p.x, p.y, CaroRelicType.XBladeCrest)) w += 110;
                    if (engine.HasRelicInternal(CaroRelicType.EncircleRing) && XOTower2Combat.WouldCompleteShapeAt(engine, p.x, p.y, CaroRelicType.EncircleRing)) w += 95;
                    if (engine.HasRelicInternal(CaroRelicType.BastionSquare) && XOTower2Combat.WouldCompleteShapeAt(engine, p.x, p.y, CaroRelicType.BastionSquare)) w += 50;
                    if (w > bestWeight) { bestWeight = w; bestShape = p; }
                }
                return bestShape;
            }

            // 4. Shatter Boss Core if 2 X neighbors already surround it
            if (engine.BossCoreCell.IsValid && engine.IsBossCoreCell(engine.BossCoreCell.x, engine.BossCoreCell.y))
            {
                int cr = engine.BossCoreCell.x, cc = engine.BossCoreCell.y;
                int[] drs = { -1, 1, 0, 0 };
                int[] dcs = { 0, 0, -1, 1 };
                int xCount = 0;
                XOCellPos openSpot = XOCellPos.Invalid;
                for (int i = 0; i < 4; i++)
                {
                    int nr = cr + drs[i], nc = cc + dcs[i];
                    if (!engine.IsValidCell(nr, nc)) continue;
                    if (engine.Board[nr, nc] == CellPiece.X) xCount++;
                    else if (engine.Board[nr, nc] == CellPiece.Empty && XOTower2Combat.IsLegalNextMoveFor(engine, nr, nc, CellPiece.X))
                        openSpot = new XOCellPos(nr, nc);
                }
                if (xCount >= 2 && openSpot.IsValid) return openSpot;
            }

            // 5. Competent Caro tactical move (Hard/Boss-1500 baseline for Player X)
            var playerProfile = new XOBotProfile { eloRating = 1550, baseDifficulty = AIDifficulty.Boss };
            return engine.CalculateAIMove(CellPiece.X, AIDifficulty.Boss, playerProfile);
        }

        [Test]
        public void Tower2_TenFloorSimulation_MaintainsBalancedPacing()
        {
            const int seedsPerFloor = 4;
            Console.WriteLine("[TOWER 2.0 10-FLOOR BALANCE SIM]");
            int totalWins = 0;
            int totalGames = 0;

            for (int floor = 1; floor <= XORoguelikeCatalog.FloorCount; floor++)
            {
                TowerFloorBlind blind = XORoguelikeCatalog.GetFloorBlind(floor);
                XOBotProfile bossProfile = XOBossKit.MakeProfile(blind);
                CaroRelicType[] loadout = GetSimulatedLoadoutForFloor(floor);

                int wins = 0;
                int losses = 0;
                int totalWinMoves = 0;
                int totalBossStrikes = 0;
                int totalShapes = 0;
                int totalFinishers = 0;
                int totalPlayerDmgTaken = 0;
                int lastMoveLimit = 45;

                for (int s = 0; s < seedsPerFloor; s++)
                {
                    int seed = 7000 + floor * 100 + s * 17;
                    var (e, run) = CreateT2(floor, seed, blind.variantRule, spawnSpecialTiles: true, loadout);
                    e.SetRandomSeed(seed);
                    if (blind.blindType == BossBlindType.TheVoid)
                        e.ApplyCenterVoid(1);
                    if (floor == 4 || floor == 7 || floor == 9 || floor == 10)
                        e.SpawnBossCore();

                    int moveLimit = run.GetMoveLimit(blind);
                    lastMoveLimit = moveLimit;
                    int plies = 0;
                    const int maxPlies = 180;

                    while (e.State == MatchState.Playing && plies < maxPlies && run.PlayerMovesThisMatch < moveLimit)
                    {
                        plies++;
                        if (e.CurrentTurn == CellPiece.X)
                        {
                            XOCellPos xm = ChooseSimulatedPlayerMove(e, run);
                            if (!xm.IsValid) break;

                            long atk = e.EvaluatePoint(xm.x, xm.y, CellPiece.X);
                            long def = e.EvaluatePoint(xm.x, xm.y, CellPiece.O);
                            PlaceResult pr = e.TryPlace(xm.x, xm.y);
                            Assert.IsTrue(pr.Placed, $"F{floor} seed {seed}: X illegal move ({xm.x},{xm.y})");
                            run.PlayerMovesThisMatch++;

                            Tower2CombatOutcome cbt = XOTower2Combat.ResolvePlayerMove(e, run, pr, atk, def);
                            if (cbt.IsShapeCapture) totalShapes++;
                            if (cbt.IsFinisher) totalFinishers++;
                        }
                        else
                        {
                            if (e.ConsumeBossStunTurn())
                            {
                                e.ForceCurrentTurn(CellPiece.X);
                                continue;
                            }

                            XOCellPos om = e.CalculateAIMove(CellPiece.O, blind.difficulty, bossProfile);
                            if (!om.IsValid) break;

                            PlaceResult pr = e.TryPlace(om.x, om.y);
                            Assert.IsTrue(pr.Placed, $"F{floor} seed {seed}: Boss O illegal move ({om.x},{om.y})");

                            Tower2CombatOutcome cbt = XOTower2Combat.ResolveBossMove(e, run, pr, floor);
                            if (cbt.IsFinisher)
                            {
                                totalBossStrikes++;
                                totalPlayerDmgTaken += cbt.DamageToPlayer;
                            }
                        }
                    }

                    totalGames++;
                    if (e.State == MatchState.XWon)
                    {
                        wins++;
                        totalWins++;
                        totalWinMoves += run.PlayerMovesThisMatch;
                    }
                    else
                    {
                        losses++;
                    }
                }

                double avgMoves = wins > 0 ? (double)totalWinMoves / wins : lastMoveLimit;
                double avgStrikes = (double)totalBossStrikes / seedsPerFloor;
                Console.WriteLine(
                    $"  F{floor:00} (HP={XOTower2Combat.GetBossMaxHp(floor),3}, Dmg={XOTower2Combat.GetBossStrikeDamage(floor, false),2}, Elo={blind.bossElo,4}): " +
                    $"W/L={wins}/{losses}, AvgWinMoves={avgMoves:0.0}, BossStrikes={avgStrikes:0.00}, Shapes={totalShapes}, Finishers={totalFinishers}");

                // Sanity assertions: floor 1-2 must be cleanly winnable and never take excessive moves
                if (floor <= 2)
                {
                    Assert.IsTrue(wins >= 3, $"F{floor} should be intro-friendly (wins={wins}/{seedsPerFloor})");
                    Assert.IsTrue(avgMoves >= 5.0 && avgMoves <= 26.0, $"F{floor} avg moves out of range: {avgMoves:0.0}");
                }
            }

            Assert.IsTrue(totalWins >= totalGames / 2, $"Overall competent-player win rate too low: {totalWins}/{totalGames}");
        }
    }
}
