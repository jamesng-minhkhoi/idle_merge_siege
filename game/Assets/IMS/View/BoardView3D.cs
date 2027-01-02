using System;
using System.Collections.Generic;
using IMS.Domain;
using UnityEngine;
using UnityEngine.Rendering;

namespace IMS.View
{
    public enum CellHighlight
    {
        None = 0,
        Closed = 1,
        Open = 2,
        Legal = 3,
        Match = 4,
        Selected = 5
    }

    public enum ProjectileKind
    {
        Arrow = 0,
        OrbEmber = 1,
        OrbFrost = 2,
        OrbGold = 3
    }

    public enum ParticleKind
    {
        Spark = 0,
        Leaf = 1,
        IceChip = 2,
        Dust = 3
    }

    public sealed class ActiveLineEffect
    {
        public LineRenderer Renderer;
        public float Remaining;
        public float Duration;
    }

    public sealed class ActiveProjectile
    {
        public GameObject Root;
        public MeshFilter Filter;
        public MeshRenderer Renderer;
        public ProjectileKind Kind;
        public Vector3 Start;
        public Vector3 End;
        public float ArcHeight;
        public float Elapsed;
        public float Duration;
        public bool PlaybackDriven;
        public int TrailIndex = -1;
        public int CoreFxIndex = -1;
        public int ShapeFxIndex = -1;
        public bool Active;
    }

    public sealed class ActiveParticle
    {
        public GameObject Root;
        public MeshFilter Filter;
        public MeshRenderer Renderer;
        public Vector3 Position;
        public Vector3 Velocity;
        public float Gravity;
        public float Elapsed;
        public float Duration;
        public float StartScale;
        public bool Active;
    }

    public sealed class ActiveMergeSlide
    {
        public UnitVisual Visual;
        public Vector3 Start;
        public Vector3 End;
        public float Elapsed;
        public float Duration;
        public float TrailTimer;
        public Faction Faction;
        public int TargetUnitId;
        public bool Active;
    }

    internal struct PendingHop
    {
        public int UnitId;
        public float Delay;
    }

    public sealed partial class BoardView3D
    {
        public const float CellSpacingX = 1.38f;
        public const float CellSpacingZ = 1.40f;
        public const float CellTileWidth = 1.24f;
        public const float CellTileDepth = 1.22f;
        public const float EnemyFrontZ = 1.45f;
        public const float EnemyRearZ = 2.85f;
        public const float PlayerFrontZ = -1.45f;
        public const float PlayerRearZ = -2.85f;
        public const float ReserveZ = -4.45f;
        public const float ReserveSpacingX = 1.60f;
        public const float FortZ = 5.45f;
        public const float Ims3dTileTopY = 0.06f;

        // Two fixed pools that never grow: small model pieces, and the quads of the single effects mesh.
        public const int MaxModelParticles = 40;
        public const int MaxParticles = MaxModelParticles + FxLayer.MaxQuads;
        // Both sides can fire a main shot and a splash in the same volley.
        public const int MaxProjectiles = BoardGeometry.BoardSlotCount * 4;

        public static readonly Color SkyBgColor = new Color(0.84f, 0.90f, 0.94f, 1f);
        private static readonly Color WarmSunColor = new Color(1.00f, 0.96f, 0.88f, 1f);
        private static readonly Color ClosedTileTint = new Color(0.76f, 0.76f, 0.80f, 1f);
        private static readonly Color LegalTileTint = new Color(1.10f, 1.08f, 0.90f, 1f);
        private static readonly Color MatchTileTint = new Color(1.24f, 1.12f, 0.68f, 1f);
        private static readonly Color SelectedTileTint = new Color(0.95f, 0.90f, 0.74f, 1f);
        private static readonly Color CapturedFlagTint = new Color(0.96f, 0.91f, 0.74f, 1f);
        // Unchosen element gems stay vibrant and readable (>= 2:1 contrast vs dark recessed socket).
        private static readonly Color DimGemTint = new Color(0.84f, 0.84f, 0.86f, 1f);
        private static readonly float[] TileTurnDegrees = new float[] { -1.3f, 0.9f, -0.6f, 1.4f, 0.7f, -1.2f, 0.5f, -1.4f, 1.1f, -0.8f };
        private const float MaxHitTint = 0.12f;
        private static readonly int[] PlayerTileOrder = { 2, 0, 3, 1, 4, 3, 5, 2 };
        private static readonly int[] EnemyTileOrder = { 1, 4, 0, 2, 3, 5, 1, 4 };
        // x, z, size
        private static readonly Vector3[] WoodSpots =
        {
            new Vector3(-3.55f, 6.35f, 1.15f), new Vector3(-2.35f, 7.05f, 1.25f), new Vector3(-1.05f, 6.75f, 1.20f), new Vector3(0.25f, 7.25f, 1.50f),
            new Vector3(1.45f, 6.80f, 1.25f), new Vector3(2.60f, 7.10f, 1.45f), new Vector3(3.60f, 6.30f, 1.30f),
            new Vector3(-3.05f, 8.35f, 1.55f), new Vector3(-1.70f, 8.60f, 1.45f), new Vector3(-0.35f, 8.80f, 1.60f), new Vector3(1.00f, 8.55f, 1.45f), new Vector3(2.35f, 8.70f, 1.60f), new Vector3(3.55f, 8.30f, 1.45f),
            new Vector3(-3.62f, 2.55f, 1.05f), new Vector3(3.66f, 2.20f, 1.10f), new Vector3(-3.66f, -2.55f, 1.10f), new Vector3(3.60f, -3.10f, 1.05f),
            new Vector3(-3.10f, -4.75f, 1.05f), new Vector3(3.22f, -4.85f, 1.10f),
            // Only wide screens (tablets) see these.
            new Vector3(-5.10f, 6.70f, 1.40f), new Vector3(5.05f, 6.55f, 1.45f), new Vector3(-6.60f, 7.60f, 1.55f), new Vector3(6.55f, 7.45f, 1.50f),
            new Vector3(-5.05f, 1.35f, 1.15f), new Vector3(5.15f, 0.95f, 1.20f), new Vector3(-5.35f, -3.60f, 1.20f), new Vector3(5.25f, -4.10f, 1.15f),
        };
        private static readonly Vector3[] EdgeSpots =
        {
            new Vector3(-3.18f, 3.45f, 0.80f), new Vector3(3.20f, 3.40f, 0.85f), new Vector3(-3.12f, 1.05f, 0.70f),
            new Vector3(3.22f, 0.98f, 0.75f), new Vector3(-3.20f, -1.05f, 0.78f), new Vector3(3.08f, -0.95f, 0.65f),
            new Vector3(-2.45f, -4.05f, 0.72f), new Vector3(2.42f, -4.00f, 0.75f), new Vector3(-2.35f, -4.95f, 0.60f),
        };
        private BattleGround _ground;
        private bool _usesIms3dField;
        private Ims3dModel _ims3dFieldModel;
        private string _ims3dPlayerTileTex = "Field";
        private string _ims3dReserveTileTex = "Field";
        private GameObject _ims3dFieldScene;
        private GameObject _ims3dSkyGo;
        private Texture2D _ims3dSkyTex;
        private Material _ims3dSkyMat;
        private Material _ims3dHighlightMat;
        private Mesh _ims3dHighlightRingMesh;
        private readonly Dictionary<CellRef, GameObject> _ims3dHighlightRings = new Dictionary<CellRef, GameObject>();
        private readonly Dictionary<CellRef, Renderer> _ims3dHighlightRends = new Dictionary<CellRef, Renderer>();
        private MaterialPropertyBlock _ims3dHighlightBlock;
        private static readonly int HighlightColorId = Shader.PropertyToID("_Color");
        private static readonly int SkyBaseMapId = Shader.PropertyToID("_BaseMap");
        private static readonly Color Ims3dClosedTint = new Color(0.56f, 0.56f, 0.62f, 1f);
        private static readonly Color Ims3dLegalTint = new Color(1.00f, 0.99f, 0.90f, 1f);
        private static readonly Color Ims3dMatchTint = new Color(1.00f, 0.94f, 0.72f, 1f);
        private static readonly Color Ims3dSelectedTint = new Color(0.95f, 0.92f, 0.82f, 1f);
        private static readonly Color Ims3dLegalRingColor = new Color(1.00f, 0.95f, 0.68f, 0.80f);
        private static readonly Color Ims3dMatchRingColor = new Color(1.00f, 0.80f, 0.24f, 0.96f);
        private static readonly Color Ims3dSelectedRingColor = new Color(1.00f, 0.98f, 0.90f, 0.92f);
        private static readonly Color Ims3dClosedRingColor = new Color(0.24f, 0.26f, 0.34f, 0.75f);
        private static readonly Color Ims3dSkyTopColor = new Color(0.52f, 0.74f, 0.91f, 1f);
        private static readonly Color Ims3dSkyMidColor = new Color(0.76f, 0.88f, 0.96f, 1f);
        private static readonly Color Ims3dSkyHorizonColor = new Color(0.92f, 0.93f, 0.86f, 1f);
        private static readonly Color Ims3dMeadowFillColor = new Color(0.44f, 0.58f, 0.22f, 1f);
        public const float Ims3dCameraPitch = 48f;
        private const float Ims3dCameraTargetZ = 0.25f;
        private const float Ims3dMinOrthoSize = 7.60f;
        private const float Ims3dHalfWidth = 3.28f;
        private const float Ims3dBattleMinOrthoSize = 7.60f;
        private const float Ims3dBattleHalfWidth = 3.28f;
        private const float Ims3dBattleViewShift = 1.25f;
        private float _draftSafeBottom;
        private readonly bool _painted;
        private readonly PaintedField _paintedField;
        private readonly PaintedUnitFactory _paintedUnitFactory;
        private const float PlayerBaseYaw = 145f; // 35 deg off facing the camera so faces show
        private const float MergeSlideSeconds = 0.12f;
        private const float MergePopSeconds = 0.32f;
        private const float DeathSeconds = 0.24f;
        private const float VictoryFlagFlipSeconds = 0.55f;

        private static readonly Color EmberMain = new Color(1.00f, 0.52f, 0.18f, 1f);
        private static readonly Color EmberHot = new Color(1.00f, 0.86f, 0.45f, 1f);
        private static readonly Color GroveMain = new Color(0.55f, 0.86f, 0.32f, 1f);
        private static readonly Color GroveHot = new Color(0.93f, 1.00f, 0.60f, 1f);
        private static readonly Color FrostMain = new Color(0.55f, 0.86f, 1.00f, 1f);
        private static readonly Color FrostHot = new Color(0.90f, 0.98f, 1.00f, 1f);
        private static readonly Color GoldColor = new Color(1.00f, 0.80f, 0.32f, 1f);
        private static readonly Color DustColor = new Color(0.86f, 0.74f, 0.56f, 1f);
        private static readonly Color WoodColor = new Color(0.55f, 0.36f, 0.22f, 1f);
        private static readonly Color StoneColor = new Color(0.80f, 0.74f, 0.64f, 1f);
        private static readonly Color WaxRedColor = new Color(0.78f, 0.24f, 0.20f, 1f);
        private static readonly Color PaperTeal = new Color(0.22f, 0.48f, 0.45f, 1f);
        private static readonly Color PaperLinen = new Color(0.97f, 0.94f, 0.87f, 1f);
        private static readonly Color PollenColor = new Color(1.00f, 0.94f, 0.72f, 0.48f);

        private readonly GameObject _root;
        private readonly GameObject _playfieldGroup;
        private readonly Camera _camera;
        private readonly Light _sun;
        private readonly IUnitVisualFactory _unitFactory;
        private readonly IFortVisualFactory _fortFactory;

        private readonly Dictionary<int, Renderer[]> _enemyTileRenderers = new Dictionary<int, Renderer[]>();
        private readonly Dictionary<CellRef, Renderer[]> _playerTileRenderers = new Dictionary<CellRef, Renderer[]>();
        private readonly Dictionary<CellRef, GameObject> _playerOpenTileGos = new Dictionary<CellRef, GameObject>();
        private readonly Dictionary<CellRef, GameObject> _playerLockedTileGos = new Dictionary<CellRef, GameObject>();
        private readonly Dictionary<CellRef, Renderer> _playerBorders = new Dictionary<CellRef, Renderer>();
        private GameObject _capturedFlagL;
        private GameObject _capturedFlagR;
        private Quaternion _capturedFlagLRestRot = Quaternion.identity;
        private Quaternion _capturedFlagRRestRot = Quaternion.identity;
        private bool _capturedFlagActive;

        private readonly Dictionary<string, List<UnitVisual>> _unitPoolByKey = new Dictionary<string, List<UnitVisual>>(StringComparer.Ordinal);
        private readonly List<UnitVisual> _activeUnits = new List<UnitVisual>();
        private readonly Dictionary<int, UnitVisual> _unitsById = new Dictionary<int, UnitVisual>();
        private readonly Dictionary<int, Vector3> _unitTargetPos = new Dictionary<int, Vector3>();
        private readonly Dictionary<int, float> _unitShakeTimer = new Dictionary<int, float>();
        private readonly Dictionary<int, bool> _unitDead = new Dictionary<int, bool>();

        private readonly List<ActiveLineEffect> _linePool = new List<ActiveLineEffect>();
        private readonly ActiveProjectile[] _projectiles = new ActiveProjectile[MaxProjectiles];
        private readonly ActiveParticle[] _particles = new ActiveParticle[MaxModelParticles];
        private readonly List<ActiveMergeSlide> _mergeSlides = new List<ActiveMergeSlide>(4);
        private readonly FxLayer _fx;
        private readonly Dictionary<int, float> _unitPopDelay = new Dictionary<int, float>();
        private readonly List<PendingHop> _pendingHops = new List<PendingHop>(16);
        private Transform _emblem;
        private Vector3 _emblemStart;
        private Quaternion _emblemRotation;
        internal float BattleRate = 1f;
        private readonly int[] _pollenIndices = new int[] { -1, -1, -1, -1, -1 };
        private readonly Vector3[] _pollenBase = new Vector3[5];
        private readonly float[] _pollenPhase = new float[5];
        private readonly float[] _pollenSpeed = new float[5];

        private UnitVisual _dragGhost;
        private Vector3 _lastDragGhostPos;
        private bool _hasLastDragGhostPos;
        private FortVisual _fortVisual;
        private float _lastAspect = -1f;
        private const float BattleViewShift = 1.35f;
        private const float ResultViewShift = 2.6f; // on top of the battle shift: survivors stand below the banner
        private Vector3 _glideStart;
        private float _orthoStart;
        private float _glide = 1f;
        private float _battleViewTarget;
        private float _animClock;
        private int _aliveParticles;
        private bool _usesModelCells;
        private bool _lastReducedMotion;
        private float _shakeAmp;
        private float _shakeTimer;
        private float _shakeDuration;
        private Vector3 _shakeOffset;
        private float _freezeTimer;
        private bool _victoryActive;
        private bool _victoryFlagFlipped;
        private float _victoryClock;
        private int _victoryGlowIndex = -1;
        private bool _hasBraziers;
        private Vector3 _brazierPosL;
        private Vector3 _brazierPosR;
        private bool _idleCreated;
        private int _brazierGlowL = -1;
        private int _brazierGlowR = -1;
        private int _brazierTipL = -1;
        private int _brazierTipR = -1;

        public Camera Camera { get { return _camera; } }
        public FortVisual FortVisual { get { return _fortVisual; } }
        public PaintedField PaintedField { get { return _paintedField; } }
        public bool IsPainted { get { return _painted; } }
        public int ActiveUnitCount { get { return _activeUnits.Count; } }
        public int PooledUnitCount
        {
            get
            {
                int total = 0;
                foreach (KeyValuePair<string, List<UnitVisual>> kv in _unitPoolByKey)
                {
                    total += kv.Value.Count;
                }
                return total;
            }
        }
        public int AliveParticleCount { get { return _aliveParticles + (_fx != null ? _fx.AliveTransientCount : 0); } }
        public int ActiveMergeCount { get { return _mergeSlides.Count; } }

        public BoardView3D(Transform parent, IUnitVisualFactory unitFactory = null, IFortVisualFactory fortFactory = null)
        {
            _painted = PaintedLook.Enabled;
            if (_painted && unitFactory == null)
            {
                _paintedUnitFactory = new PaintedUnitFactory();
                _unitFactory = _paintedUnitFactory;
            }
            else
            {
                _unitFactory = unitFactory ?? new ModelUnitFactory();
                _paintedUnitFactory = _unitFactory as PaintedUnitFactory;
            }
            _fortFactory = fortFactory ?? new ModelFortFactory();

            _root = new GameObject("BoardWorld3D");
            _root.transform.SetParent(parent, false);

            // Orthographic camera pitched at 50 deg so back-row faces remain clearly visible.
            var camGo = new GameObject("MainCamera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(_root.transform, false);
            _camera = camGo.AddComponent<Camera>();
            _camera.orthographic = true;
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = SkyBgColor;
            _camera.nearClipPlane = 0.3f;
            _camera.farClipPlane = 100f;
            _camera.allowHDR = false;
            _camera.allowMSAA = true;
            camGo.AddComponent<AudioListener>();

            _playfieldGroup = new GameObject("Playfield");
            _playfieldGroup.transform.SetParent(_root.transform, false);

            if (_painted)
            {
                _paintedField = new PaintedField(_playfieldGroup.transform, _camera);
            }
            else
            {
                _ims3dFieldModel = Ims3dModel.Load(Ims3dModel.ResourcesFolder + "Field");
                _usesIms3dField = _ims3dFieldModel != null;
            }

            UpdateCameraFraming((float)Mathf.Max(1, Screen.width) / Mathf.Max(1, Screen.height));

            // Single warm key light from upper left with soft shadow.
            var lightGo = new GameObject("DirectionalLight");
            lightGo.transform.SetParent(_root.transform, false);
            lightGo.transform.rotation = Quaternion.Euler(50f, -35f, 0f);
            _sun = lightGo.AddComponent<Light>();
            _sun.type = LightType.Directional;
            _sun.color = WarmSunColor;
            _sun.intensity = 1.15f;
            _sun.shadows = LightShadows.Soft;
            _sun.shadowStrength = 0.55f;

            if (_painted)
            {
                _hasBraziers = true;
                _brazierPosL = _paintedField.GetBrazierPosition(0);
                _brazierPosR = _paintedField.GetBrazierPosition(1);
            }
            else if (_usesIms3dField)
            {
                BuildIms3dFieldAndTiles();
                BuildIms3dSkyBackdrop();
                BuildBanners();
            }
            else
            {
                BuildGroundAndTiles();
                BuildEnvironmentProps();
                BuildBanners();
            }
            BuildLinePool(8);
            BuildProjectilePool();
            BuildParticlePool();
            _fx = new FxLayer(_playfieldGroup.transform);
            InitPollenSeeds();
        }

        public bool IsPlayfieldVisible { get { return _playfieldGroup.activeSelf; } }

        /// <summary>Finishes a running camera glide at once (still pictures, tests).</summary>
        public void SnapCamera()
        {
            _glide = 1f;
            ApplyCamera();
        }

        public void SetPlayfieldVisible(bool visible)
        {
            _playfieldGroup.SetActive(visible);
            if (_ims3dSkyGo != null)
            {
                _ims3dSkyGo.SetActive(visible);
            }
        }

        public void UpdateCameraFraming(float aspect)
        {
            float safeAspect = Mathf.Clamp(aspect, 0.35f, 1.8f);
            if (Mathf.Abs(safeAspect - _lastAspect) < 0.001f)
            {
                return;
            }
            _lastAspect = safeAspect;
            ApplyCamera();
        }

        /// <summary>
        /// Share of the screen height the phone keeps free at the bottom. The draft tray and tip stand that much higher,
        /// so the 3D draft view draws back a little: the reserve row rises with them and the fort's top stays in place.
        /// </summary>
        public void SetDraftSafeBottom(float share)
        {
            share = Mathf.Clamp(share, 0f, 0.08f);
            if (!_usesIms3dField || Mathf.Abs(share - _draftSafeBottom) < 0.0005f) return;
            _draftSafeBottom = share;
            ApplyCamera();
        }

        /// <summary>In battle there is no tray, so the scene glides down and the free room goes above the fort.</summary>
        public void SetBattleView(bool on, bool instant, bool result = false)
        {
            if (_painted)
            {
                _battleViewTarget = 0f;
                _glide = 1f;
                ApplyCamera();
                return;
            }
            float battleShift = _usesIms3dField ? Ims3dBattleViewShift : BattleViewShift;
            float target = !on ? 0f : result ? battleShift + ResultViewShift : battleShift;
            if (target != _battleViewTarget)
            {
                // Start at the displayed pose, including any unfinished pan or shake.
                _glideStart = _camera.transform.position;
                _orthoStart = _camera.orthographicSize;
                _shakeOffset = Vector3.zero;
                _shakeTimer = 0f;
                _battleViewTarget = target;
                _glide = 0f;
            }
            if (instant) SnapCamera();
        }

        private void TickCamera(float dt)
        {
            if (_glide >= 1f)
            {
                return;
            }
            _glide = Mathf.MoveTowards(_glide, 1f, dt / 0.45f);
            ApplyCamera();
        }

        private void ApplyCamera()
        {
            float safeAspect = _lastAspect > 0f ? _lastAspect : 0.46f;
            // 50 degrees: a front-row figure must not hide the one behind it.
            Quaternion rot = Quaternion.Euler(50f, 0f, 0f);
            Vector3 target = new Vector3(0f, 0f, -0.10f);
            _camera.transform.rotation = rot;
            if (_painted)
            {
                PaintedField.Frame(safeAspect, out float ortho, out float shiftUp);
                _camera.transform.position = PaintedField.ViewOrigin + (rot * Vector3.up) * shiftUp + _shakeOffset;
                _camera.orthographicSize = ortho;
                if (_paintedUnitFactory != null)
                {
                    _paintedUnitFactory.SetCameraBasis(rot, _camera.transform.up);
                }
                if (_paintedField != null)
                {
                    _paintedField.UpdateLayout(_camera, safeAspect);
                    if (_paintedUnitFactory != null)
                    {
                        _paintedUnitFactory.SetTileWorldWidth(_paintedField.GetAverageTileWorldWidth());
                    }
                    _brazierPosL = _paintedField.GetBrazierPosition(0);
                    _brazierPosR = _paintedField.GetBrazierPosition(1);
                    if (_fortVisual != null)
                    {
                        _fortVisual.Root.transform.position = GetFortPosition();
                    }
                    RefreshPaintedUnitScales();
                }
                return;
            }
            if (_usesIms3dField)
            {
                Quaternion fieldRot = Quaternion.Euler(Ims3dCameraPitch, 0f, 0f);
                Vector3 fieldTarget = new Vector3(0f, 0f, Ims3dCameraTargetZ);
                _camera.transform.rotation = fieldRot;
                float glideT = Mathf.SmoothStep(0f, 1f, _glide);
                bool inBattle = _battleViewTarget > 0.01f;
                float targetOrtho = inBattle
                    ? Mathf.Max(Ims3dBattleMinOrthoSize, Ims3dBattleHalfWidth / safeAspect)
                    : Mathf.Max(Ims3dMinOrthoSize, Ims3dHalfWidth / safeAspect) * (1f + 1.5f * _draftSafeBottom);
                float draftLift = inBattle ? 0f : 0.63f * _draftSafeBottom * 2f * targetOrtho;
                Vector3 fieldBasePos = fieldTarget - (fieldRot * Vector3.forward) * 26f
                    + (fieldRot * Vector3.up) * (_battleViewTarget - draftLift);
                fieldBasePos = Vector3.Lerp(_glideStart, fieldBasePos, glideT);
                _camera.transform.position = fieldBasePos + _shakeOffset;
                _camera.orthographicSize = (_glide < 1f && _orthoStart > 0.1f)
                    ? Mathf.Lerp(_orthoStart, targetOrtho, glideT)
                    : targetOrtho;
                if (_ims3dSkyGo != null)
                {
                    float skyH = _camera.orthographicSize * 2.04f;
                    float skyW = skyH * safeAspect * 1.15f;
                    _ims3dSkyGo.transform.localScale = new Vector3(skyW, skyH, 1f);
                }
                return;
            }
            Vector3 basePos = target - (rot * Vector3.forward) * 26f
                + (rot * Vector3.up) * _battleViewTarget;
            basePos = Vector3.Lerp(_glideStart, basePos, Mathf.SmoothStep(0f, 1f, _glide));
            // Shake offset is added after framing so framing itself never drifts.
            _camera.transform.position = basePos + _shakeOffset;
            // Fills height between top bar and bottom tray on 9:19.5, 9:16, and 3:4.
            _camera.orthographicSize = Mathf.Max(6.85f, 3.20f / safeAspect);
        }

        private void RefreshPaintedUnitScales()
        {
            if (_paintedField == null || _paintedUnitFactory == null)
            {
                return;
            }
            float avgW = _paintedField.GetAverageTileWorldWidth();
            for (int i = 0; i < _activeUnits.Count; i++)
            {
                UnitVisual v = _activeUnits[i];
                if (!v.UsesPainted) { FitPaintedLegacyFallback(v); continue; }
                v.PaintedBaseTileWidth = avgW;
                float scale = _paintedUnitFactory.ComputeScaleForTier(v.Tier, avgW);
                v.BaseScale = scale;
                v.LabelAnchorOffset = _camera.transform.up * (0.98f * scale);
                if (v.ModelRoot != null)
                {
                    v.ModelRoot.localRotation = _camera.transform.rotation;
                    v.ModelRoot.localScale = Vector3.one * scale;
                }
                if (v.BasePart != null)
                {
                    v.BasePart.localRotation = _camera.transform.rotation;
                    v.BasePart.localScale = Vector3.one * scale;
                }
            }
        }

        // The painted picture is anchored near the FRONT EDGE of the tile (0.93).
        // A physical 3D base is anchored at its CENTER, so keep the logical unit root
        // at the legal cell and shift the visual-only anchor toward the tile centre.
        private readonly Dictionary<Transform, Vector3> _paintedLegacyRankRestScale = new Dictionary<Transform, Vector3>();

        private void FitPaintedLegacyFallback(UnitVisual v)
        {
            if (!_painted || _paintedField == null || v == null || v.UsesPainted ||
                v.UsesIms3d || !v.UsesModel || v.ModelRoot == null || v.BaseRenderer == null)
                return;
            Vector3 p = v.Root.transform.position;
            float best = float.PositiveInfinity;
            float tileW = _paintedField.GetAverageTileWorldWidth();
            Vector3 visualOffset = Vector3.zero;
            for (int i = 0; i < BoardGeometry.BoardSlotCount; i++)
            {
                Vector3 slot = v.Side == TeamSide.Player ? GetPlayerCellPosition(CellRef.Board(i)) : GetEnemySlotPosition(i);
                float d = (new Vector2(slot.x - p.x, slot.z - p.z)).sqrMagnitude;
                if (d >= best) continue;
                best = d;
                PaintedField.TileQuad tile = v.Side == TeamSide.Player ? _paintedField.GetPlayerTile(i) : _paintedField.GetEnemyTile(i);
                tileW = v.Side == TeamSide.Player ? _paintedField.GetPlayerCellWorldWidth(CellRef.Board(i)) : _paintedField.GetEnemyTileWorldWidth(i);
                tileW *= tile.WidthAt(0.5f) / Mathf.Max(0.001f, tile.WidthAt(IMS.View.PaintedField.UnitBaseRowT));
                visualOffset = _paintedField.ImageToGroundWorld(tile.Center()) - slot;
            }
            if (v.Side == TeamSide.Player)
            {
                for (int i = 0; i < 2; i++)
                {
                    Vector3 slot = GetPlayerCellPosition(CellRef.Reserve(i));
                    float d = (new Vector2(slot.x - p.x, slot.z - p.z)).sqrMagnitude;
                    if (d >= best) continue;
                    best = d;
                    tileW = _paintedField.GetPlayerCellWorldWidth(CellRef.Reserve(i));
                    visualOffset = _paintedField.GetReserveCenter(i) - slot;
                }
            }
            visualOffset.y = 0f;
            Transform anchor = v.Root.transform.Find("PaintedLegacyAnchor");
            if (anchor == null)
            {
                anchor = new GameObject("PaintedLegacyAnchor").transform;
                anchor.SetParent(v.Root.transform, false);
                v.ModelRoot.SetParent(anchor, false);
                if (v.TeamRingRenderer != null)
                    v.TeamRingRenderer.transform.SetParent(anchor, false);
            }
            anchor.localPosition = visualOffset;
            float target = Mathf.Max(0.01f, tileW) * (0.78f + 0.05f * Mathf.Clamp(v.Tier - 1, 0, 2));
            Quaternion rotation = v.ModelRoot.localRotation;
            v.ModelRoot.localRotation = Quaternion.Euler(0f, GetUnitBaseYaw(v.Side), 0f);
            v.ModelRoot.localScale = Vector3.one;
            float source = v.BaseRenderer.bounds.size.x;
            float nominal = ModelUnitFactory.GetUnitVisualScale(v.UnitDef) * ModelUnitFactory.RankScale(v.Tier);
            float fit = Mathf.Min(nominal, target / Mathf.Max(0.01f, source));
            v.BaseScale = fit;
            v.ModelRoot.localScale = Vector3.one * fit;

            // Do not shrink the whole bird/troop at T2/T3 to accommodate an oversized
            // decorative flag/rim. Fit those ornaments independently, preserving ranks.
            foreach (GameObject part in new[]{v.Tier2Rim, v.Tier3Crown})
            {
                if (part == null) continue;
                Transform rt = part.transform;
                if (!_paintedLegacyRankRestScale.TryGetValue(rt, out Vector3 rest))
                {
                    rest = rt.localScale;
                    _paintedLegacyRankRestScale.Add(rt, rest);
                }
                rt.localScale = rest;
                if (!part.activeSelf) continue;
                float w = 0f;
                foreach (Renderer rr in part.GetComponentsInChildren<Renderer>())
                    w = Mathf.Max(w, rr.bounds.size.x);
                rt.localScale = rest * Mathf.Min(1f, tileW * 0.92f / Mathf.Max(0.01f, w));
            }
            v.ModelRoot.localRotation = rotation;
            v.LabelAnchorOffset = visualOffset + new Vector3(0f, 1.48f * fit, 0f);
            v.FootAnchorOffset = visualOffset + new Vector3(0f, 0.04f, -0.44f * fit);
            if (v.TeamRingRenderer != null)
            {
                Transform rt = v.TeamRingRenderer.transform;
                rt.localScale = Vector3.one;
                float ringWidth = Mathf.Max(0.01f, v.TeamRingRenderer.bounds.size.x);
                rt.localScale = Vector3.one * Mathf.Min(Mathf.Max(0.96f, nominal), target / ringWidth);
            }
        }

        public void TriggerCameraShake(float amplitude, float duration = 0.22f)
        {
            float battleShift = _usesIms3dField ? Ims3dBattleViewShift : BattleViewShift;
            if ((_glide < 1f && _battleViewTarget == battleShift) || _lastReducedMotion || amplitude <= 0f || duration <= 0f)
            {
                return;
            }
            if (amplitude >= _shakeAmp * (_shakeDuration > 0f ? (_shakeTimer / _shakeDuration) : 0f))
            {
                _shakeAmp = amplitude;
                _shakeDuration = duration;
                _shakeTimer = duration;
            }
        }

        private void TickCameraShake(float dt, bool reducedMotion)
        {
            if (reducedMotion || _shakeTimer <= 0f)
            {
                if (_shakeOffset.sqrMagnitude > 0f)
                {
                    _shakeOffset = Vector3.zero;
                    _shakeTimer = 0f;
                    _shakeAmp = 0f;
                    ApplyCamera();
                }
                return;
            }
            _shakeTimer = Mathf.Max(0f, _shakeTimer - dt);
            float t = _shakeDuration > 0f ? (_shakeTimer / _shakeDuration) : 0f;
            float mag = _shakeAmp * t * t;
            Vector3 r = _camera.transform.right;
            Vector3 u = _camera.transform.up;
            float ox = Mathf.Sin(_animClock * 97f) * mag;
            float oy = Mathf.Cos(_animClock * 113f) * mag;
            _shakeOffset = r * ox + u * oy;
            ApplyCamera();
        }

        public Vector3 GetEnemySlotPosition(int slot)
        {
            if (_painted && _paintedField != null)
            {
                return _paintedField.GetEnemySlotPosition(slot);
            }
            int row = BoardGeometry.RowOf(slot);
            int col = BoardGeometry.ColOf(slot);
            float x = (col - 1.5f) * CellSpacingX;
            float z = row == 0 ? EnemyFrontZ : EnemyRearZ;
            return new Vector3(x, _usesIms3dField ? Ims3dTileTopY : 0f, z);
        }

        public Vector3 GetPlayerCellPosition(CellRef cell)
        {
            if (_painted && _paintedField != null)
            {
                return _paintedField.GetPlayerCellPosition(cell);
            }
            float y = _usesIms3dField ? Ims3dTileTopY : 0f;
            if (cell.Kind == CellKind.Board)
            {
                int row = BoardGeometry.RowOf(cell.Index);
                int col = BoardGeometry.ColOf(cell.Index);
                float x = (col - 1.5f) * CellSpacingX;
                float z = row == 0 ? PlayerFrontZ : PlayerRearZ;
                return new Vector3(x, y, z);
            }
            float rx = (cell.Index == 0 ? -0.5f : 0.5f) * ReserveSpacingX;
            return new Vector3(rx, y, ReserveZ);
        }

        public Vector3 GetFortPosition()
        {
            if (_painted && _paintedField != null)
            {
                return _paintedField.GetFortPosition();
            }
            return new Vector3(0f, 0f, FortZ);
        }

        public Vector3 GetFortGateCenterPosition()
        {
            if (_painted && _paintedField != null)
            {
                return _paintedField.GetGateCenterPosition();
            }
            return GetFortPosition() + new Vector3(0f, _usesIms3dField ? 1.85f : 2.2f, -0.7f);
        }

        public Vector3 GetFortBannerLabelPosition()
        {
            if (_painted && _paintedField != null)
            {
                return _paintedField.GetFortLabelPosition();
            }
            return GetFortPosition() + Vector3.up * (_usesIms3dField ? 2.5f : 2.8f);
        }

        public Vector3 GetFortSpirePosition(int sealIndex)
        {
            if (_painted && _paintedField != null)
            {
                return _paintedField.GetFortSpirePosition(sealIndex);
            }
            if (sealIndex == 0)
            {
                return new Vector3(_usesIms3dField ? -1.55f : -1.76f, _usesIms3dField ? 1.90f : 2.24f, FortZ - 0.66f);
            }
            return new Vector3(_usesIms3dField ? 1.55f : 1.76f, _usesIms3dField ? 1.90f : 2.24f, FortZ - 0.66f);
        }

        public Vector3 GetSiegeStandPosition(int survivorIndex, int survivorCount)
        {
            if (_painted && _paintedField != null)
            {
                return _paintedField.GetSiegeStandPosition(survivorIndex, survivorCount);
            }
            int count = Mathf.Max(1, survivorCount);
            int row = survivorIndex >= 4 ? 1 : 0;
            int colIdx = survivorIndex >= 4 ? (survivorIndex - 4) : survivorIndex;
            int rowCount = row == 0 ? Mathf.Min(4, count) : Mathf.Max(1, count - 4);
            float spacing = Mathf.Min(1.30f, 4.6f / Mathf.Max(1, rowCount));
            float x = (colIdx - (rowCount - 1) * 0.5f) * spacing;
            float z = FortZ - 1.85f - row * 1.42f;
            return new Vector3(x, _usesIms3dField ? Ims3dTileTopY : 0f, z);
        }

        public bool ScreenPointToCell(Vector2 screenPos, out CellRef cell)
        {
            if (_painted && _paintedField != null)
            {
                return _paintedField.ScreenPointToCell(screenPos, out cell);
            }
            Ray ray = _camera.ScreenPointToRay(screenPos);
            var ground = new Plane(Vector3.up, new Vector3(0f, _usesIms3dField ? Ims3dTileTopY : 0f, 0f));
            float enter;
            if (!ground.Raycast(ray, out enter))
            {
                cell = default(CellRef);
                return false;
            }
            Vector3 hit = ray.GetPoint(enter);
            float halfW = CellSpacingX * 0.5f;
            float halfD = CellSpacingZ * 0.5f;

            for (int s = 0; s < BoardGeometry.BoardSlotCount; s++)
            {
                CellRef c = CellRef.Board(s);
                Vector3 pos = GetPlayerCellPosition(c);
                if (Mathf.Abs(hit.x - pos.x) <= halfW && Mathf.Abs(hit.z - pos.z) <= halfD)
                {
                    cell = c;
                    return true;
                }
            }

            for (int r = 0; r < BoardGeometry.ReserveSlotCount; r++)
            {
                CellRef c = CellRef.Reserve(r);
                Vector3 pos = GetPlayerCellPosition(c);
                if (Mathf.Abs(hit.x - pos.x) <= halfW && Mathf.Abs(hit.z - pos.z) <= halfD)
                {
                    cell = c;
                    return true;
                }
            }

            cell = default(CellRef);
            return false;
        }

        public bool ScreenPointToUnitId(Vector2 screenPos, out int unitId)
        {
            if (_painted && _camera != null)
            {
                float bestScreenDistSq = float.MaxValue;
                int bestPaintedId = -1;
                float hitRadius = Mathf.Max(42f, _camera.pixelHeight * 0.055f);
                float hitRadiusSq = hitRadius * hitRadius;
                for (int i = 0; i < _activeUnits.Count; i++)
                {
                    UnitVisual v = _activeUnits[i];
                    if (!v.Root.activeSelf || v.Dying) continue;
                    Vector3 centerWorld = v.Root.transform.position + _camera.transform.up * (v.BaseScale * 0.45f);
                    Vector3 sp = _camera.WorldToScreenPoint(centerWorld);
                    float dx = screenPos.x - sp.x;
                    float dy = screenPos.y - sp.y;
                    float dSq = dx * dx + dy * dy;
                    if (dSq < hitRadiusSq && dSq < bestScreenDistSq)
                    {
                        bestScreenDistSq = dSq;
                        bestPaintedId = v.VisualId;
                    }
                }
                unitId = bestPaintedId;
                return bestPaintedId >= 0;
            }
            Ray ray = _camera.ScreenPointToRay(screenPos);
            var plane = new Plane(Vector3.up, new Vector3(0f, 0.5f, 0f));
            float enter;
            if (!plane.Raycast(ray, out enter))
            {
                unitId = -1;
                return false;
            }
            Vector3 hit = ray.GetPoint(enter);
            float bestDistSq = 0.72f * 0.72f;
            int bestId = -1;
            for (int i = 0; i < _activeUnits.Count; i++)
            {
                UnitVisual v = _activeUnits[i];
                if (!v.Root.activeSelf || v.Dying)
                {
                    continue;
                }
                Vector3 p = v.Root.transform.position;
                float dx = hit.x - p.x;
                float dz = hit.z - p.z;
                float dSq = dx * dx + dz * dz;
                if (dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    bestId = v.VisualId;
                }
            }
            unitId = bestId;
            return bestId >= 0;
        }

        public Vector3 ScreenPointToBoardPlane(Vector2 screenPos, float heightOffset)
        {
            Ray ray = _camera.ScreenPointToRay(screenPos);
            var plane = new Plane(Vector3.up, new Vector3(0f, heightOffset, 0f));
            float enter;
            if (plane.Raycast(ray, out enter))
            {
                return ray.GetPoint(enter);
            }
            return new Vector3(0f, heightOffset, 0f);
        }

        public void SetPlayerCellHighlight(CellRef cell, CellHighlight highlight)
        {
            if (_painted && _paintedField != null)
            {
                _paintedField.SetPlayerCellHighlight(cell, highlight);
                return;
            }
            Renderer[] tiles;
            if (!_playerTileRenderers.TryGetValue(cell, out tiles))
            {
                return;
            }
            Renderer border;
            _playerBorders.TryGetValue(cell, out border);

            if (_usesIms3dField)
            {
                string texName = cell.Kind == CellKind.Reserve ? _ims3dReserveTileTex : _ims3dPlayerTileTex;
                Color tint = Color.white;
                bool showRing = false;
                Color ringColor = Color.white;
                switch (highlight)
                {
                    case CellHighlight.Closed:
                        tint = Ims3dClosedTint;
                        showRing = true;
                        ringColor = Ims3dClosedRingColor;
                        break;
                    case CellHighlight.Legal:
                        tint = Ims3dLegalTint;
                        showRing = true;
                        ringColor = Ims3dLegalRingColor;
                        break;
                    case CellHighlight.Match:
                        tint = Ims3dMatchTint;
                        showRing = true;
                        ringColor = Ims3dMatchRingColor;
                        break;
                    case CellHighlight.Selected:
                        tint = Ims3dSelectedTint;
                        showRing = true;
                        ringColor = Ims3dSelectedRingColor;
                        break;
                    default:
                        tint = Color.white;
                        showRing = false;
                        break;
                }
                for (int i = 0; i < tiles.Length; i++)
                {
                    Ims3dModel.ApplyPerRendererTextureAndColor(tiles[i], texName, tint);
                }
                GameObject ringGo;
                if (_ims3dHighlightRings.TryGetValue(cell, out ringGo) && ringGo != null)
                {
                    ringGo.SetActive(showRing);
                    Renderer ringRend;
                    if (showRing && _ims3dHighlightRends.TryGetValue(cell, out ringRend) && ringRend != null)
                    {
                        if (_ims3dHighlightBlock == null)
                        {
                            _ims3dHighlightBlock = new MaterialPropertyBlock();
                        }
                        _ims3dHighlightBlock.Clear();
                        _ims3dHighlightBlock.SetColor(HighlightColorId, ringColor);
                        ringRend.SetPropertyBlock(_ims3dHighlightBlock);
                    }
                }
                return;
            }

            if (_usesModelCells)
            {
                GameObject openGo;
                GameObject lockedGo;
                bool hasLocked = _playerLockedTileGos.TryGetValue(cell, out lockedGo) && lockedGo != null;
                bool hasOpen = _playerOpenTileGos.TryGetValue(cell, out openGo) && openGo != null;

                if (highlight == CellHighlight.Closed && hasLocked)
                {
                    if (hasOpen) openGo.SetActive(false);
                    lockedGo.SetActive(true);
                    return;
                }

                if (hasLocked) lockedGo.SetActive(false);
                if (hasOpen) openGo.SetActive(true);

                switch (highlight)
                {
                    case CellHighlight.Closed:
                        ToyMaterialLibrary.ApplyBlockToMany(tiles, ClosedTileTint, 0f, 0.70f);
                        break;
                    case CellHighlight.Open:
                        ToyMaterialLibrary.ApplyBlockToMany(tiles, Color.white, 0f, 0f);
                        break;
                    case CellHighlight.Legal:
                        ToyMaterialLibrary.ApplyBlockToMany(tiles, LegalTileTint, 0.08f, 0f);
                        break;
                    case CellHighlight.Match:
                        ToyMaterialLibrary.ApplyBlockToMany(tiles, MatchTileTint, 0.16f, 0f);
                        break;
                    case CellHighlight.Selected:
                        ToyMaterialLibrary.ApplyBlockToMany(tiles, SelectedTileTint, 0.06f, 0f);
                        break;
                    default:
                        ToyMaterialLibrary.ApplyBlockToMany(tiles, Color.white, 0f, 0f);
                        break;
                }
                return;
            }

            if (tiles.Length == 0 || tiles[0] == null)
            {
                return;
            }
            Renderer tile = tiles[0];
            switch (highlight)
            {
                case CellHighlight.Closed:
                    tile.sharedMaterial = GreyMaterialFactory.GetLit(0.42f);
                    if (border != null) border.sharedMaterial = GreyMaterialFactory.GetUnlit(0.30f);
                    break;
                case CellHighlight.Open:
                    tile.sharedMaterial = GreyMaterialFactory.GetLit(0.74f);
                    if (border != null) border.sharedMaterial = GreyMaterialFactory.GetUnlit(0.45f);
                    break;
                case CellHighlight.Legal:
                    tile.sharedMaterial = GreyMaterialFactory.GetLit(0.90f);
                    if (border != null) border.sharedMaterial = GreyMaterialFactory.GetUnlit(0.18f);
                    break;
                case CellHighlight.Match:
                    tile.sharedMaterial = GreyMaterialFactory.GetLit(0.98f);
                    if (border != null) border.sharedMaterial = GreyMaterialFactory.GetUnlit(0.04f);
                    break;
                case CellHighlight.Selected:
                    tile.sharedMaterial = GreyMaterialFactory.GetLit(0.60f);
                    if (border != null) border.sharedMaterial = GreyMaterialFactory.GetUnlit(0.05f);
                    break;
                default:
                    tile.sharedMaterial = GreyMaterialFactory.GetLit(0.70f);
                    if (border != null) border.sharedMaterial = GreyMaterialFactory.GetUnlit(0.40f);
                    break;
            }
        }

        public void ResetPlayerHighlights(NodeDef node)
        {
            for (int s = 0; s < BoardGeometry.BoardSlotCount; s++)
            {
                bool open = node != null && BoardGeometry.IsSlotOpen(node.Level, node.Slots, s);
                SetPlayerCellHighlight(CellRef.Board(s), open ? CellHighlight.Open : CellHighlight.Closed);
            }
            for (int r = 0; r < BoardGeometry.ReserveSlotCount; r++)
            {
                SetPlayerCellHighlight(CellRef.Reserve(r), CellHighlight.Open);
            }
        }

        /// <summary>During Field, Siege, and Result all 8 board cells are playable by rule, so none look locked.</summary>
        public void ResetPlayerHighlightsForBattle()
        {
            for (int s = 0; s < BoardGeometry.BoardSlotCount; s++)
            {
                SetPlayerCellHighlight(CellRef.Board(s), CellHighlight.Open);
            }
            for (int r = 0; r < BoardGeometry.ReserveSlotCount; r++)
            {
                SetPlayerCellHighlight(CellRef.Reserve(r), CellHighlight.Open);
            }
        }

        /// <summary>Shows a fort in the land its level belongs to; level 0 keeps the land as it is.</summary>
        public void SetFort(FortRule rule, int level = 0)
        {
            ReleaseVictoryFx();
            if (_painted && _paintedField != null)
            {
                if (level > 0)
                {
                    _paintedField.SetLevel(level);
                }
                _paintedField.SetFortState(rule, true);
                if (_fortVisual == null)
                {
                    _fortVisual = _fortFactory.Create(_playfieldGroup.transform, rule);
                }
                else
                {
                    _fortFactory.Configure(_fortVisual, rule);
                }
                _fortVisual.Root.transform.position = GetFortPosition();
                HideFortRenderers(_fortVisual);
                _gateShake = 0f;
                _paintedField.SetFortShakeOffset(0f);
                SetGateProgress(0, 1);
                SetCapturedFlagVisible(_fortVisual, false);
                _fortVisual.Root.SetActive(true);
                return;
            }
            if (level > 0 && _ground != null)
            {
                _ground.SetLevel(level);
            }
            if (_fortVisual == null)
            {
                _fortVisual = _fortFactory.Create(_playfieldGroup.transform, rule);
            }
            else
            {
                if (_fortVisual.Rule != rule)
                {
                    // Destroy is deferred until end of frame when the factory swaps models.
                    Array.Clear(_cracks, 0, 2);
                    Array.Clear(_broken, 0, 2);
                }
                _fortFactory.Configure(_fortVisual, rule);
            }
            if (_fortVisual.UsesIms3d)
            {
                _fortVisual.Root.transform.position = GetFortPosition() + new Vector3(0f, 0f, _fortVisual.Ims3dFrontOffsetZ);
                _fortVisual.Root.transform.localRotation = _fortVisual.Ims3dBaseRotation;
            }
            else
            {
                _fortVisual.Root.transform.position = GetFortPosition();
                _fortVisual.Root.transform.localRotation = Quaternion.identity;
            }
            _gateShake = 0f;
            SetGateProgress(0, 1);
            ApplyFortLook();
            EnsureCapturedFlags(_fortVisual);
            SetCapturedFlagVisible(_fortVisual, false);
            _fortVisual.Root.SetActive(true);
        }

        private static void HideFortRenderers(FortVisual fv)
        {
            if (fv == null || fv.Root == null) return;
            Renderer[] rends = fv.Root.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < rends.Length; i++)
            {
                rends[i].enabled = false;
            }
        }

        public void HideFort()
        {
            ReleaseVictoryFx();
            if (_painted && _paintedField != null)
            {
                _paintedField.SetFortState(_fortVisual != null ? _fortVisual.Rule : FortRule.GATE, false);
            }
            if (_fortVisual != null)
            {
                _fortVisual.Root.SetActive(false);
            }
        }

        public void SetFortPreferredFaction(Faction? preferred)
        {
            if (_painted && _paintedField != null)
            {
                if (_fortVisual != null) _fortVisual.PreferredFaction = preferred;
                _paintedField.SetFortPreferredGlow(preferred);
                return;
            }
            if (_fortVisual == null || !_fortVisual.UsesModel)
            {
                return;
            }
            _fortVisual.PreferredFaction = preferred;

            if (_fortVisual.Rule == FortRule.RUNE)
            {
                bool isEmber = preferred == Faction.Ember;
                bool isGrove = preferred == Faction.Grove;
                bool isFrost = preferred == Faction.Frost;
                ToyMaterialLibrary.ApplyBlockToMany(_fortVisual.GemEmberRenderers, isEmber ? Color.white : DimGemTint, isEmber ? 0.22f : 0f, isEmber ? 0f : 0.22f);
                ToyMaterialLibrary.ApplyBlockToMany(_fortVisual.GemGroveRenderers, isGrove ? Color.white : DimGemTint, isGrove ? 0.22f : 0f, isGrove ? 0f : 0.22f);
                ToyMaterialLibrary.ApplyBlockToMany(_fortVisual.GemFrostRenderers, isFrost ? Color.white : DimGemTint, isFrost ? 0.22f : 0f, isFrost ? 0f : 0.22f);
                if (_fortVisual.GemEmber != null) _fortVisual.GemEmber.localScale = Vector3.one * (isEmber ? 1.32f : 1.12f);
                if (_fortVisual.GemGrove != null) _fortVisual.GemGrove.localScale = Vector3.one * (isGrove ? 1.32f : 1.12f);
                if (_fortVisual.GemFrost != null) _fortVisual.GemFrost.localScale = Vector3.one * (isFrost ? 1.32f : 1.12f);
            }
            else if (_fortVisual.Rule == FortRule.CRYSTAL && _fortVisual.CrystalRenderers != null)
            {
                int activeIdx = preferred.HasValue ? (int)preferred.Value : -1;
                for (int i = 0; i < _fortVisual.CrystalRenderers.Length; i++)
                {
                    bool active = i == activeIdx;
                    ToyMaterialLibrary.ApplyBlockToMany(_fortVisual.CrystalRenderers[i], active ? Color.white : DimGemTint, active ? 0.22f : 0f, active ? 0f : 0.22f);
                }
            }
        }

        private readonly GameObject[] _cracks = new GameObject[2];
        private readonly GameObject[] _broken = new GameObject[2];
        private float _gateShake, _smokeDelay;

        public int GateStage(int side)
        {
            if (_painted && _paintedField != null)
            {
                return _paintedField.GetGateStage(side);
            }
            if (_fortVisual != null && _fortVisual.UsesIms3d)
            {
                return Mathf.Min(2, _fortVisual.Ims3dBreakStage);
            }
            return _broken[side].activeSelf ? 2 : _cracks[side].activeSelf ? 1 : 0;
        }

        private void BuildDamage(int side)
        {
            float sign = side == 0 ? -1f : 1f;
            var cracked = _cracks[side] = new GameObject("Cracked");
            var broken = _broken[side] = new GameObject("Broken");
            cracked.transform.SetParent(_fortVisual.Root.transform, false);
            broken.transform.SetParent(_fortVisual.Root.transform, false);
            var block = new MaterialPropertyBlock();
            void Piece(GameObject group, float x, float y, float width, float height, float tilt, Color color, float depth = 0f)
            {
                var piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
                UnityEngine.Object.Destroy(piece.GetComponent<Collider>());
                piece.transform.SetParent(group.transform, false);
                piece.transform.localPosition = new Vector3(sign * x, y, depth != 0f ? depth : group == cracked ? -0.34f : -0.21f);
                piece.transform.localRotation = Quaternion.Euler(0f, 0f, sign * tilt);
                piece.transform.localScale = new Vector3(width, height, 0.08f);
                var renderer = piece.GetComponent<Renderer>();
                renderer.sharedMaterial = GreyMaterialFactory.GetUnlit(0.12f);
                block.SetColor("_BaseColor", color);
                block.SetColor("_Color", color);
                renderer.SetPropertyBlock(block);
            }
            if (_fortVisual.Rule == FortRule.TWIN)
            {
                foreach (var group in new[] { cracked, broken })
                {
                    float width = group == cracked ? 0.07f : 0.14f;
                    Piece(group, 1.73f, 1.56f, width, 0.48f, -32f, Color.black, -0.61f);
                    Piece(group, 1.76f, 1.17f, width, 0.48f, 26f, Color.black, -0.61f);
                }
            }
            Color wood = new Color(0.57f, 0.31f, 0.15f);
            Piece(cracked, 0.54f, 0.71f, 0.17f, 1.28f, -12f, wood);
            Piece(cracked, 0.25f, 1.32f, 0.075f, 0.57f, -32f, Color.black);
            Piece(cracked, 0.29f, 0.94f, 0.075f, 0.38f, 35f, Color.black);
            Piece(cracked, 0.27f, 0.60f, 0.075f, 0.52f, -21f, Color.black);
            Piece(broken, 0.63f, 0.67f, 0.21f, 1.31f, 6f, wood);
            Piece(broken, 0.37f, 0.33f, 0.22f, 0.65f, -14f, wood * 0.8f);
            Piece(broken, 0.15f, 0.47f, 0.18f, 0.91f, 10f, wood);
            Piece(broken, 0.22f, 1.51f, 0.34f, 0.42f, -19f, wood * 0.8f);
        }

        public void SetGateProgress(int progress, int goal, int right = 0, int rightGoal = 0)
        {
            if (_painted && _paintedField != null)
            {
                for (int side = 0; side < 2; side++)
                {
                    bool split = side == 1 && rightGoal > 0;
                    int stage = Mathf.Min(2, 3 * (split ? right : progress) / Mathf.Max(1, split ? rightGoal : goal));
                    _paintedField.SetGateDamage(side, stage);
                }
                return;
            }
            if (_fortVisual == null || !_fortVisual.UsesModel) return;
            if (_fortVisual.UsesIms3d)
            {
                int stage = Mathf.Min(2, 3 * progress / Mathf.Max(1, goal));
                if (stage == 0)
                {
                    if (_fortVisual.Ims3dBreakStage != 0)
                    {
                        _fortVisual.ResetSiegeState();
                    }
                    return;
                }
                if (stage >= 1 && _fortVisual.Ims3dBreakStage < 1)
                {
                    PlayIms3dFortBreak(1, _lastReducedMotion);
                }
                if (stage >= 2 && _fortVisual.Ims3dBreakStage < 2)
                {
                    PlayIms3dFortBreak(2, _lastReducedMotion);
                }
                return;
            }
            for (int side = 0; side < 2; side++)
            {
                if (_cracks[side] == null) BuildDamage(side);
                bool split = side == 1 && rightGoal > 0;
                int stage = Mathf.Min(2, 3 * (split ? right : progress) / Mathf.Max(1, split ? rightGoal : goal));
                _cracks[side].SetActive(stage == 1);
                _broken[side].SetActive(stage == 2);
                var door = side == 0 ? _fortVisual.DoorLeft : _fortVisual.DoorRight;
                if (door != null) door.gameObject.SetActive(stage < 2);
            }
        }

        private void PlayIms3dFortBreak(int breakNumber, bool reducedMotion)
        {
            if (_fortVisual == null || !_fortVisual.UsesIms3d || _fortVisual.Ims3dPlayer == null)
            {
                return;
            }
            string clipName = breakNumber == 1 ? "Break1" : breakNumber == 2 ? "Break2" : "Break3";
            if (breakNumber > _fortVisual.Ims3dBreakStage)
            {
                _fortVisual.Ims3dBreakStage = breakNumber;
            }
            if (reducedMotion)
            {
                _fortVisual.Ims3dPlayer.SnapAllLayersToEnd();
                _fortVisual.Ims3dPlayer.SnapToClipEnd(clipName);
                return;
            }
            _fortVisual.Ims3dPlayer.PlayLayeredHold(clipName);
            Vector3 offset = (_fortVisual.BreakDustOffsets != null && breakNumber - 1 < _fortVisual.BreakDustOffsets.Length)
                ? _fortVisual.BreakDustOffsets[breakNumber - 1]
                : new Vector3(0f, 1.4f, -0.5f);
            Vector3 origin = _fortVisual.Root.transform.position + offset;
            int puffCount = breakNumber == 3 ? 12 : 8;
            for (int i = 0; i < puffCount; i++)
            {
                float a = (i / (float)puffCount) * Mathf.PI * 2f + UnityEngine.Random.Range(-0.25f, 0.25f);
                float spd = UnityEngine.Random.Range(1.2f, breakNumber == 3 ? 3.2f : 2.2f);
                _fx.Emit(new FxParticle
                {
                    Position = origin + new Vector3(Mathf.Cos(a) * 0.45f, UnityEngine.Random.Range(-0.3f, 0.4f), Mathf.Sin(a) * 0.25f),
                    Velocity = new Vector3(Mathf.Cos(a) * spd, UnityEngine.Random.Range(0.6f, 1.8f), -UnityEngine.Random.Range(0.3f, 1.2f)),
                    Gravity = 0.4f,
                    Drag = 2.0f,
                    Angle = UnityEngine.Random.Range(0f, 360f),
                    Spin = UnityEngine.Random.Range(-55f, 55f),
                    StartSize = UnityEngine.Random.Range(0.48f, 0.72f),
                    EndSize = UnityEngine.Random.Range(1.15f, 1.65f),
                    StartColor = new Color(DustColor.r, DustColor.g, DustColor.b, 0.62f),
                    EndColor = new Color(DustColor.r, DustColor.g, DustColor.b, 0f),
                    Cell = FxLayer.CellPuff,
                    Additive = 0f,
                    Curve = FxCurve.EaseOut,
                    Life = UnityEngine.Random.Range(0.45f, 0.75f)
                });
            }
            float shakeAmp = breakNumber == 1 ? 0.08f : breakNumber == 2 ? 0.11f : 0.16f;
            float shakeDur = breakNumber == 1 ? 0.22f : breakNumber == 2 ? 0.26f : 0.34f;
            TriggerCameraShake(shakeAmp, shakeDur);
        }

        private void TickGateDamage(float dt, bool reducedMotion)
        {
            if (_gateShake > 0f)
            {
                _gateShake = reducedMotion ? 0f : Mathf.Max(0f, _gateShake - dt);
                float sx = 0.56f * _gateShake * Mathf.Sin(85f * _gateShake);
                if (_painted && _paintedField != null)
                {
                    _paintedField.SetFortShakeOffset(sx * 0.45f);
                }
                else
                {
                    _fortVisual.Root.transform.position = GetFortPosition() + new Vector3(sx, 0f, _fortVisual.UsesIms3d ? _fortVisual.Ims3dFrontOffsetZ : 0f);
                }
            }
            else if (_painted && _paintedField != null)
            {
                _paintedField.SetFortShakeOffset(0f);
            }
            if (reducedMotion || _fortVisual.DoorsOpening || !_fortVisual.Root.activeSelf) return;
            _smokeDelay -= dt;
            if (_smokeDelay > 0f) return;
            _smokeDelay = 0.48f;
            for (int i = 0; i < 2; i++)
            {
                if (GateStage(i) != 2) continue;
                Vector3 smokePos;
                if (_painted)
                {
                    smokePos = _fortVisual.Rule == FortRule.TWIN
                        ? GetFortSpirePosition(i)
                        : GetFortGateCenterPosition() + Vector3.right * (i == 0 ? -0.26f : 0.26f);
                }
                else
                {
                    smokePos = _fortVisual.Rule == FortRule.TWIN
                        ? GetFortSpirePosition(i) + Vector3.down * 0.95f
                        : GetFortPosition() + new Vector3(i == 0 ? -0.36f : 0.36f, 1f, -0.46f);
                }
                _fx.Emit(new FxParticle {
                    Position = smokePos,
                    Velocity = new Vector3(0.18f, 1.2f, 0f), Cell = FxLayer.CellPuff,
                    StartSize = 0.38f, EndSize = 0.84f, Life = 0.82f,
                    StartColor = new Color(0.24f, 0.22f, 0.26f, 0.6f), EndColor = Color.clear
                });
            }
        }

        public void TriggerSiegeContribution(int sealIndex, bool reducedMotion)
        {
            if (_fortVisual == null || !_fortVisual.UsesModel)
            {
                return;
            }
            Vector3 hitPos;
            if (_fortVisual.Rule == FortRule.TWIN)
            {
                if (sealIndex == 0) _fortVisual.LeftSealPulseTimer = 0.26f;
                else _fortVisual.RightSealPulseTimer = 0.26f;
                hitPos = GetFortSpirePosition(sealIndex);
            }
            else
            {
                _fortVisual.SealPulseTimer = 0.26f;
                hitPos = GetFortGateCenterPosition();
            }

            if (reducedMotion)
            {
                EmitGlow(hitPos, 1.35f, 1.35f, 0.18f, GoldColor, 0f, 0.7f);
                return;
            }

            _gateShake = 0.14f;
            Vector3 plankOrigin = _painted
                ? hitPos
                : GetFortPosition() + new Vector3(_fortVisual.Rule == FortRule.TWIN ? (sealIndex == 0 ? -0.4f : 0.4f) : 0f, 1.1f, -0.5f);
            for (int i = -1; i <= 1; i++)
                _fx.Emit(new FxParticle {
                    Position = plankOrigin,
                    Velocity = new Vector3(i * 1.8f, 1.6f, -1.3f), Gravity = 11f, Spin = 380f,
                    Cell = FxLayer.CellPlank, Aspect = 0.38f, StartSize = 0.42f, EndSize = 0.18f,
                    StartColor = new Color(0.85f, 0.52f, 0.28f), EndColor = Color.clear, Life = 0.56f
                });

            EmitGlow(hitPos, 1.5f, 0.4f, 0.16f, EmberHot, 0f, 0.9f);
            for (int i = 0; i < 5; i++)
            {
                float angle = (i / 5f) * Mathf.PI * 2f + UnityEngine.Random.Range(-0.35f, 0.35f);
                float spd = UnityEngine.Random.Range(1.2f, 2.4f);
                _fx.Emit(new FxParticle
                {
                    Position = hitPos + new Vector3(Mathf.Cos(angle) * 0.18f, Mathf.Sin(angle) * 0.18f, -0.10f),
                    Velocity = new Vector3(Mathf.Cos(angle) * spd, UnityEngine.Random.Range(1.2f, 2.8f), -UnityEngine.Random.Range(0.4f, 1.2f)),
                    Gravity = 8.5f,
                    Drag = 0.4f,
                    Angle = UnityEngine.Random.Range(0f, 360f),
                    Spin = UnityEngine.Random.Range(-420f, 420f),
                    StartSize = UnityEngine.Random.Range(0.24f, 0.34f),
                    EndSize = 0.16f,
                    Aspect = 0.85f,
                    StartColor = WaxRedColor,
                    EndColor = new Color(WaxRedColor.r, WaxRedColor.g, WaxRedColor.b, 0f),
                    Cell = FxLayer.CellShard,
                    Additive = 0f,
                    GroundBounce = true,
                    Curve = FxCurve.HoldFade,
                    Life = UnityEngine.Random.Range(0.45f, 0.65f)
                });
            }
            TriggerCameraShake(0.03f, 0.14f);
        }

        public void TriggerSiegeRegrowth()
        {
            if (_fortVisual == null || !_fortVisual.UsesModel)
            {
                return;
            }
            _fortVisual.RegrowthTimer = 0.35f;
            SpawnRisingLeaves(GetFortGateCenterPosition(), 5, _lastReducedMotion);
        }

        public void TriggerSiegeVictory(bool reducedMotion)
        {
            if (_fortVisual == null || !_fortVisual.UsesModel)
            {
                return;
            }
            ReleaseVictoryFx();
            if (_fortVisual.UsesIms3d)
            {
                _fortVisual.DoorsOpening = false;
                _fortVisual.FlagCaptured = true;
                if (reducedMotion)
                {
                    _fortVisual.DoorOpenAmount = 1f;
                    if (_fortVisual.Ims3dPlayer != null)
                    {
                        _fortVisual.Ims3dPlayer.SnapAllLayersToEnd();
                    }
                    if (_fortVisual.Ims3dBreakStage < 2)
                    {
                        PlayIms3dFortBreak(2, true);
                    }
                    PlayIms3dFortBreak(3, true);
                    SetCapturedFlagVisible(_fortVisual, true);
                    return;
                }
                _freezeTimer = 0.08f;
                _shakeTimer = 0f;
                _victoryActive = true;
                _victoryClock = 0f;
                _victoryFlagFlipped = false;
                SetCapturedFlagVisible(_fortVisual, false);
                PlayIms3dFortBreak(3, false);
                // Queue two staggered victory hops for every surviving player troop.
                _pendingHops.Clear();
                int hopOrder = 0;
                for (int i = 0; i < _activeUnits.Count; i++)
                {
                    UnitVisual v = _activeUnits[i];
                    if (v.Side == TeamSide.Player && v.Root.activeSelf && !v.Dying)
                    {
                        float startDelay = 0.20f + hopOrder * 0.09f;
                        _pendingHops.Add(new PendingHop { UnitId = v.VisualId, Delay = startDelay });
                        _pendingHops.Add(new PendingHop { UnitId = v.VisualId, Delay = startDelay + 0.30f });
                        hopOrder++;
                    }
                }
                return;
            }
            _fortVisual.DoorsOpening = reducedMotion;
            _fortVisual.FlagCaptured = true;
            _emblem = _fortVisual.Seal;
            if (_emblem != null)
            {
                _emblemStart = _emblem.position;
                _emblemRotation = _emblem.rotation;
            }
            if (reducedMotion)
            {
                _fortVisual.DoorOpenAmount = 1f;
                ApplyFortDoors(_fortVisual, 1f);
                BreakDoors(true);
                DropEmblem(1f);
                SetCapturedFlagVisible(_fortVisual, true);
                if (_fortVisual.FlagRenderers != null)
                {
                    ToyMaterialLibrary.ApplyBlockToMany(_fortVisual.FlagRenderers, CapturedFlagTint, 0.12f, 0f);
                }
                return;
            }

            // Brief hit-stop freeze on board animations (never Time.timeScale), then doors slam open.
            _freezeTimer = 0.08f;
            _shakeTimer = 0f;
            _victoryActive = true;
            _victoryClock = 0f;
            _victoryFlagFlipped = false;
            SetCapturedFlagVisible(_fortVisual, false);
        }

        private void DropEmblem(float time)
        {
            if (_emblem == null) return;
            float drop = Mathf.Clamp01(time / 0.34f);
            float bounce = Mathf.Clamp01((time - 0.34f) / 0.23f);
            Vector3 pos = Vector3.Lerp(_emblemStart, GetFortPosition() + new Vector3(0f, 0.12f, -1.45f), drop * drop);
            // Clear the four-wide front rank before descending to head height.
            pos.x = Mathf.Lerp(_emblemStart.x, 2.85f, Mathf.SmoothStep(0f, 1f, drop * 3f));
            pos.y += 1.12f * bounce * (1f - bounce);
            _emblem.position = pos;
            _emblem.rotation = Quaternion.AngleAxis(90f * Mathf.Clamp01(time / 0.57f), Vector3.right) * _emblemRotation;
        }

        private void BreakDoors(bool reducedMotion)
        {
            Color warm = new Color(1f, 0.46f, 0.16f, 0.45f);
            Vector3 glowPos = _painted ? GetFortGateCenterPosition() : (GetFortPosition() + new Vector3(0f, 0.06f, -0.26f));
            _victoryGlowIndex = _fx.Emit(new FxParticle
            {
                Position = glowPos,
                Flat = !_painted, StartSize = 0.85f, Aspect = 1.7f, StartColor = warm,
                Cell = FxLayer.CellGlow, Additive = 0.7f, Sticky = true
            });
            if (reducedMotion) return;
            Vector3 archPos = _painted ? GetFortGateCenterPosition() : (GetFortPosition() + new Vector3(0f, 0.94f, -0.60f));

            // 10 wooden planks bursting out and bouncing.
            for (int i = 0; i < 10; i++)
            {
                float spreadX = UnityEngine.Random.Range(-4.2f, 4.2f);
                float outZ = -UnityEngine.Random.Range(1.8f, 4.6f);
                float upY = UnityEngine.Random.Range(2.4f, 5.2f);
                _fx.Emit(new FxParticle
                {
                    Position = archPos + new Vector3(i % 2 == 0 ? -0.64f : 0.64f, UnityEngine.Random.Range(-0.4f, 0.8f), -0.15f),
                    Velocity = new Vector3(spreadX, upY, outZ),
                    Gravity = 21f,
                    Drag = 0.35f,
                    Angle = UnityEngine.Random.Range(0f, 360f),
                    Spin = UnityEngine.Random.Range(-480f, 480f),
                    StartSize = UnityEngine.Random.Range(0.5f, 0.8f),
                    EndSize = 0.5f,
                    Aspect = 1f,
                    StartColor = WoodColor,
                    EndColor = new Color(WoodColor.r, WoodColor.g, WoodColor.b, 0f),
                    Cell = FxLayer.CellPlank,
                    Additive = 0f,
                    GroundBounce = true,
                    Curve = FxCurve.HoldFade,
                    Life = UnityEngine.Random.Range(0.95f, 1.30f)
                });
            }

            // 8 stone shards bursting out and bouncing.
            for (int i = 0; i < 8; i++)
            {
                float spreadX = UnityEngine.Random.Range(-3.8f, 3.8f);
                float outZ = -UnityEngine.Random.Range(1.4f, 4.2f);
                float upY = UnityEngine.Random.Range(2.8f, 5.6f);
                _fx.Emit(new FxParticle
                {
                    Position = archPos + new Vector3(UnityEngine.Random.Range(-1.1f, 1.1f), UnityEngine.Random.Range(-0.3f, 0.9f), -0.10f),
                    Velocity = new Vector3(spreadX, upY, outZ),
                    Gravity = 21f,
                    Drag = 0.3f,
                    Angle = UnityEngine.Random.Range(0f, 360f),
                    Spin = UnityEngine.Random.Range(-520f, 520f),
                    StartSize = UnityEngine.Random.Range(0.32f, 0.52f),
                    EndSize = 0.22f,
                    Aspect = 0.85f,
                    StartColor = StoneColor,
                    EndColor = new Color(StoneColor.r, StoneColor.g, StoneColor.b, 0f),
                    Cell = FxLayer.CellShard,
                    Additive = 0f,
                    GroundBounce = true,
                    Curve = FxCurve.HoldFade,
                    Life = UnityEngine.Random.Range(0.85f, 1.20f)
                });
            }

            for (int i = 0; i < 8; i++)
            {
                float side = (i / 7f) * 2f - 1f;
                float vx = side * UnityEngine.Random.Range(3.2f, 5.6f) + UnityEngine.Random.Range(-0.6f, 0.6f);
                float vz = -UnityEngine.Random.Range(0.8f, 2.2f);
                _fx.Emit(new FxParticle
                {
                    Position = archPos + new Vector3(side * 0.36f, -0.75f + UnityEngine.Random.Range(0f, 0.5f), -0.2f),
                    Velocity = new Vector3(vx * 0.6f, UnityEngine.Random.Range(0.35f, 1.15f), vz),
                    Gravity = 0.2f,
                    Drag = 2.2f,
                    Angle = UnityEngine.Random.Range(0f, 360f),
                    Spin = UnityEngine.Random.Range(-45f, 45f),
                    StartSize = UnityEngine.Random.Range(0.51f, 0.72f),
                    EndSize = UnityEngine.Random.Range(1.17f, 1.47f),
                    StartColor = new Color(DustColor.r, DustColor.g, DustColor.b, 0.43f),
                    EndColor = new Color(DustColor.r, DustColor.g, DustColor.b, 0f),
                    Cell = FxLayer.CellPuff,
                    Additive = 0f,
                    Curve = FxCurve.EaseOut,
                    Life = UnityEngine.Random.Range(0.30f, 0.40f)
                });
            }

            // Queue two staggered victory hops for every surviving player troop.
            _pendingHops.Clear();
            int order = 0;
            for (int i = 0; i < _activeUnits.Count; i++)
            {
                UnitVisual v = _activeUnits[i];
                if (v.Side == TeamSide.Player && v.Root.activeSelf && !v.Dying)
                {
                    float startDelay = 0.20f + order * 0.09f;
                    _pendingHops.Add(new PendingHop { UnitId = v.VisualId, Delay = startDelay });
                    _pendingHops.Add(new PendingHop { UnitId = v.VisualId, Delay = startDelay + 0.30f });
                    order++;
                }
            }
        }

        public void TriggerLossDrift(bool reducedMotion)
        {
            Vector3 gatePos = GetFortPosition() + new Vector3(0f, 0.35f, -0.95f);
            if (reducedMotion)
            {
                _fx.Emit(new FxParticle
                {
                    Position = gatePos,
                    StartSize = 2.4f,
                    EndSize = 2.4f,
                    StartColor = new Color(DustColor.r, DustColor.g, DustColor.b, 0.45f),
                    EndColor = new Color(DustColor.r, DustColor.g, DustColor.b, 0f),
                    Cell = FxLayer.CellPuff,
                    Additive = 0f,
                    Life = 0.6f
                });
                return;
            }
            _fx.Emit(new FxParticle
            {
                Position = gatePos + new Vector3(-1.1f, 0f, 0f),
                Velocity = new Vector3(2.2f, 0.12f, -0.25f),
                Drag = 0.8f,
                StartSize = 1.6f,
                EndSize = 3.0f,
                Aspect = 1.6f,
                StartColor = new Color(DustColor.r, DustColor.g, DustColor.b, 0.55f),
                EndColor = new Color(DustColor.r, DustColor.g, DustColor.b, 0f),
                Cell = FxLayer.CellPuff,
                Additive = 0f,
                Curve = FxCurve.FadeInOut,
                Life = 0.85f
            });
        }

        public void SetFortClosedForLoss()
        {
            ReleaseVictoryFx();
            if (_fortVisual == null || !_fortVisual.UsesModel)
            {
                return;
            }
            _fortVisual.DoorsOpening = false;
            _fortVisual.DoorOpenAmount = 0f;
            _fortVisual.FlagCaptured = false;
            ApplyFortDoors(_fortVisual, 0f);
            SetCapturedFlagVisible(_fortVisual, false);
            if (_fortVisual.FlagRenderers != null)
            {
                ToyMaterialLibrary.ApplyBlockToMany(_fortVisual.FlagRenderers, Color.white, 0f, 0f);
            }
        }

        private void EnsureCapturedFlags(FortVisual fv)
        {
            if (_painted)
            {
                return;
            }
            Transform left = fv != null && fv.UsesModel ? fv.Flag : null;
            Transform right = fv != null && fv.UsesModel ? fv.FlagR : null;
            Mesh mesh = ToyMaterialLibrary.GetPlayerBannerMesh(fv != null && fv.Rule == FortRule.GATE);
            _capturedFlagL = PlaceCapturedFlag(_capturedFlagL, "PlayerCapturedFlag_L", left, mesh, ref _capturedFlagLRestRot);
            _capturedFlagR = PlaceCapturedFlag(_capturedFlagR, "PlayerCapturedFlag_R", right, mesh, ref _capturedFlagRRestRot);
        }

        /// <summary>The two banners are made once and moved from fort to fort.</summary>
        private GameObject PlaceCapturedFlag(GameObject go, string name, Transform source, Mesh mesh, ref Quaternion restRot)
        {
            if (source == null || source.parent == null)
            {
                if (go != null)
                {
                    go.transform.SetParent(_root.transform, false);
                    go.SetActive(false);
                }
                return go;
            }
            if (go == null)
            {
                go = new GameObject(name);
                go.AddComponent<MeshFilter>();
                MeshRenderer mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = ToyMaterialLibrary.SharedMaterial;
                mr.shadowCastingMode = ShadowCastingMode.On;
                mr.receiveShadows = true;
                mr.lightProbeUsage = LightProbeUsage.Off;
                mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
            }
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.transform.SetParent(source.parent, false);
            go.transform.localPosition = source.localPosition;
            go.transform.localRotation = source.localRotation;
            go.transform.localScale = source.localScale;
            go.SetActive(false);
            restRot = source.localRotation;
            return go;
        }

        private void SetCapturedFlagVisible(FortVisual fv, bool visible)
        {
            _capturedFlagActive = visible;
            if (_painted && _paintedField != null)
            {
                _paintedField.SetCapturedFlagsVisible(visible);
                return;
            }
            bool showCaptured = visible && (_capturedFlagL != null || _capturedFlagR != null);
            if (fv != null && fv.FlagRenderers != null)
            {
                for (int i = 0; i < fv.FlagRenderers.Length; i++)
                {
                    if (fv.FlagRenderers[i] != null)
                    {
                        fv.FlagRenderers[i].enabled = !showCaptured;
                    }
                }
            }
            if (_capturedFlagL != null) _capturedFlagL.SetActive(showCaptured && fv != null && fv.Flag != null);
            if (_capturedFlagR != null) _capturedFlagR.SetActive(showCaptured && fv != null && fv.FlagR != null);
        }

        private readonly HashSet<int> _previousSquads = new HashSet<int>();
        private readonly Dictionary<int, float> _drops = new Dictionary<int, float>(10);

        public void ClearUnits()
        {
            // Draft refresh rebuilds the entire board even for a single purchase.
            _previousSquads.Clear();
            if (_battleViewTarget == 0f)
                foreach (var unit in _activeUnits)
                    _previousSquads.Add(unit.VisualId);
            _drops.Clear();
            for (int i = 0; i < _activeUnits.Count; i++)
            {
                _fx.ClearIce(_activeUnits[i].Root.transform);
                ReturnUnitToPool(_activeUnits[i]);
            }
            _activeUnits.Clear();
            _unitsById.Clear();
            _unitTargetPos.Clear();
            _unitShakeTimer.Clear();
            _unitDead.Clear();
            _unitPopDelay.Clear();
            _pendingHops.Clear();
        }

        public UnitVisual ShowUnit(int id, UnitDef unit, int tier, TeamSide side, Vector3 worldPos, bool dead = false)
        {
            string desiredKey = unit != null ? unit.Id : "__grey__";
            UnitVisual v;
            if (_unitsById.TryGetValue(id, out v))
            {
                if (!string.Equals(v.ModelKey, desiredKey, StringComparison.Ordinal) && v.UsesModel)
                {
                    // Swap pooled model if unit ID changed under same squad ID.
                    _activeUnits.Remove(v);
                    ReturnUnitToPool(v);
                    v = RentUnit(desiredKey, unit, tier, side);
                    _activeUnits.Add(v);
                    _unitsById[id] = v;
                }
                else
                {
                    _unitFactory.Configure(v, unit, tier, side);
                }
            }
            else
            {
                v = RentUnit(desiredKey, unit, tier, side);
                _activeUnits.Add(v);
                _unitsById[id] = v;
            }

            RefreshLook(v);
            v.VisualId = id;
            v.Root.SetActive(!dead);
            v.Root.transform.position = worldPos;
            if (v.UsesPainted)
            {
                if (_paintedField != null && _paintedUnitFactory != null)
                {
                    float avgW = _paintedField.GetAverageTileWorldWidth();
                    v.PaintedBaseTileWidth = avgW;
                    float scale = _paintedUnitFactory.ComputeScaleForTier(v.Tier, avgW);
                    v.BaseScale = scale;
                    v.LabelAnchorOffset = _camera.transform.up * (0.98f * scale);
                    if (v.BasePart != null)
                    {
                        v.BasePart.localRotation = _camera.transform.rotation;
                        v.BasePart.localScale = Vector3.one * scale;
                    }
                    if (v.ModelRoot != null)
                    {
                        v.ModelRoot.localRotation = _camera.transform.rotation;
                        v.ModelRoot.localScale = Vector3.one * scale;
                    }
                }
                UpdatePaintedSortingOrder(v, worldPos.z);
            }
            else if (v.UsesModel && v.ModelRoot != null)
            {
                if (v.UsesIms3d)
                {
                    v.ModelRoot.localRotation = v.YawPivot != null ? Quaternion.identity : Quaternion.Euler(0f, v.CurrentYaw, 0f);
                }
                else
                {
                    v.ModelRoot.localRotation = Quaternion.Euler(0f, GetUnitBaseYaw(side), 0f);
                }
            }
            FitPaintedLegacyFallback(v);
            if (v.TeamRingRenderer != null)
            {
                v.TeamRingRenderer.enabled = !dead && !v.UsesPainted;
            }
            _unitTargetPos[id] = worldPos;
            _unitDead[id] = dead;
            if (side == TeamSide.Player && !dead && !_lastReducedMotion && _battleViewTarget == 0f &&
                _previousSquads.Count > 0 && !_previousSquads.Contains(id) && v.ModelRoot != null)
            {
                _drops[id] = 0.18f;
                v.ModelRoot.localPosition = Vector3.up * 0.92f;
            }
            return v;
        }

        public bool TryGetUnitVisual(int id, out UnitVisual visual)
        {
            return _unitsById.TryGetValue(id, out visual);
        }

        public void SetUnitTargetPosition(int id, Vector3 worldPos, bool instant)
        {
            _unitTargetPos[id] = worldPos;
            UnitVisual v;
            if (instant && _unitsById.TryGetValue(id, out v))
            {
                v.Root.transform.position = worldPos;
            }
        }

        internal void SetChilled(int id, bool chilled)
        {
            if (!_unitsById.TryGetValue(id, out UnitVisual v)) return;
            if (v.UsesPainted)
            {
                v.PaintedChilled = chilled;
                RefreshLook(v);
            }
            Transform feet = v.Root.transform;
            _fx.ClearIce(feet);
            if (!chilled) return;
            Color pale = new Color(0.62f, 0.9f, 1f);
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f;
                _fx.Emit(new FxParticle
                {
                    IceAnchor = feet, ManualFollow = true,
                    Position = new Vector3(Mathf.Cos(a) * 0.57f, 0.13f, Mathf.Sin(a) * 0.57f),
                    Cell = FxLayer.CellIce, StartColor = pale, StartSize = 0.29f, Angle = i * 45f
                });
            }
        }

        public void SetUnitAlive(int id, bool alive)
        {
            SetUnitAlive(id, alive, _lastReducedMotion);
        }

        public void SetUnitAlive(int id, bool alive, bool reducedMotion)
        {
            _unitDead[id] = !alive;
            UnitVisual v;
            if (_unitsById.TryGetValue(id, out v))
            {
                if (alive)
                {
                    v.Dying = false;
                    v.DeathTimer = 0f;
                    v.GreyAmount = 0f;
                    if (v.UsesIms3d && v.Ims3dPlayer != null)
                    {
                        v.Ims3dPlayer.ResetToRest();
                        v.Ims3dPlayer.Play(Ims3dPlayer.ClipStance, 0f);
                    }
                    if (v.TeamRingRenderer != null)
                    {
                        v.TeamRingRenderer.enabled = !v.UsesPainted;
                    }
                    if (v.RankPlate != null)
                    {
                        v.RankPlate.SetActive(true);
                    }
                    v.Root.SetActive(true);
                }
                else if (v.UsesModel && v.Root.activeSelf && !v.Dying)
                {
                    v.Dying = true;
                    v.DeathTimer = DeathSeconds;
                    if (v.RankPlate != null)
                    {
                        v.RankPlate.SetActive(false);
                    }
                    if (v.UsesIms3d && v.Ims3dPlayer != null)
                    {
                        if (reducedMotion)
                        {
                            v.Ims3dPlayer.SnapToClipEnd(Ims3dPlayer.ClipFall);
                        }
                        else
                        {
                            v.Ims3dPlayer.PlayOneShot(Ims3dPlayer.ClipFall, true, Ims3dPlayer.DefaultCrossfadeSeconds);
                        }
                    }
                    if (v.TeamRingRenderer != null)
                    {
                        v.TeamRingRenderer.enabled = false;
                    }
                    Vector3 pos = v.Root.transform.position;
                    Color ringCol = v.Side == TeamSide.Player ? ToyMaterialLibrary.PlayerRingColor : ToyMaterialLibrary.EnemyRingColor;
                    _fx.Emit(new FxParticle
                    {
                        Position = pos + Vector3.up * 0.05f,
                        Flat = true,
                        StartSize = 1.25f,
                        EndSize = reducedMotion ? 1.25f : 1.45f,
                        StartColor = ringCol,
                        EndColor = new Color(ringCol.r, ringCol.g, ringCol.b, 0f),
                        Cell = FxLayer.CellRing,
                        Additive = 0f,
                        Life = 0.36f
                    });
                    if (!reducedMotion)
                    {
                        Faction faction = v.UnitDef.Faction;
                        GetFactionFx(faction, out Color main, out Color hot, out int cell);
                        bool ice = faction == Faction.Frost;
                        bool leaves = faction == Faction.Grove;
                        if (faction == Faction.Ember)
                            EmitGlow(pos + Vector3.up * 0.55f, 1.6f, 0.4f, 0.42f, hot, 0f, 0.8f);
                        for (int i = 0; i < 9; i++)
                        {
                            float a = i * 2.4f;
                            Color color = i % 2 == 0 ? main : hot;
                            float rise = leaves ? -0.6f : ice ? 1.1f : 2f + Mathf.Sin(a);
                            _fx.Emit(new FxParticle
                            {
                                Position = pos + Vector3.up * (leaves ? 1.1f : 0.38f),
                                Velocity = new Vector3(Mathf.Cos(a) * 1.7f, rise, Mathf.Sin(a) * 1.7f),
                                Gravity = ice ? 22f : leaves ? 8f : -2f,
                                GroundBounce = ice, Spin = Mathf.Cos(a) * 350f,
                                StartSize = 0.34f, EndSize = 0.14f,
                                StartColor = color, EndColor = new Color(color.r, color.g, color.b, 0f),
                                Cell = cell, Curve = FxCurve.HoldFade, Life = 0.44f
                            });
                        }
                    }
                }
                else if (!v.UsesModel)
                {
                    v.Root.SetActive(false);
                }
            }
        }

        public void TriggerUnitShake(int id, bool reducedMotion)
        {
            UnitVisual v;
            if (_unitsById.TryGetValue(id, out v))
            {
                v.FlashTimer = 0.08f;
                if (!reducedMotion)
                {
                    v.SquashTimer = Mathf.Max(v.SquashTimer, 0.10f);
                }
            }
            if (reducedMotion)
            {
                return;
            }
            _unitShakeTimer[id] = 0.14f;
        }

        public void TriggerUnitHit(int targetId, Vector3 fromPos, bool reducedMotion)
        {
            TriggerUnitHit(targetId, fromPos, reducedMotion, null);
        }

        public void TriggerUnitHit(int targetId, Vector3 fromPos, bool reducedMotion, Faction? attackerFaction, int damage = 0)
        {
            UnitVisual v;
            if (!_unitsById.TryGetValue(targetId, out v))
            {
                return;
            }
            v.FlashTimer = 0.08f;

            Faction faction = attackerFaction.HasValue
                ? attackerFaction.Value
                : (v.UnitDef != null ? v.UnitDef.Faction : Faction.Ember);
            Color elemMain;
            Color elemHot;
            int elemCell;
            GetFactionFx(faction, out elemMain, out elemHot, out elemCell);

            Vector3 hitPos = v.Root.transform.position + Vector3.up * 0.68f;
            // Additive glow card creates the bright hit flash without whitening the unit mesh.
            float force = damage >= 8 ? 1.3f : 1f;
            if (!reducedMotion && damage >= 8) TriggerCameraShake(0.03f);
            EmitGlow(hitPos, 1.5f * force, reducedMotion ? 1.5f * force : 0.50f, 0.14f, elemHot, 0f, 1f);

            if (!reducedMotion)
            {
                if (v.UsesIms3d && v.Ims3dPlayer != null && !v.Dying)
                {
                    v.Ims3dPlayer.PlayOneShot(Ims3dPlayer.ClipHit, false, Ims3dPlayer.DefaultCrossfadeSeconds);
                }
                v.SquashTimer = Mathf.Max(v.SquashTimer, 0.11f);
                Vector3 dir = v.Root.transform.position - fromPos;
                dir.y = 0f;
                if (dir.sqrMagnitude < 0.001f) dir = Vector3.forward;
                v.KnockbackDir = dir.normalized;
                v.KnockbackTimer = 0.16f;

                _fx.Emit(new FxParticle
                {
                    Position = hitPos,
                    Angle = UnityEngine.Random.Range(0f, 360f),
                    Spin = 180f,
                    StartSize = 1.5f * force,
                    EndSize = 1.6f * force,
                    StartColor = elemMain,
                    EndColor = new Color(elemMain.r, elemMain.g, elemMain.b, 0f),
                    Cell = faction == Faction.Frost ? FxLayer.CellRing : FxLayer.CellBurstStar,
                    Additive = 0.18f,
                    Life = 0.12f
                });

                // 6 element shapes flying out with gravity.
                for (int i = 0; i < 6; i++)
                {
                    float a = (i / 6f) * Mathf.PI * 2f + UnityEngine.Random.Range(-0.35f, 0.35f);
                    float spd = UnityEngine.Random.Range(1.6f, 2.4f) * force;
                    Color c = (i % 2 == 0) ? elemMain : elemHot;
                    _fx.Emit(new FxParticle
                    {
                        Position = hitPos,
                        Velocity = new Vector3(Mathf.Cos(a) * spd, UnityEngine.Random.Range(1.8f, 3.3f), Mathf.Sin(a) * spd),
                        Gravity = 7.2f,
                        Drag = 1.2f,
                        Angle = UnityEngine.Random.Range(0f, 360f),
                        Spin = UnityEngine.Random.Range(-280f, 280f),
                        StartSize = UnityEngine.Random.Range(0.30f, 0.42f) * force,
                        EndSize = 0.10f,
                        StartColor = c,
                        EndColor = new Color(c.r, c.g, c.b, 0f),
                        Cell = i % 2 == 0 || faction == Faction.Frost ? elemCell :
                            faction == Faction.Grove ? FxLayer.CellPlank : FxLayer.CellFourStar,
                        Aspect = faction == Faction.Grove && i % 2 != 0 ? 0.3f : 1f,
                        Additive = 0.65f,
                        Life = UnityEngine.Random.Range(0.32f, 0.44f)
                    });
                }
            }
        }

        public void TriggerMeleeSlash(Vector3 attackerPos, Vector3 targetPos, Faction? attackerFaction, bool reducedMotion)
        {
            if (reducedMotion)
            {
                return;
            }
            Color elemMain;
            Color elemHot;
            int elemCell;
            GetFactionFx(attackerFaction.HasValue ? attackerFaction.Value : Faction.Ember, out elemMain, out elemHot, out elemCell);

            Vector3 dir = targetPos - attackerPos;
            float dx = Vector3.Dot(dir, _camera.transform.right);
            float dy = Vector3.Dot(dir, _camera.transform.up);
            float angleDeg = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg - 45f;
            EmitGlow(targetPos + Vector3.up * 0.72f, 1.65f, 1.1f, 0.05f, Color.white, 0f, 1f);

            _fx.Emit(new FxParticle
            {
                Position = targetPos + Vector3.up * 0.72f,
                Angle = angleDeg,
                Spin = 40f,
                StartSize = 1.75f,
                EndSize = 2.05f,
                StartColor = elemHot,
                EndColor = new Color(elemMain.r, elemMain.g, elemMain.b, 0f),
                Cell = FxLayer.CellSlash,
                Additive = 0.35f,
                Curve = FxCurve.HoldFade,
                Life = 0.16f
            });
        }

        public void TriggerUnitAttackLunge(int attackerId, Vector3 targetPos, bool reducedMotion)
        {
            if (reducedMotion)
            {
                return;
            }
            UnitVisual v;
            if (!_unitsById.TryGetValue(attackerId, out v))
            {
                return;
            }
            if (v.UsesIms3d && v.Ims3dPlayer != null && !v.Dying)
            {
                v.Ims3dPlayer.PlayOneShot(Ims3dPlayer.ClipAttack, false, Ims3dPlayer.DefaultCrossfadeSeconds);
            }
            Vector3 dir = targetPos - v.Root.transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.001f) dir = v.Side == TeamSide.Player ? Vector3.forward : Vector3.back;
            v.LungeDir = dir.normalized;
            v.LungeTimer = 0.22f;
            if (v.UsesIms3d)
            {
                v.TargetYaw = ModelUnitFactory.DirectionToIms3dYaw(v.LungeDir);
                v.TurnHoldTimer = 0.55f;
            }
        }

        public void TriggerUnitHop(int id, bool reducedMotion)
        {
            if (reducedMotion)
            {
                return;
            }
            UnitVisual v;
            if (_unitsById.TryGetValue(id, out v))
            {
                v.HopTimer = 0.26f;
                SpawnBurst(v.Root.transform.position + Vector3.up * 0.05f, ParticleKind.Dust, 2);
            }
        }

        public void TriggerDropSquash(int id, bool reducedMotion)
        {
            if (reducedMotion)
            {
                return;
            }
            UnitVisual v;
            if (_unitsById.TryGetValue(id, out v))
            {
                v.SquashTimer = 0.12f;
                Vector3 origin = v.Root.transform.position + Vector3.up * 0.08f;
                // Ring of 6 small dust puffs on drop.
                for (int i = 0; i < 6; i++)
                {
                    float a = (i / 6f) * Mathf.PI * 2f + UnityEngine.Random.Range(-0.2f, 0.2f);
                    float spd = UnityEngine.Random.Range(1.05f, 1.45f);
                    _fx.Emit(new FxParticle
                    {
                        Position = origin + new Vector3(Mathf.Cos(a) * 0.28f, 0f, Mathf.Sin(a) * 0.28f),
                        Velocity = new Vector3(Mathf.Cos(a) * spd, UnityEngine.Random.Range(0.20f, 0.42f), Mathf.Sin(a) * spd),
                        Gravity = 0.35f,
                        Drag = 2.4f,
                        Angle = UnityEngine.Random.Range(0f, 360f),
                        Spin = UnityEngine.Random.Range(-50f, 50f),
                        StartSize = 0.32f,
                        EndSize = 0.58f,
                        StartColor = new Color(DustColor.r, DustColor.g, DustColor.b, 0.85f),
                        EndColor = new Color(DustColor.r, DustColor.g, DustColor.b, 0f),
                        Cell = FxLayer.CellPuff,
                        Additive = 0f,
                        Curve = FxCurve.EaseOut,
                        Life = 0.32f
                    });
                }
            }
        }

        public void TriggerMergePop(int targetId, Vector3 fromPos, UnitDef unit, int newTier, bool reducedMotion, bool slide = true)
        {
            UnitVisual v;
            if (!_unitsById.TryGetValue(targetId, out v))
            {
                return;
            }

            Faction faction = unit != null ? unit.Faction : (v.UnitDef != null ? v.UnitDef.Faction : Faction.Ember);
            Color elemMain;
            Color elemHot;
            int elemCell;
            GetFactionFx(faction, out elemMain, out elemHot, out elemCell);

            Vector3 targetPos = v.Root.transform.position;
            bool finalTier = newTier >= 3;
            float radius = finalTier ? 0.40f : 0.28f;
            float delay = reducedMotion || !slide ? 0f : MergeSlideSeconds;
            Vector3 centre = targetPos + Vector3.up * 0.72f;
            EmitGlow(centre, 0.86f, reducedMotion ? 0.86f : 1.16f, 0.20f, finalTier ? elemMain : elemHot, delay, 0.68f);
            if (finalTier)
            {
                _fx.Emit(new FxParticle
                {
                    Position = targetPos + Vector3.up * 0.05f,
                    Flat = true,
                    StartSize = reducedMotion ? 1.2f : 0.48f,
                    EndSize = 1.2f,
                    StartColor = elemMain,
                    EndColor = new Color(elemMain.r, elemMain.g, elemMain.b, 0f),
                    Cell = FxLayer.CellRing,
                    Additive = 0.7f,
                    Delay = delay,
                    Life = 0.32f
                });
            }
            int stars = finalTier ? 3 : 2;
            for (int i = 0; i < stars; i++)
            {
                float x = i - (stars - 1) * 0.5f;
                Vector3 offset = new Vector3(x * radius, 0.34f - Mathf.Abs(x) * 0.14f, 0f);
                _fx.Emit(new FxParticle
                {
                    Position = centre + (reducedMotion ? offset : offset * 0.55f),
                    Velocity = reducedMotion ? Vector3.zero : offset,
                    StartSize = 0.30f,
                    EndSize = reducedMotion ? 0.30f : 0.18f,
                    StartColor = GoldColor,
                    EndColor = new Color(GoldColor.r, GoldColor.g, GoldColor.b, 0f),
                    Cell = FxLayer.CellFourStar,
                    Additive = 0.8f,
                    Delay = delay,
                    Life = 0.38f
                });
            }
            if (reducedMotion) return;

            v.PopTimer = MergePopSeconds;
            _unitPopDelay[targetId] = delay;

            // Pull-in slide (0.12 s) with streak trail.
            if (slide && unit != null)
            {
                UnitVisual slideVis = RentUnit(unit.Id, unit, Mathf.Max(1, newTier - 1), TeamSide.Player);
                slideVis.Root.SetActive(true);
                slideVis.Root.transform.position = fromPos;
                FitPaintedLegacyFallback(slideVis);
                if (slideVis.ModelRoot != null)
                {
                    if (slideVis.UsesPainted)
                    {
                        slideVis.ModelRoot.localRotation = _camera.transform.rotation;
                    }
                    else if (slideVis.UsesIms3d)
                    {
                        slideVis.ModelRoot.localRotation = slideVis.YawPivot != null ? Quaternion.identity : Quaternion.Euler(0f, ModelUnitFactory.Ims3dPlayerYaw, 0f);
                    }
                    else
                    {
                        slideVis.ModelRoot.localRotation = Quaternion.Euler(0f, PlayerBaseYaw, 0f);
                    }
                }
                _mergeSlides.Add(new ActiveMergeSlide
                {
                    Visual = slideVis,
                    Start = fromPos,
                    End = targetPos,
                    Elapsed = 0f,
                    Duration = MergeSlideSeconds,
                    TrailTimer = 0f,
                    Faction = faction,
                    TargetUnitId = targetId,
                    Active = true
                });
            }
        }

        public void TriggerHealEffect(Vector3 targetPos, bool reducedMotion)
        {
            EmitGlow(targetPos + Vector3.up * 0.75f, 1.9f, reducedMotion ? 1.9f : 2.2f, 0.45f, new Color(GroveMain.r, GroveMain.g, GroveMain.b, 0.55f), 0f, 0.85f);
            SpawnRisingLeaves(targetPos + Vector3.up * 0.45f, reducedMotion ? 0 : 6, reducedMotion);
        }

        /// <summary>A short pale flash at the troop when its shield pool runs out.</summary>
        public void TriggerShieldBreak(Vector3 targetPos, bool reducedMotion)
        {
            _fx.Emit(new FxParticle
            {
                Position = targetPos + Vector3.up * 0.06f,
                Flat = true,
                StartSize = reducedMotion ? 1.3f : 1.8f,
                EndSize = reducedMotion ? 1.3f : 0.7f,
                StartColor = Color.white,
                EndColor = new Color(FrostMain.r, FrostMain.g, FrostMain.b, 0f),
                Cell = FxLayer.CellRing,
                Additive = 0.9f,
                Curve = FxCurve.EaseOut,
                Life = 0.25f
            });
        }

        public void TriggerShieldEffect(Vector3 targetPos, bool reducedMotion)
        {
            _fx.Emit(new FxParticle
            {
                Position = targetPos + Vector3.up * 0.06f,
                Flat = true,
                StartSize = 0.9f,
                EndSize = reducedMotion ? 0.9f : 1.85f,
                StartColor = FrostMain,
                EndColor = new Color(FrostMain.r, FrostMain.g, FrostMain.b, 0f),
                Cell = FxLayer.CellRing,
                Additive = 0.75f,
                Curve = FxCurve.EaseOut,
                Life = 0.40f
            });
            if (reducedMotion)
            {
                return;
            }
            for (int i = 0; i < 6; i++)
            {
                float a = (i / 6f) * Mathf.PI * 2f;
                Color c = (i % 2 == 0) ? FrostMain : FrostHot;
                _fx.Emit(new FxParticle
                {
                    Position = targetPos + new Vector3(Mathf.Cos(a) * 0.42f, 0.40f + (i % 2) * 0.16f, Mathf.Sin(a) * 0.42f),
                    Velocity = new Vector3(Mathf.Cos(a) * 0.25f, UnityEngine.Random.Range(0.95f, 1.45f), Mathf.Sin(a) * 0.25f),
                    Gravity = -0.3f,
                    Drag = 0.6f,
                    Angle = UnityEngine.Random.Range(0f, 360f),
                    Spin = UnityEngine.Random.Range(-120f, 120f),
                    StartSize = 0.34f,
                    EndSize = 0.18f,
                    StartColor = c,
                    EndColor = new Color(c.r, c.g, c.b, 0f),
                    Cell = FxLayer.CellIce,
                    Additive = 0.6f,
                    Curve = FxCurve.FadeInOut,
                    Life = UnityEngine.Random.Range(0.55f, 0.70f)
                });
            }
        }

        public void ShowDragGhost(UnitDef unit, int tier, Vector3 worldPos)
        {
            string desiredKey = unit != null ? unit.Id : "__grey__";
            if (_dragGhost == null || (!string.Equals(_dragGhost.ModelKey, desiredKey, StringComparison.Ordinal) && _dragGhost.UsesModel))
            {
                if (_dragGhost != null)
                {
                    UnityEngine.Object.Destroy(_dragGhost.Root);
                }
                _dragGhost = _unitFactory.Create(_playfieldGroup.transform, unit, tier, TeamSide.Player);
                _dragGhost.Root.name = "DragGhost";
            }
            else
            {
                _unitFactory.Configure(_dragGhost, unit, tier, TeamSide.Player);
            }

            if (_hasLastDragGhostPos)
            {
                Vector3 delta = worldPos - _lastDragGhostPos;
                _dragGhost.DragTiltZ = Mathf.Clamp(-delta.x * 160f, -18f, 18f);
                _dragGhost.DragTiltX = Mathf.Clamp(delta.z * 120f, -14f, 14f);
            }
            _lastDragGhostPos = worldPos;
            _hasLastDragGhostPos = true;

            RefreshLook(_dragGhost);
            _dragGhost.Lifted = true;
            _dragGhost.Root.SetActive(true);
            _dragGhost.Root.transform.position = worldPos;
            FitPaintedLegacyFallback(_dragGhost);
            if (_dragGhost.ModelRoot != null)
            {
                if (_dragGhost.UsesPainted)
                {
                    float scale = (_paintedField != null && _paintedUnitFactory != null)
                        ? _paintedUnitFactory.ComputeScaleForTier(_dragGhost.Tier, _paintedField.GetAverageTileWorldWidth())
                        : _dragGhost.BaseScale;
                    _dragGhost.BaseScale = scale;
                    _dragGhost.ModelRoot.localRotation = Quaternion.AngleAxis(_dragGhost.DragTiltZ, _camera.transform.forward) * _camera.transform.rotation;
                    _dragGhost.ModelRoot.localScale = Vector3.one * scale;
                    if (_dragGhost.BodyRenderer != null) _dragGhost.BodyRenderer.sortingOrder = -10;
                    if (_dragGhost.PaintedShadowRenderer != null) _dragGhost.PaintedShadowRenderer.sortingOrder = -11;
                }
                else if (_dragGhost.UsesIms3d)
                {
                    _dragGhost.ModelRoot.localRotation = Quaternion.Euler(_dragGhost.DragTiltX, 0f, _dragGhost.DragTiltZ)
                        * (_dragGhost.YawPivot != null ? Quaternion.identity : Quaternion.Euler(0f, ModelUnitFactory.Ims3dPlayerYaw, 0f));
                }
                else
                {
                    _dragGhost.ModelRoot.localRotation = Quaternion.Euler(_dragGhost.DragTiltX, 0f, _dragGhost.DragTiltZ)
                        * Quaternion.Euler(0f, PlayerBaseYaw, 0f);
                }
            }
        }

        public void HideDragGhost()
        {
            _hasLastDragGhostPos = false;
            if (_dragGhost != null)
            {
                _dragGhost.Lifted = false;
                _dragGhost.Root.SetActive(false);
            }
        }

        public ActiveProjectile SpawnProjectile(Vector3 start, Vector3 end, ProjectileKind kind, float duration = 0.28f, bool playbackDriven = false)
        {
            ActiveProjectile slot = null;
            for (int i = 0; i < MaxProjectiles; i++)
            {
                if (!_projectiles[i].Active)
                {
                    slot = _projectiles[i];
                    break;
                }
            }
            if (slot == null) return null;

            slot.Kind = kind;
            slot.Filter.sharedMesh = GetProjectileMesh(kind);
            slot.Start = start + Vector3.up * 0.72f;
            slot.End = playbackDriven ? end : end + Vector3.up * 0.65f;
            slot.ArcHeight = kind == ProjectileKind.Arrow ? 0.55f : 0.28f;
            slot.Elapsed = 0f;
            slot.Duration = Mathf.Max(0.08f, duration);
            slot.PlaybackDriven = playbackDriven;
            slot.Root.transform.localScale = Vector3.one * 2f;
            slot.Root.transform.rotation = Quaternion.LookRotation(slot.End - slot.Start);
            slot.TrailIndex = _fx.Emit(new FxParticle
            {
                Cell = FxLayer.CellStreak, Aspect = 0.78f, ManualFollow = true, Additive = 0.16f
            });
            slot.Active = true;
            slot.Root.transform.position = slot.Start;
            slot.Root.SetActive(true);

            if (kind == ProjectileKind.Arrow)
            {
                slot.Renderer.enabled = true;
                slot.CoreFxIndex = -1;
                slot.ShapeFxIndex = -1;
            }
            else
            {
                slot.Renderer.enabled = false;
                Color coreCol;
                Color shapeCol;
                int shapeCell;
                GetProjectileFx(kind, out coreCol, out shapeCol, out shapeCell);
                slot.CoreFxIndex = _fx.Emit(new FxParticle
                {
                    Position = slot.Start,
                    StartSize = 1.92f,
                    EndSize = 1.92f,
                    StartColor = coreCol,
                    EndColor = coreCol,
                    Cell = FxLayer.CellGlow,
                    Additive = 1f,
                    ManualFollow = true,
                    Life = 999f
                });
                slot.ShapeFxIndex = _fx.Emit(new FxParticle
                {
                    Position = slot.Start,
                    StartSize = 1.32f,
                    EndSize = 1.32f,
                    StartColor = shapeCol,
                    EndColor = shapeCol,
                    Cell = shapeCell,
                    Additive = 0.24f,
                    Spin = kind == ProjectileKind.OrbFrost ? 240f : 320f,
                    ManualFollow = true,
                    Life = 999f
                });
            }
            return slot;
        }

        public void SpawnLine(Vector3 start, Vector3 end, bool bright, float duration = 0.30f)
        {
            // Prefer crisp 3D projectile orbs/bolts over black lines.
            SpawnProjectile(start, end, bright ? ProjectileKind.OrbGold : ProjectileKind.OrbEmber, Mathf.Clamp(duration, 0.14f, 0.32f));
        }

        public void SpawnBurst(Vector3 origin, ParticleKind kind, int count)
        {
            for (int i = 0; i < count; i++)
            {
                ActiveParticle p = GetFreeParticle();
                if (p == null)
                {
                    return;
                }
                float angle = (i / (float)Mathf.Max(1, count)) * Mathf.PI * 2f + UnityEngine.Random.Range(-0.4f, 0.4f);
                float speed = kind == ParticleKind.Dust ? 0.9f : UnityEngine.Random.Range(1.2f, 2.4f);
                p.Filter.sharedMesh = GetParticleMesh(kind);
                p.Position = origin;
                p.Velocity = new Vector3(Mathf.Cos(angle) * speed, kind == ParticleKind.Dust ? 0.65f : UnityEngine.Random.Range(1.4f, 2.8f), Mathf.Sin(angle) * speed);
                p.Gravity = kind == ParticleKind.Dust ? 1.2f : 5.5f;
                p.Elapsed = 0f;
                p.Duration = kind == ParticleKind.Dust ? 0.32f : 0.42f;
                p.StartScale = kind == ParticleKind.Spark ? 1.0f : 0.9f;
                p.Active = true;
                p.Root.transform.position = origin;
                p.Root.transform.localScale = Vector3.one * p.StartScale;
                p.Root.SetActive(true);
                _aliveParticles++;
            }
        }

        private void SpawnRisingChips(Vector3 origin, ParticleKind kind, int count)
        {
            for (int i = 0; i < count; i++)
            {
                ActiveParticle p = GetFreeParticle();
                if (p == null)
                {
                    return;
                }
                float angle = (i / (float)Mathf.Max(1, count)) * Mathf.PI * 2f;
                p.Filter.sharedMesh = GetParticleMesh(kind);
                p.Position = origin + new Vector3(Mathf.Cos(angle) * 0.24f, i * 0.08f, Mathf.Sin(angle) * 0.24f);
                p.Velocity = new Vector3(Mathf.Cos(angle) * 0.18f, 1.35f, Mathf.Sin(angle) * 0.18f);
                p.Gravity = -0.25f;
                p.Elapsed = 0f;
                p.Duration = 0.52f;
                p.StartScale = 1.15f;
                p.Active = true;
                p.Root.transform.position = p.Position;
                p.Root.transform.localScale = Vector3.one * p.StartScale;
                p.Root.SetActive(true);
                _aliveParticles++;
            }
        }

        public void ClearLines()
        {
            for (int i = 0; i < _linePool.Count; i++)
            {
                _linePool[i].Renderer.enabled = false;
                _linePool[i].Remaining = 0f;
            }
            for (int i = 0; i < MaxProjectiles; i++)
            {
                if (_projectiles[i] != null)
                {
                    ReleaseProjectileFx(_projectiles[i]);
                    if (_projectiles[i].Active)
                    {
                        _projectiles[i].Active = false;
                        _projectiles[i].Root.SetActive(false);
                    }
                }
            }
            for (int i = 0; i < MaxModelParticles; i++)
            {
                if (_particles[i] != null && _particles[i].Active)
                {
                    _particles[i].Active = false;
                    _particles[i].Root.SetActive(false);
                }
            }
            _aliveParticles = 0;
            for (int i = _mergeSlides.Count - 1; i >= 0; i--)
            {
                ReturnUnitToPool(_mergeSlides[i].Visual);
            }
            _mergeSlides.Clear();
            ReleaseVictoryFx();
            BattleRate = 1f;
            if (_fx != null)
            {
                _fx.Clear();
            }
        }

        public void TickAnimations(float dt, bool reducedMotion)
        {
            _lastReducedMotion = reducedMotion;
            if (reducedMotion) _drops.Clear();
            if (BattleRate == 0f) return;
            if (_victoryActive)
            {
                dt *= BattleRate;
                float frozenTime = Mathf.Min(dt, _freezeTimer);
                _freezeTimer -= frozenTime;
                dt -= frozenTime;
                if (dt <= 0f) return;
                TickVictorySequence(dt, reducedMotion);
            }
            TickCamera(dt);
            TickCameraShake(dt, reducedMotion);
            _animClock += dt;

            for (int i = 0; i < _activeUnits.Count; i++)
            {
                UnitVisual v = _activeUnits[i];
                if (!v.Root.activeSelf)
                {
                    continue;
                }
                int id = v.VisualId;
                Vector3 target;
                if (_unitTargetPos.TryGetValue(id, out target))
                {
                    if (reducedMotion)
                    {
                        v.Root.transform.position = target;
                    }
                    else
                    {
                        v.Root.transform.position = Vector3.Lerp(v.Root.transform.position, target, Mathf.Clamp01(dt * 12f));
                    }
                }
                if (v.UsesModel)
                {
                    TickModelUnitAnimation(v, dt, reducedMotion);
                }
                else
                {
                    float shake;
                    if (_unitShakeTimer.TryGetValue(id, out shake) && shake > 0f)
                    {
                        shake -= dt;
                        _unitShakeTimer[id] = shake;
                        float offset = (!reducedMotion && shake > 0f) ? Mathf.Sin(shake * 55f) * 0.09f : 0f;
                        v.Body.transform.localPosition = new Vector3(offset, v.Body.transform.localPosition.y, 0f);
                    }
                }
            }
            TickMergeSlides(dt);
            TickFortAnimation(dt, reducedMotion);
            TickProjectiles(dt);
            TickParticles(dt);

            TickIdleLife(dt, reducedMotion);
            if (_fx != null)
            {
                _fx.Tick(dt, _camera);
            }

            for (int i = 0; i < _linePool.Count; i++)
            {
                ActiveLineEffect fx = _linePool[i];
                if (!fx.Renderer.enabled)
                {
                    continue;
                }
                fx.Remaining -= dt;
                if (fx.Remaining <= 0f)
                {
                    fx.Renderer.enabled = false;
                }
            }
        }

        private void TickModelUnitAnimation(UnitVisual v, float dt, bool reducedMotion)
        {
            if (v.UsesPainted)
            {
                TickPaintedUnitAnimation(v, dt, reducedMotion);
                return;
            }
            if (v.UsesIms3d)
            {
                TickIms3dUnitAnimation(v, dt, reducedMotion);
                return;
            }
            Transform mr = v.ModelRoot;
            if (mr == null)
            {
                return;
            }

            float baseYaw = GetUnitBaseYaw(v.Side);
            float baseScale = v.BaseScale;

            // Hit feedback: warm tint of at most 0.12 (never whitening / see-through).
            float hitTint = 0f;
            if (v.FlashTimer > 0f)
            {
                v.FlashTimer = Mathf.Max(0f, v.FlashTimer - dt);
                hitTint = MaxHitTint * (v.FlashTimer / 0.08f);
            }

            if (v.Dying)
            {
                v.DeathTimer -= dt;
                float prog = 1f - Mathf.Clamp01(v.DeathTimer / DeathSeconds);
                v.GreyAmount = prog;
                if (reducedMotion)
                {
                    mr.localPosition = Vector3.zero;
                    mr.localRotation = Quaternion.Euler(0f, baseYaw, 0f);
                    mr.localScale = Vector3.one * baseScale;
                }
                else
                {
                    float tip = Mathf.SmoothStep(0f, 70f, prog);
                    float sink = -0.35f * prog * prog;
                    mr.localPosition = new Vector3(0f, sink, 0f);
                    mr.localRotation = Quaternion.Euler(-tip, baseYaw, 0f);
                    mr.localScale = Vector3.one * (baseScale * (1f - prog * 0.45f));
                }
                ApplyUnitShaderState(v, hitTint, v.GreyAmount);
                if (v.DeathTimer <= 0f)
                {
                    v.Dying = false;
                    v.Root.SetActive(false);
                }
                return;
            }

            ApplyUnitShaderState(v, hitTint, v.GreyAmount);

            if (reducedMotion)
            {
                mr.localPosition = Vector3.zero;
                mr.localRotation = Quaternion.Euler(0f, baseYaw, 0f);
                mr.localScale = Vector3.one * baseScale;
                if (v.BodyPart != null) v.BodyPart.localScale = v.BodyRestScale;
                if (v.HeadPart != null) v.HeadPart.localRotation = v.HeadRestRot;
                if (v.ArmRPart != null) v.ArmRPart.localRotation = v.ArmRRestRot;
                if (v.CapePart != null) v.CapePart.localRotation = v.CapeRestRot;
                if (v.WingsPart != null) v.WingsPart.localRotation = v.WingsRestRot;
                return;
            }

            Vector3 localOffset = Vector3.zero;
            Vector3 scaleMul = Vector3.one;
            Quaternion tiltRot = Quaternion.identity;
            float armSwing = 0f;

            if (_drops.TryGetValue(v.VisualId, out float remaining))
            {
                remaining -= dt;
                if (remaining <= 0f)
                {
                    _drops.Remove(v.VisualId);
                    TriggerDropSquash(v.VisualId, false);
                }
                else
                {
                    _drops[v.VisualId] = remaining;
                    float t = 1f - remaining / 0.18f;
                    localOffset.y = 0.92f * (1f - t * t);
                }
            }

            // Drop squash (120 ms)
            if (v.SquashTimer > 0f)
            {
                v.SquashTimer = Mathf.Max(0f, v.SquashTimer - dt);
                float t = v.SquashTimer / 0.12f;
                float s = Mathf.Sin(t * Mathf.PI);
                scaleMul.x *= 1f + 0.16f * s;
                scaleMul.z *= 1f + 0.16f * s;
                scaleMul.y *= 1f - 0.20f * s;
            }

            // Merge pop (0.6 -> 1.35 -> 1.0 over 0.32 s after pull-in delay)
            float popDelay;
            if (_unitPopDelay.TryGetValue(v.VisualId, out popDelay) && popDelay > 0f)
            {
                popDelay -= dt;
                if (popDelay <= 0f)
                {
                    _unitPopDelay.Remove(v.VisualId);
                }
                else
                {
                    _unitPopDelay[v.VisualId] = popDelay;
                    scaleMul *= 0.85f;
                }
            }
            else if (v.PopTimer > 0f)
            {
                v.PopTimer = Mathf.Max(0f, v.PopTimer - dt);
                float u = 1f - (v.PopTimer / MergePopSeconds);
                float popScale;
                if (u < 0.42f)
                {
                    float e = u / 0.42f;
                    popScale = Mathf.Lerp(0.60f, 1.35f, 1f - (1f - e) * (1f - e));
                }
                else
                {
                    float e = (u - 0.42f) / 0.58f;
                    popScale = Mathf.Lerp(1.35f, 1.00f, e * e * (3f - 2f * e));
                }
                scaleMul *= popScale;
            }

            // Step hop (260 ms)
            if (v.HopTimer > 0f)
            {
                v.HopTimer = Mathf.Max(0f, v.HopTimer - dt);
                float t = 1f - (v.HopTimer / 0.26f);
                localOffset.y += Mathf.Sin(t * Mathf.PI) * 0.36f;
            }

            // Melee lunge + arm swing (220 ms); tilts along lunge direction regardless of baseYaw.
            if (v.LungeTimer > 0f)
            {
                v.LungeTimer = Mathf.Max(0f, v.LungeTimer - dt);
                float t = 1f - (v.LungeTimer / 0.22f);
                float curve = Mathf.Sin(t * Mathf.PI);
                localOffset += v.LungeDir * (0.36f * curve);
                Vector3 lungeAxis = Vector3.Cross(Vector3.up, v.LungeDir);
                if (lungeAxis.sqrMagnitude > 0.0001f)
                {
                    tiltRot = Quaternion.AngleAxis(12f * curve, lungeAxis.normalized) * tiltRot;
                }
                armSwing = -68f * curve;
            }

            // Small hit knock-back (160 ms); tilts along knockback direction regardless of baseYaw.
            if (v.KnockbackTimer > 0f)
            {
                v.KnockbackTimer = Mathf.Max(0f, v.KnockbackTimer - dt);
                float t = v.KnockbackTimer / 0.16f;
                localOffset += v.KnockbackDir * (0.22f * Mathf.Sin(t * Mathf.PI));
                Vector3 kbAxis = Vector3.Cross(Vector3.up, v.KnockbackDir);
                if (kbAxis.sqrMagnitude > 0.0001f)
                {
                    tiltRot = Quaternion.AngleAxis(10f * t, kbAxis.normalized) * tiltRot;
                }
            }

            // Idle breathing, head sway, cape/wings flutter (phase by ID).
            float phase = v.VisualId * 1.37f;
            float breath = Mathf.Sin(_animClock * 2.7f + phase);
            float sway = Mathf.Sin(_animClock * 1.6f + phase * 0.8f);

            mr.localPosition = localOffset;
            mr.localRotation = tiltRot * Quaternion.Euler(0f, baseYaw, 0f);
            mr.localScale = scaleMul * baseScale;

            if (v.BodyPart != null)
            {
                v.BodyPart.localScale = new Vector3(
                    v.BodyRestScale.x * (1f - breath * 0.014f),
                    v.BodyRestScale.y * (1f + breath * 0.026f),
                    v.BodyRestScale.z * (1f - breath * 0.014f));
            }
            if (v.HeadPart != null)
            {
                v.HeadPart.localRotation = v.HeadRestRot * Quaternion.Euler(breath * 2.5f, sway * 4.5f, 0f);
            }
            if (v.ArmRPart != null)
            {
                v.ArmRPart.localRotation = v.ArmRRestRot * Quaternion.Euler(armSwing, 0f, 0f);
            }
            if (v.CapePart != null)
            {
                v.CapePart.localRotation = v.CapeRestRot * Quaternion.Euler(sway * 5.0f, 0f, 0f);
            }
            if (v.WingsPart != null)
            {
                float flap = Mathf.Sin(_animClock * 9.5f + phase) * 14f;
                v.WingsPart.localRotation = v.WingsRestRot * Quaternion.Euler(flap * 0.4f, 0f, flap * 0.35f);
            }
        }

        private void TickIms3dUnitAnimation(UnitVisual v, float dt, bool reducedMotion)
        {
            Transform mr = v.ModelRoot;
            if (mr == null)
            {
                return;
            }
            float baseYaw = ModelUnitFactory.GetIms3dBaseYaw(v.Side);
            float baseScale = v.BaseScale;
            if (v.FlashTimer > 0f)
            {
                v.FlashTimer = Mathf.Max(0f, v.FlashTimer - dt);
            }

            if (v.Dying)
            {
                mr.localPosition = Vector3.zero;
                mr.localRotation = v.YawPivot != null ? Quaternion.identity : Quaternion.Euler(0f, v.CurrentYaw, 0f);
                mr.localScale = Vector3.one * baseScale;
                if (v.Ims3dPlayer != null && !reducedMotion)
                {
                    v.Ims3dPlayer.Tick(dt);
                }
                return;
            }

            Vector3 curPos = v.Root.transform.position;
            bool moving = false;
            Vector3 moveDir = Vector3.zero;
            if (!reducedMotion)
            {
                Vector3 target;
                if (_unitTargetPos.TryGetValue(v.VisualId, out target))
                {
                    float dx = target.x - curPos.x;
                    float dz = target.z - curPos.z;
                    if (dx * dx + dz * dz > 0.0004f)
                    {
                        moving = true;
                        moveDir = new Vector3(dx, 0f, dz);
                    }
                }
                if (!moving && v.HasLastWorldPos)
                {
                    float dx = curPos.x - v.LastWorldPos.x;
                    float dz = curPos.z - v.LastWorldPos.z;
                    if (dx * dx + dz * dz > 0.00001f)
                    {
                        moving = true;
                        moveDir = new Vector3(dx, 0f, dz);
                    }
                }
            }
            v.LastWorldPos = curPos;
            v.HasLastWorldPos = true;

            if (v.Ims3dPlayer != null)
            {
                if (moving)
                {
                    v.MoveGraceTimer = 0.12f;
                }
                else if (v.MoveGraceTimer > 0f)
                {
                    v.MoveGraceTimer = Mathf.Max(0f, v.MoveGraceTimer - dt);
                }
                bool shouldWalk = moving || v.MoveGraceTimer > 0f;
                if (!v.Ims3dPlayer.IsPlayingOneShot)
                {
                    if (shouldWalk)
                    {
                        v.Ims3dPlayer.Play(Ims3dPlayer.ClipWalk, Ims3dPlayer.DefaultCrossfadeSeconds);
                    }
                    else if (!string.Equals(v.Ims3dPlayer.CurrentClipName, Ims3dPlayer.ClipStance, StringComparison.Ordinal))
                    {
                        v.Ims3dPlayer.Play(Ims3dPlayer.ClipStance, Ims3dPlayer.DefaultCrossfadeSeconds);
                    }
                }
                if (!reducedMotion)
                {
                    v.Ims3dPlayer.Tick(dt);
                }
            }

            if (reducedMotion)
            {
                v.CurrentYaw = baseYaw;
                v.TargetYaw = baseYaw;
                v.TurnHoldTimer = 0f;
                mr.localPosition = Vector3.zero;
                mr.localRotation = v.YawPivot != null ? Quaternion.identity : Quaternion.Euler(0f, baseYaw, 0f);
                if (v.TiltPivot != null) v.TiltPivot.localRotation = Quaternion.Euler(ModelUnitFactory.Ims3dUnitTiltDegrees, 0f, 0f);
                if (v.YawPivot != null) v.YawPivot.localRotation = Quaternion.Euler(0f, baseYaw, 0f);
                if (v.BaseStatic != null) v.BaseStatic.localRotation = Quaternion.Euler(0f, baseYaw, 0f);
                mr.localScale = Vector3.one * baseScale;
                return;
            }

            if (moving && v.LungeTimer <= 0f && moveDir.sqrMagnitude > 0.0001f)
            {
                v.TargetYaw = ModelUnitFactory.DirectionToIms3dYaw(moveDir);
                v.TurnHoldTimer = 0.25f;
            }
            else if (v.LungeTimer <= 0f)
            {
                if (v.TurnHoldTimer > 0f)
                {
                    v.TurnHoldTimer = Mathf.Max(0f, v.TurnHoldTimer - dt);
                }
                if (v.TurnHoldTimer <= 0f)
                {
                    v.TargetYaw = baseYaw;
                }
            }
            float turnRate = Mathf.Abs(Mathf.DeltaAngle(v.TargetYaw, baseYaw)) > 1f ? 14f : 7f;
            v.CurrentYaw = Mathf.LerpAngle(v.CurrentYaw, v.TargetYaw, Mathf.Clamp01(dt * turnRate));

            Vector3 localOffset = Vector3.zero;
            Vector3 scaleMul = Vector3.one;

            if (_drops.TryGetValue(v.VisualId, out float remaining))
            {
                remaining -= dt;
                if (remaining <= 0f)
                {
                    _drops.Remove(v.VisualId);
                    TriggerDropSquash(v.VisualId, false);
                }
                else
                {
                    _drops[v.VisualId] = remaining;
                    float t = 1f - remaining / 0.18f;
                    localOffset.y = 0.92f * (1f - t * t);
                }
            }

            if (v.SquashTimer > 0f)
            {
                v.SquashTimer = Mathf.Max(0f, v.SquashTimer - dt);
                float t = v.SquashTimer / 0.12f;
                float s = Mathf.Sin(t * Mathf.PI);
                scaleMul.x *= 1f + 0.16f * s;
                scaleMul.z *= 1f + 0.16f * s;
                scaleMul.y *= 1f - 0.20f * s;
            }

            float popDelay;
            if (_unitPopDelay.TryGetValue(v.VisualId, out popDelay) && popDelay > 0f)
            {
                popDelay -= dt;
                if (popDelay <= 0f)
                {
                    _unitPopDelay.Remove(v.VisualId);
                }
                else
                {
                    _unitPopDelay[v.VisualId] = popDelay;
                    scaleMul *= 0.85f;
                }
            }
            else if (v.PopTimer > 0f)
            {
                v.PopTimer = Mathf.Max(0f, v.PopTimer - dt);
                float u = 1f - (v.PopTimer / MergePopSeconds);
                float popScale;
                if (u < 0.42f)
                {
                    float e = u / 0.42f;
                    popScale = Mathf.Lerp(0.60f, 1.35f, 1f - (1f - e) * (1f - e));
                }
                else
                {
                    float e = (u - 0.42f) / 0.58f;
                    popScale = Mathf.Lerp(1.35f, 1.00f, e * e * (3f - 2f * e));
                }
                scaleMul *= popScale;
            }

            if (v.HopTimer > 0f)
            {
                v.HopTimer = Mathf.Max(0f, v.HopTimer - dt);
                float t = 1f - (v.HopTimer / 0.26f);
                localOffset.y += Mathf.Sin(t * Mathf.PI) * 0.36f;
            }

            if (v.LungeTimer > 0f)
            {
                v.LungeTimer = Mathf.Max(0f, v.LungeTimer - dt);
                float t = 1f - (v.LungeTimer / 0.22f);
                localOffset += v.LungeDir * (0.28f * Mathf.Sin(t * Mathf.PI));
            }

            if (v.KnockbackTimer > 0f)
            {
                v.KnockbackTimer = Mathf.Max(0f, v.KnockbackTimer - dt);
                float t = v.KnockbackTimer / 0.16f;
                localOffset += v.KnockbackDir * (0.18f * Mathf.Sin(t * Mathf.PI));
            }

            mr.localPosition = localOffset;
            mr.localRotation = v.YawPivot != null ? Quaternion.identity : Quaternion.Euler(0f, v.CurrentYaw, 0f);
            if (v.TiltPivot != null) v.TiltPivot.localRotation = Quaternion.Euler(ModelUnitFactory.Ims3dUnitTiltDegrees, 0f, 0f);
            if (v.YawPivot != null) v.YawPivot.localRotation = Quaternion.Euler(0f, v.CurrentYaw, 0f);
            if (v.BaseStatic != null) v.BaseStatic.localRotation = Quaternion.Euler(0f, v.CurrentYaw, 0f);
            mr.localScale = scaleMul * baseScale;
        }

        private void TickPaintedUnitAnimation(UnitVisual v, float dt, bool reducedMotion)
        {
            Transform mr = v.ModelRoot;
            if (mr == null)
            {
                return;
            }

            Quaternion camRot = _camera.transform.rotation;
            Vector3 camFwd = _camera.transform.forward;
            float baseScale = v.BaseScale;
            UpdatePaintedSortingOrder(v, v.Root.transform.position.z);

            float hitTint = 0f;
            if (v.FlashTimer > 0f)
            {
                v.FlashTimer = Mathf.Max(0f, v.FlashTimer - dt);
                hitTint = MaxHitTint * (v.FlashTimer / 0.08f);
            }

            if (v.Dying)
            {
                v.DeathTimer -= dt;
                float prog = 1f - Mathf.Clamp01(v.DeathTimer / DeathSeconds);
                v.GreyAmount = prog;
                float alpha = 1f - Mathf.Clamp01((prog - 0.55f) / 0.45f);
                if (reducedMotion)
                {
                    mr.localPosition = Vector3.zero;
                    mr.localRotation = camRot;
                    mr.localScale = Vector3.one * baseScale;
                }
                else
                {
                    float tipDir = v.Side == TeamSide.Player ? 1f : -1f;
                    float tip = Mathf.SmoothStep(0f, 68f, prog);
                    float sink = -0.22f * prog * prog;
                    mr.localPosition = new Vector3(0f, sink, 0f);
                    mr.localRotation = Quaternion.AngleAxis(tipDir * tip, camFwd) * camRot;
                    mr.localScale = Vector3.one * (baseScale * (1f - prog * 0.25f));
                }
                if (v.BodyPart != null) v.BodyPart.localScale = Vector3.one;
                if (v.PaintedShadowRenderer != null) v.PaintedShadowRenderer.enabled = false;
                ApplyUnitShaderState(v, hitTint, v.GreyAmount, alpha);
                if (v.DeathTimer <= 0f)
                {
                    v.Dying = false;
                    v.Root.SetActive(false);
                }
                return;
            }

            if (v.PaintedShadowRenderer != null) v.PaintedShadowRenderer.enabled = true;
            ApplyUnitShaderState(v, hitTint, v.GreyAmount, 1f);

            if (reducedMotion)
            {
                mr.localPosition = Vector3.zero;
                mr.localRotation = camRot;
                mr.localScale = Vector3.one * baseScale;
                if (v.BodyPart != null) v.BodyPart.localScale = Vector3.one;
                if (v.BasePart != null)
                {
                    v.BasePart.localRotation = camRot;
                    v.BasePart.localScale = Vector3.one * baseScale;
                }
                return;
            }

            Vector3 localOffset = Vector3.zero;
            float uniformScale = 1f;
            float squashX = 1f;
            float squashY = 1f;
            float rollDeg = 0f;

            if (_drops.TryGetValue(v.VisualId, out float remaining))
            {
                remaining -= dt;
                if (remaining <= 0f)
                {
                    _drops.Remove(v.VisualId);
                    TriggerDropSquash(v.VisualId, false);
                }
                else
                {
                    _drops[v.VisualId] = remaining;
                    float t = 1f - remaining / 0.18f;
                    localOffset.y = 0.92f * (1f - t * t);
                }
            }

            if (v.SquashTimer > 0f)
            {
                v.SquashTimer = Mathf.Max(0f, v.SquashTimer - dt);
                float t = v.SquashTimer / 0.12f;
                float s = Mathf.Sin(t * Mathf.PI);
                squashX *= 1f + 0.16f * s;
                squashY *= 1f - 0.20f * s;
            }

            float popDelay;
            if (_unitPopDelay.TryGetValue(v.VisualId, out popDelay) && popDelay > 0f)
            {
                popDelay -= dt;
                if (popDelay <= 0f) _unitPopDelay.Remove(v.VisualId);
                else
                {
                    _unitPopDelay[v.VisualId] = popDelay;
                    uniformScale *= 0.85f;
                }
            }
            else if (v.PopTimer > 0f)
            {
                v.PopTimer = Mathf.Max(0f, v.PopTimer - dt);
                float u = 1f - (v.PopTimer / MergePopSeconds);
                if (u < 0.42f)
                {
                    float e = u / 0.42f;
                    uniformScale *= Mathf.Lerp(0.60f, 1.35f, 1f - (1f - e) * (1f - e));
                }
                else
                {
                    float e = (u - 0.42f) / 0.58f;
                    uniformScale *= Mathf.Lerp(1.35f, 1.00f, e * e * (3f - 2f * e));
                }
            }

            if (v.HopTimer > 0f)
            {
                v.HopTimer = Mathf.Max(0f, v.HopTimer - dt);
                float t = 1f - (v.HopTimer / 0.26f);
                localOffset.y += Mathf.Sin(t * Mathf.PI) * 0.36f;
            }

            if (v.LungeTimer > 0f)
            {
                v.LungeTimer = Mathf.Max(0f, v.LungeTimer - dt);
                float t = 1f - (v.LungeTimer / 0.22f);
                float curve = Mathf.Sin(t * Mathf.PI);
                localOffset += v.LungeDir * (0.36f * curve);
                float leanSign = v.LungeDir.x >= 0f ? -1f : 1f;
                rollDeg += leanSign * 9f * curve;
            }

            if (v.KnockbackTimer > 0f)
            {
                v.KnockbackTimer = Mathf.Max(0f, v.KnockbackTimer - dt);
                float t = v.KnockbackTimer / 0.16f;
                localOffset += v.KnockbackDir * (0.22f * Mathf.Sin(t * Mathf.PI));
                float leanSign = v.KnockbackDir.x >= 0f ? -1f : 1f;
                rollDeg += leanSign * 8f * t;
            }

            float phase = v.VisualId * 1.37f;
            float breath = Mathf.Sin(_animClock * 2.7f + phase);

            mr.localPosition = localOffset;
            mr.localRotation = Quaternion.AngleAxis(rollDeg, camFwd) * camRot;
            mr.localScale = Vector3.one * (baseScale * uniformScale);

            if (v.BodyPart != null)
            {
                v.BodyPart.localScale = new Vector3(
                    squashX * (1f - breath * 0.014f),
                    squashY * (1f + breath * 0.025f),
                    1f);
            }
            if (v.BasePart != null)
            {
                v.BasePart.localRotation = camRot;
                float shadowScale = baseScale * uniformScale * Mathf.Clamp01(1f - localOffset.y * 0.35f);
                v.BasePart.localScale = Vector3.one * shadowScale;
            }
        }

        private static void UpdatePaintedSortingOrder(UnitVisual v, float worldZ)
        {
            if (v == null || !v.UsesPainted) return;
            // Kept strictly negative so units always render below FxLayer and UI Canvas (sortingOrder 100).
            // Lower on screen => smaller worldZ => higher sortingOrder => drawn in front.
            int order = -400 + Mathf.Clamp(Mathf.RoundToInt(-worldZ * 40f), -350, 350);
            if (v.BodyRenderer != null && v.BodyRenderer.sortingOrder != order)
            {
                v.BodyRenderer.sortingOrder = order;
            }
        }

        private void ApplyUnitShaderState(UnitVisual v, float hitTint, float grey, float alpha = 1f)
        {
            if (v.UsesIms3d)
            {
                return;
            }
            if (v.UsesPainted)
            {
                if (Mathf.Abs(hitTint - v.LastAppliedFlash) < 0.005f
                    && Mathf.Abs(grey - v.LastAppliedGrey) < 0.005f
                    && Mathf.Abs(alpha - v.LastAppliedAlpha) < 0.005f
                    && v.LastAppliedChilled == v.PaintedChilled)
                {
                    return;
                }
                v.LastAppliedFlash = hitTint;
                v.LastAppliedGrey = grey;
                v.LastAppliedAlpha = alpha;
                v.LastAppliedChilled = v.PaintedChilled;

                Color tint = v.PaintedChilled ? new Color(0.68f, 0.88f, 1.12f, 1f) : Color.white;
                float flash = Mathf.Clamp01(hitTint * 2.5f);
                PaintedUnitFactory.ApplyBlock(v.BodyRenderer, v.PaintedTexture, tint, flash, grey, alpha);
                return;
            }
            if (Mathf.Abs(hitTint - v.LastAppliedFlash) < 0.005f
                && Mathf.Abs(grey - v.LastAppliedGrey) < 0.005f)
            {
                return;
            }
            v.LastAppliedFlash = hitTint;
            v.LastAppliedGrey = grey;

            // Warm subtle hit tint (<= 0.12 per channel), zero white flash.
            Color bodyTint = hitTint > 0.001f
                ? new Color(1.0f + hitTint, 1.0f - hitTint * 0.5f, 1.0f - hitTint, 1f)
                : Color.white;
            bool player = v.Side == TeamSide.Player;
            if (v.UnitDef != null && v.UnitDef.Faction == Faction.Grove) bodyTint.g *= 1.09f;
            if (player && _champion) bodyTint *= new Color(0.70f, 1.18f, 1.23f);
            ToyMaterialLibrary.ApplyBlockToMany(v.AllRenderers, bodyTint, 0f, grey);
            if (player && _champion) ApplyChampionArmour(v.BodyRenderer);
            if ((v.Tier >= 4 || (player && _champion)) && v.BaseRenderers != null)
            {
                ToyMaterialLibrary.ApplyBlockToMany(v.BaseRenderers, v.BaseTierTint, 0f, grey);
            }
            if (v.TeamRingRenderer != null)
            {
                ToyMaterialLibrary.ApplyBlock(v.TeamRingRenderer, player && _amber ? new Color(1.3f, 0.61f, 0.09f) : v.BaseTierTint, 0f, grey);
            }
        }

        private void TickMergeSlides(float dt)
        {
            for (int i = _mergeSlides.Count - 1; i >= 0; i--)
            {
                ActiveMergeSlide ms = _mergeSlides[i];
                ms.Elapsed += dt;
                float t = Mathf.Clamp01(ms.Elapsed / ms.Duration);
                float ease = 1f - (1f - t) * (1f - t);
                Vector3 prev = ms.Visual.Root.transform.position;
                Vector3 next = Vector3.Lerp(ms.Start, ms.End, ease) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * 0.25f);
                ms.Visual.Root.transform.position = next;
                if (ms.Visual.ModelRoot != null)
                {
                    ms.Visual.ModelRoot.localScale = Vector3.one * (1f - t * 0.35f);
                }

                // Streak trail behind the sliding unit.
                ms.TrailTimer -= dt;
                if (ms.TrailTimer <= 0f)
                {
                    ms.TrailTimer = 0.025f;
                    Color elemMain;
                    Color elemHot;
                    int elemCell;
                    GetFactionFx(ms.Faction, out elemMain, out elemHot, out elemCell);
                    Vector3 vel = (ms.End - ms.Start);
                    vel.y = 0f;
                    if (vel.sqrMagnitude < 0.001f) vel = Vector3.forward;
                    _fx.Emit(new FxParticle
                    {
                        Position = prev + Vector3.up * 0.65f,
                        Velocity = vel.normalized * 2.4f,
                        Stretch = true,
                        StretchFactor = 2.4f,
                        Aspect = 0.40f,
                        StartSize = 0.72f,
                        EndSize = 0.25f,
                        StartColor = elemHot,
                        EndColor = new Color(elemMain.r, elemMain.g, elemMain.b, 0f),
                        Cell = FxLayer.CellStreak,
                        Additive = 1f,
                        Life = 0.16f
                    });
                }

                if (t >= 1f)
                {
                    ReturnUnitToPool(ms.Visual);
                    _mergeSlides.RemoveAt(i);
                }
            }
        }

        private void TickFortAnimation(float dt, bool reducedMotion)
        {
            if (_fortVisual == null || !_fortVisual.UsesModel)
            {
                return;
            }

            TickGateDamage(dt, reducedMotion);
            if (_fortVisual.UsesIms3d && _fortVisual.Ims3dPlayer != null)
            {
                _fortVisual.Ims3dPlayer.Tick(dt);
            }
            // Gentle flag sway when not reduced motion.
            if (!reducedMotion)
            {
                float wave = Mathf.Sin(_animClock * 2.8f) * 8f;
                if (_fortVisual.Flag != null)
                {
                    _fortVisual.Flag.localRotation = _fortVisual.FlagRestRot * Quaternion.Euler(0f, wave, 0f);
                }
                if (_fortVisual.FlagR != null)
                {
                    _fortVisual.FlagR.localRotation = _fortVisual.FlagRRestRot * Quaternion.Euler(0f, -wave, 0f);
                }
                if (_capturedFlagActive)
                {
                    if (_capturedFlagL != null)
                    {
                        _capturedFlagL.transform.localRotation = _capturedFlagLRestRot * Quaternion.Euler(0f, wave, 0f);
                    }
                    if (_capturedFlagR != null)
                    {
                        _capturedFlagR.transform.localRotation = _capturedFlagRRestRot * Quaternion.Euler(0f, -wave, 0f);
                    }
                }
            }

            // Double doors slam open fast on siege win.
            if (_fortVisual.DoorsOpening && _fortVisual.DoorOpenAmount < 1f)
            {
                _fortVisual.DoorOpenAmount = Mathf.MoveTowards(_fortVisual.DoorOpenAmount, 1f, dt * 5.8f);
                ApplyFortDoors(_fortVisual, _fortVisual.DoorOpenAmount);
                if (_fortVisual.DoorOpenAmount >= 1f) BreakDoors(reducedMotion);
            }

            // Seal pulses on contribution.
            if (_fortVisual.SealPulseTimer > 0f)
            {
                _fortVisual.SealPulseTimer = Mathf.Max(0f, _fortVisual.SealPulseTimer - dt);
                float p = Mathf.Sin((_fortVisual.SealPulseTimer / 0.26f) * Mathf.PI);
                if (_fortVisual.Seal != null)
                {
                    _fortVisual.Seal.localScale = _fortVisual.SealRestScale * (1f + (reducedMotion ? 0f : 0.22f * p));
                }
                if (_fortVisual.Core != null)
                {
                    _fortVisual.Core.localScale = _fortVisual.CoreRestScale * (1f + (reducedMotion ? 0f : 0.20f * p));
                }
                ToyMaterialLibrary.ApplyBlockToMany(_fortVisual.SealRenderers, Color.white, p * 0.45f, 0f);
                ToyMaterialLibrary.ApplyBlockToMany(_fortVisual.CoreRenderers, Color.white, p * 0.45f, 0f);
            }

            if (_fortVisual.LeftSealPulseTimer > 0f)
            {
                _fortVisual.LeftSealPulseTimer = Mathf.Max(0f, _fortVisual.LeftSealPulseTimer - dt);
                float p = Mathf.Sin((_fortVisual.LeftSealPulseTimer / 0.26f) * Mathf.PI);
                if (_fortVisual.SealL != null)
                {
                    _fortVisual.SealL.localScale = _fortVisual.SealLRestScale * (1f + (reducedMotion ? 0f : 0.22f * p));
                }
                ToyMaterialLibrary.ApplyBlockToMany(_fortVisual.SealLRenderers, Color.white, p * 0.45f, 0f);
            }

            if (_fortVisual.RightSealPulseTimer > 0f)
            {
                _fortVisual.RightSealPulseTimer = Mathf.Max(0f, _fortVisual.RightSealPulseTimer - dt);
                float p = Mathf.Sin((_fortVisual.RightSealPulseTimer / 0.26f) * Mathf.PI);
                if (_fortVisual.SealR != null)
                {
                    _fortVisual.SealR.localScale = _fortVisual.SealRRestScale * (1f + (reducedMotion ? 0f : 0.22f * p));
                }
                ToyMaterialLibrary.ApplyBlockToMany(_fortVisual.SealRRenderers, Color.white, p * 0.45f, 0f);
            }

            // Living fortress core regrowth pulse.
            if (_fortVisual.RegrowthTimer > 0f)
            {
                _fortVisual.RegrowthTimer = Mathf.Max(0f, _fortVisual.RegrowthTimer - dt);
                float p = Mathf.Sin((_fortVisual.RegrowthTimer / 0.35f) * Mathf.PI);
                if (_fortVisual.Core != null && !reducedMotion)
                {
                    _fortVisual.Core.localScale = _fortVisual.CoreRestScale * (1f + 0.30f * p);
                }
                ToyMaterialLibrary.ApplyBlockToMany(_fortVisual.CoreRenderers, new Color(0.75f, 1.0f, 0.72f, 1f), p * 0.35f, 0f);
            }

            // Crystal Sanctuary active crystal gentle bob.
            if (_fortVisual.Rule == FortRule.CRYSTAL && _fortVisual.Crystals != null && !reducedMotion)
            {
                int activeIdx = _fortVisual.PreferredFaction.HasValue ? (int)_fortVisual.PreferredFaction.Value : -1;
                for (int i = 0; i < _fortVisual.Crystals.Length; i++)
                {
                    Transform c = _fortVisual.Crystals[i];
                    if (c == null) continue;
                    float lift = i == activeIdx ? (0.16f + Mathf.Sin(_animClock * 4f) * 0.06f) : 0f;
                    c.localPosition = _fortVisual.CrystalRestPositions[i] + new Vector3(0f, lift, 0f);
                }
            }
        }

        private void ApplyFortDoors(FortVisual fv, float openAmount)
        {
            if (_painted && _paintedField != null)
            {
                if (openAmount >= 1f)
                {
                    // The painted field bakes the intact doors into the background.
                    // Keep its existing broken-door overlays visible after capture.
                    _paintedField.SetGateDamage(0, 2);
                    _paintedField.SetGateDamage(1, 2);
                }
                else if (openAmount <= 0f && (fv == null || !fv.DoorsOpening))
                {
                    _paintedField.SetGateDamage(0, 0);
                    _paintedField.SetGateDamage(1, 0);
                }
                return;
            }
            if (fv != null && fv.UsesIms3d)
            {
                return;
            }
            if (openAmount >= 1f)
            {
                for (int side = 0; side < 2; side++)
                {
                    _cracks[side].SetActive(false);
                    _broken[side].SetActive(false);
                }
            }
            float eased = openAmount * openAmount * (3f - 2f * openAmount);
            if (fv.DoorLeft != null)
            {
                fv.DoorLeft.gameObject.SetActive(openAmount < 1f && !_broken[0].activeSelf);
                fv.DoorLeft.localRotation = fv.DoorLeftRestRot * Quaternion.Euler(0f, 78f * eased, 0f);
            }
            if (fv.DoorRight != null)
            {
                fv.DoorRight.gameObject.SetActive(openAmount < 1f && !_broken[1].activeSelf);
                fv.DoorRight.localRotation = fv.DoorRightRestRot * Quaternion.Euler(0f, -78f * eased, 0f);
            }
        }

        private void TickProjectiles(float dt)
        {
            for (int i = 0; i < MaxProjectiles; i++)
            {
                ActiveProjectile p = _projectiles[i];
                if (p.Active && !p.PlaybackDriven) AdvanceShot(p, dt);
            }
        }

        internal bool AdvanceShot(ActiveProjectile p, float dt)
        {
            p.Elapsed += dt;
            float t = Mathf.Clamp01(p.Elapsed / p.Duration);
            Vector3 prev = p.Root.transform.position;
            Vector3 pos = Vector3.Lerp(p.Start, p.End, t);
            pos.y += Mathf.Sin(t * Mathf.PI) * p.ArcHeight;
            Vector3 dir = pos - prev;
            if (dir.sqrMagnitude > 0.0001f)
            {
                p.Root.transform.rotation = Quaternion.LookRotation(dir.normalized);
            }
            p.Root.transform.position = pos;

            GetProjectileFx(p.Kind, out Color core, out Color shape, out _);
            bool arrow = p.Kind == ProjectileKind.Arrow;
            if (!arrow)
            {
                _fx.UpdateFollowed(p.CoreFxIndex, pos, 1.92f, core, 0f, true);
                _fx.UpdateFollowed(p.ShapeFxIndex, pos, 1.32f, shape, p.Elapsed * 320f, true);
            }
            // Atlas tip is +Y. Offset in the billboard plane so depth never pushes the tip ahead.
            Vector3 forward = p.Root.transform.forward;
            float x = Vector3.Dot(forward, _camera.transform.right);
            float y = Vector3.Dot(forward, _camera.transform.up);
            float angle = Mathf.Atan2(-x, y) * Mathf.Rad2Deg;
            Vector3 heading = (_camera.transform.right * x + _camera.transform.up * y).normalized;
            float length = Mathf.Min(1.48f, Mathf.Abs(Vector3.Dot(pos - p.Start, heading)));
            _fx.UpdateFollowed(p.TrailIndex, pos - heading * (length * 0.5f), length,
                arrow ? GroveMain : shape, angle, true);
            if (t < 1f) return false;
            ReleaseProjectileFx(p);
            p.Active = false;
            p.Root.SetActive(false);
            return true;
        }

        private void ReleaseProjectileFx(ActiveProjectile p)
        {
            if (_fx == null || p == null)
            {
                return;
            }
            if (p.TrailIndex >= 0)
            {
                _fx.Release(p.TrailIndex);
                p.TrailIndex = -1;
            }
            if (p.CoreFxIndex >= 0)
            {
                _fx.Release(p.CoreFxIndex);
                p.CoreFxIndex = -1;
            }
            if (p.ShapeFxIndex >= 0)
            {
                _fx.Release(p.ShapeFxIndex);
                p.ShapeFxIndex = -1;
            }
            if (p.Renderer != null)
            {
                p.Renderer.enabled = true;
            }
        }

        private void ReleaseVictoryFx()
        {
            _victoryActive = false;
            _pendingHops.Clear();
            if (_fx == null)
            {
                return;
            }
            if (_victoryGlowIndex >= 0)
            {
                _fx.Release(_victoryGlowIndex);
                _victoryGlowIndex = -1;
            }
            _freezeTimer = 0f;
            if (_emblem != null)
            {
                _emblem.position = _emblemStart;
                _emblem.rotation = _emblemRotation;
                _emblem = null;
            }
        }

        private void TickVictorySequence(float dt, bool reducedMotion)
        {
            if (reducedMotion)
            {
                if (_fortVisual.UsesIms3d)
                {
                    PlayIms3dFortBreak(3, true);
                    SetCapturedFlagVisible(_fortVisual, true);
                    _victoryActive = false;
                    return;
                }
                _fortVisual.DoorsOpening = true;
                _fortVisual.DoorOpenAmount = 1f;
                ApplyFortDoors(_fortVisual, 1f);
                if (_victoryGlowIndex < 0) BreakDoors(true);
                DropEmblem(1f);
                SetCapturedFlagVisible(_fortVisual, true);
                _victoryActive = false;
                return;
            }
            if (_fortVisual.UsesIms3d)
            {
                _victoryClock += dt;
                float flagFlipTime = VictoryFlagFlipSeconds;
                Ims3dClip break3;
                if (_fortVisual.Ims3dInstance != null && _fortVisual.Ims3dInstance.Model.TryGetClip("Break3", out break3))
                {
                    flagFlipTime = Mathf.Max(VictoryFlagFlipSeconds, break3.Duration);
                }
                if (!_victoryFlagFlipped && _victoryClock >= flagFlipTime)
                {
                    _victoryFlagFlipped = true;
                    _fortVisual.DoorOpenAmount = 1f;
                    SetCapturedFlagVisible(_fortVisual, true);
                    Vector3 fortPos = GetFortPosition();
                    for (int i = 0; i < 20; i++)
                    {
                        float side = (i % 2 == 0) ? -1.45f : 1.45f;
                        Color paperCol = (i % 3 == 0) ? PaperTeal : (i % 3 == 1 ? PaperLinen : GoldColor);
                        _fx.Emit(new FxParticle
                        {
                            Position = fortPos + new Vector3(side + UnityEngine.Random.Range(-0.4f, 0.4f), 2.9f, -0.4f),
                            Velocity = new Vector3(UnityEngine.Random.Range(-2.4f, 2.4f), UnityEngine.Random.Range(1.8f, 3.8f), -UnityEngine.Random.Range(0.4f, 1.8f)),
                            Gravity = 2.2f,
                            Drag = 1.4f,
                            Angle = UnityEngine.Random.Range(0f, 360f),
                            Spin = UnityEngine.Random.Range(-320f, 320f),
                            StartSize = UnityEngine.Random.Range(0.24f, 0.36f),
                            EndSize = 0.22f,
                            Aspect = 0.65f,
                            StartColor = paperCol,
                            EndColor = new Color(paperCol.r, paperCol.g, paperCol.b, 0f),
                            Cell = FxLayer.CellPaper,
                            Additive = 0f,
                            Curve = FxCurve.HoldFade,
                            Life = UnityEngine.Random.Range(1.20f, 1.60f)
                        });
                    }
                }
                for (int i = _pendingHops.Count - 1; i >= 0; i--)
                {
                    PendingHop h = _pendingHops[i];
                    h.Delay -= dt;
                    if (h.Delay <= 0f)
                    {
                        _pendingHops.RemoveAt(i);
                        TriggerUnitHop(h.UnitId, false);
                    }
                    else
                    {
                        _pendingHops[i] = h;
                    }
                }
                return;
            }
            if (_victoryClock == 0f) TriggerCameraShake(0.16f, 0.25f);
            _victoryClock += dt;
            if (_victoryClock >= 0.25f)
            {
                _fortVisual.DoorsOpening = true;
                DropEmblem(_victoryClock - 0.25f);
            }

            // After 0.55 s flip the flag and burst 20 paper confetti pieces.
            if (!_victoryFlagFlipped && _victoryClock >= VictoryFlagFlipSeconds)
            {
                _victoryFlagFlipped = true;
                SetCapturedFlagVisible(_fortVisual, true);
                if (_fortVisual != null && _fortVisual.FlagRenderers != null)
                {
                    ToyMaterialLibrary.ApplyBlockToMany(_fortVisual.FlagRenderers, CapturedFlagTint, 0.12f, 0f);
                }
                Vector3 fortPos = GetFortPosition();
                for (int i = 0; i < 20; i++)
                {
                    float side = (i % 2 == 0) ? -1.45f : 1.45f;
                    Color paperCol = (i % 3 == 0) ? PaperTeal : (i % 3 == 1 ? PaperLinen : GoldColor);
                    _fx.Emit(new FxParticle
                    {
                        Position = fortPos + new Vector3(side + UnityEngine.Random.Range(-0.4f, 0.4f), 2.9f, -0.4f),
                        Velocity = new Vector3(UnityEngine.Random.Range(-2.4f, 2.4f), UnityEngine.Random.Range(1.8f, 3.8f), -UnityEngine.Random.Range(0.4f, 1.8f)),
                        Gravity = 2.2f,
                        Drag = 1.4f,
                        Angle = UnityEngine.Random.Range(0f, 360f),
                        Spin = UnityEngine.Random.Range(-320f, 320f),
                        StartSize = UnityEngine.Random.Range(0.24f, 0.36f),
                        EndSize = 0.22f,
                        Aspect = 0.65f,
                        StartColor = paperCol,
                        EndColor = new Color(paperCol.r, paperCol.g, paperCol.b, 0f),
                        Cell = FxLayer.CellPaper,
                        Additive = 0f,
                        Curve = FxCurve.HoldFade,
                        Life = UnityEngine.Random.Range(1.20f, 1.60f)
                    });
                }
            }

            // Staggered double hops for surviving troops.
            for (int i = _pendingHops.Count - 1; i >= 0; i--)
            {
                PendingHop h = _pendingHops[i];
                h.Delay -= dt;
                if (h.Delay <= 0f)
                {
                    _pendingHops.RemoveAt(i);
                    TriggerUnitHop(h.UnitId, false);
                }
                else
                {
                    _pendingHops[i] = h;
                }
            }
        }

        private void InitPollenSeeds()
        {
            _pollenBase[0] = new Vector3(-2.1f, 0.9f, -1.6f);
            _pollenBase[1] = new Vector3(1.8f, 1.2f, 0.6f);
            _pollenBase[2] = new Vector3(-0.6f, 1.4f, 2.1f);
            _pollenBase[3] = new Vector3(2.4f, 0.8f, -2.5f);
            _pollenBase[4] = new Vector3(-2.6f, 1.1f, 1.2f);
            for (int i = 0; i < 5; i++)
            {
                _pollenPhase[i] = i * 1.4f;
                _pollenSpeed[i] = 0.45f + (i % 3) * 0.14f;
            }
        }

        private void TickIdleLife(float dt, bool reducedMotion)
        {
            if (_fx == null)
            {
                return;
            }
            if (reducedMotion)
            {
                if (_idleCreated)
                {
                    _fx.SetIdleActive(false);
                    _idleCreated = false;
                }
                return;
            }

            if (!_idleCreated)
            {
                _idleCreated = true;
                if (_hasBraziers)
                {
                    _brazierGlowL = _fx.Emit(new FxParticle
                    {
                        Position = _brazierPosL,
                        StartSize = 0.95f,
                        EndSize = 0.95f,
                        StartColor = EmberMain,
                        EndColor = EmberMain,
                        Cell = FxLayer.CellGlow,
                        Additive = 1f,
                        Idle = true,
                        Life = 999f
                    });
                    _brazierGlowR = _fx.Emit(new FxParticle
                    {
                        Position = _brazierPosR,
                        StartSize = 0.95f,
                        EndSize = 0.95f,
                        StartColor = EmberMain,
                        EndColor = EmberMain,
                        Cell = FxLayer.CellGlow,
                        Additive = 1f,
                        Idle = true,
                        Life = 999f
                    });
                    _brazierTipL = _fx.Emit(new FxParticle
                    {
                        Position = _brazierPosL + Vector3.up * 0.12f,
                        StartSize = 0.48f,
                        EndSize = 0.48f,
                        StartColor = EmberHot,
                        EndColor = EmberHot,
                        Cell = FxLayer.CellFlame,
                        Additive = 1f,
                        Idle = true,
                        Life = 999f
                    });
                    _brazierTipR = _fx.Emit(new FxParticle
                    {
                        Position = _brazierPosR + Vector3.up * 0.12f,
                        StartSize = 0.48f,
                        EndSize = 0.48f,
                        StartColor = EmberHot,
                        EndColor = EmberHot,
                        Cell = FxLayer.CellFlame,
                        Additive = 1f,
                        Idle = true,
                        Life = 999f
                    });
                }
                for (int i = 0; i < 5; i++)
                {
                    _pollenIndices[i] = _fx.Emit(new FxParticle
                    {
                        Position = _pollenBase[i],
                        StartSize = 0.13f,
                        EndSize = 0.13f,
                        StartColor = PollenColor,
                        EndColor = PollenColor,
                        Cell = FxLayer.CellGlow,
                        Additive = 0.9f,
                        Idle = true,
                        Life = 999f
                    });
                }
            }

            if (_hasBraziers)
            {
                float fL = 0.85f + 0.18f * Mathf.Sin(_animClock * 11.3f) + 0.08f * Mathf.Sin(_animClock * 23.1f);
                float fR = 0.85f + 0.18f * Mathf.Sin(_animClock * 10.7f + 2.1f) + 0.08f * Mathf.Sin(_animClock * 19.7f);
                _fx.UpdateFollowed(_brazierGlowL, _brazierPosL, 0.92f * fL, new Color(EmberMain.r, EmberMain.g, EmberMain.b, 0.62f * fL), 0f, true);
                _fx.UpdateFollowed(_brazierGlowR, _brazierPosR, 0.92f * fR, new Color(EmberMain.r, EmberMain.g, EmberMain.b, 0.62f * fR), 0f, true);
                _fx.UpdateFollowed(_brazierTipL, _brazierPosL + Vector3.up * (0.10f + 0.04f * fL), 0.46f * fL, new Color(EmberHot.r, EmberHot.g, EmberHot.b, 0.82f), Mathf.Sin(_animClock * 8.4f) * 8f, true);
                _fx.UpdateFollowed(_brazierTipR, _brazierPosR + Vector3.up * (0.10f + 0.04f * fR), 0.46f * fR, new Color(EmberHot.r, EmberHot.g, EmberHot.b, 0.82f), Mathf.Sin(_animClock * 7.9f + 1.5f) * 8f, true);
            }

            for (int i = 0; i < 5; i++)
            {
                float t = _animClock * _pollenSpeed[i] + _pollenPhase[i];
                Vector3 pos = _pollenBase[i] + new Vector3(Mathf.Sin(t * 0.7f) * 0.8f, Mathf.Sin(t * 1.1f) * 0.25f, Mathf.Cos(t * 0.5f) * 0.6f);
                float a = 0.28f + 0.22f * Mathf.Sin(t * 1.4f);
                _fx.UpdateFollowed(_pollenIndices[i], pos, 0.14f, new Color(PollenColor.r, PollenColor.g, PollenColor.b, a), 0f, true);
            }
        }

        private void EmitGlow(Vector3 pos, float startSize, float endSize, float life, Color color, float delay, float additive)
        {
            _fx.Emit(new FxParticle
            {
                Position = pos,
                StartSize = startSize,
                EndSize = endSize,
                StartColor = color,
                EndColor = new Color(color.r, color.g, color.b, 0f),
                Cell = FxLayer.CellGlow,
                Additive = additive,
                Delay = delay,
                Life = life
            });
        }

        private void SpawnRisingLeaves(Vector3 origin, int count, bool reducedMotion)
        {
            if (reducedMotion || count <= 0)
            {
                return;
            }
            for (int i = 0; i < count; i++)
            {
                float a = (i / (float)count) * Mathf.PI * 2f;
                Color c = (i % 2 == 0) ? GroveMain : GroveHot;
                _fx.Emit(new FxParticle
                {
                    Position = origin + new Vector3(Mathf.Cos(a) * 0.35f, i * 0.06f, Mathf.Sin(a) * 0.35f),
                    Velocity = new Vector3(Mathf.Cos(a) * 0.32f, UnityEngine.Random.Range(1.1f, 1.7f), Mathf.Sin(a) * 0.32f),
                    Gravity = -0.2f,
                    Drag = 0.6f,
                    Angle = UnityEngine.Random.Range(0f, 360f),
                    Spin = UnityEngine.Random.Range(-110f, 110f),
                    StartSize = 0.34f,
                    EndSize = 0.18f,
                    StartColor = c,
                    EndColor = new Color(c.r, c.g, c.b, 0f),
                    Cell = FxLayer.CellLeaf,
                    Additive = 0.2f,
                    Curve = FxCurve.FadeInOut,
                    Life = UnityEngine.Random.Range(0.65f, 0.85f)
                });
            }
        }

        private static float GetUnitBaseYaw(TeamSide side)
        {
            return side == TeamSide.Player ? PlayerBaseYaw : 180f;
        }

        private static void GetFactionFx(Faction faction, out Color main, out Color hot, out int cell)
        {
            switch (faction)
            {
                case Faction.Grove:
                    main = GroveMain;
                    hot = GroveHot;
                    cell = FxLayer.CellLeaf;
                    break;
                case Faction.Frost:
                    main = FrostMain;
                    hot = FrostHot;
                    cell = FxLayer.CellIce;
                    break;
                default:
                    main = EmberMain;
                    hot = EmberHot;
                    cell = FxLayer.CellFlame;
                    break;
            }
        }

        private static void GetProjectileFx(ProjectileKind kind, out Color core, out Color shape, out int shapeCell)
        {
            switch (kind)
            {
                case ProjectileKind.OrbFrost:
                    core = FrostHot;
                    shape = FrostMain;
                    shapeCell = FxLayer.CellIce;
                    break;
                case ProjectileKind.OrbGold:
                    core = EmberHot;
                    shape = GoldColor;
                    shapeCell = FxLayer.CellFourStar;
                    break;
                default:
                    core = EmberHot;
                    shape = EmberMain;
                    shapeCell = FxLayer.CellFlame;
                    break;
            }
        }

        private void TickParticles(float dt)
        {
            for (int i = 0; i < MaxModelParticles; i++)
            {
                ActiveParticle p = _particles[i];
                if (!p.Active)
                {
                    continue;
                }
                p.Elapsed += dt;
                if (p.Elapsed >= p.Duration)
                {
                    p.Active = false;
                    p.Root.SetActive(false);
                    _aliveParticles = Mathf.Max(0, _aliveParticles - 1);
                    continue;
                }
                float t = p.Elapsed / p.Duration;
                p.Velocity.y -= p.Gravity * dt;
                p.Position += p.Velocity * dt;
                p.Root.transform.position = p.Position;
                p.Root.transform.localScale = Vector3.one * (p.StartScale * (1f - t * t));
            }
        }

        public void Dispose()
        {
            if (_paintedField != null)
            {
                _paintedField.Dispose();
            }
            if (_ims3dSkyTex != null)
            {
                UnityEngine.Object.DestroyImmediate(_ims3dSkyTex);
                _ims3dSkyTex = null;
            }
            if (_ims3dSkyMat != null)
            {
                UnityEngine.Object.DestroyImmediate(_ims3dSkyMat);
                _ims3dSkyMat = null;
            }
            if (_ims3dHighlightMat != null)
            {
                UnityEngine.Object.DestroyImmediate(_ims3dHighlightMat);
                _ims3dHighlightMat = null;
            }
            if (_ims3dHighlightRingMesh != null)
            {
                UnityEngine.Object.DestroyImmediate(_ims3dHighlightRingMesh);
                _ims3dHighlightRingMesh = null;
            }
            if (_fx != null)
            {
                _fx.Dispose();
            }
            if (_root != null)
            {
                UnityEngine.Object.Destroy(_root);
            }
        }

        private UnitVisual RentUnit(string modelKey, UnitDef unit, int tier, TeamSide side)
        {
            List<UnitVisual> list;
            if (_unitPoolByKey.TryGetValue(modelKey, out list) && list.Count > 0)
            {
                int last = list.Count - 1;
                UnitVisual v = list[last];
                list.RemoveAt(last);
                _unitFactory.Configure(v, unit, tier, side);
                return v;
            }
            return _unitFactory.Create(_playfieldGroup.transform, unit, tier, side);
        }

        private void ReturnUnitToPool(UnitVisual v)
        {
            if (v == null)
            {
                return;
            }
            v.ResetTransientAnimations();
            v.Root.SetActive(false);
            string key = string.IsNullOrEmpty(v.ModelKey) ? "__grey__" : v.ModelKey;
            List<UnitVisual> list;
            if (!_unitPoolByKey.TryGetValue(key, out list))
            {
                list = new List<UnitVisual>(4);
                _unitPoolByKey[key] = list;
            }
            list.Add(v);
        }

        private ActiveParticle GetFreeParticle()
        {
            if (_aliveParticles >= MaxModelParticles)
            {
                return null;
            }
            for (int i = 0; i < MaxModelParticles; i++)
            {
                if (!_particles[i].Active)
                {
                    return _particles[i];
                }
            }
            return null;
        }

        private static Mesh GetProjectileMesh(ProjectileKind kind)
        {
            switch (kind)
            {
                case ProjectileKind.Arrow: return ToyMaterialLibrary.ArrowMesh;
                case ProjectileKind.OrbFrost: return ToyMaterialLibrary.OrbFrostMesh;
                case ProjectileKind.OrbGold: return ToyMaterialLibrary.OrbGoldMesh;
                default: return ToyMaterialLibrary.OrbEmberMesh;
            }
        }

        private static Mesh GetParticleMesh(ParticleKind kind)
        {
            switch (kind)
            {
                case ParticleKind.Leaf: return ToyMaterialLibrary.LeafMesh;
                case ParticleKind.IceChip: return ToyMaterialLibrary.IceChipMesh;
                case ParticleKind.Dust: return ToyMaterialLibrary.DustMesh;
                default: return ToyMaterialLibrary.SparkMesh;
            }
        }

        private void BuildIms3dFieldAndTiles()
        {
            if (_ims3dFieldModel == null)
            {
                return;
            }
            Ims3dMeshData md;
            if (_ims3dFieldModel.TryGetMesh("TilePlayer", out md) && !string.IsNullOrEmpty(md.TextureName))
            {
                _ims3dPlayerTileTex = md.TextureName;
            }
            if (_ims3dFieldModel.TryGetMesh("TileReserve", out md) && !string.IsNullOrEmpty(md.TextureName))
            {
                _ims3dReserveTileTex = md.TextureName;
            }

            _ims3dFieldScene = _ims3dFieldModel.CreateStaticMeshInstance(_playfieldGroup.transform, "Scene", "FieldScene", castShadows: true);
            if (_ims3dFieldScene != null)
            {
                _ims3dFieldScene.transform.localPosition = Vector3.zero;
                _ims3dFieldScene.transform.localRotation = Quaternion.identity;
                _ims3dFieldScene.transform.localScale = Vector3.one;
            }

            Shader ringShader = Shader.Find("Sprites/Default");
            _ims3dHighlightMat = new Material(ringShader);
            _ims3dHighlightMat.name = "IMS_TileHighlight_Shared";
            _ims3dHighlightMat.hideFlags = HideFlags.HideAndDontSave;
            _ims3dHighlightRingMesh = BuildRoundedRectRingMesh(CellTileWidth + 0.04f, CellTileDepth + 0.04f, 0.085f, 0.14f);

            for (int s = 0; s < BoardGeometry.BoardSlotCount; s++)
            {
                Vector3 pos = GetEnemySlotPosition(s);
                GameObject tileGo = SpawnIms3dTile("TileEnemy", "EnemyCell_" + s, pos, _ims3dFieldModel);
                _enemyTileRenderers[s] = tileGo.GetComponentsInChildren<Renderer>(true);
            }

            for (int s = 0; s < BoardGeometry.BoardSlotCount; s++)
            {
                CellRef c = CellRef.Board(s);
                Vector3 pos = GetPlayerCellPosition(c);
                GameObject tileGo = SpawnIms3dTile("TilePlayer", "PlayerCell_" + s, pos, _ims3dFieldModel);
                _playerTileRenderers[c] = tileGo.GetComponentsInChildren<Renderer>(true);
                _playerOpenTileGos[c] = tileGo;
                CreateIms3dHighlightRing(c, pos);
            }

            for (int r = 0; r < BoardGeometry.ReserveSlotCount; r++)
            {
                CellRef c = CellRef.Reserve(r);
                Vector3 pos = GetPlayerCellPosition(c);
                GameObject tileGo = SpawnIms3dTile("TileReserve", "ReserveCell_" + r, pos, _ims3dFieldModel);
                _playerTileRenderers[c] = tileGo.GetComponentsInChildren<Renderer>(true);
                _playerOpenTileGos[c] = tileGo;
                CreateIms3dHighlightRing(c, pos);
            }
        }

        private GameObject SpawnIms3dTile(string meshName, string goName, Vector3 topPos, Ims3dModel fieldModel)
        {
            GameObject tileGo = fieldModel.CreateStaticMeshInstance(_playfieldGroup.transform, meshName, goName, castShadows: false);
            if (tileGo != null)
            {
                // Tile meshes have top at Y = 0.06 in model space, so place root at Y = 0.
                tileGo.transform.position = new Vector3(topPos.x, 0f, topPos.z);
                tileGo.transform.rotation = Quaternion.identity;
                tileGo.transform.localScale = Vector3.one;
                return tileGo;
            }
            GameObject fallback = GameObject.CreatePrimitive(PrimitiveType.Cube);
            fallback.name = goName;
            UnityEngine.Object.Destroy(fallback.GetComponent<Collider>());
            fallback.transform.SetParent(_playfieldGroup.transform, false);
            fallback.transform.position = new Vector3(topPos.x, Ims3dTileTopY - 0.05f, topPos.z);
            fallback.transform.localScale = new Vector3(CellTileWidth, 0.10f, CellTileDepth);
            fallback.GetComponent<Renderer>().sharedMaterial = GreyMaterialFactory.GetLit(0.72f);
            return fallback;
        }

        private void CreateIms3dHighlightRing(CellRef cell, Vector3 topPos)
        {
            var ringGo = new GameObject("Highlight_" + cell.Kind + "_" + cell.Index);
            ringGo.transform.SetParent(_playfieldGroup.transform, false);
            ringGo.transform.position = new Vector3(topPos.x, Ims3dTileTopY + 0.018f, topPos.z);
            ringGo.transform.rotation = Quaternion.identity;
            ringGo.transform.localScale = Vector3.one;

            MeshFilter mf = ringGo.AddComponent<MeshFilter>();
            mf.sharedMesh = _ims3dHighlightRingMesh;
            MeshRenderer mr = ringGo.AddComponent<MeshRenderer>();
            mr.sharedMaterial = _ims3dHighlightMat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.lightProbeUsage = LightProbeUsage.Off;
            mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
            ringGo.SetActive(false);

            _ims3dHighlightRings[cell] = ringGo;
            _ims3dHighlightRends[cell] = mr;
        }

        private static Mesh BuildRoundedRectRingMesh(float width, float depth, float thickness, float radius)
        {
            const int cornerSteps = 4;
            int ringCount = (cornerSteps + 1) * 4;
            var outer = new Vector2[ringCount];
            var inner = new Vector2[ringCount];
            float hw = width * 0.5f;
            float hd = depth * 0.5f;
            float r = Mathf.Min(radius, Mathf.Min(hw, hd) - 0.02f);
            float ihw = Mathf.Max(0.05f, hw - thickness);
            float ihd = Mathf.Max(0.05f, hd - thickness);
            float ir = Mathf.Max(0.02f, r - thickness * 0.6f);

            float[] cx = { hw - r, -(hw - r), -(hw - r), hw - r };
            float[] cz = { hd - r, hd - r, -(hd - r), -(hd - r) };
            float[] icx = { ihw - ir, -(ihw - ir), -(ihw - ir), ihw - ir };
            float[] icz = { ihd - ir, ihd - ir, -(ihd - ir), -(ihd - ir) };

            int idx = 0;
            for (int c = 0; c < 4; c++)
            {
                float a0 = c * (Mathf.PI * 0.5f);
                for (int s = 0; s <= cornerSteps; s++)
                {
                    float a = a0 + (s / (float)cornerSteps) * (Mathf.PI * 0.5f);
                    float ca = Mathf.Cos(a);
                    float sa = Mathf.Sin(a);
                    outer[idx] = new Vector2(cx[c] + ca * r, cz[c] + sa * r);
                    inner[idx] = new Vector2(icx[c] + ca * ir, icz[c] + sa * ir);
                    idx++;
                }
            }

            var verts = new Vector3[ringCount * 2];
            var tris = new int[ringCount * 6];
            for (int i = 0; i < ringCount; i++)
            {
                verts[i * 2] = new Vector3(outer[i].x, 0f, outer[i].y);
                verts[i * 2 + 1] = new Vector3(inner[i].x, 0f, inner[i].y);
                int next = (i + 1) % ringCount;
                int t = i * 6;
                int o0 = i * 2;
                int i0 = o0 + 1;
                int o1 = next * 2;
                int i1 = o1 + 1;
                tris[t] = o0; tris[t + 1] = i0; tris[t + 2] = o1;
                tris[t + 3] = i0; tris[t + 4] = i1; tris[t + 5] = o1;
            }

            var mesh = new Mesh { name = "IMS_TileHighlightRing" };
            mesh.hideFlags = HideFlags.HideAndDontSave;
            mesh.vertices = verts;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            mesh.UploadMeshData(true);
            return mesh;
        }

        private void BuildIms3dSkyBackdrop()
        {
            const int texW = 256;
            const int texH = 128;
            _ims3dSkyTex = new Texture2D(texW, texH, TextureFormat.RGBA32, false, false);
            _ims3dSkyTex.name = "IMS_SkyGradient_Tex";
            _ims3dSkyTex.hideFlags = HideFlags.HideAndDontSave;
            _ims3dSkyTex.wrapMode = TextureWrapMode.Clamp;
            _ims3dSkyTex.filterMode = FilterMode.Bilinear;

            var pixels = new Color32[texW * texH];
            for (int x = 0; x < texW; x++)
            {
                for (int y = 0; y < texH; y++)
                {
                    float v = y / (float)(texH - 1);
                    Color col;
                    if (v < 0.72f)
                    {
                        // Grass fill prevents any cream strip if a tall viewport peeks past the southern field edge.
                        col = Ims3dMeadowFillColor;
                    }
                    else if (v < 0.90f)
                    {
                        col = Color.Lerp(Ims3dSkyHorizonColor, Ims3dSkyMidColor, (v - 0.72f) / 0.18f);
                    }
                    else
                    {
                        col = Color.Lerp(Ims3dSkyMidColor, Ims3dSkyTopColor, (v - 0.90f) / 0.10f);
                    }
                    pixels[y * texW + x] = (Color32)col;
                }
            }
            _ims3dSkyTex.SetPixels32(pixels);
            _ims3dSkyTex.Apply(false, true);

            Shader skyShader = Shader.Find("Universal Render Pipeline/Unlit");
            if (skyShader == null)
            {
                skyShader = Shader.Find("Sprites/Default");
            }
            _ims3dSkyMat = new Material(skyShader);
            _ims3dSkyMat.name = "IMS_SkyGradient_Mat";
            _ims3dSkyMat.hideFlags = HideFlags.HideAndDontSave;
            _ims3dSkyMat.renderQueue = (int)RenderQueue.Background;
            if (_ims3dSkyMat.HasProperty("_ZWrite"))
            {
                _ims3dSkyMat.SetInt("_ZWrite", 0);
            }
            if (_ims3dSkyMat.HasProperty(SkyBaseMapId))
            {
                _ims3dSkyMat.SetTexture(SkyBaseMapId, _ims3dSkyTex);
            }
            _ims3dSkyMat.mainTexture = _ims3dSkyTex;

            _ims3dSkyGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            _ims3dSkyGo.name = "Ims3dSkyGradient";
            UnityEngine.Object.Destroy(_ims3dSkyGo.GetComponent<Collider>());
            _ims3dSkyGo.transform.SetParent(_camera.transform, false);
            _ims3dSkyGo.transform.localPosition = new Vector3(0f, 0f, 80f);
            _ims3dSkyGo.transform.localRotation = Quaternion.identity;
            float safeAspect = _lastAspect > 0f ? _lastAspect : 0.46f;
            float skyH = _camera.orthographicSize * 2.04f;
            _ims3dSkyGo.transform.localScale = new Vector3(skyH * safeAspect * 1.15f, skyH, 1f);

            Renderer skyRend = _ims3dSkyGo.GetComponent<Renderer>();
            skyRend.sharedMaterial = _ims3dSkyMat;
            skyRend.shadowCastingMode = ShadowCastingMode.Off;
            skyRend.receiveShadows = false;
            skyRend.lightProbeUsage = LightProbeUsage.Off;
            skyRend.reflectionProbeUsage = ReflectionProbeUsage.Off;
            _camera.backgroundColor = Ims3dSkyTopColor;
        }

        private void BuildGroundAndTiles()
        {
            GameObject cellAPrefab = Resources.Load<GameObject>("Models/IMS_Env_GroundCell_A");
            GameObject cellBPrefab = Resources.Load<GameObject>("Models/IMS_Env_GroundCell_B");
            GameObject cellCPrefab = Resources.Load<GameObject>("Models/IMS_Env_GroundCell_C");
            GameObject cellDPrefab = Resources.Load<GameObject>("Models/IMS_Env_GroundCell_D");
            GameObject cellEPrefab = Resources.Load<GameObject>("Models/IMS_Env_GroundCell_E");
            GameObject cellFPrefab = Resources.Load<GameObject>("Models/IMS_Env_GroundCell_F");
            GameObject cellLockedPrefab = Resources.Load<GameObject>("Models/IMS_Env_GroundCell_Locked");
            _usesModelCells = cellAPrefab != null && cellBPrefab != null;

            GameObject[] cellVariants = new GameObject[]
            {
                cellAPrefab,
                cellBPrefab,
                cellCPrefab != null ? cellCPrefab : cellAPrefab,
                cellDPrefab != null ? cellDPrefab : cellBPrefab,
                cellEPrefab != null ? cellEPrefab : cellAPrefab,
                cellFPrefab != null ? cellFPrefab : cellBPrefab
            };

            _ground = new BattleGround(_playfieldGroup.transform);
            GameObject bridgePrefab = Resources.Load<GameObject>("Models/IMS_Env_Bridge");
            if (bridgePrefab != null)
            {
                SpawnProp(bridgePrefab, "Bridge", new Vector3(0f, -0.09f, 0f), 0f, 1.0f);
            }

            // Enemy 2x4 board (fixed deterministic variant + slight turn up to 1.5 deg)
            for (int s = 0; s < BoardGeometry.BoardSlotCount; s++)
            {
                Vector3 pos = GetEnemySlotPosition(s);
                int row = BoardGeometry.RowOf(s);
                int col = BoardGeometry.ColOf(s);
                int varIdx = EnemyTileOrder[s];
                float turnDeg = TileTurnDegrees[(s + 2) % TileTurnDegrees.Length];
                Renderer border;
                GameObject tileGo;
                Renderer[] rends = CreateTile("EnemyCell_" + s, pos, cellVariants[varIdx], turnDeg, 0.56f, 0.30f, out border, out tileGo);
                _enemyTileRenderers[s] = rends;
            }

            // Player 2x4 board (mirrored across z = 0 so front rows 0..3 face each other)
            for (int s = 0; s < BoardGeometry.BoardSlotCount; s++)
            {
                CellRef c = CellRef.Board(s);
                Vector3 pos = GetPlayerCellPosition(c);
                int row = BoardGeometry.RowOf(s);
                int col = BoardGeometry.ColOf(s);
                int varIdx = PlayerTileOrder[s];
                float turnDeg = TileTurnDegrees[s % TileTurnDegrees.Length];
                Renderer border;
                GameObject tileGo;
                Renderer[] rends = CreateTile("PlayerCell_" + s, pos, cellVariants[varIdx], turnDeg, 0.74f, 0.45f, out border, out tileGo);
                _playerTileRenderers[c] = rends;
                _playerOpenTileGos[c] = tileGo;
                _playerBorders[c] = border;

                if (_usesModelCells && cellLockedPrefab != null)
                {
                    GameObject lockedGo = UnityEngine.Object.Instantiate(cellLockedPrefab, _playfieldGroup.transform, false);
                    lockedGo.name = "PlayerCellLocked_" + s;
                    lockedGo.transform.position = new Vector3(pos.x, -0.09f, pos.z);
                    lockedGo.transform.rotation = Quaternion.Euler(0f, turnDeg, 0f);
                    lockedGo.transform.localScale = new Vector3(1.30f, 0.65f, 1.26f);
                    SetupStaticPropRenderers(lockedGo, castShadow: false, material: _ground.ClosedTiles);
                    lockedGo.SetActive(false);
                    _playerLockedTileGos[c] = lockedGo;
                }
            }

            // Reserve 2 cells below player board
            for (int r = 0; r < BoardGeometry.ReserveSlotCount; r++)
            {
                CellRef c = CellRef.Reserve(r);
                Vector3 pos = GetPlayerCellPosition(c);
                int varIdx = r == 0 ? 1 : 4;
                float turnDeg = TileTurnDegrees[(8 + r) % TileTurnDegrees.Length];
                Renderer border;
                GameObject tileGo;
                Renderer[] rends = CreateTile("ReserveCell_" + r, pos, cellVariants[varIdx], turnDeg, 0.68f, 0.25f, out border, out tileGo);
                _playerTileRenderers[c] = rends;
                _playerOpenTileGos[c] = tileGo;
                _playerBorders[c] = border;
            }
        }

        private void BuildEnvironmentProps()
        {
            GameObject wallPrefab = Resources.Load<GameObject>("Models/IMS_Env_Wall");
            GameObject pinePrefab = Resources.Load<GameObject>("Models/IMS_Env_PineTree");
            GameObject bushPrefab = Resources.Load<GameObject>("Models/IMS_Env_Bush");
            GameObject rocksPrefab = Resources.Load<GameObject>("Models/IMS_Env_Rocks");
            GameObject brazierPrefab = Resources.Load<GameObject>("Models/IMS_Env_Brazier");
            GameObject bannerPrefab = Resources.Load<GameObject>("Models/IMS_Env_Banner");
            GameObject supplyCartPrefab = Resources.Load<GameObject>("Models/IMS_Env_SupplyCart");
            GameObject supplyCratesPrefab = Resources.Load<GameObject>("Models/IMS_Env_SupplyCrates");
            GameObject tentPegsPrefab = Resources.Load<GameObject>("Models/IMS_Env_TentPegs");

            if (wallPrefab != null)
            {
                SpawnProp(wallPrefab, "Wall_L0", new Vector3(-3.82f, -0.08f, FortZ), 180f, 1.0f);
                SpawnProp(wallPrefab, "Wall_R0", new Vector3(3.82f, -0.08f, FortZ), 180f, 1.0f);
                SpawnProp(wallPrefab, "Wall_L1", new Vector3(-5.82f, -0.08f, FortZ), 180f, 1.0f);
                SpawnProp(wallPrefab, "Wall_R1", new Vector3(5.82f, -0.08f, FortZ), 180f, 1.0f);
                // Only wide screens (tablets) see these.
                SpawnProp(wallPrefab, "Wall_L2", new Vector3(-7.82f, -0.08f, FortZ), 180f, 1.0f);
                SpawnProp(wallPrefab, "Wall_R2", new Vector3(7.82f, -0.08f, FortZ), 180f, 1.0f);
            }

            if (pinePrefab != null)
            {
                // A wood behind the fort and trees that frame the sides; no trunk stands on a cell (cells end at |x| 2.7).
                for (int i = 0; i < WoodSpots.Length; i++)
                {
                    Vector3 w = WoodSpots[i];
                    SpawnProp(pinePrefab, "Pine_" + i, new Vector3(w.x, -0.08f, w.y), i * 67f, w.z, _ground.Foliage);
                }
            }

            if (bannerPrefab != null)
            {
                SpawnProp(bannerPrefab, "Banner_L", new Vector3(-3.42f, -0.08f, 0.0f), 180f, 1.0f);
                SpawnProp(bannerPrefab, "Banner_R", new Vector3(3.42f, -0.08f, 0.0f), 180f, 1.0f);
            }

            if (brazierPrefab != null)
            {
                // Sit beside the gatehouse doorway plinths, well behind enemy rear row.
                _hasBraziers = true;
                _brazierPosL = new Vector3(-1.16f, 0.86f, FortZ - 0.78f);
                _brazierPosR = new Vector3(1.16f, 0.86f, FortZ - 0.78f);
                SpawnProp(brazierPrefab, "Brazier_L", new Vector3(-1.16f, 0.14f, FortZ - 0.78f), 0f, 0.92f);
                SpawnProp(brazierPrefab, "Brazier_R", new Vector3(1.16f, 0.14f, FortZ - 0.78f), 0f, 0.92f);
            }

            for (int i = 0; i < EdgeSpots.Length; i++)
            {
                Vector3 e = EdgeSpots[i];
                bool rock = i % 3 == 2;
                GameObject prefab = rock ? rocksPrefab : bushPrefab;
                if (prefab != null)
                {
                    SpawnProp(prefab, (rock ? "Rocks_" : "Bush_") + i, new Vector3(e.x, -0.08f, e.y), i * 49f, e.z, rock ? _ground.Stone : _ground.Foliage);
                }
            }

            // Low camp foreground props flanking the worn earth road below the reserve bench (outside |x| 2.4).
            if (supplyCartPrefab != null)
            {
                SpawnProp(supplyCartPrefab, "SupplyCart_L", new Vector3(-2.78f, -0.08f, -5.65f), 28f, 0.90f);
            }
            if (supplyCratesPrefab != null)
            {
                SpawnProp(supplyCratesPrefab, "SupplyCrates_R", new Vector3(2.76f, -0.08f, -5.60f), -22f, 0.92f);
            }
            if (tentPegsPrefab != null)
            {
                SpawnProp(tentPegsPrefab, "TentPegs_L", new Vector3(-2.55f, -0.08f, -6.35f), -15f, 1.0f);
                SpawnProp(tentPegsPrefab, "TentPegs_R", new Vector3(2.56f, -0.08f, -6.38f), 165f, 1.0f);
            }
        }

        private void SpawnProp(GameObject prefab, string name, Vector3 pos, float yawDeg, float scale, Material material = null)
        {
            GameObject go = UnityEngine.Object.Instantiate(prefab, _playfieldGroup.transform, false);
            go.name = name;
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);
            go.transform.localScale = Vector3.one * scale;
            SetupStaticPropRenderers(go, castShadow: true, material: material != null ? material : _ground.Stone);
        }

        private static void SetupStaticPropRenderers(GameObject go, bool castShadow, Material material = null)
        {
            Collider[] cols = go.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < cols.Length; i++)
            {
                UnityEngine.Object.Destroy(cols[i]);
            }
            Material sharedMat = material != null ? material : ToyMaterialLibrary.SharedMaterial;
            Renderer[] rends = go.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < rends.Length; i++)
            {
                Renderer r = rends[i];
                r.sharedMaterial = sharedMat;
                r.shadowCastingMode = castShadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
                r.receiveShadows = true;
                r.lightProbeUsage = LightProbeUsage.Off;
                r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            }
        }

        private Renderer[] CreateTile(string name, Vector3 pos, GameObject cellPrefab, float yawDeg, float fillGrey, float borderGrey, out Renderer borderRenderer, out GameObject tileRoot)
        {
            if (cellPrefab != null)
            {
                GameObject tileGo = UnityEngine.Object.Instantiate(cellPrefab, _playfieldGroup.transform, false);
                tileGo.name = name;
                tileGo.transform.position = new Vector3(pos.x, -0.09f, pos.z);
                tileGo.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);
                tileGo.transform.localScale = new Vector3(1.30f, 0.60f, 1.26f);
                SetupStaticPropRenderers(tileGo, castShadow: false, material: _ground.Tiles);
                borderRenderer = null;
                tileRoot = tileGo;
                return tileGo.GetComponentsInChildren<Renderer>(true);
            }

            GameObject borderGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            borderGo.name = name + "_Border";
            UnityEngine.Object.Destroy(borderGo.GetComponent<Collider>());
            borderGo.transform.SetParent(_playfieldGroup.transform, false);
            borderGo.transform.position = new Vector3(pos.x, -0.05f, pos.z);
            borderGo.transform.localScale = new Vector3(CellTileWidth + 0.08f, 0.06f, CellTileDepth + 0.08f);
            borderRenderer = borderGo.GetComponent<Renderer>();
            borderRenderer.sharedMaterial = GreyMaterialFactory.GetUnlit(borderGrey);

            GameObject fallbackGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            fallbackGo.name = name;
            UnityEngine.Object.Destroy(fallbackGo.GetComponent<Collider>());
            fallbackGo.transform.SetParent(_playfieldGroup.transform, false);
            fallbackGo.transform.position = new Vector3(pos.x, -0.02f, pos.z);
            fallbackGo.transform.localScale = new Vector3(CellTileWidth, 0.06f, CellTileDepth);
            Renderer tileRenderer = fallbackGo.GetComponent<Renderer>();
            tileRenderer.sharedMaterial = GreyMaterialFactory.GetLit(fillGrey);
            tileRoot = fallbackGo;
            return new Renderer[] { tileRenderer };
        }

        private void BuildLinePool(int count)
        {
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("LineFx_" + i);
                go.transform.SetParent(_playfieldGroup.transform, false);
                LineRenderer lr = go.AddComponent<LineRenderer>();
                lr.useWorldSpace = true;
                lr.positionCount = 2;
                lr.shadowCastingMode = ShadowCastingMode.Off;
                lr.receiveShadows = false;
                lr.enabled = false;
                lr.sharedMaterial = GreyMaterialFactory.GetUnlit(0.15f);
                _linePool.Add(new ActiveLineEffect { Renderer = lr });
            }
        }

        private void BuildProjectilePool()
        {
            Material mat = ToyMaterialLibrary.SharedMaterial;
            for (int i = 0; i < MaxProjectiles; i++)
            {
                var go = new GameObject("Projectile_" + i);
                go.transform.SetParent(_playfieldGroup.transform, false);
                go.SetActive(false);
                MeshFilter mf = go.AddComponent<MeshFilter>();
                MeshRenderer mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
                mr.lightProbeUsage = LightProbeUsage.Off;
                mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
                _projectiles[i] = new ActiveProjectile { Root = go, Filter = mf, Renderer = mr };
            }
        }

        private void BuildParticlePool()
        {
            Material mat = ToyMaterialLibrary.SharedMaterial;
            for (int i = 0; i < MaxModelParticles; i++)
            {
                var go = new GameObject("Particle_" + i);
                go.transform.SetParent(_playfieldGroup.transform, false);
                go.SetActive(false);
                MeshFilter mf = go.AddComponent<MeshFilter>();
                MeshRenderer mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
                mr.lightProbeUsage = LightProbeUsage.Off;
                mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
                _particles[i] = new ActiveParticle { Root = go, Filter = mf, Renderer = mr };
            }
        }
    }
}
