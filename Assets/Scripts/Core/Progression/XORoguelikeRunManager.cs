using System.Collections.Generic;

namespace XOPlayable.Core
{
    /// <summary>
    /// Shared static convenience facade supporting BOTH Classic Tower 1.0 (<see cref="DefaultRun"/>)
    /// and Tower 2.0 Boss HP &amp; Shape Combos (<see cref="Tower2Run"/>) with isolated save slots.
    /// </summary>
    public static class XORoguelikeRunManager
    {
        public const int MaxLives = XORoguelikeRunState.MaxLives;
        public const int MaxRelicSlots = XORoguelikeRunState.MaxRelicSlots;

        public static XORoguelikeRunState DefaultRun { get; } = new XORoguelikeRunState(null, "XO_Rogue_", isTower2: false);
        public static XORoguelikeRunState Tower2Run { get; } = new XORoguelikeRunState(null, "XO_Tower2_", isTower2: true);

        /// <summary>Switches active facade target between Tower 1.0 (false) and Tower 2.0 (true).</summary>
        public static bool IsTower2Mode { get; set; }

        public static XORoguelikeRunState ActiveRun => IsTower2Mode ? Tower2Run : DefaultRun;

        public static TowerFloorBlind[] FloorBlinds => XORoguelikeCatalog.FloorBlinds;

        public static int CurrentRunSeed
        {
            get => ActiveRun.CurrentRunSeed;
            set => ActiveRun.CurrentRunSeed = value;
        }

        public static string FormattedSeed => ActiveRun.FormattedSeed;

        public static int Lives
        {
            get => ActiveRun.Lives;
            set => ActiveRun.Lives = value;
        }

        public static int PlayerHp
        {
            get => ActiveRun.PlayerHp;
            set => ActiveRun.PlayerHp = value;
        }

        public static int PlayerMaxHp => ActiveRun.PlayerMaxHp;

        public static int PlayerShield
        {
            get => ActiveRun.PlayerShield;
            set => ActiveRun.PlayerShield = value;
        }

        public static int BossHp
        {
            get => ActiveRun.BossHp;
            set => ActiveRun.BossHp = value;
        }

        public static int BossMaxHp
        {
            get => ActiveRun.BossMaxHp;
            set => ActiveRun.BossMaxHp = value;
        }

        public static int FreeRerollsAvailable
        {
            get => ActiveRun.FreeRerollsAvailable;
            set => ActiveRun.FreeRerollsAvailable = value;
        }

        public static string LastFloorGrade
        {
            get => ActiveRun.LastFloorGrade;
            set => ActiveRun.LastFloorGrade = value;
        }

        public static int CurrentFloor
        {
            get => ActiveRun.CurrentFloor;
            set => ActiveRun.CurrentFloor = value;
        }

        public static bool IsRunActive
        {
            get => ActiveRun.IsRunActive;
            set => ActiveRun.IsRunActive = value;
        }

        public static int RunTotalCoinsEarned
        {
            get => ActiveRun.RunTotalCoinsEarned;
            set => ActiveRun.RunTotalCoinsEarned = value;
        }

        public static List<CaroRelicType> EquippedRelics => ActiveRun.EquippedRelics;

        public static int PlayerMovesThisMatch
        {
            get => ActiveRun.PlayerMovesThisMatch;
            set => ActiveRun.PlayerMovesThisMatch = value;
        }

        public static bool TwinThreatTriggeredThisMatch
        {
            get => ActiveRun.TwinThreatTriggeredThisMatch;
            set => ActiveRun.TwinThreatTriggeredThisMatch = value;
        }

        public static bool GuardianAegisTriggeredThisMatch
        {
            get => ActiveRun.GuardianAegisTriggeredThisMatch;
            set => ActiveRun.GuardianAegisTriggeredThisMatch = value;
        }

        public static bool ShatterHammerTriggeredThisMatch
        {
            get => ActiveRun.ShatterHammerTriggeredThisMatch;
            set => ActiveRun.ShatterHammerTriggeredThisMatch = value;
        }

        public static bool PhoenixSigilTriggeredThisMatch
        {
            get => ActiveRun.PhoenixSigilTriggeredThisMatch;
            set => ActiveRun.PhoenixSigilTriggeredThisMatch = value;
        }

        public static CaroRelicType? DisabledRelicThisMatch
        {
            get => ActiveRun.DisabledRelicThisMatch;
            set => ActiveRun.DisabledRelicThisMatch = value;
        }

        public static int FreeUndosRemainingThisMatch
        {
            get => ActiveRun.FreeUndosRemainingThisMatch;
            set => ActiveRun.FreeUndosRemainingThisMatch = value;
        }

        public static bool IsTowerMatchActive
        {
            get => ActiveRun.IsTowerMatchActive;
            set => ActiveRun.IsTowerMatchActive = value;
        }

        public static int EmberGrowth => ActiveRun.EmberGrowth;

        public static bool IsRelicUsedThisMatch(CaroRelicType type)
        {
            XORoguelikeRunState run = ActiveRun;
            int cap = run.EffectiveExtraTurnCap(true);
            switch (type)
            {
                case CaroRelicType.TwinThreat:
                    return run.TwinThreatTriggeredThisMatch || run.RelicExtraTurnsThisMatch >= cap;
                case CaroRelicType.Counterstrike:
                    return run.CounterstrikeTriggeredThisMatch || run.RelicExtraTurnsThisMatch >= cap;
                case CaroRelicType.OpeningGambit:
                    return run.OpeningGambitTriggeredThisMatch || run.RelicExtraTurnsThisMatch >= cap;
                case CaroRelicType.GlassCannon:
                    return run.RelicExtraTurnsThisMatch >= cap;
                case CaroRelicType.GuardianAegis:
                    return run.GuardianAegisTriggeredThisMatch;
                case CaroRelicType.ShatterHammer:
                    return run.ShatterHammerTriggeredThisMatch;
                case CaroRelicType.VampireFang:
                    return run.PhoenixSigilTriggeredThisMatch;
                case CaroRelicType.SiegeRam:
                    return run.SiegeRamTriggeredThisMatch;
                case CaroRelicType.DominoGauntlet:
                    return run.DominoGauntletUses >= run.GetRelicMaxCharges(CaroRelicType.DominoGauntlet);
                case CaroRelicType.PhantomBridge:
                    return run.PhantomBridgeUses >= run.GetRelicMaxCharges(CaroRelicType.PhantomBridge);
                case CaroRelicType.ChronoPocket:
                    return run.FreeUndosRemainingThisMatch <= 0;
                default:
                    return false;
            }
        }

        public static CaroRelic GetRelicData(CaroRelicType type) => XORoguelikeCatalog.GetRelicData(type);
        public static TowerFloorBlind GetActiveBlind() => ActiveRun.GetActiveBlind();
        public static int GetMoveLimit(TowerFloorBlind blind, int currentCoins = 0) => ActiveRun.GetMoveLimit(blind, currentCoins);
        public static BossOmen GetActiveOmen() => ActiveRun.GetActiveOmen();
        public static bool TryUseSecondWind() => ActiveRun.TryUseSecondWind();
        public static bool ConsumeHeartWardNotice() => ActiveRun.ConsumeHeartWardNotice();
        public static int GetFloorReward(TowerFloorBlind blind) => ActiveRun.GetFloorReward(blind);
        public static int GetRelicPrice(CaroRelic relic) => ActiveRun.GetRelicPrice(relic);
        public static TowerFloorBlind PeekNextBlind(out BossOmen omen) => ActiveRun.PeekNextBlind(out omen);
        public static void StartNewRun(int? customSeed = null) => ActiveRun.StartNewRun(customSeed);
        public static void ResetMatchState() => ActiveRun.ResetMatchState();
        public static bool HasRelic(CaroRelicType type) => ActiveRun.HasRelic(type);
        public static bool EquipRelic(CaroRelicType type) => ActiveRun.EquipRelic(type);
        public static bool MoveRelicSlot(int fromIdx, int toIdx) => ActiveRun.MoveRelicSlot(fromIdx, toIdx);
        public static int GetRelicMaxCharges(CaroRelicType type) => ActiveRun.GetRelicMaxCharges(type);
        public static bool IsMirroredByPrism(CaroRelicType type) => ActiveRun.IsMirroredByPrism(type);
        public static bool SellRelic(CaroRelicType type, out int refundCoins) => ActiveRun.SellRelic(type, out refundCoins);
        public static bool LoseHeart() => ActiveRun.LoseHeart();
        public static void RestoreHeart() => ActiveRun.RestoreHeart();
        public static void HealPlayer(int amount) => ActiveRun.HealPlayer(amount);
        public static List<CaroRelic> GetRandomRelicDraft(int count = 3, int rerollCount = 0) => ActiveRun.GetRandomRelicDraft(count, rerollCount);
        public static int GetFloorSeed(int floor) => ActiveRun.GetFloorSeed(floor);
    }
}
