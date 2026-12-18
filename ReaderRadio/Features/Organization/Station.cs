using System;

namespace ReaderRadio.Models
{
    /// <summary>
    /// Справочник железнодорожных станций или объектов размещения.
    /// </summary>
    public class Station
    {
        /// <summary>
        /// Уникальный идентификатор станции в базе данных (Primary Key).
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Наименование станции.
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// Примечание (например: код ЕСР или участок дороги).
        /// </summary>
        public string Comment { get; set; }

        public Station()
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
