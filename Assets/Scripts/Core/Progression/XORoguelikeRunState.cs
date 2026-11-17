using System;
using System.Collections.Generic;

namespace XOPlayable.Core
{
    /// <summary>
    /// Instance-based state container for one Roguelike Tower run and match flags.
    /// Allows XOCaroEngine and tests to operate without reading mutable global statics.
    /// </summary>
    public sealed class XORoguelikeRunState
    {
        public const int MaxLives = 1;
        public const int MaxRelicSlots = 4;

        private readonly IXOKeyValueStorage _storage;
        private readonly XORandomStream _rng = new XORandomStream();
        private List<CaroRelicType> _equippedRelics;

        public XORoguelikeRunState(IXOKeyValueStorage storage = null)
        {
            _storage = storage;
        }

        private int GetInt(string key, int def = 0)
            => _storage != null ? _storage.GetInt(key, def) : XOStorage.GetInt(key, def);

        private void SetInt(string key, int val)
        {
            if (_storage != null) _storage.SetInt(key, val);
            else XOStorage.SetInt(key, val);
        }

        private string GetString(string key, string def = "")
            => _storage != null ? _storage.GetString(key, def) : XOStorage.GetString(key, def);

        private void SetString(string key, string val)
        {
            if (_storage != null) _storage.SetString(key, val);
            else XOStorage.SetString(key, val);
        }

        private void SaveStorage()
        {
            if (_storage != null) _storage.Save();
            else XOStorage.Save();
        }

        public XORandomStream Random => _rng;

        public int CurrentRunSeed
        {
            get
            {
                int s = GetInt("XO_Rogue_RunSeed", 0);
                if (s == 0)
                {
                    s = _rng.Range(10000, 99999);
                    SetInt("XO_Rogue_RunSeed", s);
                    SaveStorage();
                }
                return s;
            }
            set
            {
                SetInt("XO_Rogue_RunSeed", value);
                SaveStorage();
            }
        }

        public string FormattedSeed => $"#{CurrentRunSeed}";

        public int Lives
        {
            get => GetInt("XO_Rogue_Lives", MaxLives);
            set => SetInt("XO_Rogue_Lives", XOMath.Clamp(value, 0, MaxLives));
        }

        public int CurrentFloor
        {
            get => GetInt("XO_Rogue_Floor", 1);
            set
            {
                int old = GetInt("XO_Rogue_Floor", 1);
                int next = XOMath.Clamp(value, 1, XORoguelikeCatalog.FloorCount);
                SetInt("XO_Rogue_Floor", next);
                // Ember Brand grows by one for every floor cleared while it is equipped.
                if (next == old + 1 && EquippedRelics.Contains(CaroRelicType.EmberBrand))
                    EmberGrowth = XOMath.Min(XORelicArchetypes.EmberMaxGrowth, EmberGrowth + 1);
            }
        }

        /// <summary>Ember Brand's accumulated hands. Reset when a Heart is lost or a new run starts.</summary>
        public int EmberGrowth
        {
            get => GetInt("XO_Rogue_Ember", 0);
            set => SetInt("XO_Rogue_Ember", XOMath.Clamp(value, 0, XORelicArchetypes.EmberMaxGrowth));
        }

        public bool IsRunActive
        {
            get => GetInt("XO_Rogue_Active", 0) == 1;
            set => SetInt("XO_Rogue_Active", value ? 1 : 0);
        }

        public int RunTotalCoinsEarned
        {
            get => GetInt("XO_Rogue_CoinsEarned", 0);
            set => SetInt("XO_Rogue_CoinsEarned", value);
        }

        public List<CaroRelicType> EquippedRelics
        {
            get
            {
                if (_equippedRelics == null) LoadEquippedRelics();
                return _equippedRelics;
            }
        }

        public int PlayerMovesThisMatch { get; set; }
        public bool TwinThreatTriggeredThisMatch { get; set; }
        public bool GuardianAegisTriggeredThisMatch { get; set; }
        public bool ShatterHammerTriggeredThisMatch { get; set; }
        public bool PhoenixSigilTriggeredThisMatch { get; set; }
        public bool CounterstrikeTriggeredThisMatch { get; set; }
        public bool OpeningGambitTriggeredThisMatch { get; set; }

        /// <summary>
        /// Extra turns from relics are worth +8 to +19 win-rate points each (BalanceSim), and three of them stacked won 89% of floors.
        /// All relic extra turns share this cap per match.
        /// </summary>
        public const int RelicExtraTurnCap = 2;
        public int RelicExtraTurnsThisMatch { get; set; }
        public bool SiegeRamTriggeredThisMatch { get; set; }
        public int BonusHandsThisMatch { get; set; }
        private bool _heartWardNotice;
        public CaroRelicType? DisabledRelicThisMatch { get; set; }
        public int FreeUndosRemainingThisMatch { get; set; }
        public bool IsTowerMatchActive { get; set; }

        private TowerFloorBlind _blindCache;
        private int _blindCacheFloor = -1;
        private int _blindCacheSeed;
        private int _blindCacheRelics;
        private BossOmen _omenCache;

        /// <summary>The floor's blind with this run's omen applied (cached; the catalog entry is never mutated).</summary>
        public TowerFloorBlind GetActiveBlind()
        {
            int floor = CurrentFloor;
            int seed = CurrentRunSeed;
            int relicSig = RelicSignature();
            if (_blindCache == null || _blindCacheFloor != floor || _blindCacheSeed != seed || _blindCacheRelics != relicSig)
            {
                TowerFloorBlind baseBlind = XORoguelikeCatalog.GetFloorBlind(floor);
                _omenCache = XOBossOmens.Roll(seed, floor, baseBlind);
                _blindCache = XOBossOmens.Apply(baseBlind, _omenCache);
                _blindCache = XORelicArchetypes.ModifyBlind(_blindCache, t => EquippedRelics.Contains(t));
                _blindCacheRelics = relicSig;
                _blindCacheFloor = floor;
                _blindCacheSeed = seed;
            }
            return _blindCache;
        }

        /// <summary>
        /// The blind the player will face on the next floor, with this run's omen already applied. Used by the shop between floors.
        /// Returns null on the last floor. Does not touch the active-blind cache.
        /// </summary>
        public TowerFloorBlind PeekNextBlind(out BossOmen omen)
        {
            omen = BossOmen.None;
            int next = CurrentFloor + 1;
            if (next > XORoguelikeCatalog.FloorCount) return null;
            TowerFloorBlind baseBlind = XORoguelikeCatalog.GetFloorBlind(next);
            omen = XOBossOmens.Roll(CurrentRunSeed, next, baseBlind);
            TowerFloorBlind peek = XOBossOmens.Apply(baseBlind, omen);
            return XORelicArchetypes.ModifyBlind(peek, t => EquippedRelics.Contains(t));
        }

        private int RelicSignature()
        {
            int sig = 17;
            foreach (CaroRelicType t in EquippedRelics) sig = unchecked(sig * 31 + (int)t + 1);
            return sig;
        }

        public BossOmen GetActiveOmen()
        {
            GetActiveBlind();
            return _omenCache;
        }

        /// <summary>
        /// Player "hands" for a floor, including relic bonuses. Every Tower floor has a limit, so a match can never stall into a draw:
        /// run out of moves and the blind wins. 0 only when there is no active blind.
        /// </summary>
        public int GetMoveLimit(TowerFloorBlind blind)
            => ComputeMoveLimit(blind, HasRelic(CaroRelicType.Hourglass), HasRelic(CaroRelicType.GlassCannon),
                BonusHandsThisMatch + XORelicArchetypes.HandsBonus(t => HasRelic(t), EmberGrowth));

        public static int ComputeMoveLimit(TowerFloorBlind blind, bool hasHourglass, bool hasGlassCannon = false, int bonusHands = 0)
        {
            if (blind == null) return 0;
            int limit = blind.maxPlayerMoves > 0 ? blind.maxPlayerMoves : XORoguelikeCatalog.DefaultMoveLimit;
            limit += hasHourglass ? 6 : 0;
            if (hasGlassCannon) limit = XOMath.Max(12, limit - 8);
            return limit + bonusHands;
        }

        // ---- single-use relics and shop economy ------------------------------------------------------------

        /// <summary>Destroys an equipped single-use relic. Returns false when it is not equipped.</summary>
        public bool ConsumeRelic(CaroRelicType type)
        {
            if (!EquippedRelics.Contains(type)) return false;
            EquippedRelics.Remove(type);
            SaveEquippedRelics();
            return true;
        }

        /// <summary>Second Wind: when hands run out, spends the relic for 10 more. False when there is nothing to spend.</summary>
        public bool TryUseSecondWind()
        {
            if (!ConsumeRelic(CaroRelicType.SecondWind)) return false;
            BonusHandsThisMatch += 10;
            return true;
        }

        /// <summary>True once after a Crimson Ward absorbed a lost floor (the UI shows the notice, then it clears).</summary>
        public bool ConsumeHeartWardNotice()
        {
            bool v = _heartWardNotice;
            _heartWardNotice = false;
            return v;
        }

        /// <summary>Coins for clearing a floor. Spends a Fortune Scroll for triple.</summary>
        public int GetFloorReward(TowerFloorBlind blind)
        {
            int coins = blind != null ? blind.coinReward : 0;
            return ConsumeRelic(CaroRelicType.FortuneScroll) ? coins * 3 : coins;
        }

        public int GetRelicPrice(CaroRelic relic)
        {
            if (relic == null) return 0;
            return EquippedRelics.Contains(CaroRelicType.Haggler) ? XOMath.Max(1, relic.cost * 80 / 100) : relic.cost;
        }

        /// <summary>Cursed Coin: the boss plays +150 Elo, the floor pays 50% more. Returns a modified copy.</summary>
        public static TowerFloorBlind ApplyCursedCoin(TowerFloorBlind blind)
        {
            if (blind == null) return null;
            TowerFloorBlind b = blind.Clone();
            b.bossElo += 150;
            b.coinReward = b.coinReward * 3 / 2;
            b.blindDescription = blind.blindDescription + "\nCURSED COIN: boss +150 Elo, +50% coins.";
            return b;
        }

        public void StartNewRun(int? customSeed = null)
        {
            int seed = (customSeed.HasValue && customSeed.Value != 0) ? customSeed.Value : _rng.Range(10000, 99999);
            CurrentRunSeed = seed;
            _rng.Reseed(seed);
            CurrentFloor = 1;
            Lives = MaxLives;
            IsRunActive = true;
            RunTotalCoinsEarned = 0;
            EmberGrowth = 0;
            EquippedRelics.Clear();
            SaveEquippedRelics();
            ResetMatchState();
        }

        public void ResetMatchState()
        {
            PlayerMovesThisMatch = 0;
            TwinThreatTriggeredThisMatch = false;
            GuardianAegisTriggeredThisMatch = false;
            ShatterHammerTriggeredThisMatch = false;
            PhoenixSigilTriggeredThisMatch = false;
            CounterstrikeTriggeredThisMatch = false;
            OpeningGambitTriggeredThisMatch = false;
            RelicExtraTurnsThisMatch = 0;
            SiegeRamTriggeredThisMatch = false;
            BonusHandsThisMatch = 0;
            DisabledRelicThisMatch = null;

            TowerFloorBlind blind = GetActiveBlind();
            if (blind.blindType == BossBlindType.TheArm && EquippedRelics.Count > 0)
            {
                int rIdx = _rng.Range(0, EquippedRelics.Count);
                DisabledRelicThisMatch = EquippedRelics[rIdx];
            }

            FreeUndosRemainingThisMatch = HasRelic(CaroRelicType.ChronoPocket, isTowerContext: true) ? 2 : 0;
        }

        public bool HasRelic(CaroRelicType type, bool isTowerContext)
        {
            if (!isTowerContext) return false;
            if (DisabledRelicThisMatch.HasValue && DisabledRelicThisMatch.Value == type) return false;
            return EquippedRelics.Contains(type);
        }

        public bool HasRelic(CaroRelicType type) => HasRelic(type, IsTowerMatchActive);

        public bool EquipRelic(CaroRelicType type)
        {
            if (EquippedRelics.Count >= MaxRelicSlots || EquippedRelics.Contains(type)) return false;
            EquippedRelics.Add(type);
            SaveEquippedRelics();
            return true;
        }

        public bool SellRelic(CaroRelicType type, out int refundCoins)
        {
            refundCoins = 0;
            if (!EquippedRelics.Contains(type)) return false;

            CaroRelic r = XORoguelikeCatalog.GetRelicData(type);
            refundCoins = (r != null) ? r.cost / 2 : 15;
            EquippedRelics.Remove(type);
            SaveEquippedRelics();
            return true;
        }

        public bool LoseHeart()
        {
            if (ConsumeRelic(CaroRelicType.CrimsonWard))
            {
                _heartWardNotice = true;
                return false;
            }

            EmberGrowth = 0;
            Lives = XOMath.Max(0, Lives - 1);
            if (Lives <= 0)
            {
                IsRunActive = false;
                CurrentFloor = 1;
                EquippedRelics.Clear();
                SaveEquippedRelics();
                CurrentRunSeed = _rng.Range(10000, 99999);
                SetInt("XO_Rogue_Floor", 1);
                SetInt("XO_Rogue_Lives", 0);
                SetInt("XO_Rogue_Active", 0);
                SaveStorage();
                return true;
            }
            return false;
        }

        public void RestoreHeart() => Lives = XOMath.Min(MaxLives, Lives + 1);

        public List<CaroRelic> GetRandomRelicDraft(int count = 3, int rerollCount = 0)
        {
            var pool = new List<CaroRelic>();
            foreach (var kvp in XORoguelikeCatalog.RelicDatabase)
            {
                if (!EquippedRelics.Contains(kvp.Key))
                    pool.Add(kvp.Value);
            }

            int seedHash = unchecked(CurrentRunSeed * 7919 + CurrentFloor * 313 + rerollCount * 1013 + 17);
            var seededRnd = new Random(seedHash);

            for (int i = 0; i < pool.Count; i++)
            {
                int r = seededRnd.Next(i, pool.Count);
                (pool[i], pool[r]) = (pool[r], pool[i]);
            }

            return pool.GetRange(0, XOMath.Min(count, pool.Count));
        }

        public int GetFloorSeed(int floor)
            => unchecked(CurrentRunSeed * 1013 + floor * 701 + 29);

        public void ReloadEquippedRelics() => LoadEquippedRelics();

        private void LoadEquippedRelics()
        {
            _equippedRelics = new List<CaroRelicType>();
            string saved = GetString("XO_Rogue_EquippedRelics", "");
            if (string.IsNullOrEmpty(saved)) return;

            string[] tokens = saved.Split(',');
            foreach (string t in tokens)
            {
                if (Enum.TryParse(t.Trim(), out CaroRelicType relic)
                    && !_equippedRelics.Contains(relic)
                    && _equippedRelics.Count < MaxRelicSlots)
                {
                    _equippedRelics.Add(relic);
                }
            }
        }

        private void SaveEquippedRelics()
        {
            var tokens = new List<string>(EquippedRelics.Count);
            foreach (CaroRelicType r in EquippedRelics)
                tokens.Add(r.ToString());
            SetString("XO_Rogue_EquippedRelics", string.Join(",", tokens));
            SaveStorage();
        }
    }
}

