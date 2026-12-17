using System;
using System.Data.SQLite;
using ReaderRadio.Models;

namespace ReaderRadio.Data.Repositories
{
    public class InvoiceRepository : BaseRepository
    {
        public InvoiceRepository(DatabaseContext context) : base(context) { }

        /// <summary>
        /// Проводит накладную (приемку или выдачу) в одной транзакции:
        /// сохраняет шапку, позиции и автоматически обновляет статус и владельца у радиостанций.
        /// </summary>
        public int SaveInvoice(Invoice invoice)
        {
            if (invoice == null) throw new ArgumentNullException(nameof(invoice));

            using (var conn = Context.CreateConnection())
            using (var tx = conn.BeginTransaction())
            {
                try
                {
                    // 1. Сохраняем шапку накладной
                    using (var cmd = new SQLiteCommand(@"
                        INSERT INTO Invoices (InvoiceNumber, InvoiceDate, Type, OwnerId, EmployeeId, Comment)
                        VALUES (@num, @date, @type, @owner, @emp, @comment);
                        SELECT last_insert_rowid();", conn))
                    {
                        cmd.Parameters.AddWithValue("@num", invoice.InvoiceNumber);
                        cmd.Parameters.AddWithValue("@date", invoice.InvoiceDate.ToString("o"));
                        cmd.Parameters.AddWithValue("@type", (int)invoice.Type);
                        cmd.Parameters.AddWithValue("@owner", (object)invoice.OwnerId ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@emp", (object)invoice.EmployeeId ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@comment", invoice.Comment ?? string.Empty);
                        invoice.Id = Convert.ToInt32(cmd.ExecuteScalar());
                    }

                    // 2. Сохраняем строки накладной и обновляем карточки раций
                    RadioStatus newStatus = invoice.Type == InvoiceType.Acceptance
                        ? RadioStatus.InStock
                        : RadioStatus.InUse;

                    foreach (var item in invoice.Items)
                    {
                        item.InvoiceId = invoice.Id;

                        using (var itemCmd = new SQLiteCommand(@"
                            INSERT INTO InvoiceItems (InvoiceId, RadioId, Completeness, Comment)
                            VALUES (@invId, @radioId, @comp, @comment);", conn))
                        {
                            itemCmd.Parameters.AddWithValue("@invId", item.InvoiceId);
                            itemCmd.Parameters.AddWithValue("@radioId", item.RadioId);
                            itemCmd.Parameters.AddWithValue("@comp", item.Completeness ?? string.Empty);
                            itemCmd.Parameters.AddWithValue("@comment", item.Comment ?? string.Empty);
                            itemCmd.ExecuteNonQuery();
                        }

                        using (var radioCmd = new SQLiteCommand(
                            "UPDATE Radios SET Status = @status, OwnerId = COALESCE(@owner, OwnerId) WHERE Id = @radioId;", conn))
                        {
                            radioCmd.Parameters.AddWithValue("@status", (int)newStatus);
                            radioCmd.Parameters.AddWithValue("@owner", (object)invoice.OwnerId ?? DBNull.Value);
                            radioCmd.Parameters.AddWithValue("@radioId", item.RadioId);
                            radioCmd.ExecuteNonQuery();
                        }
                    }

                    tx.Commit();
                    return invoice.Id;
                }
                catch
                {
                    tx.Rollback();
                    throw;
                }
            }
        }
    }
}
