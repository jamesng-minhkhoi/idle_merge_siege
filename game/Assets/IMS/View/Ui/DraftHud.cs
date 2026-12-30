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
            public Image Role;
            public Text Name;
            public Image Portrait;
            public RectTransform PortraitRect;
            public Image FactionIcon;
            public Image PriceFill;
            public Text PriceText;
            public string LastUnitId;
            public bool IsMatch;
        }

        private const float TrayX = -2f;
        private const float TrayY = 604f;
        private const float TrayW = 364f;
        private const float TrayH = 94f;
        private const float CreditRightX = 346f;
        private const float CreditY = 564f;
        private const float CreditH = 34f;
        private static readonly float[] SlotCentersX = { 78f, 180f, 282f };

        private static Sprite _clearSprite;

        private readonly RectTransform _topBlock;
        private readonly RectTransform _bottomBlock;
        private readonly CanvasGroup _drawerGroup;
        private float _exit;
        private readonly RectTransform _trayRect;
        private readonly Image _drawer;
        private static Sprite _linen;
        private readonly RectTransform _creditsPill;
        private readonly Text _creditsText;
        private readonly RectTransform _tipStrip;
        private readonly Text _tipText;
        private readonly OfferSlot[] _slots = new OfferSlot[3];

        private string _tipKey = string.Empty;
        private bool _hasShop;
        private float _pulseClock;
        private bool _slotsBuilt;

        public Action<int> BuyOffer;
        public Action Fight;
        public Action Pause;
        public Action ShowMe;

        public RectTransform TrayRect { get { return _trayRect; } }
        public UiButton PauseButton { get; private set; }
        public UiButton ShowMeButton { get; private set; }
        public UiButton FightButton { get; private set; }
        public UiButton GetOfferButton(int index) { return _slots[index].Button; }

        public DraftHud(UiKit kit, IUiHost host, RectTransform parent) : base(kit, host)
        {
            // Non-blocking root: NO raycast image so board drags/taps pass straight through.
            Root = UiKit.Rect("DraftHud", parent);
            UiKit.Stretch(Root);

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

            // Main action: Fight plate below tray
            FightButton = Kit.Main(_bottomBlock, "battle.start", 72f, 702f, 216f, 54f, () => Fight?.Invoke());
            FightButton.Label.rectTransform.offsetMax -= new Vector2(14f, 0f);
            FightButton.Label.rectTransform.offsetMin += new Vector2(14f, 0f);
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
                LayoutTipStrip();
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
                LayoutTipStrip();
            }
        }

        public override void Refresh(string arg = null)
        {
            GameSession session = Host.Session;
            NodeDef node = session != null ? session.CurrentNode : null;
            DraftSession draft = session != null ? session.CurrentDraft : null;

            _hasShop = node != null && node.Level >= 3 && draft != null;
            _trayRect.gameObject.SetActive(_hasShop);
            _creditsPill.gameObject.SetActive(_hasShop);
            LayoutTipStrip();

            if (_hasShop)
            {
                // Nothing left to buy: the drawer is put away and only the purse tag stays.
                _drawer.gameObject.SetActive(!draft.ShopClosed);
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
            if (!IsOpen) return;
            _exit = Host.ReducedMotion ? 1f : Mathf.Clamp01(_exit + dt / 0.2f);
            _drawerGroup.alpha = 1f - _exit;
            _bottomBlock.anchoredPosition = Vector2.down * (180f * _exit * _exit);
            if (_exit >= 1f) Show(false);
        }

        public override void Tick(float dt)
        {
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
            bool exists = !draft.ShopClosed && index < draft.Offers.Count;
            slot.Rect.gameObject.SetActive(exists);
            slot.Portrait.gameObject.SetActive(exists);
            slot.FactionIcon.transform.parent.gameObject.SetActive(exists);
            slot.PriceFill.color = draft.Credits > 0 ? Color.white : new Color32(160, 75, 60, 255);
            slot.PriceText.text = Kit.Loc.FormatNumber(1);
            Vector2 position = slot.Rect.anchoredPosition;
            position.x = SlotCentersX[index] - TrayX;
            slot.Rect.anchoredPosition = position;
            if (!exists)
            {
                slot.Button.Interactable = false;
                slot.Frame.gameObject.SetActive(false);
                slot.IsMatch = false;
                return;
            }

            string unitId = draft.Offers[index];
            UnitDef unit = catalog != null ? catalog.GetUnit(unitId) : null;
            bool canBuy = draft.Credits > 0;
            bool isMatch = canBuy && IsMatchOffer(draft, maxTier, unitId);

            if (!string.Equals(slot.LastUnitId, unitId, StringComparison.Ordinal))
            {
                slot.LastUnitId = unitId;
                Sprite portrait = LoadOptionalSprite("unit_" + unitId);
                slot.Portrait.sprite = portrait;
                PlacePortrait(slot.PortraitRect, unitId);
                Kit.SetKey(slot.Name, "unit." + unitId);
                Kit.SetPart(slot.Role, RolePart(unit != null ? unit.Role : UnitRole.Melee));
                slot.Portrait.enabled = portrait != null;
            }

            Faction faction = unit != null ? unit.Faction : Faction.Ember;
            Kit.SetPart(slot.FactionIcon, GetFactionPart(faction));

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
            if (!_hasShop || !_tipStrip.gameObject.activeSelf) return;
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
