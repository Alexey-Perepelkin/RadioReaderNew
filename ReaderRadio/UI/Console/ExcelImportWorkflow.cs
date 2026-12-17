using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ReaderRadio.Services;
using ReaderRadio.UI.Console.Interfaces;

namespace ReaderRadio.UI.Console
{
    /// <summary>
    /// Компактный консольный мастер пошагового импорта из Excel и Access в SQLite.
    /// </summary>
    public class ExcelImportWorkflow : IConsoleMenuModule
    {
        private readonly DatabaseInspectorService _dbInspector;
        private readonly ExcelImportService _importer;
        private readonly LocalizationService _loc;

        public char HotKey => '3';
        public string Title => _loc.IsRussian
            ? "Импорт данных из Excel / Access в таблицу БД"
            : "Import data from Excel / Access to DB table";

        public ExcelImportWorkflow(DatabaseInspectorService dbInspector, ExcelImportService importer, LocalizationService loc)
        {
            _dbInspector = dbInspector ?? throw new ArgumentNullException(nameof(dbInspector));
            _importer = importer ?? throw new ArgumentNullException(nameof(importer));
            _loc = loc ?? throw new ArgumentNullException(nameof(loc));
        }

        public void Run()
        {
            bool ru = _loc.IsRussian;
            System.Console.Clear();
            System.Console.WriteLine(ru ? "=== ИМПОРТ ИЗ EXCEL / ACCESS В БАЗУ ДАННЫХ ===" : "=== EXCEL / ACCESS TO DB IMPORT ===");

            // 1. Выбираем целевую таблицу БД
            string targetTable = SelectTargetTable(ru);
            if (targetTable == null) return;

            // 2. Указываем файл и выбираем лист / таблицу источника
            System.Console.Write(ru ? "\n[2/4] Путь к файлу (.xlsx, .xlsm, .xlsb, .xls, .accdb, .mdb): " : "\n[2/4] File path: ");
            string filePath = System.Console.ReadLine()?.Trim().Trim('"');
            if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
            {
                Pause(ru ? "Файл не найден." : "File not found.", ru);
                return;
            }

            try
            {
                string sourceName = SelectSourceSheet(filePath, ru);
                if (sourceName == null) return;

                // 3. Сопоставляем столбцы (авто-Id скрыт, связи со справочниками подсвечиваются)
                var mapping = BuildColumnMapping(filePath, sourceName, targetTable, ru, out bool hasRefs);
                if (mapping.Count == 0)
                {
                    Pause(ru ? "Ни один столбец не выбран." : "No columns mapped.", ru);
                    return;
                }

                // Спрашиваем режим для пустых справочников и ключевое поле для поиска дублей
                bool autoCreateRefs = !hasRefs || AskYesNo(ru
                    ? "\nАвтоматически добавлять новые записи в простые справочники? (Y/N): "
                    : "\nAuto-create missing entries in simple dictionaries? (Y/N): ", defaultYes: true);

                string uniqueCol = SelectUniqueColumn(mapping.Keys.ToList(), ru);

                // 4. Подтверждение и перенос строк
                if (!AskYesNo(ru ? "\n[4/4] Начать импорт? (Y/N): " : "\n[4/4] Start import? (Y/N): ", defaultYes: false))
                    return;

                var res = _importer.ImportRows(filePath, sourceName, targetTable, mapping, uniqueCol, autoCreateRefs);

                System.Console.WriteLine(ru
                    ? $"\n[ГОТОВО] Добавлено: {res.ImportedCount} | Дублей пропущено: {res.SkippedDuplicatesCount} | Не найдено в справочниках: {res.SkippedMissingRefCount}."
                    : $"\n[DONE] Imported: {res.ImportedCount} | Duplicates skipped: {res.SkippedDuplicatesCount} | Missing refs: {res.SkippedMissingRefCount}.");

                if (res.MissingReferences.Count > 0)
                {
                    System.Console.WriteLine(ru ? "\nНе найдены в справочниках (заполните их сначала):" : "\nMissing in dictionaries:");
                    foreach (var miss in res.MissingReferences.Take(10))
                        System.Console.WriteLine($"  - {miss}");
                }
            }
            catch (Exception ex)
            {
                System.Console.WriteLine($"\n[ОШИБКА]: {ex.Message}");
            }

            Pause(string.Empty, ru);
        }

        // --- Вспомогательные методы шагов ---

        private string SelectTargetTable(bool ru)
        {
            var tables = _dbInspector.PrintAllTablesList(ru);
            System.Console.Write(ru ? "\n[1/4] Номер целевой таблицы (0 — отмена): " : "\n[1/4] Target table number (0 — cancel): ");
            return int.TryParse(System.Console.ReadLine(), out int idx) && idx >= 1 && idx <= tables.Count
                ? tables[idx - 1].Name : null;
        }

        private string SelectSourceSheet(string filePath, bool ru)
        {
            var sources = _importer.GetSourceTablesOrSheets(filePath);
            if (sources.Count == 0) { Pause(ru ? "Листы или таблицы не найдены." : "No sheets/tables found.", ru); return null; }
            if (sources.Count == 1) return sources[0];

            System.Console.WriteLine(ru ? "\nДоступные листы / таблицы:" : "\nAvailable sheets / tables:");
            for (int i = 0; i < sources.Count; i++)
                System.Console.WriteLine($"  [{i + 1}] {sources[i].TrimEnd('$')}");

            System.Console.Write(ru ? "Выберите номер: " : "Select number: ");
            return int.TryParse(System.Console.ReadLine(), out int idx) && idx >= 1 && idx <= sources.Count
                ? sources[idx - 1] : sources[0];
        }

        private Dictionary<string, string> BuildColumnMapping(string filePath, string sourceName, string targetTable, bool ru, out bool hasRefs)
        {
            var srcCols = _importer.GetSourceColumns(filePath, sourceName);
            var dbCols = _importer.GetEditableTargetColumns(targetTable);
            hasRefs = false;

            System.Console.WriteLine(ru ? "\n[3/4] Столбцы файла:" : "\n[3/4] File columns:");
            for (int i = 0; i < srcCols.Count; i++)
                System.Console.WriteLine($"  [{i + 1}] {srcCols[i]}");

            System.Console.WriteLine(ru
                ? "\nУкажите № столбца источника (ID создастся автоматически; Enter — пропустить):"
                : "\nEnter source column № (ID is auto-generated; Enter — skip):");

            var map = new Dictionary<string, string>();
            foreach (var col in dbCols)
            {
                string title = DatabaseInspectorService.GetColumnTitle(col.Name, ru);
                string req = col.IsNotNull ? "*" : "";
                string refHint = !string.IsNullOrEmpty(col.ReferencedTable) ? $" [-> {col.ReferencedTable}]" : "";

                System.Console.Write($"  {title}{req} ({col.Name}){refHint} <- №: ");
                if (int.TryParse(System.Console.ReadLine(), out int idx) && idx >= 1 && idx <= srcCols.Count)
                {
                    map[col.Name] = srcCols[idx - 1];
                    if (!string.IsNullOrEmpty(col.ReferencedTable)) hasRefs = true;
                }
            }
            return map;
        }

        private static string SelectUniqueColumn(List<string> mappedCols, bool ru)
        {
            if (mappedCols.Count <= 1) return null;

            System.Console.WriteLine(ru
                ? "\nПоле для проверки дубликатов (Enter — проверять всю строку):"
                : "\nKey field for duplicate check (Enter — full row):");

            for (int i = 0; i < mappedCols.Count; i++)
                System.Console.WriteLine($"  [{i + 1}] {DatabaseInspectorService.GetColumnTitle(mappedCols[i], ru)} ({mappedCols[i]})");

            System.Console.Write(ru ? "Номер поля: " : "Field number: ");
            return int.TryParse(System.Console.ReadLine(), out int idx) && idx >= 1 && idx <= mappedCols.Count
                ? mappedCols[idx - 1] : null;
        }

        private static bool AskYesNo(string prompt, bool defaultYes)
        {
            System.Console.Write(prompt);
            string ans = System.Console.ReadLine()?.Trim();
            if (string.IsNullOrEmpty(ans)) return defaultYes;
            return ans.Equals("Y", StringComparison.OrdinalIgnoreCase) || ans.Equals("Н", StringComparison.OrdinalIgnoreCase);
        }

        private static void Pause(string msg, bool ru)
        {
            if (!string.IsNullOrEmpty(msg)) System.Console.WriteLine($"\n{msg}");
            System.Console.WriteLine(ru ? "Нажмите любую клавишу для возврата в меню..." : "Press any key to return...");
            System.Console.ReadKey(true);
        }
    }
}
