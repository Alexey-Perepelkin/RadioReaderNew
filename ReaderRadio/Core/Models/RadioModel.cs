using System.ComponentModel;

namespace ReaderRadio.Core
{
    /// <summary>
    /// Справочник моделей радиостанций (например: Motorola GP-340, DP2400, Icom IC-F3G).
    /// </summary>
    /// <remarks>
    /// • Для чего нужен: Связывает коммерческое название модели с заводским кодом из памяти рации и примечанием.
    /// • Откуда берёт данные: Из таблицы RadioModels в SQLite или при импорте из Excel.
    /// • Куда передаёт данные: Передаётся в RadioRecord, нормы параметров ТО и справочник совместимости деталей.
    /// </remarks>
    [Table("RadioModels")]
    public class RadioModel
    {
        [DisplayName("ID")]
        public int Id { get; set; }

        [DisplayName("Модель")]
        public string ModelName { get; set; } = string.Empty;

        /// <summary>Заводской код модели, считываемый из памяти рации (например: H25KDC9AN3).</summary>
        [DisplayName("Заводской код")]
        public string ModelCode { get; set; } = string.Empty;

        [DisplayName("Примечание")]
        public string Comment { get; set; } = string.Empty;

        public override string ToString()
        {
            return string.IsNullOrWhiteSpace(ModelCode) ? ModelName : $"{ModelName} [{ModelCode}]";
        }
    }
}
