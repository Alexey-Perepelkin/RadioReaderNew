using System;
using ReaderRadio.Data;
using ReaderRadio.Data.Repositories;
using ReaderRadio.Models;
using ReaderRadio.UI.Console.Interfaces;

namespace ReaderRadio.UI.Console
{
    /// <summary>Консольный модуль оформления протокола замеров параметров радиостанции.</summary>
    public class MeasurementEntryWorkflow : IConsoleMenuModule
    {
        private readonly MeasurementRepository _measurementRepo;
        private readonly RadioRepository _radioRepo;

        public MeasurementEntryWorkflow(DatabaseContext db)
        {
            _measurementRepo = new MeasurementRepository(db);
            _radioRepo = new RadioRepository(db);
        }


        public char HotKey => '8';
        public string Title => "Ввод протокола замеров параметров (ТО)";

        public void Run()
        {
            ConsoleUiHelper.PrintHeader("ПРОТОКОЛ ЗАМЕРОВ ПАРАМЕТРОВ");

            System.Console.Write("Серийный номер радиостанции: ");
            string sn = System.Console.ReadLine()?.Trim();
            if (string.IsNullOrEmpty(sn)) return;

            var radio = _radioRepo.GetBySerialNumber(sn);
            if (radio == null)
            {
                ConsoleUiHelper.Pause($"[!] Радиостанция с S/N '{sn}' не найдена в базе.");
                return;
            }

            System.Console.WriteLine($"Найдена: {radio.SerialNumber} (текущий статус: {radio.Status})");
            System.Console.WriteLine("Вводите значения (Enter — пропустить параметр):");

            var m = new RadioMeasurement
            {
                RadioId = radio.Id,
                MeasuredDate = DateTime.Now,
                BatterySerial = ReadText("Серийный номер АКБ"),
                BatteryCapacityPercent = ReadText("Ёмкость АКБ (%)"),
                TxPowerNominal = ReadText("Выходная мощность номинал. (Вт)"),
                TxPowerHigh = ReadText("Выходная мощность макс. (Вт)"),
                FrequencyDeviationHz = ReadText("Отклонение частоты (Гц)"),
                TxThdPercent = ReadText("КНИ передатчика (%)"),
                ModInputSensitivityMv = ReadText("Чувствительность мод. входа (мВ)"),
                MaxDeviationKhz = ReadText("Макс. девиация (кГц)"),
                RxSensitivityUv = ReadText("Чувствительность приёмника (мкВ)"),
                RxAudioPowerV = ReadText("Выходная мощность НЧ (В)"),
                RxAudioPowerW = ReadText("Выходная мощность НЧ (Вт)"),
                SelectivityDb = ReadText("Избирательность (дБ)"),
                RxThdPercent = ReadText("КНИ приёмника (%)"),
                SquelchThresholdUv = ReadText("Порог шумоподавителя (мкВ)"),
                StandbyCurrentMa = ReadText("Ток дежурного приёма (мА)"),
                RxCurrentMa = ReadText("Ток приёма (мА)"),
                TxCurrentHighA = ReadText("Ток передачи макс. (А)"),
                LowBatteryAlarmV = ReadText("Порог разряда АКБ (В)"),
                ChargerStatus = ReadText("Состояние ЗУ"),
                SpeakerMicStatus = ReadText("Состояние гарнитуры/тангенты")
            };

            System.Console.Write("\nРадиостанция прошла проверку? (1 - Годна, 0 - Брак / в ремонт): ");
            string passRaw = System.Console.ReadLine()?.Trim();
            m.IsPassed = passRaw != "0";
            m.Comment = ReadText("Примечание");

            int savedId = _measurementRepo.AddMeasurement(m);
            string statusMsg = m.IsPassed ? "дата ТО обновлена" : "радиостанция переведена в статус 'В ремонте'";
            ConsoleUiHelper.Pause($"Протокол замера сохранен (Id={savedId}), {statusMsg}!");
        }

        private string ReadText(string prompt)
        {
            System.Console.Write($"  {prompt}: ");
            return System.Console.ReadLine()?.Trim() ?? string.Empty;
        }
    }
}
