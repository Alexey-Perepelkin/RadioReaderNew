using System;

namespace ReaderRadio.Models
{
    /// <summary>
    /// Справочник служб (верхний уровень организационной структуры).
    /// Например: Дирекция связи (НС), Дирекция тяги (Т) и т.д.
    /// </summary>
    public class Service
    {
        /// <summary>
        /// Уникальный идентификатор службы в базе данных (Primary Key).
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Наименование службы.
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// Примечание или дополнительная информация.
        /// </summary>
        public string Comment { get; set; }

        public Service()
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
