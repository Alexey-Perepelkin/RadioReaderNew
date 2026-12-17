using System;
using System.Collections.Generic;
using System.Data.SQLite;
using ReaderRadio.Models;
using ReaderRadio.Utils;

namespace ReaderRadio.Data.Repositories
{
    public class FrequencyHistoryRepository : BaseRepository
    {
        public FrequencyHistoryRepository(DatabaseContext context) : base(context) { }

        public void Add(int radioId, List<RadioChannel> channels, string comment = "")
        {
            using (var conn = Context.CreateConnection())
            using (var cmd = new SQLiteCommand(
                "INSERT INTO RadioFrequencyHistory (RadioId, RecordedDate, ChannelsJson, Comment) VALUES (@rid, @date, @json, @comment);", conn))
            {
                cmd.Parameters.AddWithValue("@rid", radioId);
                cmd.Parameters.AddWithValue("@date", DateTime.Now.ToString("o"));
                cmd.Parameters.AddWithValue("@json", JsonHelper.Serialize(channels ?? new List<RadioChannel>()));
                cmd.Parameters.AddWithValue("@comment", comment ?? string.Empty);
                cmd.ExecuteNonQuery();
            }
        }

        public List<RadioFrequencyHistory> GetByRadioId(int radioId)
        {
            var list = new List<RadioFrequencyHistory>();
            using (var conn = Context.CreateConnection())
            using (var cmd = new SQLiteCommand("SELECT * FROM RadioFrequencyHistory WHERE RadioId = @rid ORDER BY Id DESC;", conn))
            {
                cmd.Parameters.AddWithValue("@rid", radioId);
                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        list.Add(new RadioFrequencyHistory
                        {
                            Id = Convert.ToInt32(r["Id"]),
                            RadioId = Convert.ToInt32(r["RadioId"]),
                            RecordedDate = ParseDate(r["RecordedDate"]) ?? DateTime.MinValue,
                            Channels = JsonHelper.Deserialize<List<RadioChannel>>(r["ChannelsJson"]?.ToString()),
                            Comment = r["Comment"]?.ToString() ?? string.Empty
                        });
                    }
                }
            }
            return list;
        }
    }
}
