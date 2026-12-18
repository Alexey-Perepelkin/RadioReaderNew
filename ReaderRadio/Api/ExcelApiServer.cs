using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using ReaderRadio.Devices;
using ReaderRadio.Models;
using ReaderRadio.Services;
using ReaderRadio.Utils;

namespace ReaderRadio.Api
{
    /// <summary>
    /// Встроенный локальный HTTP API-сервер для приёма команд считывания из надстройки Excel (32/64-bit).
    /// </summary>
    public class ExcelApiServer : IDisposable
    {
        private readonly HttpListener _listener = new HttpListener();
        private readonly IReadOnlyList<IRadioReader> _readers;
        private readonly RadioReadAndSaveService _readService;
        private readonly JavaScriptSerializer _json = new JavaScriptSerializer();
        private readonly object _portLock = new object();
        private CancellationTokenSource _cts;

        /// <summary>
        /// Базовый адрес локального API (например, http://localhost:5055/api/).
        /// </summary>
        public string BaseUrl { get; }

        public ExcelApiServer(
            IEnumerable<IRadioReader> readers,
            RadioReadAndSaveService readService,
            int port = 5055)
        {
            BaseUrl = $"http://localhost:{port}/api/";
            _readers = (readers ?? Enumerable.Empty<IRadioReader>()).ToList();
            _readService = readService ?? throw new ArgumentNullException(nameof(readService));
            _listener.Prefixes.Add(BaseUrl);
        }

        /// <summary>
        /// Запускает фоновое прослушивание входящих HTTP-запросов от Excel.
        /// </summary>
        public void Start()
        {
            if (_listener.IsListening) return;
            _cts = new CancellationTokenSource();
            _listener.Start();
            Task.Run(() => ListenLoopAsync(_cts.Token));
        }

        /// <summary>
        /// Асинхронный цикл ожидания подключений от Excel и передачи их в пул потоков.
        /// </summary>
        private async Task ListenLoopAsync(CancellationToken token)
        {
            while (!token.IsCancellationRequested && _listener.IsListening)
            {
                try
                {
                    var context = await _listener.GetContextAsync();
                    _ = Task.Run(() => HandleRequest(context), token);
                }
                catch
                {
                    break;
                }
            }
        }

        /// <summary>
        /// Разбирает URL-маршрут (/api/ping или /api/read) и отправляет JSON-ответ.
        /// </summary>
        private void HandleRequest(HttpListenerContext ctx)
        {
            var req = ctx.Request;
            var res = ctx.Response;
            res.ContentType = "application/json; charset=utf-8";
            res.Headers.Add("Access-Control-Allow-Origin", "*");

            try
            {
                string path = req.Url.AbsolutePath.TrimEnd('/').ToLowerInvariant();
                object payload;

                if (path == "/api/ping")
                {
                    // Проверка доступности сервера из надстройки Excel
                    payload = new { isSuccess = true, status = "ready" };
                }
                else if (path == "/api/read")
                {
                    // По умолчанию save = false (чтение без записи в базу SQLite)
                    bool saveToDb = (req.QueryString["save"] ?? "false")
                        .Equals("true", StringComparison.OrdinalIgnoreCase);

                    payload = DiscoverAndReadRadio(saveToDb);
                }
                else
                {
                    res.StatusCode = 404;
                    payload = new { isSuccess = false, error = "Неизвестный маршрут API." };
                }

                SendJson(res, payload);
            }
            catch (Exception ex)
            {
                res.StatusCode = 500;
                SendJson(res, new { isSuccess = false, error = ex.Message });
            }
        }

        /// <summary>
        /// Автоматически ищет активные порты, определяет тип радиостанции, считывает данные
        /// и при необходимости сохраняет результат в SQLite.
        /// </summary>
        private object DiscoverAndReadRadio(bool saveToDb)
        {
            // Защита от одновременного обращения к порту при повторном клике в Excel
            if (!Monitor.TryEnter(_portLock))
                return new { isSuccess = false, error = "Считывание уже выполняется, дождитесь завершения." };

            try
            {
                string mode = saveToDb ? "с сохранением в SQLite" : "без сохранения в БД";
                Console.WriteLine($"\n[API -> Excel] Команда «Получить данные» ({mode})...");

                // 1. Определяем все активные порты и сетевые интерфейсы штатным сервисом программы
                var endpoints = HardwareDiscoveryService.DiscoverActiveEndpoints();

                // 2. Разделяем реальные драйверы и тестовый драйвер (TestRadioReader)
                var realReaders = _readers.Where(r => r.GetType().Name != "TestRadioReader").ToList();
                var testReader = _readers.FirstOrDefault(r => r.GetType().Name == "TestRadioReader");

                // 3. Опрашиваем все найденные физические интерфейсы реальными драйверами
                if (endpoints != null && endpoints.Count > 0)
                {
                    foreach (var endpoint in endpoints)
                    {
                        Console.WriteLine($"[API -> Excel] Проверка интерфейса: {endpoint.DisplayTitle} ({endpoint.Target})...");

                        foreach (var reader in realReaders)
                        {
                            var result = reader.Read(endpoint.Target);
                            if (result != null && result.IsSuccess)
                            {
                                return BuildSuccessResponse(result, reader, saveToDb);
                            }
                        }
                    }
                }

                // 4. Если живые радиостанции не найдены, но в проекте есть TestRadioReader — используем его
                if (testReader != null)
                {
                    Console.WriteLine("[API -> Excel] Физические рации не обнаружены, запуск тестового драйвера...");
                    var testResult = testReader.Read("TEST");
                    if (testResult != null && testResult.IsSuccess)
                    {
                        return BuildSuccessResponse(testResult, testReader, saveToDb);
                    }
                }

                Console.WriteLine("[API -> Excel] Ни одна радиостанция не ответила.");
                return new { isSuccess = false, error = "Активные радиостанции не обнаружены. Проверьте подключение и питание." };
            }
            finally
            {
                Monitor.Exit(_portLock);
            }
        }

        /// <summary>
        /// Сохраняет результат в SQLite (если saveToDb == true) и формирует JSON-объект для класса clsRadio в Excel.
        /// </summary>
        private object BuildSuccessResponse(ReadRadioResult result, IRadioReader reader, bool saveToDb)
        {
            if (saveToDb)
            {
                _readService.SaveToSqlite(result, reader);
            }

            Console.WriteLine($"[API -> Excel] Считано ({reader.ReaderName}): {result.ModelName} №{result.SerialNumber} ({result.Channels.Count} кан.)");

            return new
            {
                isSuccess = true,
                savedToDb = saveToDb,
                manufacturer = reader.Manufacturer,
                modelName = result.ModelName,
                serialNumber = result.SerialNumber,
                networkId = result.NetworkId ?? "",
                channels = result.Channels.Select(c => new
                {
                    channelNumber = c.ChannelNumber,
                    channelName = c.ChannelName,
                    // Берём готовые строки с точкой и нулями в конце из модели RadioChannel
                    rx = c.RxFrequencyText,
                    tx = c.TxFrequencyText,
                    squelch = c.SquelchCode
                }).ToList()
            };
        }

        /// <summary>
        /// Сериализует объект в UTF-8 JSON и отправляет клиенту.
        /// </summary>
        private void SendJson(HttpListenerResponse res, object data)
        {
            byte[] buffer = Encoding.UTF8.GetBytes(_json.Serialize(data));
            res.ContentLength64 = buffer.Length;
            using (var output = res.OutputStream)
            {
                output.Write(buffer, 0, buffer.Length);
            }
        }

        /// <summary>
        /// Останавливает HTTP-сервер при закрытии программы.
        /// </summary>
        public void Dispose()
        {
            _cts?.Cancel();
            if (_listener.IsListening) _listener.Stop();
            _listener.Close();
        }
    }
}
