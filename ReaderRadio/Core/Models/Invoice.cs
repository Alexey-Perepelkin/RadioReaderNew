using System;
using System.Collections.Generic;
using System.ComponentModel;
using ReaderRadio.Models;

namespace ReaderRadio.Core
{
    /// <summary>
    /// Шапка накладной на приёмку или выдачу радиостанций.
    /// </summary>
    /// <remarks>
    /// • Для чего нужен: Оформляет факт передачи оборудования между мастерской/складом и подразделением/сотрудником.
    /// • Откуда берёт данные: Вводится пользователем в MenuInvoices.cs или загружается из таблицы Invoices в SQLite.
    /// • Куда передаёт данные: Передаётся в Database.cs для транзакционного проведения и обновления статусов раций.
    /// </remarks>
    [Table("Invoices")]
    public class Invoice
    {
        [DisplayName("ID")]
        public int Id { get; set; }

        [DisplayName("Номер накладной")]
        public string InvoiceNumber { get; set; } = string.Empty;

        [DisplayName("Дата накладной")]
        public DateTime InvoiceDate { get; set; } = DateTime.Now;

        [DisplayName("Тип операции")]
        public InvoiceType Type { get; set; } = InvoiceType.Acceptance;

        [DisplayName("ID владельца")]
        public int? OwnerId { get; set; }

        [DisplayName("ID сотрудника")]
        public int? EmployeeId { get; set; }

        [DisplayName("Примечание")]
        public string Comment { get; set; } = string.Empty;

        /// <summary>Список позиций (радиостанций) в накладной. В саму таблицу Invoices не записывается.</summary>
        [IgnoreColumn]
        public List<InvoiceItem> Items { get; set; } = new List<InvoiceItem>();

        public override string ToString()
        {
            string typeName = Type == InvoiceType.Acceptance ? "Приемка" : "Выдача";
            return $"№ {InvoiceNumber} от {InvoiceDate:dd.MM.yyyy} ({typeName})";
        }
    }
}
