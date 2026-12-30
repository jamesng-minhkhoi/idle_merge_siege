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
            Root = Kit.Screen("LeaveScreen", parent, null, new Color32(26, 32, 32, 148));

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
