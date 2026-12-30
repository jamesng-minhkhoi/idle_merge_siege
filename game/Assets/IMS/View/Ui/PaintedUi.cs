using System;
using System.Collections.Generic;
using IMS.Domain;
using UnityEngine;
using UnityEngine.UI;

namespace IMS.View
{
    /// <summary>
    /// Loads hand-painted UI sprites from Resources/Painted/Ui/ with 9-slice borders.
    /// Missing sprites fall back cleanly to procedural rounded-rectangle/icon sprites
    /// in the approved Concept A palette, with zero error logs.
    /// </summary>
    public static class PaintedUi
    {
        public static readonly Color32 Red = new Color32(0xA5, 0x34, 0x2B, 0xFF);
        public static readonly Color32 RedPressed = new Color32(0x7E, 0x24, 0x1D, 0xFF);
        public static readonly Color32 GoldRim = new Color32(0xC9, 0x96, 0x3F, 0xFF);
        public static readonly Color32 GoldRimDark = new Color32(0x9E, 0x71, 0x2B, 0xFF);
        public static readonly Color32 Green = new Color32(0x2F, 0x5B, 0x45, 0xFF);
        public static readonly Color32 GreenPressed = new Color32(0x21, 0x43, 0x32, 0xFF);
        public static readonly Color32 Paper = new Color32(0xF3, 0xE8, 0xD2, 0xFF);
        public static readonly Color32 PaperRim = new Color32(0xCD, 0xB7, 0x8F, 0xFF);
        public static readonly Color32 PaperChosen = new Color32(0xFF, 0xF5, 0xDE, 0xFF);
        public static readonly Color32 PaperChosenRim = new Color32(0xE6, 0xB3, 0x3A, 0xFF);
        public static readonly Color32 Tray = new Color32(0x4A, 0x3B, 0x2D, 0xFF);
        public static readonly Color32 TrayRim = new Color32(0x2E, 0x23, 0x1A, 0xFF);
        public static readonly Color32 TrayTopBevel = new Color32(0x6E, 0x58, 0x42, 0xFF);
        public static readonly Color32 Pill = new Color32(0x2E, 0x34, 0x31, 0xFF);
        public static readonly Color32 PillRim = new Color32(0x6C, 0x62, 0x52, 0xFF);
        public static readonly Color32 GoldStar = new Color32(0xF5, 0xC3, 0x42, 0xFF);
        public static readonly Color32 StarEmpty = new Color32(0x6B, 0x60, 0x54, 0xB4);
        public static readonly Color32 InkDark = new Color32(0x2A, 0x21, 0x19, 0xFF);
        public static readonly Color32 InkLight = new Color32(0xF8, 0xF0, 0xDD, 0xFF);
        public static readonly Color32 HpAlly = new Color32(0x46, 0xB8, 0x5A, 0xFF);
        public static readonly Color32 HpEnemy = new Color32(0xD1, 0x43, 0x38, 0xFF);

        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>(StringComparer.Ordinal);
        private static readonly Dictionary<string, Sprite> PortraitCache = new Dictionary<string, Sprite>(StringComparer.Ordinal);

        public static bool IsNineSlice(string name)
        {
            switch (name)
            {
                case "btn_red":
                case "btn_red_pressed":
                case "btn_green":
                case "btn_green_pressed":
                case "btn_play":
                case "btn_play_pressed":
                case "card":
                case "card_chosen":
                case "tray":
                case "pill_dark":
                case "plate_scout":
                    return true;
                default:
                    return false;
            }
        }

        public static Sprite Sprite(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                name = "pill_dark";
            }

            Sprite cached;
            if (Cache.TryGetValue(name, out cached) && cached != null)
            {
                return cached;
            }

            Sprite loaded = Resources.Load<Sprite>("Painted/Ui/" + name);
            if (loaded != null)
            {
                if (IsNineSlice(name) && loaded.border.sqrMagnitude < 0.01f && loaded.texture != null)
                {
                    float shortSide = Mathf.Min(loaded.rect.width, loaded.rect.height);
                    float b = Mathf.Round(shortSide * 0.22f);
                    loaded = UnityEngine.Sprite.Create(
                        loaded.texture,
                        loaded.rect,
                        new Vector2(0.5f, 0.5f),
                        loaded.pixelsPerUnit,
                        0,
                        SpriteMeshType.FullRect,
                        new Vector4(b, b, b, b));
                    loaded.name = "PaintedUi_Sliced_" + name;
                }
                Cache[name] = loaded;
                return loaded;
            }

            Sprite fallback = BuildFallback(name);
            Cache[name] = fallback;
            return fallback;
        }

        public static Sprite UnitPortraitSprite(string unitId)
        {
            if (string.IsNullOrEmpty(unitId))
            {
                return null;
            }

            Sprite cached;
            if (PortraitCache.TryGetValue(unitId, out cached) && cached != null)
            {
                return cached;
            }

            string path = "Painted/Units/" + unitId.ToLowerInvariant() + "_1";
            Texture2D tex = Resources.Load<Texture2D>(path);
            if (tex != null)
            {
                Sprite sp = UnityEngine.Sprite.Create(
                    tex,
                    new Rect(0f, 0f, tex.width, tex.height),
                    new Vector2(0.5f, 0.5f),
                    100f);
                sp.name = "PaintedPortrait_" + unitId;
                PortraitCache[unitId] = sp;
                return sp;
            }

            Sprite legacy = Resources.Load<Sprite>("UI/unit_" + unitId);
            PortraitCache[unitId] = legacy;
            return legacy;
        }

        public static string FactionIconName(Faction faction)
        {
            switch (faction)
            {
                case Faction.Grove: return "ic_grove";
                case Faction.Frost: return "ic_frost";
                default: return "ic_ember";
            }
        }

        public static void ApplySliced(Image img, string name)
        {
            if (img == null)
            {
                return;
            }
            Sprite s = Sprite(name);
            img.sprite = s;
            img.type = (s != null && s.border.sqrMagnitude > 0.01f) ? Image.Type.Sliced : Image.Type.Simple;
        }

        private static Sprite BuildFallback(string name)
        {
            switch (name)
            {
                case "btn_red":
                    return MakeRoundedRect(name, 64, Red, GoldRim, 4f, 10f, true);
                case "btn_red_pressed":
                    return MakeRoundedRect(name, 64, RedPressed, GoldRimDark, 4f, 10f, true);
                case "btn_green":
                    return MakeRoundedRect(name, 64, Green, GoldRim, 4f, 10f, true);
                case "btn_green_pressed":
                    return MakeRoundedRect(name, 64, GreenPressed, GoldRimDark, 4f, 10f, true);
                case "btn_play":
                    return MakeRoundedRect(name, 64, Red, GoldRim, 5f, 10f, true);
                case "btn_play_pressed":
                    return MakeRoundedRect(name, 64, RedPressed, GoldRimDark, 5f, 10f, true);
                case "card":
                    return MakeRoundedRect(name, 64, Paper, PaperRim, 3f, 9f, true);
                case "card_chosen":
                    return MakeRoundedRect(name, 64, PaperChosen, PaperChosenRim, 4f, 9f, true);
                case "tray":
                    return MakeRoundedRect(name, 64, Tray, TrayRim, 3f, 6f, true, TrayTopBevel);
                case "pill_dark":
                    return MakeRoundedRect(name, 64, Pill, PillRim, 2.5f, 16f, true);
                case "plate_scout":
                    return MakeRoundedRect(name, 64, Paper, PaperRim, 2.5f, 10f, true);
                case "pause":
                    return MakePauseIcon(name, 64);
                case "ic_coin":
                    return MakeCoinIcon(name, 48);
                case "ic_star":
                    return MakeStarIcon(name, 48, filled: true);
                case "ic_star_empty":
                    return MakeStarIcon(name, 48, filled: false);
                case "ic_ember":
                    return MakeEmberIcon(name, 48);
                case "ic_grove":
                    return MakeGroveIcon(name, 48);
                case "ic_frost":
                    return MakeFrostIcon(name, 48);
                case "ic_swords":
                    return MakeSwordsIcon(name, 64);
                case "ic_lock":
                    return MakeLockIcon(name, 48);
                case "ic_retry":
                    return MakeRetryIcon(name, 48);
                case "ic_speed1":
                    return MakeSpeedIcon(name, 48, doubleArrow: false);
                case "ic_speed2":
                    return MakeSpeedIcon(name, 48, doubleArrow: true);
                case "ic_plus":
                    return MakePlusIcon(name, 48);
                default:
                    return MakeRoundedRect(name, 64, Paper, PaperRim, 3f, 10f, true);
            }
        }

        private static Sprite MakeRoundedRect(
            string name,
            int size,
            Color32 fill,
            Color32 rim,
            float rimWidth,
            float radius,
            bool nineSlice,
            Color32? topBevel = null)
        {
            var tex = NewTex(name, size);
            var px = new Color32[size * size];
            float half = size * 0.5f;
            float maxR = Mathf.Min(radius, half - 2f);
            float boxHalf = half - 1.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Abs(x + 0.5f - half) - (boxHalf - maxR);
                    float dy = Mathf.Abs(y + 0.5f - half) - (boxHalf - maxR);
                    float d = Mathf.Sqrt(Mathf.Max(dx, 0f) * Mathf.Max(dx, 0f) + Mathf.Max(dy, 0f) * Mathf.Max(dy, 0f))
                              + Mathf.Min(Mathf.Max(dx, dy), 0f) - maxR;

                    float alpha = Mathf.Clamp01(0.5f - d);
                    if (alpha <= 0f)
                    {
                        px[y * size + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    Color col = fill;
                    if (topBevel.HasValue && y >= size - 6 && d < 0f && d > -rimWidth - 3f)
                    {
                        col = topBevel.Value;
                    }
                    else if (d > -rimWidth)
                    {
                        float rimT = Mathf.Clamp01((d + rimWidth) * 1.2f);
                        col = Color.Lerp(fill, rim, rimT);
                    }
                    col.a *= alpha;
                    px[y * size + x] = col;
                }
            }

            tex.SetPixels32(px);
            tex.Apply(false, true);
            float b = nineSlice ? Mathf.Round(size * 0.22f) : 0f;
            var border = new Vector4(b, b, b, b);
            var sp = UnityEngine.Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
            sp.name = "PaintedFallback_" + name;
            return sp;
        }

        private static Sprite MakePauseIcon(string name, int size)
        {
            var tex = NewTex(name, size);
            var px = new Color32[size * size];
            float half = size * 0.5f;
            float r = 12f;
            float boxHalf = half - 2f;
            float rimW = 3.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float fx = x + 0.5f;
                    float fy = y + 0.5f;
                    float dx = Mathf.Abs(fx - half) - (boxHalf - r);
                    float dy = Mathf.Abs(fy - half) - (boxHalf - r);
                    float d = Mathf.Sqrt(Mathf.Max(dx, 0f) * Mathf.Max(dx, 0f) + Mathf.Max(dy, 0f) * Mathf.Max(dy, 0f))
                              + Mathf.Min(Mathf.Max(dx, dy), 0f) - r;
                    float alpha = Mathf.Clamp01(0.5f - d);
                    if (alpha <= 0f)
                    {
                        px[y * size + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    Color col = d > -rimW ? (Color)Color.Lerp(Pill, GoldRim, Mathf.Clamp01((d + rimW) * 1.1f)) : (Color)Pill;

                    // Two vertical bars in center.
                    bool inBarY = fy >= size * 0.27f && fy <= size * 0.73f;
                    bool inLeftBar = inBarY && fx >= size * 0.30f && fx <= size * 0.44f;
                    bool inRightBar = inBarY && fx >= size * 0.56f && fx <= size * 0.70f;
                    if (inLeftBar || inRightBar)
                    {
                        col = InkLight;
                    }
                    col.a = alpha;
                    px[y * size + x] = col;
                }
            }
            return FinishSprite(tex, px, name);
        }

        private static Sprite MakeCoinIcon(string name, int size)
        {
            var tex = NewTex(name, size);
            var px = new Color32[size * size];
            float c = size * 0.5f;
            float outer = size * 0.42f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - c;
                    float dy = y + 0.5f - c;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(outer - d + 0.5f);
                    if (a <= 0f) continue;
                    Color col = d > outer - 4f ? new Color32(0xC2, 0x89, 0x28, 0xFF)
                              : d > outer - 6.5f ? new Color32(0xFF, 0xDF, 0x7A, 0xFF)
                              : (dx < 0f && dy > 0f && d < outer * 0.5f) ? new Color32(0xFF, 0xEA, 0x9C, 0xFF)
                              : (Color)GoldStar;
                    col.a = a;
                    px[y * size + x] = col;
                }
            }
            return FinishSprite(tex, px, name);
        }

        private static Sprite MakeStarIcon(string name, int size, bool filled)
        {
            var tex = NewTex(name, size);
            var px = new Color32[size * size];
            float c = size * 0.5f;
            float rOuter = size * 0.44f;
            float rInner = size * 0.19f;
            Color fillCol = filled ? (Color)GoldStar : new Color(0.24f, 0.21f, 0.18f, 0.45f);
            Color rimCol = filled ? (Color)GoldRimDark : (Color)StarEmpty;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float px0 = x + 0.5f - c;
                    float py0 = y + 0.5f - c;
                    float ang = Mathf.Atan2(py0, px0) - Mathf.PI * 0.5f;
                    float sector = Mathf.PI * 2f / 5f;
                    float mod = Mathf.Repeat(ang, sector);
                    if (mod > sector * 0.5f) mod = sector - mod;
                    float t = mod / (sector * 0.5f);
                    float edge = (rOuter * rInner) / Mathf.Lerp(rInner, rOuter, t);
                    float d = Mathf.Sqrt(px0 * px0 + py0 * py0) - edge;
                    float a = Mathf.Clamp01(0.6f - d);
                    if (a <= 0f) continue;
                    Color col = d > -3.0f ? rimCol : fillCol;
                    col.a *= a;
                    px[y * size + x] = col;
                }
            }
            return FinishSprite(tex, px, name);
        }

        private static Sprite MakeEmberIcon(string name, int size)
        {
            var tex = NewTex(name, size);
            var px = new Color32[size * size];
            float c = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f - c) / (size * 0.36f);
                    float ny = (y + 0.5f - c) / (size * 0.42f);
                    float w = Mathf.Clamp01(1f - (ny + 0.25f) * 0.65f);
                    float d = Mathf.Sqrt((nx / Mathf.Max(0.15f, w)) * (nx / Mathf.Max(0.15f, w)) + (ny + 0.15f) * (ny + 0.15f)) - 0.85f;
                    float a = Mathf.Clamp01(0.18f - d) * 6f;
                    if (a <= 0f) continue;
                    Color col = d > -0.25f ? new Color32(0xD9, 0x4A, 0x22, 0xFF) : new Color32(0xFF, 0x9C, 0x33, 0xFF);
                    col.a = Mathf.Clamp01(a);
                    px[y * size + x] = col;
                }
            }
            return FinishSprite(tex, px, name);
        }

        private static Sprite MakeGroveIcon(string name, int size)
        {
            var tex = NewTex(name, size);
            var px = new Color32[size * size];
            float c = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f - c) / (size * 0.38f);
                    float ny = (y + 0.5f - c) / (size * 0.42f);
                    float u = (nx + ny) * 0.707f;
                    float v = (nx - ny) * 0.707f;
                    float d = u * u * 0.7f + v * v * 2.1f - 0.75f;
                    float a = Mathf.Clamp01(-d * 6f);
                    if (a <= 0f) continue;
                    Color col = Mathf.Abs(u) < 0.08f ? new Color32(0x2F, 0x5B, 0x30, 0xFF) : new Color32(0x5B, 0xAD, 0x42, 0xFF);
                    col.a = a;
                    px[y * size + x] = col;
                }
            }
            return FinishSprite(tex, px, name);
        }

        private static Sprite MakeFrostIcon(string name, int size)
        {
            var tex = NewTex(name, size);
            var px = new Color32[size * size];
            float c = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f - c) / (size * 0.40f);
                    float ny = (y + 0.5f - c) / (size * 0.40f);
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    float arm0 = Mathf.Abs(nx);
                    float arm1 = Mathf.Abs(nx * 0.5f + ny * 0.866f);
                    float arm2 = Mathf.Abs(nx * 0.5f - ny * 0.866f);
                    bool hit = r < 0.92f && (arm0 < 0.14f || arm1 < 0.14f || arm2 < 0.14f || r < 0.28f);
                    if (hit)
                    {
                        px[y * size + x] = new Color32(0x6C, 0xCB, 0xFF, 0xFF);
                    }
                }
            }
            return FinishSprite(tex, px, name);
        }

        private static Sprite MakeSwordsIcon(string name, int size)
        {
            var tex = NewTex(name, size);
            var px = new Color32[size * size];
            float c = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f - c) / (size * 0.44f);
                    float ny = (y + 0.5f - c) / (size * 0.44f);
                    if (Mathf.Abs(nx) > 1f || Mathf.Abs(ny) > 1f) continue;

                    bool bladeA = Mathf.Abs(nx - ny) < 0.13f && (nx + ny) > -1.1f && (nx + ny) < 1.55f;
                    bool bladeB = Mathf.Abs(nx + ny) < 0.13f && (ny - nx) > -1.1f && (ny - nx) < 1.55f;
                    bool guardA = Mathf.Abs(nx + ny + 0.65f) < 0.10f && Mathf.Abs(nx - ny) < 0.48f;
                    bool guardB = Mathf.Abs(ny - nx + 0.65f) < 0.10f && Mathf.Abs(nx + ny) < 0.48f;

                    if (guardA || guardB)
                    {
                        px[y * size + x] = GoldRim;
                    }
                    else if (bladeA || bladeB)
                    {
                        px[y * size + x] = InkLight;
                    }
                }
            }
            return FinishSprite(tex, px, name);
        }

        private static Sprite MakeLockIcon(string name, int size)
        {
            var tex = NewTex(name, size);
            var px = new Color32[size * size];
            float c = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f - c) / (size * 0.40f);
                    float ny = (y + 0.5f - c) / (size * 0.40f);
                    bool body = Mathf.Abs(nx) <= 0.62f && ny >= -0.78f && ny <= 0.12f;
                    float sr = Mathf.Sqrt(nx * nx + (ny - 0.18f) * (ny - 0.18f));
                    bool shackle = ny >= 0.08f && sr >= 0.28f && sr <= 0.50f;
                    bool hole = Mathf.Sqrt(nx * nx + (ny + 0.30f) * (ny + 0.30f)) < 0.13f;
                    if (body && !hole)
                    {
                        px[y * size + x] = InkLight;
                    }
                    else if (shackle)
                    {
                        px[y * size + x] = InkLight;
                    }
                }
            }
            return FinishSprite(tex, px, name);
        }

        private static Sprite MakeRetryIcon(string name, int size)
        {
            var tex = NewTex(name, size);
            var px = new Color32[size * size];
            float c = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f - c) / (size * 0.42f);
                    float ny = (y + 0.5f - c) / (size * 0.42f);
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    float ang = Mathf.Atan2(ny, nx) * Mathf.Rad2Deg;
                    bool arc = r >= 0.48f && r <= 0.78f && !(ang > 20f && ang < 90f);
                    bool head = nx >= 0.16f && nx <= 0.72f && ny >= 0.18f && ny <= 0.72f && (nx - ny) > -0.35f;
                    if (arc || head)
                    {
                        px[y * size + x] = InkLight;
                    }
                }
            }
            return FinishSprite(tex, px, name);
        }

        private static Sprite MakeSpeedIcon(string name, int size, bool doubleArrow)
        {
            var tex = NewTex(name, size);
            var px = new Color32[size * size];
            float c = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f - c) / (size * 0.44f);
                    float ny = (y + 0.5f - c) / (size * 0.44f);
                    float ay = Mathf.Abs(ny);
                    bool a1 = doubleArrow
                        ? (nx >= -0.78f && nx <= 0.02f && ay <= (0.02f - nx) * 0.9f)
                        : (nx >= -0.36f && nx <= 0.46f && ay <= (0.46f - nx) * 0.85f);
                    bool a2 = doubleArrow && (nx >= -0.02f && nx <= 0.78f && ay <= (0.78f - nx) * 0.9f);
                    if (a1 || a2)
                    {
                        px[y * size + x] = InkLight;
                    }
                }
            }
            return FinishSprite(tex, px, name);
        }

        private static Sprite MakePlusIcon(string name, int size)
        {
            var tex = NewTex(name, size);
            var px = new Color32[size * size];
            float c = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float ax = Mathf.Abs(x + 0.5f - c) / (size * 0.40f);
                    float ay = Mathf.Abs(y + 0.5f - c) / (size * 0.40f);
                    bool bar = (ax <= 0.22f && ay <= 0.92f) || (ay <= 0.22f && ax <= 0.92f);
                    if (bar)
                    {
                        px[y * size + x] = new Color32(0x52, 0x43, 0x31, 0xFF);
                    }
                }
            }
            return FinishSprite(tex, px, name);
        }

        private static Texture2D NewTex(string name, int size)
        {
            return new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "PaintedFallbackTex_" + name,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
        }

        private static Sprite FinishSprite(Texture2D tex, Color32[] px, string name)
        {
            tex.SetPixels32(px);
            tex.Apply(false, true);
            var sp = UnityEngine.Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            sp.name = "PaintedFallback_" + name;
            return sp;
        }
    }
}
