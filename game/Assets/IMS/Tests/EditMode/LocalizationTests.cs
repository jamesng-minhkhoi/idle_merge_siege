#if UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using IMS.View;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace IMS.Tests.EditMode
{
    public sealed class LocalizationTests
    {
        private static readonly string[] ExpectedCodes = new string[]
        {
            "en", "es", "pt-BR", "fr", "de", "it", "ru", "pl",
            "tr", "id", "vi", "ja", "ko", "zh-Hans", "zh-Hant"
        };

        private static readonly Regex PlaceholderRegex = new Regex(@"\{(\d+)(?:,[^}:]+)?(?::[^}]+)?\}", RegexOptions.Compiled);

        private static List<string> ExtractPlaceholders(string text)
        {
            var list = new List<string>();
            if (string.IsNullOrEmpty(text))
            {
                return list;
            }
            MatchCollection matches = PlaceholderRegex.Matches(text);
            for (int i = 0; i < matches.Count; i++)
            {
                list.Add(matches[i].Value);
            }
            list.Sort(StringComparer.Ordinal);
            return list;
        }

        [Test]
        public void AllFifteenLanguageFilesExistWithMatchingKeysAndPlaceholders()
        {
            Assert.AreEqual(15, Localization.Languages.Count);

            TextAsset enAsset = Resources.Load<TextAsset>("Strings/en");
            Assert.IsNotNull(enAsset, "Missing Resources/Strings/en.csv");
            Dictionary<string, string> enMap = Localization.ParseCsv(enAsset.text);
            Assert.Greater(enMap.Count, 0);

            for (int i = 0; i < ExpectedCodes.Length; i++)
            {
                string code = ExpectedCodes[i];
                Assert.IsTrue(Localization.IsSupportedLanguage(code), "Language missing from Localization.Languages: " + code);
                Assert.IsFalse(string.IsNullOrEmpty(Localization.GetNativeName(code)), "Missing native name for: " + code);

                TextAsset asset = Resources.Load<TextAsset>("Strings/" + code);
                Assert.IsNotNull(asset, "Missing Resources/Strings/" + code + ".csv");

                Dictionary<string, string> map = Localization.ParseCsv(asset.text);
                var missing = new List<string>();
                var extra = new List<string>();

                foreach (string key in enMap.Keys)
                {
                    if (!map.ContainsKey(key))
                    {
                        missing.Add(key);
                    }
                    else
                    {
                        List<string> enPh = ExtractPlaceholders(enMap[key]);
                        List<string> langPh = ExtractPlaceholders(map[key]);
                        Assert.AreEqual(
                            string.Join(",", enPh.ToArray()),
                            string.Join(",", langPh.ToArray()),
                            "Placeholder mismatch in " + code + " for key " + key);
                    }
                }

                foreach (string key in map.Keys)
                {
                    if (!enMap.ContainsKey(key))
                    {
                        extra.Add(key);
                    }
                }

                Assert.AreEqual(0, missing.Count, code + " missing keys: " + string.Join(", ", missing.ToArray()));
                Assert.AreEqual(0, extra.Count, code + " extra keys: " + string.Join(", ", extra.ToArray()));
            }
        }

        [Test]
        public void PhoneLanguageMappingCoversRequiredRules()
        {
            Assert.AreEqual("pt-BR", Localization.MapPhoneLanguage(SystemLanguage.Portuguese, "pt-PT"));
            Assert.AreEqual("pt-BR", Localization.MapPhoneLanguage(SystemLanguage.Portuguese, "pt-BR"));
            Assert.AreEqual("pt-BR", Localization.MapPhoneLanguage(SystemLanguage.Unknown, "pt-BR"));

            Assert.AreEqual("zh-Hant", Localization.MapPhoneLanguage(SystemLanguage.ChineseTraditional, "zh-CN"));
            Assert.AreEqual("zh-Hant", Localization.MapPhoneLanguage(SystemLanguage.Chinese, "zh-TW"));
            Assert.AreEqual("zh-Hant", Localization.MapPhoneLanguage(SystemLanguage.Chinese, "zh-HK"));
            Assert.AreEqual("zh-Hant", Localization.MapPhoneLanguage(SystemLanguage.Unknown, "zh-TW"));
            Assert.AreEqual("zh-Hant", Localization.MapPhoneLanguage(SystemLanguage.Unknown, "zh-HK"));

            Assert.AreEqual("zh-Hans", Localization.MapPhoneLanguage(SystemLanguage.ChineseSimplified, "zh-CN"));
            Assert.AreEqual("zh-Hans", Localization.MapPhoneLanguage(SystemLanguage.Chinese, "zh-CN"));
            Assert.AreEqual("zh-Hans", Localization.MapPhoneLanguage(SystemLanguage.Chinese, ""));
            Assert.AreEqual("zh-Hans", Localization.MapPhoneLanguage(SystemLanguage.Unknown, "zh-CN"));

            Assert.AreEqual("en", Localization.MapPhoneLanguage(SystemLanguage.Unknown, ""));
            Assert.AreEqual("en", Localization.MapPhoneLanguage(SystemLanguage.Unknown, "ar-SA"));
            Assert.AreEqual("en", Localization.MapPhoneLanguage(SystemLanguage.Dutch, "nl-NL"));

            Assert.AreEqual("de", Localization.MapPhoneLanguage(SystemLanguage.German, "de-DE"));
            Assert.AreEqual("fr", Localization.MapPhoneLanguage(SystemLanguage.French, "fr-FR"));
            Assert.AreEqual("vi", Localization.MapPhoneLanguage(SystemLanguage.Vietnamese, "vi-VN"));
            Assert.AreEqual("ja", Localization.MapPhoneLanguage(SystemLanguage.Japanese, "ja-JP"));
            Assert.AreEqual("ko", Localization.MapPhoneLanguage(SystemLanguage.Korean, "ko-KR"));
        }

        [Test]
        public void FallbackUsesEnglishThenKeyWithSingleWarning()
        {
            Func<string, string> loader = code =>
            {
                if (code == "en")
                {
                    return "key,text\nonly.en,English fallback\nshared.key,Hello {0}\n";
                }
                if (code == "de")
                {
                    return "key,text\nshared.key,Hallo {0}\n";
                }
                return null;
            };

            var settings = new SettingsStore(false);
            var loc = new Localization(settings, loader, () => "de");

            Assert.IsTrue(loc.IsFollowingPhone);
            Assert.AreEqual("de", loc.Current);
            Assert.AreEqual("Hallo Welt", loc.T("shared.key", "Welt"));
            Assert.AreEqual("English fallback", loc.T("only.en"));

            LogAssert.Expect(LogType.Warning, "[Localization] Missing key: missing.both");
            Assert.AreEqual("missing.both", loc.T("missing.both"));
            // Second lookup must not log another warning.
            Assert.AreEqual("missing.both", loc.T("missing.both"));

            string lastEventLang = null;
            loc.Changed += lang => lastEventLang = lang;
            Assert.IsTrue(loc.SetChoice("en"));
            Assert.AreEqual("en", settings.LanguageChoice);
            Assert.AreEqual("en", loc.Current);
            Assert.AreEqual("en", lastEventLang);
            Assert.IsFalse(loc.IsFollowingPhone);

            Assert.IsFalse(loc.SetChoice("not-a-lang"));
            Assert.IsTrue(loc.SetChoice(Localization.FollowPhone));
            Assert.IsTrue(loc.IsFollowingPhone);
            Assert.AreEqual("de", loc.Current);
        }

        [Test]
        public void FormatsTwelveHundredForDeEnFrVi()
        {
            Assert.AreEqual("1.200", Localization.FormatNumber(1200, "de"));
            Assert.AreEqual("1,200", Localization.FormatNumber(1200, "en"));
            Assert.AreEqual("1.200", Localization.FormatNumber(1200, "vi"));

            string fr = Localization.FormatNumber(1200, "fr");
            Assert.AreEqual(5, fr.Length, "Unexpected French formatting: " + fr);
            Assert.AreEqual('1', fr[0]);
            Assert.IsTrue(char.IsWhiteSpace(fr[1]), "Expected whitespace group separator for fr, got U+" + ((int)fr[1]).ToString("X4"));
            Assert.AreEqual("200", fr.Substring(2));
        }

        [Test]
        public void LegacyTextServiceStillWorks()
        {
            var ts = new TextService("en");
            Assert.AreEqual("en", ts.Language);
            Assert.IsTrue(ts.HasKey(TextKeys.BattleStart));
        }
    }
}
#endif
