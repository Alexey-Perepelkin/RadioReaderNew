using System;
using ReaderRadio.Data;
using ReaderRadio.Devices;
using ReaderRadio.Services;
using ReaderRadio.UI.Console;
using ReaderRadio.UI.Console.Interfaces;

namespace ReaderRadio
{
    internal class Program
    {
        static void Main(string[] args)
        {
            // 1. Загружаем настройки и локализацию (Language: "ru" или "en")
            var settings = new SettingsService();
            var loc = new LocalizationService(settings);
            Console.Title = loc.T("AppTitle");

            // 2. Инициализируем базу данных и сервисы
            string dbPath = settings.Get("DatabasePath", "Data\\ReaderRadio.sqlite");
            var dbContext = new DatabaseContext(dbPath);
            dbContext.Initialize();

            var readers = RadioReaderRegistry.DiscoverAll();
            var readService = new RadioReadAndSaveService(dbContext, readers);
            var dbInspector = new DatabaseInspectorService($"Data Source={dbPath};Version=3;");

            // 3. Регистрируем модули с единым сервисом локализации
            var modules = new IConsoleMenuModule[]
            {
                new RadioPortWorkflow(readService, readers, loc),
                new DatabaseConsoleWorkflow(dbInspector, loc)
            };

            // 4. Запускаем главное меню
            var mainMenu = new MainConsoleMenu(modules, loc);
            mainMenu.Run();
        }
    }
}
