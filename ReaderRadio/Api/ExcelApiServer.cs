using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using ReaderRadio.Devices;
using ReaderRadio.Services;

namespace ReaderRadio.Api
{
    /// <summary>
    /// Назначение: Встроенный локальный HTTP API-сервер для считывания радиостанций и получения списка портов из надстройки Excel.
    /// Откуда берёт данные: Принимает HTTP-запросы (/api/ping, /api/ports, /api/read), сканирует порты через ComPortFinder и считывает рации через IRadioReader / RadioReadAndSaveService.
    /// Куда передаёт данные: Возвращает JSON-ответы обратно в макросы Excel VBA и при необходимости сохраняет данные в SQLite через RadioReadAndSaveService.
    /// </summary>
    public class ExcelApiServer : IDisposable
    {
        private readonly HttpListener _listener = new HttpListener();
        private readonly IReadOnlyList<IRadioReader> _readers;
        private readonly RadioReadAndSaveService _readService;
        private readonly JavaScriptSerializer _json = new JavaScriptSerializer();
        private readonly object _lock = new object();
        private CancellationTokenSource _cts;

        public string BaseUrl { get; }

        public ExcelApiServer(IEnumerable<IRadioReader> readers, RadioReadAndSaveService readService, int port = 5055)
        {
            BaseUrl = $"http://localhost:{port}/api/";
            _readers = (readers ?? throw new ArgumentNullException(nameof(readers))).ToList();
            _readService = readService ?? throw new ArgumentNullException(nameof(readService));
            _listener.Prefixes.Add(BaseUrl);
        }

        /// <summary>Запускает фоновое прослушивание входящих HTTP-запросов.</summary>
        public void Start()
        {
            if (_listener.IsListening) return;
            _cts = new CancellationTokenSource();
            _listener.Start();
            Task.Run(async () =>
            {
                while (!_cts.IsCancellationRequested && _listener.IsListening)
                {
                    try { var ctx = await _listener.GetContextAsync(); _ = Task.Run(() => HandleRequest(ctx)); }
                    catch { break; }
                }
            });
        }

        /// <summary>Обрабатывает маршруты /api/ping, /api/ports и /api/read и возвращает JSON.</summary>
        private void HandleRequest(HttpListenerContext ctx)
        {
            ctx.Response.ContentType = "application/json; charset=utf-8";
            ctx.Response.Headers.Add("Access-Control-Allow-Origin", "*");
            try
            {
                string path = ctx.Request.Url.AbsolutePath.TrimEnd('/').ToLowerInvariant();
                object payload;

                if (path == "/api/ping")
                {
                    payload = new { isSuccess = true };
                }
                else if (path == "/api/ports")
                {
                    payload = GetPortsPayload();
                }
                else if (path == "/api/read")
                {
                    bool saveToDb = "true".Equals(ctx.Request.QueryString["save"], StringComparison.OrdinalIgnoreCase);
                    bool isTest = "true".Equals(ctx.Request.QueryString["test"], StringComparison.OrdinalIgnoreCase);
                    string requestedPort = ctx.Request.QueryString["port"];
                    payload = ReadRadio(requestedPort, saveToDb, isTest);
                }
                else
                {
                    ctx.Response.StatusCode = 404;
                    payload = new { isSuccess = false, error = "Неизвестный маршрут API." };
                }

                SendJson(ctx.Response, payload);
            }
            catch (Exception ex)
            {
                ctx.Response.StatusCode = 500;
                SendJson(ctx.Response, new { isSuccess = false, error = ex.Message });
            }
        }

        /// <summary>При каждом вызове заново сканирует активные COM и USB-IP порты для выбора в Excel.</summary>
        private object GetPortsPayload()
        {
            var eps = ComPortFinder.DiscoverActiveEndpoints()
                .Select(e => new
                {
                    target = e.Target,
                    title = e.DisplayTitle,
                    isNetwork = e.IsNetwork
                })
                .ToList();

            return new
            {
                isSuccess = true,
                count = eps.Count,
                ports = eps
            };
        }

        /// <summary>При isTest=true читает TestRadioReader, иначе читает указанный порт или возвращает список портов в Excel.</summary>
        private object ReadRadio(string requestedPort, bool saveToDb, bool isTest)
        {
            if (!Monitor.TryEnter(_lock)) return new { isSuccess = false, error = "Считывание уже выполняется." };
            try
            {
                var testReader = _readers.FirstOrDefault(r => r.GetType().Name == "TestRadioReader");
                string port = "TEST";
                IRadioReader reader = testReader;
                ReadRadioResult res = null;

                if (isTest)
                {
                    res = reader?.Read(port);
                }
                else
                {
                    port = requestedPort?.Trim();

                    if (string.IsNullOrEmpty(port))
                    {
                        var eps = ComPortFinder.DiscoverActiveEndpoints();
                        if (eps == null || eps.Count == 0)
                            return new { isSuccess = false, error = "Активные порты не найдены." };

                        // Если портов несколько, а Excel не передал ?port=... — отдаём список обратно в Excel без зависания в консоли
                        if (eps.Count > 1)
                        {
                            return new
                            {
                                isSuccess = false,
                                needPortSelection = true,
                                error = "Обнаружено несколько портов. Выберите порт в Excel.",
                                ports = eps.Select(e => new
                                {
                                    target = e.Target,
                                    title = e.DisplayTitle,
                                    isNetwork = e.IsNetwork
                                }).ToList()
                            };
                        }

                        port = eps[0].Target;
                    }

                    // Опрашиваем драйверы строго по одному разу без повторного перечитывания
                    foreach (var candidate in _readers)
                    {
                        if (candidate == testReader) continue;
                        var attempt = candidate.Read(port);
                        if (attempt != null && attempt.IsSuccess)
                        {
                            reader = candidate;
                            res = attempt;
                            break;
                        }
                    }
                }

                if (res == null || !res.IsSuccess)
                    return new { isSuccess = false, error = $"На {port} рация не ответила." };

                if (saveToDb) _readService.SaveToSqlite(res, reader);
                Console.WriteLine($"[API -> Excel] ({port}) {res.ModelName} №{res.SerialNumber} ({res.Channels.Count} кан.)");

                return new
                {
                    isSuccess = true,
                    savedToDb = saveToDb,
                    manufacturer = reader.Manufacturer,
                    modelName = res.ModelName,
                    serialNumber = res.SerialNumber,
                    networkId = res.NetworkId ?? "",
                    channels = res.Channels.Select(c => new
                    {
                        channelNumber = c.ChannelNumber,
                        channelName = c.ChannelName,
                        rx = c.RxFrequencyText,
                        tx = c.TxFrequencyText,
                        squelch = c.SquelchCode
                    }).ToList()
                };
            }
            finally { Monitor.Exit(_lock); }
        }


        /// <summary>Выводит список портов в консоль и считывает выбор пользователя (если Excel не передал ?port=...).</summary>
        

        private void SendJson(HttpListenerResponse res, object data)
        {
            byte[] buf = Encoding.UTF8.GetBytes(_json.Serialize(data));
            res.ContentLength64 = buf.Length;
            using (var s = res.OutputStream) s.Write(buf, 0, buf.Length);
        }

        public void Dispose() { _cts?.Cancel(); _listener.Close(); }
    }
}
