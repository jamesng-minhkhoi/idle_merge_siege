using System;
using System.Collections.Generic;
using IMS.App;
using IMS.Domain;
using UnityEngine;
using UnityEngine.UI;

namespace IMS.View
{
    public sealed class BookScreen : UiScreen
    {
        public enum BookTab
        {
            Troops = 0,
            Looks = 1
        }

        private static readonly string[] RosterIds = new string[]
        {
            "E01", "E02", "E03",
            "E04", "G01", "G02",
            "G03", "G04", "F01",
            "F02", "F03", "F04"
        };

        private static readonly string[] LookIds = new string[]
        {
            "frame_amber", "banner_grove", "fort_crystal", "champion_skin"
        };

        private static readonly Color SilhouetteTint = new Color(0.10f, 0.16f, 0.13f, 0.86f);
        private static readonly Color DimTabTint = new Color(0.88f, 0.86f, 0.84f, 1f);

        private sealed class UnitNestView
        {
            public string UnitId;
            public RectTransform Rim;
            public Image FactionIcon;
            public Image UnitArt;
            public RectTransform UnitBox;
            public GameObject LockBadge;
            public Text LockLevelText;
            public UiButton Hit;
        }

        private sealed class LookTileView
        {
            public string LookId;
            public RectTransform Rim;
            public Image Art;
            public RectTransform CheckBadge;
            public GameObject PriceRow;
            public Text PriceText;
            public GameObject UsedRow;
            public Text OwnedText;
            public UiButton Hit;
        }

        private BookTab _tab = BookTab.Troops;
        private string _selectedUnitId = "E01";
        private string _selectedLookId = "frame_amber";

        private readonly GameObject _coinTag;
        private readonly Text _coinText;
        private readonly GameObject _troopsGroup;
        private readonly GameObject _looksGroup;

        private readonly Text _unitNameText;
        private readonly Image _unitFactionIcon;
        private readonly Text _unitMetaText;
        private readonly Text _unitAbilityText;
        private readonly UnitNestView[] _nests = new UnitNestView[12];

        private readonly Text _lookTitleText;
        private readonly LookTileView[] _looks = new LookTileView[4];

        private readonly RectTransform _troopsTabRt;
        private readonly RectTransform _looksTabRt;
        private readonly Image _troopsTabNail;
        private readonly Image _looksTabNail;
        private readonly GameObject _troopsTabUnderline;
        private readonly GameObject _looksTabUnderline;

        private readonly GameObject _priceRow;
        private readonly Text _priceRowValue;
        private readonly Text _priceRowVerb;
        private readonly Text _actionPlainLabel;

        public UiButton BackButton { get; }
        public UiButton TroopsTabButton { get; }
        public UiButton LooksTabButton { get; }
        public UiButton ActionButton { get; }

        public Button GetUnitButton(string unitId)
        {
            for (int i = 0; i < _nests.Length; i++)
            {
                if (string.Equals(_nests[i].UnitId, unitId, StringComparison.Ordinal)) return _nests[i].Hit.Button;
            }
            return null;
        }

        public Button GetLookButton(string lookId)
        {
            for (int i = 0; i < _looks.Length; i++)
            {
                if (string.Equals(_looks[i].LookId, lookId, StringComparison.Ordinal)) return _looks[i].Hit.Button;
            }
            return null;
        }

        public BookScreen(UiKit kit, IUiHost host, RectTransform parent) : base(kit, host)
        {
            Root = Kit.Screen("BookScreen", parent, "scene_table", new Color32(0x53, 0x3A, 0x26, 0xFF));

            RectTransform top = Kit.Block("Top", Root, UiEdge.Top);
            BackButton = Kit.PartButton(top, "btn_back", 16f, 16f, 48f, 48f, () => Host.Back(), Shade.Hud, SfxCue.S09_Press);

            // Coin balance tag top right (shown on Looks tab).
            RectTransform coinRt = Kit.Box("CoinTag", top, 242f, 18f, 106f, 38f);
            _coinTag = coinRt.gameObject;
            Kit.Img(coinRt, "btn_tag_linen", 0f, 0f, 106f, 38f, Shade.Soft);
            Kit.Img(coinRt, "icon_coin", 30f, 10f, 18f, 18f, Shade.Soft);
            _coinText = Kit.Label(coinRt, null, 52f, 2f, 46f, 34f, 17f, true, Ink.Dark, TextAnchor.MiddleLeft, false);

            // ---- Troops tab ----
            _troopsGroup = UiKit.Rect("TroopsGroup", top).gameObject;
            ((RectTransform)_troopsGroup.transform).pivot = new Vector2(0.5f, 1f);
            UiKit.Stretch((RectTransform)_troopsGroup.transform);
            RectTransform tg = (RectTransform)_troopsGroup.transform;
            Kit.Img(tg, "container_mini_case", 6f, 70f, 348f, 544f, Shade.Pop);

            _unitNameText = Kit.Label(tg, null, 40f, 105f, 280f, 23f, 19f, true, Ink.Dark, TextAnchor.MiddleCenter, false);
            RectTransform metaRow = Kit.Box("UnitMeta", tg, 40f, 128f, 280f, 17f);
            var metaHlg = metaRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            metaHlg.childAlignment = TextAnchor.MiddleCenter;
            metaHlg.spacing = 6f;
            metaHlg.childControlWidth = true;
            metaHlg.childControlHeight = true;
            metaHlg.childForceExpandWidth = false;
            metaHlg.childForceExpandHeight = false;

            RectTransform fIconHolder = UiKit.Rect("FIcon", metaRow);
            var fle = fIconHolder.gameObject.AddComponent<LayoutElement>();
            fle.preferredWidth = 16f;
            fle.preferredHeight = 16f;
            _unitFactionIcon = fIconHolder.gameObject.AddComponent<Image>();
            _unitFactionIcon.preserveAspect = true;
            _unitFactionIcon.raycastTarget = false;

            _unitMetaText = Kit.Label(metaRow, null, 0f, 0f, 180f, 20f, 13.5f, false, Ink.Dark, TextAnchor.MiddleCenter, false);
            _unitMetaText.gameObject.AddComponent<LayoutElement>().preferredWidth = -1f;

            _unitAbilityText = Kit.Label(tg, null, 34f, 145f, 292f, 19f, 13f, false, Ink.Dark, TextAnchor.MiddleCenter, false);

            float[] cols = new float[] { 86f, 180f, 274f };
            float[] rows = new float[] { 264f, 349f, 434f, 519f };
            for (int i = 0; i < 12; i++)
            {
                string uid = RosterIds[i];
                float cx = cols[i % 3];
                float cy = rows[i / 3];

                Image rimImg = Kit.Img(tg, "bit_nest_rim", cx - 42f, cy - 38f, 84f, 78f, Shade.None, false);
                rimImg.enabled = rimImg.sprite != null;
                RectTransform rimRt = (RectTransform)rimImg.transform.parent;
                rimRt.gameObject.SetActive(false);

                RectTransform fDisc = Kit.Box("FDisc_" + uid, tg, cx - 38f, cy - 35f, 19f, 19f);
                Image fDiscBg = Kit.Img(fDisc, "bit_faction_disc", 0f, 0f, 19f, 19f, Shade.None, false);
                fDiscBg.enabled = fDiscBg.sprite != null;
                Image fIcon = Kit.Img(fDisc, "icon_faction_ember", 3f, 3f, 13f, 13f, Shade.None, true);

                Image uArt = Kit.Img(tg, "unit_" + uid, cx - 32f, cy - 37f, 64f, 72f, Shade.Soft, true);
                RectTransform uBox = (RectTransform)uArt.transform.parent;

                RectTransform badge = Kit.Box("Lock_" + uid, tg, cx - 29f, cy + 17f, 58f, 20f);
                Image badgeBg = badge.gameObject.AddComponent<Image>();
                badgeBg.color = new Color32(26, 42, 34, 236);
                badgeBg.raycastTarget = false;
                Image lkImg = Kit.Img(badge, "bit_lock_icon", 7f, 4.5f, 11f, 11f, Shade.None, true);
                lkImg.enabled = lkImg.sprite != null;
                Kit.Img(badge, "icon_fort_node", 21f, 4f, 12f, 12f, Shade.None, true);
                Text lvlTxt = Kit.Label(badge, null, 34f, 1f, 22f, 18f, 12.5f, true, Ink.PlayerBar, TextAnchor.MiddleCenter, false);
                badge.gameObject.SetActive(false);

                string captured = uid;
                UiButton hit = Kit.PartButton(tg, "unit_" + uid, cx - 42f, cy - 38f, 84f, 78f, () => { _selectedUnitId = captured; Refresh(); }, Shade.None, SfxCue.S13_Strap);
                hit.Art.color = new Color(0f, 0f, 0f, 0f);
                hit.Art = null;

                _nests[i] = new UnitNestView
                {
                    UnitId = uid,
                    Rim = rimRt,
                    FactionIcon = fIcon,
                    UnitArt = uArt,
                    UnitBox = uBox,
                    LockBadge = badge.gameObject,
                    LockLevelText = lvlTxt,
                    Hit = hit
                };
            }

            // ---- Looks tab ----
            _looksGroup = UiKit.Rect("LooksGroup", top).gameObject;
            UiKit.Stretch((RectTransform)_looksGroup.transform);
            RectTransform lg = (RectTransform)_looksGroup.transform;
            Kit.Img(lg, "container_mini_case_looks", 8f, 96f, 344f, 404f, Shade.Pop);
            _lookTitleText = Kit.Label(lg, null, 44f, 132f, 272f, 80f, 21f, true, Ink.Dark, TextAnchor.MiddleCenter, true);

            float[] lxs = new float[] { 110f, 250f, 110f, 250f };
            float[] lys = new float[] { 297f, 297f, 404f, 404f };
            for (int i = 0; i < 4; i++)
            {
                string lid = LookIds[i];
                float cx = lxs[i];
                float cy = lys[i];

                Image rimImg = Kit.Img(lg, "bit_nest_rim", cx - 59f, cy - 46f, 118f, 94f, Shade.None, false);
                rimImg.enabled = rimImg.sprite != null;
                RectTransform rimRt = (RectTransform)rimImg.transform.parent;
                rimRt.gameObject.SetActive(false);

                Image art = Kit.Img(lg, LookPartName(lid), cx - 46f, cy - 47f, 92f, 76f, Shade.Soft, true);

                RectTransform checkBadge = Kit.Box("UsedBadge_" + lid, lg, cx + 31f, cy - 40f, 22f, 22f);
                Image cbBg = Kit.Img(checkBadge, "bit_check_badge", 0f, 0f, 22f, 22f, Shade.Soft, false);
                cbBg.enabled = cbBg.sprite != null;
                Kit.Img(checkBadge, "icon_check", 4f, 4f, 14f, 14f, Shade.None, true);
                checkBadge.gameObject.SetActive(false);

                RectTransform priceRow = Kit.Box("Price_" + lid, lg, cx - 52f, cy + 25f, 104f, 19f);
                var phlg = priceRow.gameObject.AddComponent<HorizontalLayoutGroup>();
                phlg.childAlignment = TextAnchor.MiddleCenter;
                phlg.spacing = 4f;
                phlg.childControlWidth = true;
                phlg.childControlHeight = true;
                phlg.childForceExpandWidth = false;
                phlg.childForceExpandHeight = false;
                RectTransform ci = UiKit.Rect("Coin", priceRow);
                var cile = ci.gameObject.AddComponent<LayoutElement>();
                cile.preferredWidth = 14f;
                cile.preferredHeight = 14f;
                var cimg = ci.gameObject.AddComponent<Image>();
                cimg.sprite = UiKit.Sprite("icon_coin");
                cimg.preserveAspect = true;
                cimg.raycastTarget = false;
                Text ptxt = Kit.Label(priceRow, null, 0f, 0f, 60f, 19f, 13f, true, Ink.Linen, TextAnchor.MiddleCenter, false);
                ptxt.gameObject.AddComponent<LayoutElement>().preferredWidth = -1f;

                RectTransform usedRow = Kit.Box("Used_" + lid, lg, cx - 52f, cy + 25f, 104f, 19f);
                var uhlg = usedRow.gameObject.AddComponent<HorizontalLayoutGroup>();
                uhlg.childAlignment = TextAnchor.MiddleCenter;
                uhlg.spacing = 4f;
                uhlg.childControlWidth = true;
                uhlg.childControlHeight = true;
                uhlg.childForceExpandWidth = false;
                uhlg.childForceExpandHeight = false;
                RectTransform chk = UiKit.Rect("Chk", usedRow);
                var chkle = chk.gameObject.AddComponent<LayoutElement>();
                chkle.preferredWidth = 13f;
                chkle.preferredHeight = 13f;
                var chkImg = chk.gameObject.AddComponent<Image>();
                chkImg.sprite = UiKit.Sprite("icon_check");
                chkImg.color = Ink.PlayerBar;
                chkImg.preserveAspect = true;
                chkImg.raycastTarget = false;
                Text usedTxt = Kit.Label(usedRow, "book.used", 0f, 0f, 70f, 19f, 13f, false, Ink.PlayerBar, TextAnchor.MiddleCenter, false);
                usedTxt.gameObject.AddComponent<LayoutElement>().preferredWidth = -1f;
                usedRow.gameObject.SetActive(false);

                Text ownedTxt = Kit.Label(lg, "book.use", cx - 52f, cy + 25f, 104f, 19f, 12f, false, Ink.PlayerBar, TextAnchor.MiddleCenter, false);
                ownedTxt.gameObject.SetActive(false);

                string captured = lid;
                UiButton hit = Kit.PartButton(lg, LookPartName(lid), cx - 59f, cy - 46f, 118f, 94f, () => { _selectedLookId = captured; Refresh(); }, Shade.None, SfxCue.S13_Strap);
                hit.Art.color = new Color(0f, 0f, 0f, 0f);
                hit.Art = null;

                _looks[i] = new LookTileView
                {
                    LookId = lid,
                    Rim = rimRt,
                    Art = art,
                    CheckBadge = checkBadge,
                    PriceRow = priceRow.gameObject,
                    PriceText = ptxt,
                    UsedRow = usedRow.gameObject,
                    OwnedText = ownedTxt,
                    Hit = hit
                };
            }

            // ---- Shared tab buttons ----
            TroopsTabButton = Kit.Tag(top, "book.squads", 44f, 636f, 130f, 48f, () => { _tab = BookTab.Troops; Refresh(); }, 13f);
            _troopsTabRt = (RectTransform)TroopsTabButton.transform;
            _troopsTabNail = Kit.Img(TroopsTabButton.Content, "tag_nail", 23f, 17f, 14f, 14f, Shade.Soft, true);
            _troopsTabUnderline = Kit.Fill(TroopsTabButton.Content, 46f, 34f, 60f, 3f, Ink.Teal).gameObject;

            LooksTabButton = Kit.Tag(top, "book.looks", 186f, 636f, 130f, 48f, () => { _tab = BookTab.Looks; Refresh(); }, 13f);
            _looksTabRt = (RectTransform)LooksTabButton.transform;
            _looksTabNail = Kit.Img(LooksTabButton.Content, "tag_nail", 23f, 17f, 14f, 14f, Shade.Soft, true);
            _looksTabUnderline = Kit.Fill(LooksTabButton.Content, 46f, 34f, 60f, 3f, Ink.Teal).gameObject;

            // ---- Looks main action button ----
            ActionButton = Kit.Main(_looksGroup.transform as RectTransform, null, 60f, 628f, 240f, 68f, OnActionPressed);
            ActionButton.Label.gameObject.SetActive(false);

            RectTransform priceContent = UiKit.Rect("PriceRow", ActionButton.Content);
            UiKit.Stretch(priceContent);
            priceContent.offsetMin = new Vector2(16f, 6f);
            priceContent.offsetMax = new Vector2(-16f, -6f);
            var ahlg = priceContent.gameObject.AddComponent<HorizontalLayoutGroup>();
            ahlg.childAlignment = TextAnchor.MiddleCenter;
            ahlg.spacing = 6f;
            ahlg.childControlWidth = true;
            ahlg.childControlHeight = true;
            ahlg.childForceExpandWidth = false;
            ahlg.childForceExpandHeight = false;

            RectTransform ac = UiKit.Rect("Coin", priceContent);
            var acle = ac.gameObject.AddComponent<LayoutElement>();
            acle.preferredWidth = 22f;
            acle.preferredHeight = 22f;
            var acImg = ac.gameObject.AddComponent<Image>();
            acImg.sprite = UiKit.Sprite("icon_coin");
            acImg.preserveAspect = true;
            acImg.raycastTarget = false;

            _priceRowValue = Kit.Label(priceContent, null, 0f, 0f, 52f, 32f, 18.5f, true, Ink.Linen, TextAnchor.MiddleCenter, false);
            _priceRowValue.gameObject.AddComponent<LayoutElement>().preferredWidth = -1f;
            Text dot = Kit.Label(priceContent, null, 0f, 0f, 10f, 32f, 17f, true, new Color(0.97f, 0.94f, 0.87f, 0.72f), TextAnchor.MiddleCenter, false);
            dot.text = "\u00B7";
            dot.gameObject.AddComponent<LayoutElement>().preferredWidth = -1f;
            _priceRowVerb = Kit.Label(priceContent, "buy.trade", 0f, 0f, 100f, 32f, 18.5f, true, Ink.Linen, TextAnchor.MiddleCenter, false);
            _priceRowVerb.gameObject.AddComponent<LayoutElement>().preferredWidth = -1f;
            _priceRow = priceContent.gameObject;

            _actionPlainLabel = Kit.Label(ActionButton.Content, null, 22f, 6f, 196f, 56f, 19f, true, Ink.Linen, TextAnchor.MiddleCenter, true);
            _actionPlainLabel.gameObject.SetActive(false);
        }

        public void SetTab(BookTab tab)
        {
            _tab = tab;
        }

        public override void Refresh(string arg = null)
        {
            if (string.Equals(arg, "looks", StringComparison.OrdinalIgnoreCase)) _tab = BookTab.Looks;
            else if (string.Equals(arg, "troops", StringComparison.OrdinalIgnoreCase)) _tab = BookTab.Troops;

            GameSession session = Host.Session;
            if (session == null) return;

            bool onLooks = _tab == BookTab.Looks;
            _troopsGroup.SetActive(!onLooks);
            _looksGroup.SetActive(onLooks);
            _coinTag.SetActive(onLooks);
            _coinText.text = Kit.Loc.FormatNumber(session.Progress.Coins);

            // Tab positions & active nail/underline styling.
            float compact = Mathf.Clamp01((700f - Root.rect.height) / 60f);
            _troopsGroup.transform.localScale = new Vector3(1f, 1f - 0.08f * compact, 1f);
            float tabY = onLooks ? 526f - 20f * compact : 636f - 60f * compact;
            UiKit.Place((RectTransform)ActionButton.transform, 60f, 628f - 64f * compact, 240f, 68f);
            UiKit.Place(_troopsTabRt, 44f, onLooks ? tabY : tabY + 3f, 130f, 48f);
            UiKit.Place(_looksTabRt, 186f, onLooks ? tabY + 3f : tabY, 130f, 48f);
            TroopsTabButton.Art.color = onLooks ? DimTabTint : Color.white;
            LooksTabButton.Art.color = onLooks ? Color.white : DimTabTint;
            _troopsTabNail.transform.parent.gameObject.SetActive(!onLooks);
            _looksTabNail.transform.parent.gameObject.SetActive(onLooks);
            _troopsTabUnderline.SetActive(!onLooks);
            _looksTabUnderline.SetActive(onLooks);

            RefreshTroops(session);
            RefreshLooks(session);
        }

        private void RefreshTroops(GameSession session)
        {
            int highestLevel = session.Progress.GetHighestUnlockedLevel(session.Catalog);
            List<string> unlocked = UnlockRules.GetUnlockedUnits(highestLevel);

            for (int i = 0; i < _nests.Length; i++)
            {
                UnitNestView nv = _nests[i];
                UnitDef u = session.Catalog.GetUnit(nv.UnitId);
                bool owned = unlocked.Contains(nv.UnitId);
                bool chosen = string.Equals(_selectedUnitId, nv.UnitId, StringComparison.Ordinal);

                nv.Rim.gameObject.SetActive(chosen);
                nv.FactionIcon.sprite = UiKit.Sprite(ScoutScreen.FactionIconPart(u != null ? u.Faction : Faction.Ember));
                nv.UnitArt.color = owned ? Color.white : SilhouetteTint;
                Transform sh = nv.UnitBox.Find("Shadow");
                if (sh != null) sh.gameObject.SetActive(owned);

                nv.LockBadge.SetActive(!owned);
                if (!owned)
                {
                    nv.LockLevelText.text = Kit.Loc.FormatNumber(GetUnitUnlockLevel(nv.UnitId));
                }
            }

            UnitDef sel = session.Catalog.GetUnit(_selectedUnitId);
            if (sel != null)
            {
                _unitNameText.text = Kit.Loc.T("unit." + sel.Id);
                _unitFactionIcon.sprite = UiKit.Sprite(ScoutScreen.FactionIconPart(sel.Faction));
                _unitMetaText.text = Kit.Loc.T("faction." + sel.Faction) + " \u00B7 " + Kit.Loc.T("role." + sel.Role);
                _unitAbilityText.text = Kit.Loc.T("ability." + sel.Id);
            }
        }

        private void RefreshLooks(GameSession session)
        {
            _lookTitleText.text = Kit.Loc.T("look." + _selectedLookId);

            for (int i = 0; i < _looks.Length; i++)
            {
                LookTileView lv = _looks[i];
                CosmeticDef def = session.Catalog.Economy.GetCosmetic(lv.LookId);
                bool owned = session.Progress.OwnsCosmetic(lv.LookId);
                bool inUse = session.Progress.IsCosmeticActive(lv.LookId);
                bool chosen = string.Equals(_selectedLookId, lv.LookId, StringComparison.Ordinal);

                lv.Rim.gameObject.SetActive(chosen);
                lv.CheckBadge.gameObject.SetActive(inUse);
                lv.UsedRow.SetActive(inUse);
                lv.OwnedText.gameObject.SetActive(owned && !inUse);
                lv.PriceRow.SetActive(!owned);
                if (!owned && def != null)
                {
                    lv.PriceText.text = Kit.Loc.FormatNumber(def.CoinCost);
                }
            }

            // Main button state for selected look.
            CosmeticDef selDef = session.Catalog.Economy.GetCosmetic(_selectedLookId);
            bool selOwned = session.Progress.OwnsCosmetic(_selectedLookId);
            bool selActive = session.Progress.IsCosmeticActive(_selectedLookId);
            if (!selOwned)
            {
                _priceRow.SetActive(true);
                _actionPlainLabel.gameObject.SetActive(false);
                _priceRowValue.text = Kit.Loc.FormatNumber(selDef != null ? selDef.CoinCost : 0);
            }
            else
            {
                _priceRow.SetActive(false);
                _actionPlainLabel.gameObject.SetActive(true);
                _actionPlainLabel.text = Kit.Loc.T(selActive ? "book.used" : "book.use");
            }
        }

        private void OnActionPressed()
        {
            GameSession session = Host.Session;
            if (session == null || _tab != BookTab.Looks) return;

            bool owned = session.Progress.OwnsCosmetic(_selectedLookId);
            if (!owned)
            {
                Host.Open(UiPage.BuyLook, _selectedLookId);
                return;
            }

            bool active = session.Progress.IsCosmeticActive(_selectedLookId);
            LookUseResult res = session.Use(_selectedLookId, !active);
            if (res.Success)
            {
                AudioService.Instance?.PlaySfx(SfxCue.S13_Strap);
                Host.Save();
                Host.Refresh();
            }
        }

        public static int GetUnitUnlockLevel(string unitId)
        {
            for (int lvl = 1; lvl <= 200; lvl++)
            {
                List<string> list = UnlockRules.GetUnlockedUnits(lvl);
                if (list.Contains(unitId)) return lvl;
            }
            return 1;
        }

        public static string LookPartName(string lookId)
        {
            switch (lookId)
            {
                case "frame_amber": return "look_frame_amber";
                case "banner_grove": return "look_banner_grove";
                case "fort_crystal": return "fort_crystal_sanctuary";
                case "champion_skin": return "look_champion";
                default: return "look_frame_amber";
            }
        }
    }
}
