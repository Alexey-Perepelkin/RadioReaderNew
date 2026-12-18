using System;
using ReaderRadio.Services;
using ReaderRadio.UI.Console.Interfaces;

namespace ReaderRadio.UI.Console
{
    /// <summary>
    /// Пункт меню: добавление, редактирование и удаление записей в справочниках БД.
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
                int idx = ConsoleUiHelper.ReadInt(ru ? "\nВыберите номер справочника (0 — в главное меню): " : "\nSelect table number (0 — main menu): ");
                if (idx <= 0) return;
                if (idx <= tables.Count) ManageTable(tables[idx - 1].Name, ru);
            }
        }

        private void ManageTable(string table, bool ru)
        {
            while (true)
            {
                System.Console.Clear();
                _inspector.PrintTableData(table, ru, limit: 30);
                System.Console.WriteLine(ru
                    ? "\nДействия: [1] Добавить | [2] Изменить по Id | [3] Удалить по Id | [0] Назад"
                    : "\nActions: [1] Add | [2] Edit by Id | [3] Delete by Id | [0] Back");
                System.Console.Write(ru ? "Выберите действие: " : "Select action: ");

                string cmd = System.Console.ReadLine()?.Trim();
                if (cmd == "0" || string.IsNullOrEmpty(cmd)) return;

                try
                {
                    if (cmd == "1") AddRecord(table, ru);
                    else if (cmd == "2") EditRecord(table, ru);
                    else if (cmd == "3") DeleteRecord(table, ru);
                }
                catch (Exception ex) { ConsoleUiHelper.Pause($"[ОШИБКА БД]: {ex.Message}", ru); }
            }
        }

        private void AddRecord(string table, bool ru)
        {
            System.Console.WriteLine(ru ? "\n--- Новая запись (* — обязательно) ---" : "\n--- New record (* — required) ---");
            if (ConsoleUiHelper.ReadRecordFields(_repo, _repo.GetColumns(table), ru, null, out var values))
            {
                long id = _repo.Insert(table, values);
                ConsoleUiHelper.Pause(ru ? $"[OK] Запись добавлена (Id = {id})." : $"[OK] Added (Id = {id}).", ru);
            }
            else ConsoleUiHelper.Pause(null, ru);
        }

        private void EditRecord(string table, bool ru)
        {
            System.Console.Write(ru ? "\nВведите Id записи: " : "\nEnter record Id: ");
            if (!long.TryParse(System.Console.ReadLine(), out long id)) return;

            var existing = _repo.GetRecordById(table, id);
            if (existing == null) { ConsoleUiHelper.Pause(ru ? "Запись не найдена." : "Record not found.", ru); return; }

            System.Console.WriteLine(ru ? "--- Enter — оставить старое значение ---" : "--- Enter — keep current value ---");
            if (ConsoleUiHelper.ReadRecordFields(_repo, _repo.GetColumns(table), ru, existing, out var updated))
            {
                _repo.Update(table, id, updated);
                ConsoleUiHelper.Pause(ru ? "[OK] Запись обновлена." : "[OK] Record updated.", ru);
            }
        }

        private void DeleteRecord(string table, bool ru)
        {
            System.Console.Write(ru ? "\nВведите Id для удаления: " : "\nEnter Id to delete: ");
            if (!long.TryParse(System.Console.ReadLine(), out long id)) return;

            if (!ConsoleUiHelper.AskYesNo(ru ? $"Удалить запись Id={id}? (Y/N): " : $"Delete record Id={id}? (Y/N): ")) return;
            bool deleted = _repo.Delete(table, id);
            ConsoleUiHelper.Pause(deleted ? (ru ? "[OK] Запись удалена." : "[OK] Deleted.") : (ru ? "Запись не найдена." : "Not found."), ru);
        }
    }
}
