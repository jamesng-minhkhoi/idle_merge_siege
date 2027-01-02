using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace IMS.Domain
{
    /// <summary>Shield and heal totals of one side, for balance reports. Nothing in the rules reads them.</summary>
    public sealed class BuffStats
    {
        public int ShieldGranted, ShieldDenied;
        public int MaxSquadShield, MaxSideShield;
        /// <summary>External heals: requested = actual + overheal + denied.</summary>
        public int HealRequested, HealActual, Overheal, HealDenied;
        /// <summary>A Treant's own Roots heal.</summary>
        public int SelfHeal;
    }

    public sealed class FieldResult
    {
        public BuffStats PlayerBuffs { get; set; }
        public BuffStats EnemyBuffs { get; set; }

        public bool Won { get; }
        public bool TimedOut { get; }
        public int TicksElapsed { get; }
        public int InitialPlayerCount { get; }
        public int LivingPlayerCount { get; }
        public int InitialEnemyCount { get; }
        public int ClearedEnemyCount { get; }
        public bool PlayerRoleSynergyActive { get; }
        public IReadOnlyList<Combatant> FinalCombatants { get; }
        public IReadOnlyList<BattleEvent> Events { get; }

        public FieldResult(
            bool won,
            bool timedOut,
            int ticksElapsed,
            int initialPlayerCount,
            int livingPlayerCount,
            int initialEnemyCount,
            int clearedEnemyCount,
            bool playerRoleSynergyActive,
            IList<Combatant> finalCombatants,
            IList<BattleEvent> events)
        {
            Won = won;
            TimedOut = timedOut;
            TicksElapsed = ticksElapsed;
            InitialPlayerCount = initialPlayerCount;
            LivingPlayerCount = livingPlayerCount;
            InitialEnemyCount = initialEnemyCount;
            ClearedEnemyCount = clearedEnemyCount;
            PlayerRoleSynergyActive = playerRoleSynergyActive;
            FinalCombatants = new ReadOnlyCollection<Combatant>(new List<Combatant>(finalCombatants));
            Events = new ReadOnlyCollection<BattleEvent>(new List<BattleEvent>(events));
        }

        public List<Combatant> GetLivingPlayers()
        {
            var list = new List<Combatant>();
            for (int i = 0; i < FinalCombatants.Count; i++)
            {
                Combatant c = FinalCombatants[i];
                if (c.Side == TeamSide.Player && c.Alive)
                {
                    list.Add(c);
                }
            }
            list.Sort((a, b) => a.Id.CompareTo(b.Id));
            return list;
        }
    }

    public static class FieldSim
    {
        public const int MaxTicks = 20;
        public const int EnemyIdStart = 1001;
        public const int SynergyUnlockLevel = 12;

        private enum IntentKind
        {
            Idle,
            Skip,
            Step,
            Heal,
            Ward,
            Attack
        }

        private struct SquadIntent
        {
            public int ActorId;
            public IntentKind Kind;
            public int TargetId;
            public int DestSlot;
            public int Amount;
        }

        private sealed class UnitSnapshot
        {
            public int Id;
            public TeamSide Side;
            public string UnitId;
            public int Slot;
            public int Hp;
            public int MaxHp;
            public bool Alive;
            public bool Chilled;
            public int ActionCount;
            public UnitDef Unit;
            public int Tier;
            public int Attack;
            public int LockedTargetId;
            public int Shield;
        }

        public static FieldResult Run(
            ContentCatalog catalog,
            NodeDef node,
            IReadOnlyList<SquadInit> playerSquads,
            CombatProfile profile = null)
        {
            var enemies = new List<SquadInit>(node.Enemies.Count);
            for (int i = 0; i < node.Enemies.Count; i++)
            {
                EnemySpawnDef sp = node.Enemies[i];
                enemies.Add(new SquadInit(EnemyIdStart + i, sp.UnitId, sp.Tier, sp.Slot));
            }
            return Run(catalog, node.Level, playerSquads, enemies, MaxTicks, profile);
        }

        public static FieldResult Run(
            ContentCatalog catalog,
            int level,
            IReadOnlyList<SquadInit> playerSquads,
            IReadOnlyList<SquadInit> enemySquads,
            int maxTicks = MaxTicks,
            CombatProfile profile = null)
        {
            if (catalog == null)
            {
                throw new ArgumentNullException(nameof(catalog));
            }
            profile = profile ?? CombatProfile.Legacy;

            var combatants = new List<Combatant>();
            var events = new List<BattleEvent>();

            if (playerSquads != null)
            {
                for (int i = 0; i < playerSquads.Count; i++)
                {
                    SquadInit s = playerSquads[i];
                    UnitDef unit = catalog.GetUnit(s.UnitId);
                    TierDef tier = catalog.GetTier(s.Tier);
                    int maxHp = FixedMath.SquadHp(unit, tier);
                    int atk = FixedMath.SquadAttack(unit, tier);
                    combatants.Add(new Combatant(s.Id, TeamSide.Player, unit, s.Tier, s.Slot, maxHp, atk));
                }
            }

            if (enemySquads != null)
            {
                for (int i = 0; i < enemySquads.Count; i++)
                {
                    SquadInit s = enemySquads[i];
                    UnitDef unit = catalog.GetUnit(s.UnitId);
                    TierDef tier = catalog.GetTier(s.Tier);
                    int maxHp = FixedMath.SquadHp(unit, tier);
                    int atk = FixedMath.SquadAttack(unit, tier);
                    combatants.Add(new Combatant(s.Id, TeamSide.Enemy, unit, s.Tier, s.Slot, maxHp, atk));
                }
            }

            combatants.Sort((a, b) => a.Id.CompareTo(b.Id));

            int initialPlayers = CountSide(combatants, TeamSide.Player, false);
            int initialEnemies = CountSide(combatants, TeamSide.Enemy, false);

            bool roleSynergyActive = false;
            if (level >= SynergyUnlockLevel)
            {
                var playerRoles = new HashSet<UnitRole>();
                for (int i = 0; i < combatants.Count; i++)
                {
                    if (combatants[i].Side == TeamSide.Player)
                    {
                        playerRoles.Add(combatants[i].Unit.Role);
                    }
                }
                roleSynergyActive = playerRoles.Count >= 3;
            }

            events.Add(new BattleEvent(BattleEventType.PhaseStart, BattlePhase.Field, 0, 0, 0, 0, 0, "FieldStart"));

            var buffs = new[] { new BuffStats(), new BuffStats() };

            // Phase start shields (G01 Roots, F01 Guard).
            for (int i = 0; i < combatants.Count; i++)
            {
                Combatant c = combatants[i];
                c.StartedSoloColumn = !HasAllyInColumn(combatants, c);
                if (string.Equals(c.Unit.Id, "G01", StringComparison.Ordinal) && profile.TreantHealPermille == 0)
                {
                    int roots = GrantShield(c, 2, profile, buffs);
                    events.Add(new BattleEvent(BattleEventType.Shield, BattlePhase.Field, 0, c.Id, c.Id, roots, c.Hp, "Roots"));
                }
                else if (string.Equals(c.Unit.Id, "F01", StringComparison.Ordinal))
                {
                    int guard = GrantShield(c, 2, profile, buffs);
                    events.Add(new BattleEvent(BattleEventType.Shield, BattlePhase.Field, 0, c.Id, c.Id, guard, c.Hp, "Guard"));
                }
            }

            // Synergy from L12, both sides: 2+ different unit types of one faction -> +1 shield to each squad of that faction.
            if (level >= SynergyUnlockLevel)
            {
                ApplyFactionSynergy(combatants, TeamSide.Player, events, profile, buffs);
                ApplyFactionSynergy(combatants, TeamSide.Enemy, events, profile, buffs);
            }
            NoteSideShield(combatants, buffs);

            // Immediate check for empty enemy or player board.
            if (initialEnemies == 0 && initialPlayers > 0)
            {
                events.Add(new BattleEvent(BattleEventType.End, BattlePhase.Field, 0, 0, 0, 0, 0, "FieldWon"));
                return WithBuffs(new FieldResult(true, false, 0, initialPlayers, initialPlayers, 0, 0, roleSynergyActive, combatants, events), buffs);
            }
            if (initialPlayers == 0)
            {
                events.Add(new BattleEvent(BattleEventType.End, BattlePhase.Field, 0, 0, 0, 0, 0, "FieldLost"));
                return WithBuffs(new FieldResult(false, false, 0, 0, 0, initialEnemies, 0, roleSynergyActive, combatants, events), buffs);
            }

            var byId = new Dictionary<int, Combatant>(combatants.Count);
            for (int i = 0; i < combatants.Count; i++)
            {
                byId[combatants[i].Id] = combatants[i];
            }

            int ticksElapsed = 0;
            bool won = false;
            bool timedOut = false;

            for (int tick = 1; tick <= maxTicks; tick++)
            {
                ticksElapsed = tick;

                // 1. Expire statuses (Chilled expires when consumed on Skip so it skips the next action).
                // 2. Build one snapshot for all decisions.
                var snapshot = BuildSnapshot(combatants);
                var snapById = new Dictionary<int, UnitSnapshot>(snapshot.Count);
                for (int i = 0; i < snapshot.Count; i++)
                {
                    snapById[snapshot[i].Id] = snapshot[i];
                }

                // A ranged lock is dropped as soon as its target is dead or out of range, even while chilled.
                for (int i = 0; i < snapshot.Count; i++)
                {
                    UnitSnapshot actor = snapshot[i];
                    if (actor.Alive && actor.LockedTargetId != 0 && FindLockedTarget(snapshot, actor) == null)
                    {
                        actor.LockedTargetId = 0;
                        byId[actor.Id].LockedTargetId = 0;
                    }
                }

                var intents = new List<SquadIntent>(snapshot.Count);
                for (int i = 0; i < snapshot.Count; i++)
                {
                    UnitSnapshot actor = snapshot[i];
                    if (!actor.Alive)
                    {
                        continue;
                    }
                    SquadIntent decided = DecideIntent(actor, snapshot, profile, true);
                    if (decided.Kind == IntentKind.Ward)
                    {
                        // Later Spirits in this tick see the shield already promised.
                        UnitSnapshot warded = snapById[decided.TargetId];
                        warded.Shield = profile.ShieldKeepsStrongest
                            ? Math.Max(warded.Shield, decided.Amount)
                            : warded.Shield + decided.Amount;
                    }
                    if (decided.Kind == IntentKind.Attack && UsesRangedTargeting(actor))
                    {
                        byId[actor.Id].LockedTargetId = decided.TargetId;
                    }
                    intents.Add(decided);
                }

                // 3. Resolve steps in ascending squad ID order.
                for (int i = 0; i < intents.Count; i++)
                {
                    SquadIntent intent = intents[i];
                    if (intent.Kind != IntentKind.Step)
                    {
                        continue;
                    }
                    // Decide again from current positions, so two squads never side-step past each other.
                    List<UnitSnapshot> current = BuildSnapshot(combatants);
                    // Support was already ruled out for this actor; only its position is decided again.
                    SquadIntent now = DecideIntent(current.Find(u => u.Id == intent.ActorId), current, profile, false);
                    if (now.Kind != IntentKind.Step)
                    {
                        continue;
                    }
                    Combatant actor = byId[intent.ActorId];
                    actor.Slot = now.DestSlot;
                    events.Add(new BattleEvent(BattleEventType.Step, BattlePhase.Field, tick, actor.Id, actor.Id, now.DestSlot, actor.Hp));
                }

                // 4. Apply skips, heals, wards, and attacks from snapshot together (ascending ID order).
                // Apply Skips, Heals, and Wards before Attacks so simultaneous heals/wards apply with the tick's hits.
                var strongestHeal = new Dictionary<int, int>();
                for (int i = 0; i < intents.Count; i++)
                {
                    SquadIntent intent = intents[i];
                    Combatant actor = byId[intent.ActorId];
                    if (intent.Kind == IntentKind.Skip)
                    {
                        actor.Chilled = false;
                        events.Add(new BattleEvent(BattleEventType.Skip, BattlePhase.Field, tick, actor.Id, actor.Id, 0, actor.Hp, "Chilled"));
                    }
                    else if (intent.Kind == IntentKind.Heal)
                    {
                        Combatant target = byId[intent.TargetId];
                        int actual = Math.Min(target.MaxHp - target.Hp, intent.Amount);
                        if (actual < 0)
                        {
                            actual = 0;
                        }
                        BuffStats stats = buffs[(int)target.Side];
                        stats.HealRequested += intent.Amount;
                        stats.Overheal += intent.Amount - actual;
                        if (profile.HealKeepsStrongest)
                        {
                            // Ascending squad ID: a later heal only tops up to its own strength.
                            int earlier;
                            strongestHeal.TryGetValue(target.Id, out earlier);
                            int allowed = Math.Min(actual, Math.Max(0, intent.Amount - earlier));
                            stats.HealDenied += actual - allowed;
                            actual = allowed;
                            strongestHeal[target.Id] = Math.Max(earlier, intent.Amount);
                        }
                        stats.HealActual += actual;
                        target.Hp += actual;
                        actor.ActionCount++;
                        events.Add(new BattleEvent(BattleEventType.Heal, BattlePhase.Field, tick, actor.Id, target.Id, actual, target.Hp));
                    }
                    else if (intent.Kind == IntentKind.Ward)
                    {
                        Combatant target = byId[intent.TargetId];
                        // Tier Ward experiments re-check the live shield. A planned ward uses the action even if
                        // it would add nothing.
                        int grant = profile.WardScalesWithTier
                            ? TierWardAmount(target.Shield, actor.Tier, profile)
                            : intent.Amount;
                        actor.ActionCount++;
                        int gain = GrantShield(target, grant, profile, buffs);
                        if (gain > 0)
                        {
                            events.Add(new BattleEvent(BattleEventType.Ward, BattlePhase.Field, tick, actor.Id, target.Id, gain, target.Hp));
                        }
                    }
                }

                NoteSideShield(combatants, buffs);

                for (int i = 0; i < intents.Count; i++)
                {
                    SquadIntent intent = intents[i];
                    if (intent.Kind != IntentKind.Attack)
                    {
                        continue;
                    }

                    Combatant attacker = byId[intent.ActorId];
                    Combatant target = byId[intent.TargetId];
                    UnitSnapshot attackerSnap = snapById[intent.ActorId];
                    UnitSnapshot targetSnap = snapById[intent.TargetId];

                    int affinityPermille = catalog.Affinity.GetPermille(attacker.Unit.Faction, target.Unit.Faction);
                    int dmg = FixedMath.MulPermille(attacker.Attack, affinityPermille);
                    if (dmg < 1)
                    {
                        dmg = 1;
                    }

                    // Flat bonuses.
                    if (string.Equals(attacker.Unit.Id, "E02", StringComparison.Ordinal) && !attacker.VanguardUsed)
                    {
                        dmg += 1;
                        attacker.VanguardUsed = true;
                    }
                    if (string.Equals(attacker.Unit.Id, "F03", StringComparison.Ordinal)
                        && IsSturdy(profile.Golem, snapshot, attackerSnap, attacker.StartedSoloColumn))
                    {
                        dmg += 1;
                        attacker.SturdyHits++;
                    }

                    // Reductions (stack / add up).
                    int reduction = 0;
                    if (string.Equals(target.Unit.Id, "G04", StringComparison.Ordinal) && !target.ArmorUsed)
                    {
                        reduction += 2;
                        target.ArmorUsed = true;
                        events.Add(new BattleEvent(BattleEventType.Shield, BattlePhase.Field, tick, target.Id, target.Id, 2, target.Hp, "Armor"));
                    }

                    // E01 Guard aura: once per phase, first hit on nearest living ally (not itself, cell distance, tie lowest ID).
                    for (int g = 0; g < combatants.Count; g++)
                    {
                        Combatant guardian = combatants[g];
                        if (guardian.Side != target.Side || guardian.Id == target.Id || guardian.GuardAuraUsed)
                        {
                            continue;
                        }
                        if (!string.Equals(guardian.Unit.Id, "E01", StringComparison.Ordinal))
                        {
                            continue;
                        }
                        UnitSnapshot guardianSnap = snapById[guardian.Id];
                        if (!guardianSnap.Alive)
                        {
                            continue;
                        }
                        bool protects;
                        bool allyBehind = profile.GuardProtectsBehind
                            && BoardGeometry.RowOf(guardianSnap.Slot) == 0
                            && IsSlotOccupiedSnapshot(snapshot, guardianSnap.Side,
                                BoardGeometry.SlotOf(1, BoardGeometry.ColOf(guardianSnap.Slot)), guardianSnap.Id);
                        if (profile.GuardProtectsBehind && (allyBehind || !profile.GuardFallsBackToNearest))
                        {
                            protects = allyBehind
                                && targetSnap.Slot == BoardGeometry.SlotOf(1, BoardGeometry.ColOf(guardianSnap.Slot));
                        }
                        else
                        {
                            UnitSnapshot protectedAlly = FindNearestLivingAllyByCells(snapshot, guardianSnap, profile.GuardTieByPosition);
                            protects = protectedAlly != null && protectedAlly.Id == target.Id;
                        }
                        if (protects)
                        {
                            reduction += 2;
                            guardian.GuardAuraUsed = true;
                            events.Add(new BattleEvent(BattleEventType.Shield, BattlePhase.Field, tick, guardian.Id, target.Id, 2, target.Hp, "GuardAura"));
                        }
                    }

                    dmg -= reduction;
                    if (dmg < 1)
                    {
                        dmg = 1;
                    }

                    bool shieldedBeforeHit = target.Shield > 0;
                    int absorbed = Math.Min(target.Shield, dmg);
                    target.Shield -= absorbed;
                    int hpDmg = dmg - absorbed;
                    target.Hp -= hpDmg;
                    if (target.Hp < 0)
                    {
                        target.Hp = 0;
                    }

                    attacker.ActionCount++;
                    attacker.AttackCount++;
                    events.Add(new BattleEvent(BattleEventType.Attack, BattlePhase.Field, tick, attacker.Id, target.Id, dmg, target.Hp));

                    // F02 Chill: the target skips its next action. Once per battle, or (experiment) on attacks
                    // 1, 5, 9... but never on a squad that is skipping this tick or is already chilled.
                    bool chills = false;
                    if (string.Equals(attacker.Unit.Id, "F02", StringComparison.Ordinal))
                    {
                        chills = profile.WitchChillsEveryFourth
                            ? (attacker.AttackCount - 1) % 4 == 0 && !targetSnap.Chilled && !target.Chilled
                            : !attacker.ChillUsed;
                    }
                    if (chills)
                    {
                        attacker.ChillUsed = true;
                        bool resisted = false;
                        if (profile.IceKnightChillResist
                            && string.Equals(target.Unit.Id, "F01", StringComparison.Ordinal)
                            && !target.ChillResistUsed)
                        {
                            // Only the first incoming Chill can be resisted.
                            target.ChillResistUsed = true;
                            resisted = shieldedBeforeHit;
                        }
                        if (resisted)
                        {
                            events.Add(new BattleEvent(BattleEventType.Shield, BattlePhase.Field, tick, target.Id, target.Id, 0, target.Hp, "ChillResist"));
                        }
                        else
                        {
                            target.Chilled = true;
                            events.Add(new BattleEvent(BattleEventType.Chill, BattlePhase.Field, tick, attacker.Id, target.Id, 1, target.Hp));
                        }
                    }

                    // E03 Splash: 35% of damage dealt (half-up, min 1) hits one living enemy orthogonally next to target; lowest ID.
                    if (string.Equals(attacker.Unit.Id, "E03", StringComparison.Ordinal))
                    {
                        UnitSnapshot splashSnap = FindSplashTarget(snapshot, targetSnap);
                        if (splashSnap != null)
                        {
                            int splashDmg = FixedMath.MulPermille(dmg, 350);
                            if (splashDmg < 1)
                            {
                                splashDmg = 1;
                            }
                            Combatant splashTarget = byId[splashSnap.Id];
                            int splashAbsorbed = Math.Min(splashTarget.Shield, splashDmg);
                            splashTarget.Shield -= splashAbsorbed;
                            int splashHpDmg = splashDmg - splashAbsorbed;
                            splashTarget.Hp -= splashHpDmg;
                            if (splashTarget.Hp < 0)
                            {
                                splashTarget.Hp = 0;
                            }
                            events.Add(new BattleEvent(BattleEventType.Splash, BattlePhase.Field, tick, attacker.Id, splashTarget.Id, splashDmg, splashTarget.Hp));
                        }
                    }
                }

                // Treant experiment: after all of this tick's hits, one heal per battle below half HP.
                // A lethal tick is never healed.
                if (profile.TreantHealPermille > 0)
                {
                    for (int i = 0; i < combatants.Count; i++)
                    {
                        Combatant c = combatants[i];
                        if (!c.Alive || c.Hp <= 0 || c.RootsHealUsed || c.Hp * 2 >= c.MaxHp
                            || !string.Equals(c.Unit.Id, "G01", StringComparison.Ordinal))
                        {
                            continue;
                        }
                        c.RootsHealUsed = true;
                        int heal = Math.Min(c.MaxHp - c.Hp, FixedMath.MulPermille(c.MaxHp, profile.TreantHealPermille));
                        c.Hp += heal;
                        buffs[(int)c.Side].SelfHeal += heal;
                        events.Add(new BattleEvent(BattleEventType.Heal, BattlePhase.Field, tick, c.Id, c.Id, heal, c.Hp, "Roots"));
                    }
                }

                // Simultaneous deaths at end of tick (ascending ID order).
                for (int i = 0; i < combatants.Count; i++)
                {
                    Combatant c = combatants[i];
                    if (c.Alive && c.Hp <= 0)
                    {
                        c.Alive = false;
                        events.Add(new BattleEvent(BattleEventType.Death, BattlePhase.Field, tick, 0, c.Id, 0, 0));
                    }
                }

                int livingPlayers = CountSide(combatants, TeamSide.Player, true);
                int livingEnemies = CountSide(combatants, TeamSide.Enemy, true);

                if (livingEnemies == 0 && livingPlayers > 0)
                {
                    won = true;
                    break;
                }
                if (livingPlayers == 0)
                {
                    won = false;
                    break;
                }
                if (tick == maxTicks)
                {
                    won = false;
                    timedOut = true;
                }
            }

            int finalLivingPlayers = CountSide(combatants, TeamSide.Player, true);
            int finalLivingEnemies = CountSide(combatants, TeamSide.Enemy, true);
            int clearedEnemies = initialEnemies - finalLivingEnemies;

            string endDetail = won ? "FieldWon" : (timedOut ? "FieldTimeout" : "FieldLost");
            events.Add(new BattleEvent(BattleEventType.End, BattlePhase.Field, ticksElapsed, 0, 0, clearedEnemies, finalLivingPlayers, endDetail));

            return WithBuffs(new FieldResult(
                won,
                timedOut,
                ticksElapsed,
                initialPlayers,
                finalLivingPlayers,
                initialEnemies,
                clearedEnemies,
                roleSynergyActive,
                combatants,
                events), buffs);
        }

        private static FieldResult WithBuffs(FieldResult result, BuffStats[] buffs)
        {
            result.PlayerBuffs = buffs[(int)TeamSide.Player];
            result.EnemyBuffs = buffs[(int)TeamSide.Enemy];
            return result;
        }

        // Returns what the shield actually rose by.
        private static int GrantShield(Combatant target, int amount, CombatProfile profile, BuffStats[] buffs)
        {
            int gain = profile.ShieldKeepsStrongest ? Math.Max(0, amount - target.Shield) : amount;
            BuffStats stats = buffs[(int)target.Side];
            stats.ShieldGranted += gain;
            stats.ShieldDenied += amount - gain;
            target.Shield += gain;
            stats.MaxSquadShield = Math.Max(stats.MaxSquadShield, target.Shield);
            return gain;
        }

        private static void NoteSideShield(List<Combatant> combatants, BuffStats[] buffs)
        {
            int player = 0, enemy = 0;
            for (int i = 0; i < combatants.Count; i++)
            {
                Combatant c = combatants[i];
                if (!c.Alive) continue;
                if (c.Side == TeamSide.Player) player += c.Shield; else enemy += c.Shield;
            }
            BuffStats p = buffs[(int)TeamSide.Player], e = buffs[(int)TeamSide.Enemy];
            p.MaxSideShield = Math.Max(p.MaxSideShield, player);
            e.MaxSideShield = Math.Max(e.MaxSideShield, enemy);
        }

        private static void ApplyFactionSynergy(List<Combatant> combatants, TeamSide side, List<BattleEvent> events,
            CombatProfile profile, BuffStats[] buffs)
        {
            var distinctByFaction = new Dictionary<Faction, HashSet<string>>();
            for (int i = 0; i < combatants.Count; i++)
            {
                Combatant c = combatants[i];
                if (c.Side != side)
                {
                    continue;
                }
                HashSet<string> set;
                if (!distinctByFaction.TryGetValue(c.Unit.Faction, out set))
                {
                    set = new HashSet<string>(StringComparer.Ordinal);
                    distinctByFaction[c.Unit.Faction] = set;
                }
                set.Add(c.Unit.Id);
            }

            for (int i = 0; i < combatants.Count; i++)
            {
                Combatant c = combatants[i];
                if (c.Side != side)
                {
                    continue;
                }
                HashSet<string> types;
                if (distinctByFaction.TryGetValue(c.Unit.Faction, out types) && types.Count >= 2)
                {
                    int gain = GrantShield(c, 1, profile, buffs);
                    if (gain > 0)
                        events.Add(new BattleEvent(BattleEventType.Synergy, BattlePhase.Field, 0, c.Id, c.Id, gain, c.Hp, c.Unit.Faction.ToString()));
                }
            }
        }

        private static List<UnitSnapshot> BuildSnapshot(List<Combatant> combatants)
        {
            var snap = new List<UnitSnapshot>(combatants.Count);
            for (int i = 0; i < combatants.Count; i++)
            {
                Combatant c = combatants[i];
                snap.Add(new UnitSnapshot
                {
                    Id = c.Id,
                    Side = c.Side,
                    UnitId = c.Unit.Id,
                    Slot = c.Slot,
                    Hp = c.Hp,
                    MaxHp = c.MaxHp,
                    Alive = c.Alive,
                    Chilled = c.Chilled,
                    ActionCount = c.ActionCount,
                    Unit = c.Unit,
                    Tier = c.Tier,
                    Attack = c.Attack,
                    LockedTargetId = c.LockedTargetId,
                    Shield = c.Shield
                });
            }
            return snap;
        }

        private static SquadIntent DecideIntent(UnitSnapshot actor, List<UnitSnapshot> snapshot, CombatProfile profile, bool support)
        {
            if (actor.Chilled)
            {
                return new SquadIntent { ActorId = actor.Id, Kind = IntentKind.Skip, TargetId = actor.Id };
            }

            // Support actions on every 3rd action.
            if (support && (actor.ActionCount + 1) % 3 == 0)
            {
                if (string.Equals(actor.UnitId, "G03", StringComparison.Ordinal))
                {
                    UnitSnapshot wounded = FindMostWoundedAllyInRatio(snapshot, actor.Side);
                    if (wounded != null)
                    {
                        return new SquadIntent
                        {
                            ActorId = actor.Id,
                            Kind = IntentKind.Heal,
                            TargetId = wounded.Id,
                            Amount = 2 * actor.Tier
                        };
                    }
                    // Nobody wounded: fall through to attack/step.
                }
                else if (string.Equals(actor.UnitId, "F04", StringComparison.Ordinal))
                {
                    UnitSnapshot lowestHp = FindLowestHpLivingAlly(snapshot, actor.Side);
                    if (lowestHp != null)
                    {
                        int amount = profile.WardScalesWithTier
                            ? TierWardAmount(lowestHp.Shield, actor.Tier, profile)
                            : 2;
                        if (amount > 0)
                        {
                            return new SquadIntent
                            {
                                ActorId = actor.Id,
                                Kind = IntentKind.Ward,
                                TargetId = lowestHp.Id,
                                Amount = amount
                            };
                        }
                        // Shield already full: fall through to attack/step.
                    }
                }
            }

            // Target selection.
            bool furthest = string.Equals(actor.UnitId, "E04", StringComparison.Ordinal);
            UnitSnapshot target = UsesRangedTargeting(actor)
                ? FindLockedTarget(snapshot, actor) ?? FindRangedTarget(snapshot, actor, actor.Unit.Range)
                : FindTargetInRange(snapshot, actor, furthest);
            if (target != null)
            {
                return new SquadIntent
                {
                    ActorId = actor.Id,
                    Kind = IntentKind.Attack,
                    TargetId = target.Id
                };
            }

            // Step: only if nobody is in range.
            // Ranged pursuit uses the same ID-free order as its targeting; it does not lock anything.
            UnitSnapshot nearestEnemy = UsesRangedTargeting(actor)
                ? FindRangedTarget(snapshot, actor, int.MaxValue)
                : FindNearestLivingEnemy(snapshot, actor);
            if (nearestEnemy != null)
            {
                int currentDist = ComputeDistance(snapshot, actor.Side, actor.Slot, nearestEnemy, actor.Id);
                int[] neighbors = BoardGeometry.GetOrthogonalNeighbors(actor.Slot);
                int bestSlot = -1;
                int bestDist = currentDist;

                for (int i = 0; i < neighbors.Length; i++)
                {
                    int candidate = neighbors[i];
                    if (IsSlotOccupiedSnapshot(snapshot, actor.Side, candidate, actor.Id))
                    {
                        continue;
                    }
                    int dist = ComputeDistance(snapshot, actor.Side, candidate, nearestEnemy, actor.Id);
                    if (dist < bestDist)
                    {
                        bestDist = dist;
                        bestSlot = candidate;
                    }
                    else if (dist == bestDist && bestSlot >= 0 && candidate < bestSlot)
                    {
                        bestSlot = candidate;
                    }
                }

                if (bestSlot >= 0)
                {
                    return new SquadIntent
                    {
                        ActorId = actor.Id,
                        Kind = IntentKind.Step,
                        DestSlot = bestSlot
                    };
                }
            }

            return new SquadIntent { ActorId = actor.Id, Kind = IntentKind.Idle };
        }

        private static int GetDepth(List<UnitSnapshot> snapshot, TeamSide side, int slot, int excludeId)
        {
            if (BoardGeometry.RowOf(slot) == 0)
            {
                return 0;
            }
            int frontSlot = BoardGeometry.SlotOf(0, BoardGeometry.ColOf(slot));
            for (int i = 0; i < snapshot.Count; i++)
            {
                UnitSnapshot u = snapshot[i];
                if (u.Alive && u.Side == side && u.Id != excludeId && u.Slot == frontSlot)
                {
                    return 1;
                }
            }
            return 0;
        }

        private static int ComputeDistance(
            List<UnitSnapshot> snapshot,
            TeamSide ownSide,
            int ownSlot,
            UnitSnapshot enemy,
            int excludeOwnId)
        {
            int ownDepth = GetDepth(snapshot, ownSide, ownSlot, excludeOwnId);
            int enemyDepth = GetDepth(snapshot, enemy.Side, enemy.Slot, -1);
            int colDiff = Math.Abs(BoardGeometry.ColOf(ownSlot) - BoardGeometry.ColOf(enemy.Slot));
            return 1 + ownDepth + enemyDepth + colDiff;
        }

        private static UnitSnapshot FindTargetInRange(List<UnitSnapshot> snapshot, UnitSnapshot actor, bool furthest)
        {
            UnitSnapshot best = null;
            int bestDist = furthest ? -1 : int.MaxValue;

            for (int i = 0; i < snapshot.Count; i++)
            {
                UnitSnapshot other = snapshot[i];
                if (!other.Alive || other.Side == actor.Side)
                {
                    continue;
                }
                int dist = ComputeDistance(snapshot, actor.Side, actor.Slot, other, actor.Id);
                if (dist > actor.Unit.Range)
                {
                    continue;
                }

                if (best == null)
                {
                    best = other;
                    bestDist = dist;
                }
                else if (furthest)
                {
                    if (dist > bestDist || (dist == bestDist && other.Id < best.Id))
                    {
                        best = other;
                        bestDist = dist;
                    }
                }
                else
                {
                    if (dist < bestDist || (dist == bestDist && other.Id < best.Id))
                    {
                        best = other;
                        bestDist = dist;
                    }
                }
            }

            return best;
        }

        // Targeting trial: normal attacks of ranged squads. Melee and Phoenix (E04) keep their own rules.
        private static bool UsesRangedTargeting(UnitSnapshot actor)
        {
            return actor.Unit.Range > 1 && !string.Equals(actor.UnitId, "E04", StringComparison.Ordinal);
        }

        private static UnitSnapshot FindLockedTarget(List<UnitSnapshot> snapshot, UnitSnapshot actor)
        {
            if (actor.LockedTargetId == 0)
            {
                return null;
            }
            for (int i = 0; i < snapshot.Count; i++)
            {
                UnitSnapshot other = snapshot[i];
                if (other.Id != actor.LockedTargetId)
                {
                    continue;
                }
                bool eligible = other.Alive && other.Side != actor.Side
                    && ComputeDistance(snapshot, actor.Side, actor.Slot, other, actor.Id) <= actor.Unit.Range;
                return eligible ? other : null;
            }
            return null;
        }

        private static UnitSnapshot FindRangedTarget(List<UnitSnapshot> snapshot, UnitSnapshot actor, int maxDist)
        {
            UnitSnapshot best = null;
            int bestDist = int.MaxValue;

            for (int i = 0; i < snapshot.Count; i++)
            {
                UnitSnapshot other = snapshot[i];
                if (!other.Alive || other.Side == actor.Side)
                {
                    continue;
                }
                int dist = ComputeDistance(snapshot, actor.Side, actor.Slot, other, actor.Id);
                if (dist > maxDist)
                {
                    continue;
                }
                if (best == null || dist < bestDist
                    ||(dist == bestDist && RangedTieRank(actor, other) < RangedTieRank(actor, best)))
                {
                    best = other;
                    bestDist = dist;
                }
            }

            return best;
        }

        // Lower wins: same column, front row, tank, then screen-left to right, then row. Never the squad ID.
        private static int RangedTieRank(UnitSnapshot actor, UnitSnapshot other)
        {
            int col = BoardGeometry.ColOf(other.Slot);
            int row = BoardGeometry.RowOf(other.Slot);
            int rank = col == BoardGeometry.ColOf(actor.Slot) ? 0 : 1;
            rank = rank * 2 + (row == 0 ? 0 : 1);
            rank = rank * 2 + (other.Unit.Role == UnitRole.Tank ? 0 : 1);
            rank = rank * BoardGeometry.ColumnCount + col;
            return rank * BoardGeometry.RowCount + row;
        }

        private static UnitSnapshot FindNearestLivingEnemy(List<UnitSnapshot> snapshot, UnitSnapshot actor)
        {
            UnitSnapshot best = null;
            int bestDist = int.MaxValue;

            for (int i = 0; i < snapshot.Count; i++)
            {
                UnitSnapshot other = snapshot[i];
                if (!other.Alive || other.Side == actor.Side)
                {
                    continue;
                }
                int dist = ComputeDistance(snapshot, actor.Side, actor.Slot, other, actor.Id);
                if (best == null || dist < bestDist || (dist == bestDist && other.Id < best.Id))
                {
                    best = other;
                    bestDist = dist;
                }
            }

            return best;
        }

        private static UnitSnapshot FindMostWoundedAllyInRatio(List<UnitSnapshot> snapshot, TeamSide side)
        {
            UnitSnapshot best = null;
            for (int i = 0; i < snapshot.Count; i++)
            {
                UnitSnapshot u = snapshot[i];
                if (!u.Alive || u.Side != side || u.Hp >= u.MaxHp)
                {
                    continue;
                }
                if (best == null)
                {
                    best = u;
                    continue;
                }
                // Compare u.Hp / u.MaxHp < best.Hp / best.MaxHp via exact integer cross-multiply.
                long lhs = (long)u.Hp * best.MaxHp;
                long rhs = (long)best.Hp * u.MaxHp;
                if (lhs < rhs || (lhs == rhs && u.Id < best.Id))
                {
                    best = u;
                }
            }
            return best;
        }

        private static UnitSnapshot FindLowestHpLivingAlly(List<UnitSnapshot> snapshot, TeamSide side)
        {
            UnitSnapshot best = null;
            for (int i = 0; i < snapshot.Count; i++)
            {
                UnitSnapshot u = snapshot[i];
                if (!u.Alive || u.Side != side)
                {
                    continue;
                }
                if (best == null || u.Hp < best.Hp || (u.Hp == best.Hp && u.Id < best.Id))
                {
                    best = u;
                }
            }
            return best;
        }

        // The grant is 2 x tier (or tier + 1). Strict cap fills up to it; overfill adds all of it while
        // below it. Never removes shield.
        private static int TierWardAmount(int shield, int tier, CombatProfile profile)
        {
            int cap = profile.WardGrantsTierPlusOne ? tier + 1 : 2 * tier;
            // Under strongest-only the full grant is offered; GrantShield keeps the larger value.
            return shield >= cap ? 0 : (profile.WardMayOverfill || profile.ShieldKeepsStrongest ? cap : cap - shield);
        }

        // Lower wins among equally near allies: same column, front row, then screen-left. Never the squad ID.
        private static int GuardTieRank(UnitSnapshot guard, UnitSnapshot ally)
        {
            int col = BoardGeometry.ColOf(ally.Slot);
            int rank = col == BoardGeometry.ColOf(guard.Slot) ? 0 : 1;
            rank = rank * BoardGeometry.RowCount + BoardGeometry.RowOf(ally.Slot);
            return rank * BoardGeometry.ColumnCount + col;
        }

        private static UnitSnapshot FindNearestLivingAllyByCells(List<UnitSnapshot> snapshot, UnitSnapshot source, bool tieByPosition)
        {
            UnitSnapshot best = null;
            int bestDist = int.MaxValue;
            for (int i = 0; i < snapshot.Count; i++)
            {
                UnitSnapshot u = snapshot[i];
                if (!u.Alive || u.Side != source.Side || u.Id == source.Id)
                {
                    continue;
                }
                int dist = BoardGeometry.CellManhattanDistance(source.Slot, u.Slot);
                if (best == null || dist < bestDist || (dist == bestDist
                    && (tieByPosition ? GuardTieRank(source, u) < GuardTieRank(source, best) : u.Id < best.Id)))
                {
                    best = u;
                    bestDist = dist;
                }
            }
            return best;
        }

        private static UnitSnapshot FindSplashTarget(List<UnitSnapshot> snapshot, UnitSnapshot primaryTarget)
        {
            UnitSnapshot best = null;
            for (int i = 0; i < snapshot.Count; i++)
            {
                UnitSnapshot u = snapshot[i];
                if (!u.Alive || u.Side != primaryTarget.Side || u.Id == primaryTarget.Id)
                {
                    continue;
                }
                if (BoardGeometry.AreOrthogonallyAdjacent(primaryTarget.Slot, u.Slot))
                {
                    if (best == null || u.Id < best.Id)
                    {
                        best = u;
                    }
                }
            }
            return best;
        }

        private static bool HasOtherLivingAllyInColumn(List<UnitSnapshot> snapshot, UnitSnapshot actor)
        {
            int col = BoardGeometry.ColOf(actor.Slot);
            for (int i = 0; i < snapshot.Count; i++)
            {
                UnitSnapshot u = snapshot[i];
                if (u.Alive && u.Side == actor.Side && u.Id != actor.Id && BoardGeometry.ColOf(u.Slot) == col)
                {
                    return true;
                }
            }
            return false;
        }

        private static bool IsSturdy(GolemRule rule, List<UnitSnapshot> snapshot, UnitSnapshot golem, bool startedSolo)
        {
            if (rule == GolemRule.LockedSoloColumn)
            {
                return startedSolo;
            }
            if (rule == GolemRule.AllyBehind)
            {
                return BoardGeometry.RowOf(golem.Slot) == 0
                    && IsSlotOccupiedSnapshot(snapshot, golem.Side, BoardGeometry.SlotOf(1, BoardGeometry.ColOf(golem.Slot)), golem.Id);
            }
            return !HasOtherLivingAllyInColumn(snapshot, golem);
        }

        private static bool HasAllyInColumn(List<Combatant> combatants, Combatant self)
        {
            for (int i = 0; i < combatants.Count; i++)
            {
                Combatant c = combatants[i];
                if (c.Side == self.Side && c.Id != self.Id && BoardGeometry.ColOf(c.Slot) == BoardGeometry.ColOf(self.Slot))
                {
                    return true;
                }
            }
            return false;
        }

        private static bool IsSlotOccupiedSnapshot(List<UnitSnapshot> snapshot, TeamSide side, int slot, int excludeId)
        {
            for (int i = 0; i < snapshot.Count; i++)
            {
                UnitSnapshot u = snapshot[i];
                if (u.Alive && u.Side == side && u.Id != excludeId && u.Slot == slot)
                {
                    return true;
                }
            }
            return false;
        }


        private static int CountSide(List<Combatant> combatants, TeamSide side, bool livingOnly)
        {
            int count = 0;
            for (int i = 0; i < combatants.Count; i++)
            {
                Combatant c = combatants[i];
                if (c.Side == side && (!livingOnly || c.Alive))
                {
                    count++;
                }
            }
            return count;
        }
    }
}
