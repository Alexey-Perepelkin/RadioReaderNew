using System.ComponentModel;

namespace ReaderRadio.Core
{
    /// <summary>
    /// Нормы и диапазоны параметров ТО для конкретной модели радиостанции.
    /// Используется для проверки замеров и автогенерации протокола.
    /// </summary>
    /// <remarks>
    /// • Для чего нужен: Хранит минимальные и максимальные допуски электрических параметров для автопроверки ТО.
    /// • Откуда берёт данные: Из таблицы ModelParameterNorms в SQLite.
    /// • Куда передаёт данные: Передаётся в MenuMaintenance.cs для оценки годности радиостанции при замере.
    /// </remarks>
    [Table("ModelParameterNorms")]
    public class ModelParameterNorm
    {
        [DisplayName("ID")]
        public int Id { get; set; }

        [DisplayName("ID модели")]
        public int RadioModelId { get; set; }

        // Диапазоны мощности TX (Вт)
        [DisplayName("Мощность TX ном мин")]
        public double TxPowerNominalMin { get; set; }

        [DisplayName("Мощность TX ном макс")]
        public double TxPowerNominalMax { get; set; }

        [DisplayName("Мощность TX макс мин")]
        public double TxPowerHighMin { get; set; }

        [DisplayName("Мощность TX макс макс")]
        public double TxPowerHighMax { get; set; }

        // Отклонение частоты (Гц)
        [DisplayName("Отклонение частоты мин")]
        public double FrequencyDeviationMin { get; set; }

        [DisplayName("Отклонение частоты макс")]
        public double FrequencyDeviationMax { get; set; }

        // КНИ TX (%)
        [DisplayName("КНИ TX мин")]
        public double TxThdMin { get; set; }

        [DisplayName("КНИ TX макс")]
        public double TxThdMax { get; set; }

        // Модуляционный вход (мВ)
        [DisplayName("Модуляция вход мин")]
        public double ModInputMin { get; set; }

        [DisplayName("Модуляция вход макс")]
        public double ModInputMax { get; set; }

        // Девиация (кГц)
        [DisplayName("Девиация мин")]
        public double MaxDeviationMin { get; set; }

        [DisplayName("Девиация макс")]
        public double MaxDeviationMax { get; set; }

        // Чувствительность RX (мкВ)
        [DisplayName("Чувствительность RX мин")]
        public double RxSensitivityMin { get; set; }

        [DisplayName("Чувствительность RX макс")]
        public double RxSensitivityMax { get; set; }

        // Выходная мощность RX (В) и фиксированная строка (Вт)
        [DisplayName("Мощность НЧ RX В мин")]
        public double RxAudioPowerVMin { get; set; }

        [DisplayName("Мощность НЧ RX В макс")]
        public double RxAudioPowerVMax { get; set; }

        [DisplayName("Мощность НЧ RX Вт по умолчанию")]
        public string RxAudioPowerWDefault { get; set; } = ">0,5";

        // Избирательность (дБ)
        [DisplayName("Избирательность дБ по умолчанию")]
        public string SelectivityDbDefault { get; set; } = "71";

        // КНИ RX (%)
        [DisplayName("КНИ RX мин")]
        public double RxThdMin { get; set; }

        [DisplayName("КНИ RX макс")]
        public double RxThdMax { get; set; }

        // Шумоподавитель (мкВ)
        [DisplayName("Шумоподавитель мин")]
        public double SquelchMin { get; set; }

        [DisplayName("Шумоподавитель макс")]
        public double SquelchMax { get; set; }

        // Токи потребления
        [DisplayName("Ток дежурный мА по умолчанию")]
        public string StandbyCurrentMaDefault { get; set; } = "50";

        [DisplayName("Ток приём мА мин")]
        public double RxCurrentMaMin { get; set; }

        [DisplayName("Ток приём мА макс")]
        public double RxCurrentMaMax { get; set; }

        // Сигнализация разряда АКБ (В)
        [DisplayName("Сигнализация АКБ В по умолчанию")]
        public string LowBatteryAlarmVDefault { get; set; } = "5,8";
    }
}
