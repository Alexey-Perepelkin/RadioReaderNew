using System;

namespace ReaderRadio.Models
{
    /// <summary>
    /// Запись в журнале ремонтов радиостанции.
    /// </summary>
    public class RepairLog
    {
        /// <summary>
        /// Уникальный идентификатор записи ремонта в базе данных (Primary Key).
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Внешний ключ на радиостанцию (RadioRecord.Id).
        /// </summary>
        public int RadioId { get; set; }

        /// <summary>
        /// Дата завершения ремонта или оформления акта.
        /// </summary>
        public DateTime RepairDate { get; set; }

        /// <summary>
        /// Номер акта выполненных работ / ремонта (если оформляется).
        /// </summary>
        public string ActNumber { get; set; }

        /// <summary>
        /// Описание заявленной или выявленной неисправности.
        /// </summary>
        public string FaultDescription { get; set; }

        /// <summary>
        /// Перечень выполненных работ по устранению неисправности.
        /// </summary>
        public string WorkPerformed { get; set; }

        /// <summary>
        /// Внешний ключ на замененный/отремонтированный узел (Assembly.Id), если применимо.
        /// </summary>
        public int? AssemblyId { get; set; }

        /// <summary>
        /// Внешний ключ на замененную деталь (Part.Id), если применимо.
        /// </summary>
        public int? PartId { get; set; }

        /// <summary>
        /// Примечание (например: ФИО мастера или гарантийный случай).
        /// </summary>
        public string Comment { get; set; }

        public RepairLog()
        {
            RepairDate = DateTime.Now;
            ActNumber = string.Empty;
            FaultDescription = string.Empty;
            WorkPerformed = string.Empty;
            Comment = string.Empty;
        }

        public override string ToString()
        {
            return $"{RepairDate:dd.MM.yyyy} — {FaultDescription}";
        }
    }
}
