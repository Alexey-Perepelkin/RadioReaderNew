using System.ComponentModel;

namespace ReaderRadio.Core
{
    /// <summary>
    /// Строка (позиция) накладной — конкретная радиостанция в документе приемки/выдачи.
    /// </summary>
    /// <remarks>
    /// • Для чего нужен: Связывает конкретную радиостанцию с накладной и фиксирует её комплектность при передаче.
    /// • Откуда берёт данные: Формируется в MenuInvoices.cs или читается из таблицы InvoiceItems.
    /// • Куда передаёт данные: Передаётся в Database.cs при проведении накладной.
    /// </remarks>
    [Table("InvoiceItems")]
    public class InvoiceItem
    {
        [DisplayName("ID")]
        public int Id { get; set; }

        [DisplayName("ID накладной")]
        public int InvoiceId { get; set; }

        [DisplayName("ID рации")]
        public int RadioId { get; set; }

        [DisplayName("Комплектность")]
        public string Completeness { get; set; } = string.Empty;

        [DisplayName("Примечание")]
        public string Comment { get; set; } = string.Empty;
    }
}
