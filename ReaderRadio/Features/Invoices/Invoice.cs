using System;
using System.Collections.Generic;

namespace ReaderRadio.Models
{
    /// <summary>
    /// Шапка накладной на приемку или выдачу радиостанций.
    /// </summary>
    public class Invoice
    {
        /// <summary>
        /// Уникальный идентификатор накладной в базе данных (Primary Key).
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Номер документа (накладной).
        /// </summary>
        public string InvoiceNumber { get; set; }

        /// <summary>
        /// Дата оформления операции (приемки или выдачи).
        /// </summary>
        public DateTime InvoiceDate { get; set; }

        /// <summary>
        /// Тип операции: приемка (Acceptance) или выдача (Issuance).
        /// </summary>
        public InvoiceType Type { get; set; }

        /// <summary>
        /// Внешний ключ на подразделение-владельца (Owner.Id), от которого приняли или которому выдали оборудование.
        /// </summary>
        public int? OwnerId { get; set; }

        /// <summary>
        /// Внешний ключ на сотрудника (Employee.Id), сдавшего или получившего радиостанции.
        /// </summary>
        public int? EmployeeId { get; set; }

        /// <summary>
        /// Примечание или основание перемещения (например: "На плановое ТО", "Выдача после ремонта").
        /// </summary>
        public string Comment { get; set; }

        /// <summary>
        /// Список позиций (радиостанций) в данной накладной.
        /// Заполняется при загрузке документа с деталями; в саму таблицу Invoices не пишется.
        /// </summary>
        public List<InvoiceItem> Items { get; set; }

        public Invoice()
        {
            InvoiceNumber = string.Empty;
            InvoiceDate = DateTime.Now;
            Type = InvoiceType.Acceptance;
            Comment = string.Empty;
            Items = new List<InvoiceItem>();
        }

        public override string ToString()
        {
            string typeName = Type == InvoiceType.Acceptance ? "Приемка" : "Выдача";
            return $"№ {InvoiceNumber} от {InvoiceDate:dd.MM.yyyy} ({typeName})";
        }
    }
}
