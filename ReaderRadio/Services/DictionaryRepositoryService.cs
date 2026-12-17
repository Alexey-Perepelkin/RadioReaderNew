using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.Globalization;
using System.Linq;

namespace ReaderRadio.Services
{
    /// <summary>
    /// Сервис CRUD-операций (добавление, чтение по Id, обновление, удаление) для справочников SQLite.
    /// </summary>
    public class DictionaryRepositoryService
    {
        private readonly string _connStr;
        private readonly ExcelImportService _schemaHelper;

        private static readonly Dictionary<string, string> DisplayColByTable =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["Enterprises"] = "ShortName",
                ["Employees"] = "FullName",
                ["Radios"] = "SerialNumber",
                ["Invoices"] = "InvoiceNumber"
            };

        public DictionaryRepositoryService(string sqliteConnectionString)
        {
            _connStr = sqliteConnectionString ?? throw new ArgumentNullException(nameof(sqliteConnectionString));
            _schemaHelper = new ExcelImportService(_connStr);
        }

        public List<TargetColumnInfo> GetColumns(string table) => _schemaHelper.GetEditableTargetColumns(table);

        public List<(long Id, string Label)> GetLookupItems(string refTable)
        {
            var list = new List<(long, string)>();
            string safe = refTable.Replace("]", "]]");
            string col = DisplayColByTable.TryGetValue(refTable, out var c) ? c : "Name";

            using (var conn = OpenConnection())
            using (var cmd = new SQLiteCommand($"SELECT Id, [{col}] FROM [{safe}] ORDER BY [{col}];", conn))
            using (var r = cmd.ExecuteReader())
                while (r.Read()) list.Add((Convert.ToInt64(r[0]), r[1]?.ToString() ?? $"ID={r[0]}"));

            return list;
        }

        public Dictionary<string, object> GetRecordById(string table, long id)
        {
            string safe = table.Replace("]", "]]");
            using (var conn = OpenConnection())
            using (var cmd = new SQLiteCommand($"SELECT * FROM [{safe}] WHERE Id = @id LIMIT 1;", conn))
            {
                cmd.Parameters.AddWithValue("@id", id);
                using (var r = cmd.ExecuteReader())
                {
                    if (!r.Read()) return null;
                    return Enumerable.Range(0, r.FieldCount).ToDictionary(r.GetName, i => r.IsDBNull(i) ? null : r.GetValue(i), StringComparer.OrdinalIgnoreCase);
                }
            }
        }

        public long Insert(string table, Dictionary<string, object> values)
        {
            string safe = table.Replace("]", "]]");
            var cols = values.Keys.ToList();
            string sql = $"INSERT INTO [{safe}] ({string.Join(", ", cols.Select(c => $"[{c.Replace("]", "]]")}]"))}) VALUES ({string.Join(", ", cols.Select((_, i) => $"@p{i}"))}); SELECT last_insert_rowid();";

            using (var conn = OpenConnection())
            using (var cmd = new SQLiteCommand(sql, conn))
            {
                for (int i = 0; i < cols.Count; i++) cmd.Parameters.AddWithValue($"@p{i}", values[cols[i]] ?? DBNull.Value);
                return Convert.ToInt64(cmd.ExecuteScalar());
            }
        }

        public bool Update(string table, long id, Dictionary<string, object> values)
        {
            string safe = table.Replace("]", "]]");
            var cols = values.Keys.ToList();
            string setClause = string.Join(", ", cols.Select((c, i) => $"[{c.Replace("]", "]]")}] = @p{i}"));

            using (var conn = OpenConnection())
            using (var cmd = new SQLiteCommand($"UPDATE [{safe}] SET {setClause} WHERE Id = @id;", conn))
            {
                for (int i = 0; i < cols.Count; i++) cmd.Parameters.AddWithValue($"@p{i}", values[cols[i]] ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@id", id);
                return cmd.ExecuteNonQuery() > 0;
            }
        }

        public bool Delete(string table, long id)
        {
            string safe = table.Replace("]", "]]");
            using (var conn = OpenConnection())
            using (var cmd = new SQLiteCommand($"DELETE FROM [{safe}] WHERE Id = @id;", conn))
            {
                cmd.Parameters.AddWithValue("@id", id);
                return cmd.ExecuteNonQuery() > 0;
            }
        }

        public static object ParseValue(string input, string sqliteType)
        {
            if (string.IsNullOrWhiteSpace(input)) return DBNull.Value;
            string t = sqliteType?.ToUpperInvariant() ?? "";
            if (t.Contains("REAL") && double.TryParse(input.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out double d)) return d;
            if (t.Contains("INT") && long.TryParse(input, out long l)) return l;
            return input.Trim();
        }

        private SQLiteConnection OpenConnection()
        {
            var conn = new SQLiteConnection(_connStr);
            conn.Open();
            using (var pragma = new SQLiteCommand("PRAGMA foreign_keys = ON;", conn)) pragma.ExecuteNonQuery();
            return conn;
        }
    }
}
