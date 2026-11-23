using System.Collections.Generic;

namespace XOPlayable.Core
{
    /// <summary>
    /// Dedicated tactical AI layer for Tower 2.0 Bosses (<see cref="XOCaroEngine.IsTower2Combat"/>).
    /// Augments the baseline Caro heuristic / Boss search with:
    /// 1) Immediate lethal 5-in-a-row strike priority,
    /// 2) HP-aware aggression when Boss HP is low or Player is in lethal range,
    /// 3) Boss Core Weakpoint protection (F4, F7, F9, F10), and
    /// 4) Shape-Relic threat detection &amp; counter-blocking scaled by floor / ELO.
    /// </summary>
    public static class XOTower2AI
    {
        public static XOCellPos RefineBossMove(
            XOCaroEngine engine,
            XORoguelikeRunState run,
            XORandomStream rng,
            CellPiece aiPiece,
            AIDifficulty difficulty,
            XOBotProfile botProfile,
            XOCellPos baseline)
        {
            if (engine == null || engine.State != MatchState.Playing || aiPiece != CellPiece.O)
                return baseline;

            int floor = (run != null) ? XOMath.Clamp(run.CurrentFloor, 1, XORoguelikeCatalog.FloorCount) : 1;
            int elo = (botProfile != null && botProfile.eloRating > 0)
                ? botProfile.eloRating
                : XORoguelikeCatalog.GetFloorBlind(floor).bossElo;
            if (engine.HasRelicInternal(CaroRelicType.CrownOfOmni))
                elo = XOMath.Max(600, elo - 400);

            bool hasBloodPact = engine.HasRelicInternal(CaroRelicType.BloodPact);
            int bossStrikeDmg = XOTower2Combat.GetBossStrikeDamage(floor, hasBloodPact);
            bool lowBossHp = run != null && run.BossMaxHp > 0 && run.BossHp <= (run.BossMaxHp * 35) / 100;
            bool playerInLethal = run != null && (run.PlayerHp + run.PlayerShield) <= bossStrikeDmg;
            bool aggressiveMode = lowBossHp || playerInLethal;

            List<XOCellPos> candidates = CollectLegalCandidates(engine, aiPiece);
            if (candidates.Count == 0) return baseline;

            // 1. Immediate Boss Finisher (5-in-a-row, or 4 with BloodPact) ALWAYS overrides everything!
            if (baseline.IsValid && XOTower2Combat.IsLegalNextMoveFor(engine, baseline.x, baseline.y, aiPiece)
                && engine.WouldWinImmediatelyInternal(baseline.x, baseline.y, aiPiece))
            {
                return baseline;
            }
            for (int i = 0; i < candidates.Count; i++)
            {
                XOCellPos c = candidates[i];
                if (engine.WouldWinImmediatelyInternal(c.x, c.y, aiPiece))
                    return c;
            }

            // Check if Player X has an immediate Finisher (5-in-a-row / 4 with BloodPact / Prism Diag-4)
            XOCellPos playerImmediateWin = XOCellPos.Invalid;
            for (int i = 0; i < candidates.Count; i++)
            {
                XOCellPos c = candidates[i];
                if (engine.WouldWinImmediatelyInternal(c.x, c.y, CellPiece.X))
                {
                    playerImmediateWin = c;
                    break;
                }
            }

            // 2. HP-Aware Lethal Setup: when aggressive & X has no immediate win, seize any Boss Open-4 / Double-Four immediately!
            if (aggressiveMode && !playerImmediateWin.IsValid)
            {
                XOCellPos lethalSetup = FindBestBossAttackCell(engine, candidates, minPatternScore: 150000);
                if (lethalSetup.IsValid) return lethalSetup;
            }

            // 3. Block Player X's immediate Finisher (unless baseline already blocks it)
            if (playerImmediateWin.IsValid)
            {
                if (baseline.IsValid && engine.WouldWinImmediatelyInternal(baseline.x, baseline.y, CellPiece.X))
                    return baseline;
                // Low-ELO bosses on F1-F2 can still keep baseline if baseline was intentionally chosen, else block!
                if (elo >= 850 || floor >= 3)
                    return playerImmediateWin;
            }

            // 4. Boss Core Protection (F4, F7, F9, F10): if Player X occupies 2+ orthogonal neighbors of Boss Core,
            //    defend an open orthogonal neighbor to prevent BOSS CORE SHATTER (-120 DMG + STUN)!
            if (TryFindBossCoreDefenseMove(engine, aiPiece, out XOCellPos coreDefenseCell))
            {
                // In aggressive mode, still allow a strong forcing 4-in-a-row to race if Player is in lethal range,
                // otherwise protect the Boss Core immediately!
                if (!playerInLethal || FindBestBossAttackCell(engine, candidates, minPatternScore: 150000).IsValid == false)
                    return coreDefenseCell;
            }

            // 5. HP-Aware Aggression vs Shape Blocking:
            //    If Boss HP <= 35% or Player is in lethal range, strongly push Boss 4-in-a-row / Open-3 before passive blocks!
            if (aggressiveMode)
            {
                XOCellPos aggressiveAttack = FindBestAggressiveMove(engine, candidates, baseline);
                if (aggressiveAttack.IsValid)
                    return aggressiveAttack;
            }

            // 6. Shape-Threat Detection & Counter-Blocking (+, x, 2x2, Go Encircle)
            if (TryFindBestShapeBlockMove(engine, rng, floor, elo, aiPiece, out XOCellPos shapeBlockCell))
                return shapeBlockCell;

            return baseline;
        }

        /// <summary>Returns the Boss reaction accuracy [0..1] for countering a 1-move Shape Relic threat.</summary>
        public static float GetShapeBlockAccuracy(int floorNumber, int elo, CaroRelicType shapeRelic)
        {
            bool isHighValue = shapeRelic != CaroRelicType.BastionSquare;
            if (floorNumber >= 7 || elo >= 1350)
                return isHighValue ? 1.0f : 0.96f;
            if (floorNumber >= 5 || elo >= 1200)
                return isHighValue ? 0.85f : 0.65f;
            if (floorNumber >= 3 || elo >= 900)
                return isHighValue ? 0.75f : 0.50f;
            return isHighValue ? 0.45f : 0.35f;
        }

        private static bool TryFindBossCoreDefenseMove(XOCaroEngine engine, CellPiece aiPiece, out XOCellPos bestDefense)
        {
            bestDefense = XOCellPos.Invalid;
            if (!engine.BossCoreCell.IsValid) return false;
            int cr = engine.BossCoreCell.x;
            int cc = engine.BossCoreCell.y;
            if (!engine.IsBossCoreCell(cr, cc)) return false;

            int[] drs = { -1, 1, 0, 0 };
            int[] dcs = { 0, 0, -1, 1 };
            int xNeighbors = 0;
            var openNeighbors = new List<XOCellPos>(4);

            for (int i = 0; i < 4; i++)
            {
                int nr = cr + drs[i];
                int nc = cc + dcs[i];
                if (!engine.IsValidCell(nr, nc)) continue;
                CellPiece p = engine.Board[nr, nc];
                if (p == CellPiece.X)
                {
                    xNeighbors++;
                }
                else if (p == CellPiece.Empty && XOTower2Combat.IsLegalNextMoveFor(engine, nr, nc, aiPiece))
                {
                    openNeighbors.Add(new XOCellPos(nr, nc));
                }
            }

            if (xNeighbors < 2 || openNeighbors.Count == 0)
                return false;

            long bestScore = long.MinValue;
            for (int i = 0; i < openNeighbors.Count; i++)
            {
                XOCellPos cell = openNeighbors[i];
                long score = XOBossAI.PatternScore(engine, cell.x, cell.y, aiPiece)
                    + XOBossAI.PatternScore(engine, cell.x, cell.y, CellPiece.X);
                if (score > bestScore)
                {
                    bestScore = score;
                    bestDefense = cell;
                }
            }

            return bestDefense.IsValid;
        }

        private static bool TryFindBestShapeBlockMove(
            XOCaroEngine engine,
            XORandomStream rng,
            int floor,
            int elo,
            CellPiece aiPiece,
            out XOCellPos bestBlock)
        {
            bestBlock = XOCellPos.Invalid;
            bool hasPlus = engine.HasRelicInternal(CaroRelicType.CrossSigil);
            bool hasXBlade = engine.HasRelicInternal(CaroRelicType.XBladeCrest);
            bool hasBastion = engine.HasRelicInternal(CaroRelicType.BastionSquare);
            bool hasEncircle = engine.HasRelicInternal(CaroRelicType.EncircleRing);
            if (!hasPlus && !hasXBlade && !hasBastion && !hasEncircle)
                return false;

            int n = engine.BoardSize;
            long bestScore = long.MinValue;
            CaroRelicType topShape = CaroRelicType.BastionSquare;
            XOCellPos topCell = XOCellPos.Invalid;

            for (int r = 0; r < n; r++)
            {
                for (int c = 0; c < n; c++)
                {
                    if (engine.Board[r, c] != CellPiece.Empty) continue;
                    if (!XOTower2Combat.IsLegalNextMoveFor(engine, r, c, CellPiece.X)) continue;
                    if (!XOTower2Combat.IsLegalNextMoveFor(engine, r, c, aiPiece)) continue;

                    int threatWeight = 0;
                    CaroRelicType primaryShape = CaroRelicType.BastionSquare;
                    int primaryWeight = 0;

                    if (hasPlus && XOTower2Combat.WouldCompleteShapeAt(engine, r, c, CaroRelicType.CrossSigil))
                    {
                        threatWeight += 120;
                        if (120 > primaryWeight) { primaryWeight = 120; primaryShape = CaroRelicType.CrossSigil; }
                    }
                    if (hasXBlade && XOTower2Combat.WouldCompleteShapeAt(engine, r, c, CaroRelicType.XBladeCrest))
                    {
                        threatWeight += 115;
                        if (115 > primaryWeight) { primaryWeight = 115; primaryShape = CaroRelicType.XBladeCrest; }
                    }
                    if (hasEncircle && XOTower2Combat.WouldCompleteShapeAt(engine, r, c, CaroRelicType.EncircleRing))
                    {
                        threatWeight += 100;
                        if (100 > primaryWeight) { primaryWeight = 100; primaryShape = CaroRelicType.EncircleRing; }
                    }
                    if (hasBastion && XOTower2Combat.WouldCompleteShapeAt(engine, r, c, CaroRelicType.BastionSquare))
                    {
                        threatWeight += 55;
                        if (55 > primaryWeight) { primaryWeight = 55; primaryShape = CaroRelicType.BastionSquare; }
                    }

                    if (threatWeight <= 0) continue;

                    long tacticalTieBreak = XOBossAI.PatternScore(engine, r, c, aiPiece)
                        + XOBossAI.PatternScore(engine, r, c, CellPiece.X) / 2;
                    long combined = (long)threatWeight * 10000L + tacticalTieBreak;

                    if (combined > bestScore)
                    {
                        bestScore = combined;
                        topCell = new XOCellPos(r, c);
                        topShape = primaryShape;
                    }
                }
            }

            if (!topCell.IsValid) return false;

            float accuracy = GetShapeBlockAccuracy(floor, elo, topShape);
            if (accuracy >= 0.999f)
            {
                bestBlock = topCell;
                return true;
            }

            // Deterministic / seeded reaction roll so early floors let players land shapes while mid/late floors counter sharply.
            float roll = (rng != null)
                ? rng.Value
                : ((unchecked(topCell.x * 73 + topCell.y * 137 + engine.MoveHistory.Count * 31 + floor * 17) & 0x7FFF) / 32768f);

            if (roll < accuracy)
            {
                bestBlock = topCell;
                return true;
            }

            return false;
        }

        private static XOCellPos FindBestBossAttackCell(XOCaroEngine engine, List<XOCellPos> candidates, long minPatternScore)
        {
            XOCellPos best = XOCellPos.Invalid;
            long bestScore = minPatternScore - 1;
            for (int i = 0; i < candidates.Count; i++)
            {
                XOCellPos c = candidates[i];
                long s = XOBossAI.PatternScore(engine, c.x, c.y, CellPiece.O);
                if (s > bestScore)
                {
                    bestScore = s;
                    best = c;
                }
            }
            return best;
        }

        private static XOCellPos FindBestAggressiveMove(XOCaroEngine engine, List<XOCellPos> candidates, XOCellPos baseline)
        {
            long baseAtk = (baseline.IsValid && XOTower2Combat.IsLegalNextMoveFor(engine, baseline.x, baseline.y, CellPiece.O))
                ? XOBossAI.PatternScore(engine, baseline.x, baseline.y, CellPiece.O)
                : 0;

            XOCellPos best = XOCellPos.Invalid;
            long bestScore = long.MinValue;
            long bestAtk = 0;
            int center = engine.BoardSize / 2;

            for (int i = 0; i < candidates.Count; i++)
            {
                XOCellPos c = candidates[i];
                long atk = XOBossAI.PatternScore(engine, c.x, c.y, CellPiece.O);
                if (atk < 14000) continue; // Only override baseline when Boss has at least a Live-3 / Four / Fork attack!

                long def = XOBossAI.PatternScore(engine, c.x, c.y, CellPiece.X);
                int centerBonus = XOMath.Max(0, (engine.BoardSize - (XOMath.Abs(c.x - center) + XOMath.Abs(c.y - center))) * 4);

                // Heavy offense weight for 4-in-a-row (22000+), Open-3 (14000+), Forks (60000+)
                long total = (long)(atk * 2.5f) + (long)(def * 0.6f) + centerBonus;
                if (total > bestScore)
                {
                    bestScore = total;
                    best = c;
                    bestAtk = atk;
                }
            }

            if (best.IsValid && bestAtk > baseAtk)
                return best;
            return XOCellPos.Invalid;
        }

        private static List<XOCellPos> CollectLegalCandidates(XOCaroEngine engine, CellPiece aiPiece)
        {
            List<XOCellPos> raw = engine.GetCandidateCells(2);
            var legal = new List<XOCellPos>(raw.Count);
            for (int i = 0; i < raw.Count; i++)
            {
                XOCellPos c = raw[i];
                if (XOTower2Combat.IsLegalNextMoveFor(engine, c.x, c.y, aiPiece))
                    legal.Add(c);
            }
            return legal;
        }
    }
}
