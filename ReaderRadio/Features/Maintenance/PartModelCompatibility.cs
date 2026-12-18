using System;

namespace ReaderRadio.Models
{
    /// <summary>
    /// Таблица совместимости деталей с моделями радиостанций (связь многие-ко-многим).
    /// Позволяет привязать одну деталь сразу к нескольким моделям (например, GP340 и DP2400).
    /// </summary>
    public class PartModelCompatibility
    {
        /// <summary>
        /// Уникальный идентификатор записи (Primary Key).
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Внешний ключ на деталь (Part.Id).
        /// </summary>
        public int PartId { get; set; }

        /// <summary>
        /// Внешний ключ на модель радиостанции (RadioModel.Id).
        /// </summary>
        public int RadioModelId { get; set; }

        /// <summary>
        /// Примечание по установке на конкретную модель (например: "Требуется доработка платы").
        /// </summary>
        public string Comment { get; set; }

        public PartModelCompatibility()
        {
            Comment = string.Empty;
        }
    }
}
