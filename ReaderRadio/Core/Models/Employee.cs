using System;
using System.ComponentModel;

namespace ReaderRadio.Core
{
    /// <summary>
    /// Карточка сотрудника, за которым закрепляется радиостанция или который подписывает накладную.
    /// </summary>
    /// <remarks>
    /// • Для чего нужен: Хранит ФИО, табельный номер, дату выдачи удостоверения, должность и подразделение работника.
    /// • Откуда берёт данные: Из таблицы Employees в SQLite, ручного ввода в ConsoleUI или Excel-файлов.
    /// • Куда передаёт данные: Передаётся в Database.cs, модуль досье MenuEmployees.cs и накладные Invoice.
    /// </remarks>
    [Table("Employees")]
    public class Employee
    {
        [DisplayName("ID")]
        public int Id { get; set; }

        [DisplayName("ФИО")]
        public string FullName { get; set; } = string.Empty;

        [DisplayName("Табельный номер")]
        public string PersonnelNumber { get; set; } = string.Empty;

        [DisplayName("Дата выдачи удостоверения")]
        public DateTime? BadgeIssueDate { get; set; }

        [DisplayName("ID должности")]
        public int? PositionId { get; set; }

        [DisplayName("ID подразделения")]
        public int? OwnerId { get; set; }

        [DisplayName("Телефон")]
        public string Phone { get; set; } = string.Empty;

        [DisplayName("Примечание")]
        public string Comment { get; set; } = string.Empty;

        public override string ToString() => string.IsNullOrWhiteSpace(PersonnelNumber) ? FullName : $"{FullName} (таб. {PersonnelNumber})";
    }
}
