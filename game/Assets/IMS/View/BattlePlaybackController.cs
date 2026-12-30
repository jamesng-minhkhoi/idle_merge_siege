using System;
using System.Collections.Generic;
using IMS.App;
using IMS.Domain;
using UnityEngine;

namespace IMS.View
{
    public sealed class VisualCombatantState
    {
        public int Id;
        public TeamSide Side;
        public UnitDef Unit;
        public int Tier;
        public int Slot;
        public int MaxHp;
        public int Hp;
        public int Shield;
        public bool Alive;
    }

    public sealed class BattlePlaybackController
    {
        // Blows of one round play one after another so the eye can follow them; crowded rounds go quicker.
        public const float PhaseIntroSeconds = 0.75f;
        public const float BlowSeconds = 0.26f;
        public const float SealBlowSeconds = 0.32f;
        public const float LongestRoundSeconds = 1.30f;
        public const float RoundPauseSeconds = 0.35f;
        public const float VictorySeconds = 1.5f;
        public const float LossSeconds = 0.6f;
        private const float EffectSeconds = 0.42f;

        private struct PendingImpact
        {
            public float Delay;
            public bool IsSiege;
            public int TargetId;
            public int SealIndex;
            public Vector3 SourcePos;
            public Vector3 TargetPos;
            public int Amount;
            public TeamSide TargetSide;
            public Faction AttackerFaction;
            public float FloaterDuration;
        }

        private readonly List<List<BattleEvent>> _blows = new List<List<BattleEvent>>();
        private readonly List<PendingImpact> _pendingImpacts = new List<PendingImpact>(16);
        private int _nextBlow;
        private float _blowGap;
        private float _wait;
        private bool _victoryAfterBlows;
        private bool _lossAfterBlows;
        private bool _victoryPlaying;
        private bool _lossPlaying;
        private int _sealPunchCount;
        private int _lastSealIndex;

        private readonly BoardView3D _board;
        private readonly WorldLabelsOverlay _labels;
        private readonly TextService _text;
        private readonly Dictionary<int, VisualCombatantState> _units = new Dictionary<int, VisualCombatantState>();
        private readonly List<int> _unitOrder = new List<int>();
        private readonly List<int> _survivorOrder = new List<int>();

        private BattlePhase _phase;
        private int _currentTick;
        private int _maxTick;
        private int _currentBeat;
        private int _maxBeat;
        private int _siegeProgress;
        private int _siegeGoal;
        private int _leftProgress;
        private int _leftGoal;
        private int _rightProgress;
        private int _rightGoal;
        private float _timer;
        private int _speed = 1;
        private bool _active;
        private bool _waitingForPhaseEnd;
        private bool _victoryTriggered;

        public BattlePhase Phase { get { return _phase; } }
        public int CurrentTick { get { return _currentTick; } }
        public int MaxTick { get { return _maxTick; } }
        public int CurrentBeat { get { return _currentBeat; } }
        public int MaxBeat { get { return _maxBeat; } }
        public int SiegeProgress { get { return _siegeProgress; } }
        public int SiegeGoal { get { return _siegeGoal; } }
        public int LeftProgress { get { return _leftProgress; } }
        public int LeftGoal { get { return _leftGoal; } }
        public int RightProgress { get { return _rightProgress; } }
        public int RightGoal { get { return _rightGoal; } }
        public int Speed { get { return _speed; } }
        public bool IsActive { get { return _active; } }
        public bool IsVictoryPlaying { get { return _victoryPlaying; } }
        public int SealPunchCount { get { return _sealPunchCount; } }
        public int LastSealIndex { get { return _lastSealIndex; } }
        public IReadOnlyDictionary<int, VisualCombatantState> Units { get { return _units; } }

        public BattlePlaybackController(BoardView3D board, WorldLabelsOverlay labels, TextService text)
        {
            _board = board;
            _labels = labels;
            _text = text;
        }

        public void ToggleSpeed()
        {
            _speed = _speed == 1 ? 2 : 1;
        }

        public void SetSpeed(int speed)
        {
            _speed = speed >= 2 ? 2 : 1;
        }

        public void Stop()
        {
            _active = false;
            _waitingForPhaseEnd = false;
            _victoryPlaying = false;
            _lossPlaying = false;
            _timer = 0f;
            ClearBlows();
            _pendingImpacts.Clear();
            _board.ClearLines();
            _labels.ClearFloaters();
        }

        public void BeginFromSession(GameSession session)
        {
            _board.ClearLines();
            _labels.ClearFloaters();
            _units.Clear();
            _unitOrder.Clear();

            if (session == null || session.CurrentNode == null || session.LastBattleResult == null)
            {
                _active = false;
                return;
            }

            NodeDef node = session.CurrentNode;
            BattleResult result = session.LastBattleResult;
            PopulateCombatants(session);

            _siegeGoal = node.FortGoal;
            _leftGoal = node.Fort == FortRule.TWIN ? (node.FortGoal / 2) : node.FortGoal;
            _rightGoal = node.Fort == FortRule.TWIN ? (node.FortGoal - _leftGoal) : 0;
            _siegeProgress = 0;
            _leftProgress = 0;
            _rightProgress = 0;

            _maxTick = result.FieldTicks;
            _maxBeat = result.SiegeBeats;
            _waitingForPhaseEnd = false;
            _victoryTriggered = false;
            _victoryPlaying = false;
            _lossPlaying = false;
            _timer = 0f;
            _wait = PhaseIntroSeconds;
            ClearBlows();
            _pendingImpacts.Clear();

            _board.SetFort(node.Fort, node.Level);
            _board.ResetPlayerHighlightsForBattle();

            if (session.State == GameState.Field)
            {
                _phase = BattlePhase.Field;
                _currentTick = FixedMath.Clamp(session.CurrentFieldTick, 0, _maxTick);
                _currentBeat = 0;
                ApplyEventsSilently(result.Events, BattlePhase.Field, _currentTick);
                _board.SetFortPreferredFaction(GetCurrentPreferredFaction(node));
                SyncBoardVisuals(instant: true);
                _active = true;
                if (_currentTick >= _maxTick)
                {
                    _waitingForPhaseEnd = true;
                }
            }
            else if (session.State == GameState.Siege)
            {
                _phase = BattlePhase.Siege;
                _currentTick = _maxTick;
                _currentBeat = FixedMath.Clamp(session.CurrentSiegeBeat, 0, _maxBeat);
                ApplyEventsSilently(result.Events, BattlePhase.Field, int.MaxValue);
                ApplyEventsSilently(result.Events, BattlePhase.Siege, _currentBeat);
                _board.SetFortPreferredFaction(GetCurrentPreferredFaction(node));
                SyncBoardVisuals(instant: true);
                MarchSurvivorsToGate(instant: _currentBeat > 0);
                _active = true;
                if (_currentBeat >= _maxBeat)
                {
                    _waitingForPhaseEnd = true;
                    if (result.SiegeWon && !_victoryTriggered)
                    {
                        _victoryTriggered = true;
                        _board.TriggerSiegeVictory(false);
                    }
                }
            }
            else
            {
                _active = false;
            }
        }

        public void Tick(float dt, GameSession session, bool paused, bool reducedMotion, Action onProgressSaved, Action onPhaseChanged)
        {
            if (!_active || paused || session == null || session.LastBattleResult == null)
            {
                return;
            }

            // Projectile impacts (and floaters) fire when the shot arrives, matching BoardView3D projectile dt.
            TickPendingImpacts(dt, reducedMotion);

            _timer += dt * _speed;
            if (_timer < _wait)
            {
                return;
            }
            _timer -= _wait;

            if (_victoryPlaying || _lossPlaying)
            {
                _victoryPlaying = false;
                _lossPlaying = false;
                Step(session, reducedMotion, onProgressSaved, onPhaseChanged, spread: true);
                return;
            }

            if (_nextBlow >= _blows.Count)
            {
                if (_pendingImpacts.Count > 0)
                {
                    _wait = 0.04f;
                    _timer = 0f;
                    return;
                }
                if (_victoryAfterBlows)
                {
                    StartVictoryMoment(reducedMotion);
                    return;
                }
                if (_lossAfterBlows)
                {
                    StartLossMoment(reducedMotion);
                    return;
                }
                Step(session, reducedMotion, onProgressSaved, onPhaseChanged, spread: true);
                if (!_active)
                {
                    return;
                }
                _blowGap = Mathf.Min(_phase == BattlePhase.Field ? BlowSeconds : SealBlowSeconds, LongestRoundSeconds / Mathf.Max(1, _blows.Count));
            }
            PlayNextBlow(session, reducedMotion, immediate: false);
            if (_victoryPlaying || _lossPlaying)
            {
                return;
            }
            _wait = _nextBlow < _blows.Count ? _blowGap : _blowGap + RoundPauseSeconds;
        }

        private void ClearBlows()
        {
            _blows.Clear();
            _nextBlow = 0;
            _victoryAfterBlows = false;
            _lossAfterBlows = false;
        }

        private void StartVictoryMoment(bool reducedMotion)
        {
            _victoryAfterBlows = false;
            _victoryPlaying = true;
            _timer = 0f;
            _wait = VictorySeconds;
            _board.TriggerSiegeVictory(reducedMotion);
            AudioService.Instance?.PlaySfx(SfxCue.S06_SealOpen);
        }

        private void StartLossMoment(bool reducedMotion)
        {
            _lossAfterBlows = false;
            _lossPlaying = true;
            _timer = 0f;
            _wait = LossSeconds;
            _board.TriggerLossDrift(reducedMotion);
        }

        private void PlayNextBlow(GameSession session, bool reducedMotion, bool immediate)
        {
            if (_nextBlow < _blows.Count)
            {
                List<BattleEvent> blow = _blows[_nextBlow++];
                for (int i = 0; i < blow.Count; i++)
                {
                    ApplyEventState(blow[i]);
                    SpawnEventEffect(blow[i], session.CurrentNode, EffectSeconds / _speed, reducedMotion, immediate);
                }
            }
            if (_nextBlow >= _blows.Count && _pendingImpacts.Count == 0)
            {
                if (_victoryAfterBlows)
                {
                    if (immediate)
                    {
                        _victoryAfterBlows = false;
                        _board.TriggerSiegeVictory(reducedMotion);
                        AudioService.Instance?.PlaySfx(SfxCue.S06_SealOpen);
                    }
                    else
                    {
                        StartVictoryMoment(reducedMotion);
                    }
                }
                else if (_lossAfterBlows)
                {
                    if (immediate)
                    {
                        _lossAfterBlows = false;
                    }
                    else
                    {
                        StartLossMoment(reducedMotion);
                    }
                }
            }
        }

        /// <summary>Plays one whole round at once (skipping, tests). Tick spreads the same round over time.</summary>
        public void StepOne(GameSession session, bool reducedMotion, Action onProgressSaved, Action onPhaseChanged)
        {
            _victoryPlaying = false;
            _lossPlaying = false;
            FlushPendingImpacts(reducedMotion);
            while (_active && session != null && session.CurrentNode != null && (_nextBlow < _blows.Count || _victoryAfterBlows || _lossAfterBlows))
            {
                PlayNextBlow(session, reducedMotion, immediate: true);
                FlushPendingImpacts(reducedMotion);
            }
            Step(session, reducedMotion, onProgressSaved, onPhaseChanged, spread: false);
        }

        private void Step(GameSession session, bool reducedMotion, Action onProgressSaved, Action onPhaseChanged, bool spread)
        {
            if (!_active || session == null || session.LastBattleResult == null)
            {
                return;
            }

            BattleResult result = session.LastBattleResult;
            NodeDef node = session.CurrentNode;

            if (_phase == BattlePhase.Field)
            {
                if (_waitingForPhaseEnd || _currentTick >= _maxTick)
                {
                    _active = false;
                    session.AdvanceFromField();
                    onProgressSaved?.Invoke();
                    onPhaseChanged?.Invoke();
                    return;
                }

                _currentTick++;
                ApplyTickWithEffects(result.Events, BattlePhase.Field, _currentTick, node, reducedMotion, spread);
                session.SetFieldTick(_currentTick);
                onProgressSaved?.Invoke();
                if (_currentTick >= _maxTick)
                {
                    _waitingForPhaseEnd = true;
                    if (spread && !HasAnyLivingPlayer())
                    {
                        _lossAfterBlows = true;
                    }
                }
            }
            else
            {
                if (_waitingForPhaseEnd || _currentBeat >= _maxBeat)
                {
                    _active = false;
                    session.AdvanceFromSiege();
                    onProgressSaved?.Invoke();
                    onPhaseChanged?.Invoke();
                    return;
                }

                _currentBeat++;
                _board.SetFortPreferredFaction(GetCurrentPreferredFaction(node));
                ApplyTickWithEffects(result.Events, BattlePhase.Siege, _currentBeat, node, reducedMotion, spread);
                session.SetSiegeBeat(_currentBeat);
                onProgressSaved?.Invoke();
                if (_currentBeat >= _maxBeat)
                {
                    _waitingForPhaseEnd = true;
                    if (result.SiegeWon && !_victoryTriggered)
                    {
                        _victoryTriggered = true;
                        _victoryAfterBlows = true;
                        if (!spread)
                        {
                            PlayNextBlow(session, reducedMotion, immediate: true);
                        }
                    }
                    else if (!result.SiegeWon && spread)
                    {
                        _lossAfterBlows = true;
                    }
                }
            }
        }

        public Faction? GetCurrentPreferredFaction(NodeDef node)
        {
            if (node == null)
            {
                return null;
            }
            if (node.Fort == FortRule.RUNE)
            {
                return SeedDeriver.GetRunePreferredFaction(node.Seed);
            }
            if (node.Fort == FortRule.CRYSTAL)
            {
                int beat = Mathf.Max(1, _currentBeat);
                return SeedDeriver.GetCrystalPreferredFaction(node.Seed, beat);
            }
            return null;
        }

        public void ShowResultScene(GameSession session)
        {
            _active = false;
            _waitingForPhaseEnd = false;
            _victoryPlaying = false;
            _lossPlaying = false;
            _timer = 0f;
            ClearBlows();
            _pendingImpacts.Clear();
            _board.ClearLines();
            _labels.ClearFloaters();
            _board.ClearUnits();
            _units.Clear();
            _unitOrder.Clear();

            if (session == null || session.CurrentNode == null || session.LastBattleResult == null)
            {
                _board.HideFort();
                return;
            }

            NodeDef node = session.CurrentNode;
            BattleResult result = session.LastBattleResult;
            PopulateCombatants(session);

            _siegeGoal = node.FortGoal;
            _leftGoal = node.Fort == FortRule.TWIN ? (node.FortGoal / 2) : node.FortGoal;
            _rightGoal = node.Fort == FortRule.TWIN ? (node.FortGoal - _leftGoal) : 0;
            _siegeProgress = 0;
            _leftProgress = 0;
            _rightProgress = 0;
            _maxTick = result.FieldTicks;
            _maxBeat = result.SiegeBeats;

            ApplyEventsSilently(result.Events, BattlePhase.Field, int.MaxValue);
            bool won = result.Stars >= 2;
            if (won)
            {
                ApplyEventsSilently(result.Events, BattlePhase.Siege, int.MaxValue);
            }

            _board.SetFort(node.Fort, node.Level);
            _board.ResetPlayerHighlightsForBattle();
            _board.SetFortPreferredFaction(GetCurrentPreferredFaction(node));

            if (won)
            {
                // Win: doors open, our banner on the fort, no enemies, surviving players on the path in front of the gate.
                _board.TriggerSiegeVictory(reducedMotion: true);
                _survivorOrder.Clear();
                for (int i = 0; i < _unitOrder.Count; i++)
                {
                    VisualCombatantState u = _units[_unitOrder[i]];
                    if (u.Side == TeamSide.Player && u.Alive)
                    {
                        _survivorOrder.Add(u.Id);
                    }
                }
                for (int i = 0; i < _survivorOrder.Count; i++)
                {
                    VisualCombatantState u = _units[_survivorOrder[i]];
                    Vector3 pos = _board.GetSiegeStandPosition(i, _survivorOrder.Count);
                    _board.ShowUnit(u.Id, u.Unit, u.Tier, TeamSide.Player, pos, dead: false);
                }
            }
            else
            {
                // Loss: gate closed, remaining enemies standing, no player troops lying or standing there.
                _board.SetFortClosedForLoss();
                for (int i = 0; i < _unitOrder.Count; i++)
                {
                    VisualCombatantState u = _units[_unitOrder[i]];
                    if (u.Side == TeamSide.Enemy && u.Alive)
                    {
                        Vector3 pos = _board.GetEnemySlotPosition(u.Slot);
                        _board.ShowUnit(u.Id, u.Unit, u.Tier, TeamSide.Enemy, pos, dead: false);
                    }
                }
            }
        }

        private void PopulateCombatants(GameSession session)
        {
            NodeDef node = session.CurrentNode;
            ContentCatalog catalog = session.Catalog;

            for (int i = 0; i < session.DeployedSquads.Count; i++)
            {
                SquadInit s = session.DeployedSquads[i];
                UnitDef unit = catalog.GetUnit(s.UnitId);
                TierDef tier = catalog.GetTier(s.Tier);
                int maxHp = (unit != null && tier != null) ? FixedMath.SquadHp(unit, tier) : 1;
                AddUnit(s.Id, TeamSide.Player, unit, s.Tier, s.Slot, maxHp);
            }

            for (int i = 0; i < node.Enemies.Count; i++)
            {
                EnemySpawnDef e = node.Enemies[i];
                UnitDef unit = catalog.GetUnit(e.UnitId);
                TierDef tier = catalog.GetTier(e.Tier);
                int maxHp = (unit != null && tier != null) ? FixedMath.SquadHp(unit, tier) : 1;
                AddUnit(FieldSim.EnemyIdStart + i, TeamSide.Enemy, unit, e.Tier, e.Slot, maxHp);
            }

            _unitOrder.Sort();
        }

        public void SyncBoardVisuals(bool instant)
        {
            _board.ClearUnits();
            for (int i = 0; i < _unitOrder.Count; i++)
            {
                VisualCombatantState u = _units[_unitOrder[i]];
                Vector3 pos = GetSlotPosition(u.Side, u.Slot);
                _board.ShowUnit(u.Id, u.Unit, u.Tier, u.Side, pos, !u.Alive);
            }
        }

        private void AddUnit(int id, TeamSide side, UnitDef unit, int tier, int slot, int maxHp)
        {
            _units[id] = new VisualCombatantState
            {
                Id = id,
                Side = side,
                Unit = unit,
                Tier = tier,
                Slot = slot,
                MaxHp = maxHp,
                Hp = maxHp,
                Shield = 0,
                Alive = true
            };
            _unitOrder.Add(id);
        }

        private Vector3 GetSlotPosition(TeamSide side, int slot)
        {
            return side == TeamSide.Enemy
                ? _board.GetEnemySlotPosition(slot)
                : _board.GetPlayerCellPosition(CellRef.Board(slot));
        }

        private void ApplyEventsSilently(IReadOnlyList<BattleEvent> events, BattlePhase phase, int maxTickInclusive)
        {
            for (int i = 0; i < events.Count; i++)
            {
                BattleEvent ev = events[i];
                if (ev.Phase != phase || ev.Tick > maxTickInclusive)
                {
                    continue;
                }
                ApplyEventState(ev);
            }
        }

        private void ApplyTickWithEffects(IReadOnlyList<BattleEvent> events, BattlePhase phase, int tick, NodeDef node, bool reducedMotion, bool spread)
        {
            bool victory = _victoryAfterBlows;
            bool loss = _lossAfterBlows;
            ClearBlows();
            _victoryAfterBlows = victory;
            _lossAfterBlows = loss;
            var falls = new List<BattleEvent>();
            List<BattleEvent> blow = null;
            for (int i = 0; i < events.Count; i++)
            {
                BattleEvent ev = events[i];
                if (ev.Phase != phase || ev.Tick != tick)
                {
                    continue;
                }
                if (!spread)
                {
                    ApplyEventState(ev);
                    SpawnEventEffect(ev, node, EffectSeconds, reducedMotion, immediate: true);
                    continue;
                }
                // Everyone in a round strikes, also those who fall in it: the fallen drop after the last blow.
                if (ev.Type == BattleEventType.Death)
                {
                    falls.Add(ev);
                    continue;
                }
                if (blow == null || StartsNewBlow(blow[blow.Count - 1], ev))
                {
                    blow = new List<BattleEvent>();
                    _blows.Add(blow);
                }
                blow.Add(ev);
            }
            if (falls.Count > 0)
            {
                _blows.Add(falls);
            }
        }

        private static bool StartsNewBlow(BattleEvent last, BattleEvent next)
        {
            if (!HasOwnShow(last.Type))
            {
                return false;
            }
            if (last.Type == BattleEventType.Step && next.Type == BattleEventType.Step)
            {
                return false;
            }
            return last.SourceId != next.SourceId || last.Type == BattleEventType.Step || last.Type != next.Type && next.Type != BattleEventType.Splash;
        }

        /// <summary>Armour, chill and round marks belong to the blow beside them.</summary>
        private static bool HasOwnShow(BattleEventType type)
        {
            switch (type)
            {
                case BattleEventType.PhaseStart:
                case BattleEventType.Shield:
                case BattleEventType.Beat:
                case BattleEventType.End:
                    return false;
                default:
                    return true;
            }
        }

        private void ApplyEventState(BattleEvent ev)
        {
            VisualCombatantState target;
            VisualCombatantState source;

            switch (ev.Type)
            {
                case BattleEventType.Shield:
                    // Armor and GuardAura are one-hit reductions logged immediately before Attack, not persistent shield.
                    if (ev.Detail != "Armor" && ev.Detail != "GuardAura")
                    {
                        if (_units.TryGetValue(ev.TargetId, out target))
                        {
                            target.Shield += ev.Amount;
                        }
                    }
                    break;

                case BattleEventType.Synergy:
                    if (ev.Phase == BattlePhase.Field)
                    {
                        if (_units.TryGetValue(ev.TargetId, out target))
                        {
                            target.Shield += ev.Amount;
                        }
                    }
                    else
                    {
                        if (_rightGoal > 0)
                        {
                            if (_leftProgress < _leftGoal)
                            {
                                _leftProgress += ev.Amount;
                            }
                            else
                            {
                                _rightProgress += ev.Amount;
                            }
                        }
                        _siegeProgress = ev.HpAfter;
                    }
                    break;

                case BattleEventType.Step:
                    if (_units.TryGetValue(ev.SourceId, out source))
                    {
                        source.Slot = ev.Amount;
                    }
                    break;

                case BattleEventType.Attack:
                case BattleEventType.Splash:
                    if (_units.TryGetValue(ev.TargetId, out target))
                    {
                        int hpLost = Mathf.Max(0, target.Hp - ev.HpAfter);
                        int shieldUsed = Mathf.Max(0, ev.Amount - hpLost);
                        target.Shield = Mathf.Max(0, target.Shield - shieldUsed);
                        target.Hp = ev.HpAfter;
                    }
                    break;

                case BattleEventType.Heal:
                    if (_units.TryGetValue(ev.TargetId, out target))
                    {
                        target.Hp = ev.HpAfter;
                    }
                    break;

                case BattleEventType.Ward:
                    if (_units.TryGetValue(ev.TargetId, out target))
                    {
                        target.Shield += ev.Amount;
                    }
                    break;

                case BattleEventType.Death:
                    if (_units.TryGetValue(ev.TargetId, out target))
                    {
                        target.Alive = false;
                        target.Hp = 0;
                    }
                    break;

                case BattleEventType.Contribution:
                    if (_rightGoal > 0)
                    {
                        if (ev.TargetId == 0)
                        {
                            _leftProgress = Mathf.Min(_leftGoal, _leftProgress + ev.Amount);
                        }
                        else
                        {
                            _rightProgress = Mathf.Min(_rightGoal, _rightProgress + ev.Amount);
                        }
                    }
                    _siegeProgress = ev.HpAfter;
                    break;

                case BattleEventType.Regrowth:
                    _siegeProgress = ev.HpAfter;
                    break;
            }
        }

        private void MarchSurvivorsToGate(bool instant)
        {
            _survivorOrder.Clear();
            for (int i = 0; i < _unitOrder.Count; i++)
            {
                VisualCombatantState u = _units[_unitOrder[i]];
                if (u.Side == TeamSide.Player && u.Alive)
                {
                    _survivorOrder.Add(u.Id);
                }
            }
            for (int i = 0; i < _survivorOrder.Count; i++)
            {
                Vector3 pos = _board.GetSiegeStandPosition(i, _survivorOrder.Count);
                _board.SetUnitTargetPosition(_survivorOrder[i], pos, instant);
            }
        }

        private Vector3 GetCombatantCurrentWorldPos(VisualCombatantState u)
        {
            UnitVisual v;
            if (_board.TryGetUnitVisual(u.Id, out v))
            {
                return v.Root.transform.position;
            }
            return GetSlotPosition(u.Side, u.Slot);
        }

        private static ProjectileKind GetProjectileKindForUnit(UnitDef unit)
        {
            if (unit == null) return ProjectileKind.OrbEmber;
            if (string.Equals(unit.Id, "G02", StringComparison.Ordinal)) return ProjectileKind.Arrow;
            if (unit.Faction == Faction.Frost) return ProjectileKind.OrbFrost;
            if (string.Equals(unit.Id, "E04", StringComparison.Ordinal)) return ProjectileKind.OrbGold;
            if (unit.Faction == Faction.Grove) return ProjectileKind.Arrow;
            return ProjectileKind.OrbEmber;
        }

        private bool HasAnyLivingPlayer()
        {
            for (int i = 0; i < _unitOrder.Count; i++)
            {
                VisualCombatantState u = _units[_unitOrder[i]];
                if (u.Side == TeamSide.Player && u.Alive)
                {
                    return true;
                }
            }
            return false;
        }

        private void TickPendingImpacts(float dt, bool reducedMotion)
        {
            for (int i = _pendingImpacts.Count - 1; i >= 0; i--)
            {
                PendingImpact imp = _pendingImpacts[i];
                imp.Delay -= dt;
                if (imp.Delay <= 0f)
                {
                    _pendingImpacts.RemoveAt(i);
                    FireImpact(ref imp, reducedMotion);
                }
                else
                {
                    _pendingImpacts[i] = imp;
                }
            }
        }

        private void FlushPendingImpacts(bool reducedMotion)
        {
            for (int i = 0; i < _pendingImpacts.Count; i++)
            {
                PendingImpact imp = _pendingImpacts[i];
                FireImpact(ref imp, reducedMotion);
            }
            _pendingImpacts.Clear();
        }

        private void FireImpact(ref PendingImpact imp, bool reducedMotion)
        {
            if (imp.IsSiege)
            {
                _board.TriggerSiegeContribution(imp.SealIndex, reducedMotion);
                _lastSealIndex = imp.SealIndex;
                _sealPunchCount++;
                AudioService.Instance?.PlaySfx(SfxCue.S05_Seal);
                _labels.SpawnFloater(_board.Camera, imp.TargetPos + Vector3.up * 0.55f, _text.Format(TextKeys.BattleHealTag, imp.Amount), imp.FloaterDuration, FloaterKind.Good);
            }
            else
            {
                _board.TriggerUnitHit(imp.TargetId, imp.SourcePos, reducedMotion, imp.AttackerFaction);
                AudioService.Instance?.PlaySfx(SfxCue.S04_Hit);
                _labels.SpawnFloater(_board.Camera, imp.TargetPos + Vector3.up * 1.45f, _text.Format(TextKeys.BattleDmgTag, imp.Amount), imp.FloaterDuration, imp.TargetSide == TeamSide.Player ? FloaterKind.Hurt : FloaterKind.Hit);
            }
        }

        private void SpawnEventEffect(BattleEvent ev, NodeDef node, float lineDuration, bool reducedMotion, bool immediate)
        {
            VisualCombatantState src;
            VisualCombatantState dst;

            switch (ev.Type)
            {
                case BattleEventType.Step:
                    if (_units.TryGetValue(ev.SourceId, out src))
                    {
                        _board.SetUnitTargetPosition(src.Id, GetSlotPosition(src.Side, src.Slot), reducedMotion);
                        _board.TriggerUnitHop(src.Id, reducedMotion);
                    }
                    break;

                case BattleEventType.Shield:
                case BattleEventType.Synergy:
                    if (ev.Phase == BattlePhase.Field && _units.TryGetValue(ev.TargetId, out dst))
                    {
                        _board.TriggerShieldEffect(GetCombatantCurrentWorldPos(dst), reducedMotion);
                    }
                    else if (ev.Phase == BattlePhase.Siege)
                    {
                        Vector3 fp = _board.GetFortPosition();
                        _labels.SpawnFloater(_board.Camera, fp + Vector3.up * 2.8f, _text.Format(TextKeys.BattleSynergyTag, ev.Amount), lineDuration + 0.45f, FloaterKind.Good);
                        _board.TriggerSiegeContribution(0, reducedMotion);
                        _lastSealIndex = 0;
                        _sealPunchCount++;
                    }
                    break;

                case BattleEventType.Attack:
                case BattleEventType.Splash:
                    if (_units.TryGetValue(ev.SourceId, out src) && _units.TryGetValue(ev.TargetId, out dst))
                    {
                        Vector3 p0 = GetCombatantCurrentWorldPos(src);
                        Vector3 p1 = GetCombatantCurrentWorldPos(dst);
                        Faction attackerFaction = src.Unit != null ? src.Unit.Faction : Faction.Ember;
                        bool isRanged = src.Unit != null && src.Unit.Range > 1;
                        if (isRanged)
                        {
                            float flight = Mathf.Clamp(lineDuration * 0.65f, 0.14f, 0.28f);
                            _board.SpawnProjectile(p0, p1, GetProjectileKindForUnit(src.Unit), flight);
                            if (!immediate && !reducedMotion)
                            {
                                _pendingImpacts.Add(new PendingImpact
                                {
                                    Delay = flight,
                                    IsSiege = false,
                                    TargetId = dst.Id,
                                    SourcePos = p0,
                                    TargetPos = p1,
                                    Amount = ev.Amount,
                                    TargetSide = dst.Side,
                                    AttackerFaction = attackerFaction,
                                    FloaterDuration = lineDuration + 0.35f
                                });
                                break;
                            }
                        }
                        else
                        {
                            _board.TriggerUnitAttackLunge(src.Id, p1, reducedMotion);
                            _board.TriggerMeleeSlash(p0, p1, attackerFaction, reducedMotion);
                        }
                        _board.TriggerUnitHit(dst.Id, p0, reducedMotion, attackerFaction);
                        AudioService.Instance?.PlaySfx(SfxCue.S04_Hit);
                        _labels.SpawnFloater(_board.Camera, p1 + Vector3.up * 1.45f, _text.Format(TextKeys.BattleDmgTag, ev.Amount), lineDuration + 0.35f, dst.Side == TeamSide.Player ? FloaterKind.Hurt : FloaterKind.Hit);
                    }
                    break;

                case BattleEventType.Heal:
                    if (_units.TryGetValue(ev.SourceId, out src) && _units.TryGetValue(ev.TargetId, out dst))
                    {
                        Vector3 p1 = GetCombatantCurrentWorldPos(dst);
                        _board.TriggerHealEffect(p1, reducedMotion);
                        _labels.SpawnFloater(_board.Camera, p1 + Vector3.up * 1.45f, _text.Format(TextKeys.BattleHealTag, ev.Amount), lineDuration + 0.35f, FloaterKind.Good);
                    }
                    break;

                case BattleEventType.Ward:
                    if (_units.TryGetValue(ev.SourceId, out src) && _units.TryGetValue(ev.TargetId, out dst))
                    {
                        Vector3 p1 = GetCombatantCurrentWorldPos(dst);
                        _board.TriggerShieldEffect(p1, reducedMotion);
                        _labels.SpawnFloater(_board.Camera, p1 + Vector3.up * 1.45f, _text.Format(TextKeys.BattleShieldTag, ev.Amount), lineDuration + 0.35f, FloaterKind.Guard);
                    }
                    break;

                case BattleEventType.Skip:
                    if (_units.TryGetValue(ev.SourceId, out src))
                    {
                        Vector3 p = GetCombatantCurrentWorldPos(src);
                        _labels.SpawnFloater(_board.Camera, p + Vector3.up * 1.45f, _text.Get(TextKeys.BattleSkipTag), lineDuration + 0.35f);
                    }
                    break;

                case BattleEventType.Death:
                    _board.SetUnitAlive(ev.TargetId, false, reducedMotion);
                    AudioService.Instance?.PlaySfx(SfxCue.S11_SquadOut);
                    break;

                case BattleEventType.Contribution:
                    if (_units.TryGetValue(ev.SourceId, out src) && ev.Amount > 0)
                    {
                        Vector3 p0 = GetCombatantCurrentWorldPos(src);
                        Vector3 p1 = (node != null && node.Fort == FortRule.TWIN)
                            ? _board.GetFortSpirePosition(ev.TargetId)
                            : (_board.GetFortPosition() + Vector3.up * 2.15f);
                        float flight = Mathf.Clamp(lineDuration * 0.65f, 0.16f, 0.30f);
                        _board.TriggerUnitAttackLunge(src.Id, p1, reducedMotion);
                        _board.SpawnProjectile(p0, p1, ProjectileKind.OrbGold, flight);
                        if (!immediate && !reducedMotion)
                        {
                            _pendingImpacts.Add(new PendingImpact
                            {
                                Delay = flight,
                                IsSiege = true,
                                SealIndex = ev.TargetId,
                                SourcePos = p0,
                                TargetPos = p1,
                                Amount = ev.Amount,
                                FloaterDuration = lineDuration + 0.35f
                            });
                            break;
                        }
                        _board.TriggerSiegeContribution(ev.TargetId, reducedMotion);
                        _lastSealIndex = ev.TargetId;
                        _sealPunchCount++;
                        AudioService.Instance?.PlaySfx(SfxCue.S05_Seal);
                        _labels.SpawnFloater(_board.Camera, p1 + Vector3.up * 0.55f, _text.Format(TextKeys.BattleHealTag, ev.Amount), lineDuration + 0.35f, FloaterKind.Good);
                    }
                    break;

                case BattleEventType.Regrowth:
                    if (ev.Amount > 0)
                    {
                        Vector3 fp = _board.GetFortPosition();
                        _board.TriggerSiegeRegrowth();
                        _labels.SpawnFloater(_board.Camera, fp + Vector3.up * 2.8f, _text.Format(TextKeys.BattleRegrowthTag, ev.Amount), lineDuration + 0.45f, FloaterKind.Hurt);
                    }
                    break;
            }
        }
    }
}
