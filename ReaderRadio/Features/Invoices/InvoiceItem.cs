using System;

namespace ReaderRadio.Models
{
    /// <summary>
    /// Строка (позиция) накладной — конкретная радиостанция в документе приемки/выдачи.
    /// </summary>
    public class InvoiceItem
    {
        /// <summary>
        /// Уникальный идентификатор строки в базе данных (Primary Key).
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Внешний ключ на шапку накладной (Invoice.Id).
        /// </summary>
        public int InvoiceId { get; set; }

        /// <summary>
        /// Внешний ключ на карточку радиостанции (RadioRecord.Id).
        /// </summary>
        public int RadioId { get; set; }

        /// <summary>
        /// Комплектность при приемке/выдаче (например: "АКБ, антенна, клипса, тангента").
        /// </summary>
        public string Completeness { get; set; }

        /// <summary>
        /// Примечание по конкретной радиостанции в рамках этой операции.
        /// </summary>
        public string Comment { get; set; }

        public InvoiceItem()
        {
            Completeness = string.Empty;
            Comment = string.Empty;
        }
    }
}
