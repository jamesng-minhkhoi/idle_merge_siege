using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace IMS.View
{
    public static class TextKeys
    {
        public const string TutorialMerge = "tutorial.merge";
        public const string TutorialMergeFail = "tutorial.merge_fail";
        public const string TutorialChoose = "tutorial.choose";
        public const string TutorialRecruit = "tutorial.recruit";
        public const string TutorialPack = "tutorial.pack";
        public const string TutorialRows = "tutorial.rows";
        public const string TutorialAffinity = "tutorial.affinity";
        public const string TutorialDraft = "tutorial.draft";
        public const string TutorialPity = "tutorial.pity";
        public const string TutorialSiege = "tutorial.siege";

        public const string BattleStart = "battle.start";
        public const string BattlePause = "battle.pause";
        public const string BattleField = "battle.field";
        public const string BattleSiege = "battle.siege";

        public const string ResultNext = "result.next";
        public const string ResultRetry = "result.retry";
        public const string ResultComplete = "result.complete";
        public const string ResultPartial = "result.partial";
        public const string ResultSurvive = "result.survive";

        public const string ErrorFull = "error.full";
        public const string ErrorCredits = "error.credits";
        public const string ErrorTier = "error.tier";

        public const string MapClaim = "map.claim";
        public const string MapOffline = "map.offline";
        public const string SettingsHelp = "settings.help";
        public const string DailyChallenge = "daily.challenge";

        public const string CommonPlaceholder = "common.placeholder";
        public const string CommonBack = "common.back";
        public const string CommonClose = "common.close";
        public const string CommonStart = "common.start";
        public const string CommonSettings = "common.settings";
        public const string CommonMap = "common.map";
        public const string CommonResume = "common.resume";
        public const string CommonRestart = "common.restart";
        public const string CommonCoins = "common.coins";
        public const string CommonCredits = "common.credits";
        public const string CommonStars = "common.stars";
        public const string CommonPercent = "common.percent";
        public const string CommonOn = "common.on";
        public const string CommonOff = "common.off";
        public const string CommonTier = "common.tier";
        public const string CommonMatch = "common.match";
        public const string CommonLocked = "common.locked";
        public const string CommonUnavailable = "common.unavailable";

        public const string FactionEmber = "faction.Ember";
        public const string FactionGrove = "faction.Grove";
        public const string FactionFrost = "faction.Frost";

        public const string RoleTank = "role.Tank";
        public const string RoleMelee = "role.Melee";
        public const string RoleRanged = "role.Ranged";
        public const string RoleMage = "role.Mage";
        public const string RoleSupport = "role.Support";
        public const string RoleSpecial = "role.Special";

        public const string UnitLabel = "unit.label";
        public const string UnitHp = "unit.hp";
        public const string UnitHpShield = "unit.hp_shield";
        public const string UnitOffer = "unit.offer";
        public const string UnitOfferMeta = "unit.offer_meta";

        public const string MapTitle = "map.title";
        public const string MapNodeRow = "map.node_row";
        public const string MapNodeLockedReason = "map.node_locked_reason";
        public const string MapIdleRate = "map.idle_rate";
        public const string MapIdleReady = "map.idle_ready";
        public const string MapIdleClaimed = "map.idle_claimed";
        public const string MapIdleRollback = "map.idle_rollback";
        public const string MapNextNode = "map.next_node";

        public const string ScoutTitle = "scout.title";
        public const string ScoutPacks = "scout.packs";
        public const string ScoutPackLocked = "scout.pack_locked";
        public const string ScoutPreferred = "scout.preferred";
        public const string ScoutPreferredCycle = "scout.preferred_cycle";
        public const string ScoutEnemyCount = "scout.enemy_count";
        public const string ScoutFortLabel = "scout.fort_label";

        public const string FortGate = "fort.GATE";
        public const string FortRune = "fort.RUNE";
        public const string FortTwin = "fort.TWIN";
        public const string FortLiving = "fort.LIVING";
        public const string FortCrystal = "fort.CRYSTAL";
        public const string FortProgress = "fort.progress";
        public const string FortTwinProgress = "fort.twin_progress";

        public const string DraftTitle = "draft.title";
        public const string DraftReserve = "draft.reserve";
        public const string DraftShopClosed = "draft.shop_closed";
        public const string DraftNeedSquad = "draft.need_squad";
        public const string DraftShowMe = "draft.show_me";
        public const string DraftGuideDrag = "draft.guide_drag";
        public const string DraftGuideTap = "draft.guide_tap";
        public const string DraftOfferSoldOut = "draft.offer_sold_out";

        public const string BattleTick = "battle.tick";
        public const string BattleBeat = "battle.beat";
        public const string BattleSpeed1x = "battle.speed_1x";
        public const string BattleSpeed2x = "battle.speed_2x";
        public const string BattleShieldTag = "battle.shield_tag";
        public const string BattleSkipTag = "battle.skip_tag";
        public const string BattleRegrowthTag = "battle.regrowth_tag";
        public const string BattleSynergyTag = "battle.synergy_tag";
        public const string BattleHealTag = "battle.heal_tag";
        public const string BattleDmgTag = "battle.dmg_tag";

        public const string ResultCoinsEarned = "result.coins_earned";
        public const string ResultSurviveCount = "result.survive_count";
        public const string ResultNextLocked = "result.next_locked";
        public const string ResultHelpAvailable = "result.help_available";
        public const string ResultBest = "result.best";

        public const string PauseTitle = "pause.title";
        public const string PauseToScout = "pause.to_scout";

        public const string SettingsTitle = "settings.title";
        public const string SettingsSound = "settings.sound";
        public const string SettingsMusic = "settings.music";
        public const string SettingsVibration = "settings.vibration";
        public const string SettingsReducedMotion = "settings.reduced_motion";
        public const string SettingsLanguage = "settings.language";
        public const string SettingsLangEn = "settings.lang_en";
        public const string SettingsHelpDone = "settings.help_done";
        public const string SettingsSupport = "settings.support";
        public const string SettingsPrivacy = "settings.privacy";

        public const string ErrorShopClosed = "error.shop_closed";
        public const string ErrorInvalidOffer = "error.invalid_offer";
        public const string ErrorInvalidCell = "error.invalid_cell";
        public const string ErrorCellClosed = "error.cell_closed";
        public const string ErrorSameCell = "error.same_cell";
        public const string ErrorSourceEmpty = "error.source_empty";
        public const string ErrorFixedExhausted = "error.fixed_exhausted";
        public const string ErrorEmptyPool = "error.empty_pool";
        public const string ErrorInvalidConfig = "error.invalid_config";
        public const string ErrorGeneric = "error.generic";
        public const string ErrorSaveNewer = "error.save_newer";
        public const string ErrorSaveCorrupt = "error.save_corrupt";
        public const string ErrorSaveRecovered = "error.save_recovered";
        public const string ErrorPackLimit = "error.pack_limit";
        public const string ErrorNeedOneSquad = "error.need_one_squad";
        public const string ErrorContentMissing = "error.content_missing";
    }

    public sealed class TextService
    {
        private static readonly string[] SupportedLanguages = new string[] { "en" };

        private readonly Dictionary<string, string> _entries = new Dictionary<string, string>(StringComparer.Ordinal);
        private string _language;

        public string Language { get { return _language; } }
        public IReadOnlyList<string> AvailableLanguages { get { return SupportedLanguages; } }
        public event Action<string> LanguageChanged;

        public TextService(string initialLanguage = "en")
        {
            _language = string.IsNullOrEmpty(initialLanguage) ? "en" : initialLanguage;
            LoadLanguage(_language);
        }

        public bool SetLanguage(string languageCode)
        {
            if (string.IsNullOrEmpty(languageCode))
            {
                return false;
            }
            bool supported = false;
            for (int i = 0; i < SupportedLanguages.Length; i++)
            {
                if (string.Equals(SupportedLanguages[i], languageCode, StringComparison.Ordinal))
                {
                    supported = true;
                    break;
                }
            }
            if (!supported)
            {
                return false;
            }
            _language = languageCode;
            LoadLanguage(_language);
            LanguageChanged?.Invoke(_language);
            return true;
        }

        public bool HasKey(string key)
        {
            return !string.IsNullOrEmpty(key) && _entries.ContainsKey(key);
        }

        public string Get(string key)
        {
            if (string.IsNullOrEmpty(key))
            {
                return string.Empty;
            }
            string value;
            if (_entries.TryGetValue(key, out value))
            {
                return value;
            }
            Debug.LogWarning("[TextService] Missing key: " + key);
            return key;
        }

        public string Format(string key, params object[] args)
        {
            string pattern = Get(key);
            if (args == null || args.Length == 0)
            {
                return pattern;
            }
            return string.Format(CultureInfo.InvariantCulture, pattern, args);
        }

        public string GetFactionName(IMS.Domain.Faction faction)
        {
            return Get("faction." + faction.ToString());
        }

        public string GetRoleName(IMS.Domain.UnitRole role)
        {
            return Get("role." + role.ToString());
        }

        public string GetFortRuleSentence(IMS.Domain.FortRule rule)
        {
            return Get("fort." + rule.ToString());
        }

        public string GetDraftErrorMessage(IMS.Domain.DraftResultCode code)
        {
            switch (code)
            {
                case IMS.Domain.DraftResultCode.NoSpace:
                    return Get(TextKeys.ErrorFull);
                case IMS.Domain.DraftResultCode.MaxTierReached:
                    return Get(TextKeys.ErrorTier);
                case IMS.Domain.DraftResultCode.ShopClosed:
                    return Get(TextKeys.ErrorShopClosed);
                case IMS.Domain.DraftResultCode.InvalidOfferIndex:
                    return Get(TextKeys.ErrorInvalidOffer);
                case IMS.Domain.DraftResultCode.InvalidCell:
                    return Get(TextKeys.ErrorInvalidCell);
                case IMS.Domain.DraftResultCode.CellClosed:
                    return Get(TextKeys.ErrorCellClosed);
                case IMS.Domain.DraftResultCode.SameCell:
                    return Get(TextKeys.ErrorSameCell);
                case IMS.Domain.DraftResultCode.SourceEmpty:
                    return Get(TextKeys.ErrorSourceEmpty);
                case IMS.Domain.DraftResultCode.FixedOffersExhausted:
                    return Get(TextKeys.ErrorFixedExhausted);
                case IMS.Domain.DraftResultCode.EmptyPool:
                    return Get(TextKeys.ErrorEmptyPool);
                case IMS.Domain.DraftResultCode.InvalidConfiguration:
                    return Get(TextKeys.ErrorInvalidConfig);
                default:
                    return Get(TextKeys.ErrorGeneric);
            }
        }

        private void LoadLanguage(string languageCode)
        {
            _entries.Clear();
            TextAsset asset = Resources.Load<TextAsset>("Text/" + languageCode);
            if (asset == null)
            {
                Debug.LogError("[TextService] Missing text asset Resources/Text/" + languageCode + ".csv");
                return;
            }
            ParseCsv(asset.text, _entries);
        }

        public static void ParseCsv(string csv, Dictionary<string, string> target)
        {
            if (string.IsNullOrEmpty(csv) || target == null)
            {
                return;
            }

            List<List<string>> rows = ParseCsvRows(csv);
            if (rows.Count == 0)
            {
                return;
            }

            for (int r = 1; r < rows.Count; r++)
            {
                List<string> cols = rows[r];
                if (cols.Count < 2)
                {
                    continue;
                }
                string key = cols[0].Trim();
                if (string.IsNullOrEmpty(key))
                {
                    continue;
                }
                target[key] = cols[1];
            }
        }

        private static List<List<string>> ParseCsvRows(string text)
        {
            var rows = new List<List<string>>();
            var row = new List<string>();
            var field = new StringBuilder();
            bool inQuotes = false;

            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (inQuotes)
                {
                    if (c == '"')
                    {
                        if (i + 1 < text.Length && text[i + 1] == '"')
                        {
                            field.Append('"');
                            i++;
                        }
                        else
                        {
                            inQuotes = false;
                        }
                    }
                    else
                    {
                        field.Append(c);
                    }
                }
                else
                {
                    if (c == '"')
                    {
                        inQuotes = true;
                    }
                    else if (c == ',')
                    {
                        row.Add(field.ToString());
                        field.Length = 0;
                    }
                    else if (c == '\r')
                    {
                        continue;
                    }
                    else if (c == '\n')
                    {
                        row.Add(field.ToString());
                        field.Length = 0;
                        rows.Add(row);
                        row = new List<string>();
                    }
                    else
                    {
                        field.Append(c);
                    }
                }
            }

            if (field.Length > 0 || row.Count > 0)
            {
                row.Add(field.ToString());
                rows.Add(row);
            }

            return rows;
        }
    }
}
