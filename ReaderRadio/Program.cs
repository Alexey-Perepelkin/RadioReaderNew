using System;
using System.Linq;
using System.Threading;
using ReaderRadio.Api;
using ReaderRadio.Data;
using ReaderRadio.Devices;
using ReaderRadio.Services;
using ReaderRadio.UI.Console;

namespace ReaderRadio
{
    /// <summary>
    /// Назначение: Главная точка входа консольного приложения ReaderRadio.
    /// Откуда берёт данные: Читает настройки из settings.json, аргументы командной строки (--api-only) и регистрирует драйверы из сборки.
    /// Куда передаёт данные: Инициализирует БД SQLite, запускает локальный HTTP API-сервер (5055) и консольное меню (или режим мониторинга для Excel).
    /// </summary>
    internal class Program
    {
        static void Main(string[] args)
        {
            System.IO.Directory.SetCurrentDirectory(AppDomain.CurrentDomain.BaseDirectory);

            ReaderRadio.Utils.ConsoleModeHelper.DisableQuickEdit();
            bool apiOnly = args != null && args.Any(a =>
                string.Equals(a, "--api-only", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(a, "-api", StringComparison.OrdinalIgnoreCase));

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

            // 4. Запускаем локальный HTTP API-сервер для надстройки Excel и главное меню (или режим только API)
            using (var apiServer = new ExcelApiServer(readers, readService, port: 5055))
            {
                apiServer.Start();

                if (apiOnly)
                {
                    Console.Title = $"{loc.T("AppTitle")} — Монитор считывания для Excel ({apiServer.BaseUrl})";
                    Console.WriteLine("=================================================================");
                    Console.WriteLine("  ReaderRadio: Режим считывания для Excel (без меню)");
                    Console.WriteLine($"  API сервер активен: {apiServer.BaseUrl}");
                    Console.WriteLine("  Ожидание команд от Excel... (закройте окно для выхода)");
                    Console.WriteLine("=================================================================\n");

                    using (var exitEvent = new ManualResetEvent(false))
                    {
                        Console.CancelKeyPress += (s, e) => { e.Cancel = true; exitEvent.Set(); };
                        exitEvent.WaitOne();
                    }
                    return;
                }

                // Штатный интерактивный режим с главным меню
                var dbInspector = new DatabaseInspectorService(connectionString);
                var excelImporter = new ExcelImportService(connectionString);
                var dictRepo = new DictionaryRepositoryService(connectionString);
                var registry = new ConsoleModuleRegistry(dbContext, readService, readers, dbInspector, excelImporter, dictRepo, loc);

                Console.Title = $"{loc.T("AppTitle")} | API Excel: {apiServer.BaseUrl}";
                var mainMenu = new MainConsoleMenu(registry, loc, apiServer.BaseUrl);
                mainMenu.Run();
            }
        }
    }
}
