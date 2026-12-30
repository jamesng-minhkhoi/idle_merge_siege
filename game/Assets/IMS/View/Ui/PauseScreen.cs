using System;
using UnityEngine;
using UnityEngine.UI;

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
            bool painted = PaintedLook.PaintedInterface;
            Root = Kit.Screen("PauseScreen", parent, null, Ink.Veil);

            if (painted)
            {
                RectTransform topP = Kit.Block("Top", Root, UiEdge.Top);
                SettingsButton = Kit.PaintedButton(topP, "btn_settings", "btn_settings", null, 304f, 12f, 44f, 44f, () => Host.Open(UiPage.Settings));

                RectTransform middleP = Kit.Block("Middle", Root, UiEdge.Middle);
                Kit.PaintedImg(middleP, "PauseCard", "card", 48f, 266f, 264f, 166f);
                Kit.PaintedImg(middleP, "Hourglass", "ic_hourglass", 148f, 286f, 64f, 64f, preserveAspect: true);
                Kit.PaintedImg(middleP, "TitlePill", "pill_dark", 72f, 364f, 216f, 48f);
                Kit.Label(middleP, "pause.title", 84f, 366f, 192f, 44f, 22f, title: true, colour: PaintedUi.InkLight, align: TextAnchor.MiddleCenter, wrap: true);

                RectTransform trayBg = UiKit.Rect("BottomPanel", Root);
                trayBg.anchorMin = new Vector2(0f, 0f);
                trayBg.anchorMax = new Vector2(1f, 0f);
                trayBg.pivot = new Vector2(0.5f, 0f);
                trayBg.sizeDelta = new Vector2(0f, 156f);
                trayBg.anchoredPosition = Vector2.zero;
                var trayImg = trayBg.gameObject.AddComponent<Image>();
                PaintedUi.ApplySliced(trayImg, "tray");
                trayImg.raycastTarget = true;

                RectTransform bottomP = Kit.Block("Bottom", Root, UiEdge.Bottom);
                ResumeButton = Kit.Main(bottomP, "pause.resume", 60f, 642f, 240f, 56f, () =>
                {
                    if (Resume != null) Resume.Invoke();
                    else Host.Back();
                });
                LeaveButton = Kit.Tag(bottomP, "leave.action", 72f, 710f, 216f, 48f, () => Host.Open(UiPage.Leave), 14f);
                return;
            }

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
