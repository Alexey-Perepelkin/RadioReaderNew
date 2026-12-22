// Назначение: Точка входа автономного HTTP API-сервера ReaderRadio для работы с Excel без базы данных и меню.
// Откуда берёт данные: Драйверы радиостанций через RadioReaderRegistry и входящие HTTP-запросы Excel.
// Куда передаёт данные: Отдаёт данные в ExcelApiServer и выводит журнал действий в консоль.

using System;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using ReaderRadio.Api;
using ReaderRadio.Devices;

namespace ReaderRadio
{
    class Program
    {
        [DllImport("kernel32.dll", SetLastError = true)]
        static extern IntPtr GetStdHandle(int nStdHandle);

        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool GetConsoleMode(IntPtr hConsoleHandle, out uint lpMode);

        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool SetConsoleMode(IntPtr hConsoleHandle, uint dwMode);

        static void DisableQuickEdit()
        {
            try
            {
                IntPtr consoleHandle = GetStdHandle(-10);
                if (GetConsoleMode(consoleHandle, out uint consoleMode))
                {
                    consoleMode &= ~0x0040u;
                    consoleMode |= 0x0080u;
                    SetConsoleMode(consoleHandle, consoleMode);
                }
            }
            catch { }
        }

        static void Main(string[] args)
        {
            DisableQuickEdit();
            Console.OutputEncoding = Encoding.UTF8;
            Console.InputEncoding = Encoding.UTF8;
            Console.Title = "ReaderRadio API Server (Excel)";

            var readers = RadioReaderRegistry.DiscoverAll();
            int apiPort = 5055;

            Console.WriteLine("==========================================");
            Console.WriteLine("   ReaderRadio API Server (без БД)        ");
            Console.WriteLine("==========================================");
            Console.WriteLine($"Загружено драйверов устройств: {readers.Count}");
            Console.WriteLine($"Адрес API: http://localhost:{apiPort}/api/");
            Console.WriteLine("Ожидание запросов от Excel... (Ctrl+C для выхода)\n");

            using (var apiServer = new ExcelApiServer(readers, apiPort))
            {
                apiServer.Start();

                var quitEvent = new ManualResetEvent(false);
                Console.CancelKeyPress += (s, e) =>
                {
                    e.Cancel = true;
                    quitEvent.Set();
                };
                quitEvent.WaitOne();
            }

            Console.WriteLine("\nСервер остановлен.");
        }
    }
}
