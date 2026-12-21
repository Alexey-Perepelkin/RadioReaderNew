using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SQLite;
using ReaderRadio.Devices;
using ReaderRadio.Models;
using ReaderRadio.Utils;

namespace ReaderRadio.Data.Repositories
{
    /// <summary>Репозиторий журнала истории прошитых частот и каналов.</summary>
    public class FrequencyHistoryRepository : BaseRepository
    {
        public FrequencyHistoryRepository(DatabaseContext context) : base(context, "Radios.History") { }


        /// <summary>Сохраняет снимок каналов в журнал истории.</summary>
        public void Add(int radioId, List<RadioChannel> channels, string comment = "")
        {
            ExecuteFromSql("InsertFrequencyHistory",
                new SQLiteParameter("@rid", radioId),
                new SQLiteParameter("@date", DateTime.Now.ToString("o")),
                new SQLiteParameter("@json", JsonHelper.Serialize(channels ?? new List<RadioChannel>())),
                new SQLiteParameter("@comment", comment ?? string.Empty));
        }

        /// <summary>Возвращает историю частот по Id радиостанции.</summary>
        public List<RadioFrequencyHistory> GetByRadioId(int radioId)
        {
            return QueryFromSql("GetFrequencyHistoryByRadio", Map, new SQLiteParameter("@rid", radioId));
        }

        public RadioFrequencyHistory Map(IDataRecord r) => new RadioFrequencyHistory
        {
            Id = Convert.ToInt32(r["Id"]),
            RadioId = Convert.ToInt32(r["RadioId"]),
            RecordedDate = ParseDate(r["RecordedDate"]) ?? DateTime.MinValue,
            Channels = JsonHelper.Deserialize<List<RadioChannel>>(r["ChannelsJson"]?.ToString()),
            Comment = r["Comment"]?.ToString() ?? string.Empty
        };

        internal void Add(int radioId, List<ReadChannelInfo> channels, string v)
        {
            throw new NotImplementedException();
        }
    }
}
