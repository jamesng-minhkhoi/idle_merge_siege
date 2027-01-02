using System;
using System.Collections.Generic;
using IMS.App;
using IMS.Domain;
using UnityEngine;
using UnityEngine.UI;

namespace IMS.View
{
    public sealed class ScoutScreen : UiScreen
    {
        private static readonly Faction[] AllPacks = new Faction[] { Faction.Ember, Faction.Grove, Faction.Frost };

        private sealed class EnemySlotView
        {
            public GameObject Root;
            public RectTransform SlotRect;
            public Text Detail;
            public Image[] Stars;
            public Image UnitArt;
            public Image FactionIcon;
            public Button Hit;
            public string UnitId;
            public int Tier;
        }

        /// <summary>Set by the router once the troop card exists.</summary>
        public UnitInfoCard Info;
        public Text AffinityChainText { get; private set; }
        public Text FortPreferenceLabel { get; private set; }
        public Text FortPreferenceFaction { get { return _weakFactionText; } }
        public Button GetEnemyButton(int slot) { return _enemySlots[slot].Hit; }
        public Button GetPackInfoButton(int index) { return _packs[index].Group.Find("InfoButton").GetComponent<Button>(); }

        private sealed class PackView
        {
            public Faction Faction;
            public RectTransform Group;
            public RectTransform HolderBox;
            public RectTransform BannerBox;
            public Image BannerArt;
            public Image FactionIcon;
            public Text FactionLabel;
            public RectTransform CheckBadge;
            public UiButton LockedTag;
            public GameObject Lock;
            public Text LockedText;
            public UiButton Hit;
            public float PopTimer;
            public bool WasChosen;
        }

        // Suggested counters (painted screen only). Reads the fort; never touches the selection.
        private readonly RectTransform _counterStrip;
        private readonly Text _counterTitle;
        private readonly Text _counterNote;
        private readonly Text _counterNone;
        private readonly Image[] _counterIcons = new Image[2];
        private readonly Text[] _counterTexts = new Text[2];
        private readonly Text[] _goalTexts = new Text[3];
        private int _counterCount;
        private int _goalFontSize;

        public RectTransform CounterStrip { get { return _counterStrip; } }
        public Text CounterChip(int index) { return _counterTexts[index]; }
        public Text CounterNote { get { return _counterNote; } }
        public Text CounterNone { get { return _counterNone; } }
        public Text StarGoalText(int index) { return _goalTexts[index]; }

        private static readonly float[] Centers = { 74f, 180f, 286f };
        private readonly bool _painted;
        private readonly RectTransform _report;
        private readonly RectTransform _scoutCard;

        private readonly Image _fortArt;
        private readonly Image _sealCircle;
        private readonly Text _titleText;
        private readonly GameObject _weakRow;
        private readonly Image _weakIcon;
        private readonly Text _weakFactionText;
        private readonly Text _weakChangesText;
        private readonly Text _ruleText;
        private readonly Text _packSummary;

        private readonly EnemySlotView[] _enemySlots = new EnemySlotView[8];
        private readonly PackView[] _packs = new PackView[3];
        private readonly HoldInspect[] _packHolds = new HoldInspect[3];

        public UiButton BackButton { get; }
        public UiButton SettingsButton { get; }
        public UiButton MarchButton { get; }
        public UiButton EmberPackButton { get { return _packs[0].Hit; } }
        public UiButton GrovePackButton { get { return _packs[1].Hit; } }
        public UiButton FrostPackButton { get { return _packs[2].Hit; } }

        public ScoutScreen(UiKit kit, IUiHost host, RectTransform parent) : base(kit, host)
        {
            _painted = PaintedLook.PaintedInterface;
            Root = Kit.Screen("ScoutScreen", parent, _painted ? "fort_header" : "scene_table", new Color32(0x53, 0x3A, 0x26, 0xFF));

            RectTransform top = Kit.Block("Top", Root, UiEdge.Top);
            if (_painted)
            {
                BackButton = Kit.PartButton(top, "btn_back", 16f, 8f, 48f, 48f, OnBackPressed, Shade.Hud, SfxCue.S09_Press);
                SettingsButton = Kit.PaintedButton(top, "btn_settings", "btn_settings", null, 296f, 8f, 48f, 48f, () => Host.Open(UiPage.Settings));

                _report = Kit.Block("Report", Root, UiEdge.Top);
                top = _report;

                _scoutCard = UiKit.Rect("ScoutCard", Root);
                UiKit.Stretch(_scoutCard);
                _scoutCard.SetSiblingIndex(1);
                var paper = _scoutCard.gameObject.AddComponent<Image>();
                paper.color = SiegePlate.Cream;
                paper.raycastTarget = false;
                SiegePlate.Apply(Kit.PaintedImg(top, "TitlePlate", "pill_dark", 70f, 134f, 220f, 42f), SiegePlate.Banner);
                _titleText = Kit.Label(top, null, 84f, 136f, 192f, 38f, 22f, true, SiegePlate.Cream);

                for (int slot = 0; slot < BoardGeometry.BoardSlotCount; slot++)
                {
                    float sx = 31f + BoardGeometry.ColOf(slot) * 76f;
                    float sy = 186f + (1 - BoardGeometry.RowOf(slot)) * 82f;
                    Image empty = Kit.PaintedImg(top, "EnemyEmpty_" + slot, "plate_scout", sx, sy, 70f, 78f);
                    SiegePlate.Apply(empty, SiegePlate.Tile);
                    empty.color = new Color(1f, 1f, 1f, .58f);
                    empty.raycastTarget = false;
                }
                BuildPaintedEnemySlots(top);
                for (int goal = 1; goal <= 3; goal++)
                {
                    float x = 18f + (goal - 1) * 108f;
                    for (int star = 0; star < goal; star++)
                        Kit.PaintedImg(top, "StarGoal" + goal, "ic_star", x + 54f - goal * 10f + star * 20f, 414f, 20f, 20f, true);
                    Text description = Kit.Label(top, "stars." + goal, x + 2f, 435f, 104f, 68f, 14f, true, PaintedUi.InkDark, TextAnchor.UpperCenter);
                    description.resizeTextMinSize = 12;
                    _goalTexts[goal - 1] = description;
                }

                _counterStrip = UiKit.Rect("CounterStrip", Kit.Block("Counter", Root, UiEdge.Top));
                var stripPaper = _counterStrip.gameObject.AddComponent<Image>();
                SiegePlate.Apply(stripPaper, SiegePlate.TipPlate);
                stripPaper.pixelsPerUnitMultiplier = 3f;
                stripPaper.raycastTarget = false;
                FtueOverlay.Brass(_counterStrip.gameObject);
                _counterTitle = CounterLabel("scout.counter_title", 11.5f, true, TextAnchor.MiddleLeft);
                _counterNote = CounterLabel(null, 10f, false, TextAnchor.MiddleRight);
                _counterNone = CounterLabel(null, 11.5f, false, TextAnchor.MiddleCenter);
                for (int i = 0; i < 2; i++)
                {
                    RectTransform icon = UiKit.Rect("CounterIcon" + i, _counterStrip);
                    _counterIcons[i] = icon.gameObject.AddComponent<Image>();
                    _counterIcons[i].preserveAspect = true;
                    _counterIcons[i].raycastTarget = false;
                    _counterTexts[i] = CounterLabel(null, 12f, true, TextAnchor.MiddleLeft);
                }

                // Weakness row (RUNE / CRYSTAL) and rule sentence (other forts).
                _weakRow = Kit.Box("WeaknessRow", top, 28f, 362f, 304f, 30f).gameObject;
                var hlgPainted = _weakRow.AddComponent<HorizontalLayoutGroup>();
                hlgPainted.childAlignment = TextAnchor.MiddleCenter;
                hlgPainted.spacing = 7f;
                hlgPainted.childControlWidth = true;
                hlgPainted.childControlHeight = true;
                hlgPainted.childForceExpandWidth = false;
                hlgPainted.childForceExpandHeight = false;

                Text weakLabelP = Kit.Label((RectTransform)_weakRow.transform, "info.fort_prefers", 0f, 0f, 80f, 28f, 14.5f, true, PaintedUi.InkDark, TextAnchor.MiddleCenter, false);
                FortPreferenceLabel = weakLabelP;
                weakLabelP.gameObject.AddComponent<LayoutElement>().preferredWidth = -1f;

                RectTransform iconHolderP = UiKit.Rect("WeakIcon", _weakRow.transform);
                var ileP = iconHolderP.gameObject.AddComponent<LayoutElement>();
                ileP.preferredWidth = 22f;
                ileP.preferredHeight = 22f;
                _weakIcon = iconHolderP.gameObject.AddComponent<Image>();
                _weakIcon.preserveAspect = true;
                _weakIcon.raycastTarget = false;

                _weakFactionText = Kit.Label((RectTransform)_weakRow.transform, null, 0f, 0f, 70f, 28f, 15.5f, true, PaintedUi.InkDark, TextAnchor.MiddleCenter, false);
                _weakFactionText.gameObject.AddComponent<LayoutElement>().preferredWidth = -1f;

                Kit.Label((RectTransform)_weakRow.transform, null, 0f, 0f, 24f, 28f, 15.5f, true, PaintedUi.InkDark, TextAnchor.MiddleCenter, false)
                    .text = "\u00D72";
                _weakChangesText = Kit.Label(top, "info.fort_changes", 28f, 394f, 304f, 32f, 12.5f, false, PaintedUi.Tray, TextAnchor.MiddleCenter, true);
                _ruleText = Kit.Label(top, null, 28f, 362f, 304f, 52f, 13.5f, true, PaintedUi.InkDark, TextAnchor.MiddleCenter, true);

                RectTransform botP = Kit.Block("Bottom", Root, UiEdge.Bottom);
                for (int i = 0; i < 3; i++)
                {
                    _packs[i] = BuildPaintedPackView(botP, AllPacks[i], Centers[i]);
                }

                // Troop matchups, apart from the fort's preference above.
                AffinityChainText = Kit.Label(botP, null, 16f, 528f, 328f, 20f, 12.5f, true, PaintedUi.InkDark, TextAnchor.MiddleCenter, false);
                Kit.Label(botP, "info.legend", 16f, 548f, 328f, 18f, 10.5f, false, PaintedUi.Tray, TextAnchor.MiddleCenter, false);

                _packSummary = Kit.Label(botP, null, 16f, 568f, 328f, 38f, 15f, true, PaintedUi.InkDark);
                MarchButton = Kit.Main(botP, "scout.go", 16f, 708f, 328f, 56f, OnMarchPressed);
                LayoutReport();
                return;
            }

            BackButton = Kit.PartButton(top, "btn_back", 16f, 16f, 48f, 48f, OnBackPressed, Shade.Hud, SfxCue.S09_Press);
            SettingsButton = Kit.Tag(top, "settings.title", 212f, 12f, 132f, 40f, () => Host.Open(UiPage.Settings), 13f);

            _report = Kit.Block("Report", Root, UiEdge.Top);
            top = _report;
            Kit.Img(top, "container_field_report", 16f, 16f, 328f, 468f, Shade.Pop);
            _titleText = Kit.Label(top, null, 52f, 118f, 256f, 30f, 21f, true, Ink.Dark, TextAnchor.MiddleCenter, false);

            // Sepia fort sketch and optional circled gate seal.
            _fortArt = Kit.Img(top, "fort_gate", 130f, 148f, 100f, 87f, Shade.None, true);
            _fortArt.color = new Color(0.76f, 0.68f, 0.56f, 0.90f);
            _sealCircle = Kit.Img(top, "bit_scout_seal_circle", 130f, 148f, 100f, 87f, Shade.None, false);
            _sealCircle.enabled = _sealCircle.sprite != null;

            // 4 x 2 enemy board grid inside cream paper.
            Image boardImg = Kit.Img(top, "bit_scout_board", 61f, 230f, 238f, 152f, Shade.None, false);
            boardImg.enabled = boardImg.sprite != null;
            BuildEnemySlots(top);

            // Weakness row (RUNE / CRYSTAL) and rule sentence (other forts).
            _weakRow = Kit.Box("WeaknessRow", top, 46f, 388f, 268f, 28f).gameObject;
            var hlg = _weakRow.AddComponent<HorizontalLayoutGroup>();
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.spacing = 7f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            Text weakLabel = Kit.Label((RectTransform)_weakRow.transform, "scout.likes", 0f, 0f, 80f, 26f, 15f, false, Ink.Dark, TextAnchor.MiddleCenter, false);
            weakLabel.gameObject.AddComponent<LayoutElement>().preferredWidth = -1f;

            RectTransform iconHolder = UiKit.Rect("WeakIcon", _weakRow.transform);
            var ile = iconHolder.gameObject.AddComponent<LayoutElement>();
            ile.preferredWidth = 20f;
            ile.preferredHeight = 20f;
            _weakIcon = iconHolder.gameObject.AddComponent<Image>();
            _weakIcon.preserveAspect = true;
            _weakIcon.raycastTarget = false;

            _weakFactionText = Kit.Label((RectTransform)_weakRow.transform, null, 0f, 0f, 70f, 26f, 16f, true, Ink.Dark, TextAnchor.MiddleCenter, false);
            _weakFactionText.gameObject.AddComponent<LayoutElement>().preferredWidth = -1f;

            _weakChangesText = Kit.Label(top, "scout.changes", 46f, 418f, 268f, 26f, 12.5f, false, Ink.WalnutDark, TextAnchor.MiddleCenter, true);
            _ruleText = Kit.Label(top, null, 46f, 388f, 268f, 52f, 13.5f, false, Ink.Dark, TextAnchor.MiddleCenter, true);

            // Bottom block: three cloth pennants + March main button.
            RectTransform bot = Kit.Block("Bottom", Root, UiEdge.Bottom);
            bot.anchoredPosition = Vector2.down * 32f;
            for (int i = 0; i < 3; i++)
            {
                _packs[i] = BuildPackView(bot, AllPacks[i], Centers[i]);
            }

            MarchButton = Kit.Main(bot, "scout.go", 60f, 648f, 240f, 68f, OnMarchPressed);
        }

        private void BuildPaintedEnemySlots(RectTransform top)
        {
            for (int slot = 0; slot < 8; slot++)
            {
                const float cellW = 70f;
                const float cellH = 78f;

                RectTransform slotRt = Kit.Box("Enemy_" + slot, top, 0f, 0f, cellW, cellH);

                // Each enemy sits on its own light rounded square.
                SiegePlate.Apply(Kit.PaintedImg(slotRt, "SquareBg", "plate_scout", 0f, 0f, cellW, cellH), SiegePlate.Tile);

                RectTransform rt = Kit.Box("EnemySlot_" + slot, slotRt, 3f, 2f, cellW - 6f, cellH - 22f);
                var unitArt = rt.gameObject.AddComponent<Image>();
                unitArt.preserveAspect = true;
                unitArt.raycastTarget = false;

                Image fIcon = Kit.PaintedImg(slotRt, "FIcon", "ic_ember", 1f, 1f, 20f, 20f, true);
                var stars = new Image[5];
                for (int i = 0; i < stars.Length; i++)
                    stars[i] = Kit.PaintedImg(slotRt, "TierStar" + i, "ic_star", 0f, 42f, 13f, 13f, true);
                Text detail = Kit.Label(slotRt, null, 3f, 57f, 64f, 20f, 12f, true, PaintedUi.InkDark);

                // The whole square is the press area; the small i only says so.
                var view = new EnemySlotView();
                Func<UnitInfo?> subject = () => view.UnitId == null ? (UnitInfo?)null : UnitInfo.Unit(view.UnitId, view.Tier);
                var infoMark = (RectTransform)UnitInfoCard.AddButton(Kit, slotRt, () => Info, subject).transform;
                UiKit.Place(infoMark, 49f, 2f, 19f, 19f);
                infoMark.GetComponent<Image>().raycastTarget = false;
                Button press = Kit.Hit(slotRt, "Press", 0f, 0f, cellW, cellH, null);
                HoldInspect hold = UnitInfoCard.AddHold(press.gameObject, () => Info, subject);
                press.onClick.AddListener(() =>
                {
                    UnitInfo? info = subject();
                    if (!hold.Consumed && info.HasValue) Info?.Pin(info.Value, RectTransformUtility.WorldToScreenPoint(
                        press.GetComponentInParent<Canvas>().worldCamera, press.transform.position));
                });
                view.Hit = press;

                slotRt.gameObject.SetActive(false);
                _enemySlots[slot] = view;
                _enemySlots[slot].Root = slotRt.gameObject;
                view.SlotRect = slotRt;
                view.Stars = stars;
                view.Detail = detail;
                view.UnitArt = unitArt;
                view.FactionIcon = fIcon;
            }
        }

        private PackView BuildPaintedPackView(RectTransform bot, Faction faction, float cx)
        {
            RectTransform group = UiKit.Rect("Pack_" + faction, bot);
            UiKit.Stretch(group);

            const float cw = 98f;
            const float ch = 84f;
            float left = cx - cw * 0.5f;
            const float topY = 612f;

            // Dummy holder reference kept non-null for shared refresh logic.
            RectTransform holderBox = Kit.Box("Holder_" + faction, group, left, topY, 1f, 1f);
            holderBox.gameObject.SetActive(false);

            RectTransform bannerBox = Kit.Box("PackCard_" + faction, group, left, topY, cw, ch);
            var bannerArt = bannerBox.gameObject.AddComponent<Image>();
            PaintedUi.ApplySliced(bannerArt, FactionPackSprite(faction, chosen: false));
            bannerArt.raycastTarget = false;

            Image fIcon = Kit.PaintedImg(bannerBox, "FactionIcon", PaintedUi.FactionIconName(faction), 31f, 9f, 36f, 36f, preserveAspect: true);
            Text fLbl = Kit.Label(bannerBox, "faction." + faction, 6f, 47f, cw - 12f, 28f, 14f, true, PaintedUi.InkLight, TextAnchor.MiddleCenter, true);

            RectTransform checkBadge = Kit.Box("CheckBadge", bannerBox, cw - 24f, -6f, 24f, 24f);
            var cbBg = checkBadge.gameObject.AddComponent<Image>();
            SiegePlate.Apply(cbBg, SiegePlate.Paper);
            cbBg.raycastTarget = false;
            Kit.PaintedImg(checkBadge, "Check", "ic_check", 5f, 5f, 14f, 14f, preserveAspect: true).color = SiegePlate.Green;
            checkBadge.gameObject.SetActive(false);

            // Dummy lockedTag kept non-null; locked text renders cleanly inside the grey card below the padlock.
            UiButton lockedTag = Kit.Tag(group, null, left + 2f, topY + 62f, cw - 4f, 32f, null, 11f);
            lockedTag.Interactable = false;
            lockedTag.gameObject.SetActive(false);

            Image padlock = Kit.PaintedImg(bannerBox, "Lock", "ic_lock", 35f, 11f, 28f, 28f, preserveAspect: true);
            padlock.color = PaintedUi.InkDark;
            Text lockedText = Kit.Label(bannerBox, null, 6f, 43f, cw - 12f, 34f, 12f, true, PaintedUi.InkDark, TextAnchor.MiddleCenter, true);
            lockedText.gameObject.SetActive(false);

            Faction captured = faction;
            UiButton hit = Kit.PartButton(group, PennantPart(faction), left, topY, cw, ch, () =>
            {
                HoldInspect held = _packHolds[Array.IndexOf(AllPacks, captured)];
                if (held == null || !held.Consumed) OnPackTapped(captured);
            }, Shade.None, SfxCue.S13_Strap);
            hit.Art.sprite = null;
            hit.Art.color = new Color(0f, 0f, 0f, 0f);
            hit.Art = null;

            // Hold the card to read the pack (locked ones too); a tap still picks it. The i pins the reading.
            Func<UnitInfo?> subject = () => UnitInfo.PackOf(captured);
            _packHolds[(int)Array.IndexOf(AllPacks, captured)] = UnitInfoCard.AddHold(hit.gameObject, () => Info, subject);
            var infoButton = (RectTransform)UnitInfoCard.AddButton(Kit, group, () => Info, subject).transform;
            UiKit.Place(infoButton, left + 4f, topY + 4f, 22f, 22f);
            // 44x44, all inside this card and clear of its middle and its check badge.
            infoButton.GetComponent<Image>().raycastPadding = new Vector4(-4f, -18f, -18f, -4f);

            return new PackView
            {
                Faction = faction,
                Group = group,
                HolderBox = holderBox,
                BannerBox = bannerBox,
                BannerArt = bannerArt,
                FactionIcon = fIcon,
                FactionLabel = fLbl,
                CheckBadge = checkBadge,
                LockedTag = lockedTag,
                Lock = padlock.transform.parent.gameObject,
                LockedText = lockedText,
                Hit = hit
            };
        }

        private void BuildEnemySlots(RectTransform top)
        {
            for (int slot = 0; slot < 8; slot++)
            {
                int row = BoardGeometry.RowOf(slot);
                int col = BoardGeometry.ColOf(slot);

                // Row 1 is the back row (top on screen); Row 0 is the front row (bottom on screen).
                bool isBack = row == 1;
                float cx = isBack ? (61f + 14f + col * 53f + 26f) : (61f + 4f + col * 58f + 28.5f);
                float cy = isBack ? 272f : 336f;
                float w = isBack ? 52f : 58f;
                float h = isBack ? 56f : 64f;
                float cellL = isBack ? (61f + 14f + col * 53f) : (61f + 4f + col * 58f);
                float cellB = isBack ? 296f : 367f;

                RectTransform rt = Kit.Box("EnemySlot_" + slot, top, cx - w * 0.5f, cy - h * 0.5f, w, h);
                Image unitArt = Kit.Img(rt, "unit_E01", 0f, 0f, w, h, Shade.Soft, true);

                RectTransform disc = Kit.Box("Disc", top, cellL + 2f, cellB - 20f, 18f, 18f);
                Image discBg = Kit.Img(disc, "bit_faction_disc", 0f, 0f, 18f, 18f, Shade.None, false);
                discBg.enabled = discBg.sprite != null;
                Image fIcon = Kit.Img(disc, "icon_faction_ember", 2.5f, 2.5f, 13f, 13f, Shade.None, true);

                // Keep unit and its faction disc grouped cleanly under a container.
                RectTransform slotGroup = UiKit.Rect("Enemy_" + slot, top);
                UiKit.Stretch(slotGroup);
                rt.SetParent(slotGroup, false);
                disc.SetParent(slotGroup, false);
                slotGroup.gameObject.SetActive(false);

                _enemySlots[slot] = new EnemySlotView
                {
                    Root = slotGroup.gameObject,
                    UnitArt = unitArt,
                    FactionIcon = fIcon
                };
            }
        }

        private PackView BuildPackView(RectTransform bot, Faction faction, float cx)
        {
            RectTransform group = UiKit.Rect("Pack_" + faction, bot);
            UiKit.Stretch(group);

            Image holder = Kit.Img(group, "pennant_holder", cx - 30f, 576f, 60f, 40f, Shade.None, true);
            RectTransform holderBox = (RectTransform)holder.transform.parent;
            holderBox.gameObject.SetActive(false);

            Image banner = Kit.Img(group, PennantPart(faction), cx - 44f, 504f, 88f, 110f, Shade.Hud, true);
            RectTransform bannerBox = (RectTransform)banner.transform.parent;

            RectTransform checkBadge = Kit.Box("CheckBadge", group, cx + 19f, 502f, 26f, 26f);
            Image cbBg = Kit.Img(checkBadge, "bit_check_badge", 0f, 0f, 26f, 26f, Shade.Soft, false);
            cbBg.enabled = cbBg.sprite != null;
            Kit.Img(checkBadge, "icon_check", 4.5f, 4.5f, 17f, 17f, Shade.None, true);
            checkBadge.gameObject.SetActive(false);

            float tagX = Mathf.Clamp(cx - 58f, 12f, UiKit.W - 12f - 116f);
            UiButton lockedTag = Kit.Tag(group, null, tagX, 594f, 116f, 36f, null, 12.5f);
            lockedTag.Interactable = false;
            lockedTag.gameObject.SetActive(false);

            Image padlock = Kit.Img(group, "bit_lock_icon", cx - 12f, 544f, 24f, 24f, contain: true);
            Faction captured = faction;
            UiButton hit = Kit.PartButton(group, PennantPart(faction), cx - 52f, 486f, 104f, 128f, () => OnPackTapped(captured), Shade.None, SfxCue.S13_Strap);
            hit.Art.color = new Color(0f, 0f, 0f, 0f);
            hit.Art = null;

            return new PackView
            {
                Faction = faction,
                Group = group,
                HolderBox = holderBox,
                BannerBox = bannerBox,
                BannerArt = banner,
                CheckBadge = checkBadge,
                LockedTag = lockedTag,
                Lock = padlock.gameObject,
                Hit = hit
            };
        }

        internal void LayoutReport()
        {
            if (_painted)
            {
                // Short screens give up header art first. Keep formation and type at native size.
                float height = Root.rect.height;
                // The counter strip lives between the star goals' last line and the affinity chain (528 in the
                // 780-high bottom block). Short screens give up a little more header art to make that room.
                float textBottom = 453f;
                // 16:9 phones: star goals read at their minimum size (12), so three lines do not crowd out the strip.
                bool shortScreen = height < 700f;
                foreach (Text goal in _goalTexts)
                {
                    if (goal == null) continue;
                    if (_goalFontSize == 0) _goalFontSize = goal.fontSize;
                    goal.fontSize = shortScreen ? 12 : _goalFontSize;
                    goal.resizeTextMaxSize = goal.fontSize;
                    textBottom = Mathf.Max(textBottom, 435f + Mathf.Min(68f, goal.preferredHeight));
                }
                float chainTop = height - (UiKit.H - 528f);
                float wanted = Mathf.Clamp(height * 0.075f, 40f, 60f);
                float shift = Mathf.Clamp(Mathf.Max(720f - height, textBottom + wanted + 6f - chainTop), 0f, 126f);
                _report.anchoredPosition = Vector2.up * shift;
                _scoutCard.offsetMax = new Vector2(0f, shift - 155f);

                float free = chainTop - (textBottom - shift) - 6f;
                float h = Mathf.Min(wanted, free);
                // No strip rather than one that covers its neighbours.
                _counterStrip.gameObject.SetActive(h >= 28f);
                if (h >= 28f)LayoutCounter(textBottom - shift + 3f + (free - h) * 0.5f, h);
                return;
            }
            float fit = Mathf.Clamp((Root.rect.height - 260f) / 488f, 0.77f, 1f);
            _report.localScale = new Vector3(Mathf.Sqrt(fit), fit, 1f);
        }

        private Text CounterLabel(string key, float size, bool bold, TextAnchor anchor)
        {
            Text text = Kit.Label(_counterStrip, key, 0f, 0f, 100f, 18f, size, bold, PaintedUi.InkDark, anchor, false);
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 8;
            text.resizeTextMaxSize = Mathf.RoundToInt(size);
            text.raycastTarget = false;
            return text;
        }

        private void LayoutCounter(float y, float h)
        {
            UiKit.Place(_counterStrip, 16f, y, 328f, h);
            float line = (h - 4f) * 0.5f;
            UiKit.Place(_counterTitle.rectTransform, 10f, 2f, 144f, line);
            UiKit.Place(_counterNote.rectTransform, 156f, 2f, 162f, line);
            UiKit.Place(_counterNone.rectTransform, 10f, 2f + line, 308f, line);
            for (int i = 0; i < 2; i++)
            {
                float x = _counterCount == 1 ? 87f : 10f + i * 156f;
                UiKit.Place(_counterIcons[i].rectTransform, x, 2f + line + (line - 16f) * 0.5f, 16f, 16f);
                UiKit.Place(_counterTexts[i].rectTransform, x + 20f, 2f + line, 132f, line);
            }
        }

        private void RefreshCounter(GameSession session, NodeDef node)
        {
            if (!_painted) return;
            CounterAdvice advice = CounterAdvice.For(session.Catalog, node);
            _counterCount = advice.Picks.Count;
            for (int i = 0; i < 2; i++)
            {
                bool shown = i < _counterCount;
                _counterIcons[i].gameObject.SetActive(shown);
                _counterTexts[i].gameObject.SetActive(shown);
                if (!shown) continue;
                CounterPick pick = advice.Picks[i];
                _counterIcons[i].sprite = Ui3d.FactionBadge(pick.Faction);
                _counterTexts[i].text = Kit.Loc.T("scout.counter_chip",
                    Kit.Loc.T("faction." + pick.Faction), Kit.Loc.FormatNumber(pick.Enemies));
            }
            _counterNone.gameObject.SetActive(_counterCount == 0);
            _counterNone.text = _counterCount == 0 ? Kit.Loc.T("scout.counter_none") : string.Empty;
            _counterNote.text = advice.Locked == null ? string.Empty : Kit.Loc.T("scout.counter_locked",
                Kit.Loc.T("faction." + advice.Locked.Faction),
                Kit.Loc.FormatNumber(UnlockRules.GetPackUnlockLevel(advice.Locked.Faction)));
        }

        public override void Refresh(string arg = null)
        {
            GameSession current = Host.Session;
            if (current != null && current.CurrentNode != null) RefreshCounter(current, current.CurrentNode);
            LayoutReport();
            GameSession session = Host.Session;
            if (session == null || session.CurrentNode == null) return;

            NodeDef node = session.CurrentNode;
            if (_painted)
            {
                UiKit.SetScreenFieldLevel(Root, node.Level);
            }
            _titleText.text = Kit.Loc.T("fort.level", Kit.Loc.FormatNumber(node.Level));

            if (!_painted)
            {
                Kit.SetPart(_fortArt, MapScreen.FortPartName(node.Fort));
                _sealCircle.transform.parent.gameObject.SetActive(node.Fort == FortRule.GATE);
            }

            // Reset all 8 enemy places.
            for (int i = 0; i < 8; i++)
            {
                _enemySlots[i].Root.SetActive(false);
            }
            if (_painted)
            {
                // Match the board, including gaps. The enemy front faces the player.
                const float cellW = 70f, cellH = 78f, gridTop = 186f;
                for (int idx = 0; idx < node.Enemies.Count; idx++)
                {
                    EnemySpawnDef es = node.Enemies[idx];
                    if (!BoardGeometry.IsValidBoardSlot(es.Slot)) continue;
                    float sx = 31f + BoardGeometry.ColOf(es.Slot) * 76f;
                    float sy = gridTop + (1 - BoardGeometry.RowOf(es.Slot)) * 82f;
                    UnitDef eu = session.Catalog.GetUnit(es.UnitId);
                    EnemySlotView esv = _enemySlots[es.Slot];
                    esv.UnitId = eu != null ? es.UnitId : null;
                    esv.Tier = es.Tier;
                    Faction ef = eu != null ? eu.Faction : Faction.Ember;
                    for (int i = 0; i < esv.Stars.Length; i++)
                    {
                        var star = (RectTransform)esv.Stars[i].transform.parent;
                        star.gameObject.SetActive(i < es.Tier);
                        UiKit.Place(star, 35f + (i - es.Tier * .5f) * 13f, 42f, 13f, 13f);
                    }
                    esv.Detail.text = eu == null ? "" : Kit.Loc.T("role." + eu.Role);
                    esv.UnitArt.sprite = PaintedUi.UnitPortraitSprite(es.UnitId);
                    esv.UnitArt.enabled = esv.UnitArt.sprite != null;
                    esv.FactionIcon.sprite = Ui3d.FactionBadge(ef);
                    UiKit.Place(esv.SlotRect, sx, sy, cellW, cellH);
                    esv.Root.SetActive(true);
                }

                float gridBottom = gridTop + 160f;
                float infoY = gridBottom + 4f;
                UiKit.Place((RectTransform)_weakRow.transform, 28f, infoY, 304f, 30f);
                UiKit.Place(_weakChangesText.rectTransform, 28f, infoY + 30f, 304f, 30f);
                UiKit.Place(_ruleText.rectTransform, 28f, infoY, 304f, 44f);
            }
            else
            {
                for (int i = 0; i < node.Enemies.Count; i++)
                {
                    EnemySpawnDef e = node.Enemies[i];
                    if (e.Slot < 0 || e.Slot >= 8) continue;
                    UnitDef u = session.Catalog.GetUnit(e.UnitId);
                    EnemySlotView sv = _enemySlots[e.Slot];
                    Faction ef = u != null ? u.Faction : Faction.Ember;
                    Kit.SetPart(sv.UnitArt, "unit_" + e.UnitId);
                    sv.FactionIcon.sprite = UiKit.Sprite(FactionIconPart(ef));
                    sv.Root.SetActive(true);
                }
            }

            if (AffinityChainText != null)
            {
                // Each arrow points at the faction hit harder.
                Font font = AffinityChainText.font;
                string arrow = font != null && font.HasCharacter('\u2192') ? " \u2192 " : " > ";
                string ember = Kit.Loc.T("faction.Ember");
                AffinityChainText.text = ember + arrow + Kit.Loc.T("faction.Grove") + arrow + Kit.Loc.T("faction.Frost") + arrow + ember;
            }

            // Weakness line (RUNE / CRYSTAL) vs rule sentence (other forts).
            if (node.Fort == FortRule.RUNE)
            {
                Faction pref = SeedDeriver.GetRunePreferredFaction(node.Seed);
                _weakIcon.sprite = _painted ? Ui3d.FactionBadge(pref) : UiKit.Sprite(FactionIconPart(pref));
                _weakFactionText.text = Kit.Loc.T("faction." + pref);
                _weakRow.SetActive(true);
                _weakChangesText.gameObject.SetActive(false);
                _ruleText.gameObject.SetActive(false);
            }
            else if (node.Fort == FortRule.CRYSTAL)
            {
                Faction pref = SeedDeriver.GetCrystalPreferredFaction(node.Seed, 1);
                _weakIcon.sprite = _painted ? Ui3d.FactionBadge(pref) : UiKit.Sprite(FactionIconPart(pref));
                _weakFactionText.text = Kit.Loc.T("faction." + pref);
                _weakRow.SetActive(true);
                _weakChangesText.gameObject.SetActive(true);
                _ruleText.gameObject.SetActive(false);
            }
            else
            {
                _weakRow.SetActive(false);
                _weakChangesText.gameObject.SetActive(false);
                _ruleText.text = Kit.Loc.T("rule." + node.Fort);
                _ruleText.gameObject.SetActive(true);
            }

            // Packs (cards in painted mode, cloth pennants in legacy mode).
            for (int i = 0; i < 3; i++)
            {
                PackView pv = _packs[i];
                float cx = Centers[i];
                bool unlocked = UnlockRules.IsPackUnlocked(pv.Faction, node.Level);
                bool chosen = unlocked && ContainsFaction(session.SelectedPacks, pv.Faction);

                pv.HolderBox.gameObject.SetActive(!_painted && chosen);
                pv.CheckBadge.gameObject.SetActive(chosen);
                pv.LockedTag.gameObject.SetActive(!unlocked);
                pv.Hit.Interactable = unlocked;
                pv.Lock.SetActive(!unlocked);

                if (_painted)
                {
                    pv.LockedTag.gameObject.SetActive(false);
                    SiegePlate.Apply(pv.BannerArt, chosen ? SiegePlate.Pine : unlocked ? SiegePlate.Tile : SiegePlate.Stone);
                    pv.FactionLabel.color = chosen ? SiegePlate.Cream : PaintedUi.InkDark;
                    pv.FactionIcon.sprite = Ui3d.FactionBadge(pv.Faction);
                    if (pv.FactionIcon != null) pv.FactionIcon.transform.parent.gameObject.SetActive(unlocked);
                    if (pv.FactionLabel != null) pv.FactionLabel.gameObject.SetActive(unlocked);
                    if (pv.LockedText != null)
                    {
                        pv.LockedText.gameObject.SetActive(!unlocked);
                        if (!unlocked)
                        {
                            int lvl = UnlockRules.GetPackUnlockLevel(pv.Faction);
                            pv.LockedText.text = Kit.Loc.T("scout.locked", Kit.Loc.FormatNumber(lvl));
                        }
                    }
                }
                else
                {
                    pv.BannerArt.color = unlocked ? Color.white : new Color(0.68f, 0.68f, 0.68f, 0.86f);
                    if (!unlocked)
                    {
                        UiKit.Place(pv.BannerBox, cx - 42f, 493f, 84f, 104f);
                        int lvl = UnlockRules.GetPackUnlockLevel(pv.Faction);
                        pv.LockedTag.Label.text = Kit.Loc.T("scout.locked", Kit.Loc.FormatNumber(lvl));
                    }
                    else if (chosen)
                    {
                        UiKit.Place(pv.BannerBox, cx - 52f, 486f, 104f, 122f);
                    }
                    else
                    {
                        UiKit.Place(pv.BannerBox, cx - 44f, 504f, 88f, 110f);
                    }
                }

                if (chosen && !pv.WasChosen && !Host.ReducedMotion)
                {
                    pv.PopTimer = 0.22f;
                }
                else if (!chosen)
                {
                    pv.PopTimer = 0f;
                    pv.BannerBox.localScale = Vector3.one;
                }
                pv.WasChosen = chosen;
            }

            if (_painted)
            {
                int selected = session.SelectedPacks.Count;
                _packSummary.text = Kit.Loc.T("scout.pool") + " " + Kit.Loc.FormatNumber(selected) + "/" + Kit.Loc.FormatNumber(node.PackLimit);
                if (node.PackLimit > 1 && selected == node.PackLimit && selected < AllPacks.Length)
                    _packSummary.text += "\n" + Kit.Loc.T("scout.replace", Kit.Loc.T("faction." + session.SelectedPacks[0]));
            }
            MarchButton.Interactable = session.SelectedPacks.Count >= 1;
        }

        public override void Tick(float dt)
        {
            for (int i = 0; i < 3; i++)
            {
                PackView pv = _packs[i];
                if (pv.PopTimer <= 0f) continue;
                if (Host.ReducedMotion)
                {
                    pv.PopTimer = 0f;
                    pv.BannerBox.localScale = Vector3.one;
                    continue;
                }
                pv.PopTimer = Mathf.Max(0f, pv.PopTimer - dt);
                float p = 1f - pv.PopTimer / 0.22f;
                float ease = 1f - (1f - p) * (1f - p);
                float scale = Mathf.Lerp(0.90f, 1.0f, ease);
                pv.BannerBox.localScale = new Vector3(scale, scale, 1f);
            }
        }

        private void OnBackPressed()
        {
            GameSession session = Host.Session;
            if (session == null) return;
            session.ReturnToMap();
            Host.Save();
            Host.Refresh();
        }

        private void OnPackTapped(Faction pack)
        {
            GameSession session = Host.Session;
            if (session == null || session.State != GameState.Scout || session.CurrentNode == null) return;
            NodeDef node = session.CurrentNode;
            if (!UnlockRules.IsPackUnlocked(pack, node.Level))
            {
                AudioService.Instance?.PlaySfx(SfxCue.S03_Refused);
                return;
            }

            var chosen = new List<Faction>(session.SelectedPacks);
            if (node.PackLimit <= 1)
            {
                chosen.Clear();
                chosen.Add(pack);
            }
            else if (chosen.Contains(pack))
            {
                if (chosen.Count > 1) chosen.Remove(pack);
            }
            else
            {
                if (chosen.Count >= node.PackLimit) chosen.RemoveAt(0);
                chosen.Add(pack);
            }

            SessionResult res = session.SelectPacks(chosen);
            if (res.Success)
            {
                Host.Save();
                Host.Refresh();
            }
            else
            {
                AudioService.Instance?.PlaySfx(SfxCue.S03_Refused);
            }
        }

        private void OnMarchPressed()
        {
            GameSession session = Host.Session;
            if (session == null) return;
            SessionResult res = session.EnterDraft();
            if (res.Success)
            {
                Host.Save();
                Host.Refresh();
            }
            else
            {
                AudioService.Instance?.PlaySfx(SfxCue.S03_Refused);
            }
        }

        private static bool ContainsFaction(IReadOnlyList<Faction> list, Faction f)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] == f) return true;
            }
            return false;
        }

        public static string FactionPackSprite(Faction f, bool chosen)
        {
            switch (f)
            {
                case Faction.Grove: return chosen ? "pack_grove_chosen" : "pack_grove";
                case Faction.Frost: return chosen ? "pack_frost_chosen" : "pack_frost";
                default: return chosen ? "pack_ember_chosen" : "pack_ember";
            }
        }

        public static string PennantPart(Faction f)
        {
            switch (f)
            {
                case Faction.Grove: return "pennant_grove";
                case Faction.Frost: return "pennant_frost";
                default: return "pennant_ember";
            }
        }

        public static string FactionIconPart(Faction f)
        {
            switch (f)
            {
                case Faction.Grove: return "icon_faction_grove";
                case Faction.Frost: return "icon_faction_frost";
                default: return "icon_faction_ember";
            }
        }
    }
}
