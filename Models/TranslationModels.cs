using System;
using System.Collections.Generic;

namespace DeepLMetro.Models
{
    public sealed class LanguageOption
    {
        public string Code { get; set; }
        public string DisplayName { get; set; }
        public string MyMemoryCode { get; set; }

        public override string ToString()
        {
            return DisplayName;
        }
    }

    public static class LanguageCatalog
    {
        public static readonly IReadOnlyList<LanguageOption> SourceLanguages = new List<LanguageOption>
        {
            new LanguageOption { Code = "AUTO", DisplayName = "自動検出", MyMemoryCode = "autodetect" },
            new LanguageOption { Code = "JA", DisplayName = "日本語", MyMemoryCode = "ja" },
            new LanguageOption { Code = "EN", DisplayName = "英語", MyMemoryCode = "en" },
            new LanguageOption { Code = "ZH", DisplayName = "中国語", MyMemoryCode = "zh-CN" },
            new LanguageOption { Code = "KO", DisplayName = "韓国語", MyMemoryCode = "ko" },
            new LanguageOption { Code = "FR", DisplayName = "フランス語", MyMemoryCode = "fr" },
            new LanguageOption { Code = "DE", DisplayName = "ドイツ語", MyMemoryCode = "de" },
            new LanguageOption { Code = "ES", DisplayName = "スペイン語", MyMemoryCode = "es" },
            new LanguageOption { Code = "IT", DisplayName = "イタリア語", MyMemoryCode = "it" },
            new LanguageOption { Code = "PT", DisplayName = "ポルトガル語", MyMemoryCode = "pt" },
            new LanguageOption { Code = "RU", DisplayName = "ロシア語", MyMemoryCode = "ru" }
        };

        public static readonly IReadOnlyList<LanguageOption> TargetLanguages = new List<LanguageOption>
        {
            new LanguageOption { Code = "JA", DisplayName = "日本語", MyMemoryCode = "ja" },
            new LanguageOption { Code = "EN-US", DisplayName = "英語 (US)", MyMemoryCode = "en-US" },
            new LanguageOption { Code = "EN-GB", DisplayName = "英語 (UK)", MyMemoryCode = "en-GB" },
            new LanguageOption { Code = "ZH-HANS", DisplayName = "中国語 (簡体)", MyMemoryCode = "zh-CN" },
            new LanguageOption { Code = "ZH-HANT", DisplayName = "中国語 (繁体)", MyMemoryCode = "zh-TW" },
            new LanguageOption { Code = "KO", DisplayName = "韓国語", MyMemoryCode = "ko" },
            new LanguageOption { Code = "FR", DisplayName = "フランス語", MyMemoryCode = "fr" },
            new LanguageOption { Code = "DE", DisplayName = "ドイツ語", MyMemoryCode = "de" },
            new LanguageOption { Code = "ES", DisplayName = "スペイン語", MyMemoryCode = "es" },
            new LanguageOption { Code = "IT", DisplayName = "イタリア語", MyMemoryCode = "it" },
            new LanguageOption { Code = "PT-BR", DisplayName = "ポルトガル語 (BR)", MyMemoryCode = "pt-BR" },
            new LanguageOption { Code = "RU", DisplayName = "ロシア語", MyMemoryCode = "ru" }
        };

        public static string GetDisplayName(string code)
        {
            if (string.IsNullOrEmpty(code)) return code ?? string.Empty;
            var upper = code.ToUpperInvariant();
            foreach (var lang in TargetLanguages)
            {
                if (string.Equals(lang.Code, upper, StringComparison.OrdinalIgnoreCase))
                    return lang.DisplayName;
            }
            foreach (var lang in SourceLanguages)
            {
                if (string.Equals(lang.Code, upper, StringComparison.OrdinalIgnoreCase))
                    return lang.DisplayName;
            }
            return upper;
        }
    }

    public sealed class TranslationResult
    {
        public string TranslatedText { get; set; }
        public string DetectedSourceLanguage { get; set; }
        public string EngineName { get; set; }
    }

    public sealed class DeepLUsageResult
    {
        public long CharacterCount { get; set; }
        public long CharacterLimit { get; set; }
        public bool IsFreePlan { get; set; }
    }

    public sealed class HistoryItem
    {
        public string Timestamp { get; set; }
        public string SourceLang { get; set; }
        public string TargetLang { get; set; }
        public string SourceText { get; set; }
        public string TranslatedText { get; set; }
        public string EngineName { get; set; }

        public string SummaryLine
        {
            get
            {
                return string.Format("{0} → {1}  ({2})",
                    LanguageCatalog.GetDisplayName(SourceLang),
                    LanguageCatalog.GetDisplayName(TargetLang),
                    EngineName);
            }
        }
    }
}
