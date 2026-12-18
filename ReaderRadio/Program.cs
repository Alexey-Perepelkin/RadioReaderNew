using System;
using ReaderRadio.Api;
using ReaderRadio.Data;
using ReaderRadio.Devices;
using ReaderRadio.Services;
using ReaderRadio.UI.Console;

namespace ReaderRadio
{
    internal class Program
    {
        static void Main(string[] args)
        {
            ReaderRadio.Utils.ConsoleModeHelper.DisableQuickEdit();
            // 1. Загружаем настройки из settings.json и инициализируем локализацию (Language: "ru" или "en")
            var settings = new SettingsService();
            var loc = new LocalizationService(settings);
            Console.Title = loc.T("AppTitle");

            // 2. Инициализируем базу данных SQLite (создаём таблицы и индексы при первом запуске)
            string dbPath = settings.Get("DatabasePath", "Data\\ReaderRadio.sqlite");
            var dbContext = new DatabaseContext(dbPath);
            dbContext.Initialize();

            // 3. Инициализируем драйверы радиостанций и сервисы приложения
            string connectionString = $"Data Source={dbPath};Version=3;";
            var readers = RadioReaderRegistry.DiscoverAll();

            var readService = new RadioReadAndSaveService(dbContext, readers);
            var dbInspector = new DatabaseInspectorService(connectionString);
            var excelImporter = new ExcelImportService(connectionString);
            var dictRepo = new DictionaryRepositoryService(connectionString);

            // 4. Библиотека автоматически находит все классы пунктов меню, реализующие IConsoleMenuModule
            var registry = new ConsoleModuleRegistry(dbContext, readService, readers, dbInspector, excelImporter, dictRepo, loc);

            // 5. Запускаем локальный HTTP API-сервер для надстройки Excel и главное меню
            using (var apiServer = new ExcelApiServer(readers, readService, port: 5055))
            {
                apiServer.Start();
                Console.Title = $"{loc.T("AppTitle")} | API Excel: {apiServer.BaseUrl}";

                var mainMenu = new MainConsoleMenu(registry, loc, apiServer.BaseUrl);
                mainMenu.Run();
            }
        }
    }
}
