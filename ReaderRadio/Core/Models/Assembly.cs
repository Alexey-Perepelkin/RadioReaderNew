using System.ComponentModel;

namespace ReaderRadio.Core
{
    /// <summary>
    /// Независимый справочник функциональных узлов радиостанций.
    /// Например: "Блок НЧ", "Приемо-передающий тракт", "Усилитель выходной мощности".
    /// </summary>
    /// <remarks>
    /// • Для чего нужен: Группирует детали и неисправности по функциональным блокам радиостанции.
    /// • Откуда берёт данные: Из таблицы Assemblies в SQLite или Excel-импорта.
    /// • Куда передаёт данные: Передаётся в справочник деталей (Part) и журнал ремонтов (RepairLog).
    /// </remarks>
    [Table("Assemblies")]
    public class Assembly
    {
        [DisplayName("ID")]
        public int Id { get; set; }

        [DisplayName("Наименование узла")]
        public string Name { get; set; } = string.Empty;

        [DisplayName("Примечание")]
        public string Comment { get; set; } = string.Empty;

        public override string ToString() => Name;
    }
}
