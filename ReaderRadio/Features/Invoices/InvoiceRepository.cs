using System;
using System.Data.SQLite;
using ReaderRadio.Models;

namespace ReaderRadio.Data.Repositories
{
    /// <summary>Репозиторий журнала накладных.</summary>
    public class InvoiceRepository : BaseRepository
    {
        public InvoiceRepository(DatabaseContext context) : base(context, "Invoices") { }

        /// <summary>Проводит накладную в одной транзакции (шапка, строки и статусы раций).</summary>
        public int SaveInvoice(Invoice invoice)
        {
            if (invoice == null) throw new ArgumentNullException(nameof(invoice));

            string sqlInsertInvoice = SqlQueryLoader.Load(FeatureName, "InsertInvoice");
            string sqlInsertItem = SqlQueryLoader.Load(FeatureName, "InsertInvoiceItem");
            string sqlUpdateRadio = SqlQueryLoader.Load(FeatureName, "UpdateRadioByInvoice");

            using (var conn = Context.CreateConnection())
            using (var tx = conn.BeginTransaction())
            {
                try
                {
                    using (var cmd = new SQLiteCommand(sqlInsertInvoice, conn))
                    {
                        cmd.Parameters.AddWithValue("@num", invoice.InvoiceNumber);
                        cmd.Parameters.AddWithValue("@date", invoice.InvoiceDate.ToString("o"));
                        cmd.Parameters.AddWithValue("@type", (int)invoice.Type);
                        cmd.Parameters.AddWithValue("@owner", (object)invoice.OwnerId ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@emp", (object)invoice.EmployeeId ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@comment", invoice.Comment ?? string.Empty);
                        invoice.Id = Convert.ToInt32(cmd.ExecuteScalar());
                    }

                    RadioStatus newStatus = invoice.Type == InvoiceType.Acceptance ? RadioStatus.InStock : RadioStatus.InUse;

                    foreach (var item in invoice.Items)
                    {
                        item.InvoiceId = invoice.Id;

                        using (var itemCmd = new SQLiteCommand(sqlInsertItem, conn))
                        {
                            itemCmd.Parameters.AddWithValue("@invId", item.InvoiceId);
                            itemCmd.Parameters.AddWithValue("@radioId", item.RadioId);
                            itemCmd.Parameters.AddWithValue("@comp", item.Completeness ?? string.Empty);
                            itemCmd.Parameters.AddWithValue("@comment", item.Comment ?? string.Empty);
                            itemCmd.ExecuteNonQuery();
                        }

                        using (var radioCmd = new SQLiteCommand(sqlUpdateRadio, conn))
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
