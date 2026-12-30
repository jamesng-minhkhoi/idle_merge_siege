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
            public RectTransform PricePlate;
            public Image PriceBorder;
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
            Image tipShadow = UiKit.Rect("Shadow", _tipStrip).gameObject.AddComponent<Image>();
            UiKit.Stretch(tipShadow.rectTransform);
            tipShadow.rectTransform.offsetMin = new Vector2(1f, -2f);
            tipShadow.rectTransform.offsetMax = new Vector2(1f, -2f);
            tipShadow.color = new Color32(26, 18, 12, 70);
            tipShadow.raycastTarget = false;

            Image tipBorder = UiKit.Rect("Border", _tipStrip).gameObject.AddComponent<Image>();
            UiKit.Stretch(tipBorder.rectTransform);
            tipBorder.color = Ink.Bronze;
            tipBorder.raycastTarget = false;

            Image tipBg = UiKit.Rect("Bg", _tipStrip).gameObject.AddComponent<Image>();
            UiKit.Stretch(tipBg.rectTransform);
            tipBg.rectTransform.offsetMin = new Vector2(1.5f, 1.5f);
            tipBg.rectTransform.offsetMax = new Vector2(-1.5f, -1.5f);
            tipBg.color = Ink.LinenSoft;
            tipBg.raycastTarget = false;

            _tipText = Kit.Label(_tipStrip, null, 8f, 2f, 244f, 30f, 12f, title: false, colour: Ink.Dark, align: TextAnchor.MiddleCenter, wrap: true);
            _tipStrip.gameObject.SetActive(false);

            // Credits pill (bronze-rimmed walnut plate at tray's top right)
            _creditsPill = Kit.Box("CreditsPill", _bottomBlock, CreditRightX - 66f, CreditY, 66f, CreditH);
            Image cBorder = UiKit.Rect("Border", _creditsPill).gameObject.AddComponent<Image>();
            UiKit.Stretch(cBorder.rectTransform);
            cBorder.color = Ink.Bronze;
            cBorder.raycastTarget = false;

            Image cBg = UiKit.Rect("Bg", _creditsPill).gameObject.AddComponent<Image>();
            UiKit.Stretch(cBg.rectTransform);
            cBg.rectTransform.offsetMin = new Vector2(2f, 2f);
            cBg.rectTransform.offsetMax = new Vector2(-2f, -2f);
            cBg.color = new Color32(0x2C, 0x1D, 0x12, 0xFF);
            cBg.raycastTarget = false;

            Kit.Img(_creditsPill, "icon_credit", 6f, 4f, 26f, 26f, Shade.None, contain: true);
            _creditsText = Kit.Label(_creditsPill, null, 34f, 2f, 26f, 30f, 18f, title: true, colour: Ink.Linen, align: TextAnchor.MiddleCenter, wrap: false);

            // Quartermaster drawer tray (catches touches so drags don't fall behind it)
            _trayRect = Kit.Box("Tray", _bottomBlock, TrayX, TrayY, TrayW, TrayH);
            Image trayCatch = _trayRect.gameObject.AddComponent<Image>();
            trayCatch.color = new Color(0f, 0f, 0f, 0f);
            trayCatch.raycastTarget = true;
            Kit.Img(_trayRect, "container_tray_drawer", 0f, 0f, TrayW, TrayH, Shade.Pop, contain: false);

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
                Image pb = UiKit.Rect("Border", priceRt).gameObject.AddComponent<Image>();
                UiKit.Stretch(pb.rectTransform);
                pb.color = Ink.Bronze;
                pb.raycastTarget = false;

                Image pf = UiKit.Rect("Fill", priceRt).gameObject.AddComponent<Image>();
                UiKit.Stretch(pf.rectTransform);
                pf.rectTransform.offsetMin = new Vector2(1.5f, 1.5f);
                pf.rectTransform.offsetMax = new Vector2(-1.5f, -1.5f);
                pf.color = new Color32(0x2C, 0x1D, 0x12, 0xF5);
                pf.raycastTarget = false;

                Image pIcon = Kit.Img(priceRt, "icon_credit", 3f, 3f, 24f, 24f, Shade.None, contain: true);
                Text pText = Kit.Label(priceRt, null, 26f, 1f, 15f, 28f, 16f, title: true, colour: Ink.Linen, align: TextAnchor.MiddleCenter, wrap: false);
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
                    PricePlate = priceRt,
                    PriceBorder = pb,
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
            if (!exists)
            {
                slot.Button.Interactable = false;
                slot.Portrait.gameObject.SetActive(false);
                slot.FactionIcon.gameObject.SetActive(false);
                slot.PricePlate.gameObject.SetActive(false);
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

            slot.Portrait.gameObject.SetActive(true);
            slot.FactionIcon.gameObject.SetActive(true);
            slot.PricePlate.gameObject.SetActive(true);

            Faction faction = unit != null ? unit.Faction : Faction.Ember;
            Kit.SetPart(slot.FactionIcon, GetFactionPart(faction));

            float dim = canBuy ? 1f : 0.48f;
            Color tint = new Color(dim, dim, dim, canBuy ? 1f : 0.72f);
            slot.Portrait.color = tint;
            slot.FactionIcon.color = tint;
            slot.PriceIcon.color = tint;
            slot.PriceText.color = canBuy ? Ink.Linen : new Color(0.68f, 0.64f, 0.58f, 0.85f);
            slot.PriceText.text = Kit.Loc.FormatNumber(1);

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
            bool besideTag = _hasShop && ShowMeButton.gameObject.activeSelf;
            float w = _hasShop ? 278f : 332f;
            float y = _hasShop ? (besideTag ? 64f : 17f) : 654f;
            float h = 34f;
            UiKit.Place(_tipStrip, _hasShop ? 68f : 14f, y, w, h);
            UiKit.Place(_tipText.rectTransform, 8f, 2f, w - 16f, h - 4f);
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
