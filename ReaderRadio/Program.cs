using System;
using ReaderRadio.Data;
using ReaderRadio.Devices;
using ReaderRadio.Services;
using ReaderRadio.Utils;

namespace ReaderRadio
{
    internal class Program
    {
        static void Main(string[] args)
        {
            Console.Title = "ReaderRadio — Учет и чтение радиостанций";

            // 1. Загружаем настройки и инициализируем базу данных SQLite
            var settings = new SettingsService();
            string dbPath = settings.Get("DatabasePath", "Data\\readerradio.db");

            var dbContext = new DatabaseContext(dbPath);
            dbContext.Initialize();

            // 2. Автоматически загружаем все драйверы радиостанций из сборки
            var readers = RadioReaderRegistry.DiscoverAll();
            var readService = new RadioReadAndSaveService(dbContext, readers);

            // 3. Запускаем интерактивный цикл (метод называется RunInteractiveLoop)
            ConsoleRadioWorkflow.RunInteractiveLoop(readService, readers);
        }
    }
}
