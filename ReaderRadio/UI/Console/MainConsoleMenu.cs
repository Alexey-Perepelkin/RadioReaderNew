using System;
using System.Linq;
using ReaderRadio.Services;

namespace ReaderRadio.UI.Console
{
    /// <summary>
    /// Главный экран консольного интерфейса: выводит все пункты из библиотеки ConsoleModuleRegistry.
    /// </summary>
    public class MainConsoleMenu
    {
        private readonly ConsoleModuleRegistry _registry;
        private readonly LocalizationService _loc;
        private readonly string _apiUrl;

        public MainConsoleMenu(ConsoleModuleRegistry registry, LocalizationService loc, string apiUrl = null)
        {
            _registry = registry ?? throw new ArgumentNullException(nameof(registry));
            _loc = loc ?? throw new ArgumentNullException(nameof(loc));
            _apiUrl = apiUrl;
        }

        public void Run()
        {
            while (true)
            {
                ConsoleUiHelper.PrintHeader(_loc.T("MainMenuHeader"));
                if (!string.IsNullOrEmpty(_apiUrl))
                {
                    System.Console.ForegroundColor = ConsoleColor.Green;
                    System.Console.WriteLine($"  [API Excel]: {_apiUrl} (АКТИВЕН)");
                    System.Console.ResetColor();
                }

                System.Console.WriteLine($"\n{_loc.T("SelectMode")}");
                foreach (var mod in _registry.Modules)
                    System.Console.WriteLine($"  [{mod.HotKey}] {mod.Title}");
                System.Console.WriteLine($"  [0] {_loc.T("ExitApp")}");

                while (true)
                {
                    var key = System.Console.ReadKey(intercept: true);
                    if (key.KeyChar == '0' || key.Key == ConsoleKey.Escape) return;

                    char pressed = char.ToUpperInvariant(key.KeyChar);
                    var selected = _registry.Modules.FirstOrDefault(m => char.ToUpperInvariant(m.HotKey) == pressed);
                    if (selected != null) { selected.Run(); break; }
                }
            }
        }
    }
}
