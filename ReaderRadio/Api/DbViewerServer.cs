using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SQLite;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using ReaderRadio.Core;

namespace ReaderRadio.Api
{
    /// <summary>
    /// Назначение: Автономный локальный веб-сервер для наглядного просмотра таблиц базы данных SQLite в браузере.
    /// Откуда берёт данные: Читает список таблиц из sqlite_master, структуру столбцов через PRAGMA table_info и строки через Core.Database.
    /// Куда передаёт данные: Отдаёт интерактивную HTML-страницу и JSON-данные таблиц в браузер (http://localhost:5056/db).
    /// </summary>
    public class DbViewerServer : IDisposable
    {
        private readonly HttpListener _listener = new HttpListener();
        private readonly Database _db;
        private readonly JavaScriptSerializer _json = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
        private CancellationTokenSource _cts;

        public string ViewerUrl { get; }

        public DbViewerServer(Database db, int port = 5056)
        {
            _db = db ?? throw new ArgumentNullException(nameof(db));
            string prefix = $"http://localhost:{port}/";
            ViewerUrl = $"{prefix}db";
            _listener.Prefixes.Add(prefix);
        }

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

        private void HandleRequest(HttpListenerContext ctx)
        {
            try
            {
                string path = ctx.Request.Url.AbsolutePath.TrimEnd('/').ToLowerInvariant();
                if (path == "/db" || path == "")
                    SendText(ctx.Response, BuildHtmlPage(), "text/html; charset=utf-8");
                else if (path == "/api/db/tables")
                    SendText(ctx.Response, GetTablesJson(), "application/json; charset=utf-8");
                else if (path == "/api/db/rows")
                {
                    string table = ctx.Request.QueryString["table"];
                    string search = ctx.Request.QueryString["q"] ?? "";
                    int page = int.TryParse(ctx.Request.QueryString["page"], out int p) && p > 0 ? p : 1;
                    SendText(ctx.Response, GetRowsJson(table, search, page, 100), "application/json; charset=utf-8");
                }
                else
                {
                    ctx.Response.StatusCode = 404;
                    ctx.Response.Close();
                }
            }
            catch (Exception ex)
            {
                ctx.Response.StatusCode = 500;
                SendText(ctx.Response, _json.Serialize(new { isSuccess = false, error = ex.Message }), "application/json; charset=utf-8");
            }
        }

        private List<string> GetUserTables()
        {
            var dt = _db.QueryTable("SELECT name FROM sqlite_master WHERE type='table' AND name NOT LIKE 'sqlite_%' ORDER BY name;");
            return dt.Rows.Cast<DataRow>().Select(r => r["name"].ToString()).ToList();
        }

        private string GetTablesJson()
        {
            var list = GetUserTables().Select(t => new
            {
                name = t,
                count = Convert.ToInt64(_db.QueryTable($"SELECT COUNT(*) AS Cnt FROM [{t}];").Rows[0]["Cnt"])
            }).ToList();

            return _json.Serialize(new { isSuccess = true, dbPath = _db.DbFilePath, tables = list });
        }

        private string GetRowsJson(string table, string search, int page, int pageSize)
        {
            var allowed = GetUserTables();
            string safeTable = allowed.FirstOrDefault(t => t.Equals(table, StringComparison.OrdinalIgnoreCase));
            if (safeTable == null)
                return _json.Serialize(new { isSuccess = false, error = "Таблица не найдена." });

            var cols = _db.QueryTable($"PRAGMA table_info([{safeTable}]);").Rows.Cast<DataRow>().Select(r => r["name"].ToString()).ToList();
            string where = "";
            var pars = new List<SQLiteParameter>();

            if (!string.IsNullOrWhiteSpace(search) && cols.Count > 0)
            {
                where = "WHERE " + string.Join(" OR ", cols.Select(c => $"CAST([{c}] AS TEXT) LIKE @q"));
                pars.Add(new SQLiteParameter("@q", $"%{search.Trim()}%"));
            }

            long total = Convert.ToInt64(_db.QueryTable($"SELECT COUNT(*) AS Cnt FROM [{safeTable}] {where};", pars.ToArray()).Rows[0]["Cnt"]);
            string order = cols.Contains("Id", StringComparer.OrdinalIgnoreCase) ? "ORDER BY Id DESC" : "";
            var rowsDt = _db.QueryTable($"SELECT * FROM [{safeTable}] {where} {order} LIMIT {pageSize} OFFSET {(page - 1) * pageSize};", pars.ToArray());

            var rows = rowsDt.Rows.Cast<DataRow>().Select(r =>
                cols.ToDictionary(c => c, c => r[c] == DBNull.Value ? "" : r[c])).ToList();

            return _json.Serialize(new { isSuccess = true, table = safeTable, columns = cols, total, page, pageSize, rows });
        }

        private static void SendText(HttpListenerResponse res, string text, string contentType)
        {
            res.ContentType = contentType;
            byte[] buf = Encoding.UTF8.GetBytes(text);
            res.ContentLength64 = buf.Length;
            using (var s = res.OutputStream) s.Write(buf, 0, buf.Length);
        }

        private static string BuildHtmlPage() => @"<!DOCTYPE html>
<html lang='ru'><head><meta charset='utf-8'><title>ReaderRadio — База данных</title>
<style>
body{font-family:Segoe UI,Arial,sans-serif;margin:0;background:#f4f6f9;color:#222}
header{background:#1e293b;color:#fff;padding:12px 20px;display:flex;justify-content:space-between;align-items:center}
.wrap{display:flex;height:calc(100vh - 48px)}
aside{width:240px;background:#fff;border-right:1px solid #ddd;overflow-y:auto;padding:10px}
aside button{width:100%;text-align:left;padding:8px 10px;margin-bottom:4px;border:none;background:none;border-radius:6px;cursor:pointer;display:flex;justify-content:space-between}
aside button:hover,aside button.active{background:#e2e8f0;font-weight:600}
main{flex:1;padding:16px;overflow:auto}
.toolbar{display:flex;gap:10px;margin-bottom:12px;align-items:center}
input{padding:7px 10px;border:1px solid #ccc;border-radius:6px;width:280px}
table{border-collapse:collapse;width:100%;background:#fff;font-size:13px}
th,td{border:1px solid #e2e8f0;padding:6px 8px;text-align:left;max-width:260px;overflow:hidden;text-overflow:ellipsis;white-space:nowrap}
th{background:#f8fafc;position:sticky;top:0}
tr:hover td{background:#f1f5f9}
.pager{margin-top:10px;display:flex;gap:8px;align-items:center}
</style></head><body>
<header><b>ReaderRadio — Просмотр БД SQLite</b><span id='dbPath' style='font-size:12px;opacity:.8'></span></header>
<div class='wrap'><aside id='tables'></aside><main>
<div class='toolbar'><b id='curTable'>Выберите таблицу</b><input id='search' placeholder='Поиск по всем столбцам...' oninput='reload(1)'><span id='info'></span></div>
<div style='overflow:auto;max-height:calc(100vh - 165px)'><table id='grid'></table></div>
<div class='pager'><button onclick='prev()'>← Назад</button><span id='pageLbl'>1</span><button onclick='next()'>Вперёд →</button></div>
</main></div>
<script>
let cur='', page=1, total=0;
async function init(){
  const r=await (await fetch('/api/db/tables')).json();
  document.getElementById('dbPath').textContent=r.dbPath||'';
  const box=document.getElementById('tables'); box.innerHTML='';
  r.tables.forEach((t,i)=>{
    const b=document.createElement('button');
    b.innerHTML=`<span>${t.name}</span><span style='color:#64748b'>${t.count}</span>`;
    b.onclick=()=>selectTable(t.name,b); box.appendChild(b);
    if(i===0) selectTable(t.name,b);
  });
}
function selectTable(name,btn){
  cur=name; document.querySelectorAll('aside button').forEach(x=>x.classList.remove('active'));
  if(btn) btn.classList.add('active'); document.getElementById('curTable').textContent=name; reload(1);
}
async function reload(p){
  if(!cur) return; page=p; const q=encodeURIComponent(document.getElementById('search').value);
  const r=await (await fetch(`/api/db/rows?table=${encodeURIComponent(cur)}&q=${q}&page=${page}`)).json();
  total=r.total; document.getElementById('info').textContent=`Записей: ${total}`;
  document.getElementById('pageLbl').textContent=`Стр. ${page} из ${Math.max(1,Math.ceil(total/r.pageSize))}`;
  const g=document.getElementById('grid');
  g.innerHTML='<thead><tr>'+r.columns.map(c=>`<th>${c}</th>`).join('')+'</tr></thead><tbody>'+
    r.rows.map(row=>'<tr>'+r.columns.map(c=>`<td title='${String(row[c]).replace(/'/g,'')}'>${row[c]}</td>`).join('')+'</tr>').join('')+'</tbody>';
}
function prev(){ if(page>1) reload(page-1); }
function next(){ if(page*100<total) reload(page+1); }
init();
</script></body></html>";

        public void Dispose() { _cts?.Cancel(); _listener.Close(); }
    }
}
