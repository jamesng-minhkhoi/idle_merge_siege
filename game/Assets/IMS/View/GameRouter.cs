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
    public sealed class GameRouter
    {
        private sealed class MapNodeRow
        {
            public GameObject Root;
            public Button Button;
            public Text Label;
            public Text Meta;
            public string NodeId;
        }

        private readonly Transform _parent;
        private readonly BoardView3D _board;
        private readonly TextService _text;
        private readonly SettingsStore _settings;
        private readonly GuideController _guide;
        private readonly Func<GameSession> _getSession;
        private readonly Action _save;

        private readonly Canvas _canvas;
        private readonly CanvasScaler _scaler;
        private readonly RectTransform _canvasRect;
        private readonly RectTransform _safeAreaRect;
        private readonly BoardInputSurface _inputSurface;
        private readonly BoardInputController _boardInput;
        private readonly WorldLabelsOverlay _worldLabels;
        private readonly BattlePlaybackController _playback;

        // Screens
        private readonly RectTransform _mapScreen;
        private readonly RectTransform _scoutScreen;
        private readonly RectTransform _draftScreen;
        private readonly RectTransform _battleScreen;
        private readonly RectTransform _resultScreen;
        private readonly RectTransform _pauseModal;
        private readonly RectTransform _settingsModal;
        private readonly RectTransform _ghostOverlay;
        private readonly RectTransform _ghostBox;
        private readonly Text _ghostLabel;

        // Map widgets
        private readonly Text _mapPlaceholderText;
        private readonly Text _mapTitleText;
        private readonly Text _mapCoinsText;
        private readonly Text _mapSettingsBtnText;
        private readonly RectTransform _mapIdlePanel;
        private readonly Text _mapIdleTitleText;
        private readonly Text _mapIdleMetaText;
        private readonly Text _mapIdleStatusText;
        private readonly Button _mapClaimBtn;
        private readonly Text _mapClaimBtnText;
        private readonly RectTransform _mapContent;
        private readonly ScrollRect _mapScroll;
        private readonly List<MapNodeRow> _mapRows = new List<MapNodeRow>();
        private readonly Text _mapBannerText;

        // Scout widgets
        private readonly Text _scoutPlaceholderText;
        private readonly Text _scoutTitleText;
        private readonly Text _scoutBackBtnText;
        private readonly Text _scoutSettingsBtnText;
        private readonly Text _scoutFortRuleText;
        private readonly Text _scoutPreferredText;
        private readonly Text _scoutEnemyCountText;
        private readonly Text _scoutPacksLabelText;
        private readonly Button[] _scoutPackButtons = new Button[3];
        private readonly Text[] _scoutPackTexts = new Text[3];
        private readonly Button _scoutStartBtn;
        private readonly Text _scoutStartBtnText;
        private readonly Text _scoutFeedbackText;
        private readonly List<Faction> _scoutDraftPacks = new List<Faction>();

        // Draft widgets
        private readonly Text _draftPlaceholderText;
        private readonly Text _draftBackBtnText;
        private readonly Text _draftTitleText;
        private readonly Text _draftPauseBtnText;
        private readonly Text _draftTipText;
        private readonly Text _draftCreditsText;
        private readonly Text _draftReserveLabelText;
        private readonly Button[] _offerButtons = new Button[3];
        private readonly Text[] _offerTitleTexts = new Text[3];
        private readonly Text[] _offerMetaTexts = new Text[3];
        private readonly Button _draftShowMeBtn;
        private readonly Text _draftShowMeBtnText;
        private readonly Button _draftBattleBtn;
        private readonly Text _draftBattleBtnText;
        private readonly Text _draftFeedbackText;

        // Battle widgets
        private readonly Text _battlePlaceholderText;
        private readonly Text _battlePhaseText;
        private readonly Text _battleCounterText;
        private readonly Button _battleSpeedBtn;
        private readonly Text _battleSpeedBtnText;
        private readonly Button _battlePauseBtn;
        private readonly Text _battlePauseBtnText;
        private readonly Text _battlePrefText;
        private readonly RectTransform _battleSingleBar;
        private readonly RectTransform _battleSingleFill;
        private readonly Text _battleSingleCaption;
        private readonly RectTransform _battleTwinRow;
        private readonly RectTransform _battleLeftFill;
        private readonly Text _battleLeftCaption;
        private readonly RectTransform _battleRightFill;
        private readonly Text _battleRightCaption;

        // Result widgets
        private readonly Text _resultPlaceholderText;
        private readonly Text _resultTitleText;
        private readonly Text _resultStarsText;
        private readonly Text _resultPercentText;
        private readonly Text _resultSurviveText;
        private readonly Text _resultCoinsText;
        private readonly Text _resultBestText;
        private readonly Text _resultNoteText;
        private readonly Button _resultNextBtn;
        private readonly Text _resultNextBtnText;
        private readonly Button _resultRetryBtn;
        private readonly Text _resultRetryBtnText;
        private readonly Button _resultMapBtn;
        private readonly Text _resultMapBtnText;

        // Pause widgets
        private readonly Text _pauseTitleText;
        private readonly Button _pauseResumeBtn;
        private readonly Text _pauseResumeBtnText;
        private readonly Button _pauseSettingsBtn;
        private readonly Text _pauseSettingsBtnText;
        private readonly Button _pauseScoutBtn;
        private readonly Text _pauseScoutBtnText;
        private readonly Button _pauseMapBtn;
        private readonly Text _pauseMapBtnText;

        // Settings widgets
        private readonly Text _settingsTitleText;
        private readonly Text _settingsSoundBtnText;
        private readonly Text _settingsMusicBtnText;
        private readonly Text _settingsVibrationBtnText;
        private readonly Text _settingsReducedMotionBtnText;
        private readonly Text _settingsLangLabelText;
        private readonly Text _settingsLangEnBtnText;
        private readonly Text _settingsReplayBtnText;
        private readonly Text _settingsStatusText;
        private readonly Text _settingsSupportText;
        private readonly Text _settingsPrivacyText;
        private readonly Text _settingsCloseBtnText;

        private bool _pauseOpen;
        private bool _settingsOpen;
        private string _draftFeedback = string.Empty;
        private string _scoutFeedback = string.Empty;
        private string _mapIdleFeedback = string.Empty;
        private string _mapBanner = string.Empty;
        private string _settingsStatus = string.Empty;
        private float _ghostAnimTime;
        private Rect? _safeAreaOverride;
        private Rect _lastAppliedSafeArea;
        private Vector2Int _lastScreenSize;
        private GameState _lastVisualState = (GameState)(-1);
        private bool _lossRecordedForCurrentResult;

        public Canvas Canvas { get { return _canvas; } }
        public BoardInputController BoardInput { get { return _boardInput; } }
        public BoardInputSurface InputSurface { get { return _inputSurface; } }
        public BattlePlaybackController Playback { get { return _playback; } }
        public GuideController Guide { get { return _guide; } }
        public WorldLabelsOverlay WorldLabels { get { return _worldLabels; } }
        public bool IsPauseOpen { get { return _pauseOpen; } }
        public bool IsSettingsOpen { get { return _settingsOpen; } }

        // Direct test/tour accessors for UI controls
        public Button ScoutStartButton { get { return _scoutStartBtn; } }
        public Button DraftBattleButton { get { return _draftBattleBtn; } }
        public Button DraftShowMeButton { get { return _draftShowMeBtn; } }
        public Button ResultNextButton { get { return _resultNextBtn; } }
        public Button ResultRetryButton { get { return _resultRetryBtn; } }
        public Button ResultMapButton { get { return _resultMapBtn; } }
        public Button MapClaimButton { get { return _mapClaimBtn; } }
        public Button GetOfferButton(int index) { return _offerButtons[index]; }
        public Button GetScoutPackButton(int index) { return _scoutPackButtons[index]; }

        public GameRouter(
            Transform parent,
            BoardView3D board,
            TextService text,
            SettingsStore settings,
            GuideController guide,
            Func<GameSession> getSession,
            Action save)
        {
            _parent = parent;
            _board = board;
            _text = text;
            _settings = settings;
            _guide = guide;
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
            _canvas.sortingOrder = 0;

            _scaler = canvasGo.AddComponent<CanvasScaler>();
            _scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            _scaler.referenceResolution = new Vector2(360f, 780f);
            _scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            canvasGo.AddComponent<GraphicRaycaster>();
            _canvasRect = (RectTransform)canvasGo.transform;

            _safeAreaRect = GreyUiFactory.CreateRect("SafeArea", _canvasRect);
            ApplySafeArea(force: true);

            // Layer 0: input surface behind buttons
            RectTransform inputRt = GreyUiFactory.CreateStretchPanel("BoardInputSurface", _safeAreaRect, new Color(0f, 0f, 0f, 0f), true);
            _inputSurface = inputRt.gameObject.AddComponent<BoardInputSurface>();

            _boardInput = new BoardInputController(
                _board,
                _getSession,
                () => _pauseOpen || _settingsOpen,
                () => _canvas != null ? _canvas.scaleFactor : 1f,
                OnDraftMoveCompleted,
                () => _guide.ResetIdleAndRefusals());
            _inputSurface.Init(_boardInput);

            // Layer 1: world-anchored labels & floaters
            _worldLabels = new WorldLabelsOverlay(_safeAreaRect);
            _playback = new BattlePlaybackController(_board, _worldLabels, _text);

            // Layer 2: screens
            _mapScreen = BuildMapScreen(
                out _mapPlaceholderText,
                out _mapTitleText,
                out _mapCoinsText,
                out _mapSettingsBtnText,
                out _mapBannerText,
                out _mapIdlePanel,
                out _mapIdleTitleText,
                out _mapIdleMetaText,
                out _mapIdleStatusText,
                out _mapClaimBtn,
                out _mapClaimBtnText,
                out _mapScroll,
                out _mapContent);

            _scoutScreen = BuildScoutScreen(
                out _scoutPlaceholderText,
                out _scoutTitleText,
                out _scoutBackBtnText,
                out _scoutSettingsBtnText,
                out _scoutFortRuleText,
                out _scoutPreferredText,
                out _scoutEnemyCountText,
                out _scoutPacksLabelText,
                out _scoutStartBtn,
                out _scoutStartBtnText,
                out _scoutFeedbackText);

            _draftScreen = BuildDraftScreen(
                out _draftPlaceholderText,
                out _draftBackBtnText,
                out _draftTitleText,
                out _draftPauseBtnText,
                out _draftTipText,
                out _draftCreditsText,
                out _draftReserveLabelText,
                out _draftShowMeBtn,
                out _draftShowMeBtnText,
                out _draftBattleBtn,
                out _draftBattleBtnText,
                out _draftFeedbackText);

            _battleScreen = BuildBattleScreen(
                out _battlePlaceholderText,
                out _battlePhaseText,
                out _battleCounterText,
                out _battleSpeedBtn,
                out _battleSpeedBtnText,
                out _battlePauseBtn,
                out _battlePauseBtnText,
                out _battlePrefText,
                out _battleSingleBar,
                out _battleSingleFill,
                out _battleSingleCaption,
                out _battleTwinRow,
                out _battleLeftFill,
                out _battleLeftCaption,
                out _battleRightFill,
                out _battleRightCaption);

            _resultScreen = BuildResultScreen(
                out _resultPlaceholderText,
                out _resultTitleText,
                out _resultStarsText,
                out _resultPercentText,
                out _resultSurviveText,
                out _resultCoinsText,
                out _resultBestText,
                out _resultNoteText,
                out _resultNextBtn,
                out _resultNextBtnText,
                out _resultRetryBtn,
                out _resultRetryBtnText,
                out _resultMapBtn,
                out _resultMapBtnText);

            // Layer 3: ghost hand indicator
            _ghostOverlay = GreyUiFactory.CreateRect("GhostHandOverlay", _safeAreaRect);
            _ghostOverlay.anchorMin = Vector2.zero;
            _ghostOverlay.anchorMax = Vector2.one;
            _ghostOverlay.offsetMin = Vector2.zero;
            _ghostOverlay.offsetMax = Vector2.zero;
            Image ghostImg = GreyUiFactory.CreateBox("GhostHand", _ghostOverlay, GreyPalette.ButtonPrimary, true, false);
            _ghostBox = ghostImg.rectTransform;
            _ghostBox.anchorMin = new Vector2(0.5f, 0.5f);
            _ghostBox.anchorMax = new Vector2(0.5f, 0.5f);
            _ghostBox.pivot = new Vector2(0.5f, 0.5f);
            _ghostBox.sizeDelta = new Vector2(54f, 26f);
            _ghostLabel = GreyUiFactory.CreateText("Txt", _ghostBox, _text.Get(TextKeys.DraftGuideDrag), 10, TextAnchor.MiddleCenter, GreyPalette.TextLight, FontStyle.Bold);
            StretchFull(_ghostLabel.rectTransform);
            _ghostOverlay.gameObject.SetActive(false);

            // Layer 4: pause modal
            _pauseModal = BuildPauseModal(
                out _pauseTitleText,
                out _pauseResumeBtn,
                out _pauseResumeBtnText,
                out _pauseSettingsBtn,
                out _pauseSettingsBtnText,
                out _pauseScoutBtn,
                out _pauseScoutBtnText,
                out _pauseMapBtn,
                out _pauseMapBtnText);

            // Layer 5: settings modal
            _settingsModal = BuildSettingsModal(
                out _settingsTitleText,
                out _settingsSoundBtnText,
                out _settingsMusicBtnText,
                out _settingsVibrationBtnText,
                out _settingsReducedMotionBtnText,
                out _settingsLangLabelText,
                out _settingsLangEnBtnText,
                out _settingsReplayBtnText,
                out _settingsStatusText,
                out _settingsSupportText,
                out _settingsPrivacyText,
                out _settingsCloseBtnText);

            _text.LanguageChanged += OnLanguageChanged;
            RefreshLocalizedStaticText();
        }

        public void Dispose()
        {
            if (_text != null)
            {
                _text.LanguageChanged -= OnLanguageChanged;
            }
            if (_canvas != null)
            {
                UnityEngine.Object.Destroy(_canvas.gameObject);
            }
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
            UpdateWorldLabels();
            UpdateGhostHand(0f);
            Canvas.ForceUpdateCanvases();
        }

        public void OpenPause()
        {
            _pauseOpen = true;
            _boardInput.ClearSelection();
            RestoreBattleHighlightsIfNeeded();
            _pauseModal.gameObject.SetActive(true);
            AudioService.Instance?.PlaySfx(SfxCue.S12_ClothOpen);
            RefreshPauseModal();
        }

        public void ClosePause()
        {
            _pauseOpen = false;
            _pauseModal.gameObject.SetActive(false);
            AudioService.Instance?.PlaySfx(SfxCue.S09_Press);
        }

        public void OpenSettings()
        {
            _settingsOpen = true;
            _settingsStatus = string.Empty;
            _boardInput.ClearSelection();
            RestoreBattleHighlightsIfNeeded();
            _settingsModal.gameObject.SetActive(true);
            AudioService.Instance?.PlaySfx(SfxCue.S12_ClothOpen);
            RefreshSettingsModal();
        }

        private void RestoreBattleHighlightsIfNeeded()
        {
            GameSession s = _getSession();
            if (s != null && (s.State == GameState.Field || s.State == GameState.Siege || s.State == GameState.Result))
            {
                _board.ResetPlayerHighlightsForBattle();
            }
        }

        public void CloseSettings()
        {
            _settingsOpen = false;
            _settingsModal.gameObject.SetActive(false);
            AudioService.Instance?.PlaySfx(SfxCue.S09_Press);
        }

        public void HandleBackButton()
        {
            if (_settingsOpen)
            {
                CloseSettings();
                return;
            }
            if (_pauseOpen)
            {
                ClosePause();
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
                    _save?.Invoke();
                    OpenPause();
                    break;
                case GameState.Field:
                case GameState.Siege:
                    _save?.Invoke();
                    OpenPause();
                    break;
                case GameState.Result:
                    session.ReturnToMap();
                    _save?.Invoke();
                    RefreshAll();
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

            GameState state = session.State;
            bool stateChanged = state != _lastVisualState;
            _lastVisualState = state;

            _mapScreen.gameObject.SetActive(state == GameState.Map);
            _scoutScreen.gameObject.SetActive(state == GameState.Scout);
            _draftScreen.gameObject.SetActive(state == GameState.Draft);
            _battleScreen.gameObject.SetActive(state == GameState.Field || state == GameState.Siege);
            _resultScreen.gameObject.SetActive(state == GameState.Result);
            _pauseModal.gameObject.SetActive(_pauseOpen);
            _settingsModal.gameObject.SetActive(_settingsOpen);

            bool canTouchBoard = (state == GameState.Scout || state == GameState.Draft || state == GameState.Field || state == GameState.Siege)
                && !_pauseOpen && !_settingsOpen;
            _inputSurface.gameObject.SetActive(canTouchBoard);
            _board.SetBattleView(state == GameState.Field || state == GameState.Siege || state == GameState.Result, _settings.ReducedMotion || !_board.IsPlayfieldVisible, state == GameState.Result);
            _board.SetPlayfieldVisible(state == GameState.Scout || state == GameState.Draft || state == GameState.Field || state == GameState.Siege || state == GameState.Result);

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
                _playback.Stop();
            }
            if (state != GameState.Draft)
            {
                _boardInput.ClearSelection();
                _ghostOverlay.gameObject.SetActive(false);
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
                    _worldLabels.ClearLabels();
                    _worldLabels.ClearFloaters();
                    RefreshMap(session);
                    break;

                case GameState.Scout:
                    if (stateChanged)
                    {
                        _scoutFeedback = string.Empty;
                    }
                    SyncScoutVisuals(session);
                    RefreshScout(session);
                    break;

                case GameState.Draft:
                    if (stateChanged)
                    {
                        _draftFeedback = string.Empty;
                        _guide.ResetIdleAndRefusals();
                    }
                    SyncDraftVisuals(session);
                    RefreshDraft(session);
                    break;

                case GameState.Field:
                case GameState.Siege:
                    if (stateChanged || !_playback.IsActive)
                    {
                        _playback.BeginFromSession(session);
                    }
                    RefreshBattleHud(session);
                    break;

                case GameState.Result:
                    _playback.ShowResultScene(session);
                    _worldLabels.ClearLabels();
                    _worldLabels.ClearFloaters();
                    if (!_lossRecordedForCurrentResult && session.CurrentNode != null && session.LastBattleResult != null)
                    {
                        _lossRecordedForCurrentResult = true;
                        if (session.LastBattleResult.Stars < 2)
                        {
                            _guide.RecordLoss(session, session.CurrentNode.Id);
                            _save?.Invoke();
                            AudioService.Instance?.PlayLossSting();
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
                    RefreshResult(session);
                    break;
            }

            UpdateWorldLabels();
            RefreshPauseModal();
            RefreshSettingsModal();
        }

        public void Tick(float dt)
        {
            ApplySafeArea(force: false);

            GameSession session = _getSession();
            if (session == null)
            {
                return;
            }

            if (!_pauseOpen && !_settingsOpen)
            {
                _boardInput.TickHold(dt);
            }

            if (session.State == GameState.Draft && !_pauseOpen && !_settingsOpen)
            {
                _guide.TickIdle(dt);
                UpdateGhostHand(dt);
            }
            else if (_ghostOverlay.gameObject.activeSelf)
            {
                _ghostOverlay.gameObject.SetActive(false);
            }

            if (session.State == GameState.Field || session.State == GameState.Siege)
            {
                _playback.Tick(
                    dt,
                    session,
                    _pauseOpen || _settingsOpen,
                    _settings.ReducedMotion,
                    _save,
                    RefreshAll);
                RefreshBattleHud(session);
            }

            _board.TickAnimations(dt, _settings.ReducedMotion);
            _worldLabels.TickFloaters(_board.Camera, dt, _settings.ReducedMotion);
            UpdateWorldLabels();
        }

        public void ForceFinishCurrentBattleInstant()
        {
            GameSession session = _getSession();
            if (session == null)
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
        }

        private void OnLanguageChanged(string lang)
        {
            RefreshLocalizedStaticText();
            RefreshAll();
        }

        private void RefreshLocalizedStaticText()
        {
            string ph = _text.Get(TextKeys.CommonPlaceholder);
            _mapPlaceholderText.text = ph;
            _scoutPlaceholderText.text = ph;
            _draftPlaceholderText.text = ph;
            _battlePlaceholderText.text = ph;
            _resultPlaceholderText.text = ph;

            _mapTitleText.text = _text.Get(TextKeys.MapTitle);
            _mapSettingsBtnText.text = _text.Get(TextKeys.CommonSettings);
            _mapIdleTitleText.text = _text.Get(TextKeys.MapOffline);
            _mapClaimBtnText.text = _text.Get(TextKeys.MapClaim);

            _scoutBackBtnText.text = _text.Get(TextKeys.CommonBack);
            _scoutSettingsBtnText.text = _text.Get(TextKeys.CommonSettings);
            _scoutStartBtnText.text = _text.Get(TextKeys.CommonStart);

            _draftBackBtnText.text = _text.Get(TextKeys.CommonBack);
            _draftPauseBtnText.text = _text.Get(TextKeys.BattlePause);
            _draftReserveLabelText.text = _text.Get(TextKeys.DraftReserve);
            _draftShowMeBtnText.text = _text.Get(TextKeys.DraftShowMe);
            _draftBattleBtnText.text = _text.Get(TextKeys.BattleStart);

            _battlePauseBtnText.text = _text.Get(TextKeys.BattlePause);
            _resultNextBtnText.text = _text.Get(TextKeys.ResultNext);
            _resultRetryBtnText.text = _text.Get(TextKeys.ResultRetry);
            _resultMapBtnText.text = _text.Get(TextKeys.CommonMap);

            _pauseTitleText.text = _text.Get(TextKeys.PauseTitle);
            _pauseResumeBtnText.text = _text.Get(TextKeys.CommonResume);
            _pauseSettingsBtnText.text = _text.Get(TextKeys.CommonSettings);
            _pauseScoutBtnText.text = _text.Get(TextKeys.PauseToScout);
            _pauseMapBtnText.text = _text.Get(TextKeys.CommonMap);

            _settingsTitleText.text = _text.Get(TextKeys.SettingsTitle);
            _settingsLangLabelText.text = _text.Get(TextKeys.SettingsLanguage);
            _settingsLangEnBtnText.text = _text.Get(TextKeys.SettingsLangEn);
            _settingsReplayBtnText.text = _text.Get(TextKeys.SettingsHelp);
            _settingsSupportText.text = _text.Get(TextKeys.SettingsSupport);
            _settingsPrivacyText.text = _text.Get(TextKeys.SettingsPrivacy);
            _settingsCloseBtnText.text = _text.Get(TextKeys.CommonClose);
        }

        private void RefreshMap(GameSession session)
        {
            _mapCoinsText.text = _text.Format(TextKeys.CommonCoins, session.Progress.Coins);
            _mapBannerText.text = _mapBanner;
            _mapBannerText.gameObject.SetActive(!string.IsNullOrEmpty(_mapBanner));

            bool idleUnlocked = session.Progress.IsIdleUnlocked(session.Catalog.Economy);
            _mapIdlePanel.gameObject.SetActive(idleUnlocked);
            if (idleUnlocked)
            {
                int chapters = session.Progress.GetChaptersCompleted(session.Catalog);
                int rate = IdleIncome.GetRatePerHour(chapters, session.Catalog.Economy);
                long now = session.Clock.UtcNowSeconds;
                long elapsed = session.Progress.LastClaimUtc > 0L ? (now - session.Progress.LastClaimUtc) : 0L;
                long cap = IdleIncome.GetCapSeconds(session.Catalog.Economy);
                if (elapsed < 0L) elapsed = 0L;
                if (elapsed > cap) elapsed = cap;
                int preview = now < session.Progress.LastKnownUtc ? 0 : (int)(((long)rate * elapsed) / 3600L);

                _mapIdleMetaText.text = _text.Format(TextKeys.MapIdleRate, rate) + " | " + _text.Format(TextKeys.MapIdleReady, preview);
                _mapIdleStatusText.text = _mapIdleFeedback;
                _mapIdleStatusText.gameObject.SetActive(!string.IsNullOrEmpty(_mapIdleFeedback));
                GreyUiFactory.SetButtonEnabled(_mapClaimBtn, _mapClaimBtnText, preview > 0, primary: preview > 0);
            }

            IReadOnlyList<NodeDef> nodes = session.Catalog.Nodes;
            // Keep UI bounded cleanly (show first 20 nodes or all unlocked + next few; L1-L10 always visible).
            int displayCount = Mathf.Min(nodes.Count, Mathf.Max(20, session.Progress.GetHighestUnlockedLevel(session.Catalog) + 5));

            while (_mapRows.Count < displayCount)
            {
                _mapRows.Add(CreateMapRow(_mapRows.Count));
            }
            for (int i = 0; i < _mapRows.Count; i++)
            {
                bool active = i < displayCount;
                _mapRows[i].Root.SetActive(active);
                if (!active)
                {
                    continue;
                }

                NodeDef node = nodes[i];
                MapNodeRow row = _mapRows[i];
                row.NodeId = node.Id;
                bool unlocked = session.Progress.IsNodeUnlocked(node);
                int stars = session.Progress.GetBestStars(node.Id);
                int pct = session.Progress.GetBestPercent(node.Id);

                row.Label.text = _text.Format(TextKeys.MapNodeRow, node.Id, node.Label);
                if (unlocked)
                {
                    row.Meta.text = _text.Format(TextKeys.CommonStars, stars) + " | " + _text.Format(TextKeys.CommonPercent, pct);
                }
                else
                {
                    row.Meta.text = _text.Get(TextKeys.CommonLocked) + ": " + _text.Format(TextKeys.MapNodeLockedReason, node.Prerequisite, node.PrereqStars);
                }
                GreyUiFactory.SetButtonEnabled(row.Button, row.Label, unlocked, primary: unlocked && stars < 2 && node.Id == session.Progress.GetNextNodeId(session.Catalog));
                row.Meta.color = (unlocked && stars < 2 && node.Id == session.Progress.GetNextNodeId(session.Catalog))
                    ? GreyPalette.TextLight
                    : (unlocked ? GreyPalette.TextDark : GreyPalette.TextMuted);
            }
        }

        private MapNodeRow CreateMapRow(int index)
        {
            Text title;
            Button btn = GreyUiFactory.CreateButton("NodeRow_" + index, _mapContent, string.Empty, out title, false, 52f, 48f, 13);
            title.alignment = TextAnchor.MiddleLeft;
            title.rectTransform.anchorMin = new Vector2(0f, 0.45f);
            title.rectTransform.anchorMax = new Vector2(1f, 1f);
            title.rectTransform.offsetMin = new Vector2(10f, 0f);
            title.rectTransform.offsetMax = new Vector2(-10f, -2f);

            Text meta = GreyUiFactory.CreateText("Meta", btn.transform, string.Empty, 11, TextAnchor.MiddleLeft, GreyPalette.TextDark);
            meta.rectTransform.anchorMin = new Vector2(0f, 0f);
            meta.rectTransform.anchorMax = new Vector2(1f, 0.48f);
            meta.rectTransform.offsetMin = new Vector2(10f, 2f);
            meta.rectTransform.offsetMax = new Vector2(-10f, 0f);

            var row = new MapNodeRow
            {
                Root = btn.gameObject,
                Button = btn,
                Label = title,
                Meta = meta
            };

            btn.onClick.AddListener(() =>
            {
                GameSession s = _getSession();
                if (s == null || string.IsNullOrEmpty(row.NodeId)) return;
                SessionResult res = s.OpenScout(row.NodeId);
                if (res.Success)
                {
                    AudioService.Instance?.PlaySfx(SfxCue.S08_Unlock);
                    _mapBanner = string.Empty;
                    _mapIdleFeedback = string.Empty;
                    _save?.Invoke();
                    RefreshAll();
                }
            });

            return row;
        }

        private void SyncScoutVisuals(GameSession session)
        {
            _board.ClearUnits();
            NodeDef node = session.CurrentNode;
            if (node == null)
            {
                _board.HideFort();
                return;
            }
            _board.SetFort(node.Fort);
            _board.ResetPlayerHighlights(node);
            for (int i = 0; i < node.Enemies.Count; i++)
            {
                EnemySpawnDef e = node.Enemies[i];
                UnitDef unit = session.Catalog.GetUnit(e.UnitId);
                _board.ShowUnit(FieldSim.EnemyIdStart + i, unit, e.Tier, TeamSide.Enemy, _board.GetEnemySlotPosition(e.Slot));
            }
        }

        private void RefreshScout(GameSession session)
        {
            NodeDef node = session.CurrentNode;
            if (node == null) return;

            _scoutTitleText.text = _text.Format(TextKeys.ScoutTitle, node.Id + " " + node.Label);
            _scoutFortRuleText.text = _text.Format(TextKeys.ScoutFortLabel, node.Fort.ToString(), _text.GetFortRuleSentence(node.Fort));
            _scoutEnemyCountText.text = _text.Format(TextKeys.ScoutEnemyCount, node.Enemies.Count);

            if (node.Fort == FortRule.RUNE)
            {
                Faction pref = SeedDeriver.GetRunePreferredFaction(node.Seed);
                _scoutPreferredText.text = _text.Format(TextKeys.ScoutPreferred, _text.GetFactionName(pref));
                _scoutPreferredText.gameObject.SetActive(true);
            }
            else if (node.Fort == FortRule.CRYSTAL)
            {
                Faction pref = SeedDeriver.GetCrystalPreferredFaction(node.Seed, 1);
                _scoutPreferredText.text = _text.Format(TextKeys.ScoutPreferredCycle, _text.GetFactionName(pref));
                _scoutPreferredText.gameObject.SetActive(true);
            }
            else
            {
                _scoutPreferredText.gameObject.SetActive(false);
            }

            _scoutPacksLabelText.text = _text.Format(TextKeys.ScoutPacks, node.PackLimit);
            _scoutDraftPacks.Clear();
            for (int i = 0; i < session.SelectedPacks.Count; i++)
            {
                _scoutDraftPacks.Add(session.SelectedPacks[i]);
            }

            Faction[] allPacks = new Faction[] { Faction.Ember, Faction.Grove, Faction.Frost };
            for (int i = 0; i < 3; i++)
            {
                Faction pack = allPacks[i];
                bool unlocked = UnlockRules.IsPackUnlocked(pack, node.Level);
                bool selected = _scoutDraftPacks.Contains(pack);
                string label = unlocked
                    ? (selected ? ("[" + _text.GetFactionName(pack) + "]") : _text.GetFactionName(pack))
                    : _text.Format(TextKeys.ScoutPackLocked, _text.GetFactionName(pack), UnlockRules.GetPackUnlockLevel(pack));
                _scoutPackTexts[i].text = label;
                GreyUiFactory.SetButtonEnabled(_scoutPackButtons[i], _scoutPackTexts[i], unlocked, primary: selected);
            }

            _scoutFeedbackText.text = _scoutFeedback;
            _scoutFeedbackText.gameObject.SetActive(!string.IsNullOrEmpty(_scoutFeedback));
            GreyUiFactory.SetButtonEnabled(_scoutStartBtn, _scoutStartBtnText, session.SelectedPacks.Count >= 1, primary: true);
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
            _board.SetFort(node.Fort);
            if (_boardInput.SelectedCell.HasValue)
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

        private void RefreshDraft(GameSession session)
        {
            NodeDef node = session.CurrentNode;
            DraftSession draft = session.CurrentDraft;
            if (node == null || draft == null) return;

            _draftTitleText.text = _text.Format(TextKeys.DraftTitle, node.Id);

            bool hasShop = node.Level >= 3;
            _draftCreditsText.gameObject.SetActive(hasShop);
            _draftCreditsText.text = _text.Format(TextKeys.CommonCredits, draft.Credits);

            string tipKey = _guide.GetDefaultTipKeyForLevel(node);
            GuideSuggestion suggestion = _guide.ComputeSuggestion(session);
            if (suggestion != null && !string.IsNullOrEmpty(suggestion.TipKey))
            {
                tipKey = suggestion.TipKey;
            }
            _draftTipText.text = !string.IsNullOrEmpty(tipKey) ? _text.Get(tipKey) : string.Empty;
            _draftTipText.gameObject.SetActive(!string.IsNullOrEmpty(_draftTipText.text));

            for (int i = 0; i < 3; i++)
            {
                Button btn = _offerButtons[i];
                if (!hasShop)
                {
                    btn.gameObject.SetActive(false);
                    continue;
                }
                btn.gameObject.SetActive(true);

                if (draft.ShopClosed || i >= draft.Offers.Count)
                {
                    _offerTitleTexts[i].text = _text.Get(TextKeys.DraftOfferSoldOut);
                    _offerMetaTexts[i].text = _text.Get(TextKeys.DraftShopClosed);
                    GreyUiFactory.SetButtonEnabled(btn, _offerTitleTexts[i], false, false);
                    _offerMetaTexts[i].color = GreyPalette.TextMuted;
                    continue;
                }

                string unitId = draft.Offers[i];
                UnitDef unit = session.Catalog.GetUnit(unitId);
                bool isMatch = IsMatchOffer(draft, node.MaxTier, unitId);
                string matchTag = isMatch ? (" " + _text.Get(TextKeys.CommonMatch)) : string.Empty;
                _offerTitleTexts[i].text = _text.Format(TextKeys.UnitOffer, unit != null ? unit.Name : unitId) + matchTag;
                _offerMetaTexts[i].text = unit != null
                    ? _text.Format(TextKeys.UnitOfferMeta, _text.GetFactionName(unit.Faction), _text.GetRoleName(unit.Role))
                    : unitId;
                bool canBuy = draft.Credits > 0;
                GreyUiFactory.SetButtonEnabled(btn, _offerTitleTexts[i], canBuy, primary: isMatch && canBuy);
                _offerMetaTexts[i].color = isMatch && canBuy ? GreyPalette.TextLight : (canBuy ? GreyPalette.TextDark : GreyPalette.TextMuted);
            }

            bool showMe = _guide.IsShowMeAvailable(session);
            _draftShowMeBtn.gameObject.SetActive(showMe);

            GreyUiFactory.SetButtonEnabled(_draftBattleBtn, _draftBattleBtnText, draft.CanStartBattle, primary: draft.CanStartBattle);

            _draftFeedbackText.text = _draftFeedback;
            _draftFeedbackText.gameObject.SetActive(!string.IsNullOrEmpty(_draftFeedback));
        }

        private void RefreshBattleHud(GameSession session)
        {
            NodeDef node = session.CurrentNode;
            if (node == null) return;

            bool isSiege = session.State == GameState.Siege;
            _battlePhaseText.text = _text.Get(isSiege ? TextKeys.BattleSiege : TextKeys.BattleField);
            _battleCounterText.text = isSiege
                ? _text.Format(TextKeys.BattleBeat, _playback.CurrentBeat, _playback.MaxBeat)
                : _text.Format(TextKeys.BattleTick, _playback.CurrentTick, _playback.MaxTick);
            _battleSpeedBtnText.text = _text.Get(_playback.Speed >= 2 ? TextKeys.BattleSpeed2x : TextKeys.BattleSpeed1x);

            Faction? pref = _playback.GetCurrentPreferredFaction(node);
            if (pref.HasValue)
            {
                _battlePrefText.text = _text.Format(TextKeys.ScoutPreferred, _text.GetFactionName(pref.Value));
                _battlePrefText.gameObject.SetActive(true);
            }
            else
            {
                _battlePrefText.gameObject.SetActive(false);
            }

            if (node.Fort == FortRule.TWIN)
            {
                _battleSingleBar.gameObject.SetActive(false);
                _battleTwinRow.gameObject.SetActive(true);
                float lr = _playback.LeftGoal > 0 ? (float)_playback.LeftProgress / _playback.LeftGoal : 1f;
                float rr = _playback.RightGoal > 0 ? (float)_playback.RightProgress / _playback.RightGoal : 1f;
                GreyUiFactory.SetProgressBar(_battleLeftFill, lr);
                GreyUiFactory.SetProgressBar(_battleRightFill, rr);
                _battleLeftCaption.text = _playback.LeftProgress + "/" + _playback.LeftGoal;
                _battleRightCaption.text = _playback.RightProgress + "/" + _playback.RightGoal;
            }
            else
            {
                _battleSingleBar.gameObject.SetActive(true);
                _battleTwinRow.gameObject.SetActive(false);
                float r = _playback.SiegeGoal > 0 ? (float)_playback.SiegeProgress / _playback.SiegeGoal : 1f;
                GreyUiFactory.SetProgressBar(_battleSingleFill, r);
                _battleSingleCaption.text = _text.Format(TextKeys.FortProgress, node.Fort.ToString(), _playback.SiegeProgress, _playback.SiegeGoal);
            }
        }

        private void RefreshResult(GameSession session)
        {
            NodeDef node = session.CurrentNode;
            BattleResult result = session.LastBattleResult;
            if (node == null || result == null) return;

            bool won = result.Stars >= 2;
            _resultTitleText.text = _text.Get(won ? TextKeys.ResultComplete : TextKeys.ResultPartial);
            _resultStarsText.text = _text.Format(TextKeys.CommonStars, result.Stars);
            _resultPercentText.text = _text.Format(TextKeys.CommonPercent, result.Percent);
            _resultSurviveText.text = _text.Format(TextKeys.ResultSurviveCount, _text.Get(TextKeys.ResultSurvive), result.LivingPlayers, result.InitialPlayers);
            _resultCoinsText.text = _text.Format(TextKeys.ResultCoinsEarned, session.LastCoinsPaid) + " (" + _text.Format(TextKeys.CommonCoins, session.Progress.Coins) + ")";
            _resultBestText.text = _text.Format(TextKeys.ResultBest, session.Progress.GetBestStars(node.Id), session.Progress.GetBestPercent(node.Id));

            NodeDef nextNode = FindNextNode(session.Catalog, node);
            bool nextUnlocked = nextNode != null && session.Progress.IsNodeUnlocked(nextNode);
            GreyUiFactory.SetButtonEnabled(_resultNextBtn, _resultNextBtnText, nextUnlocked, primary: nextUnlocked);

            if (!nextUnlocked)
            {
                _resultNoteText.text = _guide.GetLossCount(session, node.Id) >= GuideController.LossHelpThreshold
                    ? _text.Get(TextKeys.ResultHelpAvailable)
                    : _text.Get(TextKeys.ResultNextLocked);
                _resultNoteText.gameObject.SetActive(true);
            }
            else
            {
                _resultNoteText.gameObject.SetActive(false);
            }
        }

        private void RefreshPauseModal()
        {
            if (!_pauseOpen) return;
            GameSession session = _getSession();
            bool inNode = session != null && (session.State == GameState.Draft || session.State == GameState.Field || session.State == GameState.Siege);
            _pauseScoutBtn.gameObject.SetActive(inNode);
        }

        private void RefreshSettingsModal()
        {
            if (!_settingsOpen) return;
            string on = _text.Get(TextKeys.CommonOn);
            string off = _text.Get(TextKeys.CommonOff);
            _settingsSoundBtnText.text = _text.Get(TextKeys.SettingsSound) + ": " + (_settings.SoundOn ? on : off);
            _settingsMusicBtnText.text = _text.Get(TextKeys.SettingsMusic) + ": " + (_settings.MusicOn ? on : off);
            _settingsVibrationBtnText.text = _text.Get(TextKeys.SettingsVibration) + ": " + (_settings.VibrationOn ? on : off);
            _settingsReducedMotionBtnText.text = _text.Get(TextKeys.SettingsReducedMotion) + ": " + (_settings.ReducedMotion ? on : off);
            _settingsStatusText.text = _settingsStatus;
            _settingsStatusText.gameObject.SetActive(!string.IsNullOrEmpty(_settingsStatus));
        }

        private void UpdateWorldLabels()
        {
            GameSession session = _getSession();
            if (session == null)
            {
                _worldLabels.ClearLabels();
                return;
            }

            if (session.State != GameState.Scout && session.State != GameState.Draft && session.State != GameState.Field && session.State != GameState.Siege)
            {
                _worldLabels.ClearLabels();
                return;
            }

            Camera cam = _board.Camera;
            _worldLabels.BeginFrame();
            NodeDef node = session.CurrentNode;

            if (node != null && _board.FortVisual != null && _board.FortVisual.Root.activeSelf)
            {
                string fortLabel;
                if (session.State == GameState.Field || session.State == GameState.Siege)
                {
                    fortLabel = node.Fort == FortRule.TWIN
                        ? _text.Format(TextKeys.FortTwinProgress, node.Fort.ToString(), _playback.LeftProgress, _playback.LeftGoal, _playback.RightProgress, _playback.RightGoal)
                        : _text.Format(TextKeys.FortProgress, node.Fort.ToString(), _playback.SiegeProgress, _playback.SiegeGoal);
                }
                else
                {
                    fortLabel = _text.Format(TextKeys.FortProgress, node.Fort.ToString(), 0, node.FortGoal);
                }
                _worldLabels.PlaceLabel(cam, _board.FortVisual.GetWorldLabelPosition(), fortLabel, darkStyle: true, width: 120f, height: 22f);
            }

            int? inspectedId = _boardInput.InspectedUnitId;

            if (session.State == GameState.Scout && node != null)
            {
                for (int i = 0; i < node.Enemies.Count; i++)
                {
                    int uid = FieldSim.EnemyIdStart + i;
                    EnemySpawnDef e = node.Enemies[i];
                    UnitVisual v;
                    if (!_board.TryGetUnitVisual(uid, out v) || !v.Root.activeSelf) continue;
                    UnitDef u = session.Catalog.GetUnit(e.UnitId);
                    TierDef t = session.Catalog.GetTier(e.Tier);
                    int hp = (u != null && t != null) ? FixedMath.SquadHp(u, t) : 0;
                    _worldLabels.PlaceUnitBar(cam, v.GetWorldFootPosition(), u != null ? u.Faction : Faction.Ember, e.Tier, hp, hp, 0, isEnemy: true);
                    if (inspectedId.HasValue && inspectedId.Value == uid)
                    {
                        _worldLabels.PlaceLabel(cam, v.GetWorldLabelPosition(), FormatUnitLabel(u, e.Tier, hp, hp, 0), darkStyle: true, width: 92f, height: 32f);
                    }
                }
            }
            else if (session.State == GameState.Draft && node != null && session.CurrentDraft != null)
            {
                for (int i = 0; i < node.Enemies.Count; i++)
                {
                    int uid = FieldSim.EnemyIdStart + i;
                    EnemySpawnDef e = node.Enemies[i];
                    UnitVisual v;
                    if (!_board.TryGetUnitVisual(uid, out v) || !v.Root.activeSelf) continue;
                    UnitDef u = session.Catalog.GetUnit(e.UnitId);
                    TierDef t = session.Catalog.GetTier(e.Tier);
                    int hp = (u != null && t != null) ? FixedMath.SquadHp(u, t) : 0;
                    _worldLabels.PlaceUnitBar(cam, v.GetWorldFootPosition(), u != null ? u.Faction : Faction.Ember, e.Tier, hp, hp, 0, isEnemy: true);
                    if (inspectedId.HasValue && inspectedId.Value == uid)
                    {
                        _worldLabels.PlaceLabel(cam, v.GetWorldLabelPosition(), FormatUnitLabel(u, e.Tier, hp, hp, 0), darkStyle: true, width: 92f, height: 32f);
                    }
                }
                for (int i = 0; i < session.CurrentDraft.Squads.Count; i++)
                {
                    DraftSquad s = session.CurrentDraft.Squads[i];
                    UnitVisual v;
                    if (!_board.TryGetUnitVisual(s.Id, out v) || !v.Root.activeSelf) continue;
                    UnitDef u = session.Catalog.GetUnit(s.UnitId);
                    TierDef t = session.Catalog.GetTier(s.Tier);
                    int maxHp = (u != null && t != null) ? FixedMath.SquadHp(u, t) : s.Hp;
                    _worldLabels.PlaceUnitBar(cam, v.GetWorldFootPosition(), u != null ? u.Faction : Faction.Ember, s.Tier, s.Hp, maxHp, 0, isEnemy: false);
                    if (inspectedId.HasValue && inspectedId.Value == s.Id)
                    {
                        _worldLabels.PlaceLabel(cam, v.GetWorldLabelPosition(), FormatUnitLabel(u, s.Tier, s.Hp, maxHp, 0), darkStyle: false, width: 92f, height: 32f);
                    }
                }
            }
            else if (session.State == GameState.Field || session.State == GameState.Siege)
            {
                foreach (KeyValuePair<int, VisualCombatantState> kv in _playback.Units)
                {
                    VisualCombatantState u = kv.Value;
                    if (!u.Alive) continue;
                    UnitVisual v;
                    if (!_board.TryGetUnitVisual(u.Id, out v) || !v.Root.activeSelf) continue;
                    _worldLabels.PlaceUnitBar(cam, v.GetWorldFootPosition(), u.Unit != null ? u.Unit.Faction : Faction.Ember, u.Tier, u.Hp, u.MaxHp, u.Shield, isEnemy: u.Side == TeamSide.Enemy);
                    if (inspectedId.HasValue && inspectedId.Value == u.Id)
                    {
                        _worldLabels.PlaceLabel(cam, v.GetWorldLabelPosition(), FormatUnitLabel(u.Unit, u.Tier, u.Hp, u.MaxHp, u.Shield), darkStyle: u.Side == TeamSide.Enemy, width: 92f, height: 32f);
                    }
                }
            }

            _worldLabels.EndFrame();
        }

        private string FormatUnitLabel(UnitDef unit, int tier, int hp, int maxHp, int shield)
        {
            string line1 = unit != null
                ? _text.Format(TextKeys.UnitLabel, _text.GetFactionName(unit.Faction), _text.GetRoleName(unit.Role), tier)
                : _text.Format(TextKeys.CommonTier, tier);
            string line2 = shield > 0
                ? _text.Format(TextKeys.UnitHpShield, hp, maxHp, shield)
                : _text.Format(TextKeys.UnitHp, hp, maxHp);
            return line1 + "\n" + line2;
        }

        private void UpdateGhostHand(float dt)
        {
            GameSession session = _getSession();
            if (!_guide.ShouldShowGhostHand(session))
            {
                _ghostOverlay.gameObject.SetActive(false);
                return;
            }

            GuideSuggestion suggestion = _guide.ComputeSuggestion(session);
            if (suggestion == null || suggestion.Kind == GuideActionKind.None)
            {
                _ghostOverlay.gameObject.SetActive(false);
                return;
            }

            _ghostOverlay.gameObject.SetActive(true);
            _ghostAnimTime += dt;
            float t = _settings.ReducedMotion ? 0.5f : Mathf.Repeat(_ghostAnimTime * 0.85f, 1f);

            Camera cam = _board.Camera;
            if (suggestion.Kind == GuideActionKind.DragSquad)
            {
                Vector3 fromWorld = _board.GetPlayerCellPosition(suggestion.FromCell) + Vector3.up * 0.6f;
                Vector3 toWorld = _board.GetPlayerCellPosition(suggestion.ToCell) + Vector3.up * 0.6f;
                Vector2 fromLocal;
                Vector2 toLocal;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(_ghostOverlay, cam.WorldToScreenPoint(fromWorld), cam, out fromLocal);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(_ghostOverlay, cam.WorldToScreenPoint(toWorld), cam, out toLocal);
                _ghostBox.localPosition = Vector2.Lerp(fromLocal, toLocal, t);
                _ghostLabel.text = _text.Get(TextKeys.DraftGuideDrag);
            }
            else if (suggestion.Kind == GuideActionKind.BuyOffer)
            {
                RectTransform target = (RectTransform)_offerButtons[Mathf.Clamp(suggestion.OfferIndex, 0, 2)].transform;
                Vector2 local;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    _ghostOverlay,
                    RectTransformUtility.WorldToScreenPoint(cam, target.position),
                    cam,
                    out local);
                float bob = _settings.ReducedMotion ? 0f : Mathf.Sin(_ghostAnimTime * 6f) * 6f;
                _ghostBox.localPosition = local + new Vector2(0f, 30f + bob);
                _ghostLabel.text = _text.Get(TextKeys.DraftGuideTap);
            }
            else if (suggestion.Kind == GuideActionKind.TapBattle)
            {
                RectTransform target = (RectTransform)_draftBattleBtn.transform;
                Vector2 local;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    _ghostOverlay,
                    RectTransformUtility.WorldToScreenPoint(cam, target.position),
                    cam,
                    out local);
                float bob = _settings.ReducedMotion ? 0f : Mathf.Sin(_ghostAnimTime * 6f) * 6f;
                _ghostBox.localPosition = local + new Vector2(0f, 30f + bob);
                _ghostLabel.text = _text.Get(TextKeys.DraftGuideTap);
            }
        }

        private void OnDraftMoveCompleted(DraftResult result, CellRef from, CellRef to)
        {
            GameSession session = _getSession();
            if (session == null) return;

            Vector3 fromWorld = _board.GetPlayerCellPosition(from);
            int targetSquadId = -1;
            UnitDef mergedUnit = null;
            int mergedTier = 1;

            if (result.Success)
            {
                _draftFeedback = string.Empty;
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
                _draftFeedback = _text.GetDraftErrorMessage(result.Code);
                _guide.RecordRefusedDrop();
                AudioService.Instance?.PlaySfx(SfxCue.S03_Refused);
            }

            _save?.Invoke();
            SyncDraftVisuals(session);
            if (result.Success && targetSquadId >= 0)
            {
                if (result.Merged)
                {
                    _board.TriggerMergePop(targetSquadId, fromWorld, mergedUnit, mergedTier, _settings.ReducedMotion);
                }
                else
                {
                    _board.TriggerDropSquash(targetSquadId, _settings.ReducedMotion);
                }
            }
            RefreshDraft(session);
            UpdateWorldLabels();
        }

        private void OnBuyOfferClicked(int offerIndex)
        {
            GameSession session = _getSession();
            if (session == null || session.State != GameState.Draft) return;
            _guide.ResetIdleAndRefusals();

            DraftResult res = session.BuyOffer(offerIndex);
            if (res.Success)
            {
                _draftFeedback = string.Empty;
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
                _draftFeedback = _text.GetDraftErrorMessage(res.Code);
                _guide.RecordRefusedDrop();
                AudioService.Instance?.PlaySfx(SfxCue.S03_Refused);
            }

            _save?.Invoke();
            SyncDraftVisuals(session);
            RefreshDraft(session);
            UpdateWorldLabels();
        }

        private void OnShowMeClicked()
        {
            GameSession session = _getSession();
            if (session == null || session.State != GameState.Draft) return;
            GuideSuggestion s = _guide.ComputeSuggestion(session);
            if (s == null) return;

            if (s.Kind == GuideActionKind.DragSquad)
            {
                DraftResult res = session.MoveOrMerge(s.FromCell, s.ToCell);
                OnDraftMoveCompleted(res, s.FromCell, s.ToCell);
            }
            else if (s.Kind == GuideActionKind.BuyOffer)
            {
                OnBuyOfferClicked(s.OfferIndex);
            }
            else if (s.Kind == GuideActionKind.TapBattle)
            {
                OnStartBattleClicked();
            }
        }

        private void OnStartBattleClicked()
        {
            GameSession session = _getSession();
            if (session == null || session.State != GameState.Draft) return;

            SessionResult res = session.StartBattle();
            if (!res.Success)
            {
                _draftFeedback = _text.Get(TextKeys.ErrorNeedOneSquad);
                _guide.RecordRefusedDrop();
                AudioService.Instance?.PlaySfx(SfxCue.S03_Refused);
                RefreshDraft(session);
                return;
            }

            AudioService.Instance?.PlaySfx(SfxCue.S09_Press);
            _draftFeedback = string.Empty;
            _guide.MarkL1Step(session, false, false, true);
            _save?.Invoke();
            RefreshAll();
        }

        private void OnTogglePackClicked(Faction pack)
        {
            GameSession session = _getSession();
            if (session == null || session.State != GameState.Scout || session.CurrentNode == null) return;

            NodeDef node = session.CurrentNode;
            if (!UnlockRules.IsPackUnlocked(pack, node.Level)) return;

            var chosen = new List<Faction>(session.SelectedPacks);
            if (node.PackLimit <= 1)
            {
                chosen.Clear();
                chosen.Add(pack);
            }
            else
            {
                if (chosen.Contains(pack))
                {
                    if (chosen.Count > 1)
                    {
                        chosen.Remove(pack);
                    }
                }
                else
                {
                    if (chosen.Count >= node.PackLimit)
                    {
                        chosen.RemoveAt(0);
                    }
                    chosen.Add(pack);
                }
            }

            SessionResult res = session.SelectPacks(chosen);
            if (res.Success)
            {
                AudioService.Instance?.PlaySfx(SfxCue.S13_Strap);
                _scoutFeedback = string.Empty;
                _save?.Invoke();
            }
            else
            {
                AudioService.Instance?.PlaySfx(SfxCue.S03_Refused);
                _scoutFeedback = _text.Format(TextKeys.ErrorPackLimit, node.PackLimit);
            }
            RefreshScout(session);
        }

        private static bool IsMatchOffer(DraftSession draft, int maxTier, string unitId)
        {
            if (maxTier < 2) return false;
            for (int i = 0; i < draft.Squads.Count; i++)
            {
                DraftSquad s = draft.Squads[i];
                if (s.Tier == 1 && string.Equals(s.UnitId, unitId, StringComparison.Ordinal))
                {
                    return true;
                }
            }
            return false;
        }

        private static NodeDef FindNextNode(ContentCatalog catalog, NodeDef current)
        {
            if (catalog == null || current == null) return null;
            for (int i = 0; i < catalog.Nodes.Count; i++)
            {
                if (catalog.Nodes[i].Level == current.Level + 1)
                {
                    return catalog.Nodes[i];
                }
            }
            return null;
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

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        // ---- Screen builders ----

        private RectTransform BuildMapScreen(
            out Text placeholder,
            out Text title,
            out Text coins,
            out Text settingsBtnText,
            out Text bannerText,
            out RectTransform idlePanel,
            out Text idleTitle,
            out Text idleMeta,
            out Text idleStatus,
            out Button claimBtn,
            out Text claimBtnText,
            out ScrollRect scroll,
            out RectTransform content)
        {
            RectTransform root = GreyUiFactory.CreateStretchPanel("S01_Map", _safeAreaRect, GreyPalette.Bg, true);

            // Header
            Image header = GreyUiFactory.CreateBox("Header", root, GreyPalette.Panel, true, false);
            header.rectTransform.anchorMin = new Vector2(0f, 1f);
            header.rectTransform.anchorMax = new Vector2(1f, 1f);
            header.rectTransform.pivot = new Vector2(0.5f, 1f);
            header.rectTransform.sizeDelta = new Vector2(0f, 84f);

            placeholder = GreyUiFactory.CreateText("Placeholder", header.transform, _text.Get(TextKeys.CommonPlaceholder), 9, TextAnchor.UpperLeft, GreyPalette.TextMuted, FontStyle.Bold);
            placeholder.rectTransform.anchorMin = new Vector2(0f, 1f);
            placeholder.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            placeholder.rectTransform.pivot = new Vector2(0f, 1f);
            placeholder.rectTransform.anchoredPosition = new Vector2(8f, -4f);
            placeholder.rectTransform.sizeDelta = new Vector2(120f, 14f);

            title = GreyUiFactory.CreateText("Title", header.transform, _text.Get(TextKeys.MapTitle), 17, TextAnchor.MiddleLeft, GreyPalette.TextDark, FontStyle.Bold);
            title.rectTransform.anchorMin = new Vector2(0f, 0.35f);
            title.rectTransform.anchorMax = new Vector2(0.65f, 0.85f);
            title.rectTransform.offsetMin = new Vector2(10f, 0f);
            title.rectTransform.offsetMax = new Vector2(0f, 0f);

            coins = GreyUiFactory.CreateText("Coins", header.transform, string.Empty, 13, TextAnchor.MiddleLeft, GreyPalette.TextDark, FontStyle.Bold);
            coins.rectTransform.anchorMin = new Vector2(0f, 0f);
            coins.rectTransform.anchorMax = new Vector2(0.65f, 0.38f);
            coins.rectTransform.offsetMin = new Vector2(10f, 2f);
            coins.rectTransform.offsetMax = new Vector2(0f, 0f);

            Button settingsBtn = GreyUiFactory.CreateButton("SettingsBtn", header.transform, _text.Get(TextKeys.CommonSettings), out settingsBtnText, false, 48f, 88f, 12);
            RectTransform srt = (RectTransform)settingsBtn.transform;
            srt.anchorMin = new Vector2(1f, 0.5f);
            srt.anchorMax = new Vector2(1f, 0.5f);
            srt.pivot = new Vector2(1f, 0.5f);
            srt.anchoredPosition = new Vector2(-8f, -4f);
            srt.sizeDelta = new Vector2(90f, 48f);
            settingsBtn.onClick.AddListener(OpenSettings);

            // Body stack below header
            RectTransform body = GreyUiFactory.CreateRect("Body", root);
            body.anchorMin = new Vector2(0f, 0f);
            body.anchorMax = new Vector2(1f, 1f);
            body.offsetMin = new Vector2(0f, 0f);
            body.offsetMax = new Vector2(0f, -84f);

            VerticalLayoutGroup vlg = body.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(8, 8, 8, 8);
            vlg.spacing = 6f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            bannerText = GreyUiFactory.CreateText("Banner", body, string.Empty, 11, TextAnchor.MiddleCenter, GreyPalette.TextDark);
            LayoutElement bannerLe = bannerText.gameObject.AddComponent<LayoutElement>();
            bannerLe.minHeight = 20f;

            // Idle income panel (shown from L4)
            Image idleBg = GreyUiFactory.CreateBox("IdlePanel", body, GreyPalette.PanelDark, true, false);
            idlePanel = idleBg.rectTransform;
            LayoutElement idleLe = idlePanel.gameObject.AddComponent<LayoutElement>();
            idleLe.minHeight = 64f;
            idleLe.preferredHeight = 64f;

            HorizontalLayoutGroup ihlg = idlePanel.gameObject.AddComponent<HorizontalLayoutGroup>();
            ihlg.padding = new RectOffset(8, 8, 6, 6);
            ihlg.spacing = 8f;
            ihlg.childAlignment = TextAnchor.MiddleCenter;
            ihlg.childControlWidth = true;
            ihlg.childControlHeight = true;
            ihlg.childForceExpandWidth = false;
            ihlg.childForceExpandHeight = false;

            RectTransform idleLeft = GreyUiFactory.CreateRect("IdleLeft", idlePanel);
            LayoutElement ile = idleLeft.gameObject.AddComponent<LayoutElement>();
            ile.flexibleWidth = 1f;
            VerticalLayoutGroup ivlg = idleLeft.gameObject.AddComponent<VerticalLayoutGroup>();
            ivlg.childControlWidth = true;
            ivlg.childControlHeight = true;
            ivlg.childForceExpandWidth = true;
            ivlg.childForceExpandHeight = false;
            idleTitle = GreyUiFactory.CreateText("Title", idleLeft, _text.Get(TextKeys.MapOffline), 12, TextAnchor.MiddleLeft, GreyPalette.TextDark, FontStyle.Bold);
            idleMeta = GreyUiFactory.CreateText("Meta", idleLeft, string.Empty, 11, TextAnchor.MiddleLeft, GreyPalette.TextDark);
            idleStatus = GreyUiFactory.CreateText("Status", idleLeft, string.Empty, 10, TextAnchor.MiddleLeft, GreyPalette.TextMuted);

            claimBtn = GreyUiFactory.CreateButton("ClaimBtn", idlePanel, _text.Get(TextKeys.MapClaim), out claimBtnText, true, 48f, 108f, 12);
            LayoutElement claimLe = claimBtn.GetComponent<LayoutElement>();
            claimLe.preferredWidth = 108f;
            claimBtn.onClick.AddListener(() =>
            {
                GameSession s = _getSession();
                if (s == null) return;
                IdleClaimResult res = s.ClaimIdleIncome();
                if (res.ClockRolledBack)
                {
                    _mapIdleFeedback = _text.Get(TextKeys.MapIdleRollback);
                }
                else
                {
                    _mapIdleFeedback = _text.Format(TextKeys.MapIdleClaimed, res.CoinsPaid);
                    if (res.CoinsPaid > 0) AudioService.Instance?.PlaySfx(SfxCue.S07_Coins);
                }
                _save?.Invoke();
                RefreshMap(s);
            });

            scroll = GreyUiFactory.CreateVerticalScroll("NodeScroll", body, out content);
            LayoutElement scrollLe = scroll.gameObject.AddComponent<LayoutElement>();
            scrollLe.flexibleHeight = 1f;
            scrollLe.minHeight = 200f;

            return root;
        }

        private RectTransform BuildScoutScreen(
            out Text placeholder,
            out Text title,
            out Text backBtnText,
            out Text settingsBtnText,
            out Text fortRule,
            out Text preferred,
            out Text enemyCount,
            out Text packsLabel,
            out Button startBtn,
            out Text startBtnText,
            out Text feedback)
        {
            RectTransform root = GreyUiFactory.CreateRect("S02_S03_Scout", _safeAreaRect);
            StretchFull(root);

            // Top bar
            Image top = GreyUiFactory.CreateBox("TopBar", root, GreyPalette.Panel, true, true);
            top.rectTransform.anchorMin = new Vector2(0f, 1f);
            top.rectTransform.anchorMax = new Vector2(1f, 1f);
            top.rectTransform.pivot = new Vector2(0.5f, 1f);
            top.rectTransform.sizeDelta = new Vector2(0f, 132f);

            placeholder = GreyUiFactory.CreateText("Placeholder", top.transform, _text.Get(TextKeys.CommonPlaceholder), 9, TextAnchor.UpperCenter, GreyPalette.TextMuted, FontStyle.Bold);
            placeholder.rectTransform.anchorMin = new Vector2(0.3f, 1f);
            placeholder.rectTransform.anchorMax = new Vector2(0.7f, 1f);
            placeholder.rectTransform.pivot = new Vector2(0.5f, 1f);
            placeholder.rectTransform.anchoredPosition = new Vector2(0f, -2f);
            placeholder.rectTransform.sizeDelta = new Vector2(0f, 14f);

            Button backBtn = GreyUiFactory.CreateButton("BackBtn", top.transform, _text.Get(TextKeys.CommonBack), out backBtnText, false, 48f, 64f, 12);
            RectTransform brt = (RectTransform)backBtn.transform;
            brt.anchorMin = new Vector2(0f, 1f);
            brt.anchorMax = new Vector2(0f, 1f);
            brt.pivot = new Vector2(0f, 1f);
            brt.anchoredPosition = new Vector2(6f, -14f);
            brt.sizeDelta = new Vector2(68f, 48f);
            backBtn.onClick.AddListener(() =>
            {
                GameSession s = _getSession();
                if (s == null) return;
                s.ReturnToMap();
                _save?.Invoke();
                RefreshAll();
            });

            Button settingsBtn = GreyUiFactory.CreateButton("SettingsBtn", top.transform, _text.Get(TextKeys.CommonSettings), out settingsBtnText, false, 48f, 76f, 11);
            RectTransform srt = (RectTransform)settingsBtn.transform;
            srt.anchorMin = new Vector2(1f, 1f);
            srt.anchorMax = new Vector2(1f, 1f);
            srt.pivot = new Vector2(1f, 1f);
            srt.anchoredPosition = new Vector2(-6f, -14f);
            srt.sizeDelta = new Vector2(78f, 48f);
            settingsBtn.onClick.AddListener(OpenSettings);

            title = GreyUiFactory.CreateText("Title", top.transform, string.Empty, 14, TextAnchor.MiddleCenter, GreyPalette.TextDark, FontStyle.Bold);
            title.rectTransform.anchorMin = new Vector2(0f, 1f);
            title.rectTransform.anchorMax = new Vector2(1f, 1f);
            title.rectTransform.pivot = new Vector2(0.5f, 1f);
            title.rectTransform.anchoredPosition = new Vector2(0f, -18f);
            title.rectTransform.sizeDelta = new Vector2(-168f, 40f);

            fortRule = GreyUiFactory.CreateText("FortRule", top.transform, string.Empty, 11, TextAnchor.MiddleCenter, GreyPalette.TextDark);
            fortRule.rectTransform.anchorMin = new Vector2(0f, 0f);
            fortRule.rectTransform.anchorMax = new Vector2(1f, 0f);
            fortRule.rectTransform.pivot = new Vector2(0.5f, 0f);
            fortRule.rectTransform.anchoredPosition = new Vector2(0f, 26f);
            fortRule.rectTransform.sizeDelta = new Vector2(-16f, 40f);

            preferred = GreyUiFactory.CreateText("Preferred", top.transform, string.Empty, 11, TextAnchor.MiddleLeft, GreyPalette.TextDark, FontStyle.Bold);
            preferred.rectTransform.anchorMin = new Vector2(0f, 0f);
            preferred.rectTransform.anchorMax = new Vector2(0.6f, 0f);
            preferred.rectTransform.pivot = new Vector2(0f, 0f);
            preferred.rectTransform.anchoredPosition = new Vector2(10f, 4f);
            preferred.rectTransform.sizeDelta = new Vector2(0f, 20f);

            enemyCount = GreyUiFactory.CreateText("EnemyCount", top.transform, string.Empty, 11, TextAnchor.MiddleRight, GreyPalette.TextDark);
            enemyCount.rectTransform.anchorMin = new Vector2(0.6f, 0f);
            enemyCount.rectTransform.anchorMax = new Vector2(1f, 0f);
            enemyCount.rectTransform.pivot = new Vector2(1f, 0f);
            enemyCount.rectTransform.anchoredPosition = new Vector2(-10f, 4f);
            enemyCount.rectTransform.sizeDelta = new Vector2(0f, 20f);

            // Bottom bar
            Image bot = GreyUiFactory.CreateBox("BottomBar", root, GreyPalette.Panel, true, true);
            bot.rectTransform.anchorMin = new Vector2(0f, 0f);
            bot.rectTransform.anchorMax = new Vector2(1f, 0f);
            bot.rectTransform.pivot = new Vector2(0.5f, 0f);
            bot.rectTransform.sizeDelta = new Vector2(0f, 166f);

            VerticalLayoutGroup bvlg = bot.gameObject.AddComponent<VerticalLayoutGroup>();
            bvlg.padding = new RectOffset(8, 8, 6, 8);
            bvlg.spacing = 6f;
            bvlg.childControlWidth = true;
            bvlg.childControlHeight = true;
            bvlg.childForceExpandWidth = true;
            bvlg.childForceExpandHeight = false;

            packsLabel = GreyUiFactory.CreateText("PacksLabel", bot.transform, string.Empty, 12, TextAnchor.MiddleLeft, GreyPalette.TextDark, FontStyle.Bold);
            LayoutElement pl = packsLabel.gameObject.AddComponent<LayoutElement>();
            pl.minHeight = 20f;
            pl.preferredHeight = 20f;

            RectTransform packRow = GreyUiFactory.CreateRect("PackRow", bot.transform);
            LayoutElement prl = packRow.gameObject.AddComponent<LayoutElement>();
            prl.minHeight = 48f;
            prl.preferredHeight = 48f;
            HorizontalLayoutGroup hlg = packRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 6f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            Faction[] allPacks = new Faction[] { Faction.Ember, Faction.Grove, Faction.Frost };
            for (int i = 0; i < 3; i++)
            {
                Faction pack = allPacks[i];
                Text pt;
                Button pb = GreyUiFactory.CreateButton("Pack_" + pack, packRow, _text.GetFactionName(pack), out pt, false, 48f, 48f, 12);
                pb.onClick.AddListener(() => OnTogglePackClicked(pack));
                _scoutPackButtons[i] = pb;
                _scoutPackTexts[i] = pt;
            }

            feedback = GreyUiFactory.CreateText("Feedback", bot.transform, string.Empty, 11, TextAnchor.MiddleCenter, GreyPalette.TextDark);
            LayoutElement fl = feedback.gameObject.AddComponent<LayoutElement>();
            fl.minHeight = 16f;

            startBtn = GreyUiFactory.CreateButton("StartBtn", bot.transform, _text.Get(TextKeys.CommonStart), out startBtnText, true, 50f, 100f, 15);
            startBtn.onClick.AddListener(() =>
            {
                GameSession s = _getSession();
                if (s == null) return;
                SessionResult res = s.EnterDraft();
                if (res.Success)
                {
                    _scoutFeedback = string.Empty;
                    _save?.Invoke();
                    RefreshAll();
                }
                else
                {
                    _scoutFeedback = res.Error ?? _text.Get(TextKeys.ErrorGeneric);
                    RefreshScout(s);
                }
            });

            return root;
        }

        private RectTransform BuildDraftScreen(
            out Text placeholder,
            out Text backBtnText,
            out Text title,
            out Text pauseBtnText,
            out Text tip,
            out Text credits,
            out Text reserveLabel,
            out Button showMeBtn,
            out Text showMeBtnText,
            out Button battleBtn,
            out Text battleBtnText,
            out Text feedback)
        {
            RectTransform root = GreyUiFactory.CreateRect("S04_Draft", _safeAreaRect);
            StretchFull(root);

            // Top bar
            Image top = GreyUiFactory.CreateBox("TopBar", root, GreyPalette.Panel, true, true);
            top.rectTransform.anchorMin = new Vector2(0f, 1f);
            top.rectTransform.anchorMax = new Vector2(1f, 1f);
            top.rectTransform.pivot = new Vector2(0.5f, 1f);
            top.rectTransform.sizeDelta = new Vector2(0f, 94f);

            placeholder = GreyUiFactory.CreateText("Placeholder", top.transform, _text.Get(TextKeys.CommonPlaceholder), 9, TextAnchor.UpperCenter, GreyPalette.TextMuted, FontStyle.Bold);
            placeholder.rectTransform.anchorMin = new Vector2(0.3f, 1f);
            placeholder.rectTransform.anchorMax = new Vector2(0.7f, 1f);
            placeholder.rectTransform.pivot = new Vector2(0.5f, 1f);
            placeholder.rectTransform.anchoredPosition = new Vector2(0f, -2f);
            placeholder.rectTransform.sizeDelta = new Vector2(0f, 14f);

            Button backBtn = GreyUiFactory.CreateButton("BackBtn", top.transform, _text.Get(TextKeys.CommonBack), out backBtnText, false, 48f, 64f, 12);
            RectTransform brt = (RectTransform)backBtn.transform;
            brt.anchorMin = new Vector2(0f, 1f);
            brt.anchorMax = new Vector2(0f, 1f);
            brt.pivot = new Vector2(0f, 1f);
            brt.anchoredPosition = new Vector2(6f, -14f);
            brt.sizeDelta = new Vector2(66f, 48f);
            backBtn.onClick.AddListener(() =>
            {
                GameSession s = _getSession();
                if (s == null) return;
                s.ReturnToScoutFromDraft();
                _save?.Invoke();
                RefreshAll();
            });

            Button pauseBtn = GreyUiFactory.CreateButton("PauseBtn", top.transform, _text.Get(TextKeys.BattlePause), out pauseBtnText, false, 48f, 68f, 12);
            RectTransform prt = (RectTransform)pauseBtn.transform;
            prt.anchorMin = new Vector2(1f, 1f);
            prt.anchorMax = new Vector2(1f, 1f);
            prt.pivot = new Vector2(1f, 1f);
            prt.anchoredPosition = new Vector2(-6f, -14f);
            prt.sizeDelta = new Vector2(70f, 48f);
            pauseBtn.onClick.AddListener(OpenPause);

            title = GreyUiFactory.CreateText("Title", top.transform, string.Empty, 15, TextAnchor.MiddleCenter, GreyPalette.TextDark, FontStyle.Bold);
            title.rectTransform.anchorMin = new Vector2(0f, 1f);
            title.rectTransform.anchorMax = new Vector2(1f, 1f);
            title.rectTransform.pivot = new Vector2(0.5f, 1f);
            title.rectTransform.anchoredPosition = new Vector2(0f, -18f);
            title.rectTransform.sizeDelta = new Vector2(-156f, 40f);

            tip = GreyUiFactory.CreateText("Tip", top.transform, string.Empty, 11, TextAnchor.MiddleCenter, GreyPalette.TextDark);
            tip.rectTransform.anchorMin = new Vector2(0f, 0f);
            tip.rectTransform.anchorMax = new Vector2(1f, 0f);
            tip.rectTransform.pivot = new Vector2(0.5f, 0f);
            tip.rectTransform.anchoredPosition = new Vector2(0f, 4f);
            tip.rectTransform.sizeDelta = new Vector2(-16f, 24f);

            // Bottom bar
            Image bot = GreyUiFactory.CreateBox("BottomBar", root, GreyPalette.Panel, true, true);
            bot.rectTransform.anchorMin = new Vector2(0f, 0f);
            bot.rectTransform.anchorMax = new Vector2(1f, 0f);
            bot.rectTransform.pivot = new Vector2(0.5f, 0f);
            bot.rectTransform.sizeDelta = new Vector2(0f, 178f);

            VerticalLayoutGroup bvlg = bot.gameObject.AddComponent<VerticalLayoutGroup>();
            bvlg.padding = new RectOffset(8, 8, 6, 8);
            bvlg.spacing = 4f;
            bvlg.childControlWidth = true;
            bvlg.childControlHeight = true;
            bvlg.childForceExpandWidth = true;
            bvlg.childForceExpandHeight = false;

            // Info row: Reserve label | Credits | Refusal text
            RectTransform infoRow = GreyUiFactory.CreateRect("InfoRow", bot.transform);
            LayoutElement irl = infoRow.gameObject.AddComponent<LayoutElement>();
            irl.minHeight = 20f;
            irl.preferredHeight = 20f;
            HorizontalLayoutGroup ihlg = infoRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            ihlg.childControlWidth = true;
            ihlg.childControlHeight = true;
            ihlg.childForceExpandWidth = true;
            ihlg.childForceExpandHeight = true;

            reserveLabel = GreyUiFactory.CreateText("ReserveLabel", infoRow, _text.Get(TextKeys.DraftReserve), 11, TextAnchor.MiddleLeft, GreyPalette.TextMuted);
            credits = GreyUiFactory.CreateText("Credits", infoRow, string.Empty, 12, TextAnchor.MiddleRight, GreyPalette.TextDark, FontStyle.Bold);

            // 3 offers row
            RectTransform offersRow = GreyUiFactory.CreateRect("OffersRow", bot.transform);
            LayoutElement orl = offersRow.gameObject.AddComponent<LayoutElement>();
            orl.minHeight = 62f;
            orl.preferredHeight = 62f;
            HorizontalLayoutGroup ohlg = offersRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            ohlg.spacing = 6f;
            ohlg.childControlWidth = true;
            ohlg.childControlHeight = true;
            ohlg.childForceExpandWidth = true;
            ohlg.childForceExpandHeight = true;

            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                Text ot;
                Button ob = GreyUiFactory.CreateButton("Offer_" + i, offersRow, string.Empty, out ot, false, 58f, 48f, 11);
                ot.rectTransform.anchorMin = new Vector2(0f, 0.42f);
                ot.rectTransform.anchorMax = new Vector2(1f, 1f);
                ot.rectTransform.offsetMin = new Vector2(3f, 0f);
                ot.rectTransform.offsetMax = new Vector2(-3f, -2f);

                Text om = GreyUiFactory.CreateText("Meta", ob.transform, string.Empty, 9, TextAnchor.MiddleCenter, GreyPalette.TextDark);
                om.rectTransform.anchorMin = new Vector2(0f, 0f);
                om.rectTransform.anchorMax = new Vector2(1f, 0.44f);
                om.rectTransform.offsetMin = new Vector2(2f, 2f);
                om.rectTransform.offsetMax = new Vector2(-2f, 0f);

                ob.onClick.AddListener(() => OnBuyOfferClicked(idx));
                _offerButtons[i] = ob;
                _offerTitleTexts[i] = ot;
                _offerMetaTexts[i] = om;
            }

            feedback = GreyUiFactory.CreateText("Feedback", bot.transform, string.Empty, 11, TextAnchor.MiddleCenter, GreyPalette.TextDark, FontStyle.Bold);
            LayoutElement fl = feedback.gameObject.AddComponent<LayoutElement>();
            fl.minHeight = 16f;
            fl.preferredHeight = 16f;

            // Action row: optional Show me + Battle
            RectTransform actionRow = GreyUiFactory.CreateRect("ActionRow", bot.transform);
            LayoutElement arl = actionRow.gameObject.AddComponent<LayoutElement>();
            arl.minHeight = 50f;
            arl.preferredHeight = 50f;
            HorizontalLayoutGroup ahlg = actionRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            ahlg.spacing = 6f;
            ahlg.childControlWidth = true;
            ahlg.childControlHeight = true;
            ahlg.childForceExpandWidth = true;
            ahlg.childForceExpandHeight = true;

            showMeBtn = GreyUiFactory.CreateButton("ShowMeBtn", actionRow, _text.Get(TextKeys.DraftShowMe), out showMeBtnText, false, 48f, 92f, 13);
            showMeBtn.onClick.AddListener(OnShowMeClicked);

            battleBtn = GreyUiFactory.CreateButton("BattleBtn", actionRow, _text.Get(TextKeys.BattleStart), out battleBtnText, true, 50f, 120f, 15);
            battleBtn.onClick.AddListener(OnStartBattleClicked);

            return root;
        }

        private RectTransform BuildBattleScreen(
            out Text placeholder,
            out Text phaseText,
            out Text counterText,
            out Button speedBtn,
            out Text speedBtnText,
            out Button pauseBtn,
            out Text pauseBtnText,
            out Text prefText,
            out RectTransform singleBar,
            out RectTransform singleFill,
            out Text singleCaption,
            out RectTransform twinRow,
            out RectTransform leftFill,
            out Text leftCaption,
            out RectTransform rightFill,
            out Text rightCaption)
        {
            RectTransform root = GreyUiFactory.CreateRect("S05_S06_Battle", _safeAreaRect);
            StretchFull(root);

            Image top = GreyUiFactory.CreateBox("TopBar", root, GreyPalette.Panel, true, true);
            top.rectTransform.anchorMin = new Vector2(0f, 1f);
            top.rectTransform.anchorMax = new Vector2(1f, 1f);
            top.rectTransform.pivot = new Vector2(0.5f, 1f);
            top.rectTransform.sizeDelta = new Vector2(0f, 118f);

            placeholder = GreyUiFactory.CreateText("Placeholder", top.transform, _text.Get(TextKeys.CommonPlaceholder), 9, TextAnchor.UpperCenter, GreyPalette.TextMuted, FontStyle.Bold);
            placeholder.rectTransform.anchorMin = new Vector2(0.3f, 1f);
            placeholder.rectTransform.anchorMax = new Vector2(0.7f, 1f);
            placeholder.rectTransform.pivot = new Vector2(0.5f, 1f);
            placeholder.rectTransform.anchoredPosition = new Vector2(0f, -2f);
            placeholder.rectTransform.sizeDelta = new Vector2(0f, 14f);

            speedBtn = GreyUiFactory.CreateButton("SpeedBtn", top.transform, _text.Get(TextKeys.BattleSpeed1x), out speedBtnText, false, 48f, 58f, 13);
            RectTransform spRt = (RectTransform)speedBtn.transform;
            spRt.anchorMin = new Vector2(0f, 1f);
            spRt.anchorMax = new Vector2(0f, 1f);
            spRt.pivot = new Vector2(0f, 1f);
            spRt.anchoredPosition = new Vector2(6f, -14f);
            spRt.sizeDelta = new Vector2(60f, 48f);
            speedBtn.onClick.AddListener(() =>
            {
                _playback.ToggleSpeed();
                GameSession s = _getSession();
                if (s != null) RefreshBattleHud(s);
            });

            pauseBtn = GreyUiFactory.CreateButton("PauseBtn", top.transform, _text.Get(TextKeys.BattlePause), out pauseBtnText, false, 48f, 68f, 12);
            RectTransform prt = (RectTransform)pauseBtn.transform;
            prt.anchorMin = new Vector2(1f, 1f);
            prt.anchorMax = new Vector2(1f, 1f);
            prt.pivot = new Vector2(1f, 1f);
            prt.anchoredPosition = new Vector2(-6f, -14f);
            prt.sizeDelta = new Vector2(70f, 48f);
            pauseBtn.onClick.AddListener(OpenPause);

            phaseText = GreyUiFactory.CreateText("Phase", top.transform, string.Empty, 15, TextAnchor.MiddleCenter, GreyPalette.TextDark, FontStyle.Bold);
            phaseText.rectTransform.anchorMin = new Vector2(0f, 1f);
            phaseText.rectTransform.anchorMax = new Vector2(1f, 1f);
            phaseText.rectTransform.pivot = new Vector2(0.5f, 1f);
            phaseText.rectTransform.anchoredPosition = new Vector2(0f, -16f);
            phaseText.rectTransform.sizeDelta = new Vector2(-150f, 22f);

            counterText = GreyUiFactory.CreateText("Counter", top.transform, string.Empty, 12, TextAnchor.MiddleCenter, GreyPalette.TextDark);
            counterText.rectTransform.anchorMin = new Vector2(0f, 1f);
            counterText.rectTransform.anchorMax = new Vector2(1f, 1f);
            counterText.rectTransform.pivot = new Vector2(0.5f, 1f);
            counterText.rectTransform.anchoredPosition = new Vector2(0f, -38f);
            counterText.rectTransform.sizeDelta = new Vector2(-150f, 20f);

            prefText = GreyUiFactory.CreateText("Preferred", top.transform, string.Empty, 10, TextAnchor.MiddleCenter, GreyPalette.TextDark, FontStyle.Bold);
            prefText.rectTransform.anchorMin = new Vector2(0f, 0f);
            prefText.rectTransform.anchorMax = new Vector2(1f, 0f);
            prefText.rectTransform.pivot = new Vector2(0.5f, 0f);
            prefText.rectTransform.anchoredPosition = new Vector2(0f, 32f);
            prefText.rectTransform.sizeDelta = new Vector2(-16f, 16f);

            // Single bar
            singleBar = GreyUiFactory.CreateProgressBar("SingleFortBar", top.transform, out singleFill, out singleCaption, 22f);
            singleBar.anchorMin = new Vector2(0f, 0f);
            singleBar.anchorMax = new Vector2(1f, 0f);
            singleBar.pivot = new Vector2(0.5f, 0f);
            singleBar.anchoredPosition = new Vector2(0f, 6f);
            singleBar.sizeDelta = new Vector2(-16f, 22f);

            // Twin bars
            twinRow = GreyUiFactory.CreateRect("TwinFortBars", top.transform);
            twinRow.anchorMin = new Vector2(0f, 0f);
            twinRow.anchorMax = new Vector2(1f, 0f);
            twinRow.pivot = new Vector2(0.5f, 0f);
            twinRow.anchoredPosition = new Vector2(0f, 6f);
            twinRow.sizeDelta = new Vector2(-16f, 22f);
            HorizontalLayoutGroup thlg = twinRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            thlg.spacing = 6f;
            thlg.childControlWidth = true;
            thlg.childControlHeight = true;
            thlg.childForceExpandWidth = true;
            thlg.childForceExpandHeight = true;
            GreyUiFactory.CreateProgressBar("LeftSeal", twinRow, out leftFill, out leftCaption, 22f);
            GreyUiFactory.CreateProgressBar("RightSeal", twinRow, out rightFill, out rightCaption, 22f);

            return root;
        }

        private RectTransform BuildResultScreen(
            out Text placeholder,
            out Text title,
            out Text stars,
            out Text percent,
            out Text survive,
            out Text coins,
            out Text best,
            out Text note,
            out Button nextBtn,
            out Text nextBtnText,
            out Button retryBtn,
            out Text retryBtnText,
            out Button mapBtn,
            out Text mapBtnText)
        {
            RectTransform root = GreyUiFactory.CreateStretchPanel("S07_Result", _safeAreaRect, new Color(0.10f, 0.10f, 0.12f, 0.24f), true);

            Image panel = GreyUiFactory.CreateBox("ResultBox", root, GreyPalette.Panel, true, true);
            RectTransform prt = panel.rectTransform;
            prt.anchorMin = new Vector2(0.08f, 0.04f);
            prt.anchorMax = new Vector2(0.92f, 0.52f);
            prt.offsetMin = Vector2.zero;
            prt.offsetMax = Vector2.zero;

            VerticalLayoutGroup vlg = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(12, 12, 10, 10);
            vlg.spacing = 4f;
            vlg.childAlignment = TextAnchor.MiddleCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            placeholder = GreyUiFactory.CreateText("Placeholder", prt, _text.Get(TextKeys.CommonPlaceholder), 9, TextAnchor.MiddleCenter, GreyPalette.TextMuted, FontStyle.Bold);
            placeholder.gameObject.AddComponent<LayoutElement>().preferredHeight = 12f;

            title = GreyUiFactory.CreateText("Title", prt, string.Empty, 18, TextAnchor.MiddleCenter, GreyPalette.TextDark, FontStyle.Bold);
            title.gameObject.AddComponent<LayoutElement>().preferredHeight = 24f;

            stars = GreyUiFactory.CreateText("Stars", prt, string.Empty, 22, TextAnchor.MiddleCenter, GreyPalette.TextDark, FontStyle.Bold);
            stars.gameObject.AddComponent<LayoutElement>().preferredHeight = 28f;

            percent = GreyUiFactory.CreateText("Percent", prt, string.Empty, 15, TextAnchor.MiddleCenter, GreyPalette.TextDark);
            percent.gameObject.AddComponent<LayoutElement>().preferredHeight = 18f;

            survive = GreyUiFactory.CreateText("Survive", prt, string.Empty, 12, TextAnchor.MiddleCenter, GreyPalette.TextDark);
            survive.gameObject.AddComponent<LayoutElement>().preferredHeight = 16f;

            coins = GreyUiFactory.CreateText("Coins", prt, string.Empty, 12, TextAnchor.MiddleCenter, GreyPalette.TextDark, FontStyle.Bold);
            coins.gameObject.AddComponent<LayoutElement>().preferredHeight = 16f;

            best = GreyUiFactory.CreateText("Best", prt, string.Empty, 11, TextAnchor.MiddleCenter, GreyPalette.TextMuted);
            best.gameObject.AddComponent<LayoutElement>().preferredHeight = 15f;

            note = GreyUiFactory.CreateText("Note", prt, string.Empty, 11, TextAnchor.MiddleCenter, GreyPalette.TextDark);
            note.gameObject.AddComponent<LayoutElement>().preferredHeight = 15f;

            nextBtn = GreyUiFactory.CreateButton("NextBtn", prt, _text.Get(TextKeys.ResultNext), out nextBtnText, true, 48f, 120f, 15);
            nextBtn.onClick.AddListener(() =>
            {
                GameSession s = _getSession();
                if (s == null || s.CurrentNode == null) return;
                NodeDef next = FindNextNode(s.Catalog, s.CurrentNode);
                if (next == null) return;
                SessionResult res = s.OpenScout(next.Id);
                if (res.Success)
                {
                    _save?.Invoke();
                    RefreshAll();
                }
            });

            retryBtn = GreyUiFactory.CreateButton("RetryBtn", prt, _text.Get(TextKeys.ResultRetry), out retryBtnText, false, 48f, 120f, 14);
            retryBtn.onClick.AddListener(() =>
            {
                GameSession s = _getSession();
                if (s == null) return;
                SessionResult res = s.RetryCurrentNode();
                if (res.Success)
                {
                    _save?.Invoke();
                    RefreshAll();
                }
            });

            mapBtn = GreyUiFactory.CreateButton("MapBtn", prt, _text.Get(TextKeys.CommonMap), out mapBtnText, false, 48f, 120f, 14);
            mapBtn.onClick.AddListener(() =>
            {
                GameSession s = _getSession();
                if (s == null) return;
                s.ReturnToMap();
                _save?.Invoke();
                RefreshAll();
            });

            return root;
        }

        private RectTransform BuildPauseModal(
            out Text title,
            out Button resumeBtn,
            out Text resumeBtnText,
            out Button settingsBtn,
            out Text settingsBtnText,
            out Button scoutBtn,
            out Text scoutBtnText,
            out Button mapBtn,
            out Text mapBtnText)
        {
            RectTransform root = GreyUiFactory.CreateStretchPanel("PauseModal", _safeAreaRect, GreyPalette.OverlayDim, true);

            Image panel = GreyUiFactory.CreateBox("Box", root, GreyPalette.Panel, true, true);
            RectTransform prt = panel.rectTransform;
            prt.anchorMin = new Vector2(0.12f, 0.25f);
            prt.anchorMax = new Vector2(0.88f, 0.75f);
            prt.offsetMin = Vector2.zero;
            prt.offsetMax = Vector2.zero;

            VerticalLayoutGroup vlg = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(14, 14, 14, 14);
            vlg.spacing = 10f;
            vlg.childAlignment = TextAnchor.MiddleCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            title = GreyUiFactory.CreateText("Title", prt, _text.Get(TextKeys.PauseTitle), 18, TextAnchor.MiddleCenter, GreyPalette.TextDark, FontStyle.Bold);
            title.gameObject.AddComponent<LayoutElement>().preferredHeight = 28f;

            resumeBtn = GreyUiFactory.CreateButton("ResumeBtn", prt, _text.Get(TextKeys.CommonResume), out resumeBtnText, true, 48f, 120f, 14);
            resumeBtn.onClick.AddListener(ClosePause);

            settingsBtn = GreyUiFactory.CreateButton("SettingsBtn", prt, _text.Get(TextKeys.CommonSettings), out settingsBtnText, false, 48f, 120f, 14);
            settingsBtn.onClick.AddListener(OpenSettings);

            scoutBtn = GreyUiFactory.CreateButton("ScoutBtn", prt, _text.Get(TextKeys.PauseToScout), out scoutBtnText, false, 48f, 120f, 14);
            scoutBtn.onClick.AddListener(() =>
            {
                GameSession s = _getSession();
                ClosePause();
                if (s == null || s.CurrentNode == null) return;
                string nodeId = s.CurrentNode.Id;
                s.ReturnToMap();
                s.OpenScout(nodeId);
                _save?.Invoke();
                RefreshAll();
            });

            mapBtn = GreyUiFactory.CreateButton("MapBtn", prt, _text.Get(TextKeys.CommonMap), out mapBtnText, false, 48f, 120f, 14);
            mapBtn.onClick.AddListener(() =>
            {
                GameSession s = _getSession();
                ClosePause();
                if (s == null) return;
                s.ReturnToMap();
                _save?.Invoke();
                RefreshAll();
            });

            root.gameObject.SetActive(false);
            return root;
        }

        private RectTransform BuildSettingsModal(
            out Text title,
            out Text soundBtnText,
            out Text musicBtnText,
            out Text vibrationBtnText,
            out Text reducedMotionBtnText,
            out Text langLabelText,
            out Text langEnBtnText,
            out Text replayBtnText,
            out Text statusText,
            out Text supportText,
            out Text privacyText,
            out Text closeBtnText)
        {
            RectTransform root = GreyUiFactory.CreateStretchPanel("S11_Settings", _safeAreaRect, GreyPalette.OverlayDim, true);

            Image panel = GreyUiFactory.CreateBox("Box", root, GreyPalette.Panel, true, true);
            RectTransform prt = panel.rectTransform;
            prt.anchorMin = new Vector2(0.08f, 0.10f);
            prt.anchorMax = new Vector2(0.92f, 0.90f);
            prt.offsetMin = Vector2.zero;
            prt.offsetMax = Vector2.zero;

            VerticalLayoutGroup vlg = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(12, 12, 12, 12);
            vlg.spacing = 6f;
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            title = GreyUiFactory.CreateText("Title", prt, _text.Get(TextKeys.SettingsTitle), 17, TextAnchor.MiddleCenter, GreyPalette.TextDark, FontStyle.Bold);
            title.gameObject.AddComponent<LayoutElement>().preferredHeight = 26f;

            Button soundBtn = GreyUiFactory.CreateButton("SoundBtn", prt, string.Empty, out soundBtnText, false, 48f, 100f, 13);
            soundBtn.onClick.AddListener(() => { _settings.SetSound(!_settings.SoundOn); AudioService.Instance?.ApplySettings(); AudioService.Instance?.PlaySfx(SfxCue.S13_Strap); RefreshSettingsModal(); });

            Button musicBtn = GreyUiFactory.CreateButton("MusicBtn", prt, string.Empty, out musicBtnText, false, 48f, 100f, 13);
            musicBtn.onClick.AddListener(() => { _settings.SetMusic(!_settings.MusicOn); AudioService.Instance?.ApplySettings(); AudioService.Instance?.PlaySfx(SfxCue.S13_Strap); RefreshSettingsModal(); });

            Button vibBtn = GreyUiFactory.CreateButton("VibBtn", prt, string.Empty, out vibrationBtnText, false, 48f, 100f, 13);
            vibBtn.onClick.AddListener(() => { _settings.SetVibration(!_settings.VibrationOn); AudioService.Instance?.PlaySfx(SfxCue.S13_Strap); RefreshSettingsModal(); });

            Button rmBtn = GreyUiFactory.CreateButton("ReducedMotionBtn", prt, string.Empty, out reducedMotionBtnText, false, 48f, 100f, 13);
            rmBtn.onClick.AddListener(() => { _settings.SetReducedMotion(!_settings.ReducedMotion); AudioService.Instance?.PlaySfx(SfxCue.S13_Strap); RefreshSettingsModal(); });

            langLabelText = GreyUiFactory.CreateText("LangLabel", prt, _text.Get(TextKeys.SettingsLanguage), 12, TextAnchor.MiddleLeft, GreyPalette.TextDark, FontStyle.Bold);
            langLabelText.gameObject.AddComponent<LayoutElement>().preferredHeight = 18f;

            Button langEnBtn = GreyUiFactory.CreateButton("LangEnBtn", prt, _text.Get(TextKeys.SettingsLangEn), out langEnBtnText, true, 48f, 100f, 13);
            langEnBtn.onClick.AddListener(() =>
            {
                _settings.SetLanguage("en");
                _text.SetLanguage("en");
            });

            Button replayBtn = GreyUiFactory.CreateButton("ReplayBtn", prt, _text.Get(TextKeys.SettingsHelp), out replayBtnText, false, 48f, 100f, 13);
            replayBtn.onClick.AddListener(() =>
            {
                GameSession s = _getSession();
                if (s != null)
                {
                    _guide.ReplayAllGuides(s);
                    _save?.Invoke();
                }
                _settingsStatus = _text.Get(TextKeys.SettingsHelpDone);
                RefreshSettingsModal();
            });

            statusText = GreyUiFactory.CreateText("Status", prt, string.Empty, 11, TextAnchor.MiddleCenter, GreyPalette.TextDark);
            statusText.gameObject.AddComponent<LayoutElement>().preferredHeight = 16f;

            // Support and Privacy rows without address
            supportText = GreyUiFactory.CreateText("Support", prt, _text.Get(TextKeys.SettingsSupport), 11, TextAnchor.MiddleLeft, GreyPalette.TextMuted);
            supportText.gameObject.AddComponent<LayoutElement>().preferredHeight = 20f;

            privacyText = GreyUiFactory.CreateText("Privacy", prt, _text.Get(TextKeys.SettingsPrivacy), 11, TextAnchor.MiddleLeft, GreyPalette.TextMuted);
            privacyText.gameObject.AddComponent<LayoutElement>().preferredHeight = 20f;

            Button closeBtn = GreyUiFactory.CreateButton("CloseBtn", prt, _text.Get(TextKeys.CommonClose), out closeBtnText, true, 48f, 100f, 14);
            closeBtn.onClick.AddListener(CloseSettings);

            root.gameObject.SetActive(false);
            return root;
        }
    }
}
