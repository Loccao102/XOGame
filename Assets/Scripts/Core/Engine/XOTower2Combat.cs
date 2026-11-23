using System;
using System.Collections.Generic;

namespace XOPlayable.Core
{
    /// <summary>Structured combat feedback produced by a single move in Tower 2.0 (Boss HP &amp; Shape Combos).</summary>
    public sealed class Tower2CombatOutcome
    {
        public bool HasEvent { get; set; }
        public string StrikeTitle { get; set; }
        public string FormulaText { get; set; }
        public int BaseDamage { get; set; }
        public int FinalDamage { get; set; }
        public float Multiplier { get; set; } = 1f;
        public int ShieldGained { get; set; }
        public int HpHealed { get; set; }
        public int DamageToPlayer { get; set; }
        public int ShieldAbsorbed { get; set; }
        public bool IsCritical { get; set; }
        public bool IsShapeCapture { get; set; }
        public bool IsFinisher { get; set; }
        public bool GrantedExtraTurn { get; set; }
        public bool TriggeredLastStand { get; set; }
        public bool TriggeredRedTalisman { get; set; }
        public bool TriggeredCrimsonWard { get; set; }
        public bool TriggeredVampireRevive { get; set; }
        public CaroRelicType? TriggeredRelic { get; set; }
        public List<XOCellPos> ClearedCells { get; } = new List<XOCellPos>();
        public XOCellPos SecondaryTarget { get; set; } = XOCellPos.Invalid;
    }

    /// <summary>
    /// Tower 2.0 Combat Engine (Boss HP + Player 100 HP &amp; Shield + Geometric Shape-Capture Relics).
    /// Runs strictly alongside Tower 1.0 without altering Classic Caro or Tower 1.0 rules.
    /// </summary>
    public static class XOTower2Combat
    {
        public static readonly int[] BossHpByFloor = { 120, 150, 185, 210, 265, 290, 380, 420, 490, 560 };

        public static int GetBossMaxHp(int floorNumber)
        {
            int idx = XOMath.Clamp(floorNumber - 1, 0, BossHpByFloor.Length - 1);
            return BossHpByFloor[idx];
        }

        public static int GetBossStrikeDamage(int floorNumber, bool hasBloodPact)
        {
            int dmg = 26 + XOMath.Clamp(floorNumber, 1, 10) * 2;
            return hasBloodPact ? (dmg * 3) / 2 : dmg;
        }

        public static int GetStartingShield(Func<CaroRelicType, bool> hasRelic)
        {
            if (hasRelic == null) return 0;
            int shield = 0;
            if (hasRelic(CaroRelicType.BulwarkIdol))
                shield += 20 * XORelicArchetypes.Count(hasRelic, RelicArchetype.Defence);
            if (XORelicArchetypes.HasSet(hasRelic, RelicArchetype.Defence))
                shield += 15;
            return shield;
        }

        public static bool IsShapeRelic(CaroRelicType type)
            => type == CaroRelicType.CrossSigil
            || type == CaroRelicType.XBladeCrest
            || type == CaroRelicType.BastionSquare
            || type == CaroRelicType.EncircleRing;

        /// <summary>Evaluates S / A / B floor clear rank for Tower 2.0.</summary>
        public static string EvaluateFloorGrade(XORoguelikeRunState run, TowerFloorBlind blind)
        {
            if (run == null || blind == null) return "B";
            int limit = XOMath.Max(1, run.GetMoveLimit(blind));
            int hpLost = XOMath.Max(0, run.HpAtFloorStart - run.PlayerHp);
            if (hpLost == 0 && run.PlayerMovesThisMatch <= (limit * 65) / 100) return "S";
            if (run.PlayerHp >= 50) return "A";
            return "B";
        }

        /// <summary>Resolves Player X damage, Shape-Capture clears, Relic multipliers, Shields, Lifesteal, and Boss KO.</summary>
        public static Tower2CombatOutcome ResolvePlayerMove(
            XOCaroEngine engine,
            XORoguelikeRunState run,
            PlaceResult placeResult,
            long atkScoreBefore,
            long defScoreBefore)
        {
            var outcome = new Tower2CombatOutcome();
            if (engine == null || run == null || !placeResult.Placed || placeResult.PlacedPiece != CellPiece.X)
                return outcome;

            Func<CaroRelicType, bool> has = t => engine.HasRelicInternal(t);
            int r = placeResult.LandingCell.x;
            int c = placeResult.LandingCell.y;
            int baseDmg = 0;
            float bonusMult = 0f;
            var parts = new List<string>();
            bool triggeredBigAttack = false;

            // 1. Caro Finisher (5-in-a-row, or 4 with BloodPact, or Open-4 Diagonal with DiagonalPrism) -> Explodes & clears the line!
            if (placeResult.WinningLine != null && placeResult.WinningLine.Count > 0)
            {
                bool isOverline = placeResult.WinningLine.Count >= engine.WinLength + 1;
                bool isDiag = XOWinDetector.IsWinningLineDiagonal(placeResult.WinningLine);
                baseDmg += isOverline ? 210 : 160;
                outcome.IsFinisher = true;
                outcome.IsCritical = true;
                triggeredBigAttack = true;
                outcome.StrikeTitle = isOverline ? "OVERLINE FINISHER!"
                    : (has(CaroRelicType.BloodPact) ? "BLOOD PACT FINISHER!"
                    : (isDiag && has(CaroRelicType.DiagonalPrism) ? "PRISM FINISHER!" : "CARO FINISHER!"));
                if (isDiag && has(CaroRelicType.DiagonalPrism)) bonusMult += 0.40f;

                foreach (XOCellPos pos in placeResult.WinningLine)
                {
                    if (!outcome.ClearedCells.Contains(pos)) outcome.ClearedCells.Add(pos);
                }
                engine.ClearLineCellsForTower2(placeResult.WinningLine);
            }

            // 2. Geometric Shape-Capture Relics (+ Cross, X Blade, 2x2 Bastion, Go Ring)
            // Checked in priority order; stones that still exist on the board can trigger Shape Combos!
            if (has(CaroRelicType.CrossSigil) && TryFindPlusCross(engine, r, c, out List<XOCellPos> plusCells))
            {
                int shapeDmg = run.IsMirroredByPrism(CaroRelicType.CrossSigil, true) ? 140 : 90;
                baseDmg += shapeDmg;
                outcome.IsShapeCapture = true;
                outcome.IsCritical = true;
                outcome.TriggeredRelic = CaroRelicType.CrossSigil;
                triggeredBigAttack = true;
                outcome.StrikeTitle = string.IsNullOrEmpty(outcome.StrikeTitle) ? "SACRED CROSS (+)!" : outcome.StrikeTitle + " + CROSS (+)";
                AppendCleared(outcome.ClearedCells, plusCells);
                engine.ClearLineCellsForTower2(plusCells);
                if (run.RelicExtraTurnsThisMatch < run.EffectiveExtraTurnCap(true))
                {
                    outcome.GrantedExtraTurn = true;
                    engine.ForceCurrentTurn(CellPiece.X);
                    run.RelicExtraTurnsThisMatch++;
                    parts.Add("+1 TURN");
                }
                else
                {
                    parts.Add("TURN CAP");
                }
            }
            else if (has(CaroRelicType.XBladeCrest) && TryFindDiagonalX(engine, r, c, out List<XOCellPos> xCells))
            {
                int shapeDmg = run.IsMirroredByPrism(CaroRelicType.XBladeCrest, true) ? 165 : 110;
                baseDmg += shapeDmg;
                outcome.IsShapeCapture = true;
                outcome.IsCritical = true;
                outcome.TriggeredRelic = CaroRelicType.XBladeCrest;
                triggeredBigAttack = true;
                outcome.StrikeTitle = string.IsNullOrEmpty(outcome.StrikeTitle) ? "EXECUTION (×)!" : outcome.StrikeTitle + " + X-BLADE";
                AppendCleared(outcome.ClearedCells, xCells);
                engine.ClearLineCellsForTower2(xCells);

                // Also shatter 1 adjacent non-Core Boss stone around the center!
                XOCellPos center = xCells[0];
                if (TryShatterAdjacentBossStone(engine, center.x, center.y, out XOCellPos blasted))
                {
                    outcome.SecondaryTarget = blasted;
                    parts.Add("SHATTER O");
                }
            }
            else if (has(CaroRelicType.BastionSquare) && TryFindSquare2x2(engine, r, c, out List<XOCellPos> sqCells))
            {
                bool mirrored = run.IsMirroredByPrism(CaroRelicType.BastionSquare, true);
                int sh = mirrored ? 40 : 25;
                baseDmg += mirrored ? 55 : 35;
                outcome.ShieldGained += sh;
                outcome.IsShapeCapture = true;
                outcome.TriggeredRelic = CaroRelicType.BastionSquare;
                triggeredBigAttack = true;
                outcome.StrikeTitle = string.IsNullOrEmpty(outcome.StrikeTitle) ? "IRON BASTION (2×2)!" : outcome.StrikeTitle + " + BASTION";
                AppendCleared(outcome.ClearedCells, sqCells);
                engine.ClearLineCellsForTower2(sqCells);
                parts.Add($"+{sh} SHIELD");
            }

            // Go Encirclement (◇) checks orthogonally adjacent Boss O stones even if X wasn't cleared!
            if (has(CaroRelicType.EncircleRing) && TryFindEncircledBossStone(engine, r, c, out XOCellPos trappedO))
            {
                bool mirrored = run.IsMirroredByPrism(CaroRelicType.EncircleRing, true);
                baseDmg += mirrored ? 130 : 85;
                int heal = mirrored ? 20 : 12;
                outcome.HpHealed += heal;
                outcome.IsShapeCapture = true;
                outcome.IsCritical = true;
                outcome.TriggeredRelic = CaroRelicType.EncircleRing;
                outcome.SecondaryTarget = trappedO;
                triggeredBigAttack = true;
                outcome.StrikeTitle = string.IsNullOrEmpty(outcome.StrikeTitle) ? "ENCIRCLEMENT (◇)!" : outcome.StrikeTitle + " + DEVOUR";
                engine.ClearCellInternal(trappedO.x, trappedO.y);
                outcome.ClearedCells.Add(trappedO);
                parts.Add($"+{heal} HP");
            }

            // 3. Boss Core Shatter massive burst
            if (placeResult.BossCoreShattered)
            {
                baseDmg += 120;
                outcome.IsCritical = true;
                triggeredBigAttack = true;
                outcome.StrikeTitle = "BOSS CORE SHATTER!";
                parts.Add("STUNNED");
            }

            // 4. Standard Caro Tactical Damage (when no Finisher/Shape already scored)
            if (!triggeredBigAttack)
            {
                if (atkScoreBefore >= 35000)
                {
                    baseDmg += 80;
                    outcome.IsCritical = true;
                    triggeredBigAttack = true;
                    outcome.StrikeTitle = "FORK CRIT!";
                    if (XORelicArchetypes.HasSet(has, RelicArchetype.Attack)) baseDmg += 40;
                }
                else if (atkScoreBefore >= 20000)
                {
                    baseDmg += 48;
                    outcome.StrikeTitle = "FOUR STRIKE!";
                }
                else if (defScoreBefore >= 22000)
                {
                    baseDmg += 30;
                    int parryShield = XORelicArchetypes.HasSet(has, RelicArchetype.Defence) ? 25 : 15;
                    outcome.ShieldGained += parryShield;
                    outcome.StrikeTitle = "PARRY COUNTER!";
                    parts.Add($"+{parryShield} SHIELD");
                }
                else if (engine.Board[r, c] == CellPiece.X && XOWinDetector.IsOpenThreeAtCell(engine.Board, engine.BoardSize, r, c, CellPiece.X))
                {
                    baseDmg += 22;
                    outcome.StrikeTitle = "OPEN THREE!";
                }
            }

            // 5. Balatro-style Relic Damage Modifiers & Additive +Mult Stacking (capped at 3.5x)
            if (baseDmg > 0)
            {
                if (placeResult.TriggeredRelic == CaroRelicType.KnightStep)
                    baseDmg += run.IsMirroredByPrism(CaroRelicType.KnightStep, true) ? 40 : 25;

                if (has(CaroRelicType.EmberBrand) && run.EmberGrowth > 0)
                    baseDmg += 15 * run.EmberGrowth;

                if (has(CaroRelicType.WarDrum))
                    bonusMult += 0.20f * XORelicArchetypes.Count(has, RelicArchetype.Attack);

                if (has(CaroRelicType.GlassCannon))
                    bonusMult += 0.60f;

                if (has(CaroRelicType.BloodPact))
                    bonusMult += 0.50f;

                if (outcome.TriggeredRelic.HasValue
                    && has(CaroRelicType.OverclockCoil)
                    && run.EquippedRelics.Count > 0
                    && run.EquippedRelics[0] == outcome.TriggeredRelic.Value)
                {
                    bonusMult += 0.35f;
                }

                // Vampire Fang Lifesteal on Big Strikes (Finisher / Shape / Fork)
                if (triggeredBigAttack && has(CaroRelicType.VampireFang))
                {
                    int drain = 15;
                    outcome.HpHealed += drain;
                    parts.Add($"+{drain} HP");
                }
            }

            float mult = baseDmg > 0 ? 1f + XOMath.Clamp(bonusMult, 0f, 2.5f) : 1f;
            int finalDmg = (int)Math.Round(baseDmg * mult);
            outcome.BaseDamage = baseDmg;
            outcome.Multiplier = mult;
            outcome.FinalDamage = finalDmg;

            if (outcome.ShieldGained > 0)
                run.PlayerShield = XOMath.Clamp(run.PlayerShield + outcome.ShieldGained, 0, 120);

            if (outcome.HpHealed > 0)
                run.HealPlayer(outcome.HpHealed);

            if (finalDmg > 0)
            {
                run.BossHp = XOMath.Max(0, run.BossHp - finalDmg);
                if (run.BossHp <= 0)
                {
                    engine.SetMatchStateInternal(MatchState.XWon);
                }
            }

            if (finalDmg > 0 || outcome.ShieldGained > 0 || outcome.HpHealed > 0)
            {
                outcome.HasEvent = true;
                string multStr = mult > 1.05f ? $" ({baseDmg} × {mult:0.0})" : "";
                string dmgStr = finalDmg > 0 ? $"-{finalDmg} Boss HP{multStr}" : "";
                if (parts.Count > 0)
                {
                    string extra = string.Join(" · ", parts);
                    outcome.FormulaText = string.IsNullOrEmpty(dmgStr) ? extra : $"{dmgStr} · {extra}";
                }
                else
                {
                    outcome.FormulaText = dmgStr;
                }
            }

            return outcome;
        }

        /// <summary>Resolves Boss O 5-in-a-row attack into Player Shield/HP, clearing Boss's 5 stones and applying Relics &amp; Last Stand.</summary>
        public static Tower2CombatOutcome ResolveBossMove(
            XOCaroEngine engine,
            XORoguelikeRunState run,
            PlaceResult placeResult,
            int floorNumber)
        {
            var outcome = new Tower2CombatOutcome();
            if (engine == null || run == null || !placeResult.Placed || placeResult.PlacedPiece != CellPiece.O)
                return outcome;
            if (placeResult.WinningLine == null || placeResult.WinningLine.Count == 0)
                return outcome;

            outcome.HasEvent = true;
            outcome.IsFinisher = true;
            AppendCleared(outcome.ClearedCells, placeResult.WinningLine);
            engine.ClearLineCellsForTower2(placeResult.WinningLine);

            // Red Talisman (Single Use): burns Boss winning line, blocks ALL damage, reflects 100 DMG back to Boss!
            if (engine.HasRelicInternal(CaroRelicType.RedTalisman))
            {
                engine.ConsumeRelicInternal(CaroRelicType.RedTalisman);
                outcome.TriggeredRedTalisman = true;
                outcome.TriggeredRelic = CaroRelicType.RedTalisman;
                outcome.BaseDamage = 100;
                outcome.FinalDamage = 100;
                outcome.StrikeTitle = "RED TALISMAN COUNTER!";
                outcome.FormulaText = "Blocked Boss Finisher · Reflected -100 HP!";
                run.BossHp = XOMath.Max(0, run.BossHp - 100);
                if (run.BossHp <= 0) engine.SetMatchStateInternal(MatchState.XWon);
                return outcome;
            }

            int rawDmg = GetBossStrikeDamage(floorNumber, engine.HasRelicInternal(CaroRelicType.BloodPact));
            int absorbed = XOMath.Min(run.PlayerShield, rawDmg);
            run.PlayerShield -= absorbed;
            int hpDmg = rawDmg - absorbed;
            int hpBefore = run.PlayerHp;
            run.PlayerHp = XOMath.Max(0, run.PlayerHp - hpDmg);

            outcome.ShieldAbsorbed = absorbed;
            outcome.DamageToPlayer = hpDmg;
            outcome.StrikeTitle = "BOSS FINISHER!";
            outcome.FormulaText = absorbed > 0
                ? $"Shield blocked {absorbed} · Took -{hpDmg} HP!"
                : $"Boss connected {engine.WinLength}! Took -{hpDmg} HP!";

            if (run.PlayerHp <= 0)
            {
                if (run.ConsumeRelic(CaroRelicType.CrimsonWard))
                {
                    run.PlayerHp = 25;
                    outcome.TriggeredCrimsonWard = true;
                    outcome.TriggeredRelic = CaroRelicType.CrimsonWard;
                    outcome.StrikeTitle = "CRIMSON WARD SAVED!";
                    outcome.FormulaText = "Ward shattered! Survived with 25 HP!";
                }
                else if (engine.HasRelicInternal(CaroRelicType.VampireFang) && !run.PhoenixSigilTriggeredThisMatch)
                {
                    run.PhoenixSigilTriggeredThisMatch = true;
                    run.PlayerHp = 15;
                    outcome.TriggeredVampireRevive = true;
                    outcome.TriggeredRelic = CaroRelicType.VampireFang;
                    outcome.StrikeTitle = "PHOENIX REVIVE!";
                    outcome.FormulaText = "Holy flames saved you at 15 HP!";
                }
                else if (!run.LastStandUsedThisMatch && hpBefore > 1)
                {
                    run.LastStandUsedThisMatch = true;
                    run.PlayerHp = 1;
                    outcome.TriggeredLastStand = true;
                    outcome.StrikeTitle = "LAST STAND (1 HP)!";
                    outcome.FormulaText = "Survived at 1 HP! Finish the Boss now!";
                }
                else
                {
                    engine.SetMatchStateInternal(MatchState.OWon);
                }
            }

            return outcome;
        }

        // ==================== SHAPE COMPLETION HINTS & AI HELPERS ====================

        /// <summary>
        /// Returns all legal empty cells where Player X's next placement would immediately complete
        /// an equipped Tower 2.0 Shape Relic (+ Cross, x Blade, 2x2 Bastion, or Go Encircle Ring).
        /// </summary>
        public static List<XOCellPos> GetShapeCompletionHints(XOCaroEngine engine, Func<CaroRelicType, bool> hasRelic)
        {
            var hints = new List<XOCellPos>();
            if (engine == null || hasRelic == null || engine.Board == null || engine.State != MatchState.Playing)
                return hints;

            bool hasPlus = hasRelic(CaroRelicType.CrossSigil);
            bool hasXBlade = hasRelic(CaroRelicType.XBladeCrest);
            bool hasBastion = hasRelic(CaroRelicType.BastionSquare);
            bool hasEncircle = hasRelic(CaroRelicType.EncircleRing);
            if (!hasPlus && !hasXBlade && !hasBastion && !hasEncircle)
                return hints;

            int n = engine.BoardSize;
            for (int r = 0; r < n; r++)
            {
                for (int c = 0; c < n; c++)
                {
                    if (engine.Board[r, c] != CellPiece.Empty) continue;
                    if (!IsLegalNextMoveFor(engine, r, c, CellPiece.X)) continue;

                    bool completes = (hasPlus && WouldCompleteShapeAt(engine, r, c, CaroRelicType.CrossSigil))
                        || (hasXBlade && WouldCompleteShapeAt(engine, r, c, CaroRelicType.XBladeCrest))
                        || (hasBastion && WouldCompleteShapeAt(engine, r, c, CaroRelicType.BastionSquare))
                        || (hasEncircle && WouldCompleteShapeAt(engine, r, c, CaroRelicType.EncircleRing));

                    if (completes)
                        hints.Add(new XOCellPos(r, c));
                }
            }

            return hints;
        }

        internal static bool IsLegalNextMoveFor(XOCaroEngine engine, int r, int c, CellPiece piece)
        {
            if (engine == null || !engine.IsValidCell(r, c)) return false;
            if (!engine.CanPlaceForPiece(r, c, piece)) return false;
            if (engine.VariantRule == XOVariantRule.GravityDrop)
            {
                return r == GetGravityLandingRowForPiece(engine, c, piece);
            }
            return true;
        }

        private static int GetGravityLandingRowForPiece(XOCaroEngine engine, int col, CellPiece piece)
        {
            if (col < 0 || col >= engine.BoardSize) return -1;
            for (int r = engine.BoardSize - 1; r >= 0; r--)
            {
                if (engine.Board[r, col] != CellPiece.Empty) continue;
                if (engine.SpecialTiles[r, col] == SpecialTileType.RockObstacle) continue;
                if (engine.IsFrozenFor(r, col, piece)) return -1;
                return r;
            }
            return -1;
        }

        /// <summary>True if placing X at empty cell (r, c) would immediately complete the specified Shape Relic.</summary>
        internal static bool WouldCompleteShapeAt(XOCaroEngine e, int r, int c, CaroRelicType shape)
        {
            if (!e.IsValidCell(r, c) || e.Board[r, c] != CellPiece.Empty) return false;

            if (shape == CaroRelicType.CrossSigil)
            {
                int[] crOffsets = { 0, -1, 1, 0, 0 };
                int[] ccOffsets = { 0, 0, 0, -1, 1 };
                for (int i = 0; i < 5; i++)
                {
                    int cr = r + crOffsets[i];
                    int cc = c + ccOffsets[i];
                    if (IsXOrTarget(e, cr, cc, r, c)
                        && IsXOrTarget(e, cr - 1, cc, r, c)
                        && IsXOrTarget(e, cr + 1, cc, r, c)
                        && IsXOrTarget(e, cr, cc - 1, r, c)
                        && IsXOrTarget(e, cr, cc + 1, r, c))
                        return true;
                }
                return false;
            }

            if (shape == CaroRelicType.XBladeCrest)
            {
                int[] crOffsets = { 0, -1, -1, 1, 1 };
                int[] ccOffsets = { 0, -1, 1, -1, 1 };
                for (int i = 0; i < 5; i++)
                {
                    int cr = r + crOffsets[i];
                    int cc = c + ccOffsets[i];
                    if (IsXOrTarget(e, cr, cc, r, c)
                        && IsXOrTarget(e, cr - 1, cc - 1, r, c)
                        && IsXOrTarget(e, cr - 1, cc + 1, r, c)
                        && IsXOrTarget(e, cr + 1, cc - 1, r, c)
                        && IsXOrTarget(e, cr + 1, cc + 1, r, c))
                        return true;
                }
                return false;
            }

            if (shape == CaroRelicType.BastionSquare)
            {
                int[] topOffsets = { 0, -1, 0, -1 };
                int[] leftOffsets = { 0, 0, -1, -1 };
                for (int i = 0; i < 4; i++)
                {
                    int tr = r + topOffsets[i];
                    int tc = c + leftOffsets[i];
                    if (IsXOrTarget(e, tr, tc, r, c)
                        && IsXOrTarget(e, tr + 1, tc, r, c)
                        && IsXOrTarget(e, tr, tc + 1, r, c)
                        && IsXOrTarget(e, tr + 1, tc + 1, r, c))
                        return true;
                }
                return false;
            }

            if (shape == CaroRelicType.EncircleRing)
            {
                int[] drs = { -1, 1, 0, 0 };
                int[] dcs = { 0, 0, -1, 1 };
                for (int i = 0; i < 4; i++)
                {
                    int orow = r + drs[i];
                    int ocol = c + dcs[i];
                    if (!e.IsValidCell(orow, ocol) || e.Board[orow, ocol] != CellPiece.O || e.IsBossCoreCell(orow, ocol))
                        continue;
                    if (IsXOrTarget(e, orow - 1, ocol, r, c)
                        && IsXOrTarget(e, orow + 1, ocol, r, c)
                        && IsXOrTarget(e, orow, ocol - 1, r, c)
                        && IsXOrTarget(e, orow, ocol + 1, r, c))
                        return true;
                }
                return false;
            }

            return false;
        }

        private static bool IsXOrTarget(XOCaroEngine e, int r, int c, int targetR, int targetC)
            => e.IsValidCell(r, c) && ((r == targetR && c == targetC) || e.Board[r, c] == CellPiece.X);

        // ==================== GEOMETRIC SHAPE DETECTORS ====================

        private static bool TryFindPlusCross(XOCaroEngine e, int r, int c, out List<XOCellPos> cells)
        {
            cells = null;
            int[] crOffsets = { 0, -1, 1, 0, 0 };
            int[] ccOffsets = { 0, 0, 0, -1, 1 };
            for (int i = 0; i < 5; i++)
            {
                int cr = r + crOffsets[i];
                int cc = c + ccOffsets[i];
                if (IsX(e, cr, cc) && IsX(e, cr - 1, cc) && IsX(e, cr + 1, cc) && IsX(e, cr, cc - 1) && IsX(e, cr, cc + 1))
                {
                    cells = new List<XOCellPos>
                    {
                        new XOCellPos(cr, cc), new XOCellPos(cr - 1, cc), new XOCellPos(cr + 1, cc),
                        new XOCellPos(cr, cc - 1), new XOCellPos(cr, cc + 1)
                    };
                    return true;
                }
            }
            return false;
        }

        private static bool TryFindDiagonalX(XOCaroEngine e, int r, int c, out List<XOCellPos> cells)
        {
            cells = null;
            int[] crOffsets = { 0, -1, -1, 1, 1 };
            int[] ccOffsets = { 0, -1, 1, -1, 1 };
            for (int i = 0; i < 5; i++)
            {
                int cr = r + crOffsets[i];
                int cc = c + ccOffsets[i];
                if (IsX(e, cr, cc) && IsX(e, cr - 1, cc - 1) && IsX(e, cr - 1, cc + 1) && IsX(e, cr + 1, cc - 1) && IsX(e, cr + 1, cc + 1))
                {
                    cells = new List<XOCellPos>
                    {
                        new XOCellPos(cr, cc), new XOCellPos(cr - 1, cc - 1), new XOCellPos(cr - 1, cc + 1),
                        new XOCellPos(cr + 1, cc - 1), new XOCellPos(cr + 1, cc + 1)
                    };
                    return true;
                }
            }
            return false;
        }

        private static bool TryFindSquare2x2(XOCaroEngine e, int r, int c, out List<XOCellPos> cells)
        {
            cells = null;
            int[] topOffsets = { 0, -1, 0, -1 };
            int[] leftOffsets = { 0, 0, -1, -1 };
            for (int i = 0; i < 4; i++)
            {
                int tr = r + topOffsets[i];
                int tc = c + leftOffsets[i];
                if (IsX(e, tr, tc) && IsX(e, tr + 1, tc) && IsX(e, tr, tc + 1) && IsX(e, tr + 1, tc + 1))
                {
                    cells = new List<XOCellPos>
                    {
                        new XOCellPos(tr, tc), new XOCellPos(tr + 1, tc),
                        new XOCellPos(tr, tc + 1), new XOCellPos(tr + 1, tc + 1)
                    };
                    return true;
                }
            }
            return false;
        }

        private static bool TryFindEncircledBossStone(XOCaroEngine e, int r, int c, out XOCellPos trappedO)
        {
            trappedO = XOCellPos.Invalid;
            int[] drs = { -1, 1, 0, 0 };
            int[] dcs = { 0, 0, -1, 1 };
            for (int i = 0; i < 4; i++)
            {
                int orow = r + drs[i];
                int ocol = c + dcs[i];
                if (!e.IsValidCell(orow, ocol) || e.Board[orow, ocol] != CellPiece.O || e.IsBossCoreCell(orow, ocol))
                    continue;
                if (IsX(e, orow - 1, ocol) && IsX(e, orow + 1, ocol) && IsX(e, orow, ocol - 1) && IsX(e, orow, ocol + 1))
                {
                    trappedO = new XOCellPos(orow, ocol);
                    return true;
                }
            }
            return false;
        }

        private static bool TryShatterAdjacentBossStone(XOCaroEngine e, int r, int c, out XOCellPos shattered)
        {
            shattered = XOCellPos.Invalid;
            for (int dr = -2; dr <= 2; dr++)
            {
                for (int dc = -2; dc <= 2; dc++)
                {
                    if (dr == 0 && dc == 0) continue;
                    int nr = r + dr, nc = c + dc;
                    if (e.IsValidCell(nr, nc) && e.Board[nr, nc] == CellPiece.O && !e.IsBossCoreCell(nr, nc))
                    {
                        e.ClearCellInternal(nr, nc);
                        shattered = new XOCellPos(nr, nc);
                        return true;
                    }
                }
            }
            return false;
        }

        private static bool IsX(XOCaroEngine e, int r, int c)
            => e.IsValidCell(r, c) && e.Board[r, c] == CellPiece.X;

        private static void AppendCleared(List<XOCellPos> dest, IReadOnlyList<XOCellPos> src)
        {
            if (src == null) return;
            foreach (XOCellPos p in src)
                if (!dest.Contains(p)) dest.Add(p);
        }
    }
}
