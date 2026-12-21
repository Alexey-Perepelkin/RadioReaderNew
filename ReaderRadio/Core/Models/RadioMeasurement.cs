using System;
using System.ComponentModel;

namespace ReaderRadio.Core
{
    /// <summary>
    /// Протокол замера технических параметров радиостанции и состояния комплекта.
    /// </summary>
    /// <remarks>
    /// • Для чего нужен: Хранит результаты измерений АКБ, передатчика, приёмника, токов потребления и вердикт ТО.
    /// • Откуда берёт данные: Заполняется в MenuMaintenance.cs или читается из таблицы RadioMeasurements в SQLite.
    /// • Куда передаёт данные: Передаётся в Database.cs для сохранения протокола и обновления даты ТО / статуса рации.
    /// </remarks>
    [Table("RadioMeasurements")]
    public class RadioMeasurement
    {
        [DisplayName("ID")]
        public int Id { get; set; }

        [DisplayName("ID рации")]
        public int RadioId { get; set; }

        [DisplayName("Дата замера")]
        public DateTime MeasuredDate { get; set; } = DateTime.Now;

        // --- Блок 1: АКБ ---
        [DisplayName("Серия и номер АКБ")]
        public string BatterySerial { get; set; } = string.Empty;

        [DisplayName("Ёмкость АКБ %")]
        public string BatteryCapacityPercent { get; set; } = string.Empty;

        // --- Блок 2: Параметры передатчика ---
        [DisplayName("Мощность TX ном Вт")]
        public string TxPowerNominal { get; set; } = string.Empty;

        [DisplayName("Мощность TX макс Вт")]
        public string TxPowerHigh { get; set; } = string.Empty;

        [DisplayName("Отклонение частоты Гц")]
        public string FrequencyDeviationHz { get; set; } = string.Empty;

        [DisplayName("КНИ TX %")]
        public string TxThdPercent { get; set; } = string.Empty;

        [DisplayName("Чувствительность мод входа мВ")]
        public string ModInputSensitivityMv { get; set; } = string.Empty;

        [DisplayName("Максимальная девиация кГц")]
        public string MaxDeviationKhz { get; set; } = string.Empty;

        // --- Блок 3: Параметры приёмника ---
        [DisplayName("Чувствительность RX мкВ")]
        public string RxSensitivityUv { get; set; } = string.Empty;

        [DisplayName("Выходная мощность НЧ В")]
        public string RxAudioPowerV { get; set; } = string.Empty;

        [DisplayName("Выходная мощность НЧ Вт")]
        public string RxAudioPowerW { get; set; } = string.Empty;

        [DisplayName("Избирательность дБ")]
        public string SelectivityDb { get; set; } = string.Empty;

        [DisplayName("КНИ RX %")]
        public string RxThdPercent { get; set; } = string.Empty;

        [DisplayName("Порог шумоподавителя мкВ")]
        public string SquelchThresholdUv { get; set; } = string.Empty;

        // --- Блок 4: Потребляемый ток и сигнализация ---
        [DisplayName("Ток дежурный приём мА")]
        public string StandbyCurrentMa { get; set; } = string.Empty;

        [DisplayName("Ток приём мА")]
        public string RxCurrentMa { get; set; } = string.Empty;

        [DisplayName("Ток передача А")]
        public string TxCurrentHighA { get; set; } = string.Empty;

        [DisplayName("Сигнализация разряда АКБ В")]
        public string LowBatteryAlarmV { get; set; } = string.Empty;

        // --- Блок 5: Аксессуары (при наличии) ---
        [DisplayName("Состояние ЗУ")]
        public string ChargerStatus { get; set; } = string.Empty;

        [DisplayName("Состояние манипулятора")]
        public string SpeakerMicStatus { get; set; } = string.Empty;

        [DisplayName("Годна к эксплуатации")]
        public bool IsPassed { get; set; } = true;

        [DisplayName("Примечание")]
        public string Comment { get; set; } = string.Empty;
    }
}
