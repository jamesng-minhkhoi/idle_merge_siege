using UnityEngine;
using UnityEngine.UI;

namespace IMS.View
{
    public static class GreyPalette
    {
        public static readonly Color Bg = new Color(0.84f, 0.84f, 0.84f, 1f);
        public static readonly Color Panel = new Color(0.90f, 0.90f, 0.90f, 0.96f);
        public static readonly Color PanelDark = new Color(0.76f, 0.76f, 0.76f, 0.96f);
        public static readonly Color Button = new Color(0.80f, 0.80f, 0.80f, 1f);
        public static readonly Color ButtonPrimary = new Color(0.32f, 0.32f, 0.32f, 1f);
        public static readonly Color ButtonDisabled = new Color(0.68f, 0.68f, 0.68f, 0.75f);
        public static readonly Color Border = new Color(0.22f, 0.22f, 0.22f, 1f);
        public static readonly Color TextDark = new Color(0.10f, 0.10f, 0.10f, 1f);
        public static readonly Color TextMuted = new Color(0.32f, 0.32f, 0.32f, 1f);
        public static readonly Color TextLight = new Color(0.96f, 0.96f, 0.96f, 1f);
        public static readonly Color OverlayDim = new Color(0.12f, 0.12f, 0.12f, 0.62f);
        public static readonly Color LabelBg = new Color(0.95f, 0.95f, 0.95f, 0.88f);
        public static readonly Color LabelBgEnemy = new Color(0.22f, 0.22f, 0.22f, 0.88f);
        public static readonly Color BarBg = new Color(0.60f, 0.60f, 0.60f, 1f);
        public static readonly Color BarFill = new Color(0.22f, 0.22f, 0.22f, 1f);
    }

    public static class GreyUiFactory
    {
        private static Font _defaultFont;

        public static Font DefaultFont
        {
            get
            {
                if (_defaultFont == null)
                {
                    _defaultFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                    if (_defaultFont == null)
                    {
                        _defaultFont = Font.CreateDynamicFontFromOSFont(
                            new string[] { "Arial", "Helvetica", "Liberation Sans", "Roboto" }, 16);
                    }
                }
                return _defaultFont;
            }
        }

        public static RectTransform CreateRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static RectTransform CreateStretchPanel(string name, Transform parent, Color color, bool raycastTarget = true)
        {
            RectTransform rt = CreateRect(name, parent);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            Image img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = raycastTarget;
            return rt;
        }

        public static Image CreateBox(string name, Transform parent, Color color, bool withBorder = true, bool raycastTarget = false)
        {
            RectTransform rt = CreateRect(name, parent);
            Image img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = raycastTarget;
            if (withBorder)
            {
                Outline outline = rt.gameObject.AddComponent<Outline>();
                outline.effectColor = GreyPalette.Border;
                outline.effectDistance = new Vector2(1f, -1f);
            }
            return img;
        }

        public static Text CreateText(
            string name,
            Transform parent,
            string content,
            int fontSize,
            TextAnchor alignment = TextAnchor.MiddleCenter,
            Color? color = null,
            FontStyle style = FontStyle.Normal)
        {
            RectTransform rt = CreateRect(name, parent);
            rt.sizeDelta = new Vector2(100f, fontSize + 6f);
            Text txt = rt.gameObject.AddComponent<Text>();
            txt.font = DefaultFont;
            txt.text = content ?? string.Empty;
            txt.fontSize = fontSize;
            txt.alignment = alignment;
            txt.color = color ?? GreyPalette.TextDark;
            txt.fontStyle = style;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.raycastTarget = false;
            return txt;
        }

        public static Button CreateButton(
            string name,
            Transform parent,
            string label,
            out Text labelText,
            bool primary = false,
            float minHeight = 48f,
            float minWidth = 48f,
            int fontSize = 13)
        {
            Image img = CreateBox(name, parent, primary ? GreyPalette.ButtonPrimary : GreyPalette.Button, true, true);
            img.rectTransform.sizeDelta = new Vector2(minWidth, minHeight);
            Button btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;

            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(0.92f, 0.92f, 0.92f, 1f);
            cb.pressedColor = new Color(0.70f, 0.70f, 0.70f, 1f);
            cb.selectedColor = Color.white;
            cb.disabledColor = new Color(0.75f, 0.75f, 0.75f, 0.65f);
            cb.colorMultiplier = 1f;
            cb.fadeDuration = 0.08f;
            btn.colors = cb;

            LayoutElement le = img.gameObject.AddComponent<LayoutElement>();
            le.minHeight = minHeight;
            le.preferredHeight = minHeight;
            le.minWidth = minWidth;
            le.preferredWidth = minWidth;

            labelText = CreateText(
                "Label",
                img.transform,
                label,
                fontSize,
                TextAnchor.MiddleCenter,
                primary ? GreyPalette.TextLight : GreyPalette.TextDark,
                primary ? FontStyle.Bold : FontStyle.Normal);
            RectTransform lrt = labelText.rectTransform;
            lrt.anchorMin = Vector2.zero;
            lrt.anchorMax = Vector2.one;
            lrt.offsetMin = new Vector2(4f, 2f);
            lrt.offsetMax = new Vector2(-4f, -2f);

            return btn;
        }

        public static ScrollRect CreateVerticalScroll(string name, Transform parent, out RectTransform content)
        {
            RectTransform scrollRt = CreateRect(name, parent);
            Image bg = scrollRt.gameObject.AddComponent<Image>();
            bg.color = GreyPalette.Bg;
            bg.raycastTarget = true;

            ScrollRect sr = scrollRt.gameObject.AddComponent<ScrollRect>();
            sr.horizontal = false;
            sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Clamped;
            sr.scrollSensitivity = 24f;

            RectTransform viewport = CreateRect("Viewport", scrollRt);
            viewport.anchorMin = Vector2.zero;
            viewport.anchorMax = Vector2.one;
            viewport.offsetMin = Vector2.zero;
            viewport.offsetMax = Vector2.zero;
            viewport.gameObject.AddComponent<RectMask2D>();

            content = CreateRect("Content", viewport);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.offsetMin = Vector2.zero;
            content.offsetMax = Vector2.zero;

            VerticalLayoutGroup vlg = content.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(8, 8, 8, 12);
            vlg.spacing = 6f;
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            ContentSizeFitter csf = content.gameObject.AddComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            sr.viewport = viewport;
            sr.content = content;
            return sr;
        }

        public static RectTransform CreateProgressBar(string name, Transform parent, out RectTransform fill, out Text caption, float height = 22f)
        {
            Image bg = CreateBox(name, parent, GreyPalette.BarBg, true, false);
            RectTransform rt = bg.rectTransform;
            LayoutElement le = rt.gameObject.AddComponent<LayoutElement>();
            le.minHeight = height;
            le.preferredHeight = height;

            RectTransform fillRt = CreateRect("Fill", rt);
            fillRt.anchorMin = new Vector2(0f, 0f);
            fillRt.anchorMax = new Vector2(0f, 1f);
            fillRt.offsetMin = Vector2.zero;
            fillRt.offsetMax = Vector2.zero;
            Image fillImg = fillRt.gameObject.AddComponent<Image>();
            fillImg.color = GreyPalette.BarFill;
            fillImg.raycastTarget = false;
            fill = fillRt;

            caption = CreateText("Caption", rt, string.Empty, 11, TextAnchor.MiddleCenter, GreyPalette.TextLight, FontStyle.Bold);
            caption.rectTransform.anchorMin = Vector2.zero;
            caption.rectTransform.anchorMax = Vector2.one;
            caption.rectTransform.offsetMin = Vector2.zero;
            caption.rectTransform.offsetMax = Vector2.zero;
            return rt;
        }

        public static void SetProgressBar(RectTransform fill, float ratio)
        {
            float clamped = Mathf.Clamp01(ratio);
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = new Vector2(clamped, 1f);
            fill.offsetMin = Vector2.zero;
            fill.offsetMax = Vector2.zero;
        }

        public static void SetButtonEnabled(Button btn, Text label, bool enabled, bool primary = false)
        {
            btn.interactable = enabled;
            Image img = btn.targetGraphic as Image;
            if (img != null)
            {
                if (!enabled)
                {
                    img.color = GreyPalette.ButtonDisabled;
                }
                else
                {
                    img.color = primary ? GreyPalette.ButtonPrimary : GreyPalette.Button;
                }
            }
            if (label != null)
            {
                label.color = enabled && primary ? GreyPalette.TextLight : (enabled ? GreyPalette.TextDark : GreyPalette.TextMuted);
            }
        }
    }
}
