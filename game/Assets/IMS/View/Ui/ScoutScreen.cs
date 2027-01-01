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
            public Text Tier;
            public Image UnitArt;
            public Image FactionIcon;
        }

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

        private static readonly float[] Centers = { 74f, 180f, 286f };
        private readonly bool _painted;
        private readonly RectTransform _report;
        private readonly RectTransform _scoutCard;
        private readonly RectTransform _enemyGridBg;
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
                BackButton = Kit.PartButton(top, "btn_back", 12f, 10f, 44f, 44f, OnBackPressed, Shade.Hud, SfxCue.S09_Press);
                SettingsButton = Kit.PaintedButton(top, "btn_settings", "btn_settings", null, 304f, 10f, 44f, 44f, () => Host.Open(UiPage.Settings));

                _report = Kit.Block("Report", Root, UiEdge.Top);
                top = _report;

                // Soft warm glow behind the fort picture on top.
                Image fortGlow = Kit.PaintedImg(top, "FortGlow", "map_stop_glow", 108f, 4f, 144f, 144f, preserveAspect: true);
                fortGlow.color = Color.clear;

                // Fort miniature prominently on top.
                _fortArt = Kit.Img(top, "fort_gate", 104f, 16f, 152f, 128f, Shade.None, true);
                _fortArt.enabled = false; // the painted fort behind the page is the picture
                _sealCircle = Kit.PaintedImg(top, "SealCircle", "pill_gold", 104f, 16f, 152f, 128f, preserveAspect: true);
                _sealCircle.color = Color.clear;
                _sealCircle.transform.SetSiblingIndex(_fortArt.transform.parent.GetSiblingIndex());

                // Tight paper card directly under the fort, sized to content in Refresh().
                Image cardImg = Kit.PaintedImg(top, "ScoutCard", "card", 14f, 156f, 332f, 290f);
                _scoutCard = (RectTransform)cardImg.transform.parent;

                // Red plate with the existing fort title.
                Kit.PaintedImg(top, "TitlePlate", "btn_red", 56f, 134f, 248f, 42f);
                _titleText = Kit.Label(top, null, 72f, 136f, 216f, 38f, 19.5f, true, PaintedUi.InkLight, TextAnchor.MiddleCenter, true);

                // Enemy group subtle backing (resized to 1 or 2 rows in Refresh()).
                _enemyGridBg = Kit.Box("EnemyGridBg", top, 24f, 186f, 312f, 168f);
                // Use the approved paper/frame art, with the same 4x2 cells as the actual formation.
                Image gridSurface = _enemyGridBg.gameObject.AddComponent<Image>();
                SiegeFrame.Skin(gridSurface, "paper");
                gridSurface.color = new Color32(205, 180, 141, 255);
                gridSurface.raycastTarget = false;
                for (int slot = 0; slot < BoardGeometry.BoardSlotCount; slot++)
                {
                    float sx = 31f + BoardGeometry.ColOf(slot) * 76f;
                    float sy = 186f + (1 - BoardGeometry.RowOf(slot)) * 82f;
                    Image empty = Kit.PaintedImg(top, "EnemyEmpty_" + slot, "plate_scout", sx, sy, 70f, 78f);
                    empty.color = new Color32(190, 166, 127, 255);
                    empty.raycastTarget = false;
                }
                BuildPaintedEnemySlots(top);
                new StarCriteria(Kit, top, 425f);

                // Weakness row (RUNE / CRYSTAL) and rule sentence (other forts).
                _weakRow = Kit.Box("WeaknessRow", top, 28f, 362f, 304f, 30f).gameObject;
                var hlgPainted = _weakRow.AddComponent<HorizontalLayoutGroup>();
                hlgPainted.childAlignment = TextAnchor.MiddleCenter;
                hlgPainted.spacing = 7f;
                hlgPainted.childControlWidth = true;
                hlgPainted.childControlHeight = true;
                hlgPainted.childForceExpandWidth = false;
                hlgPainted.childForceExpandHeight = false;

                Text weakLabelP = Kit.Label((RectTransform)_weakRow.transform, "scout.likes", 0f, 0f, 80f, 28f, 14.5f, true, PaintedUi.InkDark, TextAnchor.MiddleCenter, false);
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

                _weakChangesText = Kit.Label(top, "scout.changes", 28f, 394f, 304f, 32f, 12.5f, false, PaintedUi.Tray, TextAnchor.MiddleCenter, true);
                _ruleText = Kit.Label(top, null, 28f, 362f, 304f, 52f, 13.5f, true, PaintedUi.InkDark, TextAnchor.MiddleCenter, true);

                // Full-width bottom tray for faction-coloured pack buttons + main Go button.
                RectTransform trayBg = UiKit.Rect("BottomPanel", Root);
                trayBg.anchorMin = new Vector2(0f, 0f);
                trayBg.anchorMax = new Vector2(1f, 0f);
                trayBg.pivot = new Vector2(0.5f, 0f);
                trayBg.sizeDelta = new Vector2(0f, 182f);
                trayBg.anchoredPosition = Vector2.zero;
                var trayImg = trayBg.gameObject.AddComponent<Image>();
                PaintedUi.ApplySliced(trayImg, "tray");
                trayImg.raycastTarget = true;

                RectTransform botP = Kit.Block("Bottom", Root, UiEdge.Bottom);
                for (int i = 0; i < 3; i++)
                {
                    _packs[i] = BuildPaintedPackView(botP, AllPacks[i], Centers[i]);
                }

                Kit.PaintedImg(botP, "Pool", "pill_dark", 15f, 558f, 330f, 42f);
                _packSummary = Kit.Label(botP, null, 28f, 560f, 304f, 38f, 13f, true, PaintedUi.InkLight);
                MarchButton = Kit.Main(botP, "scout.go", 60f, 708f, 240f, 56f, OnMarchPressed);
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
                Kit.PaintedImg(slotRt, "SquareBg", "plate_scout", 0f, 0f, cellW, cellH);

                RectTransform rt = Kit.Box("EnemySlot_" + slot, slotRt, 3f, 2f, cellW - 6f, cellH - 22f);
                var unitArt = rt.gameObject.AddComponent<Image>();
                unitArt.preserveAspect = true;
                unitArt.raycastTarget = false;

                RectTransform disc = Kit.Box("Disc", slotRt, 3f, cellH - 22f, 19f, 19f);
                var discBg = disc.gameObject.AddComponent<Image>();
                discBg.sprite = PaintedUi.Sprite("pill_dark");
                discBg.raycastTarget = false;
                Image fIcon = Kit.PaintedImg(disc, "FIcon", "ic_ember", 3f, 3f, 13f, 13f, preserveAspect: true);

                UiKit.Place(disc, 2f, 2f, 19f, 19f);
                Kit.PaintedImg(slotRt, "TierBadge", "pill_dark", 44f, 2f, 25f, 18f);
                Kit.PaintedImg(slotRt, "RankRole", "pill_dark", 0f, 56f, cellW, 22f);
                slotRt.gameObject.SetActive(false);
                _enemySlots[slot] = new EnemySlotView
                {
                    Root = slotRt.gameObject,
                    SlotRect = slotRt,
                    Tier = Kit.Label(slotRt, null, 45f, 2f, 23f, 18f, 11f, true, PaintedUi.InkLight),
                    Detail = Kit.Label(slotRt, null, 3f, 57f, 64f, 20f, 11.5f, true, PaintedUi.InkLight),
                    UnitArt = unitArt,
                    FactionIcon = fIcon
                };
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
            cbBg.sprite = PaintedUi.Sprite("pill_gold");
            cbBg.raycastTarget = false;
            Kit.PaintedImg(checkBadge, "Check", "ic_check", 5f, 5f, 14f, 14f, preserveAspect: true);
            checkBadge.gameObject.SetActive(false);

            // Dummy lockedTag kept non-null; locked text renders cleanly inside the grey card below the padlock.
            UiButton lockedTag = Kit.Tag(group, null, left + 2f, topY + 62f, cw - 4f, 32f, null, 11f);
            lockedTag.Interactable = false;
            lockedTag.gameObject.SetActive(false);

            Image padlock = Kit.PaintedImg(bannerBox, "Lock", "ic_lock", 35f, 11f, 28f, 28f, preserveAspect: true);
            Text lockedText = Kit.Label(bannerBox, null, 6f, 43f, cw - 12f, 34f, 11.5f, true, PaintedUi.InkLight, TextAnchor.MiddleCenter, true);
            lockedText.gameObject.SetActive(false);

            Faction captured = faction;
            UiButton hit = Kit.PartButton(group, PennantPart(faction), left, topY, cw, ch, () => OnPackTapped(captured), Shade.None, SfxCue.S13_Strap);
            hit.Art.sprite = null;
            hit.Art.color = new Color(0f, 0f, 0f, 0f);
            hit.Art = null;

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

        public override void Refresh(string arg = null)
        {
            float fit = _painted
                ? Mathf.Clamp((Root.rect.height - 232f) / 521f, 0.60f, 1f)
                : Mathf.Clamp((Root.rect.height - 260f) / 488f, 0.77f, 1f);
            _report.localScale = new Vector3(Mathf.Sqrt(fit), fit, 1f);
            GameSession session = Host.Session;
            if (session == null || session.CurrentNode == null) return;

            NodeDef node = session.CurrentNode;
            if (_painted)
            {
                UiKit.SetScreenFieldLevel(Root, node.Level);
            }
            _titleText.text = Kit.Loc.T("fort.level", Kit.Loc.FormatNumber(node.Level));

            Kit.SetPart(_fortArt, MapScreen.FortPartName(node.Fort));
            _sealCircle.transform.parent.gameObject.SetActive(node.Fort == FortRule.GATE);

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
                    Faction ef = eu != null ? eu.Faction : Faction.Ember;
                    esv.Tier.text = "T" + Kit.Loc.FormatNumber(es.Tier);
                    esv.Detail.text = eu == null ? "" : Kit.Loc.T("role." + eu.Role);
                    esv.UnitArt.sprite = PaintedUi.UnitPortraitSprite(es.UnitId);
                    esv.UnitArt.enabled = esv.UnitArt.sprite != null;
                    esv.FactionIcon.sprite = PaintedUi.Sprite(PaintedUi.FactionIconName(ef));
                    UiKit.Place(esv.SlotRect, sx, sy, cellW, cellH);
                    esv.Root.SetActive(true);
                }

                float gridBottom = gridTop + 160f;
                float infoY = gridBottom + 4f;
                bool hasWeakRow = node.Fort == FortRule.RUNE || node.Fort == FortRule.CRYSTAL;
                float extraInfoH = node.Fort == FortRule.CRYSTAL ? 62f : (hasWeakRow ? 34f : 44f);
                UiKit.Place((RectTransform)_weakRow.transform, 28f, infoY, 304f, 30f);
                UiKit.Place(_weakChangesText.rectTransform, 28f, infoY + 30f, 304f, 30f);
                UiKit.Place(_ruleText.rectTransform, 28f, infoY, 304f, 44f);
                if (_enemyGridBg != null) UiKit.Place(_enemyGridBg, 22f, gridTop - 4f, 316f, gridBottom - gridTop + 8f);
                if (_scoutCard != null)
                {
                    float cardH = (infoY + extraInfoH + 14f) - 156f;
                    UiKit.Place(_scoutCard, 14f, 156f, 332f, cardH);
                }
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

            // Weakness line (RUNE / CRYSTAL) vs rule sentence (other forts).
            if (node.Fort == FortRule.RUNE)
            {
                Faction pref = SeedDeriver.GetRunePreferredFaction(node.Seed);
                _weakIcon.sprite = _painted ? PaintedUi.Sprite(PaintedUi.FactionIconName(pref)) : UiKit.Sprite(FactionIconPart(pref));
                _weakFactionText.text = Kit.Loc.T("faction." + pref);
                _weakRow.SetActive(true);
                _weakChangesText.gameObject.SetActive(false);
                _ruleText.gameObject.SetActive(false);
            }
            else if (node.Fort == FortRule.CRYSTAL)
            {
                Faction pref = SeedDeriver.GetCrystalPreferredFaction(node.Seed, 1);
                _weakIcon.sprite = _painted ? PaintedUi.Sprite(PaintedUi.FactionIconName(pref)) : UiKit.Sprite(FactionIconPart(pref));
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
                    string spName = !unlocked ? "pack_locked" : FactionPackSprite(pv.Faction, chosen);
                    PaintedUi.ApplySliced(pv.BannerArt, spName);
                    pv.BannerArt.color = Color.white;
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
                _packSummary.text = Kit.Loc.T("scout.pool") + " " + selected + "/" + node.PackLimit;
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
