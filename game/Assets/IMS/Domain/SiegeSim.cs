using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace IMS.Domain
{
    public sealed class SiegeResult
    {
        public bool Won { get; }
        public int BeatsElapsed { get; }
        public int Progress { get; }
        public int Goal { get; }
        public int LeftProgress { get; }
        public int LeftGoal { get; }
        public int RightProgress { get; }
        public int RightGoal { get; }
        public IReadOnlyList<BattleEvent> Events { get; }

        public SiegeResult(
            bool won,
            int beatsElapsed,
            int progress,
            int goal,
            int leftProgress,
            int leftGoal,
            int rightProgress,
            int rightGoal,
            IList<BattleEvent> events)
        {
            Won = won;
            BeatsElapsed = beatsElapsed;
            Progress = progress;
            Goal = goal;
            LeftProgress = leftProgress;
            LeftGoal = leftGoal;
            RightProgress = rightProgress;
            RightGoal = rightGoal;
            Events = new ReadOnlyCollection<BattleEvent>(new List<BattleEvent>(events));
        }
    }

    public static class SiegeSim
    {
        public const int MaxBeats = 12;

        public static SiegeResult Run(
            FortRule fort,
            int goal,
            long nodeSeed,
            IReadOnlyList<Combatant> survivors,
            bool roleSynergyActive,
            int maxBeats = MaxBeats,
            CombatProfile profile = null)
        {
            var events = new List<BattleEvent>();
            var ordered = new List<Combatant>();
            if (survivors != null)
            {
                for (int i = 0; i < survivors.Count; i++)
                {
                    if (survivors[i].Alive)
                    {
                        ordered.Add(survivors[i]);
                    }
                }
            }
            ordered.Sort((a, b) => a.Id.CompareTo(b.Id));

            int leftGoal = fort == FortRule.TWIN ? (goal / 2) : goal;
            int rightGoal = fort == FortRule.TWIN ? (goal - leftGoal) : 0;
            int leftProgress = 0;
            int rightProgress = 0;
            int progress = 0;

            events.Add(new BattleEvent(
                BattleEventType.PhaseStart,
                BattlePhase.Siege,
                0,
                0,
                0,
                goal,
                0,
                "Fort:" + fort.ToString()));

            // Reset phase flags and apply G01 Roots phase-start shield (NOT F01 Guard!).
            for (int i = 0; i < ordered.Count; i++)
            {
                Combatant c = ordered[i];
                c.ResetPhaseFlags();
                if (string.Equals(c.Unit.Id, "G01", StringComparison.Ordinal)
                    && (profile == null || profile.TreantHealPermille == 0))
                {
                    c.Shield += 2;
                    events.Add(new BattleEvent(BattleEventType.Shield, BattlePhase.Siege, 0, c.Id, c.Id, 2, c.Hp, "Roots"));
                }
            }

            if (goal <= 0)
            {
                events.Add(new BattleEvent(BattleEventType.End, BattlePhase.Siege, 0, 0, 0, 0, 0, "SiegeWon"));
                return new SiegeResult(true, 0, 0, 0, 0, leftGoal, 0, rightGoal, events);
            }

            if (ordered.Count == 0)
            {
                events.Add(new BattleEvent(BattleEventType.End, BattlePhase.Siege, 0, 0, 0, 0, 0, "SiegeLost"));
                return new SiegeResult(false, 0, 0, goal, 0, leftGoal, 0, rightGoal, events);
            }

            int beatsElapsed = 0;
            bool won = false;

            for (int beat = 1; beat <= maxBeats; beat++)
            {
                beatsElapsed = beat;
                events.Add(new BattleEvent(BattleEventType.Beat, BattlePhase.Siege, beat, 0, 0, 0, progress));

                // Synergy bonus on beat 1: 3+ different roles on player board give +1 progress on first siege beat.
                if (beat == 1 && roleSynergyActive && progress < goal)
                {
                    if (fort == FortRule.TWIN)
                    {
                        if (leftProgress < leftGoal)
                        {
                            leftProgress++;
                        }
                        else if (rightProgress < rightGoal)
                        {
                            rightProgress++;
                        }
                        progress = leftProgress + rightProgress;
                    }
                    else
                    {
                        progress = Math.Min(goal, progress + 1);
                    }
                    events.Add(new BattleEvent(BattleEventType.Synergy, BattlePhase.Siege, beat, 0, 0, 1, progress, "RoleSynergy"));
                    if (progress >= goal)
                    {
                        won = true;
                        break;
                    }
                }

                for (int i = 0; i < ordered.Count; i++)
                {
                    if (progress >= goal)
                    {
                        break;
                    }

                    Combatant c = ordered[i];
                    if (fort == FortRule.TWIN)
                    {
                        int sealIdx;
                        if (ordered.Count == 1)
                        {
                            sealIdx = (beat % 2 == 1) ? 0 : 1;
                        }
                        else
                        {
                            sealIdx = (i % 2 == 0) ? 0 : 1;
                        }

                        // Redirect to other seal if chosen seal is already complete.
                        if (sealIdx == 0 && leftProgress >= leftGoal)
                        {
                            sealIdx = 1;
                        }
                        else if (sealIdx == 1 && rightProgress >= rightGoal)
                        {
                            sealIdx = 0;
                        }

                        int added = 0;
                        if (sealIdx == 0 && leftProgress < leftGoal)
                        {
                            leftProgress++;
                            added = 1;
                        }
                        else if (sealIdx == 1 && rightProgress < rightGoal)
                        {
                            rightProgress++;
                            added = 1;
                        }
                        progress = leftProgress + rightProgress;
                        events.Add(new BattleEvent(BattleEventType.Contribution, BattlePhase.Siege, beat, c.Id, sealIdx, added, progress));
                    }
                    else
                    {
                        int rawContrib = 1;
                        if (fort == FortRule.RUNE)
                        {
                            Faction preferred = SeedDeriver.GetRunePreferredFaction(nodeSeed);
                            rawContrib = (c.Unit.Faction == preferred) ? 2 : 1;
                        }
                        else if (fort == FortRule.CRYSTAL)
                        {
                            Faction preferred = SeedDeriver.GetCrystalPreferredFaction(nodeSeed, beat);
                            rawContrib = (c.Unit.Faction == preferred) ? 2 : 1;
                        }

                        int before = progress;
                        progress = Math.Min(goal, progress + rawContrib);
                        int added = progress - before;
                        events.Add(new BattleEvent(BattleEventType.Contribution, BattlePhase.Siege, beat, c.Id, 0, added, progress));
                    }
                }

                if (progress >= goal)
                {
                    won = true;
                    break;
                }

                // LIVING regrowth after beats 3, 6, 9 if unfinished.
                if (fort == FortRule.LIVING && (beat == 3 || beat == 6 || beat == 9))
                {
                    int before = progress;
                    progress = Math.Max(0, progress - 1);
                    events.Add(new BattleEvent(BattleEventType.Regrowth, BattlePhase.Siege, beat, 0, 0, before - progress, progress));
                }
            }

            events.Add(new BattleEvent(
                BattleEventType.End,
                BattlePhase.Siege,
                beatsElapsed,
                0,
                0,
                progress,
                goal,
                won ? "SiegeWon" : "SiegeLost"));

            return new SiegeResult(won, beatsElapsed, progress, goal, leftProgress, leftGoal, rightProgress, rightGoal, events);
        }
    }
}
