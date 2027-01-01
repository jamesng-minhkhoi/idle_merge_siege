using System;
using System.Collections.Generic;
using IMS.App;
using IMS.Domain;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace IMS.View
{
    public sealed class MapScreen : UiScreen
    {
        private const int MaxFortPool = 24;
        private const int MaxPathSegments = 24;
        private const int DashesPerSegment = 6;
        private const int MaxChapterHeadings = 3;
        private const int MaxTerrainBands = 3;
        private const int MaxCampaignLevel = 200;
        private const int FortsPerChapter = 20;

        private const float StepY = 58f;
        private const float PaintedStepY = 74f;
        private const float ChapterGapY = 102f;
        private const float BottomPadY = 16f;
        private const float PaintedBottomPadY = 72f;
        private const float TopPadY = 74f;
        private const float ToastSeconds = 2.5f;
        private const float ShakeSeconds = 0.30f;

        private static readonly float[] PathX = new float[]
        {
            78f, 184f, 280f, 188f, 86f, 180f, 282f, 196f, 96f, 176f
        };

        private static readonly Color LockedFortTint = new Color(0.46f, 0.44f, 0.42f, 1f);
        private static readonly Color ActiveDashColor = new Color32(0xB8, 0x3E, 0x30, 0xFF);
        private static readonly Color LockedDashColor = new Color32(0x56, 0x48, 0x38, 0xEB);

        private sealed class FortPressIndicator : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
        {
            public GameObject Highlight;

            public void OnPointerDown(PointerEventData eventData)
            {
                if (Highlight != null) Highlight.SetActive(true);
            }

            public void OnPointerUp(PointerEventData eventData)
            {
                if (Highlight != null) Highlight.SetActive(false);
            }

            public void OnPointerExit(PointerEventData eventData)
            {
                if (Highlight != null) Highlight.SetActive(false);
            }

            private void OnDisable()
            {
                if (Highlight != null) Highlight.SetActive(false);
            }
        }

        private sealed class FortNodeView
        {
            public RectTransform Root;
            public Button Hit;
            public Image Glow;
            public RectTransform GlowBox;
            public Image FortModel;
            public RectTransform FortModelBox;
            public GameObject PressHighlight;
            public Image Art;
            public Text Number;
            public RectTransform ArtBox;
            public Image Flag;
            public RectTransform FlagBox;
            public GameObject LockBadge;
            public RectTransform StarRow;
            public Image[] Stars;
            public NodeDef Node;
            public float BaseX;
            public float BaseY;
        }

        [RequireComponent(typeof(CanvasRenderer))]
        private sealed class MapPathGraphic : MaskableGraphic
        {
            private readonly List<Vector2> _controlPts = new List<Vector2>(32);
            private readonly List<Vector2> _samples = new List<Vector2>(512);
            private readonly List<Vector2> _normals = new List<Vector2>(512);
            private const int Subdivisions = 14;
            private const float BorderWidth = 28f;
            private const float SandWidth = 20f;

            public void SetStops(List<Vector2> stops)
            {
                _controlPts.Clear();
                if (stops != null)
                {
                    for (int i = 0; i < stops.Count; i++) _controlPts.Add(stops[i]);
                }
                SetVerticesDirty();
            }

            protected override void OnPopulateMesh(VertexHelper vh)
            {
                vh.Clear();
                if (_controlPts.Count < 2) return;

                _samples.Clear();
                _normals.Clear();
                int n = _controlPts.Count;
                for (int i = 0; i < n - 1; i++)
                {
                    Vector2 p0 = i > 0 ? _controlPts[i - 1] : _controlPts[0];
                    Vector2 p1 = _controlPts[i];
                    Vector2 p2 = _controlPts[i + 1];
                    Vector2 p3 = i + 2 < n ? _controlPts[i + 2] : _controlPts[n - 1];

                    int steps = i == n - 2 ? Subdivisions + 1 : Subdivisions;
                    for (int s = 0; s < steps; s++)
                    {
                        float t = (float)s / Subdivisions;
                        float t2 = t * t;
                        float t3 = t2 * t;
                        Vector2 pt = 0.5f * (
                            (2f * p1) +
                            (-p0 + p2) * t +
                            (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 +
                            (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
                        _samples.Add(pt);
                    }
                }

                if (_samples.Count < 2) return;
                for (int i = 0; i < _samples.Count; i++)
                {
                    Vector2 prev = _samples[Mathf.Max(0, i - 1)];
                    Vector2 next = _samples[Mathf.Min(_samples.Count - 1, i + 1)];
                    Vector2 dir = next - prev;
                    float len = dir.magnitude;
                    Vector2 nrm = len > 0.0001f ? new Vector2(-dir.y / len, dir.x / len) : Vector2.right;
                    _normals.Add(nrm);
                }

                AddRibbon(vh, BorderWidth * 0.5f, PaintedUi.MapPathEdge);
                AddRibbon(vh, SandWidth * 0.5f, PaintedUi.MapPathSand);
            }

            private void AddRibbon(VertexHelper vh, float halfWidth, Color32 col)
            {
                int baseIdx = vh.currentVertCount;
                for (int i = 0; i < _samples.Count; i++)
                {
                    Vector2 p = _samples[i];
                    Vector2 offset = _normals[i] * halfWidth;
                    UIVertex vL = UIVertex.simpleVert;
                    vL.position = new Vector3(p.x - offset.x, p.y - offset.y, 0f);
                    vL.color = col;
                    vh.AddVert(vL);

                    UIVertex vR = UIVertex.simpleVert;
                    vR.position = new Vector3(p.x + offset.x, p.y + offset.y, 0f);
                    vR.color = col;
                    vh.AddVert(vR);
                }
                for (int i = 0; i < _samples.Count - 1; i++)
                {
                    int v0 = baseIdx + i * 2;
                    vh.AddTriangle(v0, v0 + 1, v0 + 3);
                    vh.AddTriangle(v0, v0 + 3, v0 + 2);
                }
            }
        }

        private sealed class PathSegmentView
        {
            public GameObject Root;
            public Image[] Dashes;
        }

        private sealed class ChapterHeadingView
        {
            public RectTransform Root;
            public Text Label;
        }

        private readonly List<NodeDef> _nodes = new List<NodeDef>(MaxCampaignLevel);
        private readonly List<float> _nodeY = new List<float>(MaxCampaignLevel);
        private readonly List<float> _chapterHeaderY = new List<float>(10);
        private readonly List<float> _chapterBandY = new List<float>(10);
        private readonly List<int> _chapterNumbers = new List<int>(10);
        private float _contentHeight;
        private FortNodeView _currentFort;
        private float _bobTime;
        private string _nextNodeId;
        private bool _allCaptured;
        private bool _needsCenter = true;

        private readonly bool _painted;
        private readonly RawImage _mapBgTiled;
        private readonly MapPathGraphic _mapPath;
        private readonly List<Vector2> _pathStopsScratch = new List<Vector2>(32);
        private int _lastPathFirst = -1;
        private int _lastPathLast = -1;
        private int _lastMapLand = -1;
        private readonly ScrollRect _scroll;
        private readonly RectTransform _viewport;
        private readonly RectTransform _content;
        private readonly Text _starsText;
        private readonly Text _coinsText;
        private readonly Text _finishedText;

        private readonly RectTransform _purseGroup;
        private readonly Image _purseArt;
        private readonly RectTransform _incomeBadge;
        private readonly Text _incomeText;
        private int _incomeRate, _incomeAmount = -1;
        private readonly UiButton _purseButton;
        private readonly UiButton _collectButton;

        private readonly Image[] _miniRoster = new Image[12];
        private readonly RectTransform _toastRoot;
        private readonly Text _toastText;
        private float _toastTimer;

        private FortNodeView _shakingNode;
        private float _shakeTimer;

        private readonly FortNodeView[] _fortPool = new FortNodeView[MaxFortPool];
        private readonly PathSegmentView[] _pathPool = new PathSegmentView[MaxPathSegments];
        private readonly ChapterHeadingView[] _chapterPool = new ChapterHeadingView[MaxChapterHeadings];
        private readonly Image[] _terrainPool = new Image[MaxTerrainBands];

        private static readonly string[] MiniUnits = new string[]
        {
            "E01", "E02", "E03",
            "E04", "G01", "G02",
            "G03", "G04", "F01",
            "F02", "F03", "F04"
        };

        private static readonly float[] MiniX = new float[] { 0.229f, 0.500f, 0.771f };
        private static readonly float[] MiniY = new float[] { 0.357f, 0.514f, 0.672f, 0.828f };

        public UiButton SettingsButton { get; }
        public UiButton NextButton { get; }
        public UiButton PurseButton { get { return _purseButton; } }
        public UiButton CollectButton { get { return _collectButton; } }
        public UiButton BookCaseButton { get; }
        public UiButton BookButton { get; }

        public int ActiveFortPoolCount { get { return _fortPool.Length; } }

        public Button FindVisibleFortButton(string nodeId)
        {
            for (int i = 0; i < _fortPool.Length; i++)
            {
                if (_fortPool[i].Root.gameObject.activeSelf && _fortPool[i].Node != null && string.Equals(_fortPool[i].Node.Id, nodeId, StringComparison.Ordinal))
                {
                    return _fortPool[i].Hit;
                }
            }
            return null;
        }

        public MapScreen(UiKit kit, IUiHost host, RectTransform parent) : base(kit, host)
        {
            _painted = PaintedLook.PaintedInterface;
            if (_painted)
            {
                // Calm meadow backdrop (or Resources/Painted/Ground/map_<land>), never the battle board.
                Root = Kit.Screen("MapScreen", parent, null, PaintedUi.MeadowBg);

                RectTransform mapBgRt = UiKit.Rect("MapBgTiled", Root);
                UiKit.Stretch(mapBgRt);
                _mapBgTiled = mapBgRt.gameObject.AddComponent<RawImage>();
                _mapBgTiled.texture = PaintedUi.MapBackgroundTexture(1);
                _mapBgTiled.color = Color.white;
                _mapBgTiled.raycastTarget = false;
                _lastMapLand = 0;

                // Full-height scrolling meadow map between top bar and bottom tray.
                RectTransform mapArea = UiKit.Rect("ClothArea", Root);
                mapArea.anchorMin = new Vector2(0f, 0f);
                mapArea.anchorMax = new Vector2(1f, 1f);
                mapArea.offsetMin = new Vector2(0f, 144f);
                mapArea.offsetMax = new Vector2(0f, -92f);

                _viewport = UiKit.Rect("MapViewport", mapArea);
                UiKit.Stretch(_viewport);
                Image hitArea = _viewport.gameObject.AddComponent<Image>();
                hitArea.color = new Color(0f, 0f, 0f, 0f);
                hitArea.raycastTarget = true;
                _viewport.gameObject.AddComponent<RectMask2D>().softness = new Vector2Int(0, 28);

                _content = UiKit.Rect("MapContent", _viewport);
                _content.anchorMin = new Vector2(0.5f, 1f);
                _content.anchorMax = new Vector2(0.5f, 1f);
                _content.pivot = new Vector2(0.5f, 1f);
                _content.sizeDelta = new Vector2(UiKit.W, 600f);
                _content.anchoredPosition = Vector2.zero;

                // Smooth wide sand winding road drawn strictly underneath the stops.
                RectTransform pathRt = UiKit.Rect("SmoothMapPath", _content);
                pathRt.anchorMin = new Vector2(0f, 1f);
                pathRt.anchorMax = new Vector2(0f, 1f);
                pathRt.pivot = new Vector2(0f, 1f);
                pathRt.anchoredPosition = Vector2.zero;
                pathRt.sizeDelta = new Vector2(UiKit.W, 600f);
                _mapPath = pathRt.gameObject.AddComponent<MapPathGraphic>();
                _mapPath.raycastTarget = false;

                _scroll = _viewport.gameObject.AddComponent<ScrollRect>();
                _scroll.viewport = _viewport;
                _scroll.content = _content;
                _scroll.horizontal = false;
                _scroll.vertical = true;
                _scroll.movementType = ScrollRect.MovementType.Clamped;
                _scroll.inertia = true;
                _scroll.decelerationRate = 0.135f;
                _scroll.scrollSensitivity = 20f;
                _scroll.onValueChanged.AddListener(_ => { UpdateMapBgScroll(); UpdateVisibleWindow(); });

                BuildPools();
                pathRt.SetAsFirstSibling();

                // Locked feedback plate tucked into bottom-left above tray (V2 Map 03).
                _toastRoot = Kit.Box("LockedToast", mapArea, 12f, 0f, 212f, 44f);
                _toastRoot.anchorMin = new Vector2(0f, 0f);
                _toastRoot.anchorMax = new Vector2(0f, 0f);
                _toastRoot.pivot = new Vector2(0f, 0f);
                _toastRoot.sizeDelta = new Vector2(212f, 44f);
                _toastRoot.anchoredPosition = new Vector2(12f, 10f);
                SiegeFrame.Add(_toastRoot, "dark");
                _toastText = Kit.Label(_toastRoot, null, 12f, 4f, 188f, 36f, 12.5f, false, PaintedUi.InkLight, TextAnchor.MiddleCenter, true);
                _toastRoot.gameObject.SetActive(false);

                // Top header bar: soft dark shade strip, pills for stars/coins, square gear button, title pill.
                RectTransform topShade = UiKit.Rect("TopHeaderShade", Root);
                topShade.anchorMin = new Vector2(0f, 1f);
                topShade.anchorMax = new Vector2(1f, 1f);
                topShade.pivot = new Vector2(0.5f, 1f);
                topShade.sizeDelta = new Vector2(0f, 94f);
                topShade.anchoredPosition = Vector2.zero;
                var topShadeImg = topShade.gameObject.AddComponent<Image>();
                topShadeImg.color = new Color(0.11f, 0.18f, 0.10f, 0.48f);
                topShadeImg.raycastTarget = false;

                RectTransform topBar = Kit.Block("Top", Root, UiEdge.Top);
                Kit.PaintedImg(topBar, "StarsPill", "pill_dark", 12f, 12f, 96f, 38f);
                Kit.PaintedImg(topBar, "StarsIcon", "ic_star", 20f, 20f, 22f, 22f, preserveAspect: true);
                _starsText = Kit.Label(topBar, null, 45f, 12f, 54f, 38f, 16.5f, true, PaintedUi.InkLight, TextAnchor.MiddleCenter, false);

                Kit.PaintedImg(topBar, "CoinsPill", "pill_dark", 116f, 12f, 114f, 38f);
                Kit.PaintedImg(topBar, "CoinsIcon", "ic_coin", 124f, 20f, 22f, 22f, preserveAspect: true);
                _coinsText = Kit.Label(topBar, null, 149f, 12f, 72f, 38f, 16.5f, true, PaintedUi.InkLight, TextAnchor.MiddleCenter, false);

                SettingsButton = Kit.PaintedButton(topBar, "btn_settings", "btn_settings", null, 304f, 10f, 44f, 44f, () => Host.Open(UiPage.Settings));

                Kit.PaintedImg(topBar, "TitlePill", "pill_dark", 60f, 56f, 240f, 34f);
                Kit.Label(topBar, "map.title", 74f, 56f, 212f, 34f, 17.5f, true, PaintedUi.InkLight, TextAnchor.MiddleCenter, true);

                // Full-width bottom tray.
                RectTransform trayBg = UiKit.Rect("BottomPanel", Root);
                trayBg.anchorMin = new Vector2(0f, 0f);
                trayBg.anchorMax = new Vector2(1f, 0f);
                trayBg.pivot = new Vector2(0.5f, 0f);
                trayBg.sizeDelta = new Vector2(0f, 144f);
                trayBg.anchoredPosition = Vector2.zero;
                var trayImg = trayBg.gameObject.AddComponent<Image>();
                PaintedUi.ApplySliced(trayImg, "tray");
                trayImg.raycastTarget = true;

                RectTransform bottomBar = Kit.Block("Bottom", Root, UiEdge.Bottom);

                // Idle coins button (keeps container_purse_1 name for tests; shows coin pile, no purse).
                _purseGroup = UiKit.Rect("PurseGroup", bottomBar);
                UiKit.Stretch(_purseGroup);
                _incomeBadge = Kit.Box("Income", _purseGroup, 12f, 643f, 94f, 20f);
                Kit.PaintedImg(_incomeBadge, "IncomeBg", "pill_dark", 0f, 0f, 94f, 20f);
                Kit.PaintedImg(_incomeBadge, "IncomeCoin", "ic_coin", 8f, 2f, 16f, 16f, preserveAspect: true);
                _incomeText = Kit.Label(_incomeBadge, null, 28f, 0f, 58f, 20f, 12f, true, PaintedUi.InkLight, TextAnchor.MiddleCenter, false);
                _purseButton = Kit.PaintedButton(_purseGroup, "container_purse_1", "pill_dark", "pill_dark_pressed", 12f, 666f, 94f, 50f, () => Host.Open(UiPage.IdleClaim), SfxCue.S12_ClothOpen);
                _purseArt = Kit.PaintedImg(_purseButton.Content, "CoinsPile", "ic_coins_pile", 27f, 5f, 40f, 40f, preserveAspect: true);
                _collectButton = Kit.Tag(_purseGroup, "idle.claim", 12f, 722f, 94f, 46f, () => Host.Open(UiPage.IdleClaim), 12.5f);

                // Roster card button (keeps container_mini_case name for tests; uses painted portraits).
                BookCaseButton = Kit.PaintedButton(bottomBar, "container_mini_case", "card", null, 254f, 664f, 94f, 52f, () => Host.Open(UiPage.Book, "troops"), SfxCue.S12_ClothOpen);
                for (int i = 0; i < 12; i++)
                {
                    float mx = 8f + (i % 6) * 13.5f;
                    float my = 5f + (i / 6) * 21f;
                    RectTransform prt = Kit.Box("Mini_" + MiniUnits[i], BookCaseButton.Content, mx, my, 12f, 19f);
                    var pImg = prt.gameObject.AddComponent<Image>();
                    pImg.sprite = PaintedUi.UnitPortraitSprite(MiniUnits[i]);
                    pImg.preserveAspect = true;
                    pImg.raycastTarget = false;
                    _miniRoster[i] = pImg;
                }
                BookButton = Kit.Tag(bottomBar, "book.title", 254f, 722f, 94f, 46f, () => Host.Open(UiPage.Book, "troops"), 12.5f);

                // Main button (Next) centered in tray.
                NextButton = Kit.Main(bottomBar, "map.next", 114f, 678f, 132f, 72f, OnNextPressed);
                _finishedText = Kit.Label(bottomBar, "map.finished", 114f, 678f, 132f, 72f, 14f, true, PaintedUi.InkLight, TextAnchor.MiddleCenter, true);
                _finishedText.gameObject.SetActive(false);

                RebuildLayout(Host.Session);
                UpdateMapBgScroll();
                return;
            }

            Root = Kit.Screen("MapScreen", parent, "scene_table", new Color32(0x53, 0x3A, 0x26, 0xFF));

            // Middle cloth area sits from top down to the walnut tray at bottom (178 dp tall).
            RectTransform clothArea = UiKit.Rect("ClothArea", Root);
            clothArea.anchorMin = new Vector2(0.5f, 0f);
            clothArea.anchorMax = new Vector2(0.5f, 1f);
            clothArea.pivot = new Vector2(0.5f, 0.5f);
            clothArea.sizeDelta = new Vector2(UiKit.W, 0f);
            clothArea.offsetMin = new Vector2(-UiKit.W * 0.5f, 178f);
            clothArea.offsetMax = new Vector2(UiKit.W * 0.5f, 0f);

            // Cloth art stretches cleanly between roll and hem.
            RectTransform clothRt = UiKit.Rect("Cloth", clothArea);
            clothRt.anchorMin = Vector2.zero;
            clothRt.anchorMax = Vector2.one;
            clothRt.offsetMin = new Vector2(-24f, -2f);
            clothRt.offsetMax = new Vector2(24f, 8f);
            Image clothImg = clothRt.gameObject.AddComponent<Image>();
            clothImg.sprite = UiKit.Sprite("container_map_cloth");
            clothImg.raycastTarget = false;

            // Scroll viewport strictly inside cloth: under roll + title, above hem.
            _viewport = UiKit.Rect("MapViewport", clothArea);
            _viewport.anchorMin = Vector2.zero;
            _viewport.anchorMax = Vector2.one;
            _viewport.offsetMin = new Vector2(0f, 54f);
            _viewport.offsetMax = new Vector2(0f, -126f);
            Image vpHit = _viewport.gameObject.AddComponent<Image>();
            vpHit.color = new Color(0f, 0f, 0f, 0f);
            vpHit.raycastTarget = true;
            _viewport.gameObject.AddComponent<RectMask2D>().softness = new Vector2Int(0, 56);

            _content = UiKit.Rect("MapContent", _viewport);
            _content.anchorMin = new Vector2(0.5f, 1f);
            _content.anchorMax = new Vector2(0.5f, 1f);
            _content.pivot = new Vector2(0.5f, 1f);
            _content.sizeDelta = new Vector2(UiKit.W, 600f);
            _content.anchoredPosition = Vector2.zero;

            _scroll = _viewport.gameObject.AddComponent<ScrollRect>();
            _scroll.viewport = _viewport;
            _scroll.content = _content;
            _scroll.horizontal = false;
            _scroll.vertical = true;
            _scroll.movementType = ScrollRect.MovementType.Clamped;
            _scroll.inertia = true;
            _scroll.decelerationRate = 0.135f;
            _scroll.scrollSensitivity = 20f;
            _scroll.onValueChanged.AddListener(_ => UpdateVisibleWindow());

            BuildPools();

            // Locked feedback strip pinned inside lower cloth above hem.
            _toastRoot = Kit.Box("LockedToast", clothArea, 34f, 0f, 292f, 44f);
            _toastRoot.anchorMin = new Vector2(0.5f, 0f);
            _toastRoot.anchorMax = new Vector2(0.5f, 0f);
            _toastRoot.pivot = new Vector2(0.5f, 0f);
            _toastRoot.sizeDelta = new Vector2(292f, 44f);
            _toastRoot.anchoredPosition = new Vector2(0f, 42f);
            Kit.Img(_toastRoot, "title_plaque_linen", 0f, 0f, 292f, 44f, Shade.Soft);
            _toastText = Kit.Label(_toastRoot, null, 24f, 4f, 244f, 36f, 13.5f, false, Ink.Dark, TextAnchor.MiddleCenter, true);
            _toastRoot.gameObject.SetActive(false);

            // Top bar pinned on the cloth under the paper roll.
            RectTransform top = Kit.Block("Top", Root, UiEdge.Top);
            Kit.Img(top, "icon_star_full", 42f, 58f, 20f, 20f, Shade.Soft);
            _starsText = Kit.Label(top, null, 67f, 55f, 48f, 26f, 18f, true, Ink.Dark, TextAnchor.MiddleLeft, false);
            Kit.Img(top, "icon_coin", 112f, 58f, 20f, 20f, Shade.Soft);
            _coinsText = Kit.Label(top, null, 137f, 55f, 56f, 26f, 18f, true, Ink.Dark, TextAnchor.MiddleLeft, false);
            SettingsButton = Kit.Tag(top, "settings.title", 196f, 52f, 122f, 36f, () => Host.Open(UiPage.Settings), 13f);
            Kit.Label(top, "map.title", 40f, 95f, 280f, 28f, 21f, true, Ink.Dark, TextAnchor.MiddleCenter, false);

            // Bottom block on the walnut table.
            RectTransform bot = Kit.Block("Bottom", Root, UiEdge.Bottom);
            Kit.Fill(bot, 0f, 602f, UiKit.W, 14f, new Color32(20, 12, 6, 95));

            // Purse (shown only once idle income is unlocked).
            _purseGroup = UiKit.Rect("PurseGroup", bot);
            UiKit.Stretch(_purseGroup);
            _purseButton = Kit.PartButton(_purseGroup, "container_purse_1", 22f, 618f, 52f, 52f, () => Host.Open(UiPage.IdleClaim), Shade.Hud, SfxCue.S12_ClothOpen);
            _purseArt = _purseButton.Art;
            _incomeBadge = Kit.Box("Income", _purseGroup, 43f, 650f, 54f, 20f);
            Kit.Fill(_incomeBadge, 0f, 0f, 54f, 20f, Ink.Dark);
            Kit.Img(_incomeBadge, "icon_coin", 1f, 2f, 16f, 16f, Shade.Soft);
            _incomeText = Kit.Label(_incomeBadge, null, 18f, 0f, 35f, 20f, 12f, true, Ink.Linen, TextAnchor.MiddleCenter, false);
            _collectButton = Kit.Tag(_purseGroup, "idle.claim", 12f, 678f, 90f, 34f, () => Host.Open(UiPage.IdleClaim), 13f);

            // Collection mini case with 12 miniature slots.
            BookCaseButton = Kit.PartButton(bot, "container_mini_case", 286f, 612f, 48f, 58f, () => Host.Open(UiPage.Book, "troops"), Shade.Hud, SfxCue.S12_ClothOpen);
            for (int i = 0; i < 12; i++)
            {
                float mx = 286f + MiniX[i % 3] * 48f;
                float my = 612f + MiniY[i / 3] * 58f;
                _miniRoster[i] = Kit.Img(bot, "unit_" + MiniUnits[i], mx - 4.5f, my - 5f, 9f, 10f, Shade.None, true);
            }
            BookButton = Kit.Tag(bot, "book.title", 240f, 678f, 110f, 34f, () => Host.Open(UiPage.Book, "troops"), 13f);

            // Main button or finished message.
            NextButton = Kit.Main(bot, "map.next", 102f, 618f, 156f, 52f, OnNextPressed);
            _finishedText = Kit.Label(bot, "map.finished", 92f, 616f, 176f, 56f, 15f, true, Ink.Linen, TextAnchor.MiddleCenter, true);
            _finishedText.gameObject.SetActive(false);

            RebuildLayout(Host.Session);
        }

        private void BuildPools()
        {
            for (int i = 0; i < MaxTerrainBands; i++)
            {
                if (_painted)
                {
                    RectTransform empty = UiKit.Rect("Terrain_" + i, _content);
                    var dummy = empty.gameObject.AddComponent<Image>();
                    dummy.enabled = false;
                    dummy.raycastTarget = false;
                    empty.gameObject.SetActive(false);
                    _terrainPool[i] = dummy;
                    continue;
                }
                Image img = Kit.Img(_content, "bit_map_terrain_" + i, 0f, 0f, UiKit.W, 600f, Shade.None, false);
                img.enabled = img.sprite != null;
                img.transform.parent.gameObject.SetActive(false);
                _terrainPool[i] = img;
                for (int j = 0; j < 5; j++)
                {
                    float x = j % 2 == 0 ? 282f : 42f;
                    Image landmark = Kit.Img((RectTransform)img.transform.parent, "fort_mini",
                        x, 104f + j * 4f * StepY, 36f, 32f, contain: true);
                    landmark.color = new Color(0.67f, 0.51f, 0.34f, 0.38f);
                }
            }

            for (int i = 0; i < MaxPathSegments; i++)
            {
                RectTransform segRt = UiKit.Rect("PathSeg_" + i, _content);
                segRt.anchorMin = new Vector2(0f, 1f);
                segRt.anchorMax = new Vector2(0f, 1f);
                segRt.pivot = new Vector2(0f, 1f);
                segRt.anchoredPosition = Vector2.zero;
                segRt.sizeDelta = Vector2.zero;
                var dashes = new Image[DashesPerSegment];
                for (int d = 0; d < DashesPerSegment; d++)
                {
                    RectTransform drt = UiKit.Rect("Dash_" + d, segRt);
                    drt.anchorMin = new Vector2(0f, 1f);
                    drt.anchorMax = new Vector2(0f, 1f);
                    drt.pivot = new Vector2(0.5f, 0.5f);
                    drt.sizeDelta = new Vector2(_painted ? 10f : 8f, _painted ? 4.5f : 3.6f);
                    var di = drt.gameObject.AddComponent<Image>();
                    di.color = _painted ? (Color)PaintedUi.PathLocked : LockedDashColor;
                    di.raycastTarget = false;
                    dashes[d] = di;
                }
                segRt.gameObject.SetActive(false);
                _pathPool[i] = new PathSegmentView { Root = segRt.gameObject, Dashes = dashes };
            }

            for (int i = 0; i < MaxChapterHeadings; i++)
            {
                RectTransform hrt = Kit.Box("Chapter_" + i, _content, 50f, 0f, 260f, 32f);
                if (_painted)
                {
                    Kit.PaintedImg(hrt, "ChapterPill", "pill_dark", 0f, 0f, 260f, 32f);
                }
                else
                {
                    Kit.Fill(hrt, 0f, 30f, 260f, 1.5f, new Color32(124, 96, 62, 110));
                    Kit.Fill(hrt, 0f, 0f, 260f, 1.5f, new Color32(124, 96, 62, 110));
                }
                Text lbl = Kit.Label(hrt, null, 10f, 2f, 240f, 28f, 14f, true, _painted ? (Color)PaintedUi.InkLight : Ink.WalnutDark, TextAnchor.MiddleCenter, false);
                hrt.gameObject.SetActive(false);
                _chapterPool[i] = new ChapterHeadingView { Root = hrt, Label = lbl };
            }

            for (int i = 0; i < MaxFortPool; i++)
            {
                RectTransform rt = Kit.Box("FortSlot_" + i, _content, 0f, 0f, 84f, 94f);
                Image glow = null;
                RectTransform glowBox = null;
                Image fortModel = null;
                RectTransform fortModelBox = null;
                GameObject pressHighlight = null;
                Image art;
                RectTransform artBox;
                Image flag;
                RectTransform flagBox;
                GameObject lockBadge = null;
                Text number;
                RectTransform starRow;
                Image[] stars = new Image[3];

                if (_painted)
                {
                    // Gold ring glow drawn behind the active "next" stop.
                    glow = Kit.PaintedImg(rt, "NextGlow", "map_stop_glow", -4f, -2f, 92f, 88f, preserveAspect: true);
                    glowBox = (RectTransform)glow.transform.parent;
                    glowBox.gameObject.SetActive(false);

                    // Miniature fort silhouette drawn above the current active stop (V2 Map 01).
                    fortModelBox = Kit.Box("FortModel", rt, 4f, -26f, 76f, 44f);
                    fortModel = fortModelBox.gameObject.AddComponent<Image>();
                    fortModel.sprite = SiegeFrame.Get("node_fort");
                    fortModel.preserveAspect = true;
                    fortModel.raycastTarget = false;
                    fortModelBox.gameObject.SetActive(false);

                    // Four-corner press highlight shown while finger holds a stop (V2 Map 02).
                    RectTransform pressRt = Kit.Box("PressHighlight", rt, 10f, 8f, 64f, 64f);
                    Image pressImg = pressRt.gameObject.AddComponent<Image>();
                    pressImg.sprite = SiegeFrame.Get("node_press");
                    pressImg.preserveAspect = true;
                    pressImg.raycastTarget = false;
                    pressHighlight = pressRt.gameObject;
                    pressHighlight.SetActive(false);

                    // V2 stop medallion (completed circle / red next badge / locked octagon).
                    art = Kit.PaintedImg(rt, "StoneStop", "map_stop_stone", 16f, 15f, 52f, 52f, preserveAspect: true);
                    art.sprite = SiegeFrame.Get("node_done");
                    artBox = (RectTransform)art.transform.parent;

                    flag = Kit.PaintedImg(rt, "Flag", "ic_flag", 41f, -6f, 24f, 28f, preserveAspect: true);
                    flagBox = (RectTransform)flag.transform.parent;
                    flagBox.gameObject.SetActive(false);

                    number = Kit.Label(artBox, null, 4f, 8f, 44f, 34f, 18f, true, PaintedUi.InkDark, TextAnchor.MiddleCenter, false);

                    // Padlock badge on locked stops.
                    RectTransform lRt = Kit.Box("LockBadge", rt, 50f, 52f, 22f, 22f);
                    Kit.PaintedImg(lRt, "LockPill", "pill_dark", 0f, 0f, 22f, 22f);
                    Kit.PaintedImg(lRt, "LockIcon", "ic_lock", 4f, 4f, 14f, 14f, preserveAspect: true);
                    lockBadge = lRt.gameObject;
                    lockBadge.SetActive(false);

                    // Done stops show stars inside a dark pill directly beneath the stone.
                    starRow = Kit.Box("Stars", rt, 14f, 68f, 56f, 20f);
                    Kit.PaintedImg(starRow, "StarsPill", "pill_dark", 0f, 0f, 56f, 20f);
                    for (int s = 0; s < 3; s++)
                    {
                        stars[s] = Kit.PaintedImg(starRow, "Star_" + s, "ic_star", 5f + s * 16f, 3f, 14f, 14f, preserveAspect: true);
                    }
                }
                else
                {
                    art = Kit.Img(rt, "fort_gate", 13f, 8f, 58f, 50f, Shade.Soft, true);
                    artBox = (RectTransform)art.transform.parent;

                    flag = Kit.Img(rt, "bit_map_flag", 18f, -20f, 34f, 38f, Shade.None, true);
                    flag.enabled = flag.sprite != null;
                    flagBox = (RectTransform)flag.transform.parent;
                    flagBox.gameObject.SetActive(false);

                    Image sign = Kit.Img(rt, "title_plaque_linen", 25f, 53f, 34f, 16f, Shade.Soft);
                    number = Kit.Label((RectTransform)sign.transform.parent, null, 3f, 0f, 28f, 16f, 11f, true, Ink.Dark, wrap: false);
                    starRow = Kit.Box("Stars", rt, 16f, 60f, 52f, 16f);
                    for (int s = 0; s < 3; s++)
                    {
                        stars[s] = Kit.Img(starRow, "icon_star_full", s * 18f, 0f, 16f, 16f, Shade.None, true);
                    }
                }

                Button hit = Kit.Hit(rt, "Hit", 6f, 2f, 72f, 74f, null, SfxCue.S09_Press);
                if (pressHighlight != null)
                {
                    var pressIndicator = hit.gameObject.AddComponent<FortPressIndicator>();
                    pressIndicator.Highlight = pressHighlight;
                }
                var view = new FortNodeView
                {
                    Root = rt,
                    Hit = hit,
                    Glow = glow,
                    GlowBox = glowBox,
                    FortModel = fortModel,
                    FortModelBox = fortModelBox,
                    PressHighlight = pressHighlight,
                    Art = art,
                    Number = number,
                    ArtBox = artBox,
                    Flag = flag,
                    FlagBox = flagBox,
                    LockBadge = lockBadge,
                    StarRow = starRow,
                    Stars = stars
                };
                FortNodeView captured = view;
                hit.onClick.AddListener(() => OnFortTapped(captured));
                rt.gameObject.SetActive(false);
                _fortPool[i] = view;
            }
        }

        private void RebuildLayout(GameSession session)
        {
            _nodes.Clear();
            _nodeY.Clear();
            _chapterHeaderY.Clear();
            _chapterBandY.Clear();
            _chapterNumbers.Clear();

            if (session != null && session.Catalog != null && session.Catalog.Nodes != null)
            {
                IReadOnlyList<NodeDef> all = session.Catalog.Nodes;
                for (int i = 0; i < all.Count; i++)
                {
                    NodeDef n = all[i];
                    if (n == null || n.Level < 1 || n.Level > MaxCampaignLevel) continue;
                    if (string.Equals(n.ReleaseBand, "RESERVE", StringComparison.OrdinalIgnoreCase)) continue;
                    _nodes.Add(n);
                }
                _nodes.Sort((a, b) => a.Level.CompareTo(b.Level));
            }

            float step = _painted ? PaintedStepY : StepY;
            float y = _painted ? 88f : TopPadY;
            int lastChapter = -1;
            // Assign y top-to-bottom in reverse level order so Level 1 is at bottom and Level 200 at top.
            for (int i = _nodes.Count - 1; i >= 0; i--)
            {
                NodeDef n = _nodes[i];
                if (lastChapter != n.Chapter)
                {
                    if (lastChapter != -1) y += 18f;
                    _chapterNumbers.Add(n.Chapter);
                    _chapterHeaderY.Add(y);
                    _chapterBandY.Add(y + ChapterGapY - 12f);
                    y += ChapterGapY;
                    lastChapter = n.Chapter;
                }
                _nodeY.Add(y);
                y += step;
            }
            _nodeY.Reverse();

            _contentHeight = Mathf.Max(520f, y + (_painted ? PaintedBottomPadY : BottomPadY));
            _content.sizeDelta = new Vector2(UiKit.W, _contentHeight);
            if (_painted && _mapPath != null)
            {
                _mapPath.rectTransform.sizeDelta = new Vector2(UiKit.W, _contentHeight);
                _lastPathFirst = -1;
                _lastPathLast = -1;
            }
        }

        public override void Show(bool on)
        {
            bool wasOpen = IsOpen;
            base.Show(on);
            if (on && !wasOpen) _needsCenter = true;
        }

        public override void Refresh(string arg = null)
        {
            GameSession session = Host.Session;
            if (session == null) return;

            if (_nodes.Count == 0) RebuildLayout(session);

            int totalStars = 0;
            bool allDone = _nodes.Count > 0;
            for (int i = 0; i < _nodes.Count; i++)
            {
                int st = session.Progress.GetBestStars(_nodes[i].Id);
                totalStars += st;
                if (st < 2) allDone = false;
            }
            _allCaptured = allDone;
            _nextNodeId = FindNextCampaignNodeId(session);

            _starsText.text = Kit.Loc.FormatNumber(totalStars);
            _coinsText.text = Kit.Loc.FormatNumber(session.Progress.Coins);

            // Purse visibility and fill stage.
            bool idleUnlocked = session.Progress.IsIdleUnlocked(session.Catalog.Economy);
            _purseGroup.gameObject.SetActive(idleUnlocked);
            if (idleUnlocked)
            {
                _incomeRate = IdleClaimScreen.Rate(session);
                UpdateIncome(session);
                if (!_painted)
                {
                    string pursePart = PickPursePart(session);
                    _purseButton.Rest = UiKit.Sprite(pursePart);
                    _purseArt.sprite = _purseButton.Rest;
                    Transform sh = _purseButton.transform.Find("Shadow");
                    if (sh != null) sh.GetComponent<Image>().sprite = UiKit.Sprite(pursePart + "_s");
                }
            }

            if (_painted && _mapBgTiled != null)
            {
                NodeDef nextNode = FindNodeById(_nextNodeId);
                int landIdx = BattleGround.RegionOf(nextNode != null ? nextNode.Level : 1);
                if (landIdx != _lastMapLand)
                {
                    _lastMapLand = landIdx;
                    _mapBgTiled.texture = PaintedUi.MapBackgroundTexture(nextNode != null ? nextNode.Level : 1);
                }
                UpdateMapBgScroll();
            }

            // Mini collection roster silhouettes.
            int highestLevel = session.Progress.GetHighestUnlockedLevel(session.Catalog);
            List<string> unlockedUnits = UnlockRules.GetUnlockedUnits(highestLevel);
            for (int i = 0; i < MiniUnits.Length; i++)
            {
                bool has = unlockedUnits.Contains(MiniUnits[i]);
                _miniRoster[i].color = has ? Color.white : (_painted ? new Color(0.18f, 0.18f, 0.18f, 0.45f) : new Color(0.85f, 0.89f, 0.82f, 0.50f));
            }

            NextButton.gameObject.SetActive(!_allCaptured);
            _finishedText.gameObject.SetActive(_allCaptured);

            if (_needsCenter)
            {
                CenterOnNextFort();
                _needsCenter = false;
            }

            UpdateVisibleWindow();
        }

        private void UpdateIncome(GameSession session)
        {
            int amount = IdleClaimScreen.Preview(session, _incomeRate, out _);
            if (amount == _incomeAmount) return;
            _incomeAmount = amount;
            _incomeBadge.gameObject.SetActive(amount > 0);
            if (amount > 0) _incomeText.text = Kit.Loc.FormatNumber(amount);
        }

        public override void Tick(float dt)
        {
            if (_purseGroup.gameObject.activeSelf && Host.Session != null) UpdateIncome(Host.Session);
            if (_currentFort != null)
            {
                _bobTime += dt;
                float lift = Host.ReducedMotion ? 0f : 3f * Mathf.Sin(_bobTime * 2.4f);
                _currentFort.Root.anchoredPosition = new Vector2(_currentFort.BaseX, lift - _currentFort.BaseY);
            }
            if (_toastTimer > 0f)
            {
                _toastTimer -= dt;
                if (_toastTimer <= 0f)
                {
                    _toastTimer = 0f;
                    _toastRoot.gameObject.SetActive(false);
                }
            }

            if (_shakingNode != null)
            {
                if (Host.ReducedMotion)
                {
                    _shakingNode.Root.anchoredPosition = new Vector2(_shakingNode.BaseX, -_shakingNode.BaseY);
                    _shakingNode = null;
                    _shakeTimer = 0f;
                }
                else
                {
                    _shakeTimer += dt;
                    if (_shakeTimer >= ShakeSeconds)
                    {
                        _shakingNode.Root.anchoredPosition = new Vector2(_shakingNode.BaseX, -_shakingNode.BaseY);
                        _shakingNode = null;
                        _shakeTimer = 0f;
                    }
                    else
                    {
                        float p = _shakeTimer / ShakeSeconds;
                        float damp = 1f - p * p;
                        float dx = Mathf.Sin(p * Mathf.PI * 6f) * 6f * damp;
                        _shakingNode.Root.anchoredPosition = new Vector2(_shakingNode.BaseX + dx, -_shakingNode.BaseY);
                    }
                }
            }
        }

        private void CenterOnNextFort()
        {
            if (_nodes.Count == 0) return;
            int targetIdx = 0;
            if (!string.IsNullOrEmpty(_nextNodeId))
            {
                for (int i = 0; i < _nodes.Count; i++)
                {
                    if (string.Equals(_nodes[i].Id, _nextNodeId, StringComparison.Ordinal))
                    {
                        targetIdx = i;
                        break;
                    }
                }
            }
            float vpH = _viewport.rect.height;
            if (vpH < 10f) vpH = 442f;
            float maxScroll = Mathf.Max(0f, _contentHeight - vpH);
            float desiredTop = Mathf.Clamp(_nodeY[targetIdx] - vpH * 0.5f, 0f, maxScroll);
            _content.anchoredPosition = new Vector2(0f, desiredTop);
        }

        private void UpdateVisibleWindow()
        {
            GameSession session = Host.Session;
            if (session == null || _nodes.Count == 0) return;

            float vpH = _viewport.rect.height;
            if (vpH < 10f) vpH = 442f;
            float scrollTop = _content.anchoredPosition.y;
            float minY = scrollTop - 220f;
            float maxY = scrollTop + vpH + 220f;

            // Find index range visible (remember _nodeY is descending with index).
            int first = -1;
            int last = -1;
            for (int i = 0; i < _nodes.Count; i++)
            {
                float ny = _nodeY[i];
                if (ny >= minY && ny <= maxY)
                {
                    if (first < 0) first = i;
                    last = i;
                }
            }

            if (first < 0)
            {
                first = 0;
                last = Mathf.Min(_nodes.Count - 1, MaxFortPool - 1);
            }
            if (last - first + 1 > MaxFortPool)
            {
                last = first + MaxFortPool - 1;
            }

            _currentFort = null;
            int slot = 0;
            for (int i = first; i <= last && slot < MaxFortPool; i++, slot++)
            {
                NodeDef node = _nodes[i];
                FortNodeView v = _fortPool[slot];
                if (v == _shakingNode && v.Node != node)
                {
                    _shakingNode = null;
                    _shakeTimer = 0f;
                }
                if (v.Node != node)
                {
                    v.Number.text = Kit.Loc.FormatNumber(node.Level);
                    if (v.PressHighlight != null) v.PressHighlight.SetActive(false);
                }
                v.Node = node;
                bool unlocked = session.Progress.IsNodeUnlocked(node);
                bool isNext = !_allCaptured && string.Equals(node.Id, _nextNodeId, StringComparison.Ordinal);
                int stars = session.Progress.GetBestStars(node.Id);

                float cx = PathX[i % PathX.Length];
                float cy = _nodeY[i];
                v.BaseX = cx;
                v.BaseY = cy;
                v.Root.pivot = new Vector2(0.5f, 0.5f);
                v.Root.anchorMin = new Vector2(0f, 1f);
                v.Root.anchorMax = new Vector2(0f, 1f);
                v.Root.sizeDelta = new Vector2(84f, 88f);
                if (v != _shakingNode)
                {
                    v.Root.anchoredPosition = new Vector2(cx, -cy);
                }

                if (_painted)
                {
                    float sz = isNext ? 58f : 50f;
                    UiKit.Place(v.ArtBox, (84f - sz) * 0.5f, isNext ? 20f : (40f - sz * 0.5f), sz, sz);
                    string nodeSprite = !unlocked
                        ? "node_locked"
                        : (isNext ? "node_next" : (stars >= 2 ? "node_done" : "node_bridge"));
                    v.Art.sprite = SiegeFrame.Get(nodeSprite);
                    v.Art.color = Color.white;
                    UiKit.Place(v.Number.rectTransform, 4f, 5f, sz - 8f, sz - 12f);
                    v.Number.color = isNext
                        ? (Color)PaintedUi.InkLight
                        : (unlocked ? (Color)PaintedUi.InkDark : new Color32(0x2A, 0x21, 0x19, 0xB8));

                    if (v.FortModelBox != null)
                    {
                        v.FortModelBox.gameObject.SetActive(isNext);
                    }

                    if (v.GlowBox != null)
                    {
                        v.GlowBox.gameObject.SetActive(isNext);
                        if (isNext) UiKit.Place(v.GlowBox, -4f, -4f, 92f, 88f);
                    }

                    if (v.LockBadge != null)
                    {
                        v.LockBadge.SetActive(!unlocked);
                    }

                    v.FlagBox.gameObject.SetActive(unlocked);
                    if (unlocked)
                    {
                        if (isNext)
                        {
                            _currentFort = v;
                            UiKit.Place(v.FlagBox, 46f, -32f, 26f, 30f);
                        }
                        else
                        {
                            UiKit.Place(v.FlagBox, 44f, 0f, 19f, 22f);
                        }
                    }

                    bool showStars = unlocked && !isNext && stars > 0;
                    v.StarRow.gameObject.SetActive(showStars);
                    if (showStars)
                    {
                        UiKit.Place(v.StarRow, 14f, 68f, 56f, 20f);
                        for (int s = 0; s < 3; s++)
                        {
                            v.Stars[s].sprite = PaintedUi.Sprite(s < stars ? "ic_star" : "ic_star_empty");
                            v.Stars[s].enabled = true;
                        }
                    }
                }
                else
                {
                    string artPart = FortPartName(node.Fort);
                    float fw = isNext ? 76f * 1.35f : 58f;
                    float fh = isNext ? 66f * 1.35f : 50f;
                    UiKit.Place(v.ArtBox, (84f - fw) * 0.5f, 44f - fh * 0.5f, fw, fh);
                    Kit.SetPart(v.Art, artPart);
                    UiKit.Place((RectTransform)v.Number.transform.parent, 25f, isNext ? 68f : 53f, 34f, 16f);
                    v.Art.color = unlocked ? Color.white : LockedFortTint;

                    v.FlagBox.gameObject.SetActive(isNext);
                    if (isNext)
                    {
                        _currentFort = v;
                        UiKit.Place(v.FlagBox, 18f, -26f, 34f, 38f);
                    }

                    bool showStars = unlocked && !isNext && stars > 0;
                    v.StarRow.gameObject.SetActive(showStars);
                    if (showStars)
                    {
                        UiKit.Place(v.StarRow, 16f, 69f, 52f, 16f);
                        for (int s = 0; s < 3; s++)
                        {
                            v.Stars[s].sprite = UiKit.Sprite(s < stars ? "icon_star_full" : "bit_star_outline");
                            v.Stars[s].enabled = v.Stars[s].sprite != null;
                        }
                    }
                }

                v.Root.gameObject.SetActive(true);
            }
            for (int i = slot; i < MaxFortPool; i++)
            {
                _fortPool[i].Node = null;
                _fortPool[i].Root.gameObject.SetActive(false);
            }

            // In painted mode draw one smooth, wide, sand-coloured winding path under the stops.
            if (_painted)
            {
                for (int i = 0; i < MaxPathSegments; i++)
                {
                    if (_pathPool[i].Root.activeSelf) _pathPool[i].Root.SetActive(false);
                }
                if (_mapPath != null)
                {
                    int pStart = Mathf.Max(0, first - 1);
                    int pEnd = Mathf.Min(_nodes.Count - 1, last + 1);
                    if (pStart != _lastPathFirst || pEnd != _lastPathLast)
                    {
                        _lastPathFirst = pStart;
                        _lastPathLast = pEnd;
                        _pathStopsScratch.Clear();
                        for (int i = pStart; i <= pEnd; i++)
                        {
                            _pathStopsScratch.Add(new Vector2(PathX[i % PathX.Length], -_nodeY[i]));
                        }
                        _mapPath.SetStops(_pathStopsScratch);
                    }
                }
            }
            else
            {
                // Place pooled path segments between consecutive visible nodes.
                int segSlot = 0;
                for (int i = first; i < last && segSlot < MaxPathSegments; i++, segSlot++)
                {
                    PathSegmentView seg = _pathPool[segSlot];
                    float x0 = PathX[i % PathX.Length];
                    float y0 = _nodeY[i];
                    float x1 = PathX[(i + 1) % PathX.Length];
                    float y1 = _nodeY[i + 1];
                    float direction = Mathf.Sign(x1 - x0);
                    bool fromNext = !_allCaptured && _nodes[i].Id == _nextNodeId;
                    bool toNext = !_allCaptured && _nodes[i + 1].Id == _nextNodeId;
                    x0 += direction * (fromNext ? 46f : 26f);
                    x1 -= direction * (toNext ? 46f : 26f);
                    y0 += fromNext ? 26f : 14f;
                    y1 += toNext ? 26f : 14f;
                    float mx = (x0 + x1) * 0.5f + ((i % 2 == 0) ? 5f : -5f);
                    float my = (y0 + y1) * 0.5f;

                    bool red = session.Progress.IsNodeCompleted(_nodes[i].Id);
                    Color col = red ? ActiveDashColor : LockedDashColor;
                    float dashW = red ? 8.5f : 5.5f;
                    float dashH = red ? 3.8f : 2.6f;

                    for (int d = 0; d < DashesPerSegment; d++)
                    {
                        float t = (d + 0.5f) / DashesPerSegment;
                        float it = 1f - t;
                        float px = it * it * x0 + 2f * it * t * mx + t * t * x1;
                        float py = it * it * y0 + 2f * it * t * my + t * t * y1;
                        float tx = 2f * it * (mx - x0) + 2f * t * (x1 - mx);
                        float ty = 2f * it * (my - y0) + 2f * t * (y1 - my);
                        float angle = Mathf.Atan2(-ty, tx) * Mathf.Rad2Deg;

                        Image di = seg.Dashes[d];
                        di.color = col;
                        RectTransform drt = di.rectTransform;
                        drt.sizeDelta = new Vector2(dashW, dashH);
                        drt.anchoredPosition = new Vector2(px, -py);
                        drt.localRotation = Quaternion.Euler(0f, 0f, angle);
                    }
                    seg.Root.SetActive(true);
                }
                for (int i = segSlot; i < MaxPathSegments; i++)
                {
                    _pathPool[i].Root.SetActive(false);
                }
            }

            // Place pooled chapter headings and terrain bands.
            int headSlot = 0;
            int bandSlot = 0;
            for (int c = 0; c < _chapterNumbers.Count; c++)
            {
                float hy = _chapterHeaderY[c];
                if (hy >= minY - 60f && hy <= maxY + 60f && headSlot < MaxChapterHeadings)
                {
                    ChapterHeadingView hv = _chapterPool[headSlot++];
                    UiKit.Place(hv.Root, 50f, hy, 260f, 32f);
                    hv.Label.text = Kit.Loc.T("chapter." + _chapterNumbers[c]);
                    hv.Root.gameObject.SetActive(true);
                }

                if (!_painted)
                {
                    float by = _chapterBandY[c];
                    float bandH = FortsPerChapter * StepY;
                    if (by + bandH >= minY && by <= maxY && bandSlot < MaxTerrainBands)
                    {
                        Image tb = _terrainPool[bandSlot++];
                        int variant = (_chapterNumbers[c] - 1) % 3;
                        if (variant < 0) variant += 3;
                        tb.sprite = UiKit.Sprite("bit_map_terrain_" + variant);
                        tb.enabled = tb.sprite != null;
                        RectTransform tbrt = (RectTransform)tb.transform.parent;
                        UiKit.Place(tbrt, 0f, by, UiKit.W, bandH);
                        tbrt.gameObject.SetActive(true);
                    }
                }
            }
            for (int i = headSlot; i < MaxChapterHeadings; i++) _chapterPool[i].Root.gameObject.SetActive(false);
            for (int i = bandSlot; i < MaxTerrainBands; i++)
            {
                Transform p = _terrainPool[i].transform.parent;
                if (p != null && p != _content) p.gameObject.SetActive(false);
                else _terrainPool[i].gameObject.SetActive(false);
            }
        }

        private void UpdateMapBgScroll()
        {
            if (!_painted || _mapBgTiled == null || _mapBgTiled.texture == null) return;
            float viewW = Mathf.Max(360f, _mapBgTiled.rectTransform.rect.width);
            float viewH = Mathf.Max(640f, _mapBgTiled.rectTransform.rect.height);
            float texAspect = (float)_mapBgTiled.texture.width / Mathf.Max(1, _mapBgTiled.texture.height);
            float tileH = viewW / Mathf.Max(0.2f, texAspect);
            float vScale = viewH / Mathf.Max(1f, tileH);
            float scrollY = _content != null ? _content.anchoredPosition.y : 0f;
            float vOffset = -scrollY / Mathf.Max(1f, tileH);
            _mapBgTiled.uvRect = new Rect(0f, vOffset, 1f, vScale);
        }

        private NodeDef FindNodeById(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < _nodes.Count; i++)
            {
                if (string.Equals(_nodes[i].Id, id, StringComparison.Ordinal)) return _nodes[i];
            }
            return null;
        }

        private void OnFortTapped(FortNodeView view)
        {
            GameSession session = Host.Session;
            if (session == null || view == null || view.Node == null) return;

            NodeDef node = view.Node;
            if (session.Progress.IsNodeUnlocked(node))
            {
                SessionResult res = session.OpenScout(node.Id);
                if (res.Success)
                {
                    AudioService.Instance?.PlaySfx(SfxCue.S08_Unlock);
                    Host.Save();
                    Host.Refresh();
                }
                return;
            }

            // Locked: shake fort and show linen strip for 2.5 s.
            AudioService.Instance?.PlaySfx(SfxCue.S03_Refused);
            if (_shakingNode != null && _shakingNode != view)
            {
                _shakingNode.Root.anchoredPosition = new Vector2(_shakingNode.BaseX, -_shakingNode.BaseY);
            }
            _shakingNode = view;
            _shakeTimer = 0f;

            string key = "map.locked";
            if (!string.IsNullOrEmpty(node.Prerequisite))
            {
                int prevStars = session.Progress.GetBestStars(node.Prerequisite);
                if (prevStars > 0 && prevStars < node.PrereqStars)
                {
                    key = "map.need_stars";
                }
            }
            _toastText.text = Kit.Loc.T(key);
            _toastRoot.gameObject.SetActive(true);
            _toastTimer = ToastSeconds;
        }

        private void OnNextPressed()
        {
            GameSession session = Host.Session;
            if (session == null || _allCaptured || string.IsNullOrEmpty(_nextNodeId)) return;
            SessionResult res = session.OpenScout(_nextNodeId);
            if (res.Success)
            {
                AudioService.Instance?.PlaySfx(SfxCue.S08_Unlock);
                Host.Save();
                Host.Refresh();
            }
        }

        private string FindNextCampaignNodeId(GameSession session)
        {
            if (_nodes.Count == 0) return null;
            string lastUnlocked = _nodes[0].Id;
            for (int i = 0; i < _nodes.Count; i++)
            {
                NodeDef n = _nodes[i];
                if (session.Progress.IsNodeUnlocked(n))
                {
                    lastUnlocked = n.Id;
                    if (!session.Progress.IsNodeCompleted(n.Id)) return n.Id;
                }
            }
            return lastUnlocked;
        }

        public static string FortPartName(FortRule rule)
        {
            switch (rule)
            {
                case FortRule.RUNE: return "fort_rune_citadel";
                case FortRule.TWIN: return "fort_twin_spires";
                case FortRule.LIVING: return "fort_living_fortress";
                case FortRule.CRYSTAL: return "fort_crystal_sanctuary";
                default: return "fort_gate";
            }
        }

        public static string PickPursePart(GameSession session)
        {
            long now = session.Clock.UtcNowSeconds;
            if (now < session.Progress.LastKnownUtc || session.Progress.LastClaimUtc <= 0L)
            {
                return "container_purse_1";
            }
            long elapsed = now - session.Progress.LastClaimUtc;
            if (elapsed <= 0L) return "container_purse_1";
            long cap = IdleIncome.GetCapSeconds(session.Catalog.Economy);
            if (cap <= 0L) return "container_purse_1";
            float ratio = Mathf.Clamp01((float)elapsed / cap);
            if (ratio >= 0.85f) return "container_purse_4";
            if (ratio >= 0.50f) return "container_purse_3";
            if (ratio >= 0.25f) return "container_purse_2";
            return "container_purse_1";
        }
    }
}
