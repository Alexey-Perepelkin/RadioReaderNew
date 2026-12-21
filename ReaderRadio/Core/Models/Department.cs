using System.ComponentModel;

namespace ReaderRadio.Core
{
    /// <summary>
    /// Независимый справочник отделов, цехов или участков.
    /// </summary>
    /// <remarks>
    /// • Для чего нужен: Хранит перечень структурных отделов предприятий.
    /// • Откуда берёт данные: Из таблицы Departments в SQLite или Excel-таблиц.
    /// • Куда передаёт данные: Передаётся в Database.cs и в сущность Owner.
    /// </remarks>
    [Table("Departments")]
    public class Department
    {
        [DisplayName("ID")]
        public int Id { get; set; }

        [DisplayName("Отдел")]
        public string Name { get; set; } = string.Empty;

        public override string ToString() => Name;
    }
}
