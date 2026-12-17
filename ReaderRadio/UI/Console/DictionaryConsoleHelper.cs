using System;
using System.Collections.Generic;
using ReaderRadio.Services;

namespace ReaderRadio.UI.Console
{
    /// <summary>
    /// Вспомогательный класс для ввода и редактирования значений полей справочника в консоли.
    /// </summary>
    internal static class DictionaryConsoleHelper
    {
        public static bool ReadRecordFields(
            DictionaryRepositoryService repo,
            List<TargetColumnInfo> cols,
            bool ru,
            Dictionary<string, object> currentValues,
            out Dictionary<string, object> result)
        {
            result = new Dictionary<string, object>();
            bool isEdit = currentValues != null;

            foreach (var col in cols)
            {
                object oldVal = isEdit && currentValues.TryGetValue(col.Name, out var v) ? v : null;
                if (!ReadSingleField(repo, col, ru, isEdit, oldVal, out object newVal))
                    return false;

                result[col.Name] = newVal;
            }
            return true;
        }

        private static bool ReadSingleField(DictionaryRepositoryService repo, TargetColumnInfo col, bool ru, bool isEdit, object oldVal, out object value)
        {
            value = DBNull.Value;
            string title = DatabaseInspectorService.GetColumnTitle(col.Name, ru);
            string req = col.IsNotNull ? "*" : "";
            string oldHint = isEdit ? $" [{(ru ? "текущее" : "current")}: {oldVal ?? "NULL"}]" : "";

            // 1. Поле с внешним ключом (выбор из связанного справочника)
            if (!string.IsNullOrEmpty(col.ReferencedTable))
            {
                var items = repo.GetLookupItems(col.ReferencedTable);
                string refTitle = DatabaseInspectorService.GetTableTitle(col.ReferencedTable, ru);

                if (items.Count == 0 && col.IsNotNull)
                {
                    System.Console.WriteLine(ru ? $"[!] Справочник '{refTitle}' пуст! Сначала заполните его." : $"[!] '{refTitle}' is empty!");
                    return false;
                }

                System.Console.WriteLine($"  {title}{req} [{refTitle}]{oldHint}:");
                for (int i = 0; i < items.Count; i++)
                    System.Console.WriteLine($"    [{i + 1}] {items[i].Label} (Id={items[i].Id})");

                while (true)
                {
                    System.Console.Write(isEdit
                        ? (ru ? "  Новый номер (Enter — оставить без изменений): " : "  New number (Enter — keep): ")
                        : (ru ? "  Введите номер (Enter — пропустить, если не обяз.): " : "  Enter number (Enter — skip): "));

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
                System.Console.Write($"  {title}{req} ({col.Name}){oldHint}: ");
                string input = System.Console.ReadLine();

                if (string.IsNullOrEmpty(input) && isEdit)
                {
                    value = oldVal ?? DBNull.Value;
                    return true;
                }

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
