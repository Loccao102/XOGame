using System;
using System.Collections.Generic;

namespace XOPlayable.Core
{
    public class XOCaroEngine
    {
        public int BoardSize { get; private set; } = 15;
        public int WinLength { get; private set; } = 5;
        public XOVariantRule VariantRule { get; set; } = XOVariantRule.ClassicCaro;

        public CellPiece[,] Board { get; private set; }
        public int[,] PieceSizes { get; private set; }
        public int[,] FrozenTurns { get; private set; }
        /// <summary>Who a freeze blocks. Empty = both sides (classic freeze); X or O = only that side (a stale value is ignored once the countdown hits 0).</summary>
        public CellPiece[,] FrozenFor { get; private set; }
        public SpecialTileType[,] SpecialTiles { get; private set; }

        public int GobbleStockX { get; private set; } = 3;
        public int GobbleStockO { get; private set; } = 3;

        public CellPiece CurrentTurn { get; private set; } = CellPiece.X;
        public MatchState State { get; private set; } = MatchState.Playing;

        public List<MoveRecord> MoveHistory { get; private set; } = new List<MoveRecord>();
        public List<XOCellPos> WinningCells { get; private set; } = new List<XOCellPos>();

        public bool IsTowerClimb { get; set; }
        /// <summary>When true (Tower 2.0), 5-in-a-row deals Boss/Player HP damage and clears stones instead of ending immediately.</summary>
        public bool IsTower2Combat { get; set; }
        public int RequiredWinLines { get; set; } = 1;
        public List<List<XOCellPos>> CompletedWinLinesX { get; } = new List<List<XOCellPos>>();
        public List<List<XOCellPos>> CompletedWinLinesO { get; } = new List<List<XOCellPos>>();
        public int CollapsedRingsCount { get; private set; }

        /// <summary>Boss Core Weakpoint (Caro x Go): surround this O stone on 3+ orthogonal sides to shatter &amp; stun the Boss!</summary>
        public XOCellPos BossCoreCell { get; private set; } = XOCellPos.Invalid;
        public bool BossCoreShattered { get; private set; }
        public int BossStunnedTurns { get; private set; }
        public int BossEquipmentSilencedPlies { get; private set; }

        /// <summary>1-turn Boss Intent telegraph shown on the target cell so the player can read &amp; counter it.</summary>
        public BossIntentType PendingBossIntentType { get; private set; } = BossIntentType.None;
        public XOCellPos PendingBossIntentCell { get; private set; } = XOCellPos.Invalid;

        public bool IsBossCoreCell(int r, int c)
            => BossCoreCell.IsValid && BossCoreCell.x == r && BossCoreCell.y == c && Board[r, c] == CellPiece.O;

        public bool ConsumeBossStunTurn()
        {
            if (BossStunnedTurns <= 0) return false;
            BossStunnedTurns--;
            return true;
        }

        public void ClearBossIntent()
        {
            PendingBossIntentType = BossIntentType.None;
            PendingBossIntentCell = XOCellPos.Invalid;
        }

        public bool TryPrepareBossIntent(BotEquipmentType equipment)
        {
            if (!IsTowerClimb || BossEquipmentSilencedPlies > 0 || State != MatchState.Playing)
            {
                ClearBossIntent();
                return false;
            }
            if (XOCaroSkillsAndRelics.TryPrepareBossIntent(this, equipment, out BossIntentType type, out XOCellPos target))
            {
                PendingBossIntentType = type;
                PendingBossIntentCell = target;
                return true;
            }
            ClearBossIntent();
            return false;
        }

        public bool TryExecutePendingBossIntent(out BossIntentType executedType, out XOCellPos targetCell, out bool counteredByPlayer)
        {
            executedType = PendingBossIntentType;
            targetCell = PendingBossIntentCell;
            ClearBossIntent();
            if (BossEquipmentSilencedPlies > 0)
            {
                counteredByPlayer = false;
                return false;
            }
            return XOCaroSkillsAndRelics.TryExecutePendingBossIntent(this, executedType, targetCell, out counteredByPlayer);
        }

        /// <summary>Spawns a protected O Boss Core near the board center on key Boss floors (F4, F7, F9, F10).</summary>
        public bool SpawnBossCore(int preferredRow = -1, int preferredCol = -1)
        {
            if (State != MatchState.Playing || Board == null) return false;
            if (preferredRow >= 0 && preferredCol >= 0 && IsValidCell(preferredRow, preferredCol)
                && Board[preferredRow, preferredCol] == CellPiece.Empty
                && SpecialTiles[preferredRow, preferredCol] != SpecialTileType.RockObstacle)
            {
                Board[preferredRow, preferredCol] = CellPiece.O;
                PieceSizes[preferredRow, preferredCol] = 1;
                BossCoreCell = new XOCellPos(preferredRow, preferredCol);
                BossCoreShattered = false;
                return true;
            }

            int mid = BoardSize / 2;
            var candidates = new List<XOCellPos>();
            for (int radius = 1; radius <= 3 && candidates.Count == 0; radius++)
            {
                for (int r = mid - radius; r <= mid + radius; r++)
                {
                    for (int c = mid - radius; c <= mid + radius; c++)
                    {
                        if (!IsValidCell(r, c)) continue;
                        if (r <= 0 || r >= BoardSize - 1 || c <= 0 || c >= BoardSize - 1) continue;
                        if (Board[r, c] != CellPiece.Empty || SpecialTiles[r, c] != SpecialTileType.None) continue;
                        candidates.Add(new XOCellPos(r, c));
                    }
                }
            }
            if (candidates.Count == 0) return false;

            XOCellPos chosen = candidates[_rng.Range(0, candidates.Count)];
            Board[chosen.x, chosen.y] = CellPiece.O;
            PieceSizes[chosen.x, chosen.y] = 1;
            BossCoreCell = chosen;
            BossCoreShattered = false;
            return true;
        }

        private readonly List<XOCellPos> _activeQueueX = new List<XOCellPos>();
        private readonly List<XOCellPos> _activeQueueO = new List<XOCellPos>();
        private readonly XORandomStream _rng = new XORandomStream();
        private readonly XORoguelikeRunState _isolatedRunState = new XORoguelikeRunState(new XOMemoryStorage());

        private int _presetMovesCount;

        /// <summary>Optional override for relic lookups; tests can inject a fake without touching shared state.</summary>
        public Func<CaroRelicType, bool> RelicQuery { get; set; }

        /// <summary>Optional injected run/match state for roguelike relics; isolated per-engine when omitted or when RelicQuery is set.</summary>
        public XORoguelikeRunState RunContext { get; set; }

        private XORoguelikeRunState ActiveRunState
            => RunContext ?? (IsTowerClimb && RelicQuery == null ? XORoguelikeRunManager.DefaultRun : _isolatedRunState);

        private bool HasRelic(CaroRelicType type)
            => RelicQuery != null ? RelicQuery(type) : ActiveRunState.HasRelic(type, IsTowerClimb);

        public XOCaroEngine(int boardSize = 10, int winLength = 5)
        {
            Initialize(boardSize, winLength, spawnSpecialTiles: true, variant: XOVariantRule.ClassicCaro);
        }

        public void SetRandomSeed(int seed) => _rng.Reseed(seed);

        public void Initialize(
            int boardSize,
            int winLength = 5,
            bool spawnSpecialTiles = true,
            XOVariantRule variant = XOVariantRule.ClassicCaro,
            int? specialTilesSeed = null,
            int floorNumber = 0,
            bool isTowerClimb = false,
            XORoguelikeRunState runContext = null)
        {
            IsTowerClimb = isTowerClimb;
            IsTower2Combat = false;
            VariantRule = variant;
            if (runContext != null) RunContext = runContext;
            if (specialTilesSeed.HasValue) _rng.Reseed(specialTilesSeed.Value);

            ResolveVariantDimensions(variant, ref boardSize, ref winLength);
            if (IsTowerClimb && HasRelic(CaroRelicType.BloodPact))
                winLength = XOMath.Min(winLength, 4);

            BoardSize = XOMath.Clamp(boardSize, 3, 19);
            WinLength = XOMath.Clamp(winLength, 3, BoardSize);
            Board = new CellPiece[BoardSize, BoardSize];
            PieceSizes = new int[BoardSize, BoardSize];
            FrozenTurns = new int[BoardSize, BoardSize];
            FrozenFor = new CellPiece[BoardSize, BoardSize];
            SpecialTiles = new SpecialTileType[BoardSize, BoardSize];
            GobbleStockX = (BoardSize >= 10) ? 6 : 3;
            GobbleStockO = (BoardSize >= 10) ? 6 : 3;
            CurrentTurn = CellPiece.X;
            State = MatchState.Playing;
            MoveHistory.Clear();
            WinningCells.Clear();
            RequiredWinLines = 1;
            CompletedWinLinesX.Clear();
            CompletedWinLinesO.Clear();
            CollapsedRingsCount = 0;
            BossCoreCell = XOCellPos.Invalid;
            BossCoreShattered = false;
            BossStunnedTurns = 0;
            BossEquipmentSilencedPlies = 0;
            ClearBossIntent();
            _activeQueueX.Clear();
            _activeQueueO.Clear();
            _presetMovesCount = 0;

            if (spawnSpecialTiles)
                SpawnBalancedSpecialTiles(specialTilesSeed, floorNumber);
        }

        /// <summary>Canonical win length for each variant and board size in standard play.</summary>
        public static int GetDefaultWinLength(XOVariantRule variant, int boardSize)
        {
            switch (variant)
            {
                case XOVariantRule.Infinite3x3:
                    return 3;
                case XOVariantRule.GobbletStack:
                case XOVariantRule.GravityDrop:
                    return boardSize < 10 ? 4 : 5;
                default:
                    return XOMath.Clamp(5, 3, boardSize);
            }
        }

        private static void ResolveVariantDimensions(XOVariantRule variant, ref int boardSize, ref int winLength)
        {
            if (variant == XOVariantRule.Infinite3x3)
            {
                boardSize = 3;
                winLength = 3;
            }
            else if (variant == XOVariantRule.GobbletStack)
            {
                if (boardSize < 10) { boardSize = 4; winLength = 4; }
                else winLength = 5;
            }
            else if (variant == XOVariantRule.GravityDrop)
            {
                if (boardSize < 10) { boardSize = 8; winLength = 4; }
                else winLength = 5;
            }
        }

        public void SpawnBalancedSpecialTiles(int? seed = null, int floorNumber = 0)
        {
            XOSpecialTileSystem.SpawnBalancedSpecialTiles(this, _rng, seed, floorNumber, HasRelic(CaroRelicType.MinePlanter));
            int gold = XORelicArchetypes.BonusGoldTiles(HasRelic);
            if (gold > 0) SpawnFateDiceGold(gold);
        }

        /// <summary>Gold tiles on random empty cells within 3 of the center (Fate Dice, Cartographer's Eye, Terrain set).</summary>
        private void SpawnFateDiceGold(int count)
        {
            int mid = BoardSize / 2;
            var spots = new List<XOCellPos>();
            for (int r = mid - 3; r <= mid + 3; r++)
                for (int c = mid - 3; c <= mid + 3; c++)
                    if (IsValidCell(r, c) && Board[r, c] == CellPiece.Empty && SpecialTiles[r, c] == SpecialTileType.None)
                        spots.Add(new XOCellPos(r, c));

            for (int placed = 0; placed < count && spots.Count > 0; placed++)
            {
                int i = _rng.Range(0, spots.Count);
                SpecialTiles[spots[i].x, spots[i].y] = SpecialTileType.GoldBonus;
                spots.RemoveAt(i);
            }
        }

        public void LoadPuzzleStage(XOPuzzleStage stage)
        {
            Initialize(BoardSize, WinLength, spawnSpecialTiles: false, variant: XOVariantRule.ClassicCaro);
            if (stage == null || stage.presetMoves == null) return;

            foreach (MoveRecord m in stage.presetMoves)
            {
                if (IsValidCell(m.row, m.col) && Board[m.row, m.col] == CellPiece.Empty)
                {
                    Board[m.row, m.col] = m.piece;
                    MoveHistory.Add(m);
                }
            }

            _presetMovesCount = MoveHistory.Count;
            CurrentTurn = CellPiece.X;
            State = MatchState.Playing;
        }

        public int GetPlayerMadeMovesCount(CellPiece playerPiece = CellPiece.X)
        {
            int count = 0;
            for (int i = _presetMovesCount; i < MoveHistory.Count; i++)
            {
                if (MoveHistory[i].piece == playerPiece && !MoveHistory[i].isBonusTwin)
                    count++;
            }
            return count;
        }

        public bool IsValidCell(int r, int c) => r >= 0 && r < BoardSize && c >= 0 && c < BoardSize;
        public bool IsCellFrozen(int r, int c) => IsValidCell(r, c) && FrozenTurns[r, c] > 0;

        public bool IsFrozenFor(int r, int c, CellPiece piece)
            => FrozenTurns[r, c] > 0 && (FrozenFor[r, c] == CellPiece.Empty || FrozenFor[r, c] == piece);

        /// <summary>Freezes an empty cell for one side only (the other side may still play it).</summary>
        public bool FreezeCellFor(int r, int c, int turns, CellPiece blocked)
        {
            if (State != MatchState.Playing || !IsValidCell(r, c) || Board[r, c] != CellPiece.Empty) return false;
            FrozenTurns[r, c] = turns;
            FrozenFor[r, c] = blocked;
            return true;
        }
        public bool IsRockObstacle(int r, int c) => IsValidCell(r, c) && SpecialTiles[r, c] == SpecialTileType.RockObstacle;

        public bool IsPieceAboutToVanish(int r, int c)
        {
            if (VariantRule != XOVariantRule.Infinite3x3 || !IsValidCell(r, c)) return false;
            CellPiece p = Board[r, c];
            if (p == CellPiece.X && _activeQueueX.Count >= 3)
                return _activeQueueX[0].x == r && _activeQueueX[0].y == c;
            if (p == CellPiece.O && _activeQueueO.Count >= 3)
                return _activeQueueO[0].x == r && _activeQueueO[0].y == c;
            return false;
        }

        public int GetGravityLandingRow(int col)
        {
            if (col < 0 || col >= BoardSize) return -1;
            for (int r = BoardSize - 1; r >= 0; r--)
            {
                if (Board[r, col] != CellPiece.Empty) continue;
                if (SpecialTiles[r, col] == SpecialTileType.RockObstacle) continue;
                if (IsFrozenFor(r, col, CurrentTurn)) return -1;
                return r;
            }
            return -1;
        }

        public bool CanPlace(int r, int c) => CanPlaceForPiece(r, c, CurrentTurn);

        public bool HasAnyLegalMove()
        {
            if (State != MatchState.Playing) return false;
            if (VariantRule == XOVariantRule.GravityDrop)
            {
                for (int c = 0; c < BoardSize; c++)
                    if (GetGravityLandingRow(c) >= 0) return true;
                return false;
            }

            for (int r = 0; r < BoardSize; r++)
                for (int c = 0; c < BoardSize; c++)
                    if (CanPlace(r, c)) return true;
            return false;
        }

        public void PassTurn()
        {
            if (State != MatchState.Playing) return;
            TickDownFrozenCells();
            CurrentTurn = (CurrentTurn == CellPiece.X) ? CellPiece.O : CellPiece.X;
        }

        /// <summary>Forces the active turn piece (used for multi-action boss equipment like Thunder Hammer).</summary>
        public void ForceCurrentTurn(CellPiece turn) => CurrentTurn = turn;

        public bool CanPlaceForPiece(int r, int c, CellPiece mover)
        {
            if (State != MatchState.Playing || !IsValidCell(r, c) || IsFrozenFor(r, c, mover)
                || (SpecialTiles[r, c] == SpecialTileType.RockObstacle && !CanSiegeRam(mover)))
                return false;

            if (Board[r, c] == CellPiece.Empty) return true;

            if (VariantRule == XOVariantRule.GobbletStack && mover != CellPiece.Empty)
            {
                CellPiece opponent = (mover == CellPiece.X) ? CellPiece.O : CellPiece.X;
                int stock = (mover == CellPiece.X) ? GobbleStockX : GobbleStockO;
                if (Board[r, c] == opponent && PieceSizes[r, c] < 3 && stock > 0)
                    return true;
            }

            return false;
        }

        public PlaceResult TryPlace(int r, int c)
        {
            if (VariantRule == XOVariantRule.GravityDrop)
            {
                int landingRow = GetGravityLandingRow(c);
                if (landingRow < 0) return PlaceResult.Rejected;
                r = landingRow;
            }

            CellPiece placed = CurrentTurn;
            CellPiece opponent = (placed == CellPiece.X) ? CellPiece.O : CellPiece.X;
            if (!CanPlaceForPiece(r, c, placed)) return PlaceResult.Rejected;

            var undo = new MoveUndoInfo
            {
                consumedTile = SpecialTiles[r, c],
                winLinesXBefore = CompletedWinLinesX.Count,
                winLinesOBefore = CompletedWinLinesO.Count
            };

            CellPiece gobbledPiece = CellPiece.Empty;
            int gobbledPrevSize = 0;
            int newPieceSize = 1;
            if (VariantRule == XOVariantRule.GobbletStack && Board[r, c] == opponent)
            {
                gobbledPiece = opponent;
                gobbledPrevSize = XOMath.Max(1, PieceSizes[r, c]);
                newPieceSize = XOMath.Min(3, gobbledPrevSize + 1);
                if (placed == CellPiece.X) GobbleStockX--;
                else GobbleStockO--;
            }

            long atkScore = EvaluatePoint(r, c, placed);
            long defScore = EvaluatePoint(r, c, opponent);

            TickDownFrozenCells(undo.tickedFrozen);
            if (BossEquipmentSilencedPlies > 0) BossEquipmentSilencedPlies--;

            SpecialTileType triggeredSpecial = SpecialTileType.None;
            if (SpecialTiles[r, c] != SpecialTileType.None && SpecialTiles[r, c] != SpecialTileType.RockObstacle)
            {
                triggeredSpecial = SpecialTiles[r, c];
                SpecialTiles[r, c] = SpecialTileType.None;
            }

            CaroRelicType? triggeredRelic = null;
            XOCellPos secondaryCell = XOCellPos.Invalid;
            bool bossCoreShattered = false;

            bool rockShattered = false;
            if (SpecialTiles[r, c] == SpecialTileType.RockObstacle && placed == CellPiece.X)
            {
                SpecialTiles[r, c] = SpecialTileType.None;
                ActiveRunState.SiegeRamUses++;
                rockShattered = true;
                triggeredRelic = CaroRelicType.SiegeRam;
            }

            XOCellPos vanishedCell = PopVanishedInfinitePiece(placed);
            Board[r, c] = placed;
            PieceSizes[r, c] = newPieceSize;
            GetQueue(placed).Add(new XOCellPos(r, c));
            MoveHistory.Add(new MoveRecord(r, c, placed, vanishedCell.x, vanishedCell.y, gobbledPiece, gobbledPrevSize, isBonusTwin: false, undo: undo));

            if (triggeredSpecial == SpecialTileType.HiddenMine)
                XOSpecialTileSystem.ExecuteMineBlastAround(this, _rng, r, c, undo.blasted);

            XOCellPos twinPos = (triggeredSpecial == SpecialTileType.WarpPortal)
                ? XOSpecialTileSystem.ExecuteWarpPortalClone(this, _rng, r, c, placed)
                : XOCellPos.Invalid;

            string callout = null;
            int bonusCoins = 0;
            List<XOCellPos> finalWinLine = null;
            bool completedNewWinLine = false;
            bool blockedStrictFive = false;

            bool wonHere = EvaluateWinOutcome(r, c, placed, ref finalWinLine, ref completedNewWinLine, ref blockedStrictFive, ref callout, ref bonusCoins);
            if (!wonHere && twinPos.IsValid)
            {
                bool unusedBlocked = false;
                wonHere = EvaluateWinOutcome(twinPos.x, twinPos.y, placed, ref finalWinLine, ref completedNewWinLine, ref unusedBlocked, ref callout, ref bonusCoins);
            }

            // Rule-Bender Relic: Phantom Bridge manifests 1 single-gap X stone once/match to complete a winning line!
            if (!wonHere && IsTowerClimb && placed == CellPiece.X && TryTriggerPhantomBridge(r, c, out XOCellPos phantomCell))
            {
                bool unusedBlocked = false;
                wonHere = EvaluateWinOutcome(phantomCell.x, phantomCell.y, placed, ref finalWinLine, ref completedNewWinLine, ref unusedBlocked, ref callout, ref bonusCoins);
                triggeredRelic = CaroRelicType.PhantomBridge;
                secondaryCell = phantomCell;
                callout = "PHANTOM BRIDGE! GAP MANIFESTED!";
                bonusCoins += 20;
            }

            if (wonHere && !IsTower2Combat)
            {
                State = (placed == CellPiece.X) ? MatchState.XWon : MatchState.OWon;
                return new PlaceResult(
                    placed: true, landingCell: new XOCellPos(r, c), placedPiece: placed, newPieceSize: newPieceSize,
                    gobbledPrevPiece: gobbledPiece, gobbledPrevSize: gobbledPrevSize, triggeredSpecial: triggeredSpecial,
                    tacticalCallout: callout, calloutBonusCoins: bonusCoins, vanishedCell: vanishedCell,
                    twinCell: twinPos, blastedPieces: undo.blasted, winningLine: finalWinLine,
                    completedNewWinLine: completedNewWinLine, strictBlockedFive: blockedStrictFive,
                    grantedExtraTurn: false, resultState: State,
                    triggeredRelic: triggeredRelic, secondaryCell: secondaryCell, bossCoreShattered: false);
            }

            EvaluateTacticalCallout(gobbledPiece, newPieceSize, blockedStrictFive, defScore, atkScore, ref callout, ref bonusCoins);
            ApplyPlayerRelicsOnPlace(r, c, placed, atkScore, defScore, triggeredSpecial, undo.blasted, ref callout, ref bonusCoins, ref triggeredRelic, ref secondaryCell);
            if (rockShattered && callout == null) callout = "SIEGE RAM! ROCK SHATTERED";

            // Boss Core Weakpoint (Caro x Go): surround the glowing Boss Core on 3+ orthogonal sides to shatter it!
            if (IsTowerClimb && placed == CellPiece.X && BossCoreCell.IsValid && Board[BossCoreCell.x, BossCoreCell.y] == CellPiece.O)
            {
                if (CountOrthogonalNeighbors(BossCoreCell.x, BossCoreCell.y, CellPiece.X) >= 3)
                {
                    XOCellPos corePos = BossCoreCell;
                    ClearCellInternal(corePos.x, corePos.y);
                    BossCoreCell = XOCellPos.Invalid;
                    BossCoreShattered = true;
                    BossStunnedTurns = 1;
                    BossEquipmentSilencedPlies = 4;
                    ClearBossIntent();
                    bossCoreShattered = true;
                    secondaryCell = corePos;
                    bonusCoins += 35;
                    callout = "BOSS CORE SHATTERED! STUNNED +1 TURN!";
                }
            }

            bool grantedExtraTurn = false;
            if (CountPlaceableEmptyCells() == 0 && !AnyGobbleAvailable())
            {
                State = MatchState.Draw;
            }
            else if (bossCoreShattered)
            {
                CurrentTurn = CellPiece.X;
                grantedExtraTurn = true;
            }
            else if (triggeredSpecial == SpecialTileType.ExtraTurnLightning)
            {
                grantedExtraTurn = true;
            }
            else if (IsTowerClimb && placed == CellPiece.X && TryCheckTwinThreat(r, c))
            {
                callout = "TWIN THREAT RELIC! +1 EXTRA TURN";
                bonusCoins += 15;
                CurrentTurn = CellPiece.X;
                grantedExtraTurn = true;
                triggeredRelic = CaroRelicType.TwinThreat;
            }
            else if (IsTowerClimb && placed == CellPiece.X && TryCheckCounterstrike(defScore))
            {
                callout = "COUNTERSTRIKE! +1 EXTRA TURN";
                bonusCoins += 15;
                CurrentTurn = CellPiece.X;
                grantedExtraTurn = true;
                triggeredRelic = CaroRelicType.Counterstrike;
            }
            else if (IsTowerClimb && placed == CellPiece.X && TryCheckOpeningGambit())
            {
                callout = "OPENING GAMBIT! +1 EXTRA TURN";
                CurrentTurn = CellPiece.X;
                grantedExtraTurn = true;
                triggeredRelic = CaroRelicType.OpeningGambit;
            }
            else if (IsTowerClimb && placed == CellPiece.X && TryCheckGlassCannon())
            {
                callout = "GLASS CANNON! +1 EXTRA TURN";
                CurrentTurn = CellPiece.X;
                grantedExtraTurn = true;
                triggeredRelic = CaroRelicType.GlassCannon;
            }
            else
            {
                CurrentTurn = opponent;
            }

            return new PlaceResult(
                placed: true, landingCell: new XOCellPos(r, c), placedPiece: placed, newPieceSize: newPieceSize,
                gobbledPrevPiece: gobbledPiece, gobbledPrevSize: gobbledPrevSize, triggeredSpecial: triggeredSpecial,
                tacticalCallout: callout, calloutBonusCoins: bonusCoins, vanishedCell: vanishedCell,
                twinCell: twinPos, blastedPieces: undo.blasted, winningLine: finalWinLine,
                completedNewWinLine: completedNewWinLine, strictBlockedFive: blockedStrictFive,
                grantedExtraTurn: grantedExtraTurn, resultState: State,
                triggeredRelic: triggeredRelic, secondaryCell: secondaryCell, bossCoreShattered: bossCoreShattered);
        }

        public bool PlacePiece(int r, int c, out SpecialTileType triggeredSpecial, out string tacticalCallout, out int calloutBonusCoins)
        {
            PlaceResult res = TryPlace(r, c);
            triggeredSpecial = res.TriggeredSpecial;
            tacticalCallout = res.TacticalCallout;
            calloutBonusCoins = res.CalloutBonusCoins;
            return res.Placed;
        }

        public bool PlacePiece(int r, int c) => TryPlace(r, c).Placed;

        private bool EvaluateWinOutcome(
            int r,
            int c,
            CellPiece placed,
            ref List<XOCellPos> finalWinLine,
            ref bool completedNewWinLine,
            ref bool blockedStrictFive,
            ref string callout,
            ref int bonusCoins)
        {
            if (!CheckWinFromCell(r, c, placed, out List<XOCellPos> winLine, out bool blocked))
            {
                blockedStrictFive |= blocked;
                return false;
            }

            if (!RegisterWinLineIfValid(winLine, placed, out bool won)) return false;

            completedNewWinLine = true;
            finalWinLine = winLine;
            if (won) return true;

            callout = $"1ST FIVE LOCKED! (1/{RequiredWinLines})";
            bonusCoins = 25;
            return false;
        }

        private void EvaluateTacticalCallout(
            CellPiece gobbledPiece,
            int newPieceSize,
            bool blockedStrictFive,
            long defScore,
            long atkScore,
            ref string callout,
            ref int bonusCoins)
        {
            if (gobbledPiece != CellPiece.Empty)
            {
                callout = $"GOBBLED ENEMY! (LV.{newPieceSize})";
                bonusCoins = 12;
            }
            else if (blockedStrictFive)
            {
                callout = "BLOCKED BOTH ENDS! (NO WIN)";
                bonusCoins = 5;
            }
            else if (defScore >= 14000)
            {
                callout = "CRITICAL BLOCK!";
                bonusCoins = 10;
            }
            else if (atkScore >= 35000)
            {
                callout = "DOUBLE THREAT FORK!";
                bonusCoins = 15;
            }
            else if (atkScore >= 20000 && WinLength >= 4)
            {
                callout = (WinLength == 4) ? "THREE IN A ROW!" : "FOUR IN A ROW!";
                bonusCoins = 8;
            }
        }

        private void ApplyPlayerRelicsOnPlace(
            int r,
            int c,
            CellPiece placed,
            long atkScore,
            long defScore,
            SpecialTileType triggeredSpecial,
            List<BlastedPiece> blastedList,
            ref string callout,
            ref int bonusCoins,
            ref CaroRelicType? triggeredRelic,
            ref XOCellPos secondaryCell)
        {
            if (placed != CellPiece.X || !IsTowerClimb) return;

            int playerMoves = GetPlayerMadeMovesCount();
            if (HasRelic(CaroRelicType.AlchemistStone) && playerMoves > 0 && playerMoves % 4 == 0)
            {
                int reward = ActiveRunState.IsMirroredByPrism(CaroRelicType.AlchemistStone, IsTowerClimb) ? 20 : 10;
                SpecialTiles[r, c] = SpecialTileType.GoldBonus;
                callout = $"ALCHEMIST CORE! +{reward} COINS";
                bonusCoins += reward;
                triggeredRelic = CaroRelicType.AlchemistStone;
            }

            if (HasRelic(CaroRelicType.KnightStep))
            {
                for (int m = 0; m < MoveHistory.Count - 1; m++)
                {
                    if (MoveHistory[m].piece != CellPiece.X) continue;
                    int drow = XOMath.Abs(r - MoveHistory[m].row);
                    int dcol = XOMath.Abs(c - MoveHistory[m].col);
                    if ((drow == 1 && dcol == 2) || (drow == 2 && dcol == 1))
                    {
                        int reward = ActiveRunState.IsMirroredByPrism(CaroRelicType.KnightStep, IsTowerClimb) ? 20 : 10;
                        callout = string.IsNullOrEmpty(callout)
                            ? $"DRAGON EDGE! +{reward} COINS"
                            : $"{callout} + DRAGON EDGE!";
                        bonusCoins += reward;
                        triggeredRelic = CaroRelicType.KnightStep;
                        break;
                    }
                }
            }

            // Rule-Bender Relic: Domino Gauntlet knocks an adjacent Boss stone 1 square backward!
            int dominoMax = ActiveRunState.GetRelicMaxCharges(CaroRelicType.DominoGauntlet, IsTowerClimb);
            if (HasRelic(CaroRelicType.DominoGauntlet) && ActiveRunState.DominoGauntletUses < dominoMax)
            {
                int[] drs = { -1, 1, 0, 0 };
                int[] dcs = { 0, 0, -1, 1 };
                for (int dir = 0; dir < 4; dir++)
                {
                    int nr = r + drs[dir], nc = c + dcs[dir];
                    int br = nr + drs[dir], bc = nc + dcs[dir];
                    if (!IsValidCell(nr, nc) || Board[nr, nc] != CellPiece.O || IsBossCoreCell(nr, nc)) continue;
                    if (!IsValidCell(br, bc) || Board[br, bc] != CellPiece.Empty) continue;
                    if (SpecialTiles[br, bc] == SpecialTileType.RockObstacle || IsFrozenFor(br, bc, CellPiece.O)) continue;

                    int pushedSize = XOMath.Max(1, PieceSizes[nr, nc]);
                    ClearCellInternal(nr, nc);
                    Board[br, bc] = CellPiece.O;
                    PieceSizes[br, bc] = pushedSize;
                    GetQueue(CellPiece.O).Add(new XOCellPos(br, bc));
                    ActiveRunState.DominoGauntletUses++;
                    triggeredRelic = CaroRelicType.DominoGauntlet;
                    secondaryCell = new XOCellPos(br, bc);

                    if (SpecialTiles[br, bc] == SpecialTileType.HiddenMine)
                    {
                        SpecialTiles[br, bc] = SpecialTileType.None;
                        XOSpecialTileSystem.ExecuteMineBlastAround(this, _rng, br, bc, blastedList);
                        callout = "DOMINO KNOCKBACK INTO MINE!";
                        bonusCoins += 15;
                    }
                    else
                    {
                        callout = "DOMINO GAUNTLET! PUSHED BOSS!";
                    }
                    break;
                }
            }

            // 3/3 Attack Set Bonus: Fury Chain - forming a fork blasts 1 adjacent non-Core Boss stone (1/match).
            if (XORelicArchetypes.HasSet(HasRelic, RelicArchetype.Attack)
                && !ActiveRunState.FuryChainTriggeredThisMatch && atkScore >= 35000)
            {
                for (int dr = -1; dr <= 1; dr++)
                {
                    bool blasted = false;
                    for (int dc = -1; dc <= 1; dc++)
                    {
                        if (dr == 0 && dc == 0) continue;
                        int nr = r + dr, nc = c + dc;
                        if (IsValidCell(nr, nc) && Board[nr, nc] == CellPiece.O && !IsBossCoreCell(nr, nc))
                        {
                            ClearCellInternal(nr, nc);
                            ActiveRunState.FuryChainTriggeredThisMatch = true;
                            secondaryCell = new XOCellPos(nr, nc);
                            callout = "FURY CHAIN (3/3 ATK)! BLASTED BOSS!";
                            blasted = true;
                            break;
                        }
                    }
                    if (blasted) break;
                }
            }

            // 3/3 Defence Set Bonus: Bastion Counter - blocking a 4 freezes the Boss's top threat cell for O (1/match).
            if (XORelicArchetypes.HasSet(HasRelic, RelicArchetype.Defence)
                && !ActiveRunState.BastionCounterTriggeredThisMatch && defScore >= 22000)
            {
                List<XOCellPos> cands = GetCandidateCells(2);
                XOCellPos bestO = XOCellPos.Invalid;
                long bestScore = 0;
                foreach (XOCellPos cand in cands)
                {
                    if (!CanPlaceForPiece(cand.x, cand.y, CellPiece.O)) continue;
                    long s = EvaluatePoint(cand.x, cand.y, CellPiece.O);
                    if (s > bestScore) { bestScore = s; bestO = cand; }
                }
                if (bestO.IsValid)
                {
                    FreezeCellFor(bestO.x, bestO.y, 2, CellPiece.O);
                    ActiveRunState.BastionCounterTriggeredThisMatch = true;
                    secondaryCell = bestO;
                    callout = "BASTION COUNTER (3/3 DEF)! FROZE BOSS!";
                }
            }

            // 3/3 Terrain Set Bonus: Living Board - claiming any Special Tile spawns 1 fresh Gold or Lightning tile!
            if (XORelicArchetypes.HasSet(HasRelic, RelicArchetype.Terrain)
                && triggeredSpecial != SpecialTileType.None)
            {
                var open = new List<XOCellPos>();
                for (int nr = r - 3; nr <= r + 3; nr++)
                    for (int nc = c - 3; nc <= c + 3; nc++)
                        if (IsValidCell(nr, nc) && Board[nr, nc] == CellPiece.Empty && SpecialTiles[nr, nc] == SpecialTileType.None)
                            open.Add(new XOCellPos(nr, nc));
                if (open.Count > 0)
                {
                    XOCellPos pick = open[_rng.Range(0, open.Count)];
                    SpecialTiles[pick.x, pick.y] = (_rng.Range(0, 2) == 0)
                        ? SpecialTileType.GoldBonus
                        : SpecialTileType.ExtraTurnLightning;
                    secondaryCell = pick;
                    callout = string.IsNullOrEmpty(callout)
                        ? "LIVING BOARD (3/3)! FRESH TILE SPAWNED!"
                        : $"{callout} + LIVING BOARD!";
                }
            }
        }

        private bool TryTriggerPhantomBridge(int r, int c, out XOCellPos phantomCell)
        {
            phantomCell = XOCellPos.Invalid;
            int maxUses = ActiveRunState.GetRelicMaxCharges(CaroRelicType.PhantomBridge, IsTowerClimb);
            if (!HasRelic(CaroRelicType.PhantomBridge) || ActiveRunState.PhantomBridgeUses >= maxUses)
                return false;

            int need = WinLength;
            for (int d = 0; d < 4; d++)
            {
                int dr = XOWinDetector.DirRow[d];
                int dc = XOWinDetector.DirCol[d];

                for (int startOffset = -(need - 1); startOffset <= 0; startOffset++)
                {
                    int xCount = 0;
                    int gapCount = 0;
                    XOCellPos gapPos = XOCellPos.Invalid;
                    bool validWindow = true;

                    for (int k = 0; k < need; k++)
                    {
                        int cr = r + (startOffset + k) * dr;
                        int cc = c + (startOffset + k) * dc;
                        if (!IsValidCell(cr, cc)) { validWindow = false; break; }
                        if (Board[cr, cc] == CellPiece.X)
                        {
                            xCount++;
                        }
                        else if (Board[cr, cc] == CellPiece.Empty)
                        {
                            gapCount++;
                            gapPos = new XOCellPos(cr, cc);
                        }
                        else
                        {
                            validWindow = false;
                            break;
                        }
                    }

                    if (validWindow && xCount == need - 1 && gapCount == 1 && gapPos.IsValid)
                    {
                        PlaceBonusTwinInternal(gapPos.x, gapPos.y, CellPiece.X);
                        ActiveRunState.PhantomBridgeUses++;
                        phantomCell = gapPos;
                        return true;
                    }
                }
            }
            return false;
        }

        private int CountOrthogonalNeighbors(int r, int c, CellPiece target)
        {
            int count = 0;
            int[] drs = { -1, 1, 0, 0 };
            int[] dcs = { 0, 0, -1, 1 };
            for (int i = 0; i < 4; i++)
            {
                int nr = r + drs[i], nc = c + dcs[i];
                if (IsValidCell(nr, nc) && Board[nr, nc] == target) count++;
            }
            return count;
        }

        private XOCellPos PopVanishedInfinitePiece(CellPiece placed)
        {
            List<XOCellPos> activeQueue = GetQueue(placed);
            if (VariantRule != XOVariantRule.Infinite3x3 || activeQueue.Count < 3)
                return XOCellPos.Invalid;

            XOCellPos oldest = activeQueue[0];
            activeQueue.RemoveAt(0);
            if (Board[oldest.x, oldest.y] == placed)
            {
                Board[oldest.x, oldest.y] = CellPiece.Empty;
                PieceSizes[oldest.x, oldest.y] = 0;
                return oldest;
            }
            return XOCellPos.Invalid;
        }

        private List<XOCellPos> GetQueue(CellPiece piece) => (piece == CellPiece.X) ? _activeQueueX : _activeQueueO;

        internal void PlaceBonusTwinInternal(int r, int c, CellPiece piece)
        {
            var undo = new MoveUndoInfo
            {
                consumedTile = SpecialTiles[r, c],
                winLinesXBefore = CompletedWinLinesX.Count,
                winLinesOBefore = CompletedWinLinesO.Count
            };
            SpecialTiles[r, c] = SpecialTileType.None;
            Board[r, c] = piece;
            PieceSizes[r, c] = 1;
            MoveHistory.Add(new MoveRecord(r, c, piece, isBonusTwin: true, undo: undo));
        }

        internal void ClearCellInternal(int r, int c)
        {
            Board[r, c] = CellPiece.Empty;
            PieceSizes[r, c] = 0;
            RemoveFromQueuesInternal(new XOCellPos(r, c));
        }

        /// <summary>Clears scored Finisher/Shape stones in Tower 2.0 so play continues seamlessly on the board.</summary>
        internal void ClearLineCellsForTower2(IReadOnlyList<XOCellPos> cells)
        {
            if (cells == null) return;
            for (int i = 0; i < cells.Count; i++)
            {
                XOCellPos p = cells[i];
                if (IsValidCell(p.x, p.y) && !IsBossCoreCell(p.x, p.y))
                    ClearCellInternal(p.x, p.y);
            }
            CompletedWinLinesX.Clear();
            CompletedWinLinesO.Clear();
            WinningCells.Clear();
        }

        internal void RemoveFromQueuesInternal(XOCellPos pos)
        {
            _activeQueueX.Remove(pos);
            _activeQueueO.Remove(pos);
        }

        internal void TransferCellQueueOwnerInternal(XOCellPos pos, CellPiece newOwner)
        {
            _activeQueueX.Remove(pos);
            _activeQueueO.Remove(pos);
            GetQueue(newOwner).Add(pos);
        }

        internal void RemoveLastHistoryAtInternal(int r, int c)
        {
            for (int i = MoveHistory.Count - 1; i >= 0; i--)
            {
                if (MoveHistory[i].row == r && MoveHistory[i].col == c)
                {
                    MoveHistory.RemoveAt(i);
                    if (i < _presetMovesCount) _presetMovesCount--;
                    break;
                }
            }
        }

        internal void ReplaceLastHistoryOwnerInternal(int r, int c, CellPiece newOwner)
        {
            for (int i = MoveHistory.Count - 1; i >= 0; i--)
            {
                if (MoveHistory[i].row == r && MoveHistory[i].col == c)
                {
                    MoveHistory[i] = new MoveRecord(r, c, newOwner);
                    break;
                }
            }
        }

        internal void SetMatchStateInternal(MatchState state) => State = state;
        internal void IncrementCollapsedRingsInternal() => CollapsedRingsCount++;
        internal bool WouldWinImmediatelyInternal(int r, int c, CellPiece piece) => WouldWinImmediately(r, c, piece);
        internal bool HasRelicInternal(CaroRelicType type) => HasRelic(type);
        internal XORoguelikeRunState ActiveRunStateForTests => ActiveRunState;

        /// <summary>Called when a single-use relic is spent. Null = spend it from the active run (the game); tools can override.</summary>
        public Action<CaroRelicType> RelicConsumed { get; set; }

        internal void ConsumeRelicInternal(CaroRelicType type)
        {
            if (RelicConsumed != null) RelicConsumed(type);
            else ActiveRunState.ConsumeRelic(type);
        }

        private int CountPlaceableEmptyCells()
        {
            int count = 0;
            for (int r = 0; r < BoardSize; r++)
                for (int c = 0; c < BoardSize; c++)
                    if (Board[r, c] == CellPiece.Empty && SpecialTiles[r, c] != SpecialTileType.RockObstacle)
                        count++;
            return count;
        }

        public bool BombDestroyPiece(int r, int c, CellPiece targetPiece = CellPiece.O)
            => XOCaroSkillsAndRelics.BombDestroyPiece(this, r, c, targetPiece);

        public bool SwapOpponentPiece(int r, int c, CellPiece targetOpponent = CellPiece.O, CellPiece newOwner = CellPiece.X)
            => XOCaroSkillsAndRelics.SwapOpponentPiece(this, r, c, targetOpponent, newOwner);

        public bool FreezeEmptyCell(int r, int c, int turns = 3)
            => XOCaroSkillsAndRelics.FreezeEmptyCell(this, r, c, turns);

        public bool TryExecuteBotCounterFreeze(XOBotProfile bot, out XOCellPos frozenCell)
            => XOCaroSkillsAndRelics.TryExecuteBotCounterFreeze(this, bot, out frozenCell);

        public bool TryExecuteBotFlameBlade(out XOCellPos bombedCell)
            => XOCaroSkillsAndRelics.TryExecuteBotFlameBlade(this, out bombedCell);

        public bool TryExecuteBotThornArmor(out XOCellPos thornCell)
            => XOCaroSkillsAndRelics.TryExecuteBotThornArmor(this, out thornCell);

        public bool IsBotImmuneToSkill(BotEquipmentType equipment, string skillName)
            => XOCaroSkillsAndRelics.IsBotImmuneToSkill(equipment, skillName);

        public void ApplyCenterVoid(int radius = 1)
            => XOSpecialTileSystem.ApplyCenterVoid(this, radius);

        public bool TryCheckTwinThreat(int r, int c)
        {
            XORoguelikeRunState state = ActiveRunState;
            int maxUses = state.GetRelicMaxCharges(CaroRelicType.TwinThreat, IsTowerClimb);
            int turnCap = state.EffectiveExtraTurnCap(IsTowerClimb);
            if (!IsTowerClimb || !HasRelic(CaroRelicType.TwinThreat) || state.TwinThreatUses >= maxUses || state.RelicExtraTurnsThisMatch >= turnCap)
                return false;

            if (!XOWinDetector.IsOpenThreeAtCell(Board, BoardSize, r, c, CellPiece.X))
                return false;

            state.TwinThreatUses++;
            state.RelicExtraTurnsThisMatch++;
            return true;
        }

        /// <summary>Counterstrike relic: occupying a cell that would have given the boss a four (or a fork) grants one extra turn per match.</summary>
        public bool TryCheckCounterstrike(long defScore)
        {
            XORoguelikeRunState state = ActiveRunState;
            int maxUses = state.GetRelicMaxCharges(CaroRelicType.Counterstrike, IsTowerClimb);
            int turnCap = state.EffectiveExtraTurnCap(IsTowerClimb);
            if (!IsTowerClimb || !HasRelic(CaroRelicType.Counterstrike) || state.CounterstrikeUses >= maxUses || state.RelicExtraTurnsThisMatch >= turnCap)
                return false;
            if (defScore < 22000) return false;

            state.CounterstrikeUses++;
            state.RelicExtraTurnsThisMatch++;
            return true;
        }

        /// <summary>Which stone of the match Opening Gambit rewards (tunable; measured with BalanceSim).</summary>
        internal static int OpeningGambitStone = 3;
        /// <summary>Glass Cannon rewards every Nth stone (tunable; measured with BalanceSim).</summary>
        internal static int GlassCannonEvery = 12;

        /// <summary>Opening Gambit: your third stone each match grants an extra turn (stone 1 measured +19 points, stone 3 about +8).</summary>
        public bool TryCheckOpeningGambit()
        {
            XORoguelikeRunState state = ActiveRunState;
            int maxUses = state.GetRelicMaxCharges(CaroRelicType.OpeningGambit, IsTowerClimb);
            int turnCap = state.EffectiveExtraTurnCap(IsTowerClimb);
            if (!IsTowerClimb || !HasRelic(CaroRelicType.OpeningGambit) || state.OpeningGambitUses >= maxUses || state.RelicExtraTurnsThisMatch >= turnCap) return false;
            int stones = 0;
            for (int i = _presetMovesCount; i < MoveHistory.Count; i++)
                if (MoveHistory[i].piece == CellPiece.X) stones++;
            bool matchStone = (stones == OpeningGambitStone)
                || (maxUses > 1 && state.OpeningGambitUses == 1 && stones == OpeningGambitStone + 3);
            if (!matchStone) return false;
            state.OpeningGambitUses++;
            state.RelicExtraTurnsThisMatch++;
            return true;
        }

        /// <summary>Glass Cannon: every 12th stone (6th if mirrored) the player has placed grants an extra turn.</summary>
        public bool TryCheckGlassCannon()
        {
            XORoguelikeRunState state = ActiveRunState;
            int turnCap = state.EffectiveExtraTurnCap(IsTowerClimb);
            if (!IsTowerClimb || !HasRelic(CaroRelicType.GlassCannon) || state.RelicExtraTurnsThisMatch >= turnCap) return false;
            int stones = 0;
            for (int i = _presetMovesCount; i < MoveHistory.Count; i++)
                if (MoveHistory[i].piece == CellPiece.X) stones++;
            int cadence = state.IsMirroredByPrism(CaroRelicType.GlassCannon, IsTowerClimb) ? XOMath.Max(4, GlassCannonEvery / 2) : GlassCannonEvery;
            if (stones <= 0 || stones % cadence != 0) return false;
            state.RelicExtraTurnsThisMatch++;
            return true;
        }

        /// <summary>
        /// Red Talisman (single use): when the boss has just won, erase its winning line, freeze those cells for 2 ticks and hand the turn back.
        /// The relic is only spent when the line was actually erased.
        /// </summary>
        public bool TryExecuteRedTalisman(out List<XOCellPos> erased)
        {
            erased = new List<XOCellPos>();
            if (State != MatchState.OWon || !IsTowerClimb || !HasRelic(CaroRelicType.RedTalisman)) return false;

            List<XOCellPos> line = CompletedWinLinesO.Count > 0 ? CompletedWinLinesO[CompletedWinLinesO.Count - 1] : WinningCells;
            if (line == null || line.Count == 0) return false;
            var cells = new List<XOCellPos>(line);

            State = MatchState.Playing;
            foreach (XOCellPos c in cells)
            {
                if (Board[c.x, c.y] != CellPiece.O) continue;
                if (!XOCaroSkillsAndRelics.BombDestroyPiece(this, c.x, c.y, CellPiece.O)) continue;
                FrozenTurns[c.x, c.y] = 2;
                FrozenFor[c.x, c.y] = CellPiece.Empty;
                erased.Add(c);
            }

            if (erased.Count == 0)
            {
                State = MatchState.OWon;
                return false;
            }

            if (CompletedWinLinesO.Count > 0) CompletedWinLinesO.RemoveAt(CompletedWinLinesO.Count - 1);
            RebuildWinningCells();
            CurrentTurn = CellPiece.X;
            ConsumeRelicInternal(CaroRelicType.RedTalisman);
            return true;
        }

        /// <summary>Siege Ram: the player may place on a Rock obstacle once per match (or more with Slot Order relics).</summary>
        private bool CanSiegeRam(CellPiece mover)
            => mover == CellPiece.X && IsTowerClimb && HasRelic(CaroRelicType.SiegeRam)
               && ActiveRunState.SiegeRamUses < ActiveRunState.GetRelicMaxCharges(CaroRelicType.SiegeRam, IsTowerClimb);

        public bool TryExecuteGuardianAegis(out XOCellPos frozenCell)
            => XOCaroSkillsAndRelics.TryExecuteGuardianAegis(this, ActiveRunState, HasRelic(CaroRelicType.GuardianAegis), out frozenCell);

        public bool TryExecuteShatterHammer(int r, int c, out XOCellPos shatteredCell)
            => XOCaroSkillsAndRelics.TryExecuteShatterHammer(this, ActiveRunState, HasRelic(CaroRelicType.ShatterHammer), r, c, out shatteredCell);

        private void TickDownFrozenCells(List<XOCellPos> ticked = null)
        {
            for (int r = 0; r < BoardSize; r++)
            {
                for (int c = 0; c < BoardSize; c++)
                {
                    if (FrozenTurns[r, c] > 0)
                    {
                        FrozenTurns[r, c]--;
                        ticked?.Add(new XOCellPos(r, c));
                    }
                }
            }
        }

        public MoveRecord? GetLastMove()
            => MoveHistory.Count == 0 ? (MoveRecord?)null : MoveHistory[MoveHistory.Count - 1];

        public bool IsWinningLineDiagonal() => XOWinDetector.IsWinningLineDiagonal(WinningCells);
        public bool HasUndoablePlayerMove() => MoveHistory.Count > _presetMovesCount;

        public bool HasUndoablePlayerMove(GameMode mode, CellPiece humanPiece = CellPiece.X)
        {
            if (MoveHistory.Count <= _presetMovesCount) return false;
            if (mode == GameMode.TwoPlayerLocal) return true;
            return HasMoveSincePreset(humanPiece);
        }

        private bool HasMoveSincePreset(CellPiece piece)
        {
            for (int i = _presetMovesCount; i < MoveHistory.Count; i++)
            {
                if (MoveHistory[i].piece == piece) return true;
            }
            return false;
        }

        public bool UndoMove(GameMode mode, CellPiece humanPiece = CellPiece.X)
        {
            if (MoveHistory.Count <= _presetMovesCount) return false;

            if (mode == GameMode.VsAI || mode == GameMode.PuzzleStage || mode == GameMode.TowerClimb || mode == GameMode.Tower2)
            {
                // Never erase AI's opening move when AI went first as X and human (O) has not moved yet.
                if (!HasMoveSincePreset(humanPiece)) return false;
                State = MatchState.Playing;
                while (MoveHistory.Count > _presetMovesCount && MoveHistory[MoveHistory.Count - 1].piece != humanPiece)
                    PopLogicalMove();
                if (MoveHistory.Count > _presetMovesCount && MoveHistory[MoveHistory.Count - 1].piece == humanPiece)
                    PopLogicalMove();
                CurrentTurn = humanPiece;
            }
            else
            {
                State = MatchState.Playing;
                MoveRecord popped = PopLogicalMove();
                CurrentTurn = popped.piece;
            }

            RebuildWinningCells();
            return true;
        }

        public bool ReviveFromAILoss(out XOCellPos criticalBlockCell, CellPiece aiPiece = CellPiece.O)
        {
            criticalBlockCell = XOCellPos.Invalid;
            if (MoveHistory.Count <= _presetMovesCount) return false;

            MoveRecord lastMove = MoveHistory[MoveHistory.Count - 1];
            if (lastMove.piece != aiPiece) return false;
            criticalBlockCell = new XOCellPos(lastMove.row, lastMove.col);

            PopLogicalMove();
            RebuildWinningCells();
            State = MatchState.Playing;
            CurrentTurn = (aiPiece == CellPiece.X) ? CellPiece.O : CellPiece.X;
            return true;
        }

        public bool IncinerateLastWinningPiece(out XOCellPos tilePos, int freezeTurns = 2)
        {
            tilePos = XOCellPos.Invalid;
            if (MoveHistory.Count <= _presetMovesCount) return false;

            MoveRecord lastMove = MoveHistory[MoveHistory.Count - 1];
            tilePos = new XOCellPos(lastMove.row, lastMove.col);

            PopLogicalMove();
            if (freezeTurns > 0 && IsValidCell(lastMove.row, lastMove.col))
            {
                FrozenTurns[lastMove.row, lastMove.col] = freezeTurns;
                FrozenFor[lastMove.row, lastMove.col] = CellPiece.Empty;
            }

            RebuildWinningCells();
            State = MatchState.Playing;
            CurrentTurn = CellPiece.X;
            return true;
        }

        private MoveRecord PopSingleMove()
        {
            int lastIdx = MoveHistory.Count - 1;
            MoveRecord rec = MoveHistory[lastIdx];
            MoveHistory.RemoveAt(lastIdx);

            List<XOCellPos> queue = GetQueue(rec.piece);
            queue.Remove(new XOCellPos(rec.row, rec.col));

            if (rec.gobbledPiece != CellPiece.Empty)
            {
                Board[rec.row, rec.col] = rec.gobbledPiece;
                PieceSizes[rec.row, rec.col] = XOMath.Max(1, rec.gobbledPrevSize);
                if (rec.piece == CellPiece.X) GobbleStockX++;
                else GobbleStockO++;
            }
            else
            {
                Board[rec.row, rec.col] = CellPiece.Empty;
                PieceSizes[rec.row, rec.col] = 0;
            }

            if (rec.vanishedRow >= 0 && rec.vanishedCol >= 0 && IsValidCell(rec.vanishedRow, rec.vanishedCol))
            {
                Board[rec.vanishedRow, rec.vanishedCol] = rec.piece;
                PieceSizes[rec.vanishedRow, rec.vanishedCol] = 1;
                queue.Insert(0, new XOCellPos(rec.vanishedRow, rec.vanishedCol));
            }

            MoveUndoInfo info = rec.undo;
            if (info != null)
            {
                if (IsValidCell(rec.row, rec.col)) SpecialTiles[rec.row, rec.col] = info.consumedTile;
                foreach (XOCellPos cell in info.tickedFrozen) FrozenTurns[cell.x, cell.y]++;

                foreach (BlastedPiece b in info.blasted)
                {
                    Board[b.row, b.col] = b.piece;
                    PieceSizes[b.row, b.col] = b.size;
                    GetQueue(b.piece).Add(new XOCellPos(b.row, b.col));
                }

                if (CompletedWinLinesX.Count > info.winLinesXBefore)
                    CompletedWinLinesX.RemoveRange(info.winLinesXBefore, CompletedWinLinesX.Count - info.winLinesXBefore);
                if (CompletedWinLinesO.Count > info.winLinesOBefore)
                    CompletedWinLinesO.RemoveRange(info.winLinesOBefore, CompletedWinLinesO.Count - info.winLinesOBefore);
            }

            return rec;
        }

        private MoveRecord PopLogicalMove()
        {
            MoveRecord rec = PopSingleMove();
            while (rec.isBonusTwin && MoveHistory.Count > _presetMovesCount)
                rec = PopSingleMove();
            return rec;
        }

        private void RebuildWinningCells()
        {
            WinningCells.Clear();
            foreach (var line in CompletedWinLinesX)
                foreach (var pt in line) if (!WinningCells.Contains(pt)) WinningCells.Add(pt);
            foreach (var line in CompletedWinLinesO)
                foreach (var pt in line) if (!WinningCells.Contains(pt)) WinningCells.Add(pt);
        }

        private bool AnyGobbleAvailable()
        {
            if (VariantRule != XOVariantRule.GobbletStack) return false;
            if (GobbleStockX <= 0 && GobbleStockO <= 0) return false;
            for (int r = 0; r < BoardSize; r++)
                for (int c = 0; c < BoardSize; c++)
                    if (Board[r, c] != CellPiece.Empty && (CanPlaceForPiece(r, c, CellPiece.X) || CanPlaceForPiece(r, c, CellPiece.O)))
                        return true;
            return false;
        }

        public bool CheckWinFromCell(int r, int c, CellPiece piece, out List<XOCellPos> winLine)
            => CheckWinFromCell(r, c, piece, out winLine, out _);

        public bool CheckWinFromCell(int r, int c, CellPiece piece, out List<XOCellPos> winLine, out bool blockedStrictFive)
            => XOWinDetector.CheckWinFromCell(
                Board, BoardSize, WinLength, VariantRule, IsTowerClimb, HasRelic(CaroRelicType.DiagonalPrism),
                r, c, piece, out winLine, out blockedStrictFive, HasRelic(CaroRelicType.TorusRing));

        public bool IsDistinctWinLine(List<XOCellPos> newLine, List<List<XOCellPos>> existingLines)
            => XOWinDetector.IsDistinctWinLine(newLine, existingLines);

        public bool RegisterWinLineIfValid(List<XOCellPos> winLine, CellPiece piece, out bool reachedTargetWins)
            => XOWinDetector.RegisterWinLineIfValid(
                winLine, piece, RequiredWinLines, CompletedWinLinesX, CompletedWinLinesO, WinningCells, out reachedTargetWins);

        public bool CollapseNextPerimeterRing(out List<XOCellPos> newlyCollapsed)
            => XOSpecialTileSystem.CollapseNextPerimeterRing(this, out newlyCollapsed);

        public bool ExecuteCosmicShift(out List<XOCellPos> affectedCells)
            => XOSpecialTileSystem.ExecuteCosmicShift(this, _rng, out affectedCells);

        public XOCellPos CalculateAIMove(CellPiece aiPiece, AIDifficulty difficulty, XOBotProfile botProfile = null)
        {
            XOCellPos baseline = XOHeuristicAI.CalculateAIMove(this, _rng, aiPiece, difficulty, botProfile, HasRelic(CaroRelicType.CrownOfOmni));
            if (IsTower2Combat && aiPiece == CellPiece.O)
                return XOTower2AI.RefineBossMove(this, ActiveRunState, _rng, aiPiece, difficulty, botProfile, baseline);
            return baseline;
        }

        public XOCellPos CalculateBestHint(CellPiece playerPiece, out string tacticalReason)
            => XOHeuristicAI.CalculateBestHint(this, playerPiece, out tacticalReason);

        /// <summary>
        /// Returns the first legal open cell scanning strictly top-to-bottom (row 0..N-1), left-to-right (col 0..N-1).
        /// Used when the player's turn timer expires so AFK auto-play does not play optimal hint moves.
        /// </summary>
        public XOCellPos FindFirstOpenCellTopLeft()
        {
            if (VariantRule == XOVariantRule.GravityDrop)
            {
                for (int c = 0; c < BoardSize; c++)
                {
                    int landR = GetGravityLandingRow(c);
                    if (landR >= 0 && CanPlaceForPiece(landR, c, CurrentTurn))
                        return new XOCellPos(landR, c);
                }
                return XOCellPos.Invalid;
            }

            for (int r = 0; r < BoardSize; r++)
            {
                for (int c = 0; c < BoardSize; c++)
                {
                    if (Board[r, c] == CellPiece.Empty && CanPlaceForPiece(r, c, CurrentTurn))
                        return new XOCellPos(r, c);
                }
            }

            // Fallback for GobbletStack if all empty squares are occupied and only gobble moves remain.
            for (int r = 0; r < BoardSize; r++)
            {
                for (int c = 0; c < BoardSize; c++)
                {
                    if (CanPlaceForPiece(r, c, CurrentTurn))
                        return new XOCellPos(r, c);
                }
            }

            return XOCellPos.Invalid;
        }

        private bool WouldWinImmediately(int r, int c, CellPiece piece)
        {
            if (!CanPlaceForPiece(r, c, piece)) return false;

            CellPiece prevOccupant = Board[r, c];
            XOCellPos tempVanished = XOCellPos.Invalid;
            List<XOCellPos> queue = GetQueue(piece);
            if (VariantRule == XOVariantRule.Infinite3x3 && queue.Count >= 3)
            {
                tempVanished = queue[0];
                if (Board[tempVanished.x, tempVanished.y] == piece)
                    Board[tempVanished.x, tempVanished.y] = CellPiece.Empty;
            }

            Board[r, c] = piece;
            bool createsLine = CheckWinFromCell(r, c, piece, out List<XOCellPos> winLine, out _);
            Board[r, c] = prevOccupant;

            if (tempVanished.IsValid) Board[tempVanished.x, tempVanished.y] = piece;
            if (!createsLine) return false;

            List<List<XOCellPos>> list = (piece == CellPiece.X) ? CompletedWinLinesX : CompletedWinLinesO;
            return list.Count >= RequiredWinLines - 1 && IsDistinctWinLine(winLine, list);
        }

        public List<XOCellPos> GetCandidateCells(int radius) => XOHeuristicAI.GetCandidateCells(this, radius);
        public long EvaluatePoint(int r, int c, CellPiece piece) => XOHeuristicAI.EvaluatePoint(this, r, c, piece);
    }
}

