using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace IMS.View
{
    public enum Shade { None, Soft, Hud, Pop }
    public enum UiEdge { Top, Middle, Bottom }

    public static class Ink
    {
        public static readonly Color Dark = new Color32(0x28, 0x38, 0x3A, 0xFF);
        public static readonly Color Linen = new Color32(0xF8, 0xF0, 0xDD, 0xFF);
        public static readonly Color LinenSoft = new Color32(0xF4, 0xE7, 0xCB, 0xFF);
        public static readonly Color Teal = new Color32(0x38, 0x7A, 0x72, 0xFF);
        public static readonly Color Walnut = new Color32(0x6B, 0x4A, 0x32, 0xFF);
        public static readonly Color WalnutDark = new Color32(0x4E, 0x37, 0x24, 0xFF);
        public static readonly Color Bronze = new Color32(0xC4, 0x93, 0x50, 0xFF);
        public static readonly Color Chalk = new Color32(0xF1, 0xEF, 0xE4, 0xFF);
        public static readonly Color ChalkGold = new Color32(0xE9, 0xC4, 0x63, 0xFF);
        public static readonly Color TeamGreen = new Color32(46, 211, 100, 255);
        public static readonly Color EnemyBar = new Color32(0xC9, 0x4B, 0x3D, 0xFF);
        public static readonly Color PlayerBar = new Color32(0xF7, 0xEE, 0xD9, 0xFF);
        public static readonly Color Veil = new Color32(34, 42, 42, 87);
    }

    /// <summary>A pressable thing: picture, writing, and its states. Teal plates press down; tags shrink a little.</summary>
    public sealed class UiButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public Button Button;
        public Image Art;
        public Image Shadow;
        public Text Label;
        public RectTransform Content;
        internal Sprite Rest;
        internal Color RestTint = Color.white;
        internal Sprite Pressed;
        internal Sprite Disabled;
        internal Color LabelRest;
        internal bool DimWhenDisabled;
        private bool _down;

        public bool Interactable
        {
            get { return Button.interactable; }
            set
            {
                Button.interactable = value;
                Show();
            }
        }

        public void OnPointerDown(PointerEventData e) { _down = Button.interactable; Show(); }
        public void OnPointerUp(PointerEventData e) { _down = false; Show(); }
        public void OnPointerExit(PointerEventData e) { _down = false; Show(); }
        private void OnDisable() { _down = false; Show(); }

        internal void Show()
        {
            if (Button == null || Art == null) return;
            bool on = Button.interactable;
            Art.sprite = !on && Disabled != null ? Disabled : _down && Pressed != null ? Pressed : Rest;
            if (Pressed == null)
            {
                transform.localScale = _down ? new Vector3(0.96f, 0.96f, 1f) : Vector3.one;
                Art.color = on ? RestTint : new Color(0.74f, 0.70f, 0.66f, 1f);
            }
            else
            {
                if (DimWhenDisabled)
                {
                    Art.color = on ? RestTint : new Color(0.60f, 0.56f, 0.52f, 1f);
                }
                if (Content != null)
                {
                    Content.anchoredPosition = _down ? new Vector2(0f, -3f) : Vector2.zero;
                }
            }
            if (Shadow != null) Shadow.enabled = !(_down && Pressed != null);
            if (Label != null)
            {
                if (!on && Disabled != null) Label.color = Ink.Dark;
                else if (!on && DimWhenDisabled) Label.color = new Color(LabelRest.r, LabelRest.g, LabelRest.b, 0.62f);
                else Label.color = LabelRest;
            }
        }
    }

    /// <summary>
    /// Builds the war-table interface. Every place is written in the 360 x 780 drawing (origin top left, y down),
    /// so numbers can be copied from ArtSource/ui/drawings.html. A Block is that drawing, tied to one edge of the screen.
    /// </summary>
    public sealed class UiKit
    {
        public const float W = 360f;
        public const float H = 780f;
        public const float ShadowPad = 0.10f; // same number as Tools/build_ui.py

        private static readonly Dictionary<string, Sprite> Sprites = new Dictionary<string, Sprite>(StringComparer.Ordinal);
        private readonly List<KeyValuePair<Text, bool>> _texts = new List<KeyValuePair<Text, bool>>();
        private readonly List<KeyValuePair<Text, string>> _keys = new List<KeyValuePair<Text, string>>();
        private Font _title;
        private Font _body;

        public Localization Loc { get; }

        public UiKit(Localization loc)
        {
            Loc = loc;
            PickFonts(loc.Current, out _title, out _body);
            loc.Changed += OnLanguage;
        }

        public void Dispose() { Loc.Changed -= OnLanguage; }

        public static Sprite Sprite(string part)
        {
            Sprite s;
            if (!Sprites.TryGetValue(part, out s) || s == null)
            {
                s = Resources.Load<Sprite>("UI/" + part);
                if (s == null) Debug.LogError("[UiKit] Missing part: " + part);
                Sprites[part] = s;
            }
            return s;
        }

        public static void PickFonts(string lang, out Font title, out Font body)
        {
            string cjk = lang == "ja" ? "Japanese" : lang == "ko" ? "Korean" : lang == "zh-Hans" ? "ChineseSimplified" : lang == "zh-Hant" ? "ChineseTraditional" : null;
            title = Resources.Load<Font>("Fonts/" + (cjk ?? "Title"));
            body = Resources.Load<Font>("Fonts/" + (cjk ?? "Body"));
        }

        /// <summary>Full-screen layer that stops touches from reaching what is under it.</summary>
        public RectTransform Screen(string name, RectTransform parent, string backgroundPart, Color colour)
        {
            RectTransform rt = Rect(name, parent);
            Stretch(rt);
            var bg = rt.gameObject.AddComponent<Image>();
            bg.color = colour;
            bg.raycastTarget = true;
            if (!string.IsNullOrEmpty(backgroundPart))
            {
                RectTransform b = Rect("Background", rt);
                b.anchorMin = b.anchorMax = b.pivot = new Vector2(0.5f, 0.5f);
                var img = b.gameObject.AddComponent<Image>();
                img.sprite = Sprite(backgroundPart);
                img.raycastTarget = false;
                var fit = b.gameObject.AddComponent<AspectRatioFitter>();
                fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                fit.aspectRatio = img.sprite != null ? img.sprite.rect.width / img.sprite.rect.height : W / H;
            }
            return rt;
        }

        /// <summary>The 360 x 780 drawing, tied to an edge. On a taller phone the middle opens up, never the corners.</summary>
        public RectTransform Block(string name, RectTransform parent, UiEdge edge)
        {
            RectTransform rt = Rect(name, parent);
            float y = edge == UiEdge.Top ? 1f : edge == UiEdge.Bottom ? 0f : 0.5f;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, y);
            rt.sizeDelta = new Vector2(W, H);
            rt.anchoredPosition = Vector2.zero;
            return rt;
        }

        public RectTransform Box(string name, RectTransform parent, float x, float y, float w, float h)
        {
            RectTransform rt = Rect(name, parent);
            Place(rt, x, y, w, h);
            return rt;
        }

        public static void Place(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(w, h);
            rt.anchoredPosition = new Vector2(x + w * 0.5f, -(y + h * 0.5f));
        }

        /// <summary>A part at its place. contain keeps its proportions inside the box (CSS object-fit: contain).</summary>
        public Image Img(RectTransform parent, string part, float x, float y, float w, float h, Shade shade = Shade.None, bool contain = false)
        {
            Sprite s = Sprite(part);
            if (contain && s != null)
            {
                float k = Mathf.Min(w / s.rect.width, h / s.rect.height);
                float nw = s.rect.width * k, nh = s.rect.height * k;
                x += (w - nw) * 0.5f; y += (h - nh) * 0.5f; w = nw; h = nh;
            }
            RectTransform rt = Box(part, parent, x, y, w, h);
            if (shade != Shade.None) AddShadow(rt, part, w, h, shade);
            var img = Child("Art", rt).gameObject.AddComponent<Image>();
            img.sprite = s;
            img.raycastTarget = false;
            return img;
        }

        /// <summary>The tent with its table. On a wide screen the same wall goes on to both sides, mirrored so that the edges meet.</summary>
        public void Tent(RectTransform parent)
        {
            const float x = -18f, y = -78f, w = 396f, h = 858f;
            for (int side = -1; side <= 1; side++)
            {
                Image img = Img(parent, "scene_tent", x + side * (w - 1f), y, w, h);
                if (side != 0) img.transform.parent.localScale = new Vector3(-1f, 1f, 1f);
            }
        }

        /// <summary>Swaps the picture (and its shadow) of something made by Img.</summary>
        public void SetPart(Image img, string part)
        {
            img.sprite = Sprite(part);
            Transform sh = img.transform.parent.Find("Shadow");
            if (sh != null) sh.GetComponent<Image>().sprite = Sprite(part + "_s");
        }

        public Image Fill(RectTransform parent, float x, float y, float w, float h, Color colour)
        {
            RectTransform rt = Box("Fill", parent, x, y, w, h);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = colour;
            img.raycastTarget = false;
            return img;
        }

        /// <summary>Writing inside an existing RectTransform; updates fonts and text across all 15 languages.</summary>
        public Text LabelIn(RectTransform rt, string key, float size, bool title = false, Color? colour = null,
            TextAnchor align = TextAnchor.MiddleCenter, bool wrap = true, int minSize = 0)
        {
            Text t = AddText(rt, key, size, title, colour ?? Ink.Dark, align, wrap);
            if (minSize > 0)
            {
                t.resizeTextMinSize = minSize;
            }
            return t;
        }

        /// <summary>Writing in a box; it shrinks (to 70 %) before it may leave the box. key null = set .text yourself.</summary>
        public Text Label(RectTransform parent, string key, float x, float y, float w, float h, float size,
            bool title = false, Color? colour = null, TextAnchor align = TextAnchor.MiddleCenter, bool wrap = true)
        {
            RectTransform rt = Box(key ?? "Text", parent, x, y, w, h);
            return AddText(rt, key, size, title, colour ?? Ink.Dark, align, wrap);
        }

        /// <summary>The loudest thing on a screen: the painted teal plate.</summary>
        public UiButton Main(RectTransform parent, string key, float x, float y, float w, float h, Action onPress)
        {
            UiButton b = MakeButton(parent, "btn_main_rest", x, y, w, h, Shade.Hud, onPress, SfxCue.S09_Press);
            b.Pressed = Sprite("btn_main_pressed");
            b.Disabled = Sprite("btn_main_disabled");
            RectTransform t = Child("Label", b.Content);
            t.offsetMin = new Vector2(w * 0.11f, h * 0.12f);
            t.offsetMax = new Vector2(-w * 0.11f, -h * 0.12f);
            b.Label = AddText(t, key, 19f, true, Ink.Linen, TextAnchor.MiddleCenter, true);
            b.LabelRest = Ink.Linen;
            return b;
        }

        /// <summary>Small linen tag for everything that is not the main action. Its writing sits right of the string hole.</summary>
        public UiButton Tag(RectTransform parent, string key, float x, float y, float w, float h, Action onPress, float size = 15f)
        {
            UiButton b = MakeButton(parent, "btn_tag_linen", x, y, w, h, Shade.Soft, onPress, SfxCue.S09_Press);
            RectTransform t = Child("Label", b.Content);
            t.offsetMin = new Vector2(w * 0.2713f + 6f, 2f);
            t.offsetMax = new Vector2(-w * 0.0763f - 6f, -2f);
            b.Label = AddText(t, key, size, true, Ink.Dark, TextAnchor.MiddleCenter, false);
            b.LabelRest = Ink.Dark;
            return b;
        }

        /// <summary>Any part as a button (back, pause, purse, nest, pennant ...).</summary>
        public UiButton PartButton(RectTransform parent, string part, float x, float y, float w, float h, Action onPress,
            Shade shade = Shade.Hud, SfxCue cue = SfxCue.S09_Press)
        {
            return MakeButton(parent, part, x, y, w, h, shade, onPress, cue);
        }

        /// <summary>An invisible press area over something already drawn.</summary>
        public Button Hit(RectTransform parent, string name, float x, float y, float w, float h, Action onPress, SfxCue cue = SfxCue.S09_Press)
        {
            RectTransform rt = Box(name, parent, x, y, w, h);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = new Color(0f, 0f, 0f, 0f);
            var b = rt.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.targetGraphic = img;
            b.onClick.AddListener(() => { AudioService.Instance?.PlaySfx(cue); onPress?.Invoke(); });
            return b;
        }

        /// <summary>Writes one text in the font of another language (names on the language rail).</summary>
        public void UseLanguageFont(Text t, string lang)
        {
            _texts.RemoveAll(p => p.Key == t);
            Font title, body;
            PickFonts(lang, out title, out body);
            t.font = title;
        }

        public void SetKey(Text t, string key)
        {
            _keys.RemoveAll(p => p.Key == t);
            _keys.Add(new KeyValuePair<Text, string>(t, key));
            t.text = Loc.T(key);
        }

        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        private static RectTransform Child(string name, RectTransform parent)
        {
            RectTransform rt = Rect(name, parent);
            Stretch(rt);
            return rt;
        }

        private static Image AddShadow(RectTransform rt, string part, float w, float h, Shade shade)
        {
            RectTransform s = Child("Shadow", rt);
            float pad = Mathf.Max(w, h) * ShadowPad;
            Vector2 off = shade == Shade.Pop ? new Vector2(5f, -9f) : shade == Shade.Hud ? new Vector2(3f, -5f) : new Vector2(2f, -3f);
            s.offsetMin = new Vector2(-pad, -pad) + off;
            s.offsetMax = new Vector2(pad, pad) + off;
            var img = s.gameObject.AddComponent<Image>();
            img.sprite = Sprite(part + "_s");
            img.color = new Color(1f, 1f, 1f, shade == Shade.Pop ? 0.50f : shade == Shade.Hud ? 0.42f : 0.34f);
            img.raycastTarget = false;
            return img;
        }

        private UiButton MakeButton(RectTransform parent, string part, float x, float y, float w, float h, Shade shade, Action onPress, SfxCue cue)
        {
            RectTransform rt = Box(part, parent, x, y, w, h);
            var ui = rt.gameObject.AddComponent<UiButton>();
            if (shade != Shade.None) ui.Shadow = AddShadow(rt, part, w, h, shade);
            RectTransform art = Child("Art", rt);
            ui.Art = art.gameObject.AddComponent<Image>();
            ui.Rest = Sprite(part);
            ui.Art.sprite = ui.Rest;
            // At least 48 x 48 to press, however small it is drawn.
            float px = Mathf.Max(0f, (48f - w) * 0.5f), py = Mathf.Max(0f, (48f - h) * 0.5f);
            ui.Art.raycastPadding = new Vector4(-px, -py, -px, -py);
            ui.Content = Child("Content", rt);
            ui.Button = rt.gameObject.AddComponent<Button>();
            ui.Button.transition = Selectable.Transition.None;
            ui.Button.targetGraphic = ui.Art;
            ui.Button.onClick.AddListener(() => { AudioService.Instance?.PlaySfx(cue); onPress?.Invoke(); });
            return ui;
        }

        private Text AddText(RectTransform rt, string key, float size, bool title, Color colour, TextAnchor align, bool wrap)
        {
            var t = rt.gameObject.AddComponent<Text>();
            t.font = title ? _title : _body;
            t.fontSize = Mathf.RoundToInt(size);
            t.color = colour;
            t.alignment = align;
            t.alignByGeometry = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.resizeTextForBestFit = true;
            t.resizeTextMaxSize = t.fontSize;
            t.resizeTextMinSize = Mathf.Max(10, Mathf.RoundToInt(size * 0.7f));
            t.lineSpacing = 0.92f;
            t.raycastTarget = false;
            t.supportRichText = false;
                        _texts.Add(new KeyValuePair<Text, bool>(t, title));
            if (!string.IsNullOrEmpty(key)) SetKey(t, key);
            if (!wrap) rt.gameObject.AddComponent<OneLineText>().Init(t);
            return t;
        }

        private void OnLanguage(string lang)
        {
            PickFonts(lang, out _title, out _body);
            for (int i = 0; i < _texts.Count; i++)
            {
                if (_texts[i].Key != null) _texts[i].Key.font = _texts[i].Value ? _title : _body;
            }
            for (int i = 0; i < _keys.Count; i++)
            {
                if (_keys[i].Key != null) _keys[i].Key.text = Loc.T(_keys[i].Value);
            }
        }
    }

    /// <summary>Keeps a short label on one line: best fit alone would rather break "Leave battle" in two.</summary>
    public sealed class OneLineText : MonoBehaviour
    {
        private Text _t;
        private string _last;
        private float _lastWidth;
        private Font _lastFont;
        private int _max;
        private int _wrapAt;

        public void WrapAt(int minimum)
        {
            _wrapAt = minimum;
            _lastWidth = 0f;
            Fit();
        }

        public void Init(Text t)
        {
            _t = t;
            _max = t.fontSize;
            t.resizeTextForBestFit = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            Fit();
        }

        private void OnEnable() { Fit(); }
        private void LateUpdate() { Fit(); }

        private void Fit()
        {
            if (_t == null) return;
            float width = _t.rectTransform.rect.width;
            if (width <= 1f || (_t.text == _last && Mathf.Approximately(width, _lastWidth) && _t.font == _lastFont)) return;
            _last = _t.text;
            _lastWidth = width;
            _lastFont = _t.font;
            _t.horizontalOverflow = HorizontalWrapMode.Overflow;
            _t.fontSize = _max;
            float need = _t.preferredWidth;
            if (need > width) _t.fontSize = Mathf.Max(_wrapAt > 0 ? _wrapAt : 9, Mathf.FloorToInt(_max * width / need));
            if (_wrapAt > 0 && _t.preferredWidth > width) _t.horizontalOverflow = HorizontalWrapMode.Wrap;
        }
    }
}
