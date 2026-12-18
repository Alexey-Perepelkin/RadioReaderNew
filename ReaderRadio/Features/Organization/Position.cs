using System;

namespace ReaderRadio.Models
{
    /// <summary>
    /// Справочник должностей сотрудников.
    /// Например: Электромеханик СЦБ, Дежурный по станции, Машинист-инструктор и т.д.
    /// </summary>
    public class Position
    {
        /// <summary>
        /// Уникальный идентификатор должности в базе данных (Primary Key).
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Наименование должности.
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// Примечание.
        /// </summary>
        public string Comment { get; set; }

        public Position()
        {
            Name = string.Empty;
            Comment = string.Empty;
        }

        public override string ToString()
        {
            return Name;
        }
    }
}
