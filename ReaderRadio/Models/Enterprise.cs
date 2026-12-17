using System;

namespace ReaderRadio.Models
{
    /// <summary>
    /// Справочник предприятий (структурных подразделений в составе службы).
    /// Например: РЦС-1, ТЧЭ-2 и т.д.
    /// </summary>
    public class Enterprise
    {
        /// <summary>
        /// Уникальный идентификатор предприятия в базе данных (Primary Key).
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Сокращенное наименование предприятия (например: "РЦС-1").
        /// </summary>
        public string ShortName { get; set; }

        /// <summary>
        /// Полное официальное наименование предприятия.
        /// </summary>
        public string FullName { get; set; }

        /// <summary>
        /// Внешний ключ (Foreign Key) на службу (Service.Id), к которой относится предприятие.
        /// </summary>
        public int ServiceId { get; set; }

        /// <summary>
        /// Примечание.
        /// </summary>
        public string Comment { get; set; }

        public Enterprise()
        {
            ShortName = string.Empty;
            FullName = string.Empty;
            Comment = string.Empty;
        }

        public override string ToString()
        {
            return string.IsNullOrWhiteSpace(ShortName) ? FullName : ShortName;
        }
    }
}
