using System;
using IMS.App;
using IMS.Domain;
using UnityEngine;
using UnityEngine.UI;

namespace IMS.View
{
    /// <summary>
    /// Battle HUD (hud_field / hud_siege): non-blocking overlay with pause button,
    /// round speed button (1x / 2x), field banner, and world-anchored seal ring(s).
    /// </summary>
    public sealed class BattleHud : UiScreen
    {
        private sealed class SealRing
        {
            public RectTransform Root;
            public RectTransform RingArt;
            public Image Gold;
            public Image LikesIcon;
            public Text Count;
            public RectTransform Plaque;
            public int Progress = -1;
            public int Goal;
            public float PunchTimer;
            public float Size;
        }

        private const float SingleRingSize = 96f;
        private const float TwinRingSize = 72f;
        private const float SealPunchDuration = 0.12f;
        private const float SealPopHideDuration = 0.18f;

        private readonly RectTransform _topBlock;
        private readonly RectTransform _fieldBanner;
        private readonly CanvasGroup _bannerFade;
        private BattleResult _fieldResult;
        private float _fieldTime;
        private readonly RectTransform _sealLayer;
        private readonly SealRing[] _rings = new SealRing[2];
        private readonly Text _speedText;

        private int _speed = 1;
        private bool _sealHidden;
        private bool _sealPopping;
        private float _sealPopTimer;

        public Action Pause;
        public Action ToggleSpeed;

        public UiButton PauseButton { get; private set; }
        public UiButton SpeedButton { get; private set; }
        public int Speed { get { return _speed; } }

        public BattleHud(UiKit kit, IUiHost host, RectTransform parent) : base(kit, host)
        {
            // Non-blocking root: NO raycast image.
            Root = UiKit.Rect("BattleHud", parent);
            UiKit.Stretch(Root);

            _topBlock = Kit.Block("Top", Root, UiEdge.Top);

            PauseButton = Kit.PartButton(_topBlock, "btn_pause", 12f, 12f, 44f, 44f, () => Pause?.Invoke(), Shade.Hud);

            SpeedButton = Kit.PartButton(_topBlock, "btn_pause", 304f, 12f, 44f, 44f, OnSpeedPressed, Shade.Hud);
            Image faceDisc = UiKit.Rect("FaceDisc", SpeedButton.Content).gameObject.AddComponent<Image>();
            UiKit.Stretch(faceDisc.rectTransform);
            faceDisc.rectTransform.offsetMin = new Vector2(8f, 8f);
            faceDisc.rectTransform.offsetMax = new Vector2(-8f, -8f);
            faceDisc.sprite = BuildCircleSprite(32);
            faceDisc.color = new Color32(0x7B, 0x56, 0x39, 0xFF);
            faceDisc.raycastTarget = false;

            RectTransform iconRt = Kit.Box("SpeedIcon", SpeedButton.Content, 14f, 9f, 16f, 14f);
            Image arrows = iconRt.gameObject.AddComponent<Image>();
            arrows.sprite = UiKit.Sprite("bit_speed_2");
            arrows.preserveAspect = true;
            arrows.raycastTarget = false;
            _speedText = Kit.Label(SpeedButton.Content, null, 9f, 21f, 26f, 15f, 11f, true, Ink.Linen, wrap: false);
            UpdateSpeedVisual();

            // Field banner centered clear of pause (12..56) and speed (304..348) buttons.
            _fieldBanner = Kit.Box("FieldBanner", _topBlock, 64f, 22f, 232f, 66f);
            _bannerFade = _fieldBanner.gameObject.AddComponent<CanvasGroup>();
            Kit.Img(_fieldBanner, "container_battle_banner", 0f, 0f, 232f, 66f, Shade.Hud, contain: false);
            Kit.Label(_fieldBanner, "battle.field", 28f, 13f, 176f, 44f, 19f, title: true, colour: Ink.Dark, align: TextAnchor.MiddleCenter, wrap: false);

            // World-anchored seal layer (full stretch centered for ScreenPointToLocalPointInRectangle).
            _sealLayer = UiKit.Rect("SealLayer", Root);
            UiKit.Stretch(_sealLayer);
            _rings[0] = BuildSealRing("SealRing_0", _sealLayer, SingleRingSize);
            _rings[1] = BuildSealRing("SealRing_1", _sealLayer, TwinRingSize);
            _rings[1].Root.gameObject.SetActive(false);
        }

        private SealRing BuildSealRing(string name, RectTransform parent, float size)
        {
            RectTransform rt = UiKit.Rect(name, parent);
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(size, size);

            RectTransform art = UiKit.Rect("RingArt", rt);
            UiKit.Stretch(art);

            // Base ring (container_seal_ring has shadow sprite)
            Image baseShadow = UiKit.Rect("Shadow", art).gameObject.AddComponent<Image>();
            UiKit.Stretch(baseShadow.rectTransform);
            float pad = size * UiKit.ShadowPad;
            baseShadow.rectTransform.offsetMin = new Vector2(-pad + 5f, -pad - 9f);
            baseShadow.rectTransform.offsetMax = new Vector2(pad + 5f, pad - 9f);
            baseShadow.sprite = UiKit.Sprite("container_seal_ring_s");
            baseShadow.color = new Color(1f, 1f, 1f, 0.50f);
            baseShadow.raycastTarget = false;

            Image baseImg = UiKit.Rect("Base", art).gameObject.AddComponent<Image>();
            UiKit.Stretch(baseImg.rectTransform);
            baseImg.sprite = UiKit.Sprite("container_seal_ring");
            baseImg.raycastTarget = false;

            var ring = new SealRing
            {
                Root = rt,
                RingArt = art
            };

            ring.Gold = UiKit.Rect("Gold", art).gameObject.AddComponent<Image>();
            UiKit.Stretch(ring.Gold.rectTransform);
            ring.Gold.sprite = BuildCircleSprite(256, true);
            ring.Gold.color = Ink.ChalkGold;
            ring.Gold.type = Image.Type.Filled;
            ring.Gold.fillMethod = Image.FillMethod.Radial360;
            ring.Gold.fillOrigin = (int)Image.Origin360.Top;
            ring.Gold.fillAmount = 0f;
            ring.Gold.raycastTarget = false;

            ring.LikesIcon = UiKit.Rect("Likes", art).gameObject.AddComponent<Image>();
            ring.LikesIcon.preserveAspect = true;
            ring.LikesIcon.raycastTarget = false;
            Image plaque = Kit.Img(art, "title_plaque_linen", 0f, 0f, 66f, 23f, Shade.Soft);
            ring.Plaque = (RectTransform)plaque.transform.parent;
            ring.Plaque.anchorMin = ring.Plaque.anchorMax = new Vector2(0.5f, 0.5f);
            ring.Count = Kit.Label(ring.Plaque, null, 7f, 1f, 52f, 21f, 13f, true, Ink.Dark, wrap: false);
            SetRingSize(ring, size);
            return ring;
        }

        public void SetSpeed(int speed)
        {
            _speed = speed >= 2 ? 2 : 1;
            UpdateSpeedVisual();
        }

        public void PlaceSeal(Camera cam, Vector3 world, Vector3? secondWorld)
        {
            if (cam == null) return;

            bool isTwin = secondWorld.HasValue;
            float sz = isTwin ? TwinRingSize : SingleRingSize;
            SetRingSize(_rings[0], sz);
            PositionAtWorld(cam, _rings[0].Root, world);

            if (isTwin)
            {
                SetRingSize(_rings[1], sz);
                PositionAtWorld(cam, _rings[1].Root, secondWorld.Value);
                if (!_rings[1].Root.gameObject.activeSelf)
                {
                    _rings[1].Root.gameObject.SetActive(true);
                }
            }
            else if (_rings[1].Root.gameObject.activeSelf)
            {
                _rings[1].Root.gameObject.SetActive(false);
            }
        }

        public void SetSeal(int index, int progress, int goal, Faction? likes)
        {
            SealRing ring = _rings[index];
            ring.LikesIcon.sprite = UiKit.Sprite(likes.HasValue ? GetFactionPart(likes.Value) : "fort_gate");
            if (ring.Progress == progress && ring.Goal == goal) return;
            ring.Plaque.gameObject.SetActive(goal > 0);
            ring.Progress = progress;
            ring.Goal = goal;
            ring.Gold.fillAmount = goal > 0 ? Mathf.Clamp01((float)progress / goal) : 0f;
            ring.Count.text = goal > 0 ? Kit.Loc.FormatNumber(progress) + "/" + Kit.Loc.FormatNumber(goal) : string.Empty;
        }

        public void SetSealVisible(bool visible, bool pop = false)
        {
            if (visible)
            {
                _sealHidden = false;
                _sealPopping = false;
                _sealPopTimer = 0f;
                for (int r = 0; r < 2; r++)
                {
                    if (_rings[r].PunchTimer <= 0f)
                    {
                        _rings[r].RingArt.localScale = Vector3.one;
                    }
                }
                GameSession session = Host.Session;
                if (session != null && session.State == GameState.Siege && !_sealLayer.gameObject.activeSelf)
                {
                    _sealLayer.gameObject.SetActive(true);
                }
                return;
            }
            if (_sealHidden)
            {
                return;
            }
            _sealHidden = true;
            if (pop && !Host.ReducedMotion && _sealLayer.gameObject.activeSelf)
            {
                _sealPopping = true;
                _sealPopTimer = SealPopHideDuration;
            }
            else
            {
                _sealPopping = false;
                _sealLayer.gameObject.SetActive(false);
            }
        }

        public void PunchSeal(int index = 0)
        {
            if (Host.ReducedMotion)
            {
                return;
            }
            int i = Mathf.Clamp(index, 0, 1);
            _rings[i].PunchTimer = SealPunchDuration;
        }

        public override void Refresh(string arg = null)
        {
            GameSession session = Host.Session;
            GameState state = session != null ? session.State : GameState.Map;
            bool isField = state == GameState.Field;
            bool isSiege = state == GameState.Siege;

            if (isField && _fieldResult != session.LastBattleResult)
            {
                _fieldResult = session.LastBattleResult;
                _fieldTime = 0f;
                _bannerFade.alpha = 1f;
            }
            _fieldBanner.gameObject.SetActive(isField);
            _sealHidden = false;
            _sealPopping = false;
            _sealPopTimer = 0f;
            for (int r = 0; r < 2; r++)
            {
                _rings[r].PunchTimer = 0f;
                _rings[r].RingArt.localScale = Vector3.one;
            }
            _sealLayer.gameObject.SetActive(isSiege);

            if (isSiege && session.CurrentNode != null && session.CurrentNode.Fort != FortRule.TWIN)
            {
                _rings[1].Root.gameObject.SetActive(false);
            }
        }

        public override void Tick(float dt)
        {
            if (_fieldBanner.gameObject.activeInHierarchy && _bannerFade.alpha > 0f)
            {
                _fieldTime += dt;
                if (_fieldTime >= 1f)
                    _bannerFade.alpha = Host.ReducedMotion ? 0f : Mathf.Clamp01((1.2f - _fieldTime) / 0.2f);
            }
            if (!_sealLayer.gameObject.activeSelf) return;

            if (_sealPopping)
            {
                _sealPopTimer -= dt;
                float t = 1f - Mathf.Clamp01(_sealPopTimer / SealPopHideDuration);
                float s = t < 0.35f ? Mathf.Lerp(1f, 1.24f, t / 0.35f) : Mathf.Lerp(1.24f, 0f, (t - 0.35f) / 0.65f);
                for (int r = 0; r < 2; r++)
                {
                    _rings[r].RingArt.localScale = new Vector3(s, s, 1f);
                }
                if (_sealPopTimer <= 0f)
                {
                    _sealPopping = false;
                    _sealLayer.gameObject.SetActive(false);
                }
                return;
            }

            for (int r = 0; r < 2; r++)
            {
                SealRing ring = _rings[r];
                if (!ring.Root.gameObject.activeSelf) continue;
                if (ring.PunchTimer > 0f)
                {
                    ring.PunchTimer = Mathf.Max(0f, ring.PunchTimer - dt);
                    float s = Host.ReducedMotion ? 1f : Mathf.Lerp(1f, 1.12f, ring.PunchTimer / SealPunchDuration);
                    ring.RingArt.localScale = new Vector3(s, s, 1f);
                }
            }
        }

        private void OnSpeedPressed()
        {
            SetSpeed(_speed >= 2 ? 1 : 2);
            ToggleSpeed?.Invoke();
        }

        private void UpdateSpeedVisual()
        {
            // Show the speed the next tap selects.
            _speedText.text = _speed == 2 ? "x1" : "x2";
        }

        private static void SetRingSize(SealRing ring, float size)
        {
            if (Mathf.Approximately(ring.Size, size)) return;
            ring.Size = size;
            ring.Root.sizeDelta = new Vector2(size, size);
            ring.LikesIcon.rectTransform.sizeDelta = Vector2.one * (size * 0.42f);
            ring.Plaque.anchoredPosition = Vector2.down * (size * 0.42f + 7f);
        }

        private void PositionAtWorld(Camera cam, RectTransform rt, Vector3 worldPos)
        {
            Vector3 screenPos = cam.WorldToScreenPoint(worldPos);
            Vector2 localPos;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_sealLayer, screenPos, cam, out localPos);
            rt.localPosition = localPos;
        }

        private static string GetFactionPart(Faction faction)
        {
            switch (faction)
            {
                case Faction.Grove: return "icon_faction_grove";
                case Faction.Frost: return "icon_faction_frost";
                default: return "icon_faction_ember";
            }
        }

        private static Sprite BuildCircleSprite(int size, bool ring = false)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var px = new Color32[size * size];
            float c = (size - 1) * 0.5f;
            float r = size * 0.5f - 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - c;
                    float dy = y - c;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (ring) d = Mathf.Abs(d - size * 0.31f) + r - size * 0.06f;
                    byte a = (byte)Mathf.RoundToInt(Mathf.Clamp01(r - d + 0.5f) * 255f);
                    px[y * size + x] = new Color32(255, 255, 255, a);
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
