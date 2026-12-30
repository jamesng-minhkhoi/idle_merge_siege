using System.Collections.Generic;
using IMS.Domain;
using UnityEngine;
using UnityEngine.UI;

namespace IMS.View
{
    /// <summary>
    /// Pooled world-anchored unit health bars using the war-table health_bar part,
    /// fill colour by side, faction symbol in dark disc, shield strip above, and rank pips.
    /// Same call pattern as WorldLabelsOverlay.BeginFrame / PlaceUnitBar / EndFrame / ReprojectAll.
    /// </summary>
    public sealed class UnitBars
    {
        private sealed class BarEntry
        {
            public GameObject Root;
            public RectTransform Rect;
            public Image FactionIcon;
            public RectTransform HpFill;
            public Image HpFillImage;
            public GameObject ShieldGroup;
            public RectTransform ShieldFill;
            public Image[] Pips;
            public Vector3 WorldPos;
            public bool Active;
        }

        private const float BarW = 54f;
        private const float BarH = 8f;
        private const float TrackInsetX = 3f;
        private const float TrackInsetY = 2f;

        private static readonly Color32 ShieldColor = new Color32(0xAE, 0xE6, 0xFF, 0xFF);
        private static readonly Color32 ShieldTrackColor = new Color32(0x1E, 0x16, 0x10, 0xC8);
        private static readonly Color32 DiscBgColor = new Color32(0x1E, 0x16, 0x10, 0xEB);
        private static readonly Color32 DiscRimColor = new Color32(0xC4, 0x93, 0x50, 0xC2);
        private static readonly Color32 PipOnPlayer = new Color32(0xF8, 0xE4, 0x8C, 0xFF);
        private static readonly Color32 PipOnEnemy = new Color32(0xE8, 0xA2, 0x8A, 0xFF);
        private static readonly Color32 PipOff = new Color32(0x36, 0x2C, 0x26, 0x8C);

        private static Sprite _circleSprite;

        private readonly RectTransform _container;
        private readonly List<BarEntry> _entries = new List<BarEntry>();
        private int _used;

        public RectTransform Container { get { return _container; } }
        public int PoolSize { get { return _entries.Count; } }

        public UnitBars(Transform parent)
        {
            _container = UiKit.Rect("UnitBars", parent);
            UiKit.Stretch(_container);
        }

        public void BeginFrame()
        {
            _used = 0;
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
            if (cam == null) return;

            BarEntry entry;
            if (_used < _entries.Count)
            {
                entry = _entries[_used];
            }
            else
            {
                entry = CreateEntry(_entries.Count);
                _entries.Add(entry);
            }
            _used++;

            entry.Active = true;
            entry.WorldPos = footWorldPos;
            if (!entry.Root.activeSelf)
            {
                entry.Root.SetActive(true);
            }

            entry.FactionIcon.sprite = UiKit.Sprite(GetFactionPart(faction));

            float safeMax = Mathf.Max(1, maxHp);
            float hpRatio = hp <= 0 ? 0f : Mathf.Clamp(hp / safeMax, 0.04f, 1f);
            entry.HpFillImage.color = isEnemy ? Ink.EnemyBar : Ink.PlayerBar;
            entry.HpFill.anchorMin = Vector2.zero;
            entry.HpFill.anchorMax = new Vector2(hpRatio, 1f);
            entry.HpFill.offsetMin = Vector2.zero;
            entry.HpFill.offsetMax = Vector2.zero;

            if (shield > 0)
            {
                float sRatio = Mathf.Clamp01(shield / safeMax);
                if (!entry.ShieldGroup.activeSelf) entry.ShieldGroup.SetActive(true);
                entry.ShieldFill.anchorMin = Vector2.zero;
                entry.ShieldFill.anchorMax = new Vector2(sRatio, 1f);
                entry.ShieldFill.offsetMin = Vector2.zero;
                entry.ShieldFill.offsetMax = Vector2.zero;
            }
            else if (entry.ShieldGroup.activeSelf)
            {
                entry.ShieldGroup.SetActive(false);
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
            for (int i = _used; i < _entries.Count; i++)
            {
                if (_entries[i].Active)
                {
                    _entries[i].Active = false;
                    _entries[i].Root.SetActive(false);
                }
            }
        }

        public void Clear()
        {
            _used = 0;
            EndFrame();
        }

        public void ReprojectAll(Camera cam)
        {
            if (cam == null) return;
            for (int i = 0; i < _used && i < _entries.Count; i++)
            {
                if (_entries[i].Active)
                {
                    PositionAtWorld(cam, _entries[i].Rect, _entries[i].WorldPos);
                }
            }
        }

        private void PositionAtWorld(Camera cam, RectTransform rt, Vector3 worldPos)
        {
            Vector3 screenPos = cam.WorldToScreenPoint(worldPos);
            Vector2 localPos;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_container, screenPos, cam, out localPos);
            rt.localPosition = localPos;
        }

        private BarEntry CreateEntry(int index)
        {
            RectTransform root = UiKit.Rect("UnitBar_" + index, _container);
            root.anchorMin = new Vector2(0.5f, 0.5f);
            root.anchorMax = new Vector2(0.5f, 0.5f);
            root.pivot = new Vector2(0.5f, 0.5f);
            root.sizeDelta = new Vector2(BarW, BarH);

            // Shield strip directly above the health bar frame
            RectTransform shdGroup = UiKit.Rect("ShieldStrip", root);
            shdGroup.anchorMin = new Vector2(0f, 1f);
            shdGroup.anchorMax = new Vector2(1f, 1f);
            shdGroup.pivot = new Vector2(0.5f, 0f);
            shdGroup.offsetMin = new Vector2(TrackInsetX, 1f);
            shdGroup.offsetMax = new Vector2(-TrackInsetX, 4f);
            Image shdTrack = shdGroup.gameObject.AddComponent<Image>();
            shdTrack.color = ShieldTrackColor;
            shdTrack.raycastTarget = false;

            RectTransform shdFill = UiKit.Rect("ShieldFill", shdGroup);
            Image shdFillImg = shdFill.gameObject.AddComponent<Image>();
            shdFillImg.color = ShieldColor;
            shdFillImg.raycastTarget = false;
            shdGroup.gameObject.SetActive(false);

            // Modelled health_bar frame (NO shadow sprite)
            RectTransform frameRt = UiKit.Rect("Frame", root);
            UiKit.Stretch(frameRt);
            Image frameImg = frameRt.gameObject.AddComponent<Image>();
            frameImg.sprite = UiKit.Sprite("health_bar");
            frameImg.raycastTarget = false;

            // HP fill inside the frame inset
            RectTransform track = UiKit.Rect("Track", root);
            track.anchorMin = Vector2.zero;
            track.anchorMax = Vector2.one;
            track.offsetMin = new Vector2(TrackInsetX, TrackInsetY);
            track.offsetMax = new Vector2(-TrackInsetX, -TrackInsetY);

            RectTransform hpFill = UiKit.Rect("HpFill", track);
            Image hpImg = hpFill.gameObject.AddComponent<Image>();
            hpImg.color = Ink.PlayerBar;
            hpImg.raycastTarget = false;

            // Rank pips (1..5) directly below the bar
            var pips = new Image[5];
            float pipStartX = 6f;
            float pipStep = 8.4f;
            for (int i = 0; i < 5; i++)
            {
                RectTransform pipRt = UiKit.Rect("Pip_" + i, root);
                pipRt.anchorMin = new Vector2(0f, 0f);
                pipRt.anchorMax = new Vector2(0f, 0f);
                pipRt.pivot = new Vector2(0f, 1f);
                pipRt.anchoredPosition = new Vector2(pipStartX + i * pipStep, -1.5f);
                pipRt.sizeDelta = new Vector2(6.4f, 3.2f);
                Image pipImg = pipRt.gameObject.AddComponent<Image>();
                pipImg.color = PipOff;
                pipImg.raycastTarget = false;
                pips[i] = pipImg;
            }

            // Dark bronze-rimmed disc on the left holding the 14dp faction symbol
            Sprite circle = GetCircleSprite();
            RectTransform discRim = UiKit.Rect("DiscRim", root);
            discRim.anchorMin = new Vector2(0f, 0.5f);
            discRim.anchorMax = new Vector2(0f, 0.5f);
            discRim.pivot = new Vector2(0.5f, 0.5f);
            discRim.anchoredPosition = new Vector2(-3f, 0f);
            discRim.sizeDelta = new Vector2(18f, 18f);
            Image rimImg = discRim.gameObject.AddComponent<Image>();
            rimImg.sprite = circle;
            rimImg.color = DiscRimColor;
            rimImg.raycastTarget = false;

            RectTransform discBg = UiKit.Rect("DiscBg", discRim);
            UiKit.Stretch(discBg);
            discBg.offsetMin = new Vector2(1f, 1f);
            discBg.offsetMax = new Vector2(-1f, -1f);
            Image bgImg = discBg.gameObject.AddComponent<Image>();
            bgImg.sprite = circle;
            bgImg.color = DiscBgColor;
            bgImg.raycastTarget = false;

            RectTransform iconRt = UiKit.Rect("Faction", discBg);
            iconRt.anchorMin = new Vector2(0.5f, 0.5f);
            iconRt.anchorMax = new Vector2(0.5f, 0.5f);
            iconRt.pivot = new Vector2(0.5f, 0.5f);
            iconRt.sizeDelta = new Vector2(14f, 14f);
            Image iconImg = iconRt.gameObject.AddComponent<Image>();
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;

            return new BarEntry
            {
                Root = root.gameObject,
                Rect = root,
                FactionIcon = iconImg,
                HpFill = hpFill,
                HpFillImage = hpImg,
                ShieldGroup = shdGroup.gameObject,
                ShieldFill = shdFill,
                Pips = pips,
                Active = false
            };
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

        private static Sprite GetCircleSprite()
        {
            if (_circleSprite != null) return _circleSprite;
            const int size = 32;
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
            _circleSprite = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
            return _circleSprite;
        }
    }
}
