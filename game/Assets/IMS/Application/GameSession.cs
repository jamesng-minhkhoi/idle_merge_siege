using System;
using System.Collections.Generic;
using IMS.Domain;

namespace IMS.App
{
    public sealed class SessionResult
    {
        public bool Success { get; }
        public string Error { get; }
        public GameState State { get; }

        public SessionResult(bool success, GameState state, string error = null)
        {
            Success = success;
            State = state;
            Error = error;
        }

        public static SessionResult Ok(GameState state)
        {
            return new SessionResult(true, state);
        }

        public static SessionResult Fail(GameState state, string error)
        {
            return new SessionResult(false, state, error);
        }
    }

    public sealed class GameSession
    {
        private readonly ContentCatalog _catalog;
        private readonly IClock _clock;
        private readonly ProgressState _progress;
        private readonly Dictionary<string, bool> _tutorialState;

        private GameState _state;
        private NodeDef _currentNode;
        private List<Faction> _selectedPacks;
        private List<string> _unlockedSnapshot;
        private DraftSession _currentDraft;
        private List<SquadInit> _deployedSquads;
        private BattleResult _lastBattleResult;
        private int _lastCoinsPaid;
        private int _currentFieldTick;
        private int _currentSiegeBeat;

        public ContentCatalog Catalog { get { return _catalog; } }
        public IClock Clock { get { return _clock; } }
        public ProgressState Progress { get { return _progress; } }
        public GameState State { get { return _state; } }
        public NodeDef CurrentNode { get { return _currentNode; } }
        public IReadOnlyList<Faction> SelectedPacks { get { return _selectedPacks.AsReadOnly(); } }
        public IReadOnlyList<string> UnlockedSnapshot { get { return _unlockedSnapshot.AsReadOnly(); } }
        public DraftSession CurrentDraft { get { return _currentDraft; } }
        public IReadOnlyList<SquadInit> DeployedSquads { get { return _deployedSquads.AsReadOnly(); } }
        public BattleResult LastBattleResult { get { return _lastBattleResult; } }
        public int LastCoinsPaid { get { return _lastCoinsPaid; } }
        public int CurrentFieldTick { get { return _currentFieldTick; } }
        public int CurrentSiegeBeat { get { return _currentSiegeBeat; } }
        public IDictionary<string, bool> TutorialState { get { return _tutorialState; } }

        public GameSession(ContentCatalog catalog, IClock clock, ProgressState progress = null)
        {
            if (catalog == null)
            {
                throw new ArgumentNullException(nameof(catalog));
            }
            if (clock == null)
            {
                throw new ArgumentNullException(nameof(clock));
            }
            _catalog = catalog;
            _clock = clock;
            _progress = progress ?? new ProgressState(catalog.Economy.InitialCoins);
            _tutorialState = new Dictionary<string, bool>(StringComparer.Ordinal);
            _state = GameState.Map;
            _selectedPacks = new List<Faction>();
            _unlockedSnapshot = new List<string>();
            _deployedSquads = new List<SquadInit>();
        }

        public SessionResult OpenScout(string nodeId)
        {
            if (_state != GameState.Map && _state != GameState.Result)
            {
                return SessionResult.Fail(_state, "Can only open Scout from Map or Result.");
            }
            NodeDef node = _catalog.GetNode(nodeId);
            if (node == null)
            {
                return SessionResult.Fail(_state, "Unknown node: " + nodeId);
            }
            if (!_progress.IsNodeUnlocked(node))
            {
                return SessionResult.Fail(_state, "Node is locked: " + nodeId);
            }

            _currentNode = node;
            _unlockedSnapshot = UnlockRules.GetUnlockedUnits(node.Level);
            _selectedPacks = new List<Faction> { Faction.Ember };
            _currentDraft = null;
            _deployedSquads.Clear();
            _lastBattleResult = null;
            _lastCoinsPaid = 0;
            _currentFieldTick = 0;
            _currentSiegeBeat = 0;
            _state = GameState.Scout;
            return SessionResult.Ok(_state);
        }

        public SessionResult ReturnToMap()
        {
            if (_state == GameState.Map)
            {
                return SessionResult.Ok(_state);
            }
            _currentDraft = null;
            _currentNode = null;
            _selectedPacks.Clear();
            _unlockedSnapshot.Clear();
            _deployedSquads.Clear();
            _lastBattleResult = null;
            _lastCoinsPaid = 0;
            _currentFieldTick = 0;
            _currentSiegeBeat = 0;
            _state = GameState.Map;
            return SessionResult.Ok(_state);
        }

        public SessionResult SelectPacks(IEnumerable<Faction> packs)
        {
            if (_state != GameState.Scout)
            {
                return SessionResult.Fail(_state, "Packs can only be selected in Scout.");
            }
            if (_currentNode == null)
            {
                return SessionResult.Fail(_state, "No active node.");
            }

            var dedup = new SortedDictionary<string, Faction>(StringComparer.Ordinal);
            if (packs != null)
            {
                foreach (Faction p in packs)
                {
                    if (!UnlockRules.IsPackUnlocked(p, _currentNode.Level))
                    {
                        return SessionResult.Fail(_state, "Pack not unlocked at level " + _currentNode.Level + ": " + p);
                    }
                    dedup[p.ToString()] = p;
                }
            }

            if (dedup.Count < 1 || dedup.Count > _currentNode.PackLimit)
            {
                return SessionResult.Fail(_state, "Select between 1 and " + _currentNode.PackLimit + " packs.");
            }

            _selectedPacks = new List<Faction>(dedup.Values);
            // Changing packs invalidates any previous draft.
            _currentDraft = null;
            return SessionResult.Ok(_state);
        }

        public SessionResult EnterDraft()
        {
            if (_state != GameState.Scout)
            {
                return SessionResult.Fail(_state, "Can only enter Draft from Scout.");
            }
            if (_currentNode == null)
            {
                return SessionResult.Fail(_state, "No active node.");
            }
            if (_selectedPacks.Count < 1 || _selectedPacks.Count > _currentNode.PackLimit)
            {
                return SessionResult.Fail(_state, "Invalid pack selection.");
            }

            _unlockedSnapshot = UnlockRules.GetUnlockedUnits(_currentNode.Level);
            _currentDraft = new DraftSession(_catalog, _currentNode, _selectedPacks, _unlockedSnapshot);
            _state = GameState.Draft;
            return SessionResult.Ok(_state);
        }

        public SessionResult ReturnToScoutFromDraft()
        {
            if (_state != GameState.Draft)
            {
                return SessionResult.Fail(_state, "Not in Draft.");
            }
            // Returning to Scout clears draft so changing packs creates a fresh pool and seed.
            _currentDraft = null;
            _state = GameState.Scout;
            return SessionResult.Ok(_state);
        }

        public DraftResult BuyOffer(int offerIndex)
        {
            if (_state != GameState.Draft || _currentDraft == null)
            {
                return new DraftResult(DraftResultCode.ShopClosed, "Not in Draft state.");
            }
            return _currentDraft.Buy(offerIndex);
        }

        public DraftResult MoveOrMerge(CellRef from, CellRef to)
        {
            if (_state != GameState.Draft || _currentDraft == null)
            {
                return new DraftResult(DraftResultCode.InvalidConfiguration, "Not in Draft state.");
            }
            return _currentDraft.MoveOrMerge(from, to);
        }

        public SessionResult StartBattle()
        {
            if (_state != GameState.Draft || _currentDraft == null)
            {
                return SessionResult.Fail(_state, "Can only start battle from Draft.");
            }
            if (!_currentDraft.CanStartBattle)
            {
                return SessionResult.Fail(_state, "Deploy at least one squad on the board.");
            }

            List<DraftSquad> deployed = _currentDraft.GetDeployedBoardSquads();
            _deployedSquads = new List<SquadInit>(deployed.Count);
            for (int i = 0; i < deployed.Count; i++)
            {
                DraftSquad s = deployed[i];
                _deployedSquads.Add(new SquadInit(s.Id, s.UnitId, s.Tier, s.Cell.Index));
            }

            _lastBattleResult = BattleRunner.Run(_catalog, _currentNode, _deployedSquads);
            _currentFieldTick = 0;
            _currentSiegeBeat = 0;
            _lastCoinsPaid = 0;
            _state = GameState.Field;
            return SessionResult.Ok(_state);
        }

        public SessionResult SetFieldTick(int tick)
        {
            if (_state != GameState.Field || _lastBattleResult == null)
            {
                return SessionResult.Fail(_state, "Not in Field state.");
            }
            _currentFieldTick = FixedMath.Clamp(tick, 0, _lastBattleResult.FieldTicks);
            return SessionResult.Ok(_state);
        }

        public SessionResult AdvanceFromField()
        {
            if (_state != GameState.Field || _lastBattleResult == null)
            {
                return SessionResult.Fail(_state, "Not in Field state.");
            }
            _currentFieldTick = _lastBattleResult.FieldTicks;
            if (_lastBattleResult.FieldWon)
            {
                _currentSiegeBeat = 0;
                _state = GameState.Siege;
                return SessionResult.Ok(_state);
            }

            EnterResultAndGrantOnce();
            return SessionResult.Ok(_state);
        }

        public SessionResult SetSiegeBeat(int beat)
        {
            if (_state != GameState.Siege || _lastBattleResult == null)
            {
                return SessionResult.Fail(_state, "Not in Siege state.");
            }
            _currentSiegeBeat = FixedMath.Clamp(beat, 0, _lastBattleResult.SiegeBeats);
            return SessionResult.Ok(_state);
        }

        public SessionResult AdvanceFromSiege()
        {
            if (_state != GameState.Siege || _lastBattleResult == null)
            {
                return SessionResult.Fail(_state, "Not in Siege state.");
            }
            _currentSiegeBeat = _lastBattleResult.SiegeBeats;
            EnterResultAndGrantOnce();
            return SessionResult.Ok(_state);
        }

        public SessionResult RetryCurrentNode()
        {
            if (_state != GameState.Result || _currentNode == null)
            {
                return SessionResult.Fail(_state, "Can only retry from Result.");
            }
            string nodeId = _currentNode.Id;
            return OpenScout(nodeId);
        }

        public IdleClaimResult ClaimIdleIncome()
        {
            return IdleIncome.Claim(_progress, _catalog, _clock.UtcNowSeconds);
        }

        public SaveData ToSaveData()
        {
            var packs = new List<string>(_selectedPacks.Count);
            for (int i = 0; i < _selectedPacks.Count; i++)
            {
                packs.Add(_selectedPacks[i].ToString());
            }

            var deployed = new List<SquadInitDto>(_deployedSquads.Count);
            for (int i = 0; i < _deployedSquads.Count; i++)
            {
                SquadInit s = _deployedSquads[i];
                deployed.Add(new SquadInitDto
                {
                    Id = s.Id,
                    UnitId = s.UnitId,
                    Tier = s.Tier,
                    Slot = s.Slot
                });
            }

            return new SaveData
            {
                SchemaVersion = SaveData.CurrentSchemaVersion,
                ContentVersion = _catalog.ContentVersion,
                State = _state,
                CurrentNodeId = _currentNode != null ? _currentNode.Id : null,
                SelectedPacks = packs,
                UnlockedSnapshot = new List<string>(_unlockedSnapshot),
                Draft = _currentDraft != null ? _currentDraft.Snapshot() : null,
                DeployedSquads = deployed,
                CurrentFieldTick = _currentFieldTick,
                CurrentSiegeBeat = _currentSiegeBeat,
                LastCoinsPaid = _lastCoinsPaid,
                Progress = ProgressDto.FromDomain(_progress),
                TutorialState = new Dictionary<string, bool>(_tutorialState, StringComparer.Ordinal)
            };
        }

        public static GameSession FromSaveData(ContentCatalog catalog, IClock clock, SaveData save)
        {
            if (catalog == null)
            {
                throw new ArgumentNullException(nameof(catalog));
            }
            if (clock == null)
            {
                throw new ArgumentNullException(nameof(clock));
            }
            if (save == null)
            {
                throw new ArgumentNullException(nameof(save));
            }

            ProgressState progress = save.Progress != null
                ? save.Progress.ToDomain()
                : new ProgressState(catalog.Economy.InitialCoins);

            var session = new GameSession(catalog, clock, progress);
            if (save.TutorialState != null)
            {
                foreach (KeyValuePair<string, bool> kv in save.TutorialState)
                {
                    session._tutorialState[kv.Key] = kv.Value;
                }
            }

            if (save.SelectedPacks != null)
            {
                for (int i = 0; i < save.SelectedPacks.Count; i++)
                {
                    Faction f;
                    if (Enum.TryParse<Faction>(save.SelectedPacks[i], false, out f))
                    {
                        session._selectedPacks.Add(f);
                    }
                }
            }

            if (save.UnlockedSnapshot != null)
            {
                session._unlockedSnapshot.AddRange(save.UnlockedSnapshot);
            }

            if (save.DeployedSquads != null)
            {
                for (int i = 0; i < save.DeployedSquads.Count; i++)
                {
                    SquadInitDto d = save.DeployedSquads[i];
                    session._deployedSquads.Add(new SquadInit(d.Id, d.UnitId, d.Tier, d.Slot));
                }
            }

            session._currentNode = !string.IsNullOrEmpty(save.CurrentNodeId)
                ? catalog.GetNode(save.CurrentNodeId)
                : null;
            session._currentFieldTick = save.CurrentFieldTick;
            session._currentSiegeBeat = save.CurrentSiegeBeat;
            session._lastCoinsPaid = save.LastCoinsPaid;
            session._state = save.State;

            if (save.State == GameState.Draft && save.Draft != null)
            {
                session._currentDraft = DraftSession.Restore(catalog, save.Draft);
            }
            else if ((save.State == GameState.Field || save.State == GameState.Siege || save.State == GameState.Result)
                && session._currentNode != null
                && session._deployedSquads.Count > 0)
            {
                session._lastBattleResult = BattleRunner.Run(catalog, session._currentNode, session._deployedSquads);
                if (save.State == GameState.Result)
                {
                    // Guarded by receipts, so coins are never paid twice.
                    session._progress.ApplyBattleResult(session._currentNode, session._lastBattleResult, catalog.Economy);
                    session._progress.InitializeIdleClockIfNeeded(catalog.Economy, clock.UtcNowSeconds);
                }
            }

            return session;
        }

        private void EnterResultAndGrantOnce()
        {
            _lastCoinsPaid = _progress.ApplyBattleResult(_currentNode, _lastBattleResult, _catalog.Economy);
            _progress.InitializeIdleClockIfNeeded(_catalog.Economy, _clock.UtcNowSeconds);
            _state = GameState.Result;
        }
    }
}
