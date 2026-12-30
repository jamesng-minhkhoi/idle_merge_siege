using System;
using IMS.App;
using IMS.Domain;
using UnityEngine;
using UnityEngine.UI;

namespace IMS.View
{
    public sealed class IdleClaimScreen : UiScreen
    {
        private const float EnterSeconds = 0.26f;

        private readonly bool _painted;
        private readonly RectTransform _claimCard;
        private readonly RectTransform _purseBox;
        private readonly Image _purseArt;
        private readonly Text _fullText;
        private readonly RectTransform _titleRect;
        private readonly RectTransform _amountPillRect;
        private readonly RectTransform _amountRowRect;
        private readonly Text _amountText;
        private float _enterTimer;

        public UiButton CollectButton { get; }

        public IdleClaimScreen(UiKit kit, IUiHost host, RectTransform parent) : base(kit, host)
        {
            _painted = PaintedLook.PaintedInterface;
            Root = Kit.Screen("IdleClaimScreen", parent, _painted ? "fort_header" : null, new Color32(0x6B, 0x55, 0x3A, 0xFF));

            if (_painted)
            {
                RectTransform midP = Kit.Block("Bg", Root, UiEdge.Middle);
                Image claimCardImg = Kit.PaintedImg(midP, "ClaimCard", "card", 26f, 224f, 308f, 256f);
                _claimCard = (RectTransform)claimCardImg.transform.parent;

                _fullText = Kit.Label(midP, "idle.full", 44f, 224f, 272f, 28f, 14f, true, PaintedUi.Green, TextAnchor.MiddleCenter, true);
                _fullText.gameObject.SetActive(false);

                _purseArt = Kit.PaintedImg(midP, "CoinsPile", "ic_coins_pile", 120f, 244f, 120f, 120f, preserveAspect: true);
                _purseBox = (RectTransform)_purseArt.transform.parent;

                Text titleLbl = Kit.Label(midP, "idle.title", 42f, 368f, 276f, 40f, 17f, true, PaintedUi.InkDark, TextAnchor.MiddleCenter, true);
                _titleRect = titleLbl.rectTransform;

                // Keep AmountPill as a sibling BEHIND HorizontalLayoutGroup so layout never squishes it.
                Image amtPillImg = Kit.PaintedImg(midP, "AmountPill", "pill_dark", 76f, 414f, 208f, 46f);
                _amountPillRect = (RectTransform)amtPillImg.transform.parent;

                RectTransform coinRowP = Kit.Box("AmountRow", midP, 76f, 414f, 208f, 46f);
                _amountRowRect = coinRowP;
                var hlgP = coinRowP.gameObject.AddComponent<HorizontalLayoutGroup>();
                hlgP.childAlignment = TextAnchor.MiddleCenter;
                hlgP.spacing = 8f;
                hlgP.childControlWidth = true;
                hlgP.childControlHeight = true;
                hlgP.childForceExpandWidth = false;
                hlgP.childForceExpandHeight = false;

                RectTransform chP = UiKit.Rect("Coin", coinRowP);
                var cleP = chP.gameObject.AddComponent<LayoutElement>();
                cleP.preferredWidth = 26f;
                cleP.preferredHeight = 26f;
                var cimgP = chP.gameObject.AddComponent<Image>();
                cimgP.sprite = PaintedUi.Sprite("ic_coin");
                cimgP.preserveAspect = true;
                cimgP.raycastTarget = false;

                _amountText = Kit.Label(coinRowP, null, 0f, 0f, 90f, 34f, 24f, true, PaintedUi.InkLight, TextAnchor.MiddleCenter, false);
                _amountText.gameObject.AddComponent<LayoutElement>().preferredWidth = -1f;

                RectTransform trayBg = UiKit.Rect("BottomPanel", Root);
                trayBg.anchorMin = new Vector2(0f, 0f);
                trayBg.anchorMax = new Vector2(1f, 0f);
                trayBg.pivot = new Vector2(0.5f, 0f);
                trayBg.sizeDelta = new Vector2(0f, 118f);
                trayBg.anchoredPosition = Vector2.zero;
                var trayImg = trayBg.gameObject.AddComponent<Image>();
                PaintedUi.ApplySliced(trayImg, "tray");
                trayImg.raycastTarget = true;

                RectTransform botP = Kit.Block("Bottom", Root, UiEdge.Bottom);
                CollectButton = Kit.Main(botP, "idle.claim", 60f, 692f, 240f, 58f, OnCollectPressed);
                return;
            }

            RectTransform bgBlock = Kit.Block("Bg", Root, UiEdge.Middle);
            Kit.Tent(bgBlock);

            // Contact shadow and purse standing on the table.
            Image shadowImg = Kit.Img(bgBlock, "bit_contact_shadow", 30f, 460f, 300f, 32f, Shade.None, false);
            shadowImg.enabled = shadowImg.sprite != null;
            _purseArt = Kit.Img(bgBlock, "container_purse_4", 6f, 258f, 256f, 256f, Shade.Hud, true);
            _purseBox = (RectTransform)_purseArt.transform.parent;

            Kit.Img(bgBlock, "fort_gate_captured", 228f, 384f, 116f, 102f, Shade.Soft, true); // the forts that pay

            _fullText = Kit.Label(bgBlock, "idle.full", 36f, 188f, 288f, 32f, 16f, true, Ink.Linen, TextAnchor.MiddleCenter, false);
            _fullText.gameObject.SetActive(false);

            // Linen slip with income title and coin amount.
            Kit.Img(bgBlock, "btn_tag_linen", 24f, 522f, 312f, 94f, Shade.Hud);
            Kit.Label(bgBlock, "idle.title", 117f, 536f, 185f, 30f, 14.5f, false, Ink.Dark, TextAnchor.MiddleCenter, true);

            RectTransform coinRow = Kit.Box("AmountRow", bgBlock, 117f, 564f, 185f, 34f);
            var hlg = coinRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.spacing = 8f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            RectTransform ch = UiKit.Rect("Coin", coinRow);
            var cle = ch.gameObject.AddComponent<LayoutElement>();
            cle.preferredWidth = 26f;
            cle.preferredHeight = 26f;
            var cimg = ch.gameObject.AddComponent<Image>();
            cimg.sprite = UiKit.Sprite("icon_coin");
            cimg.preserveAspect = true;
            cimg.raycastTarget = false;

            _amountText = Kit.Label(coinRow, null, 0f, 0f, 80f, 32f, 23f, true, Ink.Dark, TextAnchor.MiddleCenter, false);
            _amountText.gameObject.AddComponent<LayoutElement>().preferredWidth = -1f;

            // Main action.
            RectTransform bot = Kit.Block("Bottom", Root, UiEdge.Bottom);
            CollectButton = Kit.Main(bot, "idle.claim", 60f, 636f, 240f, 64f, OnCollectPressed);
        }

        public override void Show(bool on)
        {
            base.Show(on);
            if (on)
            {
                _enterTimer = Host.ReducedMotion ? EnterSeconds : 0f;
                _purseBox.localScale = Host.ReducedMotion ? Vector3.one : new Vector3(0.94f, 0.94f, 1f);
            }
        }

        public override void Refresh(string arg = null)
        {
            GameSession session = Host.Session;
            if (session == null) return;

            bool hitCap;
            int preview = Preview(session, Rate(session), out hitCap);
            if (_painted)
            {
                int lvl = session.CurrentNode != null ? session.CurrentNode.Level : 1;
                UiKit.SetScreenFieldLevel(Root, lvl);
                float cardTop = hitCap ? 210f : 226f;
                float coinsTop = hitCap ? 256f : 244f;
                float titleTop = coinsTop + 124f;
                float amtTop = titleTop + 44f;
                float cardH = (amtTop + 46f + 20f) - cardTop;
                if (_claimCard != null) UiKit.Place(_claimCard, 26f, cardTop, 308f, cardH);
                if (_fullText != null) UiKit.Place(_fullText.rectTransform, 44f, cardTop + 16f, 272f, 26f);
                if (_purseBox != null) UiKit.Place(_purseBox, 120f, coinsTop, 120f, 120f);
                if (_titleRect != null) UiKit.Place(_titleRect, 42f, titleTop, 276f, 40f);
                if (_amountPillRect != null) UiKit.Place(_amountPillRect, 76f, amtTop, 208f, 46f);
                if (_amountRowRect != null) UiKit.Place(_amountRowRect, 76f, amtTop, 208f, 46f);
            }
            else
            {
                Kit.SetPart(_purseArt, MapScreen.PickPursePart(session));
            }
            _fullText.gameObject.SetActive(hitCap);
            _amountText.text = Kit.Loc.FormatNumber(preview);
        }

        internal static int Rate(GameSession session)
        {
            int chapters = session.Progress.GetChaptersCompleted(session.Catalog);
            return IdleIncome.GetRatePerHour(chapters, session.Catalog.Economy);
        }

        internal static int Preview(GameSession session, int rate, out bool hitCap)
        {
            long now = session.Clock.UtcNowSeconds;
            bool rolledBack = now < session.Progress.LastKnownUtc;
            long cap = IdleIncome.GetCapSeconds(session.Catalog.Economy);
            long rawElapsed = session.Progress.LastClaimUtc > 0L ? (now - session.Progress.LastClaimUtc) : 0L;
            if (rawElapsed < 0L) rawElapsed = 0L;
            hitCap = !rolledBack && cap > 0L && rawElapsed >= cap;
            long clampedElapsed = hitCap ? cap : rawElapsed;

            return rolledBack ? 0 : (int)(((long)rate * clampedElapsed) / 3600L);
        }

        public override void Tick(float dt)
        {
            if (_enterTimer >= EnterSeconds) return;
            if (Host.ReducedMotion)
            {
                _enterTimer = EnterSeconds;
                _purseBox.localScale = Vector3.one;
                return;
            }
            _enterTimer = Mathf.Min(EnterSeconds, _enterTimer + dt);
            float p = _enterTimer / EnterSeconds;
            float ease = 1f - (1f - p) * (1f - p);
            float s = Mathf.Lerp(0.94f, 1f, ease);
            _purseBox.localScale = new Vector3(s, s, 1f);
        }

        private void OnCollectPressed()
        {
            GameSession session = Host.Session;
            if (session != null)
            {
                IdleClaimResult res = session.ClaimIdleIncome();
                if (!res.ClockRolledBack && res.CoinsPaid > 0)
                {
                    AudioService.Instance?.PlaySfx(SfxCue.S07_Coins);
                }
                Host.Save();
            }
            Host.Back();
            Host.Refresh();
        }
    }
}
