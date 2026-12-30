using System;
using System.Collections.Generic;
using IMS.App;
using IMS.Domain;

namespace IMS.View
{
    public enum GuideActionKind
    {
        None = 0,
        DragSquad = 1,
        BuyOffer = 2,
        TapBattle = 3
    }

    public sealed class GuideSuggestion
    {
        public GuideActionKind Kind;
        public CellRef FromCell;
        public CellRef ToCell;
        public int OfferIndex;
        public string TipKey;
    }

    public sealed class GuideController
    {
        public const float IdleDelaySeconds = 6.0f;
        public const int RefusedDropsThreshold = 2;
        public const int LossHelpThreshold = 3;
        /// <summary>Nia also offers the solution to someone who gets nowhere before the first fight.</summary>
        public const float StuckHelpSeconds = 20f;
        public const int StuckHelpRefusals = 4;

        public const string KeyL1MergeDone = "ftue.l1.merge";
        public const string KeyL1DeployDone = "ftue.l1.deploy";
        public const string KeyL1BattleDone = "ftue.l1.battle";
        public const string KeyFirstLaunchDone = "ftue.first_launch";

        private float _idleSeconds;
        private int _refusedDrops;
        private int _refusedInDraft;
        private string _stuckNodeId;

        public float IdleSeconds { get { return _idleSeconds; } }
        public int RefusedDrops { get { return _refusedDrops; } }

        public void ResetIdleAndRefusals()
        {
            _idleSeconds = 0f;
            _refusedDrops = 0;
        }

        public void TickIdle(float dt)
        {
            _idleSeconds += dt;
        }

        public void RecordRefusedDrop()
        {
            _refusedDrops++;
            _refusedInDraft++;
        }

        public bool ShouldShowGhostHand(GameSession session)
        {
            if (session == null || session.State != GameState.Draft || session.CurrentNode == null || session.CurrentDraft == null)
            {
                return false;
            }
            if (session.CurrentNode.Level == 1 && !IsFlagSet(session, KeyL1BattleDone))
            {
                return true;
            }
            return _idleSeconds >= IdleDelaySeconds || _refusedDrops >= RefusedDropsThreshold;
        }

        public void MarkL1Step(GameSession session, bool merged, bool deployed, bool startedBattle)
        {
            if (session == null || session.CurrentNode == null || session.CurrentNode.Level != 1)
            {
                return;
            }
            if (merged)
            {
                session.TutorialState[KeyL1MergeDone] = true;
            }
            if (deployed)
            {
                session.TutorialState[KeyL1DeployDone] = true;
            }
            if (startedBattle)
            {
                session.TutorialState[KeyL1BattleDone] = true;
            }
        }

        public int GetLossCount(GameSession session, string nodeId)
        {
            if (session == null || string.IsNullOrEmpty(nodeId))
            {
                return 0;
            }
            int count = 0;
            for (int i = 1; i <= 10; i++)
            {
                if (IsFlagSet(session, "loss:" + nodeId + ":" + i))
                {
                    count = i;
                }
            }
            return count;
        }

        public void RecordLoss(GameSession session, string nodeId)
        {
            if (session == null || string.IsNullOrEmpty(nodeId))
            {
                return;
            }
            int next = GetLossCount(session, nodeId) + 1;
            if (next <= 10)
            {
                session.TutorialState["loss:" + nodeId + ":" + next] = true;
            }
        }

        public bool IsShowMeAvailable(GameSession session)
        {
            if (session == null || session.State != GameState.Draft || session.CurrentNode == null)
            {
                return false;
            }
            string id = session.CurrentNode.Id;
            if (_stuckNodeId != id)
            {
                if (_stuckNodeId != null) _refusedInDraft = 0;
                _stuckNodeId = null;
                if (_idleSeconds >= StuckHelpSeconds || _refusedInDraft >= StuckHelpRefusals)
                {
                    _stuckNodeId = id; // stays until the fort changes, so that the tag never vanishes under the finger
                }
            }
            return _stuckNodeId == id || GetLossCount(session, id) >= LossHelpThreshold;
        }

        public void ReplayAllGuides(GameSession session)
        {
            if (session == null)
            {
                return;
            }
            var toRemove = new List<string>();
            foreach (KeyValuePair<string, bool> kv in session.TutorialState)
            {
                if (kv.Key.StartsWith("ftue.", StringComparison.Ordinal))
                {
                    toRemove.Add(kv.Key);
                }
            }
            for (int i = 0; i < toRemove.Count; i++)
            {
                session.TutorialState.Remove(toRemove[i]);
            }
            ResetIdleAndRefusals();
        }

        public GuideSuggestion ComputeSuggestion(GameSession session)
        {
            if (session == null || session.State != GameState.Draft || session.CurrentDraft == null || session.CurrentNode == null)
            {
                return null;
            }

            DraftSession draft = session.CurrentDraft;
            NodeDef node = session.CurrentNode;
            IReadOnlyList<DraftSquad> squads = draft.Squads;

            // 1. If two identical mergeable squads exist, drag the higher-ID (or reserve) onto the lower-ID / board one.
            for (int i = 0; i < squads.Count; i++)
            {
                DraftSquad a = squads[i];
                if (a.Tier >= node.MaxTier)
                {
                    continue;
                }
                for (int j = i + 1; j < squads.Count; j++)
                {
                    DraftSquad b = squads[j];
                    if (b.Tier == a.Tier && string.Equals(a.UnitId, b.UnitId, StringComparison.Ordinal))
                    {
                        DraftSquad src = b;
                        DraftSquad dst = a;
                        if (a.Cell.Kind == CellKind.Reserve && b.Cell.Kind == CellKind.Board)
                        {
                            src = a;
                            dst = b;
                        }
                        return new GuideSuggestion
                        {
                            Kind = GuideActionKind.DragSquad,
                            FromCell = src.Cell,
                            ToCell = dst.Cell,
                            TipKey = node.Level == 2 ? TextKeys.TutorialChoose : TextKeys.TutorialMerge
                        };
                    }
                }
            }

            // 2. If credits remain and shop is open, buy a matching T1 offer or a helpful role offer.
            if (!draft.ShopClosed && draft.Credits > 0 && draft.Offers.Count > 0)
            {
                int matchIdx = FindMatchingOfferIndex(draft, node.MaxTier);
                if (matchIdx >= 0)
                {
                    return new GuideSuggestion
                    {
                        Kind = GuideActionKind.BuyOffer,
                        OfferIndex = matchIdx,
                        TipKey = node.Level >= 9 ? TextKeys.TutorialPity : TextKeys.TutorialRecruit
                    };
                }

                string tipKey = node.Level == 9 ? TextKeys.TutorialDraft : (node.Level == 7 ? TextKeys.TutorialAffinity : TextKeys.TutorialRecruit);
                return new GuideSuggestion
                {
                    Kind = GuideActionKind.BuyOffer,
                    OfferIndex = 0,
                    TipKey = tipKey
                };
            }

            // 3. If a squad sits in reserve and an open board cell is empty, move it onto the board.
            for (int i = 0; i < squads.Count; i++)
            {
                DraftSquad s = squads[i];
                if (s.Cell.Kind != CellKind.Reserve)
                {
                    continue;
                }
                CellRef empty;
                if (TryFindPreferredOpenSlot(session.Catalog, draft, node, s.UnitId, out empty))
                {
                    return new GuideSuggestion
                    {
                        Kind = GuideActionKind.DragSquad,
                        FromCell = s.Cell,
                        ToCell = empty,
                        TipKey = node.Level == 6 ? TextKeys.TutorialRows : TextKeys.TutorialMerge
                    };
                }
            }

            // 4. Ready to battle.
            if (draft.CanStartBattle)
            {
                string tip = node.Fort == FortRule.RUNE ? TextKeys.TutorialSiege : TextKeys.TutorialChoose;
                return new GuideSuggestion
                {
                    Kind = GuideActionKind.TapBattle,
                    TipKey = tip
                };
            }

            return null;
        }

        public string GetDefaultTipKeyForLevel(NodeDef node)
        {
            if (node == null)
            {
                return TextKeys.TutorialMerge;
            }
            switch (node.Level)
            {
                case 1: return TextKeys.TutorialMerge;
                case 2: return TextKeys.TutorialChoose;
                case 3: return TextKeys.TutorialRecruit;
                case 4: return TextKeys.TutorialRecruit;
                case 5: return TextKeys.TutorialChoose;
                case 6: return TextKeys.TutorialRows;
                case 7: return TextKeys.TutorialAffinity;
                case 8: return TextKeys.TutorialPack;
                case 9: return TextKeys.TutorialDraft;
                case 10: return TextKeys.TutorialSiege;
                default: return string.Empty;
            }
        }

        public static int FindMatchingOfferIndex(DraftSession draft, int maxTier)
        {
            if (draft == null || maxTier < 2)
            {
                return -1;
            }
            for (int o = 0; o < draft.Offers.Count; o++)
            {
                string unitId = draft.Offers[o];
                for (int s = 0; s < draft.Squads.Count; s++)
                {
                    DraftSquad sq = draft.Squads[s];
                    if (sq.Tier == 1 && string.Equals(sq.UnitId, unitId, StringComparison.Ordinal))
                    {
                        return o;
                    }
                }
            }
            return -1;
        }

        private static bool TryFindPreferredOpenSlot(ContentCatalog catalog, DraftSession draft, NodeDef node, string unitId, out CellRef cell)
        {
            UnitDef unit = catalog.GetUnit(unitId);
            bool preferRear = unit != null && unit.Range > 1;
            IReadOnlyList<int> open = draft.OpenSlots;

            if (preferRear)
            {
                for (int i = 0; i < open.Count; i++)
                {
                    if (BoardGeometry.RowOf(open[i]) == 1)
                    {
                        CellRef c = CellRef.Board(open[i]);
                        if (draft.GetSquadAt(c) == null)
                        {
                            cell = c;
                            return true;
                        }
                    }
                }
            }

            for (int i = 0; i < open.Count; i++)
            {
                CellRef c = CellRef.Board(open[i]);
                if (draft.GetSquadAt(c) == null)
                {
                    cell = c;
                    return true;
                }
            }

            cell = default(CellRef);
            return false;
        }

        private static bool IsFlagSet(GameSession session, string key)
        {
            bool value;
            return session.TutorialState.TryGetValue(key, out value) && value;
        }
    }
}
