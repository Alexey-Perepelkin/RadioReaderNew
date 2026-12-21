using System.ComponentModel;

namespace ReaderRadio.Core
{
    /// <summary>
    /// Справочник служб (высший уровень иерархии, например: Д, Т, Ш, Э, П).
    /// </summary>
    /// <remarks>
    /// • Для чего нужен: Описывает верхний уровень организационной структуры владельцев радиостанций.
    /// • Откуда берёт данные: Из таблицы Services в SQLite или при импорте из Excel.
    /// • Куда передаёт данные: Передаётся в Database.cs и в сущность Enterprise.
    /// </remarks>
    [Table("Services")]
    public class Service
    {
        [DisplayName("ID")]
        public int Id { get; set; }

        [DisplayName("Код службы")]
        public string ShortName { get; set; } = string.Empty;

        [DisplayName("Наименование службы")]
        public string FullName { get; set; } = string.Empty;

        public override string ToString() => $"{ShortName} — {FullName}".Trim(' ', '—');
    }
}
