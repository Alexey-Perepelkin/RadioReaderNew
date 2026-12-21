using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.Linq;
using System.Web.Script.Serialization;
using ReaderRadio.Core;
using ReaderRadio.Devices;

namespace ReaderRadio.Services
{
    /// <summary>
    /// Назначение: Сохранение и обновление карточки радиостанции (Radios), её каналов (RadioChannels) и истории частот.
    /// Откуда берёт данные: Принимает ReadRadioResult от драйвера и модель RadioModel от RadioModelResolver.
    /// Куда передаёт данные: Записывает и обновляет строки в SQLite через Core.Database и возвращает RadioRecord.
    /// </summary>
    internal sealed class RadioStorageService
    {
        private readonly Database _db;
        private readonly JavaScriptSerializer _json = new JavaScriptSerializer();

        public RadioStorageService(Database db)
        {
            _db = db ?? throw new ArgumentNullException(nameof(db));
        }

        public RadioRecord SaveRadioData(ReadRadioResult result, RadioModel model, IRadioReader reader)
        {
            string serial = string.IsNullOrWhiteSpace(result.SerialNumber)
                ? $"NO-SN-{DateTime.Now:yyyyMMddHHmmss}"
                : result.SerialNumber.Trim();

            var radio = _db.GetAll<RadioRecord>()
                .FirstOrDefault(r => serial.Equals(r.SerialNumber, StringComparison.OrdinalIgnoreCase));

            if (radio == null)
            {
                radio = new RadioRecord
                {
                    SerialNumber = serial,
                    RadioModelId = model.Id,
                    ModelText = model.ModelName,
                    NetworkNumber = result.NetworkId ?? string.Empty,
                    Status = RadioStatus.InStock,
                    Comment = $"Считано через {reader?.ReaderName}"
                };
                radio.Id = _db.Insert(radio);
            }
            else
            {
                radio.RadioModelId = model.Id;
                radio.ModelText = model.ModelName;
                if (!string.IsNullOrWhiteSpace(result.NetworkId))
                    radio.NetworkNumber = result.NetworkId;
                _db.Update(radio);
            }

            ReplaceChannels(radio.Id, result.Channels);
            AppendHistory(radio.Id, result.Channels);
            return radio;
        }

        private void ReplaceChannels(int radioId, IEnumerable<ReadChannelInfo> channels)
        {
            _db.QueryTable("DELETE FROM RadioChannels WHERE RadioId = @rid;", new SQLiteParameter("@rid", radioId));
            if (channels == null) return;

            foreach (var c in channels)
            {
                int.TryParse(c.ChannelNumber, out int chNum);
                _db.Insert(new RadioChannel
                {
                    RadioId = radioId,
                    ChannelNumber = chNum,
                    ChannelName = c.ChannelName ?? string.Empty,
                    RxFrequency = c.RxFrequencyText,
                    TxFrequency = c.TxFrequencyText,
                    RxTone = c.SquelchCode ?? string.Empty,
                    TxTone = c.SquelchCode ?? string.Empty
                });
            }
        }

        private void AppendHistory(int radioId, IEnumerable<ReadChannelInfo> channels)
        {
            var list = channels?.ToList() ?? new List<ReadChannelInfo>();
            _db.Insert(new RadioFrequencyHistory
            {
                RadioId = radioId,
                RecordedDate = DateTime.Now,
                ChannelsSnapshot = _json.Serialize(list),
                Comment = $"Считано ({list.Count} кан.)"
            });
        }
    }
}
