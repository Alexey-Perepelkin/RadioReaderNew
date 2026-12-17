using System;
using System.Collections.Generic;
using System.Data.SQLite;
using ReaderRadio.Models;
using ReaderRadio.Utils;

namespace ReaderRadio.Data.Repositories
{
    public class RadioRepository : BaseRepository
    {
        public RadioRepository(DatabaseContext context) : base(context) { }

        public RadioRecord GetBySerialNumber(string serialNumber)
        {
            if (string.IsNullOrWhiteSpace(serialNumber)) return null;

            using (var conn = Context.CreateConnection())
            using (var cmd = new SQLiteCommand("SELECT * FROM Radios WHERE SerialNumber = @sn LIMIT 1;", conn))
            {
                cmd.Parameters.AddWithValue("@sn", serialNumber.Trim());
                using (var reader = cmd.ExecuteReader())
                    return reader.Read() ? Map(reader) : null;
            }
        }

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
                    cmd.CommandText = @"INSERT INTO Radios (SerialNumber, InventoryNumber, NetworkId, OsName, RadioModelId, OwnerId, Status, ChannelsJson, LastReadDate, LastMaintenanceDate, Comment)
                                        VALUES (@sn, @inv, @net, @os, @model, @owner, @status, @json, @read, @maint, @comment);
                                        SELECT last_insert_rowid();";
                    radio.Id = Convert.ToInt32(cmd.ExecuteScalar());
                }
                else
                {
                    radio.Id = existing.Id;
                    cmd.Parameters.AddWithValue("@id", radio.Id);
                    cmd.CommandText = @"UPDATE Radios SET InventoryNumber=@inv, NetworkId=@net, OsName=@os, RadioModelId=@model, OwnerId=@owner, Status=@status, ChannelsJson=@json, LastReadDate=@read, LastMaintenanceDate=@maint, Comment=@comment WHERE Id=@id;";
                    cmd.ExecuteNonQuery();
                }

                return radio.Id;
            }
        }

        private RadioRecord Map(SQLiteDataReader r) => new RadioRecord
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
