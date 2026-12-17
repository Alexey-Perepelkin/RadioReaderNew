using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.Globalization;
using System.Linq;

namespace ReaderRadio.Services
{
    /// <summary>
    /// Сервис для ручного добавления записей в справочники и таблицы SQLite
    /// с автоматической загрузкой вариантов для внешних ключей (Foreign Keys).
    /// </summary>
    public class DictionaryEditorService
    {
        private readonly string _connStr;
        private readonly ExcelImportService _schemaHelper;

        // По какому полю отображать элементы связанного справочника при выборе
        private static readonly Dictionary<string, string> DisplayColByTable =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["Enterprises"] = "ShortName",
                ["Employees"] = "FullName",
                ["Radios"] = "SerialNumber",
                ["Invoices"] = "InvoiceNumber"
            };

        public DictionaryEditorService(string sqliteConnectionString)
        {
            _connStr = sqliteConnectionString ?? throw new ArgumentNullException(nameof(sqliteConnectionString));
            _schemaHelper = new ExcelImportService(_connStr);
        }

        /// <summary>Возвращает редактируемые столбцы таблицы (кроме автоинкрементного Id).</summary>
        public List<TargetColumnInfo> GetColumns(string tableName) =>
            _schemaHelper.GetEditableTargetColumns(tableName);

        /// <summary>Возвращает список (Id, Отображаемое имя) из связанного справочника для выбора по номеру.</summary>
        public List<(long Id, string Label)> GetLookupItems(string refTable)
        {
            var list = new List<(long, string)>();
            string safe = refTable.Replace("]", "]]");
            string displayCol = DisplayColByTable.TryGetValue(refTable, out var c) ? c : "Name";

            using (var conn = new SQLiteConnection(_connStr))
            {
                conn.Open();
                string sql = $"SELECT Id, [{displayCol}] FROM [{safe}] ORDER BY [{displayCol}];";
                using (var cmd = new SQLiteCommand(sql, conn))
                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                        list.Add((Convert.ToInt64(r[0]), r[1]?.ToString() ?? $"ID={r[0]}"));
                }
            }
            return list;
        }

        /// <summary>Добавляет одну новую запись в указанную таблицу/справочник.</summary>
        public long InsertRecord(string tableName, Dictionary<string, object> values)
        {
            string safe = tableName.Replace("]", "]]");
            var cols = values.Keys.ToList();
            string colsSql = string.Join(", ", cols.Select(c => $"[{c.Replace("]", "]]")}]"));
            string paramsSql = string.Join(", ", cols.Select((_, i) => $"@p{i}"));
            string sql = $"INSERT INTO [{safe}] ({colsSql}) VALUES ({paramsSql}); SELECT last_insert_rowid();";

            using (var conn = new SQLiteConnection(_connStr))
            {
                conn.Open();
                using (var pragma = new SQLiteCommand("PRAGMA foreign_keys = ON;", conn))
                    pragma.ExecuteNonQuery();

                using (var cmd = new SQLiteCommand(sql, conn))
                {
                    for (int i = 0; i < cols.Count; i++)
                        cmd.Parameters.AddWithValue($"@p{i}", values[cols[i]] ?? DBNull.Value);

                    return Convert.ToInt64(cmd.ExecuteScalar());
                }
            }
        }

        /// <summary>Приводит введенную пользователем строку к типу поля SQLite.</summary>
        public static object ParseValue(string input, string sqliteType)
        {
            if (string.IsNullOrWhiteSpace(input)) return DBNull.Value;
            string t = sqliteType?.ToUpperInvariant() ?? "";

            if (t.Contains("REAL") && double.TryParse(input.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out double d))
                return d;
            if (t.Contains("INT") && long.TryParse(input, out long l))
                return l;

            return input.Trim();
        }
    }
}
