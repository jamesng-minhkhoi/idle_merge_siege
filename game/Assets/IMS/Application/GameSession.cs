using System;
using System.Collections.Generic;
using System.Globalization;
using IMS.Domain;

namespace IMS.App
{
    public enum UnlockKind
    {
        Squad = 0,
        Pack,
        Rank
    }

    public sealed class UnlockNote
    {
        public string Id { get; }
        public int Level { get; }
        public string Grant { get; }
        public UnlockKind Kind { get; }
        public int Rank { get; }

        public UnlockNote(string id, int level, string grant, UnlockKind kind, int rank = 0)
        {
            Id = id;
            Level = level;
            Grant = grant;
            Kind = kind;
            Rank = rank;
        }
    }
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
        private SaveStore _saveStore;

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

        public GameSession(ContentCatalog catalog, IClock clock, ProgressState progress = null, SaveStore saveStore = null)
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
            _saveStore = saveStore;
            _tutorialState = new Dictionary<string, bool>(StringComparer.Ordinal);
            _state = GameState.Map;
            _selectedPacks = new List<Faction>();
            _unlockedSnapshot = new List<string>();
            _deployedSquads = new List<SquadInit>();
        }

        public void SetSaveStore(SaveStore saveStore)
        {
            _saveStore = saveStore;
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

        /// <summary>Puts the draft of this attempt back to its first state, so that a recorded solution can be shown.</summary>
        public SessionResult RestartDraft()
        {
            if (_state != GameState.Draft || _currentNode == null)
            {
                return SessionResult.Fail(_state, "Not in Draft.");
            }
            _unlockedSnapshot = UnlockRules.GetUnlockedUnits(_currentNode.Level);
            _currentDraft = new DraftSession(_catalog, _currentNode, _selectedPacks, _unlockedSnapshot);
            return SessionResult.Ok(_state);
        }

        public bool CanUndoRecruit
        {
            get { return _state == GameState.Draft && _currentDraft != null && _currentDraft.CanUndoRecruit; }
        }

        public bool UndoRecruit()
        {
            if (!CanUndoRecruit) return false;
            _currentDraft = _currentDraft.UndoRecruit();
            return true;
        }

        public DraftResult BuyOffer(int offerIndex, bool manual = true)
        {
            if (_state != GameState.Draft || _currentDraft == null)
            {
                return new DraftResult(DraftResultCode.ShopClosed, "Not in Draft state.");
            }
            return _currentDraft.Buy(offerIndex, rememberRecruit: manual);
        }

        public DraftResult RerollShop()
        {
            if (_state != GameState.Draft || _currentDraft == null)
            {
                return new DraftResult(DraftResultCode.ShopClosed, "Not in Draft state.");
            }
            return _currentDraft.Reroll();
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

            _combatRules = SaveData.QaV1CombatRules;
            _lastBattleResult = BattleRunner.Run(_catalog, _currentNode, _deployedSquads, ProfileFor(_combatRules));
            _currentFieldTick = 0;
            _currentSiegeBeat = 0;
            _lastCoinsPaid = 0;
            _currentDraft.ForgetRecruit();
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

        public LookBuyResult Buy(string id)
        {
            string unusedError;
            return Buy(id, _saveStore, out unusedError);
        }

        public LookBuyResult Buy(string id, SaveStore store, out string saveError)
        {
            saveError = null;
            int prevCoins = _progress.Coins;
            LookBuyResult result = Looks.Buy(_progress, _catalog.Economy, id);
            if (!result.Success)
            {
                return result;
            }

            if (store != null && !TrySaveNow(store, out saveError))
            {
                _progress.Coins = prevCoins;
                _progress.OwnedCosmetics.Remove(result.Id);
                return new LookBuyResult(LookBuyCode.SaveFailed, result.Id, 0, prevCoins);
            }

            return result;
        }

        public LookUseResult Use(string id, bool on)
        {
            string unusedError;
            return Use(id, on, _saveStore, out unusedError);
        }

        public LookUseResult Use(string id, bool on, SaveStore store, out string saveError)
        {
            saveError = null;
            bool wasActive = _progress.ActiveCosmetics.Contains(id ?? string.Empty);
            LookUseResult result = Looks.Use(_progress, _catalog.Economy, id, on);
            if (!result.Success)
            {
                return result;
            }

            if (store != null && !TrySaveNow(store, out saveError))
            {
                if (wasActive)
                {
                    _progress.ActiveCosmetics.Add(result.Id);
                }
                else
                {
                    _progress.ActiveCosmetics.Remove(result.Id);
                }
                return new LookUseResult(LookUseCode.SaveFailed, result.Id, wasActive);
            }

            return result;
        }

        public IReadOnlyList<UnlockNote> PendingUnlocks()
        {
            List<UnlockNote> open = GetOpenUnlocksOrdered(_catalog, _progress);
            var pending = new List<UnlockNote>();
            for (int i = 0; i < open.Count; i++)
            {
                if (!_progress.SeenUnlocks.Contains(open[i].Id))
                {
                    pending.Add(open[i]);
                }
            }
            return pending.AsReadOnly();
        }

        public bool MarkUnlockSeen(string id)
        {
            string unusedError;
            return MarkUnlockSeen(id, _saveStore, out unusedError);
        }

        public bool MarkUnlockSeen(string id, SaveStore store, out string saveError)
        {
            saveError = null;
            if (string.IsNullOrEmpty(id))
            {
                return false;
            }

            bool added = _progress.SeenUnlocks.Add(id);
            if (!added)
            {
                return true;
            }

            if (store != null && !TrySaveNow(store, out saveError))
            {
                _progress.SeenUnlocks.Remove(id);
                return false;
            }

            return true;
        }

        public static string MakeUnlockId(EconomyUnlockDef def)
        {
            return "L" + def.Level.ToString("D3", CultureInfo.InvariantCulture) + ":" + (def.Grant ?? string.Empty);
        }

        private static List<UnlockNote> GetOpenUnlocksOrdered(ContentCatalog catalog, ProgressState progress)
        {
            var result = new List<UnlockNote>();
            if (catalog == null || catalog.Economy == null || catalog.Economy.Unlocks == null)
            {
                return result;
            }

            int highestLevel = progress.GetHighestUnlockedLevel(catalog);
            IReadOnlyList<EconomyUnlockDef> unlocks = catalog.Economy.Unlocks;
            var indexed = new List<KeyValuePair<int, EconomyUnlockDef>>(unlocks.Count);
            for (int i = 0; i < unlocks.Count; i++)
            {
                EconomyUnlockDef def = unlocks[i];
                if (def != null && def.Level <= highestLevel)
                {
                    indexed.Add(new KeyValuePair<int, EconomyUnlockDef>(i, def));
                }
            }

            indexed.Sort((a, b) =>
            {
                int cmp = a.Value.Level.CompareTo(b.Value.Level);
                return cmp != 0 ? cmp : a.Key.CompareTo(b.Key);
            });

            for (int i = 0; i < indexed.Count; i++)
            {
                EconomyUnlockDef def = indexed[i].Value;
                int rank;
                UnlockKind kind = ClassifyUnlock(def.Grant, out rank);
                result.Add(new UnlockNote(MakeUnlockId(def), def.Level, def.Grant, kind, rank));
            }
            return result;
        }

        private static UnlockKind ClassifyUnlock(string grant, out int rank)
        {
            rank = 0;
            if (string.IsNullOrEmpty(grant))
            {
                return UnlockKind.Squad;
            }
            if (grant.IndexOf("pack", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return UnlockKind.Pack;
            }
            if (grant.Length >= 2 && (grant[0] == 'T' || grant[0] == 't') && char.IsDigit(grant[1]))
            {
                int end = 1;
                while (end < grant.Length && char.IsDigit(grant[end]))
                {
                    end++;
                }
                int parsed;
                if (int.TryParse(grant.Substring(1, end - 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out parsed))
                {
                    rank = parsed;
                    return UnlockKind.Rank;
                }
            }
            return UnlockKind.Squad;
        }

        private bool TrySaveNow(SaveStore store, out string error)
        {
            try
            {
                return store.TrySave(ToSaveData(), out error);
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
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
                CombatRules = _combatRules,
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

            progress.CleanCosmetics(catalog.Economy);
            if (save.Progress != null && !progress.SeenUnlocksInitialized)
            {
                List<UnlockNote> alreadyOpen = GetOpenUnlocksOrdered(catalog, progress);
                for (int i = 0; i < alreadyOpen.Count; i++)
                {
                    progress.SeenUnlocks.Add(alreadyOpen[i].Id);
                }
                progress.SeenUnlocksInitialized = true;
            }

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
            session._combatRules = save.CombatRules;

            if (save.State == GameState.Draft && save.Draft != null)
            {
                session._currentDraft = DraftSession.Restore(catalog, save.Draft);
            }
            else if ((save.State == GameState.Field || save.State == GameState.Siege || save.State == GameState.Result)
                && session._currentNode != null
                && session._deployedSquads.Count > 0)
            {
                // The saved battle replays under the rules it started with.
                session._lastBattleResult = BattleRunner.Run(catalog, session._currentNode, session._deployedSquads,
                    ProfileFor(session._combatRules));
                if (save.State == GameState.Result)
                {
                    // Guarded by receipts, so coins are never paid twice.
                    session._progress.ApplyBattleResult(session._currentNode, session._lastBattleResult, catalog.Economy);
                    session._progress.InitializeIdleClockIfNeeded(catalog.Economy, clock.UtcNowSeconds);
                }
            }

            return session;
        }

        private int _combatRules;

        private static CombatProfile ProfileFor(int rules)
        {
            return rules == SaveData.LegacyCombatRules ? CombatProfile.Legacy : CombatProfile.QaV1;
        }

        private void EnterResultAndGrantOnce()
        {
            _lastCoinsPaid = _progress.ApplyBattleResult(_currentNode, _lastBattleResult, _catalog.Economy);
            _progress.InitializeIdleClockIfNeeded(_catalog.Economy, _clock.UtcNowSeconds);
            _state = GameState.Result;
        }
    }
}
