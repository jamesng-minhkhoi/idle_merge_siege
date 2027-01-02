using System;

namespace IMS.Domain
{
    public enum BattlePhase
    {
        Field = 0,
        Siege = 1
    }

    public enum BattleEventType
    {
        PhaseStart,
        Synergy,
        Shield,
        Step,
        Attack,
        Splash,
        Heal,
        Ward,
        Chill,
        Skip,
        Death,
        Beat,
        Contribution,
        Regrowth,
        End
    }

    public sealed class BattleEvent
    {
        public BattleEventType Type { get; }
        public BattlePhase Phase { get; }
        public int Tick { get; }
        public int SourceId { get; }
        public int TargetId { get; }
        public int Amount { get; }
        public int HpAfter { get; }
        public string Detail { get; }

        public BattleEvent(
            BattleEventType type,
            BattlePhase phase,
            int tick,
            int sourceId,
            int targetId,
            int amount,
            int hpAfter,
            string detail = null)
        {
            Type = type;
            Phase = phase;
            Tick = tick;
            SourceId = sourceId;
            TargetId = targetId;
            Amount = amount;
            HpAfter = hpAfter;
            Detail = detail;
        }
    }

    public enum TeamSide
    {
        Player = 0,
        Enemy = 1
    }

    public sealed class SquadInit
    {
        public int Id { get; }
        public string UnitId { get; }
        public int Tier { get; }
        public int Slot { get; }

        public SquadInit(int id, string unitId, int tier, int slot)
        {
            Id = id;
            UnitId = unitId;
            Tier = tier;
            Slot = slot;
        }
    }

    public sealed class Combatant
    {
        public int Id { get; }
        public TeamSide Side { get; }
        public UnitDef Unit { get; }
        public int Tier { get; }
        public int Slot { get; set; }
        public int MaxHp { get; }
        public int Hp { get; set; }
        public int Attack { get; }
        public int Shield { get; set; }
        public bool Alive { get; set; }
        public bool Chilled { get; set; }
        public int ActionCount { get; set; }
        /// <summary>Enemy a ranged squad is holding (0 = none).</summary>
        public int LockedTargetId { get; set; }

        // Per-phase flags
        public bool GuardAuraUsed { get; set; }
        public bool ArmorUsed { get; set; }

        // Per-battle flags
        public bool VanguardUsed { get; set; }
        public bool ChillUsed { get; set; }
        public bool RootsHealUsed { get; set; }
        public bool ChillResistUsed { get; set; }
        /// <summary>Snow Golem started the battle alone in its column.</summary>
        public bool StartedSoloColumn { get; set; }

        // Counters for balance reports
        public int AttackCount { get; set; }
        public int SturdyHits { get; set; }

        public Combatant(
            int id,
            TeamSide side,
            UnitDef unit,
            int tier,
            int slot,
            int maxHp,
            int attack)
        {
            Id = id;
            Side = side;
            Unit = unit;
            Tier = tier;
            Slot = slot;
            MaxHp = maxHp;
            Hp = maxHp;
            Attack = attack;
            Shield = 0;
            Alive = true;
            Chilled = false;
            ActionCount = 0;
        }

        public void ResetPhaseFlags()
        {
            GuardAuraUsed = false;
            ArmorUsed = false;
        }
    }

    public sealed class CombatantSummary
    {
        public int Id { get; }
        public TeamSide Side { get; }
        public string UnitId { get; }
        public int Tier { get; }
        public int Slot { get; }
        public int Hp { get; }
        public int MaxHp { get; }
        public int Shield { get; }
        public bool Alive { get; }

        public CombatantSummary(Combatant c)
        {
            Id = c.Id;
            Side = c.Side;
            UnitId = c.Unit.Id;
            Tier = c.Tier;
            Slot = c.Slot;
            Hp = c.Hp;
            MaxHp = c.MaxHp;
            Shield = c.Shield;
            Alive = c.Alive;
        }
    }
}
