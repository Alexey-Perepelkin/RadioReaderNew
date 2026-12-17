using ReaderRadio.Utils;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;

namespace ReaderRadio.Services
{
    /// <summary>
    /// Гибкий сервис настроек на основе словаря (Ключ -> Значение).
    /// Позволяет добавлять любые новые параметры прямо в settings.json без изменения кода программы.
    /// </summary>
    public class SettingsService
    {
        private readonly string _filePath;
        private Dictionary<string, string> _values;

        public SettingsService(string fileName = "settings.json")
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            _filePath = Path.Combine(baseDir, fileName);
            _values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            Load();
        }

        /// <summary>
        /// Загружает все пары ключ-значение из settings.json.
        /// Если файла нет — создает его с базовым набором параметров.
        /// </summary>
        public void Load()
        {
            if (!File.Exists(_filePath))
            {
                CreateDefaultSettings();
                Save();
                return;
            }

            string json = File.ReadAllText(_filePath, Encoding.UTF8);
            var serializer = new JavaScriptSerializer();
            var loaded = serializer.Deserialize<Dictionary<string, string>>(json);

            _values = loaded != null
                ? new Dictionary<string, string>(loaded, StringComparer.OrdinalIgnoreCase)
                : new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Сохраняет все текущие настройки обратно в settings.json.
        /// </summary>
        /// <summary>
        /// Сохраняет все текущие настройки обратно в settings.json (каждый параметр с новой строки).
        /// </summary>
        public void Save()
        {
            var serializer = new JavaScriptSerializer();
            string rawJson = serializer.Serialize(_values);
            string formattedJson = JsonFormatter.Format(rawJson);

            File.WriteAllText(_filePath, formattedJson, Encoding.UTF8);
        }


        /// <summary>
        /// Получает значение настройки по ключу. Если ключа нет — возвращает defaultValue.
        /// </summary>
        public string Get(string key, string defaultValue = "")
        {
            if (string.IsNullOrWhiteSpace(key))
                return defaultValue;

            return _values.TryGetValue(key, out string val) && !string.IsNullOrWhiteSpace(val)
                ? val
                : defaultValue;
        }

        /// <summary>
        /// Добавляет новую или обновляет существующую настройку (можно сразу сохранить в файл).
        /// </summary>
        public void Set(string key, string value, bool autoSave = true)
        {
            if (string.IsNullOrWhiteSpace(key))
                return;

            _values[key] = value ?? string.Empty;

            if (autoSave)
                Save();
        }

        /// <summary>
        /// Возвращает все загруженные настройки (удобно для вывода списка в интерфейс или отладки).
        /// </summary>
        public IReadOnlyDictionary<string, string> GetAll() => _values;

        /// <summary>
        /// Возвращает полный путь к файлу базы данных SQLite.
        /// </summary>
        public string GetFullDatabasePath()
        {
            string dbPath = Get("DatabasePath", @"Data\ReaderRadio.sqlite");
            return Path.IsPathRooted(dbPath)
                ? dbPath
                : Path.Combine(AppDomain.CurrentDomain.BaseDirectory, dbPath);
        }

        private void CreateDefaultSettings()
        {
            _values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "DatabasePath", @"Data\ReaderRadio.sqlite" },
                { "_TableLanguage_Hint", "Варианты: ru / en" },
                { "TableLanguage", "ru" },
                { "RailwayName", "Горьковская железная дорога" },
                { "ContractNumber", "№ 123/2026" },
                { "ContractDate", "01.01.2026" },
                { "StampNumber", "П-01" },
                { "EngineerName", "Иванов И.И." },
                { "ChiefName", "Петров П.П." }
            };
        }
    }
}
