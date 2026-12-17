using System;
using ReaderRadio.Services;
using ReaderRadio.UI.Console.Interfaces;

namespace ReaderRadio.UI.Console
{
    /// <summary>
    /// Модуль управления записями справочников (добавление, редактирование, удаление).
    /// </summary>
    public class DictionaryEditorWorkflow : IConsoleMenuModule
    {
        private readonly DatabaseInspectorService _inspector;
        private readonly DictionaryRepositoryService _repo;
        private readonly LocalizationService _loc;

        public char HotKey => '4';
        public string Title => _loc.IsRussian
            ? "Управление справочниками (добавление / изменение / удаление)"
            : "Manage dictionaries (add / edit / delete)";

        public DictionaryEditorWorkflow(DatabaseInspectorService inspector, DictionaryRepositoryService repo, LocalizationService loc)
        {
            _inspector = inspector ?? throw new ArgumentNullException(nameof(inspector));
            _repo = repo ?? throw new ArgumentNullException(nameof(repo));
            _loc = loc ?? throw new ArgumentNullException(nameof(loc));
        }

        public void Run()
        {
            bool ru = _loc.IsRussian;
            while (true)
            {
                System.Console.Clear();
                var tables = _inspector.PrintAllTablesList(ru);
                System.Console.Write(ru ? "\nВыберите номер справочника (0 — в главное меню): " : "\nSelect table number (0 — main menu): ");

                if (!int.TryParse(System.Console.ReadLine(), out int idx) || idx == 0) return;
                if (idx >= 1 && idx <= tables.Count) ManageTable(tables[idx - 1].Name, ru);
            }
        }

        private void ManageTable(string table, bool ru)
        {
            while (true)
            {
                System.Console.Clear();
                _inspector.PrintTableData(table, ru, limit: 30);

                System.Console.WriteLine(ru
                    ? "\nДействия: [1] Добавить запись | [2] Изменить по Id | [3] Удалить по Id | [0] Назад"
                    : "\nActions: [1] Add record | [2] Edit by Id | [3] Delete by Id | [0] Back");
                System.Console.Write(ru ? "Выберите действие: " : "Select action: ");

                string cmd = System.Console.ReadLine()?.Trim();
                if (cmd == "0" || string.IsNullOrEmpty(cmd)) return;

                try
                {
                    if (cmd == "1") HandleAdd(table, ru);
                    else if (cmd == "2") HandleEdit(table, ru);
                    else if (cmd == "3") HandleDelete(table, ru);
                }
                catch (Exception ex)
                {
                    Pause($"\n[ОШИБКА БД]: {ex.Message}", ru);
                }
            }
        }

        private void HandleAdd(string table, bool ru)
        {
            System.Console.WriteLine(ru ? "\n--- Новая запись (* — обязательно) ---" : "\n--- New record (* — required) ---");
            if (DictionaryConsoleHelper.ReadRecordFields(_repo, _repo.GetColumns(table), ru, null, out var values))
            {
                long id = _repo.Insert(table, values);
                Pause(ru ? $"[OK] Запись добавлена (Id = {id})." : $"[OK] Added (Id = {id}).", ru);
            }
            else Pause(string.Empty, ru);
        }

        private void HandleEdit(string table, bool ru)
        {
            System.Console.Write(ru ? "\nВведите Id записи для редактирования: " : "\nEnter record Id to edit: ");
            if (!long.TryParse(System.Console.ReadLine(), out long id)) return;

            var existing = _repo.GetRecordById(table, id);
            if (existing == null) { Pause(ru ? "Запись не найдена." : "Record not found.", ru); return; }

            System.Console.WriteLine(ru ? "--- Нажмите Enter, чтобы оставить старое значение ---" : "--- Press Enter to keep current value ---");
            if (DictionaryConsoleHelper.ReadRecordFields(_repo, _repo.GetColumns(table), ru, existing, out var updated))
            {
                _repo.Update(table, id, updated);
                Pause(ru ? "[OK] Запись обновлена." : "[OK] Record updated.", ru);
            }
        }

        private void HandleDelete(string table, bool ru)
        {
            System.Console.Write(ru ? "\nВведите Id записи для удаления: " : "\nEnter record Id to delete: ");
            if (!long.TryParse(System.Console.ReadLine(), out long id)) return;

            System.Console.Write(ru ? $"Удалить запись Id={id}? (Y/N): " : $"Delete record Id={id}? (Y/N): ");
            string ans = System.Console.ReadLine()?.Trim();
            if (!string.Equals(ans, "Y", StringComparison.OrdinalIgnoreCase) && !string.Equals(ans, "Н", StringComparison.OrdinalIgnoreCase)) return;

            bool deleted = _repo.Delete(table, id);
            Pause(deleted ? (ru ? "[OK] Запись удалена." : "[OK] Deleted.") : (ru ? "Запись не найдена." : "Not found."), ru);
        }

        private static void Pause(string msg, bool ru)
        {
            if (!string.IsNullOrEmpty(msg)) System.Console.WriteLine(msg);
            System.Console.WriteLine(ru ? "Нажмите любую клавишу..." : "Press any key...");
            System.Console.ReadKey(true);
        }
    }
}
