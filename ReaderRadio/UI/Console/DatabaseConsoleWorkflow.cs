using System;
using ReaderRadio.Services;
using ReaderRadio.UI.Console.Interfaces;

namespace ReaderRadio.UI.Console
{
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
                System.Console.Write($"\n{_loc.T("EnterTableNum")}");

                string input = System.Console.ReadLine()?.Trim();
                if (string.IsNullOrEmpty(input) || input == "0")
                    return;

                if (int.TryParse(input, out int idx) && idx >= 1 && idx <= tables.Count)
                {
                    System.Console.Clear();
                    _dbInspector.PrintTableData(tables[idx - 1].Name, _loc.IsRussian);
                    System.Console.WriteLine($"\n{_loc.T("PressAnyKeyBack")}");
                    System.Console.ReadKey(true);
                }
            }
        }
    }
}
