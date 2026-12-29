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
        public const float BaseFieldTickSeconds = 0.45f;
        public const float BaseSiegeBeatSeconds = 0.60f;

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
            _timer = 0f;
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
            _timer = 0f;

            _board.SetFort(node.Fort);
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

            float interval = (_phase == BattlePhase.Field ? BaseFieldTickSeconds : BaseSiegeBeatSeconds) / Mathf.Max(1, _speed);
            _timer += dt;
            if (_timer < interval)
            {
                return;
            }
            _timer -= interval;

            StepOne(session, reducedMotion, onProgressSaved, onPhaseChanged);
        }

        public void StepOne(GameSession session, bool reducedMotion, Action onProgressSaved, Action onPhaseChanged)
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
                ApplyTickWithEffects(result.Events, BattlePhase.Field, _currentTick, node, reducedMotion);
                session.SetFieldTick(_currentTick);
                onProgressSaved?.Invoke();
                if (_currentTick >= _maxTick)
                {
                    _waitingForPhaseEnd = true;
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
                ApplyTickWithEffects(result.Events, BattlePhase.Siege, _currentBeat, node, reducedMotion);
                session.SetSiegeBeat(_currentBeat);
                onProgressSaved?.Invoke();
                if (_currentBeat >= _maxBeat)
                {
                    _waitingForPhaseEnd = true;
                    if (result.SiegeWon && !_victoryTriggered)
                    {
                        _victoryTriggered = true;
                        _board.TriggerSiegeVictory(reducedMotion);
                        AudioService.Instance?.PlaySfx(SfxCue.S06_SealOpen);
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
            _timer = 0f;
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

            _board.SetFort(node.Fort);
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

        private void ApplyTickWithEffects(IReadOnlyList<BattleEvent> events, BattlePhase phase, int tick, NodeDef node, bool reducedMotion)
        {
            float lineDuration = (phase == BattlePhase.Field ? BaseFieldTickSeconds : BaseSiegeBeatSeconds) / Mathf.Max(1, _speed) * 0.85f;
            for (int i = 0; i < events.Count; i++)
            {
                BattleEvent ev = events[i];
                if (ev.Phase != phase || ev.Tick != tick)
                {
                    continue;
                }

                ApplyEventState(ev);
                SpawnEventEffect(ev, node, lineDuration, reducedMotion);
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

        private void SpawnEventEffect(BattleEvent ev, NodeDef node, float lineDuration, bool reducedMotion)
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
                        _labels.SpawnFloater(_board.Camera, fp + Vector3.up * 2.8f, _text.Format(TextKeys.BattleSynergyTag, ev.Amount), lineDuration + 0.3f);
                        _board.TriggerSiegeContribution(0, reducedMotion);
                    }
                    break;

                case BattleEventType.Attack:
                case BattleEventType.Splash:
                    if (_units.TryGetValue(ev.SourceId, out src) && _units.TryGetValue(ev.TargetId, out dst))
                    {
                        Vector3 p0 = GetCombatantCurrentWorldPos(src);
                        Vector3 p1 = GetCombatantCurrentWorldPos(dst);
                        bool isRanged = src.Unit != null && src.Unit.Range > 1;
                        if (isRanged)
                        {
                            _board.SpawnProjectile(p0, p1, GetProjectileKindForUnit(src.Unit), Mathf.Clamp(lineDuration * 0.65f, 0.14f, 0.28f));
                        }
                        else
                        {
                            _board.TriggerUnitAttackLunge(src.Id, p1, reducedMotion);
                        }
                        _board.TriggerUnitHit(dst.Id, p0, reducedMotion);
                        AudioService.Instance?.PlaySfx(SfxCue.S04_Hit);
                        _labels.SpawnFloater(_board.Camera, p1 + Vector3.up * 1.45f, _text.Format(TextKeys.BattleDmgTag, ev.Amount), lineDuration + 0.25f);
                    }
                    break;

                case BattleEventType.Heal:
                    if (_units.TryGetValue(ev.SourceId, out src) && _units.TryGetValue(ev.TargetId, out dst))
                    {
                        Vector3 p1 = GetCombatantCurrentWorldPos(dst);
                        _board.TriggerHealEffect(p1, reducedMotion);
                        _labels.SpawnFloater(_board.Camera, p1 + Vector3.up * 1.45f, _text.Format(TextKeys.BattleHealTag, ev.Amount), lineDuration + 0.25f);
                    }
                    break;

                case BattleEventType.Ward:
                    if (_units.TryGetValue(ev.SourceId, out src) && _units.TryGetValue(ev.TargetId, out dst))
                    {
                        Vector3 p1 = GetCombatantCurrentWorldPos(dst);
                        _board.TriggerShieldEffect(p1, reducedMotion);
                        _labels.SpawnFloater(_board.Camera, p1 + Vector3.up * 1.45f, _text.Format(TextKeys.BattleShieldTag, ev.Amount), lineDuration + 0.25f);
                    }
                    break;

                case BattleEventType.Skip:
                    if (_units.TryGetValue(ev.SourceId, out src))
                    {
                        Vector3 p = GetCombatantCurrentWorldPos(src);
                        _labels.SpawnFloater(_board.Camera, p + Vector3.up * 1.45f, _text.Get(TextKeys.BattleSkipTag), lineDuration + 0.25f);
                    }
                    break;

                case BattleEventType.Death:
                    _board.SetUnitAlive(ev.TargetId, false);
                    AudioService.Instance?.PlaySfx(SfxCue.S11_SquadOut);
                    break;

                case BattleEventType.Contribution:
                    if (_units.TryGetValue(ev.SourceId, out src) && ev.Amount > 0)
                    {
                        Vector3 p0 = GetCombatantCurrentWorldPos(src);
                        Vector3 p1 = (node != null && node.Fort == FortRule.TWIN)
                            ? _board.GetFortSpirePosition(ev.TargetId)
                            : (_board.GetFortPosition() + Vector3.up * 2.15f);
                        _board.TriggerUnitAttackLunge(src.Id, p1, reducedMotion);
                        _board.SpawnProjectile(p0, p1, ProjectileKind.OrbGold, Mathf.Clamp(lineDuration * 0.65f, 0.16f, 0.30f));
                        _board.TriggerSiegeContribution(ev.TargetId, reducedMotion);
                        AudioService.Instance?.PlaySfx(SfxCue.S05_Seal);
                        _labels.SpawnFloater(_board.Camera, p1 + Vector3.up * 0.55f, _text.Format(TextKeys.BattleHealTag, ev.Amount), lineDuration + 0.25f);
                    }
                    break;

                case BattleEventType.Regrowth:
                    if (ev.Amount > 0)
                    {
                        Vector3 fp = _board.GetFortPosition();
                        _board.TriggerSiegeRegrowth();
                        _labels.SpawnFloater(_board.Camera, fp + Vector3.up * 2.8f, _text.Format(TextKeys.BattleRegrowthTag, ev.Amount), lineDuration + 0.3f);
                    }
                    break;
            }
        }
    }
}
