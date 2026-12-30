using System;
using IMS.App;
using IMS.Domain;
using UnityEngine;
using UnityEngine.UI;

namespace IMS.View
{
    /// <summary>
    /// Battle HUD (hud_field / hud_siege): non-blocking overlay with pause button,
    /// round speed button (1x / 2x), field banner, and world-anchored 8-segment seal ring(s).
    /// </summary>
    public sealed class BattleHud : UiScreen
    {
        private sealed class SealRing
        {
            public RectTransform Root;
            public RectTransform RingArt;
            public Image[] Segments = new Image[8];
            public RectTransform[] SegRects = new RectTransform[8];
            public Image LikesIcon;
            public bool[] Intact = new bool[8];
            public float[] FallTime = new float[8];
            public bool[] Falling = new bool[8];
            public Vector2[] FallDir = new Vector2[8];
            public float[] FallSpin = new float[8];
            public float PunchTimer;
            public float Size = 96f;
        }

        private const int SegmentCount = 8;
        private const float CrackDuration = 0.35f;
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
        private readonly Image _speedIcon;

        private int _speed = 1;
        private bool _hasLikes;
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

            // Speed button: btn_pause base at top right with warm disc covering pause bars + 1/2 chevron bit.
            SpeedButton = Kit.PartButton(_topBlock, "btn_pause", 304f, 12f, 44f, 44f, OnSpeedPressed, Shade.Hud);
            Image faceDisc = UiKit.Rect("FaceDisc", SpeedButton.Content).gameObject.AddComponent<Image>();
            UiKit.Stretch(faceDisc.rectTransform);
            faceDisc.rectTransform.offsetMin = new Vector2(8f, 8f);
            faceDisc.rectTransform.offsetMax = new Vector2(-8f, -8f);
            faceDisc.sprite = BuildCircleSprite(32);
            faceDisc.color = new Color32(0x7B, 0x56, 0x39, 0xFF);
            faceDisc.raycastTarget = false;

            RectTransform iconRt = Kit.Box("SpeedIcon", SpeedButton.Content, 10f, 10f, 24f, 24f);
            _speedIcon = iconRt.gameObject.AddComponent<Image>();
            _speedIcon.preserveAspect = true;
            _speedIcon.raycastTarget = false;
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
                RingArt = art,
                Size = size
            };

            // 8 wax segments (seal_seg_* have NO shadow sprite)
            for (int i = 0; i < SegmentCount; i++)
            {
                RectTransform srt = UiKit.Rect("Seg_" + i, art);
                UiKit.Stretch(srt);
                Image simg = srt.gameObject.AddComponent<Image>();
                simg.sprite = UiKit.Sprite("seal_seg_" + i);
                simg.raycastTarget = false;

                float angleRad = (90f - i * 45f) * Mathf.Deg2Rad;
                ring.Segments[i] = simg;
                ring.SegRects[i] = srt;
                ring.Intact[i] = true;
                ring.Falling[i] = false;
                ring.FallTime[i] = 0f;
                ring.FallDir[i] = new Vector2(Mathf.Cos(angleRad) * 18f, Mathf.Sin(angleRad) * 14f - 20f);
                ring.FallSpin[i] = (i % 2 == 0 ? 1f : -1f) * 32f;
            }

            // Preferred faction emblem in center of the ring
            RectTransform lrt = UiKit.Rect("Likes", art);
            lrt.anchorMin = new Vector2(0.5f, 0.5f);
            lrt.anchorMax = new Vector2(0.5f, 0.5f);
            lrt.pivot = new Vector2(0.5f, 0.5f);
            lrt.sizeDelta = new Vector2(34f, 34f);
            Image limg = lrt.gameObject.AddComponent<Image>();
            limg.preserveAspect = true;
            limg.raycastTarget = false;
            limg.gameObject.SetActive(false);
            ring.LikesIcon = limg;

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

        public void SetSeal(float broken01, float secondBroken01, Faction? likes)
        {
            ApplyBroken(_rings[0], broken01);
            ApplyBroken(_rings[1], secondBroken01);

            _hasLikes = likes.HasValue;
            if (_hasLikes)
            {
                _rings[0].LikesIcon.sprite = UiKit.Sprite(GetFactionPart(likes.Value));
                _rings[0].LikesIcon.gameObject.SetActive(true);
            }
            else
            {
                _rings[0].LikesIcon.gameObject.SetActive(false);
            }
            _rings[1].LikesIcon.gameObject.SetActive(false);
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
                for (int i = 0; i < SegmentCount; i++)
                {
                    if (!ring.Falling[i]) continue;
                    if (Host.ReducedMotion)
                    {
                        ring.Falling[i] = false;
                        ring.Segments[i].gameObject.SetActive(false);
                        continue;
                    }
                    ring.FallTime[i] += dt;
                    float t = Mathf.Clamp01(ring.FallTime[i] / CrackDuration);
                    float yDrop = 48f * t * t;
                    Vector2 off = ring.FallDir[i] * t + new Vector2(0f, -yDrop);
                    ring.SegRects[i].anchoredPosition = off;
                    ring.SegRects[i].localRotation = Quaternion.Euler(0f, 0f, ring.FallSpin[i] * t);
                    Color c = ring.Segments[i].color;
                    c.a = 1f - t;
                    ring.Segments[i].color = c;
                    if (t >= 1f)
                    {
                        ring.Falling[i] = false;
                        ring.Segments[i].gameObject.SetActive(false);
                    }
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
            Sprite s = UiKit.Sprite(_speed >= 2 ? "bit_speed_2" : "bit_speed_1");
            _speedIcon.sprite = s;
            _speedIcon.enabled = s != null;
        }

        private void ApplyBroken(SealRing ring, float broken01)
        {
            int brokenCount = Mathf.Clamp(Mathf.FloorToInt(Mathf.Clamp01(broken01) * SegmentCount + 0.0001f), 0, SegmentCount);
            int intactCount = SegmentCount - brokenCount;
            for (int i = 0; i < SegmentCount; i++)
            {
                bool shouldBeIntact = i < intactCount;
                if (shouldBeIntact && !ring.Intact[i])
                {
                    ring.Intact[i] = true;
                    ring.Falling[i] = false;
                    ring.FallTime[i] = 0f;
                    ring.SegRects[i].anchoredPosition = Vector2.zero;
                    ring.SegRects[i].localRotation = Quaternion.identity;
                    Color c = ring.Segments[i].color;
                    c.a = 1f;
                    ring.Segments[i].color = c;
                    ring.Segments[i].gameObject.SetActive(true);
                }
                else if (!shouldBeIntact && ring.Intact[i])
                {
                    ring.Intact[i] = false;
                    if (Host.ReducedMotion)
                    {
                        ring.Falling[i] = false;
                        ring.Segments[i].gameObject.SetActive(false);
                    }
                    else
                    {
                        ring.Falling[i] = true;
                        ring.FallTime[i] = 0f;
                        ring.Segments[i].gameObject.SetActive(true);
                    }
                }
            }
        }

        private static void SetRingSize(SealRing ring, float size)
        {
            if (Mathf.Approximately(ring.Size, size)) return;
            ring.Size = size;
            ring.Root.sizeDelta = new Vector2(size, size);
            float scale = size / SingleRingSize;
            ring.LikesIcon.rectTransform.sizeDelta = new Vector2(34f * scale, 34f * scale);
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

        private static Sprite BuildCircleSprite(int size)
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
