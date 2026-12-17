using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using ReaderRadio.Data;
using ReaderRadio.Devices;
using ReaderRadio.Devices.Mototrbo;
using ReaderRadio.Models;
using ReaderRadio.Services;

namespace ReaderRadio
{
    internal class Program
    {
        private static void Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            Console.InputEncoding = Encoding.UTF8;

            Console.WriteLine("=== Проверка чтения MOTOTRBO (XNL / USB-IP) ===");
            Console.WriteLine($"Архитектура процесса: {(Environment.Is64BitProcess ? "x64 (ОШИБКА: нужен x86!)" : "x86 (OK)")}");

            // 1. Инициализируем базу данных SQLite рядом с исполняемым файлом
            string dbPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "radios.db");
            var dbContext = new DatabaseContext(dbPath);
            dbContext.Initialize();

            // 2. Регистрируем только драйвер MOTOTRBO для чистого теста
            var readers = new List<IRadioReader>
            {
                new MototrboReader()
            };

            var readService = new RadioReadAndSaveService(dbContext, readers);

            // 3. Автоматически проверяем, подключена ли станция MOTOTRBO по USB (сеть 192.168.10.x)
            string detectedIp = MototrboReader.FindConnectedRadioIp();
            if (!string.IsNullOrEmpty(detectedIp))
            {
                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine($"Обнаружен USB-IP интерфейс радиостанции MOTOTRBO: {detectedIp}");
                Console.ResetColor();
            }
            else
            {
                Console.ForegroundColor = ConsoleColor.Yellow;
                Console.WriteLine("RNDIS-интерфейс 192.168.10.x не найден. Будет использован IP по умолчанию: 192.168.10.1");
                Console.ResetColor();
                detectedIp = "192.168.10.1";
            }

            Console.Write($"Введите IP радиостанции [Enter = {detectedIp}]: ");
            string inputIp = Console.ReadLine()?.Trim();
            string targetIp = string.IsNullOrWhiteSpace(inputIp) ? detectedIp : inputIp;

            Console.WriteLine($"\nЗапуск чтения MOTOTRBO по адресу {targetIp}...");

            // 4. Запускаем чтение и сохранение в SQLite
            ReadRadioResult result = readService.ReadAndSaveByIp(targetIp);

            // 5. Выводим результат в консоль
            Console.WriteLine();
            if (result.IsSuccess)
            {
                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine("УСПЕШНО СЧИТАНО!");
                Console.ResetColor();
                Console.WriteLine($"Модель:          {result.ModelName}");
                Console.WriteLine($"Серийный номер:  {result.SerialNumber}");
                Console.WriteLine($"Найдено каналов: {result.Channels?.Count ?? 0}");

                if (result.Channels != null && result.Channels.Count > 0)
                {
                    Console.WriteLine("\nСписок каналов:");
                    Console.WriteLine("№   | Название         | RX (МГц)   | TX (МГц)");
                    Console.WriteLine("----+------------------+------------+------------");
                    foreach (var ch in result.Channels)
                    {
                        Console.WriteLine($"{ch.ChannelNumber,-3} | {ch.ChannelName,-16} | {ch.RxFrequency,10:0.0000} | {ch.TxFrequency,10:0.0000}");
                    }
                }
            }
            else
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"ОШИБКА ЧТЕНИЯ: {result.ErrorMessage}");
                Console.ResetColor();
            }

            Console.WriteLine("\nНажмите любую клавишу для выхода...");
            Console.ReadKey();
        }
    }
}
