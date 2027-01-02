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
        internal int RoundHp, RoundShield, HitsLeft;
        internal BattleEvent Fall;
        internal bool Chilled;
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
            public BattleEvent Event;
            public int HpLost, ShieldUsed;
            public bool Chill, Blocked, Resisted;
            public ActiveProjectile Shot;
            public Vector3 SourcePos;
            public Vector3 TargetPos;
            public float FloaterDuration;
        }

        private readonly List<PendingImpact> _blows = new List<PendingImpact>(48);
        private int _firstAttack, _fallenEnd;
        public const string ShieldGainKey = "battle.shield_gain", BlockedKey = "battle.blocked", ResistedKey = "battle.resisted";

        /// <summary>Translated cue text (key, amount). Without it the cues fall back to English.</summary>
        public Func<string, int, string> CueText;

        /// <summary>The player's reduced-motion setting, for cues raised outside a frame tick.</summary>
        public Func<bool> PrefersReducedMotion;

        /// <summary>A shield cue was shown: target squad and the shield gained.</summary>
        public event Action<int, int> ShieldGained;
        public event Action<int> ShieldBroken;

        private string Cue(string key, int amount)
        {
            string text = CueText?.Invoke(key, amount);
            if (!string.IsNullOrEmpty(text) && text != key) return text;
            return key == ShieldGainKey ? "+" + amount : key == BlockedKey ? "Blocked" : "Resisted";
        }

        private void ShowShieldGain(int id, int amount, float duration, bool reducedMotion)
        {
            Vector3 pos = GetCombatantCurrentWorldPos(_units[id]);
            _board.TriggerShieldEffect(pos, reducedMotion);
            _labels.SpawnFloater(_board.Camera, pos + Vector3.up * 1.45f, Cue(ShieldGainKey, amount), duration, FloaterKind.Guard);
            ShieldGained?.Invoke(id, amount);
        }

        private static bool IsReduction(BattleEvent ev)
        {
            return ev.Type == BattleEventType.Shield && (ev.Detail == "Armor" || ev.Detail == "GuardAura");
        }

        public event Action<BattleEvent> StrikeStarted;
        public event Action<BattleEvent> ImpactPlayed;
        public int PendingShotsAt(int id)
        {
            int count = 0;
            for (int i = 0; i < _pendingImpacts.Count; i++)
                if (_pendingImpacts[i].Event.TargetId == id) count++;
            return count;
        }

        private readonly List<PendingImpact> _pendingImpacts = new List<PendingImpact>(BoardView3D.MaxProjectiles);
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
        private const float MarchSeconds = 0.8f;
        private float _marchTime;
        public bool Marching { get; private set; }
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
            Marching = false;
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
            Marching = false;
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
                // Opening shields are announced only on a fresh battle; a resumed one just shows the badges.
                if (_currentTick == 0)
                {
                    for (int i = 0; i < _unitOrder.Count; i++)
                    {
                        VisualCombatantState u = _units[_unitOrder[i]];
                        if (u.Alive && u.Shield > 0) ShowShieldGain(u.Id, u.Shield, (PhaseIntroSeconds + 0.35f) / _speed,
                            PrefersReducedMotion?.Invoke() ?? false);
                    }
                }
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
                PlaceSurvivors(MarchSeconds);
                SyncDamage();
                // The march leads straight into the first blow; a resumed siege first gives the player a moment to look.
                _wait = _currentBeat > 0 ? PhaseIntroSeconds : 0f;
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
            if (_active) _board.BattleRate = paused ? 0f : _speed;
            if (!_active || paused || session == null || session.LastBattleResult == null)
            {
                return;
            }

            if (Marching)
            {
                _marchTime = reducedMotion ? MarchSeconds : _marchTime + dt * _speed;
                PlaceSurvivors(_marchTime);
                if (_marchTime >= MarchSeconds) FinishField(session, onProgressSaved, onPhaseChanged);
                return;
            }

            // Advance shots before launching this frame’s blows.
            TickPendingImpacts(dt, reducedMotion);

            _timer += dt * _speed;
            if (_timer < _wait)
            {
                return;
            }
            // Regrowth and a Treant's Roots heal follow the hits of their round.
            if (_nextBlow < _blows.Count && _pendingImpacts.Count > 0 &&
                (_blows[_nextBlow].Event.Type == BattleEventType.Regrowth || IsRootsHeal(_blows[_nextBlow].Event))) return;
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
                var previousPhase = _phase;
                Step(session, reducedMotion, onProgressSaved, onPhaseChanged, spread: true);
                if (!_active || Marching || _phase != previousPhase)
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

        private static bool IsRootsHeal(BattleEvent ev)
        {
            return ev.Type == BattleEventType.Heal && ev.Detail == "Roots";
        }

        private void ClearBlows()
        {
            _blows.Clear();
            _nextBlow = _firstAttack = _fallenEnd = 0;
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
                // Launch mutual kills together before either model falls.
                bool volley = _nextBlow == _firstAttack && _fallenEnd > _firstAttack;
                do
                {
                    var blow = _blows[_nextBlow++];
                    PlayEvent(blow, session.CurrentNode, EffectSeconds / _speed, reducedMotion, immediate);
                }
                while (_nextBlow < _blows.Count && (_nextBlow < _fallenEnd && volley ||
                    _blows[_nextBlow].Event.Type == BattleEventType.Splash ||
                    (_blows[_nextBlow].Event.Type == BattleEventType.Step && _blows[_nextBlow - 1].Event.Type == BattleEventType.Step)));
                if (volley)
                    for (int i = 0; i < _unitOrder.Count; i++)
                        TryFall(_units[_unitOrder[i]], reducedMotion);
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
                    if (spread && !reducedMotion && result.FieldWon)
                    {
                        Marching = true;
                        _marchTime = 0f;
                        PlaceSurvivors(0f);
                        return;
                    }
                    if (result.FieldWon) PlaceSurvivors(MarchSeconds);
                    FinishField(session, onProgressSaved, onPhaseChanged);
                    return;
                }

                _currentTick++;
                ApplyTickWithEffects(result.Events, BattlePhase.Field, _currentTick, node, reducedMotion, spread);
                session.SetFieldTick(_currentTick);
                onProgressSaved?.Invoke();
                if (_currentTick >= _maxTick)
                {
                    _waitingForPhaseEnd = true;
                    if (spread && result.LivingPlayers == 0)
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
            Marching = false;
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
            if (result.FieldWon)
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
                SyncDamage();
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
                if (u.Alive && u.Chilled) _board.SetChilled(u.Id, true);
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
            for (int i = 0; i < _unitOrder.Count; i++)
            {
                var u = _units[_unitOrder[i]];
                u.RoundHp = u.Hp;
                u.RoundShield = u.Shield;
                u.HitsLeft = 0;
                u.Fall = null;
            }
            for (int i = 0; i < events.Count; i++)
            {
                BattleEvent ev = events[i];
                if (ev.Phase != phase || ev.Tick != tick) continue;
                if (ev.Type == BattleEventType.Death) _units[ev.TargetId].Fall = ev;
            }
            // Resolve absorption and overkill before changing the strike order.
            for (int i = 0; i < events.Count; i++)
            {
                BattleEvent ev = events[i];
                if (ev.Phase != phase || ev.Tick != tick || ev.Type == BattleEventType.Death ||
                    ev.Type == BattleEventType.End || ev.Type == BattleEventType.Beat ||
                    ev.Type == BattleEventType.Chill) continue;
                var blow = new PendingImpact { Event = ev };
                if (ev.Type == BattleEventType.Attack || ev.Type == BattleEventType.Splash)
                {
                    var target = _units[ev.TargetId];
                    target.HitsLeft++;
                    blow.HpLost = target.RoundHp - ev.HpAfter;
                    blow.ShieldUsed = Mathf.Min(target.RoundShield, ev.Amount);
                    target.RoundHp = ev.HpAfter;
                    target.RoundShield -= blow.ShieldUsed;
                    // One-hit reductions are logged just before their Attack.
                    for (int j = i - 1; j >= 0 && events[j].Tick == tick && IsReduction(events[j]); j--) blow.Blocked = true;
                    blow.Chill = i + 1 < events.Count && events[i + 1].Type == BattleEventType.Chill;
                    blow.Resisted = i + 1 < events.Count && events[i + 1].Detail == "ChillResist";
                    if (_units[ev.SourceId].Fall != null)
                    {
                        _blows.Insert(_fallenEnd++, blow);
                        continue;
                    }
                }
                else if (phase == BattlePhase.Field)
                {
                    if (ev.Type == BattleEventType.Heal) _units[ev.TargetId].RoundHp = ev.HpAfter;
                    if (ev.Type == BattleEventType.Ward) _units[ev.TargetId].RoundShield += ev.Amount;
                    if (ev.Type == BattleEventType.Shield) continue;
                    if (IsRootsHeal(ev)) { _blows.Add(blow); continue; }
                    _firstAttack++;
                    _fallenEnd++;
                }
                _blows.Add(blow);
            }
            if (!spread)
            {
                while (_nextBlow < _blows.Count)
                {
                    var blow = _blows[_nextBlow++];
                    PlayEvent(blow, node, EffectSeconds, reducedMotion, true);
                }
                for (int i = 0; i < _unitOrder.Count; i++) TryFall(_units[_unitOrder[i]], reducedMotion);
            }
        }

        private void TryFall(VisualCombatantState unit, bool reducedMotion)
        {
            if (unit.Fall == null || unit.HitsLeft != 0 || _nextBlow < _fallenEnd) return;
            ApplyEventState(unit.Fall);
            unit.Fall = null;
            _board.SetChilled(unit.Id, false);
            _board.SetUnitAlive(unit.Id, false, reducedMotion);
            AudioService.Instance?.PlaySfx(SfxCue.S11_SquadOut);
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

                case BattleEventType.Chill:
                case BattleEventType.Skip:
                    _units[ev.TargetId].Chilled = ev.Type == BattleEventType.Chill;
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

        private void FinishField(GameSession session, Action saved, Action changed)
        {
            Marching = false;
            _active = false;
            session.AdvanceFromField();
            saved?.Invoke();
            changed?.Invoke();
        }

        private void SyncDamage()
        {
            _board.SetGateProgress(_rightGoal > 0 ? _leftProgress : _siegeProgress, _leftGoal, _rightProgress, _rightGoal);
        }

        private void PlaceSurvivors(float elapsed)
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
                var unit = _units[_survivorOrder[i]];
                Vector3 start = GetSlotPosition(unit.Side, unit.Slot);
                Vector3 end = _board.GetSiegeStandPosition(i, _survivorOrder.Count);
                float stagger = _survivorOrder.Count == 1 ? 0f : 0.14f;
                float delay = stagger * i / Mathf.Max(1, _survivorOrder.Count - 1);
                float t = Mathf.Clamp01((elapsed - delay) / (MarchSeconds - stagger));
                float lane = end.x * 0.32f;
                Vector3 near = new Vector3(lane, 0f, -1f);
                Vector3 far = new Vector3(lane, 0f, 1f);
                Vector3 pos = t < 0.32f ? Vector3.Lerp(start, near, t / 0.32f)
                    : t < 0.68f ? Vector3.Lerp(near, far, (t - 0.32f) / 0.36f)
                    : Vector3.Lerp(far, end, (t - 0.68f) / 0.32f);
                pos.y = 0.14f * Mathf.Abs(Mathf.Sin(t * Mathf.PI * 5f)) + 0.11f * Mathf.Clamp01(1f - Mathf.Abs(pos.z) / 0.7f);
                _board.SetUnitTargetPosition(unit.Id, elapsed >= MarchSeconds ? end : pos, true);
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
            if (unit.Faction == Faction.Frost) return ProjectileKind.OrbFrost;
            if (unit.Faction == Faction.Grove) return ProjectileKind.Arrow;
            return ProjectileKind.OrbEmber;
        }

        private void TickPendingImpacts(float dt, bool reducedMotion)
        {
            for (int i = 0; i < _pendingImpacts.Count;)
            {
                var imp = _pendingImpacts[i];
                if (imp.Event.Type != BattleEventType.Contribution)
                    imp.Shot.End = GetCombatantCurrentWorldPos(_units[imp.Event.TargetId]) + Vector3.up * 0.65f;
                if (_board.AdvanceShot(imp.Shot, reducedMotion ? imp.Shot.Duration : dt * _speed))
                {
                    _pendingImpacts.RemoveAt(i);
                    FireImpact(imp, reducedMotion);
                }
                else i++;
            }
        }

        private void FlushPendingImpacts(bool reducedMotion)
        {
            TickPendingImpacts(1f, reducedMotion);
        }

        private void FireImpact(PendingImpact imp, bool reducedMotion)
        {
            var ev = imp.Event;
            if (ev.Type == BattleEventType.Contribution)
            {
                ApplyEventState(ev);
                SyncDamage();
                _board.TriggerSiegeContribution(ev.TargetId, reducedMotion);
                _lastSealIndex = ev.TargetId;
                _sealPunchCount++;
                AudioService.Instance?.PlaySfx(SfxCue.S05_Seal);
                _labels.SpawnFloater(_board.Camera, imp.TargetPos + Vector3.up * 0.55f, _text.Format(TextKeys.BattleHealTag, ev.Amount), imp.FloaterDuration, FloaterKind.Good);
            }
            else
            {
                var dst = _units[ev.TargetId];
                dst.Hp = Mathf.Max(1, dst.Hp - imp.HpLost);
                int shieldBefore = dst.Shield;
                dst.Shield -= imp.ShieldUsed;
                dst.HitsLeft--;
                if (shieldBefore > 0 && dst.Shield <= 0)
                {
                    _board.TriggerShieldBreak(GetCombatantCurrentWorldPos(dst), reducedMotion);
                    ShieldBroken?.Invoke(dst.Id);
                }
                if (imp.Blocked || imp.Resisted)
                    _labels.SpawnFloater(_board.Camera, GetCombatantCurrentWorldPos(dst) + Vector3.up * 1.9f,
                        Cue(imp.Blocked ? BlockedKey : ResistedKey, 0), imp.FloaterDuration, FloaterKind.Guard);
                if (imp.Chill)
                {
                    dst.Chilled = true;
                    _board.SetChilled(dst.Id, true);
                }
                _board.TriggerUnitHit(dst.Id, imp.SourcePos, reducedMotion, _units[ev.SourceId].Unit.Faction, ev.Amount);
                AudioService.Instance?.PlaySfx(SfxCue.S04_Hit);
                _board.TryGetUnitVisual(dst.Id, out UnitVisual visual);
                _labels.SpawnFloater(_board.Camera, GetCombatantCurrentWorldPos(dst) + Vector3.up * 1.45f,
                    _text.Format(TextKeys.BattleDmgTag, ev.Amount), imp.FloaterDuration,
                    dst.Side == TeamSide.Player ? FloaterKind.Hurt : FloaterKind.Hit, visual?.Root.transform);
                TryFall(dst, reducedMotion);
            }
            ImpactPlayed?.Invoke(ev);
        }

        private void PlayEvent(PendingImpact imp, NodeDef node, float lineDuration, bool reducedMotion, bool immediate)
        {
            BattleEvent ev = imp.Event;
            VisualCombatantState src;
            VisualCombatantState dst;
            bool siege = ev.Type == BattleEventType.Contribution;
            if (siege || ev.Type == BattleEventType.Attack || ev.Type == BattleEventType.Splash)
            {
                if (siege && ev.Amount == 0) return;
                src = _units[ev.SourceId];
                StrikeStarted?.Invoke(ev);
                imp.SourcePos = GetCombatantCurrentWorldPos(src);
                imp.TargetPos = !siege ? GetCombatantCurrentWorldPos(_units[ev.TargetId]) :
                    node.Fort == FortRule.TWIN ? _board.GetFortSpirePosition(ev.TargetId) :
                    _board.GetFortGateCenterPosition();
                imp.FloaterDuration = lineDuration + 0.35f;
                bool ranged = siege || src.Unit.Range > 1;
                if (siege || !ranged) _board.TriggerUnitAttackLunge(src.Id, imp.TargetPos, reducedMotion);
                if (!ranged) _board.TriggerMeleeSlash(imp.SourcePos, imp.TargetPos, src.Unit.Faction, reducedMotion);
                if (ranged && !immediate && !reducedMotion)
                {
                    var kind = siege ? ProjectileKind.OrbGold : GetProjectileKindForUnit(src.Unit);
                    Vector3 end = siege ? imp.TargetPos : imp.TargetPos + Vector3.up * 0.65f;
                    imp.Shot = _board.SpawnProjectile(imp.SourcePos, end, kind, EffectSeconds * 0.65f, true);
                    if (imp.Shot != null) _pendingImpacts.Add(imp);
                    else FireImpact(imp, reducedMotion);
                }
                else FireImpact(imp, reducedMotion);
                return;
            }
            ApplyEventState(ev);
            if (ev.Phase == BattlePhase.Siege) SyncDamage();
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
                        Vector3 fp = _board.GetFortBannerLabelPosition();
                        _labels.SpawnFloater(_board.Camera, fp, _text.Format(TextKeys.BattleSynergyTag, ev.Amount), lineDuration + 0.45f, FloaterKind.Good);
                        _board.TriggerSiegeContribution(0, reducedMotion);
                        _lastSealIndex = 0;
                        _sealPunchCount++;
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
                        ShowShieldGain(dst.Id, ev.Amount, lineDuration + 0.35f, reducedMotion);
                    }
                    break;

                case BattleEventType.Skip:
                    if (_units.TryGetValue(ev.SourceId, out src))
                    {
                        _board.SetChilled(src.Id, false);
                        Vector3 p = GetCombatantCurrentWorldPos(src);
                        _labels.SpawnFloater(_board.Camera, p + Vector3.up * 1.45f, _text.Get(TextKeys.BattleSkipTag), lineDuration + 0.35f);
                    }
                    break;

                case BattleEventType.Regrowth:
                    if (ev.Amount > 0)
                    {
                        Vector3 fp = _board.GetFortBannerLabelPosition();
                        _board.TriggerSiegeRegrowth();
                        _labels.SpawnFloater(_board.Camera, fp, _text.Format(TextKeys.BattleRegrowthTag, ev.Amount), lineDuration + 0.45f, FloaterKind.Hurt);
                    }
                    break;
            }
        }
    }
}
