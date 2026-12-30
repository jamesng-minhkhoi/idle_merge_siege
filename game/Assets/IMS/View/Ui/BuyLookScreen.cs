using System;
using IMS.App;
using IMS.Domain;
using UnityEngine;
using UnityEngine.UI;

namespace IMS.View
{
    public sealed class BuyLookScreen : UiScreen
    {
        private const float ScaleL = 6f;
        private const float ScaleT = 196f;
        private const float ScaleW = 348f;
        private const float ScaleH = 318f;
        private const float SettleSeconds = 0.38f;

        private static readonly Vector2 PanLevelL = new Vector2(0.201f, 0.575f);
        private static readonly Vector2 PanLevelR = new Vector2(0.799f, 0.575f);
        private static readonly Vector2 PanTiltedL = new Vector2(0.201f, 0.594f);
        private static readonly Vector2 PanTiltedR = new Vector2(0.799f, 0.556f);
        private static readonly float[] CoinOffsetsX = new float[] { 0f, -2f, 1f, -1f, 2f, 0f, -1f };

        private string _lookId = "fort_crystal";
        private bool _settling;
        private float _settleTimer;

        private readonly Text _ownCoinsText;
        private readonly RectTransform _scalesGroup;
        private readonly Image _scalesArt;
        private readonly Image _frontChainsArt;
        private readonly RectTransform _leftShadowBox;
        private readonly RectTransform _rightShadowBox;
        private readonly RectTransform _lookArtBox;
        private readonly Image _lookArt;
        private readonly RectTransform[] _coinBoxes = new RectTransform[7];
        private readonly RectTransform _twineBox;
        private readonly RectTransform _priceTagBox;
        private readonly Text _priceTagText;
        private readonly Text _lookTitleText;
        private readonly Text _shortText;

        private readonly Image _btnCoinImg;
        private readonly Text _btnPriceText;
        private readonly Text _btnDotText;
        private readonly Text _btnVerbText;

        public UiButton BackButton { get; }
        public UiButton TradeButton { get; }
        public UiButton KeepButton { get; }

        public BuyLookScreen(UiKit kit, IUiHost host, RectTransform parent) : base(kit, host)
        {
            Root = Kit.Screen("BuyLookScreen", parent, null, new Color32(0x6B, 0x55, 0x3A, 0xFF));
            RectTransform bgBlock = Kit.Block("Bg", Root, UiEdge.Middle);
            Kit.Img(bgBlock, "scene_tent", -18f, -78f, 396f, 858f, Shade.None, false);

            RectTransform top = Kit.Block("Top", Root, UiEdge.Top);
            BackButton = Kit.PartButton(top, "btn_back", 16f, 16f, 48f, 48f, OnBackPressed, Shade.Hud, SfxCue.S09_Press);

            // Own coin balance top right.
            RectTransform ownRt = Kit.Box("CoinTag", top, 242f, 18f, 106f, 38f);
            Kit.Img(ownRt, "btn_tag_linen", 0f, 0f, 106f, 38f, Shade.Soft);
            Kit.Img(ownRt, "icon_coin", 30f, 10f, 18f, 18f, Shade.Soft);
            _ownCoinsText = Kit.Label(ownRt, null, 52f, 2f, 46f, 34f, 17f, true, Ink.Dark, TextAnchor.MiddleLeft, false);

            // Scales standing on the tent table.
            _scalesGroup = Kit.Box("Scales", bgBlock, 0f, 0f, UiKit.W, UiKit.H);
            Image plinthSh = Kit.Img(_scalesGroup, "bit_contact_shadow", 74f, 459f, 212f, 24f, Shade.None, false);
            plinthSh.enabled = plinthSh.sprite != null;
            _scalesArt = Kit.Img(_scalesGroup, "container_scales_level", ScaleL, ScaleT, ScaleW, ScaleH, Shade.Hud, false);

            Image lSh = Kit.Img(_scalesGroup, "bit_contact_shadow", 0f, 0f, 68f, 14f, Shade.None, false);
            lSh.enabled = lSh.sprite != null;
            _leftShadowBox = (RectTransform)lSh.transform.parent;
            Image rSh = Kit.Img(_scalesGroup, "bit_contact_shadow", 0f, 0f, 56f, 13f, Shade.None, false);
            rSh.enabled = rSh.sprite != null;
            _rightShadowBox = (RectTransform)rSh.transform.parent;

            _lookArt = Kit.Img(_scalesGroup, "fort_crystal_sanctuary", 0f, 0f, 74f, 64f, Shade.None, true);
            _lookArtBox = (RectTransform)_lookArt.transform.parent;

            for (int i = 0; i < _coinBoxes.Length; i++)
            {
                Image ci = Kit.Img(_scalesGroup, "icon_coin", 0f, 0f, 36f, 24f, Shade.None, false);
                _coinBoxes[i] = (RectTransform)ci.transform.parent;
            }

            // Front cords and rims drawn ON TOP of fort and coins (no shadow file for scales_front_*).
            _frontChainsArt = Kit.Img(_scalesGroup, "scales_front_chains_level", ScaleL, ScaleT, ScaleW, ScaleH, Shade.None, false);

            // Hanging twine and price tag under right pan.
            Image twine = Kit.Img(_scalesGroup, "bit_scales_twine", 0f, 0f, 360f, 110f, Shade.None, false);
            twine.enabled = twine.sprite != null;
            _twineBox = (RectTransform)twine.transform.parent;

            _priceTagBox = Kit.Box("PriceTag", _scalesGroup, 222f, 412f, 120f, 48f);
            Kit.Img(_priceTagBox, "btn_tag_linen", 0f, 0f, 120f, 48f, Shade.Soft);
            Kit.Img(_priceTagBox, "icon_coin", 30f, 13f, 22f, 22f, Shade.Soft);
            _priceTagText = Kit.Label(_priceTagBox, null, 56f, 6f, 56f, 36f, 20f, true, Ink.Dark, TextAnchor.MiddleLeft, false);

            // Look name plaque centered below scales.
            Kit.Img(bgBlock, "title_plaque_linen", 58f, 516f, 244f, 66f, Shade.Hud);
            _lookTitleText = Kit.Label(bgBlock, null, 82f, 524f, 196f, 50f, 21f, true, Ink.Dark, TextAnchor.MiddleCenter, true);

            // Bottom block.
            RectTransform bot = Kit.Block("Bottom", Root, UiEdge.Bottom);
            _shortText = Kit.Label(bot, null, 32f, 592f, 296f, 28f, 16f, true, Ink.Linen, TextAnchor.MiddleCenter, false);
            _shortText.gameObject.SetActive(false);

            TradeButton = Kit.Main(bot, null, 60f, 628f, 240f, 64f, OnTradePressed);
            TradeButton.Label.gameObject.SetActive(false);

            RectTransform row = UiKit.Rect("TradeRow", TradeButton.Content);
            UiKit.Stretch(row);
            row.offsetMin = new Vector2(16f, 6f);
            row.offsetMax = new Vector2(-16f, -6f);
            var hlg = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.spacing = 6f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            RectTransform coinHolder = UiKit.Rect("Coin", row);
            var cle = coinHolder.gameObject.AddComponent<LayoutElement>();
            cle.preferredWidth = 22f;
            cle.preferredHeight = 22f;
            _btnCoinImg = coinHolder.gameObject.AddComponent<Image>();
            _btnCoinImg.sprite = UiKit.Sprite("icon_coin");
            _btnCoinImg.preserveAspect = true;
            _btnCoinImg.raycastTarget = false;

            _btnPriceText = Kit.Label(row, null, 0f, 0f, 52f, 32f, 18.5f, true, Ink.Linen, TextAnchor.MiddleCenter, false);
            _btnPriceText.gameObject.AddComponent<LayoutElement>().preferredWidth = -1f;
            _btnDotText = Kit.Label(row, null, 0f, 0f, 10f, 32f, 17f, true, new Color(0.97f, 0.94f, 0.87f, 0.72f), TextAnchor.MiddleCenter, false);
            _btnDotText.text = "\u00B7";
            _btnDotText.gameObject.AddComponent<LayoutElement>().preferredWidth = -1f;
            _btnVerbText = Kit.Label(row, "buy.trade", 0f, 0f, 100f, 32f, 18.5f, true, Ink.Linen, TextAnchor.MiddleCenter, false);
            _btnVerbText.gameObject.AddComponent<LayoutElement>().preferredWidth = -1f;

            KeepButton = Kit.Tag(bot, "buy.keep", 60f, 704f, 240f, 48f, OnBackPressed, 15f);
        }

        public override void Show(bool on)
        {
            base.Show(on);
            if (!on)
            {
                _settling = false;
                _settleTimer = 0f;
                _scalesGroup.localScale = Vector3.one;
            }
        }

        public override void Refresh(string arg = null)
        {
            if (!string.IsNullOrEmpty(arg)) _lookId = arg;

            GameSession session = Host.Session;
            if (session == null) return;

            CosmeticDef def = session.Catalog.Economy.GetCosmetic(_lookId);
            int cost = def != null ? def.CoinCost : 0;
            int coins = session.Progress.Coins;
            bool owned = session.Progress.OwnsCosmetic(_lookId);
            bool isShort = !owned && coins < cost;

            _ownCoinsText.text = Kit.Loc.FormatNumber(coins);
            _lookTitleText.text = Kit.Loc.T("look." + _lookId);
            _priceTagText.text = Kit.Loc.FormatNumber(cost);
            _btnPriceText.text = Kit.Loc.FormatNumber(cost);
            Kit.SetPart(_lookArt, BookScreen.LookPartName(_lookId));

            ApplyScalesPose(isShort);

            _shortText.gameObject.SetActive(isShort);
            if (isShort)
            {
                _shortText.text = Kit.Loc.T("buy.short", Kit.Loc.FormatNumber(cost - coins));
            }

            bool canTrade = !owned && !isShort && !_settling && def != null;
            TradeButton.Interactable = canTrade;
            Color txtCol = canTrade ? Ink.Linen : Ink.Dark;
            _btnPriceText.color = txtCol;
            _btnVerbText.color = txtCol;
            _btnDotText.color = canTrade ? new Color(0.97f, 0.94f, 0.87f, 0.72f) : new Color(0.16f, 0.22f, 0.23f, 0.72f);
            _btnCoinImg.color = new Color(1f, 1f, 1f, canTrade ? 1f : 0.65f);
        }

        private void ApplyScalesPose(bool tilted)
        {
            Vector2 lFrac = tilted ? PanTiltedL : PanLevelL;
            Vector2 rFrac = tilted ? PanTiltedR : PanLevelR;
            float leftPanX = ScaleL + lFrac.x * ScaleW;
            float leftPanY = ScaleT + lFrac.y * ScaleH;
            float rightPanX = ScaleL + rFrac.x * ScaleW;
            float rightPanY = ScaleT + rFrac.y * ScaleH;

            Kit.SetPart(_scalesArt, tilted ? "container_scales" : "container_scales_level");
            _frontChainsArt.sprite = UiKit.Sprite(tilted ? "scales_front_chains_tilted" : "scales_front_chains_level");

            UiKit.Place(_leftShadowBox, leftPanX - 34f, leftPanY - 7f, 68f, 14f);
            UiKit.Place(_rightShadowBox, rightPanX - 28f, rightPanY - 7f, 56f, 13f);
            UiKit.Place(_lookArtBox, leftPanX - 37f, leftPanY - 62f, 74f, 64f);

            int coinCount = tilted ? 3 : 7;
            for (int i = 0; i < _coinBoxes.Length; i++)
            {
                bool active = i < coinCount;
                _coinBoxes[i].gameObject.SetActive(active);
                if (active)
                {
                    float ox = CoinOffsetsX[i % CoinOffsetsX.Length];
                    UiKit.Place(_coinBoxes[i], rightPanX - 18f + ox, rightPanY - 19f - i * 6f, 36f, 24f);
                }
            }

            UiKit.Place(_twineBox, 0f, rightPanY, 360f, 110f);
            UiKit.Place(_priceTagBox, 222f, rightPanY + 34f, 120f, 48f);
        }

        public override void Tick(float dt)
        {
            if (!_settling) return;
            if (Host.ReducedMotion)
            {
                FinishSettle();
                return;
            }

            _settleTimer += dt;
            if (_settleTimer >= SettleSeconds)
            {
                FinishSettle();
                return;
            }

            float p = _settleTimer / SettleSeconds;
            float damp = 1f - p;
            float tilt = Mathf.Sin(p * Mathf.PI * 3f) * 2.4f * damp;
            _scalesGroup.localRotation = Quaternion.Euler(0f, 0f, tilt);
        }

        private void OnTradePressed()
        {
            if (_settling) return;
            GameSession session = Host.Session;
            if (session == null) return;

            LookBuyResult res = session.Buy(_lookId);
            if (!res.Success)
            {
                AudioService.Instance?.PlaySfx(SfxCue.S03_Refused);
                Refresh(_lookId);
                return;
            }

            session.Use(_lookId, true);
            Host.Save();
            AudioService.Instance?.PlaySfx(SfxCue.S07_Coins);

            ApplyScalesPose(false);
            _ownCoinsText.text = Kit.Loc.FormatNumber(session.Progress.Coins);
            TradeButton.Interactable = false;

            if (Host.ReducedMotion)
            {
                Host.Back();
                Host.Refresh();
                return;
            }

            _settling = true;
            _settleTimer = 0f;
        }

        private void FinishSettle()
        {
            _settling = false;
            _settleTimer = 0f;
            _scalesGroup.localRotation = Quaternion.identity;
            Host.Back();
            Host.Refresh();
        }

        private void OnBackPressed()
        {
            _settling = false;
            _settleTimer = 0f;
            _scalesGroup.localRotation = Quaternion.identity;
            Host.Back();
        }
    }
}
