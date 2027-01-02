using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace IMS.Domain
{
    public sealed class BattleResult
    {
        public string NodeId { get; }
        public bool FieldWon { get; }
        public bool FieldTimedOut { get; }
        public bool SiegeWon { get; }
        public bool Won { get { return FieldWon && SiegeWon; } }
        public int FieldTicks { get; }
        public int SiegeBeats { get; }
        public int InitialPlayers { get; }
        public int LivingPlayers { get; }
        public int InitialEnemies { get; }
        public int ClearedEnemies { get; }
        public int SiegeProgress { get; }
        public int SiegeGoal { get; }
        public int LeftProgress { get; }
        public int LeftGoal { get; }
        public int RightProgress { get; }
        public int RightGoal { get; }
        public int Percent { get; }
        public int Stars { get; }
        public IReadOnlyList<CombatantSummary> FinalCombatants { get; }
        public IReadOnlyList<BattleEvent> Events { get; }

        public BattleResult(
            string nodeId,
            bool fieldWon,
            bool fieldTimedOut,
            bool siegeWon,
            int fieldTicks,
            int siegeBeats,
            int initialPlayers,
            int livingPlayers,
            int initialEnemies,
            int clearedEnemies,
            int siegeProgress,
            int siegeGoal,
            int leftProgress,
            int leftGoal,
            int rightProgress,
            int rightGoal,
            int percent,
            int stars,
            IList<CombatantSummary> finalCombatants,
            IList<BattleEvent> events)
        {
            NodeId = nodeId;
            FieldWon = fieldWon;
            FieldTimedOut = fieldTimedOut;
            SiegeWon = siegeWon;
            FieldTicks = fieldTicks;
            SiegeBeats = siegeBeats;
            InitialPlayers = initialPlayers;
            LivingPlayers = livingPlayers;
            InitialEnemies = initialEnemies;
            ClearedEnemies = clearedEnemies;
            SiegeProgress = siegeProgress;
            SiegeGoal = siegeGoal;
            LeftProgress = leftProgress;
            LeftGoal = leftGoal;
            RightProgress = rightProgress;
            RightGoal = rightGoal;
            Percent = percent;
            Stars = stars;
            FinalCombatants = new ReadOnlyCollection<CombatantSummary>(new List<CombatantSummary>(finalCombatants));
            Events = new ReadOnlyCollection<BattleEvent>(new List<BattleEvent>(events));
        }

        public static int ComputePercent(int clearedEnemies, int initialEnemies, int siegeProgress, int siegeGoal)
        {
            if (initialEnemies <= 0 && siegeGoal <= 0)
            {
                return 100;
            }
            if (initialEnemies <= 0)
            {
                long p = 50L + (50L * siegeProgress) / siegeGoal;
                return FixedMath.Clamp((int)p, 0, 100);
            }
            if (siegeGoal <= 0)
            {
                long p = (50L * clearedEnemies) / initialEnemies + 50L;
                return FixedMath.Clamp((int)p, 0, 100);
            }

            long numerator = (50L * clearedEnemies * siegeGoal) + (50L * siegeProgress * initialEnemies);
            long denominator = (long)initialEnemies * siegeGoal;
            return FixedMath.Clamp((int)(numerator / denominator), 0, 100);
        }

        public static int ComputeStars(bool fieldWon, bool siegeWon, int percent, int livingPlayers, int initialPlayers)
        {
            if (fieldWon && siegeWon)
            {
                if (initialPlayers > 0 && livingPlayers == initialPlayers)
                {
                    return 3;
                }
                return 2;
            }
            if (percent > 0)
            {
                return 1;
            }
            return 0;
        }
    }

    public static class BattleRunner
    {
        public static BattleResult Run(
            ContentCatalog catalog,
            NodeDef node,
            IReadOnlyList<SquadInit> playerSquads,
            CombatProfile profile = null)
        {
            FieldResult field = FieldSim.Run(catalog, node, playerSquads, profile);
            var combinedEvents = new List<BattleEvent>(field.Events);

            bool siegeWon = false;
            int siegeBeats = 0;
            int siegeProgress = 0;
            int leftProgress = 0;
            int leftGoal = node.Fort == FortRule.TWIN ? (node.FortGoal / 2) : node.FortGoal;
            int rightProgress = 0;
            int rightGoal = node.Fort == FortRule.TWIN ? (node.FortGoal - leftGoal) : 0;

            if (field.Won)
            {
                List<Combatant> survivors = field.GetLivingPlayers();
                SiegeResult siege = SiegeSim.Run(
                    node.Fort,
                    node.FortGoal,
                    node.Seed,
                    survivors,
                    field.PlayerRoleSynergyActive,
                    catalog.FortPhase2TickCap,
                    profile);

                siegeWon = siege.Won;
                siegeBeats = siege.BeatsElapsed;
                siegeProgress = siege.Progress;
                leftProgress = siege.LeftProgress;
                leftGoal = siege.LeftGoal;
                rightProgress = siege.RightProgress;
                rightGoal = siege.RightGoal;
                combinedEvents.AddRange(siege.Events);
            }

            int percent = BattleResult.ComputePercent(
                field.ClearedEnemyCount,
                field.InitialEnemyCount,
                siegeProgress,
                node.FortGoal);

            int stars = BattleResult.ComputeStars(
                field.Won,
                siegeWon,
                percent,
                field.LivingPlayerCount,
                field.InitialPlayerCount);

            var summaries = new List<CombatantSummary>(field.FinalCombatants.Count);
            for (int i = 0; i < field.FinalCombatants.Count; i++)
            {
                summaries.Add(new CombatantSummary(field.FinalCombatants[i]));
            }

            return new BattleResult(
                node.Id,
                field.Won,
                field.TimedOut,
                siegeWon,
                field.TicksElapsed,
                siegeBeats,
                field.InitialPlayerCount,
                field.LivingPlayerCount,
                field.InitialEnemyCount,
                field.ClearedEnemyCount,
                siegeProgress,
                node.FortGoal,
                leftProgress,
                leftGoal,
                rightProgress,
                rightGoal,
                percent,
                stars,
                summaries,
                combinedEvents);
        }

        public static BattleResult RunFromDraft(ContentCatalog catalog, DraftSession draft, CombatProfile profile = null)
        {
            List<DraftSquad> deployed = draft.GetDeployedBoardSquads();
            var init = new List<SquadInit>(deployed.Count);
            for (int i = 0; i < deployed.Count; i++)
            {
                DraftSquad s = deployed[i];
                init.Add(new SquadInit(s.Id, s.UnitId, s.Tier, s.Cell.Index));
            }
            return Run(catalog, draft.Node, init, profile);
        }
    }
}
