using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using DeepLMetro.Models;
using Windows.Data.Json;
using Windows.Storage;

namespace DeepLMetro.Services
{
    public static class HistoryStore
    {
        private const string FileName = "history.json";
        private const int MaxItems = 100;

        public static async Task<List<HistoryItem>> LoadAsync()
        {
            var list = new List<HistoryItem>();
            try
            {
                var item = await ApplicationData.Current.LocalFolder.TryGetItemAsync(FileName);
                var file = item as StorageFile;
                if (file == null) return list;

                var json = await FileIO.ReadTextAsync(file);
                JsonArray arr;
                if (!JsonArray.TryParse(json, out arr)) return list;

                for (int i = 0; i < arr.Count; i++)
                {
                    var obj = arr[i].GetObject();
                    list.Add(new HistoryItem
                    {
                        Timestamp = obj.GetNamedString("timestamp", string.Empty),
                        SourceLang = obj.GetNamedString("sourceLang", string.Empty),
                        TargetLang = obj.GetNamedString("targetLang", string.Empty),
                        SourceText = obj.GetNamedString("sourceText", string.Empty),
                        TranslatedText = obj.GetNamedString("translatedText", string.Empty),
                        EngineName = obj.GetNamedString("engineName", string.Empty)
                    });
                }
            }
            catch
            {
            }
            return list;
        }

        public static async Task AddAsync(HistoryItem entry)
        {
            try
            {
                var list = await LoadAsync();
                list.Insert(0, entry);
                if (list.Count > MaxItems)
                {
                    list.RemoveRange(MaxItems, list.Count - MaxItems);
                }
                await SaveAsync(list);
            }
            catch
            {
            }
        }

        public static async Task ClearAsync()
        {
            try
            {
                var item = await ApplicationData.Current.LocalFolder.TryGetItemAsync(FileName);
                if (item != null)
                {
                    await item.DeleteAsync();
                }
            }
            catch
            {
            }
        }

        private static async Task SaveAsync(List<HistoryItem> list)
        {
            var arr = new JsonArray();
            foreach (var entry in list)
            {
                var obj = new JsonObject();
                obj.SetNamedValue("timestamp", JsonValue.CreateStringValue(entry.Timestamp ?? string.Empty));
                obj.SetNamedValue("sourceLang", JsonValue.CreateStringValue(entry.SourceLang ?? string.Empty));
                obj.SetNamedValue("targetLang", JsonValue.CreateStringValue(entry.TargetLang ?? string.Empty));
                obj.SetNamedValue("sourceText", JsonValue.CreateStringValue(entry.SourceText ?? string.Empty));
                obj.SetNamedValue("translatedText", JsonValue.CreateStringValue(entry.TranslatedText ?? string.Empty));
                obj.SetNamedValue("engineName", JsonValue.CreateStringValue(entry.EngineName ?? string.Empty));
                arr.Add(obj);
            }

            var file = await ApplicationData.Current.LocalFolder.CreateFileAsync(FileName, CreationCollisionOption.ReplaceExisting);
            await FileIO.WriteTextAsync(file, arr.Stringify());
        }
    }
}
