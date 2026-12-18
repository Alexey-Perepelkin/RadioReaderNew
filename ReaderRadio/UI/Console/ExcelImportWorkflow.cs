using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ReaderRadio.Services;
using ReaderRadio.UI.Console.Interfaces;

namespace ReaderRadio.UI.Console
{
    /// <summary>
    /// Пункт меню: пошаговый импорт данных из Excel и Access в таблицы SQLite.
    /// </summary>
    public class ExcelImportWorkflow : IConsoleMenuModule
    {
        private readonly DatabaseInspectorService _dbInspector;
        private readonly ExcelImportService _importer;
        private readonly LocalizationService _loc;

        public char HotKey => '3';
        public string Title => _loc.IsRussian ? "Импорт данных из Excel / Access в таблицу БД" : "Import data from Excel / Access to DB table";

        public ExcelImportWorkflow(DatabaseInspectorService dbInspector, ExcelImportService importer, LocalizationService loc)
        {
            _dbInspector = dbInspector ?? throw new ArgumentNullException(nameof(dbInspector));
            _importer = importer ?? throw new ArgumentNullException(nameof(importer));
            _loc = loc ?? throw new ArgumentNullException(nameof(loc));
        }

        public void Run()
        {
            bool ru = _loc.IsRussian;
            ConsoleUiHelper.PrintHeader(ru ? "ИМПОРТ ИЗ EXCEL / ACCESS В БАЗУ ДАННЫХ" : "EXCEL / ACCESS TO DB IMPORT");

            // 1. Выбор целевой таблицы
            var tables = _dbInspector.PrintAllTablesList(ru);
            int tIdx = ConsoleUiHelper.ReadInt(ru ? "\n[1/4] Номер целевой таблицы (0 — отмена): " : "\n[1/4] Target table number (0 — cancel): ");
            if (tIdx < 1 || tIdx > tables.Count) return;
            string targetTable = tables[tIdx - 1].Name;

            // 2. Выбор файла и листа
            System.Console.Write(ru ? "\n[2/4] Путь к файлу (.xlsx, .xlsm, .xlsb, .xls, .accdb, .mdb): " : "\n[2/4] File path: ");
            string filePath = System.Console.ReadLine()?.Trim().Trim('"');
            if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath)) { ConsoleUiHelper.Pause(ru ? "Файл не найден." : "File not found.", ru); return; }

            try
            {
                string sourceName = SelectSourceSheet(filePath, ru);
                if (sourceName == null) return;

                // 3. Сопоставление столбцов
                var mapping = BuildColumnMapping(filePath, sourceName, targetTable, ru, out bool hasRefs);
                if (mapping.Count == 0) { ConsoleUiHelper.Pause(ru ? "Ни один столбец не выбран." : "No columns mapped.", ru); return; }

                bool autoCreateRefs = !hasRefs || ConsoleUiHelper.AskYesNo(ru
                    ? "\nАвтоматически добавлять новые записи в простые справочники? (Y/N): "
                    : "\nAuto-create missing entries in simple dictionaries? (Y/N): ", defaultYes: true);

                string uniqueCol = SelectUniqueColumn(mapping.Keys.ToList(), ru);

                // 4. Подтверждение и запуск
                if (!ConsoleUiHelper.AskYesNo(ru ? "\n[4/4] Начать импорт? (Y/N): " : "\n[4/4] Start import? (Y/N): ")) return;

                var res = _importer.ImportRows(filePath, sourceName, targetTable, mapping, uniqueCol, autoCreateRefs);
                System.Console.WriteLine(ru
                    ? $"\n[ГОТОВО] Добавлено: {res.ImportedCount} | Дублей: {res.SkippedDuplicatesCount} | Нет в справочниках: {res.SkippedMissingRefCount}."
                    : $"\n[DONE] Imported: {res.ImportedCount} | Duplicates: {res.SkippedDuplicatesCount} | Missing refs: {res.SkippedMissingRefCount}.");

                if (res.MissingReferences.Count > 0)
                {
                    System.Console.WriteLine(ru ? "\nНе найдены в справочниках:" : "\nMissing in dictionaries:");
                    foreach (var miss in res.MissingReferences.Take(10)) System.Console.WriteLine($"  - {miss}");
                }
            }
            catch (Exception ex) { System.Console.WriteLine($"\n[ОШИБКА]: {ex.Message}"); }

            ConsoleUiHelper.Pause(null, ru);
        }

        private string SelectSourceSheet(string filePath, bool ru)
        {
            var sources = _importer.GetSourceTablesOrSheets(filePath);
            if (sources.Count == 0) { ConsoleUiHelper.Pause(ru ? "Листы или таблицы не найдены." : "No sheets/tables found.", ru); return null; }
            if (sources.Count == 1) return sources[0];

            System.Console.WriteLine(ru ? "\nДоступные листы / таблицы:" : "\nAvailable sheets / tables:");
            for (int i = 0; i < sources.Count; i++) System.Console.WriteLine($"  [{i + 1}] {sources[i].TrimEnd('$')}");

            int idx = ConsoleUiHelper.ReadInt(ru ? "Выберите номер: " : "Select number: ");
            return idx >= 1 && idx <= sources.Count ? sources[idx - 1] : sources[0];
        }

        private Dictionary<string, string> BuildColumnMapping(string filePath, string sourceName, string targetTable, bool ru, out bool hasRefs)
        {
            var srcCols = _importer.GetSourceColumns(filePath, sourceName);
            var dbCols = _importer.GetEditableTargetColumns(targetTable);
            hasRefs = false;

            System.Console.WriteLine(ru ? "\n[3/4] Столбцы файла:" : "\n[3/4] File columns:");
            for (int i = 0; i < srcCols.Count; i++) System.Console.WriteLine($"  [{i + 1}] {srcCols[i]}");

            System.Console.WriteLine(ru ? "\nУкажите № столбца источника (Enter — пропустить):" : "\nEnter source column № (Enter — skip):");
            var map = new Dictionary<string, string>();
            foreach (var col in dbCols)
            {
                string title = DatabaseInspectorService.GetColumnTitle(col.Name, ru);
                string hint = !string.IsNullOrEmpty(col.ReferencedTable) ? $" [-> {col.ReferencedTable}]" : "";
                int idx = ConsoleUiHelper.ReadInt($"  {title}{(col.IsNotNull ? "*" : "")} ({col.Name}){hint} <- №: ");
                if (idx >= 1 && idx <= srcCols.Count)
                {
                    map[col.Name] = srcCols[idx - 1];
                    if (!string.IsNullOrEmpty(col.ReferencedTable)) hasRefs = true;
                }
            }
            return map;
        }

        private static string SelectUniqueColumn(List<string> cols, bool ru)
        {
            if (cols.Count <= 1) return null;
            System.Console.WriteLine(ru ? "\nПоле для проверки дублей (Enter — вся строка):" : "\nKey field for duplicates (Enter — full row):");
            for (int i = 0; i < cols.Count; i++)
                System.Console.WriteLine($"  [{i + 1}] {DatabaseInspectorService.GetColumnTitle(cols[i], ru)} ({cols[i]})");

            int idx = ConsoleUiHelper.ReadInt(ru ? "Номер поля: " : "Field number: ");
            return idx >= 1 && idx <= cols.Count ? cols[idx - 1] : null;
        }
    }
}
