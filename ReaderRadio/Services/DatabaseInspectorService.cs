using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.Linq;

namespace ReaderRadio.Services
{
    public class DatabaseInspectorService
    {
        private readonly string _connectionString;

        private static readonly Dictionary<string, string> TableTitlesRu = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "Radios", "Радиостанции (основной реестр)" },
            { "RadioMeasurements", "Замеры параметров раций" },
            { "FrequencyHistory", "История изменения частот" },
            { "Invoices", "Накладные (прием / выдача)" },
            { "InvoiceItems", "Позиции накладных" },
            { "Departments", "Справочник: Подразделения" },
            { "Organizations", "Справочник: Организации" },
            { "Statuses", "Справочник: Статусы" },
            { "RadioModels", "Справочник: Модели радиостанций" }
        };

        private static readonly Dictionary<string, string> ColumnTitlesRu = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "Id", "ИД" },
            { "SerialNumber", "Серийный номер" },
            { "Model", "Модель" },
            { "ModelName", "Модель" },
            { "Status", "Статус" },
            { "FrequenciesJson", "Частоты (JSON)" },
            { "NetworkId", "Сетевой ID" },
            { "CreatedAt", "Дата создания" },
            { "UpdatedAt", "Дата обновления" },
            { "RadioId", "ИД рации" },
            { "PowerWatts", "Мощность (Вт)" },
            { "FrequencyDeviation", "Девиация" },
            { "MeasuredAt", "Дата замера" },
            { "Notes", "Примечание" },
            { "ChangedAt", "Дата изменения" },
            { "InvoiceNumber", "Номер накладной" },
            { "InvoiceDate", "Дата накладной" },
            { "OperationType", "Тип операции" },
            { "InvoiceId", "ИД накладной" },
            { "Name", "Наименование" }
        };

        public DatabaseInspectorService(string connectionString)
        {
            _connectionString = connectionString ?? throw new ArgumentNullException(nameof(connectionString));
        }

        public static string GetTableTitle(string tableName, bool isRussian) =>
            isRussian && TableTitlesRu.TryGetValue(tableName, out string ru) ? ru : tableName;

        public static string GetColumnTitle(string columnName, bool isRussian) =>
            isRussian && ColumnTitlesRu.TryGetValue(columnName, out string ru) ? ru : columnName;

        public List<(string Name, long Count)> GetAllTables()
        {
            var result = new List<(string, long)>();

            using (var conn = new SQLiteConnection(_connectionString))
            {
                conn.Open();
                const string sql = "SELECT name FROM sqlite_master WHERE type = 'table' AND name NOT LIKE 'sqlite_%' ORDER BY name;";
                var names = new List<string>();

                using (var cmd = new SQLiteCommand(sql, conn))
                using (var r = cmd.ExecuteReader())
                    while (r.Read()) names.Add(r.GetString(0));

                foreach (var name in names)
                {
                    using (var cmd = new SQLiteCommand($"SELECT COUNT(*) FROM [{name.Replace("]", "]]")}];", conn))
                        result.Add((name, Convert.ToInt64(cmd.ExecuteScalar())));
                }
            }

            return result;
        }

        public List<(string Name, long Count)> PrintAllTablesList(bool isRussian = true)
        {
            var tables = GetAllTables();
            Console.WriteLine(isRussian
                ? "=== ТАБЛИЦЫ И СПРАВОЧНИКИ БД (Язык: РУС) ==="
                : "=== DATABASE TABLES & DICTIONARIES (Lang: ENG) ===");

            for (int i = 0; i < tables.Count; i++)
            {
                string title = GetTableTitle(tables[i].Name, isRussian);
                string countLabel = isRussian ? $"записей: {tables[i].Count}" : $"rows: {tables[i].Count}";
                Console.WriteLine($"[{i + 1}] {title,-38} ({countLabel})");
            }

            if (tables.Count == 0)
                Console.WriteLine(isRussian ? "Таблицы не найдены." : "No tables found.");

            return tables;
        }

        public void PrintTableData(string tableName, bool isRussian = true, int limit = 50)
        {
            if (!GetAllTables().Any(t => t.Name.Equals(tableName, StringComparison.OrdinalIgnoreCase)))
            {
                Console.WriteLine(isRussian ? $"Таблица '{tableName}' не найдена." : $"Table '{tableName}' not found.");
                return;
            }

            using (var conn = new SQLiteConnection(_connectionString))
            {
                conn.Open();
                using (var cmd = new SQLiteCommand($"SELECT * FROM [{tableName.Replace("]", "]]")}] LIMIT {limit};", conn))
                using (var r = cmd.ExecuteReader())
                {
                    int cols = r.FieldCount;
                    var headers = Enumerable.Range(0, cols)
                        .Select(i => GetColumnTitle(r.GetName(i), isRussian))
                        .ToArray();

                    var widths = headers.Select(h => h.Length).ToArray();
                    var rows = new List<string[]>();

                    while (r.Read())
                    {
                        var row = new string[cols];
                        for (int i = 0; i < cols; i++)
                        {
                            string val = r.IsDBNull(i) ? "NULL" : r.GetValue(i).ToString();
                            row[i] = val.Length > 40 ? val.Substring(0, 37) + "..." : val;
                            widths[i] = Math.Max(widths[i], row[i].Length);
                        }
                        rows.Add(row);
                    }

                    string headerTitle = GetTableTitle(tableName, isRussian);
                    Console.WriteLine(isRussian
                        ? $"\n=== {headerTitle} (до {limit} строк) ==="
                        : $"\n=== {headerTitle} (up to {limit} rows) ===");

                    Console.WriteLine(string.Join(" | ", headers.Select((h, i) => h.PadRight(widths[i]))));
                    Console.WriteLine(new string('-', widths.Sum() + (cols - 1) * 3));

                    if (rows.Count == 0)
                        Console.WriteLine(isRussian ? "(Пусто)" : "(Empty)");
                    else
                        rows.ForEach(row => Console.WriteLine(string.Join(" | ", row.Select((v, i) => v.PadRight(widths[i])))));
                }
            }
        }
    }
}
