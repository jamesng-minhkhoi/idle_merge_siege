using System.Collections.Generic;
using IMS.Domain;
using UnityEngine;
using UnityEngine.UI;

namespace IMS.View
{
    public sealed class WorldLabelEntry
    {
        public GameObject Root;
        public Image Background;
        public Text Label;
        public RectTransform Rect;
        public Vector3 WorldPos;
        public bool Active;
    }

    public sealed class UnitBarEntry
    {
        public GameObject Root;
        public RectTransform Rect;
        public Image ShapeIcon;
        public RectTransform HpFill;
        public Image HpFillImage;
        public RectTransform ShieldFill;
        public Image[] Pips;
        public Vector3 WorldPos;
        public bool Active;
    }

    public enum FloaterKind { Hit, Hurt, Good, Guard }

    public sealed class FloatingTextEntry
    {
        public GameObject Root;
        public Text Label;
        public RectTransform Rect;
        public Vector3 WorldPos;
        public Transform Target;
        public Vector3 TargetOffset;
        public Vector2 CanvasOffset;
        public Vector2 BaseSize;
        public Vector2 BoxSize;
        public float SideSign;
        public float LastDriftY;
        public float Elapsed;
        public float Duration;
        public bool IsWord;
        public bool Active;
    }

    public sealed class WorldLabelsOverlay
    {
        private const int MaxFloaters = 16;
        private const int MaxPlaceTries = 16;
        private const float NumberDuration = 0.60f;
        private const float WordDuration = 0.65f;
        private const float PopDuration = 0.12f;
        private const float PopScaleStart = 1.25f;
        private const float NumberRiseWorld = 0.20f;
        private const float FloaterGapX = 6f;
        private const float FloaterGapY = 6f;
        private const float ScreenMargin = 6f;
        private const float DefaultHeadOffsetY = 1.45f;

        private readonly RectTransform _container;
        private readonly List<WorldLabelEntry> _labels = new List<WorldLabelEntry>();
        private readonly List<UnitBarEntry> _unitBars = new List<UnitBarEntry>();
        private readonly List<FloatingTextEntry> _floaters = new List<FloatingTextEntry>();
        private bool _nextSideRight = true;
        private Font _floaterFont;
        private int _usedLabels;
        private int _usedBars;

        private static Sprite _emberShape;
        private static Sprite _groveShape;
        private static Sprite _frostShape;

        private static readonly Color PlayerHpColor = new Color(0.97f, 0.94f, 0.84f, 1f);
        private static readonly Color EnemyHpColor = new Color(0.86f, 0.36f, 0.28f, 1f);
        private static readonly Color HurtColor = new Color(1.00f, 0.66f, 0.56f, 1f);
        private static readonly Color ShieldBarColor = new Color(0.68f, 0.90f, 1.00f, 1f);
        private static readonly Color BarTrackColor = new Color(0.11f, 0.10f, 0.10f, 0.92f);
        private static readonly Color PipOnPlayer = new Color(0.98f, 0.90f, 0.56f, 1f);
        private static readonly Color PipOnEnemy = new Color(0.90f, 0.64f, 0.54f, 1f);
        private static readonly Color PipOff = new Color(0.22f, 0.20f, 0.20f, 0.55f);

        public RectTransform Container { get { return _container; } }
        public int LabelPoolSize { get { return _labels.Count; } }
        public int UnitBarPoolSize { get { return _unitBars.Count; } }
        public int FloaterPoolSize { get { return _floaters.Count; } }

        public WorldLabelsOverlay(Transform parent)
        {
            _container = GreyUiFactory.CreateRect("WorldLabelsOverlay", parent);
            _container.anchorMin = Vector2.zero;
            _container.anchorMax = Vector2.one;
            _container.offsetMin = Vector2.zero;
            _container.offsetMax = Vector2.zero;
            EnsureShapeSprites();
        }

        public void BeginFrame()
        {
            _usedLabels = 0;
            _usedBars = 0;
        }

        public void PlaceLabel(Camera cam, Vector3 worldPos, string text, bool darkStyle, float width = 76f, float height = 28f)
        {
            if (cam == null)
            {
                return;
            }
            WorldLabelEntry entry;
            if (_usedLabels < _labels.Count)
            {
                entry = _labels[_usedLabels];
            }
            else
            {
                entry = CreateLabelEntry(_labels.Count);
                _labels.Add(entry);
            }
            _usedLabels++;

            entry.Active = true;
            entry.WorldPos = worldPos;
            entry.Root.SetActive(true);
            entry.Rect.sizeDelta = new Vector2(width, height);
            entry.Background.color = PaintedLook.PaintedInterface
                ? (darkStyle ? new Color(1f, 0.90f, 0.88f, 1f) : Color.white)
                : (darkStyle ? GreyPalette.LabelBgEnemy : GreyPalette.LabelBg);
            entry.Label.color = PaintedLook.PaintedInterface
                ? (Color)PaintedUi.InkLight
                : (darkStyle ? GreyPalette.TextLight : GreyPalette.TextDark);
            entry.Label.text = text;
            PositionAtWorld(cam, entry.Rect, worldPos);
        }

        public void PlaceUnitBar(
            Camera cam,
            Vector3 footWorldPos,
            Faction faction,
            int tier,
            int hp,
            int maxHp,
            int shield,
            bool isEnemy)
        {
            if (cam == null)
            {
                return;
            }
            UnitBarEntry entry;
            if (_usedBars < _unitBars.Count)
            {
                entry = _unitBars[_usedBars];
            }
            else
            {
                entry = CreateUnitBarEntry(_unitBars.Count);
                _unitBars.Add(entry);
            }
            _usedBars++;

            entry.Active = true;
            entry.WorldPos = footWorldPos;
            if (!entry.Root.activeSelf)
            {
                entry.Root.SetActive(true);
            }

            // Faction shape badge (distinct silhouette & clear colour contrast even at phone size).
            entry.ShapeIcon.sprite = GetFactionSprite(faction);
            switch (faction)
            {
                case Faction.Ember:
                    entry.ShapeIcon.color = new Color(0.98f, 0.52f, 0.26f, 1f);
                    break;
                case Faction.Grove:
                    entry.ShapeIcon.color = new Color(0.50f, 0.86f, 0.36f, 1f);
                    break;
                default:
                    entry.ShapeIcon.color = new Color(0.52f, 0.86f, 1.00f, 1f);
                    break;
            }

            float safeMax = Mathf.Max(1, maxHp);
            float hpRatio = Mathf.Clamp01(hp / safeMax);
            float shdRatio = shield > 0 ? Mathf.Clamp01(shield / safeMax) : 0f;

            entry.HpFillImage.color = isEnemy ? EnemyHpColor : PlayerHpColor;
            entry.HpFill.anchorMin = Vector2.zero;
            entry.HpFill.anchorMax = new Vector2(hpRatio, 1f);
            entry.HpFill.offsetMin = Vector2.zero;
            entry.HpFill.offsetMax = Vector2.zero;

            if (shdRatio > 0f)
            {
                float sEnd = Mathf.Clamp01(hpRatio + shdRatio);
                float sStart = Mathf.Max(0f, sEnd - shdRatio);
                entry.ShieldFill.gameObject.SetActive(true);
                entry.ShieldFill.anchorMin = new Vector2(sStart, 0f);
                entry.ShieldFill.anchorMax = new Vector2(sEnd, 1f);
                entry.ShieldFill.offsetMin = Vector2.zero;
                entry.ShieldFill.offsetMax = Vector2.zero;
            }
            else if (entry.ShieldFill.gameObject.activeSelf)
            {
                entry.ShieldFill.gameObject.SetActive(false);
            }

            int clampedTier = Mathf.Clamp(tier, 1, 5);
            Color pipOn = isEnemy ? PipOnEnemy : PipOnPlayer;
            for (int i = 0; i < entry.Pips.Length; i++)
            {
                entry.Pips[i].color = i < clampedTier ? pipOn : PipOff;
            }

            PositionAtWorld(cam, entry.Rect, footWorldPos);
        }

        public void EndFrame()
        {
            for (int i = _usedLabels; i < _labels.Count; i++)
            {
                if (_labels[i].Active)
                {
                    _labels[i].Active = false;
                    _labels[i].Root.SetActive(false);
                }
            }
            for (int i = _usedBars; i < _unitBars.Count; i++)
            {
                if (_unitBars[i].Active)
                {
                    _unitBars[i].Active = false;
                    _unitBars[i].Root.SetActive(false);
                }
            }
        }

        public void ClearLabels()
        {
            _usedLabels = 0;
            _usedBars = 0;
            EndFrame();
        }

        public void SpawnFloater(Camera cam, Vector3 worldPos, string text, float duration = 0.70f, FloaterKind kind = FloaterKind.Hit, Transform target = null)
        {
            FloatingTextEntry fx = null;
            FloatingTextEntry oldest = null;
            for (int i = 0; i < _floaters.Count; i++)
            {
                FloatingTextEntry candidate = _floaters[i];
                if (!candidate.Active)
                {
                    fx = candidate;
                    break;
                }
                if (oldest == null || candidate.Elapsed > oldest.Elapsed)
                {
                    oldest = candidate;
                }
            }
            if (fx == null)
            {
                if (_floaters.Count >= MaxFloaters)
                {
                    fx = oldest;
                }
                else
                {
                    fx = CreateFloaterEntry(_floaters.Count);
                    _floaters.Add(fx);
                }
            }

            // Mark inactive before resolving overlap so a recycled entry never blocks itself.
            fx.Active = false;

            bool isWord = IsWordFloater(text);
            // Larger (32) for damage of 8 or more; 24 otherwise.
            int fontSize = (kind == FloaterKind.Hit || kind == FloaterKind.Hurt) && ParseDamageValue(text) >= 8 ? 32 : 24;

            fx.Label.fontSize = fontSize;
            fx.Label.text = text;
            fx.Label.color = FloaterColor(kind);

            Vector2 baseSize = MeasureFloaterSize(fx.Label, text, fontSize);
            Vector2 boxSize = isWord ? baseSize : baseSize * PopScaleStart;
            fx.Rect.sizeDelta = baseSize;
            fx.Rect.localScale = Vector3.one;

            Vector3 targetOffset = Vector3.zero;
            Vector3 anchorWorld = worldPos;
            if (target != null)
            {
                targetOffset = worldPos - target.position;
                if (Mathf.Abs(targetOffset.y) < 0.05f)
                {
                    targetOffset.y = DefaultHeadOffsetY;
                }
                anchorWorld = target.position + targetOffset;
            }

            Rect bounds = _container.rect;
            bool hasBounds = bounds.width > 1f && bounds.height > 1f;
            Vector2 baseCanvas = WorldToCanvasPoint(cam, anchorWorld);
            Vector2 clampedBase = ClampToBounds(baseCanvas, boxSize, hasBounds, bounds);
            Vector2 resolvedCanvas = ResolveNonOverlappingCanvasPos(fx, baseCanvas, boxSize, hasBounds, bounds);
            float dx = resolvedCanvas.x - clampedBase.x;

            fx.WorldPos = anchorWorld;
            fx.Target = target;
            fx.TargetOffset = targetOffset;
            fx.CanvasOffset = resolvedCanvas - baseCanvas;
            fx.BaseSize = baseSize;
            fx.BoxSize = boxSize;
            fx.SideSign = Mathf.Abs(dx) > 1f ? (dx > 0f ? 1f : -1f) : 0f;
            fx.LastDriftY = 0f;
            fx.Elapsed = 0f;
            fx.Duration = isWord ? WordDuration : NumberDuration;
            fx.IsWord = isWord;
            fx.Rect.localPosition = resolvedCanvas;
            fx.Active = true;
            fx.Root.SetActive(true);
        }

        public void TickFloaters(Camera cam, float dt, bool reducedMotion)
        {
            Rect bounds = _container.rect;
            bool hasBounds = bounds.width > 1f && bounds.height > 1f;

            for (int i = 0; i < _floaters.Count; i++)
            {
                FloatingTextEntry fx = _floaters[i];
                if (!fx.Active)
                {
                    continue;
                }
                fx.Elapsed += dt;
                if (fx.Elapsed >= fx.Duration)
                {
                    fx.Active = false;
                    fx.Root.SetActive(false);
                    continue;
                }
                float t = fx.Elapsed / fx.Duration;
                float driftY;
                if (reducedMotion || fx.IsWord)
                {
                    driftY = 0f;
                }
                else
                {
                    // Gentle ease-out rise so numbers lift slightly without drifting off.
                    float inv = 1f - t;
                    driftY = (1f - inv * inv) * NumberRiseWorld;
                }
                fx.LastDriftY = driftY;
                if (fx.Target != null && fx.Target.gameObject.activeSelf)
                {
                    fx.WorldPos = fx.Target.position + fx.TargetOffset;
                }
                Vector2 canvasPos = WorldToCanvasPoint(cam, fx.WorldPos + new Vector3(0f, driftY, 0f)) + fx.CanvasOffset;
                fx.Rect.localPosition = ClampToBounds(canvasPos, fx.BoxSize, hasBounds, bounds);
                float alpha = Mathf.Clamp01((1f - t) * 2.5f);
                // Numbers pop from 1.25 to 1.0 in the first 0.12 s; words and reduced motion stay at 1.0.
                float pop = (reducedMotion || fx.IsWord)
                    ? 1f
                    : 1f + (PopScaleStart - 1f) * Mathf.Clamp01(1f - fx.Elapsed / PopDuration);
                fx.Rect.localScale = new Vector3(pop, pop, 1f);
                Color c = fx.Label.color;
                c.a = alpha;
                fx.Label.color = c;
            }
        }

        public void ClearFloaters()
        {
            for (int i = 0; i < _floaters.Count; i++)
            {
                _floaters[i].Active = false;
                _floaters[i].Root.SetActive(false);
            }
            _nextSideRight = true;
        }

        public void ReprojectAll(Camera cam)
        {
            if (cam == null)
            {
                return;
            }
            for (int i = 0; i < _usedLabels && i < _labels.Count; i++)
            {
                if (_labels[i].Active)
                {
                    PositionAtWorld(cam, _labels[i].Rect, _labels[i].WorldPos);
                }
            }
            for (int i = 0; i < _usedBars && i < _unitBars.Count; i++)
            {
                if (_unitBars[i].Active)
                {
                    PositionAtWorld(cam, _unitBars[i].Rect, _unitBars[i].WorldPos);
                }
            }
            Rect bounds = _container.rect;
            bool hasBounds = bounds.width > 1f && bounds.height > 1f;
            for (int i = 0; i < _floaters.Count; i++)
            {
                FloatingTextEntry fx = _floaters[i];
                if (fx.Active)
                {
                    Vector2 canvasPos = WorldToCanvasPoint(cam, fx.WorldPos + new Vector3(0f, fx.LastDriftY, 0f)) + fx.CanvasOffset;
                    fx.Rect.localPosition = ClampToBounds(canvasPos, fx.BoxSize, hasBounds, bounds);
                }
            }
        }

        private Vector2 WorldToCanvasPoint(Camera cam, Vector3 worldPos)
        {
            if (cam == null)
            {
                return Vector2.zero;
            }
            Vector3 screenPos = cam.WorldToScreenPoint(worldPos);
            Vector2 localPos;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_container, screenPos, cam, out localPos);
            return localPos;
        }

        private void PositionAtWorld(Camera cam, RectTransform rect, Vector3 worldPos)
        {
            if (cam == null)
            {
                return;
            }
            rect.localPosition = WorldToCanvasPoint(cam, worldPos);
        }

        private Vector2 ResolveNonOverlappingCanvasPos(
            FloatingTextEntry self,
            Vector2 anchorPos,
            Vector2 newSize,
            bool hasBounds,
            Rect bounds)
        {
            Vector2 clampedAnchor = ClampToBounds(anchorPos, newSize, hasBounds, bounds);
            FloatingTextEntry blocker = FindOverlappingFloater(self, clampedAnchor, newSize);
            if (blocker == null)
            {
                return clampedAnchor;
            }

            float firstSign = _nextSideRight ? 1f : -1f;
            _nextSideRight = !_nextSideRight;

            Vector2 bPos = blocker.Rect.localPosition;
            Vector2 bSize = blocker.BoxSize;
            float sideDistX = (bSize.x + newSize.x) * 0.5f + FloaterGapX;
            float aboveDistY = (bSize.y + newSize.y) * 0.5f + FloaterGapY;
            float stepX = newSize.x + FloaterGapX;
            float stepY = newSize.y + FloaterGapY;

            Vector2 bestFallback = clampedAnchor;
            int bestOverlaps = CountOverlappingFloaters(self, clampedAnchor, newSize);

            for (int attempt = 0; attempt < MaxPlaceTries; attempt++)
            {
                Vector2 candidate;
                if (attempt == 0)
                {
                    // Beside blocker on preferred alternating side (right or left).
                    candidate = new Vector2(bPos.x + firstSign * sideDistX, bPos.y);
                }
                else if (attempt == 1)
                {
                    // Beside blocker on opposite side.
                    candidate = new Vector2(bPos.x - firstSign * sideDistX, bPos.y);
                }
                else if (attempt <= 13)
                {
                    // Rows above blocker: center, preferred side, opposite side.
                    int extra = attempt - 2;
                    int row = extra / 3;
                    int col = extra % 3;
                    float xOffset = col == 0 ? 0f : (col == 1 ? firstSign : -firstSign) * sideDistX;
                    candidate = new Vector2(bPos.x + xOffset, bPos.y + aboveDistY + row * stepY);
                }
                else
                {
                    // Wider beside slots on blocker's row.
                    float wideSign = attempt == 14 ? firstSign : -firstSign;
                    candidate = new Vector2(bPos.x + wideSign * (sideDistX + stepX), bPos.y);
                }

                candidate = ClampToBounds(candidate, newSize, hasBounds, bounds);
                int overlaps = CountOverlappingFloaters(self, candidate, newSize);
                if (overlaps == 0)
                {
                    return candidate;
                }
                if (overlaps < bestOverlaps)
                {
                    bestOverlaps = overlaps;
                    bestFallback = candidate;
                }
            }

            return bestFallback;
        }

        private FloatingTextEntry FindOverlappingFloater(FloatingTextEntry self, Vector2 pos, Vector2 size)
        {
            for (int i = 0; i < _floaters.Count; i++)
            {
                FloatingTextEntry other = _floaters[i];
                if (!other.Active || other == self)
                {
                    continue;
                }
                Vector2 otherPos = other.Rect.localPosition;
                if (RectsOverlap(pos, size, otherPos, other.BoxSize))
                {
                    return other;
                }
            }
            return null;
        }

        private int CountOverlappingFloaters(FloatingTextEntry self, Vector2 pos, Vector2 size)
        {
            int count = 0;
            for (int i = 0; i < _floaters.Count; i++)
            {
                FloatingTextEntry other = _floaters[i];
                if (!other.Active || other == self)
                {
                    continue;
                }
                Vector2 otherPos = other.Rect.localPosition;
                if (RectsOverlap(pos, size, otherPos, other.BoxSize))
                {
                    count++;
                }
            }
            return count;
        }

        private static bool RectsOverlap(Vector2 aPos, Vector2 aSize, Vector2 bPos, Vector2 bSize)
        {
            float halfW = (aSize.x + bSize.x) * 0.5f;
            float halfH = (aSize.y + bSize.y) * 0.5f;
            return Mathf.Abs(aPos.x - bPos.x) < halfW && Mathf.Abs(aPos.y - bPos.y) < halfH;
        }

        private static Vector2 ClampToBounds(Vector2 pos, Vector2 size, bool hasBounds, Rect bounds)
        {
            if (!hasBounds)
            {
                return pos;
            }
            float halfW = size.x * 0.5f;
            float halfH = size.y * 0.5f;
            float minX = bounds.xMin + halfW + ScreenMargin;
            float maxX = bounds.xMax - halfW - ScreenMargin;
            float minY = bounds.yMin + halfH + ScreenMargin;
            float maxY = bounds.yMax - halfH - ScreenMargin;
            pos.x = minX > maxX ? bounds.center.x : Mathf.Clamp(pos.x, minX, maxX);
            pos.y = minY > maxY ? bounds.center.y : Mathf.Clamp(pos.y, minY, maxY);
            return pos;
        }

        private static bool IsWordFloater(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return false;
            }
            for (int i = 0; i < text.Length; i++)
            {
                if (char.IsLetter(text[i]))
                {
                    return true;
                }
            }
            return false;
        }

        private static Vector2 MeasureFloaterSize(Text label, string text, int fontSize)
        {
            float w = 0f;
            float h = 0f;
            if (label != null && label.font != null && !string.IsNullOrEmpty(text))
            {
                w = label.preferredWidth;
                h = label.preferredHeight;
            }
            if (w <= 1f)
            {
                int len = string.IsNullOrEmpty(text) ? 1 : text.Length;
                w = len * fontSize * 0.62f;
            }
            if (h <= 1f)
            {
                h = fontSize * 1.15f;
            }
            return new Vector2(w + FloaterGapX, h + FloaterGapY);
        }

        private WorldLabelEntry CreateLabelEntry(int index)
        {
            Image bg = GreyUiFactory.CreateBox("UnitLabel_" + index, _container, GreyPalette.LabelBg, true, false);
            RectTransform rt = bg.rectTransform;
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(76f, 28f);

            bool painted = PaintedLook.PaintedInterface;
            int fontSize = painted ? 11 : 8;
            if (painted)
            {
                PaintedUi.ApplySliced(bg, "pill_dark");
                bg.color = Color.white;
            }

            Text txt = GreyUiFactory.CreateText("Txt", rt, string.Empty, fontSize, TextAnchor.MiddleCenter,
                painted ? (Color)PaintedUi.InkLight : GreyPalette.TextDark, FontStyle.Bold);
            if (painted)
            {
                txt.resizeTextForBestFit = true;
                txt.resizeTextMinSize = PaintedLook.World3D ? 10 : 9;
                txt.resizeTextMaxSize = 11;
            }
            txt.rectTransform.anchorMin = Vector2.zero;
            txt.rectTransform.anchorMax = Vector2.one;
            txt.rectTransform.offsetMin = new Vector2(painted ? 6f : 2f, 2f);
            txt.rectTransform.offsetMax = new Vector2(painted ? -6f : -2f, -2f);

            return new WorldLabelEntry
            {
                Root = bg.gameObject,
                Background = bg,
                Label = txt,
                Rect = rt,
                Active = false
            };
        }

        private UnitBarEntry CreateUnitBarEntry(int index)
        {
            RectTransform root = GreyUiFactory.CreateRect("UnitBar_" + index, _container);
            root.anchorMin = new Vector2(0.5f, 0.5f);
            root.anchorMax = new Vector2(0.5f, 0.5f);
            root.pivot = new Vector2(0.5f, 0.5f);
            root.sizeDelta = new Vector2(54f, 14f);

            // Faction shape badge on the left
            RectTransform iconRt = GreyUiFactory.CreateRect("Shape", root);
            iconRt.anchorMin = new Vector2(0f, 0.5f);
            iconRt.anchorMax = new Vector2(0f, 0.5f);
            iconRt.pivot = new Vector2(0f, 0.5f);
            iconRt.anchoredPosition = new Vector2(0f, 1f);
            iconRt.sizeDelta = new Vector2(11f, 11f);
            Image shapeImg = iconRt.gameObject.AddComponent<Image>();
            shapeImg.raycastTarget = false;

            // HP bar track
            RectTransform track = GreyUiFactory.CreateRect("Track", root);
            track.anchorMin = new Vector2(0f, 1f);
            track.anchorMax = new Vector2(1f, 1f);
            track.pivot = new Vector2(0.5f, 1f);
            track.offsetMin = new Vector2(13f, -7f);
            track.offsetMax = new Vector2(0f, -1f);
            Image trackImg = track.gameObject.AddComponent<Image>();
            trackImg.color = BarTrackColor;
            trackImg.raycastTarget = false;

            RectTransform hpFill = GreyUiFactory.CreateRect("HpFill", track);
            Image hpImg = hpFill.gameObject.AddComponent<Image>();
            hpImg.color = PlayerHpColor;
            hpImg.raycastTarget = false;

            RectTransform shdFill = GreyUiFactory.CreateRect("ShieldFill", track);
            Image shdImg = shdFill.gameObject.AddComponent<Image>();
            shdImg.color = ShieldBarColor;
            shdImg.raycastTarget = false;
            shdFill.gameObject.SetActive(false);

            // Tier pips (1..5) directly under HP bar
            var pips = new Image[5];
            for (int i = 0; i < 5; i++)
            {
                RectTransform pipRt = GreyUiFactory.CreateRect("Pip_" + i, root);
                pipRt.anchorMin = new Vector2(0f, 0f);
                pipRt.anchorMax = new Vector2(0f, 0f);
                pipRt.pivot = new Vector2(0f, 0f);
                pipRt.anchoredPosition = new Vector2(13f + i * 7.8f, 0f);
                pipRt.sizeDelta = new Vector2(6.2f, 3.6f);
                Image pipImg = pipRt.gameObject.AddComponent<Image>();
                pipImg.color = PipOff;
                pipImg.raycastTarget = false;
                pips[i] = pipImg;
            }

            return new UnitBarEntry
            {
                Root = root.gameObject,
                Rect = root,
                ShapeIcon = shapeImg,
                HpFill = hpFill,
                HpFillImage = hpImg,
                ShieldFill = shdFill,
                Pips = pips,
                Active = false
            };
        }

        private static Color FloaterColor(FloaterKind kind)
        {
            switch (kind)
            {
                case FloaterKind.Hurt: return HurtColor;
                case FloaterKind.Good: return Ink.ChalkGold;
                case FloaterKind.Guard: return ShieldBarColor;
                default: return Ink.Linen;
            }
        }

        private static int ParseDamageValue(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return 0;
            }
            int value = 0;
            bool found = false;
            for (int i = 0; i < text.Length; i++)
            {
                char ch = text[i];
                if (ch >= '0' && ch <= '9')
                {
                    found = true;
                    value = value * 10 + (ch - '0');
                }
                else if (found)
                {
                    break;
                }
            }
            return value;
        }

        private Font GetFloaterFont()
        {
            if (_floaterFont == null)
            {
                Font title;
                Font body;
                UiKit.PickFonts("en", out title, out body);
                _floaterFont = title != null ? title : GreyUiFactory.DefaultFont;
            }
            return _floaterFont;
        }

        private FloatingTextEntry CreateFloaterEntry(int index)
        {
            RectTransform rt = GreyUiFactory.CreateRect("Floater_" + index, _container);
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(110f, 44f);

            Text txt = GreyUiFactory.CreateText("Txt", rt, string.Empty, 24, TextAnchor.MiddleCenter, Ink.Linen, FontStyle.Bold);
            txt.font = GetFloaterFont();
            txt.horizontalOverflow = HorizontalWrapMode.Overflow;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.rectTransform.anchorMin = Vector2.zero;
            txt.rectTransform.anchorMax = Vector2.one;
            txt.rectTransform.offsetMin = Vector2.zero;
            txt.rectTransform.offsetMax = Vector2.zero;
            Outline line = txt.gameObject.AddComponent<Outline>();
            line.effectColor = Ink.Dark;
            line.effectDistance = new Vector2(1.6f, -1.6f);

            return new FloatingTextEntry
            {
                Root = rt.gameObject,
                Label = txt,
                Rect = rt,
                Active = false
            };
        }

        private static Sprite GetFactionSprite(Faction faction)
        {
            EnsureShapeSprites();
            switch (faction)
            {
                case Faction.Ember: return _emberShape;
                case Faction.Grove: return _groveShape;
                case Faction.Frost: return _frostShape;
                default: return _emberShape;
            }
        }

        private static void EnsureShapeSprites()
        {
            if (_emberShape != null && _groveShape != null && _frostShape != null)
            {
                return;
            }
            _emberShape = BuildShapeSprite("Shape_Ember", 0);
            _groveShape = BuildShapeSprite("Shape_Grove", 1);
            _frostShape = BuildShapeSprite("Shape_Frost", 2);
        }

        private static Sprite BuildShapeSprite(string name, int kind)
        {
            const int sz = 16;
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false)
            {
                name = name,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var px = new Color32[sz * sz];
            Color32 white = new Color32(255, 255, 255, 255);
            Color32 clear = new Color32(0, 0, 0, 0);

            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float u = (x + 0.5f) / sz;
                    float v = (y + 0.5f) / sz;
                    bool inside;
                    if (kind == 0)
                    {
                        // Triangle (Ember flame)
                        inside = v >= 0.08f && v <= 0.94f && Mathf.Abs(u - 0.5f) <= (0.94f - v) * 0.55f;
                    }
                    else if (kind == 1)
                    {
                        // Diamond (Grove leaf)
                        inside = (Mathf.Abs(u - 0.5f) + Mathf.Abs(v - 0.5f)) <= 0.44f;
                    }
                    else
                    {
                        // Square (Frost crystal)
                        inside = u >= 0.14f && u <= 0.86f && v >= 0.14f && v <= 0.86f;
                    }
                    px[y * sz + x] = inside ? white : clear;
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
