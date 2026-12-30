using System.Collections.Generic;
using IMS.App;
using IMS.Domain;
using IMS.View;
using NUnit.Framework;
using UnityEngine;

namespace IMS.Tests.PlayMode
{
    public sealed class BattleOrderTests
    {
        private GameObject _host;
        private BoardView3D _board;
        private BattlePlaybackController _playback;
        private GameSession _session;

        [TearDown]
        public void TearDown()
        {
            PaintedLook.Enabled = true;
            _board?.Dispose();
            Object.DestroyImmediate(_host);
        }

        private void Start(int level, Faction pack)
        {
            var progress = new ProgressState(0);
            for (int i = 1; i < level; i++)
            {
                progress.BestStars[$"L{i:D3}"] = 3;
                progress.BestPercent[$"L{i:D3}"] = 100;
            }
            _session = new GameSession(Boot.LoadCatalogFromResources(), new ManualClock(1700000000L), progress);
            string id = $"L{level:D3}";
            Assert.IsTrue(_session.OpenScout(id).Success);
            Assert.IsTrue(_session.SelectPacks(new[] { pack }).Success);
            Assert.IsTrue(_session.EnterDraft().Success);
            var book = new SolutionBook(Resources.Load<TextAsset>("Content/solutions").text);
            foreach (var move in book.Find(id, _session.SelectedPacks))
            {
                Assert.IsTrue(move.IsBuy ? _session.BuyOffer(move.OfferIndex).Success :
                    _session.MoveOrMerge(move.From, move.To).Success);
            }
            Assert.IsTrue(_session.StartBattle().Success);
            _host = new GameObject("BattleOrder", typeof(RectTransform));
            _board = new BoardView3D(_host.transform);
            _playback = new BattlePlaybackController(_board, new WorldLabelsOverlay(_host.transform), new TextService("en"));
            _playback.BeginFromSession(_session);
        }

        [TestCase(1, false)]
        [TestCase(2, false)]
        [TestCase(1, true)]
        [TestCase(2, true)]
        public void MarchCrossesBridgeBeforeSiege(int speed, bool painted)
        {
            PaintedLook.Enabled = painted;
            Start(30, Faction.Frost);
            _playback.SetSpeed(speed);
            _session.SetFieldTick(_playback.MaxTick);
            _playback.BeginFromSession(_session);
            var crossed = new HashSet<int>();
            int impacts = 0;
            bool arrived = false;
            _playback.ImpactPlayed += ev =>
            {
                if (ev.Phase != BattlePhase.Siege) return;
                Assert.IsTrue(arrived);
                impacts++;
            };
            const float dt = 0.01f;
            for (int i = 0; i < 100 && !_playback.Marching; i++)
                _playback.Tick(dt, _session, false, false, null, null);
            Assert.IsTrue(_playback.Marching);
            int frames = 0;
            for (; frames < 100 && _playback.Marching; frames++)
            {
                Assert.AreEqual(GameState.Field, _session.State);
                Assert.Zero(_playback.SealPunchCount);
                foreach (var unit in _playback.Units.Values)
                {
                    if (!unit.Alive || unit.Side != TeamSide.Player) continue;
                    Assert.IsTrue(_board.TryGetUnitVisual(unit.Id, out var visual));
                    var pos = visual.Root.transform.position;
                    if (Mathf.Abs(pos.z) > 0.6f) continue;
                    Assert.Less(Mathf.Abs(pos.x), 0.82f);
                    crossed.Add(unit.Id);
                }
                _playback.Tick(dt, _session, false, false, null, null);
                _board.TickAnimations(dt, false);
            }
            Assert.That(frames * dt * speed, Is.InRange(0.7f, 0.9f));
            Assert.AreEqual(GameState.Siege, _session.State);
            Assert.AreEqual(_session.LastBattleResult.LivingPlayers, crossed.Count);
            foreach (int id in crossed)
            {
                Assert.IsTrue(_board.TryGetUnitVisual(id, out var visual));
                // Past the wall: 1.0 in the 3D world, the painted wall line in the painted one.
                float wall = painted ? _board.PaintedField.GetMidDividerWorld(0.5f).z : 1f;
                Assert.Greater(visual.Root.transform.position.z, wall);
            }
            arrived = true;
            _playback.BeginFromSession(_session);
            for (int i = 0; i < 200 && impacts == 0; i++)
                _playback.Tick(dt, _session, false, false, null, null);
            Assert.Greater(impacts, 0);
        }

        [Test]
        public void ResumeRestoresDamageWithoutReplayingImpacts()
        {
            Start(30, Faction.Frost);
            Assert.IsTrue(_session.AdvanceFromField().Success);
            int beat = _session.LastBattleResult.SiegeBeats - 1;
            Assert.Greater(beat, 0);
            Assert.IsTrue(_session.SetSiegeBeat(beat).Success);
            _playback.BeginFromSession(_session);
            Assert.Zero(_playback.SealPunchCount);
            bool twin = _playback.RightGoal > 0;
            int left = twin ? _playback.LeftProgress : _playback.SiegeProgress;
            int right = twin ? _playback.RightProgress : left;
            Assert.Greater(left + right, 0);
            Assert.AreEqual(Mathf.Min(2, 3 * left / _playback.LeftGoal), _board.GateStage(0));
            Assert.AreEqual(Mathf.Min(2, 3 * right / (twin ? _playback.RightGoal : _playback.LeftGoal)), _board.GateStage(1));
        }

        [Test]
        public void DamageReversesAtBothThresholdsAndSplitsBySpire()
        {
            Start(1, Faction.Ember);
            _board.SetFort(FortRule.LIVING);
            for (int i = 0; i <= 12; i++)
            {
                int progress = 6 - Mathf.Abs(6 - i);
                _board.SetGateProgress(progress, 6);
                int expected = Mathf.Min(2, progress / 2);
                Assert.AreEqual(expected, _board.GateStage(0));
                Assert.AreEqual(expected, _board.GateStage(1));
            }
            _board.SetFort(FortRule.TWIN);
            _board.SetGateProgress(4, 6, 2, 7);
            Assert.AreEqual(2, _board.GateStage(0));
            Assert.Zero(_board.GateStage(1));
            _board.SetGateProgress(4, 6, 3, 7);
            Assert.AreEqual(2, _board.GateStage(0));
            Assert.AreEqual(1, _board.GateStage(1));
        }

        [TestCase(1, Faction.Ember)]
        [TestCase(10, Faction.Grove)]
        [TestCase(20, Faction.Ember)]
        [TestCase(30, Faction.Frost)]
        public void EachRoundMatchesRecordedHealthShieldsAndSeals(int level, Faction pack)
        {
            Start(level, pack);
            var hp = new Dictionary<int, int>();
            var shields = new Dictionary<int, int>();
            foreach (var unit in _playback.Units.Values)
            {
                hp[unit.Id] = unit.MaxHp;
                shields[unit.Id] = 0;
            }
            int seal = 0, left = 0, right = 0;
            var result = _session.LastBattleResult;
            int rounds = 0;
            for (int phase = 0; phase < 2; phase++)
            {
                if (phase == 1)
                {
                    Assert.AreEqual(GameState.Siege, _session.State);
                    _playback.BeginFromSession(_session);
                }
                int round = 0;
                // Progress is saved before the first blow of the next round.
                void CheckPrevious()
                {
                    foreach (var ev in result.Events)
                    {
                        if (ev.Phase != (BattlePhase)phase || ev.Tick != round) continue;
                        int id = ev.TargetId;
                        switch (ev.Type)
                        {
                            case BattleEventType.Shield:
                                if (ev.Detail != "GuardAura" && ev.Detail != "Armor") shields[id] += ev.Amount;
                                break;
                            case BattleEventType.Ward:
                                shields[id] += ev.Amount;
                                break;
                            case BattleEventType.Attack:
                            case BattleEventType.Splash:
                                shields[id] = Mathf.Max(0, shields[id] - ev.Amount);
                                hp[id] = ev.HpAfter;
                                break;
                            case BattleEventType.Heal:
                            case BattleEventType.Death:
                                hp[id] = ev.HpAfter;
                                break;
                            case BattleEventType.Synergy:
                                if (phase == 0) shields[id] += ev.Amount;
                                else { seal = ev.HpAfter; left += ev.Amount; }
                                break;
                            case BattleEventType.Contribution:
                                if (id == 0) left += ev.Amount;
                                else right += ev.Amount;
                                seal = ev.HpAfter;
                                break;
                            case BattleEventType.Regrowth:
                                seal = ev.HpAfter;
                                break;
                        }
                    }
                    foreach (var unit in _playback.Units.Values)
                    {
                        Assert.AreEqual(hp[unit.Id], unit.Hp, $"Round {round}, HP of {unit.Id}");
                        Assert.AreEqual(shields[unit.Id], unit.Shield, $"Round {round}, shield of {unit.Id}");
                    }
                    Assert.AreEqual(seal, _playback.SiegeProgress);
                    if (_playback.RightGoal > 0)
                    {
                        Assert.AreEqual(left, _playback.LeftProgress);
                        Assert.AreEqual(right, _playback.RightProgress);
                    }
                    if (round++ > 0) rounds++;
                }
                for (int frame = 0; frame < 10000 && _playback.IsActive; frame++)
                    _playback.Tick(0.02f, _session, false, false, CheckPrevious, null);
                Assert.IsFalse(_playback.IsActive);
            }
            Assert.AreEqual(result.FieldTicks + result.SiegeBeats, rounds);
        }

        [TestCase(1)]
        [TestCase(2)]
        public void ShotsChangeHpOnContact_NoEmptyStrikesOrEarlyDeaths(int speed)
        {
            Start(30, Faction.Frost);
            _playback.SetSpeed(speed);
            var airborne = new Dictionary<BattleEvent, int>();
            var previousHp = new Dictionary<int, int>();
            int frame = 0;
            var hit = new HashSet<int>();
            int contacts = 0, deaths = 0;
            _playback.StrikeStarted += ev =>
            {
                var source = _playback.Units[ev.SourceId];
                Assert.Greater(source.Hp, 0);
                if (source.Unit.Range > 1)
                {
                    airborne.Add(ev, frame);
                    previousHp[ev.TargetId] = _playback.Units[ev.TargetId].Hp;
                }
            };
            _playback.ImpactPlayed += ev =>
            {
                int id = ev.TargetId;
                hit.Add(id);
                if (!airborne.TryGetValue(ev, out int launch)) return;
                airborne.Remove(ev);
                Assert.AreEqual(Mathf.CeilToInt(0.273f / (0.01f * speed)), frame - launch);
                if (previousHp[id] > _playback.Units[id].Hp) contacts++;
            };
            for (; frame < 10000 && _playback.IsActive; frame++)
            {
                hit.Clear();
                _playback.Tick(0.01f, _session, false, false, null, null);
                _board.TickAnimations(0.01f, false);
                foreach (var unit in _playback.Units.Values)
                {
                    if (unit.Alive) continue;
                    Assert.Zero(_playback.PendingShotsAt(unit.Id));
                    if (hit.Contains(unit.Id)) deaths++;
                }
                foreach (var shot in airborne)
                {
                    int id = shot.Key.TargetId;
                    Assert.IsTrue(_playback.Units[id].Alive);
                    Assert.IsTrue(_board.TryGetUnitVisual(id, out UnitVisual visual));
                    Assert.IsFalse(visual.Dying);
                    Assert.Greater(_playback.PendingShotsAt(id), 0);
                    if (!hit.Contains(id)) Assert.AreEqual(previousHp[id], _playback.Units[id].Hp);
                    previousHp[id] = _playback.Units[id].Hp;
                }
            }
            Assert.IsFalse(_playback.IsActive);
            Assert.IsEmpty(airborne);
            Assert.Greater(contacts, 0);
            Assert.Greater(deaths, 0);
        }
    }
}
