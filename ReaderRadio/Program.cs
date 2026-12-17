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
            // 1. Загружаем настройки из settings.json и инициализируем локализацию (Language: "ru" или "en")
            var settings = new SettingsService();
            var loc = new LocalizationService(settings);
            Console.Title = loc.T("AppTitle");

            // 2. Инициализируем базу данных SQLite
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

            // 4. Регистрируем все 4 независимых модуля консольного меню
            var modules = new IConsoleMenuModule[]
            {
                new RadioPortWorkflow(readService, readers, loc),           // [1] Считывание раций и запись серийников
                new DatabaseConsoleWorkflow(dbInspector, loc),              // [2] Просмотр всех 15 таблиц и справочников БД
                new ExcelImportWorkflow(dbInspector, excelImporter, loc),   // [3] Импорт из Excel (.xlsx/.xlsm/.xlsb/.xls) и Access
                new DictionaryEditorWorkflow(dbInspector, dictRepo, loc)    // [4] Добавление / изменение / удаление в справочниках
            };

            // 5. Запускаем главное меню-диспетчер
            var mainMenu = new MainConsoleMenu(modules, loc);
            mainMenu.Run();
        }
    }
}
