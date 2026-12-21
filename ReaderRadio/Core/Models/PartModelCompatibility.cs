using System.ComponentModel;

namespace ReaderRadio.Core
{
    /// <summary>
    /// Таблица совместимости деталей с моделями радиостанций (связь многие-ко-многим).
    /// Позволяет привязать одну деталь сразу к нескольким моделям (например, GP340 и DP2400).
    /// </summary>
    /// <remarks>
    /// • Для чего нужен: Определяет, какие запчасти подходят к конкретной модели радиостанции.
    /// • Откуда берёт данные: Из таблицы PartModelCompatibilities в SQLite.
    /// • Куда передаёт данные: Передаётся в MenuMaintenance.cs для фильтрации деталей при ремонте.
    /// </remarks>
    [Table("PartModelCompatibilities")]
    public class PartModelCompatibility
    {
        [DisplayName("ID")]
        public int Id { get; set; }

        [DisplayName("ID детали")]
        public int PartId { get; set; }

        [DisplayName("ID модели")]
        public int RadioModelId { get; set; }

        [DisplayName("Примечание")]
        public string Comment { get; set; } = string.Empty;
    }
}
