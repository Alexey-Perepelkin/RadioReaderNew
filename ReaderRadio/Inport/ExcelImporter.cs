using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SQLite;
using System.Linq;

namespace ReaderRadio.Import
{
    /// <summary>
    /// Автономный модуль импорта данных из Excel, Access и CSV в SQLite (чтение схемы таблиц и авто-сопоставление).
    /// Не зависит от C#-моделей проекта и подстраивается под любую структуру БД.
    /// </summary>
    /// <remarks>
    /// • Для чего нужен: Читает список таблиц и столбцов напрямую из SQLite (через PRAGMA) и сопоставляет их с колонками файла.
    /// • Откуда берёт данные: Из файла БД SQLite по пути dbFilePath и заголовков из FileTableReader.cs.
    /// • Куда передаёт данные: Передаёт метаданные столбцов в ConsoleUI и во вторую часть класса (ExcelImporterExecution.cs).
    /// </remarks>
    public partial class ExcelImporter
    {
        private readonly string _connectionString;

        public ExcelImporter(string dbFilePath)
        {
            if (string.IsNullOrWhiteSpace(dbFilePath))
                throw new ArgumentNullException(nameof(dbFilePath));

            _connectionString = $"Data Source={dbFilePath};Version=3;Pooling=True;";
        }

        /// <summary>Открывает соединение с SQLite и включает проверку внешних ключей.</summary>
        private SQLiteConnection OpenConnection()
        {
            var conn = new SQLiteConnection(_connectionString);
            conn.Open();
            using (var cmd = new SQLiteCommand("PRAGMA foreign_keys = ON;", conn))
                cmd.ExecuteNonQuery();
            return conn;
        }

        /// <summary>Возвращает список всех пользовательских таблиц в базе данных SQLite.</summary>
        public List<string> GetDatabaseTables()
        {
            var tables = new List<string>();
            using (var conn = OpenConnection())
            using (var cmd = new SQLiteCommand("SELECT name FROM sqlite_master WHERE type='table' AND name NOT LIKE 'sqlite_%' ORDER BY name;", conn))
            using (var r = cmd.ExecuteReader())
            {
                while (r.Read())
                    tables.Add(r["name"].ToString());
            }
            return tables;
        }

        /// <summary>Возвращает список листов Excel, таблиц Access или имя CSV-файла.</summary>
        public List<string> GetSourceTablesOrSheets(string path) => FileTableReader.GetTablesOrSheets(path);

        /// <summary>Возвращает заголовки столбцов из первой строки источника.</summary>
        public List<string> GetSourceColumns(string path, string source)
        {
            using (DataTable dt = FileTableReader.ReadToDataTable(path, source, maxRows: 1))
                return dt.Columns.Cast<DataColumn>().Select(c => c.ColumnName).ToList();
        }

        /// <summary>Читает редактируемые столбцы и внешние ключи (FK) напрямую из системных таблиц SQLite.</summary>
        public List<TargetColumnInfo> GetEditableTargetColumns(string table)
        {
            var list = new List<TargetColumnInfo>();
            string safe = table.Replace("]", "]]");

            using (var conn = OpenConnection())
            {
                // Собираем карту внешних ключей: [имя_столбца -> целевая_таблица]
                var fks = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                using (var cmd = new SQLiteCommand($"PRAGMA foreign_key_list([{safe}]);", conn))
                using (var r = cmd.ExecuteReader())
                    while (r.Read()) fks[r["from"].ToString()] = r["table"].ToString();

                // Читаем все столбцы таблицы, пропуская первичный ключ (Id)
                using (var cmd = new SQLiteCommand($"PRAGMA table_info([{safe}]);", conn))
                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        if (Convert.ToInt32(r["pk"]) > 0) continue;
                        string name = r["name"].ToString();
                        fks.TryGetValue(name, out string refTable);

                        list.Add(new TargetColumnInfo
                        {
                            Name = name,
                            DisplayTitle = name,
                            Type = r["type"].ToString(),
                            IsNotNull = Convert.ToInt32(r["notnull"]) > 0,
                            ReferencedTable = refTable
                        });
                    }
                }
            }
            return list;
        }

        /// <summary>Автоматически связывает столбцы БД и столбцы файла по совпадению имён.</summary>
        public Dictionary<string, string> BuildAutoColumnMap(string table, List<string> sourceColumns)
        {
            var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var normSrc = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var s in sourceColumns)
                normSrc[Norm(s)] = s;

            foreach (var tc in GetEditableTargetColumns(table))
            {
                if (normSrc.TryGetValue(Norm(tc.Name), out string match))
                    map[tc.Name] = match;
            }
            return map;
        }

        private static string Norm(string s) => (s ?? "").Trim().Replace("ё", "е").Replace("Ё", "Е").Replace("_", " ").ToLowerInvariant();
    }
}
