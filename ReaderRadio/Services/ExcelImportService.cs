using System;
using System.Collections.Generic;
using System.Data;
using System.Data.OleDb;
using System.Data.SQLite;
using System.IO;
using System.Linq;

namespace ReaderRadio.Services
{
    public class TargetColumnInfo
    {
        public string Name { get; set; }
        public string Type { get; set; }
        public bool IsPrimaryKey { get; set; }
    }

    public class ImportSummary
    {
        public int ImportedCount { get; set; }
        public int SkippedDuplicatesCount { get; set; }
    }

    public class ExcelImportService
    {
        private readonly string _sqliteConnectionString;

        public ExcelImportService(string sqliteConnectionString)
        {
            _sqliteConnectionString = sqliteConnectionString ?? throw new ArgumentNullException(nameof(sqliteConnectionString));
        }

        private static bool IsAccessFile(string filePath)
        {
            string ext = Path.GetExtension(filePath);
            return string.Equals(ext, ".accdb", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(ext, ".mdb", StringComparison.OrdinalIgnoreCase);
        }

        private static string BuildSourceConnectionString(string filePath)
        {
            string ext = Path.GetExtension(filePath)?.ToLowerInvariant();
            switch (ext)
            {
                case ".accdb":
                case ".mdb":
                    return $"Provider=Microsoft.ACE.OLEDB.12.0;Data Source=\"{filePath}\";Persist Security Info=False;";
                case ".xlsm":
                    return $"Provider=Microsoft.ACE.OLEDB.12.0;Data Source=\"{filePath}\";Extended Properties=\"Excel 12.0 Macro;HDR=YES;IMEX=1\";";
                case ".xlsb":
                    return $"Provider=Microsoft.ACE.OLEDB.12.0;Data Source=\"{filePath}\";Extended Properties=\"Excel 12.0;HDR=YES;IMEX=1\";";
                case ".xls":
                    return $"Provider=Microsoft.ACE.OLEDB.12.0;Data Source=\"{filePath}\";Extended Properties=\"Excel 8.0;HDR=YES;IMEX=1\";";
                default:
                    return $"Provider=Microsoft.ACE.OLEDB.12.0;Data Source=\"{filePath}\";Extended Properties=\"Excel 12.0 Xml;HDR=YES;IMEX=1\";";
            }
        }

        public List<string> GetSourceTablesOrSheets(string filePath)
        {
            var items = new List<string>();
            bool isAccess = IsAccessFile(filePath);

            using (var conn = new OleDbConnection(BuildSourceConnectionString(filePath)))
            {
                conn.Open();
                object[] restrictions = isAccess ? new object[] { null, null, null, "TABLE" } : null;
                DataTable schema = conn.GetOleDbSchemaTable(OleDbSchemaGuid.Tables, restrictions);

                if (schema != null)
                {
                    foreach (DataRow row in schema.Rows)
                    {
                        string name = row["TABLE_NAME"].ToString().Trim('\'');
                        if (isAccess) items.Add(name);
                        else if (name.EndsWith("$")) items.Add(name);
                    }
                }
            }
            return items;
        }

        public List<string> GetSourceColumns(string filePath, string sourceName)
        {
            var columns = new List<string>();
            using (var conn = new OleDbConnection(BuildSourceConnectionString(filePath)))
            {
                conn.Open();
                using (var cmd = new OleDbCommand($"SELECT TOP 1 * FROM [{sourceName}]", conn))
                using (var reader = cmd.ExecuteReader(CommandBehavior.SchemaOnly))
                {
                    for (int i = 0; i < reader.FieldCount; i++)
                        columns.Add(reader.GetName(i));
                }
            }
            return columns;
        }

        /// <summary>
        /// Возвращает только редактируемые столбцы таблицы SQLite (автоинкрементный Primary Key исключается).
        /// </summary>
        public List<TargetColumnInfo> GetEditableTargetColumns(string tableName)
        {
            var result = new List<TargetColumnInfo>();
            using (var conn = new SQLiteConnection(_sqliteConnectionString))
            {
                conn.Open();
                using (var cmd = new SQLiteCommand($"PRAGMA table_info([{tableName.Replace("]", "]]")}]);", conn))
                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        bool isPk = Convert.ToInt32(r["pk"]) > 0;
                        if (isPk) continue; // ID всегда формируется автоматически базой данных

                        result.Add(new TargetColumnInfo
                        {
                            Name = r["name"].ToString(),
                            Type = r["type"].ToString(),
                            IsPrimaryKey = false
                        });
                    }
                }
            }
            return result;
        }

        /// <summary>
        /// Построчно переносит данные в SQLite, пропуская дубликаты.
        /// Если указан uniqueKeyColumn — проверяет уникальность по нему; иначе — по всей совокупности сопоставленных полей.
        /// </summary>
        public ImportSummary ImportRows(
            string filePath,
            string sourceName,
            string tableName,
            Dictionary<string, string> dbToSourceMapping,
            string uniqueKeyColumn = null)
        {
            var summary = new ImportSummary();
            if (dbToSourceMapping == null || dbToSourceMapping.Count == 0)
                return summary;

            var dbColumns = dbToSourceMapping.Keys.ToList();
            string safeTable = tableName.Replace("]", "]]");

            // Определяем, по каким столбцам искать дубликаты в БД
            var checkColumns = !string.IsNullOrWhiteSpace(uniqueKeyColumn) && dbColumns.Contains(uniqueKeyColumn)
                ? new List<string> { uniqueKeyColumn }
                : dbColumns;

            string whereClause = string.Join(" AND ", checkColumns.Select((c, i) =>
                $"([{c.Replace("]", "]]")}] IS @chk{i} OR LOWER(TRIM(CAST([{c.Replace("]", "]]")}] AS TEXT))) = LOWER(TRIM(CAST(@chk{i} AS TEXT))))"));
            string checkSql = $"SELECT 1 FROM [{safeTable}] WHERE {whereClause} LIMIT 1;";

            string colsSql = string.Join(", ", dbColumns.Select(c => $"[{c.Replace("]", "]]")}]"));
            string paramsSql = string.Join(", ", dbColumns.Select((_, i) => $"@p{i}"));
            string insertSql = $"INSERT INTO [{safeTable}] ({colsSql}) VALUES ({paramsSql});";

            using (var sourceConn = new OleDbConnection(BuildSourceConnectionString(filePath)))
            using (var sqliteConn = new SQLiteConnection(_sqliteConnectionString))
            {
                sourceConn.Open();
                sqliteConn.Open();

                using (var sourceCmd = new OleDbCommand($"SELECT * FROM [{sourceName}]", sourceConn))
                using (var reader = sourceCmd.ExecuteReader())
                using (var tx = sqliteConn.BeginTransaction())
                using (var checkCmd = new SQLiteCommand(checkSql, sqliteConn, tx))
                using (var insertCmd = new SQLiteCommand(insertSql, sqliteConn, tx))
                {
                    while (reader.Read())
                    {
                        var rowValues = new Dictionary<string, object>();
                        bool isRowCompletelyEmpty = true;

                        foreach (var dbCol in dbColumns)
                        {
                            string srcCol = dbToSourceMapping[dbCol];
                            object rawVal = reader[srcCol];
                            object cleanVal = (rawVal == null || rawVal == DBNull.Value)
                                ? (object)DBNull.Value
                                : rawVal.ToString().Trim();

                            if (cleanVal != DBNull.Value && !string.IsNullOrWhiteSpace(cleanVal.ToString()))
                                isRowCompletelyEmpty = false;

                            rowValues[dbCol] = cleanVal;
                        }

                        if (isRowCompletelyEmpty)
                            continue;

                        // 1. Проверяем, нет ли такой записи уже в таблице (учитывая и уже добавленные в этой транзакции)
                        checkCmd.Parameters.Clear();
                        for (int i = 0; i < checkColumns.Count; i++)
                            checkCmd.Parameters.AddWithValue($"@chk{i}", rowValues[checkColumns[i]]);

                        if (checkCmd.ExecuteScalar() != null)
                        {
                            summary.SkippedDuplicatesCount++;
                            continue;
                        }

                        // 2. Вставляем новую уникальную запись (ID создастся автоматически в SQLite)
                        insertCmd.Parameters.Clear();
                        for (int i = 0; i < dbColumns.Count; i++)
                            insertCmd.Parameters.AddWithValue($"@p{i}", rowValues[dbColumns[i]]);

                        insertCmd.ExecuteNonQuery();
                        summary.ImportedCount++;
                    }

                    tx.Commit();
                }
            }

            return summary;
        }
    }
}
