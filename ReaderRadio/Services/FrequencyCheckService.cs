using System;
using System.Collections.Generic;
using System.Linq;
using ReaderRadio.Data.Repositories;
using ReaderRadio.Models;

namespace ReaderRadio.Services
{
    /// <summary>
    /// Сервис автоматической сверки прошитых частот радиостанции с разрешенными частотами предприятия.
    /// </summary>
    public class FrequencyCheckService
    {
        private readonly LookupRepository _lookupRepo;
        private const double ToleranceMhz = 0.0001; // Допуск 100 Гц при сравнении double

        public FrequencyCheckService(LookupRepository lookupRepo)
        {
            _lookupRepo = lookupRepo ?? throw new ArgumentNullException(nameof(lookupRepo));
        }

        /// <summary>
        /// Проверяет список каналов радиостанции для указанного предприятия.
        /// Возвращает список предупреждений по неразрешенным частотам (если список пуст — всё в норме).
        /// </summary>
        public List<string> ValidateChannels(int enterpriseId, List<RadioChannel> channels)
        {
            var warnings = new List<string>();
            if (channels == null || channels.Count == 0)
                return warnings;

            List<double> allowed = _lookupRepo.GetAllowedFrequenciesByEnterprise(enterpriseId);

            foreach (var ch in channels)
            {
                if (ch.RxFrequency > 0 && !IsFrequencyAllowed(ch.RxFrequency, allowed))
                {
                    warnings.Add($"Канал {ch.ChannelNumber} ({ch.ChannelName}): неразрешенная частота RX {ch.RxFrequency:F4} МГц");
                }

                if (ch.TxFrequency > 0 && !IsFrequencyAllowed(ch.TxFrequency, allowed))
                {
                    warnings.Add($"Канал {ch.ChannelNumber} ({ch.ChannelName}): неразрешенная частота TX {ch.TxFrequency:F4} МГц");
                }
            }

            return warnings;
        }

        private bool IsFrequencyAllowed(double freq, List<double> allowedList)
        {
            return allowedList.Any(a => Math.Abs(a - freq) <= ToleranceMhz);
        }
    }
}
