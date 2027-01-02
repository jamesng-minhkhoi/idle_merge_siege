using System;
using System.IO;
using IMS.App;
using IMS.Domain;
using UnityEngine;
using UnityEngine.InputSystem;

namespace IMS.View
{
    public sealed class Boot : MonoBehaviour
    {
        public const string SaveFileName = "ims_save.json";

        private static Boot _instance;
        private bool _previousPainted, _previousWorld3D;
        private static IFileSystem _overrideFs;
        private static IClock _overrideClock;
        private static bool? _overrideUsePlayerPrefs;

        private ContentCatalog _catalog;
        private IClock _clock;
        private IFileSystem _fileSystem;
        private SaveStore _saveStore;
        private GameSession _session;
        private SettingsStore _settings;
        private Localization _localization;
        private TextService _text;
        private GuideController _guide;
        private AudioService _audio;
        private BoardView3D _board;
        private GameRouter _router;
        private bool _isReady;
        private bool _readOnlyNewerSave;
        private string _bootBanner = string.Empty;

        public static Boot Instance { get { return _instance; } }
        public bool IsReady { get { return _isReady; } }
        public ContentCatalog Catalog { get { return _catalog; } }
        public GameSession Session { get { return _session; } }
        public SaveStore SaveStore { get { return _saveStore; } }
        public TextService Text { get { return _text; } }
        public Localization Localization { get { return _localization; } }
        public SettingsStore Settings { get { return _settings; } }
        public GuideController Guide { get { return _guide; } }
        public AudioService Audio { get { return _audio; } }
        public BoardView3D Board { get { return _board; } }
        public GameRouter Router { get { return _router; } }
        public Camera WorldCamera { get { return _board != null ? _board.Camera : null; } }

        public static void SetNextOverrides(IFileSystem fileSystem, IClock clock, bool usePlayerPrefs)
        {
            _overrideFs = fileSystem;
            _overrideClock = clock;
            _overrideUsePlayerPrefs = usePlayerPrefs;
        }

        public static void ClearOverrides()
        {
            _overrideFs = null;
            _overrideClock = null;
            _overrideUsePlayerPrefs = null;
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            _previousPainted = PaintedLook.Enabled;
            _previousWorld3D = PaintedLook.World3D;
            Initialize();
        }

        private void Initialize()
        {
            bool isTourEnv = !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("IMS_TOUR_OUT"));
            bool usePlayerPrefs = _overrideUsePlayerPrefs.HasValue ? _overrideUsePlayerPrefs.Value : !isTourEnv;
            _fileSystem = _overrideFs ?? (isTourEnv ? (IFileSystem)new InMemoryFileSystem() : new PhysicalFileSystem());
            _clock = _overrideClock ?? new SystemClock();
            ClearOverrides();

            _settings = new SettingsStore(usePlayerPrefs);
            Haptics.Bind(_settings);
            _audio = gameObject.GetComponent<AudioService>();
            if (_audio == null)
            {
                _audio = gameObject.AddComponent<AudioService>();
            }
            _audio.Initialize(_settings);
            _localization = new Localization(_settings);
            _text = new TextService(_settings.Language);
            _guide = new GuideController();

            _catalog = LoadCatalogFromResources();
            if (_catalog == null)
            {
                Debug.LogError(_text.Get(TextKeys.ErrorContentMissing));
                return;
            }

            string savePath = Path.Combine(Application.persistentDataPath, SaveFileName);
            _saveStore = new SaveStore(_fileSystem, savePath);
            SaveLoadResult loaded = _saveStore.Load();

            switch (loaded.Status)
            {
                case SaveLoadStatus.Ok:
                    _session = RestoreOrFallback(loaded.Data);
                    break;
                case SaveLoadStatus.RecoveredFromBackup:
                    _bootBanner = _text.Get(TextKeys.ErrorSaveRecovered);
                    _session = RestoreOrFallback(loaded.Data);
                    break;
                case SaveLoadStatus.UnsupportedNewerSchema:
                    _readOnlyNewerSave = true;
                    _bootBanner = _text.Get(TextKeys.ErrorSaveNewer);
                    _session = new GameSession(_catalog, _clock);
                    break;
                case SaveLoadStatus.Corrupted:
                    _bootBanner = _text.Get(TextKeys.ErrorSaveCorrupt);
                    _session = new GameSession(_catalog, _clock);
                    break;
                default:
                    _session = new GameSession(_catalog, _clock);
                    break;
            }

            // First launch opens L1 directly, no menu.
            bool firstLaunch = !_session.TutorialState.ContainsKey(GuideController.KeyFirstLaunchDone)
                && _session.State == GameState.Map
                && !_session.Progress.IsNodeCompleted("L001")
                && loaded.Status == SaveLoadStatus.NotFound;

            if (firstLaunch)
            {
                _session.TutorialState[GuideController.KeyFirstLaunchDone] = true;
                if (_session.OpenScout("L001").Success)
                {
                    _session.EnterDraft();
                }
                SaveNow();
            }

            // D38–D41: select the model world before either the board or HUD snapshots the look.
            PaintedLook.Use3D(true);
            _board = new BoardView3D(transform);
            _router = new GameRouter(
                transform,
                _board,
                _localization,
                _settings,
                _guide,
                () => _session,
                SaveNow,
                labels => new BattlePlaybackController(_board, labels, _text)
                {
                    CueText = (key, amount) => _localization.T(key, amount),
                    PrefersReducedMotion = () => _settings.ReducedMotion
                });
            _router.SetMapBanner(_bootBanner);
            _router.RefreshAll();

            _isReady = true;
        }

        private GameSession RestoreOrFallback(SaveData data)
        {
            try
            {
                return GameSession.FromSaveData(_catalog, _clock, data);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[Boot] Failed to restore save data, falling back to fresh session: " + ex.Message);
                _bootBanner = _text.Get(TextKeys.ErrorSaveCorrupt);
                return new GameSession(_catalog, _clock);
            }
        }

        private void Update()
        {
            if (!_isReady)
            {
                return;
            }

            // Normally the phone's screen; the recorder and the scripted players render into a picture of their own.
            RenderTexture picture = _board.Camera != null ? _board.Camera.targetTexture : null;
            _board.UpdateCameraFraming(picture != null
                ? (float)picture.width / picture.height
                : (float)Mathf.Max(1, Screen.width) / Mathf.Max(1, Screen.height));

            Keyboard kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame)
            {
                _router.HandleBackButton();
            }

            _router.Tick(Time.deltaTime);
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus && _isReady)
            {
                SaveNow();
            }
        }

        private void OnApplicationQuit()
        {
            if (_isReady)
            {
                SaveNow();
            }
        }

        private void OnDestroy()
        {
            if (_router != null)
            {
                _router.Dispose();
                _router = null;
            }
            if (_board != null)
            {
                _board.Dispose();
                _board = null;
            }
            if (_instance == this)
            {
                PaintedLook.Enabled = _previousPainted;
                PaintedLook.World3D = _previousWorld3D;
                _instance = null;
            }
        }

        public void SaveNow()
        {
            if (_saveStore == null || _session == null || _readOnlyNewerSave)
            {
                return;
            }
            string error;
            if (!_saveStore.TrySave(_session.ToSaveData(), out error))
            {
                Debug.LogWarning("[Boot] Save failed: " + error);
            }
        }

        public void ReplaceSessionForTour(GameSession session)
        {
            _session = session;
            _readOnlyNewerSave = true;
            _router.CloseAll();
            _router.RefreshAll();
        }

        public void UpdateCameraFramingForAspect(float aspect)
        {
            if (_board != null)
            {
                _board.UpdateCameraFraming(aspect);
            }
        }

        public void ForceUiRebuildForSize(int width, int height)
        {
            if (_router != null)
            {
                _router.ForceRebuildForRender(width, height);
            }
        }

        public static ContentCatalog LoadCatalogFromResources()
        {
            TextAsset campaign = Resources.Load<TextAsset>("Content/campaign");
            TextAsset units = Resources.Load<TextAsset>("Content/units");
            TextAsset forts = Resources.Load<TextAsset>("Content/forts");
            TextAsset economy = Resources.Load<TextAsset>("Content/economy");
            TextAsset fixedOffers = Resources.Load<TextAsset>("Content/fixed_offers");

            if (campaign == null || units == null || forts == null || economy == null)
            {
                Debug.LogError("[Boot] Missing content JSON TextAssets under Assets/Resources/Content/.");
                return null;
            }

            return ContentLoader.LoadFromJsonStrings(
                campaign.text,
                units.text,
                forts.text,
                economy.text,
                fixedOffers != null ? fixedOffers.text : null,
                "v1");
        }
    }
}
