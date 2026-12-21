using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using ReaderRadio.Core;
using ReaderRadio.Devices;

namespace ReaderRadio.Services
{
    /// <summary>
    /// Назначение: Проверка считанных частот радиостанции на соответствие разрешённым частотам владельца или службы.
    /// Откуда берёт данные: Принимает карточку RadioRecord, результат чтения ReadRadioResult и справочники из Core.Database.
    /// Куда передаёт данные: Возвращает список текстовых предупреждений в RadioReadAndSaveService и UI.
    /// </summary>
    internal sealed class FrequencyCheckService
    {
        private readonly Database _db;

        public FrequencyCheckService(Database db)
        {
            _db = db ?? throw new ArgumentNullException(nameof(db));
        }

        public List<string> Check(RadioRecord radio, ReadRadioResult result)
        {
            var warnings = new List<string>();
            if (radio == null || !radio.OwnerId.HasValue || result?.Channels == null)
                return warnings;

            var owner = _db.GetById<Owner>(radio.OwnerId.Value);
            if (owner == null) return warnings;

            var enterprise = _db.GetById<Enterprise>(owner.EnterpriseId);
            int? serviceId = enterprise?.ServiceId;

            var allowed = _db.GetAll<AllowedFrequency>()
                .Where(f => (f.OwnerId.HasValue && f.OwnerId.Value == owner.Id) ||
                            (serviceId.HasValue && f.ServiceId.HasValue && f.ServiceId.Value == serviceId.Value))
                .ToList();

            if (allowed.Count == 0) return warnings;

            foreach (var ch in result.Channels)
            {
                if (ch.RxFrequency <= 0) continue;

                bool ok = allowed.Any(a =>
                    Math.Abs(ParseFreq(a.RxFrequency) - ch.RxFrequency) < 0.0005 ||
                    Math.Abs(ParseFreq(a.TxFrequency) - ch.RxFrequency) < 0.0005);

                if (!ok)
                    warnings.Add($"Канал {ch.ChannelNumber}: частота RX {ch.RxFrequency:F4} МГц отсутствует в разрешённых.");
            }

            return warnings;
        }

        private static double ParseFreq(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return 0;
            return double.TryParse(text.Trim().Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out double v) ? v : 0;
        }
    }
}
