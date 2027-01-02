using System.Collections.Generic;
using IMS.App;
using IMS.Domain;
using IMS.View;
using NUnit.Framework;
using UnityEngine;

namespace IMS.Tests.PlayMode
{
    /// <summary>
    /// The capped Winter Spirit Ward as the player sees it: playback shows only the accepted amount and breaks a
    /// shield only when it runs out. Real unit ids (for their models) with test stats and a test enemy line.
    /// </summary>
    public sealed class CappedWardPlaybackTests
    {
        private const string NodeId = "L015";
        private const int AllyId = 1;

        private GameObject _host;
        private BoardView3D _board;
        private BattlePlaybackController _playback;
        private GameSession _session;
        private readonly List<int> _gains = new List<int>();
        private int _breaks;

        [TearDown]
        public void TearDown()
        {
            _board?.Dispose();
            if (_host != null) Object.DestroyImmediate(_host);
        }

        // Synergy gives the Ice Knight 3 shield against a cap of 2. Two 1-damage hits leave 1; the tier 1
        // Spirit's third action adds exactly 1, and the shield breaks one round after it would have without it.
        [TestCase(1)]
        [TestCase(2)]
        public void PartialWard_ShowsPlusOne_AndBreaksOnlyWhenExhausted(int speed)
        {
            Start(15, speed, new SquadInitDto { Id = AllyId, UnitId = "F01", Tier = 1, Slot = 0 },
                new SquadInitDto { Id = 2, UnitId = "F04", Tier = 1, Slot = 7 });  // farther from the enemy

            PlayUntil(() => _breaks > 0);

            CollectionAssert.AreEqual(new[] { 3, 1 }, _gains);
            Assert.AreEqual(1, _breaks);
            Assert.AreEqual(4, _session.CurrentFieldTick);
            Assert.AreEqual(0, _playback.Units[AllyId].Shield);
        }

        // No synergy: the untouched Ice Knight holds 2, the cap, when the Spirit's third action comes.
        [TestCase(1)]
        [TestCase(2)]
        public void WardAtCap_ShowsNoGain(int speed)
        {
            Start(1, speed, new SquadInitDto { Id = AllyId, UnitId = "F01", Tier = 1, Slot = 7 },
                new SquadInitDto { Id = 2, UnitId = "F04", Tier = 1, Slot = 0 },
                new SquadInitDto { Id = 3, UnitId = "E02", Tier = 1, Slot = 1 });

            PlayUntil(() => _session.CurrentFieldTick >= 4);

            CollectionAssert.AreEqual(new[] { 2 }, _gains);
            Assert.AreEqual(0, _breaks);
            Assert.AreEqual(2, _playback.Units[AllyId].Shield);
        }

        private void Start(int level, int speed, params SquadInitDto[] squads)
        {
            ContentCatalog catalog = TestCatalog(level);
            var save = new SaveData
            {
                CombatRules = SaveData.QaV1CombatRules,
                ContentVersion = catalog.ContentVersion,
                State = GameState.Field,
                CurrentNodeId = NodeId,
                DeployedSquads = new List<SquadInitDto>(squads)
            };
            _session = GameSession.FromSaveData(catalog, new ManualClock(1700000000L), save);
            _host = new GameObject("CappedWard", typeof(RectTransform));
            _board = new BoardView3D(_host.transform);
            _playback = new BattlePlaybackController(_board, new WorldLabelsOverlay(_host.transform), new TextService("en"));
            _gains.Clear();
            _breaks = 0;
            _playback.ShieldGained += (id, amount) => { if (id == AllyId) _gains.Add(amount); };
            _playback.ShieldBroken += id => { if (id == AllyId) _breaks++; };
            _playback.SetSpeed(speed);
            _playback.BeginFromSession(_session);
        }

        private void PlayUntil(System.Func<bool> done)
        {
            for (int i = 0; i < 3000 && !done(); i++)
                _playback.Tick(0.02f, _session, false, false, null, null);
            Assert.IsTrue(done(), "playback did not reach the checkpoint");
        }

        private static ContentCatalog TestCatalog(int level)
        {
            ContentCatalog c = Boot.LoadCatalogFromResources();
            var units = new List<UnitDef>();
            foreach (UnitDef u in c.Units)
            {
                if (u.Id == "F01") units.Add(With(u, 6, 1));
                else if (u.Id == "F04" || u.Id == "E02" || u.Id == "G02") units.Add(With(u, 10000, 1));
                else units.Add(u);
            }

            var nodes = new List<NodeDef>();
            foreach (NodeDef n in c.Nodes)
            {
                if (n.Id != NodeId) { nodes.Add(n); continue; }
                nodes.Add(new NodeDef(n.Id, level, n.Chapter, n.ChapterName, n.Position, n.ReleaseBand, n.Category,
                    n.Label, n.Challenge, n.Seed, n.Slots, n.Budget, n.Draft, new List<string>(n.Allowed), n.PackLimit,
                    n.MaxTier, new List<EnemySpawnDef> { new EnemySpawnDef(1, "G02", 1) }, n.Fort, n.FortGoal,
                    n.RewardCoinFirstClear, n.ThirdStar, n.Prerequisite, n.PrereqStars, n.FirstLevelSetup));
            }

            return new ContentCatalog(c.ContentVersion, units, new List<TierDef>(c.Tiers), c.Affinity,
                new List<FortDef>(c.Forts), c.FortPhase2TickCap, nodes, c.Economy, c.FixedOffers,
                c.PlayerTierMaxAtLaunch, new Dictionary<int, int>());
        }

        // Range 9 so nobody spends rounds stepping: every action counts from the first round.
        private static UnitDef With(UnitDef u, int hp, int attack)
        {
            return new UnitDef(u.Id, u.Faction, u.Name, u.Role, hp, attack, 9, u.Ability, u.Silhouette);
        }
    }
}
