using System.Collections.Generic;
using IMS.Domain;
using UnityEngine;
using UnityEngine.UI;

namespace IMS.View
{
    /// <summary>
    /// Pooled world-anchored unit health bars with a light edge on a dark track,
    /// fill colour by side, faction symbol in dark disc, shield strip above, and numbered rank badge.
    /// Same call pattern as WorldLabelsOverlay.BeginFrame / PlaceUnitBar / EndFrame / ReprojectAll.
    /// </summary>
    public sealed class UnitBars
    {
        private sealed class BarEntry
        {
            public GameObject Root;
            public RectTransform Rect;
            public Image FactionIcon;
            public RectTransform Track;
            public RectTransform HpFill;
            public Image HpFillImage;
            public GameObject ShieldGroup;
            public RectTransform ShieldFill;
            public Image Badge;
            public Text Rank;
            public int Tier;
            public Vector3 WorldPos;
            public bool Active;
        }

        private const float BarW = 36f;
        private const float BarH = 10.4f;
        private const float TrackInsetX = 3f;
        private const float TrackInsetY = 2f;

        private static readonly Color32 ShieldColor = new Color32(0xAE, 0xE6, 0xFF, 0xFF);
        private static readonly Color32 ShieldTrackColor = new Color32(0x1E, 0x16, 0x10, 0xC8);
        private static readonly Color Silver = new Color32(203, 227, 255, 255);

        private readonly RectTransform _container;
        private readonly List<BarEntry> _entries = new List<BarEntry>();
        private int _used;
        private bool _draft;

        public RectTransform Container { get { return _container; } }
        public int PoolSize { get { return _entries.Count; } }

        public UnitBars(Transform parent)
        {
            _container = UiKit.Rect("UnitBars", parent);
            UiKit.Stretch(_container);
        }

        public void BeginFrame(bool draft = true)
        {
            _draft = draft;
            _used = 0;
        }

        public void PlaceUnitBar(
            Camera cam,
            Vector3 labelWorldPos,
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
            entry.WorldPos = labelWorldPos;
            if (!entry.Root.activeSelf)
            {
                entry.Root.SetActive(true);
            }

            GameObject disc = entry.FactionIcon.transform.parent.gameObject;
            if (disc.activeSelf != _draft)
            {
                disc.SetActive(_draft);
                entry.Rect.sizeDelta = _draft ? new Vector2(BarW, BarH) : new Vector2(30f, 6f);
                entry.Badge.rectTransform.anchoredPosition = new Vector2(_draft ? -20f : -6f, 0f);
                entry.Badge.rectTransform.sizeDelta = Vector2.one * (_draft ? 18f : 14f);
                entry.Rank.fontSize = _draft ? 12 : 10;
                entry.Track.offsetMin = _draft ? new Vector2(TrackInsetX, TrackInsetY) : new Vector2(1f, 1f);
                entry.Track.offsetMax = -entry.Track.offsetMin;
            }
            if (_draft) entry.FactionIcon.sprite = UiKit.Sprite(GetFactionPart(faction));

            float safeMax = Mathf.Max(1, maxHp);
            float hpRatio = hp <= 0 ? 0f : Mathf.Clamp(hp / safeMax, 0.04f, 1f);
            entry.HpFillImage.color = isEnemy ? Ink.EnemyBar : Ink.TeamGreen;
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

            if (entry.Tier != tier)
            {
                entry.Tier = tier;
                entry.Rank.text = tier == 1 ? "1" : tier == 2 ? "2" : "3";
                entry.Badge.color = tier == 1 ? Ink.Bronze : tier == 2 ? Silver : Ink.ChalkGold;
            }

            PositionAtWorld(cam, entry.Rect, labelWorldPos, _used - 1);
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
                    PositionAtWorld(cam, _entries[i].Rect, _entries[i].WorldPos, i);
                }
            }
        }

        private void PositionAtWorld(Camera cam, RectTransform rt, Vector3 worldPos, int index)
        {
            Vector3 screenPos = cam.WorldToScreenPoint(worldPos);
            Vector2 localPos;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_container, screenPos, cam, out localPos);
            localPos += new Vector2(_draft ? 12f : 6f, 10f);
            // Each step clears at least one earlier bar for good.
            for (int pass = 0; pass < index; pass++)
            {
                float y = localPos.y;
                for (int i = 0; i < index; i++)
                {
                    Vector3 other = _entries[i].Rect.localPosition;
                    if (Mathf.Abs(localPos.x - other.x) < (_draft ? 70f : 50f) && Mathf.Abs(y - other.y) < 19.5f)
                        localPos.y = Mathf.Max(localPos.y, other.y + 20f);
                }
                if (localPos.y == y) break;
            }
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

            // Light edge with a dark outline for stone and grass
            RectTransform frameRt = UiKit.Rect("Frame", root);
            UiKit.Stretch(frameRt);
            Image frameImg = frameRt.gameObject.AddComponent<Image>();
            frameImg.color = Ink.Linen;
            frameImg.raycastTarget = false;
            Outline outline = frameRt.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color32(35, 24, 16, 255);
            outline.effectDistance = new Vector2(1f, -1f);

            // HP fill inside the frame inset
            RectTransform track = UiKit.Rect("Track", root);
            track.anchorMin = Vector2.zero;
            track.anchorMax = Vector2.one;
            track.offsetMin = new Vector2(TrackInsetX, TrackInsetY);
            track.offsetMax = new Vector2(-TrackInsetX, -TrackInsetY);

            Image background = track.gameObject.AddComponent<Image>();
            background.color = new Color32(30, 22, 16, 255);
            background.raycastTarget = false;
            RectTransform hpFill = UiKit.Rect("HpFill", track);
            Image hpImg = hpFill.gameObject.AddComponent<Image>();
            hpImg.color = Ink.TeamGreen;
            hpImg.raycastTarget = false;

            RectTransform badge = UiKit.Rect("RankBadge", root);
            badge.anchorMin = badge.anchorMax = new Vector2(0f, 0.5f);
            badge.anchoredPosition = new Vector2(-20f, 0f);
            badge.sizeDelta = new Vector2(18f, 18f);
            Image medal = badge.gameObject.AddComponent<Image>();
            medal.sprite = UiKit.Sprite("bit_check_badge");
            medal.raycastTarget = false;
            Text rank = GreyUiFactory.CreateText("Rank", badge, string.Empty, 12,
                TextAnchor.MiddleCenter, Ink.Dark, FontStyle.Bold);
            rank.font = Resources.Load<Font>("Fonts/Title");
            UiKit.Stretch(rank.rectTransform);
            rank.raycastTarget = false;

            RectTransform discBg = UiKit.Rect("DiscBg", root);
            discBg.anchorMin = discBg.anchorMax = new Vector2(0f, 0.5f);
            discBg.anchoredPosition = new Vector2(-4f, 0f);
            discBg.sizeDelta = new Vector2(15f, 15f);
            Image bgImg = discBg.gameObject.AddComponent<Image>();
            bgImg.sprite = UiKit.Sprite("bit_faction_disc");
            bgImg.raycastTarget = false;

            RectTransform iconRt = UiKit.Rect("Faction", discBg);
            iconRt.anchorMin = new Vector2(0.5f, 0.5f);
            iconRt.anchorMax = new Vector2(0.5f, 0.5f);
            iconRt.pivot = new Vector2(0.5f, 0.5f);
            iconRt.sizeDelta = new Vector2(12f, 12f);
            Image iconImg = iconRt.gameObject.AddComponent<Image>();
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;

            return new BarEntry
            {
                Root = root.gameObject,
                Rect = root,
                FactionIcon = iconImg,
                Track = track,
                HpFill = hpFill,
                HpFillImage = hpImg,
                ShieldGroup = shdGroup.gameObject,
                ShieldFill = shdFill,
                Badge = medal,
                Rank = rank,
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
    }
}
