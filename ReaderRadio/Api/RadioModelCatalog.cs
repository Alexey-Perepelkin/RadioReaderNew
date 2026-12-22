// Назначение: Загрузка и поиск человекочитаемых названий моделей радиостанций из внешнего JSON-справочника без перекомпиляции.
// Откуда берёт данные: Файл radio_models.json в корневой директории приложения и базовый справочник DefaultRadioModels.
// Куда передаёт данные: Возвращает сопоставленное название модели в ExcelApiServer.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;

namespace ReaderRadio.Api
{
    public class RadioModelCatalog
    {
        private readonly string _filePath;
        private readonly JavaScriptSerializer _json = new JavaScriptSerializer();

        public RadioModelCatalog(string fileName = "radio_models.json")
        {
            _filePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, fileName);
            EnsureDefaultFile();
        }

        public string ResolveDisplayName(string rawModelCode)
        {
            if (string.IsNullOrWhiteSpace(rawModelCode))
                return rawModelCode;

            string key = rawModelCode.Trim(' ', '\0', '\r', '\n', '\t');
            var map = LoadMap();

            if (map.TryGetValue(key, out string friendlyName) && !string.IsNullOrWhiteSpace(friendlyName))
                return friendlyName.Trim();

            return key;
        }

        private Dictionary<string, string> LoadMap()
        {
            var result = new Dictionary<string, string>(DefaultRadioModels.GetMap(), StringComparer.OrdinalIgnoreCase);
            try
            {
                if (!File.Exists(_filePath))
                    return result;

                string content = File.ReadAllText(_filePath, Encoding.UTF8);
                var parsed = _json.Deserialize<Dictionary<string, string>>(content);
                if (parsed == null)
                    return result;

                foreach (var kv in parsed)
                {
                    if (!string.IsNullOrWhiteSpace(kv.Key))
                        result[kv.Key.Trim()] = kv.Value;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] [Справочник моделей] Ошибка чтения {_filePath}: {ex.Message}");
            }

            return result;
        }

        private void EnsureDefaultFile()
        {
            try
            {
                if (File.Exists(_filePath))
                    return;

                var defaults = DefaultRadioModels.GetMap();
                string jsonText = "{\r\n" +
                    string.Join(",\r\n", defaults.Select(kv => $"  \"{_json.Serialize(kv.Key).Trim('"')}\": {_json.Serialize(kv.Value)}")) +
                    "\r\n}";

                File.WriteAllText(_filePath, jsonText, new UTF8Encoding(false));
            }
            catch { }
        }
    }
}
