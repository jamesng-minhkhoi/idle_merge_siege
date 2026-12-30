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
            public Image GlowOuter;
            public Image GlowInner;
            public Image Portrait;
            public RectTransform PortraitRect;
            public Image FactionIcon;
            public Image PriceFill;
            public Image PriceIcon;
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

                // Match glow behind the miniature (hidden unless IsMatchOffer)
                Image glowOuter = Kit.Fill(contentRt, 1f, 8f, 50f, 56f, new Color32(0xE9, 0xC4, 0x63, 0x99));
                Image glowInner = Kit.Fill(contentRt, 3f, 10f, 46f, 52f, new Color32(0xFA, 0xE2, 0x8F, 0x66));
                glowOuter.sprite = glowInner.sprite = UiKit.Sprite("bit_unlock_rays");
                glowOuter.gameObject.SetActive(false);
                glowInner.gameObject.SetActive(false);

                // Unit portrait (unit_<ID>)
                RectTransform pRt = Kit.Box("Portrait", contentRt, 3f, 11f, 44f, 48f);
                Image pImg = pRt.gameObject.AddComponent<Image>();
                pImg.preserveAspect = true;
                pImg.raycastTarget = false;

                // Faction icon
                Image fImg = Kit.Img(contentRt, "icon_faction_ember", 2f, 7f, 16f, 16f, Shade.Soft, contain: true);

                // Price plate
                RectTransform priceRt = Kit.Box("PricePlate", contentRt, 51f, 29f, 44f, 30f);
                Image pf = Kit.Img(priceRt, "title_plaque_linen", -6f, -2f, 56f, 34f, Shade.Soft);
                Image pIcon = Kit.Img(priceRt, "icon_credit", -2f, 1f, 28f, 28f, contain: true);
                Text pText = Kit.Label(priceRt, null, 25f, 0f, 15f, 30f, 20f, title: true, wrap: false);
                pText.text = Kit.Loc.FormatNumber(1);

                _slots[i] = new OfferSlot
                {
                    Button = uiBtn,
                    Rect = slotRt,
                    GlowOuter = glowOuter,
                    GlowInner = glowInner,
                    Portrait = pImg,
                    PortraitRect = pRt,
                    FactionIcon = fImg,
                    PriceFill = pf,
                    PriceIcon = pIcon,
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

        public override void Tick(float dt)
        {
            if (!_hasShop) return;
            _pulseClock += dt;
            float pulse = Host.ReducedMotion ? 1f : (0.72f + 0.28f * Mathf.Sin(_pulseClock * 5f));

            for (int i = 0; i < 3; i++)
            {
                OfferSlot slot = _slots[i];
                if (!slot.IsMatch) continue;
                Color outer = slot.GlowOuter.color;
                outer.a = 0.62f * pulse;
                slot.GlowOuter.color = outer;
                Color inner = slot.GlowInner.color;
                inner.a = 0.40f * pulse;
                slot.GlowInner.color = inner;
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
            slot.PriceText.color = draft.Credits > 0 ? Ink.Dark : Ink.Linen;
            slot.PriceText.text = Kit.Loc.FormatNumber(1);
            Vector2 position = slot.Rect.anchoredPosition;
            position.x = SlotCentersX[index] - TrayX;
            slot.Rect.anchoredPosition = position;
            if (!exists)
            {
                slot.Button.Interactable = false;
                slot.GlowOuter.gameObject.SetActive(false);
                slot.GlowInner.gameObject.SetActive(false);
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
                slot.Portrait.enabled = portrait != null;
            }

            Faction faction = unit != null ? unit.Faction : Faction.Ember;
            Kit.SetPart(slot.FactionIcon, GetFactionPart(faction));

            float dim = canBuy ? 1f : 0.62f;
            Color tint = new Color(dim, dim, dim, 1f);
            slot.Portrait.color = tint;
            slot.FactionIcon.color = tint;
            slot.PriceIcon.color = tint;
            slot.IsMatch = isMatch;
            slot.GlowOuter.gameObject.SetActive(isMatch);
            slot.GlowInner.gameObject.SetActive(isMatch);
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
