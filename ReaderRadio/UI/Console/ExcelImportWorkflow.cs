using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ReaderRadio.Services;
using ReaderRadio.UI.Console.Interfaces;

namespace ReaderRadio.UI.Console
{
    public class ExcelImportWorkflow : IConsoleMenuModule
    {
        private readonly DatabaseInspectorService _dbInspector;
        private readonly ExcelImportService _excelImporter;
        private readonly LocalizationService _loc;

        public char HotKey => '3';
        public string Title => _loc.IsRussian
            ? "Импорт данных из Excel / Access в таблицу БД"
            : "Import data from Excel / Access to DB table";

        public ExcelImportWorkflow(
            DatabaseInspectorService dbInspector,
            ExcelImportService excelImporter,
            LocalizationService loc)
        {
            _dbInspector = dbInspector ?? throw new ArgumentNullException(nameof(dbInspector));
            _excelImporter = excelImporter ?? throw new ArgumentNullException(nameof(excelImporter));
            _loc = loc ?? throw new ArgumentNullException(nameof(loc));
        }

        public void Run()
        {
            bool ru = _loc.IsRussian;
            System.Console.Clear();
            System.Console.WriteLine(ru
                ? "=== ИМПОРТ ИЗ EXCEL / ACCESS В БАЗУ ДАННЫХ ==="
                : "=== EXCEL / ACCESS TO DATABASE IMPORT ===");

            // ШАГ 1. Выбор целевой таблицы
            var tables = _dbInspector.PrintAllTablesList(ru);
            System.Console.Write(ru
                ? "\n[Шаг 1/4] Выберите номер таблицы для импорта (0 — отмена): "
                : "\n[Step 1/4] Select target table number (0 — cancel): ");

            if (!int.TryParse(System.Console.ReadLine(), out int tableIdx) || tableIdx < 1 || tableIdx > tables.Count)
                return;

            string targetTable = tables[tableIdx - 1].Name;

            // ШАГ 2. Указание файла и листа/таблицы источника
            System.Console.Write(ru
                ? "\n[Шаг 2/4] Введите путь к файлу (.xlsx, .xlsm, .xlsb, .xls, .accdb, .mdb): "
                : "\n[Step 2/4] Enter file path (.xlsx, .xlsm, .xlsb, .xls, .accdb, .mdb): ");

            string filePath = System.Console.ReadLine()?.Trim().Trim('"');
            if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
            {
                System.Console.WriteLine(ru ? "Файл не найден. Нажмите любую клавишу..." : "File not found. Press any key...");
                System.Console.ReadKey(true);
                return;
            }

            try
            {
                var sources = _excelImporter.GetSourceTablesOrSheets(filePath);
                if (sources.Count == 0)
                {
                    System.Console.WriteLine(ru ? "В файле нет листов или таблиц. Нажмите клавишу..." : "No sheets or tables found. Press any key...");
                    System.Console.ReadKey(true);
                    return;
                }

                string selectedSource = sources[0];
                if (sources.Count > 1)
                {
                    System.Console.WriteLine(ru ? "\nДоступные листы / таблицы источника:" : "\nAvailable source sheets / tables:");
                    for (int i = 0; i < sources.Count; i++)
                        System.Console.WriteLine($"  [{i + 1}] {sources[i].TrimEnd('$')}");

                    System.Console.Write(ru ? "Выберите номер источника: " : "Select source number: ");
                    if (int.TryParse(System.Console.ReadLine(), out int sIdx) && sIdx >= 1 && sIdx <= sources.Count)
                        selectedSource = sources[sIdx - 1];
                }

                // ШАГ 3. Сопоставление столбцов (ID исключен, формируется в БД автоматически)
                var sourceCols = _excelImporter.GetSourceColumns(filePath, selectedSource);
                var dbCols = _excelImporter.GetEditableTargetColumns(targetTable);

                System.Console.WriteLine(ru
                    ? "\n[Шаг 3/4] Столбцы в исходном файле:"
                    : "\n[Step 3/4] Columns in source file:");
                for (int i = 0; i < sourceCols.Count; i++)
                    System.Console.WriteLine($"  [{i + 1}] {sourceCols[i]}");

                System.Console.WriteLine(ru
                    ? "\nУкажите номер столбца источника для каждого поля таблицы (ID присвоится автоматически; 0 или Enter — пропустить):"
                    : "\nEnter source column number for each DB field (ID is auto-generated; 0 or Enter — skip):");

                var mapping = new Dictionary<string, string>();
                foreach (var dbCol in dbCols)
                {
                    string colTitle = DatabaseInspectorService.GetColumnTitle(dbCol.Name, ru);
                    System.Console.Write($"  {colTitle} ({dbCol.Name}) <- №: ");
                    string colInput = System.Console.ReadLine()?.Trim();

                    if (int.TryParse(colInput, out int srcIdx) && srcIdx >= 1 && srcIdx <= sourceCols.Count)
                        mapping[dbCol.Name] = sourceCols[srcIdx - 1];
                }

                if (mapping.Count == 0)
                {
                    System.Console.WriteLine(ru ? "\nНи один столбец не выбран. Импорт отменён." : "\nNo columns mapped. Cancelled.");
                    System.Console.ReadKey(true);
                    return;
                }

                // Выбор ключевого поля для проверки дубликатов
                string uniqueKeyCol = null;
                var mappedKeys = mapping.Keys.ToList();
                if (mappedKeys.Count > 1)
                {
                    System.Console.WriteLine(ru
                        ? "\nВыберите поле для проверки дубликатов (0 или Enter — проверять совпадение всей строки):"
                        : "\nSelect key field to check duplicates (0 or Enter — check full row match):");

                    for (int i = 0; i < mappedKeys.Count; i++)
                    {
                        string title = DatabaseInspectorService.GetColumnTitle(mappedKeys[i], ru);
                        System.Console.WriteLine($"  [{i + 1}] {title} ({mappedKeys[i]})");
                    }

                    System.Console.Write(ru ? "Номер ключевого поля: " : "Key field number: ");
                    if (int.TryParse(System.Console.ReadLine(), out int keyIdx) && keyIdx >= 1 && keyIdx <= mappedKeys.Count)
                        uniqueKeyCol = mappedKeys[keyIdx - 1];
                }

                // ШАГ 4. Подтверждение и перенос строк
                System.Console.WriteLine(ru
                    ? $"\n[Шаг 4/4] Готово к переносу в таблицу '{targetTable}' (полей: {mapping.Count})."
                    : $"\n[Step 4/4] Ready to import into '{targetTable}' (fields: {mapping.Count}).");
                System.Console.Write(ru ? "Начать импорт? (Y — да / N — отмена): " : "Start import? (Y / N): ");

                string confirm = System.Console.ReadLine()?.Trim();
                if (!string.Equals(confirm, "Y", StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(confirm, "Н", StringComparison.OrdinalIgnoreCase))
                    return;

                var summary = _excelImporter.ImportRows(filePath, selectedSource, targetTable, mapping, uniqueKeyCol);
                System.Console.WriteLine(ru
                    ? $"\n[ГОТОВО] Добавлено новых строк: {summary.ImportedCount} | Пропущено дубликатов: {summary.SkippedDuplicatesCount}."
                    : $"\n[DONE] New rows imported: {summary.ImportedCount} | Duplicates skipped: {summary.SkippedDuplicatesCount}.");
            }
            catch (Exception ex)
            {
                System.Console.WriteLine($"\n[ОШИБКА ИМПОРТА]: {ex.Message}");
            }

            System.Console.WriteLine(ru ? "Нажмите любую клавишу для возврата в меню..." : "Press any key to return...");
            System.Console.ReadKey(true);
        }
    }
}
