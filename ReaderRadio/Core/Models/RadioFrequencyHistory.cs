using System;
using System.ComponentModel;

namespace ReaderRadio.Core
{
    /// <summary>
    /// Журнал истории изменений прошивки и частот радиостанции.
    /// </summary>
    /// <remarks>
    /// • Для чего нужен: Фиксирует, когда и какие частоты были считаны или перепрошиты в радиостанции.
    /// • Откуда берёт данные: Формируется при считывании рации в MenuReadRadio.cs или из таблицы RadioFrequencyHistory.
    /// • Куда передаёт данные: Передаётся в Database.cs для аудита изменений частотного плана.
    /// </remarks>
    [Table("RadioFrequencyHistory")]
    public class RadioFrequencyHistory
    {
        [DisplayName("ID")]
        public int Id { get; set; }

        [DisplayName("ID рации")]
        public int RadioId { get; set; }

        [DisplayName("Дата фиксации")]
        public DateTime RecordedDate { get; set; } = DateTime.Now;

        [DisplayName("Снимок частот")]
        public string ChannelsSnapshot { get; set; } = string.Empty;

        [DisplayName("Примечание")]
        public string Comment { get; set; } = string.Empty;
    }
}
