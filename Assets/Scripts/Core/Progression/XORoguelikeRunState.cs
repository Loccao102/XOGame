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
        public const int Tower2MaxPlayerHp = 100;

        private readonly IXOKeyValueStorage _storage;
        private readonly string _keyPrefix;
        private readonly bool _isTower2;
        private readonly XORandomStream _rng = new XORandomStream();
        private List<CaroRelicType> _equippedRelics;

        public XORoguelikeRunState(IXOKeyValueStorage storage = null, string keyPrefix = "XO_Rogue_", bool isTower2 = false)
        {
            _storage = storage;
            _keyPrefix = string.IsNullOrEmpty(keyPrefix) ? "XO_Rogue_" : keyPrefix;
            _isTower2 = isTower2;
        }

        public bool IsTower2State => _isTower2;
        public int PlayerMaxHp => Tower2MaxPlayerHp;

        public int PlayerHp
        {
            get => GetInt(_keyPrefix + "PlayerHp", Tower2MaxPlayerHp);
            set => SetInt(_keyPrefix + "PlayerHp", XOMath.Clamp(value, 0, Tower2MaxPlayerHp));
        }

        public int FreeRerollsAvailable
        {
            get => GetInt(_keyPrefix + "FreeRerolls", 0);
            set => SetInt(_keyPrefix + "FreeRerolls", XOMath.Max(0, value));
        }

        public int PlayerShield { get; set; }
        public int BossHp { get; set; }
        public int BossMaxHp { get; set; }
        public int HpAtFloorStart { get; set; } = Tower2MaxPlayerHp;
        public bool LastStandUsedThisMatch { get; set; }
        public string LastFloorGrade { get; set; } = "B";

        public void HealPlayer(int amount)
        {
            if (amount <= 0) return;
            PlayerHp = XOMath.Clamp(PlayerHp + amount, 0, Tower2MaxPlayerHp);
            SaveStorage();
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
                int s = GetInt(_keyPrefix + "RunSeed", 0);
                if (s == 0)
                {
                    s = _rng.Range(10000, 99999);
                    SetInt(_keyPrefix + "RunSeed", s);
                    SaveStorage();
                }
                return s;
            }
            set
            {
                SetInt(_keyPrefix + "RunSeed", value);
                SaveStorage();
            }
        }

        public string FormattedSeed => $"#{CurrentRunSeed}";

        public int Lives
        {
            get => GetInt(_keyPrefix + "Lives", MaxLives);
            set => SetInt(_keyPrefix + "Lives", XOMath.Clamp(value, 0, MaxLives));
        }

        public int CurrentFloor
        {
            get => GetInt(_keyPrefix + "Floor", 1);
            set
            {
                int old = GetInt(_keyPrefix + "Floor", 1);
                int next = XOMath.Clamp(value, 1, XORoguelikeCatalog.FloorCount);
                SetInt(_keyPrefix + "Floor", next);
                // Ember Brand grows by one for every floor cleared while it is equipped.
                if (next == old + 1 && EquippedRelics.Contains(CaroRelicType.EmberBrand))
                    EmberGrowth = XOMath.Min(XORelicArchetypes.EmberMaxGrowth, EmberGrowth + 1);
            }
        }

        /// <summary>Ember Brand's accumulated hands/damage. Reset when a Heart is lost or a new run starts.</summary>
        public int EmberGrowth
        {
            get => GetInt(_keyPrefix + "Ember", 0);
            set => SetInt(_keyPrefix + "Ember", XOMath.Clamp(value, 0, XORelicArchetypes.EmberMaxGrowth));
        }

        public bool IsRunActive
        {
            get => GetInt(_keyPrefix + "Active", 0) == 1;
            set => SetInt(_keyPrefix + "Active", value ? 1 : 0);
        }

        public int RunTotalCoinsEarned
        {
            get => GetInt(_keyPrefix + "CoinsEarned", 0);
            set => SetInt(_keyPrefix + "CoinsEarned", value);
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
        public bool TwinThreatTriggeredThisMatch { get => TwinThreatUses >= GetRelicMaxCharges(CaroRelicType.TwinThreat); set => TwinThreatUses = value ? GetRelicMaxCharges(CaroRelicType.TwinThreat) : 0; }
        public bool GuardianAegisTriggeredThisMatch { get => GuardianAegisUses >= GetRelicMaxCharges(CaroRelicType.GuardianAegis); set => GuardianAegisUses = value ? GetRelicMaxCharges(CaroRelicType.GuardianAegis) : 0; }
        public bool ShatterHammerTriggeredThisMatch { get => ShatterHammerUses >= GetRelicMaxCharges(CaroRelicType.ShatterHammer); set => ShatterHammerUses = value ? GetRelicMaxCharges(CaroRelicType.ShatterHammer) : 0; }
        public bool PhoenixSigilTriggeredThisMatch { get; set; }
        public bool CounterstrikeTriggeredThisMatch { get => CounterstrikeUses >= GetRelicMaxCharges(CaroRelicType.Counterstrike); set => CounterstrikeUses = value ? GetRelicMaxCharges(CaroRelicType.Counterstrike) : 0; }
        public bool OpeningGambitTriggeredThisMatch { get => OpeningGambitUses >= GetRelicMaxCharges(CaroRelicType.OpeningGambit); set => OpeningGambitUses = value ? GetRelicMaxCharges(CaroRelicType.OpeningGambit) : 0; }
        public bool SiegeRamTriggeredThisMatch { get => SiegeRamUses >= GetRelicMaxCharges(CaroRelicType.SiegeRam); set => SiegeRamUses = value ? GetRelicMaxCharges(CaroRelicType.SiegeRam) : 0; }

        public int TwinThreatUses { get; set; }
        public int GuardianAegisUses { get; set; }
        public int ShatterHammerUses { get; set; }
        public int CounterstrikeUses { get; set; }
        public int OpeningGambitUses { get; set; }
        public int SiegeRamUses { get; set; }
        public int DominoGauntletUses { get; set; }
        public int PhantomBridgeUses { get; set; }
        public bool FuryChainTriggeredThisMatch { get; set; }
        public bool BastionCounterTriggeredThisMatch { get; set; }

        /// <summary>
        /// Extra turns from relics are worth +8 to +19 win-rate points each (BalanceSim), and three of them stacked won 89% of floors.
        /// All relic extra turns share this cap per match (Overclock Coil raises cap by +1).
        /// </summary>
        public const int RelicExtraTurnCap = 2;
        public int EffectiveExtraTurnCap(bool isTowerContext = true)
            => RelicExtraTurnCap + (HasRelic(CaroRelicType.OverclockCoil, isTowerContext) ? 1 : 0);
        public int RelicExtraTurnsThisMatch { get; set; }
        public int BonusHandsThisMatch { get; set; }
        private bool _heartWardNotice;
        public CaroRelicType? DisabledRelicThisMatch { get; set; }
        public int FreeUndosRemainingThisMatch { get; set; }
        public bool IsTowerMatchActive { get; set; }

        /// <summary>Slot-order synergy multiplier: 1 normally, +1 if Mirror Prism sits immediately left, +1 if Overclock Coil boosts Slot #1.</summary>
        public int GetRelicMaxCharges(CaroRelicType type, bool isTowerContext = true)
        {
            if (type == CaroRelicType.MirrorPrism || type == CaroRelicType.OverclockCoil) return 1;
            int idx = EquippedRelics.IndexOf(type);
            int charges = 1;
            if (idx == 0 && HasRelic(CaroRelicType.OverclockCoil, isTowerContext)) charges++;
            if (idx > 0 && EquippedRelics[idx - 1] == CaroRelicType.MirrorPrism && HasRelic(CaroRelicType.MirrorPrism, isTowerContext)) charges++;
            return charges;
        }

        /// <summary>True when Mirror Prism sits immediately to the left of <paramref name="type"/> and is not disabled.</summary>
        public bool IsMirroredByPrism(CaroRelicType type, bool isTowerContext = true)
        {
            if (type == CaroRelicType.MirrorPrism || !HasRelic(CaroRelicType.MirrorPrism, isTowerContext)) return false;
            int idx = EquippedRelics.IndexOf(type);
            return idx > 0 && EquippedRelics[idx - 1] == CaroRelicType.MirrorPrism;
        }

        /// <summary>Reorders two equipped relic slots in place (enables Slot-Order combos for Mirror Prism and Overclock Coil).</summary>
        public bool MoveRelicSlot(int fromIndex, int toIndex)
        {
            if (fromIndex < 0 || fromIndex >= EquippedRelics.Count || toIndex < 0 || toIndex >= EquippedRelics.Count || fromIndex == toIndex)
                return false;
            CaroRelicType item = EquippedRelics[fromIndex];
            EquippedRelics.RemoveAt(fromIndex);
            EquippedRelics.Insert(toIndex, item);
            _blindCache = null;
            SaveEquippedRelics();
            return true;
        }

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
        /// Player "hands" for a floor, including relic bonuses (and Economy 3/3 Golden Interest when coins are supplied).
        /// Always evaluates Tower equipped relics (respecting The Arm disable) so Shop/Tower previews match in-battle limits.
        /// </summary>
        public int GetMoveLimit(TowerFloorBlind blind, int currentCoins = 0)
        {
            Func<CaroRelicType, bool> hasTowerRelic = t => HasRelic(t, true);
            int hourglassExtra = IsMirroredByPrism(CaroRelicType.Hourglass, true) ? 6 : 0;
            int interest = XORelicArchetypes.GoldenInterestHands(hasTowerRelic, currentCoins);
            return ComputeMoveLimit(blind, hasTowerRelic(CaroRelicType.Hourglass), hasTowerRelic(CaroRelicType.GlassCannon),
                BonusHandsThisMatch + hourglassExtra + interest + XORelicArchetypes.HandsBonus(hasTowerRelic, EmberGrowth));
        }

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

        /// <summary>Non-consuming preview of coins for clearing a floor (used by Tower/Shop UI without spending Fortune Scroll).</summary>
        public int PreviewFloorReward(TowerFloorBlind blind, bool includeFortuneScroll = true)
        {
            int coins = blind != null ? blind.coinReward : 0;
            return (includeFortuneScroll && EquippedRelics.Contains(CaroRelicType.FortuneScroll)) ? coins * 3 : coins;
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
            _heartWardNotice = false;
            _blindCache = null;
            if (_isTower2)
            {
                PlayerHp = Tower2MaxPlayerHp;
                FreeRerollsAvailable = 0;
                LastFloorGrade = "B";
            }
            else
            {
                BossHp = 0;
                BossMaxHp = 0;
                PlayerShield = 0;
            }
            EquippedRelics.Clear();
            // Tower 2.0 starts every new run with Cross Sigil (+) pre-equipped so Shape-Capture combos shine from Move 1!
            if (_isTower2)
                EquippedRelics.Add(CaroRelicType.CrossSigil);
            SaveEquippedRelics();
            ResetMatchState();
        }

        public void ResetMatchState()
        {
            PlayerMovesThisMatch = 0;
            TwinThreatUses = 0;
            GuardianAegisUses = 0;
            ShatterHammerUses = 0;
            PhoenixSigilTriggeredThisMatch = false;
            CounterstrikeUses = 0;
            OpeningGambitUses = 0;
            RelicExtraTurnsThisMatch = 0;
            SiegeRamUses = 0;
            DominoGauntletUses = 0;
            PhantomBridgeUses = 0;
            FuryChainTriggeredThisMatch = false;
            BastionCounterTriggeredThisMatch = false;
            BonusHandsThisMatch = 0;
            DisabledRelicThisMatch = null;
            LastStandUsedThisMatch = false;

            TowerFloorBlind blind = GetActiveBlind();
            if (blind.blindType == BossBlindType.TheArm && EquippedRelics.Count > 0)
            {
                int rIdx = _rng.Range(0, EquippedRelics.Count);
                DisabledRelicThisMatch = EquippedRelics[rIdx];
            }

            if (_isTower2)
            {
                BossMaxHp = XOTower2Combat.GetBossMaxHp(blind.floorNumber);
                BossHp = BossMaxHp;
                if (PlayerHp <= 0) PlayerHp = Tower2MaxPlayerHp;
                HpAtFloorStart = PlayerHp;
                PlayerShield = XOTower2Combat.GetStartingShield(t => HasRelic(t, true));
            }
            else
            {
                BossMaxHp = 0;
                BossHp = 0;
                PlayerShield = 0;
            }

            FreeUndosRemainingThisMatch = HasRelic(CaroRelicType.ChronoPocket, isTowerContext: true)
                ? (IsMirroredByPrism(CaroRelicType.ChronoPocket, isTowerContext: true) ? 4 : 2)
                : 0;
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
                _blindCache = null;
                CurrentRunSeed = _rng.Range(10000, 99999);
                SetInt(_keyPrefix + "Floor", 1);
                SetInt(_keyPrefix + "Lives", 0);
                SetInt(_keyPrefix + "Active", 0);
                if (_isTower2)
                    SetInt(_keyPrefix + "PlayerHp", 0);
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
                // Tower 1.0 drafts strictly from the 36 universal Relics; Tower 2.0 Shape Relics are T2-exclusive.
                if (!_isTower2 && XOTower2Combat.IsShapeRelic(kvp.Key))
                    continue;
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

            // In Tower 2.0, guarantee at least 1 unowned Shape-Capture Relic in small drafts so geometric combos are easy to draft!
            if (_isTower2 && count <= 5 && pool.Count > 0)
            {
                int shapeIdx = pool.FindIndex(r => XOTower2Combat.IsShapeRelic(r.type));
                if (shapeIdx >= count)
                {
                    (pool[0], pool[shapeIdx]) = (pool[shapeIdx], pool[0]);
                }
            }

            return pool.GetRange(0, XOMath.Min(count, pool.Count));
        }

        public int GetFloorSeed(int floor)
            => unchecked(CurrentRunSeed * 1013 + floor * 701 + 29);

        public void ReloadEquippedRelics() => LoadEquippedRelics();

        private void LoadEquippedRelics()
        {
            _equippedRelics = new List<CaroRelicType>();
            string saved = GetString(_keyPrefix + "EquippedRelics", "");
            if (string.IsNullOrEmpty(saved)) return;

            string[] tokens = saved.Split(',');
            foreach (string t in tokens)
            {
                if (Enum.TryParse(t.Trim(), out CaroRelicType relic)
                    && (_isTower2 || !XOTower2Combat.IsShapeRelic(relic))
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
            SetString(_keyPrefix + "EquippedRelics", string.Join(",", tokens));
            SaveStorage();
        }
    }
}

