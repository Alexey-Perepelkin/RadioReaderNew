using System.ComponentModel;

namespace ReaderRadio.Core
{
    /// <summary>
    /// Справочник предприятий, входящих в состав службы (например: ДЦС-1, ТЧЭ-5, ШЧ-2).
    /// </summary>
    /// <remarks>
    /// • Для чего нужен: Связывает конкретное предприятие со службой верхнего уровня.
    /// • Откуда берёт данные: Из таблицы Enterprises в SQLite или файлов импорта.
    /// • Куда передаёт данные: Передаётся в Database.cs и используется в карточке владельца (Owner).
    /// </remarks>
    [Table("Enterprises")]
    public class Enterprise
    {
        [DisplayName("ID")]
        public int Id { get; set; }

        [DisplayName("ID службы")]
        public int ServiceId { get; set; }

        [DisplayName("Краткое наименование")]
        public string ShortName { get; set; } = string.Empty;

        [DisplayName("Полное наименование")]
        public string FullName { get; set; } = string.Empty;

        public override string ToString() => string.IsNullOrWhiteSpace(FullName) ? ShortName : $"{ShortName} ({FullName})";
    }
}
