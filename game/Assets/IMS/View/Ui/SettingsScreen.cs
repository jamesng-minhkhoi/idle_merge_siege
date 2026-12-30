using System;
using UnityEngine;
using UnityEngine.UI;

namespace IMS.View
{
    /// <summary>External links shown on Settings when non-empty.</summary>
    public static class UiLinks
    {
        public const string PrivacyUrl = "https://idle-merge-siege.pages.dev/privacy/";
        public const string SupportUrl = "https://idle-merge-siege.pages.dev/support/";
    }

    /// <summary>
    /// Settings screen (settings): walnut trunk with 4 leather strap switches
    /// (sound, music, vibration, less motion), Language tag, quiet Replay tutorial tag,
    /// optional Privacy/Support quiet tags, and Close plate.
    /// </summary>
    public sealed class SettingsScreen : UiScreen
    {
        private readonly RectTransform _trunk;
        private const float StrapSlideDuration = 0.18f;
        private const int StrapCount = 4;

        private readonly UiButton[] _strapButtons = new UiButton[StrapCount];
        private readonly RectTransform[] _strapArtRects = new RectTransform[StrapCount];
        private readonly bool[] _strapState = new bool[StrapCount];
        private readonly float[] _strapAnim = new float[StrapCount];
        private readonly float[] _strapFromX = new float[StrapCount];
        private readonly bool[] _strapSliding = new bool[StrapCount];

        public Action ReplayTutorial;

        public UiButton SoundButton { get { return _strapButtons[0]; } }
        public UiButton MusicButton { get { return _strapButtons[1]; } }
        public UiButton VibrationButton { get { return _strapButtons[2]; } }
        public UiButton MotionButton { get { return _strapButtons[3]; } }
        public UiButton LanguageButton { get; private set; }
        public UiButton ReplayButton { get; private set; }
        public UiButton PrivacyButton { get; private set; }
        public UiButton SupportButton { get; private set; }
        public UiButton CloseButton { get; private set; }

        public SettingsScreen(UiKit kit, IUiHost host, RectTransform parent) : base(kit, host)
        {
            Root = Kit.Screen("SettingsScreen", parent, null, new Color32(0x2E, 0x40, 0x42, 0xFF));
            AddOptionalClothBg(Root);

            RectTransform middle = Kit.Block("Middle", Root, UiEdge.Middle);
            _trunk = middle;
            Kit.Img(middle, "container_trunk", 4f, 96f, 352f, 396f, Shade.Pop, contain: false);
            Kit.Img(middle, "fort_gate", 59f, 143f, 62f, 58f, Shade.Soft, contain: true);
            Kit.Img(middle, "unit_E01", 246f, 141f, 53f, 60f, Shade.Soft, contain: true);
            Kit.Label(middle, "settings.title", 122f, 147f, 122f, 50f, 14.5f, title: true, colour: new Color32(0x5C, 0x4B, 0x3B, 0xFF), align: TextAnchor.MiddleCenter, wrap: false);

            // 4 rows evenly spaced inside the trunk's linen interior (y = 246..426)
            BuildStrapRow(middle, 0, "icon_horn", "settings.sound", 246f, false);
            BuildStrapRow(middle, 1, "icon_lute", "settings.music", 296f, false);
            BuildStrapRow(middle, 2, "icon_bell", "settings.vibration", 346f, false);
            BuildStrapRow(middle, 3, "bit_motion", "settings.motion", 396f, true);

            RectTransform bottom = Kit.Block("Bottom", Root, UiEdge.Bottom);
            bottom.anchoredPosition = Vector2.down * 6f;
            LanguageButton = Kit.Tag(bottom, "settings.language", 72f, 514f, 216f, 48f, () => Host.Open(UiPage.Language), 15f);
            AddOptionalSpeechIcon(LanguageButton);

            ReplayButton = Kit.Tag(bottom, "settings.help", 72f, 570f, 216f, 44f, OnReplayClicked, 13f);
            ApplyQuietStyle(ReplayButton);

            bool hasPrivacy = !string.IsNullOrEmpty(UiLinks.PrivacyUrl);
            bool hasSupport = !string.IsNullOrEmpty(UiLinks.SupportUrl);
            float privacyX = (hasPrivacy && hasSupport) ? 20f : 103f;
            float supportX = (hasPrivacy && hasSupport) ? 186f : 103f;

            PrivacyButton = Kit.Tag(bottom, "settings.privacy", privacyX, 620f, 154f, 38f, () => OpenLink(UiLinks.PrivacyUrl), 12f);
            ApplyQuietStyle(PrivacyButton);
            PrivacyButton.gameObject.SetActive(hasPrivacy);

            SupportButton = Kit.Tag(bottom, "settings.support", supportX, 620f, 154f, 38f, () => OpenLink(UiLinks.SupportUrl), 12f);
            ApplyQuietStyle(SupportButton);
            SupportButton.gameObject.SetActive(hasSupport);

            CloseButton = Kit.Tag(bottom, "settings.close", 88f, 674f, 184f, 48f, () => Host.Back());
            ApplyQuietStyle(CloseButton);
        }

        private void BuildStrapRow(RectTransform parent, int index, string iconPart, string key, float y, bool optionalIcon)
        {
            if (optionalIcon)
            {
                Image ic = Kit.Img(parent, iconPart, 67f, y - 3f, 36f, 36f, Shade.None, contain: true);
                ic.enabled = ic.sprite != null;
            }
            else
            {
                Kit.Img(parent, iconPart, 67f, y - 3f, 36f, 36f, Shade.Soft, contain: true);
            }

            Text label = Kit.Label(parent, key, 107f, y, 94f, 30f, 15.5f, title: false, colour: Ink.Dark, align: TextAnchor.MiddleLeft, wrap: false);

            label.GetComponent<OneLineText>().WrapAt(9);
            UiButton strap = Kit.PartButton(parent, "switch_strap_on", 209f, y, 75f, 30f, () => OnToggleStrap(index), Shade.Soft, SfxCue.S13_Strap);
            _strapButtons[index] = strap;
            _strapArtRects[index] = strap.Art.rectTransform;
        }

        public override void Refresh(string arg = null)
        {
            _trunk.anchoredPosition = Vector2.up * Mathf.Clamp((688f - Root.rect.height) * 0.5f, 0f, 24f);
            SettingsStore s = Host.Settings;
            if (s == null) return;

            ApplyStrapVisual(0, s.SoundOn);
            ApplyStrapVisual(1, s.MusicOn);
            ApplyStrapVisual(2, s.VibrationOn);
            ApplyStrapVisual(3, s.ReducedMotion);

            bool hasPrivacy = !string.IsNullOrEmpty(UiLinks.PrivacyUrl);
            bool hasSupport = !string.IsNullOrEmpty(UiLinks.SupportUrl);
            PrivacyButton.gameObject.SetActive(hasPrivacy);
            SupportButton.gameObject.SetActive(hasSupport);
        }

        public override void Tick(float dt)
        {
            for (int i = 0; i < StrapCount; i++)
            {
                if (!_strapSliding[i]) continue;
                if (Host.ReducedMotion)
                {
                    _strapSliding[i] = false;
                    _strapArtRects[i].anchoredPosition = Vector2.zero;
                    continue;
                }
                _strapAnim[i] += dt;
                float t = Mathf.Clamp01(_strapAnim[i] / StrapSlideDuration);
                float ease = 1f - (1f - t) * (1f - t) * (1f - t);
                float x = Mathf.Lerp(_strapFromX[i], 0f, ease);
                _strapArtRects[i].anchoredPosition = new Vector2(x, 0f);
                if (t >= 1f)
                {
                    _strapSliding[i] = false;
                    _strapArtRects[i].anchoredPosition = Vector2.zero;
                }
            }
        }

        private void OnToggleStrap(int index)
        {
            SettingsStore s = Host.Settings;
            if (s == null) return;

            bool next;
            switch (index)
            {
                case 0:
                    next = !s.SoundOn;
                    s.SetSound(next);
                    AudioService.Instance?.ApplySettings();
                    break;
                case 1:
                    next = !s.MusicOn;
                    s.SetMusic(next);
                    AudioService.Instance?.ApplySettings();
                    break;
                case 2:
                    next = !s.VibrationOn;
                    s.SetVibration(next);
                    break;
                default:
                    next = !s.ReducedMotion;
                    s.SetReducedMotion(next);
                    break;
            }

            if (!Host.ReducedMotion)
            {
                _strapSliding[index] = true;
                _strapAnim[index] = 0f;
                _strapFromX[index] = next ? -7f : 7f;
                _strapArtRects[index].anchoredPosition = new Vector2(_strapFromX[index], 0f);
            }

            ApplyStrapVisual(index, next);
            Host.Save();
            Host.Refresh();
        }

        private void ApplyStrapVisual(int index, bool on)
        {
            _strapState[index] = on;
            const string part = "switch_strap_on";
            UiButton b = _strapButtons[index];
            Sprite sp = UiKit.Sprite(part);
            b.RestTint = on ? Color.white : new Color32(149, 158, 161, 255);
            b.Art.color = b.RestTint;
            b.Art.rectTransform.localScale = new Vector3(on ? 1f : -1f, 1f, 1f);
            b.Rest = sp;
            b.Art.sprite = sp;
            if (b.Shadow != null)
            {
                b.Shadow.rectTransform.localScale = b.Art.rectTransform.localScale;
                b.Shadow.sprite = UiKit.Sprite(part + "_s");
            }
        }

        private void OnReplayClicked()
        {
            if (Host.Session != null)
            {
                new GuideController().ReplayAllGuides(Host.Session);
            }
            ReplayTutorial?.Invoke();
            Host.Save();
            Host.Refresh();
        }

        private static void OpenLink(string url)
        {
            if (!string.IsNullOrEmpty(url))
            {
                Application.OpenURL(url);
            }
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

        private void AddOptionalSpeechIcon(UiButton tag)
        {
            Sprite icon = Resources.Load<Sprite>("UI/icon_speech");
            if (icon == null) icon = Resources.Load<Sprite>("UI/bit_speech");
            if (icon == null) return;
            RectTransform rt = Kit.Box("SpeechIcon", tag.Content, 64f, 14f, 20f, 20f);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = icon;
            img.preserveAspect = true;
            img.raycastTarget = false;
            if (tag.Label != null)
            {
                tag.Label.rectTransform.offsetMin = new Vector2(tag.Label.rectTransform.offsetMin.x + 18f, tag.Label.rectTransform.offsetMin.y);
            }
        }

        private static void ApplyQuietStyle(UiButton button)
        {
            Sprite quiet = Resources.Load<Sprite>("UI/btn_tag_linen_quiet");
            if (quiet != null)
            {
                button.Rest = quiet;
                button.Art.sprite = quiet;
                if (button.Shadow != null) button.Shadow.sprite = UiKit.Sprite("btn_tag_linen_quiet_s");
            }
            if (button.Label != null)
            {
                button.Label.color = new Color32(0x3B, 0x48, 0x49, 0xFF);
                button.LabelRest = button.Label.color;
            }
        }
    }
}
