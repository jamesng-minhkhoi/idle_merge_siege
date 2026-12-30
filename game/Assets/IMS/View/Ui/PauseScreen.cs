using System;
using UnityEngine;

namespace IMS.View
{
    /// <summary>
    /// Pause popup (pause): sand timer container, Resume plate, quiet Leave battle tag, Settings tag.
    /// </summary>
    public sealed class PauseScreen : UiScreen
    {
        public Action Resume;

        public UiButton ResumeButton { get; private set; }
        public UiButton LeaveButton { get; private set; }
        public UiButton SettingsButton { get; private set; }

        public PauseScreen(UiKit kit, IUiHost host, RectTransform parent) : base(kit, host)
        {
            Root = Kit.Screen("PauseScreen", parent, null, Ink.Veil);

            RectTransform top = Kit.Block("Top", Root, UiEdge.Top);
            SettingsButton = Kit.Tag(top, "settings.title", 198f, 16f, 148f, 44f, () => Host.Open(UiPage.Settings), 13f);

            RectTransform middle = Kit.Block("Middle", Root, UiEdge.Middle);
            Kit.Img(middle, "container_sand_timer", 60f, 250f, 240f, 190f, Shade.Pop, contain: false);
            Kit.Label(middle, "pause.title", 90f, 376f, 180f, 44f, 23f, title: true, colour: Ink.Dark, align: TextAnchor.MiddleCenter, wrap: false);

            RectTransform bottom = Kit.Block("Bottom", Root, UiEdge.Bottom);
            ResumeButton = Kit.Main(bottom, "pause.resume", 60f, 588f, 240f, 64f, () =>
            {
                if (Resume != null) Resume.Invoke();
                else Host.Back();
            });
            LeaveButton = Kit.Tag(bottom, "leave.action", 72f, 666f, 216f, 48f, () => Host.Open(UiPage.Leave), 15f);
            Sprite quiet = Resources.Load<Sprite>("UI/btn_tag_linen_quiet");
            if (quiet != null)
            {
                LeaveButton.Rest = quiet;
                LeaveButton.Art.sprite = quiet;
            }
            if (LeaveButton.Label != null)
            {
                LeaveButton.Label.color = new Color32(0x3B, 0x48, 0x49, 0xFF);
                LeaveButton.LabelRest = LeaveButton.Label.color;
            }
        }

        public override void Refresh(string arg = null)
        {
        }
    }
}
