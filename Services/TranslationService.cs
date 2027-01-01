using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading.Tasks;
using DeepLMetro.Models;
using Windows.Data.Json;

namespace DeepLMetro.Services
{
    public sealed class TranslationService
    {
        private static readonly HttpClient Client = CreateClient();

        private static HttpClient CreateClient()
        {
            var client = new HttpClient();
            client.Timeout = TimeSpan.FromSeconds(20);
            client.DefaultRequestHeaders.UserAgent.ParseAdd("DeepLMetro/1.0");
            return client;
        }

        public async Task<TranslationResult> TranslateAsync(string text, LanguageOption source, LanguageOption target)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                throw new InvalidOperationException("翻訳するテキストを入力してください。");
            }

            if (SettingsService.UseDeepL)
            {
                var key = SettingsService.DeepLApiKey;
                if (string.IsNullOrEmpty(key))
                {
                    throw new InvalidOperationException("DeepL API キーが未設定です。設定画面でキーを入力するか、キーなしモード (MyMemory) を選んでください。");
                }
                return await TranslateWithDeepLAsync(text, source, target, key);
            }

            return await TranslateWithMyMemoryAsync(text, source, target);
        }

        private async Task<TranslationResult> TranslateWithDeepLAsync(string text, LanguageOption source, LanguageOption target, string apiKey)
        {
            var baseUrl = SettingsService.GetDeepLBaseUrl(apiKey);
            var url = baseUrl + "/v2/translate";

            var fields = new List<KeyValuePair<string, string>>
            {
                new KeyValuePair<string, string>("text", text),
                new KeyValuePair<string, string>("target_lang", target.Code)
            };

            if (source != null && source.Code != "AUTO")
            {
                fields.Add(new KeyValuePair<string, string>("source_lang", source.Code));
            }

            var formality = SettingsService.Formality;
            if (!string.IsNullOrEmpty(formality) && formality != "default" && SupportsFormality(target.Code))
            {
                fields.Add(new KeyValuePair<string, string>("formality", formality));
            }

            using (var request = new HttpRequestMessage(HttpMethod.Post, url))
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("DeepL-Auth-Key", apiKey);
                request.Content = new FormUrlEncodedContent(fields);

                using (var response = await Client.SendAsync(request))
                {
                    var body = await response.Content.ReadAsStringAsync();
                    if (!response.IsSuccessStatusCode)
                    {
                        var detail = TryReadErrorMessage(body);
                        throw new InvalidOperationException(
                            string.Format("DeepL API エラー ({0}): {1}", (int)response.StatusCode, detail));
                    }

                    var root = JsonObject.Parse(body);
                    var translations = root.GetNamedArray("translations");
                    if (translations.Count == 0)
                    {
                        throw new InvalidOperationException("DeepL API から翻訳結果が返されませんでした。");
                    }

                    var first = translations[0].GetObject();
                    var translated = first.GetNamedString("text", string.Empty);
                    var detected = first.GetNamedString("detected_source_language", source != null ? source.Code : "AUTO");

                    return new TranslationResult
                    {
                        TranslatedText = translated,
                        DetectedSourceLanguage = detected,
                        EngineName = SettingsService.IsFreeKey(apiKey) ? "DeepL API Free" : "DeepL API Pro"
                    };
                }
            }
        }

        public async Task<DeepLUsageResult> GetDeepLUsageAsync(string apiKey)
        {
            var trimmed = (apiKey ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(trimmed))
            {
                throw new InvalidOperationException("DeepL API キーを入力してください。");
            }

            var url = SettingsService.GetDeepLBaseUrl(trimmed) + "/v2/usage";
            using (var request = new HttpRequestMessage(HttpMethod.Get, url))
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("DeepL-Auth-Key", trimmed);
                using (var response = await Client.SendAsync(request))
                {
                    var body = await response.Content.ReadAsStringAsync();
                    if (!response.IsSuccessStatusCode)
                    {
                        var detail = TryReadErrorMessage(body);
                        throw new InvalidOperationException(
                            string.Format("使用量取得エラー ({0}): {1}", (int)response.StatusCode, detail));
                    }

                    var root = JsonObject.Parse(body);
                    return new DeepLUsageResult
                    {
                        CharacterCount = (long)root.GetNamedNumber("character_count", 0),
                        CharacterLimit = (long)root.GetNamedNumber("character_limit", 0),
                        IsFreePlan = SettingsService.IsFreeKey(trimmed)
                    };
                }
            }
        }

        private async Task<TranslationResult> TranslateWithMyMemoryAsync(string text, LanguageOption source, LanguageOption target)
        {
            if (text.Length > 500)
            {
                throw new InvalidOperationException("キーなしモード (MyMemory) は 1 回あたり 500 文字までです。長文は DeepL API キーを設定してください。");
            }

            var srcCode = (source != null && !string.IsNullOrEmpty(source.MyMemoryCode)) ? source.MyMemoryCode : "autodetect";
            if (srcCode == "autodetect")
            {
                srcCode = GuessSimpleLanguage(text, target.MyMemoryCode);
            }

            var tgtCode = target.MyMemoryCode;
            var langPair = srcCode + "|" + tgtCode;
            var url = "https://api.mymemory.translated.net/get?q=" +
                      Uri.EscapeDataString(text) +
                      "&langpair=" + Uri.EscapeDataString(langPair);

            using (var response = await Client.GetAsync(url))
            {
                var body = await response.Content.ReadAsStringAsync();
                if (!response.IsSuccessStatusCode)
                {
                    throw new InvalidOperationException(
                        string.Format("MyMemory エラー ({0})", (int)response.StatusCode));
                }

                var root = JsonObject.Parse(body);
                var status = (int)root.GetNamedNumber("responseStatus", 200);
                var responseData = root.GetNamedObject("responseData");
                var translated = responseData.GetNamedString("translatedText", string.Empty);

                if (status != 200 && string.IsNullOrWhiteSpace(translated))
                {
                    var details = root.GetNamedString("responseDetails", "翻訳に失敗しました。");
                    throw new InvalidOperationException(details);
                }

                return new TranslationResult
                {
                    TranslatedText = translated,
                    DetectedSourceLanguage = srcCode.ToUpperInvariant(),
                    EngineName = "キーなし (MyMemory)"
                };
            }
        }

        private static string GuessSimpleLanguage(string text, string targetMyMemoryCode)
        {
            bool hasJapanese = false;
            bool hasHangul = false;
            foreach (var ch in text)
            {
                if ((ch >= '\u3040' && ch <= '\u30FF') || (ch >= '\u4E00' && ch <= '\u9FFF'))
                {
                    hasJapanese = true;
                    break;
                }
                if (ch >= '\uAC00' && ch <= '\uD7AF')
                {
                    hasHangul = true;
                    break;
                }
            }

            if (hasJapanese) return "ja";
            if (hasHangul) return "ko";
            if (targetMyMemoryCode != null && targetMyMemoryCode.StartsWith("en", StringComparison.OrdinalIgnoreCase))
            {
                return "ja";
            }
            return "en";
        }

        private static bool SupportsFormality(string targetCode)
        {
            switch ((targetCode ?? string.Empty).ToUpperInvariant())
            {
                case "DE":
                case "FR":
                case "IT":
                case "ES":
                case "PT-BR":
                case "RU":
                case "JA":
                    return true;
                default:
                    return false;
            }
        }

        private static string TryReadErrorMessage(string body)
        {
            if (string.IsNullOrWhiteSpace(body)) return "応答なし";
            try
            {
                JsonObject obj;
                if (JsonObject.TryParse(body, out obj) && obj.ContainsKey("message"))
                {
                    return obj.GetNamedString("message");
                }
            }
            catch
            {
            }
            return body.Length > 120 ? body.Substring(0, 120) : body;
        }
    }
}
