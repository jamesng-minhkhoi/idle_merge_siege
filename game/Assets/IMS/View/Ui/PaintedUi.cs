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
        public static readonly Color32 VeilDarkGreen = new Color(0.08f, 0.14f, 0.08f, 0.45f);
        public static readonly Color32 BackdropGreen = new Color32(0x1D, 0x2B, 0x1C, 0xFF);
        public static readonly Color32 FortPageGround = new Color32(0x3A, 0x56, 0x2A, 0xFF);
        public static readonly Color32 MeadowBg = new Color32(0x5E, 0x7E, 0x32, 0xFF);
        public static readonly Color32 MeadowLight = new Color32(0x76, 0x97, 0x3C, 0xFF);
        public static readonly Color32 MeadowDark = new Color32(0x4C, 0x6A, 0x28, 0xFF);
        public static readonly Color32 PackEmber = new Color32(0xA5, 0x34, 0x2B, 0xFF);
        public static readonly Color32 PackGrove = new Color32(0x2F, 0x5B, 0x45, 0xFF);
        public static readonly Color32 PackFrost = new Color32(0x2A, 0x5E, 0x8C, 0xFF);
        public static readonly Color32 PackLocked = new Color32(0x56, 0x5B, 0x58, 0xFF);
        public static readonly Color32 PackLockedRim = new Color32(0x3D, 0x41, 0x3E, 0xFF);
        public static readonly Color32 MapStoneTop = new Color32(0xC8, 0xCC, 0xC4, 0xFF);
        public static readonly Color32 MapStoneRim = new Color32(0x7E, 0x83, 0x7B, 0xFF);
        public static readonly Color32 MapStoneLockedTop = new Color32(0x96, 0x9B, 0x97, 0xFF);
        public static readonly Color32 MapStoneLockedRim = new Color32(0x5B, 0x60, 0x5D, 0xFF);
        public static readonly Color32 MapPathSand = new Color32(0xE2, 0xC8, 0x92, 0xFF);
        public static readonly Color32 MapPathEdge = new Color32(0x88, 0x6D, 0x43, 0xFF);
        public static readonly Color32 MedalLocked = new Color32(0x4B, 0x4E, 0x4C, 0xFF);
        public static readonly Color32 MedalLockedRim = new Color32(0x78, 0x7D, 0x79, 0xFF);
        public static readonly Color32 MedalOpen = new Color32(0x2A, 0x3E, 0x33, 0xFF);
        public static readonly Color32 MedalDone = new Color32(0x2F, 0x52, 0x3C, 0xFF);
        public static readonly Color32 PillGold = new Color32(0xD9, 0xA6, 0x41, 0xFF);
        public static readonly Color32 PillGoldRim = new Color32(0x8C, 0x62, 0x1E, 0xFF);
        public static readonly Color32 PillDarkPressed = new Color32(0x1E, 0x23, 0x21, 0xFF);
        public static readonly Color32 ToggleOff = new Color32(0x43, 0x47, 0x44, 0xFF);
        public static readonly Color32 PathDone = new Color32(0xE8, 0xBC, 0x4C, 0xFF);
        public static readonly Color32 PathLocked = new Color32(0x28, 0x36, 0x23, 0x99);

        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>(StringComparer.Ordinal);
        private static readonly Dictionary<string, Sprite> PortraitCache = new Dictionary<string, Sprite>(StringComparer.Ordinal);
        private static readonly Dictionary<int, Sprite> FieldBgCache = new Dictionary<int, Sprite>();
        private static readonly Dictionary<int, Sprite> FortHeaderCache = new Dictionary<int, Sprite>();
        private static readonly Dictionary<int, Texture2D> MapBgTexCache = new Dictionary<int, Texture2D>();

        private static readonly string[] FieldNames = new string[]
        {
            "field_meadow",
            "field_autumn",
            "field_snow",
            "field_ember"
        };

        private static readonly string[] MapNames = new string[]
        {
            "map_meadow",
            "map_autumn",
            "map_snow",
            "map_ember"
        };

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
                case "pill_dark_pressed":
                case "pill_gold":
                case "plate_scout":
                case "pack_ember":
                case "pack_ember_chosen":
                case "pack_grove":
                case "pack_grove_chosen":
                case "pack_frost":
                case "pack_frost_chosen":
                case "pack_locked":
                    return true;
                default:
                    return false;
            }
        }

        public static Texture2D MapBackgroundTexture(int level)
        {
            int idx = BattleGround.RegionOf(level);
            Texture2D cached;
            if (MapBgTexCache.TryGetValue(idx, out cached) && cached != null)
            {
                return cached;
            }

            string mapName = MapNames[Mathf.Clamp(idx, 0, MapNames.Length - 1)];
            Texture2D loaded = Resources.Load<Texture2D>("UI3D/siege_" + mapName);
            if (loaded == null)
            {
                loaded = Resources.Load<Texture2D>("Painted/Ground/" + mapName);
            }
            if (loaded == null)
            {
                loaded = Resources.Load<Texture2D>("Painted/Ground/map_meadow");
            }
            if (loaded != null)
            {
                loaded.wrapMode = TextureWrapMode.Repeat;
                MapBgTexCache[idx] = loaded;
                return loaded;
            }

            Texture2D calm = BuildCalmMeadowTexture("MapMeadowFallback_" + idx, idx);
            MapBgTexCache[idx] = calm;
            return calm;
        }

        public static Sprite FortHeaderBackdropSprite(int level)
        {
            int idx = BattleGround.RegionOf(level);
            Sprite cached;
            if (FortHeaderCache.TryGetValue(idx, out cached) && cached != null)
            {
                return cached;
            }

            string landName = FieldNames[Mathf.Clamp(idx, 0, FieldNames.Length - 1)];
            Texture2D tex = Resources.Load<Texture2D>("Painted/Ground/" + landName);
            if (tex == null)
            {
                tex = Resources.Load<Texture2D>("Painted/Ground/field_meadow");
            }
            if (tex != null)
            {
                // Crop strictly the top 25.8% (sky + castle fort + courtyard lip), above all red/cream tiles.
                float keepFrac = 0.258f;
                float cropH = Mathf.Max(1f, Mathf.Floor(tex.height * keepFrac));
                float cropY = Mathf.Max(0f, tex.height - cropH);
                Sprite sp = UnityEngine.Sprite.Create(
                    tex,
                    new Rect(0f, cropY, tex.width, cropH),
                    new Vector2(0.5f, 1f),
                    100f);
                sp.name = "PaintedFortHeader_" + idx;
                FortHeaderCache[idx] = sp;
                return sp;
            }
            return null;
        }

        public static void ApplyFortHeaderBackdrop(Image bgImg, int level)
        {
            if (bgImg == null) return;
            Sprite sp = FortHeaderBackdropSprite(level);
            if (sp != null)
            {
                bgImg.sprite = sp;
                bgImg.color = Color.white;
                var fit = bgImg.GetComponent<AspectRatioFitter>();
                if (fit != null)
                {
                    fit.aspectMode = AspectRatioFitter.AspectMode.WidthControlsHeight;
                    fit.aspectRatio = sp.rect.width / Mathf.Max(1f, sp.rect.height);
                }
            }
            else
            {
                bgImg.sprite = null;
                bgImg.color = FortPageGround;
            }
        }

        public static Sprite FieldBackgroundSprite(int level)
        {
            int idx = BattleGround.RegionOf(level);
            Sprite cached;
            if (FieldBgCache.TryGetValue(idx, out cached) && cached != null)
            {
                return cached;
            }

            string landName = FieldNames[Mathf.Clamp(idx, 0, FieldNames.Length - 1)];
            Texture2D tex = Resources.Load<Texture2D>("Painted/Ground/" + landName);
            if (tex == null)
            {
                tex = Resources.Load<Texture2D>("Painted/Ground/field_meadow");
            }
            if (tex != null)
            {
                Sprite sp = UnityEngine.Sprite.Create(
                    tex,
                    new Rect(0f, 0f, tex.width, tex.height),
                    new Vector2(0.5f, 0.5f),
                    100f);
                sp.name = "PaintedFieldBg_" + idx;
                FieldBgCache[idx] = sp;
                return sp;
            }
            return null;
        }

        public static void ApplyFieldBackdrop(Image bgImg, int level)
        {
            if (bgImg == null) return;
            Sprite sp = FieldBackgroundSprite(level);
            if (sp != null)
            {
                bgImg.sprite = sp;
                bgImg.color = Color.white;
                var fit = bgImg.GetComponent<AspectRatioFitter>();
                if (fit != null)
                {
                    fit.aspectRatio = sp.rect.width / Mathf.Max(1f, sp.rect.height);
                }
            }
            else
            {
                bgImg.sprite = null;
                bgImg.color = MeadowBg;
            }
        }

        public static Sprite Sprite(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                name = "pill_dark";
            }

            if (PaintedLook.World3D)
            {
                string ui3dName = Ui3d.MapPaintedName(name);
                if (ui3dName != null)
                {
                    Sprite ui3d = Ui3d.TryLoad(ui3dName);
                    if (ui3d != null) return ui3d;
                }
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

            // UI only: Painted/Units also controls battlefield rendering.
            if (unitId == "E04" || unitId == "G04" || unitId == "F03" || unitId == "F04")
                return Ui3d.TryLoadPortrait(unitId);

            if (PaintedLook.World3D)
            {
                Sprite ui3dPortrait = Ui3d.TryLoadPortrait(unitId);
                if (ui3dPortrait != null) return ui3dPortrait;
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
            if (PaintedLook.World3D)
            {
                string ui3dName = Ui3d.MapPaintedName(name);
                if (ui3dName != null)
                {
                    Ui3d.ApplySliced(img, ui3dName, name);
                    return;
                }
            }
            Sprite s = Sprite(name);
            img.sprite = s;
            img.type = (s != null && s.border.sqrMagnitude > 0.01f) ? Image.Type.Sliced : Image.Type.Simple;
            img.pixelsPerUnitMultiplier = 1f;
        }

        public static Sprite ResolvePart(string part)
        {
            if (string.IsNullOrEmpty(part))
            {
                return Sprite("card");
            }
            if (part.StartsWith("unit_", StringComparison.Ordinal))
            {
                Sprite portrait = UnitPortraitSprite(part.Substring(5));
                if (portrait != null) return portrait;
            }
            string mapped = MapPartName(part);
            if (mapped != null)
            {
                return Sprite(mapped);
            }
            return null;
        }

        public static string MapPartName(string part)
        {
            if (string.IsNullOrEmpty(part)) return null;
            switch (part)
            {
                case "btn_main_rest": return "btn_red";
                case "btn_main_pressed": return "btn_red_pressed";
                case "btn_main_disabled": return "pill_dark";
                case "btn_tag_linen":
                case "btn_tag_linen_quiet":
                case "wax_tag_front":
                case "bit_faction_disc":
                case "container_seal_ring":
                    return "pill_dark";
                case "wax_tag_back":
                case "bit_check_badge":
                    return "pill_gold";
                case "btn_back": return "btn_back";
                case "btn_pause": return "pause";
                case "switch_strap_on": return "toggle_on";
                case "container_field_report":
                case "container_victory_banner":
                case "container_torn_pennant":
                case "container_sand_timer":
                case "container_trunk":
                case "container_seal_rail":
                case "container_marching_order":
                case "container_chalk_slate":
                case "container_mini_case":
                case "container_mini_case_looks":
                case "container_crate":
                case "container_scales":
                case "container_scales_level":
                case "container_battle_banner":
                case "title_plaque_linen":
                case "bit_nest_rim":
                    return "card";
                case "container_tray_drawer":
                case "container_map_cloth":
                    return "tray";
                case "container_purse_1":
                case "container_purse_2":
                case "container_purse_3":
                case "container_purse_4":
                    return "ic_coins_pile";
                case "icon_coin":
                case "icon_credit":
                    return "ic_coin";
                case "icon_star_full": return "ic_star";
                case "bit_star_empty":
                case "bit_star_outline":
                    return "ic_star_empty";
                case "icon_faction_ember":
                case "pennant_ember":
                    return "ic_ember";
                case "icon_faction_grove":
                case "pennant_grove":
                    return "ic_grove";
                case "icon_faction_frost":
                case "pennant_frost":
                    return "ic_frost";
                case "icon_check": return "ic_check";
                case "bit_lock_icon": return "ic_lock";
                case "icon_horn": return "ic_sound";
                case "icon_lute": return "ic_music";
                case "icon_bell": return "ic_vibration";
                case "bit_motion": return "ic_motion";
                case "icon_speech":
                case "bit_speech":
                    return "ic_globe";
                case "icon_fort_node":
                case "fort_mini":
                    return "ic_fort";
                case "bit_map_flag": return "ic_flag";
                case "icon_role_shield":
                case "icon_role_bow":
                case "icon_role_orb":
                case "icon_role_heart":
                case "icon_role_sword":
                    return "ic_swords";
                default:
                    return null;
            }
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
                case "pill_dark_pressed":
                    return MakeRoundedRect(name, 64, PillDarkPressed, PillRim, 2.5f, 16f, true);
                case "pill_gold":
                    return MakeRoundedRect(name, 64, PillGold, PillGoldRim, 3f, 16f, true);
                case "plate_scout":
                    return MakeRoundedRect(name, 64, Paper, PaperRim, 2.5f, 10f, true);
                case "pack_ember":
                    return MakeRoundedRect(name, 64, PackEmber, RedPressed, 3.5f, 10f, true);
                case "pack_ember_chosen":
                    return MakeRoundedRect(name, 64, PackEmber, GoldStar, 5.5f, 10f, true);
                case "pack_grove":
                    return MakeRoundedRect(name, 64, PackGrove, GreenPressed, 3.5f, 10f, true);
                case "pack_grove_chosen":
                    return MakeRoundedRect(name, 64, PackGrove, GoldStar, 5.5f, 10f, true);
                case "pack_frost":
                    return MakeRoundedRect(name, 64, PackFrost, new Color32(0x1C, 0x41, 0x62, 0xFF), 3.5f, 10f, true);
                case "pack_frost_chosen":
                    return MakeRoundedRect(name, 64, PackFrost, GoldStar, 5.5f, 10f, true);
                case "pack_locked":
                    return MakeRoundedRect(name, 64, PackLocked, PackLockedRim, 3.5f, 10f, true);
                case "pause":
                    return MakePauseIcon(name, 128);
                case "btn_back":
                    return MakeBackButtonIcon(name, 128);
                case "btn_settings":
                    return MakeSettingsButtonIcon(name, 128);
                case "map_stop_stone":
                    return MakeStopStone(name, 256, MapStoneTop, MapStoneRim, new Color32(0x28, 0x33, 0x1E, 0x66));
                case "map_stop_locked":
                    return MakeStopStone(name, 256, MapStoneLockedTop, MapStoneLockedRim, new Color32(0x1E, 0x26, 0x18, 0x55));
                case "map_stop_glow":
                    return MakeStopGlowRing(name, 256, GoldStar);
                case "fort_fade_bottom":
                    return MakeVerticalFadeSprite(name, 8, 64, FortPageGround);
                case "medal_locked":
                    return MakeMedal(name, 128, MedalLocked, MedalLockedRim, 10f);
                case "medal_open":
                    return MakeMedal(name, 128, MedalOpen, GoldStar, 12f);
                case "medal_done":
                    return MakeMedal(name, 128, MedalDone, GoldRim, 10f);
                case "toggle_on":
                    return MakeToggle(name, 176, 88, on: true);
                case "toggle_off":
                    return MakeToggle(name, 176, 88, on: false);
                case "ic_coin":
                    return MakeCoinIcon(name, 128);
                case "ic_coins_pile":
                    return MakeCoinsPileIcon(name, 256);
                case "ic_star":
                    return MakeStarIcon(name, 128, filled: true);
                case "ic_star_empty":
                    return MakeStarIcon(name, 128, filled: false);
                case "ic_ember":
                    return MakeEmberIcon(name, 256);
                case "ic_grove":
                    return MakeGroveIcon(name, 256);
                case "ic_frost":
                    return MakeFrostIcon(name, 256);
                case "ic_swords":
                    return MakeSwordsIcon(name, 128);
                case "ic_lock":
                    return MakeLockIcon(name, 128);
                case "ic_retry":
                    return MakeRetryIcon(name, 128);
                case "ic_speed1":
                    return MakeSpeedIcon(name, 128, doubleArrow: false);
                case "ic_speed2":
                    return MakeSpeedIcon(name, 128, doubleArrow: true);
                case "ic_plus":
                    return MakePlusIcon(name, 128);
                case "ic_check":
                    return MakeCheckIcon(name, 128);
                case "ic_arrow_right":
                    return MakeArrowRightIcon(name, 128);
                case "ic_sound":
                    return MakeSoundIcon(name, 128);
                case "ic_music":
                    return MakeMusicIcon(name, 128);
                case "ic_vibration":
                    return MakeVibrationIcon(name, 128);
                case "ic_motion":
                    return MakeMotionIcon(name, 128);
                case "ic_globe":
                    return MakeGlobeIcon(name, 128);
                case "ic_settings":
                    return MakeSettingsIcon(name, 128);
                case "ic_hourglass":
                    return MakeHourglassIcon(name, 256);
                case "ic_crown":
                    return MakeCrownIcon(name, 256);
                case "ic_shield_broken":
                    return MakeBrokenShieldIcon(name, 256);
                case "ic_fort":
                    return MakeFortIcon(name, 128);
                case "ic_flag":
                    return MakeFlagIcon(name, 256);
                case "ic_leave":
                    return MakeLeaveIcon(name, 256);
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
            var tex = NewIconTex(name, size);
            var px = new Color32[size * size];
            float half = size * 0.5f;
            float r = size * 0.19f;
            float boxHalf = half - size * 0.03f;
            float rimW = size * 0.055f;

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
                    if (alpha <= 0f) continue;

                    Color col = d > -rimW ? Color.Lerp(Pill, GoldRim, Mathf.Clamp01((d + rimW) * 0.8f)) : (Color)Pill;

                    float barHalfW = size * 0.07f;
                    float barHalfH = size * 0.23f;
                    float dLeft = RoundedBoxSdf(fx - size * 0.37f, fy - half, barHalfW, barHalfH, size * 0.025f);
                    float dRight = RoundedBoxSdf(fx - size * 0.63f, fy - half, barHalfW, barHalfH, size * 0.025f);
                    float barCov = Mathf.Clamp01(0.5f - Mathf.Min(dLeft, dRight));
                    col = Color.Lerp(col, InkLight, barCov);
                    col.a = alpha;
                    px[y * size + x] = col;
                }
            }
            return FinishIconSprite(tex, px, name);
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
            var tex = NewIconTex(name, size);
            var px = new Color32[size * size];
            float c = size * 0.5f;
            float inv = 1f / (size * 0.40f);
            float aa = inv * 1.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f - c) * inv;
                    float ny = (y + 0.5f - c) * inv;
                    float taper = Mathf.Clamp(1f - (ny + 0.4f) * 0.58f, 0.14f, 1.35f);
                    float dOuter = Mathf.Sqrt((nx / taper) * (nx / taper) + (ny + 0.18f) * (ny + 0.18f)) - 0.80f;
                    float a = Mathf.Clamp01((0.0f - dOuter) / aa + 0.5f);
                    if (a <= 0f) continue;
                    Color col = new Color32(0xD9, 0x4A, 0x22, 0xFF);
                    float dInner = Mathf.Sqrt((nx / Mathf.Max(0.14f, taper * 0.62f)) * (nx / Mathf.Max(0.14f, taper * 0.62f)) + (ny + 0.30f) * (ny + 0.30f)) - 0.52f;
                    float innerCov = Mathf.Clamp01((0.0f - dInner) / aa + 0.5f);
                    col = Color.Lerp(col, new Color32(0xFF, 0xB8, 0x3D, 0xFF), innerCov);
                    col.a = a;
                    px[y * size + x] = col;
                }
            }
            return FinishIconSprite(tex, px, name);
        }

        private static Sprite MakeGroveIcon(string name, int size)
        {
            var tex = NewIconTex(name, size);
            var px = new Color32[size * size];
            float c = size * 0.5f;
            float inv = 1f / (size * 0.42f);
            float aa = inv * 1.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f - c) * inv;
                    float ny = (y + 0.5f - c) * inv;
                    float u = (nx + ny) * 0.7071f;
                    float v = (nx - ny) * 0.7071f;
                    float dLeaf = (Mathf.Sqrt(u * u * 0.72f + v * v * 2.1f) - 0.82f);
                    float a = Mathf.Clamp01((0.0f - dLeaf) / aa + 0.5f);
                    if (a <= 0f) continue;
                    Color col = Color.Lerp(new Color32(0x46, 0x99, 0x38, 0xFF), new Color32(0x78, 0xC8, 0x52, 0xFF), Mathf.Clamp01(0.5f + u * 0.5f));
                    float vein = Mathf.Clamp01(1f - Mathf.Abs(v) / 0.06f) * Mathf.Clamp01((0.7f - Mathf.Abs(u)) * 4f);
                    col = Color.Lerp(col, new Color32(0x28, 0x52, 0x26, 0xFF), vein * 0.85f);
                    float rim = Mathf.Clamp01((dLeaf + 0.10f) / 0.10f);
                    col = Color.Lerp(col, new Color32(0x2C, 0x5A, 0x28, 0xFF), rim * 0.7f);
                    col.a = a;
                    px[y * size + x] = col;
                }
            }
            return FinishIconSprite(tex, px, name);
        }

        private static Sprite MakeFrostIcon(string name, int size)
        {
            var tex = NewIconTex(name, size);
            var px = new Color32[size * size];
            float c = size * 0.5f;
            float inv = 1f / (size * 0.42f);
            float aa = inv * 1.4f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f - c) * inv;
                    float ny = (y + 0.5f - c) * inv;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    float dArms = 10f;
                    for (int k = 0; k < 3; k++)
                    {
                        float ang = k * Mathf.PI / 3f;
                        float ca = Mathf.Cos(ang);
                        float sa = Mathf.Sin(ang);
                        float rx = Mathf.Abs(nx * ca + ny * sa);
                        float ry = Mathf.Abs(-nx * sa + ny * ca);
                        float dBar = RoundedBoxSdf(rx, ry, 0.095f, 0.88f, 0.08f);
                        float dTip = Mathf.Min(
                            DistToSeg(new Vector2(rx, ry), new Vector2(0f, 0.52f), new Vector2(0.24f, 0.72f)) - 0.065f,
                            DistToSeg(new Vector2(rx, ry), new Vector2(0f, 0.52f), new Vector2(-0.24f, 0.72f)) - 0.065f);
                        dArms = Mathf.Min(dArms, Mathf.Min(dBar, dTip));
                    }
                    float dHex = r - 0.24f;
                    float d = Mathf.Min(dArms, dHex);
                    float a = Mathf.Clamp01((0.0f - d) / aa + 0.5f);
                    if (a <= 0f) continue;
                    Color col = Color.Lerp(new Color32(0x70, 0xCF, 0xFF, 0xFF), new Color32(0xE8, 0xF8, 0xFF, 0xFF), Mathf.Clamp01(0.6f - r * 0.5f));
                    col.a = a;
                    px[y * size + x] = col;
                }
            }
            return FinishIconSprite(tex, px, name);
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

        private static Sprite MakeBackButtonIcon(string name, int size)
        {
            var tex = NewIconTex(name, size);
            var px = new Color32[size * size];
            float half = size * 0.5f;
            float r = size * 0.19f;
            float boxHalf = half - size * 0.03f;
            float rimW = size * 0.055f;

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
                    if (alpha <= 0f) continue;

                    Color col = d > -rimW ? Color.Lerp(Pill, GoldRim, Mathf.Clamp01((d + rimW) * 0.8f)) : (Color)Pill;
                    float nx = (fx - half) / (size * 0.30f);
                    float ny = (fy - half) / (size * 0.30f);
                    float dShaft = RoundedBoxSdf(nx - 0.14f, ny, 0.56f, 0.18f, 0.06f);
                    float dHeadA = DistToSeg(new Vector2(nx, ny), new Vector2(-0.62f, 0f), new Vector2(0.02f, 0.54f)) - 0.16f;
                    float dHeadB = DistToSeg(new Vector2(nx, ny), new Vector2(-0.62f, 0f), new Vector2(0.02f, -0.54f)) - 0.16f;
                    float dArrow = Mathf.Min(dShaft, Mathf.Min(dHeadA, dHeadB));
                    float arrowCov = Mathf.Clamp01(0.5f - dArrow * (size * 0.30f));
                    col = Color.Lerp(col, InkLight, arrowCov);
                    col.a = alpha;
                    px[y * size + x] = col;
                }
            }
            return FinishIconSprite(tex, px, name);
        }

        private static Sprite MakeSettingsButtonIcon(string name, int size)
        {
            var tex = NewIconTex(name, size);
            var px = new Color32[size * size];
            float half = size * 0.5f;
            float r = size * 0.19f;
            float boxHalf = half - size * 0.03f;
            float rimW = size * 0.055f;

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
                    if (alpha <= 0f) continue;

                    Color col = d > -rimW ? Color.Lerp(Pill, GoldRim, Mathf.Clamp01((d + rimW) * 0.8f)) : (Color)Pill;
                    float nx = (fx - half) / (size * 0.31f);
                    float ny = (fy - half) / (size * 0.31f);
                    float rad = Mathf.Sqrt(nx * nx + ny * ny);
                    float ang = Mathf.Atan2(ny, nx);
                    float tooth = Mathf.Clamp01((Mathf.Cos(ang * 8f) - 0.05f) * 3.0f);
                    float outerR = Mathf.Lerp(0.72f, 0.94f, tooth);
                    float dGear = Mathf.Max(rad - outerR, 0.32f - rad);
                    float gearCov = Mathf.Clamp01(0.5f - dGear * (size * 0.31f));
                    col = Color.Lerp(col, InkLight, gearCov);
                    col.a = alpha;
                    px[y * size + x] = col;
                }
            }
            return FinishIconSprite(tex, px, name);
        }

        private static Sprite MakeStopStone(string name, int size, Color32 topCol, Color32 rimCol, Color32 shadowCol)
        {
            var tex = NewIconTex(name, size);
            var px = new Color32[size * size];
            float cx = size * 0.5f;
            float cyTop = size * 0.53f;
            float cyBot = size * 0.45f;
            float rx = size * 0.44f;
            float ry = size * 0.42f;
            float aa = 1.5f / size * 2.2f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float fx = x + 0.5f;
                    float fy = y + 0.5f;
                    // Soft underside drop shadow.
                    float sx = (fx - cx) / (rx * 1.04f);
                    float sy = (fy - (cyBot - size * 0.04f)) / (ry * 1.02f);
                    float ds = Mathf.Sqrt(sx * sx + sy * sy) - 1f;
                    if (ds < 0.08f)
                    {
                        float sAlpha = Mathf.Clamp01((0.04f - ds) / 0.10f) * (shadowCol.a / 255f);
                        BlendPx(ref px[y * size + x], shadowCol, sAlpha);
                    }

                    // Lower stone bevel cylinder.
                    float bx = (fx - cx) / rx;
                    float by = (fy - cyBot) / ry;
                    float db = Mathf.Sqrt(bx * bx + by * by) - 1f;
                    float bCov = Mathf.Clamp01((0f - db) / aa + 0.5f);
                    if (bCov > 0f)
                    {
                        Color bCol = Color.Lerp(rimCol, new Color(rimCol.r / 255f * 0.72f, rimCol.g / 255f * 0.72f, rimCol.b / 255f * 0.72f, 1f), Mathf.Clamp01(-by * 0.6f + 0.3f));
                        BlendPx(ref px[y * size + x], bCol, bCov);
                    }

                    // Upper flat stone cap with bevel rim and subtle highlight.
                    float tx = (fx - cx) / (rx * 0.96f);
                    float ty = (fy - cyTop) / (ry * 0.94f);
                    float dt = Mathf.Sqrt(tx * tx + ty * ty) - 1f;
                    float tCov = Mathf.Clamp01((0f - dt) / aa + 0.5f);
                    if (tCov > 0f)
                    {
                        float shade = Mathf.Clamp01(0.55f + ty * 0.25f - tx * 0.12f);
                        Color face = Color.Lerp(rimCol, topCol, 0.72f + shade * 0.28f);
                        if (dt > -0.10f)
                        {
                            face = Color.Lerp(face, rimCol, Mathf.Clamp01((dt + 0.10f) / 0.10f));
                        }
                        else if (dt > -0.15f)
                        {
                            face = Color.Lerp(face, Color.white, 0.14f);
                        }
                        BlendPx(ref px[y * size + x], face, tCov);
                    }
                }
            }
            return FinishIconSprite(tex, px, name);
        }

        private static Sprite MakeStopGlowRing(string name, int size, Color32 ringColor)
        {
            var tex = NewIconTex(name, size);
            var px = new Color32[size * size];
            float c = size * 0.5f;
            float inv = 1f / (size * 0.5f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f - c) * inv;
                    float ny = (y + 0.5f - c) * inv;
                    float d = Mathf.Sqrt(nx * nx + ny * ny);
                    if (d > 0.99f) continue;
                    // Bright ring at r=0.72 fading smoothly inward and outward.
                    float band = Mathf.Exp(-((d - 0.72f) * (d - 0.72f)) / 0.022f);
                    float outerHalo = Mathf.Clamp01((0.99f - d) / 0.28f) * 0.35f;
                    float alpha = Mathf.Clamp01(band * 0.92f + outerHalo * (d > 0.65f ? 1f : 0.4f));
                    Color col = Color.Lerp(ringColor, new Color(1f, 0.96f, 0.72f, 1f), band * 0.5f);
                    col.a = alpha;
                    px[y * size + x] = col;
                }
            }
            return FinishIconSprite(tex, px, name);
        }

        private static Sprite MakeVerticalFadeSprite(string name, int width, int height, Color32 bottomColor)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = "PaintedFallbackTex_" + name,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            var px = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                float t = 1f - (float)y / Mathf.Max(1, height - 1);
                float a = t * t * (3f - 2f * t);
                Color32 c = new Color32(bottomColor.r, bottomColor.g, bottomColor.b, (byte)Mathf.RoundToInt(a * 255f));
                for (int x = 0; x < width; x++)
                {
                    px[y * width + x] = c;
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            var sp = UnityEngine.Sprite.Create(tex, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0.5f), 100f);
            sp.name = "PaintedFallback_" + name;
            return sp;
        }

        private static Texture2D BuildCalmMeadowTexture(string name, int landIdx)
        {
            const int w = 256;
            const int h = 512;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, true)
            {
                name = name,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 2,
                wrapMode = TextureWrapMode.Repeat,
                hideFlags = HideFlags.HideAndDontSave
            };

            Color baseCol;
            Color lightCol;
            Color darkCol;
            switch (landIdx)
            {
                case 1: // autumn
                    baseCol = new Color32(0x7B, 0x71, 0x34, 0xFF);
                    lightCol = new Color32(0x94, 0x84, 0x40, 0xFF);
                    darkCol = new Color32(0x5E, 0x57, 0x26, 0xFF);
                    break;
                case 2: // snow
                    baseCol = new Color32(0xA6, 0xB8, 0xB2, 0xFF);
                    lightCol = new Color32(0xC2, 0xD0, 0xCC, 0xFF);
                    darkCol = new Color32(0x82, 0x98, 0x94, 0xFF);
                    break;
                case 3: // ember
                    baseCol = new Color32(0x50, 0x54, 0x34, 0xFF);
                    lightCol = new Color32(0x64, 0x66, 0x3F, 0xFF);
                    darkCol = new Color32(0x3B, 0x40, 0x26, 0xFF);
                    break;
                default: // meadow (greens matching field_meadow)
                    baseCol = MeadowBg;
                    lightCol = MeadowLight;
                    darkCol = MeadowDark;
                    break;
            }

            var px = new Color32[w * h];
            float twoPi = Mathf.PI * 2f;
            for (int y = 0; y < h; y++)
            {
                float ny = (float)y / h;
                for (int x = 0; x < w; x++)
                {
                    float nx = (float)x / w;
                    // Tileable periodic waves for calm, seamless meadow hills.
                    float wave =
                        0.45f * Mathf.Sin(nx * twoPi + ny * twoPi * 1f) +
                        0.30f * Mathf.Cos(ny * twoPi * 2f - nx * twoPi) +
                        0.15f * Mathf.Sin(nx * twoPi * 3f + ny * twoPi * 3f) +
                        0.10f * Mathf.Cos(nx * twoPi * 5f - ny * twoPi * 4f);
                    float blend = Mathf.Clamp01(0.5f + wave * 0.42f);
                    Color col = blend > 0.5f
                        ? Color.Lerp(baseCol, lightCol, (blend - 0.5f) * 2f)
                        : Color.Lerp(darkCol, baseCol, blend * 2f);

                    // Subtle soft edge darkening at left/right sides for gentle framing.
                    float edge = Mathf.Abs(nx - 0.5f) * 2f;
                    col = Color.Lerp(col, darkCol, edge * edge * 0.18f);
                    px[y * w + x] = col;
                }
            }
            tex.SetPixels32(px);
            tex.Apply(true, true);
            return tex;
        }

        private static Sprite MakeMedal(string name, int size, Color32 fill, Color32 rim, float rimWidth)
        {
            var tex = NewTex(name, size);
            var px = new Color32[size * size];
            float c = size * 0.5f;
            float outer = size * 0.45f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - c;
                    float dy = y + 0.5f - c;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(outer - d + 0.5f);
                    if (a <= 0f) continue;
                    Color col = d > outer - rimWidth ? (Color)rim
                              : d > outer - rimWidth - 2f ? Color.Lerp(fill, rim, 0.35f)
                              : (Color)fill;
                    col.a = a;
                    px[y * size + x] = col;
                }
            }
            return FinishSprite(tex, px, name);
        }

        private static Sprite MakeToggle(string name, int width, int height, bool on)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = "PaintedFallbackTex_" + name,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            var px = new Color32[width * height];
            float r = height * 0.44f;
            float cxL = height * 0.5f;
            float cxR = width - height * 0.5f;
            float cy = height * 0.5f;
            Color fill = on ? (Color)Green : (Color)ToggleOff;
            Color rim = on ? (Color)GoldRim : (Color)PillRim;
            float knobX = on ? cxR : cxL;
            float knobR = r - 4.5f;

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float fx = x + 0.5f;
                    float fy = y + 0.5f;
                    float clampX = Mathf.Clamp(fx, cxL, cxR);
                    float d = Mathf.Sqrt((fx - clampX) * (fx - clampX) + (fy - cy) * (fy - cy)) - r;
                    float a = Mathf.Clamp01(0.6f - d);
                    if (a <= 0f) continue;
                    Color col = d > -3.0f ? rim : fill;
                    float kd = Mathf.Sqrt((fx - knobX) * (fx - knobX) + (fy - cy) * (fy - cy)) - knobR;
                    if (kd < 0.6f)
                    {
                        float ka = Mathf.Clamp01(0.6f - kd);
                        Color kc = on ? (Color)PaperChosen : (Color)Paper;
                        if (kd > -2.5f) kc = Color.Lerp(kc, on ? (Color)GoldRimDark : (Color)PillRim, 0.7f);
                        col = Color.Lerp(col, kc, ka);
                    }
                    col.a = a;
                    px[y * width + x] = col;
                }
            }
            return FinishSprite(tex, px, name);
        }

        private static Sprite MakeCoinsPileIcon(string name, int size)
        {
            var tex = NewIconTex(name, size);
            var px = new Color32[size * size];
            float[] cxs = { 0.35f, 0.65f, 0.50f, 0.38f, 0.62f, 0.50f };
            float[] cys = { 0.27f, 0.27f, 0.36f, 0.49f, 0.52f, 0.66f };
            float outer = size * 0.205f;
            float thick = size * 0.045f;
            for (int i = 0; i < cxs.Length; i++)
            {
                float cx = size * cxs[i];
                float cy = size * cys[i];
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float fx = x + 0.5f;
                        float fy = y + 0.5f;
                        // Side cylinder rim slightly below top face.
                        float dxS = fx - cx;
                        float dyS = (fy - (cy - thick)) * 1.24f;
                        float dS = Mathf.Sqrt(dxS * dxS + dyS * dyS);
                        float covS = Mathf.Clamp01(outer - dS + 0.6f);
                        if (covS > 0f)
                        {
                            Color sideCol = new Color32(0xA6, 0x70, 0x1E, 0xFF);
                            if (dS > outer - size * 0.018f) sideCol = new Color32(0x6E, 0x47, 0x10, 0xFF);
                            BlendPx(ref px[y * size + x], sideCol, covS);
                        }

                        // Top face of coin.
                        float dx = fx - cx;
                        float dy = (fy - cy) * 1.24f;
                        float d = Mathf.Sqrt(dx * dx + dy * dy);
                        float cov = Mathf.Clamp01(outer - d + 0.6f);
                        if (cov > 0f)
                        {
                            Color col;
                            if (d > outer - size * 0.014f) col = new Color32(0x7A, 0x50, 0x14, 0xFF);
                            else if (d > outer - size * 0.032f) col = new Color32(0xC9, 0x8E, 0x26, 0xFF);
                            else if (d > outer - size * 0.048f) col = new Color32(0xFF, 0xE6, 0x88, 0xFF);
                            else
                            {
                                float sheen = Mathf.Clamp01((-dx + dy) / (outer * 1.6f));
                                col = Color.Lerp(GoldStar, new Color32(0xFF, 0xEC, 0x9E, 0xFF), sheen * 0.65f);
                            }
                            BlendPx(ref px[y * size + x], col, cov);
                        }
                    }
                }
            }
            return FinishIconSprite(tex, px, name);
        }

        private static Sprite MakeCheckIcon(string name, int size)
        {
            var tex = NewTex(name, size);
            var px = new Color32[size * size];
            Vector2 a0 = new Vector2(size * 0.20f, size * 0.48f);
            Vector2 b0 = new Vector2(size * 0.42f, size * 0.26f);
            Vector2 c0 = new Vector2(size * 0.82f, size * 0.72f);
            float thick = size * 0.095f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    float d = Mathf.Min(DistToSeg(p, a0, b0), DistToSeg(p, b0, c0)) - thick;
                    float a = Mathf.Clamp01(0.7f - d);
                    if (a <= 0f) continue;
                    Color col = InkLight;
                    col.a = a;
                    px[y * size + x] = col;
                }
            }
            return FinishSprite(tex, px, name);
        }

        private static Sprite MakeArrowRightIcon(string name, int size)
        {
            var tex = NewIconTex(name, size);
            var px = new Color32[size * size];
            float c = size * 0.5f;
            float scale = size * 0.40f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f - c) / scale;
                    float ny = (y + 0.5f - c) / scale;
                    float dShaft = RoundedBoxSdf(nx + 0.22f, ny, 0.56f, 0.19f, 0.08f);
                    float dHeadA = DistToSeg(new Vector2(nx, ny), new Vector2(0.72f, 0f), new Vector2(0.06f, 0.56f)) - 0.16f;
                    float dHeadB = DistToSeg(new Vector2(nx, ny), new Vector2(0.72f, 0f), new Vector2(0.06f, -0.56f)) - 0.16f;
                    float d = Mathf.Min(dShaft, Mathf.Min(dHeadA, dHeadB));
                    float a = Mathf.Clamp01(0.5f - d * scale);
                    if (a <= 0f) continue;
                    Color col = InkLight;
                    col.a = a;
                    px[y * size + x] = col;
                }
            }
            return FinishIconSprite(tex, px, name);
        }

        private static Sprite MakeSoundIcon(string name, int size)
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
                    float ay = Mathf.Abs(ny);
                    bool body = nx >= -0.78f && nx <= -0.32f && ay <= 0.30f;
                    bool cone = nx >= -0.34f && nx <= 0.16f && ay <= 0.30f + (nx + 0.34f) * 1.05f;
                    float wr = Mathf.Sqrt((nx - 0.12f) * (nx - 0.12f) + ny * ny);
                    bool w1 = nx > 0.20f && wr >= 0.30f && wr <= 0.46f && ay < 0.46f;
                    bool w2 = nx > 0.30f && wr >= 0.58f && wr <= 0.74f && ay < 0.68f;
                    if (body || cone || w1 || w2) px[y * size + x] = InkDark;
                }
            }
            return FinishSprite(tex, px, name);
        }

        private static Sprite MakeMusicIcon(string name, int size)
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
                    bool headL = ((nx + 0.42f) * (nx + 0.42f) + (ny + 0.48f) * (ny + 0.48f) * 1.3f) < 0.08f;
                    bool headR = ((nx - 0.28f) * (nx - 0.28f) + (ny + 0.36f) * (ny + 0.36f) * 1.3f) < 0.08f;
                    bool stemL = nx >= -0.26f && nx <= -0.10f && ny >= -0.45f && ny <= 0.55f;
                    bool stemR = nx >= 0.42f && nx <= 0.58f && ny >= -0.34f && ny <= 0.68f;
                    bool beam = nx >= -0.26f && nx <= 0.58f && ny >= 0.40f + (nx + 0.26f) * 0.16f && ny <= 0.62f + (nx + 0.26f) * 0.16f;
                    if (headL || headR || stemL || stemR || beam) px[y * size + x] = InkDark;
                }
            }
            return FinishSprite(tex, px, name);
        }

        private static Sprite MakeVibrationIcon(string name, int size)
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
                    float ax = Mathf.Abs(nx);
                    bool bell = ny >= -0.40f && ny <= 0.55f && ax <= Mathf.Lerp(0.56f, 0.22f, (ny + 0.40f) / 0.95f);
                    bool rim = ny >= -0.50f && ny <= -0.32f && ax <= 0.66f;
                    bool clapper = (nx * nx + (ny + 0.62f) * (ny + 0.62f)) < 0.045f;
                    bool wave = ax >= 0.72f && ax <= 0.88f && Mathf.Abs(ny) <= 0.36f;
                    if (bell || rim || clapper || wave) px[y * size + x] = InkDark;
                }
            }
            return FinishSprite(tex, px, name);
        }

        private static Sprite MakeMotionIcon(string name, int size)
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
                    float r = Mathf.Sqrt((nx - 0.18f) * (nx - 0.18f) + ny * ny);
                    bool ball = r < 0.40f;
                    bool trail1 = nx >= -0.82f && nx <= -0.26f && Mathf.Abs(ny - 0.26f) <= 0.10f;
                    bool trail2 = nx >= -0.92f && nx <= -0.32f && Mathf.Abs(ny) <= 0.10f;
                    bool trail3 = nx >= -0.74f && nx <= -0.26f && Mathf.Abs(ny + 0.26f) <= 0.10f;
                    if (ball || trail1 || trail2 || trail3) px[y * size + x] = InkDark;
                }
            }
            return FinishSprite(tex, px, name);
        }

        private static Sprite MakeGlobeIcon(string name, int size)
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
                    if (r > 0.86f) continue;
                    bool outer = r >= 0.70f;
                    bool eq = Mathf.Abs(ny) <= 0.08f;
                    bool meridian = Mathf.Abs(Mathf.Abs(nx) - 0.36f * Mathf.Sqrt(Mathf.Max(0f, 1f - ny * ny))) <= 0.09f;
                    bool midV = Mathf.Abs(nx) <= 0.07f;
                    if (outer || eq || meridian || midV) px[y * size + x] = InkLight;
                }
            }
            return FinishSprite(tex, px, name);
        }

        private static Sprite MakeSettingsIcon(string name, int size)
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
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    float ang = Mathf.Atan2(ny, nx);
                    float tooth = Mathf.Cos(ang * 8f);
                    float outerR = tooth > 0.2f ? 0.88f : 0.68f;
                    if (r <= outerR && r >= 0.32f) px[y * size + x] = InkLight;
                }
            }
            return FinishSprite(tex, px, name);
        }

        private static Sprite MakeHourglassIcon(string name, int size)
        {
            var tex = NewIconTex(name, size);
            var px = new Color32[size * size];
            float c = size * 0.5f;
            float sx = size * 0.36f;
            float sy = size * 0.42f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f - c) / sx;
                    float ny = (y + 0.5f - c) / sy;
                    float ax = Mathf.Abs(nx);
                    float ay = Mathf.Abs(ny);

                    // Curved glass silhouette width.
                    float glassT = Mathf.Clamp01(ay / 0.72f);
                    float halfW = Mathf.Lerp(0.08f, 0.58f, Mathf.Pow(glassT, 0.78f));

                    // Soft glass interior tint.
                    float dGlass = Mathf.Max(ax - (halfW - 0.09f), ay - 0.72f);
                    float glassCov = Mathf.Clamp01(0.5f - dGlass * sx);
                    if (glassCov > 0f)
                    {
                        Color gCol = new Color(0.84f, 0.90f, 0.92f, 0.32f);
                        BlendPx(ref px[y * size + x], gCol, glassCov * gCol.a);
                        // Sand inside bottom bulb & small pile in top bulb.
                        if (ny < -0.22f && ny > -0.70f)
                        {
                            float sandCov = Mathf.Clamp01(0.5f - (ny + 0.22f) * sy);
                            Color sCol = Color.Lerp(GoldRimDark, GoldStar, Mathf.Clamp01(1f - ax * 0.8f));
                            BlendPx(ref px[y * size + x], sCol, glassCov * sandCov);
                        }
                        else if (ny > 0.22f && ny < 0.54f)
                        {
                            Color sTop = Color.Lerp(GoldRim, GoldStar, 0.55f);
                            BlendPx(ref px[y * size + x], sTop, glassCov * 0.92f);
                        }
                        else if (ax < 0.045f && ny >= -0.24f && ny <= 0.24f)
                        {
                            BlendPx(ref px[y * size + x], GoldStar, 0.92f);
                        }
                    }

                    // Smooth dark outline frame.
                    float dRim = Mathf.Max(Mathf.Abs(ax - (halfW - 0.04f)) - 0.068f, ay - 0.74f);
                    float rimCov = Mathf.Clamp01(0.5f - dRim * sx);
                    if (rimCov > 0f)
                    {
                        BlendPx(ref px[y * size + x], InkDark, rimCov);
                    }

                    // Wooden top & bottom caps.
                    float dCap = RoundedBoxSdf(ax, ay - 0.80f, 0.70f, 0.10f, 0.05f);
                    float capCov = Mathf.Clamp01(0.5f - dCap * sx);
                    if (capCov > 0f)
                    {
                        Color wood = ay > 0.83f ? (Color)TrayTopBevel : (Color)InkDark;
                        BlendPx(ref px[y * size + x], wood, capCov);
                    }
                }
            }
            return FinishIconSprite(tex, px, name);
        }

        private static Sprite MakeCrownIcon(string name, int size)
        {
            var tex = NewIconTex(name, size);
            var px = new Color32[size * size];
            float c = size * 0.5f;
            float sc = size * 0.42f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f - c) / sc;
                    float ny = (y + 0.5f - c) / sc;
                    float peakL = 0.52f - Mathf.Abs(nx + 0.62f) * 1.9f;
                    float peakC = 0.72f - Mathf.Abs(nx) * 1.9f;
                    float peakR = 0.52f - Mathf.Abs(nx - 0.62f) * 1.9f;
                    float topY = Mathf.Max(peakL, Mathf.Max(peakC, peakR));
                    float dSide = Mathf.Abs(nx) - 0.76f;
                    float dBot = -0.60f - ny;
                    float dTop = ny - topY;
                    float d = Mathf.Max(dSide, Mathf.Max(dBot, dTop));
                    float cov = Mathf.Clamp01(0.5f - d * sc);
                    if (cov <= 0f) continue;

                    Color col = Color.Lerp(GoldRim, GoldStar, Mathf.Clamp01((ny + 0.5f) * 0.8f));
                    if (d > -0.10f) col = GoldRimDark;
                    if (ny >= -0.52f && ny <= -0.34f && Mathf.Abs(nx) <= 0.64f)
                    {
                        col = Color.Lerp(col, Red, 0.25f);
                    }
                    BlendPx(ref px[y * size + x], col, cov);
                }
            }
            return FinishIconSprite(tex, px, name);
        }

        private static Sprite MakeBrokenShieldIcon(string name, int size)
        {
            var tex = NewIconTex(name, size);
            var px = new Color32[size * size];
            float c = size * 0.5f;
            float sc = size * 0.42f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f - c) / sc;
                    float ny = (y + 0.5f - c) / sc;
                    float maxW = ny >= 0.14f
                        ? 0.72f
                        : Mathf.Lerp(0.02f, 0.72f, Mathf.Pow(Mathf.Clamp01((ny + 0.84f) / 0.98f), 0.72f));
                    float dOuter = Mathf.Max(Mathf.Abs(nx) - maxW, Mathf.Max(ny - 0.76f, -0.84f - ny));

                    // Smooth zig-zag crack down the shield center.
                    float crackX = ny > 0.20f ? (ny - 0.20f) * 0.34f : ny > -0.18f ? -ny * 0.46f : (ny + 0.18f) * 0.28f;
                    float crackHalf = Mathf.Lerp(0.03f, 0.085f, Mathf.Clamp01((ny + 0.80f) / 1.4f));
                    float dCrack = crackHalf - Mathf.Abs(nx - crackX);
                    float d = Mathf.Max(dOuter, dCrack);
                    float cov = Mathf.Clamp01(0.5f - d * sc);
                    if (cov <= 0f) continue;

                    bool isRim = dOuter > -0.12f || ny > 0.62f;
                    bool isCrackEdge = dCrack > -0.055f;
                    Color face = Color.Lerp(new Color32(0x52, 0x4D, 0x47, 0xFF), new Color32(0x88, 0x80, 0x76, 0xFF), Mathf.Clamp01(0.55f - nx * 0.35f + ny * 0.22f));
                    Color col = isRim || isCrackEdge ? (Color)new Color32(0x2E, 0x28, 0x23, 0xFF) : face;
                    BlendPx(ref px[y * size + x], col, cov);
                }
            }
            return FinishIconSprite(tex, px, name);
        }

        private static Sprite MakeFortIcon(string name, int size)
        {
            var tex = NewIconTex(name, size);
            var px = new Color32[size * size];
            float c = size * 0.5f;
            float sc = size * 0.42f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f - c) / sc;
                    float ny = (y + 0.5f - c) / sc;
                    float ax = Mathf.Abs(nx);
                    float dWall = RoundedBoxSdf(ax, ny + 0.30f, 0.72f, 0.48f, 0.04f);
                    float dCrenL = RoundedBoxSdf(ax - 0.56f, ny - 0.32f, 0.16f, 0.22f, 0.03f);
                    float dCrenC = RoundedBoxSdf(ax, ny - 0.32f, 0.16f, 0.22f, 0.03f);
                    float dGate = RoundedBoxSdf(ax, ny + 0.52f, 0.24f, 0.32f, 0.10f);
                    float d = Mathf.Max(Mathf.Min(dWall, Mathf.Min(dCrenL, dCrenC)), -dGate);
                    float cov = Mathf.Clamp01(0.5f - d * sc);
                    if (cov <= 0f) continue;
                    BlendPx(ref px[y * size + x], InkLight, cov);
                }
            }
            return FinishIconSprite(tex, px, name);
        }

        private static Sprite MakeFlagIcon(string name, int size)
        {
            var tex = NewIconTex(name, size);
            var px = new Color32[size * size];
            float c = size * 0.5f;
            float sc = size * 0.42f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f - c) / sc;
                    float ny = (y + 0.5f - c) / sc;
                    float dPole = RoundedBoxSdf(nx + 0.42f, ny + 0.04f, 0.085f, 0.82f, 0.04f);
                    float dBall = Mathf.Sqrt((nx + 0.42f) * (nx + 0.42f) + (ny - 0.82f) * (ny - 0.82f)) - 0.13f;

                    float notch = nx > 0.38f ? (nx - 0.38f) * 0.85f : 0f;
                    float dCloth = Mathf.Max(
                        Mathf.Max(-0.36f - nx, nx - 0.78f),
                        Mathf.Max(0.10f - ny, ny - 0.76f));
                    if (nx > 0.38f && Mathf.Abs(ny - 0.43f) < notch)
                    {
                        dCloth = Mathf.Max(dCloth, notch - Mathf.Abs(ny - 0.43f));
                    }

                    float clothCov = Mathf.Clamp01(0.5f - dCloth * sc);
                    if (clothCov > 0f)
                    {
                        Color fCol = Color.Lerp(RedPressed, new Color32(0xD6, 0x3D, 0x31, 0xFF), Mathf.Clamp01(0.65f + (ny - 0.43f) * 0.6f));
                        if (dCloth > -0.06f) fCol = Color.Lerp(fCol, GoldRim, 0.7f);
                        BlendPx(ref px[y * size + x], fCol, clothCov);
                    }
                    float poleCov = Mathf.Clamp01(0.5f - Mathf.Min(dPole, dBall) * sc);
                    if (poleCov > 0f)
                    {
                        Color pCol = dBall < 0.04f ? (Color)GoldStar : (Color)GoldRimDark;
                        BlendPx(ref px[y * size + x], pCol, poleCov);
                    }
                }
            }
            return FinishIconSprite(tex, px, name);
        }

        private static Sprite MakeLeaveIcon(string name, int size)
        {
            var tex = NewIconTex(name, size);
            var px = new Color32[size * size];
            float c = size * 0.5f;
            float sc = size * 0.42f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f - c) / sc;
                    float ny = (y + 0.5f - c) / sc;
                    float dLeft = RoundedBoxSdf(nx + 0.64f, ny, 0.11f, 0.74f, 0.06f);
                    float dTop = RoundedBoxSdf(nx + 0.34f, ny - 0.63f, 0.40f, 0.11f, 0.06f);
                    float dBot = RoundedBoxSdf(nx + 0.34f, ny + 0.63f, 0.40f, 0.11f, 0.06f);
                    float dShaft = RoundedBoxSdf(nx - 0.12f, ny, 0.42f, 0.12f, 0.06f);
                    float dHeadA = DistToSeg(new Vector2(nx, ny), new Vector2(0.74f, 0f), new Vector2(0.28f, 0.42f)) - 0.11f;
                    float dHeadB = DistToSeg(new Vector2(nx, ny), new Vector2(0.74f, 0f), new Vector2(0.28f, -0.42f)) - 0.11f;
                    float d = Mathf.Min(Mathf.Min(dLeft, Mathf.Min(dTop, dBot)), Mathf.Min(dShaft, Mathf.Min(dHeadA, dHeadB)));
                    float cov = Mathf.Clamp01(0.5f - d * sc);
                    if (cov <= 0f) continue;
                    BlendPx(ref px[y * size + x], InkDark, cov);
                }
            }
            return FinishIconSprite(tex, px, name);
        }

        private static float RoundedBoxSdf(float px, float py, float bx, float by, float r)
        {
            float dx = Mathf.Abs(px) - (bx - r);
            float dy = Mathf.Abs(py) - (by - r);
            return Mathf.Sqrt(Mathf.Max(dx, 0f) * Mathf.Max(dx, 0f) + Mathf.Max(dy, 0f) * Mathf.Max(dy, 0f))
                   + Mathf.Min(Mathf.Max(dx, dy), 0f) - r;
        }

        private static void BlendPx(ref Color32 dst, Color src, float coverage)
        {
            float a = Mathf.Clamp01(coverage);
            if (a <= 0f) return;
            float da = dst.a / 255f;
            float outA = a + da * (1f - a);
            if (outA <= 0.0001f) return;
            float r = (src.r * a + (dst.r / 255f) * da * (1f - a)) / outA;
            float g = (src.g * a + (dst.g / 255f) * da * (1f - a)) / outA;
            float b = (src.b * a + (dst.b / 255f) * da * (1f - a)) / outA;
            dst = new Color32(
                (byte)Mathf.RoundToInt(Mathf.Clamp01(r) * 255f),
                (byte)Mathf.RoundToInt(Mathf.Clamp01(g) * 255f),
                (byte)Mathf.RoundToInt(Mathf.Clamp01(b) * 255f),
                (byte)Mathf.RoundToInt(Mathf.Clamp01(outA) * 255f));
        }

        private static Texture2D NewIconTex(string name, int size)
        {
            return new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                name = "PaintedFallbackTex_" + name,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 2,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
        }

        private static Sprite FinishIconSprite(Texture2D tex, Color32[] px, string name)
        {
            tex.SetPixels32(px);
            tex.Apply(true, true);
            var sp = UnityEngine.Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            sp.name = "PaintedFallback_" + name;
            return sp;
        }

        private static float DistToSeg(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float lenSq = ab.sqrMagnitude;
            if (lenSq < 0.0001f) return Vector2.Distance(p, a);
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq);
            return Vector2.Distance(p, a + ab * t);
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
