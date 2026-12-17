using System;

namespace ReaderRadio.Models
{
    /// <summary>
    /// Нормы и диапазоны параметров для конкретной модели радиостанции.
    /// Используется для проверки замеров и автогенерации протокола (аналог setParametrsMotorola).
    /// </summary>
    public class ModelParameterNorm
    {
        public int Id { get; set; }

        /// <summary>Внешний ключ на модель радиостанции (RadioModel.Id).</summary>
        public int RadioModelId { get; set; }

        // Диапазоны мощности TX (Вт)
        public double TxPowerNominalMin { get; set; }
        public double TxPowerNominalMax { get; set; }
        public double TxPowerHighMin { get; set; }
        public double TxPowerHighMax { get; set; }

        // Отклонение частоты (Гц)
        public double FrequencyDeviationMin { get; set; }
        public double FrequencyDeviationMax { get; set; }

        // КНИ TX (%)
        public double TxThdMin { get; set; }
        public double TxThdMax { get; set; }

        // Модуляционный вход (мВ)
        public double ModInputMin { get; set; }
        public double ModInputMax { get; set; }

        // Девиация (кГц)
        public double MaxDeviationMin { get; set; }
        public double MaxDeviationMax { get; set; }

        // Чувствительность RX (мкВ)
        public double RxSensitivityMin { get; set; }
        public double RxSensitivityMax { get; set; }

        // Выходная мощность RX (В) и фиксированная строка (Вт)
        public double RxAudioPowerVMin { get; set; }
        public double RxAudioPowerVMax { get; set; }
        public string RxAudioPowerWDefault { get; set; }

        // Избирательность (дБ)
        public string SelectivityDbDefault { get; set; }

        // КНИ RX (%)
        public double RxThdMin { get; set; }
        public double RxThdMax { get; set; }

        // Шумоподавитель (мкВ)
        public double SquelchMin { get; set; }
        public double SquelchMax { get; set; }

        // Токи потребления
        public string StandbyCurrentMaDefault { get; set; }
        public double RxCurrentMaMin { get; set; }
        public double RxCurrentMaMax { get; set; }

        // Сигнализация разряда АКБ (В)
        public string LowBatteryAlarmVDefault { get; set; }

        public ModelParameterNorm()
        {
            RxAudioPowerWDefault = ">0,5";
            SelectivityDbDefault = "71";
            StandbyCurrentMaDefault = "50";
            LowBatteryAlarmVDefault = "5,8";
        }
    }
}
