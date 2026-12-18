using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SQLite;
using System.Globalization;

namespace ReaderRadio.Data.Repositories
{
    /// <summary>
    /// Базовый класс для всех репозиториев с общими методами работы с БД и загрузкой SQL-файлов.
    /// </summary>
    public abstract class BaseRepository
    {
        protected readonly DatabaseContext Context;
        protected readonly string FeatureName;

        /// <summary>
        /// Стандартный конструктор (для совместимости с существующими репозиториями).
        /// </summary>
        protected BaseRepository(DatabaseContext context)
        {
            Context = context ?? throw new ArgumentNullException(nameof(context));
        }

        /// <summary>
        /// Конструктор с привязкой к папке сущности (Features/{featureName}/Sql/).
        /// </summary>
        protected BaseRepository(DatabaseContext context, string featureName) : this(context)
        {
            FeatureName = featureName;
        }

        /// <summary>
        /// Выполняет SELECT-запрос из файла Features/{FeatureName}/Sql/{sqlName}.sql.
        /// </summary>
        public List<T> QueryFromSql<T>(string sqlName, Func<IDataRecord, T> mapper, params SQLiteParameter[] parameters)
        {
            EnsureFeatureName();
            string sql = SqlQueryLoader.Load(FeatureName, sqlName);
            var results = new List<T>();

            using (var conn = Context.CreateConnection())
            using (var cmd = new SQLiteCommand(sql, conn))
            {
                if (parameters != null)
                    cmd.Parameters.AddRange(parameters);

                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        results.Add(mapper(reader));
                    }
                }
            }
            return results;
        }

        /// <summary>
        /// Выполняет INSERT, UPDATE или DELETE запрос из файла Features/{FeatureName}/Sql/{sqlName}.sql.
        /// </summary>
        public int ExecuteFromSql(string sqlName, params SQLiteParameter[] parameters)
        {
            EnsureFeatureName();
            string sql = SqlQueryLoader.Load(FeatureName, sqlName);

            using (var conn = Context.CreateConnection())
            using (var cmd = new SQLiteCommand(sql, conn))
            {
                if (parameters != null)
                    cmd.Parameters.AddRange(parameters);

                return cmd.ExecuteNonQuery();
            }
        }

        private void EnsureFeatureName()
        {
            if (string.IsNullOrWhiteSpace(FeatureName))
                throw new InvalidOperationException("Для вызова .sql файлов необходимо передать имя папки сущности (featureName) в конструктор BaseRepository.");
        }

        protected DateTime? ParseDate(object value)
        {
            string str = value?.ToString();
            if (string.IsNullOrWhiteSpace(str)) return null;

            return DateTime.TryParse(str, null, DateTimeStyles.RoundtripKind, out DateTime dt)
                ? dt
                : (DateTime?)null;
        }

        protected string ToDbDate(DateTime? date)
        {
            return date.HasValue ? date.Value.ToString("o") : null;
        }
    }
}
