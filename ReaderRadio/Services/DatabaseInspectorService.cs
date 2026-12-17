using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.Linq;

namespace ReaderRadio.Services
{
    /// <summary>
    /// Сервис инспекции SQLite: выводит список всех таблиц/справочников и их содержимое
    /// с полным переводом на русский язык или в оригинале на английском.
    /// </summary>
    public class DatabaseInspectorService
    {
        private readonly string _connectionString;

        // Полный словарь перевода всех 15 таблиц из схем БД
        private static readonly Dictionary<string, string> TableTitlesRu = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            // OrganizationSchema
            ["Services"] = "Справочник: Службы",
            ["Enterprises"] = "Справочник: Предприятия",
            ["Departments"] = "Справочник: Подразделения / Отделы",
            ["Stations"] = "Справочник: Станции",
            ["Positions"] = "Справочник: Должности",
            ["Employees"] = "Справочник: Сотрудники",
            ["Owners"] = "Владельцы радиостанций",

            // RadioSchema
            ["RadioModels"] = "Справочник: Модели радиостанций",
            ["Radios"] = "Реестр радиостанций",
            ["RadioFrequencyHistory"] = "История частот радиостанций",
            ["AllowedFrequencies"] = "Справочник: Разрешенные частоты",

            // InvoiceSchema
            ["Invoices"] = "Накладные (прием / выдача)",
            ["InvoiceItems"] = "Позиции накладных",

            // MaintenanceSchema
            ["RadioMeasurements"] = "Замеры параметров радиостанций",
            ["Assemblies"] = "Справочник: Узлы и агрегаты",
            ["Parts"] = "Справочник: Запчасти и комплектующие"
        };

        // Полный словарь перевода всех столбцов из схем БД
        private static readonly Dictionary<string, string> ColumnTitlesRu = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            // Общие и организационные поля
            ["Id"] = "ИД",
            ["Name"] = "Наименование",
            ["ShortName"] = "Краткое наименование",
            ["FullName"] = "Полное наименование / ФИО",
            ["ServiceId"] = "ИД службы",
            ["EnterpriseId"] = "ИД предприятия",
            ["DepartmentId"] = "ИД подразделения",
            ["StationId"] = "ИД станции",
            ["PositionId"] = "ИД должности",
            ["EmployeeId"] = "ИД сотрудника",
            ["OwnerId"] = "ИД владельца",
            ["BadgeNumber"] = "Табельный / личный №",
            ["Phone"] = "Телефон",
            ["Notes"] = "Примечание",
            ["CreatedAt"] = "Дата создания",
            ["UpdatedAt"] = "Дата обновления",

            // Поля радиостанций и частот
            ["RadioModelId"] = "ИД модели",
            ["RadioId"] = "ИД рации",
            ["Manufacturer"] = "Производитель",
            ["FrequencyBand"] = "Диапазон частот",
            ["ChannelCount"] = "Кол-во каналов",
            ["SerialNumber"] = "Серийный номер",
            ["InventoryNumber"] = "Инвентарный номер",
            ["NetworkId"] = "Сетевой ID",
            ["Status"] = "Статус",
            ["ManufactureYear"] = "Год выпуска",
            ["FrequenciesJson"] = "Частоты (JSON)",
            ["RecordedAt"] = "Дата записи",
            ["ChangedAt"] = "Дата изменения",
            ["Source"] = "Источник",
            ["Frequency"] = "Частота (МГц)",
            ["ChannelPurpose"] = "Назначение канала",
            ["PermitInfo"] = "Разрешительные документы",

            // Поля накладных
            ["InvoiceNumber"] = "Номер накладной",
            ["InvoiceDate"] = "Дата накладной",
            ["OperationType"] = "Тип операции",
            ["FromOwnerId"] = "От кого (ИД владельца)",
            ["ToOwnerId"] = "Кому (ИД владельца)",
            ["IssuedByEmployeeId"] = "Выдал (ИД сотрудника)",
            ["ReceivedByEmployeeId"] = "Принял (ИД сотрудника)",
            ["InvoiceId"] = "ИД накладной",
            ["ConditionNotes"] = "Состояние при передаче",

            // Поля замеров и ремонта
            ["MeasuredAt"] = "Дата замера",
            ["TxPowerWatts"] = "Мощность передатчика (Вт)",
            ["TxPower"] = "Мощность ПРД (Вт)",
            ["FrequencyErrorHz"] = "Отклонение частоты (Гц)",
            ["FrequencyDeviation"] = "Девиация",
            ["SensitivityUv"] = "Чувствительность (мкВ)",
            ["Sensitivity"] = "Чувствительность",
            ["ModulationKhz"] = "Девиация модуляции (кГц)",
            ["CurrentConsumptionMa"] = "Ток потребления (мА)",
            ["BatteryVoltage"] = "Напряжение АКБ (В)",
            ["IsPassed"] = "Годна (1/0)",
            ["AssemblyId"] = "ИД узла",
            ["PartNumber"] = "Артикул / партномер",
            ["Quantity"] = "Количество",
            ["Unit"] = "Ед. изм."
        };

        public DatabaseInspectorService(string connectionString)
        {
            _connectionString = connectionString ?? throw new ArgumentNullException(nameof(connectionString));
        }

        public static string GetTableTitle(string tableName, bool isRussian) =>
            isRussian && TableTitlesRu.TryGetValue(tableName, out string ru) ? ru : tableName;

        public static string GetColumnTitle(string columnName, bool isRussian) =>
            isRussian && ColumnTitlesRu.TryGetValue(columnName, out string ru) ? ru : columnName;

        /// <summary>
        /// Возвращает пары (Системное имя таблицы, Количество записей) для всех пользовательских таблиц.
        /// </summary>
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

        /// <summary>
        /// Выводит нумерованный список таблиц на выбранном языке и возвращает его.
        /// </summary>
        public List<(string Name, long Count)> PrintAllTablesList(bool isRussian = true)
        {
            var tables = GetAllTables();
            Console.WriteLine(isRussian
                ? "=== ТАБЛИЦЫ И СПРАВОЧНИКИ БД ==="
                : "=== DATABASE TABLES & DICTIONARIES ===");

            for (int i = 0; i < tables.Count; i++)
            {
                string title = GetTableTitle(tables[i].Name, isRussian);
                string countLabel = isRussian ? $"записей: {tables[i].Count}" : $"rows: {tables[i].Count}";
                Console.WriteLine($"[{i + 1}] {title,-42} ({countLabel})");
            }

            if (tables.Count == 0)
                Console.WriteLine(isRussian ? "Таблицы не найдены." : "No tables found.");

            return tables;
        }

        /// <summary>
        /// Выводит первые N записей таблицы с заголовками на выбранном языке.
        /// </summary>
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