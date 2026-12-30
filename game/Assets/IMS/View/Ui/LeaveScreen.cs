using System;
using UnityEngine;
using UnityEngine.UI;

namespace IMS.View
{
    /// <summary>
    /// Leave-battle confirmation popup (leave_run): folded marching order dispatch,
    /// walking-away ink diagram bit, Stay plate, quiet Leave battle tag.
    /// </summary>
    public sealed class LeaveScreen : UiScreen
    {
        public Action Leave;

        public UiButton StayButton { get; private set; }
        public UiButton LeaveButton { get; private set; }

        public LeaveScreen(UiKit kit, IUiHost host, RectTransform parent) : base(kit, host)
        {
            bool painted = PaintedLook.PaintedInterface;
            Root = Kit.Screen("LeaveScreen", parent, null, new Color32(26, 32, 32, 148));

            if (painted)
            {
                RectTransform midP = Kit.Block("Middle", Root, UiEdge.Middle);
                Kit.PaintedImg(midP, "LeaveCard", "card", 22f, 228f, 316f, 220f);
                Kit.PaintedImg(midP, "LeaveIcon", "ic_leave", 148f, 248f, 64f, 64f, preserveAspect: true);

                Kit.PaintedImg(midP, "MsgPlate", "plate_scout", 38f, 324f, 284f, 104f);
                Kit.Label(midP, "leave.line1", 50f, 334f, 260f, 42f, 16f, title: true, colour: PaintedUi.InkDark, align: TextAnchor.MiddleCenter, wrap: true);
                Kit.Label(midP, "leave.line2", 50f, 378f, 260f, 40f, 14f, title: false, colour: PaintedUi.Tray, align: TextAnchor.MiddleCenter, wrap: true);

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
                StayButton = Kit.Main(botP, "leave.stay", 60f, 642f, 240f, 56f, () => Host.Back());
                LeaveButton = Kit.Tag(botP, "leave.action", 72f, 710f, 216f, 48f, () => Leave?.Invoke(), 14f);
                return;
            }

            RectTransform middle = Kit.Block("Middle", Root, UiEdge.Middle);
            Kit.Img(middle, "container_marching_order", 4f, 176f, 352f, 296f, Shade.Pop, contain: false);

            // Hand-drawn brown ink illustration (fort crossed out, 3 troops walking away, star/coin ticks)
            Image diagram = Kit.Img(middle, "bit_leave_diagram", 42f, 204f, 216f, 112f, Shade.None, contain: true);
            diagram.enabled = diagram.sprite != null;

            Kit.Label(middle, "leave.line1", 36f, 374f, 288f, 22f, 15.5f, title: false, colour: Ink.Dark, align: TextAnchor.MiddleCenter, wrap: true);
            Kit.Label(middle, "leave.line2", 36f, 398f, 288f, 22f, 14.5f, title: false, colour: Ink.Dark, align: TextAnchor.MiddleCenter, wrap: true);

            RectTransform bottom = Kit.Block("Bottom", Root, UiEdge.Bottom);
            StayButton = Kit.Main(bottom, "leave.stay", 60f, 588f, 240f, 64f, () => Host.Back());
            LeaveButton = Kit.Tag(bottom, "leave.action", 72f, 666f, 216f, 48f, () => Leave?.Invoke(), 15f);
            ApplyQuietStyle(LeaveButton);
        }

        public override void Refresh(string arg = null)
        {
        }

        private static void ApplyQuietStyle(UiButton button)
        {
            Sprite quiet = Resources.Load<Sprite>("UI/btn_tag_linen_quiet");
            if (quiet != null)
            {
                button.Rest = quiet;
                button.Art.sprite = quiet;
            }
            if (button.Label != null)
            {
                button.Label.color = new Color32(0x3B, 0x48, 0x49, 0xFF);
                button.LabelRest = button.Label.color;
            }
        }
    }
}
