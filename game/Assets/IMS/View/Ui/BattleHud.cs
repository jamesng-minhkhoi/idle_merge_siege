using System;
using IMS.App;
using IMS.Domain;
using UnityEngine;
using UnityEngine.UI;

namespace IMS.View
{
    /// <summary>
    /// Battle HUD (hud_field / hud_siege): non-blocking overlay with pause button,
    /// round speed button (1x / 2x), field banner, and world-anchored seal ring(s).
    /// </summary>
    public sealed class BattleHud : UiScreen
    {
        private sealed class SealRing
        {
            public RectTransform Root;
            public RectTransform RingArt;
            public Image Gold;
            public Image LikesIcon;
            public Text Count;
            public RectTransform Plaque;
            public int Progress = -1;
            public int Goal;
            public float PunchTimer;
            public float Size;
        }

        private const float SingleRingSize = 96f;
        private const float TwinRingSize = 72f;
        private const float SealPunchDuration = 0.12f;
        private const float SealPopHideDuration = 0.18f;

        private readonly bool _painted;
        private readonly bool _world3D;
        private readonly RectTransform _topBar;
        private readonly RectTransform _topBlock;
        private readonly RectTransform _levelPill;
        private readonly Text _levelText;
        private readonly RectTransform _topCoinsPill;
        private readonly Text _topCoinsText;
        private readonly RectTransform _trayRect;
        private readonly RectTransform _trayContent;
        private readonly RectTransform _trayGroup;
        private readonly Text _phaseTitle;
        private readonly GameObject _troopsRow;
        private readonly Text _allyCountText;
        private readonly Text _enemyCountText;
        private readonly GameObject _traySealRow;
        private readonly SealRing[] _traySeals = new SealRing[2];
        private readonly Image _speedIcon;
        private readonly RectTransform _fieldBanner;
        private readonly CanvasGroup _bannerFade;
        private BattleResult _fieldResult;
        private float _fieldTime;
        private readonly RectTransform _sealLayer;
        private readonly SealRing[] _rings = new SealRing[2];
        private readonly Text _speedText;

        private int _speed = 1;
        private bool _sealHidden;
        private bool _sealPopping;
        private float _sealPopTimer;
        private int _lastLevel = -1;
        private int _lastTopCoins = -1;
        private int _lastAllyAlive = -1;
        private int _lastEnemyAlive = -1;
        private string _lastLang;
        private float _safeLeft;
        private float _safeRight;
        private float _safeTop;
        private float _safeBottom;

        public Action Pause;
        public Action ToggleSpeed;

        public RectTransform TrayRect { get { return _trayRect; } }
        public RectTransform LevelPillRect { get { return _levelPill; } }
        public RectTransform CoinsPillRect { get { return _topCoinsPill; } }
        public UiButton PauseButton { get; private set; }
        public UiButton SpeedButton { get; private set; }
        public int Speed { get { return _speed; } }

        public BattleHud(UiKit kit, IUiHost host, RectTransform parent) : base(kit, host)
        {
            _painted = PaintedLook.PaintedInterface;
            _world3D = PaintedLook.World3D;

            // Non-blocking root: NO raycast image.
            Root = UiKit.Rect("BattleHud", parent);
            UiKit.Stretch(Root);

            if (_world3D)
            {
                // Same top pills as Draft screen; NO bottom tray.
                _topBar = UiKit.Rect("TopBar", Root);
                _topBar.anchorMin = new Vector2(0f, 1f);
                _topBar.anchorMax = new Vector2(1f, 1f);
                _topBar.pivot = new Vector2(0.5f, 1f);
                _topBar.offsetMin = new Vector2(0f, -60f);
                _topBar.offsetMax = Vector2.zero;

                _topBlock = UiKit.Rect("Top", _topBar);
                UiKit.Stretch(_topBlock);

                _levelPill = UiKit.Rect("LevelPill", _topBlock);
                _levelPill.anchorMin = new Vector2(0f, 0.5f);
                _levelPill.anchorMax = new Vector2(0f, 0.5f);
                _levelPill.pivot = new Vector2(0f, 0.5f);
                _levelPill.sizeDelta = new Vector2(114f, 38f);
                _levelPill.anchoredPosition = new Vector2(8f, 0f);
                var stagePillImg = _levelPill.gameObject.AddComponent<Image>();
                Ui3d.ApplySliced(stagePillImg, "pill", "pill_dark");
                stagePillImg.raycastTarget = false;

                RectTransform stageTxtRt = UiKit.Rect("LevelText", _levelPill);
                UiKit.Stretch(stageTxtRt);
                stageTxtRt.offsetMin = new Vector2(9f, 2f);
                stageTxtRt.offsetMax = new Vector2(-9f, -2f);
                _levelText = Kit.LabelIn(stageTxtRt, null, 16f, title: true, colour: PaintedUi.InkLight, align: TextAnchor.MiddleCenter, wrap: false, minSize: 10);

                PauseButton = Make3dPauseButton(_topBlock, () => Pause?.Invoke());
                var p3Rt = (RectTransform)PauseButton.transform;
                p3Rt.anchorMin = p3Rt.anchorMax = new Vector2(1f, 0.5f);
                p3Rt.pivot = new Vector2(1f, 0.5f);
                p3Rt.anchoredPosition = new Vector2(-8f, 0f);

                _topCoinsPill = UiKit.Rect("CoinsPill", _topBlock);
                _topCoinsPill.anchorMin = new Vector2(1f, 0.5f);
                _topCoinsPill.anchorMax = new Vector2(1f, 0.5f);
                _topCoinsPill.pivot = new Vector2(1f, 0.5f);
                _topCoinsPill.sizeDelta = new Vector2(86f, 38f);
                _topCoinsPill.anchoredPosition = new Vector2(-60f, 0f);
                var topCoinBg = _topCoinsPill.gameObject.AddComponent<Image>();
                Ui3d.ApplySliced(topCoinBg, "pill", "pill_dark");
                topCoinBg.raycastTarget = false;

                RectTransform topCoinIconRt = UiKit.Rect("Icon", _topCoinsPill);
                topCoinIconRt.anchorMin = new Vector2(0f, 0.5f);
                topCoinIconRt.anchorMax = new Vector2(0f, 0.5f);
                topCoinIconRt.pivot = new Vector2(0f, 0.5f);
                topCoinIconRt.sizeDelta = new Vector2(22f, 22f);
                topCoinIconRt.anchoredPosition = new Vector2(8f, 0f);
                var topCoinIcon = topCoinIconRt.gameObject.AddComponent<Image>();
                topCoinIcon.sprite = Ui3d.SpriteOrPainted("icon_coin", "ic_coin");
                topCoinIcon.preserveAspect = true;
                topCoinIcon.raycastTarget = false;

                RectTransform topCoinTxtRt = UiKit.Rect("Count", _topCoinsPill);
                UiKit.Stretch(topCoinTxtRt);
                topCoinTxtRt.offsetMin = new Vector2(31f, 2f);
                topCoinTxtRt.offsetMax = new Vector2(-8f, -2f);
                _topCoinsText = Kit.LabelIn(topCoinTxtRt, null, 16f, title: true, colour: PaintedUi.InkLight, align: TextAnchor.MiddleCenter, wrap: false, minSize: 10);

                // No tray in Battle screen (3D look). Keep inactive placeholder so TrayRect stays readable.
                _trayRect = UiKit.Rect("Tray", Root);
                _trayRect.gameObject.SetActive(false);

                // Compact speed toggle bottom-right, inside safe area (>= 120 px touch target).
                SpeedButton = Make3dSpeedButton(Root, OnSpeedPressed);
                var sp3Rt = (RectTransform)SpeedButton.transform;
                sp3Rt.anchorMin = sp3Rt.anchorMax = new Vector2(1f, 0f);
                sp3Rt.pivot = new Vector2(1f, 0f);
                sp3Rt.anchoredPosition = new Vector2(-10f, 12f);
                sp3Rt.sizeDelta = new Vector2(50f, 50f);

                RectTransform sp3IconRt = UiKit.Rect("SpeedIcon", SpeedButton.Content);
                sp3IconRt.anchorMin = new Vector2(0.22f, 0.46f);
                sp3IconRt.anchorMax = new Vector2(0.78f, 0.88f);
                sp3IconRt.offsetMin = sp3IconRt.offsetMax = Vector2.zero;
                _speedIcon = sp3IconRt.gameObject.AddComponent<Image>();
                _speedIcon.preserveAspect = true;
                _speedIcon.raycastTarget = false;

                RectTransform sp3TxtRt = UiKit.Rect("SpeedText", SpeedButton.Content);
                sp3TxtRt.anchorMin = new Vector2(0.10f, 0.10f);
                sp3TxtRt.anchorMax = new Vector2(0.90f, 0.46f);
                sp3TxtRt.offsetMin = sp3TxtRt.offsetMax = Vector2.zero;
                _speedText = Kit.LabelIn(sp3TxtRt, null, 14f, title: true, colour: PaintedUi.InkLight, align: TextAnchor.MiddleCenter, wrap: false, minSize: 10);
                UpdateSpeedVisual();

                // Slim dark pill siege progress bar(s) at bottom during Siege only (no tray).
                RectTransform sealRow3Rt = UiKit.Rect("SiegeSealRow", Root);
                sealRow3Rt.anchorMin = new Vector2(0f, 0f);
                sealRow3Rt.anchorMax = new Vector2(1f, 0f);
                sealRow3Rt.offsetMin = new Vector2(12f, 21f);
                sealRow3Rt.offsetMax = new Vector2(-70f, 51f);
                _traySealRow = sealRow3Rt.gameObject;
                _traySeals[0] = BuildTraySealBar("SiegeBar_0", sealRow3Rt);
                _traySeals[1] = BuildTraySealBar("SiegeBar_1", sealRow3Rt);
                _traySeals[1].Root.gameObject.SetActive(false);
                _traySealRow.SetActive(false);

                _fieldBanner = UiKit.Rect("FieldBanner", _topBlock);
                _bannerFade = _fieldBanner.gameObject.AddComponent<CanvasGroup>();
                _fieldBanner.gameObject.SetActive(false);

                _sealLayer = UiKit.Rect("SealLayer", Root);
                UiKit.Stretch(_sealLayer);
                _sealLayer.gameObject.SetActive(false);

                return;
            }

            if (_painted)
            {
                _topBar = UiKit.Rect("TopBar", Root);
                _topBar.anchorMin = new Vector2(0f, 1f);
                _topBar.anchorMax = new Vector2(1f, 1f);
                _topBar.pivot = new Vector2(0.5f, 1f);
                _topBar.sizeDelta = new Vector2(0f, 60f);
                _topBar.anchoredPosition = Vector2.zero;

                _topBlock = UiKit.Rect("Top", _topBar);
                UiKit.Stretch(_topBlock);

                _levelPill = UiKit.Rect("LevelPill", _topBlock);
                _levelPill.anchorMin = new Vector2(0f, 0.5f);
                _levelPill.anchorMax = new Vector2(0f, 0.5f);
                _levelPill.pivot = new Vector2(0f, 0.5f);
                _levelPill.sizeDelta = new Vector2(118f, 38f);
                _levelPill.anchoredPosition = new Vector2(12f, 0f);
                var pillImg = _levelPill.gameObject.AddComponent<Image>();
                PaintedUi.ApplySliced(pillImg, "pill_dark");
                pillImg.raycastTarget = false;

                RectTransform lvlTxtRt = UiKit.Rect("LevelText", _levelPill);
                UiKit.Stretch(lvlTxtRt);
                lvlTxtRt.offsetMin = new Vector2(10f, 3f);
                lvlTxtRt.offsetMax = new Vector2(-10f, -3f);
                _levelText = Kit.LabelIn(lvlTxtRt, null, 16f, title: true, colour: PaintedUi.InkLight, align: TextAnchor.MiddleCenter, wrap: false, minSize: 11);

                PauseButton = MakePaintedButton(_topBlock, "btn_pause", "pause", null, 44f, 44f, () => Pause?.Invoke());
                var pauseRt = (RectTransform)PauseButton.transform;
                pauseRt.anchorMin = pauseRt.anchorMax = new Vector2(1f, 0.5f);
                pauseRt.pivot = new Vector2(1f, 0.5f);
                pauseRt.anchoredPosition = new Vector2(-12f, 0f);

                // Same bottom tray panel as Draft, no green gap.
                _trayRect = UiKit.Rect("Tray", Root);
                _trayRect.anchorMin = new Vector2(0f, 0f);
                _trayRect.anchorMax = new Vector2(1f, 0f);
                _trayRect.pivot = new Vector2(0.5f, 0f);
                _trayRect.sizeDelta = new Vector2(0f, PaintedField.TrayLogicalHeight);
                _trayRect.anchoredPosition = Vector2.zero;
                var trayImg = _trayRect.gameObject.AddComponent<Image>();
                PaintedUi.ApplySliced(trayImg, "tray");
                trayImg.raycastTarget = true;

                _trayContent = UiKit.Rect("TrayContent", _trayRect);
                UiKit.Stretch(_trayContent);

                _trayGroup = UiKit.Rect("TrayGroup", _trayContent);
                _trayGroup.anchorMin = new Vector2(0.5f, 0f);
                _trayGroup.anchorMax = new Vector2(0.5f, 1f);
                _trayGroup.pivot = new Vector2(0.5f, 0.5f);
                _trayGroup.offsetMin = new Vector2(-172f, 10f);
                _trayGroup.offsetMax = new Vector2(172f, -12f);

                // Left area: phase title, remaining troops row, and siege progress bar (keeps fort & gate clear).
                RectTransform infoCol = UiKit.Rect("InfoColumn", _trayGroup);
                infoCol.anchorMin = new Vector2(0f, 0f);
                infoCol.anchorMax = new Vector2(1f, 1f);
                infoCol.offsetMin = Vector2.zero;
                infoCol.offsetMax = new Vector2(-104f, 0f);

                RectTransform titleRt = UiKit.Rect("PhaseTitle", infoCol);
                titleRt.anchorMin = new Vector2(0f, 0.64f);
                titleRt.anchorMax = new Vector2(1f, 1f);
                titleRt.offsetMin = Vector2.zero;
                titleRt.offsetMax = Vector2.zero;
                _phaseTitle = Kit.LabelIn(titleRt, "battle.field", 22f, title: true, colour: PaintedUi.InkLight, align: TextAnchor.MiddleLeft, wrap: false, minSize: 12);

                RectTransform troopsRt = UiKit.Rect("TroopsRow", infoCol);
                troopsRt.anchorMin = new Vector2(0f, 0.36f);
                troopsRt.anchorMax = new Vector2(1f, 0.64f);
                troopsRt.offsetMin = Vector2.zero;
                troopsRt.offsetMax = Vector2.zero;
                _troopsRow = troopsRt.gameObject;

                var troopsBg = troopsRt.gameObject.AddComponent<Image>();
                PaintedUi.ApplySliced(troopsBg, "pill_dark");
                troopsBg.raycastTarget = false;

                RectTransform allyDot = UiKit.Rect("AllyDot", troopsRt);
                allyDot.anchorMin = allyDot.anchorMax = new Vector2(0f, 0.5f);
                allyDot.pivot = new Vector2(0f, 0.5f);
                allyDot.sizeDelta = new Vector2(12f, 12f);
                allyDot.anchoredPosition = new Vector2(14f, 0f);
                var allyDotImg = allyDot.gameObject.AddComponent<Image>();
                allyDotImg.color = PaintedUi.HpAlly;
                allyDotImg.raycastTarget = false;

                RectTransform allyTxtRt = UiKit.Rect("AllyCount", troopsRt);
                allyTxtRt.anchorMin = new Vector2(0f, 0f);
                allyTxtRt.anchorMax = new Vector2(0.42f, 1f);
                allyTxtRt.offsetMin = new Vector2(32f, 0f);
                allyTxtRt.offsetMax = Vector2.zero;
                _allyCountText = Kit.LabelIn(allyTxtRt, null, 18f, title: true, colour: PaintedUi.InkLight, align: TextAnchor.MiddleLeft, wrap: false, minSize: 12);

                RectTransform vsRt = UiKit.Rect("Swords", troopsRt);
                vsRt.anchorMin = vsRt.anchorMax = new Vector2(0.5f, 0.5f);
                vsRt.pivot = new Vector2(0.5f, 0.5f);
                vsRt.sizeDelta = new Vector2(18f, 18f);
                var vsImg = vsRt.gameObject.AddComponent<Image>();
                vsImg.sprite = PaintedUi.Sprite("ic_swords");
                vsImg.preserveAspect = true;
                vsImg.raycastTarget = false;

                RectTransform enemyTxtRt = UiKit.Rect("EnemyCount", troopsRt);
                enemyTxtRt.anchorMin = new Vector2(0.58f, 0f);
                enemyTxtRt.anchorMax = new Vector2(1f, 1f);
                enemyTxtRt.offsetMin = Vector2.zero;
                enemyTxtRt.offsetMax = new Vector2(-32f, 0f);
                _enemyCountText = Kit.LabelIn(enemyTxtRt, null, 18f, title: true, colour: PaintedUi.InkLight, align: TextAnchor.MiddleRight, wrap: false, minSize: 12);

                RectTransform enemyDot = UiKit.Rect("EnemyDot", troopsRt);
                enemyDot.anchorMin = enemyDot.anchorMax = new Vector2(1f, 0.5f);
                enemyDot.pivot = new Vector2(1f, 0.5f);
                enemyDot.sizeDelta = new Vector2(12f, 12f);
                enemyDot.anchoredPosition = new Vector2(-14f, 0f);
                var enemyDotImg = enemyDot.gameObject.AddComponent<Image>();
                enemyDotImg.color = PaintedUi.HpEnemy;
                enemyDotImg.raycastTarget = false;
                _troopsRow.SetActive(false);

                // Siege progress bar(s) inside the tray so the fort and gate stay visible.
                RectTransform sealRowRt = UiKit.Rect("SiegeSealRow", infoCol);
                sealRowRt.anchorMin = new Vector2(0f, 0.02f);
                sealRowRt.anchorMax = new Vector2(1f, 0.30f);
                sealRowRt.offsetMin = Vector2.zero;
                sealRowRt.offsetMax = Vector2.zero;
                _traySealRow = sealRowRt.gameObject;
                _traySeals[0] = BuildTraySealBar("SiegeBar_0", sealRowRt);
                _traySeals[1] = BuildTraySealBar("SiegeBar_1", sealRowRt);
                _traySeals[1].Root.gameObject.SetActive(false);
                _traySealRow.SetActive(false);

                // Right: large green speed button (>= 44x44).
                SpeedButton = MakePaintedButton(_trayGroup, "btn_speed", "btn_green", "btn_green_pressed", 92f, 92f, OnSpeedPressed);
                var speedRt = (RectTransform)SpeedButton.transform;
                speedRt.anchorMin = new Vector2(1f, 0.5f);
                speedRt.anchorMax = new Vector2(1f, 0.5f);
                speedRt.pivot = new Vector2(1f, 0.5f);
                speedRt.anchoredPosition = Vector2.zero;
                speedRt.sizeDelta = new Vector2(92f, 92f);

                RectTransform iconRtPainted = UiKit.Rect("SpeedIcon", SpeedButton.Content);
                iconRtPainted.anchorMin = new Vector2(0.24f, 0.44f);
                iconRtPainted.anchorMax = new Vector2(0.76f, 0.86f);
                iconRtPainted.offsetMin = iconRtPainted.offsetMax = Vector2.zero;
                _speedIcon = iconRtPainted.gameObject.AddComponent<Image>();
                _speedIcon.preserveAspect = true;
                _speedIcon.raycastTarget = false;

                RectTransform speedTxtRt = UiKit.Rect("SpeedText", SpeedButton.Content);
                speedTxtRt.anchorMin = new Vector2(0.10f, 0.12f);
                speedTxtRt.anchorMax = new Vector2(0.90f, 0.44f);
                speedTxtRt.offsetMin = speedTxtRt.offsetMax = Vector2.zero;
                _speedText = Kit.LabelIn(speedTxtRt, null, 18f, title: true, colour: PaintedUi.InkLight, align: TextAnchor.MiddleCenter, wrap: false, minSize: 12);
                UpdateSpeedVisual();

                // Unused legacy objects kept null-safe/hidden.
                _fieldBanner = UiKit.Rect("FieldBanner", _topBlock);
                _bannerFade = _fieldBanner.gameObject.AddComponent<CanvasGroup>();
                _fieldBanner.gameObject.SetActive(false);

                _sealLayer = UiKit.Rect("SealLayer", Root);
                UiKit.Stretch(_sealLayer);
                _sealLayer.gameObject.SetActive(false);

                ApplySafeAreaOffsets();
                return;
            }

            _topBlock = Kit.Block("Top", Root, UiEdge.Top);

            PauseButton = Kit.PartButton(_topBlock, "btn_pause", 12f, 12f, 44f, 44f, () => Pause?.Invoke(), Shade.Hud);

            SpeedButton = Kit.PartButton(_topBlock, "btn_pause", 304f, 12f, 44f, 44f, OnSpeedPressed, Shade.Hud);
            Image faceDisc = UiKit.Rect("FaceDisc", SpeedButton.Content).gameObject.AddComponent<Image>();
            UiKit.Stretch(faceDisc.rectTransform);
            faceDisc.rectTransform.offsetMin = new Vector2(8f, 8f);
            faceDisc.rectTransform.offsetMax = new Vector2(-8f, -8f);
            faceDisc.sprite = BuildCircleSprite(32);
            faceDisc.color = new Color32(0x7B, 0x56, 0x39, 0xFF);
            faceDisc.raycastTarget = false;

            RectTransform iconRt = Kit.Box("SpeedIcon", SpeedButton.Content, 14f, 9f, 16f, 14f);
            Image arrows = iconRt.gameObject.AddComponent<Image>();
            arrows.sprite = UiKit.Sprite("bit_speed_2");
            arrows.preserveAspect = true;
            arrows.raycastTarget = false;
            _speedText = Kit.Label(SpeedButton.Content, null, 9f, 21f, 26f, 15f, 11f, true, Ink.Linen, wrap: false);
            UpdateSpeedVisual();

            // Field banner centered clear of pause (12..56) and speed (304..348) buttons.
            _fieldBanner = Kit.Box("FieldBanner", _topBlock, 64f, 22f, 232f, 66f);
            _bannerFade = _fieldBanner.gameObject.AddComponent<CanvasGroup>();
            Kit.Img(_fieldBanner, "container_battle_banner", 0f, 0f, 232f, 66f, Shade.Hud, contain: false);
            Kit.Label(_fieldBanner, "battle.field", 28f, 13f, 176f, 44f, 19f, title: true, colour: Ink.Dark, align: TextAnchor.MiddleCenter, wrap: false);

            // World-anchored seal layer (full stretch centered for ScreenPointToLocalPointInRectangle).
            _sealLayer = UiKit.Rect("SealLayer", Root);
            UiKit.Stretch(_sealLayer);
            _rings[0] = BuildSealRing("SealRing_0", _sealLayer, SingleRingSize);
            _rings[1] = BuildSealRing("SealRing_1", _sealLayer, TwinRingSize);
            _rings[1].Root.gameObject.SetActive(false);
        }

        public void SetSafeAreaInsets(float left, float right, float top, float bottom)
        {
            if (!_painted) return;
            _safeLeft = left;
            _safeRight = right;
            _safeTop = top;
            _safeBottom = bottom;
            ApplySafeAreaOffsets();
        }

        private void ApplySafeAreaOffsets()
        {
            if (!_painted || _world3D) return;
            _trayRect.offsetMin = new Vector2(-_safeLeft, -_safeBottom);
            _trayRect.offsetMax = new Vector2(_safeRight, PaintedField.TrayLogicalHeight - _safeBottom);
            _trayContent.offsetMin = new Vector2(_safeLeft, _safeBottom);
            _trayContent.offsetMax = new Vector2(-_safeRight, 0f);
            float padBot = _safeBottom >= 8f ? 4f : 10f;
            _trayGroup.offsetMin = new Vector2(-172f, padBot);
            _trayGroup.offsetMax = new Vector2(172f, -12f);

            _topBar.offsetMin = new Vector2(-_safeLeft, -60f + _safeTop);
            _topBar.offsetMax = new Vector2(_safeRight, _safeTop);
            _topBlock.offsetMin = new Vector2(_safeLeft, 0f);
            _topBlock.offsetMax = new Vector2(-_safeRight, -_safeTop);
        }

        public void SetTroopCounts(int allyAlive, int enemyAlive)
        {
            if (!_painted || _troopsRow == null) return;
            if (!_troopsRow.activeSelf) _troopsRow.SetActive(true);
            if (_lastAllyAlive != allyAlive || _lastLang != Kit.Loc.Current)
            {
                _lastAllyAlive = allyAlive;
                _allyCountText.text = Kit.Loc.FormatNumber(allyAlive);
            }
            if (_lastEnemyAlive != enemyAlive || _lastLang != Kit.Loc.Current)
            {
                _lastEnemyAlive = enemyAlive;
                _enemyCountText.text = Kit.Loc.FormatNumber(enemyAlive);
            }
            _lastLang = Kit.Loc.Current;
        }

        private UiButton Make3dPauseButton(RectTransform parent, Action onPress)
        {
            const float size = 44f;
            RectTransform rt = UiKit.Rect("btn_pause", parent);
            rt.sizeDelta = new Vector2(size, size);
            var ui = rt.gameObject.AddComponent<UiButton>();
            RectTransform art = UiKit.Rect("Art", rt);
            UiKit.Stretch(art);
            var artImg = art.gameObject.AddComponent<Image>();

            Sprite sq = Ui3d.TryLoad("btn_square");
            Sprite ic = Ui3d.TryLoad("icon_pause");
            bool has3d = sq != null && ic != null;
            Sprite rest = has3d ? sq : PaintedUi.Sprite("pause");
            Ui3d.ApplySprite(artImg, rest, false);
            artImg.preserveAspect = true;
            artImg.raycastTarget = true;
            artImg.raycastPadding = new Vector4(-3f, -3f, -3f, -3f);

            ui.Art = artImg;
            ui.Rest = rest;
            ui.Content = UiKit.Rect("Content", rt);
            UiKit.Stretch(ui.Content);

            if (has3d)
            {
                RectTransform icRt = UiKit.Rect("Icon", ui.Content);
                icRt.anchorMin = new Vector2(0.22f, 0.22f);
                icRt.anchorMax = new Vector2(0.78f, 0.78f);
                icRt.offsetMin = icRt.offsetMax = Vector2.zero;
                var icImg = icRt.gameObject.AddComponent<Image>();
                icImg.sprite = ic;
                icImg.preserveAspect = true;
                icImg.raycastTarget = false;
            }

            var btn = rt.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.targetGraphic = artImg;
            btn.onClick.AddListener(() =>
            {
                AudioService.Instance?.PlaySfx(SfxCue.S09_Press);
                onPress?.Invoke();
            });
            ui.Button = btn;
            return ui;
        }

        private UiButton Make3dSpeedButton(RectTransform parent, Action onPress)
        {
            RectTransform rt = UiKit.Rect("btn_speed", parent);
            rt.sizeDelta = new Vector2(50f, 50f);
            var ui = rt.gameObject.AddComponent<UiButton>();
            RectTransform art = UiKit.Rect("Art", rt);
            UiKit.Stretch(art);
            var artImg = art.gameObject.AddComponent<Image>();

            Sprite sq = Ui3d.TryLoad("btn_square");
            if (sq != null)
            {
                Ui3d.ApplySprite(artImg, sq, false);
                artImg.preserveAspect = true;
            }
            else
            {
                Ui3d.ApplySliced(artImg, "btn_green", "btn_green");
            }
            artImg.raycastTarget = true;
            ui.Art = artImg;
            ui.Rest = artImg.sprite;
            ui.Content = UiKit.Rect("Content", rt);
            UiKit.Stretch(ui.Content);
            var btn = rt.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.targetGraphic = artImg;
            btn.onClick.AddListener(() =>
            {
                AudioService.Instance?.PlaySfx(SfxCue.S09_Press);
                onPress?.Invoke();
            });
            ui.Button = btn;
            return ui;
        }

        private UiButton MakePaintedButton(RectTransform parent, string name, string restSprite, string pressedSprite, float w, float h, Action onPress)
        {
            RectTransform rt = UiKit.Rect(name, parent);
            rt.sizeDelta = new Vector2(w, h);
            var ui = rt.gameObject.AddComponent<UiButton>();
            RectTransform art = UiKit.Rect("Art", rt);
            UiKit.Stretch(art);
            var artImg = art.gameObject.AddComponent<Image>();
            Sprite rest = PaintedUi.Sprite(restSprite);
            artImg.sprite = rest;
            artImg.type = (rest != null && rest.border.sqrMagnitude > 0.01f) ? Image.Type.Sliced : Image.Type.Simple;
            artImg.raycastTarget = true;
            ui.Art = artImg;
            ui.Rest = rest;
            if (!string.IsNullOrEmpty(pressedSprite))
            {
                ui.Pressed = PaintedUi.Sprite(pressedSprite);
            }
            ui.Content = UiKit.Rect("Content", rt);
            UiKit.Stretch(ui.Content);
            var btn = rt.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.targetGraphic = artImg;
            btn.onClick.AddListener(() =>
            {
                AudioService.Instance?.PlaySfx(SfxCue.S09_Press);
                onPress?.Invoke();
            });
            ui.Button = btn;
            return ui;
        }

        private SealRing BuildTraySealBar(string name, RectTransform parent)
        {
            RectTransform rt = UiKit.Rect(name, parent);
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            RectTransform art = UiKit.Rect("BarArt", rt);
            UiKit.Stretch(art);

            var bg = art.gameObject.AddComponent<Image>();
            PaintedUi.ApplySliced(bg, "pill_dark");
            bg.raycastTarget = false;

            RectTransform iconRt = UiKit.Rect("Likes", art);
            iconRt.anchorMin = new Vector2(0f, 0.5f);
            iconRt.anchorMax = new Vector2(0f, 0.5f);
            iconRt.pivot = new Vector2(0f, 0.5f);
            iconRt.sizeDelta = new Vector2(20f, 20f);
            iconRt.anchoredPosition = new Vector2(7f, 0f);
            var likesImg = iconRt.gameObject.AddComponent<Image>();
            likesImg.preserveAspect = true;
            likesImg.raycastTarget = false;

            RectTransform trackRt = UiKit.Rect("Track", art);
            trackRt.anchorMin = new Vector2(0f, 0.24f);
            trackRt.anchorMax = new Vector2(1f, 0.76f);
            trackRt.offsetMin = new Vector2(31f, 0f);
            trackRt.offsetMax = new Vector2(-8f, 0f);
            var trackImg = trackRt.gameObject.AddComponent<Image>();
            trackImg.color = new Color32(0x1E, 0x1A, 0x16, 0xFF);
            trackImg.raycastTarget = false;

            RectTransform goldRt = UiKit.Rect("Gold", trackRt);
            UiKit.Stretch(goldRt);
            var goldImg = goldRt.gameObject.AddComponent<Image>();
            goldImg.sprite = BuildWhiteSprite();
            goldImg.color = PaintedUi.GoldStar;
            goldImg.type = Image.Type.Filled;
            goldImg.fillMethod = Image.FillMethod.Horizontal;
            goldImg.fillOrigin = (int)Image.OriginHorizontal.Left;
            goldImg.fillAmount = 0f;
            goldImg.raycastTarget = false;

            RectTransform plaqueRt = UiKit.Rect("Plaque", trackRt);
            UiKit.Stretch(plaqueRt);
            Text count = Kit.LabelIn(plaqueRt, null, 12f, title: true, colour: PaintedUi.InkLight, align: TextAnchor.MiddleCenter, wrap: false, minSize: 10);
            var rim = count.gameObject.AddComponent<Outline>(); // readable on gold and on the dark track
            rim.effectColor = new Color32(0x2A, 0x20, 0x16, 0xFF);
            rim.effectDistance = new Vector2(1f, -1f);

            return new SealRing
            {
                Root = rt,
                RingArt = art,
                Gold = goldImg,
                LikesIcon = likesImg,
                Count = count,
                Plaque = plaqueRt
            };
        }

        private SealRing BuildSealRing(string name, RectTransform parent, float size)
        {
            RectTransform rt = UiKit.Rect(name, parent);
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(size, size);

            RectTransform art = UiKit.Rect("RingArt", rt);
            UiKit.Stretch(art);

            // Base ring (container_seal_ring has shadow sprite)
            Image baseShadow = UiKit.Rect("Shadow", art).gameObject.AddComponent<Image>();
            UiKit.Stretch(baseShadow.rectTransform);
            float pad = size * UiKit.ShadowPad;
            baseShadow.rectTransform.offsetMin = new Vector2(-pad + 5f, -pad - 9f);
            baseShadow.rectTransform.offsetMax = new Vector2(pad + 5f, pad - 9f);
            baseShadow.sprite = UiKit.Sprite("container_seal_ring_s");
            baseShadow.color = new Color(1f, 1f, 1f, 0.50f);
            baseShadow.raycastTarget = false;

            Image baseImg = UiKit.Rect("Base", art).gameObject.AddComponent<Image>();
            UiKit.Stretch(baseImg.rectTransform);
            baseImg.sprite = UiKit.Sprite("container_seal_ring");
            baseImg.raycastTarget = false;

            var ring = new SealRing
            {
                Root = rt,
                RingArt = art
            };

            ring.Gold = UiKit.Rect("Gold", art).gameObject.AddComponent<Image>();
            UiKit.Stretch(ring.Gold.rectTransform);
            ring.Gold.sprite = BuildCircleSprite(256, true);
            ring.Gold.color = Ink.ChalkGold;
            ring.Gold.type = Image.Type.Filled;
            ring.Gold.fillMethod = Image.FillMethod.Radial360;
            ring.Gold.fillOrigin = (int)Image.Origin360.Top;
            ring.Gold.fillAmount = 0f;
            ring.Gold.raycastTarget = false;

            ring.LikesIcon = UiKit.Rect("Likes", art).gameObject.AddComponent<Image>();
            ring.LikesIcon.preserveAspect = true;
            ring.LikesIcon.raycastTarget = false;
            Image plaque = Kit.Img(art, "title_plaque_linen", 0f, 0f, 66f, 23f, Shade.Soft);
            ring.Plaque = (RectTransform)plaque.transform.parent;
            ring.Plaque.anchorMin = ring.Plaque.anchorMax = new Vector2(0.5f, 0.5f);
            ring.Count = Kit.Label(ring.Plaque, null, 7f, 1f, 52f, 21f, 13f, true, Ink.Dark, wrap: false);
            SetRingSize(ring, size);
            return ring;
        }

        public void SetSpeed(int speed)
        {
            _speed = speed >= 2 ? 2 : 1;
            UpdateSpeedVisual();
        }

        private static Sprite _whiteSprite;

        public void PlaceSeal(Camera cam, Vector3 world, Vector3? secondWorld)
        {
            if (_painted)
            {
                bool isTwinPainted = secondWorld.HasValue;
                if (isTwinPainted)
                {
                    _traySeals[0].Root.anchorMin = new Vector2(0f, 0f);
                    _traySeals[0].Root.anchorMax = new Vector2(0.49f, 1f);
                    _traySeals[1].Root.anchorMin = new Vector2(0.51f, 0f);
                    _traySeals[1].Root.anchorMax = new Vector2(1f, 1f);
                    if (!_traySeals[1].Root.gameObject.activeSelf) _traySeals[1].Root.gameObject.SetActive(true);
                }
                else
                {
                    _traySeals[0].Root.anchorMin = new Vector2(0f, 0f);
                    _traySeals[0].Root.anchorMax = new Vector2(1f, 1f);
                    if (_traySeals[1].Root.gameObject.activeSelf) _traySeals[1].Root.gameObject.SetActive(false);
                }
                return;
            }
            if (cam == null) return;

            bool isTwin = secondWorld.HasValue;
            float sz = isTwin ? TwinRingSize : SingleRingSize;
            SetRingSize(_rings[0], sz);
            PositionAtWorld(cam, _rings[0].Root, world);

            if (isTwin)
            {
                SetRingSize(_rings[1], sz);
                PositionAtWorld(cam, _rings[1].Root, secondWorld.Value);
                if (!_rings[1].Root.gameObject.activeSelf)
                {
                    _rings[1].Root.gameObject.SetActive(true);
                }
            }
            else if (_rings[1].Root.gameObject.activeSelf)
            {
                _rings[1].Root.gameObject.SetActive(false);
            }
        }

        public void SetSeal(int index, int progress, int goal, Faction? likes)
        {
            SealRing ring = _painted ? _traySeals[index] : _rings[index];
            if (_painted)
            {
                ring.LikesIcon.sprite = PaintedUi.Sprite(likes.HasValue ? PaintedUi.FactionIconName(likes.Value) : "ic_swords");
            }
            else
            {
                ring.LikesIcon.sprite = UiKit.Sprite(likes.HasValue ? GetFactionPart(likes.Value) : "fort_gate");
            }
            if (ring.Progress == progress && ring.Goal == goal) return;
            ring.Plaque.gameObject.SetActive(goal > 0);
            ring.Progress = progress;
            ring.Goal = goal;
            ring.Gold.fillAmount = goal > 0 ? Mathf.Clamp01((float)progress / goal) : 0f;
            ring.Count.text = goal > 0 ? Kit.Loc.FormatNumber(progress) + "/" + Kit.Loc.FormatNumber(goal) : string.Empty;
        }

        public void SetSealVisible(bool visible, bool pop = false)
        {
            GameObject layer = _painted ? _traySealRow : _sealLayer.gameObject;
            SealRing[] list = _painted ? _traySeals : _rings;

            if (visible)
            {
                _sealHidden = false;
                _sealPopping = false;
                _sealPopTimer = 0f;
                for (int r = 0; r < 2; r++)
                {
                    if (list[r].PunchTimer <= 0f)
                    {
                        list[r].RingArt.localScale = Vector3.one;
                    }
                }
                GameSession session = Host.Session;
                if (session != null && session.State == GameState.Siege && !layer.activeSelf)
                {
                    layer.SetActive(true);
                }
                return;
            }
            if (_sealHidden)
            {
                return;
            }
            _sealHidden = true;
            if (pop && !Host.ReducedMotion && layer.activeSelf)
            {
                _sealPopping = true;
                _sealPopTimer = SealPopHideDuration;
            }
            else
            {
                _sealPopping = false;
                layer.SetActive(false);
            }
        }

        public void PunchSeal(int index = 0)
        {
            if (Host.ReducedMotion)
            {
                return;
            }
            int i = Mathf.Clamp(index, 0, 1);
            (_painted ? _traySeals[i] : _rings[i]).PunchTimer = SealPunchDuration;
        }

        public override void Refresh(string arg = null)
        {
            GameSession session = Host.Session;
            GameState state = session != null ? session.State : GameState.Map;
            bool isField = state == GameState.Field;
            bool isSiege = state == GameState.Siege;

            if (_painted)
            {
                NodeDef node = session != null ? session.CurrentNode : null;
                bool langChanged = _lastLang != Kit.Loc.Current;
                if (node != null && (_lastLevel != node.Level || langChanged))
                {
                    _lastLevel = node.Level;
                    _lastLang = Kit.Loc.Current;
                    _levelText.text = Kit.Loc.T("fort.level", Kit.Loc.FormatNumber(node.Level));
                }
                if (_world3D && _topCoinsText != null && session != null && session.Progress != null)
                {
                    int totalCoins = session.Progress.Coins;
                    if (_lastTopCoins != totalCoins || langChanged)
                    {
                        _lastTopCoins = totalCoins;
                        _topCoinsText.text = Kit.Loc.FormatNumber(totalCoins);
                    }
                }
                if (_phaseTitle != null)
                {
                    Kit.SetKey(_phaseTitle, isSiege ? "battle.siege" : "battle.field");
                }
                _sealHidden = false;
                _sealPopping = false;
                _sealPopTimer = 0f;
                for (int r = 0; r < 2; r++)
                {
                    _traySeals[r].PunchTimer = 0f;
                    _traySeals[r].RingArt.localScale = Vector3.one;
                }
                _traySealRow.SetActive(isSiege);
                if (isSiege && node != null && node.Fort != FortRule.TWIN)
                {
                    _traySeals[1].Root.gameObject.SetActive(false);
                }
                return;
            }

            if (isField && _fieldResult != session.LastBattleResult)
            {
                _fieldResult = session.LastBattleResult;
                _fieldTime = 0f;
                _bannerFade.alpha = 1f;
            }
            _fieldBanner.gameObject.SetActive(isField);
            _sealHidden = false;
            _sealPopping = false;
            _sealPopTimer = 0f;
            for (int r = 0; r < 2; r++)
            {
                _rings[r].PunchTimer = 0f;
                _rings[r].RingArt.localScale = Vector3.one;
            }
            _sealLayer.gameObject.SetActive(isSiege);

            if (isSiege && session.CurrentNode != null && session.CurrentNode.Fort != FortRule.TWIN)
            {
                _rings[1].Root.gameObject.SetActive(false);
            }
        }

        public override void Tick(float dt)
        {
            if (_painted)
            {
                if (!_traySealRow.activeSelf) return;
                TickSealList(_traySeals, _traySealRow, dt);
                return;
            }
            if (_fieldBanner.gameObject.activeInHierarchy && _bannerFade.alpha > 0f)
            {
                _fieldTime += dt;
                if (_fieldTime >= 1f)
                    _bannerFade.alpha = Host.ReducedMotion ? 0f : Mathf.Clamp01((1.2f - _fieldTime) / 0.2f);
            }
            if (!_sealLayer.gameObject.activeSelf) return;
            TickSealList(_rings, _sealLayer.gameObject, dt);
        }

        private void TickSealList(SealRing[] list, GameObject layer, float dt)
        {
            if (_sealPopping)
            {
                _sealPopTimer -= dt;
                float t = 1f - Mathf.Clamp01(_sealPopTimer / SealPopHideDuration);
                float s = t < 0.35f ? Mathf.Lerp(1f, 1.24f, t / 0.35f) : Mathf.Lerp(1.24f, 0f, (t - 0.35f) / 0.65f);
                for (int r = 0; r < 2; r++)
                {
                    list[r].RingArt.localScale = _painted ? new Vector3(1f, s, 1f) : new Vector3(s, s, 1f); // a wide bar must not grow past the tray
                }
                if (_sealPopTimer <= 0f)
                {
                    _sealPopping = false;
                    layer.SetActive(false);
                }
                return;
            }

            for (int r = 0; r < 2; r++)
            {
                SealRing ring = list[r];
                if (!ring.Root.gameObject.activeSelf) continue;
                if (ring.PunchTimer > 0f)
                {
                    ring.PunchTimer = Mathf.Max(0f, ring.PunchTimer - dt);
                    float s = Host.ReducedMotion ? 1f : Mathf.Lerp(1f, 1.12f, ring.PunchTimer / SealPunchDuration);
                    ring.RingArt.localScale = _painted ? new Vector3(1f, s, 1f) : new Vector3(s, s, 1f); // a wide bar must not grow past the tray
                }
            }
        }

        private void OnSpeedPressed()
        {
            SetSpeed(_speed >= 2 ? 1 : 2);
            ToggleSpeed?.Invoke();
        }

        private void UpdateSpeedVisual()
        {
            // Show the speed the next tap selects.
            _speedText.text = _speed == 2 ? "x1" : "x2";
            if (_painted && _speedIcon != null)
            {
                _speedIcon.sprite = PaintedUi.Sprite(_speed == 2 ? "ic_speed1" : "ic_speed2");
            }
        }

        private static Sprite BuildWhiteSprite()
        {
            if (_whiteSprite != null) return _whiteSprite;
            var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            tex.SetPixel(0, 0, Color.white);
            tex.Apply(false, true);
            _whiteSprite = Sprite.Create(tex, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 100f);
            return _whiteSprite;
        }

        private static void SetRingSize(SealRing ring, float size)
        {
            if (Mathf.Approximately(ring.Size, size)) return;
            ring.Size = size;
            ring.Root.sizeDelta = new Vector2(size, size);
            ring.LikesIcon.rectTransform.sizeDelta = Vector2.one * (size * 0.42f);
            ring.Plaque.anchoredPosition = Vector2.down * (size * 0.42f + 7f);
        }

        private void PositionAtWorld(Camera cam, RectTransform rt, Vector3 worldPos)
        {
            Vector3 screenPos = cam.WorldToScreenPoint(worldPos);
            Vector2 localPos;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_sealLayer, screenPos, cam, out localPos);
            rt.localPosition = localPos;
        }

        private static string GetFactionPart(Faction faction)
        {
            switch (faction)
            {
                case Faction.Grove: return "icon_faction_grove";
                case Faction.Frost: return "icon_faction_frost";
                default: return "icon_faction_ember";
            }
        }

        private static Sprite BuildCircleSprite(int size, bool ring = false)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var px = new Color32[size * size];
            float c = (size - 1) * 0.5f;
            float r = size * 0.5f - 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - c;
                    float dy = y - c;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (ring) d = Mathf.Abs(d - size * 0.31f) + r - size * 0.06f;
                    byte a = (byte)Mathf.RoundToInt(Mathf.Clamp01(r - d + 0.5f) * 255f);
                    px[y * size + x] = new Color32(255, 255, 255, a);
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
