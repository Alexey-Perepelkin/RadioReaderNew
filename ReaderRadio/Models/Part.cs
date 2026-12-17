using System;

namespace ReaderRadio.Models
{
    /// <summary>
    /// Справочник деталей и комплектующих, сгруппированный по функциональным узлам.
    /// </summary>
    public class Part
    {
        /// <summary>
        /// Уникальный идентификатор детали в базе данных (Primary Key).
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Внешний ключ на функциональный узел (Assembly.Id), к которому относится деталь.
        /// </summary>
        public int AssemblyId { get; set; }

        /// <summary>
        /// Наименование детали (например: "Транзистор выходного каскада", "Регулятор громкости").
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// Каталожный номер / партномер или маркировка детали.
        /// </summary>
        public string PartNumber { get; set; }

        /// <summary>
        /// Примечание (например: аналоги или технические характеристики).
        /// </summary>
        public string Comment { get; set; }

        public Part()
        {
            Name = string.Empty;
            PartNumber = string.Empty;
            Comment = string.Empty;
        }

        public override string ToString()
        {
            return string.IsNullOrWhiteSpace(PartNumber)
                ? Name
                : $"{Name} [{PartNumber}]";
        }
    }
}
