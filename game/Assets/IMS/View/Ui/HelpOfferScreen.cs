using System;
using UnityEngine;
using UnityEngine.UI;

namespace IMS.View
{
    /// <summary>
    /// Help offer popup (help_offer): Nia's walnut-framed chalk slate showing
    /// the merge chalk diagram, Show me plate, and Back tag.
    /// </summary>
    public sealed class HelpOfferScreen : UiScreen
    {
        public Action ShowMe;
        private readonly RectTransform _confirmation;
        private readonly RectTransform _diagram;

        public UiButton ShowMeButton { get; private set; }
        public UiButton BackButton { get; private set; }

        public HelpOfferScreen(UiKit kit, IUiHost host, RectTransform parent) : base(kit, host)
        {
            bool painted = PaintedLook.PaintedInterface;
            Root = Kit.Screen("HelpOfferScreen", parent, null, Ink.Veil);

            _confirmation = Kit.Block("ConfirmDraft", Root, UiEdge.Middle);
            Kit.PaintedImg(_confirmation, "Paper", "card", 22f, 224f, 316f, 236f);
            Kit.Label(_confirmation, "help.show", 46f, 248f, 268f, 40f, 21f, true, PaintedUi.InkDark);
            Kit.Label(_confirmation, "help.reset", 48f, 298f, 264f, 130f, 16f, false, PaintedUi.InkDark, TextAnchor.MiddleCenter, true);
            _diagram = Kit.Block("Middle", Root, UiEdge.Middle);
            if (painted)
            {
                RectTransform midP = _diagram;
                Kit.PaintedImg(midP, "HelpCard", "card", 22f, 168f, 316f, 316f);

                Kit.PaintedImg(midP, "TitlePill", "pill_dark", 52f, 184f, 256f, 42f);
                Kit.Label(midP, "help.title", 64f, 186f, 232f, 38f, 20f, title: true, colour: PaintedUi.InkLight, align: TextAnchor.MiddleCenter, wrap: true);

                // Painted merge mini-diagram using unit portraits.
                Kit.PaintedImg(midP, "DiagramPlate", "plate_scout", 38f, 238f, 284f, 140f);
                Sprite uSpr = PaintedUi.UnitPortraitSprite("E01");
                RectTransform p1 = Kit.Box("UnitA", midP, 50f, 268f, 66f, 80f);
                var p1Img = p1.gameObject.AddComponent<Image>();
                p1Img.sprite = uSpr;
                p1Img.preserveAspect = true;
                p1Img.raycastTarget = false;

                Kit.PaintedImg(midP, "Plus", "ic_plus", 118f, 296f, 20f, 20f, preserveAspect: true);

                RectTransform p2 = Kit.Box("UnitB", midP, 138f, 268f, 66f, 80f);
                var p2Img = p2.gameObject.AddComponent<Image>();
                p2Img.sprite = uSpr;
                p2Img.preserveAspect = true;
                p2Img.raycastTarget = false;

                Image arrowImg = Kit.PaintedImg(midP, "Arrow", "ic_arrow_right", 205f, 294f, 24f, 24f, preserveAspect: true);
                arrowImg.color = PaintedUi.InkDark;

                RectTransform p3 = Kit.Box("UnitMerged", midP, 228f, 250f, 84f, 102f);
                var p3Img = p3.gameObject.AddComponent<Image>();
                p3Img.sprite = uSpr;
                p3Img.preserveAspect = true;
                p3Img.raycastTarget = false;
                Kit.PaintedImg(midP, "Star1", "ic_star", 252f, 352f, 18f, 18f, preserveAspect: true);
                Kit.PaintedImg(midP, "Star2", "ic_star", 272f, 352f, 18f, 18f, preserveAspect: true);

                Kit.Label(midP, "tutorial.merge", 42f, 390f, 276f, 44f, 14f, title: true, colour: PaintedUi.InkDark, align: TextAnchor.MiddleCenter, wrap: true);
                Kit.PaintedImg(midP, "NoCostPill", "btn_green", 64f, 438f, 232f, 32f);
                Kit.Label(midP, "help.no_cost", 74f, 440f, 212f, 28f, 13f, title: true, colour: PaintedUi.InkLight, align: TextAnchor.MiddleCenter, wrap: true);

                RectTransform trayBg = UiKit.Rect("BottomPanel", Root);
                trayBg.anchorMin = new Vector2(0f, 0f);
                trayBg.anchorMax = new Vector2(1f, 0f);
                trayBg.pivot = new Vector2(0.5f, 0f);
                trayBg.sizeDelta = new Vector2(0f, 156f);
                trayBg.anchoredPosition = Vector2.zero;
                var trayImg = trayBg.gameObject.AddComponent<Image>();
                PaintedUi.ApplySliced(trayImg, "tray");
                trayImg.raycastTarget = true;

                RectTransform botP = Kit.Block("Bottom", Root, UiEdge.Bottom);
                ShowMeButton = Kit.Main(botP, "help.show", 60f, 642f, 240f, 56f, () => ShowMe?.Invoke());
                BackButton = Kit.Tag(botP, "common.back", 104f, 710f, 152f, 48f, () => Host.Back(), 13.5f);
                return;
            }

            RectTransform middle = _diagram;
            Kit.Img(middle, "container_chalk_slate", 18f, 112f, 324f, 376f, Shade.Pop, contain: false);

            Kit.Label(middle, "help.title", 48f, 168f, 264f, 30f, 22f, title: true, colour: new Color32(0xF2, 0xEB, 0xDA, 0xFF), align: TextAnchor.MiddleCenter, wrap: false);

            // Chalk diagram (two Flame Knights -> dashed target ring => bigger crowned knight)
            Image chalk = Kit.Img(middle, "bit_help_chalk", 48f, 184f, 264f, 176f, Shade.None, contain: true);
            chalk.enabled = chalk.sprite != null;

            Kit.Label(middle, "tutorial.merge", 48f, 366f, 264f, 26f, 14.5f, title: false, colour: new Color32(0xF2, 0xEB, 0xDA, 0xFF), align: TextAnchor.MiddleCenter, wrap: true);
            Kit.Label(middle, "help.no_cost", 48f, 392f, 264f, 24f, 13.5f, title: false, colour: new Color32(0xE8, 0xC3, 0x67, 0xFF), align: TextAnchor.MiddleCenter, wrap: true);

            RectTransform bottom = Kit.Block("Bottom", Root, UiEdge.Bottom);
            ShowMeButton = Kit.Main(bottom, "help.show", 60f, 620f, 240f, 64f, () => ShowMe?.Invoke());
            BackButton = Kit.Tag(bottom, "common.back", 116f, 698f, 128f, 48f, () => Host.Back(), 13f);
        }

        public override void Refresh(string arg = null)
        {
            bool draft = arg == "draft";
            _diagram.gameObject.SetActive(!draft);
            _confirmation.gameObject.SetActive(draft);
            Kit.SetKey(ShowMeButton.Label, draft ? "help.apply" : "help.show");
        }
    }
}
