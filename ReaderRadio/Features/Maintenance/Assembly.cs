using System;

namespace ReaderRadio.Models
{
    /// <summary>
    /// Независимый справочник функциональных узлов радиостанций.
    /// Например: "Блок НЧ", "Приемо-передающий тракт", "Усилитель выходной мощности".
    /// </summary>
    public class Assembly
    {
        /// <summary>
        /// Уникальный идентификатор узла в базе данных (Primary Key).
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Наименование узла.
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// Примечание или описание назначения узла.
        /// </summary>
        public string Comment { get; set; }

        public Assembly()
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
