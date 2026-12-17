using System;

namespace ReaderRadio.Models
{
    /// <summary>
    /// Справочник отделов, цехов или производственных участков.
    /// </summary>
    public class Department
    {
        /// <summary>
        /// Уникальный идентификатор отдела в базе данных (Primary Key).
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Наименование отдела или участка.
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// Примечание или дополнительная информация.
        /// </summary>
        public string Comment { get; set; }

        public Department()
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
