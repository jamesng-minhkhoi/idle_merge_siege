using System;
using IMS.App;
using IMS.Domain;
using UnityEngine;
using UnityEngine.UI;

namespace IMS.View
{
    /// <summary>
    /// Draft HUD (hud_draft): non-blocking overlay with pause button, tip strip,
    /// credits pill, 3-offer quartermaster drawer tray, and Fight plate.
    /// </summary>
    public sealed class DraftHud : UiScreen
    {
        private sealed class OfferSlot
        {
            public UiButton Button;
            public RectTransform Rect;
            public CanvasGroup Frame;
            public Image CardBg;
            public Image Role;
            public Text Name;
            public Image Portrait;
            public RectTransform PortraitRect;
            public Image FactionIcon;
            public Image PriceFill;
            public Text PriceText;
            public string LastUnitId;
            public bool IsMatch;
            public HoldInspect Hold;
        }

        /// <summary>Set by the router once the troop card exists.</summary>
        public UnitInfoCard Info;
        public Button GetOfferInfoButton(int index) { return _slots[index].Rect.Find("InfoButton").GetComponent<Button>(); }

        private void AddOfferInfo()
        {
            for (int i = 0; i < _slots.Length; i++)
            {
                OfferSlot slot = _slots[i];
                Func<UnitInfo?> subject = () => slot.LastUnitId == null ? (UnitInfo?)null : UnitInfo.Unit(slot.LastUnitId);
                slot.Hold = UnitInfoCard.AddHold(slot.Rect.gameObject, () => Info, subject);
                var rt = (RectTransform)UnitInfoCard.AddButton(Kit, slot.Rect, () => Info, subject).transform;
                rt.anchorMin = rt.anchorMax = new Vector2(1f, 0.4f);
                rt.pivot = new Vector2(1f, 0f);
                rt.anchoredPosition = new Vector2(-2f, 0f);
                // 38x44: any wider would take the middle of the offer, which is its buy.
                rt.GetComponent<Image>().raycastPadding = new Vector4(-12f, -11f, -4f, -11f);
            }
        }

        private const float TrayX = -2f;
        private const float TrayY = 604f;
        private const float TrayW = 364f;
        private const float TrayH = 94f;
        private const float CreditRightX = 346f;
        private const float CreditY = 564f;
        private const float CreditH = 34f;
        private static readonly float[] SlotCentersX = { 78f, 180f, 282f };

        private const float TrayHeight3D = 148f;
        private const float Bench3dWidth = 90f;
        private const float ShopColumnRightInset = 8f;
        private const float ShopColumnBottomInset = 6f;
        private RectTransform _benchRail;
        private readonly RectTransform[] _benchRailCuts = new RectTransform[4];
        private RectTransform _undoLock;
        private static Sprite _clearSprite;

        private readonly bool _painted;
        private readonly bool _world3D;
        private readonly RectTransform _topBlock;
        private readonly RectTransform _bottomBlock;
        private readonly CanvasGroup _drawerGroup;
        private float _exit;
        private readonly RectTransform _trayRect;
        private readonly RectTransform _trayContent;
        private readonly RectTransform _trayGroup;
        private readonly RectTransform _offersGroup;
        private readonly RectTransform _topBar;
        private readonly RectTransform _levelPill;
        private readonly Text _levelText;
        private readonly RectTransform _topCoinsPill;
        private readonly Text _topCoinsText;
        private readonly RectTransform _tileSignLayer;
        private readonly RectTransform[] _benchSlots = new RectTransform[BoardGeometry.ReserveSlotCount];
        private readonly Text[] _benchRanks = new Text[BoardGeometry.ReserveSlotCount];
        private readonly Text _capacity;
        private readonly Text _waiting;
        private readonly Image[] _tileSigns = new Image[BoardGeometry.BoardSlotCount];
        private readonly Image _drawer;
        private static Sprite _linen;
        private readonly RectTransform _creditsPill;
        private readonly Text _creditsText;
        private readonly RectTransform _tipStrip;
        private readonly Text _tipText;
        private readonly RectTransform _tipBadge;
        private readonly Text _tipBadgeText;
        /// <summary>The green step number on the tip strip; 0 hides it.</summary>
        public void SetTipBadge(int number)
        {
            if (_tipBadge == null) return;
            _tipBadge.gameObject.SetActive(number > 0);
            if (number > 0) _tipBadgeText.text = Kit.Loc.FormatNumber(number);
        }
        private readonly OfferSlot[] _slots = new OfferSlot[3];

        private readonly Text _rerollText;
        private readonly RectTransform _rerollIcon;
        private readonly Text _singleTypeText;
        private bool _beigeFight;

        private string _tipKey = string.Empty;
        private bool _hasShop;
        private float _pulseClock;
        private float _creditsPopTimer;
        private int _lastCredits = -1;
        private int _lastTopCoins = -1;
        private int _lastLevel = -1;
        private string _lastLang;
        private bool _slotsBuilt;
        private float _safeLeft;
        private float _safeRight;
        private float _safeTop;
        private float _safeBottom;

        public Action<int> BuyOffer;
        public Action Fight;
        public Action Pause;
        public Action ShowMe;
        public Action UndoRecruit;
        public UiButton UndoButton { get; private set; }
        public Action Reroll;
        /// <summary>Only built for the shipping 3D tray; null in the older looks.</summary>
        public UiButton RerollButton { get; private set; }

        public RectTransform TrayRect { get { return _trayRect; } }
        public RectTransform TipStripRect { get { return _tipStrip; } }
        public RectTransform LevelPillRect { get { return _levelPill; } }
        public RectTransform TopCoinsPillRect { get { return _topCoinsPill; } }
        public RectTransform CreditsPillRect { get { return _creditsPill; } }
        public RectTransform GetOfferRect(int index) { return _slots[index].Rect; }
        public RectTransform GetOfferPortraitRect(int index) { return _slots[index].PortraitRect; }
        public UiButton PauseButton { get; private set; }
        public UiButton ShowMeButton { get; private set; }
        public UiButton FightButton { get; private set; }
        public UiButton GetOfferButton(int index) { return _slots[index].Button; }

        public DraftHud(UiKit kit, IUiHost host, RectTransform parent) : base(kit, host)
        {
            _painted = PaintedLook.PaintedInterface;
            _world3D = PaintedLook.World3D;

            // Non-blocking root: NO raycast image so board drags/taps pass straight through.
            Root = UiKit.Rect("DraftHud", parent);
            UiKit.Stretch(Root);
            UndoButton = Kit.Tag(Root, "draft.undo", 10f, 65f, 98f, 44f, () => UndoRecruit?.Invoke(), 13f);
            UndoButton.gameObject.SetActive(false);

            if (_painted)
            {
                for (int i = 0; i < _benchSlots.Length; i++)
                {
                    RectTransform slot = UiKit.Rect("BenchSlot" + i, Root);
                    _benchSlots[i] = slot;
                    var frame = slot.gameObject.AddComponent<Image>();
                    frame.sprite = Ui3d.PlainRoundedPill();
                    frame.type = Image.Type.Sliced;
                    frame.fillCenter = false;
                    frame.pixelsPerUnitMultiplier = 12f;
                    frame.color = PaintedUi.GoldStar;
                    frame.raycastTarget = false;
                    _benchRanks[i] = BenchLabel(slot, "Rank", 27f, 17f);
                    var rank = (RectTransform)_benchRanks[i].transform.parent;
                    rank.anchorMin = rank.anchorMax = new Vector2(0.5f, 0f);
                    rank.pivot = new Vector2(0.5f, 0f);
                }
                _tileSignLayer = UiKit.Rect("EmptyTileSigns", Root);
                UiKit.Stretch(_tileSignLayer);
                Sprite plusSp = PaintedUi.Sprite("ic_plus");
                for (int i = 0; i < _tileSigns.Length; i++)
                {
                    RectTransform prt = UiKit.Rect("Plus_" + i, _tileSignLayer);
                    prt.anchorMin = prt.anchorMax = prt.pivot = new Vector2(0.5f, 0.5f);
                    prt.sizeDelta = new Vector2(22f, 22f);
                    var pImg = prt.gameObject.AddComponent<Image>();
                    pImg.sprite = plusSp;
                    pImg.color = _world3D ? Color.white : new Color(1f, 1f, 1f, 0.35f);
                    pImg.preserveAspect = true;
                    pImg.raycastTarget = false;
                    prt.gameObject.SetActive(false);
                    _tileSigns[i] = pImg;
                }

                _capacity = BenchLabel(Root, "Bench", 72f, 40f);
                _waiting = BenchLabel(Root, "Waiting", 72f, 48f);
                Kit.SetKey(_waiting, "bench.wait");
            }

            if (_world3D)
            {
                _topBar = UiKit.Rect("TopBar", Root);
                _topBar.anchorMin = new Vector2(0f, 1f);
                _topBar.anchorMax = new Vector2(1f, 1f);
                _topBar.pivot = new Vector2(0.5f, 1f);
                _topBar.offsetMin = new Vector2(0f, -60f);
                _topBar.offsetMax = Vector2.zero;

                _topBlock = UiKit.Rect("Top", _topBar);
                UiKit.Stretch(_topBlock);

                // Top-left dark green pill with localised level label.
                _levelPill = UiKit.Rect("LevelPill", _topBlock);
                _levelPill.anchorMin = new Vector2(0f, 0.5f);
                _levelPill.anchorMax = new Vector2(0f, 0.5f);
                _levelPill.pivot = new Vector2(0f, 0.5f);
                _levelPill.sizeDelta = new Vector2(114f, 38f);
                _levelPill.anchoredPosition = new Vector2(8f, 0f);
                var stagePillImg = _levelPill.gameObject.AddComponent<Image>();
                SiegePlate.Apply(stagePillImg, SiegePlate.Pine);
                stagePillImg.raycastTarget = false;

                RectTransform stageTxtRt = UiKit.Rect("LevelText", _levelPill);
                UiKit.Stretch(stageTxtRt);
                stageTxtRt.offsetMin = new Vector2(9f, 2f);
                stageTxtRt.offsetMax = new Vector2(-9f, -2f);
                _levelText = Kit.LabelIn(stageTxtRt, null, 16f, title: true, colour: PaintedUi.InkLight, align: TextAnchor.MiddleCenter, wrap: false, minSize: 10);

                // Pause stays inside the safe area.
                PauseButton = Make3dPauseButton(_topBlock, () => Pause?.Invoke());
                if (PauseButton.Content.childCount > 0) SiegePlate.Action(PauseButton);
                var p3Rt = (RectTransform)PauseButton.transform;
                p3Rt.anchorMin = p3Rt.anchorMax = new Vector2(1f, 0.5f);
                p3Rt.pivot = new Vector2(1f, 0.5f);
                p3Rt.anchoredPosition = new Vector2(-8f, 0f);

                // Top-right coin pill next to pause button (shows total player coins).
                _topCoinsPill = UiKit.Rect("TopCoinsPill", _topBlock);
                _topCoinsPill.anchorMin = new Vector2(1f, 0.5f);
                _topCoinsPill.anchorMax = new Vector2(1f, 0.5f);
                _topCoinsPill.pivot = new Vector2(1f, 0.5f);
                _topCoinsPill.sizeDelta = new Vector2(86f, 38f);
                _topCoinsPill.anchoredPosition = new Vector2(-60f, 0f);
                var topCoinBg = _topCoinsPill.gameObject.AddComponent<Image>();
                SiegePlate.Apply(topCoinBg, SiegePlate.Pine);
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

                // Show Me button sits cleanly between stage pill and coin pill when offered.
                ShowMeButton = Make3dSlicedButton(_topBlock, "help.show", "btn_green", "btn_green", 80f, 40f, () => ShowMe?.Invoke());
                var show3Rt = (RectTransform)ShowMeButton.transform;
                show3Rt.anchorMin = show3Rt.anchorMax = new Vector2(1f, 0.5f);
                show3Rt.pivot = new Vector2(1f, 0.5f);
                show3Rt.anchoredPosition = new Vector2(-152f, 0f);
                ShowMeButton.Art.raycastPadding = new Vector4(-4f, -4f, -4f, -4f);
                RectTransform show3LblRt = UiKit.Rect("Label", ShowMeButton.Content);
                UiKit.Stretch(show3LblRt);
                show3LblRt.offsetMin = new Vector2(6f, 3f);
                show3LblRt.offsetMax = new Vector2(-6f, -3f);
                ShowMeButton.Label = Kit.LabelIn(show3LblRt, "help.show", 12f, title: true, colour: PaintedUi.InkLight, align: TextAnchor.MiddleCenter, wrap: true, minSize: 10);
                SiegePlate.Action(ShowMeButton);
                ShowMeButton.gameObject.SetActive(false);

                // Bottom full-width dark brown tray with light rim (no side bands).
                _bottomBlock = UiKit.Rect("Bottom", Root);
                UiKit.Stretch(_bottomBlock);
                _drawerGroup = _bottomBlock.gameObject.AddComponent<CanvasGroup>();

                _trayRect = UiKit.Rect("Tray", _bottomBlock);
                _trayRect.anchorMin = new Vector2(0f, 0f);
                _trayRect.anchorMax = new Vector2(1f, 0f);
                _trayRect.pivot = new Vector2(0.5f, 0f);
                _trayRect.offsetMin = Vector2.zero;
                _trayRect.offsetMax = new Vector2(0f, TrayHeight3D);

                var tray3Img = _trayRect.gameObject.AddComponent<Image>();
                Ui3d.ApplySliced(tray3Img, "tray", "tray");
                tray3Img.raycastTarget = true;
                _drawer = tray3Img;

                _trayContent = UiKit.Rect("TrayContent", _trayRect);
                UiKit.Stretch(_trayContent);

                _trayGroup = UiKit.Rect("TrayGroup", _trayContent);
                UiKit.Stretch(_trayGroup);
                _trayGroup.offsetMin = new Vector2(8f, 8f);
                _trayGroup.offsetMax = new Vector2(-8f, -10f);

                _offersGroup = UiKit.Rect("OffersGroup", _trayGroup);
                _offersGroup.anchorMin = new Vector2(0f, 0f);
                _offersGroup.anchorMax = new Vector2(0.70f, 1f);
                _offersGroup.offsetMin = Vector2.zero;
                _offersGroup.offsetMax = new Vector2(-4f, 0f);
                Build3dOfferSlots();

                // Keep the D41 credits and Fight column beside the three cards.
                RectTransform right3Col = UiKit.Rect("RightColumn", _trayGroup);
                right3Col.anchorMin = new Vector2(0.72f, 0f);
                right3Col.anchorMax = new Vector2(1f, 1f);
                right3Col.offsetMin = new Vector2(4f, 0f);
                right3Col.offsetMax = Vector2.zero;

                _creditsPill = UiKit.Rect("CreditsPill", right3Col);
                _creditsPill.anchorMin = new Vector2(0f, 1f);
                _creditsPill.anchorMax = new Vector2(1f, 1f);
                _creditsPill.pivot = new Vector2(0.5f, 1f);
                _creditsPill.sizeDelta = new Vector2(0f, 30f);
                _creditsPill.anchoredPosition = Vector2.zero;
                var cred3Bg = _creditsPill.gameObject.AddComponent<Image>();
                Ui3d.ApplySlicedWithFallback(cred3Bg, "pill_brown", "pill", "pill_dark");
                cred3Bg.raycastTarget = false;

                RectTransform cred3IconRt = UiKit.Rect("Icon", _creditsPill);
                cred3IconRt.anchorMin = new Vector2(0f, 0.5f);
                cred3IconRt.anchorMax = new Vector2(0f, 0.5f);
                cred3IconRt.pivot = new Vector2(0f, 0.5f);
                cred3IconRt.sizeDelta = new Vector2(22f, 22f);
                cred3IconRt.anchoredPosition = new Vector2(7f, 0f);
                var cred3Icon = cred3IconRt.gameObject.AddComponent<Image>();
                cred3Icon.sprite = Ui3d.SpriteOrPainted("icon_coin", "ic_coin");
                cred3Icon.preserveAspect = true;
                cred3Icon.raycastTarget = false;

                RectTransform cred3TxtRt = UiKit.Rect("Count", _creditsPill);
                UiKit.Stretch(cred3TxtRt);
                cred3TxtRt.offsetMin = new Vector2(30f, 1f);
                cred3TxtRt.offsetMax = new Vector2(-6f, -1f);
                _creditsText = Kit.LabelIn(cred3TxtRt, null, 18f, title: true, colour: PaintedUi.InkLight, align: TextAnchor.MiddleCenter, wrap: false, minSize: 10);

                FightButton = Make3dSlicedButton(right3Col, "battle.start", "btn_red", "btn_play", 94f, 92f, () => Fight?.Invoke());
                var fight3Rt = (RectTransform)FightButton.transform;
                fight3Rt.anchorMin = new Vector2(0f, 0f);
                fight3Rt.anchorMax = new Vector2(1f, 1f);
                fight3Rt.offsetMin = Vector2.zero;
                fight3Rt.offsetMax = new Vector2(0f, -35f);

                RectTransform swords3Rt = UiKit.Rect("Swords", FightButton.Content);
                swords3Rt.anchorMin = new Vector2(0.16f, 0.42f);
                swords3Rt.anchorMax = new Vector2(0.84f, 0.90f);
                swords3Rt.offsetMin = swords3Rt.offsetMax = Vector2.zero;
                var swords3Img = swords3Rt.gameObject.AddComponent<Image>();
                swords3Img.sprite = Ui3d.SpriteOrPainted("icon_swords", "ic_swords");
                swords3Img.preserveAspect = true;
                swords3Img.raycastTarget = false;

                RectTransform fight3LblRt = UiKit.Rect("Label", FightButton.Content);
                fight3LblRt.anchorMin = new Vector2(0.06f, 0.07f);
                fight3LblRt.anchorMax = new Vector2(0.94f, 0.45f);
                fight3LblRt.offsetMin = fight3LblRt.offsetMax = Vector2.zero;
                FightButton.Label = Kit.LabelIn(fight3LblRt, "battle.start", 20f, title: true, colour: SiegePlate.Cream, align: TextAnchor.MiddleCenter, wrap: true, minSize: 12);
                SiegePlate.Action(FightButton, true);

                // Free reroll (level 9+), between the credits and Fight. No raycast padding, so the two never overlap.
                RerollButton = Make3dSlicedButton(right3Col, "reroll", "btn_green", "btn_green", 92f, 48f, () => Reroll?.Invoke());
                _rerollIcon = UiKit.Rect("Icon", RerollButton.Content);
                var rerollImg = _rerollIcon.gameObject.AddComponent<Image>();
                rerollImg.sprite = Ui3d.SpriteOrPainted("icon_retry", "ic_retry");
                rerollImg.preserveAspect = true;
                rerollImg.raycastTarget = false;
                _rerollIcon.anchorMin = new Vector2(0.05f, 0.3f);
                _rerollIcon.anchorMax = new Vector2(0.23f, 0.7f);
                _rerollIcon.offsetMin = _rerollIcon.offsetMax = Vector2.zero;
                RectTransform rerollLblRt = UiKit.Rect("Label", RerollButton.Content);
                rerollLblRt.anchorMin = new Vector2(0.25f, 0.08f);
                rerollLblRt.anchorMax = new Vector2(0.95f, 0.92f);
                rerollLblRt.offsetMin = rerollLblRt.offsetMax = Vector2.zero;
                _rerollText = Kit.LabelIn(rerollLblRt, null, 12f, title: true, colour: SiegePlate.Cream, align: TextAnchor.MiddleCenter, wrap: true, minSize: 8);
                RerollButton.Label = _rerollText;
                SiegePlate.Action(RerollButton);
                RerollButton.gameObject.SetActive(false);

                // One-type levels show a single real card; this says why, in the space beside it.
                RectTransform singleRt = UiKit.Rect("SingleType", _offersGroup);
                singleRt.anchorMin = new Vector2(0.36f, 0.1f);
                singleRt.anchorMax = new Vector2(0.98f, 0.9f);
                singleRt.offsetMin = singleRt.offsetMax = Vector2.zero;
                _singleTypeText = Kit.LabelIn(singleRt, null, 13f, title: false, colour: PaintedUi.InkLight, align: TextAnchor.MiddleCenter, wrap: true, minSize: 10);
                _singleTypeText.gameObject.SetActive(false);

                // Keep the hint anchored above the expanded tray even when the shop closes.
                _tipStrip = UiKit.Rect("TipStrip", _bottomBlock);
                _tipStrip.anchorMin = new Vector2(0.04f, 0f);
                _tipStrip.anchorMax = new Vector2(0.96f, 0f);
                _tipStrip.pivot = new Vector2(0.5f, 0f);
                _tipStrip.sizeDelta = new Vector2(0f, 26f);
                _tipStrip.anchoredPosition = new Vector2(0f, TrayHeight3D + 4f);
                var tip3Bg = _tipStrip.gameObject.AddComponent<Image>();
                SiegePlate.Apply(tip3Bg, SiegePlate.TipPlate);
                tip3Bg.pixelsPerUnitMultiplier = 3f;
                tip3Bg.raycastTarget = false;
                FtueOverlay.Brass(_tipStrip.gameObject);

                RectTransform tip3TxtRt = UiKit.Rect("TipText", _tipStrip);
                UiKit.Stretch(tip3TxtRt);
                tip3TxtRt.offsetMin = new Vector2(36f, 1f);
                tip3TxtRt.offsetMax = new Vector2(-10f, -1f);
                _tipText = Kit.LabelIn(tip3TxtRt, null, 12f, title: false, colour: PaintedUi.InkDark, align: TextAnchor.MiddleCenter, wrap: true, minSize: 9);

                // The step's ordinal, on the left of the strip. Made after the text so the strip's first label stays the tip.
                _tipBadge = UiKit.Rect("Badge", _tipStrip);
                _tipBadge.anchorMin = _tipBadge.anchorMax = _tipBadge.pivot = new Vector2(0f, 0.5f);
                _tipBadge.anchoredPosition = new Vector2(8f, 0f);
                _tipBadge.sizeDelta = new Vector2(24f, 18f);
                var badgeBg = _tipBadge.gameObject.AddComponent<Image>();
                SiegePlate.Apply(badgeBg, SiegePlate.BadgePlate);
                badgeBg.pixelsPerUnitMultiplier = 4f;
                badgeBg.raycastTarget = false;
                RectTransform badgeTxt = UiKit.Rect("Number", _tipBadge);
                UiKit.Stretch(badgeTxt);
                _tipBadgeText = Kit.LabelIn(badgeTxt, null, 11f, title: true, colour: SiegePlate.Cream, align: TextAnchor.MiddleCenter, wrap: false, minSize: 9);
                _tipBadge.gameObject.SetActive(false);
                _tipStrip.gameObject.SetActive(false);

                Build3dBench();
                AddOfferInfo();
                ApplySafeAreaOffsets();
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

                // Top-left dark pill with level label.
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

                // Top-right pause button (44x44).
                PauseButton = MakePaintedSpriteButton(_topBlock, "btn_pause", "pause", null, 44f, 44f, () => Pause?.Invoke());
                var pauseRt = (RectTransform)PauseButton.transform;
                pauseRt.anchorMin = pauseRt.anchorMax = new Vector2(1f, 0.5f);
                pauseRt.pivot = new Vector2(1f, 0.5f);
                pauseRt.anchoredPosition = new Vector2(-12f, 0f);

                // Show Me button sits cleanly left of Pause when offered.
                ShowMeButton = MakePaintedSpriteButton(_topBlock, "help.show", "plate_scout", null, 114f, 44f, () => ShowMe?.Invoke());
                var showRt = (RectTransform)ShowMeButton.transform;
                showRt.anchorMin = showRt.anchorMax = new Vector2(1f, 0.5f);
                showRt.pivot = new Vector2(1f, 0.5f);
                showRt.anchoredPosition = new Vector2(-64f, 0f);
                RectTransform showLblRt = UiKit.Rect("Label", ShowMeButton.Content);
                UiKit.Stretch(showLblRt);
                showLblRt.offsetMin = new Vector2(8f, 4f);
                showLblRt.offsetMax = new Vector2(-8f, -4f);
                ShowMeButton.Label = Kit.LabelIn(showLblRt, "help.show", 13f, title: true, colour: PaintedUi.InkDark, align: TextAnchor.MiddleCenter, wrap: true, minSize: 11);
                ShowMeButton.LabelRest = PaintedUi.InkDark;
                ShowMeButton.gameObject.SetActive(false);

                // Bottom full-width tray from lower edge of field to physical bottom of screen.
                _bottomBlock = UiKit.Rect("Bottom", Root);
                UiKit.Stretch(_bottomBlock);
                _drawerGroup = _bottomBlock.gameObject.AddComponent<CanvasGroup>();

                _trayRect = UiKit.Rect("Tray", _bottomBlock);
                _trayRect.anchorMin = new Vector2(0f, 0f);
                _trayRect.anchorMax = new Vector2(1f, 0f);
                _trayRect.pivot = new Vector2(0.5f, 0f);
                _trayRect.sizeDelta = new Vector2(0f, PaintedField.TrayLogicalHeight);
                _trayRect.anchoredPosition = Vector2.zero;

                var trayImg = _trayRect.gameObject.AddComponent<Image>();
                PaintedUi.ApplySliced(trayImg, "tray");
                trayImg.raycastTarget = true;
                _drawer = trayImg;

                _trayContent = UiKit.Rect("TrayContent", _trayRect);
                UiKit.Stretch(_trayContent);

                _trayGroup = UiKit.Rect("TrayGroup", _trayContent);
                _trayGroup.anchorMin = new Vector2(0.5f, 0f);
                _trayGroup.anchorMax = new Vector2(0.5f, 1f);
                _trayGroup.pivot = new Vector2(0.5f, 0.5f);
                _trayGroup.sizeDelta = new Vector2(344f, 0f);
                _trayGroup.offsetMin = new Vector2(-172f, 8f);
                _trayGroup.offsetMax = new Vector2(172f, -10f);

                _offersGroup = UiKit.Rect("OffersGroup", _trayGroup);
                _offersGroup.anchorMin = new Vector2(0f, 0f);
                _offersGroup.anchorMax = new Vector2(0f, 1f);
                _offersGroup.pivot = new Vector2(0f, 0.5f);
                _offersGroup.sizeDelta = new Vector2(236f, 0f);
                _offersGroup.anchoredPosition = Vector2.zero;
                BuildPaintedOfferSlots();

                // Right column: recruit count pill above large red PLAY-shaped button.
                RectTransform rightCol = UiKit.Rect("RightColumn", _trayGroup);
                rightCol.anchorMin = new Vector2(1f, 0f);
                rightCol.anchorMax = new Vector2(1f, 1f);
                rightCol.pivot = new Vector2(1f, 0.5f);
                rightCol.sizeDelta = new Vector2(100f, 0f);
                rightCol.anchoredPosition = Vector2.zero;

                _creditsPill = UiKit.Rect("CreditsPill", rightCol);
                _creditsPill.anchorMin = new Vector2(0f, 1f);
                _creditsPill.anchorMax = new Vector2(1f, 1f);
                _creditsPill.pivot = new Vector2(0.5f, 1f);
                _creditsPill.sizeDelta = new Vector2(0f, 34f);
                _creditsPill.anchoredPosition = Vector2.zero;
                var credBg = _creditsPill.gameObject.AddComponent<Image>();
                PaintedUi.ApplySliced(credBg, "pill_dark");
                credBg.raycastTarget = false;

                RectTransform credIconRt = UiKit.Rect("Icon", _creditsPill);
                credIconRt.anchorMin = new Vector2(0f, 0.5f);
                credIconRt.anchorMax = new Vector2(0f, 0.5f);
                credIconRt.pivot = new Vector2(0f, 0.5f);
                credIconRt.sizeDelta = new Vector2(22f, 22f);
                credIconRt.anchoredPosition = new Vector2(12f, 0f);
                var credIcon = credIconRt.gameObject.AddComponent<Image>();
                credIcon.sprite = Resources.Load<Sprite>("UI/icon_credit") ?? PaintedUi.Sprite("ic_coin");
                credIcon.preserveAspect = true;
                credIcon.raycastTarget = false;

                RectTransform credTxtRt = UiKit.Rect("Count", _creditsPill);
                credTxtRt.anchorMin = new Vector2(0f, 0f);
                credTxtRt.anchorMax = new Vector2(1f, 1f);
                credTxtRt.offsetMin = new Vector2(36f, 2f);
                credTxtRt.offsetMax = new Vector2(-10f, -2f);
                _creditsText = Kit.LabelIn(credTxtRt, null, 20f, title: true, colour: PaintedUi.InkLight, align: TextAnchor.MiddleCenter, wrap: false, minSize: 12);

                FightButton = MakePaintedSpriteButton(rightCol, "battle.start", "btn_play", "btn_play_pressed", 100f, 100f, () => Fight?.Invoke());
                FightButton.DimWhenDisabled = true;
                var fightRt = (RectTransform)FightButton.transform;
                fightRt.anchorMin = new Vector2(0f, 0f);
                fightRt.anchorMax = new Vector2(1f, 1f);
                fightRt.offsetMin = Vector2.zero;
                fightRt.offsetMax = new Vector2(0f, -42f);

                RectTransform swordsRt = UiKit.Rect("Swords", FightButton.Content);
                swordsRt.anchorMin = new Vector2(0.20f, 0.42f);
                swordsRt.anchorMax = new Vector2(0.80f, 0.89f);
                swordsRt.offsetMin = swordsRt.offsetMax = Vector2.zero;
                var swordsImg = swordsRt.gameObject.AddComponent<Image>();
                swordsImg.sprite = PaintedUi.Sprite("ic_swords");
                swordsImg.preserveAspect = true;
                swordsImg.raycastTarget = false;

                RectTransform fightLblRt = UiKit.Rect("Label", FightButton.Content);
                fightLblRt.anchorMin = new Vector2(0.06f, 0.09f);
                fightLblRt.anchorMax = new Vector2(0.94f, 0.44f);
                fightLblRt.offsetMin = fightLblRt.offsetMax = Vector2.zero;
                FightButton.Label = Kit.LabelIn(fightLblRt, "battle.start", 18f, title: true, colour: PaintedUi.InkLight, align: TextAnchor.MiddleCenter, wrap: true, minSize: 11);
                FightButton.LabelRest = PaintedUi.InkLight;

                // Small paper hint plate sitting over the lower grass strip directly above the tray.
                _tipStrip = UiKit.Rect("TipStrip", _bottomBlock);
                _tipStrip.anchorMin = new Vector2(0.5f, 0f);
                _tipStrip.anchorMax = new Vector2(0.5f, 0f);
                _tipStrip.pivot = new Vector2(0.5f, 0f);
                _tipStrip.sizeDelta = new Vector2(328f, 26f);
                _tipStrip.anchoredPosition = new Vector2(0f, PaintedField.TrayLogicalHeight + 2f);
                var tipBg = _tipStrip.gameObject.AddComponent<Image>();
                PaintedUi.ApplySliced(tipBg, "plate_scout");
                tipBg.raycastTarget = false;

                RectTransform tipTxtRt = UiKit.Rect("TipText", _tipStrip);
                UiKit.Stretch(tipTxtRt);
                tipTxtRt.offsetMin = new Vector2(12f, 2f);
                tipTxtRt.offsetMax = new Vector2(-12f, -2f);
                _tipText = Kit.LabelIn(tipTxtRt, null, 12f, title: false, colour: PaintedUi.InkDark, align: TextAnchor.MiddleCenter, wrap: true, minSize: 10);
                _tipStrip.gameObject.SetActive(false);

                BuildRecruitFrame();
                AddOfferInfo();
                ApplySafeAreaOffsets();
                return;
            }

            _topBlock = Kit.Block("Top", Root, UiEdge.Top);
            _bottomBlock = Kit.Block("Bottom", Root, UiEdge.Bottom);
            _drawerGroup = _bottomBlock.gameObject.AddComponent<CanvasGroup>();

            PauseButton = Kit.PartButton(_topBlock, "btn_pause", 12f, 12f, 44f, 44f, () => Pause?.Invoke(), Shade.Hud);
            ShowMeButton = Kit.Tag(_topBlock, "help.show", 216f, 12f, 132f, 44f, () => ShowMe?.Invoke(), 13f);
            ShowMeButton.gameObject.SetActive(false);

            // Tip strip (linen slip above the tray; non-blocking)
            _tipStrip = Kit.Box("TipStrip", _bottomBlock, 14f, 562f, 260f, 34f);
            Image linen = Kit.Img(_tipStrip, "title_plaque_linen", 0f, 0f, 260f, 34f, Shade.Soft);
            UiKit.Stretch((RectTransform)linen.transform.parent);
            // The imported plaque has no slice borders.
            if (_linen == null)
            {
                Sprite src = linen.sprite;
                _linen = Sprite.Create(src.texture, src.rect, new Vector2(0.5f, 0.5f), 600f, 0,
                    SpriteMeshType.FullRect, new Vector4(94f, 48f, 94f, 48f));
            }
            linen.sprite = _linen;
            linen.type = Image.Type.Sliced;
            _tipText = Kit.Label(_tipStrip, null, 16f, 2f, 228f, 30f, 16f);
            _tipText.resizeTextMinSize = 13;
            _tipStrip.gameObject.SetActive(false);

            _creditsPill = Kit.Box("CreditsPill", _bottomBlock, CreditRightX - 98f, CreditY - 4f, 98f, CreditH + 8f);
            Kit.Img(_creditsPill, "btn_tag_linen", 0f, 0f, 98f, 42f, Shade.Soft);
            Kit.Img(_creditsPill, "icon_credit", 26f, 5f, 32f, 32f, contain: true);
            _creditsText = Kit.Label(_creditsPill, null, 58f, 3f, 30f, 36f, 22f, title: true, wrap: false);

            // Quartermaster drawer tray (catches touches so drags don't fall behind it)
            _trayRect = Kit.Box("Tray", _bottomBlock, TrayX, TrayY, TrayW, TrayH);
            Image trayCatch = _trayRect.gameObject.AddComponent<Image>();
            trayCatch.color = new Color(0f, 0f, 0f, 0f);
            trayCatch.raycastTarget = true;
            _drawer = Kit.Img(_trayRect, "container_tray_drawer", 0f, 0f, TrayW, TrayH, Shade.Pop, contain: false);

            BuildOfferSlots();
            AddOfferInfo();

            // Main action: Fight plate below tray
            FightButton = Kit.Main(_bottomBlock, "battle.start", 72f, 702f, 216f, 54f, () => Fight?.Invoke());
            FightButton.Label.rectTransform.offsetMax -= new Vector2(14f, 0f);
            FightButton.Label.rectTransform.offsetMin += new Vector2(14f, 0f);
        }

        public void SetSafeAreaInsets(float left, float right, float top, float bottom)
        {
            if (!_painted) return;
            _safeLeft = left;
            _safeRight = right;
            _safeTop = top;
            _safeBottom = bottom;
            ApplySafeAreaOffsets();
            foreach (OfferSlot slot in _slots) FitOfferName(slot);
        }

        // Both painted paths create one visible, wrapping name at its final size.
        private Text CreateOfferName(RectTransform content)
        {
            int size = _world3D ? 12 : 11;
            RectTransform label = UiKit.Rect("Name", content);
            SiegeFrame.Bounds(label, .06f, .045f, .94f, .32f);
            Text name = Kit.LabelIn(label, null, size, title: true, colour: PaintedUi.InkDark,
                align: TextAnchor.MiddleCenter, wrap: true, minSize: size);
            name.resizeTextForBestFit = false;
            return name;
        }

        private static void FitOfferName(OfferSlot slot)
        {
            RectTransform label = slot.Name.rectTransform;
            if (label.rect.width <= 0f || string.IsNullOrEmpty(slot.Name.text)) return;

            // Grow wrapped labels into the portrait area, never into the lower action row.
            float baseHeight = (label.anchorMax.y - label.anchorMin.y) * slot.Rect.rect.height;
            float extra = Mathf.Max(0f, Mathf.Ceil(slot.Name.preferredHeight) + 1f - baseHeight);
            label.offsetMax = Vector2.up * extra;
            slot.PortraitRect.offsetMin = Vector2.up * extra;
        }

        // 3D look (D40): no wooden frame. The bench count stands left of the reserve tiles, undo stands right of them.
        private void Build3dBench()
        {
            foreach (RectTransform slot in _benchSlots)
            {
                slot.GetComponent<Image>().enabled = false;
                slot.Find("Rank").gameObject.SetActive(false); // the 3D troops carry their own stars
            }
            foreach (Text label in new[] { _capacity, _waiting })
            {
                SiegePlate.Apply(label.transform.parent.GetComponent<Image>(), SiegePlate.Pine);
            }
            ((RectTransform)_capacity.transform.parent).sizeDelta = new Vector2(Bench3dWidth, 46f);
            _waiting.transform.parent.gameObject.SetActive(false); // joined with the bench count

            var undo = (RectTransform)UndoButton.transform;
            undo.anchorMin = undo.anchorMax = undo.pivot = new Vector2(0.5f, 0.5f);
            undo.sizeDelta = new Vector2(Bench3dWidth, 48f);
            SiegePlate.Action(UndoButton);
        }

        private void BuildRecruitFrame()
        {
            SiegeFrame.Skin(_drawer, "wood");
            SiegeFrame.Add(_topBar, "wood");
            SiegeFrame.Skin(_tipStrip.GetComponent<Image>(), "dark");
            _tipText.color = PaintedUi.InkLight;
            _tipStrip.SetParent(Root, false);
            _tipStrip.anchorMin = _tipStrip.anchorMax = new Vector2(.5f, 1f);
            _tipStrip.pivot = new Vector2(.5f, 1f);
            _benchRail = SiegeFrame.Add(Root, "rail");
            // The screen-space rail must not paint across either reserve silhouette.
            // Each clip displays the identical nine-slice at its original full size.
            Image sourceRail = _benchRail.GetComponent<Image>();
            for (int i = 0; i < _benchRailCuts.Length; i++)
            {
                RectTransform clip = UiKit.Rect("ReserveRailClip" + i, _benchRail);
                clip.anchorMin = clip.anchorMax = clip.pivot = new Vector2(.5f, .5f);
                clip.gameObject.AddComponent<RectMask2D>();
                RectTransform art = UiKit.Rect("RailArt", clip);
                art.anchorMin = art.anchorMax = art.pivot = new Vector2(.5f, .5f);
                Image image = art.gameObject.AddComponent<Image>();
                image.sprite = sourceRail.sprite;
                image.type = sourceRail.type;
                image.fillCenter = sourceRail.fillCenter;
                image.pixelsPerUnitMultiplier = sourceRail.pixelsPerUnitMultiplier;
                image.color = sourceRail.color;
                image.raycastTarget = false;
                _benchRailCuts[i] = clip;
                clip.gameObject.SetActive(false);
            }
            foreach (RectTransform slot in _benchSlots)
            {
                Image rim = slot.GetComponent<Image>();
                SiegeFrame.Skin(rim, "dark");
                rim.fillCenter = false;
            }

            // Keep the final purchase reversible even if the offers have closed.
            UndoButton.transform.SetParent(_trayGroup, false);
            SiegeFrame.Button(UndoButton, "blue");
            SiegeFrame.Bounds((RectTransform)UndoButton.transform, 0, 0, .385f, .416f);
            SiegeFrame.Bounds(UndoButton.Label.rectTransform, .26f, .05f, .83f, .95f);
            RectTransform arrow = SiegeFrame.Add(UndoButton.Content, "undo");
            SiegeFrame.Bounds(arrow, .055f, .27f, .26f, .73f);
            arrow.GetComponent<Image>().preserveAspect = true;
            _undoLock = SiegeFrame.Add(UndoButton.Content, "lock");
            SiegeFrame.Bounds(_undoLock, .83f, .31f, .96f, .69f);
            _undoLock.GetComponent<Image>().preserveAspect = true;

            _creditsPill.SetParent(_trayGroup, false);
            _creditsPill.pivot = new Vector2(.5f, .5f);
            SiegeFrame.Bounds(_creditsPill, .398f, 0, .668f, .416f);
            SiegeFrame.Skin(_creditsPill.GetComponent<Image>(), "dark");
            _creditsPill.Find("Icon").gameObject.SetActive(false);
            SiegeFrame.Bounds(_creditsText.rectTransform, .08f, .06f, .92f, .94f);
            SiegeFrame.Bounds((RectTransform)FightButton.transform.parent, .70f, 0, 1, 1);
            UiKit.Stretch((RectTransform)FightButton.transform);
            SiegeFrame.Button(FightButton, "red");
            SiegeFrame.Bounds(_offersGroup, 0, .445f, .668f, 1);
            for (int i = 0; i < _slots.Length; i++)
            {
                OfferSlot slot = _slots[i];
                SiegeFrame.Bounds(slot.Rect, i * .339f, 0, i * .339f + .322f, 1);
                SiegeFrame.Button(slot.Button, "paper");
                SiegeFrame.Bounds(slot.PortraitRect, .18f, .32f, .88f, .92f);
                RectTransform price = slot.PriceFill.rectTransform;
                SiegeFrame.Bounds(price, .065f, .66f, .32f, .92f);
                price.Find("Coin").gameObject.SetActive(false);
                UiKit.Stretch(slot.PriceText.rectTransform);
                slot.PriceText.resizeTextMinSize = 8;
                slot.PriceText.resizeTextMaxSize = 11;
                slot.FactionIcon.gameObject.SetActive(false);
                slot.Button.Content.Find("RankStar").gameObject.SetActive(false);
            }
        }

        private void ApplySafeAreaOffsets()
        {
            if (!_painted) return;
            if (_world3D)
            {
                _trayRect.offsetMin = new Vector2(-_safeLeft, -_safeBottom);
                _trayRect.offsetMax = new Vector2(_safeRight, _hasShop ? TrayHeight3D : 76f);
                _trayContent.offsetMin = new Vector2(_safeLeft, _safeBottom);
                _trayContent.offsetMax = new Vector2(-_safeRight, 0f);
                _trayGroup.offsetMin = new Vector2(8f, 8f);
                _trayGroup.offsetMax = new Vector2(-8f, -10f);

                _topBar.offsetMin = new Vector2(0f, -60f);
                _topBar.offsetMax = Vector2.zero;
                _topBlock.offsetMin = Vector2.zero;
                _topBlock.offsetMax = Vector2.zero;

                _tipStrip.anchoredPosition = new Vector2(0f, TrayHeight3D + 4f);
                return;
            }
            _trayRect.offsetMin = new Vector2(-_safeLeft, -_safeBottom);
            _trayRect.offsetMax = new Vector2(_safeRight, PaintedField.TrayLogicalHeight - _safeBottom);
            _trayContent.offsetMin = new Vector2(_safeLeft, _safeBottom);
            _trayContent.offsetMax = new Vector2(-_safeRight, 0f);
            float padBot = _safeBottom >= 8f ? 4f : 8f;
            _trayGroup.anchorMin = Vector2.zero;
            _trayGroup.anchorMax = Vector2.one;
            _trayGroup.offsetMin = new Vector2(10f, padBot);
            _trayGroup.offsetMax = new Vector2(-10f, -10f);

            _topBar.offsetMin = new Vector2(-_safeLeft, -60f + _safeTop);
            _topBar.offsetMax = new Vector2(_safeRight, _safeTop);
            _topBlock.offsetMin = new Vector2(_safeLeft, 0f);
            _topBlock.offsetMax = new Vector2(-_safeRight, -_safeTop);

            _tipStrip.anchoredPosition = new Vector2(0f, -64f);
        }

        public void UpdateEmptyTileSigns(Camera cam, BoardView3D board, NodeDef node, DraftSession draft)
        {
            if (!_painted || _tileSignLayer == null) return;
            bool canShow = cam != null && board != null && (_world3D || board.PaintedField != null) && node != null && draft != null;
            if (!canShow)
            {
                for (int i = 0; i < _tileSigns.Length; i++)
                {
                    if (_tileSigns[i].gameObject.activeSelf) _tileSigns[i].gameObject.SetActive(false);
                }
                return;
            }

            PaintedField pf = board.PaintedField;
            for (int s = 0; s < BoardGeometry.BoardSlotCount; s++)
            {
                Image img = _tileSigns[s];
                bool open = BoardGeometry.IsSlotOpen(node.Level, node.Slots, s);
                bool show = (_world3D || open) && draft.GetSquadAt(CellRef.Board(s)) == null;
                if (img.gameObject.activeSelf != show) img.gameObject.SetActive(show);
                if (!show) continue;

                if (_world3D)
                {
                    img.sprite = PaintedUi.Sprite(open ? "ic_plus" : "ic_lock");
                    img.color = open ? Color.white : new Color(.34f, .32f, .29f, .85f);
                    Vector3 world = board.GetPlayerCellPosition(CellRef.Board(s));
                    RectTransformUtility.ScreenPointToLocalPointInRectangle(_tileSignLayer,
                        cam.WorldToScreenPoint(world), cam, out Vector2 point);
                    img.rectTransform.anchoredPosition = point;
                    continue;
                }
                PaintedField.TileQuad q = pf.GetPlayerTile(s);
                Vector3 centerWorld = pf.ImageToGroundWorld(q.Center());
                Vector3 leftWorld = pf.ImageToGroundWorld(Vector2.Lerp(q.TL, q.BL, 0.5f));
                Vector3 rightWorld = pf.ImageToGroundWorld(Vector2.Lerp(q.TR, q.BR, 0.5f));

                Vector2 localCenter;
                Vector2 localLeft;
                Vector2 localRight;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(_tileSignLayer, cam.WorldToScreenPoint(centerWorld), cam, out localCenter);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(_tileSignLayer, cam.WorldToScreenPoint(leftWorld), cam, out localLeft);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(_tileSignLayer, cam.WorldToScreenPoint(rightWorld), cam, out localRight);

                float tileLocalW = Mathf.Max(20f, Mathf.Abs(localRight.x - localLeft.x));
                float iconSize = Mathf.Clamp(tileLocalW * 0.30f, 16f, 34f);
                RectTransform rt = img.rectTransform;
                rt.localPosition = localCenter;
                rt.sizeDelta = new Vector2(iconSize, iconSize);
            }
        }

        private UiButton MakePaintedSpriteButton(RectTransform parent, string name, string restSprite, string pressedSprite, float w, float h, Action onPress)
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

        private UiButton Make3dSlicedButton(RectTransform parent, string name, string ui3dName, string paintedFallback, float w, float h, Action onPress)
        {
            RectTransform rt = UiKit.Rect(name, parent);
            rt.sizeDelta = new Vector2(w, h);
            var ui = rt.gameObject.AddComponent<UiButton>();
            RectTransform art = UiKit.Rect("Art", rt);
            UiKit.Stretch(art);
            var artImg = art.gameObject.AddComponent<Image>();
            bool fromUi3d;
            Sprite rest = Ui3d.SpriteOrPainted(ui3dName, paintedFallback, out fromUi3d);
            Ui3d.ApplySprite(artImg, rest, fromUi3d);
            artImg.raycastTarget = true;
            float px = Mathf.Max(0f, (48f - w) * 0.5f);
            float py = Mathf.Max(0f, (48f - h) * 0.5f);
            artImg.raycastPadding = new Vector4(-px, -py, -px, -py);
            ui.Art = artImg;
            ui.Rest = rest;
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

        private UiButton Make3dPauseButton(RectTransform parent, Action onPress)
        {
            const float size = 48f;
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

        private void Build3dOfferSlots()
        {
            if (_slotsBuilt) return;
            _slotsBuilt = true;
            bool cardFrom3d;
            Sprite cardRest = Ui3d.SpriteOrPainted("card", "card", out cardFrom3d);
            Sprite cardChosen = PaintedUi.Sprite("card_chosen");
            bool pillFrom3d;
            Sprite pillSprite = Ui3d.SpriteOrPainted("pill_brown", "pill", "pill_dark", out pillFrom3d);
            Sprite coinSprite = Ui3d.SpriteOrPainted("icon_coin", "ic_coin");
            Sprite starSprite = Ui3d.SpriteOrPainted("star", "ic_star");

            float[] minXs = { 0f, 0.3425f, 0.685f };
            float[] maxXs = { 0.315f, 0.6575f, 1f };

            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                RectTransform slotRt = UiKit.Rect("Offer_" + i, _offersGroup);
                slotRt.anchorMin = new Vector2(minXs[i], 0f);
                slotRt.anchorMax = new Vector2(maxXs[i], 1f);
                slotRt.offsetMin = Vector2.zero;
                slotRt.offsetMax = Vector2.zero;

                var uiBtn = slotRt.gameObject.AddComponent<UiButton>();
                var artRt = UiKit.Rect("Art", slotRt);
                UiKit.Stretch(artRt);
                var artImg = artRt.gameObject.AddComponent<Image>();
                Ui3d.ApplySprite(artImg, cardRest, cardFrom3d);
                artImg.color = Color.white;
                artImg.raycastTarget = true;
                uiBtn.Art = artImg;
                uiBtn.Rest = cardRest;

                var contentRt = UiKit.Rect("Content", slotRt);
                UiKit.Stretch(contentRt);
                uiBtn.Content = contentRt;

                var btn = slotRt.gameObject.AddComponent<Button>();
                btn.transition = Selectable.Transition.None;
                btn.targetGraphic = artImg;
                btn.onClick.AddListener(() =>
                {
                    if (_slots[idx].Hold != null && _slots[idx].Hold.Consumed) return;
                    AudioService.Instance?.PlaySfx(SfxCue.S09_Press);
                    BuyOffer?.Invoke(idx);
                });
                uiBtn.Button = btn;

                // Subtle match glow border behind portrait.
                RectTransform frame = UiKit.Rect("MatchFrame", contentRt);
                UiKit.Stretch(frame);
                CanvasGroup glow = frame.gameObject.AddComponent<CanvasGroup>();
                glow.blocksRaycasts = false;
                var frameImg = frame.gameObject.AddComponent<Image>();
                frameImg.sprite = cardChosen;
                frameImg.type = (cardChosen != null && cardChosen.border.sqrMagnitude > 0.01f) ? Image.Type.Sliced : Image.Type.Simple;
                frameImg.raycastTarget = false;
                frame.gameObject.SetActive(false);

                // Big portrait filling most of the cream card, bottom just above the star (>= 58% height).
                RectTransform pRt = UiKit.Rect("Portrait", contentRt);
                pRt.anchorMin = new Vector2(0.02f, 0.395f);
                pRt.anchorMax = new Vector2(0.98f, 0.965f);
                pRt.offsetMin = pRt.offsetMax = Vector2.zero;
                Image pImg = pRt.gameObject.AddComponent<Image>();
                pImg.preserveAspect = true;
                pImg.raycastTarget = false;

                // Small faction badge in upper-left corner of card.
                RectTransform fRt = UiKit.Rect("Faction", contentRt);
                fRt.anchorMin = fRt.anchorMax = new Vector2(0f, 1f);
                fRt.pivot = new Vector2(0f, 1f);
                fRt.sizeDelta = new Vector2(18f, 18f);
                fRt.anchoredPosition = new Vector2(4f, -4f);
                Image fImg = fRt.gameObject.AddComponent<Image>();
                fImg.preserveAspect = true;
                fImg.raycastTarget = false;

                // Hidden role image kept non-null for shared slot struct.
                RectTransform rRt = UiKit.Rect("Role", contentRt);
                rRt.sizeDelta = Vector2.zero;
                Image role = rRt.gameObject.AddComponent<Image>();
                role.enabled = false;
                role.raycastTarget = false;

                // Star in the upper-right corner; the name has its place beneath the portrait.
                RectTransform starRt = UiKit.Rect("RankStar", contentRt);
                starRt.anchorMin = starRt.anchorMax = starRt.pivot = Vector2.one;
                starRt.sizeDelta = new Vector2(18f, 18f);
                starRt.anchoredPosition = new Vector2(-4f, -4f);
                Image starImg = starRt.gameObject.AddComponent<Image>();
                starImg.sprite = starSprite;
                starImg.preserveAspect = true;
                starImg.raycastTarget = false;

                Text name = CreateOfferName(contentRt);
                SiegeFrame.Bounds(name.rectTransform, .04f, .205f, .96f, .39f);

                // Brown pill with 1.3x coin and price at bottom of card.
                RectTransform priceRt = UiKit.Rect("PricePlate", contentRt);
                priceRt.anchorMin = new Vector2(0.07f, 0.03f);
                priceRt.anchorMax = new Vector2(0.93f, 0.20f);
                priceRt.offsetMin = priceRt.offsetMax = Vector2.zero;
                Image pf = priceRt.gameObject.AddComponent<Image>();
                Ui3d.ApplySprite(pf, pillSprite, pillFrom3d);
                pf.raycastTarget = false;

                RectTransform coinRt = UiKit.Rect("Coin", priceRt);
                coinRt.anchorMin = new Vector2(0f, 0.5f);
                coinRt.anchorMax = new Vector2(0f, 0.5f);
                coinRt.pivot = new Vector2(0f, 0.5f);
                coinRt.sizeDelta = new Vector2(17f, 17f);
                coinRt.anchoredPosition = new Vector2(5f, 0f);
                Image coinImg = coinRt.gameObject.AddComponent<Image>();
                coinImg.sprite = coinSprite;
                coinImg.preserveAspect = true;
                coinImg.raycastTarget = false;

                RectTransform pTxtRt = UiKit.Rect("CostText", priceRt);
                pTxtRt.anchorMin = Vector2.zero;
                pTxtRt.anchorMax = Vector2.one;
                pTxtRt.offsetMin = new Vector2(22f, 0f);
                pTxtRt.offsetMax = new Vector2(-5f, 0f);
                Text pText = Kit.LabelIn(pTxtRt, null, 17f, title: true, colour: PaintedUi.InkLight, align: TextAnchor.MiddleCenter, wrap: false, minSize: 10);
                pText.text = Kit.Loc.FormatNumber(1);

                _slots[i] = new OfferSlot
                {
                    Button = uiBtn,
                    Rect = slotRt,
                    Frame = glow,
                    CardBg = artImg,
                    Role = role,
                    Name = name,
                    Portrait = pImg,
                    PortraitRect = pRt,
                    FactionIcon = fImg,
                    PriceFill = pf,
                    PriceText = pText,
                    LastUnitId = null,
                    IsMatch = false
                };
            }
        }

        private void BuildPaintedOfferSlots()
        {
            if (_slotsBuilt) return;
            _slotsBuilt = true;
            Sprite cardRest = PaintedUi.Sprite("card");
            Sprite cardChosen = PaintedUi.Sprite("card_chosen");
            Sprite pillSprite = PaintedUi.Sprite("pill_dark");
            // Same token as the counter pill: recruits, not the coins earned between battles.
            Sprite coinSprite = Resources.Load<Sprite>("UI/icon_credit") ?? PaintedUi.Sprite("ic_coin");
            Sprite starSprite = PaintedUi.Sprite("ic_star");

            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                RectTransform slotRt = UiKit.Rect("Offer_" + i, _offersGroup);
                slotRt.anchorMin = new Vector2(0f, 0f);
                slotRt.anchorMax = new Vector2(0f, 1f);
                slotRt.pivot = new Vector2(0f, 0.5f);
                slotRt.sizeDelta = new Vector2(76f, 0f);
                slotRt.anchoredPosition = new Vector2(i * 80f, 0f);

                var uiBtn = slotRt.gameObject.AddComponent<UiButton>();
                var artRt = UiKit.Rect("Art", slotRt);
                UiKit.Stretch(artRt);
                var artImg = artRt.gameObject.AddComponent<Image>();
                artImg.sprite = cardRest;
                artImg.type = (cardRest != null && cardRest.border.sqrMagnitude > 0.01f) ? Image.Type.Sliced : Image.Type.Simple;
                artImg.color = Color.white;
                artImg.raycastTarget = true;
                uiBtn.Art = artImg;
                uiBtn.Rest = cardRest;

                var contentRt = UiKit.Rect("Content", slotRt);
                UiKit.Stretch(contentRt);
                uiBtn.Content = contentRt;

                var btn = slotRt.gameObject.AddComponent<Button>();
                btn.transition = Selectable.Transition.None;
                btn.targetGraphic = artImg;
                btn.onClick.AddListener(() =>
                {
                    if (_slots[idx].Hold != null && _slots[idx].Hold.Consumed) return;
                    AudioService.Instance?.PlaySfx(SfxCue.S09_Press);
                    BuyOffer?.Invoke(idx);
                });
                uiBtn.Button = btn;

                // Subtle chosen glow border (uses card_chosen sprite).
                RectTransform frame = UiKit.Rect("MatchFrame", contentRt);
                UiKit.Stretch(frame);
                CanvasGroup glow = frame.gameObject.AddComponent<CanvasGroup>();
                glow.blocksRaycasts = false;
                var frameImg = frame.gameObject.AddComponent<Image>();
                frameImg.sprite = cardChosen;
                frameImg.type = (cardChosen != null && cardChosen.border.sqrMagnitude > 0.01f) ? Image.Type.Sliced : Image.Type.Simple;
                frameImg.raycastTarget = false;
                frame.gameObject.SetActive(false);

                // Painted troop picture (Resources/Painted/Units/<id>_1, else legacy UI/unit_<id>).
                RectTransform pRt = UiKit.Rect("Portrait", contentRt);
                pRt.anchorMin = new Vector2(0.06f, 0.44f);
                pRt.anchorMax = new Vector2(0.94f, 0.95f);
                pRt.offsetMin = pRt.offsetMax = Vector2.zero;
                Image pImg = pRt.gameObject.AddComponent<Image>();
                pImg.preserveAspect = true;
                pImg.raycastTarget = false;

                // Small faction icon in upper-left corner of card.
                RectTransform fRt = UiKit.Rect("Faction", contentRt);
                fRt.anchorMin = fRt.anchorMax = new Vector2(0f, 1f);
                fRt.pivot = new Vector2(0f, 1f);
                fRt.sizeDelta = new Vector2(15f, 15f);
                fRt.anchoredPosition = new Vector2(4f, -4f);
                Image fImg = fRt.gameObject.AddComponent<Image>();
                fImg.preserveAspect = true;
                fImg.raycastTarget = false;

                // Hidden role image kept non-null to satisfy shared slot struct cleanly.
                RectTransform rRt = UiKit.Rect("Role", contentRt);
                rRt.sizeDelta = Vector2.zero;
                Image role = rRt.gameObject.AddComponent<Image>();
                role.enabled = false;
                role.raycastTarget = false;

                // Rank star directly beneath portrait.
                RectTransform starRt = UiKit.Rect("RankStar", contentRt);
                starRt.anchorMin = starRt.anchorMax = new Vector2(0.5f, 0.405f);
                starRt.pivot = new Vector2(0.5f, 0.5f);
                starRt.sizeDelta = new Vector2(13f, 13f);
                Image starImg = starRt.gameObject.AddComponent<Image>();
                starImg.sprite = starSprite;
                starImg.preserveAspect = true;
                starImg.raycastTarget = false;

                Text name = CreateOfferName(contentRt);

                // Dark cost pill at bottom of card.
                RectTransform priceRt = UiKit.Rect("PricePlate", contentRt);
                priceRt.anchorMin = new Vector2(0.09f, 0.04f);
                priceRt.anchorMax = new Vector2(0.91f, 0.175f);
                priceRt.offsetMin = priceRt.offsetMax = Vector2.zero;
                Image pf = priceRt.gameObject.AddComponent<Image>();
                pf.sprite = pillSprite;
                pf.type = (pillSprite != null && pillSprite.border.sqrMagnitude > 0.01f) ? Image.Type.Sliced : Image.Type.Simple;
                pf.raycastTarget = false;

                RectTransform coinRt = UiKit.Rect("Coin", priceRt);
                coinRt.anchorMin = new Vector2(0f, 0.5f);
                coinRt.anchorMax = new Vector2(0f, 0.5f);
                coinRt.pivot = new Vector2(0f, 0.5f);
                coinRt.sizeDelta = new Vector2(13f, 13f);
                coinRt.anchoredPosition = new Vector2(7f, 0f);
                Image coinImg = coinRt.gameObject.AddComponent<Image>();
                coinImg.sprite = coinSprite;
                coinImg.preserveAspect = true;
                coinImg.raycastTarget = false;

                RectTransform pTxtRt = UiKit.Rect("CostText", priceRt);
                pTxtRt.anchorMin = new Vector2(0f, 0f);
                pTxtRt.anchorMax = new Vector2(1f, 1f);
                pTxtRt.offsetMin = new Vector2(20f, 0f);
                pTxtRt.offsetMax = new Vector2(-5f, 0f);
                Text pText = Kit.LabelIn(pTxtRt, null, 12f, title: true, colour: PaintedUi.InkLight, align: TextAnchor.MiddleCenter, wrap: false, minSize: 11);
                pText.text = Kit.Loc.FormatNumber(1);

                _slots[i] = new OfferSlot
                {
                    Button = uiBtn,
                    Rect = slotRt,
                    Frame = glow,
                    CardBg = artImg,
                    Role = role,
                    Name = name,
                    Portrait = pImg,
                    PortraitRect = pRt,
                    FactionIcon = fImg,
                    PriceFill = pf,
                    PriceText = pText,
                    LastUnitId = null,
                    IsMatch = false
                };
            }
        }

        private void BuildOfferSlots()
        {
            if (_slotsBuilt) return;
            _slotsBuilt = true;
            Sprite clear = GetClearSprite();

            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                float cx = SlotCentersX[i];
                // Local to _trayRect (which starts at x = -2, y = 604)
                float slotW = 100f;
                float slotH = 80f;
                float slotX = cx - slotW * 0.5f - TrayX;
                float slotY = 7f;

                RectTransform slotRt = Kit.Box("Offer_" + i, _trayRect, slotX, slotY, slotW, slotH);
                var uiBtn = slotRt.gameObject.AddComponent<UiButton>();
                var artRt = UiKit.Rect("Art", slotRt);
                UiKit.Stretch(artRt);
                var artImg = artRt.gameObject.AddComponent<Image>();
                artImg.sprite = clear;
                artImg.color = Color.white;
                artImg.raycastTarget = true;
                uiBtn.Art = artImg;
                uiBtn.Rest = clear;

                var contentRt = UiKit.Rect("Content", slotRt);
                UiKit.Stretch(contentRt);
                uiBtn.Content = contentRt;

                var btn = slotRt.gameObject.AddComponent<Button>();
                btn.transition = Selectable.Transition.None;
                btn.targetGraphic = artImg;
                btn.onClick.AddListener(() =>
                {
                    if (_slots[idx].Hold != null && _slots[idx].Hold.Consumed) return;
                    AudioService.Instance?.PlaySfx(SfxCue.S09_Press);
                    BuyOffer?.Invoke(idx);
                });
                uiBtn.Button = btn;

                RectTransform frame = Kit.Box("MatchFrame", contentRt, 1f, -1f, 98f, 82f);
                CanvasGroup glow = frame.gameObject.AddComponent<CanvasGroup>();
                Color gold = new Color32(255, 214, 82, 255);
                Kit.Fill(frame, 0f, 0f, 98f, 1.5f, gold);
                Kit.Fill(frame, 0f, 80.5f, 98f, 1.5f, gold);
                Kit.Fill(frame, 0f, 1.5f, 1.5f, 79f, gold);
                Kit.Fill(frame, 96.5f, 1.5f, 1.5f, 79f, gold);
                frame.gameObject.SetActive(false);

                // Unit portrait (unit_<ID>)
                RectTransform pRt = Kit.Box("Portrait", contentRt, 3f, 11f, 44f, 48f);
                Image pImg = pRt.gameObject.AddComponent<Image>();
                pImg.preserveAspect = true;
                pImg.raycastTarget = false;

                Image fImg = Kit.Img(contentRt, "icon_faction_ember", 4f, 4f, 16f, 16f, Shade.Soft, true);
                Image role = Kit.Img(contentRt, "icon_role_shield", 4f, 27f, 16f, 16f, Shade.Soft, true);
                RectTransform caption = Kit.Box("Caption", contentRt, 4f, 56f, 92f, 24f);
                Text name = Kit.Label(caption, null, -92f, -24f, 276f, 72f, 34f, true, Ink.Linen, wrap: false);
                name.rectTransform.localScale = Vector3.one / 3f;
                name.GetComponent<OneLineText>().WrapAt(26);

                RectTransform priceRt = Kit.Box("PricePlate", contentRt, 77f, 2f, 20f, 20f);
                Image pf = Kit.Img(priceRt, "icon_credit", -2f, -2f, 24f, 24f, Shade.Soft);
                Text pText = Kit.Label(priceRt, null, 0f, 0f, 20f, 20f, 12f, true, Ink.Linen, wrap: false);
                pText.text = Kit.Loc.FormatNumber(1);

                _slots[i] = new OfferSlot
                {
                    Button = uiBtn,
                    Rect = slotRt,
                    Frame = glow,
                    Role = role,
                    Name = name,
                    Portrait = pImg,
                    PortraitRect = pRt,
                    FactionIcon = fImg,
                    PriceFill = pf,
                    PriceText = pText,
                    LastUnitId = null,
                    IsMatch = false
                };
            }
        }

        public void SetShowMeAvailable(bool available)
        {
            if (ShowMeButton != null && ShowMeButton.gameObject.activeSelf != available)
            {
                ShowMeButton.gameObject.SetActive(available);
                if (!_painted) LayoutTipStrip();
            }
        }

        private Text BenchLabel(RectTransform parent, string name, float w, float h)
        {
            RectTransform badge = UiKit.Rect(name, parent);
            badge.sizeDelta = new Vector2(w, h);
            Image bg = badge.gameObject.AddComponent<Image>();
            SiegeFrame.Skin(bg, "dark");
            bg.raycastTarget = false;
            RectTransform label = UiKit.Rect("Text", badge);
            UiKit.Stretch(label);
            label.offsetMin = new Vector2(3f, 0f);
            label.offsetMax = new Vector2(-3f, 0f);
            return Kit.LabelIn(label, null, 12f, true, PaintedUi.InkLight, TextAnchor.MiddleCenter, true);
        }

        public void PlaceBench(Camera cam, BoardView3D board)
        {
            if (!_painted || !IsOpen || cam == null) return;
            Vector2 centre = Vector2.zero;
            for (int i = 0; i < _benchSlots.Length; i++)
            {
                CellRef cell = CellRef.Reserve(i);
                PaintedField field = board.IsPainted ? board.PaintedField : null;
                Vector3 world = field != null ? field.GetReserveCenter(i) : board.GetPlayerCellPosition(cell);
                float span = field != null ? field.GetPlayerCellWorldWidth(cell) : BoardView3D.CellTileWidth;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(Root, cam.WorldToScreenPoint(world), cam, out Vector2 pos);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(Root, cam.WorldToScreenPoint(world + Vector3.right * span), cam, out Vector2 edge);
                float width = Mathf.Clamp(Mathf.Abs(edge.x - pos.x), 38f, 68f);
                _benchSlots[i].anchoredPosition = pos;
                _benchSlots[i].sizeDelta = new Vector2(width, width * 0.65f);
                centre += pos * 0.5f;
            }
            if (_world3D)
            {
                float x = (Root.rect.width - Bench3dWidth) * 0.5f - 6f;
                _capacity.transform.parent.localPosition = new Vector2(-x, centre.y);
                UndoButton.transform.localPosition = new Vector2(x, centre.y);
                return;
            }
            // The rail follows the projected slots. Its open centre leaves the world units visible.
            _benchRail.sizeDelta = new Vector2(0f, 62f);
            _benchRail.anchorMin = new Vector2(0f, .5f);
            _benchRail.anchorMax = new Vector2(1f, .5f);
            _benchRail.anchoredPosition = new Vector2(0f, centre.y);
            UpdateReserveRail(Host.Session != null ? Host.Session.CurrentDraft : null);
            float side = Root.rect.width * 0.5f - 40f;
            _capacity.transform.parent.localPosition = new Vector2(-side, centre.y);
            _waiting.transform.parent.localPosition = new Vector2(side, centre.y);
        }

        private void UpdateReserveRail(DraftSession draft)
        {
            if (_benchRail == null) return;
            Image original = _benchRail.GetComponent<Image>();
            bool occupied0 = draft != null && draft.GetSquadAt(CellRef.Reserve(0)) != null;
            bool occupied1 = draft != null && draft.GetSquadAt(CellRef.Reserve(1)) != null;
            _benchSlots[0].GetComponent<Image>().enabled = !occupied0;
            _benchSlots[1].GetComponent<Image>().enabled = !occupied1;
            original.enabled = !occupied0 && !occupied1;
            for (int i = 0; i < _benchRailCuts.Length; i++) _benchRailCuts[i].gameObject.SetActive(false);
            if (original.enabled) return;

            Rect rail = _benchRail.rect;
            if (rail.width <= 0f || rail.height <= 0f) return;
            float trim = Mathf.Min(8f, rail.height);
            SetReserveRailStrip(0, rail.xMin, rail.xMax, rail.yMin, rail.yMin + trim, rail.size);
            float left = rail.xMin;
            int strip = 1;
            for (int i = 0; i < _benchSlots.Length; i++)
            {
                if (!(i == 0 ? occupied0 : occupied1)) continue;
                RectTransform slot = _benchSlots[i];
                float x = _benchRail.InverseTransformPoint(slot.position).x;
                // Allow for the widest projected unit, not just the smaller empty-slot rim.
                float half = Mathf.Max(45f, slot.rect.width * .75f);
                float start = Mathf.Clamp(x - half, rail.xMin, rail.xMax);
                float end = Mathf.Clamp(x + half, rail.xMin, rail.xMax);
                if (start - left > 10f)
                    SetReserveRailStrip(strip++, left, start, rail.yMin + trim, rail.yMax, rail.size);
                left = Mathf.Max(left, end);
            }
            if (left < rail.xMax && strip < _benchRailCuts.Length)
                SetReserveRailStrip(strip, left, rail.xMax, rail.yMin + trim, rail.yMax, rail.size);
        }

        private void SetReserveRailStrip(int index, float x0, float x1, float y0, float y1, Vector2 size)
        {
            if (x1 <= x0 || y1 <= y0) return;
            RectTransform clip = _benchRailCuts[index];
            Vector2 center = new Vector2((x0 + x1) * .5f, (y0 + y1) * .5f);
            clip.sizeDelta = new Vector2(x1 - x0, y1 - y0);
            clip.anchoredPosition = center;
            RectTransform art = (RectTransform)clip.GetChild(0);
            art.sizeDelta = size;
            art.anchoredPosition = -center;
            clip.gameObject.SetActive(true);
        }

        // Right column: credits, then the reroll, then Fight. With no recruits left the tray is
        // low, so the disabled reroll sits beside Fight instead of above it.
        private void LayoutShopColumn(DraftSession draft)
        {
            RerollState state = draft != null ? draft.RerollStatus : RerollState.Hidden;
            bool reroll = state != RerollState.Hidden;
            bool stacked = reroll && _hasShop;
            bool beside = reroll && !_hasShop;

            var column = (RectTransform)FightButton.transform.parent;
            column.anchorMin = new Vector2(_hasShop ? .72f : reroll ? .08f : .2f, 0f);
            column.anchorMax = new Vector2(_hasShop ? 1f : reroll ? .92f : .8f, 1f);
            // Keep the open-shop column inside the tray's cream border (right and bottom).
            column.offsetMin = new Vector2(4f, _hasShop ? ShopColumnBottomInset : 0f);
            column.offsetMax = new Vector2(_hasShop ? -ShopColumnRightInset : 0f, 0f);

            _creditsPill.sizeDelta = new Vector2(0f, stacked ? 22f : 30f);
            var fight = (RectTransform)FightButton.transform;
            fight.anchorMin = new Vector2(beside ? .52f : 0f, 0f);
            fight.anchorMax = Vector2.one;
            fight.offsetMin = Vector2.zero;
            fight.offsetMax = new Vector2(0f, stacked ? -75f : _hasShop ? -35f : 0f);
            bool swords = _hasShop && !reroll;
            FightButton.Content.Find("Swords").gameObject.SetActive(swords);
            FightButton.Label.rectTransform.anchorMax = new Vector2(.94f, swords ? .45f : .93f);

            if (_beigeFight != reroll)
            {
                _beigeFight = reroll;
                if (reroll)
                {
                    SiegePlate.Apply(FightButton.Art, SiegePlate.Paper);
                    FightButton.Rest = FightButton.Pressed = FightButton.Art.sprite;
                    FightButton.LabelRest = PaintedUi.InkDark;
                    FightButton.Show();
                }
                else
                {
                    SiegePlate.Action(FightButton, true);
                }
            }

            RerollButton.gameObject.SetActive(reroll);
            if (!reroll) return;

            var rect = (RectTransform)RerollButton.transform;
            rect.anchorMin = new Vector2(0f, stacked ? 1f : 0f);
            rect.anchorMax = new Vector2(stacked ? 1f : .48f, 1f);
            rect.offsetMin = new Vector2(0f, stacked ? -72f : 0f);
            rect.offsetMax = new Vector2(0f, stacked ? -24f : 0f);
            RerollButton.Interactable = state == RerollState.Ready;
            switch (state)
            {
                case RerollState.Ready:
                    _rerollText.text = Kit.Loc.T("reroll.ready") + "\n" + Kit.Loc.T("reroll.free");
                    break;
                case RerollState.Used:
                    _rerollText.text = Kit.Loc.T("reroll.used");
                    break;
                case RerollState.NoNewUnit:
                    _rerollText.text = Kit.Loc.T("reroll.none");
                    break;
                default:
                    _rerollText.text = Kit.Loc.T("reroll.closed");
                    break;
            }
        }

        public void SetTip(string key)
        {
            string normalized = key ?? string.Empty;
            if (string.Equals(_tipKey, normalized, StringComparison.Ordinal))
            {
                return;
            }
            _tipKey = normalized;
            if (string.IsNullOrEmpty(_tipKey))
            {
                _tipStrip.gameObject.SetActive(false);
                _tipText.text = string.Empty;
            }
            else
            {
                Kit.SetKey(_tipText, _tipKey);
                _tipStrip.gameObject.SetActive(true);
                if (!_painted) LayoutTipStrip();
            }
        }

        public override void Refresh(string arg = null)
        {
            GameSession session = Host.Session;
            NodeDef node = session != null ? session.CurrentNode : null;
            DraftSession draft = session != null ? session.CurrentDraft : null;

            bool canUndo = session != null && session.CanUndoRecruit;
            UndoButton.gameObject.SetActive(_painted || canUndo);
            UndoButton.Interactable = canUndo;
            if (_undoLock != null) _undoLock.gameObject.SetActive(!canUndo);
            _hasShop = draft != null && (_world3D ? !draft.ShopClosed : node != null && node.Level >= 3);
            if (_world3D)
            {
                ApplySafeAreaOffsets();
                LayoutShopColumn(draft);
                bool single = _hasShop && draft.Pool.Count == 1;
                _singleTypeText.gameObject.SetActive(single);
                if (single) _singleTypeText.text = Kit.Loc.T("draft.single_type");
            }
            if (_painted && draft != null)
            {
                int occupied = 0;
                for (int i = 0; i < _benchSlots.Length; i++)
                {
                    DraftSquad squad = draft.GetSquadAt(CellRef.Reserve(i));
                    if (squad != null) occupied++;
                    _benchRanks[i].text = squad == null ? "+" : "T" + squad.Tier;
                }
                string count = Kit.Loc.FormatNumber(occupied) + "/" + Kit.Loc.FormatNumber(_benchSlots.Length);
                _capacity.text = Kit.Loc.T("bench.name") + "\n" + count;
                UpdateReserveRail(draft);
                if (_world3D)
                    _capacity.text = Kit.Loc.T("bench.name") + " " + count + "\n" + Kit.Loc.T("bench.wait");
                else
                    _waiting.transform.parent.gameObject.SetActive(true);
            }

            if (_painted)
            {
                _trayRect.gameObject.SetActive(true);
                _offersGroup.gameObject.SetActive(_hasShop && draft.Offers.Count > 0);
                _creditsPill.gameObject.SetActive(_hasShop);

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

                if (_hasShop)
                {
                    if (_lastCredits >= 0 && _lastCredits != draft.Credits && !Host.ReducedMotion)
                    {
                        _creditsPopTimer = 0.18f;
                    }
                    _lastCredits = draft.Credits;
                    _creditsText.text = _world3D ? Kit.Loc.FormatNumber(draft.Credits)
                        : Kit.Loc.T("draft.points", Kit.Loc.FormatNumber(draft.Credits));
                    for (int i = 0; i < 3; i++)
                    {
                        RefreshOffer(i, session.Catalog, draft, node.MaxTier);
                    }
                }
                else
                {
                    _lastCredits = -1;
                    foreach (OfferSlot slot in _slots) slot.Button.Interactable = false;
                }

                FightButton.Interactable = draft != null && draft.CanStartBattle;

                if (!string.IsNullOrEmpty(_tipKey))
                {
                    _tipText.text = Kit.Loc.T(_tipKey);
                    _tipStrip.gameObject.SetActive(true);
                }
                return;
            }

            _trayRect.gameObject.SetActive(_hasShop);
            _creditsPill.gameObject.SetActive(_hasShop);
            LayoutTipStrip();

            if (_hasShop)
            {
                _drawer.gameObject.SetActive(draft.Offers.Count > 0);
                _creditsText.text = Kit.Loc.FormatNumber(draft.Credits);
                for (int i = 0; i < 3; i++)
                {
                    RefreshOffer(i, session.Catalog, draft, node.MaxTier);
                }
            }

            FightButton.Interactable = draft != null && draft.CanStartBattle;

            if (!string.IsNullOrEmpty(_tipKey))
            {
                _tipText.text = Kit.Loc.T(_tipKey);
                FitTip();
                _tipStrip.gameObject.SetActive(true);
            }
        }

        public void ShowForState(bool draft, bool field)
        {
            if (_painted)
            {
                Show(draft);
                if (draft)
                {
                    _topBlock.gameObject.SetActive(true);
                    _drawerGroup.interactable = _drawerGroup.blocksRaycasts = true;
                    _drawerGroup.alpha = 1f;
                    _bottomBlock.anchoredPosition = Vector2.zero;
                }
                return;
            }
            if (field && IsOpen && !Host.ReducedMotion)
            {
                _topBlock.gameObject.SetActive(false);
                _drawerGroup.interactable = _drawerGroup.blocksRaycasts = false;
                return;
            }
            Show(draft);
            if (!draft) return;
            _exit = 0f;
            _topBlock.gameObject.SetActive(true);
            _drawerGroup.interactable = _drawerGroup.blocksRaycasts = true;
            _drawerGroup.alpha = 1f;
            _bottomBlock.anchoredPosition = Vector2.zero;
        }

        public void TickExit(float dt)
        {
            if (_painted) return;
            if (!IsOpen) return;
            _exit = Host.ReducedMotion ? 1f : Mathf.Clamp01(_exit + dt / 0.2f);
            _drawerGroup.alpha = 1f - _exit;
            _bottomBlock.anchoredPosition = Vector2.down * (180f * _exit * _exit);
            if (_exit >= 1f) Show(false);
        }

        public override void Tick(float dt)
        {
            if (_painted && _creditsPopTimer > 0f)
            {
                _creditsPopTimer = Mathf.Max(0f, _creditsPopTimer - dt);
                float t = _creditsPopTimer / 0.18f;
                float s = Host.ReducedMotion ? 1f : (1f + 0.18f * Mathf.Sin(t * Mathf.PI));
                _creditsText.transform.localScale = new Vector3(s, s, 1f);
            }
            if (!_hasShop) return;
            _pulseClock += dt;
            float pulse = Host.ReducedMotion ? 1f : (0.82f + 0.18f * Mathf.Sin(_pulseClock * 3f));

            for (int i = 0; i < 3; i++)
            {
                OfferSlot slot = _slots[i];
                if (!slot.IsMatch) continue;
                slot.Frame.alpha = pulse;
            }
        }

        private void RefreshOffer(int index, ContentCatalog catalog, DraftSession draft, int maxTier)
        {
            OfferSlot slot = _slots[index];
            bool exists = index < draft.Offers.Count;
            slot.Rect.gameObject.SetActive(exists);
            slot.Portrait.gameObject.SetActive(exists);
            if (!_painted)
            {
                slot.FactionIcon.transform.parent.gameObject.SetActive(exists);
                slot.PriceFill.color = draft.Credits > 0 ? Color.white : new Color32(160, 75, 60, 255);
                Vector2 position = slot.Rect.anchoredPosition;
                position.x = SlotCentersX[index] - TrayX;
                slot.Rect.anchoredPosition = position;
            }
            else
            {
                slot.PriceFill.color = draft.Credits > 0 ? Color.white : new Color32(145, 78, 66, 255);
            }
            slot.PriceText.text = Kit.Loc.FormatNumber(1);
            if (!exists)
            {
                slot.Button.Interactable = false;
                slot.Frame.gameObject.SetActive(false);
                slot.IsMatch = false;
                return;
            }

            string unitId = draft.Offers[index];
            UnitDef unit = catalog != null ? catalog.GetUnit(unitId) : null;
            bool canBuy = !draft.ShopClosed && draft.Credits > 0;
            bool isMatch = canBuy && IsMatchOffer(draft, maxTier, unitId);

            if (!string.Equals(slot.LastUnitId, unitId, StringComparison.Ordinal))
            {
                slot.LastUnitId = unitId;
                if (_painted)
                {
                    Sprite portrait = _world3D ? Ui3d.UnitPortrait(unitId) : PaintedUi.UnitPortraitSprite(unitId);
                    slot.Portrait.sprite = portrait;
                    slot.Portrait.enabled = portrait != null;
                    Kit.SetKey(slot.Name, "unit." + unitId);
                }
                else
                {
                    Sprite portrait = LoadOptionalSprite("unit_" + unitId);
                    slot.Portrait.sprite = portrait;
                    PlacePortrait(slot.PortraitRect, unitId);
                    Kit.SetKey(slot.Name, "unit." + unitId);
                    Kit.SetPart(slot.Role, RolePart(unit != null ? unit.Role : UnitRole.Melee));
                    slot.Portrait.enabled = portrait != null;
                }
            }

            Faction faction = unit != null ? unit.Faction : Faction.Ember;
            if (_painted)
            {
                slot.FactionIcon.sprite = _world3D ? Ui3d.FactionBadge(faction) : PaintedUi.Sprite(PaintedUi.FactionIconName(faction));
                slot.Name.color = canBuy || _world3D ? PaintedUi.InkDark : PaintedUi.InkLight;
                FitOfferName(slot);
                slot.Button.RestTint = isMatch ? new Color(1f, .96f, .78f) : Color.white;
            }
            else
            {
                Kit.SetPart(slot.FactionIcon, GetFactionPart(faction));
            }

            float dim = canBuy ? 1f : 0.62f;
            Color tint = new Color(dim, dim, dim, 1f);
            slot.Portrait.color = tint;
            slot.FactionIcon.color = tint;
            slot.Role.color = tint;
            slot.IsMatch = isMatch;
            slot.Frame.gameObject.SetActive(isMatch);
            slot.Button.Interactable = canBuy;
        }

        private void LayoutTipStrip()
        {
            if (_painted) return;
            // With the tray out, the strip would lie on the last row of squares, so it moves beside the pause button.
            RectTransform home = _hasShop ? _topBlock : _bottomBlock;
            if (_tipStrip.parent != home) _tipStrip.SetParent(home, false);
            RectTransform help = (RectTransform)ShowMeButton.transform;
            RectTransform helpHome = _hasShop ? _bottomBlock : _topBlock;
            if (help.parent != helpHome) help.SetParent(helpHome, false);
            UiKit.Place(help, _hasShop ? 12f : 216f, _hasShop ? 558f : 12f, 132f, 44f);

            float w = _hasShop ? 298f : 332f;
            UiKit.Place(_tipStrip, _hasShop ? 59f : 14f, _hasShop ? 13f : 646f, w, 42f);
            UiKit.Place(_tipText.rectTransform, 15f, 2f, w - 30f, 38f);
            _tipText.rectTransform.localScale = Vector3.one;
            _tipText.fontSize = 16;
            _tipText.resizeTextForBestFit = !_hasShop;
            _tipText.horizontalOverflow = _hasShop ? HorizontalWrapMode.Overflow : HorizontalWrapMode.Wrap;
            FitTip();
        }

        private void FitTip()
        {
            if (_painted || !_hasShop || !_tipStrip.gameObject.activeSelf) return;
            _tipText.fontSize = 16;
            float width = _tipText.rectTransform.rect.width;
            if (_tipText.preferredWidth > width)
                _tipText.fontSize = Mathf.Max(13, Mathf.FloorToInt(16f * width / _tipText.preferredWidth));
            float scale = Mathf.Min(1f, width / Mathf.Max(1f, _tipText.preferredWidth));
            _tipText.rectTransform.localScale = new Vector3(scale, 1f, 1f);
        }

        private static string RolePart(UnitRole role)
        {
            switch (role)
            {
                case UnitRole.Tank: return "icon_role_shield";
                case UnitRole.Ranged: return "icon_role_bow";
                case UnitRole.Mage: return "icon_role_orb";
                case UnitRole.Support: return "icon_role_heart";
                default: return "icon_role_sword";
            }
        }

        // Match visible heights despite the transparent borders in the 420 x 460 portraits.
        private static void PlacePortrait(RectTransform rect, string id)
        {
            Rect bounds;
            switch (id)
            {
                case "E01": bounds = new Rect(82, 66, 274, 352); break;
                case "E02": bounds = new Rect(80, 80, 270, 333); break;
                case "E03": bounds = new Rect(114, 83, 214, 335); break;
                case "E04": bounds = new Rect(91, 72, 247, 345); break;
                case "F01": bounds = new Rect(93, 59, 239, 349); break;
                case "F02": bounds = new Rect(119, 54, 197, 365); break;
                case "F03": bounds = new Rect(88, 62, 280, 353); break;
                case "F04": bounds = new Rect(116, 57, 201, 363); break;
                case "G01": bounds = new Rect(99, 66, 238, 352); break;
                case "G02": bounds = new Rect(103, 81, 248, 330); break;
                case "G03": bounds = new Rect(30, 47, 300, 357); break;
                case "G04": bounds = new Rect(74, 98, 304, 289); break;
                default: bounds = new Rect(0, 0, 420, 460); break;
            }
            float scale = (170f / 3f) / bounds.height;
            UiKit.Place(rect, 50f - bounds.center.x * scale, -bounds.y * scale, 420f * scale, 460f * scale);
        }

        private static bool IsMatchOffer(DraftSession draft, int maxTier, string unitId)
        {
            if (draft == null || maxTier < 2) return false;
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

        private static string GetFactionPart(Faction faction)
        {
            switch (faction)
            {
                case Faction.Grove: return "icon_faction_grove";
                case Faction.Frost: return "icon_faction_frost";
                default: return "icon_faction_ember";
            }
        }

        private static Sprite LoadOptionalSprite(string part)
        {
            return Resources.Load<Sprite>("UI/" + part);
        }

        private static Sprite GetClearSprite()
        {
            if (_clearSprite != null) return _clearSprite;
            var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            tex.SetPixel(0, 0, new Color(0f, 0f, 0f, 0f));
            tex.Apply(false, true);
            _clearSprite = Sprite.Create(tex, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 100f);
            return _clearSprite;
        }
    }
}
