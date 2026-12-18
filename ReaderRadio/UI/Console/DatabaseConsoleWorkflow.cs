using System;
using ReaderRadio.Services;
using ReaderRadio.UI.Console.Interfaces;

namespace ReaderRadio.UI.Console
{
    /// <summary>
    /// Пункт меню: просмотр всех таблиц и справочников базы данных SQLite.
    /// </summary>
    public class DatabaseConsoleWorkflow : IConsoleMenuModule
    {
        private readonly DatabaseInspectorService _dbInspector;
        private readonly LocalizationService _loc;

        public char HotKey => '2';
        public string Title => _loc.T("DbModuleTitle");

        public DatabaseConsoleWorkflow(DatabaseInspectorService dbInspector, LocalizationService loc)
        {
            _dbInspector = dbInspector ?? throw new ArgumentNullException(nameof(dbInspector));
            _loc = loc ?? throw new ArgumentNullException(nameof(loc));
        }

        public void Run()
        {
            while (true)
            {
                System.Console.Clear();
                var tables = _dbInspector.PrintAllTablesList(_loc.IsRussian);
                System.Console.WriteLine($"\n[0] {_loc.T("BackToMain")}");

                int idx = ConsoleUiHelper.ReadInt($"\n{_loc.T("EnterTableNum")}");
                if (idx <= 0) return;

                if (idx <= tables.Count)
                {
                    System.Console.Clear();
                    _dbInspector.PrintTableData(tables[idx - 1].Name, _loc.IsRussian);
                    ConsoleUiHelper.Pause(_loc.T("PressAnyKeyBack"), _loc.IsRussian);
                }
            }
        }
    }
}
