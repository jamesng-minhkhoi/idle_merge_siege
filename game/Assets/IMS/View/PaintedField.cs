using IMS.Domain;
using UnityEngine;
using UnityEngine.Rendering;

namespace IMS.View
{
    /// <summary>
    /// Renders the hand-painted battle field picture behind the board, extends sky/grass/sides
    /// seamlessly across phone and tablet ratios, and drives all tile/fort/reserve positions
    /// from one normalised four-corner table per land.
    /// </summary>
    public sealed class PaintedField
    {
        public const float PictureAspect = 1024f / 1536f; // 2:3 portrait
        public const float TopHudLogicalHeight = 56f;
        public const float UnitBaseRowT = 0.93f; // front edge of the base stands near the front edge of the tile
        private const float BackgroundDepth = 80f;
        private const float OverlayLiftY = 0.015f;

        public struct TileQuad
        {
            public Vector2 TL;
            public Vector2 TR;
            public Vector2 BR;
            public Vector2 BL;

            public TileQuad(Vector2 tl, Vector2 tr, Vector2 br, Vector2 bl)
            {
                TL = tl;
                TR = tr;
                BR = br;
                BL = bl;
            }

            public Vector2 BaseAnchor(float t)
            {
                Vector2 topMid = Vector2.Lerp(TL, TR, 0.5f);
                Vector2 botMid = Vector2.Lerp(BL, BR, 0.5f);
                return Vector2.Lerp(topMid, botMid, t);
            }

            public Vector2 Center()
            {
                return (TL + TR + BR + BL) * 0.25f;
            }

            public float WidthAt(float t)
            {
                float topW = TR.x - TL.x;
                float botW = BR.x - BL.x;
                return Mathf.Lerp(topW, botW, t);
            }

            public bool Contains(Vector2 pt)
            {
                float c0 = Cross(TR - TL, pt - TL);
                float c1 = Cross(BR - TR, pt - TR);
                float c2 = Cross(BL - BR, pt - BR);
                float c3 = Cross(TL - BL, pt - BL);
                bool allPos = c0 >= 0f && c1 >= 0f && c2 >= 0f && c3 >= 0f;
                bool allNeg = c0 <= 0f && c1 <= 0f && c2 <= 0f && c3 <= 0f;
                return allPos || allNeg;
            }

            private static float Cross(Vector2 a, Vector2 b)
            {
                return a.x * b.y - a.y * b.x;
            }
        }

        public sealed class LandSpec
        {
            public string PictureName;
            public Color SkyColor;
            public Color GrassColor;
            public Color SideFoliageColor;
            public Color ReservePatchColor;
            // Indices 0..7 = Enemy slots 0..7 (0..3 front/lower red, 4..7 rear/upper red)
            // Indices 8..15 = Player slots 0..7 (0..3 front/upper cream, 4..7 rear/lower cream)
            public TileQuad[] Tiles;
            public Vector2 Reserve0;
            public Vector2 Reserve1;
            public float ReserveRadiusX;
            public float ReserveRadiusY;
            public Vector2 FortAnchor;
            public Vector2 GateCenter;
            public Vector2 LeftSpireSeal;
            public Vector2 RightSpireSeal;
            public Vector2 BrazierLeft;
            public Vector2 BrazierRight;
            public Vector2 FlagLeft;
            public Vector2 FlagRight;
            public Vector2 FortLabelAnchor;
            public float MidDividerY;
        }

        // Measured from game/Assets/Resources/Painted/Ground/field_meadow.png (1024x1536, top-down norm coords).
        private static readonly TileQuad[] MeadowTiles = new TileQuad[]
        {
            // Enemy front row (slots 0..3, lower red row)
            new TileQuad(new Vector2(0.121f, 0.377f), new Vector2(0.299f, 0.377f), new Vector2(0.290f, 0.478f), new Vector2(0.104f, 0.478f)),
            new TileQuad(new Vector2(0.314f, 0.377f), new Vector2(0.492f, 0.377f), new Vector2(0.492f, 0.478f), new Vector2(0.306f, 0.478f)),
            new TileQuad(new Vector2(0.508f, 0.377f), new Vector2(0.686f, 0.377f), new Vector2(0.694f, 0.478f), new Vector2(0.508f, 0.478f)),
            new TileQuad(new Vector2(0.701f, 0.377f), new Vector2(0.879f, 0.377f), new Vector2(0.896f, 0.478f), new Vector2(0.710f, 0.478f)),

            // Enemy rear row (slots 4..7, upper red row)
            new TileQuad(new Vector2(0.138f, 0.278f), new Vector2(0.308f, 0.278f), new Vector2(0.300f, 0.365f), new Vector2(0.123f, 0.365f)),
            new TileQuad(new Vector2(0.322f, 0.278f), new Vector2(0.493f, 0.278f), new Vector2(0.492f, 0.365f), new Vector2(0.315f, 0.365f)),
            new TileQuad(new Vector2(0.507f, 0.278f), new Vector2(0.678f, 0.278f), new Vector2(0.685f, 0.365f), new Vector2(0.508f, 0.365f)),
            new TileQuad(new Vector2(0.692f, 0.278f), new Vector2(0.862f, 0.278f), new Vector2(0.877f, 0.365f), new Vector2(0.700f, 0.365f)),

            // Player front row (slots 0..3, upper cream row)
            new TileQuad(new Vector2(0.129f, 0.595f), new Vector2(0.303f, 0.595f), new Vector2(0.297f, 0.698f), new Vector2(0.118f, 0.698f)),
            new TileQuad(new Vector2(0.318f, 0.595f), new Vector2(0.492f, 0.595f), new Vector2(0.492f, 0.698f), new Vector2(0.313f, 0.698f)),
            new TileQuad(new Vector2(0.508f, 0.595f), new Vector2(0.682f, 0.595f), new Vector2(0.687f, 0.698f), new Vector2(0.508f, 0.698f)),
            new TileQuad(new Vector2(0.697f, 0.595f), new Vector2(0.871f, 0.595f), new Vector2(0.882f, 0.698f), new Vector2(0.703f, 0.698f)),

            // Player rear row (slots 4..7, lower cream row)
            new TileQuad(new Vector2(0.117f, 0.710f), new Vector2(0.296f, 0.710f), new Vector2(0.290f, 0.819f), new Vector2(0.105f, 0.819f)),
            new TileQuad(new Vector2(0.312f, 0.710f), new Vector2(0.492f, 0.710f), new Vector2(0.492f, 0.819f), new Vector2(0.307f, 0.819f)),
            new TileQuad(new Vector2(0.508f, 0.710f), new Vector2(0.688f, 0.710f), new Vector2(0.693f, 0.819f), new Vector2(0.508f, 0.819f)),
            new TileQuad(new Vector2(0.704f, 0.710f), new Vector2(0.883f, 0.710f), new Vector2(0.895f, 0.819f), new Vector2(0.710f, 0.819f)),
        };

        private static readonly LandSpec MeadowSpec = new LandSpec
        {
            PictureName = "field_meadow",
            SkyColor = new Color(0.341f, 0.616f, 0.918f, 1f),
            GrassColor = new Color(0.48f, 0.59f, 0.22f, 1f),
            SideFoliageColor = new Color(0.21f, 0.33f, 0.14f, 1f),
            ReservePatchColor = new Color(0.56f, 0.45f, 0.28f, 0.46f),
            Tiles = MeadowTiles,
            Reserve0 = new Vector2(0.360f, 0.902f),
            Reserve1 = new Vector2(0.640f, 0.902f),
            ReserveRadiusX = 0.090f,
            ReserveRadiusY = 0.048f,
            FortAnchor = new Vector2(0.500f, 0.238f),
            GateCenter = new Vector2(0.500f, 0.180f),
            LeftSpireSeal = new Vector2(0.212f, 0.125f),
            RightSpireSeal = new Vector2(0.788f, 0.125f),
            BrazierLeft = new Vector2(0.285f, 0.195f),
            BrazierRight = new Vector2(0.715f, 0.195f),
            FlagLeft = new Vector2(0.365f, 0.165f),
            FlagRight = new Vector2(0.635f, 0.165f),
            FortLabelAnchor = new Vector2(0.500f, 0.055f),
            MidDividerY = 0.540f
        };

        private static readonly LandSpec[] Lands = new LandSpec[]
        {
            MeadowSpec,
            new LandSpec
            {
                PictureName = "field_autumn",
                SkyColor = new Color(0.56f, 0.68f, 0.82f, 1f),
                GrassColor = new Color(0.56f, 0.46f, 0.20f, 1f),
                SideFoliageColor = new Color(0.28f, 0.20f, 0.10f, 1f),
                ReservePatchColor = new Color(0.50f, 0.36f, 0.22f, 0.48f),
                Tiles = MeadowTiles,
                Reserve0 = MeadowSpec.Reserve0,
                Reserve1 = MeadowSpec.Reserve1,
                ReserveRadiusX = MeadowSpec.ReserveRadiusX,
                ReserveRadiusY = MeadowSpec.ReserveRadiusY,
                FortAnchor = MeadowSpec.FortAnchor,
                GateCenter = MeadowSpec.GateCenter,
                LeftSpireSeal = MeadowSpec.LeftSpireSeal,
                RightSpireSeal = MeadowSpec.RightSpireSeal,
                BrazierLeft = MeadowSpec.BrazierLeft,
                BrazierRight = MeadowSpec.BrazierRight,
                FlagLeft = MeadowSpec.FlagLeft,
                FlagRight = MeadowSpec.FlagRight,
                FortLabelAnchor = MeadowSpec.FortLabelAnchor,
                MidDividerY = MeadowSpec.MidDividerY
            },
            new LandSpec
            {
                PictureName = "field_snow",
                SkyColor = new Color(0.62f, 0.76f, 0.90f, 1f),
                GrassColor = new Color(0.84f, 0.90f, 0.96f, 1f),
                SideFoliageColor = new Color(0.18f, 0.28f, 0.32f, 1f),
                ReservePatchColor = new Color(0.54f, 0.62f, 0.70f, 0.42f),
                Tiles = MeadowTiles,
                Reserve0 = MeadowSpec.Reserve0,
                Reserve1 = MeadowSpec.Reserve1,
                ReserveRadiusX = MeadowSpec.ReserveRadiusX,
                ReserveRadiusY = MeadowSpec.ReserveRadiusY,
                FortAnchor = MeadowSpec.FortAnchor,
                GateCenter = MeadowSpec.GateCenter,
                LeftSpireSeal = MeadowSpec.LeftSpireSeal,
                RightSpireSeal = MeadowSpec.RightSpireSeal,
                BrazierLeft = MeadowSpec.BrazierLeft,
                BrazierRight = MeadowSpec.BrazierRight,
                FlagLeft = MeadowSpec.FlagLeft,
                FlagRight = MeadowSpec.FlagRight,
                FortLabelAnchor = MeadowSpec.FortLabelAnchor,
                MidDividerY = MeadowSpec.MidDividerY
            },
            new LandSpec
            {
                PictureName = "field_ember",
                SkyColor = new Color(0.46f, 0.34f, 0.36f, 1f),
                GrassColor = new Color(0.32f, 0.22f, 0.18f, 1f),
                SideFoliageColor = new Color(0.18f, 0.12f, 0.11f, 1f),
                ReservePatchColor = new Color(0.42f, 0.28f, 0.20f, 0.48f),
                Tiles = MeadowTiles,
                Reserve0 = MeadowSpec.Reserve0,
                Reserve1 = MeadowSpec.Reserve1,
                ReserveRadiusX = MeadowSpec.ReserveRadiusX,
                ReserveRadiusY = MeadowSpec.ReserveRadiusY,
                FortAnchor = MeadowSpec.FortAnchor,
                GateCenter = MeadowSpec.GateCenter,
                LeftSpireSeal = MeadowSpec.LeftSpireSeal,
                RightSpireSeal = MeadowSpec.RightSpireSeal,
                BrazierLeft = MeadowSpec.BrazierLeft,
                BrazierRight = MeadowSpec.BrazierRight,
                FlagLeft = MeadowSpec.FlagLeft,
                FlagRight = MeadowSpec.FlagRight,
                FortLabelAnchor = MeadowSpec.FortLabelAnchor,
                MidDividerY = MeadowSpec.MidDividerY
            }
        };

        private static readonly int MainTexId = Shader.PropertyToID("_MainTex");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int EdgeColorId = Shader.PropertyToID("_EdgeColor");
        private static readonly int SoftnessId = Shader.PropertyToID("_Softness");
        private static readonly int CornerId = Shader.PropertyToID("_Corner");
        private static readonly int ModeId = Shader.PropertyToID("_Mode");

        private static readonly Color ClosedOverlayColor = new Color(0.14f, 0.17f, 0.24f, 0.62f);
        private static readonly Color LegalFillColor = new Color(1.00f, 0.94f, 0.64f, 0.22f);
        private static readonly Color LegalEdgeColor = new Color(1.00f, 0.96f, 0.72f, 0.62f);
        private static readonly Color MatchFillColor = new Color(1.00f, 0.80f, 0.28f, 0.34f);
        private static readonly Color MatchEdgeColor = new Color(1.00f, 0.86f, 0.34f, 0.88f);
        private static readonly Color SelectedFillColor = new Color(1.00f, 0.97f, 0.86f, 0.26f);
        private static readonly Color SelectedEdgeColor = new Color(1.00f, 0.98f, 0.90f, 0.82f);

        private readonly GameObject _root;
        private readonly Camera _camera;
        private readonly Transform _bgGroup;
        private readonly Transform _overlayGroup;
        private readonly Transform _fortOverlayGroup;

        private readonly GameObject _fieldQuadGo;
        private readonly Material _fieldMaterial;
        private readonly GameObject _skyExtGo;
        private readonly Material _skyMaterial;
        private readonly GameObject _skyBlendGo;
        private readonly Material _skyBlendMat;
        private Texture2D _skyGradTex;
        private readonly Texture2D _skyBlendTex;
        private Color _skyTopAvg;
        private readonly GameObject _grassExtGo;
        private readonly Material _grassMaterial;
        private readonly GameObject _leftSideGo;
        private readonly GameObject _rightSideGo;
        private readonly GameObject _leftFadeGo;
        private readonly GameObject _rightFadeGo;
        private readonly Material _sideMaterial;
        private readonly Material _sideFadeLeftMat;
        private readonly Material _sideFadeRightMat;
        private readonly Texture2D _sideFadeTexLeft;
        private readonly Texture2D _sideFadeTexRight;
        private readonly Mesh _unitQuadMesh;
        private readonly Mesh _sideFadeMeshLeft;
        private readonly Mesh _sideFadeMeshRight;

        private readonly Shader _overlayShader;
        private readonly Material _reservePatchMat;
        private readonly GameObject[] _playerOverlayGos = new GameObject[BoardGeometry.BoardSlotCount];
        private readonly Mesh[] _playerOverlayMeshes = new Mesh[BoardGeometry.BoardSlotCount];
        private readonly MeshRenderer[] _playerOverlayRends = new MeshRenderer[BoardGeometry.BoardSlotCount];
        private readonly SpriteRenderer[] _playerLockIcons = new SpriteRenderer[BoardGeometry.BoardSlotCount];
        private readonly CellHighlight[] _playerHighlights = new CellHighlight[BoardGeometry.BoardSlotCount];

        private readonly GameObject[] _reservePatchGos = new GameObject[BoardGeometry.ReserveSlotCount];
        private readonly Mesh[] _reservePatchMeshes = new Mesh[BoardGeometry.ReserveSlotCount];
        private readonly GameObject[] _reserveHighlightGos = new GameObject[BoardGeometry.ReserveSlotCount];
        private readonly Mesh[] _reserveHighlightMeshes = new Mesh[BoardGeometry.ReserveSlotCount];
        private readonly MeshRenderer[] _reserveHighlightRends = new MeshRenderer[BoardGeometry.ReserveSlotCount];
        private readonly CellHighlight[] _reserveHighlights = new CellHighlight[BoardGeometry.ReserveSlotCount];

        // Fort overlays (cracks, broken breach, twin spires, captured banners, preferred-faction glow).
        private readonly GameObject[] _crackGroups = new GameObject[2];
        private readonly GameObject[] _brokenGroups = new GameObject[2];
        private readonly int[] _gateStages = new int[2];
        private readonly GameObject _capturedFlagsGroup;
        private readonly GameObject _preferredGlowGo;
        private readonly MeshRenderer _preferredGlowRend;
        private readonly Material _preferredGlowMat;
        private readonly GameObject _preferredBannerGo;
        private readonly MeshRenderer _preferredBannerRend;
        private readonly GameObject _preferredSideBannerL;
        private readonly GameObject _preferredSideBannerR;
        private readonly MeshRenderer _preferredSideBannerLRend;
        private readonly MeshRenderer _preferredSideBannerRRend;
        private readonly Material _preferredBannerMat;
        private Texture2D _groveBannerTex;
        private Texture2D _frostBannerTex;
        private readonly Material _crackDarkMat;
        private readonly Material _crackWoodMat;
        private readonly Material _bannerIvoryMat;
        private readonly Material _bannerGoldMat;
        private readonly Sprite _lockSprite;
        private readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();

        private Texture2D _loadedTexture;
        private int _requestedLand = -1;
        private LandSpec _activeSpec = MeadowSpec;
        private FortRule _activeRule = FortRule.GATE;
        private bool _fortVisible;
        private bool _capturedVisible;
        private float _fortShakeOffset;

        private float _lastAspect = -1f;
        private float _fieldW;
        private float _fieldH;
        private float _fieldTopCamY;
        private float _fieldCenterCamY;
        private Vector3[] _quadVertsScratch = new Vector3[4];
        private Vector2[] _quadUvScratch = new Vector2[]
        {
            new Vector2(0f, 0f),
            new Vector2(0f, 1f),
            new Vector2(1f, 1f),
            new Vector2(1f, 0f)
        };
        private int[] _quadTrisScratch = new int[] { 0, 1, 2, 0, 2, 3 };

        public LandSpec ActiveSpec { get { return _activeSpec; } }
        public int LandIndex { get { return _requestedLand; } }
        public float FieldWorldWidth { get { return _fieldW; } }
        public float FieldWorldHeight { get { return _fieldH; } }
        public GameObject FieldQuad { get { return _fieldQuadGo; } }
        public GameObject SkyExtension { get { return _skyExtGo; } }
        public GameObject GrassExtension { get { return _grassExtGo; } }
        public GameObject LeftSideExtension { get { return _leftSideGo; } }
        public GameObject RightSideExtension { get { return _rightSideGo; } }

        public PaintedField(Transform parent, Camera camera)
        {
            _camera = camera;
            _root = new GameObject("PaintedFieldRoot");
            _root.transform.SetParent(parent, false);

            _bgGroup = new GameObject("Background").transform;
            _bgGroup.SetParent(_root.transform, false);

            _overlayGroup = new GameObject("TileOverlays").transform;
            _overlayGroup.SetParent(_root.transform, false);

            _fortOverlayGroup = new GameObject("FortOverlays").transform;
            _fortOverlayGroup.SetParent(_root.transform, false);

            Shader fieldShader = Resources.Load<Shader>("Painted/PaintedField") ?? Shader.Find("IMS/PaintedField") ?? Shader.Find("Sprites/Default");
            _overlayShader = Resources.Load<Shader>("Painted/PaintedOverlay") ?? Shader.Find("IMS/PaintedOverlay") ?? Shader.Find("Sprites/Default");

            _fieldMaterial = NewMat(fieldShader, "IMS_PaintedField_Mat", 1010);
            _skyMaterial = NewMat(fieldShader, "IMS_PaintedSky_Mat", 1005);
            _skyBlendMat = NewMat(_overlayShader, "IMS_PaintedSkyBlend_Mat", 1012);
            if (_skyBlendMat.HasProperty(ModeId)) _skyBlendMat.SetFloat(ModeId, 3f);
            _grassMaterial = NewMat(fieldShader, "IMS_PaintedGrass_Mat", 1005);
            _sideMaterial = NewMat(fieldShader, "IMS_PaintedSide_Mat", 1004);
            _sideFadeLeftMat = NewMat(_overlayShader, "IMS_PaintedSideFadeL_Mat", 1011);
            _sideFadeRightMat = NewMat(_overlayShader, "IMS_PaintedSideFadeR_Mat", 1011);
            if (_sideFadeLeftMat.HasProperty(ModeId)) _sideFadeLeftMat.SetFloat(ModeId, 3f);
            if (_sideFadeRightMat.HasProperty(ModeId)) _sideFadeRightMat.SetFloat(ModeId, 3f);

            _unitQuadMesh = BuildUnitCenteredQuad("IMS_FieldUnitQuad");
            _sideFadeMeshLeft = BuildAlphaRampQuad("IMS_SideFadeL", leftOpaque: true);
            _sideFadeMeshRight = BuildAlphaRampQuad("IMS_SideFadeR", leftOpaque: false);

            _skyExtGo = CreateMeshGo("SkyExtension", _bgGroup, _unitQuadMesh, _skyMaterial, -995);
            _grassExtGo = CreateMeshGo("GrassExtension", _bgGroup, _unitQuadMesh, _grassMaterial, -995);
            _leftSideGo = CreateMeshGo("LeftSideExtension", _bgGroup, _unitQuadMesh, _sideMaterial, -996);
            _rightSideGo = CreateMeshGo("RightSideExtension", _bgGroup, _unitQuadMesh, _sideMaterial, -996);
            _fieldQuadGo = CreateMeshGo("FieldPicture", _bgGroup, _unitQuadMesh, _fieldMaterial, -990);
            _skyBlendGo = CreateMeshGo("SkyBlendStrip", _bgGroup, _unitQuadMesh, _skyBlendMat, -988);
            _leftFadeGo = CreateMeshGo("LeftSideSoftEdge", _bgGroup, _sideFadeMeshLeft, _sideFadeLeftMat, -989);
            _rightFadeGo = CreateMeshGo("RightSideSoftEdge", _bgGroup, _sideFadeMeshRight, _sideFadeRightMat, -989);

            _skyBlendTex = BuildVerticalTopFadeTexture("IMS_SkyTopBlend_Tex");
            if (_skyBlendMat.HasProperty(MainTexId)) _skyBlendMat.SetTexture(MainTexId, _skyBlendTex);
            _skyTopAvg = MeadowSpec.SkyColor;
            _sideFadeTexLeft = BuildHorizontalFadeTexture("IMS_SideFadeL_Tex", leftOpaque: true);
            _sideFadeTexRight = BuildHorizontalFadeTexture("IMS_SideFadeR_Tex", leftOpaque: false);
            if (_sideFadeLeftMat.HasProperty(MainTexId)) _sideFadeLeftMat.SetTexture(MainTexId, _sideFadeTexLeft);
            if (_sideFadeRightMat.HasProperty(MainTexId)) _sideFadeRightMat.SetTexture(MainTexId, _sideFadeTexRight);
            Texture2D white = Texture2D.whiteTexture;
            if (_skyMaterial.HasProperty(MainTexId)) _skyMaterial.SetTexture(MainTexId, white);
            if (_grassMaterial.HasProperty(MainTexId)) _grassMaterial.SetTexture(MainTexId, white);
            if (_sideMaterial.HasProperty(MainTexId)) _sideMaterial.SetTexture(MainTexId, white);

            _reservePatchMat = NewMat(_overlayShader, "IMS_ReservePatch_Mat", 2989);
            if (_reservePatchMat.HasProperty(ModeId)) _reservePatchMat.SetFloat(ModeId, 2f);
            if (_reservePatchMat.HasProperty(SoftnessId)) _reservePatchMat.SetFloat(SoftnessId, 0.36f);

            _lockSprite = Resources.Load<Sprite>("UI/bit_lock_icon");
            BuildTileOverlays();

            _crackDarkMat = NewOverlayColorMat("IMS_FortCrackDark", new Color(0.10f, 0.06f, 0.05f, 0.88f), 2992);
            _crackWoodMat = NewOverlayColorMat("IMS_FortCrackWood", new Color(0.54f, 0.31f, 0.16f, 0.92f), 2992);
            _bannerIvoryMat = NewOverlayColorMat("IMS_CapturedBannerIvory", new Color(0.97f, 0.93f, 0.80f, 0.96f), 2993);
            _bannerGoldMat = NewOverlayColorMat("IMS_CapturedBannerGold", new Color(0.92f, 0.72f, 0.24f, 0.98f), 2994);
            _preferredGlowMat = NewMat(_overlayShader, "IMS_FortPrefGlow", 2991);
            if (_preferredGlowMat.HasProperty(ModeId)) _preferredGlowMat.SetFloat(ModeId, 2f);
            if (_preferredGlowMat.HasProperty(SoftnessId)) _preferredGlowMat.SetFloat(SoftnessId, 0.45f);
            if (_preferredGlowMat.HasProperty(ColorId)) _preferredGlowMat.SetColor(ColorId, new Color(1f, 0.8f, 0.3f, 0f));

            _preferredGlowGo = CreateMeshGo("PreferredGlow", _fortOverlayGroup, _unitQuadMesh, _preferredGlowMat, -895);
            _preferredGlowRend = _preferredGlowGo.GetComponent<MeshRenderer>();
            _preferredGlowGo.SetActive(false);

            _preferredBannerMat = NewMat(_overlayShader, "IMS_FortPreferredBanner_Mat", 2991);
            if (_preferredBannerMat.HasProperty(ModeId)) _preferredBannerMat.SetFloat(ModeId, 3f);
            if (_preferredBannerMat.HasProperty(ColorId)) _preferredBannerMat.SetColor(ColorId, Color.white);
            _preferredBannerGo = CreateMeshGo("PreferredGateBanner", _fortOverlayGroup, _unitQuadMesh, _preferredBannerMat, -895);
            _preferredBannerRend = _preferredBannerGo.GetComponent<MeshRenderer>();
            _preferredBannerGo.SetActive(false);
            _preferredSideBannerL = CreateMeshGo("PreferredSideBannerL", _fortOverlayGroup, _unitQuadMesh, _preferredBannerMat, -895);
            _preferredSideBannerLRend = _preferredSideBannerL.GetComponent<MeshRenderer>();
            _preferredSideBannerL.SetActive(false);
            _preferredSideBannerR = CreateMeshGo("PreferredSideBannerR", _fortOverlayGroup, _unitQuadMesh, _preferredBannerMat, -895);
            _preferredSideBannerRRend = _preferredSideBannerR.GetComponent<MeshRenderer>();
            _preferredSideBannerR.SetActive(false);

            _capturedFlagsGroup = new GameObject("CapturedFlags");
            _capturedFlagsGroup.transform.SetParent(_fortOverlayGroup, false);
            _capturedFlagsGroup.SetActive(false);

            SetLevel(1);
            UpdateLayout(camera, (float)Mathf.Max(1, Screen.width) / Mathf.Max(1, Screen.height), force: true);
        }

        public void SetLevel(int level)
        {
            int idx = BattleGround.RegionOf(level);
            if (idx == _requestedLand && _loadedTexture != null)
            {
                return;
            }
            _requestedLand = idx;
            LandSpec desired = Lands[Mathf.Clamp(idx, 0, Lands.Length - 1)];
            Texture2D tex = Resources.Load<Texture2D>("Painted/Ground/" + desired.PictureName);
            if (tex == null)
            {
                // Missing land picture falls back cleanly to meadow texture, colours and tile table.
                desired = MeadowSpec;
                tex = Resources.Load<Texture2D>("Painted/Ground/" + MeadowSpec.PictureName);
            }

            if (tex != _loadedTexture)
            {
                Texture2D prev = _loadedTexture;
                _loadedTexture = tex;
                if (_fieldMaterial.HasProperty(MainTexId))
                {
                    _fieldMaterial.SetTexture(MainTexId, _loadedTexture);
                }
                if (prev != null)
                {
                    Resources.UnloadAsset(prev);
                }
            }

            _activeSpec = desired;
            _skyTopAvg = SampleTopRowAverage(_loadedTexture, _activeSpec.SkyColor);
            DestroySafe(_skyGradTex);
            _skyGradTex = BuildSkyGradientTexture("IMS_SkyGrad_" + idx, _skyTopAvg);
            if (_skyMaterial.HasProperty(MainTexId))
            {
                _skyMaterial.SetTexture(MainTexId, _skyGradTex);
                _skyMaterial.SetTextureScale(MainTexId, Vector2.one);
                _skyMaterial.SetTextureOffset(MainTexId, Vector2.zero);
            }
            if (_skyMaterial.HasProperty(ColorId)) _skyMaterial.SetColor(ColorId, Color.white);
            if (_skyBlendMat.HasProperty(ColorId)) _skyBlendMat.SetColor(ColorId, _skyTopAvg);
            if (_grassMaterial.HasProperty(ColorId)) _grassMaterial.SetColor(ColorId, _activeSpec.GrassColor);
            if (_sideMaterial.HasProperty(ColorId)) _sideMaterial.SetColor(ColorId, _activeSpec.SideFoliageColor);
            Color fadeCol = _activeSpec.SideFoliageColor;
            if (_sideFadeLeftMat.HasProperty(ColorId)) _sideFadeLeftMat.SetColor(ColorId, fadeCol);
            if (_sideFadeRightMat.HasProperty(ColorId)) _sideFadeRightMat.SetColor(ColorId, fadeCol);
            if (_reservePatchMat.HasProperty(ColorId)) _reservePatchMat.SetColor(ColorId, _activeSpec.ReservePatchColor);

            if (_lastAspect > 0f)
            {
                UpdateLayout(_camera, _lastAspect, force: true);
            }
        }

        /// <summary>The painted field has one fixed place in the world. Only the camera adapts to the screen,
        /// so troops, taps and effects never need to be re-placed when the screen shape changes.</summary>
        public const float WorldWidth = 6.4f;
        public const float TrayLogicalHeight = 171f;
        private const float BottomBehindTray = 0.03f;
        public static readonly Quaternion ViewRotation = Quaternion.Euler(50f, 0f, 0f);
        public static readonly Vector3 ViewOrigin = new Vector3(0f, 0f, -0.10f) - (ViewRotation * Vector3.forward) * 26f;

        /// <summary>Full field width on phones, field bottom on the tray, free height becomes sky behind the top bar.</summary>
        public static void Frame(float aspect, out float orthoSize, out float shiftUp)
        {
            float a = Mathf.Clamp(aspect, 0.35f, 1.8f);
            float worldH = WorldWidth / PictureAspect;
            float tray = TrayLogicalHeight / Mathf.Max(780f, 360f / a);
            float viewH = Mathf.Max(WorldWidth / a, worldH * (1f - BottomBehindTray) / (1f - tray));
            orthoSize = viewH * 0.5f;
            shiftUp = -worldH * (0.5f - BottomBehindTray) + viewH * (0.5f - tray);
        }

        public void UpdateLayout(Camera cam, float aspect, bool force = false)
        {
            if (cam == null)
            {
                return;
            }
            float safeAspect = Mathf.Clamp(aspect, 0.35f, 1.8f);
            if (!force && Mathf.Abs(safeAspect - _lastAspect) < 0.0005f)
            {
                return;
            }
            _lastAspect = safeAspect;
            _fieldW = WorldWidth;
            _fieldH = WorldWidth / PictureAspect;
            _fieldTopCamY = _fieldH * 0.5f;
            _fieldCenterCamY = 0f;
            Frame(safeAspect, out float ortho, out _);
            float viewW = ortho * 2f * safeAspect;
            const float reach = 6f;

            Quaternion camRot = ViewRotation;
            Vector3 right = camRot * Vector3.right;
            Vector3 up = camRot * Vector3.up;
            Vector3 fwd = camRot * Vector3.forward;
            Vector3 bgCenter = ViewOrigin + fwd * BackgroundDepth;

            // Main painted field picture.
            _fieldQuadGo.transform.position = bgCenter + up * _fieldCenterCamY;
            _fieldQuadGo.transform.rotation = camRot;
            _fieldQuadGo.transform.localScale = new Vector3(_fieldW, _fieldH, 1f);

            // Smooth vertical sky gradient above top edge of picture (zero streaks, zero seam).
            float skyExtH = _fieldH * 2f;
            float skyY = _fieldTopCamY + skyExtH * 0.5f - 0.01f;
            _skyExtGo.transform.position = bgCenter + up * skyY;
            _skyExtGo.transform.rotation = camRot;
            _skyExtGo.transform.localScale = new Vector3(_fieldW * reach, skyExtH, 1f);

            if (_skyMaterial.HasProperty(MainTexId))
            {
                _skyMaterial.SetTexture(MainTexId, _skyGradTex != null ? _skyGradTex : Texture2D.whiteTexture);
                _skyMaterial.SetTextureScale(MainTexId, Vector2.one);
                _skyMaterial.SetTextureOffset(MainTexId, Vector2.zero);
            }
            if (_skyMaterial.HasProperty(ColorId))
            {
                _skyMaterial.SetColor(ColorId, _skyGradTex != null ? Color.white : _skyTopAvg);
            }

            // Soft top-row blend strip overlapping the first rows of the picture.
            float blendH = _fieldH * 0.012f; // thin: the roof tip stays solid
            _skyBlendGo.transform.position = bgCenter + up * (_fieldTopCamY - blendH * 0.5f + 0.01f);
            _skyBlendGo.transform.rotation = camRot;
            _skyBlendGo.transform.localScale = new Vector3(_fieldW + 0.04f, blendH, 1f);
            if (_skyBlendMat.HasProperty(ColorId)) _skyBlendMat.SetColor(ColorId, _skyTopAvg);

            // Grass extension below bottom edge of picture.
            float fieldBottomCamY = _fieldTopCamY - _fieldH;
            float grassExtH = _fieldH * 2f;
            float grassY = fieldBottomCamY - grassExtH * 0.5f + 0.02f;
            _grassExtGo.transform.position = bgCenter + up * grassY;
            _grassExtGo.transform.rotation = camRot;
            _grassExtGo.transform.localScale = new Vector3(_fieldW * reach, grassExtH, 1f);

            // Side foliage extensions (tablets / wider than 2:3).
            bool showSides = viewW > _fieldW + 0.005f;
            _leftSideGo.SetActive(showSides);
            _rightSideGo.SetActive(showSides);
            _leftFadeGo.SetActive(showSides);
            _rightFadeGo.SetActive(showSides);
            if (showSides)
            {
                float sideW = _fieldW * 1.5f;
                float sideH = _fieldH + 0.08f;
                float edgeX = _fieldW * 0.5f;
                _leftSideGo.transform.position = bgCenter + right * (-edgeX - sideW * 0.5f + 0.02f) + up * _fieldCenterCamY;
                _leftSideGo.transform.rotation = camRot;
                _leftSideGo.transform.localScale = new Vector3(sideW, sideH, 1f);

                _rightSideGo.transform.position = bgCenter + right * (edgeX + sideW * 0.5f - 0.02f) + up * _fieldCenterCamY;
                _rightSideGo.transform.rotation = camRot;
                _rightSideGo.transform.localScale = new Vector3(sideW, sideH, 1f);

                float fadeW = _fieldW * 0.055f;
                _leftFadeGo.transform.position = bgCenter + right * (-edgeX + fadeW * 0.5f - 0.01f) + up * _fieldCenterCamY;
                _leftFadeGo.transform.rotation = camRot;
                _leftFadeGo.transform.localScale = new Vector3(fadeW, sideH, 1f);

                _rightFadeGo.transform.position = bgCenter + right * (edgeX - fadeW * 0.5f + 0.01f) + up * _fieldCenterCamY;
                _rightFadeGo.transform.rotation = camRot;
                _rightFadeGo.transform.localScale = new Vector3(fadeW, sideH, 1f);
            }

            RebuildTileOverlayMeshes();
            RebuildFortOverlays();
        }

        public Vector3 ImageToGroundWorld(Vector2 normTopDown)
        {
            if (_camera == null)
            {
                return Vector3.zero;
            }
            float camX = (normTopDown.x - 0.5f) * _fieldW;
            float camY = _fieldTopCamY - normTopDown.y * _fieldH;
            Vector3 rayOrigin = ViewOrigin + ViewRotation * new Vector3(camX, camY, 0f);
            Vector3 fwd = ViewRotation * Vector3.forward;
            if (Mathf.Abs(fwd.y) < 0.0001f)
            {
                return rayOrigin;
            }
            float t = -rayOrigin.y / fwd.y;
            return rayOrigin + fwd * t;
        }

        public Vector2 ScreenToImage(Vector2 screenPos)
        {
            if (_camera == null || _fieldW <= 0.0001f || _fieldH <= 0.0001f)
            {
                return new Vector2(0.5f, 0.5f);
            }
            Rect pr = _camera.pixelRect;
            float vx = (screenPos.x - pr.x) / Mathf.Max(1f, pr.width);
            float vy = (screenPos.y - pr.y) / Mathf.Max(1f, pr.height);
            float viewH = _camera.orthographicSize * 2f;
            Vector3 pan = _camera.transform.position - ViewOrigin;
            float camX = (vx - 0.5f) * viewH * _camera.aspect + Vector3.Dot(pan, _camera.transform.right);
            float camY = (vy - 0.5f) * viewH + Vector3.Dot(pan, _camera.transform.up);
            float px = camX / _fieldW + 0.5f;
            float py = (_fieldTopCamY - camY) / _fieldH;
            return new Vector2(px, py);
        }

        public Vector2 GroundWorldToImage(Vector3 worldPos)
        {
            if (_camera == null || _fieldW <= 0.0001f || _fieldH <= 0.0001f)
            {
                return new Vector2(0.5f, 0.5f);
            }
            Vector3 d = worldPos - ViewOrigin;
            float camX = Vector3.Dot(d, ViewRotation * Vector3.right);
            float camY = Vector3.Dot(d, ViewRotation * Vector3.up);
            return new Vector2(camX / _fieldW + 0.5f, (_fieldTopCamY - camY) / _fieldH);
        }

        public TileQuad GetEnemyTile(int slot)
        {
            int idx = Mathf.Clamp(slot, 0, BoardGeometry.BoardSlotCount - 1);
            return _activeSpec.Tiles[idx];
        }

        public TileQuad GetPlayerTile(int slot)
        {
            int idx = BoardGeometry.BoardSlotCount + Mathf.Clamp(slot, 0, BoardGeometry.BoardSlotCount - 1);
            return _activeSpec.Tiles[idx];
        }

        public bool IsImagePointInEnemyTile(Vector2 normPt, int slot)
        {
            return GetEnemyTile(slot).Contains(normPt);
        }

        public bool IsImagePointInPlayerCell(Vector2 normPt, CellRef cell)
        {
            if (cell.Kind == CellKind.Board)
            {
                return GetPlayerTile(cell.Index).Contains(normPt);
            }
            Vector2 center = cell.Index == 0 ? _activeSpec.Reserve0 : _activeSpec.Reserve1;
            float dx = (normPt.x - center.x) / Mathf.Max(0.001f, _activeSpec.ReserveRadiusX);
            float dy = (normPt.y - center.y) / Mathf.Max(0.001f, _activeSpec.ReserveRadiusY);
            return (dx * dx + dy * dy) <= 1.0f;
        }

        public Vector3 GetEnemySlotPosition(int slot)
        {
            TileQuad q = GetEnemyTile(slot);
            return ImageToGroundWorld(q.BaseAnchor(UnitBaseRowT));
        }

        public Vector3 GetReserveCenter(int index)
        {
            return ImageToGroundWorld(index == 0 ? _activeSpec.Reserve0 : _activeSpec.Reserve1);
        }

        public Vector3 GetPlayerCellPosition(CellRef cell)
        {
            if (cell.Kind == CellKind.Board)
            {
                TileQuad q = GetPlayerTile(cell.Index);
                return ImageToGroundWorld(q.BaseAnchor(UnitBaseRowT));
            }
            Vector2 center = cell.Index == 0 ? _activeSpec.Reserve0 : _activeSpec.Reserve1;
            return ImageToGroundWorld(new Vector2(center.x, center.y + _activeSpec.ReserveRadiusY * 0.70f));
        }

        public float GetEnemyTileWorldWidth(int slot)
        {
            return GetEnemyTile(slot).WidthAt(UnitBaseRowT) * _fieldW;
        }

        public float GetPlayerCellWorldWidth(CellRef cell)
        {
            if (cell.Kind == CellKind.Board)
            {
                return GetPlayerTile(cell.Index).WidthAt(UnitBaseRowT) * _fieldW;
            }
            return _activeSpec.ReserveRadiusX * 2f * _fieldW;
        }

        public float GetAverageTileWorldWidth()
        {
            float sum = 0f;
            for (int i = 0; i < BoardGeometry.BoardSlotCount; i++)
            {
                sum += GetPlayerTile(i).WidthAt(UnitBaseRowT) * _fieldW;
            }
            return sum / BoardGeometry.BoardSlotCount;
        }

        public Vector3 GetFortPosition()
        {
            return ImageToGroundWorld(_activeSpec.FortAnchor);
        }

        public Vector3 GetGateCenterPosition()
        {
            return ImageToGroundWorld(_activeSpec.GateCenter);
        }

        public Vector3 GetFortSpirePosition(int sealIndex)
        {
            return ImageToGroundWorld(sealIndex == 0 ? _activeSpec.LeftSpireSeal : _activeSpec.RightSpireSeal);
        }

        public Vector3 GetFortLabelPosition()
        {
            return ImageToGroundWorld(_activeSpec.FortLabelAnchor);
        }

        public Vector3 GetBrazierPosition(int index)
        {
            return ImageToGroundWorld(index == 0 ? _activeSpec.BrazierLeft : _activeSpec.BrazierRight);
        }

        public Vector3 GetMidDividerWorld(float px)
        {
            return ImageToGroundWorld(new Vector2(px, _activeSpec.MidDividerY));
        }

        public Vector3 GetSiegeStandPosition(int survivorIndex, int survivorCount)
        {
            int count = Mathf.Max(1, survivorCount);
            int row = survivorIndex >= 4 ? 1 : 0;
            int colIdx = survivorIndex >= 4 ? (survivorIndex - 4) : survivorIndex;
            int rowCount = row == 0 ? Mathf.Min(4, count) : Mathf.Max(1, count - 4);
            float spacingX = Mathf.Min(0.18f, 0.70f / Mathf.Max(1, rowCount));
            float px = 0.50f + (colIdx - (rowCount - 1) * 0.5f) * spacingX;
            float py = row == 0 ? 0.340f : 0.445f;
            return ImageToGroundWorld(new Vector2(px, py));
        }

        public bool ScreenPointToCell(Vector2 screenPos, out CellRef cell)
        {
            Vector2 norm = ScreenToImage(screenPos);
            for (int s = 0; s < BoardGeometry.BoardSlotCount; s++)
            {
                if (_activeSpec.Tiles[BoardGeometry.BoardSlotCount + s].Contains(norm))
                {
                    cell = CellRef.Board(s);
                    return true;
                }
            }
            for (int r = 0; r < BoardGeometry.ReserveSlotCount; r++)
            {
                CellRef c = CellRef.Reserve(r);
                if (IsImagePointInPlayerCell(norm, c))
                {
                    cell = c;
                    return true;
                }
            }
            cell = default(CellRef);
            return false;
        }

        public void SetPlayerCellHighlight(CellRef cell, CellHighlight highlight)
        {
            if (cell.Kind == CellKind.Board)
            {
                int i = cell.Index;
                if (i < 0 || i >= BoardGeometry.BoardSlotCount) return;
                _playerHighlights[i] = highlight;
                ApplyTileHighlight(_playerOverlayGos[i], _playerOverlayRends[i], _playerLockIcons[i], highlight);
            }
            else
            {
                int r = cell.Index;
                if (r < 0 || r >= BoardGeometry.ReserveSlotCount) return;
                _reserveHighlights[r] = highlight;
                ApplyReserveHighlight(_reserveHighlightGos[r], _reserveHighlightRends[r], highlight);
            }
        }

        public void SetFortState(FortRule rule, bool visible)
        {
            bool ruleChanged = _activeRule != rule;
            _activeRule = rule;
            _fortVisible = visible;
            _fortOverlayGroup.gameObject.SetActive(visible);
            if (!visible)
            {
                _capturedVisible = false;
                _capturedFlagsGroup.SetActive(false);
                _preferredGlowGo.SetActive(false);
                _preferredBannerGo.SetActive(false);
                _preferredSideBannerL.SetActive(false);
                _preferredSideBannerR.SetActive(false);
                for (int i = 0; i < 2; i++)
                {
                    if (_crackGroups[i] != null) _crackGroups[i].SetActive(false);
                    if (_brokenGroups[i] != null) _brokenGroups[i].SetActive(false);
                    _gateStages[i] = 0;
                }
                return;
            }
            if (ruleChanged)
            {
                RebuildFortOverlays();
            }
            SyncGateDamageVisuals();
            _capturedFlagsGroup.SetActive(_capturedVisible);
        }

        public void SetGateDamage(int side, int stage)
        {
            if (side < 0 || side > 1) return;
            _gateStages[side] = Mathf.Clamp(stage, 0, 2);
            SyncGateDamageVisuals();
        }

        public int GetGateStage(int side)
        {
            if (side < 0 || side > 1) return 0;
            return _gateStages[side];
        }

        public void SetCapturedFlagsVisible(bool visible)
        {
            _capturedVisible = visible;
            if (_capturedFlagsGroup != null)
            {
                _capturedFlagsGroup.SetActive(_fortVisible && visible);
            }
        }

        /// <summary>Recoloured cloth of this land's own picture; places printed by Tools/recolour_banners.py.</summary>
        private bool _clothFromPicture;

        private void PlacePreferredBanner()
        {
            if (_clothFromPicture)
            {
                PlaceCloth(_preferredBannerGo, new Vector2(0.50195f, 0.16602f), 0.0957f, 0.09505f);
                PlaceCloth(_preferredSideBannerL, new Vector2(0.34961f, 0.16927f), 0.06836f, 0.06641f);
                PlaceCloth(_preferredSideBannerR, new Vector2(0.66211f, 0.16927f), 0.06836f, 0.06641f);
                return;
            }
            PlaceCloth(_preferredBannerGo, new Vector2(0.500f, 0.168f), 0.082f, 0.082f);
            PlaceCloth(_preferredSideBannerL, _activeSpec.FlagLeft, 0.056f, 0.068f);
            PlaceCloth(_preferredSideBannerR, _activeSpec.FlagRight, 0.056f, 0.068f);
        }

        private void PlaceCloth(GameObject go, Vector2 centre, float w, float h)
        {
            go.transform.position = ImageToGroundWorld(centre) + Vector3.up * 0.025f;
            go.transform.rotation = ViewRotation;
            go.transform.localScale = new Vector3(_fieldW * w, _fieldH * h, 1f);
        }

        private void ShowCloth(MeshRenderer rend, Texture2D cloth)
        {
            _block.Clear();
            _block.SetTexture(MainTexId, cloth);
            _block.SetColor(ColorId, Color.white);
            rend.SetPropertyBlock(_block);
            rend.gameObject.SetActive(true);
        }

        public void SetFortPreferredGlow(Faction? preferred)
        {
            // Never tint the wooden door planks; recolour only the banner cloth and emblem.
            _preferredGlowGo.SetActive(false);
            if (!_fortVisible || !preferred.HasValue || preferred.Value == Faction.Ember)
            {
                _preferredBannerGo.SetActive(false);
                _preferredSideBannerL.SetActive(false);
                _preferredSideBannerR.SetActive(false);
                return;
            }
            string path = "Painted/Ground/banners_meadow_" + (preferred.Value == Faction.Grove ? "grove" : "frost");
            Texture2D cloth = _activeSpec == MeadowSpec ? Resources.Load<Texture2D>(path + "_gate") : null;
            _clothFromPicture = cloth != null;
            PlacePreferredBanner();
            if (_clothFromPicture)
            {
                ShowCloth(_preferredBannerRend, cloth);
                ShowCloth(_preferredSideBannerLRend, Resources.Load<Texture2D>(path + "_left"));
                ShowCloth(_preferredSideBannerRRend, Resources.Load<Texture2D>(path + "_right"));
                return;
            }
            Texture2D bannerTex;
            if (preferred.Value == Faction.Grove)
            {
                if (_groveBannerTex == null) _groveBannerTex = BuildFactionBannerTexture(Faction.Grove);
                bannerTex = _groveBannerTex;
            }
            else
            {
                if (_frostBannerTex == null) _frostBannerTex = BuildFactionBannerTexture(Faction.Frost);
                bannerTex = _frostBannerTex;
            }
            _block.Clear();
            _block.SetTexture(MainTexId, bannerTex);
            _block.SetColor(ColorId, Color.white);
            _preferredBannerRend.SetPropertyBlock(_block);
            _preferredSideBannerLRend.SetPropertyBlock(_block);
            _preferredSideBannerRRend.SetPropertyBlock(_block);
            _preferredBannerGo.SetActive(true);
            _preferredSideBannerL.SetActive(true);
            _preferredSideBannerR.SetActive(true);
        }

        public void SetFortShakeOffset(float xOffsetWorld)
        {
            if (Mathf.Approximately(xOffsetWorld, _fortShakeOffset)) return;
            _fortShakeOffset = xOffsetWorld;
            _fortOverlayGroup.localPosition = new Vector3(xOffsetWorld, 0f, 0f);
        }

        public void SetVisible(bool visible)
        {
            _root.SetActive(visible);
        }

        public void Dispose()
        {
            if (_loadedTexture != null)
            {
                Resources.UnloadAsset(_loadedTexture);
                _loadedTexture = null;
            }
            DestroySafe(_fieldMaterial);
            DestroySafe(_skyMaterial);
            DestroySafe(_skyBlendMat);
            DestroySafe(_skyGradTex);
            DestroySafe(_skyBlendTex);
            DestroySafe(_grassMaterial);
            DestroySafe(_sideMaterial);
            DestroySafe(_sideFadeLeftMat);
            DestroySafe(_sideFadeRightMat);
            DestroySafe(_reservePatchMat);
            DestroySafe(_preferredGlowMat);
            DestroySafe(_preferredBannerMat);
            DestroySafe(_groveBannerTex);
            DestroySafe(_frostBannerTex);
            DestroySafe(_crackDarkMat);
            DestroySafe(_crackWoodMat);
            DestroySafe(_bannerIvoryMat);
            DestroySafe(_bannerGoldMat);
            DestroySafe(_sideFadeTexLeft);
            DestroySafe(_sideFadeTexRight);
            DestroySafe(_unitQuadMesh);
            DestroySafe(_sideFadeMeshLeft);
            DestroySafe(_sideFadeMeshRight);
            for (int i = 0; i < _playerOverlayMeshes.Length; i++) DestroySafe(_playerOverlayMeshes[i]);
            for (int i = 0; i < _reservePatchMeshes.Length; i++) DestroySafe(_reservePatchMeshes[i]);
            for (int i = 0; i < _reserveHighlightMeshes.Length; i++) DestroySafe(_reserveHighlightMeshes[i]);
            if (_root != null) Object.Destroy(_root);
        }

        private void BuildTileOverlays()
        {
            Material tileMat = NewMat(_overlayShader, "IMS_TileOverlay_Shared", 2990);
            for (int s = 0; s < BoardGeometry.BoardSlotCount; s++)
            {
                Mesh mesh = new Mesh { name = "IMS_PlayerTileOverlay_" + s };
                mesh.hideFlags = HideFlags.HideAndDontSave;
                mesh.MarkDynamic();
                GameObject go = CreateMeshGo("PlayerTileOverlay_" + s, _overlayGroup, mesh, tileMat, -900);
                go.SetActive(false);
                _playerOverlayGos[s] = go;
                _playerOverlayMeshes[s] = mesh;
                _playerOverlayRends[s] = go.GetComponent<MeshRenderer>();

                var lockGo = new GameObject("PlayerTileLock_" + s);
                lockGo.transform.SetParent(_overlayGroup, false);
                SpriteRenderer sr = lockGo.AddComponent<SpriteRenderer>();
                sr.sprite = _lockSprite;
                sr.color = new Color(0.97f, 0.94f, 0.86f, 0.95f);
                sr.sortingOrder = -880;
                lockGo.SetActive(false);
                _playerLockIcons[s] = sr;
            }

            for (int r = 0; r < BoardGeometry.ReserveSlotCount; r++)
            {
                Mesh patchMesh = new Mesh { name = "IMS_ReservePatch_" + r };
                patchMesh.hideFlags = HideFlags.HideAndDontSave;
                patchMesh.MarkDynamic();
                GameObject patchGo = CreateMeshGo("ReservePatch_" + r, _overlayGroup, patchMesh, _reservePatchMat, -910);
                _reservePatchGos[r] = patchGo;
                _reservePatchMeshes[r] = patchMesh;

                Mesh hlMesh = new Mesh { name = "IMS_ReserveHighlight_" + r };
                hlMesh.hideFlags = HideFlags.HideAndDontSave;
                hlMesh.MarkDynamic();
                GameObject hlGo = CreateMeshGo("ReserveHighlight_" + r, _overlayGroup, hlMesh, tileMat, -900);
                hlGo.SetActive(false);
                _reserveHighlightGos[r] = hlGo;
                _reserveHighlightMeshes[r] = hlMesh;
                _reserveHighlightRends[r] = hlGo.GetComponent<MeshRenderer>();
            }
        }

        private void RebuildTileOverlayMeshes()
        {
            for (int s = 0; s < BoardGeometry.BoardSlotCount; s++)
            {
                TileQuad q = _activeSpec.Tiles[BoardGeometry.BoardSlotCount + s];
                UpdateQuadMesh(_playerOverlayMeshes[s], q.TL, q.TR, q.BR, q.BL, OverlayLiftY);

                if (_playerLockIcons[s] != null)
                {
                    Vector3 center = ImageToGroundWorld(q.Center()) + Vector3.up * 0.04f;
                    _playerLockIcons[s].transform.position = center;
                    _playerLockIcons[s].transform.rotation = ViewRotation;
                    float tileW = q.WidthAt(0.5f) * _fieldW;
                    float spriteH = _lockSprite != null ? Mathf.Max(0.1f, _lockSprite.bounds.size.y) : 1f;
                    float targetSize = tileW * 0.34f;
                    _playerLockIcons[s].transform.localScale = Vector3.one * (targetSize / spriteH);
                }
            }

            for (int r = 0; r < BoardGeometry.ReserveSlotCount; r++)
            {
                Vector2 c = r == 0 ? _activeSpec.Reserve0 : _activeSpec.Reserve1;
                float rx = _activeSpec.ReserveRadiusX;
                float ry = _activeSpec.ReserveRadiusY;
                Vector2 tl = new Vector2(c.x - rx, c.y - ry);
                Vector2 tr = new Vector2(c.x + rx, c.y - ry);
                Vector2 br = new Vector2(c.x + rx, c.y + ry);
                Vector2 bl = new Vector2(c.x - rx, c.y + ry);
                UpdateQuadMesh(_reservePatchMeshes[r], tl, tr, br, bl, OverlayLiftY * 0.6f);
                UpdateQuadMesh(_reserveHighlightMeshes[r], tl, tr, br, bl, OverlayLiftY);
            }
        }

        private void RebuildFortOverlays()
        {
            // Clear old overlay children cleanly.
            for (int side = 0; side < 2; side++)
            {
                if (_crackGroups[side] != null) { Object.Destroy(_crackGroups[side]); _crackGroups[side] = null; }
                if (_brokenGroups[side] != null) { Object.Destroy(_brokenGroups[side]); _brokenGroups[side] = null; }
            }
            for (int i = _capturedFlagsGroup.transform.childCount - 1; i >= 0; i--)
            {
                Object.Destroy(_capturedFlagsGroup.transform.GetChild(i).gameObject);
            }

            for (int side = 0; side < 2; side++)
            {
                Vector2 center = _activeRule == FortRule.TWIN
                    ? (side == 0 ? _activeSpec.LeftSpireSeal : _activeSpec.RightSpireSeal)
                    : _activeSpec.GateCenter;
                float sign = side == 0 ? -1f : 1f;
                float spread = _activeRule == FortRule.TWIN ? 0.0f : 0.032f;
                Vector2 origin = new Vector2(center.x + sign * spread, center.y);

                var crackGo = new GameObject("GateCrack_" + side);
                crackGo.transform.SetParent(_fortOverlayGroup, false);
                AddProjectedBar(crackGo.transform, origin + new Vector2(0f, -0.018f), 0.008f, 0.044f, sign * 28f, _crackDarkMat, -892);
                AddProjectedBar(crackGo.transform, origin + new Vector2(sign * 0.010f, 0.014f), 0.008f, 0.038f, -sign * 34f, _crackDarkMat, -892);
                AddProjectedBar(crackGo.transform, origin + new Vector2(sign * 0.014f, 0.004f), 0.014f, 0.072f, sign * 10f, _crackWoodMat, -893);
                crackGo.SetActive(false);
                _crackGroups[side] = crackGo;

                var brokenGo = new GameObject("GateBroken_" + side);
                brokenGo.transform.SetParent(_fortOverlayGroup, false);
                AddProjectedBar(brokenGo.transform, origin + new Vector2(0f, 0.002f), 0.056f, 0.088f, 0f, _crackDarkMat, -894);
                AddProjectedBar(brokenGo.transform, origin + new Vector2(sign * 0.016f, -0.012f), 0.018f, 0.068f, -sign * 14f, _crackWoodMat, -892);
                AddProjectedBar(brokenGo.transform, origin + new Vector2(-sign * 0.008f, 0.022f), 0.022f, 0.048f, sign * 16f, _crackWoodMat, -892);
                brokenGo.SetActive(false);
                _brokenGroups[side] = brokenGo;
            }

            // Captured ivory-and-gold player banners placed over the painted fort wall banners.
            AddProjectedBar(_capturedFlagsGroup.transform, _activeSpec.FlagLeft, 0.056f, 0.066f, 0f, _bannerIvoryMat, -891);
            AddProjectedBar(_capturedFlagsGroup.transform, _activeSpec.FlagLeft, 0.024f, 0.024f, 45f, _bannerGoldMat, -890);
            AddProjectedBar(_capturedFlagsGroup.transform, _activeSpec.FlagRight, 0.056f, 0.066f, 0f, _bannerIvoryMat, -891);
            AddProjectedBar(_capturedFlagsGroup.transform, _activeSpec.FlagRight, 0.024f, 0.024f, 45f, _bannerGoldMat, -890);

            // Faction banner cloth overlays strictly over the painted banner silhouettes (wood stays wood).
            PlacePreferredBanner();

            _preferredGlowGo.SetActive(false);

            SyncGateDamageVisuals();
        }

        private void AddProjectedBar(Transform parent, Vector2 normCenter, float normW, float normH, float angleDeg, Material mat, int sortingOrder)
        {
            GameObject go = CreateMeshGo("OverlayBar", parent, _unitQuadMesh, mat, sortingOrder);
            go.transform.position = ImageToGroundWorld(normCenter) + Vector3.up * 0.03f;
            go.transform.rotation = ViewRotation * Quaternion.Euler(0f, 0f, angleDeg);
            go.transform.localScale = new Vector3(normW * _fieldW, normH * _fieldH, 1f);
        }

        private void SyncGateDamageVisuals()
        {
            for (int side = 0; side < 2; side++)
            {
                if (_crackGroups[side] != null) _crackGroups[side].SetActive(_fortVisible && _gateStages[side] == 1);
                if (_brokenGroups[side] != null) _brokenGroups[side].SetActive(_fortVisible && _gateStages[side] == 2);
            }
        }

        private void ApplyTileHighlight(GameObject go, MeshRenderer mr, SpriteRenderer lockSr, CellHighlight highlight)
        {
            if (highlight == CellHighlight.None || highlight == CellHighlight.Open)
            {
                go.SetActive(false);
                if (lockSr != null) lockSr.gameObject.SetActive(false);
                return;
            }
            go.SetActive(true);
            if (lockSr != null) lockSr.gameObject.SetActive(highlight == CellHighlight.Closed);

            _block.Clear();
            switch (highlight)
            {
                case CellHighlight.Closed:
                    _block.SetFloat(ModeId, 1f);
                    _block.SetColor(ColorId, ClosedOverlayColor);
                    _block.SetColor(EdgeColorId, Color.clear);
                    _block.SetFloat(SoftnessId, 0.09f);
                    _block.SetFloat(CornerId, 0.15f);
                    break;
                case CellHighlight.Legal:
                    _block.SetFloat(ModeId, 0f);
                    _block.SetColor(ColorId, LegalFillColor);
                    _block.SetColor(EdgeColorId, LegalEdgeColor);
                    _block.SetFloat(SoftnessId, 0.14f);
                    _block.SetFloat(CornerId, 0.16f);
                    break;
                case CellHighlight.Match:
                    _block.SetFloat(ModeId, 0f);
                    _block.SetColor(ColorId, MatchFillColor);
                    _block.SetColor(EdgeColorId, MatchEdgeColor);
                    _block.SetFloat(SoftnessId, 0.16f);
                    _block.SetFloat(CornerId, 0.16f);
                    break;
                case CellHighlight.Selected:
                    _block.SetFloat(ModeId, 0f);
                    _block.SetColor(ColorId, SelectedFillColor);
                    _block.SetColor(EdgeColorId, SelectedEdgeColor);
                    _block.SetFloat(SoftnessId, 0.15f);
                    _block.SetFloat(CornerId, 0.16f);
                    break;
            }
            mr.SetPropertyBlock(_block);
        }

        private void ApplyReserveHighlight(GameObject go, MeshRenderer mr, CellHighlight highlight)
        {
            if (highlight == CellHighlight.None || highlight == CellHighlight.Open)
            {
                go.SetActive(false);
                return;
            }
            go.SetActive(true);
            _block.Clear();
            _block.SetFloat(ModeId, 0f);
            _block.SetFloat(SoftnessId, 0.18f);
            _block.SetFloat(CornerId, 0.42f);
            switch (highlight)
            {
                case CellHighlight.Legal:
                    _block.SetColor(ColorId, LegalFillColor);
                    _block.SetColor(EdgeColorId, LegalEdgeColor);
                    break;
                case CellHighlight.Match:
                    _block.SetColor(ColorId, MatchFillColor);
                    _block.SetColor(EdgeColorId, MatchEdgeColor);
                    break;
                case CellHighlight.Selected:
                    _block.SetColor(ColorId, SelectedFillColor);
                    _block.SetColor(EdgeColorId, SelectedEdgeColor);
                    break;
                default:
                    _block.SetColor(ColorId, ClosedOverlayColor);
                    _block.SetColor(EdgeColorId, Color.clear);
                    break;
            }
            mr.SetPropertyBlock(_block);
        }

        private void UpdateQuadMesh(Mesh mesh, Vector2 tl, Vector2 tr, Vector2 br, Vector2 bl, float liftY)
        {
            Vector3 lift = Vector3.up * liftY;
            _quadVertsScratch[0] = ImageToGroundWorld(bl) + lift;
            _quadVertsScratch[1] = ImageToGroundWorld(tl) + lift;
            _quadVertsScratch[2] = ImageToGroundWorld(tr) + lift;
            _quadVertsScratch[3] = ImageToGroundWorld(br) + lift;
            mesh.vertices = _quadVertsScratch;
            mesh.uv = _quadUvScratch;
            mesh.triangles = _quadTrisScratch;
            mesh.RecalculateBounds();
        }

        private static GameObject CreateMeshGo(string name, Transform parent, Mesh mesh, Material mat, int sortingOrder)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            MeshFilter mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.lightProbeUsage = LightProbeUsage.Off;
            mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
            mr.sortingOrder = sortingOrder;
            return go;
        }

        private static Material NewMat(Shader shader, string name, int renderQueue)
        {
            var m = new Material(shader);
            m.name = name;
            m.hideFlags = HideFlags.HideAndDontSave;
            m.renderQueue = renderQueue;
            return m;
        }

        private Material NewOverlayColorMat(string name, Color color, int renderQueue)
        {
            Material m = NewMat(_overlayShader, name, renderQueue);
            if (m.HasProperty(ModeId)) m.SetFloat(ModeId, 3f);
            if (m.HasProperty(MainTexId)) m.SetTexture(MainTexId, Texture2D.whiteTexture);
            if (m.HasProperty(ColorId)) m.SetColor(ColorId, color);
            return m;
        }

        private static Mesh BuildUnitCenteredQuad(string name)
        {
            var m = new Mesh { name = name };
            m.hideFlags = HideFlags.HideAndDontSave;
            m.vertices = new Vector3[]
            {
                new Vector3(-0.5f, -0.5f, 0f),
                new Vector3(-0.5f, 0.5f, 0f),
                new Vector3(0.5f, 0.5f, 0f),
                new Vector3(0.5f, -0.5f, 0f)
            };
            m.uv = new Vector2[]
            {
                new Vector2(0f, 0f),
                new Vector2(0f, 1f),
                new Vector2(1f, 1f),
                new Vector2(1f, 0f)
            };
            m.triangles = new int[] { 0, 1, 2, 0, 2, 3 };
            m.RecalculateBounds();
            m.UploadMeshData(true);
            return m;
        }

        private static Mesh BuildAlphaRampQuad(string name, bool leftOpaque)
        {
            return BuildUnitCenteredQuad(name);
        }

        private static Color SampleTopRowAverage(Texture2D src, Color fallback)
        {
            if (src == null) return fallback;
            if (src.isReadable)
            {
                int w = src.width;
                int topY = src.height - 1;
                int step = Mathf.Max(1, w / 16);
                float rSum = 0f;
                float gSum = 0f;
                float bSum = 0f;
                int count = 0;
                for (int x = 0; x < w; x += step)
                {
                    Color c = src.GetPixel(x, topY);
                    rSum += c.r;
                    gSum += c.g;
                    bSum += c.b;
                    count++;
                }
                if (count > 0) return new Color(rSum / count, gSum / count, bSum / count, 1f);
            }
            // Pictures in the build cannot be read: the land's own SkyColor is the measured colour of its top edge.
            return fallback;
        }

        private static Texture2D BuildSkyGradientTexture(string name, Color topAvg)
        {
            const int width = 4;
            const int height = 128;
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = name,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave
            };
            Color deeperBlue = new Color(
                Mathf.Clamp01(topAvg.r * 0.68f),
                Mathf.Clamp01(topAvg.g * 0.78f),
                Mathf.Clamp01(topAvg.b * 0.96f),
                1f);
            var px = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                float t = (float)y / (height - 1);
                float eased = t * t * (3f - 2f * t);
                Color32 c = Color.Lerp(topAvg, deeperBlue, eased);
                for (int x = 0; x < width; x++)
                {
                    px[y * width + x] = c;
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return tex;
        }

        private static Texture2D BuildVerticalTopFadeTexture(string name)
        {
            const int width = 4;
            const int height = 32;
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = name,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave
            };
            var px = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                float t = (float)y / (height - 1);
                float a = t * t * (3f - 2f * t);
                Color32 c = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                for (int x = 0; x < width; x++)
                {
                    px[y * width + x] = c;
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return tex;
        }

        private static Texture2D BuildFactionBannerTexture(Faction faction)
        {
            const int w = 128;
            const int h = 160;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, true)
            {
                name = "IMS_Banner_" + faction,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Trilinear,
                hideFlags = HideFlags.HideAndDontSave
            };
            Color clothMain = faction == Faction.Grove
                ? new Color32(0x2F, 0x7A, 0x3E, 0xFF)
                : new Color32(0x29, 0x6A, 0xA8, 0xFF);
            Color clothDark = faction == Faction.Grove
                ? new Color32(0x1F, 0x52, 0x2B, 0xFF)
                : new Color32(0x1C, 0x46, 0x73, 0xFF);
            Color goldTrim = new Color32(0xE0, 0xAE, 0x44, 0xFF);
            Color emblemCol = faction == Faction.Grove
                ? new Color32(0xB9, 0xF0, 0x7C, 0xFF)
                : new Color32(0xDC, 0xF4, 0xFF, 0xFF);

            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                float ny = (float)y / (h - 1); // 0 bottom, 1 top
                for (int x = 0; x < w; x++)
                {
                    float nx = (float)x / (w - 1);
                    float cx = (nx - 0.5f) * 2f; // -1..1
                    float ax = Mathf.Abs(cx);

                    // Pointed pennant tip at bottom (ny < 0.28 tapers from 0.90 to 0).
                    float maxHalf = ny < 0.28f ? Mathf.Lerp(0.02f, 0.88f, ny / 0.28f) : 0.88f;
                    float dEdge = Mathf.Max(ax - maxHalf, ny - 0.98f);
                    float cov = Mathf.Clamp01(-dEdge * 42f + 0.5f);
                    if (cov <= 0f) continue;

                    float foldShade = 1f - 0.14f * ax * ax - 0.10f * (1f - ny);
                    Color col = new Color(clothMain.r * foldShade, clothMain.g * foldShade, clothMain.b * foldShade, 1f);
                    if (dEdge > -0.10f)
                    {
                        col = Color.Lerp(clothDark, goldTrim, 0.85f);
                    }
                    else if (dEdge > -0.14f)
                    {
                        col = clothDark;
                    }

                    // Emblem centered in upper cloth body (ny around 0.58).
                    float ex = cx / 0.54f;
                    float ey = (ny - 0.58f) / 0.26f;
                    float embCov = 0f;
                    if (faction == Faction.Grove)
                    {
                        float u = (ex + ey) * 0.7071f;
                        float v = (ex - ey) * 0.7071f;
                        float dLeaf = Mathf.Sqrt(u * u * 0.72f + v * v * 2.1f) - 0.82f;
                        embCov = Mathf.Clamp01(-dLeaf * 16f + 0.5f);
                    }
                    else
                    {
                        float r = Mathf.Sqrt(ex * ex + ey * ey);
                        float dArms = 10f;
                        for (int k = 0; k < 3; k++)
                        {
                            float ang = k * Mathf.PI / 3f;
                            float ca = Mathf.Cos(ang);
                            float sa = Mathf.Sin(ang);
                            float rx = Mathf.Abs(ex * ca + ey * sa);
                            float ry = Mathf.Abs(-ex * sa + ey * ca);
                            float dxB = rx - 0.11f;
                            float dyB = ry - 0.86f;
                            float dB = Mathf.Max(dxB, dyB);
                            dArms = Mathf.Min(dArms, dB);
                        }
                        float dSnow = Mathf.Min(dArms, r - 0.26f);
                        embCov = Mathf.Clamp01(-dSnow * 16f + 0.5f);
                    }
                    if (embCov > 0f)
                    {
                        col = Color.Lerp(col, emblemCol, embCov);
                    }
                    col.a = cov;
                    px[y * w + x] = col;
                }
            }
            tex.SetPixels32(px);
            tex.Apply(true, true);
            return tex;
        }

        private static Texture2D BuildHorizontalFadeTexture(string name, bool leftOpaque)
        {
            const int width = 32;
            var tex = new Texture2D(width, 1, TextureFormat.RGBA32, false)
            {
                name = name,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave
            };
            var px = new Color32[width];
            for (int x = 0; x < width; x++)
            {
                float t = (float)x / (width - 1);
                float a = leftOpaque ? (1f - t) : t;
                a = a * a * (3f - 2f * a);
                px[x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return tex;
        }

        private static void DestroySafe(Object obj)
        {
            if (obj != null)
            {
                Object.Destroy(obj);
            }
        }
    }
}
