using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace IMS.Domain
{
    public enum DraftResultCode
    {
        Ok = 0,
        ShopClosed,
        InvalidOfferIndex,
        NoSpace,
        InvalidCell,
        CellClosed,
        SameCell,
        SourceEmpty,
        MaxTierReached,
        FixedOffersExhausted,
        EmptyPool,
        InvalidConfiguration,
        RerollUnavailable
    }

    public enum RerollState
    {
        /// <summary>Levels 1-8 have authored shops: no reroll button.</summary>
        Hidden = 0,
        Ready,
        Used,
        /// <summary>Nothing new could be bought right now. The free reroll is kept.</summary>
        NoNewUnit,
        NoRecruits
    }

    public sealed class DraftResult
    {
        public DraftResultCode Code { get; }
        public bool Success { get { return Code == DraftResultCode.Ok; } }
        public string Message { get; }
        public int AffectedSquadId { get; }
        public bool Merged { get; }

        public DraftResult(DraftResultCode code, string message = null, int affectedSquadId = 0, bool merged = false)
        {
            Code = code;
            Message = message ?? code.ToString();
            AffectedSquadId = affectedSquadId;
            Merged = merged;
        }

        public static DraftResult Ok(int affectedSquadId = 0, bool merged = false)
        {
            return new DraftResult(DraftResultCode.Ok, "Ok", affectedSquadId, merged);
        }
    }

    public sealed class DraftSquad
    {
        public int Id { get; }
        public string UnitId { get; }
        public int Tier { get; set; }
        public int Hp { get; set; }
        public CellRef Cell { get; set; }

        public DraftSquad(int id, string unitId, int tier, int hp, CellRef cell)
        {
            Id = id;
            UnitId = unitId;
            Tier = tier;
            Hp = hp;
            Cell = cell;
        }

        public DraftSquad Clone()
        {
            return new DraftSquad(Id, UnitId, Tier, Hp, Cell);
        }
    }

    public sealed class PurchaseRecord
    {
        public int ShopIndex { get; }
        public int OfferIndex { get; }
        public string UnitId { get; }
        public int AllocatedSquadId { get; }
        public int SurvivingSquadId { get; }
        public bool Merged { get; }

        public PurchaseRecord(
            int shopIndex,
            int offerIndex,
            string unitId,
            int allocatedSquadId,
            int survivingSquadId,
            bool merged)
        {
            ShopIndex = shopIndex;
            OfferIndex = offerIndex;
            UnitId = unitId;
            AllocatedSquadId = allocatedSquadId;
            SurvivingSquadId = survivingSquadId;
            Merged = merged;
        }

        public PurchaseRecord Clone()
        {
            return new PurchaseRecord(ShopIndex, OfferIndex, UnitId, AllocatedSquadId, SurvivingSquadId, Merged);
        }
    }

    public sealed class DraftSquadSnapshot
    {
        public int Id { get; set; }
        public string UnitId { get; set; }
        public int Tier { get; set; }
        public int Hp { get; set; }
        public CellKind CellKind { get; set; }
        public int CellIndex { get; set; }
    }

    public sealed class DraftSnapshot
    {
        public string NodeId { get; set; }
        public string ContentVersion { get; set; }
        public List<string> ChosenPacks { get; set; }
        public List<string> UnlockedUnits { get; set; }
        public uint InitialSeed { get; set; }
        public uint RngState { get; set; }
        public int Credits { get; set; }
        public int NextSquadId { get; set; }
        public int ShopIndex { get; set; }
        public int RefreshCount { get; set; }
        public int Drought { get; set; }
        public bool ShopClosed { get; set; }
        public List<string> Offers { get; set; }
        public List<DraftSquadSnapshot> Squads { get; set; }
        public List<PurchaseRecord> Purchases { get; set; }
        // Saves written before the free reroll load both as false.
        public bool RerollUsed { get; set; }
        public bool PityShop { get; set; }
    }

    public sealed class DraftSession
    {
        private readonly ContentCatalog _catalog;
        private readonly NodeDef _node;
        private readonly List<Faction> _chosenPacks;
        private readonly List<string> _unlockedUnits;
        private readonly List<string> _pool;
        private readonly HashSet<string> _poolSet;
        private readonly int[] _openSlots;
        private readonly IReadOnlyList<IReadOnlyList<string>> _fixedShops;

        private uint _initialSeed;
        private Xorshift32 _rng;
        private int _credits;
        private int _nextSquadId;
        private int _shopIndex;
        private int _refreshCount;
        private int _drought;
        private bool _shopClosed;
        private bool _rerollUsed;
        // The shown shop owes the player a merge (pity), so a reroll must keep one.
        private bool _pityShop;
        private readonly List<string> _offers;
        private readonly List<DraftSquad> _squads;
        private readonly List<PurchaseRecord> _purchases;
        // Only the last manual recruit that still stands alone is reversible. Never serialize the undo window into a save.
        private DraftSnapshot _beforeRecruit;
        private int _recruitedId;
        public bool CanUndoRecruit { get { return _beforeRecruit != null; } }

        public void ForgetRecruit() { _beforeRecruit = null; }

        /// <summary>
        /// Takes the recruited squad away from wherever it stands and puts credits, shop, RNG, reroll and purchase
        /// history back to what they were before the buy. Other squads keep the cells and tiers they have now.
        /// Nothing is drawn.
        /// </summary>
        public DraftSession UndoRecruit()
        {
            if (_beforeRecruit == null) return null;
            DraftSnapshot state = _beforeRecruit;
            // The next squad ID goes back too: nothing else can have been given one since that buy.
            state.Squads = Snapshot().Squads;
            state.Squads.RemoveAll(s => s.Id == _recruitedId);
            ForgetRecruit();
            return new DraftSession(_catalog, _node, state);
        }

        public NodeDef Node { get { return _node; } }
        public IReadOnlyList<Faction> ChosenPacks { get { return _chosenPacks.AsReadOnly(); } }
        public IReadOnlyList<string> UnlockedUnits { get { return _unlockedUnits.AsReadOnly(); } }
        public IReadOnlyList<string> Pool { get { return _pool.AsReadOnly(); } }
        public IReadOnlyList<int> OpenSlots { get { return Array.AsReadOnly(_openSlots); } }
        public uint InitialSeed { get { return _initialSeed; } }
        public uint RngState { get { return _rng.State; } }
        public int Credits { get { return _credits; } }
        public int NextSquadId { get { return _nextSquadId; } }
        public int ShopIndex { get { return _shopIndex; } }
        public int RefreshCount { get { return _refreshCount; } }
        public int Drought { get { return _drought; } }
        public bool ShopClosed { get { return _shopClosed; } }
        public IReadOnlyList<string> Offers { get { return _offers.AsReadOnly(); } }
        public IReadOnlyList<PurchaseRecord> Purchases { get { return _purchases.AsReadOnly(); } }

        public bool IsSeeded
        {
            get { return _node.Level >= 9; }
        }

        public IReadOnlyList<DraftSquad> Squads
        {
            get { return _squads.AsReadOnly(); }
        }

        public bool CanStartBattle
        {
            get
            {
                for (int i = 0; i < _squads.Count; i++)
                {
                    if (_squads[i].Cell.Kind == CellKind.Board)
                    {
                        return true;
                    }
                }
                return false;
            }
        }

        public static List<string> BuildPool(
            ContentCatalog catalog,
            NodeDef node,
            IEnumerable<Faction> chosenPacks,
            IEnumerable<string> unlockedUnits)
        {
            var packSet = new HashSet<Faction>(chosenPacks);
            var unlockedSet = new HashSet<string>(unlockedUnits, StringComparer.Ordinal);
            List<string> allowed = catalog.ExpandAllowedUnitIds(node);

            var pool = new List<string>();
            for (int i = 0; i < allowed.Count; i++)
            {
                string unitId = allowed[i];
                if (!unlockedSet.Contains(unitId))
                {
                    continue;
                }
                UnitDef unit = catalog.GetUnit(unitId);
                if (unit != null && packSet.Contains(unit.Faction))
                {
                    pool.Add(unitId);
                }
            }
            pool.Sort(StringComparer.Ordinal);
            return pool;
        }

        public DraftSession(
            ContentCatalog catalog,
            NodeDef node,
            IEnumerable<Faction> chosenPacks,
            IEnumerable<string> unlockedUnits)
        {
            if (catalog == null)
            {
                throw new ArgumentNullException(nameof(catalog));
            }
            if (node == null)
            {
                throw new ArgumentNullException(nameof(node));
            }

            _catalog = catalog;
            _node = node;
            _chosenPacks = SortPacksCanonical(chosenPacks);
            _unlockedUnits = SortStringsDistinct(unlockedUnits);
            _pool = BuildPool(catalog, node, _chosenPacks, _unlockedUnits);
            _poolSet = new HashSet<string>(_pool, StringComparer.Ordinal);
            _openSlots = BoardGeometry.GetOpenSlots(node.Level, node.Slots);
            _offers = new List<string>(3);
            _squads = new List<DraftSquad>();
            _purchases = new List<PurchaseRecord>();

            if (node.Level <= 2)
            {
                // L1-L2: two E02 T1 start in reserve, no shop, credits 0.
                UnitDef e02 = catalog.GetUnit("E02");
                TierDef t1 = catalog.GetTier(1);
                int hp = (e02 != null && t1 != null) ? FixedMath.SquadHp(e02, t1) : 13;
                _squads.Add(new DraftSquad(1, "E02", 1, hp, CellRef.Reserve(0)));
                _squads.Add(new DraftSquad(2, "E02", 1, hp, CellRef.Reserve(1)));
                _nextSquadId = 3;
                _credits = 0;
                _shopClosed = true;
                _initialSeed = 0u;
                _rng = new Xorshift32(1u);
            }
            else if (node.Level <= 8)
            {
                // L3-L8: fixed offers from fixed_offers.json.
                _credits = node.Budget;
                _nextSquadId = 1;
                _shopIndex = 0;
                _refreshCount = 0;
                _drought = 0;
                _initialSeed = 0u;
                _rng = new Xorshift32(1u);

                IReadOnlyList<IReadOnlyList<string>> shops = null;
                if (_chosenPacks.Count > 0)
                {
                    catalog.FixedOffers.TryGetShops(node.Id, _chosenPacks[0], out shops);
                }
                _fixedShops = shops;
                ShowFixedShop();
            }
            else
            {
                // L9+: seeded draft.
                _credits = node.Budget;
                _nextSquadId = 1;
                _shopIndex = 0;
                _refreshCount = 0;
                _drought = 0;
                _initialSeed = SeedDeriver.DeriveDraftSeed(
                    catalog.ContentVersion,
                    node.Id,
                    _chosenPacks,
                    _unlockedUnits,
                    node.Seed);
                _rng = new Xorshift32(_initialSeed);
                ShowSeededShop();
            }
        }

        private DraftSession(
            ContentCatalog catalog,
            NodeDef node,
            DraftSnapshot snapshot)
        {
            _catalog = catalog;
            _node = node;
            var packs = new List<Faction>();
            if (snapshot.ChosenPacks != null)
            {
                for (int i = 0; i < snapshot.ChosenPacks.Count; i++)
                {
                    Faction f;
                    if (Enum.TryParse<Faction>(snapshot.ChosenPacks[i], out f))
                    {
                        packs.Add(f);
                    }
                }
            }
            _chosenPacks = SortPacksCanonical(packs);
            _unlockedUnits = SortStringsDistinct(snapshot.UnlockedUnits ?? new List<string>());
            _pool = BuildPool(catalog, node, _chosenPacks, _unlockedUnits);
            _poolSet = new HashSet<string>(_pool, StringComparer.Ordinal);
            _openSlots = BoardGeometry.GetOpenSlots(node.Level, node.Slots);

            if (node.Level >= 3 && node.Level <= 8 && _chosenPacks.Count > 0)
            {
                IReadOnlyList<IReadOnlyList<string>> shops;
                catalog.FixedOffers.TryGetShops(node.Id, _chosenPacks[0], out shops);
                _fixedShops = shops;
            }

            _initialSeed = snapshot.InitialSeed;
            _rng = new Xorshift32(snapshot.RngState == 0u ? 1u : snapshot.RngState);
            _credits = snapshot.Credits;
            _nextSquadId = snapshot.NextSquadId;
            _shopIndex = snapshot.ShopIndex;
            _refreshCount = snapshot.RefreshCount;
            _drought = snapshot.Drought;
            _shopClosed = snapshot.ShopClosed;
            _offers = snapshot.Offers != null ? new List<string>(snapshot.Offers) : new List<string>();
            // An older save of a one-type shop holds three copies of the same card.
            if (_pool.Count == 1 && _offers.Count > 1) _offers.RemoveRange(1, _offers.Count - 1);
            _rerollUsed = snapshot.RerollUsed;
            _pityShop = snapshot.PityShop;
            _squads = new List<DraftSquad>();
            if (snapshot.Squads != null)
            {
                for (int i = 0; i < snapshot.Squads.Count; i++)
                {
                    DraftSquadSnapshot s = snapshot.Squads[i];
                    _squads.Add(new DraftSquad(
                        s.Id,
                        s.UnitId,
                        s.Tier,
                        s.Hp,
                        new CellRef(s.CellKind, s.CellIndex)));
                }
            }
            _purchases = new List<PurchaseRecord>();
            if (snapshot.Purchases != null)
            {
                for (int i = 0; i < snapshot.Purchases.Count; i++)
                {
                    _purchases.Add(snapshot.Purchases[i].Clone());
                }
            }
            MigrateTripleShop(); // needs the squads above
        }

        public static DraftSession Restore(ContentCatalog catalog, DraftSnapshot snapshot)
        {
            if (catalog == null)
            {
                throw new ArgumentNullException(nameof(catalog));
            }
            if (snapshot == null)
            {
                throw new ArgumentNullException(nameof(snapshot));
            }
            NodeDef node = catalog.GetNode(snapshot.NodeId);
            if (node == null)
            {
                throw new ArgumentException("Unknown node ID in draft snapshot: " + snapshot.NodeId);
            }
            return new DraftSession(catalog, node, snapshot);
        }

        public DraftSnapshot Snapshot()
        {
            var packNames = new List<string>(_chosenPacks.Count);
            for (int i = 0; i < _chosenPacks.Count; i++)
            {
                packNames.Add(_chosenPacks[i].ToString());
            }

            var squads = new List<DraftSquadSnapshot>(_squads.Count);
            for (int i = 0; i < _squads.Count; i++)
            {
                DraftSquad s = _squads[i];
                squads.Add(new DraftSquadSnapshot
                {
                    Id = s.Id,
                    UnitId = s.UnitId,
                    Tier = s.Tier,
                    Hp = s.Hp,
                    CellKind = s.Cell.Kind,
                    CellIndex = s.Cell.Index
                });
            }

            var purchases = new List<PurchaseRecord>(_purchases.Count);
            for (int i = 0; i < _purchases.Count; i++)
            {
                purchases.Add(_purchases[i].Clone());
            }

            return new DraftSnapshot
            {
                NodeId = _node.Id,
                ContentVersion = _catalog.ContentVersion,
                ChosenPacks = packNames,
                UnlockedUnits = new List<string>(_unlockedUnits),
                InitialSeed = _initialSeed,
                RngState = _rng.State,
                Credits = _credits,
                NextSquadId = _nextSquadId,
                ShopIndex = _shopIndex,
                RefreshCount = _refreshCount,
                Drought = _drought,
                ShopClosed = _shopClosed,
                Offers = new List<string>(_offers),
                Squads = squads,
                Purchases = purchases,
                RerollUsed = _rerollUsed,
                PityShop = _pityShop
            };
        }

        public DraftSquad GetSquadAt(CellRef cell)
        {
            for (int i = 0; i < _squads.Count; i++)
            {
                if (_squads[i].Cell == cell)
                {
                    return _squads[i];
                }
            }
            return null;
        }

        public DraftSquad GetSquadById(int id)
        {
            for (int i = 0; i < _squads.Count; i++)
            {
                if (_squads[i].Id == id)
                {
                    return _squads[i];
                }
            }
            return null;
        }

        public List<DraftSquad> GetDeployedBoardSquads()
        {
            var list = new List<DraftSquad>();
            for (int i = 0; i < _squads.Count; i++)
            {
                if (_squads[i].Cell.Kind == CellKind.Board)
                {
                    list.Add(_squads[i].Clone());
                }
            }
            list.Sort((a, b) => a.Id.CompareTo(b.Id));
            return list;
        }

        public DraftResult Buy(int offerIndex, bool rememberRecruit = false)
        {
            if (_shopClosed || _credits <= 0 || _offers.Count == 0)
            {
                return new DraftResult(DraftResultCode.ShopClosed, "Shop is closed.");
            }
            if (offerIndex < 0 || offerIndex >= _offers.Count)
            {
                return new DraftResult(DraftResultCode.InvalidOfferIndex, "Invalid offer index.");
            }

            string unitId = _offers[offerIndex];
            UnitDef unit = _catalog.GetUnit(unitId);
            TierDef t1 = _catalog.GetTier(1);
            if (unit == null || t1 == null)
            {
                return new DraftResult(DraftResultCode.InvalidConfiguration, "Unknown unit or tier 1 definition.");
            }

            CellRef emptyCell;
            bool hasEmptyCell = TryFindEmptyPlacementCell(out emptyCell);
            DraftSquad immediateMergeTarget = null;

            if (!hasEmptyCell)
            {
                if (_node.MaxTier >= 2)
                {
                    immediateMergeTarget = FindLowestIdTier1Squad(unitId);
                }
                if (immediateMergeTarget == null)
                {
                    return new DraftResult(DraftResultCode.NoSpace, "No space on board or reserve and no T1 merge available.");
                }
            }

            _beforeRecruit = rememberRecruit && hasEmptyCell ? Snapshot() : null;
            int currentShopIdx = _shopIndex;
            _credits--;
            int allocatedId = _nextSquadId++;
            _recruitedId = allocatedId;
            int survivingId;
            bool merged;

            if (hasEmptyCell)
            {
                int hp = FixedMath.SquadHp(unit, t1);
                _squads.Add(new DraftSquad(allocatedId, unitId, 1, hp, emptyCell));
                survivingId = allocatedId;
                merged = false;
            }
            else
            {
                TierDef t2 = _catalog.GetTier(2);
                immediateMergeTarget.Tier = 2;
                immediateMergeTarget.Hp = FixedMath.SquadHp(unit, t2);
                survivingId = immediateMergeTarget.Id;
                merged = true;
            }

            _purchases.Add(new PurchaseRecord(currentShopIdx, offerIndex, unitId, allocatedId, survivingId, merged));

            _shopIndex++;
            _refreshCount++;

            // Leave the last three cards on display without drawing a new shop.
            // ShopClosed remains authoritative for buying and guide suggestions.
            if (_credits == 0)
            {
                _shopClosed = true;
            }
            else if (IsSeeded)
            {
                ShowSeededShop();
            }
            else
            {
                ShowFixedShop();
            }

            return DraftResult.Ok(survivingId, merged);
        }

        public bool RerollUsed { get { return _rerollUsed; } }

        public RerollState RerollStatus
        {
            get
            {
                if (!IsSeeded) return RerollState.Hidden;
                if (_shopClosed || _credits <= 0) return RerollState.NoRecruits;
                if (_rerollUsed) return RerollState.Used;
                return GetNewLegalUnits().Count > 0 ? RerollState.Ready : RerollState.NoNewUnit;
            }
        }

        /// <summary>Pool units that are not on display and could be bought right now.</summary>
        private List<string> GetNewLegalUnits()
        {
            CellRef unused;
            bool hasEmptyCell = TryFindEmptyPlacementCell(out unused);
            var result = new List<string>();
            for (int i = 0; i < _pool.Count; i++)
            {
                if (_offers.Contains(_pool[i])) continue;
                if (hasEmptyCell || (_node.MaxTier >= 2 && FindLowestIdTier1Squad(_pool[i]) != null))
                {
                    result.Add(_pool[i]);
                }
            }
            return result;
        }

        /// <summary>
        /// One free new shop per match from level 9. Costs no credit and leaves drought, shop index
        /// and purchases alone. A refusal changes nothing, including the RNG.
        /// </summary>
        public DraftResult Reroll()
        {
            RerollState state = RerollStatus;
            if (state == RerollState.NoRecruits)
            {
                return new DraftResult(DraftResultCode.ShopClosed, "Shop is closed.");
            }
            if (state != RerollState.Ready)
            {
                return new DraftResult(DraftResultCode.RerollUnavailable, "Reroll unavailable: " + state);
            }

            List<string> fresh = GetNewLegalUnits();
            List<string> eligible = GetEligiblePityTypes();
            bool keepMerge = eligible.Count > 0 && (_pityShop || _credits == 1);

            var shop = new string[3];
            shop[0] = fresh[_rng.Next(fresh.Count)];
            shop[1] = _pool[_rng.Next(_pool.Count)];
            shop[2] = keepMerge ? eligible[_rng.Next(eligible.Count)] : _pool[_rng.Next(_pool.Count)];
            BreakTriple(shop, ref _rng, 3);

            // Rotate so the guaranteed new unit is not always the first card.
            int shift = _rng.Next(3);
            _offers.Clear();
            for (int i = 0; i < 3; i++) _offers.Add(shop[(i + shift) % 3]);

            _rerollUsed = true;
            ForgetRecruit(); // Undo must not bring the old shop back.
            return DraftResult.Ok();
        }

        // Never three of one unit when the pool has another. Replaces one of the first
        // `slots` cards (2 keeps a pity card in the last one). Two copies always remain,
        // so any merge the triple offered survives. Two draws, no rejection loop.
        private void BreakTriple(IList<string> shop, ref Xorshift32 rng, int slots)
        {
            if (_pool.Count < 2 || shop[0] != shop[1] || shop[1] != shop[2]) return;
            int skip = _pool.IndexOf(shop[0]);
            int slot = rng.Next(slots);
            int pick = rng.Next(_pool.Count - 1);
            shop[slot] = _pool[pick >= skip ? pick + 1 : pick];
        }

        // Migration for saves made before shops had variety: an open L9+ shop showing three
        // of one unit gets one card replaced. The draw comes from a copy of the saved RNG
        // state, so the same save always gives the same shop and later shops do not move.
        // Credits, drought, squads and the reroll are left as saved.
        private void MigrateTripleShop()
        {
            if (!IsSeeded || _shopClosed || _pool.Count < 2 || _offers.Count != 3) return;
            string unit = _offers[0];
            if (_offers[1] != unit || _offers[2] != unit) return;
            // The old save cannot say whether this shop owed a merge, so assume it did:
            // a reroll must then keep one.
            if (GetEligiblePityTypes().Contains(unit)) _pityShop = true;
            var rng = new Xorshift32(_rng.State ^ 0x9E3779B9u);
            BreakTriple(_offers, ref rng, 3);
        }

        public DraftResult MoveOrMerge(CellRef from, CellRef to)
        {
            if (!BoardGeometry.IsValidCell(from) || !BoardGeometry.IsValidCell(to))
            {
                return new DraftResult(DraftResultCode.InvalidCell, "Cell index out of bounds.");
            }
            if (to.Kind == CellKind.Board && !BoardGeometry.IsSlotOpen(_node.Level, _node.Slots, to.Index))
            {
                return new DraftResult(DraftResultCode.CellClosed, "Destination board cell is closed.");
            }
            if (from.Kind == CellKind.Board && !BoardGeometry.IsSlotOpen(_node.Level, _node.Slots, from.Index))
            {
                return new DraftResult(DraftResultCode.CellClosed, "Source board cell is closed.");
            }
            if (from == to)
            {
                return new DraftResult(DraftResultCode.SameCell, "Source and destination are the same cell.");
            }

            DraftSquad src = GetSquadAt(from);
            if (src == null)
            {
                return new DraftResult(DraftResultCode.SourceEmpty, "No squad in source cell.");
            }

            DraftSquad dst = GetSquadAt(to);
            if (dst == null)
            {
                src.Cell = to;
                return DraftResult.Ok(src.Id, false);
            }

            if (string.Equals(src.UnitId, dst.UnitId, StringComparison.Ordinal) && src.Tier == dst.Tier)
            {
                if (src.Tier >= _node.MaxTier)
                {
                    return new DraftResult(DraftResultCode.MaxTierReached, "Squad is already at max tier.");
                }

                UnitDef unit = _catalog.GetUnit(src.UnitId);
                int newTier = src.Tier + 1;
                TierDef tierDef = _catalog.GetTier(newTier);
                if (unit == null || tierDef == null)
                {
                    return new DraftResult(DraftResultCode.InvalidConfiguration, "Missing unit or tier definition.");
                }

                int survivingId = Math.Min(src.Id, dst.Id);
                int removedId = Math.Max(src.Id, dst.Id);
                DraftSquad survivor = src.Id == survivingId ? src : dst;
                DraftSquad removed = src.Id == removedId ? src : dst;

                // A merge that takes in the recruit, as either half, makes it part of something else.
                if (src.Id == _recruitedId || dst.Id == _recruitedId) ForgetRecruit();
                survivor.Tier = newTier;
                survivor.Hp = FixedMath.SquadHp(unit, tierDef);
                survivor.Cell = to;
                _squads.Remove(removed);

                return DraftResult.Ok(survivor.Id, true);
            }

            // Different unit or different tier -> swap.
            CellRef srcOldCell = src.Cell;
            src.Cell = dst.Cell;
            dst.Cell = srcOldCell;
            return DraftResult.Ok(src.Id, false);
        }

        public List<string> GetEligiblePityTypes()
        {
            if (_node.MaxTier < 2 || _pool.Count == 0)
            {
                return new List<string>();
            }

            var eligible = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < _squads.Count; i++)
            {
                DraftSquad s = _squads[i];
                if (s.Tier == 1 && _poolSet.Contains(s.UnitId))
                {
                    eligible.Add(s.UnitId);
                }
            }

            var sorted = new List<string>(eligible);
            sorted.Sort(StringComparer.Ordinal);
            return sorted;
        }

        private void ShowFixedShop()
        {
            _offers.Clear();
            if (_credits <= 0)
            {
                _shopClosed = true;
                return;
            }
            if (_fixedShops == null || _shopIndex >= _fixedShops.Count)
            {
                _shopClosed = true;
                return;
            }

            IReadOnlyList<string> shop = _fixedShops[_shopIndex];
            // With a single unit type there is no choice to fake: show one card.
            int shown = _pool.Count == 1 ? Math.Min(1, shop.Count) : shop.Count;
            for (int i = 0; i < shown; i++)
            {
                _offers.Add(shop[i]);
            }
            _shopClosed = false;
        }

        private void ShowSeededShop()
        {
            _offers.Clear();
            if (_credits <= 0 || _pool.Count == 0)
            {
                _shopClosed = true;
                return;
            }

            string o0 = _pool[_rng.Next(_pool.Count)];
            string o1 = _pool[_rng.Next(_pool.Count)];
            string o2 = _pool[_rng.Next(_pool.Count)];

            List<string> eligible = GetEligiblePityTypes();
            _pityShop = eligible.Count > 0 && (_drought >= 2 || _credits == 1);
            bool pityCard = false;
            if (eligible.Count > 0)
            {
                bool hasMatch = eligible.Contains(o0) || eligible.Contains(o1) || eligible.Contains(o2);
                if (_drought >= 2 || (_credits == 1 && !hasMatch))
                {
                    o2 = eligible[_rng.Next(eligible.Count)];
                    pityCard = true;
                }
            }

            var shop = new[] { o0, o1, o2 };
            BreakTriple(shop, ref _rng, pityCard ? 2 : 3);

            // Drought counts what the player actually sees.
            if (eligible.Count == 0)
            {
                _drought = 0;
            }
            else
            {
                bool shown = eligible.Contains(shop[0]) || eligible.Contains(shop[1]) || eligible.Contains(shop[2]);
                _drought = shown ? 0 : _drought + 1;
            }

            if (_pool.Count == 1)
            {
                _offers.Add(shop[0]);
            }
            else
            {
                _offers.AddRange(shop);
            }
            _shopClosed = false;
        }

        private bool TryFindEmptyPlacementCell(out CellRef cell)
        {
            for (int i = 0; i < _openSlots.Length; i++)
            {
                CellRef boardCell = CellRef.Board(_openSlots[i]);
                if (GetSquadAt(boardCell) == null)
                {
                    cell = boardCell;
                    return true;
                }
            }

            for (int r = 0; r < BoardGeometry.ReserveSlotCount; r++)
            {
                CellRef reserveCell = CellRef.Reserve(r);
                if (GetSquadAt(reserveCell) == null)
                {
                    cell = reserveCell;
                    return true;
                }
            }

            cell = default(CellRef);
            return false;
        }

        private DraftSquad FindLowestIdTier1Squad(string unitId)
        {
            DraftSquad best = null;
            for (int i = 0; i < _squads.Count; i++)
            {
                DraftSquad s = _squads[i];
                if (s.Tier == 1 && string.Equals(s.UnitId, unitId, StringComparison.Ordinal))
                {
                    if (best == null || s.Id < best.Id)
                    {
                        best = s;
                    }
                }
            }
            return best;
        }

        private static List<Faction> SortPacksCanonical(IEnumerable<Faction> packs)
        {
            var dict = new SortedDictionary<string, Faction>(StringComparer.Ordinal);
            if (packs != null)
            {
                foreach (Faction p in packs)
                {
                    dict[p.ToString()] = p;
                }
            }
            return new List<Faction>(dict.Values);
        }

        private static List<string> SortStringsDistinct(IEnumerable<string> items)
        {
            var set = new HashSet<string>(StringComparer.Ordinal);
            if (items != null)
            {
                foreach (string s in items)
                {
                    if (s != null)
                    {
                        set.Add(s);
                    }
                }
            }
            var list = new List<string>(set);
            list.Sort(StringComparer.Ordinal);
            return list;
        }
    }
}
