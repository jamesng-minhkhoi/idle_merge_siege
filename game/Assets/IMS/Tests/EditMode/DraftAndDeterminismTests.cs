using System;
using System.Collections.Generic;
using IMS.Domain;
using IMS.App;
using Newtonsoft.Json;
using NUnit.Framework;

namespace IMS.Tests.EditMode
{
    [TestFixture]
    public sealed class DraftAndDeterminismTests
    {
        private static GameSession StartDraft(int level)
        {
            var progress = new ProgressState(0);
            for (int i = 1; i < level; i++) progress.BestStars["L" + i.ToString("D3")] = 3;
            var session = new GameSession(TestContentHelper.LoadCatalog(), new ManualClock(1700000000L), progress);
            Assert.IsTrue(session.OpenScout("L" + level.ToString("D3")).Success);
            Assert.IsTrue(session.EnterDraft().Success);
            return session;
        }

        [TestCase(3)]
        [TestCase(5)]
        [TestCase(9)]
        public void FinalPoint_KeepsDisplayedOffers_RejectsExtraBuy_AndReplaysExactly(int level)
        {
            GameSession session = StartDraft(level);
            while (session.CurrentDraft.Credits > 1)
                Assert.IsTrue(session.BuyOffer(0).Success);

            DraftSnapshot before = session.CurrentDraft.Snapshot();
            Assert.AreEqual(1, before.Credits);
            Assert.AreEqual(level == 3 ? 1 : 3, before.Offers.Count); // L3 has one unit type.
            int pick = before.Offers.Count > 1 ? 1 : 0;
            DraftResult purchase = session.BuyOffer(pick);
            Assert.IsTrue(purchase.Success);
            Assert.IsFalse(purchase.Merged);
            var spent = session.CurrentDraft;
            if (level == 9) Assert.IsNotNull(spent.GetSquadAt(CellRef.Reserve(1)));
            Assert.AreEqual(0, spent.Credits);
            Assert.IsTrue(spent.ShopClosed);
            CollectionAssert.AreEqual(before.Offers, spent.Offers);
            Assert.AreEqual(before.RngState, spent.RngState);
            Assert.AreEqual(before.Drought, spent.Drought);
            string after = JsonConvert.SerializeObject(spent.Snapshot());
            Assert.AreEqual(DraftResultCode.ShopClosed, session.BuyOffer(2).Code);
            Assert.AreEqual(after, JsonConvert.SerializeObject(session.CurrentDraft.Snapshot()));
            Assert.IsTrue(session.CanUndoRecruit);
            Assert.IsTrue(session.UndoRecruit());
            Assert.IsFalse(session.UndoRecruit());
            Assert.AreEqual(JsonConvert.SerializeObject(before),
                JsonConvert.SerializeObject(session.CurrentDraft.Snapshot()));
            Assert.IsTrue(session.BuyOffer(pick).Success);
            Assert.AreEqual(after, JsonConvert.SerializeObject(session.CurrentDraft.Snapshot()));

            var reopened = GameSession.FromSaveData(session.Catalog, new ManualClock(1700000000L), session.ToSaveData());
            Assert.AreEqual(after, JsonConvert.SerializeObject(reopened.CurrentDraft.Snapshot()));
            Assert.IsFalse(reopened.CanUndoRecruit);
            Assert.IsFalse(reopened.UndoRecruit());
            Assert.AreEqual(DraftResultCode.ShopClosed, reopened.BuyOffer(1).Code);
        }

        [TestCase(3)]
        [TestCase(9)]
        [TestCase(21)]
        public void UndoRecruit_ExactReplayIncludingPityAndLastPoint(int level)
        {
            GameSession session = StartDraft(level);
            Assert.IsFalse(session.UndoRecruit());
            while (!session.CurrentDraft.ShopClosed)
            {
                var draft = session.CurrentDraft;
                int pick = draft.ShopIndex % draft.Offers.Count;
                string before = JsonConvert.SerializeObject(draft.Snapshot());
                DraftResult purchase = session.BuyOffer(pick);
                if (!purchase.Success)
                {
                    Assert.AreEqual(DraftResultCode.NoSpace, purchase.Code);
                    Assert.AreEqual(before, JsonConvert.SerializeObject(draft.Snapshot()));
                    bool eligible = !draft.Purchases[draft.Purchases.Count - 1].Merged;
                    Assert.AreEqual(eligible, session.CanUndoRecruit);
                    Assert.AreEqual(eligible, session.UndoRecruit());
                    Assert.IsFalse(session.UndoRecruit());
                    return;
                }
                if (purchase.Merged)
                {
                    Assert.IsFalse(session.UndoRecruit());
                    continue;
                }
                string after = JsonConvert.SerializeObject(session.CurrentDraft.Snapshot());
                Assert.IsFalse(session.BuyOffer(-1).Success);
                Assert.IsTrue(session.UndoRecruit());
                Assert.IsFalse(session.UndoRecruit());
                Assert.AreEqual(before, JsonConvert.SerializeObject(session.CurrentDraft.Snapshot()));
                Assert.IsTrue(session.BuyOffer(pick).Success);
                Assert.AreEqual(after, JsonConvert.SerializeObject(session.CurrentDraft.Snapshot()));
            }
            Assert.AreEqual(0, session.CurrentDraft.Credits);
        }

        private static void MergeFirstPair(GameSession session)
        {
            var squads = session.CurrentDraft.Squads;
            // Any legal pair will do: which units repeat depends on the shop rules.
            for (int i = 0; i < squads.Count; i++)
            for (int j = i + 1; j < squads.Count; j++)
            {
                if (squads[i].UnitId != squads[j].UnitId || squads[i].Tier != squads[j].Tier
                    || squads[i].Tier >= session.CurrentNode.MaxTier) continue;
                Assert.IsTrue(session.MoveOrMerge(squads[j].Cell, squads[i].Cell).Merged);
                return;
            }
            Assert.Fail("Expected a legal merge among the L009 recruits.");
        }

        [Test]
        public void FinalPoint_BattleEndsUndo()
        {
            GameSession session = StartDraft(9);
            var draft = session.CurrentDraft;
            while (draft.Credits > 0) Assert.IsTrue(session.BuyOffer(0).Success);
            Assert.IsTrue(session.CanUndoRecruit);
            Assert.IsTrue(session.StartBattle().Success);
            Assert.IsFalse(session.CanUndoRecruit);
            Assert.IsFalse(session.UndoRecruit());
            Assert.AreEqual(0, draft.Credits);
        }

        // L9 with two bench squads of a unit the first card does not offer (or of that very unit), so what the
        // recruit X can and cannot merge with does not depend on the shop draw.
        private static DraftSession BenchPair(out ContentCatalog catalog, bool sameAsFirstOffer, int credits = 0, int drought = 0)
        {
            catalog = TestContentHelper.LoadCatalog();
            var fresh = new DraftSession(catalog, catalog.GetNode("L009"), new Faction[] { Faction.Ember }, UnlockRules.GetUnlockedUnits(9));
            string unitId = fresh.Offers[0];
            if (!sameAsFirstOffer)
                foreach (string other in fresh.Pool)
                    if (other != fresh.Offers[0]) { unitId = other; break; }
            int hp = FixedMath.SquadHp(catalog.GetUnit(unitId), catalog.GetTier(1));
            DraftSnapshot start = fresh.Snapshot();
            start.Squads = new List<DraftSquadSnapshot>
            {
                new DraftSquadSnapshot { Id = 1, UnitId = unitId, Tier = 1, Hp = hp, CellKind = CellKind.Reserve, CellIndex = 0 },
                new DraftSquadSnapshot { Id = 2, UnitId = unitId, Tier = 1, Hp = hp, CellKind = CellKind.Reserve, CellIndex = 1 }
            };
            start.NextSquadId = 3;
            start.Drought = drought;
            if (credits > 0) start.Credits = credits;
            return DraftSession.Restore(catalog, start);
        }

        private static string Json(DraftSession draft) { return JsonConvert.SerializeObject(draft.Snapshot()); }

        [TestCase(0, 0)]
        [TestCase(0, 2)] // pity owed after the buy
        [TestCase(1, 0)] // the last point closes the shop
        public void SelectiveUndo_AfterIndependentMerge_MatchesNeverHavingBought(int credits, int drought)
        {
            ContentCatalog catalog;
            DraftSession bought = BenchPair(out catalog, false, credits, drought);
            DraftSession direct = DraftSession.Restore(catalog, bought.Snapshot());
            DraftSnapshot before = bought.Snapshot();

            Assert.IsTrue(bought.Buy(0, rememberRecruit: true).Success);
            Assert.IsTrue(bought.MoveOrMerge(CellRef.Reserve(1), CellRef.Reserve(0)).Merged);
            Assert.IsTrue(direct.MoveOrMerge(CellRef.Reserve(1), CellRef.Reserve(0)).Merged);
            Assert.IsTrue(bought.CanUndoRecruit);
            bought = bought.UndoRecruit();

            Assert.AreEqual(1, bought.Squads.Count);
            Assert.AreEqual(2, bought.GetSquadAt(CellRef.Reserve(0)).Tier);
            Assert.AreEqual(before.Credits, bought.Credits);
            CollectionAssert.AreEqual(before.Offers, bought.Offers);
            Assert.AreEqual(before.RngState, bought.RngState);
            Assert.AreEqual(before.Drought, bought.Drought);
            Assert.AreEqual(Json(direct), Json(bought));
            Assert.IsNull(bought.UndoRecruit(), "one refund only");

            Assert.IsTrue(direct.Buy(0).Success);
            Assert.IsTrue(bought.Buy(0).Success);
            Assert.AreEqual(Json(direct), Json(bought));
        }

        [Test]
        public void SelectiveUndo_RemovesTheRecruitWhereverItWasMovedOrSwapped()
        {
            ContentCatalog catalog;
            DraftSession draft = BenchPair(out catalog, false);
            int credits = draft.Credits;
            Assert.IsTrue(draft.Buy(0, rememberRecruit: true).Success);
            CellRef home = draft.GetSquadById(3).Cell;
            CellRef other = CellRef.Board(draft.OpenSlots[1]);

            Assert.IsTrue(draft.MoveOrMerge(home, other).Success);
            Assert.IsTrue(draft.MoveOrMerge(other, CellRef.Reserve(0)).Success); // swap with squad 1
            Assert.IsTrue(draft.CanUndoRecruit);
            draft = draft.UndoRecruit();

            Assert.IsNull(draft.GetSquadById(3));
            Assert.AreEqual(2, draft.Squads.Count);
            Assert.AreEqual(other, draft.GetSquadById(1).Cell, "the swapped squad stays where it is now");
            Assert.AreEqual(CellRef.Reserve(1), draft.GetSquadById(2).Cell);
            Assert.AreEqual(credits, draft.Credits);
            Assert.AreEqual(3, draft.NextSquadId);
            Assert.AreEqual(0, draft.Purchases.Count);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void SelectiveUndo_EndsWhenTheRecruitMerges(bool recruitIsDragged)
        {
            ContentCatalog catalog;
            DraftSession draft = BenchPair(out catalog, true);
            Assert.IsTrue(draft.Buy(0, rememberRecruit: true).Success);
            CellRef x = draft.GetSquadById(3).Cell;
            DraftResult merge = recruitIsDragged
                ? draft.MoveOrMerge(x, CellRef.Reserve(0))
                : draft.MoveOrMerge(CellRef.Reserve(0), x);
            Assert.IsTrue(merge.Merged);
            Assert.IsFalse(draft.CanUndoRecruit);
            Assert.IsNull(draft.UndoRecruit());
        }

        [Test]
        public void SelectiveUndo_ALaterBuyMovesTheWindow_AndReloadDropsIt()
        {
            GameSession session = StartDraft(9);
            Assert.IsTrue(session.BuyOffer(0).Success);
            string afterFirst = Json(session.CurrentDraft);
            Assert.IsTrue(session.BuyOffer(0).Success);
            Assert.IsFalse(session.BuyOffer(-1).Success);
            Assert.IsTrue(session.UndoRecruit());
            Assert.AreEqual(afterFirst, Json(session.CurrentDraft));
            Assert.IsFalse(session.UndoRecruit(), "the earlier recruit is final");

            Assert.IsTrue(session.BuyOffer(0).Success);
            var reopened = GameSession.FromSaveData(session.Catalog, new ManualClock(1700000000L), session.ToSaveData());
            Assert.IsFalse(reopened.UndoRecruit());
        }

        [Test]
        public void UndoRecruit_ReopenRetainsPurchaseWithoutReplayingRefund()
        {
            GameSession session = StartDraft(9);
            Assert.IsTrue(session.BuyOffer(1).Success);
            var reopened = GameSession.FromSaveData(session.Catalog, new ManualClock(1700000000L), session.ToSaveData());
            Assert.AreEqual(JsonConvert.SerializeObject(session.CurrentDraft.Snapshot()),
                JsonConvert.SerializeObject(reopened.CurrentDraft.Snapshot()));
            Assert.IsFalse(reopened.UndoRecruit());
        }

        [Test]
        public void UndoRecruit_SurvivesMove_InvalidatedByResetDemoFightAndRetry()
        {
            GameSession session = StartDraft(9);
            Assert.IsTrue(session.BuyOffer(0).Success);
            CellRef source = session.CurrentDraft.Squads[0].Cell;
            Assert.IsFalse(session.MoveOrMerge(source, source).Success);
            Assert.IsTrue(session.CanUndoRecruit);
            Assert.IsTrue(session.MoveOrMerge(source, CellRef.Reserve(0)).Success);
            Assert.IsTrue(session.UndoRecruit());
            Assert.AreEqual(0, session.CurrentDraft.Squads.Count);
            Assert.IsTrue(session.BuyOffer(0).Success);
            Assert.IsTrue(session.RestartDraft().Success);
            Assert.IsFalse(session.UndoRecruit());
            Assert.IsTrue(session.BuyOffer(0, manual: false).Success);
            Assert.IsFalse(session.UndoRecruit());
            Assert.IsTrue(session.BuyOffer(0).Success);
            Assert.IsTrue(session.StartBattle().Success);
            Assert.IsFalse(session.UndoRecruit());
            Assert.IsTrue(session.AdvanceFromField().Success);
            if (session.State == GameState.Siege) Assert.IsTrue(session.AdvanceFromSiege().Success);
            Assert.IsTrue(session.RetryCurrentNode().Success);
            Assert.IsTrue(session.EnterDraft().Success);
            Assert.IsFalse(session.UndoRecruit());
        }

        [Test]
        public void UndoRecruit_SwapKeepsWindow_MergingTheRecruitEndsIt()
        {
            GameSession session = StartDraft(9);
            for (int i = 0; i < 5; i++)
            {
                Assert.IsTrue(session.BuyOffer(0).Success);
                var squads = session.CurrentDraft.Squads;
                for (int j = 0; j < i; j++)
                {
                    if (squads[j].UnitId != squads[i].UnitId) continue;
                    Assert.IsTrue(session.MoveOrMerge(squads[i].Cell, squads[j].Cell).Merged);
                    Assert.IsFalse(session.UndoRecruit());
                    return;
                }
                if (i == 1)
                {
                    Assert.IsTrue(session.MoveOrMerge(squads[0].Cell, squads[1].Cell).Success);
                    Assert.IsTrue(session.CanUndoRecruit);
                }
            }
            Assert.Fail("Expected a pair from the four-unit pack.");
        }

        [Test]
        public void Xorshift32_And_RejectionSampling_Exact()
        {
            var rng = new Xorshift32(1u);
            uint x = 1u;
            x ^= x << 13;
            x ^= x >> 17;
            x ^= x << 5;
            Assert.AreEqual(x, rng.NextUInt32());

            var zeroSeed = new Xorshift32(0u);
            Assert.AreEqual(1u, zeroSeed.State);

            // n == 1 must not infinite-loop and must consume exactly 1 step returning 0.
            var oneRng = new Xorshift32(42u);
            Assert.AreEqual(0, oneRng.Next(1));
            var refRng = new Xorshift32(42u);
            refRng.NextUInt32();
            Assert.AreEqual(refRng.State, oneRng.State);

            var boundRng = new Xorshift32(12345u);
            for (int i = 0; i < 500; i++)
            {
                int v = boundRng.Next(3);
                Assert.IsTrue(v >= 0 && v < 3);
            }
        }

        [Test]
        public void SeedDerivation_IsOrderIndependentAndCanonical()
        {
            uint s1 = SeedDeriver.DeriveDraftSeed(
                "v1", "L011",
                new Faction[] { Faction.Grove, Faction.Ember },
                new string[] { "E02", "E01", "G01" },
                1017111);
            uint s2 = SeedDeriver.DeriveDraftSeed(
                "v1", "L011",
                new Faction[] { Faction.Ember, Faction.Grove },
                new string[] { "G01", "E01", "E02" },
                1017111);
            uint s3 = SeedDeriver.DeriveDraftSeed(
                "v1", "L011",
                new Faction[] { Faction.Ember },
                new string[] { "E01", "E02", "G01" },
                1017111);

            Assert.AreNotEqual(0u, s1);
            Assert.AreEqual(s1, s2);
            Assert.AreNotEqual(s1, s3);
        }

        [Test]
        public void L001_InitializesWithTwoE02InReserve_NoShop()
        {
            ContentCatalog catalog = TestContentHelper.LoadCatalog();
            var draft = new DraftSession(catalog, catalog.GetNode("L001"), new Faction[] { Faction.Ember }, UnlockRules.GetUnlockedUnits(1));

            Assert.AreEqual(0, draft.Credits);
            Assert.IsTrue(draft.ShopClosed);
            Assert.AreEqual(0, draft.Offers.Count);
            Assert.AreEqual(3, draft.NextSquadId);
            Assert.IsFalse(draft.CanStartBattle);

            DraftSquad r0 = draft.GetSquadAt(CellRef.Reserve(0));
            DraftSquad r1 = draft.GetSquadAt(CellRef.Reserve(1));
            Assert.IsNotNull(r0);
            Assert.IsNotNull(r1);
            Assert.AreEqual(1, r0.Id);
            Assert.AreEqual("E02", r0.UnitId);
            Assert.AreEqual(1, r0.Tier);
            Assert.AreEqual(2, r1.Id);
            Assert.AreEqual("E02", r1.UnitId);
            Assert.AreEqual(1, r1.Tier);
        }

        [Test]
        public void MoveMergeSwap_And_RefusedActions_Exact()
        {
            ContentCatalog catalog = TestContentHelper.LoadCatalog();
            NodeDef l002 = catalog.GetNode("L002"); // slots 2 -> open [1, 2], max_tier 2
            var draft = new DraftSession(catalog, l002, new Faction[] { Faction.Ember }, UnlockRules.GetUnlockedUnits(2));

            // Move onto closed cell refused.
            uint rngBefore = draft.RngState;
            DraftResult closed = draft.MoveOrMerge(CellRef.Reserve(0), CellRef.Board(0));
            Assert.IsFalse(closed.Success);
            Assert.AreEqual(DraftResultCode.CellClosed, closed.Code);
            Assert.AreEqual(rngBefore, draft.RngState);

            // Empty source refused.
            DraftResult empty = draft.MoveOrMerge(CellRef.Board(1), CellRef.Board(2));
            Assert.AreEqual(DraftResultCode.SourceEmpty, empty.Code);

            // Same cell refused.
            DraftResult same = draft.MoveOrMerge(CellRef.Reserve(0), CellRef.Reserve(0));
            Assert.AreEqual(DraftResultCode.SameCell, same.Code);

            // Valid move R0 -> B1 (ID 1) and R1 -> B2 (ID 2).
            Assert.IsTrue(draft.MoveOrMerge(CellRef.Reserve(0), CellRef.Board(1)).Success);
            Assert.IsTrue(draft.MoveOrMerge(CellRef.Reserve(1), CellRef.Board(2)).Success);
            Assert.IsTrue(draft.CanStartBattle);

            // Merge ID 1 onto ID 2 -> lower ID (1) survives in DROP TARGET cell (B2) at tier 2, full HP (22).
            DraftResult merge = draft.MoveOrMerge(CellRef.Board(1), CellRef.Board(2));
            Assert.IsTrue(merge.Success);
            Assert.IsTrue(merge.Merged);
            Assert.AreEqual(1, merge.AffectedSquadId);
            Assert.IsNull(draft.GetSquadAt(CellRef.Board(1)));
            DraftSquad merged = draft.GetSquadAt(CellRef.Board(2));
            Assert.IsNotNull(merged);
            Assert.AreEqual(1, merged.Id);
            Assert.AreEqual(2, merged.Tier);
            Assert.AreEqual(22, merged.Hp);
        }

        [Test]
        public void SwapDifferentSquad_And_MaxTierMergeRefused()
        {
            ContentCatalog catalog = TestContentHelper.LoadCatalog();
            NodeDef l005 = catalog.GetNode("L005"); // slots 3 -> [1,2,0], budget 4, fixed Ember
            var draft = new DraftSession(catalog, l005, new Faction[] { Faction.Ember }, UnlockRules.GetUnlockedUnits(5));

            // L005 shop 1: [E01, E02, E02]; shop 2: [E01, E02, E01]; shop 3: [E02, E01, E02]
            Assert.IsTrue(draft.Buy(0).Success); // E01 -> B1 (ID 1)
            Assert.IsTrue(draft.Buy(1).Success); // E02 -> B2 (ID 2)

            // Swap E01 (B1) and E02 (B2).
            DraftResult swap = draft.MoveOrMerge(CellRef.Board(1), CellRef.Board(2));
            Assert.IsTrue(swap.Success);
            Assert.IsFalse(swap.Merged);
            Assert.AreEqual("E02", draft.GetSquadAt(CellRef.Board(1)).UnitId);
            Assert.AreEqual("E01", draft.GetSquadAt(CellRef.Board(2)).UnitId);

            // Buy another E01 (shop 3 offer 1) -> B0 (ID 3), merge into T2 at B2.
            Assert.IsTrue(draft.Buy(1).Success); // E01 -> B0 (ID 3)
            Assert.IsTrue(draft.MoveOrMerge(CellRef.Board(0), CellRef.Board(2)).Merged);
            Assert.AreEqual(2, draft.GetSquadAt(CellRef.Board(2)).Tier);

            // Buy another E01 (shop 4 offer 0) -> B0 (ID 4), T1 E01 vs T2 E01 -> swaps (different tier does NOT merge!).
            Assert.IsTrue(draft.Buy(0).Success); // E01 -> B0 (ID 4)
            DraftResult diffTier = draft.MoveOrMerge(CellRef.Board(0), CellRef.Board(2));
            Assert.IsTrue(diffTier.Success);
            Assert.IsFalse(diffTier.Merged);
            Assert.AreEqual(2, draft.GetSquadAt(CellRef.Board(0)).Tier);
            Assert.AreEqual(1, draft.GetSquadAt(CellRef.Board(2)).Tier);
            Assert.AreEqual(0, draft.Credits);
            Assert.IsTrue(draft.ShopClosed);

            // Buying at 0 credits refused without changing RNG or state.
            uint rngBefore = draft.RngState;
            DraftResult buyClosed = draft.Buy(0);
            Assert.AreEqual(DraftResultCode.ShopClosed, buyClosed.Code);
            Assert.AreEqual(rngBefore, draft.RngState);
        }

        [Test]
        public void FullBoardAndReserve_ImmediateMergeOrRefused()
        {
            ContentCatalog catalog = TestContentHelper.LoadCatalog();
            // L003 has 2 board slots + 2 reserve slots = 4 spaces; budget 3.
            // Use L009 (4 board + 2 reserve = 6 spaces, budget 6) to fill all 6 spaces then buy matching / non-matching.
            NodeDef l009 = catalog.GetNode("L009");
            var draft = new DraftSession(catalog, l009, new Faction[] { Faction.Ember }, UnlockRules.GetUnlockedUnits(9));

            // Make a custom L004-like node with 1 board slot, budget 5, allowed E01/E02/E03, max_tier 2.
            var tightNode = new NodeDef(
                "T_FULL", 9, 1, "Test", 1, "PUBLIC", NodeCategory.NORMAL, "Full", "",
                999, 1, 5, DraftMode.Seeded, new List<string> { "E01", "E02", "E03" },
                1, 2, new List<EnemySpawnDef> { new EnemySpawnDef(0, "E02", 1) },
                FortRule.GATE, 2, 25, "", null, 2, "");
            var tightCatalog = new ContentCatalog(
                catalog.ContentVersion,
                new List<UnitDef>(catalog.Units),
                new List<TierDef>(catalog.Tiers),
                catalog.Affinity,
                new List<FortDef>(catalog.Forts),
                catalog.FortPhase2TickCap,
                new List<NodeDef> { tightNode },
                catalog.Economy,
                catalog.FixedOffers,
                catalog.PlayerTierMaxAtLaunch,
                new Dictionary<int, int>());

            var d = new DraftSession(tightCatalog, tightNode, new Faction[] { Faction.Ember }, new string[] { "E01", "E02", "E03" });
            // Fill the board, then check each bench purchase and replay.
            Assert.IsTrue(d.Buy(0).Success);
            for (int slot = 0; slot < 2; slot++)
            {
                string before = JsonConvert.SerializeObject(d.Snapshot());
                Assert.IsTrue(d.Buy(0, rememberRecruit: true).Success);
                Assert.IsNotNull(d.GetSquadAt(CellRef.Reserve(slot)));
                d = d.UndoRecruit();
                Assert.AreEqual(before, JsonConvert.SerializeObject(d.Snapshot()));
                Assert.IsTrue(d.Buy(0, rememberRecruit: true).Success);
            }
            Assert.AreEqual(3, d.Squads.Count);
            Assert.AreEqual(2, d.Credits);

            // Find a matching offer and verify it merges immediately without taking a 4th slot.
            int matchIdx = -1;
            for (int i = 0; i < d.Offers.Count; i++)
            {
                for (int s = 0; s < d.Squads.Count; s++)
                {
                    if (d.Squads[s].Tier == 1 && d.Squads[s].UnitId == d.Offers[i])
                    {
                        matchIdx = i;
                        break;
                    }
                }
                if (matchIdx >= 0) break;
            }
            Assert.GreaterOrEqual(matchIdx, 0, "Fixture needs an immediate merge.");
            DraftResult res = d.Buy(matchIdx, rememberRecruit: true);
            Assert.IsFalse(d.CanUndoRecruit);
            Assert.IsTrue(res.Success);
            Assert.IsTrue(res.Merged);
            Assert.AreEqual(3, d.Squads.Count);
            Assert.AreEqual(1, d.Credits);

            // Now test invalid offer index leaves RNG and credits unchanged.
            uint rngBefore = d.RngState;
            int creditsBefore = d.Credits;
            DraftResult badIdx = d.Buy(99);
            Assert.AreEqual(DraftResultCode.InvalidOfferIndex, badIdx.Code);
            Assert.AreEqual(rngBefore, d.RngState);
            Assert.AreEqual(creditsBefore, d.Credits);
        }

        [Test]
        public void FullBoardAndReserve_NoMatch_RefusesPurchaseAndPreservesRng()
        {
            ContentCatalog catalog = TestContentHelper.LoadCatalog();
            // Create a synthetic seeded node where all 3 spaces are occupied by T2 squads (cannot merge with any T1 offer!).
            var tightNode = new NodeDef(
                "T_NOSPACE", 9, 1, "Test", 1, "PUBLIC", NodeCategory.NORMAL, "NoSpace", "",
                777, 1, 10, DraftMode.Seeded, new List<string> { "E01", "E02", "E03" },
                1, 2, new List<EnemySpawnDef> { new EnemySpawnDef(0, "E02", 1) },
                FortRule.GATE, 2, 25, "", null, 2, "");
            var tightCatalog = new ContentCatalog(
                catalog.ContentVersion,
                new List<UnitDef>(catalog.Units),
                new List<TierDef>(catalog.Tiers),
                catalog.Affinity,
                new List<FortDef>(catalog.Forts),
                catalog.FortPhase2TickCap,
                new List<NodeDef> { tightNode },
                catalog.Economy,
                catalog.FixedOffers,
                catalog.PlayerTierMaxAtLaunch,
                new Dictionary<int, int>());

            var d = new DraftSession(tightCatalog, tightNode, new Faction[] { Faction.Ember }, new string[] { "E01", "E02", "E03" });
            // Fill via snapshot with 3 T2 squads so no T1 merge exists.
            DraftSnapshot snap = d.Snapshot();
            snap.Squads = new List<DraftSquadSnapshot>
            {
                new DraftSquadSnapshot { Id = 1, UnitId = "E01", Tier = 2, Hp = 31, CellKind = CellKind.Board, CellIndex = 1 },
                new DraftSquadSnapshot { Id = 2, UnitId = "E02", Tier = 2, Hp = 22, CellKind = CellKind.Reserve, CellIndex = 0 },
                new DraftSquadSnapshot { Id = 3, UnitId = "E03", Tier = 2, Hp = 15, CellKind = CellKind.Reserve, CellIndex = 1 }
            };
            snap.NextSquadId = 4;
            d = DraftSession.Restore(tightCatalog, snap);

            uint rngBefore = d.RngState;
            int creditsBefore = d.Credits;
            var offersBefore = new List<string>(d.Offers);

            DraftResult refused = d.Buy(0);
            Assert.IsFalse(refused.Success);
            Assert.AreEqual(DraftResultCode.NoSpace, refused.Code);
            Assert.AreEqual(rngBefore, d.RngState);
            Assert.AreEqual(creditsBefore, d.Credits);
            CollectionAssert.AreEqual(offersBefore, d.Offers);
        }

        [Test]
        public void Pity_AfterTwoMisses_ReplacesThirdOfferAndResetsDrought()
        {
            ContentCatalog catalog = TestContentHelper.LoadCatalog();
            // Pool: E01, E02, E03, E04 (4 Ember units unlocked at L13) so misses happen naturally!
            var node = new NodeDef(
                "T_PITY2", 13, 1, "Test", 1, "PUBLIC", NodeCategory.NORMAL, "Pity", "",
                1, 4, 6, DraftMode.Seeded, new List<string> { "ALL_EMBER" },
                1, 2, new List<EnemySpawnDef> { new EnemySpawnDef(0, "E02", 1) },
                FortRule.GATE, 2, 25, "", null, 2, "");
            var cat = new ContentCatalog(
                catalog.ContentVersion,
                new List<UnitDef>(catalog.Units),
                new List<TierDef>(catalog.Tiers),
                catalog.Affinity,
                new List<FortDef>(catalog.Forts),
                catalog.FortPhase2TickCap,
                new List<NodeDef> { node },
                catalog.Economy,
                catalog.FixedOffers,
                catalog.PlayerTierMaxAtLaunch,
                new Dictionary<int, int>());

            bool observedPity = false;
            for (long seed = 1; seed <= 500; seed++)
            {
                var n = new NodeDef(
                    "T_PITY2", 13, 1, "Test", 1, "PUBLIC", NodeCategory.NORMAL, "Pity", "",
                    seed, 4, 6, DraftMode.Seeded, new List<string> { "ALL_EMBER" },
                    1, 2, new List<EnemySpawnDef> { new EnemySpawnDef(0, "E02", 1) },
                    FortRule.GATE, 2, 25, "", null, 2, "");
                var c = new ContentCatalog(
                    catalog.ContentVersion,
                    new List<UnitDef>(catalog.Units),
                    new List<TierDef>(catalog.Tiers),
                    catalog.Affinity,
                    new List<FortDef>(catalog.Forts),
                    catalog.FortPhase2TickCap,
                    new List<NodeDef> { n },
                    catalog.Economy,
                    catalog.FixedOffers,
                    catalog.PlayerTierMaxAtLaunch,
                    new Dictionary<int, int>());

                var d = new DraftSession(c, n, new Faction[] { Faction.Ember }, new string[] { "E01", "E02", "E03", "E04" });
                // Buy offer 0 -> creates T1.
                Assert.IsTrue(d.Buy(0).Success);
                if (d.Drought != 1) continue;
                // Buy non-matching offer if available to reach drought == 2.
                int nonMatch = FindNonMatchingOffer(d);
                if (nonMatch < 0) continue;
                Assert.IsTrue(d.Buy(nonMatch).Success);
                if (d.Drought != 2) continue;

                // Now credits == 4, drought == 2! Next buy MUST trigger pity replacing offer[2] and resetting drought to 0!
                int nonMatch2 = FindNonMatchingOffer(d);
                if (nonMatch2 < 0) continue;
                string before = JsonConvert.SerializeObject(d.Snapshot());
                Assert.IsTrue(d.Buy(nonMatch2, rememberRecruit: true).Success);
                string after = JsonConvert.SerializeObject(d.Snapshot());
                d = d.UndoRecruit();
                Assert.AreEqual(2, d.Drought);
                Assert.AreEqual(before, JsonConvert.SerializeObject(d.Snapshot()));
                Assert.IsTrue(d.Buy(nonMatch2, rememberRecruit: true).Success);
                Assert.AreEqual(after, JsonConvert.SerializeObject(d.Snapshot()));
                Assert.AreEqual(0, d.Drought);
                List<string> eligible = d.GetEligiblePityTypes();
                Assert.IsTrue(eligible.Contains(d.Offers[2]), "Offer[2] must be an eligible match after 2 misses.");
                observedPity = true;
                break;
            }
            Assert.IsTrue(observedPity, "Expected to observe 2-miss pity trigger within 500 seeds.");
        }

        [Test]
        public void Pity_OnLastCredit_AlwaysProvidesMatch()
        {
            ContentCatalog catalog = TestContentHelper.LoadCatalog();
            bool testedLastCredit = false;

            for (long seed = 1; seed <= 200; seed++)
            {
                var n = new NodeDef(
                    "T_LAST", 13, 1, "Test", 1, "PUBLIC", NodeCategory.NORMAL, "Last", "",
                    seed, 6, 4, DraftMode.Seeded, new List<string> { "ALL_EMBER" },
                    1, 2, new List<EnemySpawnDef> { new EnemySpawnDef(0, "E02", 1) },
                    FortRule.GATE, 2, 25, "", null, 2, "");
                var c = new ContentCatalog(
                    catalog.ContentVersion,
                    new List<UnitDef>(catalog.Units),
                    new List<TierDef>(catalog.Tiers),
                    catalog.Affinity,
                    new List<FortDef>(catalog.Forts),
                    catalog.FortPhase2TickCap,
                    new List<NodeDef> { n },
                    catalog.Economy,
                    catalog.FixedOffers,
                    catalog.PlayerTierMaxAtLaunch,
                    new Dictionary<int, int>());

                var d = new DraftSession(c, n, new Faction[] { Faction.Ember }, new string[] { "E01", "E02", "E03", "E04" });
                Assert.IsTrue(d.Buy(0).Success); // 3 left
                Assert.IsTrue(d.Buy(0).Success); // 2 left
                Assert.IsTrue(d.Buy(0).Success); // 1 left -> last credit shop!

                Assert.AreEqual(1, d.Credits);
                List<string> eligible = d.GetEligiblePityTypes();
                if (eligible.Count > 0)
                {
                    bool anyMatch = eligible.Contains(d.Offers[0]) || eligible.Contains(d.Offers[1]) || eligible.Contains(d.Offers[2]);
                    Assert.IsTrue(anyMatch, "Last credit shop must contain a match for seed " + seed);
                    Assert.AreEqual(0, d.Drought);
                    testedLastCredit = true;
                }
            }
            Assert.IsTrue(testedLastCredit);
        }

        [Test]
        public void Determinism_1000Seeds_IdenticalAndSaveRestoreExact()
        {
            ContentCatalog catalog = TestContentHelper.LoadCatalog();
            NodeDef baseNode = catalog.GetNode("L009");
            List<string> unlocked = UnlockRules.GetUnlockedUnits(baseNode.Level);

            for (int seed = 1; seed <= 1000; seed++)
            {
                var node = new NodeDef(
                    baseNode.Id, baseNode.Level, baseNode.Chapter, baseNode.ChapterName, baseNode.Position,
                    baseNode.ReleaseBand, baseNode.Category, baseNode.Label, baseNode.Challenge,
                    seed, baseNode.Slots, baseNode.Budget, baseNode.Draft,
                    new List<string>(baseNode.Allowed), baseNode.PackLimit, baseNode.MaxTier,
                    new List<EnemySpawnDef>(baseNode.Enemies), baseNode.Fort, baseNode.FortGoal,
                    baseNode.RewardCoinFirstClear, baseNode.ThirdStar, baseNode.Prerequisite,
                    baseNode.PrereqStars, baseNode.FirstLevelSetup);

                var cat = new ContentCatalog(
                    catalog.ContentVersion,
                    new List<UnitDef>(catalog.Units),
                    new List<TierDef>(catalog.Tiers),
                    catalog.Affinity,
                    new List<FortDef>(catalog.Forts),
                    catalog.FortPhase2TickCap,
                    new List<NodeDef> { node },
                    catalog.Economy,
                    catalog.FixedOffers,
                    catalog.PlayerTierMaxAtLaunch,
                    new Dictionary<int, int>());

                var runA = new DraftSession(cat, node, new Faction[] { Faction.Ember }, unlocked);
                var runB = new DraftSession(cat, node, new Faction[] { Faction.Ember }, unlocked);
                var runC = new DraftSession(cat, node, new Faction[] { Faction.Ember }, unlocked);

                for (int step = 0; step < node.Budget; step++)
                {
                    int offerIdx = (seed + step) % 3;
                    Assert.AreEqual(runA.RngState, runB.RngState);
                    CollectionAssert.AreEqual(runA.Offers, runB.Offers);
                    CollectionAssert.AreEqual(runA.Offers, runC.Offers);

                    DraftResult rA = runA.Buy(offerIdx);
                    DraftResult rB = runB.Buy(offerIdx);
                    DraftResult rC = runC.Buy(offerIdx);

                    Assert.AreEqual(rA.Code, rB.Code);
                    Assert.AreEqual(rA.Code, rC.Code);
                    Assert.AreEqual(rA.AffectedSquadId, rB.AffectedSquadId);
                    Assert.AreEqual(rA.AffectedSquadId, rC.AffectedSquadId);

                    // Save/restore after EVERY action on runC.
                    DraftSnapshot snap = runC.Snapshot();
                    runC = DraftSession.Restore(cat, snap);

                    Assert.AreEqual(runA.Credits, runC.Credits);
                    Assert.AreEqual(runA.NextSquadId, runC.NextSquadId);
                    Assert.AreEqual(runA.RngState, runC.RngState);
                    Assert.AreEqual(runA.Drought, runC.Drought);
                    Assert.AreEqual(runA.ShopClosed, runC.ShopClosed);
                    CollectionAssert.AreEqual(runA.Offers, runC.Offers);
                }

                // Compare full battle event logs across A, B, and C.
                BattleResult resA = BattleRunner.RunFromDraft(cat, runA);
                BattleResult resB = BattleRunner.RunFromDraft(cat, runB);
                BattleResult resC = BattleRunner.RunFromDraft(cat, runC);

                Assert.AreEqual(resA.Percent, resB.Percent);
                Assert.AreEqual(resA.Stars, resB.Stars);
                Assert.AreEqual(resA.Percent, resC.Percent);
                Assert.AreEqual(resA.Stars, resC.Stars);
                Assert.AreEqual(resA.Events.Count, resB.Events.Count);
                Assert.AreEqual(resA.Events.Count, resC.Events.Count);

                for (int e = 0; e < resA.Events.Count; e++)
                {
                    BattleEvent evA = resA.Events[e];
                    BattleEvent evC = resC.Events[e];
                    Assert.AreEqual(evA.Type, evC.Type);
                    Assert.AreEqual(evA.Tick, evC.Tick);
                    Assert.AreEqual(evA.SourceId, evC.SourceId);
                    Assert.AreEqual(evA.TargetId, evC.TargetId);
                    Assert.AreEqual(evA.Amount, evC.Amount);
                    Assert.AreEqual(evA.HpAfter, evC.HpAfter);
                }
            }
        }

        private static int FindNonMatchingOffer(DraftSession d)
        {
            List<string> eligible = d.GetEligiblePityTypes();
            for (int i = 0; i < d.Offers.Count; i++)
            {
                if (!eligible.Contains(d.Offers[i]))
                {
                    return i;
                }
            }
            return -1;
        }
    }
}
