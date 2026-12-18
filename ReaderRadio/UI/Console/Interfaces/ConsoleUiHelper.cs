using System;
using System.Collections.Generic;
using ReaderRadio.Services;

namespace ReaderRadio.UI.Console
{
    /// <summary>
    /// Общие вспомогательные методы ввода/вывода для всех консольных модулей и редактора справочников.
    /// </summary>
    internal static class ConsoleUiHelper
    {
        public static void PrintHeader(string title)
        {
            System.Console.Clear();
            System.Console.WriteLine("============================================================");
            System.Console.WriteLine($"        {title}");
            System.Console.WriteLine("============================================================");
        }

        public static void Pause(string msg = null, bool ru = true)
        {
            if (!string.IsNullOrEmpty(msg)) System.Console.WriteLine($"\n{msg}");
            System.Console.WriteLine(ru ? "Нажмите любую клавишу..." : "Press any key...");
            System.Console.ReadKey(true);
        }

        public static bool AskYesNo(string prompt, bool defaultYes = false)
        {
            System.Console.Write(prompt);
            string ans = System.Console.ReadLine()?.Trim();
            if (string.IsNullOrEmpty(ans)) return defaultYes;
            return ans.Equals("Y", StringComparison.OrdinalIgnoreCase) || ans.Equals("Н", StringComparison.OrdinalIgnoreCase);
        }

        public static int ReadInt(string prompt)
        {
            System.Console.Write(prompt);
            return int.TryParse(System.Console.ReadLine(), out int val) ? val : -1;
        }

        /// <summary>
        /// Пошагово считывает значения всех редактируемых столбцов записи справочника.
        /// </summary>
        public static bool ReadRecordFields(DictionaryRepositoryService repo, List<TargetColumnInfo> cols, bool ru,
            Dictionary<string, object> currentValues, out Dictionary<string, object> result)
        {
            result = new Dictionary<string, object>();
            foreach (var col in cols)
            {
                object oldVal = currentValues != null && currentValues.TryGetValue(col.Name, out var v) ? v : null;
                if (!ReadSingleField(repo, col, ru, currentValues != null, oldVal, out object newVal)) return false;
                result[col.Name] = newVal;
            }
            return true;
        }

        private static bool ReadSingleField(DictionaryRepositoryService repo, TargetColumnInfo col, bool ru, bool isEdit, object oldVal, out object value)
        {
            value = DBNull.Value;
            string title = DatabaseInspectorService.GetColumnTitle(col.Name, ru);
            string req = col.IsNotNull ? "*" : "";
            string hint = isEdit ? $" [{(ru ? "текущее" : "current")}: {oldVal ?? "NULL"}]" : "";

            // 1. Внешний ключ (выбор из связанного справочника)
            if (!string.IsNullOrEmpty(col.ReferencedTable))
            {
                var items = repo.GetLookupItems(col.ReferencedTable);
                string refTitle = DatabaseInspectorService.GetTableTitle(col.ReferencedTable, ru);
                if (items.Count == 0 && col.IsNotNull)
                {
                    System.Console.WriteLine(ru ? $"[!] Справочник '{refTitle}' пуст! Сначала заполните его." : $"[!] '{refTitle}' is empty!");
                    return false;
                }

                System.Console.WriteLine($"  {title}{req} [{refTitle}]{hint}:");
                for (int i = 0; i < items.Count; i++)
                    System.Console.WriteLine($"    [{i + 1}] {items[i].Label} (Id={items[i].Id})");

                while (true)
                {
                    System.Console.Write(isEdit
                        ? (ru ? "  Новый номер (Enter — оставить): " : "  New number (Enter — keep): ")
                        : (ru ? "  Введите номер (Enter — пропустить): " : "  Enter number (Enter — skip): "));

                    string raw = System.Console.ReadLine()?.Trim();
                    if (string.IsNullOrEmpty(raw))
                    {
                        if (isEdit) { value = oldVal ?? DBNull.Value; return true; }
                        if (!col.IsNotNull) return true;
                    }
                    else if (int.TryParse(raw, out int num) && num >= 1 && num <= items.Count)
                    {
                        value = items[num - 1].Id;
                        return true;
                    }
                    System.Console.WriteLine(ru ? "  Неверный выбор." : "  Invalid choice.");
                }
            }

            // 2. Обычное текстовое или числовое поле
            while (true)
            {
                System.Console.Write($"  {title}{req} ({col.Name}){hint}: ");
                string input = System.Console.ReadLine();

                if (string.IsNullOrEmpty(input) && isEdit) { value = oldVal ?? DBNull.Value; return true; }
                if (col.IsNotNull && string.IsNullOrWhiteSpace(input))
                {
                    System.Console.WriteLine(ru ? "  Поле обязательно!" : "  Required field!");
                    continue;
                }

                value = DictionaryRepositoryService.ParseValue(input, col.Type);
                return true;
            }
        }
    }
}
