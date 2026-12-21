using System.ComponentModel;

namespace ReaderRadio.Core
{
    /// <summary>
    /// Справочник деталей и комплектующих, сгруппированный по функциональным узлам.
    /// </summary>
    /// <remarks>
    /// • Для чего нужен: Хранит номенклатуру запчастей и их каталожные номера для учёта в ремонтах.
    /// • Откуда берёт данные: Из таблицы Parts в SQLite или Excel-справочников.
    /// • Куда передаёт данные: Передаётся в таблицу совместимости (PartModelCompatibility) и журнал ремонтов (RepairLog).
    /// </remarks>
    [Table("Parts")]
    public class Part
    {
        [DisplayName("ID")]
        public int Id { get; set; }

        [DisplayName("ID узла")]
        public int AssemblyId { get; set; }

        [DisplayName("Наименование детали")]
        public string Name { get; set; } = string.Empty;

        [DisplayName("Каталожный номер")]
        public string PartNumber { get; set; } = string.Empty;

        [DisplayName("Примечание")]
        public string Comment { get; set; } = string.Empty;

        public override string ToString() => string.IsNullOrWhiteSpace(PartNumber) ? Name : $"{Name} [{PartNumber}]";
    }
}
