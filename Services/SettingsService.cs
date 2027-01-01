using Windows.Storage;

namespace DeepLMetro.Services
{
    public static class SettingsService
    {
        private const string ApiKeyKey = "DeepLApiKey";
        private const string EngineModeKey = "EngineMode"; // "auto", "deepl", "mymemory"
        private const string FormalityKey = "Formality";   // "default", "more", "less"
        private const string LastSourceKey = "LastSourceLang";
        private const string LastTargetKey = "LastTargetLang";

        private const string DefaultApiKey = "b06d30fb-9536-4ed4-b730-6ca9b7e8b5a2:fx";

        private static ApplicationDataContainer Local
        {
            get { return ApplicationData.Current.LocalSettings; }
        }

        public static string DeepLApiKey
        {
            get { return GetString(ApiKeyKey, DefaultApiKey).Trim(); }
            set { Local.Values[ApiKeyKey] = (value ?? string.Empty).Trim(); }
        }

        public static string EngineMode
        {
            get { return GetString(EngineModeKey, "auto"); }
            set { Local.Values[EngineModeKey] = string.IsNullOrEmpty(value) ? "auto" : value; }
        }

        public static string Formality
        {
            get { return GetString(FormalityKey, "default"); }
            set { Local.Values[FormalityKey] = string.IsNullOrEmpty(value) ? "default" : value; }
        }

        public static string LastSourceLang
        {
            get { return GetString(LastSourceKey, "AUTO"); }
            set { Local.Values[LastSourceKey] = string.IsNullOrEmpty(value) ? "AUTO" : value; }
        }

        public static string LastTargetLang
        {
            get { return GetString(LastTargetKey, "JA"); }
            set { Local.Values[LastTargetKey] = string.IsNullOrEmpty(value) ? "JA" : value; }
        }

        public static bool UseDeepL
        {
            get
            {
                var mode = EngineMode;
                if (mode == "mymemory") return false;
                if (mode == "deepl") return true;
                return !string.IsNullOrEmpty(DeepLApiKey);
            }
        }

        public static bool IsFreeKey(string key)
        {
            return !string.IsNullOrEmpty(key) && key.Trim().EndsWith(":fx");
        }

        public static string GetDeepLBaseUrl(string key)
        {
            return IsFreeKey(key)
                ? "https://api-free.deepl.com"
                : "https://api.deepl.com";
        }

        private static string GetString(string key, string fallback)
        {
            object val;
            if (Local.Values.TryGetValue(key, out val) && val is string)
            {
                return (string)val;
            }
            return fallback;
        }
    }
}
