using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace IMS.View
{
    public sealed class LanguageOption
    {
        public string Code { get; }
        public string NativeName { get; }
        public string CultureName { get; }

        public LanguageOption(string code, string nativeName, string cultureName)
        {
            Code = code;
            NativeName = nativeName;
            CultureName = cultureName;
        }
    }

    public sealed class Localization
    {
        public const string FollowPhone = SettingsStore.FollowPhone;
        public const string DefaultLanguage = "en";

        private static readonly LanguageOption[] SupportedLanguages = new LanguageOption[]
        {
            new LanguageOption("en", "English", "en-US"),
            new LanguageOption("es", "Español", "es-ES"),
            new LanguageOption("pt-BR", "Português (Brasil)", "pt-BR"),
            new LanguageOption("fr", "Français", "fr-FR"),
            new LanguageOption("de", "Deutsch", "de-DE"),
            new LanguageOption("it", "Italiano", "it-IT"),
            new LanguageOption("ru", "Русский", "ru-RU"),
            new LanguageOption("pl", "Polski", "pl-PL"),
            new LanguageOption("tr", "Türkçe", "tr-TR"),
            new LanguageOption("id", "Bahasa Indonesia", "id-ID"),
            new LanguageOption("vi", "Tiếng Việt", "vi-VN"),
            new LanguageOption("ja", "日本語", "ja-JP"),
            new LanguageOption("ko", "한국어", "ko-KR"),
            new LanguageOption("zh-Hans", "简体中文", "zh-CN"),
            new LanguageOption("zh-Hant", "繁體中文", "zh-TW")
        };

        private static readonly Dictionary<string, LanguageOption> LanguagesByCode = BuildLookup();

        private readonly SettingsStore _settings;
        private readonly Func<string, string> _csvLoader;
        private readonly Func<string> _phoneLanguageProvider;
        private readonly Dictionary<string, string> _english = new Dictionary<string, string>(StringComparer.Ordinal);
        private readonly Dictionary<string, string> _entries = new Dictionary<string, string>(StringComparer.Ordinal);
        private readonly HashSet<string> _warnedMissingKeys = new HashSet<string>(StringComparer.Ordinal);

        private string _choice;
        private string _current;
        private CultureInfo _culture;

        public static IReadOnlyList<LanguageOption> Languages { get { return SupportedLanguages; } }

        public string Choice { get { return _choice; } }
        public string Current { get { return _current; } }
        public bool IsFollowingPhone { get { return string.Equals(_choice, FollowPhone, StringComparison.Ordinal); } }
        public CultureInfo Culture { get { return _culture; } }

        public event Action<string> Changed;

        public Localization(
            SettingsStore settings = null,
            Func<string, string> csvLoader = null,
            Func<string> phoneLanguageProvider = null)
        {
            _settings = settings;
            _csvLoader = csvLoader ?? DefaultLoadCsv;
            _phoneLanguageProvider = phoneLanguageProvider ?? DetectPhoneLanguage;

            LoadDictionary(DefaultLanguage, _english);

            string savedChoice = _settings != null ? _settings.LanguageChoice : FollowPhone;
            if (string.IsNullOrEmpty(savedChoice)
                || (!string.Equals(savedChoice, FollowPhone, StringComparison.Ordinal) && !IsSupportedLanguage(savedChoice)))
            {
                savedChoice = FollowPhone;
            }

            _choice = savedChoice;
            _current = ResolveLanguage(_choice);
            _culture = ResolveCulture(_current);
            LoadCurrentEntries();
        }

        public bool SetChoice(string choice)
        {
            string normalized = string.IsNullOrEmpty(choice) ? FollowPhone : choice;
            bool isFollow = string.Equals(normalized, FollowPhone, StringComparison.Ordinal);
            if (!isFollow && !IsSupportedLanguage(normalized))
            {
                return false;
            }

            string prevChoice = _choice;
            string prevCurrent = _current;

            _choice = normalized;
            _current = ResolveLanguage(_choice);
            _culture = ResolveCulture(_current);

            if (_settings != null)
            {
                _settings.SetLanguageChoice(_choice);
            }

            LoadCurrentEntries();

            if (!string.Equals(prevChoice, _choice, StringComparison.Ordinal)
                || !string.Equals(prevCurrent, _current, StringComparison.Ordinal))
            {
                Changed?.Invoke(_current);
            }

            return true;
        }

        public bool RefreshFromPhone()
        {
            if (!IsFollowingPhone)
            {
                return false;
            }

            string next = ResolveLanguage(FollowPhone);
            if (string.Equals(next, _current, StringComparison.Ordinal))
            {
                return false;
            }

            _current = next;
            _culture = ResolveCulture(_current);
            LoadCurrentEntries();
            Changed?.Invoke(_current);
            return true;
        }

        public string T(string key)
        {
            if (string.IsNullOrEmpty(key))
            {
                return string.Empty;
            }

            string value;
            if (_entries.TryGetValue(key, out value) && !string.IsNullOrEmpty(value))
            {
                return value;
            }

            if (_english.TryGetValue(key, out value) && !string.IsNullOrEmpty(value))
            {
                return value;
            }

            if (_warnedMissingKeys.Add(key))
            {
                Debug.LogWarning("[Localization] Missing key: " + key);
            }

            return key;
        }

        public string T(string key, params object[] args)
        {
            string pattern = T(key);
            if (args == null || args.Length == 0)
            {
                return pattern;
            }

            try
            {
                return string.Format(_culture, pattern, args);
            }
            catch (FormatException)
            {
                return pattern;
            }
        }

        public string FormatNumber(int value)
        {
            return value.ToString("N0", _culture);
        }

        public string FormatNumber(long value)
        {
            return value.ToString("N0", _culture);
        }

        public static string FormatNumber(long value, string languageCode)
        {
            return value.ToString("N0", ResolveCulture(languageCode));
        }

        public static bool IsSupportedLanguage(string code)
        {
            return !string.IsNullOrEmpty(code) && LanguagesByCode.ContainsKey(code);
        }

        public static string GetNativeName(string code)
        {
            LanguageOption option;
            if (!string.IsNullOrEmpty(code) && LanguagesByCode.TryGetValue(code, out option))
            {
                return option.NativeName;
            }
            return code ?? string.Empty;
        }

        public static string DetectPhoneLanguage()
        {
            string cultureName = null;
            try
            {
                CultureInfo ui = CultureInfo.CurrentUICulture;
                if (ui != null && !string.IsNullOrEmpty(ui.Name))
                {
                    cultureName = ui.Name;
                }
                else if (CultureInfo.CurrentCulture != null)
                {
                    cultureName = CultureInfo.CurrentCulture.Name;
                }
            }
            catch
            {
                cultureName = null;
            }

            return MapPhoneLanguage(Application.systemLanguage, cultureName);
        }

        public static string MapPhoneLanguage(SystemLanguage systemLanguage, string cultureName)
        {
            switch (systemLanguage)
            {
                case SystemLanguage.English:
                    return "en";
                case SystemLanguage.Spanish:
                    return "es";
                case SystemLanguage.Portuguese:
                    return "pt-BR";
                case SystemLanguage.French:
                    return "fr";
                case SystemLanguage.German:
                    return "de";
                case SystemLanguage.Italian:
                    return "it";
                case SystemLanguage.Russian:
                    return "ru";
                case SystemLanguage.Polish:
                    return "pl";
                case SystemLanguage.Turkish:
                    return "tr";
                case SystemLanguage.Indonesian:
                    return "id";
                case SystemLanguage.Vietnamese:
                    return "vi";
                case SystemLanguage.Japanese:
                    return "ja";
                case SystemLanguage.Korean:
                    return "ko";
                case SystemLanguage.ChineseTraditional:
                    return "zh-Hant";
                case SystemLanguage.ChineseSimplified:
                    return "zh-Hans";
                case SystemLanguage.Chinese:
                    return IsTraditionalChineseCulture(cultureName) ? "zh-Hant" : "zh-Hans";
                default:
                    return MapCultureName(cultureName);
            }
        }

        public static Dictionary<string, string> ParseCsv(string csv)
        {
            var dict = new Dictionary<string, string>(StringComparer.Ordinal);
            if (string.IsNullOrEmpty(csv))
            {
                return dict;
            }
            string cleaned = csv[0] == '\uFEFF' ? csv.Substring(1) : csv;
            TextService.ParseCsv(cleaned, dict);
            return dict;
        }

        private string ResolveLanguage(string choice)
        {
            if (string.Equals(choice, FollowPhone, StringComparison.Ordinal))
            {
                string detected = _phoneLanguageProvider != null ? _phoneLanguageProvider() : DefaultLanguage;
                return IsSupportedLanguage(detected) ? detected : DefaultLanguage;
            }
            return IsSupportedLanguage(choice) ? choice : DefaultLanguage;
        }

        private void LoadCurrentEntries()
        {
            if (string.Equals(_current, DefaultLanguage, StringComparison.Ordinal))
            {
                _entries.Clear();
                return;
            }
            LoadDictionary(_current, _entries);
        }

        private void LoadDictionary(string code, Dictionary<string, string> target)
        {
            target.Clear();
            string csv = _csvLoader != null ? _csvLoader(code) : null;
            if (string.IsNullOrEmpty(csv))
            {
                return;
            }
            string cleaned = csv[0] == '\uFEFF' ? csv.Substring(1) : csv;
            TextService.ParseCsv(cleaned, target);
        }

        private static string DefaultLoadCsv(string code)
        {
            TextAsset asset = Resources.Load<TextAsset>("Strings/" + code);
            return asset != null ? asset.text : null;
        }

        private static CultureInfo ResolveCulture(string languageCode)
        {
            LanguageOption option;
            string cultureName = (languageCode != null && LanguagesByCode.TryGetValue(languageCode, out option))
                ? option.CultureName
                : "en-US";

            try
            {
                return CultureInfo.GetCultureInfo(cultureName);
            }
            catch
            {
                return CultureInfo.InvariantCulture;
            }
        }

        private static bool IsTraditionalChineseCulture(string cultureName)
        {
            if (string.IsNullOrEmpty(cultureName))
            {
                return false;
            }

            string normalized = cultureName.Trim().Replace('_', '-').ToLowerInvariant();
            if (!normalized.StartsWith("zh", StringComparison.Ordinal))
            {
                return false;
            }

            string[] parts = normalized.Split('-');
            for (int i = 1; i < parts.Length; i++)
            {
                string p = parts[i];
                if (p == "hant" || p == "tw" || p == "hk" || p == "mo")
                {
                    return true;
                }
            }
            return false;
        }

        private static string MapCultureName(string cultureName)
        {
            if (string.IsNullOrEmpty(cultureName))
            {
                return DefaultLanguage;
            }

            string normalized = cultureName.Trim().Replace('_', '-').ToLowerInvariant();
            string[] parts = normalized.Split('-');
            if (parts.Length == 0 || string.IsNullOrEmpty(parts[0]))
            {
                return DefaultLanguage;
            }

            string primary = parts[0];
            if (primary == "zh")
            {
                return IsTraditionalChineseCulture(normalized) ? "zh-Hant" : "zh-Hans";
            }
            if (primary == "pt")
            {
                return "pt-BR";
            }
            if (primary == "in")
            {
                return "id";
            }
            if (IsSupportedLanguage(primary))
            {
                return primary;
            }
            return DefaultLanguage;
        }

        private static Dictionary<string, LanguageOption> BuildLookup()
        {
            var dict = new Dictionary<string, LanguageOption>(StringComparer.Ordinal);
            for (int i = 0; i < SupportedLanguages.Length; i++)
            {
                dict[SupportedLanguages[i].Code] = SupportedLanguages[i];
            }
            return dict;
        }
    }
}
