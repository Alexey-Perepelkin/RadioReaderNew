using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SQLite;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;

namespace ReaderRadio.Core
{
    [AttributeUsage(AttributeTargets.Class)]
    public class TableAttribute : Attribute
    {
        public string Name { get; }
        public TableAttribute(string name) { Name = name; }
    }

    [AttributeUsage(AttributeTargets.Property)]
    public class IgnoreColumnAttribute : Attribute { }

    /// <summary>
    /// Универсальный движок работы с SQLite через Reflection (базовый CRUD и подключение).
    /// </summary>
    /// <remarks>
    /// • Для чего нужен: Открывает соединение с БД и выполняет GetAll, GetById, Insert, Update, Delete для любой модели с [Table].
    /// • Откуда берёт данные: Из файла SQLite по пути DbFilePath.
    /// • Куда передаёт данные: Возвращает модели и DataTable в ConsoleUI и ExcelApiServer.
    /// </remarks>
    public partial class Database
    {
        private readonly string _connectionString;
        public string DbFilePath { get; }

        public Database(string dbFilePath)
        {
            DbFilePath = dbFilePath;
            string dir = Path.GetDirectoryName(Path.GetFullPath(dbFilePath));
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            _connectionString = $"Data Source={dbFilePath};Version=3;Pooling=True;Max Pool Size=100;";
            Initialize();
        }

        public SQLiteConnection CreateConnection()
        {
            var conn = new SQLiteConnection(_connectionString);
            conn.Open();
            using (var cmd = new SQLiteCommand("PRAGMA foreign_keys = ON;", conn))
                cmd.ExecuteNonQuery();
            return conn;
        }

        public List<T> GetAll<T>(string orderBy = "Id") where T : new()
        {
            string table = GetTableName(typeof(T));
            var result = new List<T>();
            using (var conn = CreateConnection())
            using (var cmd = new SQLiteCommand($"SELECT * FROM [{table}] ORDER BY {orderBy};", conn))
            using (var reader = cmd.ExecuteReader())
            {
                while (reader.Read()) result.Add(MapRow<T>(reader));
            }
            return result;
        }

        public T GetById<T>(int id) where T : new()
        {
            string table = GetTableName(typeof(T));
            using (var conn = CreateConnection())
            using (var cmd = new SQLiteCommand($"SELECT * FROM [{table}] WHERE Id = @id LIMIT 1;", conn))
            {
                cmd.Parameters.AddWithValue("@id", id);
                using (var reader = cmd.ExecuteReader())
                    return reader.Read() ? MapRow<T>(reader) : default;
            }
        }

        public int Insert<T>(T entity)
        {
            var type = typeof(T);
            string table = GetTableName(type);
            var props = GetMappedProperties(type).Where(p => !p.Name.Equals("Id", StringComparison.OrdinalIgnoreCase)).ToList();

            string cols = string.Join(", ", props.Select(p => $"[{p.Name}]"));
            string pars = string.Join(", ", props.Select(p => $"@{p.Name}"));
            string sql = $"INSERT INTO [{table}] ({cols}) VALUES ({pars}); SELECT last_insert_rowid();";

            using (var conn = CreateConnection())
            using (var cmd = new SQLiteCommand(sql, conn))
            {
                FillParameters(cmd, entity, props);
                int newId = Convert.ToInt32(cmd.ExecuteScalar());
                type.GetProperty("Id")?.SetValue(entity, newId);
                return newId;
            }
        }

        public void Update<T>(T entity)
        {
            var type = typeof(T);
            string table = GetTableName(type);
            var props = GetMappedProperties(type).Where(p => !p.Name.Equals("Id", StringComparison.OrdinalIgnoreCase)).ToList();

            string setClause = string.Join(", ", props.Select(p => $"[{p.Name}] = @{p.Name}"));
            string sql = $"UPDATE [{table}] SET {setClause} WHERE Id = @Id;";

            using (var conn = CreateConnection())
            using (var cmd = new SQLiteCommand(sql, conn))
            {
                FillParameters(cmd, entity, props);
                cmd.Parameters.AddWithValue("@Id", type.GetProperty("Id")?.GetValue(entity) ?? 0);
                cmd.ExecuteNonQuery();
            }
        }

        public void Delete<T>(int id)
        {
            string table = GetTableName(typeof(T));
            using (var conn = CreateConnection())
            using (var cmd = new SQLiteCommand($"DELETE FROM [{table}] WHERE Id = @id;", conn))
            {
                cmd.Parameters.AddWithValue("@id", id);
                cmd.ExecuteNonQuery();
            }
        }

        public DataTable QueryTable(string sql, params SQLiteParameter[] parameters)
        {
            var dt = new DataTable();
            using (var conn = CreateConnection())
            using (var cmd = new SQLiteCommand(sql, conn))
            {
                if (parameters != null && parameters.Length > 0) cmd.Parameters.AddRange(parameters);
                using (var adapter = new SQLiteDataAdapter(cmd)) adapter.Fill(dt);
            }
            return dt;
        }

        public static string GetTableName(Type type) =>
            type.GetCustomAttribute<TableAttribute>()?.Name ?? throw new InvalidOperationException($"Нет [Table] у {type.Name}");

        public static List<PropertyInfo> GetMappedProperties(Type type) =>
            type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => p.CanRead && p.CanWrite && p.GetCustomAttribute<IgnoreColumnAttribute>() == null).ToList();

        private static void FillParameters<T>(SQLiteCommand cmd, T entity, List<PropertyInfo> props)
        {
            foreach (var p in props)
            {
                object val = p.GetValue(entity);
                if (val == null) cmd.Parameters.AddWithValue($"@{p.Name}", DBNull.Value);
                else if (val is DateTime dt) cmd.Parameters.AddWithValue($"@{p.Name}", dt.ToString("o"));
                else if (val is bool b) cmd.Parameters.AddWithValue($"@{p.Name}", b ? 1 : 0);
                else if (val.GetType().IsEnum) cmd.Parameters.AddWithValue($"@{p.Name}", Convert.ToInt32(val));
                else cmd.Parameters.AddWithValue($"@{p.Name}", val);
            }
        }

        private static T MapRow<T>(IDataRecord record) where T : new()
        {
            var obj = new T();
            var cols = new HashSet<string>(Enumerable.Range(0, record.FieldCount).Select(record.GetName), StringComparer.OrdinalIgnoreCase);

            foreach (var p in GetMappedProperties(typeof(T)))
            {
                if (!cols.Contains(p.Name) || record[p.Name] == DBNull.Value) continue;
                object raw = record[p.Name];
                Type t = Nullable.GetUnderlyingType(p.PropertyType) ?? p.PropertyType;

                if (t == typeof(string)) p.SetValue(obj, raw.ToString());
                else if (t == typeof(int)) p.SetValue(obj, Convert.ToInt32(raw));
                else if (t == typeof(double)) p.SetValue(obj, Convert.ToDouble(raw, CultureInfo.InvariantCulture));
                else if (t == typeof(bool)) p.SetValue(obj, Convert.ToInt32(raw) != 0);
                else if (t == typeof(DateTime) && DateTime.TryParse(raw.ToString(), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var dt)) p.SetValue(obj, dt);
                else if (t.IsEnum) p.SetValue(obj, Enum.ToObject(t, Convert.ToInt32(raw)));
            }
            return obj;
        }
    }
}
