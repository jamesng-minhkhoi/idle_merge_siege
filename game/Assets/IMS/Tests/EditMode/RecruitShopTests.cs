using System.Collections.Generic;
using System.Linq;
using IMS.Domain;
using IMS.App;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace IMS.Tests.EditMode
{
    /// <summary>Shop variety (never three of one unit) and the one free reroll from level 9.</summary>
    [TestFixture]
    public sealed class RecruitShopTests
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

        private static string Json(DraftSession draft)
        {
            return JsonConvert.SerializeObject(draft.Snapshot());
        }

        private static DraftSession Seeded(int seed, params string[] units)
        {
            ContentCatalog catalog = TestContentHelper.LoadCatalog();
            var node = new NodeDef(
                "T_SHOP", 9, 1, "Test", 1, "PUBLIC", NodeCategory.NORMAL, "Shop", "",
                seed, 4, 6, DraftMode.Seeded, new List<string>(units),
                1, 2, new List<EnemySpawnDef> { new EnemySpawnDef(0, "E02", 1) },
                FortRule.GATE, 2, 25, "", null, 2, "");
            return new DraftSession(catalog, node, new[] { Faction.Ember }, units);
        }

        /// <summary>L9 Ember with a chosen shop, squads (board first, then reserve) and credits.</summary>
        private static DraftSession Arrange(int credits, string[] offers, uint rng, params (string unit, int tier)[] squads)
        {
            DraftSession start = StartDraft(9).CurrentDraft;
            var cells = start.OpenSlots.Select(CellRef.Board)
                .Concat(Enumerable.Range(0, BoardGeometry.ReserveSlotCount).Select(CellRef.Reserve)).ToList();
            DraftSnapshot s = start.Snapshot();
            s.Credits = credits;
            s.Offers = offers.ToList();
            s.RngState = rng;
            s.Drought = 0;
            s.PityShop = false;
            s.Squads = squads.Select((q, i) => new DraftSquadSnapshot
            {
                Id = i + 1, UnitId = q.unit, Tier = q.tier, Hp = 10,
                CellKind = cells[i].Kind, CellIndex = cells[i].Index
            }).ToList();
            s.NextSquadId = squads.Length + 1;
            return DraftSession.Restore(TestContentHelper.LoadCatalog(), s);
        }

        [TestCase(3)]
        [TestCase(4)]
        public void OneTypeLevels_ShowOneRealCard_AndKeepPurchaseCount(int level)
        {
            GameSession session = StartDraft(level);
            int budget = session.CurrentNode.Budget;
            int bought = 0;
            while (!session.CurrentDraft.ShopClosed)
            {
                CollectionAssert.AreEqual(new[] { "E02" }, session.CurrentDraft.Offers);
                Assert.AreEqual(RerollState.Hidden, session.CurrentDraft.RerollStatus);
                if (!session.BuyOffer(0).Success) break;
                bought++;
            }
            Assert.AreEqual(budget, bought);
        }

        [Test]
        public void OldSaveWithThreeCopies_RestoresAsOneCard()
        {
            DraftSnapshot s = StartDraft(3).CurrentDraft.Snapshot();
            s.Offers = new List<string> { "E02", "E02", "E02" };
            CollectionAssert.AreEqual(new[] { "E02" },
                DraftSession.Restore(TestContentHelper.LoadCatalog(), s).Offers);
        }

        [TestCase(9)]
        [TestCase(11)]
        public void RealSeededLevels_NeverShowThreeOfOneUnit(int level)
        {
            DraftSession draft = StartDraft(level).CurrentDraft;
            while (!draft.ShopClosed)
            {
                Assert.GreaterOrEqual(draft.Offers.Distinct().Count(), 2, string.Join(",", draft.Offers));
                if (!draft.Buy(0).Success) break;
            }
        }

        // Baseline drew three cards from the seed. A changes exactly one card of a triple.
        // First shop only: nothing is owned yet, so pity cannot apply.
        [TestCase("E01", "E02")]
        [TestCase("E01", "E02", "E03")]
        public void SeedSweep_BaselineVersusVariety(params string[] units)
        {
            int triples = 0, duplicates = 0;
            var replaced = new int[3];
            for (int seed = 1; seed <= 300; seed++)
            {
                DraftSession draft = Seeded(seed, units);
                var rng = new Xorshift32(draft.InitialSeed);
                var baseline = new string[3];
                for (int i = 0; i < 3; i++) baseline[i] = draft.Pool[rng.Next(draft.Pool.Count)];

                Assert.GreaterOrEqual(draft.Offers.Distinct().Count(), 2);
                if (draft.Offers.Distinct().Count() == 2) duplicates++;
                if (baseline.Distinct().Count() > 1)
                {
                    CollectionAssert.AreEqual(baseline, draft.Offers);
                    continue;
                }
                triples++;
                var changed = Enumerable.Range(0, 3).Where(i => draft.Offers[i] != baseline[i]).ToList();
                Assert.AreEqual(1, changed.Count);
                replaced[changed[0]]++;
            }
            CollectionAssert.DoesNotContain(replaced, 0, "Every position must be replaceable.");
            Assert.Greater(triples, 0, "The sweep must include former triples.");
            Assert.Greater(duplicates, 0, "Pairs stay allowed for merging.");
            TestContext.WriteLine("Baseline triples replaced: " + triples + "/300");
        }

        [Test]
        public void LegacySaveShowingATriple_GetsOneCardReplaced_AndNothingElseChanges()
        {
            DraftSnapshot old = Arrange(2, new[] { "E01", "E01", "E02" }, 7u, ("E01", 1)).Snapshot();
            old.Offers = new List<string> { "E01", "E01", "E01" };
            old.Drought = 1;
            JObject json = JObject.FromObject(old);
            Assert.IsTrue(json.Remove("RerollUsed"));
            Assert.IsTrue(json.Remove("PityShop"));
            DraftSnapshot legacy = json.ToObject<DraftSnapshot>();
            ContentCatalog catalog = TestContentHelper.LoadCatalog();

            DraftSession draft = DraftSession.Restore(catalog, legacy);
            Assert.AreEqual(3, draft.Offers.Count);
            Assert.AreEqual(2, draft.Offers.Count(o => o == "E01"), "The owed merge stays on sale.");
            Assert.AreEqual(2, draft.Offers.Distinct().Count());
            Assert.AreEqual(old.RngState, draft.RngState);
            Assert.AreEqual(old.Credits, draft.Credits);
            Assert.AreEqual(old.Drought, draft.Drought);
            Assert.AreEqual(1, draft.Squads.Count);
            Assert.IsFalse(draft.RerollUsed);
            Assert.IsTrue(draft.Snapshot().PityShop);
            Assert.AreEqual(Json(draft), Json(DraftSession.Restore(catalog, legacy)), "Same save, same shop.");
            Assert.AreEqual(Json(draft), Json(DraftSession.Restore(catalog, draft.Snapshot())), "Migrates once.");

            legacy.ShopClosed = true;
            CollectionAssert.AreEqual(old.Offers, DraftSession.Restore(catalog, legacy).Offers);
        }

        [Test]
        public void TwoTypePool_AlreadyShowsBoth_SoRerollIsKeptAndNothingChanges()
        {
            for (int seed = 1; seed <= 50; seed++)
            {
                DraftSession draft = Seeded(seed, "E01", "E02");
                Assert.AreEqual(RerollState.NoNewUnit, draft.RerollStatus);
                uint rng = draft.RngState;
                Assert.AreEqual(DraftResultCode.RerollUnavailable, draft.Reroll().Code);
                Assert.AreEqual(rng, draft.RngState);
                Assert.IsFalse(draft.RerollUsed);
            }
        }

        [Test]
        public void Reroll_BringsANewUnit_CostsNothing_AndWorksOnce()
        {
            DraftSession draft = Arrange(3, new[] { "E01", "E01", "E02" }, 7u, ("E01", 1));
            DraftSnapshot before = draft.Snapshot();
            Assert.AreEqual(RerollState.Ready, draft.RerollStatus);
            Assert.IsTrue(draft.Reroll().Success);

            CollectionAssert.Contains(draft.Offers, "E03");
            Assert.AreEqual(3, draft.Offers.Count);
            Assert.GreaterOrEqual(draft.Offers.Distinct().Count(), 2);
            Assert.AreEqual(before.Credits, draft.Credits);
            Assert.AreEqual(before.Drought, draft.Drought);
            Assert.AreEqual(before.ShopIndex, draft.ShopIndex);
            Assert.AreEqual(before.RefreshCount, draft.RefreshCount);
            Assert.AreEqual(before.Purchases.Count, draft.Purchases.Count);
            Assert.AreEqual(RerollState.Used, draft.RerollStatus);

            string after = Json(draft);
            Assert.IsFalse(draft.Reroll().Success);
            Assert.AreEqual(after, Json(draft));
        }

        [Test]
        public void FullBoard_OnlyMergeableUnitsCountAsNew()
        {
            DraftSession legal = Arrange(2, new[] { "E01", "E01", "E02" }, 7u,
                ("E01", 2), ("E01", 2), ("E02", 2), ("E02", 2), ("E02", 2), ("E03", 1));
            Assert.AreEqual(RerollState.Ready, legal.RerollStatus);
            Assert.IsTrue(legal.Reroll().Success);
            CollectionAssert.Contains(legal.Offers, "E03");

            DraftSession none = Arrange(2, new[] { "E01", "E01", "E02" }, 7u,
                ("E01", 2), ("E01", 2), ("E02", 2), ("E02", 2), ("E02", 2), ("E03", 2));
            string before = Json(none);
            Assert.AreEqual(RerollState.NoNewUnit, none.RerollStatus);
            Assert.IsFalse(none.Reroll().Success);
            Assert.AreEqual(before, Json(none));
        }

        [Test]
        public void OwedMerge_SurvivesRerollTogetherWithTheNewUnit()
        {
            for (uint rng = 1; rng <= 60; rng++)
            {
                DraftSession lastCredit = Arrange(1, new[] { "E01", "E02", "E02" }, rng, ("E01", 1));
                Assert.IsTrue(lastCredit.Reroll().Success);
                CollectionAssert.Contains(lastCredit.Offers, "E01");
                CollectionAssert.Contains(lastCredit.Offers, "E03");

                DraftSnapshot s = Arrange(3, new[] { "E01", "E02", "E02" }, rng, ("E01", 1)).Snapshot();
                s.PityShop = true;
                DraftSession pity = DraftSession.Restore(TestContentHelper.LoadCatalog(), s);
                Assert.IsTrue(pity.Reroll().Success);
                CollectionAssert.Contains(pity.Offers, "E01");
                CollectionAssert.Contains(pity.Offers, "E03");
            }
        }

        [Test]
        public void NoCredits_RefusesWithoutTouchingState()
        {
            DraftSession draft = Arrange(0, new[] { "E01", "E02", "E02" }, 7u, ("E01", 1));
            string before = Json(draft);
            Assert.AreEqual(RerollState.NoRecruits, draft.RerollStatus);
            Assert.AreEqual(DraftResultCode.ShopClosed, draft.Reroll().Code);
            Assert.AreEqual(before, Json(draft));
        }

        [Test]
        public void SpentReroll_SurvivesUndoAndSave_AndRestartRepeatsTheSameAttempt()
        {
            GameSession session = StartDraft(9);
            // Recruit until the shop leaves a unit out (at least once, so Undo is available).
            int buys = 0;
            do
            {
                Assert.IsTrue(session.BuyOffer(0).Success);
                buys++;
            }
            while (session.CurrentDraft.RerollStatus == RerollState.NoNewUnit && buys < 4);
            Assert.AreEqual(RerollState.Ready, session.CurrentDraft.RerollStatus);
            Assert.IsTrue(session.CanUndoRecruit);
            Assert.IsTrue(session.RerollShop().Success);
            Assert.IsFalse(session.CanUndoRecruit, "Undo must not bring the old shop back.");
            string rerolled = Json(session.CurrentDraft);

            Assert.IsTrue(session.BuyOffer(0).Success);
            if (session.CanUndoRecruit)
            {
                Assert.IsTrue(session.UndoRecruit());
                Assert.AreEqual(rerolled, Json(session.CurrentDraft));
                Assert.IsTrue(session.CurrentDraft.RerollUsed);
            }

            var reopened = GameSession.FromSaveData(session.Catalog, new ManualClock(1700000000L), session.ToSaveData());
            Assert.IsTrue(reopened.CurrentDraft.RerollUsed);
            Assert.IsFalse(reopened.RerollShop().Success);

            GameSession again = StartDraft(9);
            Assert.IsFalse(again.CurrentDraft.RerollUsed);
            for (int i = 0; i < buys; i++) Assert.IsTrue(again.BuyOffer(0).Success);
            Assert.IsTrue(again.RerollShop().Success);
            Assert.AreEqual(rerolled, Json(again.CurrentDraft));
        }
    }
}
