using System;
using System.Threading;
using System.Threading.Tasks;
using ReaderRadio.Api;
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

            // 5. Запускаем локальный API-сервер для надстройки Excel и главное меню-диспетчер
            using (var apiServer = new ExcelApiServer(readers, readService, port: 5055))
            using (var bannerCts = new CancellationTokenSource())
            {
                apiServer.Start();
                Console.Title = $"{loc.T("AppTitle")} | API Excel: {apiServer.BaseUrl}";

                // Фоново закрепляем строку статуса API в самой верхней строке консоли (строка 0),
                // чтобы она оставалась видимой даже после Console.Clear() в меню
                StartApiStatusBanner(apiServer.BaseUrl, bannerCts.Token);

                var mainMenu = new MainConsoleMenu(modules, loc);
                mainMenu.Run();

                bannerCts.Cancel();
            }
        }

        /// <summary>
        /// Отрисовывает и поддерживает строку состояния API в верхней строке окна консоли.
        /// </summary>
        private static void StartApiStatusBanner(string apiUrl, CancellationToken token)
        {
            Task.Run(async () =>
            {
                string lastTopLine = string.Empty;
                while (!token.IsCancellationRequested)
                {
                    try
                    {
                        // Если меню очистило экран и курсор ушёл вниз — рисуем статус в строке (0, 0)
                        if (Console.CursorTop > 1)
                        {
                            int savedLeft = Console.CursorLeft;
                            int savedTop = Console.CursorTop;
                            var savedColor = Console.ForegroundColor;

                            Console.SetCursorPosition(0, 0);
                            Console.ForegroundColor = ConsoleColor.Green;
                            string banner = $"[API Excel]: {apiUrl} (АКТИВЕН)";
                            Console.Write(banner.PadRight(Console.WindowWidth - 1));

                            Console.ForegroundColor = savedColor;
                            Console.SetCursorPosition(savedLeft, savedTop);
                            lastTopLine = banner;
                        }
                    }
                    catch
                    {
                        // Игнорируем ошибки при изменении размера окна консоли
                    }

                    await Task.Delay(300, token);
                }
            }, token);
        }
    }
}
