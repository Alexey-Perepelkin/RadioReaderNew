using System;

namespace ReaderRadio.Models
{
    /// <summary>
    /// Протокол замера технических параметров радиостанции и состояния комплекта (по форме таблицы).
    /// </summary>
    public class RadioMeasurement
    {
        public int Id { get; set; }

        /// <summary>Внешний ключ на радиостанцию (RadioRecord.Id).</summary>
        public int RadioId { get; set; }

        /// <summary>Дата и время проведения замера.</summary>
        public DateTime MeasuredDate { get; set; }

        // --- Блок 1: АКБ ---
        /// <summary>Серия, № АКБ.</summary>
        public string BatterySerial { get; set; }

        /// <summary>Остаточная ёмкость АКБ, %.</summary>
        public string BatteryCapacityPercent { get; set; }

        // --- Блок 2: Параметры передатчика ---
        /// <summary>Выходная мощность передатчика: Номинальная (низкая), Вт.</summary>
        public string TxPowerNominal { get; set; }

        /// <summary>Выходная мощность передатчика: Повышенная (высокая), Вт.</summary>
        public string TxPowerHigh { get; set; }

        /// <summary>Отклонение частоты от номинала, Гц.</summary>
        public string FrequencyDeviationHz { get; set; }

        /// <summary>КНИ передатчика, %.</summary>
        public string TxThdPercent { get; set; }

        /// <summary>Чувствительность модуляционного входа, мВ.</summary>
        public string ModInputSensitivityMv { get; set; }

        /// <summary>Максимальная девиация частоты, кГц.</summary>
        public string MaxDeviationKhz { get; set; }

        // --- Блок 3: Параметры приёмника ---
        /// <summary>Чувствительность приёмника, мкВ.</summary>
        public string RxSensitivityUv { get; set; }

        /// <summary>Выходная мощность приёмника НЧ, В.</summary>
        public string RxAudioPowerV { get; set; }

        /// <summary>Выходная мощность приёмника НЧ, Вт (например: ">0,5").</summary>
        public string RxAudioPowerW { get; set; }

        /// <summary>Избирательность по соседнему каналу, дБ (например: "71").</summary>
        public string SelectivityDb { get; set; }

        /// <summary>КНИ приёмника, %.</summary>
        public string RxThdPercent { get; set; }

        /// <summary>Порог срабатывания шумоподавителя (SQL), мкВ.</summary>
        public string SquelchThresholdUv { get; set; }

        // --- Блок 4: Потребляемый ток и сигнализация ---
        /// <summary>Ток "Дежурный приём", мА.</summary>
        public string StandbyCurrentMa { get; set; }

        /// <summary>Ток "Режим приём", мА.</summary>
        public string RxCurrentMa { get; set; }

        /// <summary>Ток "Передача" (высокая мощность), А.</summary>
        public string TxCurrentHighA { get; set; }

        /// <summary>Сигнализация разряда АКБ, В (например: "5.8").</summary>
        public string LowBatteryAlarmV { get; set; }

        // --- Блок 5: Аксессуары (при наличии) ---
        /// <summary>Состояние ЗУ (испр / неиспр / отсутствует).</summary>
        public string ChargerStatus { get; set; }

        /// <summary>Состояние манипулятора / тангенты (испр / неиспр / отсутствует).</summary>
        public string SpeakerMicStatus { get; set; }

        /// <summary>Общий вердикт: годна (true) или требуется ремонт (false).</summary>
        public bool IsPassed { get; set; }

        /// <summary>Примечание.</summary>
        public string Comment { get; set; }

        public RadioMeasurement()
        {
            MeasuredDate = DateTime.Now;
            BatterySerial = string.Empty;
            BatteryCapacityPercent = string.Empty;
            TxPowerNominal = string.Empty;
            TxPowerHigh = string.Empty;
            FrequencyDeviationHz = string.Empty;
            TxThdPercent = string.Empty;
            ModInputSensitivityMv = string.Empty;
            MaxDeviationKhz = string.Empty;
            RxSensitivityUv = string.Empty;
            RxAudioPowerV = string.Empty;
            RxAudioPowerW = string.Empty;
            SelectivityDb = string.Empty;
            RxThdPercent = string.Empty;
            SquelchThresholdUv = string.Empty;
            StandbyCurrentMa = string.Empty;
            RxCurrentMa = string.Empty;
            TxCurrentHighA = string.Empty;
            LowBatteryAlarmV = string.Empty;
            ChargerStatus = string.Empty;
            SpeakerMicStatus = string.Empty;
            IsPassed = true;
            Comment = string.Empty;
        }
    }
}
