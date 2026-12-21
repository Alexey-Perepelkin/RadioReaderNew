using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SQLite;
using System.IO;
using System.Linq;
using System.Reflection;

namespace ReaderRadio.Core
{
    /// <summary>
    /// Вторая часть класса Database: инициализация таблиц, авто-миграция столбцов и бизнес-транзакции.
    /// </summary>
    /// <remarks>
    /// • Для чего нужен: Создаёт БД из CreateTables.sql, добавляет новые колонки и проводит накладные, замеры ТО и считывание раций.
    /// • Откуда берёт данные: Из встроенного ресурса CreateTables.sql и моделей сущностей.
    /// • Куда передаёт данные: Записывает транзакции в SQLite и возвращает историю сотрудника в ConsoleUI.
    /// </remarks>
    public partial class Database
    {
        private void Initialize()
        {
            var asm = System.Reflection.Assembly.GetExecutingAssembly();
            string resName = asm.GetManifestResourceNames().FirstOrDefault(n => n.EndsWith("CreateTables.sql", StringComparison.OrdinalIgnoreCase))
                ?? throw new InvalidOperationException("CreateTables.sql не найден. Выставьте Build Action = Embedded Resource.");

            string sql;
            using (var stream = asm.GetManifestResourceStream(resName))
            using (var reader = new StreamReader(stream))
                sql = reader.ReadToEnd();

            using (var conn = CreateConnection())
            {
                using (var cmd = new SQLiteCommand(sql, conn)) cmd.ExecuteNonQuery();
                SyncSchemaColumns(conn);
            }
        }

        private void SyncSchemaColumns(SQLiteConnection conn)
        {
            var types = System.Reflection.Assembly.GetExecutingAssembly().GetTypes().Where(t => t.GetCustomAttribute<TableAttribute>() != null);
            foreach (var type in types)
            {
                string table = GetTableName(type);
                var existing = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                using (var cmd = new SQLiteCommand($"PRAGMA table_info([{table}]);", conn))
                using (var r = cmd.ExecuteReader())
                    while (r.Read()) existing.Add(r["name"].ToString());

                if (existing.Count == 0) continue;

                foreach (var p in GetMappedProperties(type).Where(p => !existing.Contains(p.Name)))
                {
                    Type t = Nullable.GetUnderlyingType(p.PropertyType) ?? p.PropertyType;
                    string sqlType = (t == typeof(int) || t == typeof(long) || t == typeof(bool) || t.IsEnum) ? "INTEGER"
                                   : (t == typeof(double) || t == typeof(float) || t == typeof(decimal)) ? "REAL" : "TEXT";
                    using (var alter = new SQLiteCommand($"ALTER TABLE [{table}] ADD COLUMN [{p.Name}] {sqlType};", conn))
                        alter.ExecuteNonQuery();
                }
            }
        }

        public int SaveInvoiceTransaction(Invoice invoice)
        {
            using (var conn = CreateConnection())
            using (var tx = conn.BeginTransaction())
            {
                try
                {
                    using (var cmd = new SQLiteCommand(
                        "INSERT INTO Invoices (InvoiceNumber, InvoiceDate, Type, OwnerId, EmployeeId, Comment) VALUES (@n, @d, @t, @o, @e, @c); SELECT last_insert_rowid();", conn))
                    {
                        cmd.Parameters.AddWithValue("@n", invoice.InvoiceNumber ?? "");
                        cmd.Parameters.AddWithValue("@d", invoice.InvoiceDate.ToString("o"));
                        cmd.Parameters.AddWithValue("@t", (int)invoice.Type);
                        cmd.Parameters.AddWithValue("@o", (object)invoice.OwnerId ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@e", (object)invoice.EmployeeId ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@c", invoice.Comment ?? "");
                        invoice.Id = Convert.ToInt32(cmd.ExecuteScalar());
                    }

                    RadioStatus status = invoice.Type == InvoiceType.Acceptance ? RadioStatus.InStock : RadioStatus.InUse;
                    int? empId = invoice.Type == InvoiceType.Issuance ? invoice.EmployeeId : null;

                    foreach (var item in invoice.Items)
                    {
                        item.InvoiceId = invoice.Id;
                        using (var ic = new SQLiteCommand("INSERT INTO InvoiceItems (InvoiceId, RadioId, Completeness, Comment) VALUES (@i, @r, @cp, @cm);", conn))
                        {
                            ic.Parameters.AddWithValue("@i", item.InvoiceId);
                            ic.Parameters.AddWithValue("@r", item.RadioId);
                            ic.Parameters.AddWithValue("@cp", item.Completeness ?? "");
                            ic.Parameters.AddWithValue("@cm", item.Comment ?? "");
                            ic.ExecuteNonQuery();
                        }
                        using (var rc = new SQLiteCommand("UPDATE Radios SET Status = @s, OwnerId = COALESCE(@o, OwnerId), EmployeeId = @e WHERE Id = @r;", conn))
                        {
                            rc.Parameters.AddWithValue("@s", (int)status);
                            rc.Parameters.AddWithValue("@o", (object)invoice.OwnerId ?? DBNull.Value);
                            rc.Parameters.AddWithValue("@e", (object)empId ?? DBNull.Value);
                            rc.Parameters.AddWithValue("@r", item.RadioId);
                            rc.ExecuteNonQuery();
                        }
                    }
                    tx.Commit();
                    return invoice.Id;
                }
                catch { tx.Rollback(); throw; }
            }
        }

        public int SaveMeasurementTransaction(RadioMeasurement m)
        {
            int id = Insert(m);
            using (var conn = CreateConnection())
            using (var cmd = new SQLiteCommand("UPDATE Radios SET LastMaintenanceDate = @d, Status = CASE WHEN @p = 0 THEN @rep ELSE Status END WHERE Id = @r;", conn))
            {
                cmd.Parameters.AddWithValue("@d", m.MeasuredDate.ToString("o"));
                cmd.Parameters.AddWithValue("@p", m.IsPassed ? 1 : 0);
                cmd.Parameters.AddWithValue("@rep", (int)RadioStatus.InRepair);
                cmd.Parameters.AddWithValue("@r", m.RadioId);
                cmd.ExecuteNonQuery();
            }
            return id;
        }

        public RadioRecord SaveReadRadioWithChannels(string serialNumber, string modelText, string networkNumber, List<RadioChannel> channels, string comment = "Считывание с рации")
        {
            var radio = GetAll<RadioRecord>().FirstOrDefault(r => r.SerialNumber.Equals(serialNumber?.Trim(), StringComparison.OrdinalIgnoreCase));
            if (radio == null)
            {
                radio = new RadioRecord { SerialNumber = serialNumber?.Trim() ?? "", ModelText = modelText ?? "", NetworkNumber = networkNumber ?? "", Comment = comment };
                Insert(radio);
            }
            else
            {
                if (!string.IsNullOrWhiteSpace(modelText)) radio.ModelText = modelText;
                if (!string.IsNullOrWhiteSpace(networkNumber)) radio.NetworkNumber = networkNumber;
                Update(radio);
            }

            if (channels != null && channels.Count > 0)
            {
                using (var conn = CreateConnection())
                using (var tx = conn.BeginTransaction())
                {
                    using (var del = new SQLiteCommand("DELETE FROM RadioChannels WHERE RadioId = @r;", conn))
                    {
                        del.Parameters.AddWithValue("@r", radio.Id);
                        del.ExecuteNonQuery();
                    }
                    foreach (var ch in channels)
                    {
                        ch.RadioId = radio.Id;
                        using (var ins = new SQLiteCommand("INSERT INTO RadioChannels (RadioId, ChannelNumber, ChannelName, RxFrequency, TxFrequency, RxTone, TxTone) VALUES (@r, @n, @nm, @rx, @tx, @rxt, @txt);", conn))
                        {
                            ins.Parameters.AddWithValue("@r", ch.RadioId);
                            ins.Parameters.AddWithValue("@n", ch.ChannelNumber);
                            ins.Parameters.AddWithValue("@nm", ch.ChannelName ?? "");
                            ins.Parameters.AddWithValue("@rx", ch.RxFrequency ?? "");
                            ins.Parameters.AddWithValue("@tx", ch.TxFrequency ?? "");
                            ins.Parameters.AddWithValue("@rxt", ch.RxTone ?? "");
                            ins.Parameters.AddWithValue("@txt", ch.TxTone ?? "");
                            ins.ExecuteNonQuery();
                        }
                    }
                    string snap = string.Join("; ", channels.Select(c => $"CH{c.ChannelNumber}: RX={c.RxFrequency} TX={c.TxFrequency}"));
                    using (var hist = new SQLiteCommand("INSERT INTO RadioFrequencyHistory (RadioId, RecordedDate, ChannelsSnapshot, Comment) VALUES (@r, @d, @s, @c);", conn))
                    {
                        hist.Parameters.AddWithValue("@r", radio.Id);
                        hist.Parameters.AddWithValue("@d", DateTime.Now.ToString("o"));
                        hist.Parameters.AddWithValue("@s", snap);
                        hist.Parameters.AddWithValue("@c", comment ?? "");
                        hist.ExecuteNonQuery();
                    }
                    tx.Commit();
                }
            }
            return radio;
        }

        public DataTable GetEmployeeRadioHistory(int employeeId) =>
            QueryTable(@"SELECT substr(i.InvoiceDate,1,10) AS [Дата], CASE i.Type WHEN 1 THEN 'Приёмка' ELSE 'Выдача' END AS [Операция],
i.InvoiceNumber AS [Накладная], r.SerialNumber AS [Серийный №], COALESCE(NULLIF(r.ModelText,''), rm.ModelName, '—') AS [Модель],
r.InventoryNumber AS [Инв. №], ii.Completeness AS [Комплектность]
FROM Invoices i JOIN InvoiceItems ii ON ii.InvoiceId=i.Id JOIN Radios r ON r.Id=ii.RadioId LEFT JOIN RadioModels rm ON rm.Id=r.RadioModelId
WHERE i.EmployeeId = @empId ORDER BY i.InvoiceDate DESC;", new SQLiteParameter("@empId", employeeId));
    }
}