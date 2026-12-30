using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace IMS.View
{
    /// <summary>
    /// Language rail screen (language): Phone language + 15 supported languages in their own fonts.
    /// Chosen tag renders gold (wax_tag_back). Tapping sets choice live and stays open.
    /// </summary>
    public sealed class LanguageScreen : UiScreen
    {
        private sealed class TagEntry
        {
            public string Choice;
            public UiButton Button;
            public Text Label;
        }

        private readonly bool _painted;
        private readonly List<TagEntry> _entries = new List<TagEntry>(16);
        private readonly List<UiButton> _allButtons = new List<UiButton>(16);
        private readonly Dictionary<string, UiButton> _buttonsByCode = new Dictionary<string, UiButton>(StringComparer.Ordinal);
        private Sprite _waxFront;
        private Sprite _waxBack;
        private Sprite _waxFrontShadow;
        private Sprite _waxBackShadow;

        public UiButton BackButton { get; private set; }
        public UiButton PhoneLanguageButton { get; private set; }
        public IReadOnlyList<UiButton> AllTagButtons { get { return _allButtons; } }

        public UiButton GetLanguageButton(string code)
        {
            UiButton b;
            return !string.IsNullOrEmpty(code) && _buttonsByCode.TryGetValue(code, out b) ? b : null;
        }

        public LanguageScreen(UiKit kit, IUiHost host, RectTransform parent) : base(kit, host)
        {
            _painted = PaintedLook.PaintedInterface;
            Root = Kit.Screen("LanguageScreen", parent, _painted ? "fort_header" : null, new Color32(0x2E, 0x40, 0x42, 0xFF));
            if (!_painted) AddOptionalClothBg(Root);

            if (_painted)
            {
                _waxFront = PaintedUi.Sprite("pill_dark");
                _waxBack = PaintedUi.Sprite("pill_gold");

                RectTransform topP = Kit.Block("Top", Root, UiEdge.Top);
                BackButton = Kit.PartButton(topP, "btn_back", 12f, 12f, 44f, 44f, () => Host.Back(), Shade.Hud);
                Kit.PaintedImg(topP, "TitlePill", "pill_dark", 68f, 12f, 224f, 44f);
                Kit.PaintedImg(topP, "GlobeIcon", "ic_globe", 80f, 22f, 24f, 24f, preserveAspect: true);
                Kit.Label(topP, "language.title", 110f, 14f, 168f, 40f, 19f, title: true, colour: PaintedUi.InkLight, align: TextAnchor.MiddleCenter, wrap: true);

                RectTransform middleP = Kit.Block("Middle", Root, UiEdge.Middle);
                Kit.PaintedImg(middleP, "LanguageCard", "card", 12f, 108f, 336f, 520f);

                AddTag(middleP, 0, Localization.FollowPhone, "language.phone", null, small: true);
                IReadOnlyList<LanguageOption> langsP = Localization.Languages;
                for (int i = 0; i < langsP.Count; i++)
                {
                    LanguageOption opt = langsP[i];
                    bool small = opt.Code == "pt-BR" || opt.Code == "id";
                    AddTag(middleP, i + 1, opt.Code, null, opt.NativeName, small: small);
                }
                return;
            }

            _waxFront = UiKit.Sprite("wax_tag_front");
            _waxBack = UiKit.Sprite("wax_tag_back");
            _waxFrontShadow = UiKit.Sprite("wax_tag_front_s");
            _waxBackShadow = UiKit.Sprite("wax_tag_back_s");

            RectTransform top = Kit.Block("Top", Root, UiEdge.Top);
            BackButton = Kit.PartButton(top, "btn_back", 16f, 16f, 48f, 48f, () => Host.Back(), Shade.Hud);

            RectTransform middle = Kit.Block("Middle", Root, UiEdge.Middle);
            Kit.Img(middle, "container_seal_rail", 2f, 84f, 356f, 622f, Shade.Pop, contain: false);
            string[] pennants = { "pennant_ember", "pennant_grove", "pennant_frost" };
            for (int i = 0; i < pennants.Length; i++)
            {
                Kit.Img(middle, pennants[i], 74f + 82f * i, 692f, 48f, 70f, Shade.Soft, contain: true);
            }

            // Title sheet header (60, 132, 240, 46)
            Sprite speech = Resources.Load<Sprite>("UI/icon_speech");
            if (speech == null) speech = Resources.Load<Sprite>("UI/bit_speech");
            if (speech != null)
            {
                RectTransform sRt = Kit.Box("SpeechIcon", middle, 96f, 140f, 30f, 30f);
                var sImg = sRt.gameObject.AddComponent<Image>();
                sImg.sprite = speech;
                sImg.preserveAspect = true;
                sImg.raycastTarget = false;
                Kit.Label(middle, "language.title", 132f, 132f, 148f, 46f, 21f, title: true, colour: Ink.Dark, align: TextAnchor.MiddleLeft, wrap: false);
            }
            else
            {
                Kit.Label(middle, "language.title", 60f, 132f, 240f, 46f, 21f, title: true, colour: Ink.Dark, align: TextAnchor.MiddleCenter, wrap: false);
            }

            // Index 0: "Phone language" (follows active language font)
            AddTag(middle, 0, Localization.FollowPhone, "language.phone", null, small: true);

            // Indices 1..15: 15 supported languages, each in its own font
            IReadOnlyList<LanguageOption> langs = Localization.Languages;
            for (int i = 0; i < langs.Count; i++)
            {
                LanguageOption opt = langs[i];
                bool small = opt.Code == "pt-BR" || opt.Code == "id";
                AddTag(middle, i + 1, opt.Code, null, opt.NativeName, small: small);
            }
        }

        private void AddTag(RectTransform parent, int index, string choice, string key, string literalText, bool small)
        {
            int col = index % 2;
            int row = index / 2;
            float tx = col == 0 ? 23f : 185f;
            float ty = (_painted ? 128f : 196f) + row * 60f;
            const float tw = 152f;
            const float th = 50f;

            UiButton btn = Kit.PartButton(parent, "wax_tag_front", tx, ty, tw, th, () => OnSelectLanguage(choice), Shade.Soft);
            Text label = _painted
                ? Kit.Label(btn.Content, key, 8f, 4f, tw - 16f, th - 8f, small ? 12f : 13.5f, title: true, colour: PaintedUi.InkLight, align: TextAnchor.MiddleCenter, wrap: true)
                : Kit.Label(btn.Content, key, 10f, 10f, tw - 20f, 37f, small ? 11.5f : 12.5f, title: false, colour: Ink.Linen, align: TextAnchor.MiddleCenter, wrap: false);

            if (key == null)
            {
                label.text = literalText;
                Kit.UseLanguageFont(label, choice);
            }

            btn.Label = label;
            btn.LabelRest = Ink.Linen;

            _entries.Add(new TagEntry
            {
                Choice = choice,
                Button = btn,
                Label = label
            });
            _allButtons.Add(btn);
            if (index == 0)
            {
                PhoneLanguageButton = btn;
            }
            else
            {
                _buttonsByCode[choice] = btn;
            }
        }

        public override void Refresh(string arg = null)
        {
            if (_painted)
            {
                int lvl = Host.Session != null && Host.Session.CurrentNode != null ? Host.Session.CurrentNode.Level : 1;
                UiKit.SetScreenFieldLevel(Root, lvl);
            }
            bool following = Kit.Loc.IsFollowingPhone;
            string currentChoice = Kit.Loc.Choice;

            for (int i = 0; i < _entries.Count; i++)
            {
                TagEntry e = _entries[i];
                bool chosen = i == 0
                    ? following
                    : (!following && string.Equals(currentChoice, e.Choice, StringComparison.Ordinal));

                Sprite sp = chosen ? _waxBack : _waxFront;
                Sprite sh = chosen ? _waxBackShadow : _waxFrontShadow;
                Color col = chosen ? (_painted ? (Color)PaintedUi.InkDark : Ink.Dark) : (_painted ? (Color)PaintedUi.InkLight : Ink.Linen);

                e.Button.Rest = sp;
                e.Button.Art.sprite = sp;
                if (_painted && sp != null && sp.border.sqrMagnitude > 0.01f)
                {
                    e.Button.Art.type = Image.Type.Sliced;
                }
                if (e.Button.Shadow != null)
                {
                    e.Button.Shadow.sprite = sh;
                }
                e.Button.LabelRest = col;
                e.Label.color = col;
            }
        }

        private void OnSelectLanguage(string choice)
        {
            Kit.Loc.SetChoice(choice);
            Host.Save();
            Refresh();
        }

        private static void AddOptionalClothBg(RectTransform root)
        {
            Sprite cloth = Resources.Load<Sprite>("UI/scene_cloth");
            if (cloth == null) return;
            RectTransform b = UiKit.Rect("Background", root);
            b.anchorMin = b.anchorMax = b.pivot = new Vector2(0.5f, 0.5f);
            var img = b.gameObject.AddComponent<Image>();
            img.sprite = cloth;
            img.raycastTarget = false;
            var fit = b.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = cloth.rect.width / cloth.rect.height;
            b.SetAsFirstSibling();
        }
    }
}
