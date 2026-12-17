using System;
using System.Collections.Generic;
using System.Linq;
using ReaderRadio.Devices;
using ReaderRadio.Services;

namespace ReaderRadio.Utils
{
    /// <summary>
    /// Консольный интерфейс оператора: выбор подключения одной клавишей,
    /// единый вывод карточки и опциональная запись серийного номера в рацию.
    /// </summary>
    public static class ConsoleRadioWorkflow
    {
        public static void RunInteractiveLoop(RadioReadAndSaveService readService, IEnumerable<IRadioReader> readers)
        {
            var serialWriters = readers?.OfType<ISerialNumberWriter>().ToList() ?? new List<ISerialNumberWriter>();

            while (true)
            {
                PrintHeader();

                ConnectionEndpoint selected = SelectEndpoint();
                if (selected == null)
                    return;

                Console.WriteLine($"\nИнтерфейс: {selected.DisplayTitle}");
                Console.WriteLine("Определение модели радиостанции и чтение данных...\n");

                var result = readService.ReadAndSave(selected.Target);
                PrintStandardResult(result);

                // Если рация успешно считалась по COM-порту и в системе есть драйвер записи серийника — предлагаем [S]
                bool canWriteSerial = result != null &&
                                      result.IsSuccess &&
                                      !selected.IsNetwork &&
                                      serialWriters.Count > 0;

                if (canWriteSerial && string.Equals(result.SerialNumber, "Unknown", StringComparison.OrdinalIgnoreCase))
                {
                    Console.WriteLine("\n[!] У радиостанции не задан серийный номер (Unknown).");
                }

                Console.WriteLine(canWriteSerial
                    ? "\nДействия: [S] — Записать / изменить серийный номер | [Enter] — Следующая рация | [Esc] — Выход"
                    : "\nДействия: [Enter] — Считать следующую рацию | [Esc] — Выход");

                while (true)
                {
                    var keyInfo = Console.ReadKey(intercept: true);
                    if (keyInfo.Key == ConsoleKey.Escape) return;
                    if (keyInfo.Key == ConsoleKey.Enter) break;

                    char upper = char.ToUpperInvariant(keyInfo.KeyChar);
                    if (canWriteSerial && (upper == 'S' || upper == 'Ы'))
                    {
                        HandleWriteSerialFlow(selected.Target, serialWriters.First(), readService);
                        Console.WriteLine("\nДействия: [Enter] — Считать следующую рацию | [Esc] — Выход");
                    }
                }
            }
        }

        private static void HandleWriteSerialFlow(string portName, ISerialNumberWriter writer, RadioReadAndSaveService readService)
        {
            Console.Write("\nВведите новый серийный номер (до 7 символов, Enter для отмены): ");
            string newSerial = Console.ReadLine()?.Trim();

            if (string.IsNullOrEmpty(newSerial))
            {
                Console.WriteLine("Запись отменена.");
                return;
            }

            Console.WriteLine($"Запись серийного номера '{newSerial}' в радиостанцию на {portName}...");
            if (writer.WriteSerialNumber(portName, newSerial, out string error))
            {
                Console.WriteLine("Серийный номер успешно прошит в EEPROM! Контрольное перечитывание...");
                var updatedResult = readService.ReadAndSave(portName);
                PrintStandardResult(updatedResult);
            }
            else
            {
                Console.WriteLine($"[ОШИБКА ЗАПИСИ]: {error}");
            }
        }

        private static ConnectionEndpoint SelectEndpoint()
        {
            while (true)
            {
                var endpoints = HardwareDiscoveryService.DiscoverActiveEndpoints();

                if (endpoints.Count == 0)
                {
                    Console.WriteLine("\n[ВНИМАНИЕ] Не найдено подключенных программаторов или USB-раций.");
                    Console.WriteLine("Подключите кабель и нажмите [R] для обновления (или [0] для выхода).");
                }
                else
                {
                    Console.WriteLine("\nДоступные подключения (нажмите цифру для старта):");
                    for (int i = 0; i < endpoints.Count; i++)
                        Console.WriteLine($"  [{i + 1}] {endpoints[i].DisplayTitle}");

                    Console.WriteLine("  [R] Обновить список");
                    Console.WriteLine("  [0] Выход");
                }

                while (true)
                {
                    ConsoleKeyInfo key = Console.ReadKey(intercept: true);
                    if (key.KeyChar == '0' || key.Key == ConsoleKey.Escape)
                        return null;

                    char upper = char.ToUpperInvariant(key.KeyChar);
                    if (upper == 'R' || upper == 'К')
                    {
                        PrintHeader();
                        break;
                    }

                    if (char.IsDigit(key.KeyChar))
                    {
                        int index = (key.KeyChar - '0') - 1;
                        if (index >= 0 && index < endpoints.Count)
                            return endpoints[index];
                    }
                }
            }
        }

        public static void PrintStandardResult(ReadRadioResult result)
        {
            Console.WriteLine("\n------------------------------------------------------------");

            if (result != null && result.IsSuccess)
            {
                Console.WriteLine("СТАТУС:         УСПЕШНО СЧИТАНО");
                Console.WriteLine($"МОДЕЛЬ:         {result.ModelName}");
                Console.WriteLine($"СЕРИЙНЫЙ НОМЕР: {result.SerialNumber}");

                if (!string.IsNullOrWhiteSpace(result.NetworkId))
                    Console.WriteLine($"NETWORK ID:     {result.NetworkId}");

                Console.WriteLine($"КАНАЛОВ:        {result.Channels.Count}");
                Console.WriteLine("------------------------------------------------------------");

                foreach (var ch in result.Channels)
                    Console.WriteLine($"  {ch.ToDisplayString()}");
            }
            else
            {
                Console.WriteLine("СТАТУС:  ОШИБКА ЧТЕНИЯ");
                Console.WriteLine($"ПРИЧИНА: {result?.ErrorMessage ?? "Радиостанция не ответила."}");
            }

            Console.WriteLine("------------------------------------------------------------");
        }

        private static void PrintHeader()
        {
            Console.Clear();
            Console.WriteLine("============================================================");
            Console.WriteLine("        READERRADIO — СЧИТЫВАНИЕ И УЧЕТ РАДИОСТАНЦИЙ");
            Console.WriteLine("============================================================");
        }
    }
}
