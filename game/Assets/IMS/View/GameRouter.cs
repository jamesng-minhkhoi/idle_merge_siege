using System;
using System.Collections.Generic;
using IMS.App;
using IMS.Domain;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace IMS.View
{
    public sealed class GameRouter : IUiHost
    {
        public const float SolutionStepSeconds = 0.55f;
        private const string KeyHelpOfferedPrefix = "help_offered:";

        private struct PageEntry
        {
            public UiPage Page;
            public string Arg;
        }

        private static readonly Color32 TableBackdrop = new Color32(0x53, 0x3A, 0x26, 0xFF);
        private static readonly Color32 ClothBackdrop = new Color32(0x2E, 0x40, 0x42, 0xFF);
        private static readonly Color32 TentBackdrop = new Color32(0x6B, 0x55, 0x3A, 0xFF);

        private readonly Transform _parent;
        private readonly BoardView3D _board;
        private readonly Localization _loc;
        private readonly UiKit _kit;
        private readonly SettingsStore _settings;
        private readonly GuideController _guide;
        private readonly SolutionBook _solutions;
        private readonly Func<GameSession> _getSession;
        private readonly Action _save;

        private readonly Canvas _canvas;
        private readonly CanvasScaler _scaler;
        private readonly RectTransform _canvasRect;
        private readonly Image _safeBackdrop;
        private readonly RectTransform _safeAreaRect;
        private readonly BoardInputSurface _inputSurface;
        private readonly BoardInputController _boardInput;
        private readonly UnitBars _unitBars;
        private readonly WorldLabelsOverlay _worldLabels;
        private readonly BattlePlaybackController _playback;

        // Base screens (one active per session state)
        private readonly MapScreen _mapScreen;
        private readonly ScoutScreen _scoutScreen;
        private readonly DraftHud _draftHud;
        private readonly BattleHud _battleHud;
        private readonly ResultScreen _resultScreen;

        // Overlay pages (small stack above base screen)
        private readonly PauseScreen _pauseScreen;
        private readonly LeaveScreen _leaveScreen;
        private readonly SettingsScreen _settingsScreen;
        private readonly LanguageScreen _languageScreen;
        private readonly BookScreen _bookScreen;
        private readonly BuyLookScreen _buyLookScreen;
        private readonly IdleClaimScreen _idleClaimScreen;
        private readonly UnlockScreen _unlockScreen;
        private readonly HelpOfferScreen _helpOfferScreen;
        private readonly List<PageEntry> _pageStack = new List<PageEntry>(8);

        // Tutorial hand overlay (bit_hand)
        private readonly RectTransform _handOverlay;
        private readonly RectTransform _handRect;
        private readonly Image _handImage;

        // Targeting trial: one schematic card per level on L1-L3
        private readonly TargetingDemoCard _targetingDemo;
        public TargetingDemoCard TargetingDemo { get { return _targetingDemo; } }

        // Solution playback state
        private List<SolutionMove> _solutionMoves;
        private int _solutionIndex;
        private float _solutionStepTimer;
        private bool _playingSolution;

        // Pending post-unlock navigation action from Result
        private Action _afterUnlocks;

        // Runtime state
        private string _draftErrorTipKey = string.Empty;
        private string _mapBanner = string.Empty;
        private float _handAnimTime;
        private Rect? _safeAreaOverride;
        private Rect _lastAppliedSafeArea;
        private Vector2Int _lastScreenSize;
        private GameState _lastVisualState = (GameState)(-1);
        private bool _lossRecordedForCurrentResult;
        private int _lastSealPunchCount;

        // IUiHost
        public GameSession Session { get { return _getSession(); } }
        public SettingsStore Settings { get { return _settings; } }
        public bool ReducedMotion { get { return _settings != null && _settings.ReducedMotion; } }

        // Public surface for tests, boot and tour
        public Canvas Canvas { get { return _canvas; } }
        public BoardInputController BoardInput { get { return _boardInput; } }
        public BoardInputSurface InputSurface { get { return _inputSurface; } }
        public BattlePlaybackController Playback { get { return _playback; } }
        public GuideController Guide { get { return _guide; } }
        public WorldLabelsOverlay WorldLabels { get { return _worldLabels; } }
        public UnitBars UnitBars { get { return _unitBars; } }
        public DraftHud DraftHud { get { return _draftHud; } }
        public ScoutScreen ScoutScreen { get { return _scoutScreen; } }
        public BattleHud BattleHud { get { return _battleHud; } }
        public Localization Localization { get { return _loc; } }
        public UiKit Kit { get { return _kit; } }
        public Button UnlockWelcomeButton { get { return _unlockScreen.WelcomeButton.Button; } }
        public UiPage TopPage { get { return _pageStack.Count > 0 ? _pageStack[_pageStack.Count - 1].Page : UiPage.None; } }
        public bool IsPauseOpen { get { return IsPageOnStack(UiPage.Pause); } }
        public bool IsSettingsOpen { get { return IsPageOnStack(UiPage.Settings); } }
        public bool IsPlayingSolution { get { return _playingSolution; } }

        // Direct test/tour button accessors
        public Button ScoutStartButton { get { return _scoutScreen.MarchButton.Button; } }
        public Button DraftBattleButton { get { return _draftHud.FightButton.Button; } }
        public Button DraftShowMeButton { get { return _draftHud.ShowMeButton.Button; } }
        public Button ResultNextButton { get { return _resultScreen.NextButton.Button; } }
        public Button ResultRetryButton { get { return _resultScreen.RetryButton.Button; } }
        public Button ResultMapButton
        {
            get
            {
                GameSession s = _getSession();
                bool isLoss = s != null && s.LastBattleResult != null && s.LastBattleResult.Stars < 2;
                return isLoss ? _resultScreen.LossMapButton.Button : _resultScreen.MapButton.Button;
            }
        }
        public Button MapClaimButton { get { return _mapScreen.CollectButton.Button; } }
        public Button HelpOfferShowMeButton { get { return _helpOfferScreen.ShowMeButton.Button; } }
        public Button PauseResumeButton { get { return _pauseScreen.ResumeButton.Button; } }
        public Button PauseLeaveButton { get { return _pauseScreen.LeaveButton.Button; } }
        public Button PauseSettingsButton { get { return _pauseScreen.SettingsButton.Button; } }
        public Button SettingsCloseButton { get { return _settingsScreen.CloseButton.Button; } }

        public Button GetOfferButton(int index)
        {
            return _draftHud.GetOfferButton(index).Button;
        }

        public Button GetScoutPackButton(int index)
        {
            switch (index)
            {
                case 0: return _scoutScreen.EmberPackButton.Button;
                case 1: return _scoutScreen.GrovePackButton.Button;
                default: return _scoutScreen.FrostPackButton.Button;
            }
        }

        public GameRouter(
            Transform parent,
            BoardView3D board,
            Localization loc,
            SettingsStore settings,
            GuideController guide,
            Func<GameSession> getSession,
            Action save,
            Func<WorldLabelsOverlay, BattlePlaybackController> createPlayback = null)
        {
            _parent = parent;
            _board = board;
            _loc = loc ?? new Localization(settings);
            _kit = new UiKit(_loc);
            _settings = settings;
            _guide = guide;
            _solutions = LoadSolutions();
            _getSession = getSession;
            _save = save;

            EnsureEventSystem();

            // Canvas in Screen Space - Camera mode so camera RenderTexture captures everything.
            var canvasGo = new GameObject("RootCanvas");
            canvasGo.transform.SetParent(_parent, false);
            _canvas = canvasGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceCamera;
            _canvas.worldCamera = _board.Camera;
            _canvas.planeDistance = 2f;
            // Draw above the transparent FxSoft pass, including braziers and gate light.
            _canvas.sortingOrder = 100;

            _scaler = canvasGo.AddComponent<CanvasScaler>();
            _scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            _scaler.referenceResolution = new Vector2(UiKit.W, UiKit.H);
            _scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            canvasGo.AddComponent<GraphicRaycaster>();
            _canvasRect = (RectTransform)canvasGo.transform;

            // Backdrop fills notch/letterbox area only behind opaque full screens.
            RectTransform backdropRt = UiKit.Rect("SafeBackdrop", _canvasRect);
            UiKit.Stretch(backdropRt);
            _safeBackdrop = backdropRt.gameObject.AddComponent<Image>();
            _safeBackdrop.color = TableBackdrop;
            _safeBackdrop.raycastTarget = false;
            _safeBackdrop.enabled = false;

            _safeAreaRect = UiKit.Rect("SafeArea", _canvasRect);
            ApplySafeArea(force: true);

            // Layer 0: board input surface behind buttons
            RectTransform inputRt = UiKit.Rect("BoardInputSurface", _safeAreaRect);
            UiKit.Stretch(inputRt);
            Image inputImg = inputRt.gameObject.AddComponent<Image>();
            inputImg.color = new Color(0f, 0f, 0f, 0f);
            inputImg.raycastTarget = true;
            _inputSurface = inputRt.gameObject.AddComponent<BoardInputSurface>();

            _boardInput = new BoardInputController(
                _board,
                _getSession,
                IsBoardInputBlocked,
                () => _canvas != null ? _canvas.scaleFactor : 1f,
                OnDraftMoveCompleted,
                () => _guide.ResetIdleAndRefusals());
            _inputSurface.Init(_boardInput);

            // Layer 1: pooled world-anchored health bars + floaters / hold-inspect tooltip
            _unitBars = new UnitBars(_safeAreaRect);
            _worldLabels = new WorldLabelsOverlay(_safeAreaRect);
            _playback = createPlayback != null ? createPlayback(_worldLabels) : null;

            // Layer 2: base screens
            _mapScreen = new MapScreen(_kit, this, _safeAreaRect);
            _scoutScreen = new ScoutScreen(_kit, this, _safeAreaRect);
            _draftHud = new DraftHud(_kit, this, _safeAreaRect);
            _battleHud = new BattleHud(_kit, this, _safeAreaRect);
            _resultScreen = new ResultScreen(_kit, this, _safeAreaRect);

            _draftHud.BuyOffer = OnBuyOfferClicked;
            _draftHud.UndoRecruit = OnUndoRecruit;
            _draftHud.Reroll = OnRerollClicked;
            _draftHud.Fight = OnStartBattleClicked;
            _draftHud.Pause = OpenPause;
            _draftHud.ShowMe = OnDraftShowMeClicked;

            _battleHud.Pause = OpenPause;
            _battleHud.ToggleSpeed = OnToggleSpeedClicked;

            _resultScreen.Next = OnResultNextClicked;
            _resultScreen.Again = OnResultRetryClicked;
            _resultScreen.Retry = OnResultRetryClicked;
            _resultScreen.Map = OnResultMapClicked;

            // Tutorial rims and notes lie under the hand.
            _ftue = new FtueOverlay(_kit, _safeAreaRect);

            // Layer 3: tutorial pointing hand (bit_hand)
            _handOverlay = UiKit.Rect("HandOverlay", _safeAreaRect);
            UiKit.Stretch(_handOverlay);
            _handRect = UiKit.Rect("Hand", _handOverlay);
            _handRect.anchorMin = new Vector2(0.5f, 0.5f);
            _handRect.anchorMax = new Vector2(0.5f, 0.5f);
            // The actual fingertip of the aspect-fitted bit_hand sprite is here.
            _handRect.pivot = new Vector2(0.357f, 0.92f);
            _handRect.sizeDelta = new Vector2(48f, 48f);
            _handImage = _handRect.gameObject.AddComponent<Image>();
            Sprite handSprite = Resources.Load<Sprite>("UI/bit_hand");
            _handImage.sprite = handSprite;
            _handImage.enabled = handSprite != null;
            _handImage.preserveAspect = true;
            _handImage.raycastTarget = false;
            _handOverlay.gameObject.SetActive(false);

            _targetingDemo = new TargetingDemoCard(_kit, _safeAreaRect, DismissTargetingDemo);

            // Layer 4: overlay pages
            _pauseScreen = new PauseScreen(_kit, this, _safeAreaRect);
            _leaveScreen = new LeaveScreen(_kit, this, _safeAreaRect);
            _settingsScreen = new SettingsScreen(_kit, this, _safeAreaRect);
            _languageScreen = new LanguageScreen(_kit, this, _safeAreaRect);
            _bookScreen = new BookScreen(_kit, this, _safeAreaRect);
            _buyLookScreen = new BuyLookScreen(_kit, this, _safeAreaRect);
            _idleClaimScreen = new IdleClaimScreen(_kit, this, _safeAreaRect);
            _unlockScreen = new UnlockScreen(_kit, this, _safeAreaRect);
            _helpOfferScreen = new HelpOfferScreen(_kit, this, _safeAreaRect);

            _unitInfo = new UnitInfoCard(_kit, _safeAreaRect, _getSession,
                () => !_playingSolution && !_boardInput.IsDragging);
            _unitInfo.Opened = MarkInfoHintSeen;
            _unitInfo.Band = InfoBand;
            _scoutScreen.Info = _unitInfo;
            _draftHud.Info = _unitInfo;
            _bookScreen.Info = _unitInfo;

            _pauseScreen.Resume = Back;
            _leaveScreen.Leave = OnLeaveConfirmed;
            _settingsScreen.ReplayTutorial = () =>
            {
                // SettingsScreen has just removed every "ftue." flag; this one lets won forts teach again.
                GameSession replaying = _getSession();
                if (replaying != null) replaying.TutorialState[FtueGuide.KeyReplay] = true;
                _guide.ResetIdleAndRefusals();
            };
            _helpOfferScreen.ShowMe = OnHelpOfferShowMe;

            HideAllScreensAndPages();
            ApplySafeArea(force: true);

            _loc.Changed += OnLanguageChanged;
        }

        public void Dispose()
        {
            if (_loc != null)
            {
                _loc.Changed -= OnLanguageChanged;
            }
            if (_kit != null)
            {
                _kit.Dispose();
            }
            if (_canvas != null)
            {
                UnityEngine.Object.Destroy(_canvas.gameObject);
            }
        }

        public void Save()
        {
            _save?.Invoke();
        }

        public void Refresh()
        {
            RefreshAll();
        }

        public void SetMapBanner(string banner)
        {
            _mapBanner = banner ?? string.Empty;
        }

        public void SetSafeAreaOverride(Rect? normalizedRect)
        {
            _safeAreaOverride = normalizedRect;
            ApplySafeArea(force: true);
        }

        public void ForceRebuildForRender(int width, int height)
        {
            ApplySafeArea(force: true);
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(_safeAreaRect);
            GameSession session = _getSession();
            UpdateWorldOverlays(session);
            UpdateBattleSealRing(session);
            UpdateHand(0f, session);
            Canvas.ForceUpdateCanvases();
        }

        public UnitInfoCard UnitInfoView { get { return _unitInfo; } }

        private UnitInfoCard _unitInfo;
        private const string KeyInfoHintSeen = "ftue.unitinfo.hint";
        private bool _infoHintShown;
        private readonly object _boardPreview = new object();

        private readonly FtueOverlay _ftue;
        private FtueStep _ftueStep;
        private string _scoutNoteFlag;
        private bool _rerollFresh;
        public FtueOverlay Ftue { get { return _ftue; } }

        private void SyncRuleCard(GameSession session)
        {
            int rule = _pageStack.Count == 0 && !_playingSolution && !_unitInfo.IsOpen ? TargetingDemoCard.NextRule(session) : 0;
            if (rule == 0)
            {
                _targetingDemo.Hide();
                return;
            }
            // Keep the rule card in the existing fort band below the header. The player-board
            // info band extends across the enemy row, so bottom-aligning there hides the enemy troops.
            const float top = 56f;
            bool comingUp = !_targetingDemo.IsVisible;
            _targetingDemo.Show(rule, top);
            // The draft may have changed since the HUD was last drawn; Fight and the offers must match it under the card.
            if (comingUp) _draftHud.Refresh();

            // The card can come up between two HUD refreshes, so the other guides step aside here, in the same frame.
            _ftueStep = null;
            _draftHud.SetTip(string.Empty);
            _draftHud.SetTipBadge(0);
            _ftue.Clear();
            _handOverlay.gameObject.SetActive(false);
        }

        // Map and scout notes; the draft has its own strip.
        private void UpdateFtueNotes(GameSession session)
        {
            if (session.State != GameState.Draft) _ftue.Clear();
            if (_pageStack.Count > 0 || _unitInfo.IsOpen) { _ftue.Clear(); return; }

            if (session.State == GameState.Scout)
            {
                NodeDef node = session.CurrentNode;
                if (!FtueGuide.Teaches(session, node)) return;
                string key = null, flag = null;
                if (node.Level == 8) { key = "ftue.scout"; flag = FtueGuide.KeyScout; }
                else if (node.Level == 11 && node.PackLimit >= 2) { key = "ftue.two_packs"; flag = FtueGuide.KeyPacks; }
                if (key == null || FtueGuide.Seen(session, flag)) return;
                _scoutNoteFlag = flag;
                _ftue.ShowNote(key, _safeAreaRect.rect.height - 216f);
            }
            else if (session.State == GameState.Map && ClaimIsWaiting(session))
            {
                RectTransform collect = (RectTransform)_mapScreen.CollectButton.transform;
                var corners = new Vector3[4];
                collect.GetWorldCorners(corners);
                float buttonTop = _ftue.Root.InverseTransformPoint(corners[1]).y;
                _ftue.ShowNote("ftue.claim", _ftue.Root.rect.yMax - buttonTop - 48f);
                _ftue.ShowRim(0, collect);
            }
        }

        private bool ClaimIsWaiting(GameSession session)
        {
            if (FtueGuide.Seen(session, FtueGuide.KeyClaim) || session.Progress.GetBestStars("L003") < 2) return false;
            if (session.Progress.GetBestStars("L004") >= 2 && !FtueGuide.Seen(session, FtueGuide.KeyReplay)) return false;
            UiButton collect = _mapScreen.CollectButton;
            return collect != null && collect.Button.isActiveAndEnabled && collect.Button.interactable
                && IdleClaimScreen.Preview(session, IdleClaimScreen.Rate(session), out _) > 0;
        }

        private void ShowDraftRims(GameSession session)
        {
            FtueStep step = _ftueStep;
            if (step == null) return;
            switch (step.Target)
            {
                case FtueTarget.Move:
                    ShowCellRim(0, step.From);
                    ShowCellRim(1, step.To);
                    break;
                case FtueTarget.Recruit:
                    _ftue.ShowRim(0, _draftHud.GetOfferRect(0));
                    _ftue.ShowRim(1, _draftHud.CreditsPillRect);
                    break;
                case FtueTarget.Battle:
                    _ftue.ShowRim(0, (RectTransform)_draftHud.FightButton.transform);
                    break;
                case FtueTarget.Reroll:
                    _ftue.ShowRim(0, (RectTransform)_draftHud.RerollButton.transform);
                    break;
            }
        }

        private void ShowCellRim(int index, CellRef cell)
        {
            Camera cam = _board.Camera;
            if (cam == null) return;
            Vector2 local;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_ftue.Root,
                cam.WorldToScreenPoint(_board.GetPlayerCellPosition(cell) + Vector3.up * 0.4f), Canvas.worldCamera, out local);
            _ftue.ShowRim(index, local, new Vector2(54f, 52f));
        }

        private void CloseUnitInfo()
        {
            HoldInspect.CancelAll();
            _unitInfo.Close();
        }

        // Scout: between the enemy grid and the pack row. Draft and combat: over the fort, above the player's board.
        private Vector2? InfoBand()
        {
            GameSession session = _getSession();
            if (session == null || _pageStack.Count > 0) return null;
            float height = _safeAreaRect.rect.height;
            if (session.State == GameState.Scout)
            {
                // The same numbers ScoutScreen lays out with: header shift, grid bottom, pack row from the bottom.
                float shift = Mathf.Clamp(720f - height, 0f, 126f);
                return new Vector2(350f - shift, height - 172f);
            }
            if (!ShouldShowBoard(session.State, TopPage) || _board.Camera == null) return null;
            float highest = float.MinValue;
            for (int i = 0; i < BoardGeometry.BoardSlotCount; i++)
            {
                Vector3 cell = _board.GetPlayerCellPosition(CellRef.Board(i));
                highest = Mathf.Max(highest, _board.Camera.WorldToScreenPoint(cell).y);
            }
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_safeAreaRect, new Vector2(0f, highest), Canvas.worldCamera, out Vector2 local);
            // 48: head room for the troops standing on the back row.
            return new Vector2(56f, Mathf.Max(240f, _safeAreaRect.rect.yMax - local.y - 48f));
        }

        private void MarkInfoHintSeen()
        {
            GameSession session = _getSession();
            if (session == null || session.TutorialState.ContainsKey(KeyInfoHintSeen)) return;
            session.TutorialState[KeyInfoHintSeen] = true;
            _save?.Invoke();
        }

        // A held troop on the field: the card follows the hold and its health.
        private void SyncBoardInfo(GameSession session)
        {
            int? id = _boardInput.InspectedUnitId;
            UnitInfo? info = null;
            if (id.HasValue && session != null && ShouldShowBoard(session.State, TopPage))
            {
                info = BoardUnitInfo(session, id.Value);
            }
            if (!info.HasValue)
            {
                _unitInfo.EndPreview(_boardPreview);
            }
            else if (Equals(_unitInfo.Owner, _boardPreview) && _unitInfo.Shown.UnitId == info.Value.UnitId)
            {
                _unitInfo.Update(info.Value);
            }
            else
            {
                _unitInfo.Preview(info.Value, _boardInput.DownScreenPos, _boardPreview);
            }
        }

        private UnitInfo? BoardUnitInfo(GameSession session, int id)
        {
            if (session.State == GameState.Draft && session.CurrentNode != null && session.CurrentDraft != null)
            {
                int enemy = id - FieldSim.EnemyIdStart;
                if (enemy >= 0 && enemy < session.CurrentNode.Enemies.Count)
                {
                    EnemySpawnDef e = session.CurrentNode.Enemies[enemy];
                    return UnitInfo.Unit(e.UnitId, e.Tier);
                }
                foreach (DraftSquad s in session.CurrentDraft.Squads)
                {
                    if (s.Id != id) continue;
                    UnitDef u = session.Catalog.GetUnit(s.UnitId);
                    TierDef t = session.Catalog.GetTier(s.Tier);
                    int maxHp = u != null && t != null ? FixedMath.SquadHp(u, t) : s.Hp;
                    return UnitInfo.Unit(s.UnitId, s.Tier, s.Hp, maxHp);
                }
                return null;
            }
            if ((session.State == GameState.Field || session.State == GameState.Siege) && _playback != null
                && _playback.Units.TryGetValue(id, out VisualCombatantState state) && state.Alive && state.Unit != null)
            {
                return UnitInfo.Unit(state.Unit.Id, state.Tier, state.Hp, state.MaxHp, state.Shield);
            }
            return null;
        }

        public void Open(UiPage page, string arg = null)
        {
            if (page == UiPage.None)
            {
                return;
            }
            CloseUnitInfo();
            if (page == UiPage.IdleClaim && _getSession() != null)
            {
                _getSession().TutorialState[FtueGuide.KeyClaim] = true;
                _save?.Invoke();
            }

            if (page == UiPage.Pause || page == UiPage.Settings || page == UiPage.Leave || page == UiPage.HelpOffer)
            {
                _boardInput.ClearSelection();
                RestoreBattleHighlightsIfNeeded();
                AudioService.Instance?.PlaySfx(SfxCue.S12_ClothOpen);
            }

            // A modal return must preserve the tab chosen inside the book.
            if (page == UiPage.Book || page == UiPage.Looks)
            {
                bool looks = page == UiPage.Looks || string.Equals(arg, "looks", StringComparison.OrdinalIgnoreCase);
                _bookScreen.SetTab(looks ? BookScreen.BookTab.Looks : BookScreen.BookTab.Troops);
                arg = null;
            }

            // Avoid pushing duplicate consecutive entries of the same page.
            if (_pageStack.Count > 0 && _pageStack[_pageStack.Count - 1].Page == page)
            {
                _pageStack[_pageStack.Count - 1] = new PageEntry { Page = page, Arg = arg };
            }
            else
            {
                _pageStack.Add(new PageEntry { Page = page, Arg = arg });
            }

            SyncPageAndBoardVisibility(_getSession());
        }

        public void Back()
        {
            if (_pageStack.Count == 0)
            {
                return;
            }

            CloseUnitInfo();
            PageEntry closed = _pageStack[_pageStack.Count - 1];
            _pageStack.RemoveAt(_pageStack.Count - 1);
            AudioService.Instance?.PlaySfx(SfxCue.S09_Press);

            if (closed.Page == UiPage.Unlock && _afterUnlocks != null)
            {
                GameSession session = _getSession();
                bool closedByWelcome = session != null && (string.IsNullOrEmpty(closed.Arg) || !IsUnlockStillPending(session, closed.Arg));
                if (closedByWelcome)
                {
                    IReadOnlyList<UnlockNote> remaining = session.PendingUnlocks();
                    if (remaining.Count > 0)
                    {
                        _pageStack.Add(new PageEntry { Page = UiPage.Unlock, Arg = remaining[0].Id });
                        SyncPageAndBoardVisibility(session);
                        return;
                    }
                    Action nextAction = _afterUnlocks;
                    _afterUnlocks = null;
                    SyncPageAndBoardVisibility(session);
                    nextAction.Invoke();
                    return;
                }
                _afterUnlocks = null;
            }

            SyncPageAndBoardVisibility(_getSession());
        }

        public void CloseAll()
        {
            _pageStack.Clear();
            _afterUnlocks = null;
            SyncPageAndBoardVisibility(_getSession());
        }

        public void OpenPause()
        {
            if (!IsPageOnStack(UiPage.Pause))
            {
                Open(UiPage.Pause);
            }
        }

        public void ClosePause()
        {
            RemovePages(UiPage.Leave);
            RemovePages(UiPage.Pause);
            SyncPageAndBoardVisibility(_getSession());
        }

        public void OpenSettings()
        {
            if (!IsPageOnStack(UiPage.Settings))
            {
                Open(UiPage.Settings);
            }
        }

        public void CloseSettings()
        {
            RemovePages(UiPage.Language);
            RemovePages(UiPage.Settings);
            SyncPageAndBoardVisibility(_getSession());
        }

        public void HandleBackButton()
        {
            if (_unitInfo.IsOpen)
            {
                CloseUnitInfo();
                return;
            }

            if (_pageStack.Count > 0)
            {
                Back();
                return;
            }

            GameSession session = _getSession();
            if (session == null)
            {
                return;
            }

            switch (session.State)
            {
                case GameState.Map:
                    break;
                case GameState.Scout:
                    session.ReturnToMap();
                    _save?.Invoke();
                    RefreshAll();
                    break;
                case GameState.Draft:
                case GameState.Field:
                case GameState.Siege:
                    _save?.Invoke();
                    OpenPause();
                    break;
                case GameState.Result:
                    OnResultMapClicked();
                    break;
            }
        }

        public void RefreshAll()
        {
            GameSession session = _getSession();
            if (session == null)
            {
                return;
            }
            _board.ApplyLooks(session.Progress);

            GameState state = session.State;
            bool stateChanged = state != _lastVisualState;
            _lastVisualState = state;
            // A card never outlives the moment (or the language) it was read in.
            if (stateChanged)
            {
                CloseUnitInfo();
            }

            _mapScreen.Show(state == GameState.Map);
            _scoutScreen.Show(state == GameState.Scout);
            _battleHud.Show(state == GameState.Field || state == GameState.Siege);
            _resultScreen.Show(state == GameState.Result);

            // Crossfade music by state (never restarts on overlay or same track).
            if (state == GameState.Map)
            {
                AudioService.Instance?.SetMusicTrack(MusicTrack.Hub);
            }
            else if (state == GameState.Scout || state == GameState.Draft || state == GameState.Field)
            {
                AudioService.Instance?.SetMusicTrack(MusicTrack.Field);
            }
            else if (state == GameState.Siege)
            {
                AudioService.Instance?.SetMusicTrack(MusicTrack.Siege);
            }

            if (state != GameState.Field && state != GameState.Siege)
            {
                _playback?.Stop();
            }
            if (state != GameState.Draft)
            {
                StopSolutionPlayback();
                _boardInput.ClearSelection();
                _handOverlay.gameObject.SetActive(false);
                _draftErrorTipKey = string.Empty;
            }
            if (state != GameState.Result)
            {
                _lossRecordedForCurrentResult = false;
            }

            switch (state)
            {
                case GameState.Map:
                    _board.ClearUnits();
                    _board.HideFort();
                    _unitBars.Clear();
                    _worldLabels.ClearLabels();
                    _worldLabels.ClearFloaters();
                    _mapScreen.Refresh();
                    break;

                case GameState.Scout:
                    _board.ClearUnits();
                    _board.HideFort();
                    _unitBars.Clear();
                    _worldLabels.ClearLabels();
                    _worldLabels.ClearFloaters();
                    _scoutScreen.Refresh();
                    break;

                case GameState.Draft:
                    if (stateChanged)
                    {
                        _draftErrorTipKey = string.Empty;
                        _guide.ResetIdleAndRefusals();
                        _rerollFresh = false;
                        if (_scoutNoteFlag != null)
                        {
                            session.TutorialState[_scoutNoteFlag] = true;
                            _scoutNoteFlag = null;
                            _save?.Invoke();
                        }
                    }
                    SyncDraftVisuals(session);
                    RefreshDraftHud(session);
                    break;

                case GameState.Field:
                case GameState.Siege:
                    if (_playback != null && (stateChanged || !_playback.IsActive))
                    {
                        _playback.BeginFromSession(session);
                    }
                    if (_playback != null)
                    {
                        _battleHud.SetSpeed(_playback.Speed);
                        _lastSealPunchCount = _playback.SealPunchCount;
                    }
                    _battleHud.Refresh();
                    UpdateBattleSealRing(session);
                    break;

                case GameState.Result:
                    if (_playback != null)
                    {
                        _playback.ShowResultScene(session);
                    }
                    _unitBars.Clear();
                    _worldLabels.ClearLabels();
                    _worldLabels.ClearFloaters();
                    _resultScreen.Refresh();
                    if (!_lossRecordedForCurrentResult && session.CurrentNode != null && session.LastBattleResult != null)
                    {
                        _lossRecordedForCurrentResult = true;
                        if (session.LastBattleResult.Stars < 2)
                        {
                            _guide.RecordLoss(session, session.CurrentNode.Id);
                            _save?.Invoke();
                            AudioService.Instance?.PlayLossSting();

                            string nodeId = session.CurrentNode.Id;
                            if (_guide.GetLossCount(session, nodeId) >= GuideController.LossHelpThreshold && !IsHelpOffered(session, nodeId))
                            {
                                session.TutorialState[KeyHelpOfferedPrefix + nodeId] = true;
                                _save?.Invoke();
                                Open(UiPage.HelpOffer);
                            }
                        }
                        else
                        {
                            AudioService.Instance?.PlayWinSting();
                            if (session.LastBattleResult.Stars >= 1)
                            {
                                AudioService.Instance?.PlaySfx(SfxCue.S14_Star, Mathf.Clamp(session.LastBattleResult.Stars - 1, 0, 2));
                            }
                            if (session.LastCoinsPaid > 0)
                            {
                                AudioService.Instance?.PlaySfx(SfxCue.S07_Coins);
                            }
                        }
                    }
                    break;
            }

            SyncPageAndBoardVisibility(session);
            UpdateWorldOverlays(session);
        }

        public void Tick(float dt)
        {
            ApplySafeArea(force: false);

            GameSession session = _getSession();
            if (session == null)
            {
                return;
            }
            _board.ApplyLooks(session.Progress);

            bool modalOpen = _pageStack.Count > 0;
            bool showBoard = ShouldShowBoard(session.State, TopPage);

            if (!modalOpen && !_playingSolution && !_unitInfo.IsPinned)
            {
                _boardInput.TickHold(dt);
            }

            // Tick active base screen
            switch (session.State)
            {
                case GameState.Map:
                    _mapScreen.Tick(dt);
                    break;
                case GameState.Scout:
                    _scoutScreen.Tick(dt);
                    break;
                case GameState.Draft:
                    _draftHud.Tick(dt);
                    if (!modalOpen && !_unitInfo.IsOpen)
                    {
                        if (_playingSolution)
                        {
                            _solutionStepTimer += dt;
                            if (_solutionStepTimer >= SolutionStepSeconds)
                            {
                                _solutionStepTimer -= SolutionStepSeconds;
                                ExecuteNextSolutionMove(session);
                            }
                            UpdateHand(dt, session);
                        }
                        else
                        {
                            _guide.TickIdle(dt);
                            _draftHud.SetShowMeAvailable(_guide.IsShowMeAvailable(session));
                            UpdateHand(dt, session);
                        }
                    }
                    else if (_handOverlay.gameObject.activeSelf)
                    {
                        _handOverlay.gameObject.SetActive(false);
                    }
                    break;
                case GameState.Field:
                case GameState.Siege:
                    if (_playback != null)
                    {
                        _playback.Tick(
                            dt,
                            session,
                            modalOpen,
                            ReducedMotion,
                            _save,
                            RefreshAll);
                    }
                    _draftHud.TickExit(dt);
                    _battleHud.Tick(dt);
                    UpdateBattleSealRing(session);
                    break;
                case GameState.Result:
                    _resultScreen.Tick(dt);
                    break;
            }

            bool ruleCardWasUp = _targetingDemo.IsVisible;
            SyncRuleCard(session);
            // Put away for another card or page: the guide it replaced comes back.
            if (ruleCardWasUp && !_targetingDemo.IsVisible && _pageStack.Count == 0
                && session != null && session.State == GameState.Draft)
            {
                RefreshDraftHud(session);
            }
            UpdateFtueNotes(session);

            // Tick top overlay page
            UiScreen topScreen = GetPageScreen(TopPage);
            if (topScreen != null && topScreen.IsOpen)
            {
                topScreen.Tick(dt);
            }

            if (showBoard)
            {
                _board.TickAnimations(dt, ReducedMotion);
                _worldLabels.TickFloaters(_board.Camera, dt, ReducedMotion);
                UpdateWorldOverlays(session);
            }
        }

        public void ForceFinishCurrentBattleInstant()
        {
            GameSession session = _getSession();
            if (session == null || _playback == null)
            {
                return;
            }
            int safety = 0;
            while ((session.State == GameState.Field || session.State == GameState.Siege) && safety++ < 200)
            {
                if (!_playback.IsActive)
                {
                    _playback.BeginFromSession(session);
                }
                _playback.StepOne(session, true, _save, RefreshAll);
            }
        }

        private bool IsBoardInputBlocked()
        {
            return _pageStack.Count > 0 || _playingSolution
                || HoldInspect.Busy || (_unitInfo != null && _unitInfo.IsPinned);
        }

        private bool IsPageOnStack(UiPage page)
        {
            for (int i = 0; i < _pageStack.Count; i++)
            {
                if (_pageStack[i].Page == page)
                {
                    return true;
                }
            }
            return false;
        }

        private void RemovePages(UiPage page)
        {
            for (int i = _pageStack.Count - 1; i >= 0; i--)
            {
                if (_pageStack[i].Page == page)
                {
                    _pageStack.RemoveAt(i);
                }
            }
        }

        private void HideAllScreensAndPages()
        {
            _mapScreen.Show(false);
            _scoutScreen.Show(false);
            _draftHud.Show(false);
            _battleHud.Show(false);
            _resultScreen.Show(false);

            _pauseScreen.Show(false);
            _leaveScreen.Show(false);
            _settingsScreen.Show(false);
            _languageScreen.Show(false);
            _bookScreen.Show(false);
            _buyLookScreen.Show(false);
            _idleClaimScreen.Show(false);
            _unlockScreen.Show(false);
            _helpOfferScreen.Show(false);
        }

        private UiScreen GetPageScreen(UiPage page)
        {
            switch (page)
            {
                case UiPage.Pause: return _pauseScreen;
                case UiPage.Leave: return _leaveScreen;
                case UiPage.Settings: return _settingsScreen;
                case UiPage.Language: return _languageScreen;
                case UiPage.Book:
                case UiPage.Looks: return _bookScreen;
                case UiPage.BuyLook: return _buyLookScreen;
                case UiPage.IdleClaim: return _idleClaimScreen;
                case UiPage.Unlock: return _unlockScreen;
                case UiPage.HelpOffer: return _helpOfferScreen;
                default: return null;
            }
        }

        private void SyncPageAndBoardVisibility(GameSession session)
        {
            PageEntry top = _pageStack.Count > 0 ? _pageStack[_pageStack.Count - 1] : default(PageEntry);

            _pauseScreen.Show(top.Page == UiPage.Pause);
            _leaveScreen.Show(top.Page == UiPage.Leave);
            _settingsScreen.Show(top.Page == UiPage.Settings);
            _languageScreen.Show(top.Page == UiPage.Language);
            _bookScreen.Show(top.Page == UiPage.Book || top.Page == UiPage.Looks);
            _buyLookScreen.Show(top.Page == UiPage.BuyLook);
            _idleClaimScreen.Show(top.Page == UiPage.IdleClaim);
            _unlockScreen.Show(top.Page == UiPage.Unlock);
            _helpOfferScreen.Show(top.Page == UiPage.HelpOffer);

            if (_pageStack.Count > 0 || session == null || session.State != GameState.Draft)
            {
                _ftue.Clear();
                _targetingDemo.Hide();
            }

            // A board card lies on the battlefield, not on the controls of the moment below it.
            GameState below = session != null ? session.State : GameState.Map;
            _draftHud.ShowForState(below == GameState.Draft && _pageStack.Count == 0,
                below == GameState.Field && _pageStack.Count == 0);
            _battleHud.Show((below == GameState.Field || below == GameState.Siege) && _pageStack.Count == 0);
            _resultScreen.Show(below == GameState.Result && _pageStack.Count == 0);

            UiScreen topScreen = GetPageScreen(top.Page);
            if (topScreen != null)
            {
                topScreen.Refresh(top.Arg);
            }

            GameState state = session != null ? session.State : GameState.Map;
            bool showBoard = ShouldShowBoard(state, top.Page);
            bool canTouchBoard = (state == GameState.Draft || state == GameState.Field || state == GameState.Siege) && _pageStack.Count == 0;
            _inputSurface.gameObject.SetActive(canTouchBoard);

            // Battle view camera glide stays identical; hide playfield behind full screens.
            _board.SetBattleView(state == GameState.Field || state == GameState.Siege || state == GameState.Result, ReducedMotion || !_board.IsPlayfieldVisible, state == GameState.Result);
            _board.SetPlayfieldVisible(showBoard);

            _safeBackdrop.enabled = !showBoard;
            if (!showBoard)
            {
                _safeBackdrop.color = PickBackdropColor(top.Page);
                _unitBars.Clear();
                _worldLabels.ClearLabels();
            }
        }

        private static bool ShouldShowBoard(GameState state, UiPage topPage)
        {
            if (topPage == UiPage.Settings
                || topPage == UiPage.Language
                || topPage == UiPage.Book
                || topPage == UiPage.Looks
                || topPage == UiPage.BuyLook
                || topPage == UiPage.IdleClaim
                || topPage == UiPage.Unlock)
            {
                return false;
            }
            return state == GameState.Draft || state == GameState.Field || state == GameState.Siege || state == GameState.Result;
        }

        private static Color32 PickBackdropColor(UiPage topPage)
        {
            if (PaintedLook.PaintedInterface)
            {
                return PaintedUi.FortPageGround;
            }
            switch (topPage)
            {
                case UiPage.Settings:
                case UiPage.Language:
                    return ClothBackdrop;
                case UiPage.BuyLook:
                case UiPage.IdleClaim:
                case UiPage.Unlock:
                    return TentBackdrop;
                default:
                    return TableBackdrop;
            }
        }

        private void RestoreBattleHighlightsIfNeeded()
        {
            GameSession s = _getSession();
            if (s != null && (s.State == GameState.Field || s.State == GameState.Siege || s.State == GameState.Result))
            {
                _board.ResetPlayerHighlightsForBattle();
            }
        }

        private void ApplySafeArea(bool force)
        {
            Rect sa = _safeAreaOverride.HasValue ? _safeAreaOverride.Value : Screen.safeArea;
            Vector2Int size = new Vector2Int(Mathf.Max(1, Screen.width), Mathf.Max(1, Screen.height));
            if (!force && sa == _lastAppliedSafeArea && size == _lastScreenSize)
            {
                return;
            }
            _lastAppliedSafeArea = sa;
            _lastScreenSize = size;

            if (_safeAreaOverride.HasValue)
            {
                _safeAreaRect.anchorMin = sa.min;
                _safeAreaRect.anchorMax = sa.max;
            }
            else
            {
                Vector2 anchorMin = new Vector2(sa.x / size.x, sa.y / size.y);
                Vector2 anchorMax = new Vector2((sa.x + sa.width) / size.x, (sa.y + sa.height) / size.y);
                _safeAreaRect.anchorMin = new Vector2(Mathf.Clamp01(anchorMin.x), Mathf.Clamp01(anchorMin.y));
                _safeAreaRect.anchorMax = new Vector2(Mathf.Clamp01(anchorMax.x), Mathf.Clamp01(anchorMax.y));
            }
            _safeAreaRect.offsetMin = Vector2.zero;
            _safeAreaRect.offsetMax = Vector2.zero;
            _board?.SetDraftSafeBottom(_safeAreaRect.anchorMin.y);

            if (PaintedLook.PaintedInterface && _canvasRect != null && (_draftHud != null || _battleHud != null))
            {
                Canvas.ForceUpdateCanvases();
                float cw = _canvasRect.rect.width;
                float ch = _canvasRect.rect.height;
                if (cw > 1f && ch > 1f)
                {
                    float left = _safeAreaRect.anchorMin.x * cw;
                    float right = (1f - _safeAreaRect.anchorMax.x) * cw;
                    float bottom = _safeAreaRect.anchorMin.y * ch;
                    float top = (1f - _safeAreaRect.anchorMax.y) * ch;
                    _scoutScreen?.LayoutReport();
                    if (_draftHud != null) _draftHud.SetSafeAreaInsets(left, right, top, bottom);
                    if (_battleHud != null) _battleHud.SetSafeAreaInsets(left, right, top, bottom);
                }
            }
        }

        private void OnLanguageChanged(string lang)
        {
            CloseUnitInfo();
            RefreshAll();
        }

        private void SyncDraftVisuals(GameSession session)
        {
            _board.ClearUnits();
            NodeDef node = session.CurrentNode;
            DraftSession draft = session.CurrentDraft;
            if (node == null || draft == null)
            {
                _board.HideFort();
                return;
            }
            _board.SetFort(node.Fort, node.Level);
            if (!_playingSolution && _boardInput.SelectedCell.HasValue)
            {
                _boardInput.HighlightDestinations(session, _boardInput.SelectedCell.Value);
            }
            else
            {
                _board.ResetPlayerHighlights(node);
            }

            for (int i = 0; i < node.Enemies.Count; i++)
            {
                EnemySpawnDef e = node.Enemies[i];
                UnitDef unit = session.Catalog.GetUnit(e.UnitId);
                _board.ShowUnit(FieldSim.EnemyIdStart + i, unit, e.Tier, TeamSide.Enemy, _board.GetEnemySlotPosition(e.Slot));
            }

            for (int i = 0; i < draft.Squads.Count; i++)
            {
                DraftSquad s = draft.Squads[i];
                UnitDef unit = session.Catalog.GetUnit(s.UnitId);
                _board.ShowUnit(s.Id, unit, s.Tier, TeamSide.Player, _board.GetPlayerCellPosition(s.Cell));
            }
        }

        private void RefreshDraftHud(GameSession session)
        {
            NodeDef node = session.CurrentNode;
            DraftSession draft = session.CurrentDraft;
            if (node == null || draft == null)
            {
                return;
            }

            // One guide at a time: while a rule card is up, the strip, the rims and the hand step aside.
            _ftueStep = null;
            SyncRuleCard(session);
            if (_targetingDemo.IsVisible)
            {
                _draftHud.SetTip(string.Empty);
                _draftHud.SetTipBadge(0);
                _draftHud.SetShowMeAvailable(_guide.IsShowMeAvailable(session));
                _draftHud.Refresh();
                return;
            }

            string tipKey = _draftErrorTipKey;
            int badge = 0;
            if (string.IsNullOrEmpty(tipKey) && _rerollFresh)
            {
                tipKey = "ftue.reroll_done";
                badge = 2;
            }
            else if (string.IsNullOrEmpty(tipKey))
            {
                _ftueStep = FtueGuide.Draft(session);
                if (_ftueStep != null)
                {
                    tipKey = _ftueStep.TipKey;
                    badge = _ftueStep.Badge;
                }
                else
                {
                    GuideSuggestion suggestion = _guide.ComputeSuggestion(session);
                    tipKey = (suggestion != null && !string.IsNullOrEmpty(suggestion.TipKey))
                        ? suggestion.TipKey
                        : _guide.GetDefaultTipKeyForLevel(node);
                }
            }
            // Once, on the first open shop from fort 5. It takes the place only of the plain "recruit"
            // reminder (taught on fort 3, offered by the guide on nearly every open shop) or of no tip at all;
            // errors, merging and each level's own lesson keep priority.
            if (string.IsNullOrEmpty(_draftErrorTipKey) && node.Level >= 5 && !draft.ShopClosed && draft.Offers.Count > 0
                && !session.TutorialState.ContainsKey(KeyInfoHintSeen)
                && (string.IsNullOrEmpty(tipKey) || tipKey == TextKeys.TutorialRecruit))
            {
                tipKey = "info.hint";
                _infoHintShown = true;
            }
            _draftHud.SetTip(tipKey);
            _draftHud.SetTipBadge(badge);
            _draftHud.SetShowMeAvailable(_guide.IsShowMeAvailable(session));
            _draftHud.Refresh();
        }

        /// <summary>Finishes the tray's way out at once (still pictures).</summary>
        public void SnapDraftExit()
        {
            _draftHud.TickExit(1f);
        }

        private void UpdateBattleSealRing(GameSession session)
        {
            if (session == null || session.State != GameState.Siege || session.CurrentNode == null)
            {
                return;
            }
            if (_playback != null && _playback.IsVictoryPlaying)
            {
                _battleHud.SetSealVisible(false, pop: true);
                return;
            }
            _battleHud.SetSealVisible(true, pop: false);
            if (_playback != null && _playback.SealPunchCount != _lastSealPunchCount)
            {
                _lastSealPunchCount = _playback.SealPunchCount;
                _battleHud.PunchSeal(_playback.LastSealIndex);
            }
            NodeDef node = session.CurrentNode;
            if (node.Fort == FortRule.TWIN)
            {
                _battleHud.PlaceSeal(_board.Camera, _board.GetFortSpirePosition(0), _board.GetFortSpirePosition(1));
                _battleHud.SetSeal(0, _playback?.LeftProgress ?? 0, _playback?.LeftGoal ?? 0, null);
                _battleHud.SetSeal(1, _playback?.RightProgress ?? 0, _playback?.RightGoal ?? 0, null);
            }
            else
            {
                if (node.Fort == FortRule.LIVING && _playback != null)
                    _battleHud.SetLivingBeat(_playback.CurrentBeat);
                Vector3 sealWorld = _board.GetFortGateCenterPosition();
                _battleHud.PlaceSeal(_board.Camera, sealWorld, null);
                _battleHud.SetSeal(0, _playback?.SiegeProgress ?? 0, _playback?.SiegeGoal ?? 0,
                    _playback?.GetCurrentPreferredFaction(node));
            }
        }

        private void UpdateWorldOverlays(GameSession session)
        {
            if (session == null || !ShouldShowBoard(session.State, TopPage))
            {
                _unitInfo.EndPreview(_boardPreview);
                _unitBars.Clear();
                _worldLabels.ClearLabels();
                if (PaintedLook.PaintedInterface && _draftHud != null)
                {
                    _draftHud.UpdateEmptyTileSigns(null, null, null, null);
                }
                return;
            }

            if (session.State != GameState.Draft && session.State != GameState.Field && session.State != GameState.Siege)
            {
                _unitBars.Clear();
                _worldLabels.ClearLabels();
                if (PaintedLook.PaintedInterface && _draftHud != null)
                {
                    _draftHud.UpdateEmptyTileSigns(null, null, null, null);
                }
                return;
            }

            Camera cam = _board.Camera;
            bool painted = PaintedLook.Enabled && _board.IsPainted && _board.PaintedField != null;
            float tileLogicalWidth = 44f;
            if (painted && cam != null)
            {
                PaintedField.TileQuad q = _board.PaintedField.GetPlayerTile(0);
                Vector3 wl = _board.PaintedField.ImageToGroundWorld(Vector2.Lerp(q.TL, q.BL, 0.5f));
                Vector3 wr = _board.PaintedField.ImageToGroundWorld(Vector2.Lerp(q.TR, q.BR, 0.5f));
                float pxW = Mathf.Abs(cam.WorldToScreenPoint(wr).x - cam.WorldToScreenPoint(wl).x);
                float scale = _canvas != null ? Mathf.Max(0.1f, _canvas.scaleFactor) : 1f;
                tileLogicalWidth = Mathf.Max(28f, pxW / scale);
            }

            _unitBars.BeginFrame(session.State == GameState.Draft);
            _worldLabels.BeginFrame();
            NodeDef node = session.CurrentNode;

            if (session.State == GameState.Draft && node != null && session.CurrentDraft != null)
            {
                _draftHud.PlaceBench(cam, _board);
                if (painted || PaintedLook.World3D)
                {
                    _draftHud.UpdateEmptyTileSigns(cam, _board, node, session.CurrentDraft);
                }
                for (int i = 0; i < node.Enemies.Count; i++)
                {
                    int uid = FieldSim.EnemyIdStart + i;
                    EnemySpawnDef e = node.Enemies[i];
                    UnitVisual v;
                    if (!_board.TryGetUnitVisual(uid, out v) || !v.Root.activeSelf) continue;
                    UnitDef u = session.Catalog.GetUnit(e.UnitId);
                    TierDef t = session.Catalog.GetTier(e.Tier);
                    int hp = (u != null && t != null) ? FixedMath.SquadHp(u, t) : 0;
                    Vector3 anchor = painted ? v.GetWorldFootPosition() : v.GetWorldLabelPosition();
                    _unitBars.PlaceUnitBar(cam, anchor, u != null ? u.Faction : Faction.Ember, e.Tier, hp, hp, 0, isEnemy: true, tileLogicalWidth: tileLogicalWidth, hasRankPlate: v.RankPlate != null && v.RankPlate.activeInHierarchy, rankWorldPos: BaseRankAnchor(v));
                }
                for (int i = 0; i < session.CurrentDraft.Squads.Count; i++)
                {
                    DraftSquad s = session.CurrentDraft.Squads[i];
                    UnitVisual v;
                    if (!_board.TryGetUnitVisual(s.Id, out v) || !v.Root.activeSelf) continue;
                    UnitDef u = session.Catalog.GetUnit(s.UnitId);
                    TierDef t = session.Catalog.GetTier(s.Tier);
                    int maxHp = (u != null && t != null) ? FixedMath.SquadHp(u, t) : s.Hp;
                    Vector3 anchor = painted ? v.GetWorldFootPosition() : v.GetWorldLabelPosition();
                    _unitBars.PlaceUnitBar(cam, anchor, u != null ? u.Faction : Faction.Ember, s.Tier, s.Hp, maxHp, 0, isEnemy: false, tileLogicalWidth: tileLogicalWidth, hasRankPlate: v.RankPlate != null && v.RankPlate.activeInHierarchy, rankWorldPos: BaseRankAnchor(v));
                }
            }
            else if ((session.State == GameState.Field || session.State == GameState.Siege) && _playback != null)
            {
                if (painted || PaintedLook.World3D)
                {
                    _draftHud.UpdateEmptyTileSigns(null, null, null, null);
                }
                int allyAlive = 0;
                int enemyAlive = 0;
                var unitsDict = _playback.Units as Dictionary<int, VisualCombatantState>;
                if (unitsDict != null)
                {
                    foreach (KeyValuePair<int, VisualCombatantState> kv in unitsDict)
                    {
                        VisualCombatantState u = kv.Value;
                        if (!u.Alive) continue;
                        if (u.Side == TeamSide.Enemy) enemyAlive++;
                        else allyAlive++;
                        UnitVisual v;
                        if (!_board.TryGetUnitVisual(u.Id, out v) || !v.Root.activeSelf) continue;
                        Vector3 anchor = painted ? v.GetWorldFootPosition() : v.GetWorldLabelPosition();
                        _unitBars.PlaceUnitBar(cam, anchor, u.Unit != null ? u.Unit.Faction : Faction.Ember, u.Tier, u.Hp, u.MaxHp, u.Shield, isEnemy: u.Side == TeamSide.Enemy, tileLogicalWidth: tileLogicalWidth, hasRankPlate: v.RankPlate != null && v.RankPlate.activeInHierarchy, rankWorldPos: BaseRankAnchor(v));
                    }
                }
                else
                {
                    foreach (KeyValuePair<int, VisualCombatantState> kv in _playback.Units)
                    {
                        VisualCombatantState u = kv.Value;
                        if (!u.Alive) continue;
                        if (u.Side == TeamSide.Enemy) enemyAlive++;
                        else allyAlive++;
                        UnitVisual v;
                        if (!_board.TryGetUnitVisual(u.Id, out v) || !v.Root.activeSelf) continue;
                        Vector3 anchor = painted ? v.GetWorldFootPosition() : v.GetWorldLabelPosition();
                        _unitBars.PlaceUnitBar(cam, anchor, u.Unit != null ? u.Unit.Faction : Faction.Ember, u.Tier, u.Hp, u.MaxHp, u.Shield, isEnemy: u.Side == TeamSide.Enemy, tileLogicalWidth: tileLogicalWidth, hasRankPlate: v.RankPlate != null && v.RankPlate.activeInHierarchy, rankWorldPos: BaseRankAnchor(v));
                    }
                }
                if (PaintedLook.PaintedInterface)
                {
                    _battleHud.SetTroopCounts(allyAlive, enemyAlive);
                }
            }

            _unitBars.EndFrame();
            _worldLabels.EndFrame();
            SyncBoardInfo(session);
        }

        // In the 3D view every rank sits on the troop's base, where the model plates are, so a
        // star pill above one troop's head never lands on the plate of the troop behind it.
        private static Vector3? BaseRankAnchor(UnitVisual v)
        {
            return PaintedLook.World3D ? v.GetWorldFootPosition() : (Vector3?)null;
        }

        private void UpdateHand(float dt, GameSession session)
        {
            if (session != null && session.State == GameState.Draft) _ftue.Clear();
            if (session == null || session.State != GameState.Draft || _pageStack.Count > 0 || _targetingDemo.IsVisible)
            {
                _handOverlay.gameObject.SetActive(false);
                return;
            }
            if (!_playingSolution && !_unitInfo.IsOpen) ShowDraftRims(session);

            Camera cam = _board.Camera;
            if (_playingSolution && _solutionMoves != null && _solutionIndex < _solutionMoves.Count)
            {
                SolutionMove move = _solutionMoves[_solutionIndex];
                float t = ReducedMotion ? 0.5f : Mathf.Clamp01(_solutionStepTimer / SolutionStepSeconds);
                float ease = 1f - (1f - t) * (1f - t);

                _handOverlay.gameObject.SetActive(true);
                if (!move.IsBuy)
                {
                    PlaceHandMove(cam, move.From, move.To, ease);
                }
                else
                {
                    PlaceHandTarget(cam, _draftHud.GetOfferPortraitRect(Mathf.Clamp(move.OfferIndex, 0, 2)), dt, bob: !ReducedMotion);
                }
                return;
            }

            if (!_guide.ShouldShowGhostHand(session) && !(_ftueStep != null && _ftueStep.Hand))
            {
                _handOverlay.gameObject.SetActive(false);
                return;
            }
            if (_ftueStep != null && _ftueStep.Target == FtueTarget.Reroll)
            {
                _handOverlay.gameObject.SetActive(true);
                PlaceHandTarget(cam, (RectTransform)_draftHud.RerollButton.transform, dt, bob: !ReducedMotion);
                return;
            }

            GuideSuggestion suggestion = _guide.ComputeSuggestion(session);
            if (suggestion == null || suggestion.Kind == GuideActionKind.None)
            {
                _handOverlay.gameObject.SetActive(false);
                return;
            }

            _handOverlay.gameObject.SetActive(true);
            _handAnimTime += dt;
            float loop = ReducedMotion ? 0.5f : Mathf.Repeat(_handAnimTime * 0.85f, 1f);

            if (suggestion.Kind == GuideActionKind.DragSquad)
            {
                PlaceHandMove(cam, suggestion.FromCell, suggestion.ToCell, loop);
            }
            else if (suggestion.Kind == GuideActionKind.BuyOffer)
            {
                PlaceHandTarget(cam, _draftHud.GetOfferPortraitRect(Mathf.Clamp(suggestion.OfferIndex, 0, 2)), 0f, bob: !ReducedMotion);
            }
            else if (suggestion.Kind == GuideActionKind.TapBattle)
            {
                PlaceHandTarget(cam, (RectTransform)_draftHud.FightButton.transform, 0f, bob: !ReducedMotion);
            }
        }

        private void PlaceHandMove(Camera cam, CellRef from, CellRef to, float t)
        {
            Vector3 fromWorld = _board.GetPlayerCellPosition(from) + Vector3.up * 0.6f;
            Vector3 toWorld = _board.GetPlayerCellPosition(to) + Vector3.up * 0.6f;
            Vector2 fromLocal;
            Vector2 toLocal;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_handOverlay, cam.WorldToScreenPoint(fromWorld), cam, out fromLocal);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_handOverlay, cam.WorldToScreenPoint(toWorld), cam, out toLocal);
            _handRect.localPosition = Vector2.Lerp(fromLocal, toLocal, t);
        }

        private void PlaceHandTarget(Camera cam, RectTransform target, float dt, bool bob)
        {
            _handAnimTime += dt;
            Vector2 local;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _handOverlay,
                RectTransformUtility.WorldToScreenPoint(cam, target.TransformPoint(target.rect.center)),
                cam,
                out local);
            float dy = bob ? Mathf.Sin(_handAnimTime * 6f) * 2f : 0f;
            _handRect.localPosition = local + new Vector2(0f, dy);
        }

        private void OnDraftMoveCompleted(DraftResult result, CellRef from, CellRef to)
        {
            GameSession session = _getSession();
            if (session == null)
            {
                return;
            }
            ApplyDraftMove(session, result, from, to);
        }

        private void DismissTargetingDemo()
        {
            GameSession session = _getSession();
            if (session == null || !_targetingDemo.IsVisible)
            {
                return;
            }
            session.TutorialState[TargetingDemoCard.SeenKey(_targetingDemo.Rule)] = true;
            _targetingDemo.Hide();
            _guide.ResetIdleAndRefusals();
            _save?.Invoke();
            // The next rule, or the action guide, follows at once; the draft itself is unchanged.
            RefreshDraftHud(session);
            SyncPageAndBoardVisibility(session);
        }

        private void ApplyDraftMove(GameSession session, DraftResult result, CellRef from, CellRef to)
        {

            Vector3 fromWorld = _board.GetPlayerCellPosition(from);
            int targetSquadId = -1;
            UnitDef mergedUnit = null;
            int mergedTier = 1;

            if (result.Success)
            {
                _draftErrorTipKey = string.Empty;
                _rerollFresh = false;
                _guide.ResetIdleAndRefusals();
                if (session.CurrentNode != null && session.CurrentNode.Level == 1)
                {
                    _guide.MarkL1Step(session, result.Merged, to.Kind == CellKind.Board, false);
                }
                if (session.CurrentDraft != null)
                {
                    DraftSquad dst = session.CurrentDraft.GetSquadAt(to);
                    if (dst != null)
                    {
                        targetSquadId = dst.Id;
                        mergedUnit = session.Catalog.GetUnit(dst.UnitId);
                        mergedTier = dst.Tier;
                    }
                }
                if (result.Merged)
                {
                    AudioService.Instance?.PlaySfx(SfxCue.S02_Merge);
                    Haptics.PlayStrong();
                }
                else
                {
                    AudioService.Instance?.PlaySfx(SfxCue.S01_Drop);
                    Haptics.PlayLight();
                }
            }
            else
            {
                _draftErrorTipKey = MapDraftErrorKey(result.Code);
                _guide.RecordRefusedDrop();
                AudioService.Instance?.PlaySfx(SfxCue.S03_Refused);
            }

            _save?.Invoke();
            SyncDraftVisuals(session);
            if (result.Success && targetSquadId >= 0)
            {
                if (result.Merged)
                {
                    _board.TriggerMergePop(targetSquadId, fromWorld, mergedUnit, mergedTier, ReducedMotion);
                }
                else
                {
                    _board.TriggerDropSquash(targetSquadId, ReducedMotion);
                }
            }
            RefreshDraftHud(session);
            UpdateWorldOverlays(session);
        }

        private void OnBuyOfferClicked(int offerIndex)
        {
            if (_playingSolution || _pageStack.Count > 0 || _unitInfo.IsPinned)
            {
                return;
            }
            GameSession session = _getSession();
            if (session == null || session.State != GameState.Draft)
            {
                return;
            }
            CloseUnitInfo();
            _guide.ResetIdleAndRefusals();
            ApplyBuyOffer(session, offerIndex, manual: true);
        }

        private void OnRerollClicked()
        {
            if (_playingSolution || _pageStack.Count > 0 || _boardInput.IsDragging || _unitInfo.IsPinned) return;
            GameSession session = _getSession();
            if (session == null || !session.RerollShop().Success) return;
            CloseUnitInfo();
            _draftErrorTipKey = string.Empty;
            _guide.ResetIdleAndRefusals();
            if (_ftueStep != null && _ftueStep.SeenFlag == FtueGuide.KeyReroll) _rerollFresh = true;
            session.TutorialState[FtueGuide.KeyReroll] = true;
            _save?.Invoke();
            RefreshDraftHud(session);
        }

        private void OnUndoRecruit()
        {
            if (_playingSolution || _pageStack.Count > 0 || _boardInput.IsDragging || _unitInfo.IsPinned) return;
            GameSession session = _getSession();
            if (session == null || !session.UndoRecruit()) return;
            _rerollFresh = false;
            CloseUnitInfo();
            _boardInput.ClearSelection();
            _draftErrorTipKey = string.Empty;
            _guide.ResetIdleAndRefusals();
            _save?.Invoke();
            RefreshAll();
        }

        private DraftResult ApplyBuyOffer(GameSession session, int offerIndex, bool manual = false)
        {
            DraftResult res = session.BuyOffer(offerIndex, manual);
            if (res.Success)
            {
                _rerollFresh = false;

                _draftErrorTipKey = string.Empty;
                if (res.Merged)
                {
                    AudioService.Instance?.PlaySfx(SfxCue.S02_Merge);
                    Haptics.PlayStrong();
                }
                else
                {
                    AudioService.Instance?.PlaySfx(SfxCue.S10_Recruit);
                    Haptics.PlayLight();
                }
            }
            else
            {
                _draftErrorTipKey = MapDraftErrorKey(res.Code);
                _guide.RecordRefusedDrop();
                AudioService.Instance?.PlaySfx(SfxCue.S03_Refused);
            }

            _save?.Invoke();
            SyncDraftVisuals(session);
            if (res.Merged)
            {
                DraftSquad target = session.CurrentDraft.GetSquadById(res.AffectedSquadId);
                if (target != null)
                    _board.TriggerMergePop(target.Id, _board.GetPlayerCellPosition(target.Cell),
                        session.Catalog.GetUnit(target.UnitId), target.Tier, ReducedMotion, slide: false);
            }
            RefreshDraftHud(session);
            UpdateWorldOverlays(session);
            return res;
        }

        private void OnStartBattleClicked()
        {
            if (_playingSolution || _pageStack.Count > 0)
            {
                return;
            }
            GameSession session = _getSession();
            if (session == null || session.State != GameState.Draft)
            {
                return;
            }

            CloseUnitInfo();
            // A note that was on screen when the player set off has been read or skipped; either way it is done.
            string noteShown = _ftueStep != null ? _ftueStep.SeenFlag : null;
            if (_infoHintShown)
            {
                MarkInfoHintSeen();
            }
            SessionResult res = session.StartBattle();
            if (!res.Success)
            {
                _draftErrorTipKey = "error.full";
                _guide.RecordRefusedDrop();
                AudioService.Instance?.PlaySfx(SfxCue.S03_Refused);
                RefreshDraftHud(session);
                return;
            }

            AudioService.Instance?.PlaySfx(SfxCue.S09_Press);

            _draftErrorTipKey = string.Empty;
            _rerollFresh = false;
            if (noteShown != null) session.TutorialState[noteShown] = true;
            _guide.MarkL1Step(session, false, false, true);
            if (session.CurrentNode.Level == 3) session.TutorialState[FtueGuide.KeyRecruitDone] = true;
            _save?.Invoke();
            RefreshAll();
        }

        private void OnDraftShowMeClicked()
        {
            if (_playingSolution || _pageStack.Count > 0)
            {
                return;
            }
            GameSession session = _getSession();
            if (session == null || session.State != GameState.Draft)
            {
                return;
            }
            Open(UiPage.HelpOffer, "draft");
        }

        private void OnHelpOfferShowMe()
        {
            GameSession session = _getSession();
            if (session == null || session.CurrentNode == null)
            {
                return;
            }

            if (TopPage != UiPage.HelpOffer) return;
            if (session.State == GameState.Draft)
            {
                session.CurrentDraft.ForgetRecruit();
                Back();
                RefreshDraftHud(session);
                StartSolutionOrSuggestion(session, alreadyRestarted: false);
                return;
            }
            var packs = new List<Faction>(session.SelectedPacks);
            CloseAll();

            if (!session.RetryCurrentNode().Success)
            {
                RefreshAll();
                return;
            }
            if (packs.Count > 0)
            {
                session.SelectPacks(packs);
            }
            if (!session.EnterDraft().Success)
            {
                RefreshAll();
                return;
            }
            session.RestartDraft();
            _save?.Invoke();
            RefreshAll();
            StartSolutionOrSuggestion(session, alreadyRestarted: true);
        }

        private void StartSolutionOrSuggestion(GameSession session, bool alreadyRestarted)
        {
            NodeDef node = session.CurrentNode;
            List<SolutionMove> moves = (node != null && _solutions != null)
                ? _solutions.Find(node.Id, session.SelectedPacks)
                : null;

            if (moves != null && moves.Count > 0)
            {
                if (!alreadyRestarted)
                {
                    session.RestartDraft();
                    _save?.Invoke();
                    _boardInput.ClearSelection();
                    SyncDraftVisuals(session);
                    RefreshDraftHud(session);
                    UpdateWorldOverlays(session);
                }
                _solutionMoves = moves;
                _solutionIndex = 0;
                _solutionStepTimer = 0f;
                _playingSolution = true;
                _boardInput.ClearSelection();
                UpdateHand(0f, session);
                return;
            }

            // Fallback when no recorded solution exists: apply one guide suggestion.
            GuideSuggestion s = _guide.ComputeSuggestion(session);
            if (s == null)
            {
                return;
            }
            if (s.Kind == GuideActionKind.DragSquad)
            {
                DraftResult res = session.MoveOrMerge(s.FromCell, s.ToCell);
                ApplyDraftMove(session, res, s.FromCell, s.ToCell);
            }
            else if (s.Kind == GuideActionKind.BuyOffer)
            {
                ApplyBuyOffer(session, s.OfferIndex);
            }
            else if (s.Kind == GuideActionKind.TapBattle)
            {
                OnStartBattleClicked();
            }
        }

        private void ExecuteNextSolutionMove(GameSession session)
        {
            if (_solutionMoves == null || _solutionIndex >= _solutionMoves.Count)
            {
                StopSolutionPlayback();
                return;
            }

            SolutionMove move = _solutionMoves[_solutionIndex++];
            bool ok;
            if (move.IsBuy)
            {
                DraftResult r = ApplyBuyOffer(session, move.OfferIndex);
                ok = r.Success;
            }
            else
            {
                DraftResult r = session.MoveOrMerge(move.From, move.To);
                ApplyDraftMove(session, r, move.From, move.To);
                ok = r.Success;
            }

            if (!ok)
            {
                Debug.LogWarning("[GameRouter] Recorded solution move failed at step " + (_solutionIndex - 1));
                StopSolutionPlayback();
                return;
            }

            if (_solutionIndex >= _solutionMoves.Count)
            {
                StopSolutionPlayback();
            }
        }

        private void StopSolutionPlayback()
        {
            _playingSolution = false;
            _solutionMoves = null;
            _solutionIndex = 0;
            _solutionStepTimer = 0f;
        }

        private void OnToggleSpeedClicked()
        {
            if (_playback == null)
            {
                return;
            }
            _playback.ToggleSpeed();
            _battleHud.SetSpeed(_playback.Speed);
        }

        private void OnLeaveConfirmed()
        {
            GameSession session = _getSession();
            CloseAll();
            if (session == null)
            {
                return;
            }
            session.ReturnToMap();
            _save?.Invoke();
            RefreshAll();
        }

        private void OnResultNextClicked()
        {
            LeaveResult(OpenNextFortFromResult);
        }

        private void OnResultRetryClicked()
        {
            GameSession session = _getSession();
            if (session == null)
            {
                return;
            }
            CloseAll();
            if (session.RetryCurrentNode().Success)
            {
                _save?.Invoke();
                RefreshAll();
            }
        }

        private void OnResultMapClicked()
        {
            LeaveResult(ReturnToMapFromResult);
        }

        private void LeaveResult(Action after)
        {
            GameSession session = _getSession();
            if (session == null)
            {
                return;
            }
            IReadOnlyList<UnlockNote> pending = session.PendingUnlocks();
            if (session.LastBattleResult != null && session.LastBattleResult.Stars >= 2 && pending.Count > 0)
            {
                _afterUnlocks = after;
                Open(UiPage.Unlock, pending[0].Id);
                return;
            }
            after?.Invoke();
        }

        private void OpenNextFortFromResult()
        {
            GameSession session = _getSession();
            if (session == null || session.CurrentNode == null)
            {
                return;
            }
            NodeDef next = FindNextNode(session.Catalog, session.CurrentNode);
            if (next != null && session.OpenScout(next.Id).Success)
            {
                _save?.Invoke();
                RefreshAll();
                return;
            }
            ReturnToMapFromResult();
        }

        private void ReturnToMapFromResult()
        {
            GameSession session = _getSession();
            if (session == null)
            {
                return;
            }
            session.ReturnToMap();
            _save?.Invoke();
            RefreshAll();
        }

        private static bool IsHelpOffered(GameSession session, string nodeId)
        {
            bool offered;
            return session != null
                && !string.IsNullOrEmpty(nodeId)
                && session.TutorialState.TryGetValue(KeyHelpOfferedPrefix + nodeId, out offered)
                && offered;
        }

        private static bool IsUnlockStillPending(GameSession session, string unlockId)
        {
            IReadOnlyList<UnlockNote> pending = session.PendingUnlocks();
            for (int i = 0; i < pending.Count; i++)
            {
                if (string.Equals(pending[i].Id, unlockId, StringComparison.Ordinal))
                {
                    return true;
                }
            }
            return false;
        }

        private static string MapDraftErrorKey(DraftResultCode code)
        {
            switch (code)
            {
                case DraftResultCode.CellClosed:
                    return TextKeys.ErrorCellClosed;
                case DraftResultCode.NoSpace:
                    return "error.full";
                case DraftResultCode.MaxTierReached:
                    return "error.tier";
                case DraftResultCode.ShopClosed:
                case DraftResultCode.FixedOffersExhausted:
                    return "error.credits";
                default:
                    return "error.full";
            }
        }

        private static NodeDef FindNextNode(ContentCatalog catalog, NodeDef current)
        {
            if (catalog == null || current == null)
            {
                return null;
            }
            for (int i = 0; i < catalog.Nodes.Count; i++)
            {
                if (catalog.Nodes[i].Level == current.Level + 1)
                {
                    return catalog.Nodes[i];
                }
            }
            return null;
        }

        private static SolutionBook LoadSolutions()
        {
            TextAsset asset = Resources.Load<TextAsset>("Content/solutions");
            return new SolutionBook(asset != null ? asset.text : string.Empty);
        }

        private static void EnsureEventSystem()
        {
            if (EventSystem.current != null)
            {
                return;
            }
            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();
        }
    }
}
