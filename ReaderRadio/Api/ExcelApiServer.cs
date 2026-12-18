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
using ReaderRadio.Utils;

namespace ReaderRadio.Api
{
    /// <summary>
    /// Встроенный локальный HTTP API-сервер для считывания радиостанций из надстройки Excel.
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

        /// <summary>Обрабатывает маршруты /api/ping и /api/read и возвращает JSON.</summary>
        private void HandleRequest(HttpListenerContext ctx)
        {
            ctx.Response.ContentType = "application/json; charset=utf-8";
            ctx.Response.Headers.Add("Access-Control-Allow-Origin", "*");
            try
            {
                string path = ctx.Request.Url.AbsolutePath.TrimEnd('/').ToLowerInvariant();
                object payload = path == "/api/ping" ? (object)new { isSuccess = true }
                    : path == "/api/read" ? ReadRadio(
                        "true".Equals(ctx.Request.QueryString["save"], StringComparison.OrdinalIgnoreCase),
                        "true".Equals(ctx.Request.QueryString["test"], StringComparison.OrdinalIgnoreCase))
                    : new { isSuccess = false, error = "Неизвестный маршрут API." };

                if (path != "/api/ping" && path != "/api/read") ctx.Response.StatusCode = 404;
                SendJson(ctx.Response, payload);
            }
            catch (Exception ex) { ctx.Response.StatusCode = 500; SendJson(ctx.Response, new { isSuccess = false, error = ex.Message }); }
        }

        /// <summary>При isTest=true читает TestRadioReader, иначе опрашивает все реальные порты.</summary>
        private object ReadRadio(bool saveToDb, bool isTest)
        {
            if (!Monitor.TryEnter(_lock)) return new { isSuccess = false, error = "Считывание уже выполняется." };
            try
            {
                var testReader = _readers.FirstOrDefault(r => r.GetType().Name == "TestRadioReader");
                string port = "TEST";
                IRadioReader reader = testReader;

                if (!isTest)
                {
                    var eps = HardwareDiscoveryService.DiscoverActiveEndpoints();
                    if (eps == null || eps.Count == 0) return new { isSuccess = false, error = "Активные порты не найдены." };

                    // При нескольких подключениях спрашиваем выбор порта в консоли
                    var ep = eps.Count == 1 ? eps[0] : SelectEndpoint(eps);
                    if (ep == null) return new { isSuccess = false, error = "Выбор порта отменён." };

                    port = ep.Target;
                    reader = _readers.FirstOrDefault(r => r != testReader && r.Read(port)?.IsSuccess == true);
                }

                var res = reader?.Read(port);
                if (res == null || !res.IsSuccess) return new { isSuccess = false, error = $"На {port} рация не ответила." };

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

        /// <summary>Выводит список портов в консоль и считывает выбор пользователя.</summary>
        private static ConnectionEndpoint SelectEndpoint(IReadOnlyList<ConnectionEndpoint> eps)
        {
            Console.WriteLine("\n\n[API -> Excel] Обнаружено несколько портов (0 — отмена):");
            for (int i = 0; i < eps.Count; i++) Console.WriteLine($"  [{i + 1}] {eps[i].DisplayTitle}");
            Console.Write("Выберите порт: ");

            while (true)
            {
                char ch = Console.ReadKey(true).KeyChar;
                if (ch == '0' || ch == 27) { Console.WriteLine("Отмена"); return null; }
                int idx = ch - '1';
                if (idx >= 0 && idx < eps.Count) { Console.WriteLine(idx + 1); return eps[idx]; }
            }
        }

        private void SendJson(HttpListenerResponse res, object data)
        {
            byte[] buf = Encoding.UTF8.GetBytes(_json.Serialize(data));
            res.ContentLength64 = buf.Length;
            using (var s = res.OutputStream) s.Write(buf, 0, buf.Length);
        }

        public void Dispose() { _cts?.Cancel(); _listener.Close(); }
    }
}
