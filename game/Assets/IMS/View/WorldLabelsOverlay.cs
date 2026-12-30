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
        public float SideSign;
        public float Elapsed;
        public float Duration;
        public bool Active;
    }

    public sealed class WorldLabelsOverlay
    {
        private readonly RectTransform _container;
        private readonly List<WorldLabelEntry> _labels = new List<WorldLabelEntry>();
        private readonly List<UnitBarEntry> _unitBars = new List<UnitBarEntry>();
        private readonly List<FloatingTextEntry> _floaters = new List<FloatingTextEntry>();
        private readonly Dictionary<int, bool> _floaterSideToggle = new Dictionary<int, bool>();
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
            entry.Background.color = darkStyle ? GreyPalette.LabelBgEnemy : GreyPalette.LabelBg;
            entry.Label.color = darkStyle ? GreyPalette.TextLight : GreyPalette.TextDark;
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
            for (int i = 0; i < _floaters.Count; i++)
            {
                if (!_floaters[i].Active)
                {
                    fx = _floaters[i];
                    break;
                }
            }
            if (fx == null)
            {
                if (_floaters.Count >= 16)
                {
                    fx = _floaters[0];
                }
                else
                {
                    fx = CreateFloaterEntry(_floaters.Count);
                    _floaters.Add(fx);
                }
            }

            // Alternate sideways offset left/right per squad so numbers never stack.
            int squadKey = Mathf.RoundToInt(worldPos.x * 2f) * 100 + Mathf.RoundToInt(worldPos.z * 2f);
            bool rightNext;
            _floaterSideToggle.TryGetValue(squadKey, out rightNext);
            _floaterSideToggle[squadKey] = !rightNext;
            float sideSign = rightNext ? 1f : -1f;
            Vector3 offsetPos = worldPos + new Vector3(sideSign * 0.16f, 0f, 0f);

            // Larger (32) for damage of 8 or more; 24 otherwise.
            int fontSize = (kind == FloaterKind.Hit || kind == FloaterKind.Hurt) && ParseDamageValue(text) >= 8 ? 32 : 24;

            fx.Active = true;
            fx.WorldPos = offsetPos;
            fx.Target = target;
            fx.SideSign = sideSign;
            fx.Elapsed = 0f;
            fx.Duration = Mathf.Max(0.15f, duration);
            fx.Label.fontSize = fontSize;
            fx.Label.text = text;
            fx.Label.color = FloaterColor(kind);
            fx.Rect.localScale = Vector3.one;
            fx.Root.SetActive(true);
            PositionAtWorld(cam, fx.Rect, offsetPos);
        }

        public void TickFloaters(Camera cam, float dt, bool reducedMotion)
        {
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
                if (reducedMotion)
                {
                    driftY = 0f;
                }
                else
                {
                    // Arc up quickly then settle gently.
                    driftY = t < 0.40f
                        ? Mathf.Sin((t / 0.40f) * Mathf.PI * 0.5f) * 0.32f
                        : 0.32f - 0.12f * Mathf.Pow((t - 0.40f) / 0.60f, 2f);
                }
                if (fx.Target != null && fx.Target.gameObject.activeSelf)
                    fx.WorldPos = fx.Target.position + new Vector3(fx.SideSign * 0.16f, 1.45f, 0f);
                PositionAtWorld(cam, fx.Rect, fx.WorldPos + new Vector3(0f, driftY, 0f));
                float alpha = Mathf.Clamp01((1f - t) * 2.5f);
                // A quick swell on landing, then still while it is read.
                float swell = reducedMotion ? 1f : 1f + 0.35f * Mathf.Max(0f, 1f - fx.Elapsed / 0.12f);
                fx.Rect.localScale = new Vector3(swell, swell, 1f);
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
            _floaterSideToggle.Clear();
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
            for (int i = 0; i < _floaters.Count; i++)
            {
                if (_floaters[i].Active)
                {
                    PositionAtWorld(cam, _floaters[i].Rect, _floaters[i].WorldPos);
                }
            }
        }

        private void PositionAtWorld(Camera cam, RectTransform rect, Vector3 worldPos)
        {
            Vector3 screenPos = cam.WorldToScreenPoint(worldPos);
            Vector2 localPos;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_container, screenPos, cam, out localPos);
            rect.localPosition = localPos;
        }

        private WorldLabelEntry CreateLabelEntry(int index)
        {
            Image bg = GreyUiFactory.CreateBox("UnitLabel_" + index, _container, GreyPalette.LabelBg, true, false);
            RectTransform rt = bg.rectTransform;
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(76f, 28f);

            Text txt = GreyUiFactory.CreateText("Txt", rt, string.Empty, 8, TextAnchor.MiddleCenter, GreyPalette.TextDark, FontStyle.Bold);
            txt.rectTransform.anchorMin = Vector2.zero;
            txt.rectTransform.anchorMax = Vector2.one;
            txt.rectTransform.offsetMin = new Vector2(2f, 1f);
            txt.rectTransform.offsetMax = new Vector2(-2f, -1f);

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
