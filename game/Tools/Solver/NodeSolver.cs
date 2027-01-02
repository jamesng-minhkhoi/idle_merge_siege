using System;
using System.Collections.Generic;
using IMS.Domain;

namespace IMS.Solver
{
    internal static class NodeSolver
    {
        private const int NoviceRuns = 200;
        private const int NormalRuns = 200;

        // Combat rules for every battle in this run. Set once before solving; null = shipped rules.
        public static CombatProfile Profile;

        private static readonly int[] FrontCenterOrder = new int[] { 1, 2, 0, 3 };
        private static readonly int[] RearCenterOrder = new int[] { 5, 6, 4, 7 };

        private struct MergePair
        {
            public CellRef From;
            public CellRef To;
            public string UnitId;
            public int Tier;
        }

        private sealed class DistinctTracker
        {
            private readonly Dictionary<string, SolutionRecord> _bySignature = new Dictionary<string, SolutionRecord>(StringComparer.Ordinal);
            private readonly HashSet<string> _roleSets = new HashSet<string>(StringComparer.Ordinal);

            public int Count { get { return _bySignature.Count; } }
            public int RoleSetCount { get { return _roleSets.Count; } }
            public SolutionRecord Best;

            public void Observe(ContentCatalog catalog, DraftSession session, List<DraftAction> actions, BattleResult result)
            {
                if (SolverUtil.IsBetterResult(result, Best))
                {
                    Best = SolverUtil.MakeRecord(catalog, session, actions, result);
                }

                if (result.Stars < 2)
                {
                    return;
                }

                string sig = SolverUtil.ComputeSignature(session);
                SolutionRecord existing;
                if (_bySignature.TryGetValue(sig, out existing))
                {
                    if (SolverUtil.IsBetterResult(result, existing))
                    {
                        _bySignature[sig] = SolverUtil.MakeRecord(catalog, session, actions, result);
                    }
                    return;
                }

                if (_bySignature.Count < SolverUtil.MaxDistinctSolutions)
                {
                    SolutionRecord rec = SolverUtil.MakeRecord(catalog, session, actions, result);
                    _bySignature[sig] = rec;
                    _roleSets.Add(rec.RoleSet);
                }
            }

            public List<string> GetSortedSignatures()
            {
                var list = new List<string>(_bySignature.Keys);
                list.Sort(StringComparer.Ordinal);
                return list;
            }

            public void VerifyAll(
                ContentCatalog catalog,
                NodeDef node,
                IReadOnlyList<Faction> packs,
                IReadOnlyList<string> unlockedUnits)
            {
                if (Best != null)
                {
                    SolverUtil.ReplayAndVerify(catalog, node, packs, unlockedUnits, Best);
                }
                List<string> keys = GetSortedSignatures();
                for (int i = 0; i < keys.Count; i++)
                {
                    SolverUtil.ReplayAndVerify(catalog, node, packs, unlockedUnits, _bySignature[keys[i]]);
                }
            }
        }

        public static NodeSolveResult SolveNode(ContentCatalog catalog, NodeDef node, int searchBudget)
        {
            List<string> unlockedUnits = UnlockRules.GetUnlockedUnits(node.Level);
            List<List<Faction>> packChoices = GetLegalPackChoices(catalog, node, unlockedUnits);
            if (packChoices.Count == 0)
            {
                throw new InvalidOperationException("No legal pack choices found for node " + node.Id + ".");
            }

            var rows = new List<PackRowResult>(packChoices.Count);
            var nodeSolutions = new HashSet<string>(StringComparer.Ordinal);
            int nodeBestStars = 0;
            double nodeBestNormalWin = 0.0;

            for (int i = 0; i < packChoices.Count; i++)
            {
                PackRowResult row = SolvePackChoice(catalog, node, packChoices[i], unlockedUnits, searchBudget);
                rows.Add(row);

                if (row.BestStars > nodeBestStars)
                {
                    nodeBestStars = row.BestStars;
                }
                if (row.NormalWin > nodeBestNormalWin)
                {
                    nodeBestNormalWin = row.NormalWin;
                }
                for (int s = 0; s < row.SolutionSignatures.Count; s++)
                {
                    if (nodeSolutions.Count < SolverUtil.MaxDistinctSolutions)
                    {
                        nodeSolutions.Add(row.SolutionSignatures[s]);
                    }
                }
            }

            return new NodeSolveResult
            {
                NodeId = node.Id,
                Level = node.Level,
                Category = node.Category,
                Rows = rows,
                NodeBestStars = nodeBestStars,
                NodeDistinctSolutions = nodeSolutions.Count,
                NodeBestNormalWin = nodeBestNormalWin
            };
        }

        public static List<List<Faction>> GetLegalPackChoices(
            ContentCatalog catalog,
            NodeDef node,
            IReadOnlyList<string> unlockedUnits)
        {
            List<Faction> unlockedPacks = UnlockRules.GetUnlockedPacks(node.Level);
            int maxSize = Math.Min(Math.Max(1, node.PackLimit), unlockedPacks.Count);

            // Check which individual packs actually contribute at least one unit to this node's pool.
            var usefulPacks = new List<Faction>();
            for (int i = 0; i < unlockedPacks.Count; i++)
            {
                Faction p = unlockedPacks[i];
                if (node.Level >= 3 && node.Level <= 8)
                {
                    IReadOnlyList<IReadOnlyList<string>> shops;
                    if (!catalog.FixedOffers.TryGetShops(node.Id, p, out shops))
                    {
                        continue;
                    }
                }
                List<string> singlePool = DraftSession.BuildPool(catalog, node, new Faction[] { p }, unlockedUnits);
                if (singlePool.Count > 0)
                {
                    usefulPacks.Add(p);
                }
            }

            // Sort canonically by faction name ordinal so order matches DraftSession.
            usefulPacks.Sort((a, b) => string.Compare(a.ToString(), b.ToString(), StringComparison.Ordinal));

            var result = new List<List<Faction>>();
            if (node.Level >= 3 && node.Level <= 8)
            {
                // Fixed offer nodes only define per-single-pack offer tables.
                for (int i = 0; i < usefulPacks.Count; i++)
                {
                    result.Add(new List<Faction> { usefulPacks[i] });
                }
                return result;
            }

            for (int size = 1; size <= maxSize && size <= usefulPacks.Count; size++)
            {
                var current = new List<Faction>(size);
                CollectCombinations(usefulPacks, size, 0, current, result);
            }

            return result;
        }

        private static void CollectCombinations(
            List<Faction> source,
            int targetSize,
            int startIndex,
            List<Faction> current,
            List<List<Faction>> output)
        {
            if (current.Count == targetSize)
            {
                output.Add(new List<Faction>(current));
                return;
            }
            int remainingNeeded = targetSize - current.Count;
            for (int i = startIndex; i <= source.Count - remainingNeeded; i++)
            {
                current.Add(source[i]);
                CollectCombinations(source, targetSize, i + 1, current, output);
                current.RemoveAt(current.Count - 1);
            }
        }

        private static PackRowResult SolvePackChoice(
            ContentCatalog catalog,
            NodeDef node,
            IReadOnlyList<Faction> packs,
            IReadOnlyList<string> unlockedUnits,
            int searchBudget)
        {
            var tracker = new DistinctTracker();
            long battlesRun = 0;

            // 1. Novice player (200 seeded runs).
            Xorshift32 noviceRng = new Xorshift32(SolverUtil.DeriveSeed(catalog.ContentVersion, node.Id, packs, "novice"));
            int noviceWins = 0;
            for (int r = 0; r < NoviceRuns; r++)
            {
                List<DraftAction> actions;
                DraftSession session;
                BattleResult res = RunNovice(catalog, node, packs, unlockedUnits, ref noviceRng, out session, out actions);
                battlesRun++;
                if (res.Won)
                {
                    noviceWins++;
                }
                tracker.Observe(catalog, session, actions, res);
            }

            // 2. Normal player (200 seeded runs with small random variation).
            Xorshift32 normalRng = new Xorshift32(SolverUtil.DeriveSeed(catalog.ContentVersion, node.Id, packs, "normal"));
            int normalWins = 0;
            int normalTimeouts = 0;
            var normalFieldTicks = new List<int>(NormalRuns);
            var normalSiegeBeats = new List<int>(NormalRuns);
            for (int r = 0; r < NormalRuns; r++)
            {
                List<DraftAction> actions;
                DraftSession session;
                BattleResult res = RunNormal(catalog, node, packs, unlockedUnits, ref normalRng, out session, out actions);
                battlesRun++;
                if (res.Won)
                {
                    normalWins++;
                }
                if (res.FieldTimedOut)
                {
                    normalTimeouts++;
                }
                normalFieldTicks.Add(res.FieldTicks);
                if (res.FieldWon)
                {
                    normalSiegeBeats.Add(res.SiegeBeats);
                }
                tracker.Observe(catalog, session, actions, res);
            }

            // 3. Search player (random restarts + local search over merges and placements).
            Xorshift32 searchRng = new Xorshift32(SolverUtil.DeriveSeed(catalog.ContentVersion, node.Id, packs, "search"));
            battlesRun += RunSearch(catalog, node, packs, unlockedUnits, ref searchRng, searchBudget, tracker);

            // Replay-verify reported best solution and all recorded distinct solutions.
            tracker.VerifyAll(catalog, node, packs, unlockedUnits);

            return new PackRowResult
            {
                NodeId = node.Id,
                Level = node.Level,
                Category = node.Category,
                PacksLabel = SolverUtil.FormatPacks(packs),
                NoviceWin = (double)noviceWins / NoviceRuns,
                NormalWin = (double)normalWins / NormalRuns,
                BestStars = tracker.Best != null ? tracker.Best.Stars : 0,
                DistinctSolutions = tracker.Count,
                DistinctRoleSets = tracker.RoleSetCount,
                MedianFieldTicks = SolverUtil.ComputeMedian(normalFieldTicks),
                TimeoutRateNormal = (double)normalTimeouts / NormalRuns,
                MedianSiegeBeats = SolverUtil.ComputeMedian(normalSiegeBeats),
                ExampleActions = tracker.Best != null ? SolverUtil.FormatActions(tracker.Best.Actions) : string.Empty,
                SolutionSignatures = tracker.GetSortedSignatures(),
                BattlesRun = battlesRun
            };
        }

        private static BattleResult RunNovice(
            ContentCatalog catalog,
            NodeDef node,
            IReadOnlyList<Faction> packs,
            IReadOnlyList<string> unlockedUnits,
            ref Xorshift32 rng,
            out DraftSession session,
            out List<DraftAction> actions)
        {
            session = new DraftSession(catalog, node, packs, unlockedUnits);
            actions = new List<DraftAction>();

            while (!session.ShopClosed && session.Credits > 0)
            {
                List<int> buyable = GetBuyableOffers(session);
                if (buyable.Count == 0)
                {
                    if (!TryMergeRandomPair(session, actions, ref rng, true))
                    {
                        break;
                    }
                    continue;
                }

                int chosen = buyable[rng.Next(buyable.Count)];
                ExecuteBuy(session, chosen, actions);

                List<MergePair> pairs = FindMergeablePairs(session);
                if (pairs.Count > 0 && rng.Next(100) < 60)
                {
                    MergePair p = pairs[rng.Next(pairs.Count)];
                    ExecuteMergePreferBoard(session, p, actions, ref rng);
                }
            }

            // L1-L2 start with squads in reserve and no shop; deploy onto open board cells.
            if (!session.CanStartBattle)
            {
                List<MergePair> pairs = FindMergeablePairs(session);
                if (pairs.Count > 0 && rng.Next(100) < 60)
                {
                    MergePair p = pairs[rng.Next(pairs.Count)];
                    ExecuteMergePreferBoard(session, p, actions, ref rng);
                }
                DeployReserveToOpenSlots(session, actions);
            }

            return BattleRunner.RunFromDraft(catalog, session, Profile);
        }

        private static BattleResult RunNormal(
            ContentCatalog catalog,
            NodeDef node,
            IReadOnlyList<Faction> packs,
            IReadOnlyList<string> unlockedUnits,
            ref Xorshift32 rng,
            out DraftSession session,
            out List<DraftAction> actions)
        {
            session = new DraftSession(catalog, node, packs, unlockedUnits);
            actions = new List<DraftAction>();

            Dictionary<Faction, int> enemyFactionCounts = CountEnemyFactions(catalog, node);
            int minSiegeSquads = ComputeMinSiegeSquads(node);

            while (!session.ShopClosed && session.Credits > 0)
            {
                List<int> buyable = GetBuyableOffers(session);
                if (buyable.Count == 0)
                {
                    if (!TryMergeBestPair(catalog, session, actions, ref rng))
                    {
                        break;
                    }
                    continue;
                }

                int chosen = ChooseNormalOffer(catalog, session, buyable, enemyFactionCounts, ref rng);
                ExecuteBuy(session, chosen, actions);

                // Merge when the board is full or by a simple value rule.
                bool boardFull = CountEmptyOpenBoardSlots(session) == 0;
                List<MergePair> pairs = FindMergeablePairs(session);
                if (pairs.Count > 0)
                {
                    if (boardFull)
                    {
                        TryMergeBestPair(catalog, session, actions, ref rng);
                    }
                    else
                    {
                        int potentialSquads = session.Squads.Count + session.Credits - 1;
                        if (potentialSquads >= minSiegeSquads)
                        {
                            MergePair best = PickBestMergePair(catalog, pairs, ref rng);
                            int mergeChance = best.Tier >= 2 ? 75 : 65;
                            if (session.Squads.Count >= 3 && rng.Next(100) < mergeChance)
                            {
                                ExecuteMergePreferBoard(session, best, actions, ref rng);
                            }
                        }
                    }
                }
            }

            // On L1-L2, consider merging the two preplaced squads with moderate chance.
            if (node.Level <= 2)
            {
                List<MergePair> pairs = FindMergeablePairs(session);
                if (pairs.Count > 0 && rng.Next(100) < 70)
                {
                    ExecuteMergePreferBoard(session, pairs[0], actions, ref rng);
                }
            }

            // Deploy any reserve squads into open board slots, and merge any remaining free reserve upgrades.
            DeployReserveToOpenSlots(session, actions);
            TryMergeReserveIntoBoard(session, actions);

            // Put range 1 squads in front and others behind, with slight random variation.
            ApplyRolePlacement(session, catalog, actions, ref rng, true);

            return BattleRunner.RunFromDraft(catalog, session, Profile);
        }

        private static int RunSearch(
            ContentCatalog catalog,
            NodeDef node,
            IReadOnlyList<Faction> packs,
            IReadOnlyList<string> unlockedUnits,
            ref Xorshift32 rng,
            int budget,
            DistinctTracker tracker)
        {
            if (budget <= 0)
            {
                return 0;
            }

            int used = 0;
            int extraAfterThreeStars = 0;
            int maxExtraForDiversity = node.Level <= 4
                ? Math.Min(80, Math.Max(20, budget / 16))
                : Math.Min(300, Math.Max(60, budget / 8));

            List<string> pool = DraftSession.BuildPool(catalog, node, packs, unlockedUnits);
            Dictionary<Faction, int> enemyFactionCounts = CountEnemyFactions(catalog, node);
            int restart = 0;

            while (used < budget)
            {
                if (ShouldStopSearch(tracker, used, budget, extraAfterThreeStars, maxExtraForDiversity))
                {
                    break;
                }

                // Build initial draft plan from a fresh session using varied restart strategies.
                var session = new DraftSession(catalog, node, packs, unlockedUnits);
                var actions = new List<DraftAction>();
                BuildSearchRestartDraft(catalog, node, pool, enemyFactionCounts, restart, session, actions, ref rng);

                BattleResult currentResult = BattleRunner.RunFromDraft(catalog, session, Profile);
                used++;
                if (tracker.Best != null && tracker.Best.Stars == 3)
                {
                    extraAfterThreeStars++;
                }
                tracker.Observe(catalog, session, actions, currentResult);

                DraftSnapshot currentSnap = session.Snapshot();
                var currentActions = new List<DraftAction>(actions);

                if (ShouldStopSearch(tracker, used, budget, extraAfterThreeStars, maxExtraForDiversity))
                {
                    break;
                }

                // Local search phase 1: merges (and benching dead squad if trying to upgrade 2-star -> 3-star).
                const int maxMergeSteps = 6;
                for (int step = 0; step < maxMergeSteps && used < budget; step++)
                {
                    if (ShouldStopSearch(tracker, used, budget, extraAfterThreeStars, maxExtraForDiversity))
                    {
                        break;
                    }

                    DraftSession baseSession = DraftSession.Restore(catalog, currentSnap);
                    List<MergePair> pairs = FindMergeablePairs(baseSession);
                    if (pairs.Count == 0)
                    {
                        break;
                    }

                    Shuffle(pairs, ref rng);
                    int maxPairsToTry = Math.Min(pairs.Count, 6);

                    BattleResult bestNeighborResult = currentResult;
                    DraftSnapshot bestNeighborSnap = null;
                    List<DraftAction> bestNeighborActions = null;

                    for (int pi = 0; pi < maxPairsToTry && used < budget; pi++)
                    {
                        if (ShouldStopSearch(tracker, used, budget, extraAfterThreeStars, maxExtraForDiversity))
                        {
                            break;
                        }

                        MergePair p = pairs[pi];
                        DraftSession trial = DraftSession.Restore(catalog, currentSnap);
                        var trialActions = new List<DraftAction>(currentActions);
                        ExecuteMergePreferBoardDeterministic(trial, p, trialActions);
                        DeployReserveToOpenSlots(trial, trialActions);

                        if (!trial.CanStartBattle)
                        {
                            continue;
                        }

                        BattleResult trialRes = BattleRunner.RunFromDraft(catalog, trial, Profile);
                        used++;
                        if (tracker.Best != null && tracker.Best.Stars == 3)
                        {
                            extraAfterThreeStars++;
                        }
                        tracker.Observe(catalog, trial, trialActions, trialRes);

                        if (SolverUtil.IsBetterResult(trialRes, bestNeighborResult))
                        {
                            bestNeighborResult = trialRes;
                            bestNeighborSnap = trial.Snapshot();
                            bestNeighborActions = trialActions;
                        }
                    }

                    if (bestNeighborSnap != null)
                    {
                        currentResult = bestNeighborResult;
                        currentSnap = bestNeighborSnap;
                        currentActions = bestNeighborActions;
                    }
                    else
                    {
                        break;
                    }
                }

                if (ShouldStopSearch(tracker, used, budget, extraAfterThreeStars, maxExtraForDiversity))
                {
                    break;
                }

                // Local search phase 2: placements on open cells (moves, safe swaps, reserve swaps, benching a dying unit).
                bool runPlacementSearch = restart < 5
                    || currentResult.FieldWon
                    || (tracker.Best != null && currentResult.Percent >= tracker.Best.Percent - 20)
                    || (restart % 3 == 0);

                if (runPlacementSearch)
                {
                    const int maxPlacementPasses = 2;
                    for (int pass = 0; pass < maxPlacementPasses && used < budget; pass++)
                    {
                        if (ShouldStopSearch(tracker, used, budget, extraAfterThreeStars, maxExtraForDiversity))
                        {
                            break;
                        }

                        DraftSession baseSession = DraftSession.Restore(catalog, currentSnap);
                        List<DraftAction> candidateMoves = GeneratePlacementNeighbors(baseSession, currentResult, ref rng);
                        if (candidateMoves.Count == 0)
                        {
                            break;
                        }

                        int maxMovesToTry = Math.Min(candidateMoves.Count, 24);
                        BattleResult bestNeighborResult = currentResult;
                        DraftSnapshot bestNeighborSnap = null;
                        List<DraftAction> bestNeighborActions = null;

                        for (int mi = 0; mi < maxMovesToTry && used < budget; mi++)
                        {
                            if (ShouldStopSearch(tracker, used, budget, extraAfterThreeStars, maxExtraForDiversity))
                            {
                                break;
                            }

                            DraftAction move = candidateMoves[mi];
                            DraftSession trial = DraftSession.Restore(catalog, currentSnap);
                            DraftResult dr = trial.MoveOrMerge(move.From, move.To);
                            if (!dr.Success || dr.Merged || !trial.CanStartBattle)
                            {
                                continue;
                            }

                            var trialActions = new List<DraftAction>(currentActions);
                            trialActions.Add(move);

                            BattleResult trialRes = BattleRunner.RunFromDraft(catalog, trial, Profile);
                            used++;
                            if (tracker.Best != null && tracker.Best.Stars == 3)
                            {
                                extraAfterThreeStars++;
                            }
                            tracker.Observe(catalog, trial, trialActions, trialRes);

                            if (SolverUtil.IsBetterResult(trialRes, bestNeighborResult))
                            {
                                bestNeighborResult = trialRes;
                                bestNeighborSnap = trial.Snapshot();
                                bestNeighborActions = trialActions;
                            }
                        }

                        if (bestNeighborSnap != null)
                        {
                            currentResult = bestNeighborResult;
                            currentSnap = bestNeighborSnap;
                            currentActions = bestNeighborActions;
                        }
                        else
                        {
                            break;
                        }
                    }
                }

                restart++;
            }

            return used;
        }

        private static bool ShouldStopSearch(
            DistinctTracker tracker,
            int used,
            int budget,
            int extraAfterThreeStars,
            int maxExtraForDiversity)
        {
            if (used >= budget)
            {
                return true;
            }
            if (tracker.Best != null && tracker.Best.Stars == 3)
            {
                if (tracker.Count >= SolverUtil.MaxDistinctSolutions)
                {
                    return true;
                }
                if (extraAfterThreeStars >= maxExtraForDiversity)
                {
                    return true;
                }
            }
            return false;
        }

        private static void BuildSearchRestartDraft(
            ContentCatalog catalog,
            NodeDef node,
            List<string> pool,
            Dictionary<Faction, int> enemyFactionCounts,
            int restart,
            DraftSession session,
            List<DraftAction> actions,
            ref Xorshift32 rng)
        {
            int mode = restart % 8;
            int mergeProb;
            string focusUnitA = null;
            string focusUnitB = null;
            Faction? preferredFortFaction = null;

            if (node.Fort == FortRule.RUNE)
            {
                preferredFortFaction = SeedDeriver.GetRunePreferredFaction(node.Seed);
            }

            if (mode == 0)
            {
                mergeProb = 70;
            }
            else if (mode == 1)
            {
                mergeProb = 0; // Swarm / max squad count.
            }
            else if (mode == 2)
            {
                mergeProb = 100; // Heavy merge / max tier.
            }
            else if (mode == 3)
            {
                mergeProb = 50; // Affinity + fort preference.
            }
            else if (mode == 4)
            {
                mergeProb = 40; // Role diversity focus.
            }
            else
            {
                mergeProb = new int[] { 0, 25, 50, 75, 100 }[rng.Next(5)];
                if (pool.Count > 0 && rng.Next(100) < 60)
                {
                    focusUnitA = pool[rng.Next(pool.Count)];
                    if (pool.Count > 1 && rng.Next(100) < 50)
                    {
                        focusUnitB = pool[rng.Next(pool.Count)];
                    }
                }
            }

            while (!session.ShopClosed && session.Credits > 0)
            {
                List<int> buyable = GetBuyableOffers(session);
                if (buyable.Count == 0)
                {
                    if (!TryMergeBestPair(catalog, session, actions, ref rng))
                    {
                        break;
                    }
                    continue;
                }

                int chosen;
                if (mode <= 4)
                {
                    chosen = ChooseSearchOffer(catalog, session, buyable, enemyFactionCounts, preferredFortFaction, mode, ref rng);
                }
                else if (focusUnitA != null)
                {
                    chosen = ChooseFocusedOffer(session, buyable, focusUnitA, focusUnitB, ref rng);
                }
                else
                {
                    chosen = buyable[rng.Next(buyable.Count)];
                }

                ExecuteBuy(session, chosen, actions);

                List<MergePair> pairs = FindMergeablePairs(session);
                if (pairs.Count > 0)
                {
                    if (CountEmptyOpenBoardSlots(session) == 0 && mode == 2)
                    {
                        TryMergeBestPair(catalog, session, actions, ref rng);
                    }
                    else if (mergeProb > 0 && rng.Next(100) < mergeProb)
                    {
                        MergePair p = pairs[rng.Next(pairs.Count)];
                        ExecuteMergePreferBoard(session, p, actions, ref rng);
                    }
                }
            }

            // L1-L2 special start in reserve.
            if (node.Level <= 2)
            {
                List<MergePair> pairs = FindMergeablePairs(session);
                if (pairs.Count > 0 && (restart % 2 == 0))
                {
                    ExecuteMergePreferBoardDeterministic(session, pairs[0], actions);
                }
            }

            DeployReserveToOpenSlots(session, actions);
            if (mergeProb >= 50)
            {
                TryMergeReserveIntoBoard(session, actions);
            }

            bool jitter = restart >= 1;
            ApplyRolePlacement(session, catalog, actions, ref rng, jitter);
        }

        private static List<DraftAction> GeneratePlacementNeighbors(
            DraftSession session,
            BattleResult currentResult,
            ref Xorshift32 rng)
        {
            var moves = new List<DraftAction>();
            IReadOnlyList<int> openSlots = session.OpenSlots;
            IReadOnlyList<DraftSquad> squads = session.Squads;

            // 1. Moves to empty open board cells.
            for (int i = 0; i < squads.Count; i++)
            {
                DraftSquad s = squads[i];
                for (int o = 0; o < openSlots.Count; o++)
                {
                    CellRef dst = CellRef.Board(openSlots[o]);
                    if (s.Cell == dst)
                    {
                        continue;
                    }
                    if (session.GetSquadAt(dst) == null)
                    {
                        moves.Add(DraftAction.MoveOrMerge(s.Cell, dst));
                    }
                }
            }

            // 2. Safe swaps between squads (never merge!).
            for (int i = 0; i < squads.Count; i++)
            {
                for (int j = i + 1; j < squads.Count; j++)
                {
                    DraftSquad a = squads[i];
                    DraftSquad b = squads[j];
                    if (a.Cell.Kind == CellKind.Reserve && b.Cell.Kind == CellKind.Reserve)
                    {
                        continue;
                    }
                    bool sameUnitAndTier = string.Equals(a.UnitId, b.UnitId, StringComparison.Ordinal) && a.Tier == b.Tier;
                    if (sameUnitAndTier)
                    {
                        continue;
                    }
                    moves.Add(DraftAction.MoveOrMerge(a.Cell, b.Cell));
                }
            }

            // 3. If won with 2 stars (someone died), try benching a dead squad onto an empty reserve cell to chase 3 stars.
            if (currentResult.Won && currentResult.Stars == 2 && currentResult.InitialPlayers >= 2)
            {
                CellRef emptyReserve;
                if (TryFindEmptyReserveCell(session, out emptyReserve))
                {
                    for (int i = 0; i < currentResult.FinalCombatants.Count; i++)
                    {
                        CombatantSummary cs = currentResult.FinalCombatants[i];
                        if (cs.Side == TeamSide.Player && !cs.Alive)
                        {
                            DraftSquad sq = session.GetSquadById(cs.Id);
                            if (sq != null && sq.Cell.Kind == CellKind.Board)
                            {
                                moves.Add(DraftAction.MoveOrMerge(sq.Cell, emptyReserve));
                            }
                        }
                    }
                }
            }

            Shuffle(moves, ref rng);
            return moves;
        }

        private static int ChooseNormalOffer(
            ContentCatalog catalog,
            DraftSession session,
            List<int> buyable,
            Dictionary<Faction, int> enemyFactionCounts,
            ref Xorshift32 rng)
        {
            if (rng.Next(100) < 12)
            {
                return buyable[rng.Next(buyable.Count)];
            }

            Dictionary<string, int> ownedT1 = CountOwnedByTier(session, 1);
            Dictionary<string, int> ownedT2 = CountOwnedByTier(session, 2);
            HashSet<UnitRole> ownedRoles = CollectOwnedRoles(catalog, session);

            int bestIdx = buyable[0];
            int bestScore = int.MinValue;

            for (int i = 0; i < buyable.Count; i++)
            {
                int offerIdx = buyable[i];
                string unitId = session.Offers[offerIdx];
                UnitDef unit = catalog.GetUnit(unitId);
                int score = rng.Next(10);

                if (session.Node.MaxTier >= 2 && ownedT1.ContainsKey(unitId))
                {
                    score += 100;
                    if (session.Node.MaxTier >= 3 && ownedT2.ContainsKey(unitId))
                    {
                        score += 30;
                    }
                }

                if (unit != null)
                {
                    score += ComputeAffinityScore(catalog, unit.Faction, enemyFactionCounts);
                    if (session.Node.Level >= FieldSim.SynergyUnlockLevel && !ownedRoles.Contains(unit.Role))
                    {
                        score += 8;
                    }
                }

                if (score > bestScore)
                {
                    bestScore = score;
                    bestIdx = offerIdx;
                }
            }

            return bestIdx;
        }

        private static int ChooseSearchOffer(
            ContentCatalog catalog,
            DraftSession session,
            List<int> buyable,
            Dictionary<Faction, int> enemyFactionCounts,
            Faction? preferredFortFaction,
            int mode,
            ref Xorshift32 rng)
        {
            Dictionary<string, int> ownedT1 = CountOwnedByTier(session, 1);
            Dictionary<string, int> ownedT2 = CountOwnedByTier(session, 2);
            HashSet<UnitRole> ownedRoles = CollectOwnedRoles(catalog, session);
            HashSet<string> ownedUnits = CollectOwnedUnitIds(session);

            int bestIdx = buyable[0];
            int bestScore = int.MinValue;

            for (int i = 0; i < buyable.Count; i++)
            {
                int offerIdx = buyable[i];
                string unitId = session.Offers[offerIdx];
                UnitDef unit = catalog.GetUnit(unitId);
                int score = rng.Next(8);

                if (mode == 2 && session.Node.MaxTier >= 2 && ownedT1.ContainsKey(unitId))
                {
                    score += 150;
                    if (session.Node.MaxTier >= 3 && ownedT2.ContainsKey(unitId))
                    {
                        score += 60;
                    }
                }
                else if (mode != 1 && session.Node.MaxTier >= 2 && ownedT1.ContainsKey(unitId))
                {
                    score += 80;
                }

                if (unit != null)
                {
                    int aff = ComputeAffinityScore(catalog, unit.Faction, enemyFactionCounts);
                    score += (mode == 3) ? (aff * 4) : aff;

                    if (preferredFortFaction.HasValue && unit.Faction == preferredFortFaction.Value)
                    {
                        score += (mode == 3) ? 40 : 12;
                    }

                    if (mode == 4 && !ownedRoles.Contains(unit.Role))
                    {
                        score += 60;
                    }
                    else if (session.Node.Level >= FieldSim.SynergyUnlockLevel && !ownedRoles.Contains(unit.Role))
                    {
                        score += 12;
                    }

                    if (session.Node.Level >= FieldSim.SynergyUnlockLevel && !ownedUnits.Contains(unit.Id))
                    {
                        score += 6;
                    }

                    score += unit.BaseAttack + (unit.BaseHp / 5);
                }

                if (score > bestScore)
                {
                    bestScore = score;
                    bestIdx = offerIdx;
                }
            }

            return bestIdx;
        }

        private static int ChooseFocusedOffer(
            DraftSession session,
            List<int> buyable,
            string focusUnitA,
            string focusUnitB,
            ref Xorshift32 rng)
        {
            for (int i = 0; i < buyable.Count; i++)
            {
                string uid = session.Offers[buyable[i]];
                if (string.Equals(uid, focusUnitA, StringComparison.Ordinal))
                {
                    return buyable[i];
                }
            }
            if (focusUnitB != null)
            {
                for (int i = 0; i < buyable.Count; i++)
                {
                    string uid = session.Offers[buyable[i]];
                    if (string.Equals(uid, focusUnitB, StringComparison.Ordinal))
                    {
                        return buyable[i];
                    }
                }
            }
            return buyable[rng.Next(buyable.Count)];
        }

        private static void ApplyRolePlacement(
            DraftSession session,
            ContentCatalog catalog,
            List<DraftAction> actions,
            ref Xorshift32 rng,
            bool addJitter)
        {
            DeployReserveToOpenSlots(session, actions);

            IReadOnlyList<int> openSlots = session.OpenSlots;
            var openSet = new HashSet<int>();
            for (int i = 0; i < openSlots.Count; i++)
            {
                openSet.Add(openSlots[i]);
            }

            var frontSlots = new List<int>(4);
            for (int i = 0; i < FrontCenterOrder.Length; i++)
            {
                if (openSet.Contains(FrontCenterOrder[i]))
                {
                    frontSlots.Add(FrontCenterOrder[i]);
                }
            }

            var rearSlots = new List<int>(4);
            for (int i = 0; i < RearCenterOrder.Length; i++)
            {
                if (openSet.Contains(RearCenterOrder[i]))
                {
                    rearSlots.Add(RearCenterOrder[i]);
                }
            }

            List<DraftSquad> board = session.GetDeployedBoardSquads();
            if (board.Count == 0)
            {
                return;
            }

            var melee = new List<DraftSquad>();
            var ranged = new List<DraftSquad>();
            for (int i = 0; i < board.Count; i++)
            {
                UnitDef u = catalog.GetUnit(board[i].UnitId);
                if (u != null && u.Range == 1)
                {
                    melee.Add(board[i]);
                }
                else
                {
                    ranged.Add(board[i]);
                }
            }

            if (addJitter)
            {
                Shuffle(melee, ref rng);
                Shuffle(ranged, ref rng);
            }

            var usedFront = new bool[frontSlots.Count];
            var usedRear = new bool[rearSlots.Count];
            var desiredSlotById = new Dictionary<int, int>(board.Count);

            int nextFront = 0;
            int nextRear = 0;
            var overflowMelee = new List<DraftSquad>();
            var overflowRanged = new List<DraftSquad>();

            for (int i = 0; i < melee.Count; i++)
            {
                if (nextFront < frontSlots.Count)
                {
                    usedFront[nextFront] = true;
                    desiredSlotById[melee[i].Id] = frontSlots[nextFront++];
                }
                else
                {
                    overflowMelee.Add(melee[i]);
                }
            }

            for (int i = 0; i < ranged.Count; i++)
            {
                if (nextRear < rearSlots.Count)
                {
                    usedRear[nextRear] = true;
                    desiredSlotById[ranged[i].Id] = rearSlots[nextRear++];
                }
                else
                {
                    overflowRanged.Add(ranged[i]);
                }
            }

            for (int i = 0; i < overflowMelee.Count; i++)
            {
                while (nextRear < rearSlots.Count && usedRear[nextRear])
                {
                    nextRear++;
                }
                if (nextRear < rearSlots.Count)
                {
                    usedRear[nextRear] = true;
                    desiredSlotById[overflowMelee[i].Id] = rearSlots[nextRear++];
                }
            }

            for (int i = 0; i < overflowRanged.Count; i++)
            {
                while (nextFront < frontSlots.Count && usedFront[nextFront])
                {
                    nextFront++;
                }
                if (nextFront < frontSlots.Count)
                {
                    usedFront[nextFront] = true;
                    desiredSlotById[overflowRanged[i].Id] = frontSlots[nextFront++];
                }
            }

            // Execute assignments without accidentally merging same (unit, tier) squads.
            var squadIds = new List<int>(desiredSlotById.Keys);
            squadIds.Sort();

            int safety = board.Count * 4 + 4;
            bool changed = true;
            while (changed && safety-- > 0)
            {
                changed = false;
                for (int i = 0; i < squadIds.Count; i++)
                {
                    int sid = squadIds[i];
                    DraftSquad src = session.GetSquadById(sid);
                    if (src == null || src.Cell.Kind != CellKind.Board)
                    {
                        continue;
                    }
                    int desiredSlot = desiredSlotById[sid];
                    if (src.Cell.Index == desiredSlot)
                    {
                        continue;
                    }

                    CellRef srcCell = src.Cell;
                    CellRef dstCell = CellRef.Board(desiredSlot);
                    DraftSquad dst = session.GetSquadAt(dstCell);
                    if (dst != null
                        && string.Equals(src.UnitId, dst.UnitId, StringComparison.Ordinal)
                        && src.Tier == dst.Tier)
                    {
                        // Interchangeable squad: swap desired slots so we never merge or hit MaxTierReached.
                        int otherDesired = desiredSlotById[dst.Id];
                        desiredSlotById[sid] = otherDesired;
                        desiredSlotById[dst.Id] = desiredSlot;
                        changed = true;
                        continue;
                    }

                    DraftResult dr = session.MoveOrMerge(srcCell, dstCell);
                    if (!dr.Success || dr.Merged)
                    {
                        throw new InvalidOperationException("Unexpected placement failure/merge on " + session.Node.Id + ": " + dr.Code);
                    }
                    actions.Add(DraftAction.MoveOrMerge(srcCell, dstCell));
                    changed = true;
                }
            }
        }

        private static List<int> GetBuyableOffers(DraftSession session)
        {
            var result = new List<int>(3);
            if (session.ShopClosed || session.Credits <= 0)
            {
                return result;
            }
            bool hasEmpty = HasEmptyAnyCell(session);
            for (int i = 0; i < session.Offers.Count; i++)
            {
                if (hasEmpty)
                {
                    result.Add(i);
                }
                else if (session.Node.MaxTier >= 2 && HasTier1Unit(session, session.Offers[i]))
                {
                    result.Add(i);
                }
            }
            return result;
        }

        private static bool HasEmptyAnyCell(DraftSession session)
        {
            for (int i = 0; i < session.OpenSlots.Count; i++)
            {
                if (session.GetSquadAt(CellRef.Board(session.OpenSlots[i])) == null)
                {
                    return true;
                }
            }
            for (int r = 0; r < BoardGeometry.ReserveSlotCount; r++)
            {
                if (session.GetSquadAt(CellRef.Reserve(r)) == null)
                {
                    return true;
                }
            }
            return false;
        }

        private static int CountEmptyOpenBoardSlots(DraftSession session)
        {
            int count = 0;
            for (int i = 0; i < session.OpenSlots.Count; i++)
            {
                if (session.GetSquadAt(CellRef.Board(session.OpenSlots[i])) == null)
                {
                    count++;
                }
            }
            return count;
        }

        private static bool TryFindEmptyReserveCell(DraftSession session, out CellRef cell)
        {
            for (int r = 0; r < BoardGeometry.ReserveSlotCount; r++)
            {
                CellRef candidate = CellRef.Reserve(r);
                if (session.GetSquadAt(candidate) == null)
                {
                    cell = candidate;
                    return true;
                }
            }
            cell = default(CellRef);
            return false;
        }

        private static bool HasTier1Unit(DraftSession session, string unitId)
        {
            IReadOnlyList<DraftSquad> squads = session.Squads;
            for (int i = 0; i < squads.Count; i++)
            {
                if (squads[i].Tier == 1 && string.Equals(squads[i].UnitId, unitId, StringComparison.Ordinal))
                {
                    return true;
                }
            }
            return false;
        }

        private static List<MergePair> FindMergeablePairs(DraftSession session)
        {
            var pairs = new List<MergePair>();
            IReadOnlyList<DraftSquad> squads = session.Squads;
            int maxTier = session.Node.MaxTier;

            for (int i = 0; i < squads.Count; i++)
            {
                DraftSquad a = squads[i];
                if (a.Tier >= maxTier)
                {
                    continue;
                }
                for (int j = i + 1; j < squads.Count; j++)
                {
                    DraftSquad b = squads[j];
                    if (a.Tier == b.Tier && string.Equals(a.UnitId, b.UnitId, StringComparison.Ordinal))
                    {
                        pairs.Add(new MergePair
                        {
                            From = a.Cell,
                            To = b.Cell,
                            UnitId = a.UnitId,
                            Tier = a.Tier
                        });
                    }
                }
            }
            return pairs;
        }

        private static void ExecuteBuy(DraftSession session, int offerIndex, List<DraftAction> actions)
        {
            DraftResult dr = session.Buy(offerIndex);
            if (!dr.Success)
            {
                throw new InvalidOperationException("Buy(" + offerIndex + ") failed on " + session.Node.Id + ": " + dr.Code);
            }
            actions.Add(DraftAction.Buy(offerIndex));
        }

        private static void ExecuteMergePreferBoard(DraftSession session, MergePair pair, List<DraftAction> actions, ref Xorshift32 rng)
        {
            CellRef src = pair.From;
            CellRef dst = pair.To;
            if (src.Kind == CellKind.Board && dst.Kind == CellKind.Reserve)
            {
                CellRef tmp = src;
                src = dst;
                dst = tmp;
            }
            else if (src.Kind == dst.Kind && rng.Next(2) == 1)
            {
                CellRef tmp = src;
                src = dst;
                dst = tmp;
            }

            DraftResult dr = session.MoveOrMerge(src, dst);
            if (!dr.Success || !dr.Merged)
            {
                throw new InvalidOperationException("Merge " + src + "->" + dst + " failed on " + session.Node.Id + ": " + dr.Code);
            }
            actions.Add(DraftAction.MoveOrMerge(src, dst));
        }

        private static void ExecuteMergePreferBoardDeterministic(DraftSession session, MergePair pair, List<DraftAction> actions)
        {
            CellRef src = pair.From;
            CellRef dst = pair.To;
            if (src.Kind == CellKind.Board && dst.Kind == CellKind.Reserve)
            {
                CellRef tmp = src;
                src = dst;
                dst = tmp;
            }

            DraftResult dr = session.MoveOrMerge(src, dst);
            if (!dr.Success || !dr.Merged)
            {
                throw new InvalidOperationException("Merge " + src + "->" + dst + " failed on " + session.Node.Id + ": " + dr.Code);
            }
            actions.Add(DraftAction.MoveOrMerge(src, dst));
        }

        private static bool TryMergeRandomPair(DraftSession session, List<DraftAction> actions, ref Xorshift32 rng, bool preferBoard)
        {
            List<MergePair> pairs = FindMergeablePairs(session);
            if (pairs.Count == 0)
            {
                return false;
            }
            MergePair p = pairs[rng.Next(pairs.Count)];
            if (preferBoard)
            {
                ExecuteMergePreferBoard(session, p, actions, ref rng);
            }
            else
            {
                DraftResult dr = session.MoveOrMerge(p.From, p.To);
                if (!dr.Success || !dr.Merged)
                {
                    return false;
                }
                actions.Add(DraftAction.MoveOrMerge(p.From, p.To));
            }
            return true;
        }

        private static bool TryMergeBestPair(ContentCatalog catalog, DraftSession session, List<DraftAction> actions, ref Xorshift32 rng)
        {
            List<MergePair> pairs = FindMergeablePairs(session);
            if (pairs.Count == 0)
            {
                return false;
            }
            MergePair best = PickBestMergePair(catalog, pairs, ref rng);
            ExecuteMergePreferBoard(session, best, actions, ref rng);
            return true;
        }

        private static MergePair PickBestMergePair(ContentCatalog catalog, List<MergePair> pairs, ref Xorshift32 rng)
        {
            int bestIdx = 0;
            int bestScore = int.MinValue;
            for (int i = 0; i < pairs.Count; i++)
            {
                MergePair p = pairs[i];
                UnitDef u = catalog.GetUnit(p.UnitId);
                int score = (p.Tier * 100) + rng.Next(5);
                if (u != null)
                {
                    score += u.BaseAttack * 4 + u.BaseHp;
                }
                if (p.From.Kind == CellKind.Reserve || p.To.Kind == CellKind.Reserve)
                {
                    score += 50; // Freeing reserve space is always valuable.
                }
                if (score > bestScore)
                {
                    bestScore = score;
                    bestIdx = i;
                }
            }
            return pairs[bestIdx];
        }

        private static void TryMergeReserveIntoBoard(DraftSession session, List<DraftAction> actions)
        {
            bool merged = true;
            while (merged)
            {
                merged = false;
                for (int r = 0; r < BoardGeometry.ReserveSlotCount; r++)
                {
                    CellRef rCell = CellRef.Reserve(r);
                    DraftSquad rSquad = session.GetSquadAt(rCell);
                    if (rSquad == null || rSquad.Tier >= session.Node.MaxTier)
                    {
                        continue;
                    }
                    for (int o = 0; o < session.OpenSlots.Count; o++)
                    {
                        CellRef bCell = CellRef.Board(session.OpenSlots[o]);
                        DraftSquad bSquad = session.GetSquadAt(bCell);
                        if (bSquad != null
                            && bSquad.Tier == rSquad.Tier
                            && string.Equals(bSquad.UnitId, rSquad.UnitId, StringComparison.Ordinal))
                        {
                            DraftResult dr = session.MoveOrMerge(rCell, bCell);
                            if (!dr.Success || !dr.Merged)
                            {
                                throw new InvalidOperationException("Reserve-to-board merge failed on " + session.Node.Id + ": " + dr.Code);
                            }
                            actions.Add(DraftAction.MoveOrMerge(rCell, bCell));
                            merged = true;
                            break;
                        }
                    }
                    if (merged)
                    {
                        break;
                    }
                }
            }
        }

        private static void DeployReserveToOpenSlots(DraftSession session, List<DraftAction> actions)
        {
            for (int r = 0; r < BoardGeometry.ReserveSlotCount; r++)
            {
                CellRef rCell = CellRef.Reserve(r);
                if (session.GetSquadAt(rCell) == null)
                {
                    continue;
                }
                for (int o = 0; o < session.OpenSlots.Count; o++)
                {
                    CellRef bCell = CellRef.Board(session.OpenSlots[o]);
                    if (session.GetSquadAt(bCell) == null)
                    {
                        DraftResult dr = session.MoveOrMerge(rCell, bCell);
                        if (!dr.Success)
                        {
                            throw new InvalidOperationException("Deploy reserve failed on " + session.Node.Id + ": " + dr.Code);
                        }
                        actions.Add(DraftAction.MoveOrMerge(rCell, bCell));
                        break;
                    }
                }
            }
        }

        private static Dictionary<Faction, int> CountEnemyFactions(ContentCatalog catalog, NodeDef node)
        {
            var counts = new Dictionary<Faction, int>();
            for (int i = 0; i < node.Enemies.Count; i++)
            {
                UnitDef u = catalog.GetUnit(node.Enemies[i].UnitId);
                if (u == null)
                {
                    continue;
                }
                int prev;
                counts.TryGetValue(u.Faction, out prev);
                counts[u.Faction] = prev + 1;
            }
            return counts;
        }

        private static int ComputeAffinityScore(ContentCatalog catalog, Faction faction, Dictionary<Faction, int> enemyFactionCounts)
        {
            int score = 0;
            foreach (KeyValuePair<Faction, int> kv in enemyFactionCounts)
            {
                int pm = catalog.Affinity.GetPermille(faction, kv.Key);
                if (pm > catalog.Affinity.NeutralPermille)
                {
                    score += 8 * kv.Value;
                }
                else if (pm < catalog.Affinity.NeutralPermille)
                {
                    score -= 6 * kv.Value;
                }
            }
            return score;
        }

        private static Dictionary<string, int> CountOwnedByTier(DraftSession session, int tier)
        {
            var dict = new Dictionary<string, int>(StringComparer.Ordinal);
            IReadOnlyList<DraftSquad> squads = session.Squads;
            for (int i = 0; i < squads.Count; i++)
            {
                if (squads[i].Tier == tier)
                {
                    int prev;
                    dict.TryGetValue(squads[i].UnitId, out prev);
                    dict[squads[i].UnitId] = prev + 1;
                }
            }
            return dict;
        }

        private static HashSet<UnitRole> CollectOwnedRoles(ContentCatalog catalog, DraftSession session)
        {
            var roles = new HashSet<UnitRole>();
            IReadOnlyList<DraftSquad> squads = session.Squads;
            for (int i = 0; i < squads.Count; i++)
            {
                UnitDef u = catalog.GetUnit(squads[i].UnitId);
                if (u != null)
                {
                    roles.Add(u.Role);
                }
            }
            return roles;
        }

        private static HashSet<string> CollectOwnedUnitIds(DraftSession session)
        {
            var ids = new HashSet<string>(StringComparer.Ordinal);
            IReadOnlyList<DraftSquad> squads = session.Squads;
            for (int i = 0; i < squads.Count; i++)
            {
                ids.Add(squads[i].UnitId);
            }
            return ids;
        }

        private static int ComputeMinSiegeSquads(NodeDef node)
        {
            if (node.FortGoal <= 0)
            {
                return 1;
            }
            // Conservative estimate: 12 beats max at 1 progress/beat minimum.
            return Math.Max(1, (node.FortGoal + SiegeSim.MaxBeats - 1) / SiegeSim.MaxBeats);
        }

        private static void Shuffle<T>(List<T> list, ref Xorshift32 rng)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                T tmp = list[i];
                list[i] = list[j];
                list[j] = tmp;
            }
        }
    }
}
