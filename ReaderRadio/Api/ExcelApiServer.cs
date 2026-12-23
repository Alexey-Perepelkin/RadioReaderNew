using System;
using System.Collections.Generic;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using ReaderRadio.Devices;

namespace ReaderRadio.Api
{
    /// <summary>
    /// Назначение: Встроенный локальный HTTP-сервер для приёма запросов от надстройки Excel и отправки JSON-ответов.
    /// Откуда берёт данные: Принимает HTTP-запросы на localhost:5055/api/ и передаёт их в ExcelApiHandler.
    /// Куда передаёт данные: Сериализует ответы в UTF-8 JSON и отправляет обратно в Excel VBA.
    /// </summary>
    public class ExcelApiServer : IDisposable
    {
        private readonly HttpListener _listener = new HttpListener();
        private readonly JavaScriptSerializer _json = new JavaScriptSerializer();
        private readonly ExcelApiHandler _handler;
        private CancellationTokenSource _cts;

        public string BaseUrl { get; }

        public ExcelApiServer(IEnumerable<IRadioReader> readers, int port = 5055)
        {
            BaseUrl = $"http://localhost:{port}/api/";
            _handler = new ExcelApiHandler(readers);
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

        /// <summary>Маршрутизирует запросы /api/ping, /api/ports и /api/read в обработчик и возвращает JSON.</summary>
        private void HandleRequest(HttpListenerContext ctx)
        {
            ctx.Response.ContentType = "application/json; charset=utf-8";
            ctx.Response.Headers.Add("Access-Control-Allow-Origin", "*");
            try
            {
                string path = ctx.Request.Url.AbsolutePath.TrimEnd('/').ToLowerInvariant();
                object payload;

                if (path == "/api/ping")
                    payload = new { isSuccess = true };
                else if (path == "/api/ports")
                    payload = _handler.GetPortsPayload();
                else if (path == "/api/read")
                    payload = _handler.ReadRadio(
                        ctx.Request.QueryString["port"],
                        "true".Equals(ctx.Request.QueryString["test"], StringComparison.OrdinalIgnoreCase));
                else
                {
                    ctx.Response.StatusCode = 404;
                    payload = new { isSuccess = false, error = "Неизвестный маршрут API." };
                }

                SendJson(ctx.Response, payload);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] [Ошибка API] {ex.Message}");
                ctx.Response.StatusCode = 500;
                SendJson(ctx.Response, new { isSuccess = false, error = ex.Message });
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
