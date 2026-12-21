using System.ComponentModel;

namespace ReaderRadio.Core
{
    /// <summary>
    /// Справочник должностей сотрудников.
    /// </summary>
    /// <remarks>
    /// • Для чего нужен: Нормализует должности работников в карточках сотрудников.
    /// • Откуда берёт данные: Из таблицы Positions в SQLite или Excel-импорта.
    /// • Куда передаёт данные: Передаётся в Database.cs и в карточку Employee.
    /// </remarks>
    [Table("Positions")]
    public class Position
    {
        [DisplayName("ID")]
        public int Id { get; set; }

        [DisplayName("Должность")]
        public string Name { get; set; } = string.Empty;

        public override string ToString() => Name;
    }
}
