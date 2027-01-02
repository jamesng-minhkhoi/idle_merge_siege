using System.Collections.Generic;
using System.Linq;
using IMS.Domain;
using NUnit.Framework;

namespace IMS.Tests.EditMode
{
    public sealed class CounterAdviceTests
    {
        private static string Picks(CounterAdvice advice)
        {
            return string.Join(",", advice.Picks.Select(p => p.Faction + ":" + p.Score + "/" + p.Enemies).ToArray());
        }

        [TestCase("L005", "Ember:2/2", null)]
        [TestCase("L008", "Grove:2/2", null)]
        [TestCase("L011", "Ember:1/1,Grove:1/1", "Frost")]
        [TestCase("L021", "Grove:5/3,Ember:2/1", null)]
        public void CampaignForts(string id, string picks, string locked)
        {
            ContentCatalog catalog = TestContentHelper.LoadCatalog();
            CounterAdvice advice = CounterAdvice.For(catalog, catalog.GetNode(id));
            Assert.AreEqual(picks, Picks(advice));
            Assert.AreEqual(locked, advice.Locked == null ? null : advice.Locked.Faction.ToString());
        }

        private static NodeDef Fort(int level, int packLimit, params EnemySpawnDef[] enemies)
        {
            return new NodeDef(
                "T_COUNTER", level, 1, "Test", 1, "PUBLIC", NodeCategory.NORMAL, "Counter", "",
                1, 4, 6, DraftMode.Seeded, new List<string> { "ALL_EMBER", "ALL_GROVE", "ALL_FROST" },
                packLimit, 3, new List<EnemySpawnDef>(enemies), FortRule.GATE, 2, 25, "", null, 2, "");
        }

        private static CounterAdvice For(NodeDef node)
        {
            return CounterAdvice.For(TestContentHelper.LoadCatalog(), node);
        }

        [Test]
        public void TiersRankFirst_ThenSquadCount_ThenFactionOrder()
        {
            Assert.AreEqual("Ember:3/1", Picks(For(Fort(21, 1,
                new EnemySpawnDef(0, "G02", 3), new EnemySpawnDef(1, "F01", 1), new EnemySpawnDef(2, "F03", 1)))));
            Assert.AreEqual("Grove:2/2", Picks(For(Fort(21, 1,
                new EnemySpawnDef(0, "G02", 2), new EnemySpawnDef(1, "F01", 1), new EnemySpawnDef(2, "F03", 1)))));
            Assert.AreEqual("Ember:1/1", Picks(For(Fort(21, 1,
                new EnemySpawnDef(0, "G04", 1), new EnemySpawnDef(1, "F01", 1)))));
        }

        [Test]
        public void ThreeCountersStopAtThePackLimit()
        {
            var enemies = new[]
            {
                new EnemySpawnDef(0, "E01", 3), new EnemySpawnDef(1, "G04", 2), new EnemySpawnDef(2, "F01", 1)
            };
            Assert.AreEqual("Frost:3/1", Picks(For(Fort(21, 1, enemies))));
            Assert.AreEqual("Frost:3/1,Ember:2/1", Picks(For(Fort(21, 2, enemies))));
        }

        [Test]
        public void LockedFactionIsNamedOnlyWhenItWouldMatter()
        {
            // Frost would be the better counter: named, never picked.
            CounterAdvice better = For(Fort(11, 1, new EnemySpawnDef(0, "E01", 2), new EnemySpawnDef(1, "G04", 1)));
            Assert.AreEqual("Ember:1/1", Picks(better));
            Assert.AreEqual(Faction.Frost, better.Locked.Faction);

            // Frost would be the weaker one and every place is taken.
            CounterAdvice weaker = For(Fort(11, 1, new EnemySpawnDef(0, "E01", 1), new EnemySpawnDef(1, "G04", 2)));
            Assert.IsNull(weaker.Locked);
        }

        [Test]
        public void NoOpenCounter_SuggestsNothing()
        {
            CounterAdvice advice = For(Fort(11, 2, new EnemySpawnDef(0, "E01", 1)));
            Assert.AreEqual(0, advice.Picks.Count);
            Assert.AreEqual(Faction.Frost, advice.Locked.Faction);
        }
    }
}
