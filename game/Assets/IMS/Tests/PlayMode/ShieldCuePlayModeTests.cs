using IMS.App;
using IMS.Domain;
using IMS.View;
using NUnit.Framework;
using UnityEngine;

namespace IMS.Tests.PlayMode
{
    public sealed class ShieldCuePlayModeTests
    {
        private GameObject _host;
        private BoardView3D _board;
        private BattlePlaybackController _playback;
        private GameSession _session;
        private int _gains;

        [TearDown]
        public void TearDown()
        {
            _board?.Dispose();
            Object.DestroyImmediate(_host);
        }

        // Level 30 with Frost: the solution fields shielded squads.
        private void Start()
        {
            var progress = new ProgressState(0);
            for (int i = 1; i < 30; i++)
            {
                progress.BestStars[$"L{i:D3}"] = 3;
                progress.BestPercent[$"L{i:D3}"] = 100;
            }
            _session = new GameSession(Boot.LoadCatalogFromResources(), new ManualClock(1700000000L), progress);
            Assert.IsTrue(_session.OpenScout("L030").Success);
            Assert.IsTrue(_session.SelectPacks(new[] { Faction.Frost }).Success);
            Assert.IsTrue(_session.EnterDraft().Success);
            var book = new SolutionBook(Resources.Load<TextAsset>("Content/solutions").text);
            foreach (var move in book.Find("L030", _session.SelectedPacks))
            {
                Assert.IsTrue(move.IsBuy ? _session.BuyOffer(move.OfferIndex).Success :
                    _session.MoveOrMerge(move.From, move.To).Success);
            }
            Assert.IsTrue(_session.StartBattle().Success);
            _host = new GameObject("ShieldCue", typeof(RectTransform));
            _board = new BoardView3D(_host.transform);
            _playback = new BattlePlaybackController(_board, new WorldLabelsOverlay(_host.transform), new TextService("en"));
            _playback.ShieldGained += (id, amount) => { Assert.Greater(amount, 0); _gains++; };
        }

        [Test]
        public void FreshBattleAnnouncesEachShieldOnce_ResumeDoesNot()
        {
            Start();
            _playback.BeginFromSession(_session);
            int shielded = 0;
            foreach (var unit in _playback.Units.Values)
                if (unit.Shield > 0) shielded++;
            Assert.Greater(shielded, 0);
            Assert.AreEqual(shielded, _gains);

            _gains = 0;
            _session.SetFieldTick(1);
            _playback.BeginFromSession(_session);
            Assert.Zero(_gains);
        }
    }
}
