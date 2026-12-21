using System;
using System.Collections.Generic;
using System.Data;
using System.Data.OleDb;
using System.IO;
using System.Linq;
using System.Text;

namespace ReaderRadio.Import
{
    /// <summary>
    /// Утилита чтения табличных источников (.xlsx, .xls, .mdb, .accdb, .csv) в DataTable.
    /// </summary>
    /// <remarks>
    /// • Для чего нужен: Изолирует низкоуровневое чтение файлов Excel, Access и CSV от логики базы данных.
    /// • Откуда берёт данные: Читает локальные файлы с диска по указанному пути.
    /// • Куда передаёт данные: Передаёт список листов/таблиц и считанные данные (DataTable) в ExcelImporter.cs.
    /// </remarks>
    public static class FileTableReader
    {
        /// <summary>Возвращает список листов Excel, таблиц Access или имя самого CSV-файла.</summary>
        public static List<string> GetTablesOrSheets(string path)
        {
            if (Path.GetExtension(path).Equals(".csv", StringComparison.OrdinalIgnoreCase))
                return new List<string> { Path.GetFileName(path) };

            var result = new List<string>();
            using (var conn = new OleDbConnection(GetOleDbConnectionString(path)))
            {
                conn.Open();
                DataTable schema = conn.GetOleDbSchemaTable(OleDbSchemaGuid.Tables, new object[] { null, null, null, "TABLE" });
                if (schema != null)
                {
                    foreach (DataRow row in schema.Rows)
                    {
                        string name = row["TABLE_NAME"].ToString();
                        if (!name.StartsWith("MSys", StringComparison.OrdinalIgnoreCase))
                            result.Add(name);
                    }
                }
            }
            return result;
        }

        /// <summary>Считывает данные из выбранного листа/таблицы источника в DataTable.</summary>
        public static DataTable ReadToDataTable(string path, string source, int? maxRows = null)
        {
            if (Path.GetExtension(path).Equals(".csv", StringComparison.OrdinalIgnoreCase))
                return ReadCsv(path, maxRows);

            string top = maxRows.HasValue ? $"TOP {maxRows.Value} " : "";
            var dt = new DataTable();
            using (var conn = new OleDbConnection(GetOleDbConnectionString(path)))
            {
                conn.Open();
                using (var adapter = new OleDbDataAdapter($"SELECT {top}* FROM [{source}]", conn))
                {
                    adapter.Fill(dt);
                }
            }
            return dt;
        }

        private static string GetOleDbConnectionString(string path)
        {
            string ext = Path.GetExtension(path).ToLowerInvariant();
            if (ext == ".xls")
                return $"Provider=Microsoft.Jet.OLEDB.4.0;Data Source={path};Extended Properties='Excel 8.0;HDR=YES;IMEX=1';";
            if (ext == ".xlsx" || ext == ".xlsm")
                return $"Provider=Microsoft.ACE.OLEDB.12.0;Data Source={path};Extended Properties='Excel 12.0 Xml;HDR=YES;IMEX=1';";
            if (ext == ".mdb")
                return $"Provider=Microsoft.Jet.OLEDB.4.0;Data Source={path};";
            return $"Provider=Microsoft.ACE.OLEDB.12.0;Data Source={path};";
        }

        private static DataTable ReadCsv(string filePath, int? maxRows)
        {
            byte[] bytes = File.ReadAllBytes(filePath);
            string content = IsUtf8(bytes)
                ? Encoding.UTF8.GetString(bytes).TrimStart('\uFEFF')
                : Encoding.GetEncoding(1251).GetString(bytes);

            var lines = content.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
            var dt = new DataTable();
            if (lines.Length == 0) return dt;

            char sep = lines[0].Count(c => c == ';') >= lines[0].Count(c => c == ',') ? ';' : ',';
            foreach (string h in SplitCsvLine(lines[0], sep))
            {
                string col = string.IsNullOrWhiteSpace(h) ? $"Col_{dt.Columns.Count}" : h.Trim();
                if (dt.Columns.Contains(col)) col += $"_{dt.Columns.Count}";
                dt.Columns.Add(col);
            }

            int limit = maxRows.HasValue ? Math.Min(lines.Length, maxRows.Value + 1) : lines.Length;
            for (int i = 1; i < limit; i++)
            {
                string[] cells = SplitCsvLine(lines[i], sep);
                var row = dt.NewRow();
                for (int c = 0; c < Math.Min(cells.Length, dt.Columns.Count); c++)
                    row[c] = cells[c];
                dt.Rows.Add(row);
            }
            return dt;
        }

        private static string[] SplitCsvLine(string line, char sep)
        {
            var list = new List<string>();
            bool q = false;
            var sb = new StringBuilder();

            for (int i = 0; i < line.Length; i++)
            {
                char ch = line[i];
                if (ch == '"')
                {
                    if (q && i + 1 < line.Length && line[i + 1] == '"') { sb.Append('"'); i++; }
                    else q = !q;
                }
                else if (ch == sep && !q) { list.Add(sb.ToString()); sb.Clear(); }
                else sb.Append(ch);
            }
            list.Add(sb.ToString());
            return list.ToArray();
        }

        private static bool IsUtf8(byte[] bytes)
        {
            if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF) return true;
            try { new UTF8Encoding(false, true).GetString(bytes); return true; }
            catch { return false; }
        }
    }
}
