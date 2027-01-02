using System;
using IMS.App;
using IMS.Domain;

namespace IMS.View
{
    public enum FtueTarget { None, Move, Recruit, Battle, Reroll }

    public sealed class FtueStep
    {
        public string TipKey;
        public int Badge = 1;
        public FtueTarget Target;
        public CellRef From;
        public CellRef To;
        /// <summary>Set once the player has had the chance to act on a one-time note; null for plain action gates.</summary>
        public string SeenFlag;
        /// <summary>The hand shows at once instead of waiting for the idle delay.</summary>
        public bool Hand;
    }

    /// <summary>
    /// Experiential first-time lessons. A step is derived from the draft as it is right now, so it moves on only after
    /// the real action, survives a restart midway and never blocks any input. One-time notes are flags in
    /// GameSession.TutorialState under "ftue.", which the existing replay-help removes.
    /// </summary>
    public static class FtueGuide
    {
        public const string KeyReplay = "ftue.replay";
        public const string KeyClaim = "ftue.l4.claim";
        public const string KeyFormation = "ftue.l6.formation";
        public const string KeyScout = "ftue.l8.scout";
        public const string KeyReroll = "ftue.l9.reroll";
        public const string KeyFort = "ftue.l10.fort";
        public const string KeyPacks = "ftue.l11.packs";
        public const string KeySynergy = "ftue.l12.synergy";
        public const string KeyPhoenix = "ftue.l13.phoenix";

        /// <summary>Fort 3's lesson is over once its battle has started; fort 1 uses GuideController.KeyL1BattleDone.</summary>
        public const string KeyRecruitDone = "ftue.l3.battle";

        private const string Phoenix = "E04";

        public static bool Seen(GameSession session, string key)
        {
            bool value;
            return session.TutorialState.TryGetValue(key, out value) && value;
        }

        /// <summary>
        /// A fort already won teaches nothing new, unless the player asked to replay the help. The action lessons of
        /// forts 1 and 3 also end with their first battle, won or lost; replay-help removes that flag for one more run.
        /// </summary>
        public static bool Teaches(GameSession session, NodeDef node)
        {
            if (node == null) return false;
            if (node.Level == 1 && Seen(session, GuideController.KeyL1BattleDone)) return false;
            if (node.Level == 3 && Seen(session, KeyRecruitDone)) return false;
            return Seen(session, KeyReplay) || session.Progress.GetBestStars(node.Id) < 2;
        }

        public static bool IsRanged(ContentCatalog catalog, string unitId)
        {
            UnitDef unit = catalog.GetUnit(unitId);
            return unit != null && unit.Range > 1 && unitId != Phoenix;
        }

        public static FtueStep Draft(GameSession session)
        {
            if (session == null || session.State != GameState.Draft) return null;
            NodeDef node = session.CurrentNode;
            DraftSession draft = session.CurrentDraft;
            if (draft == null || !Teaches(session, node)) return null;

            switch (node.Level)
            {
                case 1: return FirstFort(session, draft, node);
                case 3: return FirstRecruit(session, draft, node);
                case 6: return Formation(session, draft) ?? Context(session, draft, node);
                default: return Context(session, draft, node);
            }
        }

        private static FtueStep FirstFort(GameSession session, DraftSession draft, NodeDef node)
        {
            return Merge(draft, node, 1) ?? Deploy(draft, 2) ?? Ready(draft, "ftue.battle", 3);
        }

        private static FtueStep FirstRecruit(GameSession session, DraftSession draft, NodeDef node)
        {
            bool shop = !draft.ShopClosed && draft.Credits > 0 && draft.Offers.Count > 0;
            if (shop && draft.Squads.Count == 0)
                return new FtueStep { TipKey = "ftue.recruit", Target = FtueTarget.Recruit, Hand = true };
            FtueStep merge = Merge(draft, node, 2);
            if (merge != null) return merge;
            bool merged = false;
            foreach (DraftSquad s in draft.Squads) merged |= s.Tier > 1;
            if (shop && !merged) return new FtueStep { TipKey = "ftue.recruit_more", Badge = 2, Target = FtueTarget.Recruit };
            return Deploy(draft, 3) ?? Ready(draft, "ftue.ready", 3);
        }

        private static FtueStep Merge(DraftSession draft, NodeDef node, int badge)
        {
            var squads = draft.Squads;
            for (int i = 0; i < squads.Count; i++)
            {
                DraftSquad a = squads[i];
                if (a.Tier >= node.MaxTier) continue;
                for (int j = i + 1; j < squads.Count; j++)
                {
                    DraftSquad b = squads[j];
                    if (b.Tier != a.Tier || !string.Equals(a.UnitId, b.UnitId, StringComparison.Ordinal)) continue;
                    bool aMoves = a.Cell.Kind == CellKind.Reserve && b.Cell.Kind == CellKind.Board;
                    return new FtueStep
                    {
                        TipKey = "ftue.merge", Badge = badge, Target = FtueTarget.Move,
                        From = aMoves ? a.Cell : b.Cell, To = aMoves ? b.Cell : a.Cell
                    };
                }
            }
            return null;
        }

        private static FtueStep Deploy(DraftSession draft, int badge)
        {
            foreach (DraftSquad s in draft.Squads)
            {
                if (s.Cell.Kind != CellKind.Reserve) continue;
                foreach (int slot in draft.OpenSlots)
                {
                    CellRef cell = CellRef.Board(slot);
                    if (draft.GetSquadAt(cell) == null)
                        return new FtueStep { TipKey = "ftue.deploy", Badge = badge, Target = FtueTarget.Move, From = s.Cell, To = cell };
                }
            }
            return null;
        }

        private static FtueStep Ready(DraftSession draft, string key, int badge)
        {
            return draft.CanStartBattle ? new FtueStep { TipKey = key, Badge = badge, Target = FtueTarget.Battle } : null;
        }

        // Fort 6: shield in front, mage behind. Done as soon as the two really stand that way.
        private static FtueStep Formation(GameSession session, DraftSession draft)
        {
            if (Seen(session, KeyFormation)) return null;
            DraftSquad ranged = null, guard = null;
            foreach (DraftSquad s in draft.Squads)
            {
                if (IsRanged(session.Catalog, s.UnitId)) ranged = ranged ?? s;
                else guard = guard ?? s;
            }
            if (ranged == null || guard == null) return null;

            bool rear = false, front = false;
            foreach (DraftSquad s in draft.Squads)
            {
                if (s.Cell.Kind != CellKind.Board) continue;
                bool back = BoardGeometry.RowOf(s.Cell.Index) == 1;
                if (back && IsRanged(session.Catalog, s.UnitId)) rear = true;
                if (!back && !IsRanged(session.Catalog, s.UnitId)) front = true;
            }
            if (rear && front)
            {
                session.TutorialState[KeyFormation] = true;
                return null;
            }

            DraftSquad mover = rear ? guard : ranged;
            int row = rear ? 0 : 1;
            foreach (int slot in draft.OpenSlots)
            {
                CellRef cell = CellRef.Board(slot);
                if (BoardGeometry.RowOf(slot) == row && draft.GetSquadAt(cell) == null)
                    return new FtueStep { TipKey = "ftue.formation", Target = FtueTarget.Move, From = mover.Cell, To = cell };
            }
            return new FtueStep { TipKey = "ftue.formation" };
        }

        // Optional notes: shown only when their subject is really there; none of them asks for a particular move.
        private static FtueStep Context(GameSession session, DraftSession draft, NodeDef node)
        {
            int level = node.Level;
            if (level == 9 && !Seen(session, KeyReroll) && draft.RerollStatus == RerollState.Ready)
                return new FtueStep { TipKey = "ftue.reroll", Target = FtueTarget.Reroll, SeenFlag = KeyReroll, Hand = true };
            if (level == 10 && node.Fort == FortRule.RUNE && !Seen(session, KeyFort))
                return Note("ftue.fort_double", KeyFort);
            if (level >= 12 && level <= 13 && !Seen(session, KeySynergy) && HasSynergy(session.Catalog, draft))
                return Note("ftue.synergy", KeySynergy);
            if (level >= 13 && !Seen(session, KeyPhoenix))
            {
                foreach (DraftSquad s in draft.Squads)
                    if (s.UnitId == Phoenix) return Note("ftue.phoenix", KeyPhoenix);
            }
            return null;
        }

        private static FtueStep Note(string key, string flag)
        {
            return new FtueStep { TipKey = key, SeenFlag = flag };
        }

        private static bool HasSynergy(ContentCatalog catalog, DraftSession draft)
        {
            foreach (DraftSquad a in draft.Squads)
            foreach (DraftSquad b in draft.Squads)
            {
                if (a.Cell.Kind != CellKind.Board || b.Cell.Kind != CellKind.Board || a.UnitId == b.UnitId) continue;
                if (catalog.GetUnit(a.UnitId).Faction == catalog.GetUnit(b.UnitId).Faction) return true;
            }
            return false;
        }
    }
}
