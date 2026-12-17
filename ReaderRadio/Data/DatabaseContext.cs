using System;
using System.Data.SQLite;
using System.IO;
using ReaderRadio.Data.Schema;

namespace ReaderRadio.Data
{
    /// <summary>
    /// Контекст подключения к базе данных SQLite и координатор инициализации схемы.
    /// </summary>
    public class DatabaseContext
    {
        private readonly string _connectionString;

        public DatabaseContext(string databasePath)
        {
            if (string.IsNullOrWhiteSpace(databasePath))
                throw new ArgumentException("Путь к файлу базы данных не может быть пустым.", nameof(databasePath));

            string directory = Path.GetDirectoryName(databasePath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            _connectionString = $"Data Source={databasePath};Version=3;";
        }

        public SQLiteConnection CreateConnection()
        {
            var connection = new SQLiteConnection(_connectionString);
            connection.Open();

            using (var cmd = new SQLiteCommand("PRAGMA foreign_keys = ON;", connection))
            {
                cmd.ExecuteNonQuery();
            }

            return connection;
        }

        /// <summary>
        /// Развертывает все модули таблиц в рамках одной транзакции.
        /// Важен порядок вызова: сначала справочники (Organization -> Radio), затем зависимые таблицы.
        /// </summary>
        public void Initialize()
        {
            using (var connection = CreateConnection())
            using (var transaction = connection.BeginTransaction())
            {
                try
                {
                    ExecuteSql(connection, OrganizationSchema.GetSql());
                    ExecuteSql(connection, RadioSchema.GetSql());
                    ExecuteSql(connection, InvoiceSchema.GetSql());
                    ExecuteSql(connection, MaintenanceSchema.GetSql());

                    transaction.Commit();
                }
                catch
                {
                    transaction.Rollback();
                    throw;
                }
            }
        }

        private void ExecuteSql(SQLiteConnection connection, string sql)
        {
            using (var cmd = new SQLiteCommand(sql, connection))
            {
                cmd.ExecuteNonQuery();
            }
        }
    }
}
