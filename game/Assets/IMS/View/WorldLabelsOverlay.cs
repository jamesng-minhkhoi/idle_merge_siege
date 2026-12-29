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

    public sealed class FloatingTextEntry
    {
        public GameObject Root;
        public Text Label;
        public RectTransform Rect;
        public Vector3 WorldPos;
        public float Elapsed;
        public float Duration;
        public bool Active;
    }

    public sealed class WorldLabelsOverlay
    {
        private readonly RectTransform _container;
        private readonly List<WorldLabelEntry> _labels = new List<WorldLabelEntry>();
        private readonly List<FloatingTextEntry> _floaters = new List<FloatingTextEntry>();
        private int _usedLabels;

        public RectTransform Container { get { return _container; } }
        public int LabelPoolSize { get { return _labels.Count; } }
        public int FloaterPoolSize { get { return _floaters.Count; } }

        public WorldLabelsOverlay(Transform parent)
        {
            _container = GreyUiFactory.CreateRect("WorldLabelsOverlay", parent);
            _container.anchorMin = Vector2.zero;
            _container.anchorMax = Vector2.one;
            _container.offsetMin = Vector2.zero;
            _container.offsetMax = Vector2.zero;
        }

        public void BeginFrame()
        {
            _usedLabels = 0;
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
        }

        public void ClearLabels()
        {
            _usedLabels = 0;
            EndFrame();
        }

        public void SpawnFloater(Camera cam, Vector3 worldPos, string text, float duration = 0.70f)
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

            fx.Active = true;
            fx.WorldPos = worldPos;
            fx.Elapsed = 0f;
            fx.Duration = Mathf.Max(0.15f, duration);
            fx.Label.text = text;
            fx.Root.SetActive(true);
            PositionAtWorld(cam, fx.Rect, worldPos);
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
                float driftY = reducedMotion ? 0f : t * 0.75f;
                PositionAtWorld(cam, fx.Rect, fx.WorldPos + new Vector3(0f, driftY, 0f));
                Color c = fx.Label.color;
                c.a = reducedMotion ? 1f : (1f - t * t);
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

        private FloatingTextEntry CreateFloaterEntry(int index)
        {
            Image bg = GreyUiFactory.CreateBox("Floater_" + index, _container, GreyPalette.LabelBg, true, false);
            RectTransform rt = bg.rectTransform;
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(56f, 20f);

            Text txt = GreyUiFactory.CreateText("Txt", rt, string.Empty, 11, TextAnchor.MiddleCenter, GreyPalette.TextDark, FontStyle.Bold);
            txt.rectTransform.anchorMin = Vector2.zero;
            txt.rectTransform.anchorMax = Vector2.one;
            txt.rectTransform.offsetMin = Vector2.zero;
            txt.rectTransform.offsetMax = Vector2.zero;

            return new FloatingTextEntry
            {
                Root = bg.gameObject,
                Label = txt,
                Rect = rt,
                Active = false
            };
        }
    }
}
