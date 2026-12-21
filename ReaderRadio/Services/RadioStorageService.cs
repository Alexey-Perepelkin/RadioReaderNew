using System;
using System.Linq;
using ReaderRadio.Core;
using ReaderRadio.Devices;

namespace ReaderRadio.Services
{
    /// <summary>
    /// Назначение: Маппинг считанных каналов драйвера (ReadChannelInfo) в модели БД (Core.RadioChannel) и транзакционное сохранение рации.
    /// Откуда берёт данные: Принимает ReadRadioResult от драйвера и модель RadioModel от RadioModelResolver.
    /// Куда передаёт данные: Сохраняет карточку радиостанции, каналы и историю в SQLite через Core.Database.
    /// </summary>
    internal sealed class RadioStorageService
    {
        private readonly Database _db;

        public RadioStorageService(Database db)
        {
            _db = db ?? throw new ArgumentNullException(nameof(db));
        }

        public RadioRecord Save(ReadRadioResult result, RadioModel model, IRadioReader reader)
        {
            var dbChannels = result.Channels.Select(c =>
            {
                int.TryParse(c.ChannelNumber, out int chNum);
                return new RadioChannel
                {
                    ChannelNumber = chNum,
                    ChannelName = c.ChannelName ?? string.Empty,
                    RxFrequency = c.RxFrequencyText,
                    TxFrequency = c.TxFrequencyText,
                    RxTone = c.SquelchCode ?? string.Empty,
                    TxTone = c.SquelchCode ?? string.Empty
                };
            }).ToList();

            var radio = _db.SaveReadRadioWithChannels(
                result.SerialNumber,
                model.ModelName,
                result.NetworkId,
                dbChannels,
                $"Считано ({reader?.ReaderName})");

            if (!radio.RadioModelId.HasValue)
            {
                radio.RadioModelId = model.Id;
                _db.Update(radio);
            }

            return radio;
        }
    }
}
