using System.Collections.Generic;
using IMS.Domain;
using IMS.App;
using NUnit.Framework;

namespace IMS.Tests.EditMode
{
    public sealed class IoMerge23BoundaryTests
    {
        [TestCase("L015", false, false)]
        [TestCase("L015", true, false)]
        [TestCase("L016", false, true)]
        [TestCase("L016", true, true)]
        public void SameT2_RespectActualCampaignCap(string nodeId, bool sourceReserve, bool shouldMerge)
        {
            ContentCatalog catalog = TestContentHelper.LoadCatalog();
            NodeDef node = catalog.GetNode(nodeId);
            var draft = new DraftSession(catalog, node, new Faction[] { Faction.Ember, Faction.Grove }, UnlockRules.GetUnlockedUnits(node.Level));
            var from = sourceReserve ? CellRef.Reserve(0) : CellRef.Board(1);
            var to = CellRef.Board(2);
            var snap = draft.Snapshot();
            snap.Squads = new List<DraftSquadSnapshot> {
                new DraftSquadSnapshot { Id=1, UnitId="E02", Tier=2, Hp=22, CellKind=sourceReserve ? CellKind.Reserve : CellKind.Board, CellIndex=sourceReserve ? 0 : 1 },
                new DraftSquadSnapshot { Id=2, UnitId="E02", Tier=2, Hp=22, CellKind=CellKind.Board, CellIndex=2 }
            };
            snap.NextSquadId = 3;
            draft = DraftSession.Restore(catalog, snap);
            var result = draft.MoveOrMerge(from,to);
            Assert.AreEqual(shouldMerge, result.Success);
            Assert.AreEqual(shouldMerge, result.Merged);
            if (shouldMerge) {
                Assert.IsNull(draft.GetSquadAt(from));
                Assert.AreEqual(3, draft.GetSquadAt(to).Tier);
                Assert.AreEqual(1, draft.GetSquadAt(to).Id);
                Assert.AreEqual(FixedMath.SquadHp(catalog.GetUnit("E02"),catalog.GetTier(3)),draft.GetSquadAt(to).Hp);
            } else {
                Assert.AreEqual(DraftResultCode.MaxTierReached, result.Code);
                Assert.AreEqual(2,draft.GetSquadAt(from).Tier);
                Assert.AreEqual(2,draft.GetSquadAt(to).Tier);
            }
        }
    }
}