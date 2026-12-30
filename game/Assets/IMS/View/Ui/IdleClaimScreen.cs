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

        private readonly RectTransform _purseBox;
        private readonly Image _purseArt;
        private readonly Text _fullText;
        private readonly Text _amountText;
        private float _enterTimer;

        public UiButton CollectButton { get; }

        public IdleClaimScreen(UiKit kit, IUiHost host, RectTransform parent) : base(kit, host)
        {
            Root = Kit.Screen("IdleClaimScreen", parent, null, new Color32(0x6B, 0x55, 0x3A, 0xFF));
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
            Kit.SetPart(_purseArt, MapScreen.PickPursePart(session));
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
