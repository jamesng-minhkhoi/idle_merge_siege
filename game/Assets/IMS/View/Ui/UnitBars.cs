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
            // Painted mode fields
            public RectTransform StarPill;
            public Image[] Stars;
            public GameObject HpBarGroup;
            public RectTransform HpBarRect;
            public Image HpFrame;
            public GameObject AllyCue;
            public GameObject EnemyCue;
            public float ScreenY;
            public bool LastIsEnemy;
            public bool HasEnemyState;
            public int Tier;
            public Vector3 WorldPos;
            public bool Active;
            // Where the rank sits on the troop base, when that differs from the bar's anchor.
            public bool HasRankAnchor;
            public Vector3 RankWorldPos;
            public Vector2 RankLocal;
            public bool HasRankPlate;
            // Numeric shield badge beside the health bar (painted mode).
            public RectTransform ShieldBadge;
            public Text ShieldText;
            public int ShieldShown;
        }

        private const float BarW = 36f;
        private const float BarH = 10.4f;
        private const float TrackInsetX = 3f;
        private const float TrackInsetY = 2f;
        private const int MaxStars = 5;
        private const float StarSize = 12.5f;
        private const float StarGap = 1.5f;
        private const float PillHeight = 16f;
        private const float PaintedBarHeight = 5.5f;
        public const float ShieldBadgeHeight = 13f;

        private static readonly Color32 ShieldCyan = new Color32(0x5F, 0xE3, 0xFF, 0xFF);
        private static readonly Color32 ShieldBadgeRim = new Color32(0xF2, 0xD9, 0x92, 0xFF);
        private readonly List<Rect> _obstacles = new List<Rect>(64);

        public static float ShieldBadgeWidth(int shield)
        {
            int digits = shield >= 100 ? 3 : shield >= 10 ? 2 : 1;
            return 17f + 7f * digits;
        }

        /// <summary>The badge rect, or null when this entry shows none.</summary>
        public RectTransform GetActiveShieldBadgeRect(int index)
        {
            if (index < 0 || index >= _used) return null;
            RectTransform badge = _entries[index].ShieldBadge;
            return badge != null && badge.gameObject.activeSelf ? badge : null;
        }

        public string GetActiveShieldText(int index)
        {
            return GetActiveShieldBadgeRect(index) == null ? null : _entries[index].ShieldText.text;
        }

        /// <summary>
        /// Beside the bar on the right, else left, else above; the first spot inside bounds that touches no
        /// obstacle. With none free, the spot that overlaps least.
        /// </summary>
        public static Rect ChooseShieldBadgeRect(Rect bar, float width, List<Rect> obstacles, Rect bounds)
        {
            const float gap = 1f;
            const float h = ShieldBadgeHeight;
            float side = bar.center.y - h * 0.5f;
            float above = bar.yMax + 4.5f; // clears the shield strip
            float below = bar.yMin - h - gap;
            Rect best = default(Rect);
            float bestCost = float.MaxValue;
            for (int i = 0; i < 8; i++)
            {
                float x = i == 0 || i == 5 ? bar.xMax + gap
                    : i == 1 || i == 6 ? bar.xMin - gap - width
                    : i == 3 ? bar.xMax - width * 0.5f
                    : i == 4 ? bar.xMin - width * 0.5f
                    : bar.center.x - width * 0.5f;
                float y = i < 2 ? side : i < 5 ? above : i < 7 ? below + h * 0.5f : below;
                var spot = new Rect(x, y, width, h);
                spot.x = Mathf.Clamp(spot.x, bounds.xMin, Mathf.Max(bounds.xMin, bounds.xMax - width));
                spot.y = Mathf.Clamp(spot.y, bounds.yMin, Mathf.Max(bounds.yMin, bounds.yMax - h));
                float cost = 0f;
                for (int o = 0; o < obstacles.Count; o++) cost += Overlap(spot, obstacles[o]);
                if (cost <= 0f) return spot;
                if (cost < bestCost) { bestCost = cost; best = spot; }
            }
            return best;
        }

        private static float Overlap(Rect a, Rect b)
        {
            float w = Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin);
            float h = Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin);
            return w > 0f && h > 0f ? w * h : 0f;
        }

        // Health bar with its side cues and the shield strip, in container space.
        private Rect BarBounds(BarEntry e)
        {
            Vector2 root = e.Rect.localPosition;
            float half = e.HpBarRect.sizeDelta.x * 0.5f + 3.5f;
            float low = root.y + PillHeight * 0.5f + e.HpBarRect.anchoredPosition.y;
            float height = PaintedBarHeight + (e.ShieldShown > 0 ? 3.5f : 0f);
            return new Rect(root.x - half, low, half * 2f, height);
        }

        // Runs after the bars are lifted clear of ranks: badges avoid every bar, rank and earlier badge.
        private void PlaceShieldBadges()
        {
            _obstacles.Clear();
            for (int i = 0; i < _used && i < _entries.Count; i++)
            {
                BarEntry e = _entries[i];
                if (e.HpBarGroup.activeSelf) _obstacles.Add(BarBounds(e));
                if (!e.HasRankPlate || e.HasRankAnchor)
                {
                    Vector2 rank = e.HasRankAnchor ? e.RankLocal : (Vector2)e.Rect.localPosition;
                    float w = e.StarPill.sizeDelta.x;
                    _obstacles.Add(new Rect(rank.x - w * 0.5f, rank.y - PillHeight * 0.5f, w, PillHeight));
                }
            }

            Rect bounds = _container.rect;
            for (int i = 0; i < _used && i < _entries.Count; i++)
            {
                BarEntry e = _entries[i];
                bool show = e.ShieldShown > 0 && e.HpBarGroup.activeSelf;
                if (e.ShieldBadge.gameObject.activeSelf != show) e.ShieldBadge.gameObject.SetActive(show);
                if (!show) continue;

                Rect bar = BarBounds(e);
                bar.height = PaintedBarHeight;
                Rect spot = ChooseShieldBadgeRect(bar, ShieldBadgeWidth(e.ShieldShown), _obstacles, bounds);
                e.ShieldBadge.sizeDelta = spot.size;
                e.ShieldBadge.anchoredPosition = spot.center - (Vector2)e.Rect.localPosition;
                _obstacles.Add(spot);
            }
        }

        private static void CreateShieldBadge(RectTransform root, out RectTransform badge, out Text number)
        {
            badge = UiKit.Rect("ShieldBadge", root);
            badge.anchorMin = badge.anchorMax = badge.pivot = new Vector2(0.5f, 0.5f);
            var pill = badge.gameObject.AddComponent<Image>();
            PaintedUi.ApplySliced(pill, "pill_dark");
            pill.raycastTarget = false;
            var rim = badge.gameObject.AddComponent<Outline>();
            rim.effectColor = ShieldBadgeRim;
            rim.effectDistance = new Vector2(0.8f, -0.8f);

            // The shipped shield silhouette is black, so it is used as the shape of a cyan fill.
            RectTransform shape = UiKit.Rect("ShieldIcon", badge);
            shape.anchorMin = shape.anchorMax = shape.pivot = new Vector2(0f, 0.5f);
            shape.sizeDelta = new Vector2(11f, 11f);
            shape.anchoredPosition = new Vector2(2.5f, 0f);
            var shapeImage = shape.gameObject.AddComponent<Image>();
            shapeImage.sprite = Resources.Load<Sprite>("UI/icon_role_shield_s");
            shapeImage.raycastTarget = false;
            shape.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            RectTransform fill = UiKit.Rect("Fill", shape);
            UiKit.Stretch(fill);
            var fillImage = fill.gameObject.AddComponent<Image>();
            fillImage.color = ShieldCyan;
            fillImage.raycastTarget = false;

            number = GreyUiFactory.CreateText("ShieldValue", badge, string.Empty, 11,
                TextAnchor.MiddleCenter, Ink.Linen, FontStyle.Bold);
            number.font = Resources.Load<Font>("Fonts/Title");
            number.horizontalOverflow = HorizontalWrapMode.Overflow;
            number.verticalOverflow = VerticalWrapMode.Overflow;
            number.raycastTarget = false;
            UiKit.Stretch(number.rectTransform);
            number.rectTransform.offsetMin = new Vector2(13f, 0f);
            number.rectTransform.offsetMax = new Vector2(-2f, 0f);
            badge.gameObject.SetActive(false);
        }

        private static readonly Color32 ShieldColor = new Color32(0xAE, 0xE6, 0xFF, 0xFF);
        private static readonly Color32 ShieldTrackColor = new Color32(0x1E, 0x16, 0x10, 0xC8);
        private static readonly Color32 EnemyFrameDark = new Color32(0x21, 0x19, 0x14, 0xFF);
        private static readonly Color Silver = new Color32(203, 227, 255, 255);

        private readonly bool _painted;
        private readonly RectTransform _container;
        private readonly List<BarEntry> _entries = new List<BarEntry>();
        private readonly List<BarEntry> _sortScratch = new List<BarEntry>(24);
        private int _used;
        private bool _draft;

        public RectTransform Container { get { return _container; } }
        public int PoolSize { get { return _entries.Count; } }
        public int ActiveCount { get { return _used; } }

        public int GetActiveStarCount(int index)
        {
            if (index < 0 || index >= _used || index >= _entries.Count) return 0;
            BarEntry e = _entries[index];
            if (e.Stars == null || !e.StarPill.gameObject.activeSelf) return 0;
            int count = 0;
            for (int i = 0; i < e.Stars.Length; i++)
            {
                if (e.Stars[i] != null && e.Stars[i].gameObject.activeSelf) count++;
            }
            return count;
        }

        public bool IsActiveHpBarVisible(int index)
        {
            if (index < 0 || index >= _used || index >= _entries.Count) return false;
            BarEntry e = _entries[index];
            if (e.HpBarGroup != null) return e.HpBarGroup.activeSelf;
            return e.Root.activeSelf;
        }

        public RectTransform GetActiveEntryRect(int index)
        {
            if (index < 0 || index >= _used || index >= _entries.Count) return null;
            return _entries[index].Rect;
        }

        public RectTransform GetActiveHpBarRect(int index)
        {
            if (index < 0 || index >= _used || index >= _entries.Count) return null;
            return _entries[index].HpBarRect;
        }

        /// <summary>The star pill. Also positioned (while hidden) under a model's own rank plate.</summary>
        public RectTransform GetActiveRankRect(int index)
        {
            if (index < 0 || index >= _used || index >= _entries.Count) return null;
            return _entries[index].StarPill;
        }

        public int GetActiveTier(int index)
        {
            if (index < 0 || index >= _used || index >= _entries.Count) return 0;
            return _entries[index].Tier;
        }

        public UnitBars(Transform parent)
        {
            _painted = PaintedLook.PaintedInterface;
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
            bool isEnemy,
            float tileLogicalWidth = 44f, bool hasRankPlate = false, Vector3? rankWorldPos = null)
        {
            if (cam == null) return;

            BarEntry entry;
            if (_used < _entries.Count)
            {
                entry = _entries[_used];
            }
            else
            {
                entry = _painted ? CreatePaintedEntry(_entries.Count) : CreateEntry(_entries.Count);
                _entries.Add(entry);
            }
            _used++;

            entry.Active = true;
            entry.WorldPos = labelWorldPos;
            if (!entry.Root.activeSelf)
            {
                entry.Root.SetActive(true);
            }

            if (_painted)
            {
                entry.StarPill.gameObject.SetActive(!hasRankPlate);
                entry.HasRankPlate = hasRankPlate;
                if (entry.ShieldShown != shield)
                {
                    entry.ShieldShown = shield;
                    if (shield > 0) entry.ShieldText.text = shield.ToString(System.Globalization.CultureInfo.InvariantCulture);
                }
                entry.HasRankAnchor = rankWorldPos.HasValue;
                entry.RankWorldPos = rankWorldPos ?? labelWorldPos;
                PlacePaintedEntry(cam, entry, labelWorldPos, tier, hp, maxHp, shield, isEnemy, tileLogicalWidth);
                PlaceRank(cam, entry);
                return;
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

        private void PlacePaintedEntry(
            Camera cam,
            BarEntry entry,
            Vector3 footWorldPos,
            int tier,
            int hp,
            int maxHp,
            int shield,
            bool isEnemy,
            float tileLogicalWidth)
        {
            int clampedTier = Mathf.Clamp(tier, 1, MaxStars);
            if (entry.Tier != clampedTier)
            {
                entry.Tier = clampedTier;
                float starsTotalW = clampedTier * StarSize + (clampedTier - 1) * StarGap;
                float pillW = Mathf.Max(34f, starsTotalW + 12f);
                entry.StarPill.sizeDelta = new Vector2(pillW, PillHeight);
                float startX = -starsTotalW * 0.5f + StarSize * 0.5f;
                for (int i = 0; i < MaxStars; i++)
                {
                    bool on = i < clampedTier;
                    if (entry.Stars[i].gameObject.activeSelf != on) entry.Stars[i].gameObject.SetActive(on);
                    if (on)
                    {
                        entry.Stars[i].rectTransform.anchoredPosition = new Vector2(startX + i * (StarSize + StarGap), 0f);
                    }
                }
            }

            // In draft, hide full health bars so only the star pill sits on the troop base.
            bool showHp = !_draft || hp < maxHp || shield > 0;
            if (entry.HpBarGroup.activeSelf != showHp)
            {
                entry.HpBarGroup.SetActive(showHp);
            }

            if (showHp)
            {
                float barW = Mathf.Clamp(tileLogicalWidth * 0.60f, 24f, 64f);
                entry.HpBarRect.sizeDelta = new Vector2(barW, PaintedBarHeight);

                float safeMax = Mathf.Max(1, maxHp);
                float hpRatio = hp <= 0 ? 0f : Mathf.Clamp(hp / safeMax, 0.04f, 1f);
                entry.HpFillImage.color = isEnemy ? PaintedUi.HpEnemy : PaintedUi.HpAlly;
                entry.HpFill.anchorMin = Vector2.zero;
                entry.HpFill.anchorMax = new Vector2(hpRatio, 1f);
                entry.HpFill.offsetMin = Vector2.zero;
                entry.HpFill.offsetMax = Vector2.zero;

                // Non-colour side cue: ivory border + left diamond for ours, dark border + right notch for enemies.
                if (!entry.HasEnemyState || entry.LastIsEnemy != isEnemy)
                {
                    entry.HasEnemyState = true;
                    entry.LastIsEnemy = isEnemy;
                    entry.HpFrame.color = isEnemy ? EnemyFrameDark : Ink.Linen;
                    entry.AllyCue.SetActive(!isEnemy);
                    entry.EnemyCue.SetActive(isEnemy);
                }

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
            }

            Vector3 screenPos = cam.WorldToScreenPoint(footWorldPos);
            Vector2 localPos;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_container, screenPos, cam, out localPos);
            entry.ScreenY = localPos.y;
            entry.Rect.localPosition = localPos;
        }

        private void PlaceRank(Camera cam, BarEntry entry)
        {
            Vector2 local = entry.Rect.localPosition;
            entry.RankLocal = local;
            if (entry.HasRankAnchor)
            {
                Vector3 screen = cam.WorldToScreenPoint(entry.RankWorldPos);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(_container, screen, cam, out entry.RankLocal);
            }
            entry.StarPill.anchoredPosition = entry.RankLocal - local;
        }

        // A front troop's health bar can reach the rank on the base of the troop behind it.
        // Lift such a bar just clear of that rank; the rank itself stays on its own base.
        private void ClearBarsOfRanks()
        {
            const float barRest = 1.5f;
            for (int i = 0; i < _used && i < _entries.Count; i++)
            {
                BarEntry bar = _entries[i];
                bar.HpBarRect.anchoredPosition = new Vector2(0f, barRest);
                if (!bar.HasRankAnchor || !bar.HpBarGroup.activeSelf) continue;

                Vector2 root = bar.Rect.localPosition;
                float halfW = bar.HpBarRect.sizeDelta.x * 0.5f + 3.5f; // includes the side cues
                float height = PaintedBarHeight + (bar.ShieldGroup.activeSelf ? 3.5f : 0f);
                float rest = root.y + PillHeight * 0.5f + barRest;
                float bottom = rest;

                // Each lift clears one rank for good, so this ends.
                bool moved = true;
                while (moved)
                {
                    moved = false;
                    for (int j = 0; j < _used && j < _entries.Count; j++)
                    {
                        BarEntry rank = _entries[j];
                        if (j == i || !rank.HasRankAnchor) continue;
                        if (Mathf.Abs(rank.RankLocal.x - root.x) >= halfW + rank.StarPill.sizeDelta.x * 0.5f) continue;
                        float low = rank.RankLocal.y - PillHeight * 0.5f;
                        float high = rank.RankLocal.y + PillHeight * 0.5f;
                        if (bottom >= high || bottom + height <= low) continue;
                        bottom = high + 1f;
                        moved = true;
                    }
                }
                bar.HpBarRect.anchoredPosition = new Vector2(0f, barRest + bottom - rest);
            }
        }

        /// <summary>Sorts active painted unit labels so lower rows draw above upper rows (zero allocation).</summary>
        public void SortPaintedByDepth()
        {
            if (!_painted || _used <= 1) return;
            _sortScratch.Clear();
            for (int i = 0; i < _used && i < _entries.Count; i++)
            {
                _sortScratch.Add(_entries[i]);
            }
            // Insertion sort descending by ScreenY (upper rows first, lower rows last / in front).
            for (int i = 1; i < _sortScratch.Count; i++)
            {
                BarEntry key = _sortScratch[i];
                int j = i - 1;
                while (j >= 0 && _sortScratch[j].ScreenY < key.ScreenY)
                {
                    _sortScratch[j + 1] = _sortScratch[j];
                    j--;
                }
                _sortScratch[j + 1] = key;
            }
            for (int i = 0; i < _sortScratch.Count; i++)
            {
                RectTransform rt = _sortScratch[i].Rect;
                if (rt.GetSiblingIndex() != i)
                {
                    rt.SetSiblingIndex(i);
                }
            }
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
            if (_painted)
            {
                ClearBarsOfRanks();
                PlaceShieldBadges();
                SortPaintedByDepth();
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
                    if (_painted)
                    {
                        Vector3 screenPos = cam.WorldToScreenPoint(_entries[i].WorldPos);
                        Vector2 localPos;
                        RectTransformUtility.ScreenPointToLocalPointInRectangle(_container, screenPos, cam, out localPos);
                        _entries[i].ScreenY = localPos.y;
                        _entries[i].Rect.localPosition = localPos;
                        PlaceRank(cam, _entries[i]);
                    }
                    else
                    {
                        PositionAtWorld(cam, _entries[i].Rect, _entries[i].WorldPos, i);
                    }
                }
            }
            if (_painted)
            {
                ClearBarsOfRanks();
                PlaceShieldBadges();
                SortPaintedByDepth();
            }
        }

        private BarEntry CreatePaintedEntry(int index)
        {
            RectTransform root = UiKit.Rect("UnitBar_" + index, _container);
            root.anchorMin = new Vector2(0.5f, 0.5f);
            root.anchorMax = new Vector2(0.5f, 0.5f);
            root.pivot = new Vector2(0.5f, 0.5f);
            root.sizeDelta = new Vector2(28f, PillHeight);

            // Dark star pill at the foot of the troop on its base.
            RectTransform pillRt = UiKit.Rect("StarPill", root);
            pillRt.anchorMin = new Vector2(0.5f, 0.5f);
            pillRt.anchorMax = new Vector2(0.5f, 0.5f);
            pillRt.pivot = new Vector2(0.5f, 0.5f);
            pillRt.sizeDelta = new Vector2(24f, PillHeight);
            pillRt.anchoredPosition = Vector2.zero;
            var pillImg = pillRt.gameObject.AddComponent<Image>();
            PaintedUi.ApplySliced(pillImg, "pill_dark");
            pillImg.raycastTarget = false;

            Sprite starSprite = PaintedUi.Sprite("ic_star");
            var stars = new Image[MaxStars];
            for (int i = 0; i < MaxStars; i++)
            {
                RectTransform sRt = UiKit.Rect("Star_" + i, pillRt);
                sRt.anchorMin = new Vector2(0.5f, 0.5f);
                sRt.anchorMax = new Vector2(0.5f, 0.5f);
                sRt.pivot = new Vector2(0.5f, 0.5f);
                sRt.sizeDelta = new Vector2(StarSize, StarSize);
                var sImg = sRt.gameObject.AddComponent<Image>();
                sImg.sprite = starSprite;
                sImg.preserveAspect = true;
                sImg.raycastTarget = false;
                sRt.gameObject.SetActive(false);
                stars[i] = sImg;
            }

            // Slim health bar directly above the star pill's top edge (hidden in draft when full).
            RectTransform hpBarRt = UiKit.Rect("HpBar", root);
            hpBarRt.anchorMin = new Vector2(0.5f, 1f);
            hpBarRt.anchorMax = new Vector2(0.5f, 1f);
            hpBarRt.pivot = new Vector2(0.5f, 0f);
            hpBarRt.sizeDelta = new Vector2(30f, PaintedBarHeight);
            hpBarRt.anchoredPosition = new Vector2(0f, 1.5f);

            RectTransform frameRt = UiKit.Rect("Frame", hpBarRt);
            UiKit.Stretch(frameRt);
            var frameImg = frameRt.gameObject.AddComponent<Image>();
            frameImg.color = Ink.Linen;
            frameImg.raycastTarget = false;

            RectTransform track = UiKit.Rect("Track", hpBarRt);
            UiKit.Stretch(track);
            track.offsetMin = new Vector2(1f, 1f);
            track.offsetMax = new Vector2(-1f, -1f);
            var bg = track.gameObject.AddComponent<Image>();
            bg.color = new Color32(24, 18, 14, 255);
            bg.raycastTarget = false;

            RectTransform hpFill = UiKit.Rect("HpFill", track);
            var hpImg = hpFill.gameObject.AddComponent<Image>();
            hpImg.color = PaintedUi.HpAlly;
            hpImg.raycastTarget = false;

            // Non-colour cues: small ivory diamond on left for allies, dark notch on right for enemies.
            RectTransform allyCue = UiKit.Rect("AllyCue", hpBarRt);
            allyCue.anchorMin = allyCue.anchorMax = new Vector2(0f, 0.5f);
            allyCue.pivot = new Vector2(0.5f, 0.5f);
            allyCue.sizeDelta = new Vector2(4.5f, 4.5f);
            allyCue.anchoredPosition = new Vector2(-1.2f, 0f);
            allyCue.localRotation = Quaternion.Euler(0f, 0f, 45f);
            var allyCueImg = allyCue.gameObject.AddComponent<Image>();
            allyCueImg.color = Ink.Linen;
            allyCueImg.raycastTarget = false;

            RectTransform enemyCue = UiKit.Rect("EnemyCue", hpBarRt);
            enemyCue.anchorMin = enemyCue.anchorMax = new Vector2(1f, 0.5f);
            enemyCue.pivot = new Vector2(0.5f, 0.5f);
            enemyCue.sizeDelta = new Vector2(4.5f, 5.5f);
            enemyCue.anchoredPosition = new Vector2(1.2f, 0f);
            var enemyCueImg = enemyCue.gameObject.AddComponent<Image>();
            enemyCueImg.color = EnemyFrameDark;
            enemyCueImg.raycastTarget = false;
            enemyCue.gameObject.SetActive(false);

            // Shield strip directly above the HP bar.
            RectTransform shdGroup = UiKit.Rect("ShieldStrip", hpBarRt);
            shdGroup.anchorMin = new Vector2(0f, 1f);
            shdGroup.anchorMax = new Vector2(1f, 1f);
            shdGroup.pivot = new Vector2(0.5f, 0f);
            shdGroup.offsetMin = new Vector2(1f, 0.8f);
            shdGroup.offsetMax = new Vector2(-1f, 3.2f);
            var shdTrack = shdGroup.gameObject.AddComponent<Image>();
            shdTrack.color = ShieldTrackColor;
            shdTrack.raycastTarget = false;

            RectTransform shdFill = UiKit.Rect("ShieldFill", shdGroup);
            var shdFillImg = shdFill.gameObject.AddComponent<Image>();
            shdFillImg.color = ShieldColor;
            shdFillImg.raycastTarget = false;
            shdGroup.gameObject.SetActive(false);

            RectTransform badgeRt;
            Text badgeText;
            CreateShieldBadge(root, out badgeRt, out badgeText);

            return new BarEntry
            {
                Root = root.gameObject,
                Rect = root,
                ShieldBadge = badgeRt,
                ShieldText = badgeText,
                StarPill = pillRt,
                Stars = stars,
                HpBarGroup = hpBarRt.gameObject,
                HpBarRect = hpBarRt,
                HpFrame = frameImg,
                AllyCue = allyCue.gameObject,
                EnemyCue = enemyCue.gameObject,
                Track = track,
                HpFill = hpFill,
                HpFillImage = hpImg,
                ShieldGroup = shdGroup.gameObject,
                ShieldFill = shdFill,
                Tier = -1,
                Active = false
            };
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
