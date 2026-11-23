namespace XOPlayable.Core
{
    public enum CellPiece
    {
        Empty = 0,
        X = 1,
        O = 2
    }

    public enum XOVariantRule
    {
        ClassicCaro = 0,    // Standard 5-in-a-Row (10x10 or 15x15) with Gold/Lightning/Rock tiles
        Infinite3x3 = 1,    // 3x3 Bolt (3-in-a-Row): Max 3 pieces per side; placing 4th piece vanishes oldest piece!
        GravityDrop = 2,    // 8x8 Connect-4 Gravity (4-in-a-Row): Pieces drop to the lowest empty row in the clicked column!
        StrictCaro = 3,     // 10x10 Blocked-Ends Caro: Exact 5-in-a-row blocked on BOTH ends by enemy does NOT win!
        ChaosMinefield = 4, // 10x10 Minefield & Warp Chaos: Adds Mine tiles (blasts adjacent pieces) & Warp Portals (spawns Twin piece!)
        GobbletStack = 5    // 4x4 Gobblet XO: Each side can Gobble (eat) smaller enemy pieces (Lv.1 -> Lv.2 -> Lv.3)!
    }

    public enum SpecialTileType
    {
        None = 0,
        GoldBonus = 1,          // Grants +20 Coins when claimed
        ExtraTurnLightning = 2, // Grants an immediate Bonus Turn (both Player X and Bot O can claim!)
        RockObstacle = 3,       // Impassable rock obstacle on the board
        HiddenMine = 4,         // Chaos Variant: Blasts up to 2 adjacent pieces around this cell when stepped on!
        WarpPortal = 5          // Chaos Variant: Spawns a Bonus Twin piece on the linked Warp Portal tile!
    }

    public enum GameMode
    {
        VsAI = 0,
        TwoPlayerLocal = 1,
        PuzzleStage = 2,
        TowerClimb = 3,
        Tower2 = 4
    }

    public enum AIDifficulty
    {
        Easy = 0,
        Normal = 1,
        Hard = 2,
        Boss = 3    // Tower bosses only: search-based AI (VCF + 2-ply), strength scales with boss Elo
    }

    public enum MatchState
    {
        Playing = 0,
        XWon = 1,
        OWon = 2,
        Draw = 3
    }

    public enum BotEquipmentType
    {
        None = 0,
        MirrorAegis = 1,    // Immune to Bomb & Swap skills
        FrostStaff = 2,     // Freezes player's threatening open square for 3 turns
        ThunderHammer = 3,  // Triggers double turn every 5 turns
        ThornArmor = 4,     // Locks adjacent line with thorny obstacle when threatened
        FlameBlade = 5,     // Tactically bombs 1 player threat piece once per match
        OmniCrown = 6       // Supreme dual relic: Cryo Freeze + Double Turn
    }

    public enum BotCounterSkill
    {
        None = 0,
        TileHunter = 1,   // Prioritizes grabbing Gold & Lightning tiles
        CryoFreeze = 2,   // Can freeze 1 dangerous empty tile once per match
        WarlordStrike = 3 // Aggressively builds Double-3 & freezes/counters once per match
    }

    public enum CaroRelicRarity
    {
        Common,
        Uncommon,
        Rare,
        Legendary
    }

    public enum CaroRelicType
    {
        DiagonalPrism,
        TwinThreat,
        KnightStep,
        GuardianAegis,
        AlchemistStone,
        MinePlanter,
        ChronoPocket,
        BountyHunter,
        ShatterHammer,
        Telescope,
        VampireFang,
        CrownOfOmni,
        ThawCharm,      // Boss freezes on you last 1 turn instead of 3
        Counterstrike,  // Blocking a four / fork grants an extra turn (once per match)
        Hourglass,      // +6 hands
        RedTalisman,    // SINGLE USE: boss win -> its winning line is erased
        CrimsonWard,    // SINGLE USE: a lost floor costs no heart
        SecondWind,     // SINGLE USE: +10 hands when you run out
        FortuneScroll,  // SINGLE USE: next floor win pays triple coins
        OpeningGambit,  // first stone each match grants an extra turn
        GlassCannon,    // -8 hands, every 5th stone grants an extra turn
        CursedCoin,     // boss +150 Elo, rewards +50%
        FateDice,       // 3 gold tiles near the center each match
        Haggler,        // relics cost 20% less
        SiegeRam,       // once per match, place on a Rock and shatter it
        WarDrum,        // +2 hands per Attack relic owned
        BulwarkIdol,    // bosses -40 Elo per Defence relic owned
        MerchantCrown,  // +10% floor rewards per Economy relic owned
        CartographerEye,// +1 gold tile per Terrain relic owned
        EmberBrand,     // +1 hand per floor cleared since equipped (max 8); lost progress on a lost heart
        MirrorPrism,    // SLOT ORDER: copies the relic directly to its right
        OverclockCoil,  // SLOT ORDER: relic in Slot #1 triggers twice per match (+1 extra-turn cap)
        DominoGauntlet, // RULE-BENDER: once/match, pushes an adjacent Boss piece 1 cell backward
        TorusRing,      // RULE-BENDER: your X lines wrap around left <-> right board edges
        PhantomBridge,  // RULE-BENDER: once/match, 1-gap bridge (XX_XX / X_XXX) manifests a Phantom X to win
        BloodPact,      // HIGH-RISK PACT: both sides win with 4-in-a-row; +100% floor coins
        CrossSigil,     // SHAPE (+): 5 X in a '+' deals 90 DMG, grants +1 Extra Turn & clears the '+'
        XBladeCrest,    // SHAPE (X): 5 X in a diagonal 'X' deals 110 CRIT DMG, shatters 1 O & clears
        BastionSquare,  // SHAPE (2x2): 4 X in a 2x2 block grants +25 Shield, 35 DMG & clears
        EncircleRing    // SHAPE (Go): 4 X orthogonally surrounding an O devours it, 85 DMG & +12 HP
    }

    public enum BossIntentType
    {
        None = 0,
        FreezeCell = 1,
        FlameBomb = 2,
        ThornRock = 3
    }

    public enum BossBlindType
    {
        None = 0,
        TheApprentice = 1,
        ChaosMinefield = 2,
        TheNeedle = 3,
        TheVoid = 4,
        TheArm = 5,
        CollapsingArena = 6,
        StormColosseum = 7,
        TwinDragon = 8,
        FogOfWar = 9,
        OverlordApex = 10,
        GravityDrop = 11,
        GobbletStack = 12
    }
}

