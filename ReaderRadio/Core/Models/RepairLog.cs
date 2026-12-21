using System;
using System.ComponentModel;

namespace ReaderRadio.Core
{
    /// <summary>
    /// Запись в журнале ремонтов радиостанции.
    /// </summary>
    /// <remarks>
    /// • Для чего нужен: Фиксирует выявленную неисправность, выполненные работы и заменённые узлы/детали.
    /// • Откуда берёт данные: Из модуля MenuMaintenance.cs или таблицы RepairLogs в SQLite.
    /// • Куда передаёт данные: Передаётся в Database.cs для ведения истории ремонтов радиостанции.
    /// </remarks>
    [Table("RepairLogs")]
    public class RepairLog
    {
        [DisplayName("ID")]
        public int Id { get; set; }

        [DisplayName("ID рации")]
        public int RadioId { get; set; }

        [DisplayName("Дата ремонта")]
        public DateTime RepairDate { get; set; } = DateTime.Now;

        [DisplayName("Номер акта")]
        public string ActNumber { get; set; } = string.Empty;

        [DisplayName("Неисправность")]
        public string FaultDescription { get; set; } = string.Empty;

        [DisplayName("Выполненные работы")]
        public string WorkPerformed { get; set; } = string.Empty;

        [DisplayName("ID узла")]
        public int? AssemblyId { get; set; }

        [DisplayName("ID детали")]
        public int? PartId { get; set; }

        [DisplayName("Примечание")]
        public string Comment { get; set; } = string.Empty;

        public override string ToString() => $"{RepairDate:dd.MM.yyyy} — {FaultDescription}";
    }
}
