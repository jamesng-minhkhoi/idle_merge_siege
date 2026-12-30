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

        public UiButton ShowMeButton { get; private set; }
        public UiButton BackButton { get; private set; }

        public HelpOfferScreen(UiKit kit, IUiHost host, RectTransform parent) : base(kit, host)
        {
            Root = Kit.Screen("HelpOfferScreen", parent, null, Ink.Veil);

            RectTransform middle = Kit.Block("Middle", Root, UiEdge.Middle);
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
        }
    }
}
