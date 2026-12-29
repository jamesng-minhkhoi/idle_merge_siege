using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace IMS.Domain
{
    public enum Faction
    {
        Ember = 0,
        Grove = 1,
        Frost = 2
    }

    public enum UnitRole
    {
        Tank,
        Melee,
        Ranged,
        Mage,
        Support,
        Special
    }

    public enum DraftMode
    {
        Fixed,
        Seeded
    }

    public enum FortRule
    {
        GATE,
        RUNE,
        TWIN,
        LIVING,
        CRYSTAL
    }

    public enum NodeCategory
    {
        FTUE,
        NORMAL,
        ELITE,
        BOSS
    }

    public sealed class UnitDef
    {
        public string Id { get; }
        public Faction Faction { get; }
        public string Name { get; }
        public UnitRole Role { get; }
        public int BaseHp { get; }
        public int BaseAttack { get; }
        public int Range { get; }
        public string Ability { get; }
        public string Silhouette { get; }

        public UnitDef(
            string id,
            Faction faction,
            string name,
            UnitRole role,
            int baseHp,
            int baseAttack,
            int range,
            string ability,
            string silhouette)
        {
            Id = id;
            Faction = faction;
            Name = name;
            Role = role;
            BaseHp = baseHp;
            BaseAttack = baseAttack;
            Range = range;
            Ability = ability;
            Silhouette = silhouette;
        }
    }

    public sealed class TierDef
    {
        public int Tier { get; }
        public int HpPermille { get; }
        public int AttackPermille { get; }

        public TierDef(int tier, int hpPermille, int attackPermille)
        {
            Tier = tier;
            HpPermille = hpPermille;
            AttackPermille = attackPermille;
        }
    }

    public sealed class AffinityDef
    {
        private readonly Dictionary<Faction, Faction> _beats;

        public int AdvantagePermille { get; }
        public int DisadvantagePermille { get; }
        public int NeutralPermille { get; }

        public AffinityDef(
            int advantagePermille,
            int disadvantagePermille,
            int neutralPermille,
            IDictionary<Faction, Faction> beats)
        {
            AdvantagePermille = advantagePermille;
            DisadvantagePermille = disadvantagePermille;
            NeutralPermille = neutralPermille;
            _beats = new Dictionary<Faction, Faction>(beats);
        }

        public int GetPermille(Faction attacker, Faction defender)
        {
            Faction beatenByAttacker;
            if (_beats.TryGetValue(attacker, out beatenByAttacker) && beatenByAttacker == defender)
            {
                return AdvantagePermille;
            }

            Faction beatenByDefender;
            if (_beats.TryGetValue(defender, out beatenByDefender) && beatenByDefender == attacker)
            {
                return DisadvantagePermille;
            }

            return NeutralPermille;
        }
    }

    public sealed class FortDef
    {
        public FortRule Rule { get; }
        public string Name { get; }
        public int BaseGoal { get; }

        public FortDef(FortRule rule, string name, int baseGoal)
        {
            Rule = rule;
            Name = name;
            BaseGoal = baseGoal;
        }
    }

    public sealed class EnemySpawnDef
    {
        public int Slot { get; }
        public string UnitId { get; }
        public int Tier { get; }

        public EnemySpawnDef(int slot, string unitId, int tier)
        {
            Slot = slot;
            UnitId = unitId;
            Tier = tier;
        }
    }

    public sealed class NodeDef
    {
        public string Id { get; }
        public int Level { get; }
        public int Chapter { get; }
        public string ChapterName { get; }
        public int Position { get; }
        public string ReleaseBand { get; }
        public NodeCategory Category { get; }
        public string Label { get; }
        public string Challenge { get; }
        public long Seed { get; }
        public int Slots { get; }
        public int Budget { get; }
        public DraftMode Draft { get; }
        public IReadOnlyList<string> Allowed { get; }
        public int PackLimit { get; }
        public int MaxTier { get; }
        public IReadOnlyList<EnemySpawnDef> Enemies { get; }
        public FortRule Fort { get; }
        public int FortGoal { get; }
        public int RewardCoinFirstClear { get; }
        public string ThirdStar { get; }
        public string Prerequisite { get; }
        public int PrereqStars { get; }
        public string FirstLevelSetup { get; }

        public NodeDef(
            string id,
            int level,
            int chapter,
            string chapterName,
            int position,
            string releaseBand,
            NodeCategory category,
            string label,
            string challenge,
            long seed,
            int slots,
            int budget,
            DraftMode draft,
            IList<string> allowed,
            int packLimit,
            int maxTier,
            IList<EnemySpawnDef> enemies,
            FortRule fort,
            int fortGoal,
            int rewardCoinFirstClear,
            string thirdStar,
            string prerequisite,
            int prereqStars,
            string firstLevelSetup)
        {
            Id = id;
            Level = level;
            Chapter = chapter;
            ChapterName = chapterName;
            Position = position;
            ReleaseBand = releaseBand;
            Category = category;
            Label = label;
            Challenge = challenge;
            Seed = seed;
            Slots = slots;
            Budget = budget;
            Draft = draft;
            Allowed = new ReadOnlyCollection<string>(new List<string>(allowed));
            PackLimit = packLimit;
            MaxTier = maxTier;
            Enemies = new ReadOnlyCollection<EnemySpawnDef>(new List<EnemySpawnDef>(enemies));
            Fort = fort;
            FortGoal = fortGoal;
            RewardCoinFirstClear = rewardCoinFirstClear;
            ThirdStar = thirdStar;
            Prerequisite = prerequisite;
            PrereqStars = prereqStars;
            FirstLevelSetup = firstLevelSetup;
        }
    }

    public sealed class EconomyUnlockDef
    {
        public int Level { get; }
        public string Grant { get; }
        public int CoinCost { get; }

        public EconomyUnlockDef(int level, string grant, int coinCost)
        {
            Level = level;
            Grant = grant;
            CoinCost = coinCost;
        }
    }

    public sealed class CosmeticDef
    {
        public string Id { get; }
        public int CoinCost { get; }

        public CosmeticDef(string id, int coinCost)
        {
            Id = id;
            CoinCost = coinCost;
        }
    }

    public sealed class EconomyDef
    {
        private readonly Dictionary<string, CosmeticDef> _cosmeticsById;

        public int FirstClearNormal { get; }
        public int FirstClearElite { get; }
        public int FirstClearBoss { get; }
        public int ThirdStarBonusOnce { get; }
        public int ReplayCoins { get; }
        public int InitialCoins { get; }
        public int IdleStartsAfterLevel { get; }
        public int IdleCoinsPerHourBase { get; }
        public int IdlePlusPerClearedChapter { get; }
        public int IdleMaxRate { get; }
        public int IdleCapHours { get; }
        public IReadOnlyList<EconomyUnlockDef> Unlocks { get; }
        public IReadOnlyList<CosmeticDef> Cosmetics { get; }

        public EconomyDef(
            int firstClearNormal,
            int firstClearElite,
            int firstClearBoss,
            int thirdStarBonusOnce,
            int replayCoins,
            int initialCoins,
            int idleStartsAfterLevel,
            int idleCoinsPerHourBase,
            int idlePlusPerClearedChapter,
            int idleMaxRate,
            int idleCapHours,
            IList<EconomyUnlockDef> unlocks,
            IList<CosmeticDef> cosmetics = null)
        {
            FirstClearNormal = firstClearNormal;
            FirstClearElite = firstClearElite;
            FirstClearBoss = firstClearBoss;
            ThirdStarBonusOnce = thirdStarBonusOnce;
            ReplayCoins = replayCoins;
            InitialCoins = initialCoins;
            IdleStartsAfterLevel = idleStartsAfterLevel;
            IdleCoinsPerHourBase = idleCoinsPerHourBase;
            IdlePlusPerClearedChapter = idlePlusPerClearedChapter;
            IdleMaxRate = idleMaxRate;
            IdleCapHours = idleCapHours;
            Unlocks = new ReadOnlyCollection<EconomyUnlockDef>(
                unlocks != null ? new List<EconomyUnlockDef>(unlocks) : new List<EconomyUnlockDef>());
            Cosmetics = new ReadOnlyCollection<CosmeticDef>(
                cosmetics != null ? new List<CosmeticDef>(cosmetics) : new List<CosmeticDef>());

            _cosmeticsById = new Dictionary<string, CosmeticDef>(StringComparer.Ordinal);
            for (int i = 0; i < Cosmetics.Count; i++)
            {
                CosmeticDef c = Cosmetics[i];
                if (c != null && !string.IsNullOrEmpty(c.Id))
                {
                    _cosmeticsById[c.Id] = c;
                }
            }
        }

        public CosmeticDef GetCosmetic(string id)
        {
            CosmeticDef def;
            if (!string.IsNullOrEmpty(id) && _cosmeticsById.TryGetValue(id, out def))
            {
                return def;
            }
            return null;
        }
    }

    public sealed class FixedOfferSet
    {
        private readonly Dictionary<string, Dictionary<Faction, IReadOnlyList<IReadOnlyList<string>>>> _byNode;

        public FixedOfferSet(
            Dictionary<string, Dictionary<Faction, IReadOnlyList<IReadOnlyList<string>>>> byNode)
        {
            _byNode = byNode ?? new Dictionary<string, Dictionary<Faction, IReadOnlyList<IReadOnlyList<string>>>>(StringComparer.Ordinal);
        }

        public bool TryGetShops(string nodeId, Faction pack, out IReadOnlyList<IReadOnlyList<string>> shops)
        {
            shops = null;
            Dictionary<Faction, IReadOnlyList<IReadOnlyList<string>>> byPack;
            if (!_byNode.TryGetValue(nodeId, out byPack))
            {
                return false;
            }
            return byPack.TryGetValue(pack, out shops);
        }

        public IEnumerable<string> NodeIds
        {
            get { return _byNode.Keys; }
        }

        public bool TryGetPacksForNode(string nodeId, out IEnumerable<Faction> packs)
        {
            packs = null;
            Dictionary<Faction, IReadOnlyList<IReadOnlyList<string>>> byPack;
            if (!_byNode.TryGetValue(nodeId, out byPack))
            {
                return false;
            }
            packs = byPack.Keys;
            return true;
        }
    }

    public sealed class ContentCatalog
    {
        private readonly Dictionary<string, UnitDef> _unitsById;
        private readonly Dictionary<int, TierDef> _tiersByNumber;
        private readonly Dictionary<FortRule, FortDef> _fortsByRule;
        private readonly Dictionary<string, NodeDef> _nodesById;

        public string ContentVersion { get; }
        public IReadOnlyList<UnitDef> Units { get; }
        public IReadOnlyList<TierDef> Tiers { get; }
        public AffinityDef Affinity { get; }
        public IReadOnlyList<FortDef> Forts { get; }
        public int FortPhase2TickCap { get; }
        public IReadOnlyList<NodeDef> Nodes { get; }
        public EconomyDef Economy { get; }
        public FixedOfferSet FixedOffers { get; }
        public int PlayerTierMaxAtLaunch { get; }
        public IReadOnlyDictionary<int, int> TierUnlocks { get; }

        public ContentCatalog(
            string contentVersion,
            IList<UnitDef> units,
            IList<TierDef> tiers,
            AffinityDef affinity,
            IList<FortDef> forts,
            int fortPhase2TickCap,
            IList<NodeDef> nodes,
            EconomyDef economy,
            FixedOfferSet fixedOffers,
            int playerTierMaxAtLaunch,
            IDictionary<int, int> tierUnlocks)
        {
            ContentVersion = contentVersion ?? "v1";
            Units = new ReadOnlyCollection<UnitDef>(new List<UnitDef>(units));
            Tiers = new ReadOnlyCollection<TierDef>(new List<TierDef>(tiers));
            Affinity = affinity;
            Forts = new ReadOnlyCollection<FortDef>(new List<FortDef>(forts));
            FortPhase2TickCap = fortPhase2TickCap;
            Nodes = new ReadOnlyCollection<NodeDef>(new List<NodeDef>(nodes));
            Economy = economy;
            FixedOffers = fixedOffers ?? new FixedOfferSet(null);
            PlayerTierMaxAtLaunch = playerTierMaxAtLaunch;
            TierUnlocks = new ReadOnlyDictionary<int, int>(
                tierUnlocks != null ? new Dictionary<int, int>(tierUnlocks) : new Dictionary<int, int>());

            _unitsById = new Dictionary<string, UnitDef>(StringComparer.Ordinal);
            for (int i = 0; i < Units.Count; i++)
            {
                _unitsById[Units[i].Id] = Units[i];
            }

            _tiersByNumber = new Dictionary<int, TierDef>();
            for (int i = 0; i < Tiers.Count; i++)
            {
                _tiersByNumber[Tiers[i].Tier] = Tiers[i];
            }

            _fortsByRule = new Dictionary<FortRule, FortDef>();
            for (int i = 0; i < Forts.Count; i++)
            {
                _fortsByRule[Forts[i].Rule] = Forts[i];
            }

            _nodesById = new Dictionary<string, NodeDef>(StringComparer.Ordinal);
            for (int i = 0; i < Nodes.Count; i++)
            {
                _nodesById[Nodes[i].Id] = Nodes[i];
            }
        }

        public UnitDef GetUnit(string id)
        {
            UnitDef unit;
            if (id != null && _unitsById.TryGetValue(id, out unit))
            {
                return unit;
            }
            return null;
        }

        public TierDef GetTier(int tier)
        {
            TierDef def;
            if (_tiersByNumber.TryGetValue(tier, out def))
            {
                return def;
            }
            return null;
        }

        public FortDef GetFort(FortRule rule)
        {
            FortDef def;
            if (_fortsByRule.TryGetValue(rule, out def))
            {
                return def;
            }
            return null;
        }

        public NodeDef GetNode(string id)
        {
            NodeDef def;
            if (id != null && _nodesById.TryGetValue(id, out def))
            {
                return def;
            }
            return null;
        }

        public List<string> ExpandAllowedUnitIds(NodeDef node)
        {
            var set = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < node.Allowed.Count; i++)
            {
                string entry = node.Allowed[i];
                if (string.Equals(entry, "ALL_EMBER", StringComparison.Ordinal))
                {
                    AddFactionUnits(set, Faction.Ember);
                }
                else if (string.Equals(entry, "ALL_GROVE", StringComparison.Ordinal))
                {
                    AddFactionUnits(set, Faction.Grove);
                }
                else if (string.Equals(entry, "ALL_FROST", StringComparison.Ordinal))
                {
                    AddFactionUnits(set, Faction.Frost);
                }
                else if (_unitsById.ContainsKey(entry))
                {
                    set.Add(entry);
                }
            }
            var list = new List<string>(set);
            list.Sort(StringComparer.Ordinal);
            return list;
        }

        private void AddFactionUnits(HashSet<string> target, Faction faction)
        {
            for (int i = 0; i < Units.Count; i++)
            {
                if (Units[i].Faction == faction)
                {
                    target.Add(Units[i].Id);
                }
            }
        }
    }
}
