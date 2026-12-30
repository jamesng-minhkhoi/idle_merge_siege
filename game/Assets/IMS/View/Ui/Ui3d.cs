using System;
using System.Collections.Generic;
using IMS.Domain;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace IMS.View
{
    /// <summary>
    /// Loads 3D-rendered HUD sprites from Resources/UI3D/ with exact 9-slice borders.
    /// Missing pictures fall back cleanly to PaintedUi sprites (and portraits to
    /// PaintedUi.UnitPortraitSprite) with no error logs.
    /// </summary>
    public static class Ui3d
    {
        public const float TargetPpu = 300f; // 1080 wide = 360 logical * 3 px/logical

        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>(StringComparer.Ordinal);
        private static readonly HashSet<string> Missing = new HashSet<string>(StringComparer.Ordinal);
        private static readonly Dictionary<string, Sprite> PortraitCache = new Dictionary<string, Sprite>(StringComparer.Ordinal);
        private static readonly Dictionary<string, Sprite> CroppedPortraitCache = new Dictionary<string, Sprite>(StringComparer.Ordinal);
        private static readonly HashSet<string> MissingPortraits = new HashSet<string>(StringComparer.Ordinal);
        private static Sprite _plainPillSprite;

        public static void ClearCache()
        {
            Cache.Clear();
            Missing.Clear();
            PortraitCache.Clear();
            CroppedPortraitCache.Clear();
            MissingPortraits.Clear();
        }

        public static float BorderPixels(string name)
        {
            switch (name)
            {
                case "tray": return 48f;
                case "card": return 40f;
                case "btn_red": return 56f;
                case "btn_green": return 40f;
                case "pill":
                case "pill_brown":
                    return 32f;
                default: return 0f;
            }
        }

        public static string MapPaintedName(string paintedName)
        {
            switch (paintedName)
            {
                case "tray": return "tray";
                case "card": return "card";
                case "btn_red":
                case "btn_play": return "btn_red";
                case "btn_green": return "btn_green";
                case "pill_dark": return "pill";
                case "ic_coin": return "icon_coin";
                case "ic_swords": return "icon_swords";
                case "ic_star": return "star";
                case "ic_star_empty": return "star_empty";
                case "ic_retry": return "icon_retry";
                case "ic_frost": return "badge_frost";
                case "ic_grove": return "badge_grove";
                case "ic_ember": return "badge_ember";
                default: return null;
            }
        }

        public static Sprite TryLoad(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return null;
            }

            Sprite cached;
            if (Cache.TryGetValue(name, out cached))
            {
                if (cached != null) return cached;
                Cache.Remove(name);
            }
            if (Missing.Contains(name))
            {
                return null;
            }

            string path = "UI3D/" + name;
            float borderPx = BorderPixels(name);
            Sprite loaded = Resources.Load<Sprite>(path);
            if (loaded != null)
            {
                if (borderPx > 0f && loaded.border.sqrMagnitude < 0.01f && loaded.texture != null)
                {
                    float maxBX = Mathf.Max(0f, Mathf.Floor((loaded.rect.width - 2f) * 0.5f));
                    float maxBY = Mathf.Max(0f, Mathf.Floor((loaded.rect.height - 2f) * 0.5f));
                    float bx = Mathf.Min(borderPx, maxBX);
                    float by = Mathf.Min(borderPx, maxBY);
                    loaded = UnityEngine.Sprite.Create(
                        loaded.texture,
                        loaded.rect,
                        new Vector2(0.5f, 0.5f),
                        loaded.pixelsPerUnit,
                        0,
                        SpriteMeshType.FullRect,
                        new Vector4(bx, by, bx, by));
                    loaded.name = "UI3D_Sliced_" + name;
                }
                Cache[name] = loaded;
                return loaded;
            }

            Texture2D tex = Resources.Load<Texture2D>(path);
            if (tex != null)
            {
                float maxBX = Mathf.Max(0f, Mathf.Floor((tex.width - 2f) * 0.5f));
                float maxBY = Mathf.Max(0f, Mathf.Floor((tex.height - 2f) * 0.5f));
                float bx = borderPx > 0f ? Mathf.Min(borderPx, maxBX) : 0f;
                float by = borderPx > 0f ? Mathf.Min(borderPx, maxBY) : 0f;
                Sprite created = UnityEngine.Sprite.Create(
                    tex,
                    new Rect(0f, 0f, tex.width, tex.height),
                    new Vector2(0.5f, 0.5f),
                    100f,
                    0,
                    SpriteMeshType.FullRect,
                    new Vector4(bx, by, bx, by));
                created.name = "UI3D_" + name;
                Cache[name] = created;
                return created;
            }

            Missing.Add(name);
            return null;
        }

        public static Sprite SpriteOrPainted(string ui3dName, string paintedFallback, out bool fromUi3d)
        {
            Sprite s = TryLoad(ui3dName);
            if (s != null)
            {
                fromUi3d = true;
                return s;
            }
            fromUi3d = false;
            return PaintedUi.Sprite(paintedFallback);
        }

        public static Sprite SpriteOrPainted(string ui3dName, string paintedFallback)
        {
            bool unused;
            return SpriteOrPainted(ui3dName, paintedFallback, out unused);
        }

        public static Sprite SpriteOrPainted(string ui3dName, string ui3dFallback, string paintedFallback, out bool fromUi3d)
        {
            Sprite s = TryLoad(ui3dName) ?? TryLoad(ui3dFallback);
            if (s != null)
            {
                fromUi3d = true;
                return s;
            }
            fromUi3d = false;
            return PaintedUi.Sprite(paintedFallback);
        }

        public static void ApplySliced(Image img, string ui3dName, string paintedFallback)
        {
            if (img == null) return;
            bool fromUi3d;
            Sprite s = SpriteOrPainted(ui3dName, paintedFallback, out fromUi3d);
            ApplySprite(img, s, fromUi3d);
        }

        public static void ApplySlicedWithFallback(Image img, string ui3dName, string ui3dFallback, string paintedFallback)
        {
            if (img == null) return;
            bool fromUi3d;
            Sprite s = SpriteOrPainted(ui3dName, ui3dFallback, paintedFallback, out fromUi3d);
            ApplySprite(img, s, fromUi3d);
        }

        public static Sprite PlainRoundedPill()
        {
            if (_plainPillSprite != null) return _plainPillSprite;
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.name = "UI3D_PlainPill_Tex";
            tex.hideFlags = HideFlags.HideAndDontSave;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            var px = new Color32[size * size];
            const float half = size * 0.5f;
            const float radius = 26f;
            const float boxHalf = half - 1f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Abs(x + 0.5f - half) - (boxHalf - radius);
                    float dy = Mathf.Abs(y + 0.5f - half) - (boxHalf - radius);
                    float d = Mathf.Sqrt(Mathf.Max(dx, 0f) * Mathf.Max(dx, 0f) + Mathf.Max(dy, 0f) * Mathf.Max(dy, 0f))
                        + Mathf.Min(Mathf.Max(dx, dy), 0f) - radius;
                    byte a = (byte)Mathf.RoundToInt(Mathf.Clamp01(0.5f - d) * 255f);
                    px[y * size + x] = new Color32(255, 255, 255, a);
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            _plainPillSprite = Sprite.Create(
                tex,
                new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                new Vector4(28f, 28f, 28f, 28f));
            _plainPillSprite.name = "UI3D_PlainPill";
            _plainPillSprite.hideFlags = HideFlags.HideAndDontSave;
            return _plainPillSprite;
        }

        public static void ApplySprite(Image img, Sprite s, bool fromUi3d)
        {
            if (img == null) return;
            img.sprite = s;
            bool sliced = s != null && s.border.sqrMagnitude > 0.01f;
            img.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            img.pixelsPerUnitMultiplier = (sliced && fromUi3d)
                ? (TargetPpu / Mathf.Max(1f, s.pixelsPerUnit))
                : 1f;
        }

        public static Sprite TryLoadPortrait(string unitId)
        {
            if (string.IsNullOrEmpty(unitId)) return null;

            Sprite cached;
            if (PortraitCache.TryGetValue(unitId, out cached))
            {
                if (cached != null) return cached;
                PortraitCache.Remove(unitId);
            }
            if (MissingPortraits.Contains(unitId))
            {
                return null;
            }

            Sprite found = TryLoad("portrait_" + unitId)
                ?? TryLoad("portrait_" + unitId.ToUpperInvariant())
                ?? TryLoad("portrait_" + unitId.ToLowerInvariant());

            if (found != null)
            {
                PortraitCache[unitId] = found;
                return found;
            }

            MissingPortraits.Add(unitId);
            return null;
        }

        public static Sprite UnitPortrait(string unitId)
        {
            if (string.IsNullOrEmpty(unitId)) return null;
            Sprite cached;
            if (CroppedPortraitCache.TryGetValue(unitId, out cached))
            {
                if (cached != null) return cached;
                CroppedPortraitCache.Remove(unitId);
            }
            Sprite p = TryLoadPortrait(unitId) ?? PaintedUi.UnitPortraitSprite(unitId);
            Sprite cropped = CropToVisibleBounds(p, unitId);
            if (cropped != null)
            {
                CroppedPortraitCache[unitId] = cropped;
            }
            return cropped;
        }

        private static Sprite CropToVisibleBounds(Sprite source, string unitId)
        {
            if (source == null || source.texture == null) return source;
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null && !source.texture.isReadable) return source;

            Texture2D tex = source.texture;
            Rect sr = source.rect;
            Rect visible = FindVisibleBounds(tex, sr);
            if (visible.width < 4f || visible.height < 4f) return source;
            if (visible.width >= sr.width * 0.98f && visible.height >= sr.height * 0.98f) return source;

            Sprite cropped = Sprite.Create(
                tex,
                visible,
                new Vector2(0.5f, 0.5f),
                source.pixelsPerUnit,
                0,
                SpriteMeshType.FullRect);
            cropped.name = "UI3D_PortraitCrop_" + unitId;
            return cropped;
        }

        private static Rect FindVisibleBounds(Texture2D tex, Rect sr)
        {
            const int sampleSize = 64;
            int minX = sampleSize;
            int maxX = -1;
            int minY = sampleSize;
            int maxY = -1;

            if (tex.isReadable)
            {
                Color32[] px = tex.GetPixels32();
                int tw = tex.width;
                int th = tex.height;
                int xStart = Mathf.Clamp(Mathf.FloorToInt(sr.xMin), 0, tw - 1);
                int xEnd = Mathf.Clamp(Mathf.CeilToInt(sr.xMax), xStart + 1, tw);
                int yStart = Mathf.Clamp(Mathf.FloorToInt(sr.yMin), 0, th - 1);
                int yEnd = Mathf.Clamp(Mathf.CeilToInt(sr.yMax), yStart + 1, th);
                int pMinX = xEnd;
                int pMaxX = -1;
                int pMinY = yEnd;
                int pMaxY = -1;
                for (int y = yStart; y < yEnd; y++)
                {
                    int row = y * tw;
                    for (int x = xStart; x < xEnd; x++)
                    {
                        if (px[row + x].a > 12)
                        {
                            if (x < pMinX) pMinX = x;
                            if (x > pMaxX) pMaxX = x;
                            if (y < pMinY) pMinY = y;
                            if (y > pMaxY) pMaxY = y;
                        }
                    }
                }
                if (pMaxX < pMinX || pMaxY < pMinY) return sr;
                return Rect.MinMaxRect(pMinX, pMinY, pMaxX + 1, pMaxY + 1);
            }

            RenderTexture rt = RenderTexture.GetTemporary(sampleSize, sampleSize, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            RenderTexture prev = RenderTexture.active;
            var copy = new Texture2D(sampleSize, sampleSize, TextureFormat.RGBA32, false, true);
            try
            {
                RenderTexture.active = rt;
                GL.Clear(true, true, Color.clear);
                Graphics.Blit(tex, rt);
                RenderTexture.active = rt;
                copy.ReadPixels(new Rect(0f, 0f, sampleSize, sampleSize), 0, 0, false);
                copy.Apply(false, false);
                Color32[] px = copy.GetPixels32();
                int xStart = Mathf.Clamp(Mathf.FloorToInt((sr.xMin / Mathf.Max(1f, tex.width)) * sampleSize), 0, sampleSize - 1);
                int xEnd = Mathf.Clamp(Mathf.CeilToInt((sr.xMax / Mathf.Max(1f, tex.width)) * sampleSize), xStart + 1, sampleSize);
                int yStart = Mathf.Clamp(Mathf.FloorToInt((sr.yMin / Mathf.Max(1f, tex.height)) * sampleSize), 0, sampleSize - 1);
                int yEnd = Mathf.Clamp(Mathf.CeilToInt((sr.yMax / Mathf.Max(1f, tex.height)) * sampleSize), yStart + 1, sampleSize);
                for (int y = yStart; y < yEnd; y++)
                {
                    int row = y * sampleSize;
                    for (int x = xStart; x < xEnd; x++)
                    {
                        if (px[row + x].a > 12)
                        {
                            if (x < minX) minX = x;
                            if (x > maxX) maxX = x;
                            if (y < minY) minY = y;
                            if (y > maxY) maxY = y;
                        }
                    }
                }
            }
            finally
            {
                RenderTexture.active = prev;
                RenderTexture.ReleaseTemporary(rt);
                UnityEngine.Object.DestroyImmediate(copy);
            }

            if (maxX < minX || maxY < minY) return sr;
            float u0 = Mathf.Clamp01(minX / (float)sampleSize);
            float v0 = Mathf.Clamp01(minY / (float)sampleSize);
            float u1 = Mathf.Clamp01((maxX + 1) / (float)sampleSize);
            float v1 = Mathf.Clamp01((maxY + 1) / (float)sampleSize);
            float rx = Mathf.Max(sr.xMin, Mathf.Floor(u0 * tex.width));
            float ry = Mathf.Max(sr.yMin, Mathf.Floor(v0 * tex.height));
            float rxMax = Mathf.Min(sr.xMax, Mathf.Ceil(u1 * tex.width));
            float ryMax = Mathf.Min(sr.yMax, Mathf.Ceil(v1 * tex.height));
            return Rect.MinMaxRect(rx, ry, rxMax, ryMax);
        }

        public static Sprite FactionBadge(Faction faction)
        {
            switch (faction)
            {
                case Faction.Grove: return SpriteOrPainted("badge_grove", "ic_grove");
                case Faction.Frost: return SpriteOrPainted("badge_frost", "ic_frost");
                default: return SpriteOrPainted("badge_ember", "ic_ember");
            }
        }
    }
}
