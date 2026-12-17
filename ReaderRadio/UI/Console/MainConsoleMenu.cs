using System;
using System.Collections.Generic;
using System.Linq;
using ReaderRadio.Services;
using ReaderRadio.UI.Console.Interfaces;

namespace ReaderRadio.UI.Console
{
    public class MainConsoleMenu
    {
        private readonly List<IConsoleMenuModule> _modules;
        private readonly LocalizationService _loc;

        public MainConsoleMenu(IEnumerable<IConsoleMenuModule> modules, LocalizationService loc)
        {
            _modules = modules?.ToList() ?? new List<IConsoleMenuModule>();
            _loc = loc ?? throw new ArgumentNullException(nameof(loc));
        }

        public void Run()
        {
            while (true)
            {
                System.Console.Clear();
                System.Console.WriteLine("============================================================");
                System.Console.WriteLine($"        {_loc.T("MainMenuHeader")}");
                System.Console.WriteLine("============================================================");
                System.Console.WriteLine($"\n{_loc.T("SelectMode")}");

                foreach (var module in _modules)
                    System.Console.WriteLine($"  [{module.HotKey}] {module.Title}");

                System.Console.WriteLine($"  [0] {_loc.T("ExitApp")}");

                while (true)
                {
                    var key = System.Console.ReadKey(intercept: true);
                    if (key.KeyChar == '0' || key.Key == ConsoleKey.Escape)
                        return;

                    char pressed = char.ToUpperInvariant(key.KeyChar);
                    var selected = _modules.FirstOrDefault(m => char.ToUpperInvariant(m.HotKey) == pressed);

                    if (selected != null)
                    {
                        selected.Run();
                        break;
                    }
                }
            }
        }
    }
}
