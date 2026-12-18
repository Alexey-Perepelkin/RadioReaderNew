using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SQLite;
using System.Linq;
using ReaderRadio.Models;
using ReaderRadio.Utils;

namespace ReaderRadio.Data.Repositories
{
    /// <summary>Репозиторий основного реестра радиостанций.</summary>
    public class RadioRepository : BaseRepository
    {
        public RadioRepository(DatabaseContext context) : base(context, "Radios.Records") { }

        /// <summary>Возвращает карточку радиостанции по серийному номеру.</summary>
        public RadioRecord GetBySerialNumber(string serialNumber)
        {
            if (string.IsNullOrWhiteSpace(serialNumber)) return null;
            return QueryFromSql("GetRadioBySerial", Map, new SQLiteParameter("@sn", serialNumber.Trim())).FirstOrDefault();
        }

        /// <summary>Создаёт или обновляет карточку радиостанции в БД.</summary>
        public int SaveOrUpdate(RadioRecord radio)
        {
            string json = JsonHelper.Serialize(radio.Channels ?? new List<RadioChannel>());
            var existing = GetBySerialNumber(radio.SerialNumber);

            using (var conn = Context.CreateConnection())
            using (var cmd = conn.CreateCommand())
            {
                cmd.Parameters.AddWithValue("@sn", radio.SerialNumber.Trim());
                cmd.Parameters.AddWithValue("@inv", (object)radio.InventoryNumber ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@net", (object)radio.NetworkNumber ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@os", (object)radio.OsName ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@model", radio.RadioModelId);
                cmd.Parameters.AddWithValue("@owner", (object)radio.OwnerId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@status", (int)radio.Status);
                cmd.Parameters.AddWithValue("@json", json);
                cmd.Parameters.AddWithValue("@read", (object)ToDbDate(radio.LastReadDate) ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@maint", (object)ToDbDate(radio.LastMaintenanceDate) ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@comment", (object)radio.Comment ?? DBNull.Value);

                if (existing == null)
                {
                    cmd.CommandText = SqlQueryLoader.Load(FeatureName, "InsertRadio");
                    radio.Id = Convert.ToInt32(cmd.ExecuteScalar());
                }
                else
                {
                    radio.Id = existing.Id;
                    cmd.Parameters.AddWithValue("@id", radio.Id);
                    cmd.CommandText = SqlQueryLoader.Load(FeatureName, "UpdateRadio");
                    cmd.ExecuteNonQuery();
                }

                return radio.Id;
            }
        }

        public RadioRecord Map(IDataRecord r) => new RadioRecord
        {
            Id = Convert.ToInt32(r["Id"]),
            SerialNumber = r["SerialNumber"].ToString(),
            InventoryNumber = r["InventoryNumber"]?.ToString() ?? string.Empty,
            NetworkNumber = r["NetworkId"]?.ToString() ?? string.Empty,
            OsName = r["OsName"]?.ToString() ?? string.Empty,
            RadioModelId = Convert.ToInt32(r["RadioModelId"]),
            OwnerId = r["OwnerId"] == DBNull.Value ? (int?)null : Convert.ToInt32(r["OwnerId"]),
            Status = (RadioStatus)Convert.ToInt32(r["Status"]),
            Channels = JsonHelper.Deserialize<List<RadioChannel>>(r["ChannelsJson"]?.ToString()),
            LastReadDate = ParseDate(r["LastReadDate"]),
            LastMaintenanceDate = ParseDate(r["LastMaintenanceDate"]),
            Comment = r["Comment"]?.ToString() ?? string.Empty
        };
    }
}
