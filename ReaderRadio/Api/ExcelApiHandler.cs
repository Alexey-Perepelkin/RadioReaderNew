using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using ReaderRadio.Devices;

namespace ReaderRadio.Api
{
    /// <summary>
    /// Назначение: Обработчик команд Excel API — поиск активных портов, опрос драйверов раций и подготовка данных для JSON.
    /// Откуда берёт данные: Сканирует порты через ComPortFinder, читает рации через IRadioReader и разрешает имена моделей через RadioModelCatalog.
    /// Куда передаёт данные: Возвращает готовые объекты ответа в ExcelApiServer и пишет логи в консоль.
    /// </summary>
    public class ExcelApiHandler
    {
        private readonly IReadOnlyList<IRadioReader> _readers;
        private readonly RadioModelCatalog _modelCatalog = new RadioModelCatalog();
        private readonly object _lock = new object();

        public ExcelApiHandler(IEnumerable<IRadioReader> readers)
        {
            _readers = (readers ?? throw new ArgumentNullException(nameof(readers))).ToList();
        }

        /// <summary>При каждом вызове заново сканирует активные COM и USB-IP порты для выбора в Excel.</summary>
        public object GetPortsPayload()
        {
            Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] [Excel -> API] Запрос списка портов...");
            var ports = FormatPorts(ComPortFinder.DiscoverActiveEndpoints());
            Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] [API -> Excel] Найдено активных портов: {ports.Count}");
            return new { isSuccess = true, count = ports.Count, ports };
        }

        /// <summary>При isTest=true читает TestRadioReader, иначе читает указанный порт или возвращает список портов в Excel.</summary>
        public object ReadRadio(string requestedPort, bool isTest)
        {
            if (!Monitor.TryEnter(_lock))
            {
                Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] [API] Запрос отклонён: считывание уже выполняется.");
                return new { isSuccess = false, error = "Считывание уже выполняется." };
            }

            try
            {
                var testReader = _readers.FirstOrDefault(r => r.GetType().Name == "TestRadioReader");
                if (isTest)
                    return BuildSuccessResponse(testReader, testReader?.Read("TEST"), "TEST");

                string port = requestedPort?.Trim();
                if (string.IsNullOrEmpty(port))
                {
                    var endpoints = ComPortFinder.DiscoverActiveEndpoints();
                    if (endpoints.Count == 0)
                    {
                        Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] [API -> Excel] Активные порты не найдены.");
                        return new { isSuccess = false, error = "Активные порты не найдены." };
                    }

                    // Если портов несколько, а Excel не передал ?port=... — отдаём список обратно в Excel без зависания в консоли
                    if (endpoints.Count > 1)
                    {
                        Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] [API -> Excel] Найдено портов: {endpoints.Count} (выбор в Excel).");
                        return new { isSuccess = false, needPortSelection = true, error = "Обнаружено несколько портов. Выберите порт в Excel.", ports = FormatPorts(endpoints) };
                    }

                    port = endpoints[0].Target;
                }

                Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] [Excel -> API] Считывание порта {port}...");
                var match = ProbeReaders(port, testReader);
                return BuildSuccessResponse(match.reader, match.result, port);
            }
            finally { Monitor.Exit(_lock); }
        }

        /// <summary>Поочерёдно опрашивает реальные драйверы на указанном порту до первого успешного ответа.</summary>
        private (IRadioReader reader, ReadRadioResult result) ProbeReaders(string port, IRadioReader testReader)
        {
            foreach (var candidate in _readers.Where(r => r != testReader))
            {
                var attempt = candidate.Read(port);
                if (attempt != null && attempt.IsSuccess)
                    return (candidate, attempt);
            }
            return (null, null);
        }

        /// <summary>Формирует итоговый объект ответа для Excel или сообщение об ошибке, если рация не ответила.</summary>
        private object BuildSuccessResponse(IRadioReader reader, ReadRadioResult res, string port)
        {
            if (reader == null || res == null || !res.IsSuccess)
            {
                Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] [API -> Excel] На {port} рация не ответила.");
                return new { isSuccess = false, error = $"На {port} рация не ответила." };
            }

            string displayModel = _modelCatalog.ResolveDisplayName(res.ModelName);
            string modelLog = displayModel == res.ModelName ? res.ModelName : $"{displayModel} [{res.ModelName}]";
            Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] [API -> Excel] ({port}) {reader.Manufacturer} {modelLog} №{res.SerialNumber} ({res.Channels.Count} кан.)");

            return new
            {
                isSuccess = true,
                manufacturer = reader.Manufacturer,
                modelName = displayModel,
                rawModelName = res.ModelName,
                serialNumber = res.SerialNumber,
                networkId = res.NetworkId ?? "",
                channels = res.Channels.Select(ch => new
                {
                    channelNumber = ch.ChannelNumber,
                    channelName = ch.ChannelName,
                    rx = FormatFreq(ch.RxFrequencyText),
                    tx = FormatFreq(ch.TxFrequencyText),
                    squelch = ch.SquelchCode
                })
            };
        }

        private static List<object> FormatPorts(IEnumerable<ConnectionEndpoint> endpoints) =>
            endpoints.Select(e => (object)new { target = e.Target, title = e.DisplayTitle, isNetwork = e.IsNetwork }).ToList();

        /// <summary>Форматирует текстовое значение частоты до 3 знаков после точки (например, 151.825).</summary>
        private static string FormatFreq(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return raw;
            return double.TryParse(raw.Trim().Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out double val)
                ? val.ToString("F3", CultureInfo.InvariantCulture)
                : raw;
        }
    }
}
