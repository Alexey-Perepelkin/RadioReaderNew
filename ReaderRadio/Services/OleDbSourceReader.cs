using System;
using System.Collections.Generic;
using System.Data;
using System.Data.OleDb;
using System.IO;

namespace ReaderRadio.Services
{
    /// <summary>
    /// Вспомогательный сервис для чтения структуры листов, таблиц и столбцов
    /// из файлов Excel (.xlsx, .xlsm, .xlsb, .xls) и баз Access (.accdb, .mdb).
    /// </summary>
    public class OleDbSourceReader
    {
        /// <summary>
        /// Проверяет по расширению файла, является ли источник базой данных Microsoft Access.
        /// </summary>
        public static bool IsAccess(string path) =>
            string.Equals(Path.GetExtension(path), ".accdb", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(Path.GetExtension(path), ".mdb", StringComparison.OrdinalIgnoreCase);

        /// <summary>
        /// Формирует строку подключения OLEDB с учетом формата файла (включая книги с макросами).
        /// </summary>
        public static string GetConnectionString(string path)
        {
            switch (Path.GetExtension(path)?.ToLowerInvariant())
            {
                case ".accdb":
                case ".mdb":
                    return $"Provider=Microsoft.ACE.OLEDB.12.0;Data Source=\"{path}\";Persist Security Info=False;";
                case ".xlsm":
                    return $"Provider=Microsoft.ACE.OLEDB.12.0;Data Source=\"{path}\";Extended Properties=\"Excel 12.0 Macro;HDR=YES;IMEX=1\";";
                case ".xlsb":
                    return $"Provider=Microsoft.ACE.OLEDB.12.0;Data Source=\"{path}\";Extended Properties=\"Excel 12.0;HDR=YES;IMEX=1\";";
                case ".xls":
                    return $"Provider=Microsoft.ACE.OLEDB.12.0;Data Source=\"{path}\";Extended Properties=\"Excel 8.0;HDR=YES;IMEX=1\";";
                default: // .xlsx и остальные форматы Excel
                    return $"Provider=Microsoft.ACE.OLEDB.12.0;Data Source=\"{path}\";Extended Properties=\"Excel 12.0 Xml;HDR=YES;IMEX=1\";";
            }
        }

        /// <summary>
        /// Возвращает список доступных листов (для Excel) или пользовательских таблиц (для Access).
        /// </summary>
        public List<string> GetTablesOrSheets(string path)
        {
            var list = new List<string>();
            bool isAccess = IsAccess(path);

            using (var conn = new OleDbConnection(GetConnectionString(path)))
            {
                conn.Open();

                // Для Access передаем ограничение "TABLE", чтобы отсечь системные таблицы MSys*
                var schema = conn.GetOleDbSchemaTable(OleDbSchemaGuid.Tables, isAccess ? new object[] { null, null, null, "TABLE" } : null);
                if (schema == null) return list;

                foreach (DataRow row in schema.Rows)
                {
                    string name = row["TABLE_NAME"].ToString().Trim('\'');

                    // В Excel реальные листы всегда заканчиваются символом '$'
                    if (isAccess || name.EndsWith("$"))
                        list.Add(name);
                }
            }
            return list;
        }

        /// <summary>
        /// Считывает названия заголовков столбцов выбранного листа Excel или таблицы Access.
        /// </summary>
        public List<string> GetColumns(string path, string sourceName)
        {
            var cols = new List<string>();
            using (var conn = new OleDbConnection(GetConnectionString(path)))
            {
                conn.Open();

                // SchemaOnly позволяет получить имена колонок без загрузки самих данных
                using (var cmd = new OleDbCommand($"SELECT TOP 1 * FROM [{sourceName}]", conn))
                using (var r = cmd.ExecuteReader(CommandBehavior.SchemaOnly))
                {
                    for (int i = 0; i < r.FieldCount; i++)
                        cols.Add(r.GetName(i));
                }
            }
            return cols;
        }
    }
}
