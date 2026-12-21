using System.ComponentModel;

namespace ReaderRadio.Core
{
    /// <summary>
    /// Независимый справочник станций или линейных пунктов дислокации.
    /// </summary>
    /// <remarks>
    /// • Для чего нужен: Определяет географическую точку или станцию приписки радиооборудования.
    /// • Откуда берёт данные: Из таблицы Stations в SQLite или Excel-справочников.
    /// • Куда передаёт данные: Передаётся в Database.cs и в сущность Owner.
    /// </remarks>
    [Table("Stations")]
    public class Station
    {
        [DisplayName("ID")]
        public int Id { get; set; }

        [DisplayName("Станция")]
        public string Name { get; set; } = string.Empty;

        public override string ToString() => Name;
    }
}
